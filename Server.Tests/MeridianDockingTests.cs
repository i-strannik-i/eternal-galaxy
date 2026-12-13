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
    public void BusyBerthQueuesSecondShip_AndDeparturePromotesFifoQueue()
    {
        var state = new MeridianStationState();
        MeridianDocking.ConfigureBerth(state, "SM-01", "SMALL_MEDIUM", ["FIGHTER", "CORVETTE"], Now);
        var first = MeridianDocking.Request(state, Guid.NewGuid(), Guid.NewGuid(),
            Guid.NewGuid(), "FIGHTER", Now).Order!;
        var second = MeridianDocking.Request(state, Guid.NewGuid(), Guid.NewGuid(),
            Guid.NewGuid(), "CORVETTE", Now.AddMinutes(1)).Order!;

        Assert.Equal("RESERVED", first.Status);
        Assert.Equal("QUEUED", second.Status);
        Assert.Equal(1, second.QueuePosition);

        Assert.Null(MeridianDocking.BeginApproach(state, first.Id, Now.AddMinutes(2)).Error);
        Assert.Null(MeridianDocking.CompleteDocking(state, first.Id, Now.AddMinutes(3)).Error);
        Assert.Null(MeridianDocking.BeginDeparture(state, first.Id, Now.AddMinutes(4)).Error);
        Assert.Null(MeridianDocking.CompleteDeparture(state, first.Id, Now.AddMinutes(5)).Error);

        var promoted = state.Orders.Single(x => x.Id == second.Id);
        Assert.Equal("RESERVED", promoted.Status);
        Assert.Equal("SM-01", promoted.BerthId);
        Assert.Equal("DEPARTED", state.Orders.Single(x => x.Id == first.Id).Status);
    }

    [Fact]
    public void IncompatibleClassIsRejectedInsteadOfWaitingForever()
    {
        var state = new MeridianStationState();
        MeridianDocking.ConfigureBerth(state, "L-01", "LARGE", ["CRUISER"], Now);

        var result = MeridianDocking.Request(state, Guid.NewGuid(), Guid.NewGuid(),
            Guid.NewGuid(), "DREADNOUGHT", Now);

        Assert.Equal("no-compatible-berth-configured", result.Error);
        Assert.Empty(state.Orders);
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
    public void CancelledReservationReleasesBerthAndPromotesQueue()
    {
        var state = new MeridianStationState();
        MeridianDocking.ConfigureBerth(state, "SM-01", "SMALL_MEDIUM", ["FIGHTER", "CORVETTE"], Now);
        var first = MeridianDocking.Request(state, Guid.NewGuid(), Guid.NewGuid(),
            Guid.NewGuid(), "FIGHTER", Now).Order!;
        var second = MeridianDocking.Request(state, Guid.NewGuid(), Guid.NewGuid(),
            Guid.NewGuid(), "CORVETTE", Now.AddMinutes(1)).Order!;

        Assert.Null(MeridianDocking.Cancel(state, first.Id, Now.AddMinutes(2)).Error);
        Assert.Equal("CANCELLED", state.Orders.Single(x => x.Id == first.Id).Status);
        Assert.Equal("RESERVED", state.Orders.Single(x => x.Id == second.Id).Status);
    }


    [Fact]
    public void BlockedHeavyQueueDoesNotBlockIndependentSmallShipBerth()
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
        Assert.Equal("QUEUED", secondHeavy.Status);
        Assert.Equal("RESERVED", small.Status);
        Assert.Equal("SM-01", small.BerthId);
    }

    [Fact]
    public void ReopeningAnOutOfServiceBerthPromotesWaitingShip()
    {
        var state = new MeridianStationState();
        MeridianDocking.ConfigureBerth(state, "SM-01", "SMALL_MEDIUM", ["FIGHTER"], Now, operational: false);
        var waiting = MeridianDocking.Request(state, Guid.NewGuid(), Guid.NewGuid(),
            Guid.NewGuid(), "FIGHTER", Now).Order!;
        Assert.Equal("QUEUED", waiting.Status);

        var restored = MeridianDocking.SetBerthOperational(state, "SM-01", true, Now.AddMinutes(1));

        Assert.Null(restored.Error);
        Assert.Equal("RESERVED", state.Orders.Single(x => x.Id == waiting.Id).Status);
        Assert.Equal("SM-01", state.Orders.Single(x => x.Id == waiting.Id).BerthId);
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
