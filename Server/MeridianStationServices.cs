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

    internal static bool Advance(MeridianStationServiceState state,
        MeridianStationState station, MeridianShipRegistryState registry, DateTimeOffset now)
    {
        bool changed = false;
        foreach (MeridianStationServiceWorkOrder work in state.WorkOrders
            .Where(x => x.Status is "QUEUED" or "TECHNICAL_INSPECTION" or "SECURITY_CLEARANCE")
            .OrderBy(x => x.CreatedAt).ThenBy(x => x.Id))
        {
            if (!registry.Ships.TryGetValue(work.ShipId, out MeridianShipRecord? ship)
                || ship.OwnerKind != "NPC" || ship.OwnerNpcId != work.OwnerNpcId)
            {
                work.Status = "BLOCKED";
                work.LastError = "npc-vessel-owner-mismatch";
                work.UpdatedAt = now;
                changed = true;
                continue;
            }

            MeridianDockingOrderRecord? order = station.Orders.FirstOrDefault(x => x.Id == work.DockingOrderId);
            MeridianBerthRecord? berth = order?.BerthId is { } berthId
                ? station.Berths.FirstOrDefault(x => x.Id == berthId)
                : null;
            if (order is null || order.Status != "DOCKED" || order.ShipId != ship.Id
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
            .Select(x => new MeridianStationServiceWorkOrderSnapshot(x.Id, x.ShipId,
                x.DockingOrderId, x.OwnerNpcId, x.Status, x.TechnicalServiceNpcId,
                x.SecurityServiceNpcId, x.LastError, x.CreatedAt, x.UpdatedAt)).ToArray());
}

internal sealed class MeridianStationServiceState
{
    public List<MeridianStationServiceWorkOrder> WorkOrders { get; set; } = [];
}

internal sealed class MeridianStationServiceWorkOrder
{
    public Guid Id { get; set; }
    public Guid ShipId { get; set; }
    public Guid DockingOrderId { get; set; }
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
    Guid Id, Guid ShipId, Guid DockingOrderId, string OwnerNpcId, string Status,
    string TechnicalServiceNpcId, string SecurityServiceNpcId, string? LastError,
    DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);
