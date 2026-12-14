using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using EternalGalaxy.Server;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace EternalGalaxy.Server.Tests;

public sealed class ResourceLedgerMigrationGateTests : IDisposable
{
    private static readonly DateTimeOffset Now = new(2026, 12, 14, 9, 0, 0, TimeSpan.Zero);
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { WriteIndented = true };
    private const string Ore = "LEGACY_ORE_MIX";
    private const string Alloy = "LEGACY_ALLOY_MIX";
    private const string Cargo = "NEW_EDEN_CITIZEN_CARGO";
    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("eg-migration-gate-");
    private readonly Guid pilot = Guid.NewGuid();
    private readonly Guid miner = Guid.NewGuid();

    [Fact]
    public void BackupAndRestorePreserveExactBytesMetadataAndSemanticState()
    {
        var fixture = Fixture();
        var source = PathFor("legacy.json");
        var backup = PathFor("backup.json");
        var restored = PathFor("restored.json");
        File.WriteAllText(source, JsonSerializer.Serialize(fixture, Json), new UTF8Encoding(true));
        byte[] original = File.ReadAllBytes(source);

        var preflight = ResourceLedgerMigrationGate.Preflight(source);
        Assert.Null(preflight.Error);
        Assert.Equal(64, preflight.Checksum.Length);
        Assert.Equal(original, File.ReadAllBytes(source));

        var metadata = ResourceLedgerMigrationGate.CreateBackup(source, backup);
        Assert.Equal("account-store-legacy-json", metadata.SourceFormat);
        Assert.Equal(1, metadata.BackupFormatVersion);
        Assert.Equal(0, metadata.SourceMigrationVersion);
        Assert.Equal(ResourceLedgerState.CurrentSchemaVersion, metadata.LedgerSchemaVersion);
        Assert.Equal(ResourceLedgerMigration.CurrentVersion, metadata.TargetMigrationVersion);
        Assert.Equal(Convert.ToHexString(SHA256.HashData(original)), metadata.Sha256);
        Assert.Equal(original, File.ReadAllBytes(source));

        Assert.Equal(metadata, ResourceLedgerMigrationGate.Restore(backup, restored));
        Assert.Equal(original, File.ReadAllBytes(restored));
        Assert.Equal(preflight, ResourceLedgerMigrationGate.Preflight(restored));
        Assert.Equal(original, File.ReadAllBytes(restored));

        var restoredState = Read(restored);
        Assert.Equal(JsonSerializer.Serialize(fixture, Json), JsonSerializer.Serialize(restoredState, Json));
        AssertBalance(restoredState, "ORE_IRON", "CHARACTER", pilot.ToString("N"), Cargo, 6, 2);
        Assert.Equal(fixture.MeridianCargo.Shipments.Select(s => (s.Id, s.CharacterId, s.Status, s.RouteLeg)),
            restoredState.MeridianCargo.Shipments.Select(s => (s.Id, s.CharacterId, s.Status, s.RouteLeg)));
        Assert.ThrowsAny<IOException>(() => ResourceLedgerMigrationGate.Restore(backup, source));
        Assert.ThrowsAny<IOException>(() => ResourceLedgerMigrationGate.CreateBackup(source, backup));
        Assert.Equal(original, File.ReadAllBytes(source));
        Assert.Empty(folder.GetFiles("*.tmp"));
    }

    [Theory]
    [InlineData("missing", null)]
    [InlineData("empty", "migration-backup-invalid")]
    [InlineData("broken-json", "migration-backup-invalid")]
    [InlineData("truncated-payload", "migration-backup-checksum-mismatch")]
    [InlineData("checksum", "migration-backup-checksum-mismatch")]
    [InlineData("backup-version", "migration-backup-version-unsupported")]
    [InlineData("source-format", "migration-backup-version-unsupported")]
    [InlineData("ledger-version", "migration-backup-version-unsupported")]
    [InlineData("target-version", "migration-backup-version-unsupported")]
    [InlineData("source-version", "migration-backup-version-unsupported")]
    public void BackupDamageBlocksRestoreAndMigration(string fault, string? error)
    {
        var source = Save("legacy.json", Fixture());
        byte[] original = File.ReadAllBytes(source);
        var backup = PathFor("backup.json");
        var output = PathFor("after.json");
        var restored = PathFor("restored.json");

        if (fault != "missing")
        {
            ResourceLedgerMigrationGate.CreateBackup(source, backup);
            switch (fault)
            {
                case "empty": File.WriteAllBytes(backup, []); break;
                case "broken-json": File.WriteAllText(backup, "{"); break;
                default:
                    var node = JsonNode.Parse(File.ReadAllText(backup))!.AsObject();
                    var metadata = node["metadata"]!.AsObject();
                    switch (fault)
                    {
                        case "truncated-payload": node["sourceBytes"] = Convert.ToBase64String(original[..^16]); break;
                        case "checksum": metadata["sha256"] = new string('0', 64); break;
                        case "backup-version": metadata["backupFormatVersion"] = 2; break;
                        case "source-format": metadata["sourceFormat"] = "unknown"; break;
                        case "ledger-version": metadata["ledgerSchemaVersion"] = 9; break;
                        case "target-version": metadata["targetMigrationVersion"] = 9; break;
                        case "source-version": metadata["sourceMigrationVersion"] = 1; break;
                    }
                    File.WriteAllText(backup, node.ToJsonString());
                    break;
            }
        }

        if (error is null)
        {
            Assert.Throws<FileNotFoundException>(() => ResourceLedgerMigrationGate.Restore(backup, restored));
            Assert.Throws<FileNotFoundException>(() =>
                ResourceLedgerMigrationGate.Migrate(source, backup, output, true, Now));
        }
        else
        {
            Assert.Equal(error, Assert.Throws<InvalidDataException>(() =>
                ResourceLedgerMigrationGate.Restore(backup, restored)).Message);
            Assert.Equal(error, Assert.Throws<InvalidDataException>(() =>
                ResourceLedgerMigrationGate.Migrate(source, backup, output, true, Now)).Message);
        }
        Assert.Equal(original, File.ReadAllBytes(source));
        Assert.False(File.Exists(output));
        Assert.False(File.Exists(restored));
    }

    [Fact]
    public void RestoredCopyMigratesOnceAndNewAccountStoreReadsTheSameBalances()
    {
        var fixture = Fixture();
        var source = Save("legacy.json", fixture);
        var backup = PathFor("backup.json");
        var restored = PathFor("restored.json");
        var output = PathFor("migrated.json");
        var duplicate = PathFor("duplicate.json");
        byte[] original = File.ReadAllBytes(source);
        var metadata = ResourceLedgerMigrationGate.CreateBackup(source, backup);
        ResourceLedgerMigrationGate.Restore(backup, restored);

        var report = ResourceLedgerMigrationGate.Preflight(restored);
        Assert.Null(report.Error);
        var result = ResourceLedgerMigrationGate.Migrate(restored, backup, output, true, Now);
        Assert.True(result.Applied, result.Error);
        Assert.Equal(report.Checksum, result.Checksum);
        Assert.Equal(original, File.ReadAllBytes(restored));
        Assert.Equal(original, File.ReadAllBytes(source));

        var migrated = Read(output);
        Assert.Equal(metadata.TargetMigrationVersion, migrated.ResourceLedgerMigrationVersion);
        Assert.Equal(metadata.Sha256, migrated.ResourceLedgerMigrationSourceSha256);
        Assert.Equal(result.Checksum, migrated.ResourceLedgerMigrationChecksum);
        Assert.Null(ResourceLedger.ValidateInvariants(migrated.ResourceLedger));
        Assert.Equal(48m, migrated.ResourceLedger.Balances.Values.Where(x => x.ItemId == Ore).Sum(x => x.Quantity));
        Assert.Equal(9m, migrated.ResourceLedger.Balances.Values.Where(x => x.ItemId == Alloy).Sum(x => x.Quantity));
        Assert.Equal(3, migrated.ResourceLedger.Balances.Values.Select(x => x.ItemId).Distinct().Count());
        AssertBalance(migrated, "ORE_IRON", "CHARACTER", pilot.ToString("N"), Cargo, 6, 2);
        AssertBalance(migrated, Ore, "CHARACTER", pilot.ToString("N"), Cargo, 4);
        AssertBalance(migrated, Ore, "CHARACTER", miner.ToString("N"), Cargo, 3);
        AssertBalance(migrated, Alloy, "CHARACTER", pilot.ToString("N"), Cargo, 2);
        AssertBalance(migrated, Alloy, "CHARACTER", miner.ToString("N"), Cargo, 1);
        AssertBalance(migrated, Ore, "DISTRICT", "NEW_EDEN_DISTRICT_01", "NEW_EDEN_MARKET", 12);
        AssertBalance(migrated, Alloy, "DISTRICT", "NEW_EDEN_DISTRICT_01", "NEW_EDEN_MARKET", 6);
        AssertBalance(migrated, Ore, "WORKSHOP", "NEW_EDEN_DISTRICT_01", "NEW_EDEN_WORKSHOP_INPUT", 2);
        AssertBalance(migrated, Ore, "LOGISTICS", "NEW_EDEN_LOGISTICS", "NEW_EDEN_QUARRY_BUFFER", 3);
        AssertBalance(migrated, Ore, "LOGISTICS", "NEW_EDEN_LOGISTICS", MeridianLogistics.PlanetWorkshopWarehouse, 5);
        AssertBalance(migrated, Ore, "STATION", "MERIDIAN", "MERIDIAN_STATION_ORE_WAREHOUSE", 7);
        AssertBalance(migrated, Ore, "CHARACTER", pilot.ToString("N"), "NEW_EDEN_CARGO_TRANSIT", 7);
        AssertBalance(migrated, Ore, "CHARACTER", pilot.ToString("N"), MeridianLogistics.PlanetMainSpaceport, 3);
        AssertBalance(migrated, Ore, "CHARACTER", miner.ToString("N"), MeridianLogistics.PlanetWorkshopWarehouse, 2);
        var accepted = migrated.EdenLogistics.CargoBatches.Single(x => x.Status == "ACCEPTED");
        Assert.False(accepted.LedgerManaged);
        Assert.Equal(2, accepted.TransferredToWorkshop);
        Assert.Equal(fixture.EdenLogistics.CargoBatches.Select(s => (s.Id, s.CreatedByCharacterId, s.Status, s.Quantity)),
            migrated.EdenLogistics.CargoBatches.Select(s => (s.Id, s.CreatedByCharacterId, s.Status, s.Quantity)));
        Assert.Equal(fixture.MeridianCargo.Shipments.Select(s => (s.Id, s.CharacterId, s.Direction, s.Status, s.RouteLeg, s.Quantity)),
            migrated.MeridianCargo.Shipments.Select(s => (s.Id, s.CharacterId, s.Direction, s.Status, s.RouteLeg, s.Quantity)));
        Assert.Equal(0, migrated.EdenCitizens[pilot].Ore);
        Assert.Equal(0, migrated.EdenCitizens[pilot].Alloy);
        Assert.Equal(0, migrated.EdenDistrict.OreStock);
        Assert.Equal(0, migrated.EdenLogistics.WorkshopWarehouseOre);
        Assert.Equal(0, migrated.MeridianCargo.StationOreWarehouse);

        var reopened = new AccountStore(output, null);
        var (snapshot, error) = reopened.Eden(pilot, pilot, Now);
        Assert.Null(error);
        Assert.NotNull(snapshot);
        Assert.Equal(4, snapshot.Ore);
        Assert.Equal(2, snapshot.Alloy);
        Assert.Equal(12, snapshot.OreStock);
        Assert.Equal(7, reopened.GetMeridianLogistics(pilot, pilot).State!.StationOreWarehouse);

        byte[] migratedBytes = File.ReadAllBytes(output);
        var retry = ResourceLedgerMigrationGate.Migrate(output, backup, duplicate, true, Now.AddMinutes(1));
        Assert.True(retry.AlreadyApplied, retry.Error);
        Assert.False(retry.Applied);
        Assert.Equal(migratedBytes, File.ReadAllBytes(output));
        Assert.False(File.Exists(duplicate));

        // Identical balances with different source bytes must not substitute for the original backup.
        var alternateSource = PathFor("alternate.json");
        var alternateBackup = PathFor("alternate-backup.json");
        File.WriteAllBytes(alternateSource, [.. original, (byte)'\n']);
        ResourceLedgerMigrationGate.CreateBackup(alternateSource, alternateBackup);
        Assert.Equal(report, ResourceLedgerMigrationGate.Preflight(alternateSource));
        Assert.Equal("migration-backup-source-mismatch",
            ResourceLedgerMigrationGate.Migrate(output, alternateBackup, duplicate, true, Now).Error);
        Assert.Equal(migratedBytes, File.ReadAllBytes(output));
        Assert.False(File.Exists(duplicate));
    }

    [Theory]
    [InlineData("unknown-type", "unsupported-legacy-cargo-resource-or-quantity")]
    [InlineData("unknown-category", "invalid-migration-ledger-record")]
    [InlineData("negative", "negative-legacy-citizen-balance")]
    [InlineData("invalid-reserved", "resource-ledger-invariant-violation")]
    [InlineData("unknown-location", "invalid-legacy-cargo-location")]
    [InlineData("conflicting-location", "invalid-legacy-meridian-shipment")]
    [InlineData("foreign-owner", "migration-unknown-character-owner")]
    [InlineData("double-credit", "migration-ledger-source-overlap")]
    [InlineData("duplicate-batch", "duplicate-legacy-cargo")]
    public void InvalidFixtureDoesNotPublishMigration(string fault, string expected)
    {
        var fixture = Fixture();
        switch (fault)
        {
            case "unknown-type": fixture.EdenLogistics.CargoBatches[0].Resource = "ORE_UNKNOWN"; break;
            case "unknown-category": fixture.ResourceLedger.Balances.Values.Single().Category = (ResourceCategory)999; break;
            case "negative": fixture.EdenCitizens[pilot].Ore = -1; break;
            case "invalid-reserved": fixture.ResourceLedger.Balances.Values.Single().Reserved = 7; break;
            case "unknown-location": fixture.EdenLogistics.CargoBatches[0].Destination = "UNKNOWN"; break;
            case "conflicting-location": fixture.MeridianCargo.Shipments[0].RouteLeg = 4; break;
            case "foreign-owner": fixture.MeridianCargo.Shipments[0].CharacterId = Guid.NewGuid(); break;
            case "double-credit":
                Assert.Null(ResourceLedger.Credit(fixture.ResourceLedger, Guid.NewGuid(), Ore, ResourceCategory.Legacy,
                    "CHARACTER", pilot.ToString("N"), Cargo, 4, "EA", Now));
                break;
            case "duplicate-batch":
                fixture.EdenLogistics.CargoBatches[1].Id = fixture.EdenLogistics.CargoBatches[0].Id;
                break;
        }

        var source = Save("legacy.json", fixture);
        byte[] original = File.ReadAllBytes(source);
        var backup = PathFor("backup.json");
        var restored = PathFor("restored.json");
        var output = PathFor("after.json");
        ResourceLedgerMigrationGate.CreateBackup(source, backup);
        ResourceLedgerMigrationGate.Restore(backup, restored);
        Assert.Equal(expected, ResourceLedgerMigrationGate.Preflight(restored).Error);
        var result = ResourceLedgerMigrationGate.Migrate(restored, backup, output, true, Now);
        Assert.Equal(expected, result.Error);
        Assert.False(result.Applied);
        Assert.Equal(original, File.ReadAllBytes(source));
        Assert.Equal(original, File.ReadAllBytes(restored));
        Assert.False(File.Exists(output));
    }

    [Theory]
    [InlineData(false, "unsupported-migration-version")]
    [InlineData(true, "unsupported-ledger-schema")]
    public void UnsupportedSaveVersionsCannotBeBackedUpOrMigrated(bool schema, string expected)
    {
        var fixture = Fixture();
        var backup = PathFor("backup.json");
        ResourceLedgerMigrationGate.CreateBackup(Save("baseline.json", fixture), backup);
        if (schema) fixture.ResourceLedger.SchemaVersion++;
        else fixture.ResourceLedgerMigrationVersion = ResourceLedgerMigration.CurrentVersion + 1;
        var unknown = Save("unknown.json", fixture);
        var unknownBackup = PathFor("unknown-backup.json");
        var output = PathFor("after.json");
        byte[] original = File.ReadAllBytes(unknown);
        Assert.Equal(expected, Assert.Throws<InvalidDataException>(() =>
            ResourceLedgerMigrationGate.CreateBackup(unknown, unknownBackup)).Message);
        Assert.Equal(expected, Assert.Throws<InvalidDataException>(() =>
            ResourceLedgerMigrationGate.Migrate(unknown, backup, output, true, Now)).Message);
        Assert.Equal(original, File.ReadAllBytes(unknown));
        Assert.False(File.Exists(unknownBackup));
        Assert.False(File.Exists(output));
    }

    [Fact]
    public void MetadataCannotMaskAnUnsupportedVersionInTheBackupPayload()
    {
        var fixture = Fixture();
        var source = Save("legacy.json", fixture);
        var backup = PathFor("backup.json");
        var restored = PathFor("restored.json");
        var output = PathFor("after.json");
        ResourceLedgerMigrationGate.CreateBackup(source, backup);

        fixture.ResourceLedger.SchemaVersion++;
        byte[] incompatible = JsonSerializer.SerializeToUtf8Bytes(fixture, Json);
        var envelope = JsonNode.Parse(File.ReadAllText(backup))!;
        envelope["sourceBytes"] = Convert.ToBase64String(incompatible);
        envelope["metadata"]!["sha256"] = Convert.ToHexString(SHA256.HashData(incompatible));
        File.WriteAllText(backup, envelope.ToJsonString());

        Assert.Equal("unsupported-ledger-schema", Assert.Throws<InvalidDataException>(() =>
            ResourceLedgerMigrationGate.Restore(backup, restored)).Message);
        Assert.Equal("unsupported-ledger-schema", Assert.Throws<InvalidDataException>(() =>
            ResourceLedgerMigrationGate.Migrate(source, backup, output, true, Now)).Message);
        Assert.False(File.Exists(restored));
        Assert.False(File.Exists(output));
    }

    [Fact]
    public void AdapterAndMatchingSourceBytesAreRequired()
    {
        var fixture = Fixture();
        var source = Save("legacy.json", fixture);
        var backup = PathFor("backup.json");
        var restored = PathFor("restored.json");
        var output = PathFor("after.json");
        ResourceLedgerMigrationGate.CreateBackup(source, backup);
        ResourceLedgerMigrationGate.Restore(backup, restored);
        Assert.Equal("legacy-compatibility-adapter-required",
            ResourceLedgerMigrationGate.Migrate(restored, backup, output, false, Now).Error);
        File.AppendAllText(restored, "\n");
        byte[] changed = File.ReadAllBytes(restored);
        Assert.Equal("migration-backup-source-mismatch",
            ResourceLedgerMigrationGate.Migrate(restored, backup, output, true, Now).Error);
        Assert.Equal(changed, File.ReadAllBytes(restored));
        Assert.False(File.Exists(output));
    }

    [Fact]
    public void FailureAfterFlushLeavesInputsIntactAndBackupCanBeRestoredAgain()
    {
        var source = Save("legacy.json", Fixture());
        byte[] original = File.ReadAllBytes(source);
        var backup = PathFor("backup.json");
        var restored = PathFor("restored.json");
        var output = PathFor("after.json");
        ResourceLedgerMigrationGate.CreateBackup(source, backup);
        byte[] originalBackup = File.ReadAllBytes(backup);
        ResourceLedgerMigrationGate.Restore(backup, restored);
        var failure = Assert.Throws<IOException>(() => ResourceLedgerMigrationGate.Migrate(
            restored, backup, output, true, Now, beforeCommit: () =>
            {
                Assert.Single(folder.GetFiles("after.json.*.tmp"));
                Assert.False(File.Exists(output));
                throw new IOException("injected before atomic publication");
            }));
        Assert.Equal("injected before atomic publication", failure.Message);
        Assert.False(File.Exists(output));
        Assert.Empty(folder.GetFiles("*.tmp"));
        Assert.Equal(original, File.ReadAllBytes(restored));
        Assert.Equal(original, File.ReadAllBytes(source));
        Assert.Equal(originalBackup, File.ReadAllBytes(backup));

        var recovery = PathFor("recovery.json");
        ResourceLedgerMigrationGate.Restore(backup, recovery);
        Assert.Equal(original, File.ReadAllBytes(recovery));
        Assert.ThrowsAny<IOException>(() =>
            ResourceLedgerMigrationGate.Migrate(recovery, backup, source, true, Now));
        Assert.Equal(original, File.ReadAllBytes(source));
        Assert.True(ResourceLedgerMigrationGate.Migrate(recovery, backup, output, true, Now).Applied);
    }

    [Fact]
    public async Task ProductionStartupAndWorldTickerLeaveLegacyBalancesUnmigrated()
    {
        var fixture = Fixture();
        fixture.EdenLogistics.CargoBatches.Clear();
        fixture.MeridianCargo.Shipments.Clear();
        fixture.EdenDistrict.MarketTick = Now.ToUnixTimeSeconds() / 600;
        fixture.EdenDistrict.WorkshopTick = Now.ToUnixTimeSeconds() / 1800;
        var path = Save("startup-legacy.json", fixture);
        var clock = new StartupClock();
        using (var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Production");
            builder.UseSetting("Storage:Path", path);
            builder.UseSetting("Auth:Stage", "alpha");
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<TimeProvider>();
                services.AddSingleton<TimeProvider>(clock);
            });
        }))
        using (var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        }))
        {
            using var health = await client.GetAsync("/health");
            Assert.Equal(HttpStatusCode.OK, health.StatusCode);
            await clock.Used.Task.WaitAsync(TimeSpan.FromSeconds(10));
        }

        var state = Read(path);
        Assert.Equal(Now.ToUnixTimeSeconds() / 1800, state.EdenLogistics.RomanMiningTick);
        Assert.Equal(0, state.ResourceLedgerMigrationVersion);
        Assert.Empty(state.ResourceLedgerMigrationChecksum);
        Assert.Null(state.ResourceLedgerMigrationSourceSha256);
        Assert.Equal(fixture.EdenCitizens[pilot].Ore, state.EdenCitizens[pilot].Ore);
        Assert.Equal(fixture.EdenCitizens[pilot].Alloy, state.EdenCitizens[pilot].Alloy);
        Assert.Equal(fixture.EdenDistrict.OreStock, state.EdenDistrict.OreStock);
        Assert.Equal(fixture.EdenDistrict.AlloyStock, state.EdenDistrict.AlloyStock);
        Assert.Equal(fixture.EdenDistrict.WorkshopInputOre, state.EdenDistrict.WorkshopInputOre);
        Assert.Equal(fixture.EdenLogistics.QuarryBufferOre, state.EdenLogistics.QuarryBufferOre);
        Assert.Equal(fixture.EdenLogistics.WorkshopWarehouseOre, state.EdenLogistics.WorkshopWarehouseOre);
        Assert.Equal(fixture.MeridianCargo.StationOreWarehouse, state.MeridianCargo.StationOreWarehouse);
        Assert.Equal(fixture.ResourceLedger.Revision, state.ResourceLedger.Revision);
        AssertBalance(state, "ORE_IRON", "CHARACTER", pilot.ToString("N"), Cargo, 6, 2);
    }

    private sealed class StartupClock : TimeProvider
    {
        internal TaskCompletionSource Used { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public override DateTimeOffset GetUtcNow()
        {
            Used.TrySetResult();
            return Now;
        }
    }

    private AccountStore.StoreData Fixture()
    {
        var data = new AccountStore.StoreData();
        data.Characters.Add(new AccountStore.CharacterRecord(pilot, "PILOT",
            new Character(pilot, "Pilot", false, 0, 0, 0, "new-eden-arrivals")));
        data.Characters.Add(new AccountStore.CharacterRecord(miner, "MINER",
            new Character(miner, "Miner", false, 0, 0, 0, "new-eden-arrivals")));
        data.EdenCitizens[pilot] = new EdenCitizen { Ore = 4, Alloy = 2 };
        data.EdenCitizens[miner] = new EdenCitizen { Ore = 3, Alloy = 1 };
        data.EdenDistrict.WorkshopInputOre = 2;
        data.EdenDistrict.WorkshopInputInitialized = true;
        data.EdenLogistics.QuarryBufferOre = 3;
        data.EdenLogistics.WorkshopWarehouseOre = 5;
        data.EdenLogistics.CargoBatches.Add(new EdenCargoBatch
        {
            Id = Guid.NewGuid(), RequestId = Guid.NewGuid(), CreatedByCharacterId = pilot,
            Quantity = 7, Status = "IN_TRANSIT", CreatedAt = Now.AddMinutes(-4)
        });
        data.EdenLogistics.CargoBatches.Add(new EdenCargoBatch
        {
            Id = Guid.NewGuid(), RequestId = Guid.NewGuid(), CreatedByCharacterId = miner,
            Quantity = 5, Status = "ACCEPTED", TransferredToWorkshop = 2, CreatedAt = Now.AddMinutes(-30)
        });
        data.MeridianCargo.StationOreWarehouse = 7;
        data.MeridianCargo.Shipments.Add(Shipment(pilot, "PLANET_TO_STATION", 3, "IN_TRANSIT", 2));
        data.MeridianCargo.Shipments.Add(Shipment(miner, "STATION_TO_PLANET", 2, "ARRIVED_AWAITING_PLANET_CAPACITY", 4));
        data.MeridianCargo.Shipments.Add(Shipment(pilot, "PLANET_TO_STATION", 5, "DELIVERED", 4));
        Assert.Null(ResourceLedger.Credit(data.ResourceLedger, Guid.NewGuid(), "ORE_IRON", ResourceCategory.Ore,
            "CHARACTER", pilot.ToString("N"), Cargo, 6, "EA", Now));
        Assert.Null(ResourceLedger.Reserve(data.ResourceLedger, Guid.NewGuid(), "ORE_IRON",
            "CHARACTER", pilot.ToString("N"), Cargo, 2, Now));
        return data;
    }

    private static MeridianCargoShipment Shipment(Guid owner, string direction, int quantity, string status, int leg) =>
        new() { Id = Guid.NewGuid(), RequestId = Guid.NewGuid(), CharacterId = owner, Direction = direction,
            Quantity = quantity, Status = status, RouteLeg = leg };

    private static void AssertBalance(AccountStore.StoreData data, string item, string ownerType,
        string ownerId, string location, decimal quantity, decimal reserved = 0)
    {
        var balance = data.ResourceLedger.Balances[ResourceLedgerState.Key(item, ownerType, ownerId, location)];
        Assert.Equal(quantity, balance.Quantity);
        Assert.Equal(reserved, balance.Reserved);
    }

    private string Save(string name, AccountStore.StoreData data)
    {
        var path = PathFor(name);
        File.WriteAllText(path, JsonSerializer.Serialize(data, Json));
        return path;
    }

    private string PathFor(string name) => Path.Combine(folder.FullName, name);

    private static AccountStore.StoreData Read(string path) =>
        JsonSerializer.Deserialize<AccountStore.StoreData>(File.ReadAllText(path), Json)!;

    public void Dispose() => folder.Delete(recursive: true);
}
