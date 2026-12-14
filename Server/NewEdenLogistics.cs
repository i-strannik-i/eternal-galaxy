namespace EternalGalaxy.Server;

// Server-owned quarry buffer and persistent cargo batches. All transitions happen under AccountStore's lock.
internal sealed class EdenLogisticsState
{
    public const int QuarryBufferCapacity = 12;
    public const int MaxCargoBatchUnits = 4;
    public const int WorkshopWarehouseCapacity = 24;
    public const int WorkshopInputCapacity = 12;
    public int QuarryBufferOre { get; set; }
    public int WorkshopWarehouseOre { get; set; }
    public int WorkshopWarehouseCapacityValue { get; set; } = WorkshopWarehouseCapacity;
    public int WorkshopInputTransferred { get; set; }
    public long RomanMiningTick { get; set; }
    public long RomanUnitsMined { get; set; }
    public List<EdenCargoBatch> CargoBatches { get; set; } = [];
}

internal sealed class EdenCargoBatch
{
    public Guid Id { get; set; }
    public Guid RequestId { get; set; }
    public Guid CreatedByCharacterId { get; set; }
    public string Resource { get; set; } = "ORE";
    public bool LedgerManaged { get; set; }
    public int Quantity { get; set; }
    public int TransferredToWorkshop { get; set; }
    public string Source { get; set; } = "NEW_EDEN_QUARRY_BUFFER";
    public string Destination { get; set; } = "WORKSHOP_WAREHOUSE";
    public string Status { get; set; } = "READY_FOR_PICKUP";
    public DateTimeOffset CreatedAt { get; set; }
    public Guid? DispatchRequestId { get; set; }
    public string? DispatcherNpcId { get; set; }
    public string? CarrierNpcId { get; set; }
    public DateTimeOffset? AssignedAt { get; set; }
    public DateTimeOffset? LoadedAt { get; set; }
    public DateTimeOffset? InTransitAt { get; set; }
    public DateTimeOffset? DeliveredAt { get; set; }
    public DateTimeOffset? AcceptedAt { get; set; }
}

internal sealed record EdenCargoBatchSnapshot(
    Guid Id, Guid RequestId, string Resource, int Quantity, string Source,
    string Destination, string Status, DateTimeOffset CreatedAt,
    string? DispatcherNpcId, string? CarrierNpcId, DateTimeOffset? AssignedAt,
    DateTimeOffset? LoadedAt, DateTimeOffset? InTransitAt, DateTimeOffset? DeliveredAt, DateTimeOffset? AcceptedAt);

internal sealed record EdenLogisticsSnapshot(
    string QuarryOperatorNpcId,
    string QuarryOperatorName,
    int QuarryResourceRemaining,
    int QuarryBufferOre,
    int QuarryBufferCapacity,
    long QuarryUnitsMined,
    string QuarryTaskStatus,
    string NextLogisticsStep,
    int WorkshopWarehouseOre, int WorkshopWarehouseCapacity, int WorkshopInputOre,
    IReadOnlyList<EdenCargoBatchSnapshot> CargoBatches);

internal sealed record EdenCargoLoadRequest(Guid RequestId, int Quantity);
internal sealed record EdenCargoDispatchRequest(Guid RequestId, Guid CargoBatchId);

internal static class NewEdenLogistics
{
    internal const string RomanNpcId = NewEdenNpcRegistry.RomanId;
    internal const string DispatcherNpcId = NewEdenNpcRegistry.MiraId;
    internal const string CarrierNpcId = NewEdenNpcRegistry.BackgroundCarrierId;
    private const int IntervalMinutes = 30;
    private const int MorningStart = 8 * 60;
    private const int BreakStart = 12 * 60;
    private const int AfternoonStart = 13 * 60;
    private const int ShiftEnd = 17 * 60;

    internal static bool Advance(EdenDistrict district, EdenLogisticsState logistics, DateTimeOffset now)
    {
        long currentTick = now.ToUnixTimeSeconds() / 60 / IntervalMinutes;
        if (logistics.RomanMiningTick == 0)
        {
            logistics.RomanMiningTick = currentTick;
            return true;
        }

        if (currentTick <= logistics.RomanMiningTick)
            return false;

        for (long tick = logistics.RomanMiningTick + 1; tick <= currentTick; tick++)
        {
            int minuteOfDay = (int)(tick % (24 * 60 / IntervalMinutes)) * IntervalMinutes;
            bool onShift = minuteOfDay >= MorningStart && minuteOfDay < BreakStart
                || minuteOfDay >= AfternoonStart && minuteOfDay < ShiftEnd;
            if (!onShift || logistics.QuarryBufferOre >= EdenLogisticsState.QuarryBufferCapacity
                || district.Quarry <= 0)
                continue;

            district.Quarry--;
            logistics.QuarryBufferOre++;
            logistics.RomanUnitsMined++;
        }

        logistics.RomanMiningTick = currentTick;
        return true;
    }

    internal static (EdenCargoBatchSnapshot? Batch, string? Error) ReserveCargo(
        EdenLogisticsState logistics, Guid characterId, EdenCargoLoadRequest request, DateTimeOffset now)
    {
        if (request.RequestId == Guid.Empty || request.Quantity is < 1 or > EdenLogisticsState.MaxCargoBatchUnits)
            return (null, "invalid-cargo-request");

        EdenCargoBatch? existing = logistics.CargoBatches.FirstOrDefault(batch => batch.RequestId == request.RequestId);
        if (existing is not null)
        {
            if (existing.CreatedByCharacterId != characterId || existing.Quantity != request.Quantity)
                return (null, "idempotency-conflict");
            return (ToSnapshot(existing), null);
        }

        if (logistics.QuarryBufferOre < request.Quantity)
            return (null, "insufficient-quarry-buffer");

        logistics.QuarryBufferOre -= request.Quantity;
        var batch = new EdenCargoBatch
        {
            Id = Guid.NewGuid(),
            RequestId = request.RequestId,
            CreatedByCharacterId = characterId,
            Quantity = request.Quantity,
            CreatedAt = now
        };
        logistics.CargoBatches.Add(batch);
        return (ToSnapshot(batch), null);
    }

    internal static (EdenCargoBatchSnapshot? Batch, string? Error) DispatchCargo(
        EdenLogisticsState logistics, EdenCargoDispatchRequest request, DateTimeOffset now)
    {
        if (request.RequestId == Guid.Empty || request.CargoBatchId == Guid.Empty)
            return (null, "invalid-dispatch-request");

        EdenCargoBatch? batch = logistics.CargoBatches.FirstOrDefault(x => x.Id == request.CargoBatchId);
        if (batch is null)
            return (null, "cargo-not-found");

        if (batch.DispatchRequestId == request.RequestId)
            return (batch.DispatcherNpcId == DispatcherNpcId && batch.CarrierNpcId == CarrierNpcId
                ? (ToSnapshot(batch), null) : (null, "idempotency-conflict"));

        if (batch.DispatchRequestId is not null)
            return (null, "cargo-already-assigned");

        if (batch.Status != "READY_FOR_PICKUP")
            return (null, "cargo-not-ready");

        bool carrierBusy = logistics.CargoBatches.Any(x =>
            x.Id != batch.Id && x.CarrierNpcId == CarrierNpcId
            && x.Status is "ASSIGNED_TO_CARRIER" or "LOADED" or "IN_TRANSIT");
        if (carrierBusy)
            return (null, "carrier-busy");

        batch.DispatchRequestId = request.RequestId;
        batch.DispatcherNpcId = DispatcherNpcId;
        batch.CarrierNpcId = CarrierNpcId;
        batch.AssignedAt = now;
        batch.Status = "ASSIGNED_TO_CARRIER";
        return (ToSnapshot(batch), null);
    }

    internal static bool AdvanceDispatch(EdenLogisticsState logistics, DateTimeOffset now)
    {
        bool carrierBusy = logistics.CargoBatches.Any(x =>
            x.CarrierNpcId == CarrierNpcId
            && x.Status is "ASSIGNED_TO_CARRIER" or "LOADED" or "IN_TRANSIT");
        if (carrierBusy)
            return false;

        EdenCargoBatch? next = logistics.CargoBatches
            .Where(x => x.Status == "READY_FOR_PICKUP" && x.DispatchRequestId is null)
            .OrderBy(x => x.CreatedAt)
            .ThenBy(x => x.Id)
            .FirstOrDefault();
        if (next is null)
            return false;

        next.DispatchRequestId = Guid.NewGuid();
        next.DispatcherNpcId = DispatcherNpcId;
        next.CarrierNpcId = CarrierNpcId;
        next.AssignedAt = now;
        next.Status = "ASSIGNED_TO_CARRIER";
        return true;
    }

    // The carrier follows a deterministic MVP route. Each state change is persisted by AccountStore
    // under its single-writer lock; a batch can never be loaded or accepted twice.
    internal static bool AdvanceTransport(EdenLogisticsState logistics, EdenDistrict district, DateTimeOffset now)
    {
        bool changed = false;
        foreach (EdenCargoBatch batch in logistics.CargoBatches.OrderBy(x => x.CreatedAt).ThenBy(x => x.Id))
        {
            if (batch.Status == "ASSIGNED_TO_CARRIER")
            {
                batch.Status = "LOADED";
                batch.LoadedAt = now;
                changed = true;
            }
            else if (batch.Status == "LOADED" && batch.LoadedAt is { } loaded && now >= loaded.AddMinutes(1))
            {
                batch.Status = "IN_TRANSIT";
                batch.InTransitAt = now;
                changed = true;
            }
            else if (batch.Status == "IN_TRANSIT" && batch.InTransitAt is { } departed && now >= departed.AddMinutes(10))
            {
                batch.Status = "DELIVERED";
                batch.DeliveredAt = now;
                changed = true;
            }

            if (batch.Status == "DELIVERED")
            {
                if (batch.Resource != "ORE" || batch.Quantity <= 0)
                    continue;
                if (logistics.WorkshopWarehouseOre + batch.Quantity > logistics.WorkshopWarehouseCapacityValue)
                    continue;
                logistics.WorkshopWarehouseOre += batch.Quantity;
                batch.Status = "ACCEPTED";
                batch.AcceptedAt = now;
                changed = true;
            }
        }

        // Move accepted ore from the addressable warehouse into Lev's dedicated input buffer.
        int availableInput = Math.Max(0, EdenLogisticsState.WorkshopInputCapacity - district.WorkshopInputOre);
        EdenCargoBatch[] eligibleBatches = logistics.CargoBatches
            .Where(x => x.Status == "ACCEPTED" && x.AcceptedAt is { } accepted
                && now >= accepted.AddMinutes(1) && x.TransferredToWorkshop < x.Quantity)
            .OrderBy(x => x.AcceptedAt).ThenBy(x => x.CreatedAt).ThenBy(x => x.Id).ToArray();
        int eligibleWarehouseOre = eligibleBatches.Sum(x => x.Quantity - x.TransferredToWorkshop);
        int transfer = Math.Min(Math.Min(availableInput, logistics.WorkshopWarehouseOre), eligibleWarehouseOre);
        if (transfer > 0)
        {
            int remaining = transfer;
            foreach (EdenCargoBatch batch in eligibleBatches)
            {
                int moved = Math.Min(remaining, batch.Quantity - batch.TransferredToWorkshop);
                batch.TransferredToWorkshop += moved;
                remaining -= moved;
                if (remaining == 0) break;
            }
            logistics.WorkshopWarehouseOre -= transfer;
            district.WorkshopInputOre += transfer;
            district.WorkshopInputInitialized = true;
            logistics.WorkshopInputTransferred += transfer;
            changed = true;
        }
        return changed;
    }

    internal static EdenLogisticsSnapshot Snapshot(EdenDistrict district, EdenLogisticsState logistics,
        DateTimeOffset now)
    {
        int minute = now.UtcDateTime.Hour * 60 + now.UtcDateTime.Minute;
        string status = minute >= MorningStart && minute < BreakStart
            || minute >= AfternoonStart && minute < ShiftEnd
            ? logistics.QuarryBufferOre >= EdenLogisticsState.QuarryBufferCapacity
                ? "BUFFER_FULL"
                : district.Quarry > 0 ? "MINING" : "QUARRY_EMPTY"
            : minute >= BreakStart && minute < AfternoonStart ? "BREAK" : "OFF_SHIFT";

        return new EdenLogisticsSnapshot(
            RomanNpcId, "Роман", Math.Max(0, district.Quarry),
            Math.Clamp(logistics.QuarryBufferOre, 0, EdenLogisticsState.QuarryBufferCapacity),
            EdenLogisticsState.QuarryBufferCapacity, Math.Max(0, logistics.RomanUnitsMined),
            status, logistics.QuarryBufferOre > 0 ? "CARGO_CAN_BE_RESERVED" : "WAITING_FOR_ORE",
            Math.Max(0, logistics.WorkshopWarehouseOre), Math.Max(0, logistics.WorkshopWarehouseCapacityValue),
            Math.Max(0, district.WorkshopInputOre), logistics.CargoBatches.Select(ToSnapshot).ToArray());
    }

    private static EdenCargoBatchSnapshot ToSnapshot(EdenCargoBatch batch) => new(
        batch.Id, batch.RequestId, batch.Resource, batch.Quantity, batch.Source,
        batch.Destination, batch.Status, batch.CreatedAt, batch.DispatcherNpcId, batch.CarrierNpcId, batch.AssignedAt, batch.LoadedAt, batch.InTransitAt, batch.DeliveredAt, batch.AcceptedAt);
}
