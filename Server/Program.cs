using System.Threading.RateLimiting;
using EternalGalaxy.Server;
using Microsoft.AspNetCore.HttpOverrides;

var builder = WebApplication.CreateBuilder(args);
// The callback query contains a one-time OAuth code.
builder.Logging.AddFilter("Microsoft.AspNetCore.Hosting.Diagnostics", LogLevel.Warning);
builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = 16 * 1024);
builder.Services.Configure<ForwardedHeadersOptions>(options =>
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto);
builder.Services.AddHttpClient("yandex", client => client.Timeout = TimeSpan.FromSeconds(15))
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
builder.Services.AddSingleton<YandexLogin>();
string storePath = builder.Configuration["Storage:Path"]
    ?? Path.Combine(builder.Environment.ContentRootPath, "App_Data", "players.json");
builder.Services.AddSingleton(new AccountStore(storePath, builder.Configuration["Yandex:OwnerId"]));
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
app.UseForwardedHeaders();
app.Use(async (context, next) =>
{
    context.Response.Headers.CacheControl = "no-store";
    context.Response.Headers["Referrer-Policy"] = "no-referrer";
    bool localDevelopment = app.Environment.IsDevelopment() && context.Connection.RemoteIpAddress is { } address
        && System.Net.IPAddress.IsLoopback(address);
    if (!context.Request.IsHttps && !localDevelopment && context.Request.Path != "/health")
    {
        context.Response.StatusCode = 400;
        return;
    }
    await next();
});
app.UseRateLimiter();

app.MapGet("/health", (YandexLogin login) => Results.Ok(new { status = "ok", yandexConfigured = login.Configured }));
app.MapPost("/auth/yandex/start", (YandexLogin login) =>
{
    if (!login.Configured)
        return Results.Json(new { error = "yandex-not-configured" }, statusCode: 503);
    return login.Start(DateTimeOffset.UtcNow) is { } result
        ? Results.Ok(result) : Results.StatusCode(429);
}).RequireRateLimiting("start-login");
app.MapGet("/auth/yandex/callback", async (string? state, string? code, string? error,
    YandexLogin login, CancellationToken cancellation) =>
{
    bool signedIn = await login.Callback(state, code, error, cancellation);
    return Results.Text(signedIn
        ? "Вход подтверждён. Вернитесь в Eternal Galaxy."
        : "Вход не завершён. Вернитесь в Eternal Galaxy и повторите попытку.", "text/plain; charset=utf-8");
});
app.MapPost("/auth/yandex/finish", (FinishLogin intent, YandexLogin login, AccountStore store) =>
{
    var result = login.Finish(intent.State, intent.PollSecret, store, DateTimeOffset.UtcNow);
    return result.Session is { } session ? Results.Ok(session) : Results.StatusCode(result.Status);
});
app.MapPost("/auth/logout", (HttpContext context, AccountStore store) =>
{
    string? token = Bearer(context);
    if (store.Authenticate(token, DateTimeOffset.UtcNow) is null)
        return Results.Unauthorized();
    store.Revoke(token!);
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

app.Run();

static string? Bearer(HttpContext context)
{
    string value = context.Request.Headers.Authorization.ToString();
    return value.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) ? value[7..] : null;
}

internal sealed record FinishLogin(string? State, string? PollSecret);
