namespace EternalGalaxy.Server;

// Trusted NPC vessel lifecycle. This is server-side logical traffic scheduling;
// physical Unity navigation and repair/refuelling remain separate implementation gates.
internal static class MeridianNpcFleet
{
    internal static bool Advance(MeridianStationState station, MeridianShipRegistryState registry,
        MeridianStationServiceState services, DateTimeOffset now)
    {
        bool changed = false;
        foreach (MeridianShipRecord ship in registry.Ships.Values
            .Where(x => x.OwnerKind == "NPC" && x.MissionState != "COMPLETE")
            .OrderBy(x => x.RegisteredAt).ThenBy(x => x.Id).ToArray())
        {
            switch (ship.MissionState)
            {
                case "ARRIVAL_REQUESTED":
                {
                    if (ship.LocationKind != "SPACE" || ship.OperationalStatus != "OPERATIONAL")
                    {
                        ship.MissionState = "BLOCKED";
                        ship.UpdatedAt = now;
                        changed = true;
                        break;
                    }

                    var result = MeridianDocking.Request(station, Guid.NewGuid(), Guid.Empty,
                        ship.Id, ship.ClassId, now, "NPC", ship.OwnerNpcId);
                    if (result.Order is not { } order)
                    {
                        ship.LastMissionError = result.Error;
                        ship.UpdatedAt = now;
                        changed = true;
                        break;
                    }

                    ship.ActiveDockingOrderId = order.Id;
                    ship.StationPresence = order.Status;
                    ship.MissionState = "DOCKING";
                    ship.LastMissionError = null;
                    var record = station.Orders.First(x => x.Id == order.Id);
                    record.DispatcherNpcId ??= MeridianNpcOperations.TrafficDispatcherId;
                    record.DockOperatorNpcId ??= MeridianNpcOperations.DockOperatorId;
                    ship.UpdatedAt = now;
                    changed = true;
                    break;
                }
                case "DOCKING":
                {
                    MeridianDockingOrderRecord? order = FindOrder(station, ship);
                    if (order?.Status == "DOCKED")
                    {
                        ship.MissionState = "SERVICE_HANDOFF";
                        ship.UpdatedAt = now;
                        changed = true;
                    }
                    else if (order is null || order.Status is "CANCELLED" or "DEPARTED")
                    {
                        ship.MissionState = "BLOCKED";
                        ship.LastMissionError = "docking-order-ended-before-arrival";
                        ship.UpdatedAt = now;
                        changed = true;
                    }
                    break;
                }
                case "SERVICE_HANDOFF":
                    changed |= MeridianStationServices.EnsureNpcTurnaround(services, station, ship, now);
                    ship.MissionState = "WAITING_FOR_SERVICES";
                    ship.UpdatedAt = now;
                    changed = true;
                    break;
                case "WAITING_FOR_SERVICES":
                {
                    MeridianStationServiceWorkOrder? work = services.WorkOrders
                        .Where(x => x.ShipId == ship.Id && x.DockingOrderId == ship.ActiveDockingOrderId)
                        .OrderByDescending(x => x.CreatedAt).FirstOrDefault();
                    if (work?.Status == "READY_FOR_DEPARTURE")
                    {
                        ship.MissionState = "DEPARTURE_REQUESTED";
                        ship.UpdatedAt = now;
                        changed = true;
                    }
                    else if (work?.Status == "BLOCKED")
                    {
                        ship.MissionState = "BLOCKED";
                        ship.LastMissionError = work.LastError ?? "station-service-blocked";
                        ship.UpdatedAt = now;
                        changed = true;
                    }
                    break;
                }
                case "DEPARTURE_REQUESTED":
                {
                    MeridianDockingOrderRecord? order = FindOrder(station, ship);
                    if (order?.Status == "DOCKED")
                    {
                        var departure = MeridianDocking.BeginDeparture(station, order.Id, now);
                        if (departure.Order is not null)
                        {
                            ship.StationPresence = "DEPARTING";
                            ship.MissionState = "DEPARTING";
                            ship.UpdatedAt = now;
                            changed = true;
                        }
                    }
                    else if (order is null || order.Status is "CANCELLED" or "DEPARTED")
                    {
                        ship.MissionState = "BLOCKED";
                        ship.LastMissionError = "docked-order-not-found";
                        ship.UpdatedAt = now;
                        changed = true;
                    }
                    break;
                }
                case "DEPARTING":
                {
                    MeridianDockingOrderRecord? order = FindOrder(station, ship);
                    if (order?.Status == "DEPARTED")
                    {
                        ship.ActiveDockingOrderId = null;
                        ship.StationPresence = "NONE";
                        ship.MissionState = "COMPLETE";
                        ship.UpdatedAt = now;
                        changed = true;
                    }
                    break;
                }
            }
        }
        return changed;
    }

    private static MeridianDockingOrderRecord? FindOrder(MeridianStationState station, MeridianShipRecord ship) =>
        ship.ActiveDockingOrderId is { } id
            ? station.Orders.FirstOrDefault(x => x.Id == id)
            : station.Orders.Where(x => x.ShipId == ship.Id)
                .OrderByDescending(x => x.CreatedAt).FirstOrDefault();
}

internal sealed record MeridianNpcVesselSnapshot(
    Guid Id, string OwnerNpcId, string ClassId, string LocationId, string LocationKind,
    string OperationalStatus, string StationPresence, Guid? ActiveDockingOrderId,
    string MissionId, string MissionState, string? LastMissionError);
