using EternalGalaxy.Server;
using Xunit;

namespace EternalGalaxy.Server.Tests;

public sealed class ResourceLedgerLegacyAdapterTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 14, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void EconomyMarketOperationsProjectAndCommitLegacyBalancesToLedger()
    {
        var data = new AccountStore.StoreData();
        Guid characterId = Guid.NewGuid();
        var citizen = new EdenCitizen { Ore = 3, Alloy = 1 };
        data.EdenCitizens[characterId] = citizen;
        data.EdenDistrict.OreStock = 12;
        data.EdenDistrict.AlloyStock = 6;

        var migration = ResourceLedgerMigration.Apply(data, true, true, Now);
        Assert.True(migration.Applied);

        var before = ResourceLedgerLegacyAdapter.ProjectEconomy(data, characterId, citizen);
        Assert.Equal(3, citizen.Ore);
        Assert.Equal(1, citizen.Alloy);
        Assert.Equal(12, data.EdenDistrict.OreStock);

        Assert.Null(NewEdenEconomy.Apply(data.EdenDistrict, citizen,
            new EdenOrder("market", "buy-ore", Price: 11)));

        Assert.Null(ResourceLedgerLegacyAdapter.CommitEconomy(data, characterId, before, citizen, Now));

        Assert.Equal(4m, ResourceLedger.Available(data.ResourceLedger, "LEGACY_ORE_MIX",
            "CHARACTER", characterId.ToString("N"), "NEW_EDEN_CITIZEN_CARGO"));
        Assert.Equal(11m, ResourceLedger.Available(data.ResourceLedger, "LEGACY_ORE_MIX",
            "DISTRICT", "NEW_EDEN_DISTRICT_01", "NEW_EDEN_MARKET"));
        Assert.Equal(0, citizen.Ore);
        Assert.Equal(0, citizen.Alloy);
        Assert.Equal(0, data.EdenDistrict.OreStock);
        Assert.Equal(0, data.EdenDistrict.AlloyStock);

        var afterPurchase = ResourceLedgerLegacyAdapter.ProjectEconomy(data, characterId, citizen);
        Assert.Null(NewEdenEconomy.Apply(data.EdenDistrict, citizen,
            new EdenOrder("market", "sell-ore", Price: 7)));
        Assert.Null(ResourceLedgerLegacyAdapter.CommitEconomy(data, characterId, afterPurchase, citizen, Now.AddMinutes(1)));
        Assert.Equal(3m, ResourceLedger.Available(data.ResourceLedger, "LEGACY_ORE_MIX",
            "CHARACTER", characterId.ToString("N"), "NEW_EDEN_CITIZEN_CARGO"));
        Assert.Equal(12m, ResourceLedger.Available(data.ResourceLedger, "LEGACY_ORE_MIX",
            "DISTRICT", "NEW_EDEN_DISTRICT_01", "NEW_EDEN_MARKET"));
        Assert.Null(ResourceLedger.ValidateInvariants(data.ResourceLedger));
    }

    [Fact]
    public void FailedEconomyActionDoesNotChangeLedgerBalances()
    {
        var data = new AccountStore.StoreData();
        Guid characterId = Guid.NewGuid();
        var citizen = new EdenCitizen { Credits = 0, Ore = 1 };
        data.EdenCitizens[characterId] = citizen;
        data.EdenDistrict.OreStock = 12;
        Assert.True(ResourceLedgerMigration.Apply(data, true, true, Now).Applied);

        var before = ResourceLedgerLegacyAdapter.ProjectEconomy(data, characterId, citizen);
        string? error = NewEdenEconomy.Apply(data.EdenDistrict, citizen,
            new EdenOrder("market", "buy-ore", Price: 11));
        Assert.Equal("insufficient-credits", error);

        decimal totalBefore = data.ResourceLedger.Balances.Values.Sum(x => x.Quantity);
        Assert.Null(ResourceLedgerLegacyAdapter.CommitEconomy(data, characterId, before, citizen, Now));
        Assert.Equal(totalBefore, data.ResourceLedger.Balances.Values.Sum(x => x.Quantity));
        Assert.Equal(1m, ResourceLedger.Available(data.ResourceLedger, "LEGACY_ORE_MIX",
            "CHARACTER", characterId.ToString("N"), "NEW_EDEN_CITIZEN_CARGO"));
    }

    [Fact]
    public void AdapterRejectsOverspendingWithoutPartiallyReplacingLedger()
    {
        var data = new AccountStore.StoreData();
        Guid characterId = Guid.NewGuid();
        var citizen = new EdenCitizen { Ore = 2 };
        data.EdenCitizens[characterId] = citizen;
        Assert.True(ResourceLedgerMigration.Apply(data, true, true, Now).Applied);

        var before = ResourceLedgerLegacyAdapter.ProjectEconomy(data, characterId, citizen);
        citizen.Ore = 3; // First delta is valid and changes only the detached candidate.
        data.EdenDistrict.OreStock = 11; // Second delta attempts to consume one unit.
        data.ResourceLedger.Balances.Remove(ResourceLedgerState.Key("LEGACY_ORE_MIX",
            "DISTRICT", "NEW_EDEN_DISTRICT_01", "NEW_EDEN_MARKET"));
        var ledgerBefore = data.ResourceLedger;
        string? error = ResourceLedgerLegacyAdapter.CommitEconomy(data, characterId, before, citizen, Now);

        Assert.Equal("insufficient-resource", error);
        Assert.Same(ledgerBefore, data.ResourceLedger);
        Assert.Equal(2m, ResourceLedger.Available(data.ResourceLedger, "LEGACY_ORE_MIX",
            "CHARACTER", characterId.ToString("N"), "NEW_EDEN_CITIZEN_CARGO"));
    }

    [Fact]
    public void LogisticsReadProjectsQuarryAndWarehouseBalancesWithoutMutatingLedger()
    {
        var data = new AccountStore.StoreData();
        data.EdenLogistics.QuarryBufferOre = 5;
        data.EdenLogistics.WorkshopWarehouseOre = 7;
        Assert.True(ResourceLedgerMigration.Apply(data, true, true, Now).Applied);
        int balanceCount = data.ResourceLedger.Balances.Count;
        long revision = data.ResourceLedger.Revision;

        var projection = ResourceLedgerLegacyAdapter.ProjectLogistics(data);

        Assert.Equal(5, projection.QuarryBufferOre);
        Assert.Equal(7, projection.WorkshopWarehouseOre);
        Assert.Equal(5, data.EdenLogistics.QuarryBufferOre);
        Assert.Equal(7, data.EdenLogistics.WorkshopWarehouseOre);
        Assert.Equal(balanceCount, data.ResourceLedger.Balances.Count);
        Assert.Equal(revision, data.ResourceLedger.Revision);
    }


    [Fact]
    public void MigratedCargoReservationMovesBufferIntoCharacterBatchExactlyOnce()
    {
        var data = new AccountStore.StoreData();
        data.EdenLogistics.QuarryBufferOre = 5;
        Guid characterId = Guid.NewGuid();
        Assert.True(ResourceLedgerMigration.Apply(data, true, true, Now).Applied);
        ResourceLedgerLegacyAdapter.ProjectLogistics(data);

        var request = new EdenCargoLoadRequest(Guid.NewGuid(), 3);
        var first = NewEdenLogistics.ReserveCargo(data.EdenLogistics, characterId, request, Now);
        Assert.Null(first.Error);
        EdenCargoBatch batch = data.EdenLogistics.CargoBatches.Single();
        Assert.Null(ResourceLedgerLegacyAdapter.CommitCargoReservation(data, batch, Now));

        decimal afterFirst = data.ResourceLedger.Balances.Values.Sum(x => x.Quantity);
        Assert.Equal(2m, ResourceLedger.Available(data.ResourceLedger, "LEGACY_ORE_MIX",
            "LOGISTICS", "NEW_EDEN_LOGISTICS", "NEW_EDEN_QUARRY_BUFFER"));
        Assert.Equal(3m, ResourceLedger.Available(data.ResourceLedger, "LEGACY_ORE_MIX",
            "CHARACTER", characterId.ToString("N"), "NEW_EDEN_CARGO_READY"));
        Assert.True(batch.LedgerManaged);

        var retry = NewEdenLogistics.ReserveCargo(data.EdenLogistics, characterId, request, Now.AddMinutes(1));
        Assert.Null(retry.Error);
        Assert.Null(ResourceLedgerLegacyAdapter.CommitCargoReservation(data, batch, Now.AddMinutes(1)));
        Assert.Equal(afterFirst, data.ResourceLedger.Balances.Values.Sum(x => x.Quantity));
        Assert.Equal(2m, ResourceLedger.Available(data.ResourceLedger, "LEGACY_ORE_MIX",
            "LOGISTICS", "NEW_EDEN_LOGISTICS", "NEW_EDEN_QUARRY_BUFFER"));
        Assert.Equal(3m, ResourceLedger.Available(data.ResourceLedger, "LEGACY_ORE_MIX",
            "CHARACTER", characterId.ToString("N"), "NEW_EDEN_CARGO_READY"));
        Assert.Null(ResourceLedger.ValidateInvariants(data.ResourceLedger));
    }


    [Fact]
    public void CargoAcceptanceAndWorkshopReceiptMoveLedgerBalancesWithoutDuplication()
    {
        var data = new AccountStore.StoreData();
        data.EdenLogistics.QuarryBufferOre = 4;
        Guid characterId = Guid.NewGuid();
        Assert.True(ResourceLedgerMigration.Apply(data, true, true, Now).Applied);
        ResourceLedgerLegacyAdapter.ProjectLogistics(data);

        var request = new EdenCargoLoadRequest(Guid.NewGuid(), 4);
        Assert.Null(NewEdenLogistics.ReserveCargo(data.EdenLogistics, characterId, request, Now).Error);
        EdenCargoBatch batch = data.EdenLogistics.CargoBatches.Single();
        Assert.Null(ResourceLedgerLegacyAdapter.CommitCargoReservation(data, batch, Now));
        decimal totalBefore = data.ResourceLedger.Balances.Values.Sum(x => x.Quantity);

        var beforeAcceptance = ResourceLedgerLegacyAdapter.CaptureCargoTransport(data.EdenLogistics);
        batch.Status = "ACCEPTED"; // Models a transport tick which reaches delivery and warehouse receipt.
        batch.AcceptedAt = Now;
        Assert.Null(ResourceLedgerLegacyAdapter.CommitTransportTransitions(data, beforeAcceptance, Now));

        Assert.Equal(4m, ResourceLedger.Available(data.ResourceLedger, "LEGACY_ORE_MIX",
            "LOGISTICS", "NEW_EDEN_LOGISTICS", "NEW_EDEN_WORKSHOP_WAREHOUSE"));
        Assert.Equal(0m, ResourceLedger.Available(data.ResourceLedger, "LEGACY_ORE_MIX",
            "CHARACTER", characterId.ToString("N"), "NEW_EDEN_CARGO_READY"));
        Assert.Equal(totalBefore, data.ResourceLedger.Balances.Values.Sum(x => x.Quantity));

        var beforeWorkshop = ResourceLedgerLegacyAdapter.CaptureCargoTransport(data.EdenLogistics);
        batch.TransferredToWorkshop = 2;
        Assert.Null(ResourceLedgerLegacyAdapter.CommitTransportTransitions(data, beforeWorkshop, Now.AddMinutes(2)));

        Assert.Equal(2m, ResourceLedger.Available(data.ResourceLedger, "LEGACY_ORE_MIX",
            "LOGISTICS", "NEW_EDEN_LOGISTICS", "NEW_EDEN_WORKSHOP_WAREHOUSE"));
        Assert.Equal(2m, ResourceLedger.Available(data.ResourceLedger, "LEGACY_ORE_MIX",
            "WORKSHOP", "NEW_EDEN_DISTRICT_01", "NEW_EDEN_WORKSHOP_INPUT"));
        Assert.Equal(totalBefore, data.ResourceLedger.Balances.Values.Sum(x => x.Quantity));
        Assert.Equal(2, data.EdenDistrict.WorkshopInputOre);
        Assert.Null(ResourceLedger.ValidateInvariants(data.ResourceLedger));
    }

    [Fact]
    public void QuarryProductionIsCreditedToLedgerExactlyOncePerWorldTick()
    {
        var data = new AccountStore.StoreData();
        Assert.True(ResourceLedgerMigration.Apply(data, true, true, Now).Applied);
        long minedBefore = data.EdenLogistics.RomanUnitsMined;
        data.EdenLogistics.RomanUnitsMined += 2;
        data.EdenLogistics.RomanMiningTick = 42;

        Assert.Null(ResourceLedgerLegacyAdapter.CommitQuarryProduction(data, minedBefore, Now));
        decimal totalAfterFirst = data.ResourceLedger.Balances.Values.Sum(x => x.Quantity);
        Assert.Equal(2m, ResourceLedger.Available(data.ResourceLedger, "LEGACY_ORE_MIX",
            "LOGISTICS", "NEW_EDEN_LOGISTICS", "NEW_EDEN_QUARRY_BUFFER"));

        Assert.Null(ResourceLedgerLegacyAdapter.CommitQuarryProduction(data, minedBefore, Now.AddMinutes(1)));
        Assert.Equal(totalAfterFirst, data.ResourceLedger.Balances.Values.Sum(x => x.Quantity));
        Assert.Null(ResourceLedger.ValidateInvariants(data.ResourceLedger));
    }


    [Fact]
    public void CargoCarrierTransitionsMoveTheSameBatchBalanceBetweenLocations()
    {
        var data = new AccountStore.StoreData();
        data.EdenDistrict.OreStock = 0;
        data.EdenDistrict.AlloyStock = 0;
        data.EdenLogistics.QuarryBufferOre = 3;
        Guid characterId = Guid.NewGuid();
        Assert.True(ResourceLedgerMigration.Apply(data, true, true, Now).Applied);
        ResourceLedgerLegacyAdapter.ProjectLogistics(data);
        var request = new EdenCargoLoadRequest(Guid.NewGuid(), 3);
        Assert.Null(NewEdenLogistics.ReserveCargo(data.EdenLogistics, characterId, request, Now).Error);
        EdenCargoBatch batch = data.EdenLogistics.CargoBatches.Single();
        Assert.Null(ResourceLedgerLegacyAdapter.CommitCargoReservation(data, batch, Now));

        string[] statuses = ["ASSIGNED_TO_CARRIER", "LOADED", "IN_TRANSIT", "DELIVERED"];
        string[] locations = ["NEW_EDEN_CARGO_ASSIGNED", "NEW_EDEN_CARGO_CARRIER",
            "NEW_EDEN_CARGO_TRANSIT", "NEW_EDEN_CARGO_DELIVERY"];
        for (int i = 0; i < statuses.Length; i++)
        {
            var before = ResourceLedgerLegacyAdapter.CaptureCargoTransport(data.EdenLogistics);
            batch.Status = statuses[i];
            Assert.Null(ResourceLedgerLegacyAdapter.CommitTransportTransitions(data, before, Now.AddMinutes(i + 1)));
            Assert.Equal(3m, ResourceLedger.Available(data.ResourceLedger, "LEGACY_ORE_MIX",
                "CHARACTER", characterId.ToString("N"), locations[i]));
            Assert.Equal(3m, data.ResourceLedger.Balances.Values.Sum(x => x.Quantity));
        }
        Assert.Null(ResourceLedger.ValidateInvariants(data.ResourceLedger));
    }


    [Fact]
    public void MigrationPreservesMeridianWarehouseAndInFlightShipments()
    {
        var data = new AccountStore.StoreData();
        data.EdenDistrict.OreStock = 0;
        data.EdenDistrict.AlloyStock = 0;
        data.MeridianCargo.StationOreWarehouse = 7;
        data.EdenLogistics.WorkshopWarehouseOre = 2;
        Guid outboundCharacter = Guid.NewGuid();
        Guid inboundCharacter = Guid.NewGuid();
        data.MeridianCargo.Shipments.Add(new MeridianCargoShipment
        {
            Id = Guid.NewGuid(), RequestId = Guid.NewGuid(), CharacterId = outboundCharacter,
            Direction = "PLANET_TO_STATION", Quantity = 3, Status = "IN_TRANSIT", RouteLeg = 2
        });
        data.MeridianCargo.Shipments.Add(new MeridianCargoShipment
        {
            Id = Guid.NewGuid(), RequestId = Guid.NewGuid(), CharacterId = inboundCharacter,
            Direction = "STATION_TO_PLANET", Quantity = 2, Status = "AWAITING_STATION_LOADING", RouteLeg = 0
        });
        data.MeridianCargo.Shipments.Add(new MeridianCargoShipment
        {
            Id = Guid.NewGuid(), RequestId = Guid.NewGuid(), CharacterId = Guid.NewGuid(),
            Direction = "PLANET_TO_STATION", Quantity = 5, Status = "DELIVERED", RouteLeg = 4
        });

        data.MeridianCargo.Shipments.Add(new MeridianCargoShipment
        {
            Id = Guid.NewGuid(), RequestId = Guid.NewGuid(), CharacterId = Guid.NewGuid(),
            Direction = "STATION_TO_PLANET", Quantity = 2, Status = "DELIVERED", RouteLeg = 4
        });

        var migration = ResourceLedgerMigration.Apply(data, true, true, Now);

        Assert.True(migration.Applied, migration.Error);
        Assert.Equal(7m, ResourceLedger.Available(data.ResourceLedger, "LEGACY_ORE_MIX",
            "STATION", "MERIDIAN", "MERIDIAN_STATION_ORE_WAREHOUSE"));
        Assert.Equal(3m, ResourceLedger.Available(data.ResourceLedger, "LEGACY_ORE_MIX",
            "CHARACTER", outboundCharacter.ToString("N"), MeridianLogistics.PlanetMainSpaceport));
        Assert.Equal(2m, ResourceLedger.Available(data.ResourceLedger, "LEGACY_ORE_MIX",
            "CHARACTER", inboundCharacter.ToString("N"), MeridianLogistics.StationCargoTerminal));
        Assert.Equal(2m, ResourceLedger.Available(data.ResourceLedger, "LEGACY_ORE_MIX",
            "LOGISTICS", "NEW_EDEN_LOGISTICS", MeridianLogistics.PlanetWorkshopWarehouse));
        Assert.Equal(14m, data.ResourceLedger.Balances.Values.Sum(x => x.Quantity));
        Assert.All(data.MeridianCargo.Shipments, x => Assert.True(x.LedgerManaged));
        Assert.Null(ResourceLedger.ValidateInvariants(data.ResourceLedger));
    }

    [Fact]
    public void MeridianOutboundAndInboundRoutesConserveLedgerOreAcrossRetriesAndNpcWorkOrders()
    {
        var data = new AccountStore.StoreData();
        data.EdenLogistics.WorkshopWarehouseOre = 10;
        data.MeridianCargo.StationOreWarehouse = 5;
        data.MeridianCargo.StationOreWarehouseCapacity = 20;
        Assert.True(ResourceLedgerMigration.Apply(data, true, true, Now).Applied);
        ResourceLedgerLegacyAdapter.ProjectLogistics(data);
        ResourceLedgerLegacyAdapter.ProjectMeridianWarehouse(data);
        decimal totalBefore = data.ResourceLedger.Balances.Values.Sum(x => x.Quantity);

        Guid characterId = Guid.NewGuid();
        Guid outboundRequestId = Guid.NewGuid();
        var outboundRequest = new MeridianCargoRequest(outboundRequestId, 4);
        var outbound = MeridianLogistics.ReserveOutbound(data.MeridianCargo, data.EdenLogistics,
            characterId, outboundRequest, Now);
        Assert.Null(outbound.Error);
        MeridianCargoShipment outboundShipment = data.MeridianCargo.Shipments.Single();
        Assert.Null(ResourceLedgerLegacyAdapter.CommitMeridianReservation(
            data, outboundShipment, outbound: true, Now));
        Assert.Equal(6m, ResourceLedger.Available(data.ResourceLedger, "LEGACY_ORE_MIX",
            "LOGISTICS", "NEW_EDEN_LOGISTICS", "NEW_EDEN_WORKSHOP_WAREHOUSE"));

        var outboundRetry = MeridianLogistics.ReserveOutbound(data.MeridianCargo, data.EdenLogistics,
            characterId, outboundRequest, Now.AddMinutes(1));
        Assert.Null(outboundRetry.Error);
        Assert.Null(ResourceLedgerLegacyAdapter.CommitMeridianReservation(
            data, outboundShipment, outbound: true, Now.AddMinutes(1)));
        Assert.Equal(totalBefore, data.ResourceLedger.Balances.Values.Sum(x => x.Quantity));

        for (int tick = 1; tick <= 6; tick++)
        {
            var before = ResourceLedgerLegacyAdapter.CaptureMeridianCargo(data.MeridianCargo);
            MeridianLogistics.Advance(data.MeridianCargo, data.EdenLogistics, Now.AddSeconds(tick * 15));
            Assert.Null(ResourceLedgerLegacyAdapter.CommitMeridianCargoTransitions(
                data, before, Now.AddSeconds(tick * 15)));
        }
        Assert.Equal("DELIVERED", outboundShipment.Status);
        Assert.Equal(9m, ResourceLedger.Available(data.ResourceLedger, "LEGACY_ORE_MIX",
            "STATION", "MERIDIAN", "MERIDIAN_STATION_ORE_WAREHOUSE"));

        Guid inboundRequestId = Guid.NewGuid();
        var inbound = MeridianLogistics.ReserveInbound(data.MeridianCargo, data.EdenLogistics,
            characterId, new MeridianCargoRequest(inboundRequestId, 3), Now.AddMinutes(2));
        Assert.Null(inbound.Error);
        MeridianCargoShipment inboundShipment = data.MeridianCargo.Shipments.Single(x => x.RequestId == inboundRequestId);
        Assert.Null(ResourceLedgerLegacyAdapter.CommitMeridianReservation(
            data, inboundShipment, outbound: false, Now.AddMinutes(2)));
        Assert.Equal(6m, ResourceLedger.Available(data.ResourceLedger, "LEGACY_ORE_MIX",
            "STATION", "MERIDIAN", "MERIDIAN_STATION_ORE_WAREHOUSE"));

        for (int tick = 7; tick <= 12; tick++)
        {
            var before = ResourceLedgerLegacyAdapter.CaptureMeridianCargo(data.MeridianCargo);
            MeridianLogistics.Advance(data.MeridianCargo, data.EdenLogistics, Now.AddSeconds(tick * 15));
            Assert.Null(ResourceLedgerLegacyAdapter.CommitMeridianCargoTransitions(
                data, before, Now.AddSeconds(tick * 15)));
        }

        Assert.Equal("DELIVERED", inboundShipment.Status);
        Assert.Equal(9m, ResourceLedger.Available(data.ResourceLedger, "LEGACY_ORE_MIX",
            "LOGISTICS", "NEW_EDEN_LOGISTICS", "NEW_EDEN_WORKSHOP_WAREHOUSE"));
        Assert.Equal(totalBefore, data.ResourceLedger.Balances.Values.Sum(x => x.Quantity));
        Assert.Null(ResourceLedger.ValidateInvariants(data.ResourceLedger));
    }

    [Fact]
    public void MeridianCapacityWaitKeepsShipmentBalanceAtTerminalUntilUnloadCompletes()
    {
        var data = new AccountStore.StoreData();
        data.EdenLogistics.WorkshopWarehouseOre = 2;
        data.MeridianCargo.StationOreWarehouseCapacity = null;
        Assert.True(ResourceLedgerMigration.Apply(data, true, true, Now).Applied);
        ResourceLedgerLegacyAdapter.ProjectLogistics(data);
        ResourceLedgerLegacyAdapter.ProjectMeridianWarehouse(data);
        Guid characterId = Guid.NewGuid();
        var result = MeridianLogistics.ReserveOutbound(data.MeridianCargo, data.EdenLogistics,
            characterId, new MeridianCargoRequest(Guid.NewGuid(), 2), Now);
        Assert.Null(result.Error);
        MeridianCargoShipment shipment = data.MeridianCargo.Shipments.Single();
        Assert.Null(ResourceLedgerLegacyAdapter.CommitMeridianReservation(data, shipment, true, Now));

        for (int tick = 1; tick <= 4; tick++)
        {
            var before = ResourceLedgerLegacyAdapter.CaptureMeridianCargo(data.MeridianCargo);
            MeridianLogistics.Advance(data.MeridianCargo, data.EdenLogistics, Now.AddSeconds(tick * 15));
            Assert.Null(ResourceLedgerLegacyAdapter.CommitMeridianCargoTransitions(
                data, before, Now.AddSeconds(tick * 15)));
        }
        Assert.Equal("ARRIVED_AWAITING_STATION_CAPACITY", shipment.Status);
        Assert.Equal(2m, ResourceLedger.Available(data.ResourceLedger, "LEGACY_ORE_MIX",
            "CHARACTER", characterId.ToString("N"), MeridianLogistics.StationCargoTerminal));
        Assert.Equal(0m, ResourceLedger.Available(data.ResourceLedger, "LEGACY_ORE_MIX",
            "STATION", "MERIDIAN", "MERIDIAN_STATION_ORE_WAREHOUSE"));

        Assert.True(MeridianLogistics.ConfigureStationWarehouse(data.MeridianCargo, 5));
        for (int tick = 5; tick <= 7; tick++)
        {
            var before = ResourceLedgerLegacyAdapter.CaptureMeridianCargo(data.MeridianCargo);
            MeridianLogistics.Advance(data.MeridianCargo, data.EdenLogistics, Now.AddSeconds(tick * 15));
            Assert.Null(ResourceLedgerLegacyAdapter.CommitMeridianCargoTransitions(
                data, before, Now.AddSeconds(tick * 15)));
        }
        Assert.Equal("DELIVERED", shipment.Status);
        Assert.Equal(2m, ResourceLedger.Available(data.ResourceLedger, "LEGACY_ORE_MIX",
            "STATION", "MERIDIAN", "MERIDIAN_STATION_ORE_WAREHOUSE"));
        Assert.Null(ResourceLedger.ValidateInvariants(data.ResourceLedger));
    }

    [Fact]
    public void MeridianLedgerRejectsBackwardRouteLegWithoutChangingBalances()
    {
        var data = new AccountStore.StoreData();
        data.EdenLogistics.WorkshopWarehouseOre = 4;
        data.MeridianCargo.StationOreWarehouseCapacity = 10;
        Assert.True(ResourceLedgerMigration.Apply(data, true, true, Now).Applied);
        ResourceLedgerLegacyAdapter.ProjectLogistics(data);
        ResourceLedgerLegacyAdapter.ProjectMeridianWarehouse(data);
        Guid characterId = Guid.NewGuid();
        var result = MeridianLogistics.ReserveOutbound(data.MeridianCargo, data.EdenLogistics,
            characterId, new MeridianCargoRequest(Guid.NewGuid(), 3), Now);
        Assert.Null(result.Error);
        MeridianCargoShipment shipment = data.MeridianCargo.Shipments.Single();
        Assert.Null(ResourceLedgerLegacyAdapter.CommitMeridianReservation(data, shipment, true, Now));
        shipment.RouteLeg = 1;
        var before = ResourceLedgerLegacyAdapter.CaptureMeridianCargo(data.MeridianCargo);
        shipment.RouteLeg = 0;
        decimal totalBefore = data.ResourceLedger.Balances.Values.Sum(x => x.Quantity);

        string? error = ResourceLedgerLegacyAdapter.CommitMeridianCargoTransitions(data, before, Now.AddMinutes(1));

        Assert.StartsWith("meridian-ledger-route-regression-or-invalid-leg:", error);
        Assert.Equal(totalBefore, data.ResourceLedger.Balances.Values.Sum(x => x.Quantity));
        Assert.Null(ResourceLedger.ValidateInvariants(data.ResourceLedger));
    }


    [Fact]
    public void MeridianInboundCapacityWaitKeepsShipmentAtPlanetTerminalUntilWarehouseHasRoom()
    {
        var data = new AccountStore.StoreData();
        data.EdenLogistics.WorkshopWarehouseOre = 1;
        data.EdenLogistics.WorkshopWarehouseCapacityValue = 2;
        data.MeridianCargo.StationOreWarehouse = 4;
        data.MeridianCargo.StationOreWarehouseCapacity = 10;
        Assert.True(ResourceLedgerMigration.Apply(data, true, true, Now).Applied);
        ResourceLedgerLegacyAdapter.ProjectLogistics(data);
        ResourceLedgerLegacyAdapter.ProjectMeridianWarehouse(data);
        Guid characterId = Guid.NewGuid();
        var result = MeridianLogistics.ReserveInbound(data.MeridianCargo, data.EdenLogistics,
            characterId, new MeridianCargoRequest(Guid.NewGuid(), 4), Now);
        Assert.Null(result.Error);
        MeridianCargoShipment shipment = data.MeridianCargo.Shipments.Single();
        Assert.Null(ResourceLedgerLegacyAdapter.CommitMeridianReservation(data, shipment, false, Now));

        for (int tick = 1; tick <= 6; tick++)
        {
            var before = ResourceLedgerLegacyAdapter.CaptureMeridianCargo(data.MeridianCargo);
            MeridianLogistics.Advance(data.MeridianCargo, data.EdenLogistics, Now.AddSeconds(tick * 15));
            Assert.Null(ResourceLedgerLegacyAdapter.CommitMeridianCargoTransitions(
                data, before, Now.AddSeconds(tick * 15)));
        }
        Assert.Equal("ARRIVED_AWAITING_PLANET_CAPACITY", shipment.Status);
        Assert.Equal(4m, ResourceLedger.Available(data.ResourceLedger, "LEGACY_ORE_MIX",
            "CHARACTER", characterId.ToString("N"), MeridianLogistics.PlanetWorkshopWarehouse));
        Assert.Equal(1m, ResourceLedger.Available(data.ResourceLedger, "LEGACY_ORE_MIX",
            "LOGISTICS", "NEW_EDEN_LOGISTICS", "NEW_EDEN_WORKSHOP_WAREHOUSE"));

        data.EdenLogistics.WorkshopWarehouseCapacityValue = 5;
        var beforeDelivery = ResourceLedgerLegacyAdapter.CaptureMeridianCargo(data.MeridianCargo);
        MeridianLogistics.Advance(data.MeridianCargo, data.EdenLogistics, Now.AddSeconds(105));
        Assert.Null(ResourceLedgerLegacyAdapter.CommitMeridianCargoTransitions(
            data, beforeDelivery, Now.AddSeconds(105)));

        Assert.Equal("DELIVERED", shipment.Status);
        Assert.Equal(5m, ResourceLedger.Available(data.ResourceLedger, "LEGACY_ORE_MIX",
            "LOGISTICS", "NEW_EDEN_LOGISTICS", "NEW_EDEN_WORKSHOP_WAREHOUSE"));
        Assert.Equal(0m, ResourceLedger.Available(data.ResourceLedger, "LEGACY_ORE_MIX",
            "CHARACTER", characterId.ToString("N"), MeridianLogistics.PlanetWorkshopWarehouse));
        Assert.Null(ResourceLedger.ValidateInvariants(data.ResourceLedger));
    }

    [Fact]
    public void MeridianTransitionBatchRollsBackWhenALaterShipmentCannotAdvance()
    {
        var data = new AccountStore.StoreData();
        data.EdenLogistics.WorkshopWarehouseOre = 6;
        Assert.True(ResourceLedgerMigration.Apply(data, true, true, Now).Applied);
        ResourceLedgerLegacyAdapter.ProjectLogistics(data);

        Guid fundedOwner = Guid.NewGuid();
        Guid unfundedOwner = Guid.NewGuid();
        Assert.Null(MeridianLogistics.ReserveOutbound(data.MeridianCargo, data.EdenLogistics,
            fundedOwner, new MeridianCargoRequest(Guid.NewGuid(), 2), Now).Error);
        Assert.Null(ResourceLedgerLegacyAdapter.CommitMeridianReservation(
            data, Assert.Single(data.MeridianCargo.Shipments), true, Now));
        Assert.Null(MeridianLogistics.ReserveOutbound(data.MeridianCargo, data.EdenLogistics,
            unfundedOwner, new MeridianCargoRequest(Guid.NewGuid(), 2), Now).Error);
        // Model a persisted shipment with no corresponding ledger balance.
        data.MeridianCargo.Shipments[1].LedgerManaged = true;

        var ledger = data.ResourceLedger;
        long revision = ledger.Revision;
        var before = ResourceLedgerLegacyAdapter.CaptureMeridianCargo(data.MeridianCargo);
        MeridianLogistics.Advance(data.MeridianCargo, data.EdenLogistics, Now.AddSeconds(15));

        Assert.NotNull(ResourceLedgerLegacyAdapter.CommitMeridianCargoTransitions(
            data, before, Now.AddSeconds(15)));
        Assert.Same(ledger, data.ResourceLedger);
        Assert.Equal(revision, ledger.Revision);
        Assert.Equal(2m, ResourceLedger.Available(ledger, "LEGACY_ORE_MIX", "CHARACTER",
            fundedOwner.ToString("N"), MeridianLogistics.PlanetWorkshopWarehouse));
        Assert.Equal(0m, ResourceLedger.Available(ledger, "LEGACY_ORE_MIX", "CHARACTER",
            fundedOwner.ToString("N"), MeridianLogistics.PlanetRegionalAirHub));
    }

    [Fact]
    public void MeridianLedgerRejectsSameLegStatusRegression()
    {
        var data = new AccountStore.StoreData();
        var shipment = new MeridianCargoShipment
        {
            Id = Guid.NewGuid(), RequestId = Guid.NewGuid(), CharacterId = Guid.NewGuid(),
            Direction = "STATION_TO_PLANET", Quantity = 2, Status = "RESERVED"
        };
        data.MeridianCargo.Shipments.Add(shipment);
        Assert.True(ResourceLedgerMigration.Apply(data, true, true, Now).Applied);
        var ledger = data.ResourceLedger;
        var before = ResourceLedgerLegacyAdapter.CaptureMeridianCargo(data.MeridianCargo);
        shipment.Status = "AWAITING_STATION_LOADING";

        Assert.StartsWith("meridian-ledger-state-regression:",
            ResourceLedgerLegacyAdapter.CommitMeridianCargoTransitions(data, before, Now.AddSeconds(15)));
        Assert.Same(ledger, data.ResourceLedger);
    }

    [Theory]
    [InlineData("PLANET_TO_STATION", "DELIVERED", 2)]
    [InlineData("PLANET_TO_STATION", "AWAITING_STATION_LOADING", 0)]
    [InlineData("STATION_TO_PLANET", "ARRIVED_AWAITING_STATION_CAPACITY", 4)]
    public void MigrationRejectsInconsistentMeridianShipmentBeforeWritingBalances(
        string direction, string status, int leg)
    {
        var data = new AccountStore.StoreData();
        data.MeridianCargo.StationOreWarehouse = 7;
        data.MeridianCargo.Shipments.Add(new MeridianCargoShipment
        {
            Id = Guid.NewGuid(), RequestId = Guid.NewGuid(), CharacterId = Guid.NewGuid(),
            Direction = direction, Quantity = 2, Status = status, RouteLeg = leg
        });

        var result = ResourceLedgerMigration.Apply(data, true, true, Now);

        Assert.Equal("invalid-legacy-meridian-shipment", result.Error);
        Assert.Equal(7, data.MeridianCargo.StationOreWarehouse);
        Assert.Empty(data.ResourceLedger.Balances);
        Assert.Equal(0, data.ResourceLedgerMigrationVersion);
    }

    [Fact]
    public void MigratedArrivalStartsNpcUnloadBeforeCreditingStationWarehouse()
    {
        var data = new AccountStore.StoreData();
        data.MeridianCargo.StationOreWarehouse = 4;
        data.MeridianCargo.StationOreWarehouseCapacity = 8;
        var shipment = new MeridianCargoShipment
        {
            Id = Guid.NewGuid(), RequestId = Guid.NewGuid(), CharacterId = Guid.NewGuid(),
            Direction = "PLANET_TO_STATION", Quantity = 2, Status = "ARRIVED", RouteLeg = 4
        };
        data.MeridianCargo.Shipments.Add(shipment);
        Assert.True(ResourceLedgerMigration.Apply(data, true, true, Now).Applied);
        ResourceLedgerLegacyAdapter.ProjectMeridianWarehouse(data);

        for (int tick = 1; tick <= 3; tick++)
        {
            DateTimeOffset now = Now.AddSeconds(tick * 15);
            var before = ResourceLedgerLegacyAdapter.CaptureMeridianCargo(data.MeridianCargo);
            Assert.True(MeridianLogistics.Advance(data.MeridianCargo, data.EdenLogistics, now));
            Assert.Null(ResourceLedgerLegacyAdapter.CommitMeridianCargoTransitions(data, before, now));
            Assert.Equal(tick == 3 ? 6 : 4, data.MeridianCargo.StationOreWarehouse);
        }

        Assert.Equal("DELIVERED", shipment.Status);
        Assert.Equal("COMPLETED", Assert.Single(data.MeridianCargo.CargoWorkOrders).Status);
    }
}
