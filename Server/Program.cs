using System.Threading.RateLimiting;
using EternalGalaxy.Server;
using Microsoft.AspNetCore.HttpOverrides;

var builder = WebApplication.CreateBuilder(args);
using var lan = LanTestServer.Configure(builder);
string authStage = lan is null ? builder.Configuration["Auth:Stage"] ?? "alpha" : "alpha";
if (authStage is not ("alpha" or "beta"))
    throw new InvalidOperationException("Set Auth:Stage to alpha or beta.");
string authMode = lan is null
    ? builder.Configuration["Auth:Mode"] ?? (authStage == "beta" ? "yandex" : "nickname")
    : "nickname";
if (authMode is not ("nickname" or "yandex"))
    throw new InvalidOperationException("Set Auth:Mode to nickname or yandex.");
if ((authStage == "alpha" && authMode != "nickname") ||
    (authStage == "beta" && authMode != "yandex"))
    throw new InvalidOperationException("Alpha requires nickname auth; Beta requires Yandex ID auth.");
bool nicknameMode = authMode == "nickname";
// The callback query contains a one-time OAuth code.
builder.Logging.AddFilter("Microsoft.AspNetCore.Hosting.Diagnostics", LogLevel.Warning);
builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = 16 * 1024);
builder.Services.Configure<ForwardedHeadersOptions>(options =>
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto);
builder.Services.AddHttpClient("yandex", client => client.Timeout = TimeSpan.FromSeconds(15))
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
builder.Services.AddSingleton<YandexLogin>();
string storePath = builder.Configuration["Storage:Path"] ?? lan?.StorePath
    ?? Path.Combine(builder.Environment.ContentRootPath, "App_Data", "players.json");
var meridianBootstrapOptions = builder.Configuration.GetSection("Meridian")
    .Get<MeridianBootstrapOptions>() ?? new MeridianBootstrapOptions();
var accountStore = new AccountStore(storePath, builder.Configuration["Yandex:OwnerId"],
    builder.Configuration["Alpha:OwnerKeyHash"]);
accountStore.InitializeMeridian(meridianBootstrapOptions, DateTimeOffset.UtcNow);
var typedCargoOptions = builder.Configuration.GetSection("Meridian:TypedCargo")
    .Get<MeridianTypedCargoOptions>();
var meridianNpcFleetOptions = builder.Configuration.GetSection("Meridian:NpcFleet")
    .Get<MeridianNpcFleetBootstrapOptions>() ?? new MeridianNpcFleetBootstrapOptions();
MeridianNpcFleetBootstrap.Apply(meridianNpcFleetOptions, accountStore, DateTimeOffset.UtcNow);
var meridianAcquisitionNavigationOptions = builder.Configuration.GetSection("Meridian:AcquisitionNavigation")
    .Get<MeridianAcquisitionNavigationOptions>() ?? new MeridianAcquisitionNavigationOptions();
accountStore.InitializeMeridianAcquisitionNavigation(meridianAcquisitionNavigationOptions);
var shipProductionOptions = builder.Configuration.GetSection("ShipProduction")
    .Get<ShipProductionOptions>() ?? new ShipProductionOptions();
var industryOptions = builder.Configuration.GetSection("NewEdenIndustry")
    .Get<NewEdenIndustryOptions>() ?? new();
if (builder.Configuration["NewEdenIndustryProfile"] is { } industryProfile)
{
    if (industryProfile != "kern-alpha-rc")
        throw new InvalidOperationException("Unknown New Eden industry profile.");
    var kern = NewEdenKernProfile.Load();
    accountStore.RequireProducedFirstKern = true;
    industryOptions = kern.Industry;
    typedCargoOptions ??= kern.Cargo;
    shipProductionOptions.Offers = [.. shipProductionOptions.Offers, .. kern.BlueprintOffers()
        .Where(candidate => !shipProductionOptions.Offers.Any(offer =>
            offer.BlueprintId == candidate.BlueprintId && offer.Version == candidate.Version))];
    shipProductionOptions.Sites = shipProductionOptions.Sites
        .Where(site => site.SiteId != ShipProductionCatalog.NewEden).Append(kern.Site).ToArray();
}
accountStore.InitializeMeridianTypedCargo(typedCargoOptions ?? new());
accountStore.InitializeShipProduction(shipProductionOptions, DateTimeOffset.UtcNow);
accountStore.InitializeNewEdenIndustry(industryOptions);
var heliosEphemeris = HeliosSystemEphemeris.LoadDefault();
var heliosSystem = new HeliosSystemState(heliosEphemeris);
heliosSystem.Refresh(DateTimeOffset.UtcNow);
builder.Services.AddSingleton(accountStore);
builder.Services.AddSingleton(heliosEphemeris);
builder.Services.AddSingleton(heliosSystem);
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
var worldReplication = new WorldReplication();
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

app.MapGet("/system/helios", (HttpContext context, AccountStore store, HeliosSystemState system) =>
{
    if (store.Authenticate(Bearer(context), DateTimeOffset.UtcNow) is null)
        return Results.Unauthorized();
    return context.Request.Query["geometry"] == "true"
        ? Results.Ok(new { system = system.Current, orbitGuides = system.OrbitGuides })
        : Results.Ok(new { system = system.Current });
});

app.MapGet("/system/helios/traffic",
    (HttpContext context, AccountStore store, HeliosSystemState helios, TimeProvider time) =>
{
    DateTimeOffset now = time.GetUtcNow();
    if (store.Authenticate(Bearer(context), now) is not { } viewer)
        return Results.Unauthorized();
    var system = helios.Current;
    return Results.Ok(new
    {
        observedAt = now, system.JulianYearsFromEpoch,
        ships = store.ReadHeliosTraffic(viewer, system, now)
    });
});

var serverAssembly = typeof(Program).Assembly;
string buildId = serverAssembly.ManifestModule.ModuleVersionId.ToString("N")[..12];
string serverVersion = $"{serverAssembly.GetName().Version!.ToString(3)}+{buildId}";
app.MapGet("/health", (YandexLogin login) => Results.Ok(new
{
    status = "ok", serverVersion, authStage, authMode,
    yandexConfigured = authStage == "beta" && !nicknameMode && login.Configured
}));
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
app.MapPost("/auth/logout", (HttpContext context, AccountStore store) =>
{
    string? token = Bearer(context);
    if (store.Authenticate(token, DateTimeOffset.UtcNow) is null)
        return Results.Unauthorized();
    worldReplication.SignOut(store, token!);
    return Results.NoContent();
});
app.MapGet("/organizations", (HttpContext context, AccountStore store) =>
{
    if (store.Authenticate(Bearer(context), DateTimeOffset.UtcNow) is not { } account)
        return Results.Unauthorized();
    return Results.Ok(new { organizations = store.ListOrganizations(account) });
});
app.MapPost("/organizations", (OrganizationDraft draft, HttpContext context, AccountStore store) =>
{
    DateTimeOffset now = DateTimeOffset.UtcNow;
    if (store.Authenticate(Bearer(context), now) is not { } account)
        return Results.Unauthorized();

    var (organization, error) = store.CreateOrganization(account, draft, now);
    if (organization is not null)
        return Results.Created($"/organizations/{organization.Id}", new { organization });
    return Results.Json(new { error },
        statusCode: error == "organization-name-taken" ? 409 : 400);
});
app.MapGet("/organizations/{id:guid}", (Guid id, HttpContext context, AccountStore store) =>
{
    if (store.Authenticate(Bearer(context), DateTimeOffset.UtcNow) is not { } account)
        return Results.Unauthorized();
    var organization = store.GetOrganization(account, id);
    return organization is null ? Results.NotFound() : Results.Ok(new { organization });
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

app.MapGet("/characters/{id:guid}/campaign/new-eden", (Guid id, HttpContext context, AccountStore store) =>
{
    if (store.Authenticate(Bearer(context), DateTimeOffset.UtcNow) is not { } owner)
        return Results.Unauthorized();
    var (state, error) = store.ReadNewEdenQuestProgress(owner, id);
    return state is null ? Results.NotFound(new { error }) : Results.Ok(new { state });
});
app.MapPost("/characters/{id:guid}/campaign/new-eden", (Guid id,
    NewEdenQuestProgressRequest request, HttpContext context, AccountStore store) =>
{
    if (store.Authenticate(Bearer(context), DateTimeOffset.UtcNow) is not { } owner)
        return Results.Unauthorized();
    var (state, error) = store.SaveNewEdenQuestProgress(owner, id, request.Progress);
    if (state is not null)
        return Results.Ok(new { state });
    return error switch
    {
        "character-not-found" => Results.NotFound(new { error }),
        "invalid-progress" => Results.BadRequest(new { error }),
        _ => Results.Conflict(new { error })
    };
});

app.MapPost("/characters/{id:guid}/campaign/new-eden/contract/{action}", (Guid id, string action,
    HttpContext context, AccountStore store, TimeProvider clock) =>
{
    var now = clock.GetUtcNow();
    string? token = Bearer(context);
    if (store.Authenticate(token, now) is not { } account)
        return Results.Unauthorized();
    if (action is not ("accept" or "deliver"))
        return Results.BadRequest(new { error = "invalid-contract-action" });
    bool deliver = action == "deliver";
    // Match the existing workshop terminal and the spaceport dispatcher in PlanetStart.
    bool present = deliver ? worldReplication.IsPresentAt(account, token!, id, 11.9f, 0.44f, now)
        : worldReplication.IsPresentAt(account, token!, id, 12.8f, -16.7f, now);
    var (state, error) = store.ExecuteFirstContract(account, id, deliver, present, now);
    if (state != null)
        return Results.Ok(new { state });
    return error == "character-not-found" ? Results.NotFound(new { error }) : Results.Conflict(new { error });
});

app.MapGet("/characters/{id:guid}/kern", (Guid id, HttpContext context, AccountStore store, TimeProvider clock) =>
{
    var now = clock.GetUtcNow();
    if (store.Authenticate(Bearer(context), now) is not { } owner)
        return Results.Unauthorized();
    var (state, _) = store.ReadKernService(owner, id, now);
    return state is null ? Results.NotFound(new { error = "character-not-found" }) : Results.Ok(new { state });
});
app.MapPost("/characters/{id:guid}/kern/claim", (Guid id, HttpContext context, AccountStore store, TimeProvider clock) =>
{
    var now = clock.GetUtcNow();
    if (store.Authenticate(Bearer(context), now) is not { } owner)
        return Results.Unauthorized();
    var (state, error) = store.ClaimStarterKern(owner, id, now);
    return state is null ? Results.BadRequest(new { error }) : Results.Ok(new { state });
});
app.MapPost("/characters/{id:guid}/kern/dispatch", (Guid id, KernDispatchRequest request, HttpContext context, AccountStore store, TimeProvider clock) =>
{
    var now = clock.GetUtcNow();
    if (store.Authenticate(Bearer(context), now) is not { } owner)
        return Results.Unauthorized();
    var (state, error) = store.DispatchStarterKern(owner, id, request, now);
    return state is null ? Results.BadRequest(new { error }) : Results.Ok(new { state });
});

app.MapPost("/characters/{id:guid}/kern/surface", (Guid id, KernSurfaceCommand request,
    HttpContext context, AccountStore store, TimeProvider clock) =>
{
    var now = clock.GetUtcNow();
    if (store.Authenticate(Bearer(context), now) is not { } account)
        return Results.Unauthorized();
    var (state, error) = store.ChangeKernSurfaceMode(account, id, request, now);
    return state == null ? Results.Conflict(new { error }) : Results.Ok(new { state });
});

app.MapGet("/characters/{id:guid}/ships", (Guid id, HttpContext context, AccountStore store) =>
{
    if (store.Authenticate(Bearer(context), DateTimeOffset.UtcNow) is not { } owner)
        return Results.Unauthorized();
    if (!store.List(owner).Any(character => character.Id == id))
        return Results.NotFound(new { error = "character-not-found" });
    return Results.Ok(new { ships = store.ListMeridianShips(owner, id) });
});
app.MapGet("/characters/{id:guid}/ships/{shipId:guid}", (Guid id, Guid shipId,
    HttpContext context, AccountStore store) =>
{
    if (store.Authenticate(Bearer(context), DateTimeOffset.UtcNow) is not { } owner)
        return Results.Unauthorized();
    if (!store.List(owner).Any(character => character.Id == id))
        return Results.NotFound(new { error = "character-not-found" });
    var ship = store.GetMeridianShip(owner, id, shipId);
    return ship is null ? Results.NotFound(new { error = "ship-not-found" }) : Results.Ok(new { ship });
});
app.MapGet("/characters/{id:guid}/shipyard/offers", (Guid id, HttpContext context, AccountStore store) =>
{
    if (store.Authenticate(Bearer(context), DateTimeOffset.UtcNow) is not { } owner)
        return Results.Unauthorized();
    var (offers, error) = store.GetMeridianShipyardOffers(owner, id);
    return offers is null ? Results.NotFound(new { error }) : Results.Ok(new { offers });
});
app.MapPost("/characters/{id:guid}/shipyard/purchases", (Guid id,
    MeridianShipyardPurchaseRequest request, HttpContext context, AccountStore store) =>
{
    DateTimeOffset now = DateTimeOffset.UtcNow;
    if (store.Authenticate(Bearer(context), now) is not { } owner)
        return Results.Unauthorized();
    var (purchase, error) = store.PurchaseMeridianShip(owner, id, request, now);
    if (purchase is not null)
        return Results.Ok(new { purchase });
    return error switch
    {
        "character-not-found" => Results.NotFound(new { error }),
        "invalid-shipyard-purchase" => Results.BadRequest(new { error }),
        _ => Results.Conflict(new { error })
    };
});
app.MapPost("/characters/{id:guid}/ships/{shipId:guid}/docking", (Guid id, Guid shipId,
    MeridianDockingRequest request, HttpContext context, AccountStore store) =>
{
    DateTimeOffset now = DateTimeOffset.UtcNow;
    if (store.Authenticate(Bearer(context), now) is not { } owner)
        return Results.Unauthorized();
    if (!store.List(owner).Any(character => character.Id == id))
        return Results.NotFound(new { error = "character-not-found" });
    if (request.RequestId == Guid.Empty)
        return Results.BadRequest(new { error = "invalid-docking-request" });

    var (order, error) = store.RequestMeridianDocking(owner, id, shipId, request.RequestId, now);
    if (order is not null)
        return Results.Ok(new { order });
    return error switch
    {
        "ship-not-found" or "character-not-found" or "ship-not-owned" =>
            Results.NotFound(new { error }),
        "invalid-docking-request" => Results.BadRequest(new { error }),
        _ => Results.Conflict(new { error })
    };
});
app.MapPost("/characters/{id:guid}/ships/{shipId:guid}/navigation", (Guid id, Guid shipId,
    MeridianNavigationRequest request, HttpContext context, AccountStore store) =>
{
    DateTimeOffset now = DateTimeOffset.UtcNow;
    if (store.Authenticate(Bearer(context), now) is not { } owner)
        return Results.Unauthorized();
    var (order, error) = store.RequestMeridianNavigation(owner, id, shipId, request, now);
    if (order is not null)
        return Results.Ok(new { order });
    return error switch
    {
        "character-not-found" or "ship-not-found" or "ship-not-owned" => Results.NotFound(new { error }),
        "invalid-navigation-request" => Results.BadRequest(new { error }),
        _ => Results.Conflict(new { error })
    };
});
app.MapGet("/characters/{id:guid}/ships/{shipId:guid}/navigation", (Guid id, Guid shipId,
    HttpContext context, AccountStore store) =>
{
    if (store.Authenticate(Bearer(context), DateTimeOffset.UtcNow) is not { } owner)
        return Results.Unauthorized();
    var (order, error) = store.GetMeridianNavigation(owner, id, shipId);
    return order is null ? Results.NotFound(new { error }) : Results.Ok(new { order });
});
app.MapGet("/characters/{id:guid}/ships/{shipId:guid}/docking", (Guid id, Guid shipId,
    HttpContext context, AccountStore store) =>
{
    if (store.Authenticate(Bearer(context), DateTimeOffset.UtcNow) is not { } owner)
        return Results.Unauthorized();
    if (!store.List(owner).Any(character => character.Id == id))
        return Results.NotFound(new { error = "character-not-found" });
    var (order, error) = store.GetMeridianShipDockingOrder(owner, id, shipId);
    if (order is null)
        return Results.NotFound(new { error = error ?? "no-active-docking-order" });
    return Results.Ok(new { order });
});

app.MapPost("/characters/{id:guid}/ships/{shipId:guid}/docking/{orderId:guid}/cancel",
    (Guid id, Guid shipId, Guid orderId, HttpContext context, AccountStore store) =>
{
    DateTimeOffset now = DateTimeOffset.UtcNow;
    if (store.Authenticate(Bearer(context), now) is not { } owner)
        return Results.Unauthorized();
    var (order, error) = store.CancelMeridianDocking(owner, id, shipId, orderId, now);
    if (order is not null)
        return Results.Ok(new { order });
    return error switch
    {
        "character-not-found" or "ship-not-owned" or "docking-order-not-found" =>
            Results.NotFound(new { error }),
        _ => Results.Conflict(new { error })
    };
});

app.MapPost("/characters/{id:guid}/ships/{shipId:guid}/undocking", (Guid id, Guid shipId,
    HttpContext context, AccountStore store) =>
{
    DateTimeOffset now = DateTimeOffset.UtcNow;
    if (store.Authenticate(Bearer(context), now) is not { } owner)
        return Results.Unauthorized();
    var (order, error) = store.RequestMeridianDeparture(owner, id, shipId, now);
    if (order is not null)
        return Results.Ok(new { order });
    return error switch
    {
        "character-not-found" or "ship-not-found" or "ship-not-owned" =>
            Results.NotFound(new { error }),
        _ => Results.Conflict(new { error })
    };
});
app.MapPost("/characters/{id:guid}/ships/{shipId:guid}/services/inspection", (Guid id,
    Guid shipId, MeridianServiceRequest request, HttpContext context, AccountStore store) =>
{
    DateTimeOffset now = DateTimeOffset.UtcNow;
    if (store.Authenticate(Bearer(context), now) is not { } owner)
        return Results.Unauthorized();
    if (request.RequestId == Guid.Empty)
        return Results.BadRequest(new { error = "invalid-service-request" });
    var (workOrder, error) = store.RequestMeridianInspection(owner, id, shipId, request.RequestId, now);
    if (workOrder is not null)
        return Results.Ok(new { workOrder });
    return error switch
    {
        "character-not-found" or "ship-not-found" or "ship-not-owned" =>
            Results.NotFound(new { error }),
        "invalid-service-request" => Results.BadRequest(new { error }),
        _ => Results.Conflict(new { error })
    };
});
app.MapGet("/characters/{id:guid}/ships/{shipId:guid}/services", (Guid id,
    Guid shipId, HttpContext context, AccountStore store) =>
{
    if (store.Authenticate(Bearer(context), DateTimeOffset.UtcNow) is not { } owner)
        return Results.Unauthorized();
    var (state, error) = store.GetMeridianShipServices(owner, id, shipId);
    if (state is not null)
        return Results.Ok(new { services = state.WorkOrders });
    return error switch
    {
        "character-not-found" or "ship-not-found" or "ship-not-owned" =>
            Results.NotFound(new { error }),
        _ => Results.Conflict(new { error })
    };
});

app.MapGet("/characters/{id:guid}/meridian/overview", (Guid id,
    HttpContext context, AccountStore store) =>
{
    if (store.Authenticate(Bearer(context), DateTimeOffset.UtcNow) is not { } owner)
        return Results.Unauthorized();
    var (overview, error) = store.GetMeridianStationOverview(owner, id);
    return overview is null
        ? Results.NotFound(new { error })
        : Results.Ok(new { overview });
});

app.MapGet("/characters/{id:guid}/meridian/logistics", (Guid id, HttpContext context, AccountStore store) =>
{
    if (store.Authenticate(Bearer(context), DateTimeOffset.UtcNow) is not { } owner)
        return Results.Unauthorized();
    var (state, error) = store.GetMeridianLogistics(owner, id);
    return state is null ? Results.NotFound(new { error }) : Results.Ok(new { state });
});
app.MapPost("/characters/{id:guid}/meridian/logistics/outbound", (Guid id,
    MeridianCargoRequest request, HttpContext context, AccountStore store) =>
{
    DateTimeOffset now = DateTimeOffset.UtcNow;
    if (store.Authenticate(Bearer(context), now) is not { } owner)
        return Results.Unauthorized();
    var (shipment, error) = store.ReserveMeridianCargo(owner, id, request, true, now);
    if (shipment is not null)
        return Results.Ok(new { shipment });
    return error switch
    {
        "character-not-found" => Results.NotFound(new { error }),
        "invalid-meridian-cargo-request" => Results.BadRequest(new { error }),
        _ => Results.Conflict(new { error })
    };
});
app.MapPost("/characters/{id:guid}/meridian/logistics/{shipmentId:guid}/cancel", (Guid id, Guid shipmentId,
    HttpContext context, AccountStore store, TimeProvider time) =>
{
    DateTimeOffset now = time.GetUtcNow();
    if (store.Authenticate(Bearer(context), now) is not { } owner)
        return Results.Unauthorized();
    var (shipment, error) = store.CancelKernCargo(owner, id, shipmentId, now);
    if (shipment is not null)
        return Results.Ok(new { shipment });
    return error is "character-not-found" or "shipment-not-found"
        ? Results.NotFound(new { error }) : Results.Conflict(new { error });
});
app.MapPost("/characters/{id:guid}/meridian/logistics/inbound", (Guid id,
    MeridianCargoRequest request, HttpContext context, AccountStore store) =>
{
    DateTimeOffset now = DateTimeOffset.UtcNow;
    if (store.Authenticate(Bearer(context), now) is not { } owner)
        return Results.Unauthorized();
    var (shipment, error) = store.ReserveMeridianCargo(owner, id, request, false, now);
    if (shipment is not null)
        return Results.Ok(new { shipment });
    return error switch
    {
        "character-not-found" => Results.NotFound(new { error }),
        "invalid-meridian-cargo-request" => Results.BadRequest(new { error }),
        _ => Results.Conflict(new { error })
    };
});

app.MapGet("/characters/{id:guid}/new-eden",
    (Guid id, HttpContext context, AccountStore store, TimeProvider clock) =>
        EdenResponse(id, context, store, clock, null));
app.MapPost("/characters/{id:guid}/new-eden",
    (Guid id, EdenOrder order, HttpContext context, AccountStore store, TimeProvider clock) =>
        EdenResponse(id, context, store, clock, order));
app.MapGet("/characters/{id:guid}/new-eden/logistics", (Guid id, HttpContext context, AccountStore store) =>
{
    if (store.Authenticate(Bearer(context), DateTimeOffset.UtcNow) is not { } owner)
        return Results.Unauthorized();
    var (state, error) = store.EdenLogistics(owner, id, DateTimeOffset.UtcNow);
    return state is null ? Results.NotFound(new { error }) : Results.Ok(new { state });
});
app.MapPost("/characters/{id:guid}/new-eden/logistics/cargo", (Guid id,
    EdenCargoLoadRequest request, HttpContext context, AccountStore store) =>
{
    DateTimeOffset now = DateTimeOffset.UtcNow;
    if (store.Authenticate(Bearer(context), now) is not { } owner)
        return Results.Unauthorized();

    var (batch, error) = store.ReserveEdenCargo(owner, id, request, now);
    if (batch is not null)
        return Results.Ok(new { batch });
    return error switch
    {
        "character-not-found" => Results.NotFound(new { error }),
        "invalid-cargo-request" => Results.BadRequest(new { error }),
        _ => Results.Conflict(new { error })
    };
});
app.MapPost("/characters/{id:guid}/new-eden/logistics/dispatch", (Guid id,
    EdenCargoDispatchRequest request, HttpContext context, AccountStore store) =>
{
    DateTimeOffset now = DateTimeOffset.UtcNow;
    if (store.Authenticate(Bearer(context), now) is not { } owner)
        return Results.Unauthorized();

    var (batch, error) = store.DispatchEdenCargo(owner, id, request, now);
    if (batch is not null)
        return Results.Ok(new { batch });
    return error switch
    {
        "character-not-found" or "cargo-not-found" => Results.NotFound(new { error }),
        "invalid-dispatch-request" => Results.BadRequest(new { error }),
        _ => Results.Conflict(new { error })
    };
});
ColonyChat.Map(app, Bearer);
worldReplication.Map(app, Bearer);

app.MapShipProduction(Bearer);
app.MapEskinMarket(Bearer);
app.MapEskinAgents(Bearer);
app.MapEskinKernTasks(Bearer);
app.MapShipFitting(Bearer);
app.Run();

static IResult EdenResponse(Guid id, HttpContext context, AccountStore store, TimeProvider clock,
    EdenOrder? order)
{
    var now = clock.GetUtcNow();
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
internal sealed record MeridianDockingRequest(Guid RequestId);
internal sealed record MeridianServiceRequest(Guid RequestId);

public partial class Program { }

internal sealed class NewEdenWorldTicker(AccountStore store, HeliosSystemState helios,
    TimeProvider clock, ILogger<NewEdenWorldTicker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(AccountStore.StationWorldTickSeconds));
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                helios.Refresh(clock.GetUtcNow());
            }
            catch (Exception error) when (error is InvalidOperationException or ArgumentOutOfRangeException)
            {
                logger.LogError(error, "Could not refresh the Helios/Triad ephemeris snapshot.");
            }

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
                store.AdvanceShipProduction(clock.GetUtcNow());
                store.AdvanceModuleProduction(clock.GetUtcNow());
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException)
            {
                logger.LogError(error, "Could not persist the ship production simulation tick.");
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
