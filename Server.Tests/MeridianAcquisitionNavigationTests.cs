using EternalGalaxy.Server;
using Xunit;

namespace EternalGalaxy.Server.Tests;

public sealed class MeridianAcquisitionNavigationTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 14, 12, 0, 0, TimeSpan.Zero);

    private static (string Path, AccountStore Store, Guid Account, Character Character) CreateStore()
    {
        string path = Path.Combine(Path.GetTempPath(), $"meridian-acquisition-navigation-{Guid.NewGuid():N}.json");
        var store = new AccountStore(path, null);
        Guid account = Guid.NewGuid();
        Character character = store.Create(account,
            new CharacterDraft($"Pilot{Random.Shared.Next(100000, 999999)}", false, 0, 0, 0)).Result!;
        return (path, store, account, character);
    }

    private static MeridianAcquisitionNavigationOptions Options(int stock = 1, long price = 10, int travelTicks = 2) => new()
    {
        ShipyardOffers =
        [
            new MeridianShipyardOfferOptions
            {
                OfferId = "STARTER_FIGHTER", ClassId = "FIGHTER",
                PriceCredits = price, InitialStock = stock, DeliveryLocationId = "NEW_EDEN_ORBIT"
            }
        ],
        NavigationRoutes =
        [
            new MeridianNavigationRouteOptions
            {
                RouteId = "NEW_EDEN_TO_MERIDIAN", FromLocationId = "NEW_EDEN_ORBIT",
                ToLocationId = "MERIDIAN", TravelTicks = travelTicks
            }
        ]
    };

    [Fact]
    public void ShipyardPurchaseDebitsCreditsRegistersShipAndIsIdempotentAcrossRestart()
    {
        var fixture = CreateStore();
        try
        {
            fixture.Store.InitializeMeridianAcquisitionNavigation(Options());
            var request = new MeridianShipyardPurchaseRequest(
                Guid.Parse("a4c8f72e-13d5-4e8d-a6d2-8b5d7c9e0101"), "STARTER_FIGHTER");

            var purchased = fixture.Store.PurchaseMeridianShip(
                fixture.Account, fixture.Character.Id, request, Now);
            Assert.Null(purchased.Error);
            Assert.Equal(10, purchased.Purchase!.RemainingCredits);
            Assert.Equal("FIGHTER", purchased.Purchase.Ship.ClassId);
            Assert.Equal("NEW_EDEN_ORBIT", purchased.Purchase.Ship.LocationId);
            Assert.Single(fixture.Store.ListMeridianShips(fixture.Account, fixture.Character.Id));

            var duplicate = fixture.Store.PurchaseMeridianShip(
                fixture.Account, fixture.Character.Id, request, Now.AddMinutes(1));
            Assert.Null(duplicate.Error);
            Assert.Equal(purchased.Purchase.ShipId, duplicate.Purchase!.ShipId);
            Assert.Equal(10, duplicate.Purchase.RemainingCredits);

            var restarted = new AccountStore(fixture.Path, null);
            restarted.InitializeMeridianAcquisitionNavigation(Options());
            Assert.Single(restarted.ListMeridianShips(fixture.Account, fixture.Character.Id));
            Assert.Equal(0, restarted.GetMeridianShipyardOffers(fixture.Account, fixture.Character.Id)
                .Offers!.Single().RemainingStock);
        }
        finally { if (File.Exists(fixture.Path)) File.Delete(fixture.Path); }
    }

    [Fact]
    public void ShipyardRejectsInsufficientCreditsAndOutOfStockWithoutCreatingShips()
    {
        var fixture = CreateStore();
        try
        {
            fixture.Store.InitializeMeridianAcquisitionNavigation(Options(stock: 0));
            var request = new MeridianShipyardPurchaseRequest(Guid.NewGuid(), "STARTER_FIGHTER");
            var result = fixture.Store.PurchaseMeridianShip(fixture.Account, fixture.Character.Id, request, Now);
            Assert.Equal("shipyard-out-of-stock", result.Error);
            Assert.Empty(fixture.Store.ListMeridianShips(fixture.Account, fixture.Character.Id));

            var expensive = Options(stock: 1, price: 100);
            expensive.ShipyardOffers[0].OfferId = "EXPENSIVE_FIGHTER";
            fixture.Store.InitializeMeridianAcquisitionNavigation(expensive);
            result = fixture.Store.PurchaseMeridianShip(fixture.Account, fixture.Character.Id,
                new MeridianShipyardPurchaseRequest(Guid.NewGuid(), "EXPENSIVE_FIGHTER"), Now);
            Assert.Equal("insufficient-credits", result.Error);
            Assert.Empty(fixture.Store.ListMeridianShips(fixture.Account, fixture.Character.Id));
        }
        finally { if (File.Exists(fixture.Path)) File.Delete(fixture.Path); }
    }

    [Fact]
    public void ShipyardPurchaseCannotBeReadOrMadeForAnotherCharacter()
    {
        var fixture = CreateStore();
        try
        {
            fixture.Store.InitializeMeridianAcquisitionNavigation(Options());
            var result = fixture.Store.PurchaseMeridianShip(Guid.NewGuid(), fixture.Character.Id,
                new MeridianShipyardPurchaseRequest(Guid.NewGuid(), "STARTER_FIGHTER"), Now);
            Assert.Equal("character-not-found", result.Error);
            Assert.Null(fixture.Store.GetMeridianShipyardOffers(Guid.NewGuid(), fixture.Character.Id).Offers);
        }
        finally { if (File.Exists(fixture.Path)) File.Delete(fixture.Path); }
    }

    [Fact]
    public void NavigationUsesConfiguredRouteAndAdvancesPersistentlyToDestination()
    {
        var fixture = CreateStore();
        try
        {
            fixture.Store.InitializeMeridianAcquisitionNavigation(Options(travelTicks: 2));
            var purchase = fixture.Store.PurchaseMeridianShip(fixture.Account, fixture.Character.Id,
                new MeridianShipyardPurchaseRequest(Guid.NewGuid(), "STARTER_FIGHTER"), Now).Purchase!;
            Guid requestId = Guid.Parse("b5d9f82f-24e6-4f9e-b7e3-9c6e8d0f0202");
            var navigation = fixture.Store.RequestMeridianNavigation(fixture.Account, fixture.Character.Id,
                purchase.ShipId, new MeridianNavigationRequest(requestId, "MERIDIAN"), Now.AddSeconds(1));

            Assert.Null(navigation.Error);
            Assert.Equal("IN_TRANSIT", navigation.Order!.Status);
            var repeated = fixture.Store.RequestMeridianNavigation(fixture.Account, fixture.Character.Id,
                purchase.ShipId, new MeridianNavigationRequest(requestId, "MERIDIAN"), Now.AddSeconds(1));
            Assert.Equal(navigation.Order.Id, repeated.Order!.Id);
            var blockedMove = fixture.Store.UpdateMeridianShipFromTrustedSystem(
                purchase.ShipId, "OTHER_LOCATION", "SPACE", "OPERATIONAL", Now.AddSeconds(1));
            Assert.Equal("ship-in-navigation", blockedMove.Error);
            Assert.Equal("TRANSIT", fixture.Store.GetMeridianShip(
                fixture.Account, fixture.Character.Id, purchase.ShipId)!.LocationKind);

            fixture.Store.AdvanceWorld(Now.AddSeconds(2));
            var halfway = fixture.Store.GetMeridianNavigation(
                fixture.Account, fixture.Character.Id, purchase.ShipId).Order!;
            Assert.Equal("IN_TRANSIT", halfway.Status);
            Assert.Equal(1, halfway.RemainingTicks);

            var restarted = new AccountStore(fixture.Path, null);
            restarted.InitializeMeridianAcquisitionNavigation(new());
            restarted.AdvanceWorld(Now.AddSeconds(3));
            var arrived = restarted.GetMeridianNavigation(
                fixture.Account, fixture.Character.Id, purchase.ShipId).Order!;
            var ship = restarted.GetMeridianShip(fixture.Account, fixture.Character.Id, purchase.ShipId)!;
            Assert.Equal("ARRIVED", arrived.Status);
            Assert.Equal("MERIDIAN", ship.LocationId);
            Assert.Equal("SPACE", ship.LocationKind);
        }
        finally { if (File.Exists(fixture.Path)) File.Delete(fixture.Path); }
    }

    [Fact]
    public void NavigationRejectsUnknownRoutesDuplicateActiveOrdersAndNonOwners()
    {
        var fixture = CreateStore();
        try
        {
            fixture.Store.InitializeMeridianAcquisitionNavigation(Options());
            var purchase = fixture.Store.PurchaseMeridianShip(fixture.Account, fixture.Character.Id,
                new MeridianShipyardPurchaseRequest(Guid.NewGuid(), "STARTER_FIGHTER"), Now).Purchase!;
            var request = new MeridianNavigationRequest(Guid.NewGuid(), "UNCONFIGURED_DESTINATION");
            var noRoute = fixture.Store.RequestMeridianNavigation(
                fixture.Account, fixture.Character.Id, purchase.ShipId, request, Now.AddSeconds(1));
            Assert.Equal("no-navigation-route", noRoute.Error);

            request = new MeridianNavigationRequest(Guid.NewGuid(), "MERIDIAN");
            var started = fixture.Store.RequestMeridianNavigation(
                fixture.Account, fixture.Character.Id, purchase.ShipId, request, Now.AddSeconds(2));
            Assert.Null(started.Error);
            var duplicate = fixture.Store.RequestMeridianNavigation(
                fixture.Account, fixture.Character.Id, purchase.ShipId,
                new MeridianNavigationRequest(Guid.NewGuid(), "MERIDIAN"), Now.AddSeconds(3));
            Assert.Equal("ship-already-in-navigation", duplicate.Error);
            Assert.Equal("ship-already-in-navigation", fixture.Store.RequestMeridianNavigation(
                fixture.Account, fixture.Character.Id, purchase.ShipId,
                new MeridianNavigationRequest(Guid.NewGuid(), "MERIDIAN"), Now.AddSeconds(4)).Error);

            var otherOwner = fixture.Store.RequestMeridianNavigation(Guid.NewGuid(), fixture.Character.Id,
                purchase.ShipId, new MeridianNavigationRequest(Guid.NewGuid(), "MERIDIAN"), Now.AddSeconds(3));
            Assert.Equal("character-not-found", otherOwner.Error);
        }
        finally { if (File.Exists(fixture.Path)) File.Delete(fixture.Path); }
    }

    [Fact]
    public void NavigationConfigurationRejectsInvalidTravelTicks()
    {
        var fixture = CreateStore();
        try
        {
            var options = Options(travelTicks: 0);
            Assert.Throws<InvalidOperationException>(() =>
                fixture.Store.InitializeMeridianAcquisitionNavigation(options));
        }
        finally { if (File.Exists(fixture.Path)) File.Delete(fixture.Path); }
    }
}
