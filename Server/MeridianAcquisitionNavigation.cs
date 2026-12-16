namespace EternalGalaxy.Server;

internal sealed class MeridianAcquisitionNavigationOptions
{
    public List<MeridianShipyardOfferOptions> ShipyardOffers { get; set; } = [];
    public List<MeridianNavigationRouteOptions> NavigationRoutes { get; set; } = [];
    public bool ClearNavigationRoutes { get; set; }
}

internal sealed class MeridianShipyardOfferOptions
{
    public string OfferId { get; set; } = "";
    public string ClassId { get; set; } = "";
    public long PriceCredits { get; set; }
    public int InitialStock { get; set; }
    public string DeliveryLocationId { get; set; } = "";
}

internal sealed class MeridianNavigationRouteOptions
{
    public string RouteId { get; set; } = "";
    public string FromLocationId { get; set; } = "";
    public string ToLocationId { get; set; } = "";
    public int TravelTicks { get; set; }
}

internal sealed class MeridianShipyardState
{
    public Dictionary<string, MeridianShipyardOfferRecord> Offers { get; set; } = new(StringComparer.Ordinal);
    public Dictionary<Guid, MeridianShipPurchaseRecord> Purchases { get; set; } = [];
}

internal sealed class MeridianShipyardOfferRecord
{
    public string OfferId { get; set; } = "";
    public string ClassId { get; set; } = "";
    public long PriceCredits { get; set; }
    public int RemainingStock { get; set; }
    public string DeliveryLocationId { get; set; } = "";
}

internal sealed record MeridianShipyardOfferSnapshot(
    string OfferId, string ClassId, string DisplayName, long PriceCredits,
    int RemainingStock, string DeliveryLocationId);

internal sealed class MeridianShipPurchaseRecord
{
    public Guid RequestId { get; set; }
    public Guid AccountId { get; set; }
    public Guid CharacterId { get; set; }
    public string OfferId { get; set; } = "";
    public Guid ShipId { get; set; }
    public long PriceCredits { get; set; }
    public long RemainingCredits { get; set; }
    public DateTimeOffset PurchasedAt { get; set; }
}

internal sealed record MeridianShipyardPurchaseRequest(Guid RequestId, string OfferId);
internal sealed record MeridianShipyardPurchaseSnapshot(
    Guid RequestId, Guid ShipId, string OfferId, long PriceCredits,
    long RemainingCredits, MeridianShipSnapshot Ship, DateTimeOffset PurchasedAt);

internal sealed class MeridianNavigationState
{
    public List<MeridianNavigationRouteRecord> Routes { get; set; } = [];
    public Dictionary<Guid, MeridianNavigationOrderRecord> Orders { get; set; } = [];
}

internal sealed class MeridianNavigationRouteRecord
{
    public string RouteId { get; set; } = "";
    public string FromLocationId { get; set; } = "";
    public string ToLocationId { get; set; } = "";
    public int TravelTicks { get; set; }
}

internal sealed class MeridianNavigationOrderRecord
{
    public Guid Id { get; set; }
    public Guid RequestId { get; set; }
    public Guid ShipId { get; set; }
    public Guid AccountId { get; set; }
    public Guid CharacterId { get; set; }
    public string OriginLocationId { get; set; } = "";
    public string DestinationLocationId { get; set; } = "";
    public List<MeridianNavigationLegRecord> Legs { get; set; } = [];
    public int CurrentLegIndex { get; set; }
    public int RemainingTicks { get; set; }
    public string Status { get; set; } = "IN_TRANSIT";
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

internal sealed class MeridianNavigationLegRecord
{
    public string RouteId { get; set; } = "";
    public string FromLocationId { get; set; } = "";
    public string ToLocationId { get; set; } = "";
    public int TravelTicks { get; set; }
    public string ArrivalLocationKind { get; set; } = "SPACE";
}

internal sealed record MeridianNavigationRequest(Guid RequestId, string DestinationLocationId);
internal sealed record MeridianNavigationSnapshot(
    Guid Id, Guid ShipId, string OriginLocationId, string DestinationLocationId,
    string Status, string CurrentLocationId, string NextLocationId,
    int CurrentLeg, int TotalLegs, int RemainingTicks,
    DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);

internal static class MeridianAcquisitionNavigation
{
    internal static void Validate(MeridianAcquisitionNavigationOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var offerIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var offer in options.ShipyardOffers ?? [])
        {
            if (offer is null || string.IsNullOrWhiteSpace(offer.OfferId)
                || offer.OfferId.Length > 64 || !offerIds.Add(offer.OfferId.Trim()))
                throw new InvalidOperationException("Meridian shipyard contains an empty or duplicate offer ID.");
            if (string.IsNullOrWhiteSpace(offer.ClassId)
                || !MeridianShipClassCatalog.TryGet(offer.ClassId, out _))
                throw new InvalidOperationException($"Shipyard offer {offer.OfferId} has an unsupported ship class.");
            if (offer.PriceCredits <= 0 || offer.InitialStock < 0
                || string.IsNullOrWhiteSpace(offer.DeliveryLocationId)
                || offer.DeliveryLocationId.Length > 128)
                throw new InvalidOperationException($"Shipyard offer {offer.OfferId} has invalid price, stock or delivery location.");
        }

        var routeIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var route in options.NavigationRoutes ?? [])
        {
            if (route is null || string.IsNullOrWhiteSpace(route.RouteId)
                || route.RouteId.Length > 64 || !routeIds.Add(route.RouteId.Trim()))
                throw new InvalidOperationException("Meridian navigation contains an empty or duplicate route ID.");
            if (string.IsNullOrWhiteSpace(route.FromLocationId) || string.IsNullOrWhiteSpace(route.ToLocationId)
                || route.FromLocationId.Length > 128 || route.ToLocationId.Length > 128
                || string.Equals(route.FromLocationId.Trim(), route.ToLocationId.Trim(), StringComparison.Ordinal)
                || route.TravelTicks <= 0)
                throw new InvalidOperationException($"Navigation route {route.RouteId} has invalid endpoints or travel ticks.");
        }
    }

    internal static MeridianNavigationLegRecord[]? FindRoute(
        IReadOnlyList<MeridianNavigationRouteRecord> routes, string origin, string destination)
    {
        if (string.Equals(origin, destination, StringComparison.Ordinal))
            return null;

        var queue = new Queue<(string Location, List<MeridianNavigationLegRecord> Path)>();
        var visited = new HashSet<string>(StringComparer.Ordinal) { origin };
        queue.Enqueue((origin, []));
        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            foreach (var route in routes.Where(x => x.FromLocationId == current.Location)
                .OrderBy(x => x.RouteId, StringComparer.Ordinal))
            {
                if (!visited.Add(route.ToLocationId))
                    continue;
                var path = new List<MeridianNavigationLegRecord>(current.Path)
                {
                    new() { RouteId = route.RouteId, FromLocationId = route.FromLocationId,
                        ToLocationId = route.ToLocationId, TravelTicks = route.TravelTicks }
                };
                if (route.ToLocationId == destination)
                    return path.ToArray();
                queue.Enqueue((route.ToLocationId, path));
            }
        }
        return null;
    }

    internal static bool Advance(MeridianNavigationState state, MeridianShipRegistryState registry,
        DateTimeOffset now)
    {
        bool changed = false;
        foreach (var order in state.Orders.Values.Where(x => x.Status == "IN_TRANSIT")
            .OrderBy(x => x.CreatedAt).ThenBy(x => x.Id).ToArray())
        {
            if (!registry.Ships.TryGetValue(order.ShipId, out var ship))
            {
                order.Status = "BLOCKED";
                order.UpdatedAt = now;
                changed = true;
                continue;
            }

            if (now <= order.UpdatedAt)
                continue;

            order.RemainingTicks = Math.Max(0, order.RemainingTicks - 1);
            if (order.RemainingTicks == 0)
            {
                MeridianNavigationLegRecord leg = order.Legs[order.CurrentLegIndex];
                ship.LocationId = leg.ToLocationId;
                ship.LocationKind = leg.ArrivalLocationKind;
                ship.UpdatedAt = now;
                order.CurrentLegIndex++;
                if (order.CurrentLegIndex >= order.Legs.Count)
                {
                    order.Status = "ARRIVED";
                }
                else
                {
                    order.RemainingTicks = order.Legs[order.CurrentLegIndex].TravelTicks;
                    ship.LocationKind = "TRANSIT";
                }
            }
            order.UpdatedAt = now;
            changed = true;
        }
        return changed;
    }

    internal static MeridianNavigationSnapshot Snapshot(MeridianNavigationOrderRecord order)
    {
        string current = order.CurrentLegIndex >= order.Legs.Count
            ? order.DestinationLocationId : order.Legs[order.CurrentLegIndex].FromLocationId;
        string next = order.CurrentLegIndex >= order.Legs.Count
            ? order.DestinationLocationId : order.Legs[order.CurrentLegIndex].ToLocationId;
        return new(order.Id, order.ShipId, order.OriginLocationId, order.DestinationLocationId,
            order.Status, current, next, Math.Min(order.CurrentLegIndex + 1, order.Legs.Count),
            order.Legs.Count, order.RemainingTicks, order.CreatedAt, order.UpdatedAt);
    }
}
