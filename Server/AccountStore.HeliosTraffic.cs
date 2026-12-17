using EternalGalaxy;

namespace EternalGalaxy.Server;

internal sealed record HeliosTrafficShip(Guid ShipId, Guid OrderId, string ClassId,
    string? VariantId, string DisplayName, bool OwnedByViewer,
    HeliosVector3 PositionAu, HeliosVector3 Forward);

internal sealed partial class AccountStore
{
    internal HeliosTrafficShip[] ReadHeliosTraffic(Guid viewer, HeliosSystemSnapshot system, DateTimeOffset now)
    {
        lock (gate)
        {
            var data = Read();
            var frames = system.ReferenceFrames
                .Concat(system.MassiveBodies.Select(body => new HeliosReferenceFrame(body.Id, body.PositionAu, body.VelocityAuPerYear)))
                .Concat(system.Stations.Select(station => new HeliosReferenceFrame(station.Id, station.PositionAu, station.VelocityAuPerYear)))
                .ToDictionary(frame => frame.Id, StringComparer.Ordinal);
            return data.MeridianNavigation.Orders.Values.Where(order => order.Status == "IN_TRANSIT")
                .OrderByDescending(order => order.AccountId == viewer).ThenBy(order => order.ShipId)
                .Select(order => TrafficShip(data, viewer, order, frames, now))
                .OfType<HeliosTrafficShip>().Take(64).ToArray();
        }
    }

    private static HeliosTrafficShip? TrafficShip(StoreData data, Guid viewer,
        MeridianNavigationOrderRecord order, Dictionary<string, HeliosReferenceFrame> frames, DateTimeOffset now)
    {
        if (!data.MeridianShips.Ships.TryGetValue(order.ShipId, out var ship)
            || ship.OwnerCharacterId != order.CharacterId || ship.OwnerAccountId != order.AccountId
            || ship.LocationKind != "TRANSIT" || ship.OperationalStatus != "OPERATIONAL"
            || order.CurrentLegIndex < 0 || order.CurrentLegIndex >= order.Legs.Count)
            return null;

        var leg = order.Legs[order.CurrentLegIndex];
        string? originId = TrafficFrame(leg.FromLocationId);
        string? targetId = TrafficFrame(leg.ToLocationId);
        if (originId is null || targetId is null || originId == targetId || leg.TravelTicks <= 0
            || !frames.TryGetValue(originId, out var origin) || !frames.TryGetValue(targetId, out var target))
            return null;

        HeliosVector3 route = target.PositionAu - origin.PositionAu;
        if (!route.IsFinite || route.LengthSquared <= 0)
            return null;

        double elapsedTick = Math.Clamp((now - order.UpdatedAt).TotalSeconds / StationWorldTickSeconds, 0, 1);
        double progress = Math.Clamp((leg.TravelTicks - order.RemainingTicks + elapsedTick) / leg.TravelTicks, 0, 1);
        return new(ship.Id, order.Id, ship.ClassId, ship.VariantId,
            MeridianShipClassCatalog.GetRequired(ship.ClassId).DisplayName, ship.OwnerAccountId == viewer,
            origin.PositionAu + route * progress, route / Math.Sqrt(route.LengthSquared));
    }

    internal const int StationWorldTickSeconds = 15;

    private static string? TrafficFrame(string location) => location switch
    {
        MeridianLogistics.PlanetMainSpaceport or MeridianLogistics.PlanetOrbitalCargoTerminal
            or "NEW_EDEN_ORBIT" or KernNetwork.Valley => "Planet_2",
        KernNetwork.Meridian or "MERIDIAN" => "MERIDIAN",
        KernNetwork.Selena => "Moon_2_1",
        _ => null
    };
}
