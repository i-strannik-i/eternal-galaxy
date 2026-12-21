namespace EternalGalaxy.Server;

internal static class EskinMarketEndpoints
{
    internal static void MapEskinMarket(this WebApplication app, Func<HttpContext, string?> bearer)
    {
        var route = app.MapGroup("/characters/{id:guid}/market");
        route.MapGet("", (Guid id, HttpContext ctx, AccountStore store, TimeProvider time) =>
            WithSession(ctx, store, time, (account, now) => store.GetEskinMarket(account, id, now) is { } snapshot
                ? Results.Ok(snapshot) : Results.NotFound(new { error = "character-not-found" })));
        route.MapPost("/goods/cart/purchase", (Guid id, GoodsMarketPurchaseRequest request,
            HttpContext ctx, AccountStore store, TimeProvider time) =>
            WithSession(ctx, store, time, (account, now) =>
                ShipProductionEndpoints.Result(store.BuyMarketGoodsCart(account, id, request, now))));
        route.MapPost("/goods/listings", (Guid id, GoodsMarketListRequest request,
            HttpContext ctx, AccountStore store, TimeProvider time) =>
            WithSession(ctx, store, time, (account, now) =>
                ShipProductionEndpoints.Result(store.ListMarketGoods(account, id, request, now))));
        route.MapPost("/goods/listings/{listingId:guid}/purchase", (Guid id, Guid listingId,
            ShipProductionRequestId request, HttpContext ctx, AccountStore store, TimeProvider time) =>
            WithSession(ctx, store, time, (account, now) =>
                ShipProductionEndpoints.Result(store.BuyMarketGoods(account, id, listingId, request.RequestId, now))));
        route.MapPost("/goods/listings/{listingId:guid}/cancel", (Guid id, Guid listingId,
            ShipProductionRequestId request, HttpContext ctx, AccountStore store, TimeProvider time) =>
            WithSession(ctx, store, time, (account, now) =>
                ShipProductionEndpoints.Result(store.CancelMarketGoods(account, id, listingId, request.RequestId, now))));

        IResult WithSession(HttpContext ctx, AccountStore store, TimeProvider time,
            Func<Guid, DateTimeOffset, IResult> action)
        {
            DateTimeOffset now = time.GetUtcNow();
            return store.Authenticate(bearer(ctx), now) is { } account ? action(account, now) : Results.Unauthorized();
        }
    }
}
