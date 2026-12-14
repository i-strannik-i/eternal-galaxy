using System.Security.Cryptography;
using System.Text;

namespace EternalGalaxy.Server;

internal sealed record ResourceLedgerMigrationResult(bool Applied, bool AlreadyApplied,
    string? Error, string Checksum, int MigratedBalanceCount, int MigratedCargoBatchCount);

internal static class ResourceLedgerMigration
{
    internal const int CurrentVersion = 1;
    private const string DistrictOwner = "NEW_EDEN_DISTRICT_01";

    private sealed record SourceBalance(string SourceKey, string ItemId, ResourceCategory Category,
        string OwnerType, string OwnerId, string LocationId, decimal Quantity, string Unit);
    private sealed record SourceBatch(EdenCargoBatch Batch, string LocationId);

    // This is a read-only preflight. It rejects ambiguous cargo states before any source field is changed.
    internal static (string? Error, string Checksum, int BalanceCount, int CargoCount) Preflight(
        AccountStore.StoreData data)
    {
        if (data.ResourceLedgerMigrationVersion is < 0 or > CurrentVersion)
            return ("unsupported-migration-version", "", 0, 0);
        if (data.ResourceLedger is null || data.ResourceLedger.SchemaVersion != ResourceLedgerState.CurrentSchemaVersion)
            return ("unsupported-ledger-schema", "", 0, 0);
        if (data.ResourceLedger.Balances.Values.Any(balance => balance is null || !Enum.IsDefined(balance.Category)
                || string.IsNullOrWhiteSpace(balance.OwnerType))
            || data.ResourceLedger.Transactions.Values.Any(transaction => transaction?.PayloadHash is null))
            return ("invalid-migration-ledger-record", "", 0, 0);

        string? invariantError = ResourceLedger.ValidateInvariants(data.ResourceLedger);
        if (invariantError is not null)
            return (invariantError, data.ResourceLedgerMigrationChecksum, 0, 0);

        if (data.ResourceLedgerMigrationVersion == CurrentVersion)
        {
            if (data.ResourceLedger.Revision < data.ResourceLedgerMigrationLedgerRevision)
                return ("migration-ledger-revision-regressed", data.ResourceLedgerMigrationChecksum, 0, 0);
            // The migration checksum is a one-time baseline. Normal post-migration ledger
            // transactions legitimately change balances and revisions, so compare the snapshot
            // checksum only while the ledger is still at the exact migration revision.
            if (data.ResourceLedger.Revision == data.ResourceLedgerMigrationLedgerRevision)
            {
                string actualLedgerChecksum = ComputeLedgerChecksum(data.ResourceLedger);
                if (!string.Equals(actualLedgerChecksum, data.ResourceLedgerMigrationLedgerChecksum, StringComparison.Ordinal))
                    return ("migration-ledger-checksum-mismatch", data.ResourceLedgerMigrationChecksum, 0, 0);
            }
            return (null, data.ResourceLedgerMigrationChecksum, data.ResourceLedger.Balances.Count, 0);
        }

        foreach (EdenCitizen citizen in data.EdenCitizens.Values)
            if (citizen.Ore < 0 || citizen.Alloy < 0)
                return ("negative-legacy-citizen-balance", "", 0, 0);

        EdenDistrict district = data.EdenDistrict;
        if (district.OreStock < 0 || district.AlloyStock < 0 || district.WorkshopInputOre < 0
            || data.EdenLogistics.QuarryBufferOre < 0 || data.EdenLogistics.WorkshopWarehouseOre < 0
            || data.MeridianCargo.StationOreWarehouse < 0)
            return ("negative-legacy-stock", "", 0, 0);

        var batchIds = new HashSet<Guid>();
        var batchRequests = new HashSet<Guid>();
        foreach (EdenCargoBatch batch in data.EdenLogistics.CargoBatches)
        {
            if (batch.Resource != "ORE" || batch.Quantity <= 0)
                return ("unsupported-legacy-cargo-resource-or-quantity", "", 0, 0);
            if (batch.Status is not ("READY_FOR_PICKUP" or "ASSIGNED_TO_CARRIER" or "LOADED"
                or "IN_TRANSIT" or "DELIVERED" or "ACCEPTED"))
                return ("unknown-legacy-cargo-status", "", 0, 0);
            if (batch.Status != "ACCEPTED" && batch.Id == Guid.Empty)
                return ("legacy-cargo-missing-id", "", 0, 0);
            if ((batch.Id != Guid.Empty && !batchIds.Add(batch.Id))
                || (batch.RequestId != Guid.Empty && !batchRequests.Add(batch.RequestId)))
                return ("duplicate-legacy-cargo", "", 0, 0);
            if (batch.Source != "NEW_EDEN_QUARRY_BUFFER" || batch.Destination != "WORKSHOP_WAREHOUSE")
                return ("invalid-legacy-cargo-location", "", 0, 0);
            if (batch.LedgerManaged || batch.TransferredToWorkshop < 0
                || batch.TransferredToWorkshop > batch.Quantity
                || (batch.Status != "ACCEPTED" && batch.TransferredToWorkshop != 0))
                return ("invalid-legacy-cargo-reservation", "", 0, 0);
        }

        var shipmentIds = new HashSet<Guid>();
        var requestIds = new HashSet<Guid>();
        foreach (MeridianCargoShipment shipment in data.MeridianCargo.Shipments)
        {
            if (shipment.Id == Guid.Empty || !shipmentIds.Add(shipment.Id)
                || shipment.RequestId == Guid.Empty || !requestIds.Add(shipment.RequestId)
                || shipment.CharacterId == Guid.Empty || shipment.Resource != "ORE"
                || shipment.LedgerManaged || shipment.Quantity <= 0
                || !MeridianLogistics.IsCargoStatusAtLeg(shipment.Direction, shipment.Status, shipment.RouteLeg))
                return ("invalid-legacy-meridian-shipment", "", 0, 0);
        }

        List<SourceBalance> balances = BuildBalances(data);
        List<SourceBatch> batches = BuildBatches(data);
        foreach (SourceBalance balance in balances)
        {
            if (HasExistingCredit(data.ResourceLedger, balance.SourceKey, balance.ItemId,
                balance.OwnerType, balance.OwnerId, balance.LocationId))
                return ("migration-ledger-source-overlap", "", 0, 0);
        }
        foreach (SourceBatch source in batches.Where(x => x.Batch.Status != "ACCEPTED"))
        {
            var batch = source.Batch;
            string ownerType = batch.CreatedByCharacterId == Guid.Empty ? "SYSTEM" : "CHARACTER";
            string ownerId = batch.CreatedByCharacterId == Guid.Empty
                ? "NEW_EDEN_LOGISTICS" : batch.CreatedByCharacterId.ToString("N");
            if (HasExistingCredit(data.ResourceLedger, $"cargo:{batch.Id:N}", "LEGACY_ORE_MIX",
                ownerType, ownerId, source.LocationId))
                return ("migration-ledger-source-overlap", "", 0, 0);
        }

        string checksum = ComputeChecksum(balances, batches);
        return (null, checksum, balances.Count(x => x.Quantity > 0m), batches.Count);
    }

    private static bool HasExistingCredit(ResourceLedgerState ledger, string sourceKey, string itemId,
        string ownerType, string ownerId, string locationId) =>
        ledger.Transactions.ContainsKey(StableRequestId(sourceKey))
        || (ledger.Balances.TryGetValue(ResourceLedgerState.Key(itemId, ownerType, ownerId, locationId),
            out var existing) && existing.Quantity > 0m);

    // In-memory transformation. The file-level gate verifies the backup before calling it.
    // The compatibility adapter must also be installed before legacy API writes are redirected.
    internal static ResourceLedgerMigrationResult Apply(AccountStore.StoreData data,
        bool backupCreatedAndVerified, bool compatibilityAdapterInstalled, DateTimeOffset now)
    {
        if (!backupCreatedAndVerified)
            return new(false, false, "migration-backup-required", "", 0, 0);
        if (!compatibilityAdapterInstalled)
            return new(false, false, "legacy-compatibility-adapter-required", "", 0, 0);

        var preflight = Preflight(data);
        if (preflight.Error is not null)
            return new(false, false, preflight.Error, preflight.Checksum, 0, 0);

        if (data.ResourceLedgerMigrationVersion >= CurrentVersion)
        {
            if (!string.Equals(data.ResourceLedgerMigrationChecksum, preflight.Checksum, StringComparison.Ordinal))
                return new(false, true, "migration-checksum-mismatch", preflight.Checksum, 0, 0);
            return new(false, true, null, preflight.Checksum, preflight.BalanceCount, 0);
        }

        List<SourceBalance> balances = BuildBalances(data);
        List<SourceBatch> batches = BuildBatches(data);
        string checksum = ComputeChecksum(balances, batches);
        if (!string.Equals(checksum, preflight.Checksum, StringComparison.Ordinal))
            return new(false, false, "migration-source-changed-during-preflight", checksum, 0, 0);

        // Work against a detached ledger so any validation failure leaves the source snapshot untouched.
        ResourceLedgerState candidate = CloneLedger(data.ResourceLedger);
        int migratedBalances = 0;
        foreach (SourceBalance source in balances.Where(x => x.Quantity > 0m))
        {
            string? error = ResourceLedger.Credit(candidate, StableRequestId(source.SourceKey),
                source.ItemId, source.Category, source.OwnerType, source.OwnerId, source.LocationId,
                source.Quantity, source.Unit, now, "LEGACY_MIGRATION");
            if (error is not null)
                return new(false, false, error, checksum, 0, 0);
            migratedBalances++;
        }

        foreach (SourceBatch source in batches)
        {
            EdenCargoBatch batch = source.Batch;
            if (batch.Status == "ACCEPTED")
                continue; // Already represented in warehouse and/or workshop-input balances.
            string ownerType = batch.CreatedByCharacterId == Guid.Empty ? "SYSTEM" : "CHARACTER";
            string ownerId = batch.CreatedByCharacterId == Guid.Empty
                ? "NEW_EDEN_LOGISTICS" : batch.CreatedByCharacterId.ToString("N");
            string sourceKey = $"cargo:{batch.Id:N}";
            string? error = ResourceLedger.Credit(candidate, StableRequestId(sourceKey),
                "LEGACY_ORE_MIX", ResourceCategory.Legacy, ownerType, ownerId, source.LocationId,
                batch.Quantity, "EA", now, "LEGACY_CARGO_MIGRATION");
            if (error is not null)
                return new(false, false, error, checksum, 0, 0);
        }

        string? invariantError = ResourceLedger.ValidateInvariants(candidate);
        if (invariantError is not null)
            return new(false, false, invariantError, checksum, 0, 0);

        // Commit only after every source record and ledger invariant has passed.
        data.ResourceLedger = candidate;
        foreach (EdenCitizen citizen in data.EdenCitizens.Values)
        {
            citizen.Ore = 0;
            citizen.Alloy = 0;
        }
        data.EdenDistrict.OreStock = 0;
        data.EdenDistrict.AlloyStock = 0;
        data.EdenDistrict.WorkshopInputOre = 0;
        data.EdenLogistics.QuarryBufferOre = 0;
        data.EdenLogistics.WorkshopWarehouseOre = 0;
        data.MeridianCargo.StationOreWarehouse = 0;
        foreach (SourceBatch source in batches)
        {
            if (source.Batch.Status == "ACCEPTED")
                continue;
            source.Batch.Resource = "LEGACY_ORE_MIX";
            source.Batch.LedgerManaged = true;
        }
        foreach (MeridianCargoShipment shipment in data.MeridianCargo.Shipments)
            shipment.LedgerManaged = true;
        data.ResourceLedgerMigrationVersion = CurrentVersion;
        data.ResourceLedgerMigrationChecksum = checksum;
        data.ResourceLedgerMigrationLedgerChecksum = ComputeLedgerChecksum(candidate);
        data.ResourceLedgerMigrationLedgerRevision = candidate.Revision;
        return new(true, false, null, checksum, migratedBalances,
            batches.Count(x => x.Batch.Status != "ACCEPTED"));
    }

    private static List<SourceBalance> BuildBalances(AccountStore.StoreData data)
    {
        var result = new List<SourceBalance>();
        foreach (var pair in data.EdenCitizens.OrderBy(x => x.Key))
        {
            string owner = pair.Key.ToString("N");
            Add(result, $"citizen:{owner}:ore", "LEGACY_ORE_MIX", ResourceCategory.Legacy,
                "CHARACTER", owner, "NEW_EDEN_CITIZEN_CARGO", pair.Value.Ore);
            Add(result, $"citizen:{owner}:alloy", "LEGACY_ALLOY_MIX", ResourceCategory.Legacy,
                "CHARACTER", owner, "NEW_EDEN_CITIZEN_CARGO", pair.Value.Alloy);
        }
        Add(result, "district:ore", "LEGACY_ORE_MIX", ResourceCategory.Legacy,
            "DISTRICT", DistrictOwner, "NEW_EDEN_MARKET", data.EdenDistrict.OreStock);
        Add(result, "district:alloy", "LEGACY_ALLOY_MIX", ResourceCategory.Legacy,
            "DISTRICT", DistrictOwner, "NEW_EDEN_MARKET", data.EdenDistrict.AlloyStock);
        Add(result, "logistics:quarry-buffer", "LEGACY_ORE_MIX", ResourceCategory.Legacy,
            "LOGISTICS", "NEW_EDEN_LOGISTICS", "NEW_EDEN_QUARRY_BUFFER", data.EdenLogistics.QuarryBufferOre);
        Add(result, "logistics:workshop-warehouse", "LEGACY_ORE_MIX", ResourceCategory.Legacy,
            "LOGISTICS", "NEW_EDEN_LOGISTICS", "NEW_EDEN_WORKSHOP_WAREHOUSE", data.EdenLogistics.WorkshopWarehouseOre);
        Add(result, "district:workshop-input", "LEGACY_ORE_MIX", ResourceCategory.Legacy,
            "WORKSHOP", DistrictOwner, "NEW_EDEN_WORKSHOP_INPUT", data.EdenDistrict.WorkshopInputOre);
        Add(result, "meridian:station-ore-warehouse", "LEGACY_ORE_MIX", ResourceCategory.Legacy,
            "STATION", "MERIDIAN", "MERIDIAN_STATION_ORE_WAREHOUSE",
            data.MeridianCargo.StationOreWarehouse);
        foreach (MeridianCargoShipment shipment in data.MeridianCargo.Shipments
            .Where(x => x.Status != "DELIVERED"))
        {
            IReadOnlyList<string> route = MeridianLogistics.CargoRoute(shipment.Direction);
            string sourceKey = $"meridian-shipment:{shipment.Id:N}:{shipment.RequestId:N}:{shipment.CharacterId:N}:{shipment.Direction}:{shipment.RouteLeg}:{shipment.Status}";
            Add(result, sourceKey, "LEGACY_ORE_MIX", ResourceCategory.Legacy,
                "CHARACTER", shipment.CharacterId.ToString("N"), route[shipment.RouteLeg],
                shipment.Quantity);
        }
        return result;
    }

    private static List<SourceBatch> BuildBatches(AccountStore.StoreData data) =>
        data.EdenLogistics.CargoBatches
            .OrderBy(x => x.CreatedAt).ThenBy(x => x.Id)
            .Select(batch => new SourceBatch(batch, batch.Status switch
            {
                "READY_FOR_PICKUP" => "NEW_EDEN_CARGO_READY",
                "ASSIGNED_TO_CARRIER" => "NEW_EDEN_CARGO_ASSIGNED",
                "LOADED" => "NEW_EDEN_CARGO_CARRIER",
                "IN_TRANSIT" => "NEW_EDEN_CARGO_TRANSIT",
                "DELIVERED" => "NEW_EDEN_CARGO_DELIVERY",
                "ACCEPTED" => "NEW_EDEN_CARGO_ACCEPTED_ALREADY_ACCOUNTED",
                _ => ""
            })).ToList();

    private static void Add(List<SourceBalance> target, string sourceKey, string itemId,
        ResourceCategory category, string ownerType, string ownerId, string location, int quantity)
    {
        if (quantity > 0)
            target.Add(new SourceBalance(sourceKey, itemId, category, ownerType, ownerId, location, quantity, "EA"));
    }

    private static string ComputeChecksum(IEnumerable<SourceBalance> balances, IEnumerable<SourceBatch> batches)
    {
        var lines = balances.OrderBy(x => x.SourceKey, StringComparer.Ordinal)
            .Select(x => $"{x.SourceKey}|{x.ItemId}|{x.OwnerType}|{x.OwnerId}|{x.LocationId}|{x.Quantity}|{x.Unit}")
            .Concat(batches.OrderBy(x => x.Batch.Id).Select(x =>
            {
                EdenCargoBatch b = x.Batch;
                return $"cargo:{b.Id:N}|{b.RequestId:N}|{b.CreatedByCharacterId:N}|{b.Resource}|{b.Quantity}|{x.LocationId}|{b.Status}|{b.CreatedAt:O}|{b.DispatchRequestId:N}|{b.DispatcherNpcId}|{b.CarrierNpcId}|{b.AssignedAt:O}|{b.LoadedAt:O}|{b.InTransitAt:O}|{b.DeliveredAt:O}|{b.AcceptedAt:O}";
            }));
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join("\n", lines))));
    }

    private static string ComputeLedgerChecksum(ResourceLedgerState ledger)
    {
        var lines = ledger.Balances.OrderBy(x => x.Key, StringComparer.Ordinal)
            .Select(x => $"{x.Key}|{x.Value.Category}|{x.Value.Quantity}|{x.Value.Reserved}|{x.Value.Unit}|{x.Value.Revision}")
            .Concat(ledger.Transactions.OrderBy(x => x.Key)
                .Select(x => $"{x.Key:N}|{x.Value.PayloadHash}|{x.Value.Operation}|{x.Value.Result}"));
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join("\\n", lines))));
    }

    private static Guid StableRequestId(string key)
    {
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes("ETERNAL-GALAXY-RESOURCE-MIGRATION:" + key));
        return new Guid(hash.AsSpan(0, 16));
    }

    private static ResourceLedgerState CloneLedger(ResourceLedgerState source) =>
        new()
        {
            SchemaVersion = source.SchemaVersion,
            Revision = source.Revision,
            Balances = source.Balances.ToDictionary(x => x.Key, x => new ResourceBalance
            {
                ItemId = x.Value.ItemId, Category = x.Value.Category, OwnerType = x.Value.OwnerType,
                OwnerId = x.Value.OwnerId, LocationId = x.Value.LocationId, Quantity = x.Value.Quantity,
                Reserved = x.Value.Reserved, Unit = x.Value.Unit, Revision = x.Value.Revision
            }, StringComparer.Ordinal),
            Transactions = source.Transactions.ToDictionary(x => x.Key, x => new ResourceLedgerTransaction
            {
                RequestId = x.Value.RequestId, PayloadHash = x.Value.PayloadHash,
                Operation = x.Value.Operation, CreatedAt = x.Value.CreatedAt, Result = x.Value.Result
            })
        };
}
