using System.Text.Json.Serialization;

namespace EternalGalaxy.Server;

internal sealed class WorldReplication
{
    internal const string Area = "NEW_EDEN_ARRIVAL";
    private const float ViewDistance = 24;
    private const float WalkSpeed = 5.4f;
    private static readonly TimeSpan StaleAfter = TimeSpan.FromSeconds(8);
    private readonly Dictionary<Guid, Peer> peers = [];
    private readonly Guid epoch = Guid.NewGuid();
    private readonly object gate = new();
    private long tick;

    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    internal sealed record Input(Guid Stream, long Sequence, float X, float Z, float Yaw, bool Visible);

    internal sealed record Avatar(Guid Id, string Name, bool Female, int Complexion, int Uniform,
        float X, float Z, float Yaw, bool Visible);
    internal sealed record Ship(Guid Id, Guid OwnerId, string LocationId, string LocationKind,
        string OperationalStatus, string StationPresence, float X, float Z, string PilotName);
    internal sealed record Frame(Guid Epoch, long Tick, long Sequence, DateTimeOffset ServerTime,
        string Area, Avatar Self, Avatar[] Players, Ship[] Ships);

    private sealed record Peer(string Session, Guid Stream, long Sequence, DateTimeOffset SeenAt,
        Avatar Avatar, Ship? Ship);

    internal void Map(WebApplication app, Func<HttpContext, string?> bearer)
    {
        app.MapPost("/characters/{id:guid}/world/arrival", (Guid id, Input input, HttpContext context,
            AccountStore store, TimeProvider time) => Exchange(store, bearer(context), id, input, time.GetUtcNow()));
    }

    internal void SignOut(AccountStore store, string token)
    {
        lock (gate)
        {
            store.Revoke(token);
            string session = Tokens.Hash(token);
            foreach (var owner in peers.Where(pair => pair.Value.Session == session).Select(pair => pair.Key).ToArray())
                peers.Remove(owner);
        }
    }

    internal bool IsPresentAt(Guid account, string token, Guid character, float x, float z, DateTimeOffset now)
    {
        lock (gate)
        {
            if (!peers.TryGetValue(account, out var peer) || peer.Session != Tokens.Hash(token)
                || !peer.Avatar.Visible || peer.Avatar.Id != character || now - peer.SeenAt >= StaleAfter)
                return false;
            float dx = peer.Avatar.X - x;
            float dz = peer.Avatar.Z - z;
            return dx * dx + dz * dz <= 4f * 4f;
        }
    }

    private IResult Exchange(AccountStore store, string? token, Guid id, Input input, DateTimeOffset now)
    {
        lock (gate)
        {
            if (store.Authenticate(token, now) is not { } account)
                return Results.Unauthorized();
            var character = store.List(account).FirstOrDefault(candidate => candidate.Id == id);
            if (character is null)
                return Results.NotFound();
            if (input.Stream == Guid.Empty || input.Sequence <= 0 ||
                !float.IsFinite(input.X) || !float.IsFinite(input.Z) || !float.IsFinite(input.Yaw))
                return Results.BadRequest();

            foreach (var expired in peers.Where(pair => now - pair.Value.SeenAt >= StaleAfter)
                .Select(pair => pair.Key).ToArray())
                peers.Remove(expired);

            string session = Tokens.Hash(token!);
            var prior = peers.GetValueOrDefault(account);
            if (prior is not null && (prior.Session != session || prior.Stream != input.Stream || prior.Avatar.Id != id))
                return Results.Conflict();

            var self = prior?.Avatar ?? new Avatar(id, character.Name, character.Female, character.Complexion,
                character.Uniform, 0, -13, 180, input.Visible);
            if (prior is null || input.Sequence > prior.Sequence)
            {
                if (prior is not null && input.Visible)
                    self = Move(self, input, (now - prior.SeenAt).TotalSeconds);
                self = self with { Visible = input.Visible };
                peers[account] = new Peer(session, input.Stream, input.Sequence, now, self, ReadShip(store, account, self));
                tick++;
            }

            var nearby = peers.Where(pair => pair.Key != account &&
                DistanceSquared(self, pair.Value.Avatar) <= ViewDistance * ViewDistance)
                .OrderBy(pair => DistanceSquared(self, pair.Value.Avatar)).ThenBy(pair => pair.Value.Avatar.Id)
                .Take(32).Select(pair => pair.Value).ToArray();
            return Results.Ok(new Frame(epoch, tick, peers[account].Sequence, now, Area, self,
                nearby.Where(peer => peer.Avatar.Visible).Select(peer => peer.Avatar).ToArray(),
                nearby.Where(peer => peer.Ship is not null).Select(peer => peer.Ship!).ToArray()));
        }
    }

    private static Avatar Move(Avatar current, Input input, double seconds)
    {
        float x = Math.Clamp(input.X, -29, 29) - current.X;
        float z = Math.Clamp(input.Z, -28, 34) - current.Z;
        float distance = MathF.Sqrt(x * x + z * z);
        float allowed = WalkSpeed * (float)Math.Clamp(seconds, 0, 0.5);
        float ratio = distance > allowed ? allowed / distance : 1;
        float yaw = (input.Yaw % 360 + 360) % 360;
        return current with { X = current.X + x * ratio, Z = current.Z + z * ratio, Yaw = yaw };
    }

    private static float DistanceSquared(Avatar left, Avatar right)
    {
        float x = left.X - right.X;
        float z = left.Z - right.Z;
        return x * x + z * z;
    }

    private static Ship? ReadShip(AccountStore store, Guid account, Avatar avatar)
    {
        var ship = store.ListMeridianShips(account, avatar.Id).Where(candidate => candidate.VariantId == "INDUSTRIAL_KERN")
            .OrderByDescending(candidate => candidate.UpdatedAt).ThenBy(candidate => candidate.Id).FirstOrDefault();
        return ship is null ? null : new Ship(ship.Id, avatar.Id, ship.LocationId, ship.LocationKind,
            ship.OperationalStatus, ship.StationPresence, avatar.X, avatar.Z, avatar.Name);
    }
}
