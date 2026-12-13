namespace EternalGalaxy.Server;

// Server-authoritative NPC station service workflow.
// This first operational slice performs documented inspections and clearances only;
// it does not invent repair quantities, fuel rates, cargo capacity or service duration.
internal static class MeridianStationServices
{
    internal static bool EnsureNpcTurnaround(MeridianStationServiceState state,
        MeridianStationState station, MeridianShipRecord ship, DateTimeOffset now)
    {
        if (ship.OwnerKind != "NPC" || ship.ActiveDockingOrderId is not { } orderId)
            return false;
        MeridianDockingOrderRecord? order = station.Orders.FirstOrDefault(x => x.Id == orderId);
        if (order is null || order.Status != "DOCKED" || order.OwnerKind != "NPC"
            || order.ShipId != ship.Id)
            return false;
        if (state.WorkOrders.Any(x => x.DockingOrderId == orderId))
            return false;

        state.WorkOrders.Add(new MeridianStationServiceWorkOrder
        {
            Id = Guid.NewGuid(),
            ShipId = ship.Id,
            DockingOrderId = orderId,
            OwnerNpcId = ship.OwnerNpcId ?? "",
            Status = "QUEUED",
            TechnicalServiceNpcId = MeridianNpcOperations.TechnicalServiceId,
            SecurityServiceNpcId = MeridianNpcOperations.SecurityServiceId,
            CreatedAt = now,
            UpdatedAt = now
        });
        return true;
    }

    internal static (MeridianStationServiceWorkOrderSnapshot? WorkOrder, string? Error)
        RequestPlayerInspection(MeridianStationServiceState state, MeridianStationState station,
            MeridianShipRegistryState registry, Guid characterId, Guid shipId, Guid requestId,
            DateTimeOffset now)
    {
        if (characterId == Guid.Empty || shipId == Guid.Empty || requestId == Guid.Empty)
            return (null, "invalid-service-request");

        MeridianStationServiceWorkOrder? existingRequest =
            state.WorkOrders.FirstOrDefault(x => x.RequestId == requestId);
        if (existingRequest is not null)
            return existingRequest.OwnerKind == "PLAYER"
                && existingRequest.OwnerCharacterId == characterId
                && existingRequest.ShipId == shipId
                ? (Snapshot(existingRequest), null)
                : (null, "idempotency-conflict");

        if (!registry.Ships.TryGetValue(shipId, out MeridianShipRecord? ship))
            return (null, "ship-not-found");
        if (ship.OwnerKind != "PLAYER" || ship.OwnerCharacterId != characterId)
            return (null, "ship-not-owned");
        if (ship.ActiveDockingOrderId is not { } orderId)
            return (null, "ship-not-docked");

        MeridianDockingOrderRecord? order = station.Orders.FirstOrDefault(x => x.Id == orderId);
        if (order is null || order.Status != "DOCKED" || order.ShipId != shipId
            || order.CharacterId != characterId || order.OwnerKind != "PLAYER")
            return (null, "ship-not-docked");
        if (state.WorkOrders.Any(x => x.DockingOrderId == orderId))
            return (null, "service-already-requested");

        var work = new MeridianStationServiceWorkOrder
        {
            Id = Guid.NewGuid(),
            RequestId = requestId,
            ShipId = shipId,
            DockingOrderId = orderId,
            OwnerKind = "PLAYER",
            OwnerCharacterId = characterId,
            Status = "QUEUED",
            TechnicalServiceNpcId = MeridianNpcOperations.TechnicalServiceId,
            SecurityServiceNpcId = MeridianNpcOperations.SecurityServiceId,
            CreatedAt = now,
            UpdatedAt = now
        };
        state.WorkOrders.Add(work);
        return (Snapshot(work), null);
    }

    internal static bool Advance(MeridianStationServiceState state,
        MeridianStationState station, MeridianShipRegistryState registry, DateTimeOffset now)
    {
        bool changed = false;
        foreach (MeridianStationServiceWorkOrder work in state.WorkOrders
            .Where(x => x.Status is "QUEUED" or "TECHNICAL_INSPECTION" or "SECURITY_CLEARANCE")
            .OrderBy(x => x.CreatedAt).ThenBy(x => x.Id))
        {
            if (!registry.Ships.TryGetValue(work.ShipId, out MeridianShipRecord? ship)
                || (work.OwnerKind == "NPC"
                    ? ship.OwnerKind != "NPC" || ship.OwnerNpcId != work.OwnerNpcId
                    : work.OwnerKind != "PLAYER" || ship.OwnerKind != "PLAYER"
                        || ship.OwnerCharacterId != work.OwnerCharacterId))
            {
                work.Status = "BLOCKED";
                work.LastError = "service-vessel-owner-mismatch";
                work.UpdatedAt = now;
                changed = true;
                continue;
            }

            MeridianDockingOrderRecord? order = station.Orders.FirstOrDefault(x => x.Id == work.DockingOrderId);
            MeridianBerthRecord? berth = order?.BerthId is { } berthId
                ? station.Berths.FirstOrDefault(x => x.Id == berthId)
                : null;
            if (order is null || order.Status != "DOCKED" || order.ShipId != ship.Id
                || order.OwnerKind != work.OwnerKind
                || (work.OwnerKind == "NPC" && order.OwnerNpcId != work.OwnerNpcId)
                || (work.OwnerKind == "PLAYER" && order.CharacterId != work.OwnerCharacterId)
                || berth is null || berth.DockingOrderId != order.Id || !berth.Operational)
            {
                work.Status = "BLOCKED";
                work.LastError = "docked-berth-clearance-lost";
                work.UpdatedAt = now;
                changed = true;
                continue;
            }

            if (ship.OperationalStatus != "OPERATIONAL")
            {
                work.Status = "BLOCKED";
                work.LastError = "vessel-requires-technical-repair";
                work.UpdatedAt = now;
                changed = true;
                continue;
            }

            work.Status = work.Status switch
            {
                "QUEUED" => "TECHNICAL_INSPECTION",
                "TECHNICAL_INSPECTION" => "SECURITY_CLEARANCE",
                "SECURITY_CLEARANCE" => "READY_FOR_DEPARTURE",
                _ => work.Status
            };
            work.UpdatedAt = now;
            changed = true;
        }
        return changed;
    }

    internal static MeridianStationServicesSnapshot Snapshot(MeridianStationServiceState state) =>
        new(state.WorkOrders.OrderBy(x => x.CreatedAt).ThenBy(x => x.Id)
            .Select(Snapshot).ToArray());

    internal static MeridianStationServicesSnapshot SnapshotForPlayer(
        MeridianStationServiceState state, Guid characterId, Guid shipId) =>
        new(state.WorkOrders.Where(x => x.OwnerKind == "PLAYER"
                && x.OwnerCharacterId == characterId && x.ShipId == shipId)
            .OrderBy(x => x.CreatedAt).ThenBy(x => x.Id).Select(Snapshot).ToArray());

    private static MeridianStationServiceWorkOrderSnapshot Snapshot(MeridianStationServiceWorkOrder x) =>
        new(x.Id, x.RequestId, x.ShipId, x.DockingOrderId, x.OwnerKind, x.OwnerCharacterId,
            x.OwnerNpcId, x.Status, x.TechnicalServiceNpcId, x.SecurityServiceNpcId,
            x.LastError, x.CreatedAt, x.UpdatedAt);
}

internal sealed class MeridianStationServiceState
{
    public List<MeridianStationServiceWorkOrder> WorkOrders { get; set; } = [];
}

internal sealed class MeridianStationServiceWorkOrder
{
    public Guid Id { get; set; }
    public Guid RequestId { get; set; }
    public Guid ShipId { get; set; }
    public Guid DockingOrderId { get; set; }
    public string OwnerKind { get; set; } = "NPC";
    public Guid OwnerCharacterId { get; set; }
    public string OwnerNpcId { get; set; } = "";
    public string Status { get; set; } = "QUEUED";
    public string TechnicalServiceNpcId { get; set; } = "";
    public string SecurityServiceNpcId { get; set; } = "";
    public string? LastError { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

internal sealed record MeridianStationServicesSnapshot(
    IReadOnlyList<MeridianStationServiceWorkOrderSnapshot> WorkOrders);

internal sealed record MeridianStationServiceWorkOrderSnapshot(
    Guid Id, Guid RequestId, Guid ShipId, Guid DockingOrderId, string OwnerKind,
    Guid OwnerCharacterId, string OwnerNpcId, string Status, string TechnicalServiceNpcId,
    string SecurityServiceNpcId, string? LastError,
    DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);
