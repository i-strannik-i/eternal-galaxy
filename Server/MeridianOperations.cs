namespace EternalGalaxy.Server;

// NPC roles are logical station services, not decorative scene characters.
internal static class MeridianNpcOperations
{
    internal const string TrafficDispatcherId = "NPC-MERIDIAN-TRAFFIC-01";
    internal const string DockOperatorId = "NPC-MERIDIAN-DOCK-01";
    internal const string CargoDispatcherId = "NPC-MERIDIAN-CARGO-01";
    internal const string OrbitalFreightCarrierId = "NPC-HELIOS-ORBITAL-FREIGHT-01";
    internal const string PlanetaryAirCarrierId = NewEdenNpcRegistry.RegionalAirCarrierId;
    internal const string TechnicalServiceId = "NPC-MERIDIAN-TECH-01";
    internal const string SecurityServiceId = "NPC-MERIDIAN-SECURITY-01";

    // One deterministic server-world tick advances one trusted operational transition.
    // It does not claim to simulate physical Unity movement or real flight duration.
    internal static bool Advance(MeridianStationState station, MeridianShipRegistryState registry,
        DateTimeOffset now)
    {
        bool changed = false;
        foreach (MeridianDockingOrderRecord order in station.Orders
            .Where(x => x.Status is "RESERVED" or "APPROACHING")
            .OrderBy(x => x.ReservedAt ?? x.CreatedAt).ThenBy(x => x.Id).ToArray())
        {
            (MeridianDockingOrderSnapshot? Order, string? Error) result =
                order.Status == "RESERVED"
                    ? MeridianDocking.BeginApproach(station, order.Id, now)
                    : MeridianDocking.CompleteDocking(station, order.Id, now);
            if (result.Order is not { } snapshot)
                continue;

            order.DispatcherNpcId ??= TrafficDispatcherId;
            order.DockOperatorNpcId ??= DockOperatorId;
            if (!registry.Ships.TryGetValue(order.ShipId, out MeridianShipRecord? ship))
                throw new InvalidDataException("Meridian NPC operations found an order without a registered ship.");

            if (snapshot.Status == "DOCKED")
            {
                if (ship.LocationKind != "STATION")
                {
                    ship.PreviousLocationId = ship.LocationId;
                    ship.PreviousLocationKind = ship.LocationKind;
                }
                ship.LocationId = "MERIDIAN";
                ship.LocationKind = "STATION";
            }

            SyncShipPresence(ship, snapshot.Status, snapshot.Id, now);
            changed = true;
        }

        foreach (MeridianDockingOrderRecord order in station.Orders
            .Where(x => x.Status == "DEPARTING")
            .OrderBy(x => x.DepartureStartedAt ?? x.CreatedAt).ThenBy(x => x.Id).ToArray())
        {
            var result = MeridianDocking.CompleteDeparture(station, order.Id, now);
            if (result.Order is not { } snapshot)
                continue;
            if (!registry.Ships.TryGetValue(order.ShipId, out MeridianShipRecord? ship))
                throw new InvalidDataException("Meridian departure references a missing ship.");
            ship.LocationId = string.IsNullOrWhiteSpace(ship.PreviousLocationId)
                ? "HELIOS_ORBIT" : ship.PreviousLocationId;
            ship.LocationKind = string.IsNullOrWhiteSpace(ship.PreviousLocationKind)
                ? "SPACE" : ship.PreviousLocationKind;
            ship.PreviousLocationId = null;
            ship.PreviousLocationKind = null;
            SyncShipPresence(ship, snapshot.Status, snapshot.Id, now);
            changed = true;
        }
        return changed;
    }

    private static void SyncShipPresence(MeridianShipRecord ship, string status, Guid orderId,
        DateTimeOffset now)
    {
        ship.StationPresence = status switch
        {
            "QUEUED" => "QUEUED",
            "RESERVED" => "RESERVED",
            "APPROACHING" => "APPROACHING",
            "DOCKED" => "DOCKED",
            "DEPARTING" => "DEPARTING",
            "DEPARTED" or "CANCELLED" => "NONE",
            _ => ship.StationPresence
        };
        ship.ActiveDockingOrderId = ship.StationPresence == "NONE" ? null : orderId;
        ship.UpdatedAt = now;
    }
}

internal sealed class MeridianLogisticsState
{
    public int StationOreWarehouse { get; set; }
    public int? StationOreWarehouseCapacity { get; set; }
    public List<MeridianCargoShipment> Shipments { get; set; } = [];
}

internal sealed class MeridianCargoShipment
{
    public Guid Id { get; set; }
    public Guid RequestId { get; set; }
    public Guid CharacterId { get; set; }
    public string Direction { get; set; } = "PLANET_TO_STATION";
    public string Resource { get; set; } = "ORE";
    public int Quantity { get; set; }
    public string Status { get; set; } = "QUEUED";
    public int RouteLeg { get; set; }
    public string DispatcherNpcId { get; set; } = MeridianNpcOperations.CargoDispatcherId;
    public string PlanetaryCarrierNpcId { get; set; } = MeridianNpcOperations.PlanetaryAirCarrierId;
    public string OrbitalCarrierNpcId { get; set; } = MeridianNpcOperations.OrbitalFreightCarrierId;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

internal sealed record MeridianCargoRequest(Guid RequestId, int Quantity);
internal sealed record MeridianCargoShipmentSnapshot(Guid Id, Guid RequestId, string Direction,
    string Resource, int Quantity, string Status, string CurrentNode, int RouteLeg,
    string DispatcherNpcId, string PlanetaryCarrierNpcId, string OrbitalCarrierNpcId,
    DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);
internal sealed record MeridianLogisticsSnapshot(int StationOreWarehouse,
    int? StationOreWarehouseCapacity, IReadOnlyList<MeridianCargoShipmentSnapshot> Shipments);

internal static class MeridianLogistics
{
    internal const string PlanetWorkshopWarehouse = "NEW_EDEN_WORKSHOP_WAREHOUSE";
    internal const string PlanetMainSpaceport = "NEW_EDEN_MAIN_SPACEPORT";
    internal const string PlanetOrbitalCargoTerminal = "NEW_EDEN_ORBITAL_CARGO_TERMINAL";
    internal const string StationCargoTerminal = "MERIDIAN_CARGO_TERMINAL";

    internal const string PlanetRegionalAirHub = "NEW_EDEN_REGIONAL_AIR_LOGISTICS_CENTER";
    private static readonly string[] OutboundRoute =
        [PlanetWorkshopWarehouse, PlanetRegionalAirHub, PlanetMainSpaceport,
         PlanetOrbitalCargoTerminal, StationCargoTerminal];
    private static readonly string[] InboundRoute =
        [StationCargoTerminal, PlanetOrbitalCargoTerminal, PlanetMainSpaceport,
         PlanetRegionalAirHub, PlanetWorkshopWarehouse];

    internal static (MeridianCargoShipmentSnapshot? Shipment, string? Error) ReserveOutbound(
        MeridianLogisticsState station, EdenLogisticsState planet, Guid characterId,
        MeridianCargoRequest request, DateTimeOffset now) =>
        Reserve(station, planet, characterId, request, "PLANET_TO_STATION", now);

    internal static (MeridianCargoShipmentSnapshot? Shipment, string? Error) ReserveInbound(
        MeridianLogisticsState station, EdenLogisticsState planet, Guid characterId,
        MeridianCargoRequest request, DateTimeOffset now) =>
        Reserve(station, planet, characterId, request, "STATION_TO_PLANET", now);

    private static (MeridianCargoShipmentSnapshot? Shipment, string? Error) Reserve(
        MeridianLogisticsState station, EdenLogisticsState planet, Guid characterId,
        MeridianCargoRequest request, string direction, DateTimeOffset now)
    {
        if (characterId == Guid.Empty || request.RequestId == Guid.Empty || request.Quantity <= 0)
            return (null, "invalid-meridian-cargo-request");

        MeridianCargoShipment? existing = station.Shipments.FirstOrDefault(x => x.RequestId == request.RequestId);
        if (existing is not null)
            return existing.CharacterId == characterId && existing.Quantity == request.Quantity
                && existing.Direction == direction
                ? (Snapshot(existing), null) : (null, "idempotency-conflict");

        if (direction == "PLANET_TO_STATION")
        {
            if (planet.WorkshopWarehouseOre < request.Quantity)
                return (null, "insufficient-planetary-warehouse-stock");
            planet.WorkshopWarehouseOre -= request.Quantity;
        }
        else
        {
            if (station.StationOreWarehouse < request.Quantity)
                return (null, "insufficient-meridian-warehouse-stock");
            station.StationOreWarehouse -= request.Quantity;
        }

        var shipment = new MeridianCargoShipment
        {
            Id = Guid.NewGuid(), RequestId = request.RequestId, CharacterId = characterId,
            Direction = direction, Quantity = request.Quantity, Status = "RESERVED",
            RouteLeg = 0, CreatedAt = now, UpdatedAt = now
        };
        station.Shipments.Add(shipment);
        return (Snapshot(shipment), null);
    }

    // Route legs are logical logistics hand-offs, not fabricated geographic coordinates or
    // real travel-time claims. Each world tick advances at most one hand-off per shipment.
    internal static bool Advance(MeridianLogisticsState station, EdenLogisticsState planet,
        DateTimeOffset now)
    {
        bool changed = false;
        foreach (MeridianCargoShipment shipment in station.Shipments
            .Where(x => x.Status is "RESERVED" or "IN_TRANSIT" or "ARRIVED_AWAITING_STATION_CAPACITY" or "ARRIVED_AWAITING_PLANET_CAPACITY")
            .OrderBy(x => x.CreatedAt).ThenBy(x => x.Id))
        {
            string[] route = shipment.Direction == "PLANET_TO_STATION" ? OutboundRoute : InboundRoute;
            if (shipment.RouteLeg < route.Length - 1)
            {
                shipment.RouteLeg++;
                shipment.Status = shipment.RouteLeg == route.Length - 1 ? "ARRIVED" : "IN_TRANSIT";
                shipment.UpdatedAt = now;
                changed = true;
            }

            if (shipment.Status is not ("ARRIVED" or "ARRIVED_AWAITING_STATION_CAPACITY"
                or "ARRIVED_AWAITING_PLANET_CAPACITY"))
                continue;

            if (shipment.Direction == "PLANET_TO_STATION")
            {
                int? capacity = station.StationOreWarehouseCapacity;
                if (capacity is null || shipment.Quantity > capacity.Value - station.StationOreWarehouse)
                {
                    if (shipment.Status != "ARRIVED_AWAITING_STATION_CAPACITY")
                    {
                        shipment.Status = "ARRIVED_AWAITING_STATION_CAPACITY";
                        shipment.UpdatedAt = now;
                        changed = true;
                    }
                    continue;
                }
                station.StationOreWarehouse += shipment.Quantity;
            }
            else
            {
                if (shipment.Quantity > planet.WorkshopWarehouseCapacityValue - planet.WorkshopWarehouseOre)
                {
                    if (shipment.Status != "ARRIVED_AWAITING_PLANET_CAPACITY")
                    {
                        shipment.Status = "ARRIVED_AWAITING_PLANET_CAPACITY";
                        shipment.UpdatedAt = now;
                        changed = true;
                    }
                    continue;
                }
                planet.WorkshopWarehouseOre += shipment.Quantity;
            }
            shipment.Status = "DELIVERED";
            shipment.UpdatedAt = now;
            changed = true;
        }
        return changed;
    }

    internal static bool ConfigureStationWarehouse(MeridianLogisticsState state, int capacity)
    {
        if (capacity <= 0 || capacity < state.StationOreWarehouse)
            return false;
        state.StationOreWarehouseCapacity = capacity;
        return true;
    }

    internal static MeridianLogisticsSnapshot Snapshot(MeridianLogisticsState state, Guid? characterId = null) =>
        new(state.StationOreWarehouse, state.StationOreWarehouseCapacity,
            state.Shipments.Where(x => characterId is null || x.CharacterId == characterId.Value)
                .Select(Snapshot).ToArray());

    private static MeridianCargoShipmentSnapshot Snapshot(MeridianCargoShipment shipment)
    {
        string[] route = shipment.Direction == "PLANET_TO_STATION" ? OutboundRoute : InboundRoute;
        string node = route[Math.Clamp(shipment.RouteLeg, 0, route.Length - 1)];
        return new MeridianCargoShipmentSnapshot(shipment.Id, shipment.RequestId, shipment.Direction,
            shipment.Resource, shipment.Quantity, shipment.Status, node, shipment.RouteLeg,
            shipment.DispatcherNpcId, shipment.PlanetaryCarrierNpcId, shipment.OrbitalCarrierNpcId,
            shipment.CreatedAt, shipment.UpdatedAt);
    }
}
