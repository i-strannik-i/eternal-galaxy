using EternalGalaxy.Server;
using Xunit;

namespace EternalGalaxy.Server.Tests;

public sealed class ResourceLedgerMigrationTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 14, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public void MigrationPreservesOwnersLocationsAndSkipsAcceptedCargoDoubleCredit()
    {
        var data = new AccountStore.StoreData();
        Guid character = Guid.NewGuid();
        data.EdenCitizens[character] = new EdenCitizen { Ore = 4, Alloy = 2 };
        data.EdenDistrict.OreStock = 12;
        data.EdenDistrict.AlloyStock = 6;
        data.EdenLogistics.QuarryBufferOre = 3;
        data.EdenLogistics.WorkshopWarehouseOre = 5;
        data.EdenDistrict.WorkshopInputOre = 2;
        data.EdenLogistics.CargoBatches.Add(new EdenCargoBatch
        {
            Id = Guid.NewGuid(), RequestId = Guid.NewGuid(), CreatedByCharacterId = character,
            Resource = "ORE", Quantity = 7, Status = "IN_TRANSIT", CreatedAt = Now
        });
        data.EdenLogistics.CargoBatches.Add(new EdenCargoBatch
        {
            Id = Guid.NewGuid(), RequestId = Guid.NewGuid(), CreatedByCharacterId = character,
            Resource = "ORE", Quantity = 5, Status = "ACCEPTED", CreatedAt = Now.AddMinutes(-5)
        });

        var result = ResourceLedgerMigration.Apply(data, backupCreatedAndVerified: true,
            compatibilityAdapterInstalled: true, Now);

        Assert.True(result.Applied);
        Assert.Null(result.Error);
        Assert.Equal(0, data.EdenCitizens[character].Ore);
        Assert.Equal(0, data.EdenCitizens[character].Alloy);
        Assert.Equal(0, data.EdenDistrict.OreStock);
        Assert.Equal(0, data.EdenLogistics.WorkshopWarehouseOre);
        Assert.Equal(0, data.EdenDistrict.WorkshopInputOre);

        Assert.Equal(4m, ResourceLedger.Available(data.ResourceLedger, "LEGACY_ORE_MIX",
            "CHARACTER", character.ToString("N"), "NEW_EDEN_CITIZEN_CARGO"));
        Assert.Equal(2m, ResourceLedger.Available(data.ResourceLedger, "LEGACY_ALLOY_MIX",
            "CHARACTER", character.ToString("N"), "NEW_EDEN_CITIZEN_CARGO"));
        Assert.Equal(12m, ResourceLedger.Available(data.ResourceLedger, "LEGACY_ORE_MIX",
            "DISTRICT", "NEW_EDEN_DISTRICT_01", "NEW_EDEN_MARKET"));
        Assert.Equal(7m, ResourceLedger.Available(data.ResourceLedger, "LEGACY_ORE_MIX",
            "CHARACTER", character.ToString("N"), "NEW_EDEN_CARGO_TRANSIT"));
        Assert.True(data.EdenLogistics.CargoBatches.Single(x => x.Status == "IN_TRANSIT").LedgerManaged);
        Assert.False(data.EdenLogistics.CargoBatches.Single(x => x.Status == "ACCEPTED").LedgerManaged);
        Assert.Equal(ResourceLedgerMigration.CurrentVersion, data.ResourceLedgerMigrationVersion);
        Assert.Null(ResourceLedger.ValidateInvariants(data.ResourceLedger));
    }

    [Fact]
    public void RepeatedMigrationDoesNotCreditBalancesAgain()
    {
        var data = new AccountStore.StoreData();
        data.EdenDistrict.OreStock = 0;
        data.EdenDistrict.AlloyStock = 0;
        Guid character = Guid.NewGuid();
        data.EdenCitizens[character] = new EdenCitizen { Ore = 9 };

        var first = ResourceLedgerMigration.Apply(data, true, true, Now);
        decimal totalAfterFirst = data.ResourceLedger.Balances.Values.Sum(x => x.Quantity);
        var retry = ResourceLedgerMigration.Apply(data, true, true, Now.AddMinutes(1));

        Assert.True(first.Applied);
        Assert.True(retry.AlreadyApplied);
        Assert.False(retry.Applied);
        Assert.Null(retry.Error);
        Assert.Equal(totalAfterFirst, data.ResourceLedger.Balances.Values.Sum(x => x.Quantity));
        Assert.Equal(9m, totalAfterFirst);
    }

    [Fact]
    public void MissingBackupOrCompatibilityAdapterPreventsMutation()
    {
        var data = new AccountStore.StoreData();
        data.EdenDistrict.OreStock = 13;

        var noBackup = ResourceLedgerMigration.Apply(data, false, true, Now);
        var noAdapter = ResourceLedgerMigration.Apply(data, true, false, Now);

        Assert.Equal("migration-backup-required", noBackup.Error);
        Assert.Equal("legacy-compatibility-adapter-required", noAdapter.Error);
        Assert.Equal(13, data.EdenDistrict.OreStock);
        Assert.Empty(data.ResourceLedger.Balances);
        Assert.Equal(0, data.ResourceLedgerMigrationVersion);
    }

    [Fact]
    public void UnknownCargoStateStopsBeforeAnyLegacyValueIsChanged()
    {
        var data = new AccountStore.StoreData();
        data.EdenDistrict.OreStock = 11;
        data.EdenLogistics.CargoBatches.Add(new EdenCargoBatch
        {
            Id = Guid.NewGuid(), RequestId = Guid.NewGuid(), Resource = "ORE",
            Quantity = 3, Status = "MYSTERY", CreatedAt = Now
        });

        var result = ResourceLedgerMigration.Apply(data, true, true, Now);

        Assert.Equal("unknown-legacy-cargo-status", result.Error);
        Assert.Equal(11, data.EdenDistrict.OreStock);
        Assert.Empty(data.ResourceLedger.Balances);
        Assert.Equal(0, data.ResourceLedgerMigrationVersion);
    }

    [Fact]
    public void MigrationRejectsNegativeBalancesAndDoesNotPartiallyWrite()
    {
        var data = new AccountStore.StoreData();
        data.EdenDistrict.OreStock = 5;
        data.EdenDistrict.AlloyStock = -1;

        var result = ResourceLedgerMigration.Apply(data, true, true, Now);

        Assert.Equal("negative-legacy-stock", result.Error);
        Assert.Equal(5, data.EdenDistrict.OreStock);
        Assert.Empty(data.ResourceLedger.Balances);
    }

    [Fact]
    public void RepeatedMigrationDetectsLedgerTamperingByChecksum()
    {
        var data = new AccountStore.StoreData();
        data.EdenDistrict.AlloyStock = 0;
        data.EdenDistrict.OreStock = 8;
        var first = ResourceLedgerMigration.Apply(data, true, true, Now);
        Assert.True(first.Applied);

        ResourceBalance balance = data.ResourceLedger.Balances.Values.Single();
        balance.Quantity += 1m;

        var retry = ResourceLedgerMigration.Apply(data, true, true, Now.AddMinutes(1));

        Assert.Equal("migration-ledger-checksum-mismatch", retry.Error);
        Assert.Equal(ResourceLedgerMigration.CurrentVersion, data.ResourceLedgerMigrationVersion);
    }


    [Fact]
    public void RepeatedMigrationAllowsNormalLedgerTransactionsAfterBaseline()
    {
        var data = new AccountStore.StoreData();
        data.EdenDistrict.AlloyStock = 0;
        data.EdenDistrict.OreStock = 8;
        Assert.True(ResourceLedgerMigration.Apply(data, true, true, Now).Applied);
        Assert.Null(ResourceLedger.Credit(data.ResourceLedger, Guid.NewGuid(), "ORE_IRON",
            ResourceCategory.Ore, "CHARACTER", "pilot-1", "CARGO", 2m, "EA", Now));

        var retry = ResourceLedgerMigration.Apply(data, true, true, Now.AddMinutes(1));

        Assert.True(retry.AlreadyApplied);
        Assert.Null(retry.Error);
        Assert.Equal(10m, data.ResourceLedger.Balances.Values.Sum(x => x.Quantity));
    }

}
