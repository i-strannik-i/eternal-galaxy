using System.Net;
using System.Security.Cryptography;
using EternalGalaxy;

namespace EternalGalaxy.Server;

internal sealed class LanPairing(byte[] fingerprint)
{
    private readonly object gate = new();
    private readonly Dictionary<string, Challenge> pending = new();
    private readonly Queue<DateTimeOffset> started = new();
    private readonly List<DisplayCode> display = new();

    private sealed record Challenge(IPAddress Peer, byte[] Commitment, byte[] ServerNonce, DateTimeOffset Expires);
    internal sealed record StartRequest(byte[]? Commitment);
    internal sealed record FinishRequest(string? Id, byte[]? ClientNonce);
    private sealed record DisplayCode(IPAddress Peer, string Code, DateTimeOffset Expires);

    public void Map(WebApplication app)
    {
        app.MapPost("/client/pair/start", (StartRequest request, HttpContext context) => Start(request, context));
        app.MapPost("/client/pair/finish", (FinishRequest request, HttpContext context) => Finish(request, context));
        app.MapGet("/client/pair/desktop", Desktop);
    }

    private IResult Start(StartRequest request, HttpContext context)
    {
        if (request.Commitment?.Length != LanPairingCode.NonceLength || context.Connection.RemoteIpAddress is not { } peer)
            return Results.BadRequest();

        lock (gate)
        {
            var now = DateTimeOffset.UtcNow;
            foreach (string expired in pending.Where(entry => entry.Value.Expires <= now).Select(entry => entry.Key).ToArray())
                pending.Remove(expired);
            while (started.TryPeek(out var time) && now - time >= TimeSpan.FromMinutes(1))
                started.Dequeue();
            if (started.Count >= 12 || pending.Count >= 6)
                return Results.StatusCode(429);

            string id = Guid.NewGuid().ToString("N");
            byte[] nonce = RandomNumberGenerator.GetBytes(LanPairingCode.NonceLength);
            pending.Add(id, new Challenge(peer, request.Commitment, nonce, now.AddSeconds(25)));
            started.Enqueue(now);
            return Results.Ok(new { id, serverNonce = Convert.ToBase64String(nonce) });
        }
    }

    private IResult Finish(FinishRequest request, HttpContext context)
    {
        if (request.Id is not { Length: 32 } || request.ClientNonce?.Length != LanPairingCode.NonceLength)
            return Results.BadRequest();

        lock (gate)
        {
            if (!pending.TryGetValue(request.Id, out var challenge) || !challenge.Peer.Equals(context.Connection.RemoteIpAddress))
                return Results.NotFound();
            pending.Remove(request.Id);
            if (challenge.Expires <= DateTimeOffset.UtcNow ||
                !CryptographicOperations.FixedTimeEquals(challenge.Commitment, LanPairingCode.Hash(request.ClientNonce)))
                return Results.BadRequest();

            string code = LanPairingCode.Calculate(request.ClientNonce, challenge.ServerNonce, fingerprint);
            display.RemoveAll(entry => entry.Expires <= DateTimeOffset.UtcNow || entry.Peer.Equals(challenge.Peer));
            display.Add(new DisplayCode(challenge.Peer, code, DateTimeOffset.UtcNow.AddMinutes(2)));
            Console.WriteLine($"\nКод подключения · {challenge.Peer} · действует 2 минуты\n{code}\n");
            return Results.NoContent();
        }
    }

    private IResult Desktop(HttpContext context)
    {
        if (context.Connection.RemoteIpAddress is not { } address || !IPAddress.IsLoopback(address) ||
            context.Request.Host.Host != "127.0.0.1")
            return Results.NotFound();

        lock (gate)
        {
            display.RemoveAll(entry => entry.Expires <= DateTimeOffset.UtcNow);
            string codes = display.Count == 0 ? "<p>Откройте игру на телефоне. Код появится после поиска сервера.</p>" :
                string.Concat(display.AsEnumerable().Reverse().Select(entry => $"<p><strong>{entry.Code}</strong> · {entry.Peer}</p>"));
            return Results.Content("<!doctype html><html lang=ru><meta charset=utf-8><meta name=viewport content='width=device-width, initial-scale=1'>" +
                "<meta http-equiv=refresh content=2><title>Код подключения Eternal Galaxy</title>" +
                "<style>body{background:#10202e;color:#f2f6f7;font:20px system-ui;margin:10vh auto;max-width:38rem;padding:1rem}strong{color:#8ae6ce;font-size:3rem;letter-spacing:.15em}</style>" +
                "<h1>Код подключения Eternal Galaxy</h1>" + codes, "text/html; charset=utf-8");
        }
    }
}
