using Microsoft.AspNetCore.Http;

namespace EternalGalaxy.Server;

internal static class ShipFittingEndpoints
{
    internal static WebApplication MapShipFitting(this WebApplication app, Func<HttpContext, string?> bearer)
    {
        var routes = app.MapGroup("/characters/{id:guid}/ships/{shipId:guid}/fitting");
        routes.MapGet("", (Guid id, Guid shipId, HttpContext ctx, AccountStore store, TimeProvider clock) =>
            WithCharacter(ctx, store, clock, account =>
            {
                var fitting = store.GetShipFitting(account, id, shipId);
                return fitting is null ? Results.NotFound(new { error = "ship-not-found" }) : Results.Ok(fitting);
            }));
        routes.MapPost("/install", (Guid id, Guid shipId, ShipModuleInstallRequest request,
            HttpContext ctx, AccountStore store, TimeProvider clock) =>
            WithCharacter(ctx, store, clock, account => Result(store.InstallShipModule(account, id, shipId, request, clock.GetUtcNow()))));
        routes.MapPost("/remove", (Guid id, Guid shipId, ShipModuleRemoveRequest request,
            HttpContext ctx, AccountStore store, TimeProvider clock) =>
            WithCharacter(ctx, store, clock, account => Result(store.RemoveShipModule(account, id, shipId, request, clock.GetUtcNow()))));
        routes.MapPost("/hangar/load", (Guid id, Guid shipId, ShipHangarRequest request,
            HttpContext ctx, AccountStore store, TimeProvider clock) =>
            WithCharacter(ctx, store, clock, account => Result(store.LoadShipHangarUnit(account, id, shipId, request, clock.GetUtcNow()))));
        routes.MapPost("/hangar/unload", (Guid id, Guid shipId, ShipHangarRequest request,
            HttpContext ctx, AccountStore store, TimeProvider clock) =>
            WithCharacter(ctx, store, clock, account => Result(store.UnloadShipHangarUnit(account, id, shipId, request, clock.GetUtcNow()))));
        return app;

        IResult WithCharacter(HttpContext context, AccountStore store, TimeProvider clock, Func<Guid, IResult> action)
        {
            DateTimeOffset now = clock.GetUtcNow();
            return store.Authenticate(bearer(context), now) is { } account ? action(account) : Results.Unauthorized();
        }
    }

    private static IResult Result(ShipFittingResult result) => result.Error switch
    {
        null => Results.Ok(result),
        "invalid-fitting-request" or "invalid-hangar-request" => Results.BadRequest(result),
        "character-not-found" or "ship-not-owned" => Results.NotFound(result),
        _ => Results.Conflict(result)
    };
}
