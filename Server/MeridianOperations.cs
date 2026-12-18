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
    public DateTimeOffset? LastCargoAdvanceAt { get; set; }
    public List<MeridianCargoShipment> Shipments { get; set; } = [];
    public List<MeridianCargoWorkOrder> CargoWorkOrders { get; set; } = [];
}

internal sealed class MeridianCargoShipment
{
    public Guid Id { get; set; }
    public Guid RequestId { get; set; }
    public Guid CharacterId { get; set; }
    public string Direction { get; set; } = "PLANET_TO_STATION";
    public string Resource { get; set; } = "ORE";
    public MeridianCargoItem? TypedItem { get; set; }
    public Guid? ShipId { get; set; }
    public string? HoldId { get; set; }
    public bool LoadedOnShip { get; set; }
    public bool LedgerManaged { get; set; }
    public bool FirstVoyage { get; set; }
    public Guid? VoyageReceiptId { get; set; }
    public bool VoyageReturned { get; set; }
    public int Quantity { get; set; }
    public string Status { get; set; } = "QUEUED";
    public int RouteLeg { get; set; }
    public Guid? CargoWorkOrderId { get; set; }
    public string DispatcherNpcId { get; set; } = MeridianNpcOperations.CargoDispatcherId;
    public string PlanetaryCarrierNpcId { get; set; } = MeridianNpcOperations.PlanetaryAirCarrierId;
    public string OrbitalCarrierNpcId { get; set; } = MeridianNpcOperations.OrbitalFreightCarrierId;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

internal sealed class MeridianCargoWorkOrder
{
    public Guid Id { get; set; }
    public Guid ShipmentId { get; set; }
    public Guid CharacterId { get; set; }
    public string Operation { get; set; } = "LOAD";
    public string Status { get; set; } = "QUEUED";
    public string DispatcherNpcId { get; set; } = MeridianNpcOperations.CargoDispatcherId;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

internal sealed record MeridianCargoWorkOrderSnapshot(Guid Id, Guid ShipmentId,
    string Operation, string Status, string DispatcherNpcId,
    DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);
internal sealed record MeridianCargoRequest(Guid RequestId, int Quantity, string? ItemId = null,
    Guid? ShipId = null, string? HoldId = null, bool FirstVoyage = false);
internal sealed record MeridianCargoShipmentSnapshot(Guid Id, Guid RequestId, string Direction,
    string Resource, int Quantity, string Status, string CurrentNode, int RouteLeg,
    string DispatcherNpcId, string PlanetaryCarrierNpcId, string OrbitalCarrierNpcId,
    DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt, MeridianCargoItem? TypedItem = null,
    Guid? ShipId = null, string? HoldId = null, Guid? OwnerCharacterId = null, bool LoadedOnShip = false,
    bool FirstVoyage = false, Guid? VoyageReceiptId = null, bool VoyageReturned = false);
internal sealed record MeridianLogisticsSnapshot(int StationOreWarehouse,
    int? StationOreWarehouseCapacity, IReadOnlyList<MeridianCargoShipmentSnapshot> Shipments,
    IReadOnlyList<MeridianCargoWorkOrderSnapshot> CargoWorkOrders);

internal static class MeridianLogistics
{
    internal const string PlanetWorkshopWarehouse = "NEW_EDEN_WORKSHOP_WAREHOUSE";
    internal const string PlanetMainSpaceport = "NEW_EDEN_MAIN_SPACEPORT";
    internal const int SpaceportLeg = 2;
    internal const string PlanetOrbitalCargoTerminal = "NEW_EDEN_ORBITAL_CARGO_TERMINAL";
    internal const string StationCargoTerminal = "MERIDIAN_CARGO_TERMINAL";

    internal const string PlanetRegionalAirHub = "NEW_EDEN_REGIONAL_AIR_LOGISTICS_CENTER";
    private static readonly string[] OutboundRoute =
        [PlanetWorkshopWarehouse, PlanetRegionalAirHub, PlanetMainSpaceport,
         PlanetOrbitalCargoTerminal, StationCargoTerminal];
    private static readonly string[] InboundRoute =
        [StationCargoTerminal, PlanetOrbitalCargoTerminal, PlanetMainSpaceport,
         PlanetRegionalAirHub, PlanetWorkshopWarehouse];

    internal static IReadOnlyList<string> CargoRoute(string direction) => direction switch
    {
        "PLANET_TO_STATION" => OutboundRoute,
        "STATION_TO_PLANET" => InboundRoute,
        _ => []
    };

    internal static bool IsCargoStatusAtLeg(string direction, string status, int leg)
    {
        int terminalLeg = CargoRoute(direction).Count - 1;
        if (leg < 0 || leg > terminalLeg)
            return false;

        return status switch
        {
            "RESERVED" => leg == 0,
            "AWAITING_SHIP_LOADING" => direction == "PLANET_TO_STATION" && leg == SpaceportLeg,
            "AWAITING_SHIP_UNLOADING" => direction == "STATION_TO_PLANET" && leg == SpaceportLeg,
            "CANCELLED" => direction == "PLANET_TO_STATION" ? leg <= SpaceportLeg : leg == 0,
            "AWAITING_STATION_LOADING" => direction == "STATION_TO_PLANET" && leg == 0,
            "IN_TRANSIT" => leg > 0 && leg < terminalLeg,
            "ARRIVED" or "DELIVERED" => leg == terminalLeg,
            "ARRIVED_AWAITING_STATION_CAPACITY" or "AWAITING_STATION_UNLOADING" =>
                direction == "PLANET_TO_STATION" && leg == terminalLeg,
            "ARRIVED_AWAITING_PLANET_CAPACITY" => direction == "STATION_TO_PLANET" && leg == terminalLeg,
            _ => false
        };
    }

    internal static (MeridianCargoShipmentSnapshot? Shipment, string? Error) ReserveOutbound(
        MeridianLogisticsState station, EdenLogisticsState planet, Guid characterId,
        MeridianCargoRequest request, DateTimeOffset now) =>
        Reserve(station, planet, characterId, request, "PLANET_TO_STATION", now);

    internal static (MeridianCargoShipmentSnapshot? Shipment, string? Error) ReserveInbound(
        MeridianLogisticsState station, EdenLogisticsState planet, Guid characterId,
        MeridianCargoRequest request, DateTimeOffset now) =>
        Reserve(station, planet, characterId, request, "STATION_TO_PLANET", now);

    internal static (MeridianCargoShipmentSnapshot? Shipment, string? Error) Reserve(
        MeridianLogisticsState station, EdenLogisticsState planet, Guid characterId,
        MeridianCargoRequest request, string direction, DateTimeOffset now, MeridianCargoItem? typedItem = null)
    {
        if (characterId == Guid.Empty || request.RequestId == Guid.Empty || request.Quantity <= 0)
            return (null, "invalid-meridian-cargo-request");

        MeridianCargoShipment? existing = station.Shipments.FirstOrDefault(x => x.RequestId == request.RequestId);
        if (existing is not null)
            return existing.CharacterId == characterId && existing.Quantity == request.Quantity
                && existing.Direction == direction && existing.TypedItem?.ItemId == request.ItemId
                && existing.ShipId == request.ShipId && existing.HoldId == request.HoldId
                && existing.FirstVoyage == request.FirstVoyage
                ? (Snapshot(existing), null) : (null, "idempotency-conflict");

        if (request.ItemId != typedItem?.ItemId)
            return (null, "invalid-meridian-cargo-request");
        if (typedItem is null && direction == "PLANET_TO_STATION")
        {
            if (planet.WorkshopWarehouseOre < request.Quantity)
                return (null, "insufficient-planetary-warehouse-stock");
            planet.WorkshopWarehouseOre -= request.Quantity;
        }
        else if (typedItem is null)
        {
            if (station.StationOreWarehouse < request.Quantity)
                return (null, "insufficient-meridian-warehouse-stock");
            station.StationOreWarehouse -= request.Quantity;
        }

        var shipment = new MeridianCargoShipment
        {
            Id = Guid.NewGuid(), RequestId = request.RequestId, CharacterId = characterId,
            Direction = direction, Quantity = request.Quantity, ShipId = request.ShipId, HoldId = request.HoldId,
            FirstVoyage = request.FirstVoyage,
            Resource = typedItem?.ItemId ?? "ORE", TypedItem = typedItem,
            Status = direction == "STATION_TO_PLANET" ? "AWAITING_STATION_LOADING" : "RESERVED",
            RouteLeg = 0, CreatedAt = now, UpdatedAt = now
        };
        station.Shipments.Add(shipment);
        if (direction == "STATION_TO_PLANET")
        {
            var work = CreateCargoWorkOrder(station, shipment, "LOAD", now);
            shipment.CargoWorkOrderId = work.Id;
        }
        return (Snapshot(shipment), null);
    }

    // Route legs and cargo operations are server-side logistics hand-offs.
    // NPC cargo dispatch is explicit and persistent; no physical carrier speed or
    // cargo capacity is fabricated by this logical first-stage implementation.
    internal static bool Advance(MeridianLogisticsState station, EdenLogisticsState planet,
        DateTimeOffset now, Func<MeridianCargoShipment, bool>? canReceiveTyped = null,
        Action<MeridianCargoShipment, int>? moveTyped = null,
        Action<MeridianCargoShipment>? receiveTyped = null,
        Func<MeridianCargoShipment, bool>? shipReadyForLeg = null,
        Func<MeridianCargoShipment, bool>? loadShip = null,
        Action<MeridianCargoShipment>? unloadShipAtSpaceport = null)
    {
        if (station.LastCargoAdvanceAt is DateTimeOffset previous && now <= previous)
            return false;

        bool changed = false;
        MeridianCargoWorkOrder[] existingWork = station.CargoWorkOrders.ToArray();

        foreach (MeridianCargoShipment shipment in station.Shipments
            .Where(x => x.Status is "RESERVED" or "IN_TRANSIT" or "ARRIVED"
                or "ARRIVED_AWAITING_STATION_CAPACITY" or "ARRIVED_AWAITING_PLANET_CAPACITY")
            .OrderBy(x => x.CreatedAt).ThenBy(x => x.Id).ToArray())
        {
            string[] route = shipment.Direction == "PLANET_TO_STATION" ? OutboundRoute : InboundRoute;
            if (shipment.RouteLeg < route.Length - 1)
            {
                bool outbound = shipment.Direction == "PLANET_TO_STATION";
                if (shipment.ShipId.HasValue && shipment.RouteLeg == SpaceportLeg
                    && outbound != shipment.LoadedOnShip)
                {
                    var work = CreateCargoWorkOrder(station, shipment, outbound ? "LOAD" : "UNLOAD", now);
                    shipment.CargoWorkOrderId = work.Id;
                    shipment.Status = outbound ? "AWAITING_SHIP_LOADING" : "AWAITING_SHIP_UNLOADING";
                    shipment.UpdatedAt = now;
                    changed = true;
                    continue;
                }
                if (shipment.LoadedOnShip && !shipReadyForLeg!(shipment))
                    continue;
                if (shipment.TypedItem is not null)
                    moveTyped!(shipment, shipment.RouteLeg);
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
                if (!CanReceive(shipment, station.StationOreWarehouseCapacity, station.StationOreWarehouse))
                {
                    if (shipment.Status != "ARRIVED_AWAITING_STATION_CAPACITY")
                    {
                        shipment.Status = "ARRIVED_AWAITING_STATION_CAPACITY";
                        shipment.UpdatedAt = now;
                        changed = true;
                    }
                    continue;
                }

                if (shipment.CargoWorkOrderId is null)
                {
                    var work = CreateCargoWorkOrder(station, shipment, "UNLOAD", now);
                    shipment.CargoWorkOrderId = work.Id;
                    shipment.Status = "AWAITING_STATION_UNLOADING";
                    shipment.UpdatedAt = now;
                    changed = true;
                }
            }
            else
            {
                if (!CanReceive(shipment, planet.WorkshopWarehouseCapacityValue, planet.WorkshopWarehouseOre))
                {
                    if (shipment.Status != "ARRIVED_AWAITING_PLANET_CAPACITY")
                    {
                        shipment.Status = "ARRIVED_AWAITING_PLANET_CAPACITY";
                        shipment.UpdatedAt = now;
                        changed = true;
                    }
                    continue;
                }
                if (shipment.TypedItem is null)
                    planet.WorkshopWarehouseOre += shipment.Quantity;
                else
                    receiveTyped!(shipment);
                shipment.Status = "DELIVERED";
                shipment.UpdatedAt = now;
                changed = true;
            }
        }

        // Advance only work orders that existed at the beginning of this tick.
        // A newly created load/unload order cannot complete in the same tick.
        foreach (MeridianCargoWorkOrder work in existingWork
            .Where(x => x.Status is "QUEUED" or "IN_PROGRESS")
            .OrderBy(x => x.CreatedAt).ThenBy(x => x.Id))
        {
            MeridianCargoShipment? shipment = station.Shipments.FirstOrDefault(x => x.Id == work.ShipmentId);
            if (shipment is null || shipment.CharacterId != work.CharacterId
                || shipment.CargoWorkOrderId != work.Id)
            {
                work.Status = "BLOCKED";
                work.UpdatedAt = now;
                changed = true;
                continue;
            }

            if (work.Status == "QUEUED")
            {
                work.Status = "IN_PROGRESS";
                work.UpdatedAt = now;
                changed = true;
                continue;
            }

            if (work.Operation == "LOAD")
            {
                if (shipment.ShipId.HasValue && !loadShip!(shipment))
                    continue;
                shipment.LoadedOnShip = shipment.ShipId.HasValue;
                work.Status = "COMPLETED";
                shipment.CargoWorkOrderId = null;
                shipment.Status = shipment.RouteLeg > 0 ? "IN_TRANSIT" : "RESERVED";
                shipment.UpdatedAt = now;
                work.UpdatedAt = now;
                changed = true;
                continue;
            }

            if (work.Operation == "UNLOAD")
            {
                if (shipment.Status == "AWAITING_SHIP_UNLOADING")
                {
                    if (!shipReadyForLeg!(shipment))
                        continue;
                    unloadShipAtSpaceport!(shipment);
                    shipment.LoadedOnShip = false;
                    shipment.Status = "IN_TRANSIT";
                    shipment.CargoWorkOrderId = null;
                    shipment.UpdatedAt = now;
                    work.Status = "COMPLETED";
                    work.UpdatedAt = now;
                    changed = true;
                    continue;
                }

                if (!CanReceive(shipment, station.StationOreWarehouseCapacity, station.StationOreWarehouse))
                {
                    work.Status = "BLOCKED_CAPACITY";
                    shipment.CargoWorkOrderId = null;
                    shipment.Status = "ARRIVED_AWAITING_STATION_CAPACITY";
                    shipment.UpdatedAt = now;
                    work.UpdatedAt = now;
                    changed = true;
                    continue;
                }

                if (shipment.TypedItem is null)
                    station.StationOreWarehouse += shipment.Quantity;
                else
                    receiveTyped!(shipment);
                work.Status = "COMPLETED";
                shipment.LoadedOnShip = false;
                shipment.Status = "DELIVERED";
                shipment.CargoWorkOrderId = null;
                shipment.UpdatedAt = now;
                work.UpdatedAt = now;
                changed = true;
                continue;
            }

            work.Status = "BLOCKED";
            work.UpdatedAt = now;
            changed = true;
        }

        if (changed)
            station.LastCargoAdvanceAt = now;
        return changed;

        bool CanReceive(MeridianCargoShipment shipment, int? legacyCapacity, int legacyStock) =>
            shipment.TypedItem is not null ? canReceiveTyped!(shipment)
                : legacyCapacity is int capacity && shipment.Quantity <= capacity - legacyStock;
    }

    private static MeridianCargoWorkOrder CreateCargoWorkOrder(
        MeridianLogisticsState station, MeridianCargoShipment shipment, string operation,
        DateTimeOffset now)
    {
        var work = new MeridianCargoWorkOrder
        {
            Id = Guid.NewGuid(),
            ShipmentId = shipment.Id,
            CharacterId = shipment.CharacterId,
            Operation = operation,
            Status = "QUEUED",
            DispatcherNpcId = MeridianNpcOperations.CargoDispatcherId,
            CreatedAt = now,
            UpdatedAt = now
        };
        station.CargoWorkOrders.Add(work);
        return work;
    }

    internal static bool ConfigureStationWarehouse(MeridianLogisticsState state, int capacity)
    {
        if (capacity <= 0 || capacity < state.StationOreWarehouse)
            return false;
        state.StationOreWarehouseCapacity = capacity;
        return true;
    }

    internal static MeridianLogisticsSnapshot Snapshot(MeridianLogisticsState state, Guid? characterId = null)
    {
        MeridianCargoShipment[] shipments = state.Shipments
            .Where(x => characterId is null || x.CharacterId == characterId.Value).ToArray();
        HashSet<Guid> visibleShipmentIds = shipments.Select(x => x.Id).ToHashSet();
        return new MeridianLogisticsSnapshot(state.StationOreWarehouse,
            state.StationOreWarehouseCapacity, shipments.Select(Snapshot).ToArray(),
            state.CargoWorkOrders.Where(x => visibleShipmentIds.Contains(x.ShipmentId))
                .Select(x => new MeridianCargoWorkOrderSnapshot(x.Id, x.ShipmentId,
                    x.Operation, x.Status, x.DispatcherNpcId, x.CreatedAt, x.UpdatedAt)).ToArray());
    }

    internal static MeridianCargoShipmentSnapshot Snapshot(MeridianCargoShipment shipment)
    {
        string[] route = shipment.Direction == "PLANET_TO_STATION" ? OutboundRoute : InboundRoute;
        string node = route[Math.Clamp(shipment.RouteLeg, 0, route.Length - 1)];
        return new MeridianCargoShipmentSnapshot(shipment.Id, shipment.RequestId, shipment.Direction,
            shipment.Resource, shipment.Quantity, shipment.Status, node, shipment.RouteLeg,
            shipment.DispatcherNpcId, shipment.PlanetaryCarrierNpcId, shipment.OrbitalCarrierNpcId,
            shipment.CreatedAt, shipment.UpdatedAt, shipment.TypedItem, shipment.ShipId, shipment.HoldId,
            shipment.ShipId.HasValue ? shipment.CharacterId : null, shipment.LoadedOnShip,
            shipment.FirstVoyage, shipment.VoyageReceiptId, shipment.VoyageReturned);
    }
}


// Atomic read model for EGO's station panel. All collections are scoped to one character.
internal sealed record MeridianEgoStationOverview(
    IReadOnlyList<MeridianEgoShipStationStatus> Ships,
    MeridianLogisticsSnapshot Logistics, IReadOnlyList<MeridianCargoStock> CargoStock);

internal sealed record MeridianCargoStock(string ItemId, string LocationId, string Unit, int Available);

internal sealed record MeridianEgoShipStationStatus(
    MeridianShipSnapshot Ship,
    MeridianDockingOrderSnapshot? DockingOrder,
    MeridianStationServicesSnapshot Services,
    MeridianNavigationSnapshot? NavigationOrder);
