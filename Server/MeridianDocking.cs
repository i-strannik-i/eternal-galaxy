namespace EternalGalaxy.Server;

// Server-authoritative logical docking core. Compatibility uses canonical ship class IDs;
// berth slots are logical reservations; no physical berth geometry is simulated.
internal static class MeridianDocking
{
    internal const int MaximumSimultaneousShips = 1000;

    internal static (MeridianDockingSnapshot? Snapshot, string? Error) ConfigureBerth(
        MeridianStationState state, string berthId, string zone, IEnumerable<string> acceptedClasses,
        DateTimeOffset now, bool operational = true)
    {
        if (string.IsNullOrWhiteSpace(berthId) || string.IsNullOrWhiteSpace(zone))
            return (null, "invalid-berth-definition");

        string[] classes = acceptedClasses
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim().ToUpperInvariant())
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        if (classes.Length == 0
            || classes.Any(x => !MeridianShipClassCatalog.TryGet(x, out _)))
            return (null, "invalid-berth-classes");

        string normalizedZone = zone.Trim().ToUpperInvariant();
        if (classes.Any(classId =>
            MeridianShipClassCatalog.GetRequired(classId).StationZone != normalizedZone))
            return (null, "invalid-berth-zone");
        MeridianBerthRecord? berth = state.Berths.FirstOrDefault(x => x.Id == berthId);
        if (berth is null)
        {
            berth = new MeridianBerthRecord { Id = berthId };
            state.Berths.Add(berth);
        }
        else if (berth.IsDynamic)
        {
            return (null, "virtual-berth-managed-by-runtime");
        }
        else if (berth.DockingOrderId is not null)
        {
            return (null, "berth-in-use");
        }

        berth.Zone = normalizedZone;
        berth.AcceptedShipClasses = classes.ToList();
        berth.Operational = operational;
        berth.Status = operational ? "AVAILABLE" : "OUT_OF_SERVICE";
        TryAssignNext(state, now);
        state.Revision++;
        return (Snapshot(state), null);
    }

    internal static (MeridianDockingSnapshot? Snapshot, string? Error) SetBerthOperational(
        MeridianStationState state, string berthId, bool operational, DateTimeOffset now)
    {
        MeridianBerthRecord? berth = state.Berths.FirstOrDefault(x => x.Id == berthId);
        if (berth is null)
            return (null, "berth-not-found");
        if (berth.IsDynamic)
            return (null, "virtual-berth-managed-by-runtime");
        if (berth.DockingOrderId is not null)
            return (null, "berth-in-use");

        berth.Operational = operational;
        berth.Status = operational ? "AVAILABLE" : "OUT_OF_SERVICE";
        TryAssignNext(state, now);
        state.Revision++;
        return (Snapshot(state), null);
    }

    internal static (MeridianDockingOrderSnapshot? Order, string? Error) Request(
        MeridianStationState state, Guid requestId, Guid characterId, Guid shipId,
        string shipClassId, DateTimeOffset now, string ownerKind = "PLAYER", string? ownerNpcId = null)
    {
        string normalizedOwnerKind = (ownerKind ?? "").Trim().ToUpperInvariant();
        bool validOwner = normalizedOwnerKind == "PLAYER"
            ? characterId != Guid.Empty && string.IsNullOrWhiteSpace(ownerNpcId)
            : normalizedOwnerKind == "NPC" && characterId == Guid.Empty
                && !string.IsNullOrWhiteSpace(ownerNpcId);
        if (requestId == Guid.Empty || shipId == Guid.Empty || !validOwner)
            return (null, "invalid-docking-request");

        if (!MeridianShipClassCatalog.TryGet(shipClassId, out MeridianShipClassProfile profile))
            return (null, "unsupported-ship-class");

        string normalizedClass = profile.ClassId;

        MeridianDockingOrderRecord? existing = state.Orders.FirstOrDefault(x => x.RequestId == requestId);
        if (existing is not null)
        {
            return existing.CharacterId == characterId && existing.ShipId == shipId
                && existing.ShipClass == normalizedClass && existing.OwnerKind == normalizedOwnerKind
                && string.Equals(existing.OwnerNpcId, ownerNpcId, StringComparison.Ordinal)
                ? (ToSnapshot(existing, QueuePosition(state, existing)), null)
                : (null, "idempotency-conflict");
        }

        MeridianDockingOrderRecord? activeShipOrder = state.Orders.FirstOrDefault(x =>
            x.ShipId == shipId && IsActive(x.Status));
        if (activeShipOrder is not null)
            return (null, "ship-already-in-station-flow");

        // A named berth manifest is optional. If no compatible free named slot exists,
        // TryAssignNext creates a logical virtual slot; no physical geometry is simulated.
        var order = new MeridianDockingOrderRecord
        {
            Id = Guid.NewGuid(),
            RequestId = requestId,
            CharacterId = characterId,
            ShipId = shipId,
            OwnerKind = normalizedOwnerKind,
            OwnerNpcId = normalizedOwnerKind == "NPC" ? ownerNpcId!.Trim() : null,
            ShipClass = normalizedClass,
            Status = "QUEUED",
            CreatedAt = now
        };
        state.Orders.Add(order);

        TryAssignNext(state, now);
        state.Revision++;
        return (ToSnapshot(order, QueuePosition(state, order)), null);
    }

    internal static (MeridianDockingOrderSnapshot? Order, string? Error) BeginApproach(
        MeridianStationState state, Guid orderId, DateTimeOffset now)
    {
        MeridianDockingOrderRecord? order = FindOrder(state, orderId);
        if (order is null)
            return (null, "docking-order-not-found");
        if (order.Status != "RESERVED")
            return (null, "invalid-docking-state");

        MeridianBerthRecord? berth = FindBerth(state, order.BerthId);
        if (berth is null || !berth.Operational || berth.DockingOrderId != order.Id)
            return (null, "berth-reservation-lost");

        order.Status = "APPROACHING";
        order.ApproachStartedAt = now;
        state.Revision++;
        return (ToSnapshot(order, 0), null);
    }

    internal static (MeridianDockingOrderSnapshot? Order, string? Error) CompleteDocking(
        MeridianStationState state, Guid orderId, DateTimeOffset now)
    {
        MeridianDockingOrderRecord? order = FindOrder(state, orderId);
        if (order is null)
            return (null, "docking-order-not-found");
        if (order.Status != "APPROACHING")
            return (null, "invalid-docking-state");

        MeridianBerthRecord? berth = FindBerth(state, order.BerthId);
        if (berth is null || !berth.Operational || berth.DockingOrderId != order.Id)
            return (null, "berth-reservation-lost");

        order.Status = "DOCKED";
        order.DockedAt = now;
        berth.Status = "OCCUPIED";
        state.Revision++;
        return (ToSnapshot(order, 0), null);
    }

    internal static (MeridianDockingOrderSnapshot? Order, string? Error) BeginDeparture(
        MeridianStationState state, Guid orderId, DateTimeOffset now)
    {
        MeridianDockingOrderRecord? order = FindOrder(state, orderId);
        if (order is null)
            return (null, "docking-order-not-found");
        if (order.Status != "DOCKED")
            return (null, "invalid-docking-state");

        order.Status = "DEPARTING";
        order.DepartureStartedAt = now;
        state.Revision++;
        return (ToSnapshot(order, 0), null);
    }

    internal static (MeridianDockingOrderSnapshot? Order, string? Error) CompleteDeparture(
        MeridianStationState state, Guid orderId, DateTimeOffset now)
    {
        MeridianDockingOrderRecord? order = FindOrder(state, orderId);
        if (order is null)
            return (null, "docking-order-not-found");
        if (order.Status != "DEPARTING")
            return (null, "invalid-docking-state");

        ReleaseBerth(state, order);
        order.Status = "DEPARTED";
        order.DepartedAt = now;
        TryAssignNext(state, now);
        state.Revision++;
        return (ToSnapshot(order, 0), null);
    }

    internal static (MeridianDockingOrderSnapshot? Order, string? Error) Cancel(
        MeridianStationState state, Guid orderId, DateTimeOffset now)
    {
        MeridianDockingOrderRecord? order = FindOrder(state, orderId);
        if (order is null)
            return (null, "docking-order-not-found");
        if (order.Status == "CANCELLED")
            return (ToSnapshot(order, 0), null);
        if (order.Status is not ("QUEUED" or "RESERVED"))
            return (null, "invalid-docking-state");

        ReleaseBerth(state, order);
        order.Status = "CANCELLED";
        order.DepartedAt = now;
        TryAssignNext(state, now);
        state.Revision++;
        return (ToSnapshot(order, 0), null);
    }

    internal static MeridianDockingSnapshot Snapshot(MeridianStationState state)
    {
        int active = state.Orders.Count(x => IsCapacityOccupying(x.Status));
        int queued = state.Orders.Count(x => x.Status == "QUEUED");
        return new MeridianDockingSnapshot(
            state.Revision,
            MaximumSimultaneousShips,
            active,
            queued,
            state.Berths.Count,
            state.Berths.Count(x => x.Operational && x.DockingOrderId is null),
            state.Berths.Count(x => !x.Operational),
            state.Berths.Select(x => new MeridianBerthSnapshot(
                x.Id, x.Zone, x.AcceptedShipClasses.ToArray(), x.Status, x.Operational,
                x.DockingOrderId)).ToArray());
    }

    internal static MeridianDockingOrderSnapshot? GetActiveOrder(
        MeridianStationState state, Guid shipId)
    {
        MeridianDockingOrderRecord? order = state.Orders
            .Where(x => x.ShipId == shipId && IsActive(x.Status))
            .OrderByDescending(x => x.CreatedAt)
            .FirstOrDefault();
        return order is null ? null : ToSnapshot(order, QueuePosition(state, order));
    }

    private static void TryAssignNext(MeridianStationState state, DateTimeOffset now)
    {
        while (state.Orders.Count(x => IsCapacityOccupying(x.Status)) < MaximumSimultaneousShips)
        {
            MeridianDockingOrderRecord? next = state.Orders
                .Where(x => x.Status == "QUEUED")
                .OrderBy(x => x.CreatedAt)
                .ThenBy(x => x.Id)
                .FirstOrDefault();
            if (next is null)
                return;

            MeridianBerthRecord? berth = state.Berths
                .Where(x => x.Operational && x.DockingOrderId is null
                    && x.AcceptedShipClasses.Contains(next.ShipClass))
                .OrderBy(x => x.Id, StringComparer.Ordinal)
                .FirstOrDefault();

            if (berth is null)
            {
                // Virtual slots are allocated on demand up to the station-wide 1,000-ship
                // ceiling. The zone is a functional label, not a physical-fit constraint.
                MeridianShipClassProfile profile = MeridianShipClassCatalog.GetRequired(next.ShipClass);
                berth = new MeridianBerthRecord
                {
                    Id = $"VIRTUAL-{next.Id:N}",
                    Zone = profile.StationZone,
                    AcceptedShipClasses = [profile.ClassId],
                    Operational = true,
                    Status = "AVAILABLE",
                    IsDynamic = true
                };
                state.Berths.Add(berth);
            }

            berth.DockingOrderId = next.Id;
            berth.Status = "RESERVED";
            next.BerthId = berth.Id;
            next.Status = "RESERVED";
            next.ReservedAt = now;
        }
    }

    private static void ReleaseBerth(MeridianStationState state, MeridianDockingOrderRecord order)
    {
        MeridianBerthRecord? berth = FindBerth(state, order.BerthId);
        if (berth is not null && berth.DockingOrderId == order.Id)
        {
            if (berth.IsDynamic)
                state.Berths.Remove(berth);
            else
            {
                berth.DockingOrderId = null;
                berth.Status = berth.Operational ? "AVAILABLE" : "OUT_OF_SERVICE";
            }
        }
        order.BerthId = null;
    }

    private static int QueuePosition(MeridianStationState state, MeridianDockingOrderRecord order)
    {
        if (order.Status != "QUEUED")
            return 0;
        return state.Orders.Where(x => x.Status == "QUEUED")
            .OrderBy(x => x.CreatedAt).ThenBy(x => x.Id)
            .TakeWhile(x => x.Id != order.Id).Count() + 1;
    }

    private static bool IsActive(string status) =>
        status is "QUEUED" or "RESERVED" or "APPROACHING" or "DOCKED" or "DEPARTING";

    private static bool IsCapacityOccupying(string status) =>
        status is "RESERVED" or "APPROACHING" or "DOCKED" or "DEPARTING";

    private static MeridianDockingOrderRecord? FindOrder(MeridianStationState state, Guid id) =>
        state.Orders.FirstOrDefault(x => x.Id == id);

    private static MeridianBerthRecord? FindBerth(MeridianStationState state, string? id) =>
        id is null ? null : state.Berths.FirstOrDefault(x => x.Id == id);

    private static MeridianDockingOrderSnapshot ToSnapshot(MeridianDockingOrderRecord order, int queuePosition) =>
        new(order.Id, order.RequestId, order.CharacterId, order.ShipId, order.ShipClass,
            order.Status, order.BerthId, queuePosition, order.CreatedAt, order.ReservedAt,
            order.ApproachStartedAt, order.DockedAt, order.DepartureStartedAt, order.DepartedAt,
            order.DispatcherNpcId, order.DockOperatorNpcId, order.OwnerKind, order.OwnerNpcId);
}

internal sealed class MeridianStationState
{
    public long Revision { get; set; }
    public List<MeridianBerthRecord> Berths { get; set; } = [];
    public List<MeridianDockingOrderRecord> Orders { get; set; } = [];
}

internal sealed class MeridianBerthRecord
{
    public string Id { get; set; } = "";
    public string Zone { get; set; } = "";
    public List<string> AcceptedShipClasses { get; set; } = [];
    public bool Operational { get; set; } = true;
    public bool IsDynamic { get; set; }
    public string Status { get; set; } = "AVAILABLE";
    public Guid? DockingOrderId { get; set; }
}

internal sealed class MeridianDockingOrderRecord
{
    public Guid Id { get; set; }
    public Guid RequestId { get; set; }
    public Guid CharacterId { get; set; }
    public Guid ShipId { get; set; }
    public string OwnerKind { get; set; } = "PLAYER";
    public string? OwnerNpcId { get; set; }
    public string ShipClass { get; set; } = "";
    public string Status { get; set; } = "QUEUED";
    public string? BerthId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? ReservedAt { get; set; }
    public DateTimeOffset? ApproachStartedAt { get; set; }
    public DateTimeOffset? DockedAt { get; set; }
    public DateTimeOffset? DepartureStartedAt { get; set; }
    public DateTimeOffset? DepartedAt { get; set; }
    public string? DispatcherNpcId { get; set; }
    public string? DockOperatorNpcId { get; set; }
}

internal sealed record MeridianDockingSnapshot(
    long Revision, int MaximumSimultaneousShips, int ActiveShips, int QueuedShips,
    int ConfiguredBerths, int AvailableBerths, int OutOfServiceBerths,
    IReadOnlyList<MeridianBerthSnapshot> Berths);

internal sealed record MeridianBerthSnapshot(
    string Id, string Zone, IReadOnlyList<string> AcceptedShipClasses,
    string Status, bool Operational, Guid? DockingOrderId);

internal sealed record MeridianDockingOrderSnapshot(
    Guid Id, Guid RequestId, Guid CharacterId, Guid ShipId, string ShipClass,
    string Status, string? BerthId, int QueuePosition, DateTimeOffset CreatedAt,
    DateTimeOffset? ReservedAt, DateTimeOffset? ApproachStartedAt,
    DateTimeOffset? DockedAt, DateTimeOffset? DepartureStartedAt, DateTimeOffset? DepartedAt,
    string? DispatcherNpcId, string? DockOperatorNpcId, string OwnerKind, string? OwnerNpcId);


internal sealed class MeridianShipRegistryState
{
    public Dictionary<Guid, MeridianShipRecord> Ships { get; set; } = [];
}

internal sealed class MeridianShipRecord
{
    public Guid Id { get; set; }
    public string OwnerKind { get; set; } = "PLAYER";
    public string? OwnerNpcId { get; set; }
    public Guid OwnerAccountId { get; set; }
    public Guid OwnerCharacterId { get; set; }
    public string MissionId { get; set; } = "";
    public string MissionState { get; set; } = "";
    public string? LastMissionError { get; set; }
    public string ClassId { get; set; } = "";
    public string? VariantId { get; set; }
    public Guid? ProductionOrderId { get; set; }
    public string LocationId { get; set; } = "";
    public string LocationKind { get; set; } = "SPACE";
    public string OperationalStatus { get; set; } = "OPERATIONAL";
    public string StationPresence { get; set; } = "NONE";
    public Guid? ActiveDockingOrderId { get; set; }
    public string? PreviousLocationId { get; set; }
    public string? PreviousLocationKind { get; set; }
    public DateTimeOffset RegisteredAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

internal sealed record MeridianShipSnapshot(
    Guid Id,
    Guid OwnerCharacterId,
    string ClassId,
    string DisplayName,
    MeridianShipDimensions HullEnvelope,
    string LocationId,
    string LocationKind,
    string OperationalStatus,
    string StationPresence,
    Guid? ActiveDockingOrderId,
    DateTimeOffset RegisteredAt,
    DateTimeOffset UpdatedAt,
    string? VariantId = null,
    Guid? ProductionOrderId = null, string? CargoHoldId = null, int? CargoHoldVolumeM3 = null);
