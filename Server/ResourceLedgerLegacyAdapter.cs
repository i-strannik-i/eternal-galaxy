using System.Security.Cryptography;
using System.Text;

namespace EternalGalaxy.Server;

// Compatibility boundary for legacy New Eden economy fields.
// The ledger remains authoritative; legacy integers are temporary projections only.
internal static class ResourceLedgerLegacyAdapter
{
    private const string CharacterCargo = "NEW_EDEN_CITIZEN_CARGO";
    private const string DistrictOwner = "NEW_EDEN_DISTRICT_01";
    private const string LogisticsOwner = "NEW_EDEN_LOGISTICS";
    private const string DistrictMarket = "NEW_EDEN_MARKET";
    private const string QuarryBuffer = "NEW_EDEN_QUARRY_BUFFER";
    private const string WorkshopWarehouse = "NEW_EDEN_WORKSHOP_WAREHOUSE";
    private const string WorkshopInput = "NEW_EDEN_WORKSHOP_INPUT";

    internal sealed record EconomyProjection(int CitizenOre, int CitizenAlloy,
        int DistrictOre, int DistrictAlloy, int WorkshopInputOre);

    internal sealed record LogisticsProjection(int QuarryBufferOre, int WorkshopWarehouseOre);

    internal static EconomyProjection ProjectEconomy(AccountStore.StoreData data,
        Guid characterId, EdenCitizen citizen)
    {
        citizen.Ore = ToLegacyInt(Read(data.ResourceLedger, "LEGACY_ORE_MIX",
            "CHARACTER", characterId.ToString("N"), CharacterCargo));
        citizen.Alloy = ToLegacyInt(Read(data.ResourceLedger, "LEGACY_ALLOY_MIX",
            "CHARACTER", characterId.ToString("N"), CharacterCargo));
        data.EdenDistrict.OreStock = ToLegacyInt(Read(data.ResourceLedger, "LEGACY_ORE_MIX",
            "DISTRICT", DistrictOwner, DistrictMarket));
        data.EdenDistrict.AlloyStock = ToLegacyInt(Read(data.ResourceLedger, "LEGACY_ALLOY_MIX",
            "DISTRICT", DistrictOwner, DistrictMarket));
        data.EdenDistrict.WorkshopInputOre = ToLegacyInt(Read(data.ResourceLedger, "LEGACY_ORE_MIX",
            "WORKSHOP", DistrictOwner, WorkshopInput));

        return new EconomyProjection(citizen.Ore, citizen.Alloy, data.EdenDistrict.OreStock,
            data.EdenDistrict.AlloyStock, data.EdenDistrict.WorkshopInputOre);
    }

    internal static LogisticsProjection ProjectLogistics(AccountStore.StoreData data)
    {
        data.EdenLogistics.QuarryBufferOre = ToLegacyInt(Read(data.ResourceLedger, "LEGACY_ORE_MIX",
            "LOGISTICS", LogisticsOwner, QuarryBuffer));
        data.EdenLogistics.WorkshopWarehouseOre = ToLegacyInt(Read(data.ResourceLedger, "LEGACY_ORE_MIX",
            "LOGISTICS", LogisticsOwner, WorkshopWarehouse));
        return new LogisticsProjection(data.EdenLogistics.QuarryBufferOre,
            data.EdenLogistics.WorkshopWarehouseOre);
    }

    internal static string? CommitEconomy(AccountStore.StoreData data, Guid characterId,
        EconomyProjection before, EdenCitizen citizen, DateTimeOffset now)
    {
        ResourceLedgerState candidate = Clone(data.ResourceLedger);
        string owner = characterId.ToString("N");
        string? error =
            Adjust(candidate, "LEGACY_ORE_MIX", "CHARACTER", owner, CharacterCargo,
                before.CitizenOre, citizen.Ore, now)
            ?? Adjust(candidate, "LEGACY_ALLOY_MIX", "CHARACTER", owner, CharacterCargo,
                before.CitizenAlloy, citizen.Alloy, now)
            ?? Adjust(candidate, "LEGACY_ORE_MIX", "DISTRICT", DistrictOwner, DistrictMarket,
                before.DistrictOre, data.EdenDistrict.OreStock, now)
            ?? Adjust(candidate, "LEGACY_ALLOY_MIX", "DISTRICT", DistrictOwner, DistrictMarket,
                before.DistrictAlloy, data.EdenDistrict.AlloyStock, now)
            ?? Adjust(candidate, "LEGACY_ORE_MIX", "WORKSHOP", DistrictOwner, WorkshopInput,
                before.WorkshopInputOre, data.EdenDistrict.WorkshopInputOre, now);
        if (error is not null)
            return error;

        string? invariantError = ResourceLedger.ValidateInvariants(candidate);
        if (invariantError is not null)
            return invariantError;

        data.ResourceLedger = candidate;
        citizen.Ore = 0;
        citizen.Alloy = 0;
        data.EdenDistrict.OreStock = 0;
        data.EdenDistrict.AlloyStock = 0;
        data.EdenDistrict.WorkshopInputOre = 0;
        return null;
    }

    internal static string? CommitLogistics(AccountStore.StoreData data,
        LogisticsProjection before, DateTimeOffset now)
    {
        ResourceLedgerState candidate = Clone(data.ResourceLedger);
        string? error =
            Adjust(candidate, "LEGACY_ORE_MIX", "LOGISTICS", LogisticsOwner, QuarryBuffer,
                before.QuarryBufferOre, data.EdenLogistics.QuarryBufferOre, now)
            ?? Adjust(candidate, "LEGACY_ORE_MIX", "LOGISTICS", LogisticsOwner, WorkshopWarehouse,
                before.WorkshopWarehouseOre, data.EdenLogistics.WorkshopWarehouseOre, now);
        if (error is not null)
            return error;

        string? invariantError = ResourceLedger.ValidateInvariants(candidate);
        if (invariantError is not null)
            return invariantError;

        data.ResourceLedger = candidate;
        data.EdenLogistics.QuarryBufferOre = 0;
        data.EdenLogistics.WorkshopWarehouseOre = 0;
        return null;
    }

    internal static int ProjectedCitizenOre(ResourceLedgerState ledger, Guid characterId) =>
        ToLegacyInt(Read(ledger, "LEGACY_ORE_MIX", "CHARACTER", characterId.ToString("N"), CharacterCargo));

    private static decimal Read(ResourceLedgerState ledger, string itemId, string ownerType,
        string ownerId, string locationId) =>
        ledger.Balances.TryGetValue(ResourceLedgerState.Key(itemId, ownerType, ownerId, locationId),
            out ResourceBalance? balance) ? balance.Quantity : 0m;

    private static string? Adjust(ResourceLedgerState ledger, string itemId, string ownerType,
        string ownerId, string locationId, int before, int after, DateTimeOffset now)
    {
        int delta = after - before;
        if (delta == 0) return null;
        Guid requestId = Guid.NewGuid();
        return delta > 0
            ? ResourceLedger.Credit(ledger, requestId, itemId, ResourceCategory.Legacy,
                ownerType, ownerId, locationId, delta, "EA", now, "LEGACY_ADAPTER_CREDIT")
            : ResourceLedger.Consume(ledger, requestId, itemId, ownerType,
                ownerId, locationId, -delta, now);
    }

    internal static string? CommitCargoReservation(AccountStore.StoreData data, EdenCargoBatch batch,
        DateTimeOffset now)
    {
        if (batch.Id == Guid.Empty || batch.CreatedByCharacterId == Guid.Empty
            || batch.Quantity <= 0 || batch.Resource != "ORE")
            return "invalid-ledger-cargo-batch";

        ResourceLedgerState candidate = Clone(data.ResourceLedger);
        string characterOwner = batch.CreatedByCharacterId.ToString("N");
        string? error = ResourceLedger.Consume(candidate,
            StableRequestId(batch.Id, "RESERVE_BUFFER"), "LEGACY_ORE_MIX",
            "LOGISTICS", LogisticsOwner, QuarryBuffer, batch.Quantity, now)
            ?? ResourceLedger.Credit(candidate,
                StableRequestId(batch.Id, "CREDIT_BATCH"), "LEGACY_ORE_MIX",
                ResourceCategory.Legacy, "CHARACTER", characterOwner,
                "NEW_EDEN_CARGO_READY", batch.Quantity, "EA", now, "CARGO_BATCH_RESERVATION");
        if (error is not null)
            return error;

        string? invariantError = ResourceLedger.ValidateInvariants(candidate);
        if (invariantError is not null)
            return invariantError;

        data.ResourceLedger = candidate;
        batch.LedgerManaged = true;
        data.EdenLogistics.QuarryBufferOre = 0;
        data.EdenLogistics.WorkshopWarehouseOre = 0;
        return null;
    }

    private static Guid StableRequestId(Guid batchId, string operation)
    {
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(
            $"ETERNAL_GALAXY:{batchId:N}:{operation}"));
        return new Guid(hash.AsSpan(0, 16));
    }



    internal static string? CommitQuarryProduction(AccountStore.StoreData data,
        long unitsMinedBefore, DateTimeOffset now)
    {
        long produced = data.EdenLogistics.RomanUnitsMined - unitsMinedBefore;
        if (produced <= 0) return null;
        ResourceLedgerState candidate = Clone(data.ResourceLedger);
        string? error = ResourceLedger.Credit(candidate,
            StableRequestId(GuidFromLong(data.EdenLogistics.RomanMiningTick), "QUARRY_PRODUCTION_" + produced),
            "LEGACY_ORE_MIX", ResourceCategory.Legacy, "LOGISTICS", LogisticsOwner,
            QuarryBuffer, produced, "EA", now, "NEW_EDEN_QUARRY_PRODUCTION");
        if (error is not null) return error;
        string? invariantError = ResourceLedger.ValidateInvariants(candidate);
        if (invariantError is not null) return invariantError;
        data.ResourceLedger = candidate;
        return null;
    }

    private static Guid GuidFromLong(long value)
    {
        byte[] bytes = new byte[16];
        BitConverter.GetBytes(value).CopyTo(bytes, 0);
        return new Guid(bytes);
    }

    internal sealed record CargoTransportState(string Status, int TransferredToWorkshop);

    internal static Dictionary<Guid, CargoTransportState> CaptureCargoTransport(EdenLogisticsState logistics) =>
        logistics.CargoBatches.ToDictionary(x => x.Id,
            x => new CargoTransportState(x.Status, x.TransferredToWorkshop));

    internal static string? CommitTransportTransitions(AccountStore.StoreData data,
        IReadOnlyDictionary<Guid, CargoTransportState> before, DateTimeOffset now)
    {
        ResourceLedgerState candidate = Clone(data.ResourceLedger);
        foreach (EdenCargoBatch batch in data.EdenLogistics.CargoBatches)
        {
            if (!batch.LedgerManaged || !before.TryGetValue(batch.Id, out CargoTransportState? prior))
                continue;

            string batchOwnerType = batch.CreatedByCharacterId == Guid.Empty ? "SYSTEM" : "CHARACTER";
            string batchOwnerId = batch.CreatedByCharacterId == Guid.Empty
                ? LogisticsOwner : batch.CreatedByCharacterId.ToString("N");
            string[] route = ["NEW_EDEN_CARGO_READY", "NEW_EDEN_CARGO_ASSIGNED",
                "NEW_EDEN_CARGO_CARRIER", "NEW_EDEN_CARGO_TRANSIT", "NEW_EDEN_CARGO_DELIVERY"];
            int targetStage = batch.Status switch
            {
                "READY_FOR_PICKUP" => 0,
                "ASSIGNED_TO_CARRIER" => 1,
                "LOADED" => 2,
                "IN_TRANSIT" => 3,
                "DELIVERED" or "ACCEPTED" => 4,
                _ => -1
            };

            if (targetStage >= 0 && (batch.Status != "ACCEPTED" || prior.Status != "ACCEPTED"))
            {
                int currentStage = -1;
                for (int i = 0; i < route.Length; i++)
                {
                    if (ResourceLedger.Available(candidate, "LEGACY_ORE_MIX", batchOwnerType,
                        batchOwnerId, route[i]) >= batch.Quantity)
                    {
                        currentStage = i;
                        break;
                    }
                }
                if (currentStage < 0 && batch.Quantity > 0)
                    return "cargo-ledger-balance-not-found:" + batch.Id.ToString("N");
                if (currentStage > targetStage)
                    return "cargo-ledger-state-regression:" + batch.Id.ToString("N");
                for (int i = currentStage; i < targetStage; i++)
                {
                    string? moveError = ResourceLedger.Transfer(candidate,
                        StableRequestId(batch.Id, "MOVE_" + i + "_TO_" + (i + 1)),
                        "LEGACY_ORE_MIX", batchOwnerType, batchOwnerId,
                        route[i], route[i + 1], batch.Quantity, now);
                    if (moveError is not null) return moveError;
                }
            }

            if (batch.Status == "ACCEPTED" && prior.Status != "ACCEPTED")
            {
                string? error = ResourceLedger.Consume(candidate,
                    StableRequestId(batch.Id, "ACCEPT_CONSUME"), "LEGACY_ORE_MIX",
                    batchOwnerType, batchOwnerId, "NEW_EDEN_CARGO_DELIVERY", batch.Quantity, now)
                    ?? ResourceLedger.Credit(candidate,
                        StableRequestId(batch.Id, "ACCEPT_WAREHOUSE"), "LEGACY_ORE_MIX",
                        ResourceCategory.Legacy, "LOGISTICS", LogisticsOwner,
                        WorkshopWarehouse, batch.Quantity, "EA", now, "CARGO_ACCEPTANCE");
                if (error is not null) return error;
            }

            int transferDelta = batch.TransferredToWorkshop - prior.TransferredToWorkshop;
            if (transferDelta > 0)
            {
                string? error = ResourceLedger.Consume(candidate,
                    StableRequestId(batch.Id, "WORKSHOP_CONSUME_" + batch.TransferredToWorkshop),
                    "LEGACY_ORE_MIX", "LOGISTICS", LogisticsOwner, WorkshopWarehouse,
                    transferDelta, now)
                    ?? ResourceLedger.Credit(candidate,
                        StableRequestId(batch.Id, "WORKSHOP_CREDIT_" + batch.TransferredToWorkshop),
                        "LEGACY_ORE_MIX", ResourceCategory.Legacy, "WORKSHOP", DistrictOwner,
                        WorkshopInput, transferDelta, "EA", now, "WORKSHOP_INPUT_TRANSFER");
                if (error is not null) return error;
            }
        }

        string? invariantError = ResourceLedger.ValidateInvariants(candidate);
        if (invariantError is not null) return invariantError;
        data.ResourceLedger = candidate;
        ProjectLogistics(data);
        data.EdenDistrict.WorkshopInputOre = ToLegacyInt(Read(candidate, "LEGACY_ORE_MIX",
            "WORKSHOP", DistrictOwner, WorkshopInput));
        return null;
    }

    private static int ToLegacyInt(decimal value) =>
        value <= 0m ? 0 : value >= int.MaxValue ? int.MaxValue : decimal.ToInt32(value);

    private static ResourceLedgerState Clone(ResourceLedgerState source) =>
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
