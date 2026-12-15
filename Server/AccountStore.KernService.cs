using EternalGalaxy;

namespace EternalGalaxy.Server;

internal sealed record KernDispatchRequest(Guid RequestId, string Destination, bool Cargo);
internal sealed record KernServiceSnapshot(string LocationId, Guid? ShipId, string? ShipStatus,
    string? CargoLocation, int Deliveries, KernTripSnapshot? Trip);
internal sealed record KernTripSnapshot(Guid Id, string Status, string Origin, string Destination,
    string LegFrom, string LegTo, long LegStartUnix, long LegEndUnix, bool Cargo);
internal sealed class KernServiceRecord
{
    public Guid ShipId { get; set; }
    public string? CargoLocation { get; set; }
    public int Deliveries { get; set; }
    public List<KernTripRecord> Trips { get; set; } = [];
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
}

internal sealed partial class AccountStore
{
    private const string KernContainer = "NE_SERVICE_CONTAINER";
    private const string CarrierOwner = "PUBLIC_LOGISTICS";
    private const string OnBoard = "ONBOARD";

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
            return (KernSnapshot(data, service), null);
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
                return (KernSnapshot(data, service), null);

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
            Write(data);
            return (KernSnapshot(data, service), null);
        }
    }

    internal (KernServiceSnapshot? State, string? Error) DispatchStarterKern(Guid account, Guid character,
        KernDispatchRequest request, DateTimeOffset now)
    {
        if (request.RequestId == Guid.Empty || string.IsNullOrWhiteSpace(request.Destination))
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
                    ? (KernSnapshot(data, service), null) : (null, "idempotency-conflict");

            if (ship.OperationalStatus != "OPERATIONAL")
                return (null, "kern-not-operational");
            if (ship.StationPresence != "NONE" || ship.LocationKind == "TRANSIT")
                return (null, "kern-busy");
            string[] stops = KernNetwork.Plan(ship.LocationId, request.Destination);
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
            service.Trips.Add(trip);
            ship.LocationKind = "TRANSIT";
            ship.UpdatedAt = now;
            Write(data);
            return (KernSnapshot(data, service), null);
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
        if (trip == null || trip.Status != "IN_TRANSIT" || now < trip.LegEnd)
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
            || service.ShipId != ship.Id || service.Trips.LastOrDefault() is not { Status: "IN_TRANSIT" } trip)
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

    private static KernServiceSnapshot KernSnapshot(StoreData data, KernServiceRecord? service)
    {
        if (service == null || !data.MeridianShips.Ships.TryGetValue(service.ShipId, out var ship))
            return new(KernNetwork.Valley, null, null, null, 0, null);
        var trip = service.Trips.LastOrDefault();
        return new(ship.LocationId, ship.Id, ship.OperationalStatus, service.CargoLocation, service.Deliveries,
            trip == null ? null : new(trip.Id, trip.Status, trip.Stops[0], trip.Stops[^1], trip.Stops[trip.Leg],
                trip.Stops[trip.Leg + 1], trip.LegStart.ToUnixTimeSeconds(), trip.LegEnd.ToUnixTimeSeconds(), trip.Cargo));
    }
}
