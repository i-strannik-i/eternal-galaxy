using EternalGalaxy.Server;
using Xunit;

namespace EternalGalaxy.Server.Tests;

public sealed class MeridianOperationsTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 12, 13, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void NpcDispatcherAdvancesDockingAndRestoresShipLocationAfterDeparture()
    {
        string path = Path.Combine(Path.GetTempPath(), $"meridian-ops-{Guid.NewGuid():N}.json");
        try
        {
            var store = new AccountStore(path, null);
            Guid account = Guid.NewGuid();
            var character = store.Create(account,
                new CharacterDraft("MeridianOpsPilot", false, 0, 0, 0)).Result!;
            Assert.Null(store.ConfigureMeridianBerth("SM-01", "SMALL_MEDIUM", ["FIGHTER"], Now).Error);

            Guid shipId = Guid.NewGuid();
            var registered = store.RegisterMeridianShipFromTrustedSystem(
                account, character.Id, shipId, "FIGHTER", "NEW_EDEN_ORBIT", "SPACE", Now);
            Assert.Null(registered.Error);

            var request = store.RequestMeridianDocking(account, character.Id, shipId, Guid.NewGuid(), Now);
            Assert.Null(request.Error);
            Assert.Equal("RESERVED", request.Order!.Status);

            store.AdvanceWorld(Now.AddSeconds(15));
            var approaching = store.GetMeridianShipDockingOrder(account, character.Id, shipId);
            Assert.Null(approaching.Error);
            Assert.Equal("APPROACHING", approaching.Order!.Status);
            Assert.Equal(MeridianNpcOperations.TrafficDispatcherId, approaching.Order.DispatcherNpcId);
            Assert.Equal(MeridianNpcOperations.DockOperatorId, approaching.Order.DockOperatorNpcId);

            store.AdvanceWorld(Now.AddSeconds(30));
            var docked = store.GetMeridianShip(account, character.Id, shipId)!;
            Assert.Equal("STATION", docked.LocationKind);
            Assert.Equal("MERIDIAN", docked.LocationId);
            Assert.Equal("DOCKED", docked.StationPresence);

            var departure = store.RequestMeridianDeparture(account, character.Id, shipId, Now.AddSeconds(31));
            Assert.Null(departure.Error);
            Assert.Equal("DEPARTING", departure.Order!.Status);

            store.AdvanceWorld(Now.AddSeconds(45));
            var departed = store.GetMeridianShip(account, character.Id, shipId)!;
            Assert.Equal("SPACE", departed.LocationKind);
            Assert.Equal("NEW_EDEN_ORBIT", departed.LocationId);
            Assert.Equal("NONE", departed.StationPresence);
            Assert.Null(departed.ActiveDockingOrderId);
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    [Fact]
    public void PlanetToMeridianCargoUsesExistingWarehouseStockAndIdempotentRoute()
    {
        var station = new MeridianLogisticsState { StationOreWarehouseCapacity = 12 };
        var planet = new EdenLogisticsState { WorkshopWarehouseOre = 8 };
        Guid character = Guid.NewGuid();
        Guid requestId = Guid.NewGuid();
        var request = new MeridianCargoRequest(requestId, 5);

        var first = MeridianLogistics.ReserveOutbound(station, planet, character, request, Now);
        var retry = MeridianLogistics.ReserveOutbound(station, planet, character, request, Now.AddMinutes(1));

        Assert.Null(first.Error);
        Assert.Null(retry.Error);
        Assert.Equal(first.Shipment!.Id, retry.Shipment!.Id);
        Assert.Equal(3, planet.WorkshopWarehouseOre);
        Assert.Equal("RESERVED", first.Shipment.Status);

        for (int tick = 1; tick <= 4; tick++)
            MeridianLogistics.Advance(station, planet, Now.AddSeconds(tick * 15));

        var arrived = MeridianLogistics.Snapshot(station);
        Assert.Equal("AWAITING_STATION_UNLOADING", arrived.Shipments.Single().Status);
        Assert.Equal("QUEUED", arrived.CargoWorkOrders.Single().Status);
        Assert.Equal(MeridianNpcOperations.CargoDispatcherId,
            arrived.CargoWorkOrders.Single().DispatcherNpcId);

        // AccountStore uses System.Text.Json for persistence; round-trip the station ledger
        // here to verify the pending NPC cargo work order is recoverable after restart.
        string persisted = System.Text.Json.JsonSerializer.Serialize(station);
        station = System.Text.Json.JsonSerializer.Deserialize<MeridianLogisticsState>(persisted)!;
        Assert.Equal("QUEUED", MeridianLogistics.Snapshot(station).CargoWorkOrders.Single().Status);

        MeridianLogistics.Advance(station, planet, Now.AddSeconds(75));
        Assert.Equal("IN_PROGRESS", MeridianLogistics.Snapshot(station).CargoWorkOrders.Single().Status);
        MeridianLogistics.Advance(station, planet, Now.AddSeconds(90));

        var delivered = MeridianLogistics.Snapshot(station);
        Assert.Equal("DELIVERED", delivered.Shipments.Single().Status);
        Assert.Equal(MeridianLogistics.StationCargoTerminal, delivered.Shipments.Single().CurrentNode);
        Assert.Equal("COMPLETED", delivered.CargoWorkOrders.Single().Status);
        Assert.Equal(5, station.StationOreWarehouse);
    }

    [Fact]
    public void CargoHistoryIsScopedToRequestingCharacter()
    {
        var station = new MeridianLogisticsState { StationOreWarehouseCapacity = 20 };
        var planet = new EdenLogisticsState { WorkshopWarehouseOre = 10 };
        Guid firstCharacter = Guid.NewGuid();
        Guid secondCharacter = Guid.NewGuid();
        Assert.Null(MeridianLogistics.ReserveOutbound(station, planet, firstCharacter,
            new MeridianCargoRequest(Guid.NewGuid(), 2), Now).Error);
        Assert.Null(MeridianLogistics.ReserveOutbound(station, planet, secondCharacter,
            new MeridianCargoRequest(Guid.NewGuid(), 3), Now).Error);
        for (int tick = 1; tick <= 6; tick++)
            MeridianLogistics.Advance(station, planet, Now.AddSeconds(tick * 15));

        var firstView = MeridianLogistics.Snapshot(station, firstCharacter);
        var secondView = MeridianLogistics.Snapshot(station, secondCharacter);

        Assert.Single(firstView.Shipments);
        Assert.Single(secondView.Shipments);
        Assert.NotEqual(firstView.Shipments.Single().Id, secondView.Shipments.Single().Id);
        Assert.Single(firstView.CargoWorkOrders);
        Assert.Single(secondView.CargoWorkOrders);
        Assert.NotEqual(firstView.CargoWorkOrders.Single().Id, secondView.CargoWorkOrders.Single().Id);
    }

    [Fact]
    public void CargoWaitsAtMeridianUntilWarehouseCapacityIsConfigured()
    {
        var station = new MeridianLogisticsState();
        var planet = new EdenLogisticsState { WorkshopWarehouseOre = 2 };
        var result = MeridianLogistics.ReserveOutbound(station, planet, Guid.NewGuid(),
            new MeridianCargoRequest(Guid.NewGuid(), 2), Now);
        Assert.Null(result.Error);

        for (int tick = 1; tick <= 4; tick++)
            MeridianLogistics.Advance(station, planet, Now.AddSeconds(tick * 15));

        Assert.Equal("ARRIVED_AWAITING_STATION_CAPACITY",
            MeridianLogistics.Snapshot(station).Shipments.Single().Status);
        Assert.Equal(0, station.StationOreWarehouse);

        Assert.True(MeridianLogistics.ConfigureStationWarehouse(station, 10));
        MeridianLogistics.Advance(station, planet, Now.AddSeconds(75));
        Assert.Equal("AWAITING_STATION_UNLOADING", MeridianLogistics.Snapshot(station).Shipments.Single().Status);
        MeridianLogistics.Advance(station, planet, Now.AddSeconds(90));
        Assert.Equal("IN_PROGRESS", MeridianLogistics.Snapshot(station).CargoWorkOrders.Single().Status);
        MeridianLogistics.Advance(station, planet, Now.AddSeconds(105));
        Assert.Equal("DELIVERED", MeridianLogistics.Snapshot(station).Shipments.Single().Status);
        Assert.Equal("COMPLETED", MeridianLogistics.Snapshot(station).CargoWorkOrders.Single().Status);
        Assert.Equal(2, station.StationOreWarehouse);
    }

    [Fact]
    public void MeridianWarehouseConfigurationPersistsAcrossAccountStoreRestart()
    {
        string path = Path.Combine(Path.GetTempPath(), $"meridian-logistics-{Guid.NewGuid():N}.json");
        try
        {
            var store = new AccountStore(path, null);
            Guid account = Guid.NewGuid();
            var character = store.Create(account,
                new CharacterDraft("MeridianLogisticsPilot", false, 0, 0, 0)).Result!;
            Assert.True(store.ConfigureMeridianWarehouse(20));

            var restarted = new AccountStore(path, null);
            var snapshot = restarted.GetMeridianLogistics(account, character.Id);
            Assert.Null(snapshot.Error);
            Assert.Equal(20, snapshot.State!.StationOreWarehouseCapacity);
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    [Fact]
    public void MeridianToPlanetCargoUsesOnlyExistingStationInventory()
    {
        var station = new MeridianLogisticsState
        {
            StationOreWarehouse = 7,
            StationOreWarehouseCapacity = 10
        };
        var planet = new EdenLogisticsState { WorkshopWarehouseOre = 1 };
        var request = new MeridianCargoRequest(Guid.NewGuid(), 4);
        var reserved = MeridianLogistics.ReserveInbound(station, planet, Guid.NewGuid(), request, Now);

        Assert.Null(reserved.Error);
        Assert.Equal(3, station.StationOreWarehouse);
        Assert.Equal("AWAITING_STATION_LOADING", reserved.Shipment!.Status);
        Assert.Single(MeridianLogistics.Snapshot(station).CargoWorkOrders);
        for (int tick = 1; tick <= 6; tick++)
            MeridianLogistics.Advance(station, planet, Now.AddSeconds(tick * 15));

        var completed = MeridianLogistics.Snapshot(station);
        Assert.Equal(5, planet.WorkshopWarehouseOre);
        Assert.Equal("DELIVERED", completed.Shipments.Single().Status);
        Assert.Equal("LOAD", completed.CargoWorkOrders.Single().Operation);
        Assert.Equal("COMPLETED", completed.CargoWorkOrders.Single().Status);
    }

    [Fact]
    public void NpcOwnedVesselAutonomouslyRequestsBerthAndCompletesRoundTrip()
    {
        string path = Path.Combine(Path.GetTempPath(), $"meridian-npc-fleet-{Guid.NewGuid():N}.json");
        try
        {
            var store = new AccountStore(path, null);
            Assert.Null(store.ConfigureMeridianBerth("NPC-SM-01", "SMALL_MEDIUM", ["FIGHTER"], Now).Error);
            Guid shipId = Guid.NewGuid();
            var provisioned = store.ProvisionMeridianNpcVesselFromTrustedSystem(
                MeridianNpcOperations.OrbitalFreightCarrierId, shipId, "FIGHTER",
                "HELIOS_ORBIT", "ROUND_TRIP", Now);
            Assert.Null(provisioned.Error);
            Assert.Equal(shipId, provisioned.ShipId);

            store.AdvanceWorld(Now.AddSeconds(15));
            var reserved = store.GetMeridianNpcVesselFromTrustedSystem(shipId)!;
            Assert.Equal("DOCKING", reserved.MissionState);
            Assert.Equal("RESERVED", reserved.StationPresence);

            // Recreate the store to verify the NPC vessel, mission and berth reservation survive restart.
            store = new AccountStore(path, null);
            var restored = store.GetMeridianNpcVesselFromTrustedSystem(shipId)!;
            Assert.Equal("DOCKING", restored.MissionState);
            Assert.Equal("RESERVED", restored.StationPresence);

            store.AdvanceWorld(Now.AddSeconds(30));
            var approaching = store.GetMeridianNpcVesselFromTrustedSystem(shipId)!;
            Assert.Equal("DOCKING", approaching.MissionState);
            Assert.Equal("APPROACHING", approaching.StationPresence);

            store.AdvanceWorld(Now.AddSeconds(45));
            var docked = store.GetMeridianNpcVesselFromTrustedSystem(shipId)!;
            Assert.Equal("STATION", docked.LocationKind);
            Assert.Equal("MERIDIAN", docked.LocationId);
            Assert.Equal("SERVICE_HANDOFF", docked.MissionState);

            store.AdvanceWorld(Now.AddSeconds(60));
            Assert.Equal("WAITING_FOR_SERVICES",
                store.GetMeridianNpcVesselFromTrustedSystem(shipId)!.MissionState);
            var work = store.MeridianStationServicesFromTrustedSystem().WorkOrders.Single();
            Assert.Equal("QUEUED", work.Status);
            Assert.Equal(MeridianNpcOperations.TechnicalServiceId, work.TechnicalServiceNpcId);
            Assert.Equal(MeridianNpcOperations.SecurityServiceId, work.SecurityServiceNpcId);

            store.AdvanceWorld(Now.AddSeconds(75));
            Assert.Equal("TECHNICAL_INSPECTION",
                store.MeridianStationServicesFromTrustedSystem().WorkOrders.Single().Status);

            // Service work order and its assigned NPC roles must survive a process restart.
            store = new AccountStore(path, null);
            Assert.Equal("TECHNICAL_INSPECTION",
                store.MeridianStationServicesFromTrustedSystem().WorkOrders.Single().Status);

            store.AdvanceWorld(Now.AddSeconds(90));
            Assert.Equal("SECURITY_CLEARANCE",
                store.MeridianStationServicesFromTrustedSystem().WorkOrders.Single().Status);
            Assert.Equal("WAITING_FOR_SERVICES",
                store.GetMeridianNpcVesselFromTrustedSystem(shipId)!.MissionState);

            store.AdvanceWorld(Now.AddSeconds(105));
            Assert.Equal("READY_FOR_DEPARTURE",
                store.MeridianStationServicesFromTrustedSystem().WorkOrders.Single().Status);
            Assert.Equal("DEPARTURE_REQUESTED",
                store.GetMeridianNpcVesselFromTrustedSystem(shipId)!.MissionState);

            store.AdvanceWorld(Now.AddSeconds(120));
            Assert.Equal("DEPARTING", store.GetMeridianNpcVesselFromTrustedSystem(shipId)!.MissionState);
            store.AdvanceWorld(Now.AddSeconds(135));

            var completed = store.GetMeridianNpcVesselFromTrustedSystem(shipId)!;
            Assert.Equal("COMPLETE", completed.MissionState);
            Assert.Equal("SPACE", completed.LocationKind);
            Assert.Equal("HELIOS_ORBIT", completed.LocationId);
            Assert.Equal("NONE", completed.StationPresence);
            Assert.Null(completed.ActiveDockingOrderId);
            Assert.Equal("AVAILABLE", store.MeridianDockingState().Berths.Single().Status);
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    [Fact]
    public void PlayerEgoCannotListOrCommandNpcOwnedVessel()
    {
        string path = Path.Combine(Path.GetTempPath(), $"meridian-npc-owner-{Guid.NewGuid():N}.json");
        try
        {
            var store = new AccountStore(path, null);
            Guid account = Guid.NewGuid();
            var character = store.Create(account,
                new CharacterDraft("NpcOwnerGuard", false, 0, 0, 0)).Result!;
            Guid npcShipId = Guid.NewGuid();
            Assert.Null(store.ProvisionMeridianNpcVesselFromTrustedSystem(
                MeridianNpcOperations.OrbitalFreightCarrierId, npcShipId, "FIGHTER",
                "HELIOS_ORBIT", "ROUND_TRIP", Now).Error);

            Assert.Null(store.GetMeridianShip(account, character.Id, npcShipId));
            Assert.Empty(store.ListMeridianShips(account, character.Id));
            Assert.Equal("ship-not-owned",
                store.RequestMeridianDocking(account, character.Id, npcShipId, Guid.NewGuid(), Now).Error);
            Assert.Equal("ship-not-owned",
                store.RequestMeridianDeparture(account, character.Id, npcShipId, Now).Error);
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    [Fact]
    public void NpcAndPlayerVesselsShareCapacityWithoutReusingAnOccupiedBerth()
    {
        string path = Path.Combine(Path.GetTempPath(), $"meridian-shared-berth-{Guid.NewGuid():N}.json");
        try
        {
            var store = new AccountStore(path, null);
            Guid account = Guid.NewGuid();
            var character = store.Create(account,
                new CharacterDraft("SharedBerthPilot", false, 0, 0, 0)).Result!;
            Assert.Null(store.ConfigureMeridianBerth("SHARED-SM-01", "SMALL_MEDIUM", ["FIGHTER"], Now).Error);

            Guid npcShipId = Guid.NewGuid();
            Assert.Null(store.ProvisionMeridianNpcVesselFromTrustedSystem(
                MeridianNpcOperations.OrbitalFreightCarrierId, npcShipId, "FIGHTER",
                "HELIOS_ORBIT", "ROUND_TRIP", Now).Error);
            store.AdvanceWorld(Now.AddSeconds(15));

            Guid playerShipId = Guid.NewGuid();
            Assert.Null(store.RegisterMeridianShipFromTrustedSystem(account, character.Id,
                playerShipId, "FIGHTER", "NEW_EDEN_ORBIT", "SPACE", Now).Error);
            var playerRequest = store.RequestMeridianDocking(account, character.Id,
                playerShipId, Guid.NewGuid(), Now.AddSeconds(16));

            Assert.Null(playerRequest.Error);
            Assert.Equal("RESERVED", playerRequest.Order!.Status);
            var station = store.MeridianDockingState();
            var npcBerth = Assert.Single(station.Berths, berth => berth.Id == "SHARED-SM-01");
            var playerBerth = Assert.Single(station.Berths, berth => berth.Id == playerRequest.Order.BerthId);
            Assert.NotNull(npcBerth.DockingOrderId);
            Assert.Equal(playerRequest.Order.Id, playerBerth.DockingOrderId);
            Assert.StartsWith("VIRTUAL-", playerBerth.Id);
            Assert.Equal(0, station.QueuedShips);
            Assert.Equal(2, station.ActiveShips);
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    [Fact]
    public void NpcVesselProvisioningRejectsUnknownOwnerAndPersistsAcrossRestart()
    {
        string path = Path.Combine(Path.GetTempPath(), $"meridian-npc-persist-{Guid.NewGuid():N}.json");
        try
        {
            var store = new AccountStore(path, null);
            Assert.Equal("unknown-npc-owner", store.ProvisionMeridianNpcVesselFromTrustedSystem(
                "NPC-UNREGISTERED-999", Guid.NewGuid(), "FIGHTER",
                "HELIOS_ORBIT", "ROUND_TRIP", Now).Error);

            Guid shipId = Guid.NewGuid();
            Assert.Null(store.ProvisionMeridianNpcVesselFromTrustedSystem(
                MeridianNpcOperations.OrbitalFreightCarrierId, shipId, "KBT",
                "HELIOS_ORBIT", "ROUND_TRIP", Now).Error);
            var restarted = new AccountStore(path, null);
            var vessel = restarted.GetMeridianNpcVesselFromTrustedSystem(shipId)!;
            Assert.Equal(MeridianNpcOperations.OrbitalFreightCarrierId, vessel.OwnerNpcId);
            Assert.Equal("KBT", vessel.ClassId);
            Assert.Equal("ARRIVAL_REQUESTED", vessel.MissionState);
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    [Fact]
    public void PlayerEgoCanRequestAndTrackDockedShipInspectionWithoutAutomaticUndocking()
    {
        string path = Path.Combine(Path.GetTempPath(), $"meridian-player-inspection-{Guid.NewGuid():N}.json");
        try
        {
            var store = new AccountStore(path, null);
            Guid account = Guid.NewGuid();
            var character = store.Create(account,
                new CharacterDraft("InspectionPilot", false, 0, 0, 0)).Result!;
            Guid shipId = Guid.NewGuid();
            Assert.Null(store.ConfigureMeridianBerth("PLAYER-SM-01", "SMALL_MEDIUM", ["FIGHTER"], Now).Error);
            Assert.Null(store.RegisterMeridianShipFromTrustedSystem(account, character.Id,
                shipId, "FIGHTER", "HELIOS_ORBIT", "SPACE", Now).Error);
            Assert.Null(store.RequestMeridianDocking(account, character.Id, shipId,
                Guid.NewGuid(), Now).Error);

            store.AdvanceWorld(Now.AddSeconds(15));
            store.AdvanceWorld(Now.AddSeconds(30));
            var requestId = Guid.NewGuid();
            var requested = store.RequestMeridianInspection(account, character.Id, shipId, requestId,
                Now.AddSeconds(31));
            Assert.Null(requested.Error);
            Assert.Equal("QUEUED", requested.WorkOrder!.Status);

            var retry = store.RequestMeridianInspection(account, character.Id, shipId, requestId,
                Now.AddSeconds(32));
            Assert.Null(retry.Error);
            Assert.Equal(requested.WorkOrder.Id, retry.WorkOrder!.Id);

            var visible = store.GetMeridianShipServices(account, character.Id, shipId);
            Assert.Null(visible.Error);
            Assert.Single(visible.State!.WorkOrders);
            Assert.Equal("station-service-incomplete",
                store.RequestMeridianDeparture(account, character.Id, shipId, Now.AddSeconds(34)).Error);

            Guid otherAccount = Guid.NewGuid();
            var otherCharacter = store.Create(otherAccount,
                new CharacterDraft("OtherInspectionPilot", false, 0, 0, 0)).Result!;
            Assert.Equal("ship-not-owned",
                store.RequestMeridianInspection(otherAccount, otherCharacter.Id, shipId,
                    Guid.NewGuid(), Now.AddSeconds(33)).Error);
            Assert.Equal("ship-not-owned",
                store.GetMeridianShipServices(otherAccount, otherCharacter.Id, shipId).Error);

            store.AdvanceWorld(Now.AddSeconds(45));
            Assert.Equal("TECHNICAL_INSPECTION",
                store.GetMeridianShipServices(account, character.Id, shipId).State!.WorkOrders.Single().Status);
            store.AdvanceWorld(Now.AddSeconds(60));
            Assert.Equal("SECURITY_CLEARANCE",
                store.GetMeridianShipServices(account, character.Id, shipId).State!.WorkOrders.Single().Status);
            store.AdvanceWorld(Now.AddSeconds(75));
            Assert.Equal("READY_FOR_DEPARTURE",
                store.GetMeridianShipServices(account, character.Id, shipId).State!.WorkOrders.Single().Status);
            Assert.Equal("DOCKED", store.GetMeridianShipDockingOrder(account, character.Id, shipId).Order!.Status);

            var departure = store.RequestMeridianDeparture(account, character.Id, shipId, Now.AddSeconds(76));
            Assert.Null(departure.Error);
            Assert.Equal("DEPARTING", departure.Order!.Status);
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }
    [Fact]
    public void EgoStationOverviewIsAtomicAndScopedToTheRequestedCharacter()
    {
        string path = Path.Combine(Path.GetTempPath(), $"meridian-overview-{Guid.NewGuid():N}.json");
        try
        {
            var store = new AccountStore(path, null);
            Guid account = Guid.NewGuid();
            var character = store.Create(account,
                new CharacterDraft("MeridianOverviewPilot", false, 0, 0, 0)).Result!;
            var otherCharacter = store.Create(account,
                new CharacterDraft("MeridianOverviewOther", false, 0, 0, 0)).Result!;
            Assert.Null(store.ConfigureMeridianBerth("SM-OVERVIEW-01", "SMALL_MEDIUM",
                ["FIGHTER"], Now).Error);
            store.InitializeMeridianAcquisitionNavigation(new()
            {
                NavigationRoutes =
                [
                    new MeridianNavigationRouteOptions
                    {
                        RouteId = "OVERVIEW-NE-MERIDIAN", FromLocationId = "NEW_EDEN_ORBIT",
                        ToLocationId = "MERIDIAN", TravelTicks = 4
                    }
                ]
            });

            Guid shipId = Guid.NewGuid();
            Assert.Null(store.RegisterMeridianShipFromTrustedSystem(
                account, character.Id, shipId, "FIGHTER", "NEW_EDEN_ORBIT", "SPACE", Now).Error);
            Assert.Null(store.RequestMeridianDocking(
                account, character.Id, shipId, Guid.NewGuid(), Now).Error);

            Guid navigationShipId = Guid.NewGuid();
            Assert.Null(store.RegisterMeridianShipFromTrustedSystem(
                account, character.Id, navigationShipId, "CRUISER", "NEW_EDEN_ORBIT", "SPACE", Now).Error);
            Assert.Null(store.RequestMeridianNavigation(account, character.Id, navigationShipId,
                new MeridianNavigationRequest(Guid.NewGuid(), "MERIDIAN"), Now).Error);

            var overview = store.GetMeridianStationOverview(account, character.Id);
            Assert.Null(overview.Error);
            Assert.NotNull(overview.Overview);
            Assert.Equal(2, overview.Overview!.Ships.Count);
            var ship = overview.Overview.Ships.Single(x => x.Ship.Id == shipId);
            Assert.Equal("RESERVED", ship.DockingOrder!.Status);
            Assert.Null(ship.NavigationOrder);
            Assert.Empty(ship.Services.WorkOrders);
            var navigatingShip = overview.Overview.Ships.Single(x => x.Ship.Id == navigationShipId);
            Assert.Equal("IN_TRANSIT", navigatingShip.NavigationOrder!.Status);
            Assert.Equal("MERIDIAN", navigatingShip.NavigationOrder.DestinationLocationId);
            Assert.Empty(overview.Overview.Logistics.Shipments);

            var other = store.GetMeridianStationOverview(account, otherCharacter.Id);
            Assert.Null(other.Error);
            Assert.Empty(other.Overview!.Ships);

            var unknown = store.GetMeridianStationOverview(Guid.NewGuid(), character.Id);
            Assert.Equal("character-not-found", unknown.Error);
            Assert.Null(unknown.Overview);
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

}
