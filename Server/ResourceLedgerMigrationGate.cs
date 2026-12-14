using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace EternalGalaxy.Server;

// Only called explicitly on isolated files. Every publication is create-new;
// an existing save, backup, restored copy or migration output cannot be overwritten.
internal static class ResourceLedgerMigrationGate
{
    internal const int BackupVersion = 1;
    internal const string SourceFormat = "account-store-legacy-json";
    private static readonly JsonSerializerOptions StrictJson = new(JsonSerializerDefaults.Web)
    {
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        AllowDuplicateProperties = false
    };

    internal sealed record BackupMetadata(int BackupFormatVersion, string SourceFormat,
        int SourceMigrationVersion, int LedgerSchemaVersion, int TargetMigrationVersion, string Sha256);

    private sealed record Backup(BackupMetadata Metadata, byte[] SourceBytes);
    private sealed record VerifiedBackup(Backup Backup, AccountStore.StoreData Source);

    internal static BackupMetadata CreateBackup(string sourcePath, string backupPath)
    {
        byte[] sourceBytes = File.ReadAllBytes(sourcePath);
        var source = ReadSave(sourceBytes);
        RequireLegacy(source);
        var metadata = new BackupMetadata(BackupVersion, SourceFormat,
            source.ResourceLedgerMigrationVersion, source.ResourceLedger.SchemaVersion,
            ResourceLedgerMigration.CurrentVersion, Checksum(sourceBytes));
        var backup = new Backup(metadata, sourceBytes);
        AccountStore.WriteAtomically(backupPath, stream => JsonSerializer.Serialize(stream, backup, StrictJson),
            overwrite: false);
        return ReadVerifiedBackup(backupPath).Backup.Metadata;
    }

    internal static BackupMetadata Restore(string backupPath, string restoredPath)
    {
        var verified = ReadVerifiedBackup(backupPath).Backup;
        AccountStore.WriteAtomically(restoredPath, stream => stream.Write(verified.SourceBytes), overwrite: false);
        return verified.Metadata;
    }

    internal static (string? Error, string Checksum, int BalanceCount, int CargoCount) Preflight(string filePath)
    {
        var data = ReadSave(File.ReadAllBytes(filePath));
        return Preflight(data);
    }

    internal static ResourceLedgerMigrationResult Migrate(string inputPath, string backupPath, string outputPath,
        bool compatibilityAdapterInstalled, DateTimeOffset now, Action? beforeCommit = null)
    {
        var verified = ReadVerifiedBackup(backupPath);
        byte[] input = File.ReadAllBytes(inputPath);
        var data = ReadSave(input);

        if (!compatibilityAdapterInstalled)
            return Rejected("legacy-compatibility-adapter-required");

        var baseline = Preflight(verified.Source);
        if (baseline.Error is not null)
            return Rejected(baseline.Error);

        string sourceSha256 = verified.Backup.Metadata.Sha256;
        if (data.ResourceLedgerMigrationVersion == ResourceLedgerMigration.CurrentVersion)
        {
            if (data.ResourceLedgerMigrationSourceSha256 != sourceSha256
                || data.ResourceLedgerMigrationChecksum != baseline.Checksum)
                return Rejected("migration-backup-source-mismatch");

            return ResourceLedgerMigration.Apply(data, backupCreatedAndVerified: true,
                compatibilityAdapterInstalled, now);
        }

        if (Checksum(input) != sourceSha256)
            return Rejected("migration-backup-source-mismatch");

        var result = ResourceLedgerMigration.Apply(data, backupCreatedAndVerified: true,
            compatibilityAdapterInstalled, now);
        if (result.Applied)
        {
            data.ResourceLedgerMigrationSourceSha256 = sourceSha256;
            AccountStore.WriteSnapshot(outputPath, data, overwrite: false, beforeCommit);
        }
        return result;
    }

    private static (string? Error, string Checksum, int BalanceCount, int CargoCount)
        Preflight(AccountStore.StoreData data)
    {
        if (data.ResourceLedgerMigrationVersion == 0)
        {
            var owners = data.Characters.Select(entry => entry.Character.Id).ToHashSet();
            if (data.EdenCitizens.Keys.Any(owner => owner == Guid.Empty || !owners.Contains(owner))
                || data.EdenLogistics.CargoBatches.Any(batch =>
                    batch.CreatedByCharacterId != Guid.Empty && !owners.Contains(batch.CreatedByCharacterId))
                || data.MeridianCargo.Shipments.Any(shipment => !owners.Contains(shipment.CharacterId)))
                return ("migration-unknown-character-owner", "", 0, 0);
        }

        return ResourceLedgerMigration.Preflight(data);
    }

    private static VerifiedBackup ReadVerifiedBackup(string backupPath)
    {
        Backup? backup;
        try
        {
            backup = JsonSerializer.Deserialize<Backup>(File.ReadAllBytes(backupPath), StrictJson);
        }
        catch (JsonException error)
        {
            throw new InvalidDataException("migration-backup-invalid", error);
        }

        if (backup?.Metadata is not { } metadata || backup.SourceBytes is not { Length: > 0 } bytes)
            throw new InvalidDataException("migration-backup-invalid");
        if (metadata.BackupFormatVersion != BackupVersion || metadata.SourceFormat != SourceFormat
            || metadata.SourceMigrationVersion != 0
            || metadata.LedgerSchemaVersion != ResourceLedgerState.CurrentSchemaVersion
            || metadata.TargetMigrationVersion != ResourceLedgerMigration.CurrentVersion)
            throw new InvalidDataException("migration-backup-version-unsupported");
        if (metadata.Sha256 != Checksum(bytes))
            throw new InvalidDataException("migration-backup-checksum-mismatch");

        var source = ReadSave(bytes);
        RequireLegacy(source);
        return new VerifiedBackup(backup, source);
    }

    private static AccountStore.StoreData ReadSave(ReadOnlyMemory<byte> bytes)
    {
        // The unversioned legacy envelope is recognized by its account and economy sections.
        if (bytes.Span.StartsWith(new byte[] { 0xef, 0xbb, 0xbf }))
            bytes = bytes[3..];

        AccountStore.StoreData data;
        try
        {
            using var document = JsonDocument.Parse(bytes);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
                throw new InvalidDataException("migration-save-format-unsupported");

            var sections = document.RootElement.EnumerateObject()
                .ToDictionary(property => property.Name, property => property.Value.ValueKind,
                    StringComparer.OrdinalIgnoreCase);
            if (sections.GetValueOrDefault("characters") != JsonValueKind.Array
                || sections.GetValueOrDefault("edenCitizens") != JsonValueKind.Object
                || sections.GetValueOrDefault("edenDistrict") != JsonValueKind.Object)
                throw new InvalidDataException("migration-save-format-unsupported");

            data = document.RootElement.Deserialize<AccountStore.StoreData>(StrictJson)
                ?? throw new InvalidDataException("migration-save-format-unsupported");
        }
        catch (JsonException error)
        {
            throw new InvalidDataException("migration-save-format-unsupported", error);
        }
        catch (ArgumentException error)
        {
            throw new InvalidDataException("migration-save-format-unsupported", error);
        }

        if (data.ResourceLedger is null
            || data.ResourceLedger.SchemaVersion != ResourceLedgerState.CurrentSchemaVersion)
            throw new InvalidDataException("unsupported-ledger-schema");
        if (data.ResourceLedgerMigrationVersion is < 0 or > ResourceLedgerMigration.CurrentVersion)
            throw new InvalidDataException("unsupported-migration-version");
        if (data.Characters is null || data.Characters.Any(entry => entry?.Character is null)
            || data.EdenCitizens is null || data.EdenCitizens.Values.Any(citizen => citizen is null)
            || data.EdenDistrict is null || data.EdenLogistics?.CargoBatches is null
            || data.EdenLogistics.CargoBatches.Any(batch => batch is null)
            || data.MeridianCargo?.Shipments is null || data.MeridianCargo.Shipments.Any(shipment => shipment is null)
            || data.ResourceLedger.Balances is null || data.ResourceLedger.Transactions is null)
            throw new InvalidDataException("migration-save-format-unsupported");

        return data;
    }

    private static void RequireLegacy(AccountStore.StoreData data)
    {
        if (data.ResourceLedgerMigrationVersion != 0)
            throw new InvalidDataException("migration-source-is-not-legacy");
    }

    private static ResourceLedgerMigrationResult Rejected(string error) =>
        new(false, false, error, "", 0, 0);

    private static string Checksum(ReadOnlySpan<byte> bytes) =>
        Convert.ToHexString(SHA256.HashData(bytes));
}
