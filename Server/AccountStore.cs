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

internal sealed class AccountStore(string path, string? ownerYandexId)
{
    private static readonly Regex NamePattern = new(@"\A\p{L}+(?: \p{L}+)?(?: ?[0-9]+)?\z",
        RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private const string ReservedName = "СТРАННИК";
    private readonly object gate = new();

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

            foreach (string expired in data.Sessions.Where(x => x.Value.ExpiresAt <= now).Select(x => x.Key).ToArray())
                data.Sessions.Remove(expired);
            string token = Tokens.Create();
            DateTimeOffset expiration = now.AddHours(12);
            data.Sessions.Add(Tokens.Hash(token), new SessionRecord(player.Id, expiration));
            Write(data);
            return new GameSession(token, expiration);
        }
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

    internal (Character? Result, string? Error) Create(Guid account, CharacterDraft draft)
    {
        if (draft.Name is null || draft.Name.Length > 96 ||
            draft.Complexion is < 0 or > 2 || draft.Uniform is < 0 or > 2 || draft.Background is < 0 or > 2)
            return (null, "invalid-character");

        string name;
        try
        {
            name = draft.Name.Trim().Normalize(NormalizationForm.FormC);
        }
        catch (ArgumentException)
        {
            return (null, "invalid-character");
        }
        if (name.Length > 24 || !NamePattern.IsMatch(name))
            return (null, "invalid-name");

        string key = name.ToUpperInvariant().Normalize(NormalizationForm.FormC);
        lock (gate)
        {
            var data = Read();
            if (key == ReservedName && (string.IsNullOrWhiteSpace(ownerYandexId) ||
                !data.Players.TryGetValue(ownerYandexId, out Player? owner) || owner.Id != account))
                return (null, "reserved-name");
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

    private void Write(StoreData data)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        string temporary = path + ".tmp";
        using (var stream = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            JsonSerializer.Serialize(stream, data, Json);
            stream.Flush(flushToDisk: true);
        }
        File.Move(temporary, path, overwrite: true);
    }

    internal sealed record SessionRecord(Guid PlayerId, DateTimeOffset ExpiresAt);
    internal sealed record CharacterRecord(Guid Account, string NameKey, Character Character);
    internal sealed class StoreData
    {
        public Dictionary<string, Player> Players { get; set; } = new(StringComparer.Ordinal);
        public Dictionary<string, SessionRecord> Sessions { get; set; } = new(StringComparer.Ordinal);
        public List<CharacterRecord> Characters { get; set; } = [];
    }
}
