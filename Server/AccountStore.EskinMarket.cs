namespace EternalGalaxy.Server;

internal sealed record GoodsMarketListRequest(Guid RequestId, string? ItemId, string? LocationId,
    int Quantity, long PriceCredits);
internal sealed record GoodsMarketListing(Guid Id, Guid SellerAccountId, Guid SellerCharacterId,
    string ItemId, string LocationId, int Quantity, long PriceCredits, DateTimeOffset ExpiresAt,
    string State = "ACTIVE", Guid? BuyerCharacterId = null);

internal sealed record GoodsMarketPurchaseLine(Guid OfferId, int Quantity, long PriceCredits);
internal sealed record GoodsMarketPurchaseRequest(Guid RequestId, GoodsMarketPurchaseLine[]? Lines,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    [property: System.Text.Json.Serialization.JsonConverter(typeof(EskinKernTaskIdConverter))]
    Guid? EskinKernTaskId = null);

internal sealed record EskinMarketOffer(string Id, string ItemKey, string Source, int Quantity, long PriceCredits,
    string? LocationId, bool CanBuy, bool CanCancel, DateTimeOffset? ExpiresAt = null);
internal sealed record EskinMarketHolding(string Id, string ItemKey, int Quantity, string? LocationId);
internal sealed record EskinMarketSnapshot(DateTimeOffset ServerTime, long Credits, EskinMarketItem[] Items,
    EskinMarketOffer[] Offers, EskinMarketHolding[] Holdings)
{
    public bool GoodsCartSupported => true;
}

internal sealed partial class AccountStore
{
    internal EskinMarketSnapshot? GetEskinMarket(Guid account, Guid character, DateTimeOffset now)
    {
        lock (gate)
        {
            var data = Read();
            if (!OwnsCharacter(data, account, character))
                return null;

            var state = data.ShipProduction;
            string owner = ResourceLedgerState.Normalize(character.ToString("N"));
            var holdings = new List<EskinMarketHolding>();
            foreach (var balance in data.ResourceLedger.Balances.Values)
            {
                if (balance.OwnerType != "CHARACTER" || balance.OwnerId != owner
                    || !EskinMarketCatalog.Goods.TryGetValue(balance.ItemId, out var item)
                    || !MarketBalanceMatches(balance, item))
                    continue;

                int available = (int)Math.Min(int.MaxValue, balance.Quantity - balance.Reserved);
                if (available > 0)
                    holdings.Add(new(balance.LocationId, balance.ItemId, available, balance.LocationId));
            }

            var ownedBlueprints = state.Blueprints.Values
                .Where(x => x.OwnerKind == "CHARACTER" && x.OwnerId == character && x.State == "AVAILABLE").ToArray();
            holdings.AddRange(ownedBlueprints.Select(x => new EskinMarketHolding(x.BlueprintInstanceId.ToString("D"),
                EskinMarketCatalog.BlueprintKey(x.BlueprintId, x.Version), 1, null)));

            var blueprintLots = state.Listings.Values.Where(x => x.State == "ACTIVE" && x.ExpiresAt > now).ToArray();
            var legacyItems = ownedBlueprints.Select(x => (x.BlueprintId, x.Version))
                .Concat(blueprintLots.Select(x => (x.BlueprintId, x.Version))).Distinct()
                .Select(x => EskinMarketCatalog.LegacyHullItem(x.BlueprintId, x.Version)).OfType<EskinMarketItem>();
            var offers = state.Offers.Values.Where(x => blueprintOffers.ContainsKey(x.OfferId))
                .Select(x => Restock(x, blueprintOffers[x.OfferId], now))
                .Where(x => x.RemainingStock > 0)
                .Select(x => new EskinMarketOffer(x.OfferId, EskinMarketCatalog.BlueprintKey(x.BlueprintId, x.Version),
                    "NPC_BLUEPRINT", x.RemainingStock, x.PriceCredits, null, true, false))
                .Concat(blueprintLots.Select(x => new EskinMarketOffer(x.ListingId.ToString("D"),
                        EskinMarketCatalog.BlueprintKey(x.BlueprintId, x.Version), "PLAYER_BLUEPRINT", 1, x.PriceCredits,
                        null, x.SellerAccountId != account, x.SellerCharacterId == character, x.ExpiresAt)))
                .Concat(state.GoodsListings.Values.Where(x => x.State == "ACTIVE" && x.ExpiresAt > now)
                    .Select(x => new EskinMarketOffer(x.Id.ToString("D"), x.ItemId, "PLAYER_GOODS", x.Quantity,
                        x.PriceCredits, x.LocationId, x.SellerAccountId != account, x.SellerCharacterId == character, x.ExpiresAt)))
                .OrderBy(x => x.PriceCredits).ThenBy(x => x.Id, StringComparer.Ordinal).ToArray();

            long credits = data.EdenCitizens.GetValueOrDefault(character)?.Credits ?? new EdenCitizen().Credits;
            return new(now, credits, [.. EskinMarketCatalog.Items, .. legacyItems], offers, holdings.ToArray());
        }
    }

    internal ShipProductionResult ListMarketGoods(Guid account, Guid character, GoodsMarketListRequest request,
        DateTimeOffset now) => RunShipCommand(account, character, request.RequestId, "LIST_MARKET_GOODS",
        request, now, data =>
        {
            string itemId = ResourceLedgerState.Normalize(request.ItemId ?? "");
            string location = ResourceLedgerState.Normalize(request.LocationId ?? "");
            if (request.Quantity <= 0 || request.PriceCredits <= 0 || !ProductionKey(location)
                || !EskinMarketCatalog.Goods.TryGetValue(itemId, out var item))
                return new("invalid-goods-listing");

            string owner = character.ToString("N");
            if (!data.ResourceLedger.Balances.TryGetValue(ResourceLedgerState.Key(itemId, "CHARACTER", owner, location),
                    out var stock) || !MarketBalanceMatches(stock, item))
                return new("insufficient-resource");

            var listing = new GoodsMarketListing(Guid.NewGuid(), account, character, itemId, location,
                request.Quantity, request.PriceCredits, now.AddDays(7));
            var error = ResourceLedger.Reserve(data.ResourceLedger, ModuleLedgerRequest(listing.Id, "MARKET_RESERVE", itemId),
                itemId, "CHARACTER", owner, location, request.Quantity, now);
            if (error is not null)
                return new(error);

            data.ShipProduction.GoodsListings.Add(listing.Id, listing);
            return new(GoodsListing: listing);
        });

    internal ShipProductionResult BuyMarketGoods(Guid account, Guid character, Guid listingId, Guid requestId,
        DateTimeOffset now) => RunShipCommand(account, character, requestId, "BUY_MARKET_GOODS", listingId, now,
            data => ApplyMarketGoodsPurchase(data, account, character, listingId, now));

    internal ShipProductionResult BuyMarketGoodsCart(Guid account, Guid character,
        GoodsMarketPurchaseRequest request, DateTimeOffset now) =>
        RunShipCommand(account, character, request.RequestId, "BUY_MARKET_GOODS_CART", request, now, data =>
        {
            if (request.Lines is not { Length: > 0 and <= 100 } lines
                || lines.Any(line => line == null || line.Quantity <= 0 || line.PriceCredits <= 0)
                || lines.Select(line => line.OfferId).Distinct().Count() != lines.Length)
                return new("invalid-goods-purchase");

            List<EskinKernPurchasedItem>? items = null;
            if (request.EskinKernTaskId is { } taskId)
            {
                var first = data.ShipProduction.GoodsListings.GetValueOrDefault(lines[0].OfferId);
                if (first is null)
                    return new("goods-listing-unavailable");
                var (shortfalls, error) = CheckEskinKernMaterials(data, character, taskId, first.LocationId);
                if (error is not null)
                    return new(error);
                var remaining = shortfalls!.Where(row => !row.DefinitionConflict)
                    .ToDictionary(row => row.Input.ItemId, row => row.Input.Quantity - row.Available);
                items = [];
                foreach (var line in lines)
                {
                    var listing = data.ShipProduction.GoodsListings.GetValueOrDefault(line.OfferId);
                    if (listing is null || listing.LocationId != first.LocationId)
                        return new("goods-listing-unavailable");
                    if (remaining.GetValueOrDefault(listing.ItemId) < line.Quantity)
                        return new("eskin-supply-changed");
                    remaining[listing.ItemId] -= line.Quantity;
                    items.Add(new(listing.ItemId, line.Quantity));
                }
                if (lines.Sum(line => (decimal)line.PriceCredits) > long.MaxValue)
                    return new("insufficient-credits");
            }

            foreach (var line in lines)
            {
                var result = ApplyMarketGoodsPurchase(data, account, character, line.OfferId, now,
                    line.Quantity, line.PriceCredits, request.RequestId);
                if (result.Error is not null)
                    return result;
            }

            if (items is not null)
                RecordEskinKernStep(data, character, request.EskinKernTaskId, new(request.RequestId,
                    "MATERIALS_PURCHASE", null, now, lines.Sum(line => line.PriceCredits), [.. items]));
            return new();
        });

    private static ShipProductionResult ApplyMarketGoodsPurchase(StoreData data, Guid account, Guid character,
        Guid listingId, DateTimeOffset now, int? requestedQuantity = null, long? expectedPrice = null,
        Guid? purchaseId = null)
    {
        if (!data.ShipProduction.GoodsListings.TryGetValue(listingId, out var listing)
            || listing.State != "ACTIVE" || listing.ExpiresAt <= now
            || !EskinMarketCatalog.Goods.TryGetValue(listing.ItemId, out var item))
            return new("goods-listing-unavailable");
        if (listing.SellerAccountId == account)
            return new("goods-self-purchase");

        int quantity = requestedQuantity ?? listing.Quantity;
        if (quantity <= 0 || quantity > listing.Quantity)
            return new("goods-listing-unavailable");
        long price = (long)Math.Ceiling((decimal)listing.PriceCredits * quantity / listing.Quantity);
        if (expectedPrice.HasValue && expectedPrice.Value != price
            || quantity < listing.Quantity && price >= listing.PriceCredits)
            return new("goods-quote-changed");

        if ((data.EdenCitizens.GetValueOrDefault(character) ?? new EdenCitizen()).Credits < price)
            return new("insufficient-credits");
        if ((data.EdenCitizens.GetValueOrDefault(listing.SellerCharacterId) ?? new EdenCitizen()).Credits
            > long.MaxValue - price)
            return new("credits-overflow");

        string sellerId = listing.SellerCharacterId.ToString("N");
        var ledger = ResourceLedger.Clone(data.ResourceLedger);
        if (!ledger.Balances.TryGetValue(ResourceLedgerState.Key(listing.ItemId, "CHARACTER", sellerId,
                listing.LocationId), out var stock) || !MarketBalanceMatches(stock, item))
            return new("goods-escrow-unavailable");

        string buyerId = character.ToString("N");
        if (ledger.Balances.TryGetValue(ResourceLedgerState.Key(listing.ItemId, "CHARACTER", buyerId,
                listing.LocationId), out var receiving) && !MarketBalanceMatches(receiving, item))
            return new("resource-definition-conflict");

        Guid settlementId = purchaseId is { } cartId
            ? ModuleLedgerRequest(cartId, "MARKET_LOT", listing.Id.ToString("N")) : listing.Id;
        var error = ResourceLedger.Consume(ledger, ModuleLedgerRequest(settlementId, "MARKET_CONSUME", listing.ItemId),
            listing.ItemId, "CHARACTER", sellerId, listing.LocationId, quantity, now, consumeReserved: true)
            ?? ResourceLedger.Credit(ledger, ModuleLedgerRequest(settlementId, "MARKET_CREDIT", listing.ItemId),
                listing.ItemId, item.Category, "CHARACTER", buyerId, listing.LocationId, quantity, item.Unit, now,
                "MARKET_GOODS_PURCHASE");
        if (error is not null)
            return new(error);

        data.ResourceLedger = ledger;
        var buyer = ProductionCitizen(data, character, now);
        var seller = ProductionCitizen(data, listing.SellerCharacterId, now);
        buyer.Credits -= price;
        buyer.Revision++;
        seller.Credits += price;
        seller.Revision++;
        listing = quantity == listing.Quantity
            ? listing with { State = "SOLD", BuyerCharacterId = character }
            : listing with { Quantity = listing.Quantity - quantity, PriceCredits = listing.PriceCredits - price };
        data.ShipProduction.GoodsListings[listing.Id] = listing;
        return new(GoodsListing: listing);
    }

    internal ShipProductionResult CancelMarketGoods(Guid account, Guid character, Guid listingId, Guid requestId,
        DateTimeOffset now) => RunShipCommand(account, character, requestId, "CANCEL_MARKET_GOODS", listingId, now, data =>
        {
            if (!data.ShipProduction.GoodsListings.TryGetValue(listingId, out var listing)
                || listing.SellerAccountId != account || listing.SellerCharacterId != character)
                return new("goods-listing-not-found");
            return CloseGoodsListing(data, listing, "CANCELLED", now);
        });

    private static bool AdvanceGoodsListings(StoreData data, DateTimeOffset now)
    {
        bool changed = false;
        foreach (var listing in data.ShipProduction.GoodsListings.Values
            .Where(x => x.State == "ACTIVE" && x.ExpiresAt <= now).ToArray())
            changed |= CloseGoodsListing(data, listing, "EXPIRED", now).Error is null;
        return changed;
    }

    private static ShipProductionResult CloseGoodsListing(StoreData data, GoodsMarketListing listing,
        string state, DateTimeOffset now)
    {
        if (listing.State != "ACTIVE")
            return new("goods-listing-unavailable");
        var error = ResourceLedger.Release(data.ResourceLedger, ModuleLedgerRequest(listing.Id, "MARKET_RELEASE", listing.ItemId),
            listing.ItemId, "CHARACTER", listing.SellerCharacterId.ToString("N"), listing.LocationId, listing.Quantity, now);
        if (error is not null)
            return new(error);
        listing = listing with { State = state };
        data.ShipProduction.GoodsListings[listing.Id] = listing;
        return new(GoodsListing: listing);
    }

    private static bool MarketBalanceMatches(ResourceBalance balance, ProductionInput item) =>
        balance.Category == item.Category && balance.Unit == item.Unit
        && decimal.Truncate(balance.Quantity) == balance.Quantity && decimal.Truncate(balance.Reserved) == balance.Reserved
        && balance.Reserved >= 0 && balance.Reserved <= balance.Quantity;
}
