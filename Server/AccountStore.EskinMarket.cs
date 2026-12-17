namespace EternalGalaxy.Server;

internal sealed record GoodsMarketListRequest(Guid RequestId, string? ItemId, string? LocationId,
    int Quantity, long PriceCredits);
internal sealed record GoodsMarketListing(Guid Id, Guid SellerAccountId, Guid SellerCharacterId,
    string ItemId, string LocationId, int Quantity, long PriceCredits, DateTimeOffset ExpiresAt,
    string State = "ACTIVE", Guid? BuyerCharacterId = null);

internal sealed record EskinMarketOffer(string Id, string ItemKey, string Source, int Quantity, long PriceCredits,
    string? LocationId, bool CanBuy, bool CanCancel, DateTimeOffset? ExpiresAt = null);
internal sealed record EskinMarketHolding(string Id, string ItemKey, int Quantity, string? LocationId);
internal sealed record EskinMarketSnapshot(DateTimeOffset ServerTime, long Credits, EskinMarketItem[] Items,
    EskinMarketOffer[] Offers, EskinMarketHolding[] Holdings);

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

    private static ShipProductionResult ApplyMarketGoodsPurchase(StoreData data, Guid account, Guid character,
        Guid listingId, DateTimeOffset now)
    {
        if (!data.ShipProduction.GoodsListings.TryGetValue(listingId, out var listing)
            || listing.State != "ACTIVE" || listing.ExpiresAt <= now
            || !EskinMarketCatalog.Goods.TryGetValue(listing.ItemId, out var item))
            return new("goods-listing-unavailable");
        if (listing.SellerAccountId == account)
            return new("goods-self-purchase");

        if ((data.EdenCitizens.GetValueOrDefault(character) ?? new EdenCitizen()).Credits < listing.PriceCredits)
            return new("insufficient-credits");
        if ((data.EdenCitizens.GetValueOrDefault(listing.SellerCharacterId) ?? new EdenCitizen()).Credits
            > long.MaxValue - listing.PriceCredits)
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

        var error = ResourceLedger.Consume(ledger, ModuleLedgerRequest(listing.Id, "MARKET_CONSUME", listing.ItemId),
            listing.ItemId, "CHARACTER", sellerId, listing.LocationId, listing.Quantity, now, consumeReserved: true)
            ?? ResourceLedger.Credit(ledger, ModuleLedgerRequest(listing.Id, "MARKET_CREDIT", listing.ItemId),
                listing.ItemId, item.Category, "CHARACTER", buyerId, listing.LocationId, listing.Quantity, item.Unit, now,
                "MARKET_GOODS_PURCHASE");
        if (error is not null)
            return new(error);

        data.ResourceLedger = ledger;
        var buyer = ProductionCitizen(data, character, now);
        var seller = ProductionCitizen(data, listing.SellerCharacterId, now);
        buyer.Credits -= listing.PriceCredits;
        buyer.Revision++;
        seller.Credits += listing.PriceCredits;
        seller.Revision++;
        listing = listing with { State = "SOLD", BuyerCharacterId = character };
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
