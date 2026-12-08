using System.Text;

namespace EternalGalaxy.Server;

internal sealed class ColonyChat
{
    private const int Capacity = 120;
    private const int TextLimit = 240;
    private readonly object gate = new();
    private readonly Guid stream = Guid.NewGuid();
    private readonly List<Entry> messages = new();
    private long nextId;

    internal sealed record Draft(string? Channel, string? Text, Guid ClientId);
    private sealed record Entry(long Id, string Channel, string Author, string Text, DateTimeOffset SentAt,
        [property: System.Text.Json.Serialization.JsonIgnore] Guid CharacterId,
        [property: System.Text.Json.Serialization.JsonIgnore] Guid ClientId);

    public static void Map(WebApplication app, Func<HttpContext, string?> bearer)
    {
        var chat = new ColonyChat();
        var route = app.MapGroup("/characters/{id:guid}/chat");
        route.MapGet("", (Guid id, Guid? stream, long? after, HttpContext context, AccountStore store) =>
        {
            if (store.Authenticate(bearer(context), DateTimeOffset.UtcNow) is not { } owner)
                return Results.Unauthorized();
            return store.List(owner).Any(profile => profile.Id == id) ? chat.Read(stream, after ?? 0L) : Results.NotFound();
        });
        route.MapPost("", (Guid id, Draft draft, HttpContext context, AccountStore store) =>
        {
            var now = DateTimeOffset.UtcNow;
            if (store.Authenticate(bearer(context), now) is not { } owner)
                return Results.Unauthorized();
            return store.List(owner).FirstOrDefault(profile => profile.Id == id) is { } character
                ? chat.Send(id, character.Name, draft, now) : Results.NotFound();
        });
    }

    private IResult Read(Guid? cursorStream, long after)
    {
        lock (gate)
        {
            long cursor = cursorStream == stream && after >= 0 && after <= nextId ? after : 0L;
            return Results.Ok(new { stream, messages = messages.Where(message => message.Id > cursor).ToArray() });
        }
    }

    private IResult Send(Guid character, string author, Draft draft, DateTimeOffset now)
    {
        string? text = draft.Text?.Trim();
        if (draft.Channel is not ("local" or "rookies") || draft.ClientId == Guid.Empty ||
            text is not { Length: > 0 and <= TextLimit } || !IsPlainText(text))
            return Results.BadRequest();

        lock (gate)
        {
            if (messages.Any(message => message.CharacterId == character && message.ClientId == draft.ClientId))
                return Results.NoContent();
            if (messages.Any(message => message.CharacterId == character && now - message.SentAt < TimeSpan.FromSeconds(1)))
                return Results.StatusCode(429);

            messages.Add(new Entry(++nextId, draft.Channel, author, text, now, character, draft.ClientId));
            if (messages.Count > Capacity)
                messages.RemoveAt(0);
            return Results.NoContent();
        }
    }

    private static bool IsPlainText(string value)
    {
        foreach (Rune rune in value.EnumerateRunes())
            if (Rune.IsControl(rune) || rune.Value is 0x2028 or 0x2029)
                return false;
        return true;
    }
}
