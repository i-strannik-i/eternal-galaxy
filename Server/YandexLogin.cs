using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.WebUtilities;

namespace EternalGalaxy.Server;

internal sealed record ClientLogin(string State, string PollSecret, string AuthorizationUrl);

internal sealed class YandexLogin(IHttpClientFactory clients, IConfiguration configuration)
{
    private readonly string? clientId = configuration["Yandex:ClientId"];
    private readonly string? clientSecret = configuration["Yandex:ClientSecret"];
    private readonly string? callback = configuration["Yandex:CallbackUrl"];
    private readonly object gate = new();
    private readonly Dictionary<string, Request> pending = new(StringComparer.Ordinal);

    internal bool Configured => !string.IsNullOrWhiteSpace(clientId) && !string.IsNullOrWhiteSpace(clientSecret)
        && Uri.TryCreate(callback, UriKind.Absolute, out Uri? uri) && uri.Scheme == Uri.UriSchemeHttps
        && uri.AbsolutePath == "/auth/yandex/callback" && uri.UserInfo.Length == 0
        && uri.Query.Length == 0 && uri.Fragment.Length == 0;

    internal ClientLogin? Start(DateTimeOffset now)
    {
        if (!Configured)
            return null;
        string state = Tokens.Create();
        string secret = Tokens.Create();
        string verifier = Tokens.Create();
        lock (gate)
        {
            foreach (string expired in pending.Where(x => x.Value.ExpiresAt <= now).Select(x => x.Key).ToArray())
                pending.Remove(expired);
            if (pending.Count >= 512)
                return null;
            pending.Add(state, new Request(Tokens.Hash(secret), verifier, now.AddMinutes(5)));
        }

        string authorization = QueryHelpers.AddQueryString("https://oauth.yandex.ru/authorize",
            new Dictionary<string, string?>
            {
                ["response_type"] = "code",
                ["client_id"] = clientId,
                ["redirect_uri"] = callback,
                ["state"] = state,
                ["code_challenge"] = Tokens.Hash(verifier),
                ["code_challenge_method"] = "S256"
            });
        return new ClientLogin(state, secret, authorization);
    }

    internal async Task<bool> Callback(string? state, string? code, string? error, CancellationToken cancellation)
    {
        if (state is not { Length: 43 })
            return false;

        Request request;
        lock (gate)
        {
            if (!pending.TryGetValue(state, out Request? item) || item.ExpiresAt <= DateTimeOffset.UtcNow
                || item.CallbackStarted)
                return false;
            request = item;
            request.CallbackStarted = true;
        }

        string? providerId = null;
        try
        {
            if (string.IsNullOrEmpty(error) && code is { Length: > 0 and <= 256 })
                providerId = await Exchange(code, request.Verifier, cancellation);
        }
        catch (Exception failure) when (failure is HttpRequestException or
            System.Text.Json.JsonException or OperationCanceledException)
        {
            // Provider failures stay generic. OAuth codes and tokens are never returned or logged.
        }

        lock (gate)
        {
            if (!pending.TryGetValue(state, out Request? current) || !ReferenceEquals(current, request) ||
                request.ExpiresAt <= DateTimeOffset.UtcNow)
                return false;
            request.ProviderId = providerId;
            request.CallbackFinished = true;
        }
        return providerId is not null;
    }

    internal (int Status, GameSession? Session) Finish(string? state, string? secret,
        AccountStore accounts, DateTimeOffset now)
    {
        if (state is not { Length: 43 } || secret is not { Length: 43 })
            return (404, null);
        lock (gate)
        {
            if (!pending.TryGetValue(state, out var item) || !ValidSecret(secret, item.SecretHash))
                return (404, null);
            if (item.ExpiresAt <= now || (item.CallbackFinished && item.ProviderId is null))
            {
                pending.Remove(state);
                return (410, null);
            }
            if (!item.CallbackFinished)
                return (202, null);

            var session = accounts.SignIn(item.ProviderId!, now);
            pending.Remove(state);
            return (200, session);
        }
    }

    private static bool ValidSecret(string secret, string hash) => CryptographicOperations.FixedTimeEquals(
        Encoding.ASCII.GetBytes(Tokens.Hash(secret)), Encoding.ASCII.GetBytes(hash));

    private async Task<string?> Exchange(string code, string verifier, CancellationToken cancellation)
    {
        using HttpClient client = clients.CreateClient("yandex");
        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "authorization_code",
            ["code"] = code,
            ["client_id"] = clientId!,
            ["client_secret"] = clientSecret!,
            ["code_verifier"] = verifier
        });
        using HttpResponseMessage response = await client.PostAsync("https://oauth.yandex.ru/token", form, cancellation);
        if (!response.IsSuccessStatusCode)
            return null;
        var token = await response.Content.ReadFromJsonAsync<TokenResponse>(cancellationToken: cancellation);
        if (string.IsNullOrWhiteSpace(token?.AccessToken))
            return null;

        using var request = new HttpRequestMessage(HttpMethod.Get, "https://login.yandex.ru/info?format=json");
        request.Headers.Authorization = new AuthenticationHeaderValue("OAuth", token.AccessToken);
        using HttpResponseMessage identity = await client.SendAsync(request, cancellation);
        if (!identity.IsSuccessStatusCode)
            return null;
        var profile = await identity.Content.ReadFromJsonAsync<ProfileResponse>(cancellationToken: cancellation);
        return profile is { Id.Length: > 0 and <= 128 } && profile.ClientId == clientId ? profile.Id : null;
    }

    private sealed record TokenResponse([property: JsonPropertyName("access_token")] string? AccessToken);
    private sealed record ProfileResponse(string? Id, [property: JsonPropertyName("client_id")] string? ClientId);
    private sealed class Request(string secretHash, string verifier, DateTimeOffset expiresAt)
    {
        public string SecretHash { get; } = secretHash;
        public string Verifier { get; } = verifier;
        public DateTimeOffset ExpiresAt { get; } = expiresAt;
        public bool CallbackStarted { get; set; }
        public bool CallbackFinished { get; set; }
        public string? ProviderId { get; set; }
    }
}
