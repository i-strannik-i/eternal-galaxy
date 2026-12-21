using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using EternalGalaxy.Server;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace EternalGalaxy.Server.Tests;

public sealed class EskinMarketTests : IDisposable
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private readonly string path = Path.Combine(Path.GetTempPath(), $"eg-eskin-market-{Guid.NewGuid():N}.json");
    private readonly DateTimeOffset now = DateTimeOffset.UtcNow;
    private const string Item = "MODULE_SHIELD_S";
    private const string Warehouse = MeridianLogistics.StationCargoTerminal;

    [Fact]
    public async Task MarketGroupsCatalogAndSettlesEquipmentAndBlueprintsOverHttp()
    {
        var store = new AccountStore(path, null);
        var seller = Pilot(store, "Market Seller");
        var buyer = Pilot(store, "Market Buyer");
        var competitor = Pilot(store, "Market Visitor");
        Supply(seller.Character, 3);
        Supply(seller.Character, 12, "ORE_IRON", ResourceCategory.Ore, "PU");

        var grant = store.GrantBlueprintFromTrustedSystem(seller.Account, seller.Character,
            new(Guid.NewGuid(), "BP_INDUSTRIAL_KERN", "1", null, new("CONTRACT", "test", "market-kern")), now);
        var blueprint = Assert.IsType<BlueprintInstance>(grant.Blueprint);

        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("Storage:Path", path);
            builder.UseSetting("ShipProduction:Offers:0:OfferId", "NPC_SHIELD");
            builder.UseSetting("ShipProduction:Offers:0:BlueprintId", "BP_MODULE_SHIELD_S");
            builder.UseSetting("ShipProduction:Offers:0:Version", "0.1");
            builder.UseSetting("ShipProduction:Offers:0:InitialStock", "1");
            builder.UseSetting("ShipProduction:Offers:0:PriceCredits", "2");
        });
        using var sell = Connect(factory, seller.Token);
        using var buy = Connect(factory, buyer.Token);
        using var compete = Connect(factory, competitor.Token);
        using var anonymous = factory.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        string sellerRoute = $"/characters/{seller.Character}";
        string buyerRoute = $"/characters/{buyer.Character}";
        string competitorRoute = $"/characters/{competitor.Character}";

        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(sellerRoute + "/market")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await buy.GetAsync(sellerRoute + "/market")).StatusCode);
        var initial = await Snapshot(sell, sellerRoute);
        Assert.Contains(initial.Items, item => item.Key == Item && item.Category == "Защита" && item.Subcategory == "Щиты");
        Assert.Contains(initial.Items, item => item.Key == "ORE_IRON" && item.Kind == "materials" && item.Subcategory == "Руды");
        Assert.Contains(initial.Items, item => item.Key == "BP_INDUSTRIAL_KERN@1" && item.Category == "Корабли");
        Assert.Contains(initial.Holdings, holding => holding.ItemKey == Item && holding.Quantity == 3);
        Assert.Contains(initial.Holdings, holding => holding.ItemKey == "ORE_IRON" && holding.Quantity == 12);
        Assert.Contains(initial.Holdings, holding => holding.Id == blueprint.BlueprintInstanceId.ToString("D"));
        Assert.Contains(initial.Offers, offer => offer.Id == "NPC_SHIELD" && offer.CanBuy);

        string goods = "/market/goods/listings";
        var list = new GoodsMarketListRequest(Guid.NewGuid(), Item, Warehouse, 2, 9);
        var publication = await Execute(sell, sellerRoute + goods, list);
        var lot = Assert.IsType<GoodsMarketListing>(publication.GoodsListing);
        Assert.Equal(lot.Id, (await Execute(sell, sellerRoute + goods, list)).GoodsListing!.Id);
        Assert.Equal(1, Assert.Single((await Snapshot(sell, sellerRoute)).Holdings, holding => holding.ItemKey == Item).Quantity);
        var ownOffer = Assert.Single((await Snapshot(sell, sellerRoute)).Offers, offer => offer.Id == lot.Id.ToString("D"));
        Assert.True(ownOffer.CanCancel);
        Assert.False(ownOffer.CanBuy);
        Assert.True(Assert.Single((await Snapshot(buy, buyerRoute)).Offers, offer => offer.Id == lot.Id.ToString("D")).CanBuy);

        string purchase = $"{goods}/{lot.Id}/purchase";
        var buyRequest = new ShipProductionRequestId(Guid.NewGuid());
        var competingRequest = new ShipProductionRequestId(Guid.NewGuid());
        var outcomes = await Task.WhenAll(buy.PostAsJsonAsync(buyerRoute + purchase, buyRequest),
            compete.PostAsJsonAsync(competitorRoute + purchase, competingRequest));
        Assert.Single(outcomes, response => response.StatusCode == HttpStatusCode.OK);
        Assert.Single(outcomes, response => response.StatusCode == HttpStatusCode.Conflict);

        bool buyerWon = outcomes[0].IsSuccessStatusCode;
        var winner = buyerWon ? buy : compete;
        string winnerRoute = buyerWon ? buyerRoute : competitorRoute;
        Assert.Equal("SOLD", (await Execute(winner, winnerRoute + purchase,
            buyerWon ? buyRequest : competingRequest)).GoodsListing!.State);
        var after = await Snapshot(winner, winnerRoute);
        Assert.Equal(11, after.Credits);
        Assert.Equal(2, Assert.Single(after.Holdings, holding => holding.ItemKey == Item).Quantity);
        Assert.DoesNotContain(after.Offers, offer => offer.Id == lot.Id.ToString("D"));
        Assert.Equal(29, (await Snapshot(sell, sellerRoute)).Credits);

        var order = await Execute(sell, sellerRoute + "/ship-production/listings",
            new BlueprintListRequest(Guid.NewGuid(), blueprint.BlueprintInstanceId, 5, now.AddDays(1)));
        Assert.Contains((await Snapshot(winner, winnerRoute)).Offers, offer =>
            offer.Id == order.Listing!.ListingId.ToString("D") && offer.Source == "PLAYER_BLUEPRINT");
        await Execute(winner, winnerRoute + $"/ship-production/listings/{order.Listing!.ListingId}/purchase",
            new BlueprintBuyRequest(Guid.NewGuid()));
        Assert.Contains((await Snapshot(winner, winnerRoute)).Holdings,
            item => item.ItemKey == "BP_INDUSTRIAL_KERN@1");

        const string marketPurchase = "/ship-production/offers/purchase";
        await Execute(winner, winnerRoute + marketPurchase, new BlueprintPurchaseRequest(Guid.NewGuid(), "NPC_SHIELD"));
        Assert.DoesNotContain((await Snapshot(winner, winnerRoute)).Offers, offer => offer.Id == "NPC_SHIELD");
        var final = Read();
        Assert.Null(ResourceLedger.ValidateInvariants(final.ResourceLedger));
        Assert.Equal(0, final.ResourceLedgerMigrationVersion);
    }

    [Fact]
    public void EquipmentReservationSurvivesRestartAndIsReleasedOnCancelOrExpiry()
    {
        var store = new AccountStore(path, null);
        var seller = Pilot(store, "Market Owner");
        var buyer = Pilot(store, "Market Stranger");
        Supply(seller.Character, 2);
        var request = new GoodsMarketListRequest(Guid.NewGuid(), Item, Warehouse, 2, 25);
        var listing = Assert.IsType<GoodsMarketListing>(store.ListMarketGoods(seller.Account, seller.Character, request, now).GoodsListing);
        store = new AccountStore(path, null);
        Assert.Equal("insufficient-resource", store.ListMarketGoods(seller.Account, seller.Character,
            request with { RequestId = Guid.NewGuid() }, now).Error);
        Assert.Equal("insufficient-credits", store.BuyMarketGoods(buyer.Account, buyer.Character, listing.Id,
            Guid.NewGuid(), now).Error);
        Assert.Equal("goods-self-purchase", store.BuyMarketGoods(seller.Account, seller.Character, listing.Id,
            Guid.NewGuid(), now).Error);
        Assert.Equal("goods-listing-not-found", store.CancelMarketGoods(buyer.Account, buyer.Character,
            listing.Id, Guid.NewGuid(), now).Error);
        Guid cancel = Guid.NewGuid();
        Assert.Equal("CANCELLED", store.CancelMarketGoods(seller.Account, seller.Character, listing.Id, cancel, now).GoodsListing!.State);
        Assert.Equal("CANCELLED", store.CancelMarketGoods(seller.Account, seller.Character, listing.Id, cancel, now).GoodsListing!.State);
        Assert.Equal(2, Available(seller.Character));

        var expiring = Assert.IsType<GoodsMarketListing>(store.ListMarketGoods(seller.Account, seller.Character,
            request with { RequestId = Guid.NewGuid() }, now).GoodsListing);
        store = new AccountStore(path, null);
        store.AdvanceShipProduction(expiring.ExpiresAt);
        store.AdvanceShipProduction(expiring.ExpiresAt);
        Assert.Equal("EXPIRED", Read().ShipProduction.GoodsListings[expiring.Id].State);
        Assert.Equal(2, Available(seller.Character));
        Assert.Null(ResourceLedger.ValidateInvariants(Read().ResourceLedger));
    }

    [Fact]
    public void CartPurchasesExactUnitsAndRollsBackWhenAnyQuoteChanges()
    {
        var store = new AccountStore(path, null);
        var seller = Pilot(store, "Cart Seller");
        var buyer = Pilot(store, "Cart Buyer");
        Supply(seller.Character, 5);
        var first = store.ListMarketGoods(seller.Account, seller.Character,
            new(Guid.NewGuid(), Item, Warehouse, 3, 10), now).GoodsListing!;
        var second = store.ListMarketGoods(seller.Account, seller.Character,
            new(Guid.NewGuid(), Item, Warehouse, 2, 8), now).GoodsListing!;
        var stale = new GoodsMarketPurchaseRequest(Guid.NewGuid(),
            [new(first.Id, 1, 4), new(second.Id, 1, 3)]);
        Assert.Equal("goods-quote-changed", store.BuyMarketGoodsCart(buyer.Account, buyer.Character, stale, now).Error);
        Assert.Equal(0, Available(buyer.Character));
        Assert.Equal(3, Read().ShipProduction.GoodsListings[first.Id].Quantity);
        Assert.Equal(20, store.GetEskinMarket(buyer.Account, buyer.Character, now)!.Credits);

        var valid = new GoodsMarketPurchaseRequest(Guid.NewGuid(),
            [new(first.Id, 1, 4), new(second.Id, 2, 8)]);
        var receipt = store.BuyMarketGoodsCart(buyer.Account, buyer.Character, valid, now);
        Assert.Null(receipt.Error);
        store = new AccountStore(path, null);
        Assert.Equal(receipt, store.BuyMarketGoodsCart(buyer.Account, buyer.Character, valid, now));
        Assert.Equal(3, Available(buyer.Character));
        Assert.Equal(8, store.GetEskinMarket(buyer.Account, buyer.Character, now)!.Credits);
        var state = Read();
        Assert.Equal(2, state.ShipProduction.GoodsListings[first.Id].Quantity);
        Assert.Equal(6, state.ShipProduction.GoodsListings[first.Id].PriceCredits);
        Assert.Equal("SOLD", state.ShipProduction.GoodsListings[second.Id].State);
        Assert.Null(ResourceLedger.ValidateInvariants(state.ResourceLedger));
    }

    [Theory]
    [InlineData("BP_TRANSPORTER_ORE")]
    [InlineData("BP_TRANSPORTER_GAS")]
    public void MarketPublishesExistingLegacyTransporterOnlyWhenOwnedOrListed(string legacyId)
    {
        var store = new AccountStore(path, null);
        var seller = Pilot(store, "Legacy Seller");
        var buyer = Pilot(store, "Legacy Buyer");
        string key = EskinMarketCatalog.BlueprintKey(legacyId, "0.2");
        var empty = store.GetEskinMarket(buyer.Account, buyer.Character, now)!;
        Assert.Single(empty.Items, x => x.Key == "BP_TRANSPORTER_GENERAL@0.2");
        Assert.DoesNotContain(empty.Items, x => x.Key == key);

        var snapshot = Read();
        Guid blueprintId = Guid.NewGuid();
        snapshot.ShipProduction.Blueprints.Add(blueprintId, new BlueprintInstance(blueprintId, legacyId, "0.2",
            "CHARACTER", seller.Character, new("CONTRACT", "legacy", "audit"), now, 1, "AVAILABLE"));
        AccountStore.WriteSnapshot(path, snapshot, overwrite: true);
        var owned = store.GetEskinMarket(seller.Account, seller.Character, now)!;
        Assert.Equal("Выпускает универсальный корпус.", Assert.Single(owned.Items, x => x.Key == key).Note);
        Assert.Contains(owned.Holdings, x => x.ItemKey == key);

        var order = Assert.IsType<BlueprintListing>(store.ListBlueprintForSale(seller.Account, seller.Character,
            new(Guid.NewGuid(), blueprintId, 5, now.AddDays(1)), now).Listing);
        var available = store.GetEskinMarket(buyer.Account, buyer.Character, now)!;
        Assert.Contains(available.Items, x => x.Key == key);
        Assert.Contains(available.Offers, x => x.ItemKey == key && x.CanBuy);

        var purchase = new BlueprintBuyRequest(Guid.NewGuid());
        var bought = store.BuyBlueprintListing(buyer.Account, buyer.Character, order.ListingId, purchase, now);
        Assert.Equal(blueprintId, bought.Blueprint!.BlueprintInstanceId);
        Assert.Equal(legacyId, bought.Blueprint.BlueprintId);

        store = new AccountStore(path, null);
        Assert.Equal(blueprintId, store.BuyBlueprintListing(buyer.Account, buyer.Character, order.ListingId, purchase,
            now.AddMinutes(1)).Blueprint!.BlueprintInstanceId);
        Assert.Equal(15, store.GetEskinMarket(buyer.Account, buyer.Character, now)!.Credits);
        Assert.DoesNotContain(store.GetEskinMarket(seller.Account, seller.Character, now)!.Items, x => x.Key == key);
    }

    private (Guid Account, Guid Character, string Token) Pilot(AccountStore store, string name)
    {
        var session = Assert.IsType<AlphaSession>(store.RegisterAlpha(new(name, Tokens.Create()), now).Session);
        Guid account = store.Authenticate(session.Token, now)!.Value;
        var character = Assert.IsType<Character>(store.Create(account, new(name, false, 0, 0, 0)).Result);
        return (account, character.Id, session.Token);
    }

    private static HttpClient Connect(WebApplicationFactory<Program> factory, string token)
    {
        var client = factory.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private static async Task<EskinMarketSnapshot> Snapshot(HttpClient client, string path) =>
        Assert.IsType<EskinMarketSnapshot>(await client.GetFromJsonAsync<EskinMarketSnapshot>(path + "/market"));

    private static async Task<ShipProductionResult> Execute<T>(HttpClient client, string path, T request)
    {
        using var response = await client.PostAsJsonAsync(path, request);
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        return Assert.IsType<ShipProductionResult>(await response.Content.ReadFromJsonAsync<ShipProductionResult>());
    }

    private AccountStore.StoreData Read() => JsonSerializer.Deserialize<AccountStore.StoreData>(File.ReadAllText(path), Json)!;

    private decimal Available(Guid owner) =>
        ResourceLedger.Available(Read().ResourceLedger, Item, "CHARACTER", owner.ToString("N"), Warehouse);

    private void Supply(Guid character, int quantity, string item = Item, ResourceCategory category = ResourceCategory.Module,
        string unit = "EA")
    {
        var data = Read();
        Assert.Null(ResourceLedger.Credit(data.ResourceLedger, Guid.NewGuid(), item, category,
            "CHARACTER", character.ToString("N"), Warehouse, quantity, unit, now));
        AccountStore.WriteSnapshot(path, data, overwrite: true);
    }

    public void Dispose()
    {
        File.Delete(path);
    }
}
