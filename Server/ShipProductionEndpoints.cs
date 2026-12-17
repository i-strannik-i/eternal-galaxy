namespace EternalGalaxy.Server;

internal static class ShipProductionEndpoints
{
    internal static void MapShipProduction(this WebApplication app, Func<HttpContext, string?> bearer)
    {
        var routes = app.MapGroup("/characters/{id:guid}/ship-production");
        routes.MapGet("/catalog", (Guid id, HttpContext ctx, AccountStore store, TimeProvider clock) =>
            WithCharacter(ctx, store, clock, (account, now) => !store.List(account).Any(character => character.Id == id)
                ? Results.NotFound(new { error = "character-not-found" })
                : Results.Ok(new { blueprints = ShipProductionCatalog.All, sites = store.GetShipProductionSites(now) })));
        routes.MapGet("/blueprints", (Guid id, Guid? organizationId, HttpContext ctx, AccountStore store, TimeProvider clock) =>
            WithCharacter(ctx, store, clock, (account, _) =>
                QueryResult(store.GetBlueprints(account, id, organizationId))));
        routes.MapGet("/offers", (Guid id, HttpContext ctx, AccountStore store, TimeProvider clock) =>
            WithCharacter(ctx, store, clock, (account, now) => QueryResult(store.GetBlueprintOffers(account, id, now))));
        routes.MapPost("/offers/purchase", (Guid id, BlueprintPurchaseRequest request,
            HttpContext ctx, AccountStore store, TimeProvider clock) =>
            WithCharacter(ctx, store, clock, (account, now) => Result(store.PurchaseNpcBlueprint(account, id, request, now))));
        routes.MapGet("/listings", (Guid id, HttpContext ctx, AccountStore store, TimeProvider clock) =>
            WithCharacter(ctx, store, clock, (account, now) => QueryResult(store.GetBlueprintListings(account, id, now)?
                .Select(listing => new
                {
                    listing.ListingId, listing.BlueprintInstanceId, listing.BlueprintId, listing.Version,
                    listing.PriceCredits, listing.CreatedAt, listing.ExpiresAt
                }).ToArray())));
        routes.MapPost("/listings", (Guid id, BlueprintListRequest request, HttpContext ctx,
            AccountStore store, TimeProvider clock) =>
            WithCharacter(ctx, store, clock, (account, now) => Result(store.ListBlueprintForSale(account, id, request, now))));
        routes.MapPost("/listings/{listingId:guid}/cancel", (Guid id, Guid listingId,
            ShipProductionRequestId request, HttpContext ctx, AccountStore store, TimeProvider clock) =>
            WithCharacter(ctx, store, clock,
                (account, now) => Result(store.CancelBlueprintListing(account, id, listingId, request.RequestId, now))));
        routes.MapPost("/listings/{listingId:guid}/purchase", (Guid id, Guid listingId,
            BlueprintBuyRequest request, HttpContext ctx, AccountStore store, TimeProvider clock) =>
            WithCharacter(ctx, store, clock, (account, now) => Result(store.BuyBlueprintListing(account, id, listingId, request, now))));
        routes.MapGet("/preview", (Guid id, Guid blueprintId, string siteId,
            HttpContext ctx, AccountStore store, TimeProvider clock) =>
            WithCharacter(ctx, store, clock, (account, now) =>
                Result(store.PreviewShipBuild(account, id, blueprintId, siteId, now))));
        routes.MapPost("/orders", (Guid id, BuildOrderRequest request, HttpContext ctx,
            AccountStore store, TimeProvider clock) =>
            WithCharacter(ctx, store, clock, (account, now) => Result(store.RequestShipBuild(account, id, request, now))));
        routes.MapGet("/orders", (Guid id, HttpContext ctx, AccountStore store, TimeProvider clock) =>
            WithCharacter(ctx, store, clock, (account, _) => QueryResult(store.GetShipBuilds(account, id))));
        routes.MapGet("/orders/{orderId:guid}", (Guid id, Guid orderId, HttpContext ctx,
            AccountStore store, TimeProvider clock) =>
            WithCharacter(ctx, store, clock, (account, _) => QueryResult(store.GetShipBuild(account, id, orderId))));
        routes.MapPost("/orders/{orderId:guid}/cancel", (Guid id, Guid orderId,
            ShipProductionRequestId request, HttpContext ctx, AccountStore store, TimeProvider clock) =>
            WithCharacter(ctx, store, clock, (account, now) => Result(store.CancelShipBuild(account, id, orderId, request.RequestId, now))));

        routes.MapGet("/module-catalog", (Guid id, HttpContext ctx, AccountStore store, TimeProvider clock) =>
            WithCharacter(ctx, store, clock, (account, _) => !store.List(account).Any(character => character.Id == id)
                ? Results.NotFound(new { error = "character-not-found" })
                : Results.Ok(new
                {
                    modules = ShipModuleCatalog.All,
                    fittingProfiles = ShipFittingCatalog.AllProfiles,
                    blueprints = store.GetModuleProductionCatalog()
                })));
        routes.MapPost("/module-orders", (Guid id, ModuleBuildRequest request, HttpContext ctx,
            AccountStore store, TimeProvider clock) =>
            WithCharacter(ctx, store, clock, (account, now) => Result(store.RequestModuleProduction(account, id, request, now))));
        routes.MapGet("/module-orders", (Guid id, HttpContext ctx, AccountStore store, TimeProvider clock) =>
            WithCharacter(ctx, store, clock, (account, _) => QueryResult(store.GetModuleProductionOrders(account, id))));
        routes.MapGet("/module-orders/{orderId:guid}", (Guid id, Guid orderId, HttpContext ctx,
            AccountStore store, TimeProvider clock) =>
            WithCharacter(ctx, store, clock, (account, _) => QueryResult(store.GetModuleProductionOrder(account, id, orderId))));
        routes.MapPost("/module-orders/{orderId:guid}/cancel", (Guid id, Guid orderId,
            ShipProductionRequestId request, HttpContext ctx, AccountStore store, TimeProvider clock) =>
            WithCharacter(ctx, store, clock, (account, now) => Result(store.CancelModuleProduction(account, id, orderId, request.RequestId, now))));

        routes.MapGet("/industry", (Guid id, HttpContext ctx, AccountStore store, TimeProvider clock) =>
            WithCharacter(ctx, store, clock, (account, _) =>
                store.GetNewEdenDeposits(account, id) is { } deposits
                    ? Results.Ok(new { deposits, recipes = NewEdenIndustryCatalog.Recipes })
                    : Results.NotFound(new { error = "character-not-found" })));
        routes.MapPost("/industry/extract", (Guid id, NewEdenExtractRequest request, HttpContext ctx,
            AccountStore store, TimeProvider clock) => WithCharacter(ctx, store, clock, (account, now) =>
                Result(store.ExtractNewEdenOre(account, id, request, now))));
        routes.MapPost("/industry/process", (Guid id, NewEdenProcessRequest request, HttpContext ctx,
            AccountStore store, TimeProvider clock) => WithCharacter(ctx, store, clock, (account, now) =>
                Result(store.ProcessNewEdenMaterials(account, id, request, now))));

        IResult WithCharacter(HttpContext context, AccountStore store, TimeProvider clock,
            Func<Guid, DateTimeOffset, IResult> action)
        {
            DateTimeOffset now = clock.GetUtcNow();
            return store.Authenticate(bearer(context), now) is { } account ? action(account, now) : Results.Unauthorized();
        }
    }

    private static IResult QueryResult(object? result) =>
        result is null ? Results.NotFound() : Results.Ok(result);

    internal static IResult Result(ShipProductionResult result) => result.Error switch
    {
        null => Results.Ok(result),
        "invalid-request-id" or "invalid-blueprint-listing" or "wrong-production-site" or "invalid-industry-quantity"
            or "invalid-goods-listing"
            => Results.BadRequest(result),
        "character-not-found" or "blueprint-not-found" or "build-order-not-found" or "module-order-not-found" or "blueprint-offer-not-found"
            or "blueprint-listing-not-found" or "deposit-not-found" or "industry-recipe-not-found"
            or "goods-listing-not-found" => Results.NotFound(result),
        "organization-forbidden" => Results.Json(result, statusCode: StatusCodes.Status403Forbidden),
        _ => Results.Conflict(result)
    };
}
