using EternalGalaxy.Server;
using Xunit;

namespace EternalGalaxy.Server.Tests;

public sealed class MeridianDockingTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 13, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void RequestReservesOnlyCompatibleAvailableBerth_AndRetryIsIdempotent()
    {
        var state = new MeridianStationState();
        Assert.Null(MeridianDocking.ConfigureBerth(state, "SM-01", "SMALL_MEDIUM", ["FIGHTER", "CORVETTE"], Now).Error);
        Assert.Null(MeridianDocking.ConfigureBerth(state, "L-01", "LARGE", ["CRUISER"], Now).Error);

        Guid character = Guid.NewGuid();
        Guid ship = Guid.NewGuid();
        Guid requestId = Guid.NewGuid();
        var first = MeridianDocking.Request(state, requestId, character, ship, "FIGHTER", Now);
        var retry = MeridianDocking.Request(state, requestId, character, ship, "FIGHTER", Now.AddMinutes(1));

        Assert.Null(first.Error);
        Assert.Null(retry.Error);
        Assert.Equal(first.Order!.Id, retry.Order!.Id);
        Assert.Equal("RESERVED", retry.Order.Status);
        Assert.Equal("SM-01", retry.Order.BerthId);
        Assert.Equal("AVAILABLE", state.Berths.Single(x => x.Id == "L-01").Status);
    }

    [Fact]
    public void BusyNamedBerthGetsAnAdditionalDynamicVirtualSlot()
    {
        var state = new MeridianStationState();
        MeridianDocking.ConfigureBerth(state, "SM-01", "SMALL_MEDIUM", ["FIGHTER", "CORVETTE"], Now);
        var first = MeridianDocking.Request(state, Guid.NewGuid(), Guid.NewGuid(),
            Guid.NewGuid(), "FIGHTER", Now).Order!;
        var second = MeridianDocking.Request(state, Guid.NewGuid(), Guid.NewGuid(),
            Guid.NewGuid(), "CORVETTE", Now.AddMinutes(1)).Order!;

        Assert.Equal("RESERVED", first.Status);
        Assert.Equal("RESERVED", second.Status);
        Assert.NotEqual(first.BerthId, second.BerthId);
        Assert.True(state.Berths.Single(x => x.Id == second.BerthId).IsDynamic);
        Assert.Equal(2, MeridianDocking.Snapshot(state).ActiveShips);
    }

    [Fact]
    public void ClassWithoutConfiguredBerthGetsDynamicVirtualSlot()
    {
        var state = new MeridianStationState();
        MeridianDocking.ConfigureBerth(state, "L-01", "LARGE", ["CRUISER"], Now);

        var result = MeridianDocking.Request(state, Guid.NewGuid(), Guid.NewGuid(),
            Guid.NewGuid(), "DREADNOUGHT", Now);

        Assert.Null(result.Error);
        Assert.Equal("RESERVED", result.Order!.Status);
        var virtualBerth = state.Berths.Single(x => x.Id == result.Order.BerthId);
        Assert.True(virtualBerth.IsDynamic);
        Assert.Equal("HEAVY", virtualBerth.Zone);
        Assert.Equal("DREADNOUGHT", Assert.Single(virtualBerth.AcceptedShipClasses));
    }

    [Fact]
    public void ReservedBerthCannotBeReconfiguredOrTakenOutOfService()
    {
        var state = new MeridianStationState();
        MeridianDocking.ConfigureBerth(state, "H-01", "HEAVY", ["KBT", "CARRIER", "DREADNOUGHT"], Now);
        var order = MeridianDocking.Request(state, Guid.NewGuid(), Guid.NewGuid(),
            Guid.NewGuid(), "DREADNOUGHT", Now).Order!;

        var reconfigure = MeridianDocking.ConfigureBerth(state, "H-01", "HEAVY", ["KBT"], Now);
        var disable = MeridianDocking.SetBerthOperational(state, "H-01", false, Now);

        Assert.Equal("berth-in-use", reconfigure.Error);
        Assert.Equal("berth-in-use", disable.Error);
        Assert.Equal("H-01", state.Orders.Single(x => x.Id == order.Id).BerthId);
    }

    [Fact]
    public void InvalidStateTransitionsAndDuplicateShipRequestsAreRejected()
    {
        var state = new MeridianStationState();
        MeridianDocking.ConfigureBerth(state, "SM-01", "SMALL_MEDIUM", ["FIGHTER"], Now);
        Guid character = Guid.NewGuid();
        Guid ship = Guid.NewGuid();
        var first = MeridianDocking.Request(state, Guid.NewGuid(), character, ship, "FIGHTER", Now).Order!;

        var duplicate = MeridianDocking.Request(state, Guid.NewGuid(), character, ship, "FIGHTER", Now);
        var dockTooEarly = MeridianDocking.CompleteDocking(state, first.Id, Now);

        Assert.Equal("ship-already-in-station-flow", duplicate.Error);
        Assert.Equal("invalid-docking-state", dockTooEarly.Error);
        Assert.Equal(1, MeridianDocking.Snapshot(state).ActiveShips);
    }

    [Fact]
    public void CancelledDynamicReservationReleasesItsVirtualSlot()
    {
        var state = new MeridianStationState();
        MeridianDocking.ConfigureBerth(state, "SM-01", "SMALL_MEDIUM", ["FIGHTER", "CORVETTE"], Now);
        var first = MeridianDocking.Request(state, Guid.NewGuid(), Guid.NewGuid(),
            Guid.NewGuid(), "FIGHTER", Now).Order!;
        var second = MeridianDocking.Request(state, Guid.NewGuid(), Guid.NewGuid(),
            Guid.NewGuid(), "CORVETTE", Now.AddMinutes(1)).Order!;

        Assert.Equal("RESERVED", second.Status);
        string dynamicBerthId = second.BerthId!;
        Assert.Null(MeridianDocking.Cancel(state, second.Id, Now.AddMinutes(2)).Error);
        Assert.Equal("CANCELLED", state.Orders.Single(x => x.Id == second.Id).Status);
        Assert.Equal("RESERVED", state.Orders.Single(x => x.Id == first.Id).Status);
        Assert.DoesNotContain(state.Berths, x => x.Id == dynamicBerthId);
        Assert.Equal("RESERVED", state.Berths.Single(x => x.Id == "SM-01").Status);
    }


    [Fact]
    public void HeavyAndSmallZonesAllocateIndependentVirtualSlots()
    {
        var state = new MeridianStationState();
        MeridianDocking.ConfigureBerth(state, "H-01", "HEAVY", ["DREADNOUGHT"], Now);
        MeridianDocking.ConfigureBerth(state, "SM-01", "SMALL_MEDIUM", ["FIGHTER"], Now);

        var firstHeavy = MeridianDocking.Request(state, Guid.NewGuid(), Guid.NewGuid(),
            Guid.NewGuid(), "DREADNOUGHT", Now).Order!;
        var secondHeavy = MeridianDocking.Request(state, Guid.NewGuid(), Guid.NewGuid(),
            Guid.NewGuid(), "DREADNOUGHT", Now.AddMinutes(1)).Order!;
        var small = MeridianDocking.Request(state, Guid.NewGuid(), Guid.NewGuid(),
            Guid.NewGuid(), "FIGHTER", Now.AddMinutes(2)).Order!;

        Assert.Equal("RESERVED", firstHeavy.Status);
        Assert.Equal("RESERVED", secondHeavy.Status);
        Assert.Equal("RESERVED", small.Status);
        Assert.Equal("SMALL_MEDIUM", state.Berths.Single(x => x.Id == small.BerthId).Zone);
        Assert.Equal("HEAVY", state.Berths.Single(x => x.Id == secondHeavy.BerthId).Zone);
    }

    [Fact]
    public void OutOfServiceNamedBerthDoesNotDisableDynamicVirtualCapacity()
    {
        var state = new MeridianStationState();
        MeridianDocking.ConfigureBerth(state, "SM-01", "SMALL_MEDIUM", ["FIGHTER"], Now, operational: false);
        var waiting = MeridianDocking.Request(state, Guid.NewGuid(), Guid.NewGuid(),
            Guid.NewGuid(), "FIGHTER", Now).Order!;
        Assert.Equal("RESERVED", waiting.Status);
        Assert.True(state.Berths.Single(x => x.Id == waiting.BerthId).IsDynamic);
        Assert.Equal("OUT_OF_SERVICE", state.Berths.Single(x => x.Id == "SM-01").Status);

        var restored = MeridianDocking.SetBerthOperational(state, "SM-01", true, Now.AddMinutes(1));
        Assert.Null(restored.Error);
        Assert.Equal("RESERVED", state.Orders.Single(x => x.Id == waiting.Id).Status);
    }

    [Fact]
    public void DockingStateAndReservationSurviveAccountStoreRestart()
    {
        string path = Path.Combine(Path.GetTempPath(), $"eternal-galaxy-meridian-{Guid.NewGuid():N}.json");
        try
        {
            var store = new AccountStore(path, null);
            Guid account = Guid.NewGuid();
            var character = store.Create(account, new CharacterDraft("MeridianPilot", false, 0, 0, 0)).Result!;
            Assert.Null(store.ConfigureMeridianBerth("SM-01", "SMALL_MEDIUM", ["FIGHTER", "CORVETTE"], Now).Error);

            Guid requestId = Guid.NewGuid();
            Guid shipId = Guid.NewGuid();
            var registered = store.RegisterMeridianShipFromTrustedSystem(
                account, character.Id, shipId, "FIGHTER", "HELIOS_SPACE", "SPACE", Now);
            Assert.Null(registered.Error);
            Assert.Equal("FIGHTER", registered.Ship!.ClassId);

            var reserved = store.RequestMeridianDocking(account, character.Id, shipId, requestId, Now);
            Assert.Null(reserved.Error);
            Assert.Equal("RESERVED", reserved.Order!.Status);

            var restarted = new AccountStore(path, null);
            var snapshot = restarted.MeridianDockingState();
            Assert.Equal(1, snapshot.ActiveShips);
            Assert.Equal("RESERVED", snapshot.Berths.Single().Status);
            Assert.Equal(reserved.Order.Id, snapshot.Berths.Single().DockingOrderId);
            var savedShip = restarted.GetMeridianShip(account, character.Id, shipId);
            Assert.Equal("RESERVED", savedShip!.StationPresence);
            Assert.Equal(reserved.Order.Id, savedShip.ActiveDockingOrderId);

            var retry = restarted.RequestMeridianDocking(account, character.Id, shipId, requestId, Now.AddMinutes(2));
            Assert.Null(retry.Error);
            Assert.Equal(reserved.Order.Id, retry.Order!.Id);
            Assert.Equal(1, restarted.MeridianDockingState().ActiveShips);
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }


    
    [Fact]
    public void AllEighteenShipClassesCanUseDynamicSlotsWithoutAConfiguredManifest()
    {
        var state = new MeridianStationState();
        foreach (string classId in MeridianShipClassCatalog.ClassIds)
        {
            var result = MeridianDocking.Request(state, Guid.NewGuid(), Guid.NewGuid(),
                Guid.NewGuid(), classId, Now);
            Assert.Null(result.Error);
            Assert.Equal("RESERVED", result.Order!.Status);
            var berth = state.Berths.Single(x => x.Id == result.Order.BerthId);
            Assert.True(berth.IsDynamic);
            Assert.Equal(MeridianShipClassCatalog.GetRequired(classId).StationZone, berth.Zone);
            Assert.Equal(classId, Assert.Single(berth.AcceptedShipClasses));
        }

        Assert.Equal(18, MeridianDocking.Snapshot(state).ActiveShips);
        Assert.Equal(18, state.Berths.Count);
    }

    
    [Fact]
    public void DynamicVirtualBerthIsReleasedAfterDeparture()
    {
        var state = new MeridianStationState();
        var order = MeridianDocking.Request(state, Guid.NewGuid(), Guid.NewGuid(),
            Guid.NewGuid(), "DREADNOUGHT", Now).Order!;
        string berthId = order.BerthId!;

        Assert.Null(MeridianDocking.BeginApproach(state, order.Id, Now.AddMinutes(1)).Error);
        Assert.Null(MeridianDocking.CompleteDocking(state, order.Id, Now.AddMinutes(2)).Error);
        Assert.Null(MeridianDocking.BeginDeparture(state, order.Id, Now.AddMinutes(3)).Error);
        var departure = MeridianDocking.CompleteDeparture(state, order.Id, Now.AddMinutes(4));
        Assert.Null(departure.Error);
        Assert.Equal("DEPARTED", departure.Order!.Status);
        Assert.DoesNotContain(state.Berths, x => x.Id == berthId);
    }

    [Fact]
    public void DynamicVirtualBerthPersistsAcrossAccountStoreRestart()
    {
        string path = Path.Combine(Path.GetTempPath(), $"eternal-galaxy-meridian-virtual-{Guid.NewGuid():N}.json");
        try
        {
            var store = new AccountStore(path, null);
            Guid account = Guid.NewGuid();
            var character = store.Create(account, new CharacterDraft("VirtualPilot", false, 0, 0, 0)).Result!;
            Guid shipId = Guid.NewGuid();
            Assert.Null(store.RegisterMeridianShipFromTrustedSystem(
                account, character.Id, shipId, "DREADNOUGHT", "HELIOS_SPACE", "SPACE", Now).Error);

            var reserved = store.RequestMeridianDocking(account, character.Id, shipId, Guid.NewGuid(), Now);
            Assert.Null(reserved.Error);
            string berthId = reserved.Order!.BerthId!;
            Assert.StartsWith("VIRTUAL-", berthId);

            var restarted = new AccountStore(path, null);
            var snapshot = restarted.MeridianDockingState();
            Assert.Equal(1, snapshot.ActiveShips);
            var savedBerth = Assert.Single(snapshot.Berths);
            Assert.Equal(berthId, savedBerth.Id);
            Assert.Equal(reserved.Order.Id, savedBerth.DockingOrderId);
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    [Fact]
    public void StationWideOneThousandShipCeilingQueuesFurtherDockingRequests()
    {
        var state = new MeridianStationState();
        for (int i = 0; i < MeridianDocking.MaximumSimultaneousShips; i++)
        {
            Guid orderId = Guid.NewGuid();
            string berthId = $"SM-{i:D4}";
            state.Berths.Add(new MeridianBerthRecord
            {
                Id = berthId,
                Zone = "SMALL_MEDIUM",
                AcceptedShipClasses = ["FIGHTER"],
                Status = "OCCUPIED",
                DockingOrderId = orderId
            });
            state.Orders.Add(new MeridianDockingOrderRecord
            {
                Id = orderId,
                RequestId = Guid.NewGuid(),
                CharacterId = Guid.NewGuid(),
                ShipId = Guid.NewGuid(),
                ShipClass = "FIGHTER",
                Status = "DOCKED",
                BerthId = berthId,
                CreatedAt = Now
            });
        }
        state.Berths.Add(new MeridianBerthRecord
        {
            Id = "SM-AVAILABLE",
            Zone = "SMALL_MEDIUM",
            AcceptedShipClasses = ["FIGHTER"],
            Status = "AVAILABLE",
            Operational = true
        });

        var result = MeridianDocking.Request(state, Guid.NewGuid(), Guid.NewGuid(),
            Guid.NewGuid(), "FIGHTER", Now);

        Assert.Null(result.Error);
        Assert.Equal("QUEUED", result.Order!.Status);
        Assert.Equal(MeridianDocking.MaximumSimultaneousShips, MeridianDocking.Snapshot(state).ActiveShips);
        Assert.Equal(1, MeridianDocking.Snapshot(state).QueuedShips);

        var leaving = state.Orders.First(x => x.Status == "DOCKED");
        Assert.Null(MeridianDocking.BeginDeparture(state, leaving.Id, Now.AddSeconds(1)).Error);
        Assert.Null(MeridianDocking.CompleteDeparture(state, leaving.Id, Now.AddSeconds(2)).Error);
        var assigned = MeridianDocking.GetActiveOrder(state, result.Order.ShipId)!;
        Assert.Equal(result.Order.Id, assigned.Id);
        Assert.Equal("RESERVED", assigned.Status);
        Assert.Equal(MeridianDocking.MaximumSimultaneousShips, MeridianDocking.Snapshot(state).ActiveShips);
        Assert.Equal(0, MeridianDocking.Snapshot(state).QueuedShips);
    }

    [Fact]
    public void AccountStoreRejectsVesselClaimedByAnotherCharacter()
    {
        string path = Path.Combine(Path.GetTempPath(), $"eternal-galaxy-meridian-owner-{Guid.NewGuid():N}.json");
        try
        {
            var store = new AccountStore(path, null);
            Guid account = Guid.NewGuid();
            Guid otherAccount = Guid.NewGuid();
            var character = store.Create(account, new CharacterDraft("PilotOne", false, 0, 0, 0)).Result!;
            var otherCharacter = store.Create(otherAccount, new CharacterDraft("PilotTwo", false, 0, 0, 0)).Result!;
            store.ConfigureMeridianBerth("SM-01", "SMALL_MEDIUM", ["FIGHTER"], Now);
            Guid shipId = Guid.NewGuid();
            var registered = store.RegisterMeridianShipFromTrustedSystem(
                otherAccount, otherCharacter.Id, shipId, "FIGHTER", "HELIOS_SPACE", "SPACE", Now);
            Assert.Null(registered.Error);

            var result = store.RequestMeridianDocking(account, character.Id, shipId, Guid.NewGuid(), Now);

            Assert.Equal("ship-not-owned", result.Error);
            Assert.Equal(0, store.MeridianDockingState().ActiveShips);
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }
}


    [Fact]
    public void EgoOverviewReturnsAllOwnedShipsAndOnlyTheirActiveDockingOrders()
    {
        string path = Path.Combine(Path.GetTempPath(), $"eternal-galaxy-meridian-ego-overview-{Guid.NewGuid():N}.json");
        try
        {
            var store = new AccountStore(path, null);
            Guid account = Guid.NewGuid();
            Guid otherAccount = Guid.NewGuid();
            var character = store.Create(account, new CharacterDraft("EgoOverviewPilot", false, 0, 0, 0)).Result!;
            var otherCharacter = store.Create(otherAccount, new CharacterDraft("OtherOverviewPilot", false, 0, 0, 0)).Result!;

            Guid approachingShipId = Guid.NewGuid();
            Guid idleShipId = Guid.NewGuid();
            Guid otherShipId = Guid.NewGuid();
            Assert.Null(store.RegisterMeridianShipFromTrustedSystem(
                account, character.Id, approachingShipId, "FIGHTER", "MERIDIAN_APPROACH", "SPACE", Now).Error);
            Assert.Null(store.RegisterMeridianShipFromTrustedSystem(
                account, character.Id, idleShipId, "CORVETTE", "NEW_EDEN_ORBIT", "SPACE", Now).Error);
            Assert.Null(store.RegisterMeridianShipFromTrustedSystem(
                otherAccount, otherCharacter.Id, otherShipId, "FIGHTER", "MERIDIAN_APPROACH", "SPACE", Now).Error);

            var request = store.RequestMeridianDocking(
                account, character.Id, approachingShipId, Guid.NewGuid(), Now);
            Assert.Null(request.Error);

            var overview = store.GetMeridianStationOverview(account, character.Id);
            Assert.Null(overview.Error);
            Assert.Equal(2, overview.Overview!.Ships.Length);

            var approaching = Assert.Single(overview.Overview.Ships, x => x.Ship.Id == approachingShipId);
            Assert.Equal("MERIDIAN_APPROACH", approaching.Ship.LocationId);
            Assert.Equal("RESERVED", approaching.DockingOrder!.Status);
            Assert.Equal(request.Order!.Id, approaching.DockingOrder.Id);

            var idle = Assert.Single(overview.Overview.Ships, x => x.Ship.Id == idleShipId);
            Assert.Null(idle.DockingOrder);

            var otherOverview = store.GetMeridianStationOverview(otherAccount, otherCharacter.Id);
            Assert.Null(otherOverview.Error);
            var otherOwned = Assert.Single(otherOverview.Overview!.Ships);
            Assert.Equal(otherShipId, otherOwned.Ship.Id);
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }
