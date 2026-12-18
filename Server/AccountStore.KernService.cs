using EternalGalaxy;

namespace EternalGalaxy.Server;

internal sealed record KernDispatchRequest(Guid RequestId, string Destination, bool Cargo,
    string? ItemId = null, int Quantity = 0);
internal sealed record KernServiceSnapshot(string LocationId, Guid? ShipId, string? ShipStatus,
    string? CargoLocation, int Deliveries, KernTripSnapshot? Trip, KernSurfaceStock[]? SurfaceStock = null,
    bool StarterClaimRequiresProduction = false, KernSurfaceVisit? SurfaceVisit = null,
    bool CanBindProducedKern = false);
internal sealed record KernSurfaceVisit(Guid TripId, string Site, float X, float Z, DateTimeOffset UpdatedAt);
internal sealed record KernSurfaceCommand(Guid TripId, string Action, float X = 0, float Z = 0);
internal sealed record KernTripSnapshot(Guid Id, string Status, string Origin, string Destination,
    string LegFrom, string LegTo, long LegStartUnix, long LegEndUnix, bool Cargo, KernSurfaceFreight? Freight = null);
internal sealed class KernServiceRecord
{
    public Guid ShipId { get; set; }
    public string? CargoLocation { get; set; }
    public int Deliveries { get; set; }
    public List<KernTripRecord> Trips { get; set; } = [];
    public KernSurfaceVisit? SurfaceVisit { get; set; }
}
internal sealed class KernTripRecord
{
    public Guid Id { get; set; }
    public Guid ShipId { get; set; }
    public string[] Stops { get; set; } = [];
    public int Leg { get; set; }
    public string Status { get; set; } = "IN_TRANSIT";
    public DateTimeOffset LegStart { get; set; }
    public DateTimeOffset LegEnd { get; set; }
    public bool Cargo { get; set; }
    public KernSurfaceFreight? Freight { get; set; }
    internal bool InUse => Status is "LOADING" or "IN_TRANSIT" or "LANDING" or "UNLOADING" or "BLOCKED";
}

internal sealed partial class AccountStore
{
    private const string KernContainer = "NE_SERVICE_CONTAINER";
    private const string CarrierOwner = "PUBLIC_LOGISTICS";
    private const string OnBoard = "ONBOARD";
    internal bool RequireProducedFirstKern { get; set; }

    internal (KernServiceSnapshot? State, string? Error) ReadKernService(Guid account, Guid character, DateTimeOffset now)
    {
        lock (gate)
        {
            var data = Read();
            if (!OwnsCharacter(data, account, character))
                return (null, "character-not-found");
            var service = data.KernServices.GetValueOrDefault(character);
            if (service != null && AdvanceKernService(data, character, service, now))
                Write(data);
            return (KernSnapshot(data, character, service), null);
        }
    }

    internal (KernServiceSnapshot? State, string? Error) ClaimStarterKern(Guid account, Guid character, DateTimeOffset now)
    {
        lock (gate)
        {
            var data = Read();
            if (!OwnsCharacter(data, account, character))
                return (null, "character-not-found");
            var service = data.KernServices.GetValueOrDefault(character);
            if (service != null &&
                data.MeridianShips.Ships.TryGetValue(service.ShipId, out var current) && current.OperationalStatus != "DESTROYED")
                return (KernSnapshot(data, character, service), null);
            if (RequireProducedFirstKern && (service == null || service.CargoLocation == null))
            {
                var promised = FindRegionalKern(data, character);
                if (promised == null)
                    return (null, "kern-production-required");
                service = new KernServiceRecord { ShipId = promised.Id };
                data.KernServices[character] = service;
                Write(data);
                return (KernSnapshot(data, character, service), null);
            }

            var registered = RegisterPlayerShip(data, account, character, Guid.NewGuid(), "INDUSTRIAL",
                KernNetwork.Valley, "SURFACE", now);
            if (registered.Ship is not { } ship)
                return (null, registered.Error);
            ship.VariantId = "INDUSTRIAL_KERN";
            if (service == null)
            {
                service = new KernServiceRecord { CargoLocation = KernNetwork.Valley };
                string? error = ResourceLedger.Credit(data.ResourceLedger, Guid.NewGuid(), KernContainer,
                    ResourceCategory.Commodity, CarrierOwner, character.ToString("N"), KernNetwork.Valley,
                    1, "EA", now, "KERN_SERVICE_ALLOCATE");
                if (error != null)
                    return (null, error);
                data.KernServices.Add(character, service);
            }
            service.ShipId = ship.Id;
            service.SurfaceVisit = null;
            Write(data);
            return (KernSnapshot(data, character, service), null);
        }
    }

    internal (KernServiceSnapshot? State, string? Error) DispatchStarterKern(Guid account, Guid character,
        KernDispatchRequest request, DateTimeOffset now)
    {
        bool surfaceFreight = !string.IsNullOrEmpty(request.ItemId);
        if (request.RequestId == Guid.Empty || string.IsNullOrWhiteSpace(request.Destination)
            || (surfaceFreight ? request.Cargo || request.Quantity <= 0 : request.Quantity != 0))
            return (null, "invalid-kern-request");
        lock (gate)
        {
            var data = Read();
            if (!OwnsCharacter(data, account, character))
                return (null, "character-not-found");
            if (!data.KernServices.TryGetValue(character, out var service) ||
                !data.MeridianShips.Ships.TryGetValue(service.ShipId, out var ship))
                return (null, "kern-not-issued");
            if (AdvanceKernService(data, character, service, now))
                Write(data);

            var existing = service.Trips.Find(t => t.Id == request.RequestId);
            if (existing != null)
                return existing.Stops[^1] == request.Destination && existing.Cargo == request.Cargo
                    && (existing.Freight?.ItemId ?? "") == (request.ItemId ?? "")
                    && (existing.Freight?.Quantity ?? 0) == request.Quantity
                    ? (KernSnapshot(data, character, service), null) : (null, "idempotency-conflict");
            if (service.SurfaceVisit != null)
                return (null, "return-to-ship-first");
            if (ActiveShipCargo(data, ship.Id).Any())
                return (null, "kern-busy");

            if (ship.OperationalStatus != "OPERATIONAL")
                return (null, "kern-not-operational");
            if (ship.StationPresence != "NONE" || ship.LocationKind == "TRANSIT")
                return (null, "kern-busy");
            string start = RegionalLocation(ship);
            string[] stops = KernNetwork.Plan(start, request.Destination);
            if (stops.Length < 2)
                return (null, "kern-route-unavailable");
            if (request.Cargo)
            {
                if (service.CargoLocation != ship.LocationId || KernNetwork.CrateVolumeM3 > KernNetwork.GeneralHoldM3)
                    return (null, "kern-cargo-unavailable");
                string? error = MoveKernContainer(data, character, ship.LocationId, Hold(ship.Id), now);
                if (error != null)
                    return (null, error);
                service.CargoLocation = OnBoard;
            }

            var trip = new KernTripRecord
            {
                Id = request.RequestId, ShipId = ship.Id, Stops = stops, LegStart = now,
                LegEnd = now.AddSeconds(KernNetwork.LegSeconds(stops[0], stops[1])), Cargo = request.Cargo
            };
            if (surfaceFreight && ReserveSurfaceFreight(data, character, ship, trip, request, now) is { } freightError)
                return (null, freightError);
            service.Trips.Add(trip);
            ship.LocationKind = "TRANSIT";
            ship.UpdatedAt = now;
            Write(data);
            return (KernSnapshot(data, character, service), null);
        }
    }

    internal (KernServiceSnapshot? State, string? Error) ChangeKernSurfaceMode(Guid account, Guid character,
        KernSurfaceCommand request, DateTimeOffset now)
    {
        lock (gate)
        {
            var data = Read();
            if (!OwnsCharacter(data, account, character))
                return (null, "character-not-found");
            if (!data.KernServices.TryGetValue(character, out var service)
                || !data.MeridianShips.Ships.TryGetValue(service.ShipId, out var ship)
                || ship.OwnerCharacterId != character || ship.OwnerAccountId != account
                || ship.OperationalStatus != "OPERATIONAL" || ship.LocationKind != "SURFACE"
                || service.Trips.LastOrDefault() is not { Status: "ARRIVED" } trip
                || trip.Id != request.TripId || RegionalLocation(ship) != trip.Stops[^1])
                return (null, "kern-not-landed");

            var visit = service.SurfaceVisit;
            switch (request.Action)
            {
                case "exit":
                    if (visit != null)
                        return (KernSnapshot(data, character, service), null);
                    service.SurfaceVisit = new(trip.Id, RegionalLocation(ship), KernNetwork.SurfaceExitX, 0f, now);
                    break;
                case "board":
                    if (visit == null)
                        return (KernSnapshot(data, character, service), null);
                    if (MathF.Abs(visit.Z) > KernNetwork.SurfaceBoardRange)
                        return (null, "ship-door-out-of-range");
                    service.SurfaceVisit = null;
                    break;
                case "walk":
                    if (visit == null || !float.IsFinite(request.X) || !float.IsFinite(request.Z))
                        return (null, "invalid-surface-movement");
                    var step = KernNetwork.StepSurface(visit.X, visit.Z, request.X, request.Z,
                        (float)(now - visit.UpdatedAt).TotalSeconds);
                    if (step == (visit.X, visit.Z))
                        return (KernSnapshot(data, character, service), null);
                    service.SurfaceVisit = visit with { X = step.X, Z = step.Z, UpdatedAt = now };
                    break;
                default:
                    return (null, "invalid-surface-action");
            }
            Write(data);
            return (KernSnapshot(data, character, service), null);
        }
    }

    private static bool AdvanceKernNetwork(StoreData data, DateTimeOffset now)
    {
        bool changed = false;
        foreach (var (character, service) in data.KernServices)
            changed |= AdvanceKernService(data, character, service, now);
        return changed;
    }

    private static bool AdvanceKernService(StoreData data, Guid character, KernServiceRecord service, DateTimeOffset now)
    {
        var trip = service.Trips.LastOrDefault();
        if (trip == null || now < trip.LegEnd)
            return false;
        if (trip.Freight != null)
            return AdvanceSurfaceFreight(data, character, service, trip, now);
        if (trip.Status != "IN_TRANSIT")
            return false;
        var ship = data.MeridianShips.Ships[trip.ShipId];
        while (trip.Status == "IN_TRANSIT" && now >= trip.LegEnd)
        {
            ship.LocationId = trip.Stops[trip.Leg + 1];
            ship.UpdatedAt = trip.LegEnd;
            if (trip.Leg + 2 == trip.Stops.Length)
            {
                if (trip.Cargo)
                {
                    var error = MoveKernContainer(data, character, Hold(ship.Id), ship.LocationId, trip.LegEnd);
                    if (error != null)
                        throw new InvalidDataException($"Kern cargo delivery failed: {error}.");
                    service.CargoLocation = ship.LocationId;
                    service.Deliveries++;
                }
                ship.LocationKind = KernNetwork.IsOrbital(ship.LocationId) ? "SPACE" : "SURFACE";
                if (ship.ProductionOrderId != null && ship.LocationId == KernNetwork.Valley)
                    ship.LocationId = MeridianLogistics.PlanetMainSpaceport;
                trip.Status = "ARRIVED";
                break;
            }
            trip.Leg++;
            trip.LegStart = trip.LegEnd;
            trip.LegEnd = trip.LegStart.AddSeconds(KernNetwork.LegSeconds(trip.Stops[trip.Leg], trip.Stops[trip.Leg + 1]));
        }
        return true;
    }

    private static string? LoseKernTrip(StoreData data, MeridianShipRecord ship, DateTimeOffset now)
    {
        if (!data.KernServices.TryGetValue(ship.OwnerCharacterId, out var service)
            || service.ShipId != ship.Id || service.Trips.LastOrDefault() is not { } trip)
            return null;
        if (trip.Freight != null)
            return LoseSurfaceFreight(data, ship, trip, now);
        if (trip.Status != "IN_TRANSIT")
            return null;
        if (trip.Cargo)
        {
            string port = trip.Stops[trip.Leg];
            string? error = MoveKernContainer(data, ship.OwnerCharacterId, Hold(ship.Id), port, now);
            if (error != null)
                return error;
            service.CargoLocation = port;
        }
        trip.Status = "LOST";
        return null;
    }

    private static string? MoveKernContainer(StoreData data, Guid character, string from, string to, DateTimeOffset now) =>
        ResourceLedger.Transfer(data.ResourceLedger, Guid.NewGuid(), KernContainer, CarrierOwner,
            character.ToString("N"), from, to, 1, now);

    private static string Hold(Guid shipId) => $"KERN_HOLD_{shipId:N}";

    private static string RegionalLocation(MeridianShipRecord ship) =>
        ship.LocationId == MeridianLogistics.PlanetMainSpaceport ? KernNetwork.Valley : ship.LocationId;

    private static MeridianShipRecord? FindRegionalKern(StoreData data, Guid character) =>
        data.MeridianShips.Ships.Values.FirstOrDefault(ship => ship.OwnerCharacterId == character
            && ship.ProductionOrderId != null && IsKernAtCargoSpaceport(ship)
            && !ActiveShipCargo(data, ship.Id).Any());

    private KernServiceSnapshot KernSnapshot(StoreData data, Guid character, KernServiceRecord? service)
    {
        if (service == null || !data.MeridianShips.Ships.TryGetValue(service.ShipId, out var ship))
            return new(KernNetwork.Valley, null, null, null, 0, null,
                StarterClaimRequiresProduction: RequireProducedFirstKern,
                CanBindProducedKern: RequireProducedFirstKern && FindRegionalKern(data, character) != null);
        var trip = service.Trips.LastOrDefault();
        return new(RegionalLocation(ship), ship.Id, ship.OperationalStatus, service.CargoLocation, service.Deliveries,
            trip == null ? null : new(trip.Id, trip.Status, trip.Stops[0], trip.Stops[^1], trip.Stops[trip.Leg],
                trip.Stops[trip.Leg + 1], trip.LegStart.ToUnixTimeSeconds(), trip.LegEnd.ToUnixTimeSeconds(), trip.Cargo,
                trip.Freight),
            ship.LocationKind == "SURFACE" ? SurfaceStock(data, character, ship.LocationId) : [],
            SurfaceVisit: ship.OperationalStatus == "OPERATIONAL" && ship.LocationKind == "SURFACE" ? service.SurfaceVisit : null,
            CanBindProducedKern: RequireProducedFirstKern && ship.OperationalStatus == "DESTROYED"
                && FindRegionalKern(data, character) != null);
    }
}
