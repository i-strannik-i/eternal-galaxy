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

        var delivered = MeridianLogistics.Snapshot(station).Shipments.Single();
        Assert.Equal("DELIVERED", delivered.Status);
        Assert.Equal(MeridianLogistics.StationCargoTerminal, delivered.CurrentNode);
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

        var firstView = MeridianLogistics.Snapshot(station, firstCharacter);
        var secondView = MeridianLogistics.Snapshot(station, secondCharacter);

        Assert.Single(firstView.Shipments);
        Assert.Single(secondView.Shipments);
        Assert.NotEqual(firstView.Shipments.Single().Id, secondView.Shipments.Single().Id);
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
        MeridianLogistics.Advance(station, planet, Now.AddSeconds(60));
        Assert.Equal("DELIVERED", MeridianLogistics.Snapshot(station).Shipments.Single().Status);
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
        for (int tick = 1; tick <= 4; tick++)
            MeridianLogistics.Advance(station, planet, Now.AddSeconds(tick * 15));

        Assert.Equal(5, planet.WorkshopWarehouseOre);
        Assert.Equal("DELIVERED", MeridianLogistics.Snapshot(station).Shipments.Single().Status);
    }
}
