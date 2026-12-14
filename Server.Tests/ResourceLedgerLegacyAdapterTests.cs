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

}
