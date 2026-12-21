using EternalGalaxy;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.WebUtilities;

namespace EternalGalaxy.Server;

internal static class Tokens
{
    internal static string Create() => WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
    internal static string Hash(string value) =>
        WebEncoders.Base64UrlEncode(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
}

internal sealed record CharacterDraft(string? Name, bool Female, int Complexion, int Uniform, int Background);
internal sealed record Character(Guid Id, string Name, bool Female, int Complexion, int Uniform,
    int Background, string SpawnPoint);
internal sealed record Player(Guid Id, string ProviderId);
internal sealed record GameSession(string Token, DateTimeOffset ExpiresAt);

internal sealed record AlphaRegistration(string? Nickname, string? DeviceKey);
internal sealed record AlphaSession(string Nickname, string Token, DateTimeOffset ExpiresAt);

internal sealed partial class AccountStore(string path, string? ownerYandexId, string? alphaOwnerKeyHash = null, Action? beforeCommit = null)
{
    private static readonly Regex NamePattern = new(@"\A\p{L}+(?: \p{L}+)?(?: ?[0-9]+)?\z",
        RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private const string ReservedName = "СТРАННИК";
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, object> StoreGates =
        new(OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);
    private readonly object gate = StoreGates.GetOrAdd(Path.GetFullPath(path), static _ => new object());

    internal GameSession SignIn(string providerId, DateTimeOffset now)
    {
        lock (gate)
        {
            var data = Read();
            if (!data.Players.TryGetValue(providerId, out Player? player))
            {
                player = new Player(Guid.NewGuid(), providerId);
                data.Players.Add(providerId, player);
            }

            return IssueSession(data, player.Id, now);
        }
    }

    internal (AlphaSession? Session, string? Error) RegisterAlpha(AlphaRegistration entry, DateTimeOffset now)
    {
        if (!TryNormalizeName(entry.Nickname, out string name, out string key))
            return (null, "invalid-name");
        string? deviceKey = entry.DeviceKey;
        if (deviceKey is not { Length: 43 } ||
            deviceKey.Any(c => !char.IsAsciiLetterOrDigit(c) && c is not '-' and not '_'))
            return (null, "invalid-device-key");

        string deviceHash = Tokens.Hash(deviceKey);
        lock (gate)
        {
            var data = Read();
            if (data.AlphaAccounts.TryGetValue(key, out var existing))
            {
                if (!HashMatches(deviceHash, existing.DeviceHash))
                    return (null, "nickname-in-use");
                var returning = IssueSession(data, existing.PlayerId, now);
                return (new AlphaSession(existing.Nickname, returning.Token, returning.ExpiresAt), null);
            }

            var yandexOwner = FindYandexOwner(data);
            if (key == ReservedName && !HashMatches(deviceHash, alphaOwnerKeyHash))
                return (null, "reserved-name");

            Guid playerId = key == ReservedName && yandexOwner != null ? yandexOwner.Id : Guid.NewGuid();
            if (data.Characters.Any(x => x.NameKey == key && x.Account != playerId))
                return (null, "nickname-in-use");
            data.AlphaAccounts.Add(key, new AlphaAccount(name, playerId, deviceHash));
            var session = IssueSession(data, playerId, now);
            return (new AlphaSession(name, session.Token, session.ExpiresAt), null);
        }
    }

    private GameSession IssueSession(StoreData data, Guid playerId, DateTimeOffset now)
    {
        foreach (string expired in data.Sessions.Where(x => x.Value.ExpiresAt <= now).Select(x => x.Key).ToArray())
            data.Sessions.Remove(expired);
        string token = Tokens.Create();
        DateTimeOffset expiration = now.AddHours(12);
        data.Sessions.Add(Tokens.Hash(token), new SessionRecord(playerId, expiration));
        Write(data);
        return new GameSession(token, expiration);
    }

    private Player? FindYandexOwner(StoreData data) => !string.IsNullOrWhiteSpace(ownerYandexId)
        && data.Players.TryGetValue(ownerYandexId, out Player? owner) ? owner : null;

    private static bool HashMatches(string candidate, string? stored) => stored is { Length: 43 } &&
        CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(candidate), Encoding.ASCII.GetBytes(stored));

    private static bool TryNormalizeName(string? input, out string name, out string key)
    {
        name = key = "";
        if (input is null || input.Length > 96)
            return false;
        try
        {
            name = input.Trim().Normalize(NormalizationForm.FormC);
        }
        catch (ArgumentException)
        {
            return false;
        }
        if (name.Length > 24 || !NamePattern.IsMatch(name))
            return false;
        key = name.ToUpperInvariant().Normalize(NormalizationForm.FormC);
        return true;
    }
    internal Guid? Authenticate(string? token, DateTimeOffset now)
    {
        if (token is not { Length: 43 })
            return null;
        lock (gate)
        {
            var data = Read();
            return data.Sessions.TryGetValue(Tokens.Hash(token), out var session) && session.ExpiresAt > now
                ? session.PlayerId : null;
        }
    }

    internal void Revoke(string token)
    {
        lock (gate)
        {
            var data = Read();
            if (data.Sessions.Remove(Tokens.Hash(token)))
                Write(data);
        }
    }

    internal Character[] List(Guid account)
    {
        lock (gate)
            return Read().Characters.Where(x => x.Account == account).Select(x => x.Character).ToArray();
    }

    internal (EdenSnapshot? State, string? Error) Eden(Guid account, Guid character, DateTimeOffset now,
        EdenOrder? order = null)
    {
        lock (gate)
        {
            var data = Read();
            if (!data.Characters.Any(entry => entry.Account == account && entry.Character.Id == character))
                return (null, "character-not-found");

            EdenCitizen citizen = data.EdenCitizens.TryGetValue(character, out var saved) ? saved : new();
            bool ledgerMode = data.ResourceLedgerMigrationVersion >= ResourceLedgerMigration.CurrentVersion;
            ResourceLedgerLegacyAdapter.EconomyProjection? projection = ledgerMode
                ? ResourceLedgerLegacyAdapter.ProjectEconomy(data, character, citizen) : null;

            bool advanced = NewEdenEconomy.Advance(data.EdenDistrict, citizen, now);
            if (order is null)
            {
                EdenSnapshot snapshot = NewEdenEconomy.Snapshot(data.EdenDistrict, citizen, now);
                if (ledgerMode)
                {
                    string? adapterError = ResourceLedgerLegacyAdapter.CommitEconomy(
                        data, character, projection!, citizen, now);
                    if (adapterError is not null)
                        return (snapshot, "resource-ledger-adapter-failed:" + adapterError);
                }
                if (advanced) Write(data);
                return (snapshot, null);
            }
            if (order.Revision != citizen.Revision)
            {
                EdenSnapshot snapshot = NewEdenEconomy.Snapshot(data.EdenDistrict, citizen, now);
                if (ledgerMode)
                {
                    string? adapterError = ResourceLedgerLegacyAdapter.CommitEconomy(
                        data, character, projection!, citizen, now);
                    if (adapterError is not null)
                        return (snapshot, "resource-ledger-adapter-failed:" + adapterError);
                }
                if (advanced) Write(data);
                return (snapshot, "state-changed");
            }

            string? error = NewEdenEconomy.Apply(data.EdenDistrict, citizen, order);
            EdenSnapshot resultSnapshot = NewEdenEconomy.Snapshot(data.EdenDistrict, citizen, now);
            if (ledgerMode)
            {
                string? adapterError = ResourceLedgerLegacyAdapter.CommitEconomy(
                    data, character, projection!, citizen, now);
                if (adapterError is not null)
                    return (resultSnapshot, "resource-ledger-adapter-failed:" + adapterError);
            }

            if (error is null)
            {
                citizen.Revision++;
                data.EdenCitizens[character] = citizen;
                Write(data);
                // Keep the balances captured before the ledger adapter cleared its projections.
                return (resultSnapshot with { Revision = citizen.Revision }, null);
            }

            if (advanced)
                Write(data);
            return (resultSnapshot, error);
        }
    }

    internal (EdenLogisticsSnapshot? State, string? Error) EdenLogistics(Guid account, Guid character, DateTimeOffset now)
    {
        lock (gate)
        {
            var data = Read();
            if (!data.Characters.Any(entry => entry.Account == account && entry.Character.Id == character))
                return (null, "character-not-found");
            if (data.ResourceLedgerMigrationVersion >= ResourceLedgerMigration.CurrentVersion)
                ResourceLedgerLegacyAdapter.ProjectLogistics(data);
            return (NewEdenLogistics.Snapshot(data.EdenDistrict, data.EdenLogistics, now), null);
        }
    }

    internal (EdenCargoBatchSnapshot? Batch, string? Error) ReserveEdenCargo(
        Guid account, Guid character, EdenCargoLoadRequest request, DateTimeOffset now)
    {
        lock (gate)
        {
            var data = Read();
            if (!data.Characters.Any(entry => entry.Account == account && entry.Character.Id == character))
                return (null, "character-not-found");

            bool ledgerMode = data.ResourceLedgerMigrationVersion >= ResourceLedgerMigration.CurrentVersion;
            if (ledgerMode)
                ResourceLedgerLegacyAdapter.ProjectLogistics(data);

            var result = NewEdenLogistics.ReserveCargo(data.EdenLogistics, character, request, now);
            if (result.Error is not null)
                return result;

            if (ledgerMode)
            {
                EdenCargoBatch batch = data.EdenLogistics.CargoBatches
                    .Single(x => x.RequestId == request.RequestId);
                string? ledgerError = ResourceLedgerLegacyAdapter.CommitCargoReservation(data, batch, now);
                if (ledgerError is not null)
                    return (null, "resource-ledger-adapter-failed:" + ledgerError);
            }

            Write(data);
            return result;
        }
    }

    internal (EdenCargoBatchSnapshot? Batch, string? Error) DispatchEdenCargo(
        Guid account, Guid character, EdenCargoDispatchRequest request, DateTimeOffset now)
    {
        lock (gate)
        {
            var data = Read();
            if (!data.Characters.Any(entry => entry.Account == account && entry.Character.Id == character))
                return (null, "character-not-found");

            bool ledgerMode = data.ResourceLedgerMigrationVersion >= ResourceLedgerMigration.CurrentVersion;
            if (ledgerMode)
                ResourceLedgerLegacyAdapter.ProjectLogistics(data);
            var before = ledgerMode
                ? ResourceLedgerLegacyAdapter.CaptureCargoTransport(data.EdenLogistics)
                : null;
            var result = NewEdenLogistics.DispatchCargo(data.EdenLogistics, request, now);
            if (result.Error is null)
            {
                if (ledgerMode)
                {
                    string? ledgerError = ResourceLedgerLegacyAdapter.CommitTransportTransitions(data, before!, now);
                    if (ledgerError is not null)
                        return (null, "resource-ledger-adapter-failed:" + ledgerError);
                }
                Write(data);
            }
            return result;
        }
    }

    // Advances the shared colony simulation independently of player API requests.
    internal void AdvanceWorld(DateTimeOffset now)
    {
        lock (gate)
        {
            var data = Read();
            bool ledgerMode = data.ResourceLedgerMigrationVersion >= ResourceLedgerMigration.CurrentVersion;
            if (ledgerMode)
            {
                ResourceLedgerLegacyAdapter.ProjectLogistics(data);
                ResourceLedgerLegacyAdapter.ProjectMeridianWarehouse(data);
            }
            var transportBefore = ledgerMode
                ? ResourceLedgerLegacyAdapter.CaptureCargoTransport(data.EdenLogistics)
                : null;
            long minedBefore = data.EdenLogistics.RomanUnitsMined;
            bool changed = NewEdenEconomy.AdvanceDistrict(data.EdenDistrict, now);
            changed |= NewEdenLogistics.Advance(data.EdenDistrict, data.EdenLogistics, now);
            if (ledgerMode)
            {
                string? productionError = ResourceLedgerLegacyAdapter.CommitQuarryProduction(data, minedBefore, now);
                if (productionError is not null)
                    throw new InvalidOperationException("Resource Ledger quarry production commit failed: " + productionError);
            }
            changed |= NewEdenLogistics.AdvanceDispatch(data.EdenLogistics, now);
            changed |= NewEdenLogistics.AdvanceTransport(data.EdenLogistics, data.EdenDistrict, now);
            if (ledgerMode)
            {
                string? ledgerError = ResourceLedgerLegacyAdapter.CommitTransportTransitions(data,
                    transportBefore!, now);
                if (ledgerError is not null)
                    throw new InvalidOperationException("Resource Ledger transport commit failed: " + ledgerError);
            }
            changed |= MeridianNpcOperations.Advance(data.MeridianStation, data.MeridianShips, now);
            changed |= MeridianStationServices.Advance(data.MeridianServices,
                data.MeridianStation, data.MeridianShips, now);
            changed |= MeridianNpcFleet.Advance(data.MeridianStation, data.MeridianShips,
                data.MeridianServices, now);
            changed |= SyncMeridianQueueAssignments(data, now);
            changed |= MeridianAcquisitionNavigation.Advance(data.MeridianNavigation, data.MeridianShips, now);
            changed |= AdvanceKernNetwork(data, now);
            var meridianCargoBefore = ledgerMode
                ? ResourceLedgerLegacyAdapter.CaptureMeridianCargo(data.MeridianCargo)
                : null;
            long cargoLedgerRevision = data.ResourceLedger.Revision;
            changed |= MeridianLogistics.Advance(data.MeridianCargo, data.EdenLogistics, now,
                shipment => (shipment.ShipId is null || shipment.Direction == "STATION_TO_PLANET"
                    || IsShipReadyForCargoLeg(data, shipment)) && CanReceiveTypedCargo(data.ResourceLedger, shipment),
                (shipment, fromLeg) => MoveTypedCargo(data.ResourceLedger, shipment, fromLeg, now),
                shipment => ReceiveTypedCargo(data.ResourceLedger, shipment, now),
                shipment => IsShipReadyForCargoLeg(data, shipment),
                shipment => LoadKernCargo(data, shipment, now),
                shipment => UnloadKernAtSpaceport(data.ResourceLedger, shipment, now));
            changed |= AdvanceFirstVoyages(data, now);
            if (data.ResourceLedger.Revision != cargoLedgerRevision
                && ResourceLedger.ValidateInvariants(data.ResourceLedger) is { } cargoError)
                throw new InvalidDataException($"Typed Meridian cargo ledger is invalid: {cargoError}.");
            if (ledgerMode)
            {
                string? meridianLedgerError = ResourceLedgerLegacyAdapter.CommitMeridianCargoTransitions(
                    data, meridianCargoBefore!, now);
                if (meridianLedgerError is not null)
                    throw new InvalidOperationException("Resource Ledger Meridian cargo commit failed: " + meridianLedgerError);
            }
            foreach (EdenCitizen citizen in data.EdenCitizens.Values)
                changed |= NewEdenEconomy.AdvanceCitizen(citizen, now);
            changed |= AdvanceEskinAgents(data, now);
            if (changed)
                Write(data);
        }
    }


    // Ship provisioning and movement updates are trusted server operations only.
    // Client requests identify a ship by ID; owner and class are always resolved from this registry.
    internal (MeridianShipSnapshot? Ship, string? Error) RegisterMeridianShipFromTrustedSystem(
        Guid account, Guid characterId, Guid shipId, string classId, string locationId,
        string locationKind, DateTimeOffset now)
    {
        lock (gate)
        {
            var data = Read();
            var (ship, error) = RegisterPlayerShip(data, account, characterId, shipId, classId,
                locationId, locationKind, now);
            if (ship is null)
                return (null, error);
            Write(data);
            return (ToMeridianShipSnapshot(ship), null);
        }
    }

    private static (MeridianShipRecord? Ship, string? Error) RegisterPlayerShip(StoreData data,
        Guid account, Guid characterId, Guid shipId, string classId, string locationId,
        string locationKind, DateTimeOffset now)
    {
        if (account == Guid.Empty || characterId == Guid.Empty || shipId == Guid.Empty
            || string.IsNullOrWhiteSpace(locationId))
            return (null, "invalid-ship-registration");
        if (!MeridianShipClassCatalog.TryGet(classId, out MeridianShipClassProfile profile))
            return (null, "unsupported-ship-class");

        string normalizedLocationKind = (locationKind ?? "").Trim().ToUpperInvariant();
        if (normalizedLocationKind is not ("SPACE" or "SURFACE" or "STATION" or "TRANSIT" or "STORED"))
            return (null, "invalid-ship-location-kind");
        if (!OwnsCharacter(data, account, characterId))
            return (null, "character-not-found");
        if (data.MeridianShips.Ships.ContainsKey(shipId))
            return (null, "ship-already-registered");

        var ship = new MeridianShipRecord
        {
            Id = shipId,
            OwnerKind = "PLAYER",
            OwnerAccountId = account,
            OwnerCharacterId = characterId,
            ClassId = profile.ClassId,
            LocationId = locationId.Trim(),
            LocationKind = normalizedLocationKind,
            OperationalStatus = "OPERATIONAL",
            StationPresence = "NONE",
            RegisteredAt = now,
            UpdatedAt = now
        };
        data.MeridianShips.Ships.Add(shipId, ship);
        return (ship, null);
    }

    // Navigation, shipyard and recovery services may update location/condition.
    // This method is not exposed as a player endpoint.
    internal (Guid? ShipId, string? Error) ProvisionMeridianNpcVesselFromTrustedSystem(
        string npcOwnerId, Guid shipId, string classId, string locationId, string missionId, DateTimeOffset now)
    {
        string ownerId = (npcOwnerId ?? "").Trim();
        string normalizedMission = (missionId ?? "").Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(ownerId) || ownerId.Length > 96 || shipId == Guid.Empty
            || string.IsNullOrWhiteSpace(locationId) || normalizedMission != "ROUND_TRIP")
            return (null, "invalid-npc-vessel-registration");
        if (!IsKnownMeridianNpcOwner(ownerId))
            return (null, "unknown-npc-owner");
        if (!MeridianShipClassCatalog.TryGet(classId, out MeridianShipClassProfile profile))
            return (null, "unsupported-ship-class");

        lock (gate)
        {
            var data = Read();
            if (data.MeridianShips.Ships.ContainsKey(shipId))
                return (null, "ship-already-registered");
            var ship = new MeridianShipRecord
            {
                Id = shipId,
                OwnerKind = "NPC",
                OwnerNpcId = ownerId,
                ClassId = profile.ClassId,
                LocationId = locationId.Trim(),
                LocationKind = "SPACE",
                OperationalStatus = "OPERATIONAL",
                StationPresence = "NONE",
                MissionId = normalizedMission,
                MissionState = "ARRIVAL_REQUESTED",
                RegisteredAt = now,
                UpdatedAt = now
            };
            data.MeridianShips.Ships.Add(shipId, ship);
            Write(data);
            return (shipId, null);
        }
    }

    internal MeridianNpcVesselSnapshot? GetMeridianNpcVesselFromTrustedSystem(Guid shipId)
    {
        lock (gate)
        {
            if (!Read().MeridianShips.Ships.TryGetValue(shipId, out MeridianShipRecord? ship)
                || ship.OwnerKind != "NPC" || string.IsNullOrWhiteSpace(ship.OwnerNpcId))
                return null;
            return new MeridianNpcVesselSnapshot(ship.Id, ship.OwnerNpcId, ship.ClassId,
                ship.LocationId, ship.LocationKind, ship.OperationalStatus, ship.StationPresence,
                ship.ActiveDockingOrderId, ship.MissionId, ship.MissionState, ship.LastMissionError);
        }
    }

    private static bool IsKnownMeridianNpcOwner(string ownerId) =>
        NewEdenNpcRegistry.TryGet(ownerId, out _)
        || ownerId == MeridianNpcOperations.TrafficDispatcherId
        || ownerId == MeridianNpcOperations.DockOperatorId
        || ownerId == MeridianNpcOperations.CargoDispatcherId
        || ownerId == MeridianNpcOperations.OrbitalFreightCarrierId
        || ownerId == MeridianNpcOperations.TechnicalServiceId
        || ownerId == MeridianNpcOperations.SecurityServiceId;

    internal (MeridianShipSnapshot? Ship, string? Error) UpdateMeridianShipFromTrustedSystem(
        Guid shipId, string locationId, string locationKind, string operationalStatus, DateTimeOffset now)
    {
        if (shipId == Guid.Empty || string.IsNullOrWhiteSpace(locationId))
            return (null, "invalid-ship-location");
        string normalizedKind = (locationKind ?? "").Trim().ToUpperInvariant();
        string normalizedStatus = (operationalStatus ?? "").Trim().ToUpperInvariant();
        if (normalizedKind is not ("SPACE" or "SURFACE" or "STATION" or "TRANSIT" or "STORED")
            || normalizedStatus is not ("OPERATIONAL" or "DAMAGED" or "DISABLED" or "DESTROYED"))
            return (null, "invalid-ship-state");

        lock (gate)
        {
            var data = Read();
            if (!data.MeridianShips.Ships.TryGetValue(shipId, out MeridianShipRecord? ship))
                return (null, "ship-not-found");
            if (ship.StationPresence != "NONE")
                return (null, "ship-in-station-flow");
            if (data.MeridianNavigation.Orders.Values.Any(x => x.ShipId == shipId && x.Status == "IN_TRANSIT"))
                return (null, "ship-in-navigation");

            if (data.KernServices.TryGetValue(ship.OwnerCharacterId, out var kern) && kern.ShipId == shipId)
            {
                if (ship.OperationalStatus == "DESTROYED" && normalizedStatus != "DESTROYED")
                    return (null, "ship-destroyed");
                if (normalizedStatus == "DESTROYED")
                {
                    if (LoseKernTrip(data, ship, now) is { } cargoError)
                        return (null, cargoError);
                }
                else if (kern.Trips.LastOrDefault()?.InUse == true)
                    return (null, "ship-in-navigation");
            }
            ship.LocationId = locationId.Trim();
            ship.LocationKind = normalizedKind;
            ship.OperationalStatus = normalizedStatus;
            ship.UpdatedAt = now;
            Write(data);
            return (ToMeridianShipSnapshot(ship), null);
        }
    }

    internal MeridianShipSnapshot[] ListMeridianShips(Guid account, Guid characterId)
    {
        lock (gate)
        {
            var data = Read();
            if (!data.Characters.Any(x => x.Account == account && x.Character.Id == characterId))
                return [];
            return data.MeridianShips.Ships.Values
                .Where(x => x.OwnerKind == "PLAYER" && x.OwnerAccountId == account && x.OwnerCharacterId == characterId)
                .OrderBy(x => x.RegisteredAt)
                .Select(ToMeridianShipSnapshot)
                .ToArray();
        }
    }

    internal MeridianShipSnapshot? GetMeridianShip(Guid account, Guid characterId, Guid shipId)
    {
        lock (gate)
        {
            var data = Read();
            if (!data.Characters.Any(x => x.Account == account && x.Character.Id == characterId)
                || !data.MeridianShips.Ships.TryGetValue(shipId, out MeridianShipRecord? ship)
                || ship.OwnerKind != "PLAYER" || ship.OwnerAccountId != account || ship.OwnerCharacterId != characterId)
                return null;
            return ToMeridianShipSnapshot(ship);
        }
    }

    internal (MeridianDockingOrderSnapshot? Order, string? Error) GetMeridianShipDockingOrder(
        Guid account, Guid characterId, Guid shipId)
    {
        lock (gate)
        {
            var data = Read();
            if (!data.Characters.Any(x => x.Account == account && x.Character.Id == characterId))
                return (null, "character-not-found");
            if (!data.MeridianShips.Ships.TryGetValue(shipId, out MeridianShipRecord? ship))
                return (null, "ship-not-found");
            if (ship.OwnerKind != "PLAYER" || ship.OwnerAccountId != account || ship.OwnerCharacterId != characterId)
                return (null, "ship-not-owned");
            return (MeridianDocking.GetActiveOrder(data.MeridianStation, shipId), null);
        }
    }

    internal void InitializeMeridianAcquisitionNavigation(MeridianAcquisitionNavigationOptions options)
    {
        MeridianAcquisitionNavigation.Validate(options);
        lock (gate)
        {
            var data = Read();
            bool changed = false;
            foreach (var configured in options.ShipyardOffers ?? [])
            {
                string offerId = configured.OfferId.Trim();
                string classId = MeridianShipClassCatalog.GetRequired(configured.ClassId).ClassId;
                string locationId = configured.DeliveryLocationId.Trim();
                if (data.MeridianShipyard.Offers.TryGetValue(offerId, out var existing))
                {
                    if (existing.ClassId != classId || existing.PriceCredits != configured.PriceCredits
                        || existing.DeliveryLocationId != locationId)
                        throw new InvalidOperationException($"Shipyard offer {offerId} conflicts with its persisted definition.");
                    continue;
                }
                data.MeridianShipyard.Offers.Add(offerId, new MeridianShipyardOfferRecord
                {
                    OfferId = offerId, ClassId = classId, PriceCredits = configured.PriceCredits,
                    RemainingStock = configured.InitialStock, DeliveryLocationId = locationId
                });
                changed = true;
            }

            var configuredRoutes = options.NavigationRoutes ?? [];
            if (configuredRoutes.Count > 0 || options.ClearNavigationRoutes)
            {
                var routes = configuredRoutes.Select(x => new MeridianNavigationRouteRecord
                {
                    RouteId = x.RouteId.Trim(), FromLocationId = x.FromLocationId.Trim(),
                    ToLocationId = x.ToLocationId.Trim(), TravelTicks = x.TravelTicks
                }).OrderBy(x => x.RouteId, StringComparer.Ordinal).ToList();
                if (JsonSerializer.Serialize(data.MeridianNavigation.Routes, Json)
                    != JsonSerializer.Serialize(routes, Json))
                {
                    data.MeridianNavigation.Routes = routes;
                    changed = true;
                }
            }
            if (changed)
                Write(data);
        }
    }

    internal (MeridianShipyardOfferSnapshot[]? Offers, string? Error) GetMeridianShipyardOffers(
        Guid account, Guid characterId)
    {
        lock (gate)
        {
            var data = Read();
            if (!data.Characters.Any(x => x.Account == account && x.Character.Id == characterId))
                return (null, "character-not-found");
            var offers = data.MeridianShipyard.Offers.Values.OrderBy(x => x.OfferId, StringComparer.Ordinal)
                .Select(x =>
                {
                    var profile = MeridianShipClassCatalog.GetRequired(x.ClassId);
                    return new MeridianShipyardOfferSnapshot(x.OfferId, profile.ClassId,
                        profile.DisplayName, x.PriceCredits, x.RemainingStock, x.DeliveryLocationId);
                }).ToArray();
            return (offers, null);
        }
    }

    internal (MeridianShipyardPurchaseSnapshot? Purchase, string? Error) PurchaseMeridianShip(
        Guid account, Guid characterId, MeridianShipyardPurchaseRequest request, DateTimeOffset now)
    {
        if (request.RequestId == Guid.Empty || string.IsNullOrWhiteSpace(request.OfferId))
            return (null, "invalid-shipyard-purchase");
        lock (gate)
        {
            var data = Read();
            if (!data.Characters.Any(x => x.Account == account && x.Character.Id == characterId))
                return (null, "character-not-found");
            if (data.MeridianShipyard.Purchases.TryGetValue(request.RequestId, out var previous))
            {
                if (previous.AccountId != account || previous.CharacterId != characterId
                    || previous.OfferId != request.OfferId.Trim())
                    return (null, "request-id-conflict");
                if (!data.MeridianShips.Ships.TryGetValue(previous.ShipId, out var priorShip))
                    throw new InvalidDataException("A persisted shipyard purchase references a missing ship.");
                return (new MeridianShipyardPurchaseSnapshot(previous.RequestId, previous.ShipId,
                    previous.OfferId, previous.PriceCredits, previous.RemainingCredits,
                    ToMeridianShipSnapshot(priorShip), previous.PurchasedAt), null);
            }

            if (!data.MeridianShipyard.Offers.TryGetValue(request.OfferId.Trim(), out var offer))
                return (null, "shipyard-offer-not-found");
            if (offer.RemainingStock <= 0)
                return (null, "shipyard-out-of-stock");
            EdenCitizen citizen = data.EdenCitizens.TryGetValue(characterId, out var saved)
                ? saved : new();
            NewEdenEconomy.AdvanceCitizen(citizen, now);
            if (citizen.Credits < offer.PriceCredits)
                return (null, "insufficient-credits");

            Guid shipId = Guid.NewGuid();
            var ship = new MeridianShipRecord
            {
                Id = shipId, OwnerKind = "PLAYER", OwnerAccountId = account,
                OwnerCharacterId = characterId, ClassId = offer.ClassId,
                LocationId = offer.DeliveryLocationId, LocationKind = "SPACE",
                OperationalStatus = "OPERATIONAL", StationPresence = "NONE",
                RegisteredAt = now, UpdatedAt = now
            };
            citizen.Credits -= offer.PriceCredits;
            data.EdenCitizens[characterId] = citizen;
            offer.RemainingStock--;
            data.MeridianShips.Ships.Add(shipId, ship);
            var purchase = new MeridianShipPurchaseRecord
            {
                RequestId = request.RequestId, AccountId = account, CharacterId = characterId,
                OfferId = offer.OfferId, ShipId = shipId, PriceCredits = offer.PriceCredits,
                RemainingCredits = citizen.Credits, PurchasedAt = now
            };
            data.MeridianShipyard.Purchases.Add(request.RequestId, purchase);
            Write(data);
            return (new MeridianShipyardPurchaseSnapshot(request.RequestId, shipId, offer.OfferId,
                offer.PriceCredits, citizen.Credits, ToMeridianShipSnapshot(ship), now), null);
        }
    }

    internal (MeridianNavigationSnapshot? Order, string? Error) RequestMeridianNavigation(
        Guid account, Guid characterId, Guid shipId, MeridianNavigationRequest request, DateTimeOffset now)
    {
        if (request.RequestId == Guid.Empty || string.IsNullOrWhiteSpace(request.DestinationLocationId)
            || request.DestinationLocationId.Length > 128)
            return (null, "invalid-navigation-request");
        string destination = request.DestinationLocationId.Trim();
        lock (gate)
        {
            var data = Read();
            if (!data.Characters.Any(x => x.Account == account && x.Character.Id == characterId))
                return (null, "character-not-found");
            if (!data.MeridianShips.Ships.TryGetValue(shipId, out var ship))
                return (null, "ship-not-found");
            if (ship.OwnerKind != "PLAYER" || ship.OwnerAccountId != account || ship.OwnerCharacterId != characterId)
                return (null, "ship-not-owned");

            var previous = data.MeridianNavigation.Orders.Values.FirstOrDefault(x => x.RequestId == request.RequestId);
            if (previous is not null)
            {
                if (previous.AccountId != account || previous.CharacterId != characterId
                    || previous.ShipId != shipId || previous.DestinationLocationId != destination)
                    return (null, "request-id-conflict");
                return (MeridianAcquisitionNavigation.Snapshot(previous), null);
            }
            if (ship.StationPresence != "NONE")
                return (null, "ship-in-station-flow");
            // An active navigation order is the most specific state: report it before
            // the derived TRANSIT location kind, which is set when that order starts.
            if (data.MeridianNavigation.Orders.Values.Any(x => x.ShipId == shipId && x.Status == "IN_TRANSIT"))
                return (null, "ship-already-in-navigation");
            var cargo = ActiveShipCargo(data, shipId).ToArray();
            bool outbound = cargo.FirstOrDefault()?.Direction == "PLANET_TO_STATION";
            bool atRouteOrigin = outbound ? IsKernAtCargoSpaceport(ship)
                : ship is { LocationKind: "SPACE", LocationId: KernNetwork.Meridian };
            string cargoDestination = outbound ? KernNetwork.Meridian : MeridianLogistics.PlanetMainSpaceport;
            if (cargo.Length > 0 && (!atRouteOrigin || destination != cargoDestination || cargo.Any(x => !x.LoadedOnShip)))
                return (null, "ship-cargo-not-ready-for-navigation");
            if (ship.LocationKind != "SPACE" && cargo.Length == 0)
                return (null, "ship-not-in-space");
            if (ship.OperationalStatus != "OPERATIONAL")
                return (null, "ship-not-operational");

            bool firstVoyageReturn = cargo.Length == 0 && atRouteOrigin && destination == MeridianLogistics.PlanetMainSpaceport
                && data.MeridianCargo.Shipments.Any(batch => batch.CharacterId == characterId && batch.ShipId == shipId
                    && batch.FirstVoyage && batch.Status == "DELIVERED" && !batch.VoyageReturned);
            var legs = cargo.Length > 0 || firstVoyageReturn ? KernCargoNavigationLegs(outbound)
                : MeridianAcquisitionNavigation.FindRoute(data.MeridianNavigation.Routes, ship.LocationId, destination);
            if (legs is null)
                return (null, "no-navigation-route");

            var order = new MeridianNavigationOrderRecord
            {
                Id = Guid.NewGuid(), RequestId = request.RequestId, ShipId = shipId,
                AccountId = account, CharacterId = characterId,
                OriginLocationId = ship.LocationId, DestinationLocationId = destination,
                Legs = legs.ToList(), CurrentLegIndex = 0, RemainingTicks = legs[0].TravelTicks,
                Status = "IN_TRANSIT", CreatedAt = now, UpdatedAt = now
            };
            ship.LocationKind = "TRANSIT";
            ship.UpdatedAt = now;
            data.MeridianNavigation.Orders.Add(order.Id, order);
            Write(data);
            return (MeridianAcquisitionNavigation.Snapshot(order), null);
        }
    }

    internal (MeridianNavigationSnapshot? Order, string? Error) GetMeridianNavigation(
        Guid account, Guid characterId, Guid shipId)
    {
        lock (gate)
        {
            var data = Read();
            if (!data.Characters.Any(x => x.Account == account && x.Character.Id == characterId))
                return (null, "character-not-found");
            if (!data.MeridianShips.Ships.TryGetValue(shipId, out var ship))
                return (null, "ship-not-found");
            if (ship.OwnerKind != "PLAYER" || ship.OwnerAccountId != account || ship.OwnerCharacterId != characterId)
                return (null, "ship-not-owned");
            var order = data.MeridianNavigation.Orders.Values
                .Where(x => x.ShipId == shipId && x.AccountId == account && x.CharacterId == characterId)
                .OrderByDescending(x => x.CreatedAt).FirstOrDefault();
            return order is null ? (null, "navigation-order-not-found")
                : (MeridianAcquisitionNavigation.Snapshot(order), null);
        }
    }

    private static MeridianShipSnapshot ToMeridianShipSnapshot(MeridianShipRecord ship)
    {
        MeridianShipClassProfile profile = MeridianShipClassCatalog.GetRequired(ship.ClassId);
        bool kern = ship.VariantId == "INDUSTRIAL_KERN";
        return new MeridianShipSnapshot(ship.Id, ship.OwnerCharacterId, profile.ClassId,
            kern ? "Керн" : profile.DisplayName, kern ? new MeridianShipDimensions(360, 180, 90) : profile.HullEnvelope,
            ship.LocationId, ship.LocationKind,
            ship.OperationalStatus, ship.StationPresence, ship.ActiveDockingOrderId,
            ship.RegisteredAt, ship.UpdatedAt, ship.VariantId, ship.ProductionOrderId,
            kern && ship.ProductionOrderId.HasValue ? Hold(ship.Id) : null,
            kern && ship.ProductionOrderId.HasValue ? KernNetwork.GeneralHoldM3 : null);
    }

    private static void SyncMeridianShipDockingState(
        MeridianShipRegistryState registry, MeridianDockingOrderSnapshot order, DateTimeOffset now)
    {
        if (!registry.Ships.TryGetValue(order.ShipId, out MeridianShipRecord? ship))
            throw new InvalidDataException("Docking order references a ship missing from the authoritative registry.");

        ship.StationPresence = order.Status switch
        {
            "QUEUED" => "QUEUED",
            "RESERVED" => "RESERVED",
            "APPROACHING" => "APPROACHING",
            "DOCKED" => "DOCKED",
            "DEPARTING" => "DEPARTING",
            "DEPARTED" or "CANCELLED" => "NONE",
            _ => throw new InvalidDataException($"Unknown Meridian docking state: {order.Status}")
        };
        ship.ActiveDockingOrderId = ship.StationPresence == "NONE" ? null : order.Id;
        ship.UpdatedAt = now;
    }

    private static bool SyncMeridianQueueAssignments(StoreData data, DateTimeOffset now)
    {
        bool changed = false;
        foreach (var order in data.MeridianStation.Orders.Where(order => order.Status == "RESERVED"))
        {
            if (data.MeridianShips.Ships.TryGetValue(order.ShipId, out var ship) && ship.StationPresence == "QUEUED")
            {
                ship.StationPresence = "RESERVED";
                ship.UpdatedAt = now;
                changed = true;
            }
        }
        return changed;
    }

    // Applies server-owned Meridian startup configuration. Empty configuration does not
    // preallocate named berths or warehouse capacity. Docking allocates temporary virtual
    // slots on demand, up to the station-wide 1,000-ship ceiling.
    internal MeridianBootstrapSnapshot InitializeMeridian(
        MeridianBootstrapOptions options, DateTimeOffset now)
    {
        string? validationError = MeridianBootstrap.Validate(options);
        if (validationError is not null)
            throw new InvalidOperationException($"Invalid Meridian startup configuration: {validationError}.");

        if (options.Berths.Count == 0 && options.Warehouse.OreCapacity is null)
            return GetMeridianBootstrapSnapshot();

        lock (gate)
        {
            var data = Read();
            bool changed = false;
            MeridianBootstrapState bootstrap = data.MeridianBootstrap ??= new();

            if (options.Berths.Count > 0)
            {
                string fingerprint = MeridianBootstrap.BerthFingerprint(options.Berths);
                if (!string.Equals(bootstrap.BerthManifestFingerprint, fingerprint,
                    StringComparison.Ordinal))
                {
                    foreach (MeridianBerthBootstrapOptions configured in options.Berths
                        .OrderBy(x => x.Id, StringComparer.Ordinal))
                    {
                        string id = configured.Id.Trim();
                        string zone = configured.Zone.Trim().ToUpperInvariant();
                        string[] classes = configured.AcceptedShipClasses
                            .Select(x => x.Trim().ToUpperInvariant())
                            .OrderBy(x => x, StringComparer.Ordinal).ToArray();
                        MeridianBerthRecord? existing = data.MeridianStation.Berths
                            .FirstOrDefault(x => x.Id == id);

                        bool definitionMatches = existing is not null
                            && existing.Zone == zone
                            && existing.AcceptedShipClasses.OrderBy(x => x, StringComparer.Ordinal)
                                .SequenceEqual(classes, StringComparer.Ordinal);
                        if (definitionMatches)
                            continue; // Preserve runtime maintenance/out-of-service state.

                        if (existing?.DockingOrderId is not null)
                            throw new InvalidOperationException(
                                $"Cannot change configured Meridian berth '{id}' while it is reserved or occupied.");

                        var result = MeridianDocking.ConfigureBerth(data.MeridianStation, id,
                            zone, classes, now, configured.Operational);
                        if (result.Error is not null)
                            throw new InvalidOperationException(
                                $"Could not configure Meridian berth '{id}': {result.Error}.");
                        changed = true;
                    }

                    // Reconciliation is additive/update-only. Omitted IDs are not deleted,
                    // because a config edit must never silently discard persisted station slots.
                    bootstrap.BerthManifestFingerprint = fingerprint;
                    changed = true;
                }
            }

            if (options.Warehouse.OreCapacity is int capacity)
            {
                if (data.MeridianCargo.StationOreWarehouseCapacity != capacity
                    && !MeridianLogistics.ConfigureStationWarehouse(data.MeridianCargo, capacity))
                    throw new InvalidOperationException(
                        "Meridian warehouse capacity cannot be lower than current stored inventory.");

                if (bootstrap.ConfiguredOreWarehouseCapacity != capacity)
                {
                    bootstrap.ConfiguredOreWarehouseCapacity = capacity;
                    changed = true;
                }
            }

            if (changed)
            {
                bootstrap.SchemaVersion = MeridianBootstrap.CurrentSchemaVersion;
                bootstrap.LastAppliedAt = now;
                SyncMeridianQueueAssignments(data, now);
                Write(data);
            }

            return SnapshotMeridianBootstrap(data);
        }
    }

    internal MeridianBootstrapSnapshot GetMeridianBootstrapSnapshot()
    {
        lock (gate)
            return SnapshotMeridianBootstrap(Read());
    }

    private static MeridianBootstrapSnapshot SnapshotMeridianBootstrap(StoreData data)
    {
        MeridianDockingSnapshot docking = MeridianDocking.Snapshot(data.MeridianStation);
        return new MeridianBootstrapSnapshot(
            data.MeridianBootstrap?.SchemaVersion ?? 0,
            docking.ConfiguredBerths,
            docking.AvailableBerths,
            docking.OutOfServiceBerths,
            data.MeridianCargo.StationOreWarehouseCapacity,
            data.MeridianBootstrap?.BerthManifestFingerprint,
            data.MeridianBootstrap?.LastAppliedAt);
    }

    // These internal station operations are called only by trusted server systems.
    internal (MeridianDockingSnapshot? State, string? Error) ConfigureMeridianBerth(
        string berthId, string zone, IEnumerable<string> acceptedShipClasses, DateTimeOffset now,
        bool operational = true)
    {
        lock (gate)
        {
            var data = Read();
            var result = MeridianDocking.ConfigureBerth(data.MeridianStation, berthId, zone,
                acceptedShipClasses, now, operational);
            if (result.Error is null)
            {
                SyncMeridianQueueAssignments(data, now);
                Write(data);
            }
            return result;
        }
    }

    internal (MeridianDockingSnapshot? State, string? Error) SetMeridianBerthOperational(
        string berthId, bool operational, DateTimeOffset now)
    {
        lock (gate)
        {
            var data = Read();
            var result = MeridianDocking.SetBerthOperational(data.MeridianStation, berthId, operational, now);
            if (result.Error is null)
            {
                SyncMeridianQueueAssignments(data, now);
                Write(data);
            }
            return result;
        }
    }

    internal (MeridianDockingOrderSnapshot? Order, string? Error) RequestMeridianDocking(
        Guid account, Guid characterId, Guid shipId, Guid requestId, DateTimeOffset now)
    {
        lock (gate)
        {
            var data = Read();
            if (!data.Characters.Any(x => x.Account == account && x.Character.Id == characterId))
                return (null, "character-not-found");
            if (!data.MeridianShips.Ships.TryGetValue(shipId, out MeridianShipRecord? ship))
                return (null, "ship-not-found");
            if (ship.OwnerKind != "PLAYER" || ship.OwnerAccountId != account || ship.OwnerCharacterId != characterId)
                return (null, "ship-not-owned");
            if (ship.LocationKind != "SPACE")
                return (null, "ship-not-in-space");
            if (ship.OperationalStatus != "OPERATIONAL")
                return (null, "ship-not-operational");
            if (data.KernServices.GetValueOrDefault(characterId)?.ShipId == ship.Id &&
                ship.ActiveDockingOrderId == null && ship.LocationId != KernNetwork.Meridian)
                return (null, "kern-outside-meridian-approach");
            if (ActiveShipCargo(data, shipId).Any() && ship.LocationId != KernNetwork.Meridian)
                return (null, "kern-outside-meridian-approach");
            // The docking core handles same-request retries idempotently and rejects a
            // different request while this ship already has an active station flow.
            var result = MeridianDocking.Request(data.MeridianStation, requestId,
                characterId, ship.Id, ship.ClassId, now);
            if (result.Order is { } order)
            {
                SyncMeridianShipDockingState(data.MeridianShips, order, now);
                SyncMeridianQueueAssignments(data, now);
                Write(data);
            }
            return result;
        }
    }

    internal (MeridianDockingOrderSnapshot? Order, string? Error) CancelMeridianDocking(
        Guid account, Guid characterId, Guid shipId, Guid orderId, DateTimeOffset now)
    {
        lock (gate)
        {
            var data = Read();
            if (!OwnsCharacter(data, account, characterId))
                return (null, "character-not-found");
            if (!data.MeridianShips.Ships.TryGetValue(shipId, out var ship)
                || ship.OwnerKind != "PLAYER" || ship.OwnerAccountId != account || ship.OwnerCharacterId != characterId)
                return (null, "ship-not-owned");
            var order = data.MeridianStation.Orders.FirstOrDefault(x => x.Id == orderId && x.ShipId == shipId);
            if (order is null)
                return (null, "docking-order-not-found");
            bool alreadyCancelled = order.Status == "CANCELLED";
            var result = MeridianDocking.Cancel(data.MeridianStation, orderId, now);
            if (!alreadyCancelled && result.Order is { } snapshot)
            {
                SyncMeridianShipDockingState(data.MeridianShips, snapshot, now);
                SyncMeridianQueueAssignments(data, now);
                Write(data);
            }
            return result;
        }
    }

    internal (MeridianDockingOrderSnapshot? Order, string? Error) AdvanceMeridianDocking(
        Guid orderId, string operation, DateTimeOffset now)
    {
        lock (gate)
        {
            var data = Read();
            var result = operation switch
            {
                "BEGIN_APPROACH" => MeridianDocking.BeginApproach(data.MeridianStation, orderId, now),
                "COMPLETE_DOCKING" => MeridianDocking.CompleteDocking(data.MeridianStation, orderId, now),
                "BEGIN_DEPARTURE" => MeridianDocking.BeginDeparture(data.MeridianStation, orderId, now),
                "COMPLETE_DEPARTURE" => MeridianDocking.CompleteDeparture(data.MeridianStation, orderId, now),
                "CANCEL" => MeridianDocking.Cancel(data.MeridianStation, orderId, now),
                _ => (null, "invalid-station-operation")
            };
            if (result.Order is { } order)
            {
                SyncMeridianShipDockingState(data.MeridianShips, order, now);
                SyncMeridianQueueAssignments(data, now);
                Write(data);
            }
            return result;
        }
    }

    internal (MeridianDockingOrderSnapshot? Order, string? Error) RequestMeridianDeparture(
        Guid account, Guid characterId, Guid shipId, DateTimeOffset now)
    {
        lock (gate)
        {
            var data = Read();
            if (!data.Characters.Any(x => x.Account == account && x.Character.Id == characterId))
                return (null, "character-not-found");
            if (!data.MeridianShips.Ships.TryGetValue(shipId, out MeridianShipRecord? ship))
                return (null, "ship-not-found");
            if (ship.OwnerKind != "PLAYER" || ship.OwnerAccountId != account || ship.OwnerCharacterId != characterId)
                return (null, "ship-not-owned");
            if (ship.ActiveDockingOrderId is not { } orderId)
                return (null, "ship-not-docked");
            MeridianDockingOrderRecord? active = data.MeridianStation.Orders.FirstOrDefault(x => x.Id == orderId);
            if (active is null)
                return (null, "docking-order-not-found");
            if (active.Status == "DEPARTING")
                return (MeridianDocking.GetActiveOrder(data.MeridianStation, shipId), null);
            if (active.Status != "DOCKED")
                return (null, "ship-not-docked");
            if (ActiveShipCargo(data, shipId).Any(cargo => cargo.Direction == "PLANET_TO_STATION"))
                return (null, "ship-cargo-awaiting-unload");
            if (ActiveShipCargo(data, shipId).Any(cargo => !cargo.LoadedOnShip))
                return (null, "ship-cargo-awaiting-load");

            MeridianStationServiceWorkOrder? service = data.MeridianServices.WorkOrders
                .FirstOrDefault(x => x.DockingOrderId == orderId);
            if (service is not null && service.Status != "READY_FOR_DEPARTURE")
                return (null, service.Status == "BLOCKED"
                    ? "station-service-blocked" : "station-service-incomplete");

            var result = MeridianDocking.BeginDeparture(data.MeridianStation, orderId, now);
            if (result.Order is { } order)
            {
                SyncMeridianShipDockingState(data.MeridianShips, order, now);
                Write(data);
            }
            return result;
        }
    }

    internal (MeridianLogisticsSnapshot? State, string? Error) GetMeridianLogistics(
        Guid account, Guid characterId)
    {
        lock (gate)
        {
            var data = Read();
            if (!data.Characters.Any(x => x.Account == account && x.Character.Id == characterId))
                return (null, "character-not-found");
            if (data.ResourceLedgerMigrationVersion >= ResourceLedgerMigration.CurrentVersion)
                ResourceLedgerLegacyAdapter.ProjectMeridianWarehouse(data);
            return (MeridianLogistics.Snapshot(data.MeridianCargo, characterId), null);
        }
    }

    // One lock/read produces a coherent, owner-scoped EGO station overview.
    internal (MeridianEgoStationOverview? Overview, string? Error) GetMeridianStationOverview(
        Guid account, Guid characterId)
    {
        lock (gate)
        {
            var data = Read();
            if (!data.Characters.Any(x => x.Account == account && x.Character.Id == characterId))
                return (null, "character-not-found");

            if (data.ResourceLedgerMigrationVersion >= ResourceLedgerMigration.CurrentVersion)
                ResourceLedgerLegacyAdapter.ProjectMeridianWarehouse(data);

            MeridianEgoShipStationStatus[] ships = data.MeridianShips.Ships.Values
                .Where(x => x.OwnerKind == "PLAYER" && x.OwnerAccountId == account
                    && x.OwnerCharacterId == characterId)
                .OrderBy(x => x.RegisteredAt)
                .Select(ship => new MeridianEgoShipStationStatus(
                    ToMeridianShipSnapshot(ship),
                    MeridianDocking.GetActiveOrder(data.MeridianStation, ship.Id),
                    MeridianStationServices.SnapshotForPlayer(
                        data.MeridianServices, characterId, ship.Id),
                    data.MeridianNavigation.Orders.Values
                        .Where(x => x.ShipId == ship.Id && x.AccountId == account && x.CharacterId == characterId)
                        .OrderByDescending(x => x.CreatedAt).Select(MeridianAcquisitionNavigation.Snapshot)
                        .FirstOrDefault()))
                .ToArray();

            return (new MeridianEgoStationOverview(
                ships, MeridianLogistics.Snapshot(data.MeridianCargo, characterId),
                ReadMeridianCargoStock(data.ResourceLedger, characterId)), null);
        }
    }

    internal (MeridianCargoShipmentSnapshot? Shipment, string? Error) ReserveMeridianCargo(
        Guid account, Guid characterId, MeridianCargoRequest request, bool outbound, DateTimeOffset now)
    {
        lock (gate)
        {
            var data = Read();
            if (!data.Characters.Any(x => x.Account == account && x.Character.Id == characterId))
                return (null, "character-not-found");
            if (request.ItemId is not null)
                return ReserveTypedMeridianCargo(data, account, characterId, request, outbound, now);
            if (request.ShipId.HasValue || request.HoldId is not null || request.FirstVoyage)
                return (null, "invalid-meridian-cargo-request");
            bool ledgerMode = data.ResourceLedgerMigrationVersion >= ResourceLedgerMigration.CurrentVersion;
            if (ledgerMode)
            {
                ResourceLedgerLegacyAdapter.ProjectLogistics(data);
                ResourceLedgerLegacyAdapter.ProjectMeridianWarehouse(data);
            }
            var result = outbound
                ? MeridianLogistics.ReserveOutbound(data.MeridianCargo, data.EdenLogistics, characterId, request, now)
                : MeridianLogistics.ReserveInbound(data.MeridianCargo, data.EdenLogistics, characterId, request, now);
            if (result.Shipment is not null)
            {
                if (ledgerMode)
                {
                    MeridianCargoShipment shipment = data.MeridianCargo.Shipments
                        .Single(x => x.Id == result.Shipment.Id);
                    if (shipment.LedgerManaged)
                        return result;
                    string? ledgerError = ResourceLedgerLegacyAdapter.CommitMeridianReservation(
                        data, shipment, outbound, now);
                    if (ledgerError is not null)
                        return (null, "resource-ledger-adapter-failed:" + ledgerError);
                }
                Write(data);
            }
            return result;
        }
    }

    internal bool ConfigureMeridianWarehouse(int capacity)
    {
        lock (gate)
        {
            var data = Read();
            if (data.ResourceLedgerMigrationVersion >= ResourceLedgerMigration.CurrentVersion)
                ResourceLedgerLegacyAdapter.ProjectMeridianWarehouse(data);
            if (!MeridianLogistics.ConfigureStationWarehouse(data.MeridianCargo, capacity))
                return false;
            Write(data);
            return true;
        }
    }

    internal (MeridianStationServiceWorkOrderSnapshot? WorkOrder, string? Error)
        RequestMeridianInspection(Guid account, Guid characterId, Guid shipId, Guid requestId,
            DateTimeOffset now)
    {
        lock (gate)
        {
            var data = Read();
            if (!data.Characters.Any(x => x.Account == account && x.Character.Id == characterId))
                return (null, "character-not-found");
            if (!data.MeridianShips.Ships.TryGetValue(shipId, out MeridianShipRecord? ship))
                return (null, "ship-not-found");
            if (ship.OwnerKind != "PLAYER" || ship.OwnerAccountId != account
                || ship.OwnerCharacterId != characterId)
                return (null, "ship-not-owned");
            var result = MeridianStationServices.RequestPlayerInspection(data.MeridianServices,
                data.MeridianStation, data.MeridianShips, characterId, shipId, requestId, now);
            if (result.WorkOrder is not null)
                Write(data);
            return result;
        }
    }

    internal (MeridianStationServicesSnapshot? State, string? Error)
        GetMeridianShipServices(Guid account, Guid characterId, Guid shipId)
    {
        lock (gate)
        {
            var data = Read();
            if (!data.Characters.Any(x => x.Account == account && x.Character.Id == characterId))
                return (null, "character-not-found");
            if (!data.MeridianShips.Ships.TryGetValue(shipId, out MeridianShipRecord? ship))
                return (null, "ship-not-found");
            if (ship.OwnerKind != "PLAYER" || ship.OwnerAccountId != account
                || ship.OwnerCharacterId != characterId)
                return (null, "ship-not-owned");
            return (MeridianStationServices.SnapshotForPlayer(data.MeridianServices,
                characterId, shipId), null);
        }
    }

    internal MeridianStationServicesSnapshot MeridianStationServicesFromTrustedSystem()
    {
        lock (gate)
            return MeridianStationServices.Snapshot(Read().MeridianServices);
    }

    internal MeridianDockingSnapshot MeridianDockingState()
    {
        lock (gate)
            return MeridianDocking.Snapshot(Read().MeridianStation);
    }

    internal (OrganizationSnapshot? Organization, string? Error) CreateOrganization(
        Guid account, OrganizationDraft draft, DateTimeOffset now)
    {
        lock (gate)
        {
            var data = Read();
            var result = CorporateSystem.Create(data.Organizations, account, draft, now);
            if (result.Organization is null)
                return (null, result.Error);
            Write(data);
            return (CorporateSystem.Snapshot(result.Organization), null);
        }
    }

    internal OrganizationSnapshot[] ListOrganizations(Guid account)
    {
        lock (gate)
            return Read().Organizations
                .Where(x => x.Members.Any(member => member.AccountId == account))
                .OrderBy(x => x.CreatedAt)
                .Select(CorporateSystem.Snapshot)
                .ToArray();
    }

    internal OrganizationSnapshot? GetOrganization(Guid account, Guid organizationId)
    {
        lock (gate)
        {
            var organization = Read().Organizations.FirstOrDefault(x =>
                x.Id == organizationId && x.Members.Any(member => member.AccountId == account));
            return organization is null ? null : CorporateSystem.Snapshot(organization);
        }
    }

    internal (Character? Result, string? Error) Create(Guid account, CharacterDraft draft)
    {
        if (draft.Complexion is < 0 or > 2 || draft.Uniform is < 0 or > 2 || draft.Background is < 0 or > 2)
            return (null, "invalid-character");
        if (!TryNormalizeName(draft.Name, out string name, out string key))
            return (null, "invalid-name");
        lock (gate)
        {
            var data = Read();
            data.AlphaAccounts.TryGetValue(key, out AlphaAccount? nickOwner);
            if (key == ReservedName && FindYandexOwner(data)?.Id != account && nickOwner?.PlayerId != account)
                return (null, "reserved-name");
            if (nickOwner != null && nickOwner.PlayerId != account)
                return (null, "name-taken");
            if (data.Characters.Any(x => x.NameKey == key))
                return (null, "name-taken");

            Character character = new(Guid.NewGuid(), name, draft.Female, draft.Complexion,
                draft.Uniform, draft.Background, "new-eden-arrivals");
            data.Characters.Add(new CharacterRecord(account, key, character));
            Write(data);
            return (character, null);
        }
    }

    private StoreData Read() => File.Exists(path)
        ? JsonSerializer.Deserialize<StoreData>(File.ReadAllText(path), Json)
            ?? throw new InvalidDataException("Player store contains no data.")
        : new StoreData();

    private void Write(StoreData data) => WriteSnapshot(path, data, overwrite: true, beforeCommit);

    internal static void WriteSnapshot(string path, StoreData data, bool overwrite,
        Action? beforeCommit = null) =>
        WriteAtomically(path, stream => JsonSerializer.Serialize(stream, data, Json), overwrite, beforeCommit);

    internal static void WriteAtomically(string path, Action<FileStream> write, bool overwrite,
        Action? beforeCommit = null)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                write(stream);
                stream.Flush(flushToDisk: true);
            }

            beforeCommit?.Invoke();

            // Windows can briefly deny replacement while another reader releases the old snapshot.
            for (int attempt = 0; ; attempt++)
            {
                try
                {
                    File.Move(temporary, path, overwrite);
                    break;
                }
                catch (Exception ex) when (attempt < 4 &&
                    (ex is IOException || ex is UnauthorizedAccessException))
                {
                    Thread.Sleep(20 * (attempt + 1));
                }
            }
        }
        finally
        {
            if (File.Exists(temporary))
                File.Delete(temporary);
        }
    }

    internal sealed record AlphaAccount(string Nickname, Guid PlayerId, string DeviceHash);
    internal sealed record SessionRecord(Guid PlayerId, DateTimeOffset ExpiresAt);
    internal sealed record CharacterRecord(Guid Account, string NameKey, Character Character);
    internal sealed class StoreData
    {
        public Dictionary<string, Player> Players { get; set; } = new(StringComparer.Ordinal);
        public Dictionary<string, AlphaAccount> AlphaAccounts { get; set; } = new(StringComparer.Ordinal);
        public Dictionary<string, SessionRecord> Sessions { get; set; } = new(StringComparer.Ordinal);
        public List<CharacterRecord> Characters { get; set; } = [];
        public Dictionary<Guid, int> NewEdenQuestProgress { get; set; } = [];
        public Dictionary<Guid, NewEdenFirstContract> NewEdenFirstContracts { get; set; } = [];
        public Dictionary<Guid, EdenCitizen> EdenCitizens { get; set; } = [];
        public EdenDistrict EdenDistrict { get; set; } = new();
        public EdenLogisticsState EdenLogistics { get; set; } = new();
        public MeridianStationState MeridianStation { get; set; } = new();
        public MeridianShipRegistryState MeridianShips { get; set; } = new();
        public MeridianLogisticsState MeridianCargo { get; set; } = new();
        public MeridianStationServiceState MeridianServices { get; set; } = new();
        public MeridianBootstrapState MeridianBootstrap { get; set; } = new();
        public MeridianShipyardState MeridianShipyard { get; set; } = new();
        public MeridianNavigationState MeridianNavigation { get; set; } = new();
        public Dictionary<Guid, KernServiceRecord> KernServices { get; set; } = [];
        public ShipProductionState ShipProduction { get; set; } = new();
        public ModuleProductionState ModuleProduction { get; set; } = new();
        public NewEdenIndustryState NewEdenIndustry { get; set; } = new();
        public Dictionary<Guid, EskinAgentOrder> EskinAgentOrders { get; set; } = [];
        public Dictionary<Guid, EskinKernTask> EskinKernTasks { get; set; } = [];
        public ShipFittingState ShipFitting { get; set; } = new();
        public ResourceLedgerState ResourceLedger { get; set; } = new();
        public int ResourceLedgerMigrationVersion { get; set; }
        public string ResourceLedgerMigrationChecksum { get; set; } = "";
        [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
        public string? ResourceLedgerMigrationSourceSha256 { get; set; }
        public string ResourceLedgerMigrationLedgerChecksum { get; set; } = "";
        public long ResourceLedgerMigrationLedgerRevision { get; set; }
        public List<OrganizationRecord> Organizations { get; set; } = [];
    }
}
