using System.Threading.RateLimiting;
using EternalGalaxy.Server;
using Microsoft.AspNetCore.HttpOverrides;

var builder = WebApplication.CreateBuilder(args);
using var lan = LanTestServer.Configure(builder);
string authMode = lan is null ? builder.Configuration["Auth:Mode"] ?? "nickname" : "nickname";
if (authMode is not ("nickname" or "yandex"))
    throw new InvalidOperationException("Set Auth:Mode to nickname or yandex.");
bool nicknameMode = authMode == "nickname";
// The callback query contains a one-time OAuth code.
builder.Logging.AddFilter("Microsoft.AspNetCore.Hosting.Diagnostics", LogLevel.Warning);
builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = 16 * 1024);
builder.Services.Configure<ForwardedHeadersOptions>(options =>
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto);
builder.Services.AddHttpClient("yandex", client => client.Timeout = TimeSpan.FromSeconds(15))
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
builder.Services.AddSingleton<YandexLogin>();
string storePath = lan?.StorePath ?? builder.Configuration["Storage:Path"]
    ?? Path.Combine(builder.Environment.ContentRootPath, "App_Data", "players.json");
builder.Services.AddSingleton(new AccountStore(storePath, builder.Configuration["Yandex:OwnerId"],
    builder.Configuration["Alpha:OwnerKeyHash"]));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddHostedService<NewEdenWorldTicker>();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("start-login", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 12, Window = TimeSpan.FromMinutes(1), QueueLimit = 0
        }));
});

var app = builder.Build();
if (lan is not null)
{
    app.Lifetime.ApplicationStarted.Register(() =>
    {
        lan.PrintConnectionCode();
        _ = lan.DiscoverAsync(app.Logger, app.Lifetime.ApplicationStopping);
        if (builder.Configuration.GetValue<bool>("Lan:OpenCodePage"))
        {
            try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(lan.CodePageUrl) { UseShellExecute = true }); }
            catch (Exception error) when (error is InvalidOperationException or System.ComponentModel.Win32Exception)
            {
                app.Logger.LogWarning("Open the pairing page manually at {Url}.", lan.CodePageUrl);
            }
        }
    });
    AndroidUpdates.Map(app);
    lan.MapPairing(app);
}
app.UseForwardedHeaders();
app.Use(async (context, next) =>
{
    context.Response.Headers.CacheControl = "no-store";
    context.Response.Headers["Referrer-Policy"] = "no-referrer";
    bool localDevelopment = app.Environment.IsDevelopment() && context.Connection.RemoteIpAddress is { } address
        && System.Net.IPAddress.IsLoopback(address);
    bool localPairingDisplay = lan is not null && context.Connection.RemoteIpAddress is { } peer &&
        System.Net.IPAddress.IsLoopback(peer) && context.Request.Path == "/client/pair/desktop";
    if (!context.Request.IsHttps && !localDevelopment && !localPairingDisplay && context.Request.Path != "/health")
    {
        context.Response.StatusCode = 400;
        return;
    }
    await next();
});
app.UseRateLimiter();

app.MapGet("/health", (YandexLogin login) => Results.Ok(new
{
    status = "ok", authMode, yandexConfigured = !nicknameMode && login.Configured
}));
app.MapPost("/auth/register", (AccountRegistration entry, AccountStore store) =>
{
    var result = store.RegisterAccount(entry, DateTimeOffset.UtcNow);
    if (result.Session is { } session)
        return Results.Ok(session);
    return Results.Json(new { error = result.Error },
        statusCode: result.Error == "login-in-use" ? 409 : 400);
}).RequireRateLimiting("start-login");
app.MapPost("/auth/login", (AccountLogin entry, AccountStore store) =>
{
    var result = store.LoginAccount(entry, DateTimeOffset.UtcNow);
    return result.Session is { } session
        ? Results.Ok(session)
        : Results.Json(new { error = "invalid-credentials" }, statusCode: 401);
}).RequireRateLimiting("start-login");
app.MapPost("/auth/refresh", (RefreshSessionRequest entry, AccountStore store) =>
{
    var result = store.RefreshAccountSession(entry.RefreshToken, DateTimeOffset.UtcNow);
    return result.Session is { } session
        ? Results.Ok(session)
        : Results.Unauthorized();
}).RequireRateLimiting("start-login");
app.MapPost("/auth/logout-all", (HttpContext context, AccountStore store) =>
{
    if (store.Authenticate(Bearer(context), DateTimeOffset.UtcNow) is not { } owner)
        return Results.Unauthorized();
    store.RevokeAllSessions(owner);
    return Results.NoContent();
});
app.MapPost("/auth/alpha/register", (AlphaRegistration entry, AccountStore store) =>
{
    if (!nicknameMode)
        return Results.NotFound();
    var result = store.RegisterAlpha(entry, DateTimeOffset.UtcNow);
    if (result.Session is { } session)
        return Results.Ok(session);
    return Results.Json(new { error = result.Error },
        statusCode: result.Error is "reserved-name" or "nickname-in-use" ? 409 : 400);
}).RequireRateLimiting("start-login");
app.MapPost("/auth/yandex/start", (YandexLogin login) =>
{
    if (nicknameMode)
        return Results.NotFound();
    if (!login.Configured)
        return Results.Json(new { error = "yandex-not-configured" }, statusCode: 503);
    return login.Start(DateTimeOffset.UtcNow) is { } result
        ? Results.Ok(result) : Results.StatusCode(429);
}).RequireRateLimiting("start-login");
app.MapGet("/auth/yandex/callback", async (string? state, string? code, string? error,
    YandexLogin login, CancellationToken cancellation) =>
{
    if (nicknameMode)
        return Results.NotFound();
    bool signedIn = await login.Callback(state, code, error, cancellation);
    return Results.Text(signedIn
        ? "Вход подтверждён. Вернитесь в Eternal Galaxy."
        : "Вход не завершён. Вернитесь в Eternal Galaxy и повторите попытку.", "text/plain; charset=utf-8");
});
app.MapPost("/auth/yandex/finish", (FinishLogin intent, YandexLogin login, AccountStore store) =>
{
    if (nicknameMode)
        return Results.NotFound();
    var result = login.Finish(intent.State, intent.PollSecret, store, DateTimeOffset.UtcNow);
    return result.Session is { } session ? Results.Ok(session) : Results.StatusCode(result.Status);
});
app.MapPost("/auth/logout", (LogoutRequest? request, HttpContext context, AccountStore store) =>
{
    string? token = Bearer(context);
    if (store.Authenticate(token, DateTimeOffset.UtcNow) is null)
        return Results.Unauthorized();
    store.Revoke(token!, request?.RefreshToken);
    return Results.NoContent();
});
app.MapGet("/characters", (HttpContext context, AccountStore store) =>
    store.Authenticate(Bearer(context), DateTimeOffset.UtcNow) is { } owner
        ? Results.Ok(new { characters = store.List(owner) }) : Results.Unauthorized());
app.MapPost("/characters", (CharacterDraft draft, HttpContext context, AccountStore store) =>
{
    if (store.Authenticate(Bearer(context), DateTimeOffset.UtcNow) is not { } owner)
        return Results.Unauthorized();
    var result = store.Create(owner, draft);
    if (result.Result is { } character)
        return Results.Created($"/characters/{character.Id}", character);
    return Results.Json(new { error = result.Error },
        statusCode: result.Error is "name-taken" or "reserved-name" ? 409 : 400);
});
app.MapGet("/characters/{id:guid}", (Guid id, HttpContext context, AccountStore store) =>
{
    if (store.Authenticate(Bearer(context), DateTimeOffset.UtcNow) is not { } owner)
        return Results.Unauthorized();
    var character = store.List(owner).FirstOrDefault(candidate => candidate.Id == id);
    return character is null ? Results.NotFound() : Results.Ok(character);
});

app.MapGet("/characters/{id:guid}/new-eden", (Guid id, HttpContext context, AccountStore store) =>
    EdenResponse(id, context, store, null));
app.MapPost("/characters/{id:guid}/new-eden", (Guid id, EdenOrder order, HttpContext context, AccountStore store) =>
    EdenResponse(id, context, store, order));
ColonyChat.Map(app, Bearer);

app.Run();

static IResult EdenResponse(Guid id, HttpContext context, AccountStore store, EdenOrder? order)
{
    var now = DateTimeOffset.UtcNow;
    if (store.Authenticate(Bearer(context), now) is not { } owner)
        return Results.Unauthorized();
    var (state, error) = store.Eden(owner, id, now, order);
    if (state is null)
        return Results.NotFound(new { error });
    return error is null
        ? Results.Ok(new { state })
        : Results.Json(new { error, state }, statusCode: error switch
        {
            "protected-area" or "permit-required" => 403,
            "invalid-action" => 400,
            _ => 409
        });
}

static string? Bearer(HttpContext context)
{
    string value = context.Request.Headers.Authorization.ToString();
    return value.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) ? value[7..] : null;
}

internal sealed record FinishLogin(string? State, string? PollSecret);
internal sealed record LogoutRequest(string? RefreshToken);

public partial class Program { }

internal sealed class NewEdenWorldTicker(AccountStore store, TimeProvider clock, ILogger<NewEdenWorldTicker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(15));
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                store.AdvanceWorld(clock.GetUtcNow());
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException)
            {
                logger.LogError(error, "Could not persist the New Eden world simulation tick.");
            }

            try
            {
                if (!await timer.WaitForNextTickAsync(stoppingToken))
                    break;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
        }
    }
}
