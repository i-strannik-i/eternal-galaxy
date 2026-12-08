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
internal sealed record AccountRegistration(string? Login, string? Password, bool RememberMe);
internal sealed record AccountLogin(string? Login, string? Password, bool RememberMe);
internal sealed record RefreshSessionRequest(string? RefreshToken);
internal sealed record AuthSession(string AccessToken, DateTimeOffset ExpiresAt, string? RefreshToken,
    DateTimeOffset? RefreshExpiresAt, string Login);
internal sealed record AuthResult(AuthSession? Session, string? Error);

internal sealed class AccountStore(string path, string? ownerYandexId, string? alphaOwnerKeyHash = null)
{
    private static readonly Regex NamePattern = new(@"\A\p{L}+(?: \p{L}+)?(?: ?[0-9]+)?\z",
        RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private const string ReservedName = "СТРАННИК";
    private const int PasswordIterations = 310_000;
    private static readonly Regex LoginPattern = new(@"\A[A-Za-z0-9_]{3,24}\z",
        RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);
    private static readonly TimeSpan AccessLifetime = TimeSpan.FromMinutes(20);
    private static readonly TimeSpan RefreshLifetime = TimeSpan.FromDays(30);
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

    internal AuthResult RegisterAccount(AccountRegistration entry, DateTimeOffset now)
    {
        if (!TryNormalizeLogin(entry.Login, out string login, out string key))
            return new(null, "invalid-login");
        if (!ValidPassword(entry.Password))
            return new(null, "invalid-password");

        lock (gate)
        {
            var data = Read();
            if (data.PasswordAccounts.ContainsKey(key))
                return new(null, "login-in-use");

            Guid playerId = Guid.NewGuid();
            string providerKey = "password:" + key;
            data.Players.Add(providerKey, new Player(playerId, providerKey));
            byte[] salt = RandomNumberGenerator.GetBytes(16);
            byte[] hash = DerivePassword(entry.Password!, salt, PasswordIterations);
            data.PasswordAccounts.Add(key, new PasswordAccount(login,
                Convert.ToBase64String(salt), Convert.ToBase64String(hash), PasswordIterations, playerId));
            var session = IssueAuthSession(data, playerId, login, now, entry.RememberMe);
            return new(session, null);
        }
    }

    internal AuthResult LoginAccount(AccountLogin entry, DateTimeOffset now)
    {
        if (!TryNormalizeLogin(entry.Login, out _, out string key) ||
            entry.Password is not { Length: >= 1 and <= 128 })
            return new(null, "invalid-credentials");

        lock (gate)
        {
            var data = Read();
            if (!data.PasswordAccounts.TryGetValue(key, out PasswordAccount? account))
                return new(null, "invalid-credentials");
            if (account.Iterations is < 100_000 or > 1_000_000)
                throw new InvalidDataException("Stored password verifier parameters are invalid.");
            byte[] salt;
            byte[] expected;
            try
            {
                salt = Convert.FromBase64String(account.Salt);
                expected = Convert.FromBase64String(account.PasswordHash);
                if (salt.Length is < 16 or > 64 || expected.Length != 32)
                    throw new InvalidDataException("Stored password verifier dimensions are invalid.");
            }
            catch (FormatException)
            {
                throw new InvalidDataException("Stored password verifier is invalid.");
            }
            byte[] actual = DerivePassword(entry.Password, salt, account.Iterations);
            if (!CryptographicOperations.FixedTimeEquals(actual, expected))
                return new(null, "invalid-credentials");

            return new(IssueAuthSession(data, account.PlayerId, account.Login, now, entry.RememberMe), null);
        }
    }

    internal AuthResult RefreshAccountSession(string? refreshToken, DateTimeOffset now)
    {
        if (refreshToken is not { Length: 43 })
            return new(null, "invalid-refresh-token");
        lock (gate)
        {
            var data = Read();
            string hash = Tokens.Hash(refreshToken);
            if (!data.RefreshSessions.Remove(hash, out RefreshRecord? record) || record.ExpiresAt <= now)
                return new(null, "invalid-refresh-token");
            var account = data.PasswordAccounts.Values.FirstOrDefault(x => x.PlayerId == record.PlayerId);
            if (account is null)
                return new(null, "invalid-refresh-token");
            var session = IssueAuthSession(data, record.PlayerId, account.Login, now, true);
            return new(session, null);
        }
    }

    internal int RevokeAllSessions(Guid playerId)
    {
        lock (gate)
        {
            var data = Read();
            int removed = 0;
            foreach (string key in data.Sessions.Where(x => x.Value.PlayerId == playerId).Select(x => x.Key).ToArray())
            {
                data.Sessions.Remove(key);
                removed++;
            }
            foreach (string key in data.RefreshSessions.Where(x => x.Value.PlayerId == playerId).Select(x => x.Key).ToArray())
            {
                data.RefreshSessions.Remove(key);
                removed++;
            }
            if (removed > 0) Write(data);
            return removed;
        }
    }

    private AuthSession IssueAuthSession(StoreData data, Guid playerId, string login,
        DateTimeOffset now, bool rememberMe)
    {
        foreach (string expired in data.RefreshSessions.Where(x => x.Value.ExpiresAt <= now)
            .Select(x => x.Key).ToArray())
            data.RefreshSessions.Remove(expired);
        string access = Tokens.Create();
        DateTimeOffset accessExpires = now.Add(AccessLifetime);
        data.Sessions.Add(Tokens.Hash(access), new SessionRecord(playerId, accessExpires));
        string? refresh = null;
        DateTimeOffset? refreshExpires = null;
        if (rememberMe)
        {
            refresh = Tokens.Create();
            refreshExpires = now.Add(RefreshLifetime);
            data.RefreshSessions.Add(Tokens.Hash(refresh), new RefreshRecord(playerId, refreshExpires.Value));
        }
        Write(data);
        return new AuthSession(access, accessExpires, refresh, refreshExpires, login);
    }

    private static bool TryNormalizeLogin(string? input, out string login, out string key)
    {
        login = key = "";
        if (input is null || input.Length > 24 || !LoginPattern.IsMatch(input))
            return false;
        login = input;
        key = input.ToUpperInvariant();
        return true;
    }

    private static bool ValidPassword(string? password) =>
        password is { Length: >= 12 and <= 128 } && password.Any(char.IsLetter) &&
        password.Any(char.IsDigit);

    private static byte[] DerivePassword(string password, byte[] salt, int iterations) =>
        Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, 32);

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

    internal void Revoke(string token, string? refreshToken = null)
    {
        lock (gate)
        {
            var data = Read();
            bool changed = data.Sessions.Remove(Tokens.Hash(token));
            if (refreshToken is { Length: 43 })
                changed |= data.RefreshSessions.Remove(Tokens.Hash(refreshToken));
            if (changed) Write(data);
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
            bool advanced = NewEdenEconomy.Advance(data.EdenDistrict, citizen, now);
            if (order is null)
            {
                if (advanced) Write(data);
                return (NewEdenEconomy.Snapshot(data.EdenDistrict, citizen, now), null);
            }
            if (order.Revision != citizen.Revision)
            {
                if (advanced) Write(data);
                return (NewEdenEconomy.Snapshot(data.EdenDistrict, citizen, now), "state-changed");
            }

            string? error = NewEdenEconomy.Apply(data.EdenDistrict, citizen, order);
            if (error is null)
            {
                citizen.Revision++;
                data.EdenCitizens[character] = citizen;
                Write(data);
            }
            else if (advanced)
                Write(data);
            return (NewEdenEconomy.Snapshot(data.EdenDistrict, citizen, now), error);
        }
    }

    // Advances the shared colony simulation independently of player API requests.
    internal void AdvanceWorld(DateTimeOffset now)
    {
        lock (gate)
        {
            var data = Read();
            bool changed = NewEdenEconomy.AdvanceDistrict(data.EdenDistrict, now);
            foreach (EdenCitizen citizen in data.EdenCitizens.Values)
                changed |= NewEdenEconomy.AdvanceCitizen(citizen, now);
            if (changed)
                Write(data);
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

    internal sealed record AlphaAccount(string Nickname, Guid PlayerId, string DeviceHash);
    internal sealed record PasswordAccount(string Login, string Salt, string PasswordHash, int Iterations, Guid PlayerId);
    internal sealed record RefreshRecord(Guid PlayerId, DateTimeOffset ExpiresAt);
    internal sealed record SessionRecord(Guid PlayerId, DateTimeOffset ExpiresAt);
    internal sealed record CharacterRecord(Guid Account, string NameKey, Character Character);
    internal sealed class StoreData
    {
        public Dictionary<string, Player> Players { get; set; } = new(StringComparer.Ordinal);
        public Dictionary<string, AlphaAccount> AlphaAccounts { get; set; } = new(StringComparer.Ordinal);
        public Dictionary<string, PasswordAccount> PasswordAccounts { get; set; } = new(StringComparer.Ordinal);
        public Dictionary<string, RefreshRecord> RefreshSessions { get; set; } = new(StringComparer.Ordinal);
        public Dictionary<string, SessionRecord> Sessions { get; set; } = new(StringComparer.Ordinal);
        public List<CharacterRecord> Characters { get; set; } = [];
        public Dictionary<Guid, EdenCitizen> EdenCitizens { get; set; } = [];
        public EdenDistrict EdenDistrict { get; set; } = new();
    }
}
