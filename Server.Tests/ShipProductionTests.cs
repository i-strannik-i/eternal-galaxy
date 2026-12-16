using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using EternalGalaxy.Server;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace EternalGalaxy.Server.Tests;

public sealed class ShipProductionTests : IDisposable
{
    private static readonly DateTimeOffset Now = new(2026, 12, 14, 9, 0, 0, TimeSpan.Zero);
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private static readonly ProductionBlueprint Kern = ShipProductionCatalog.Find("BP_INDUSTRIAL_KERN", "1")!;
    private static readonly ProductionBlueprint Freighter = ShipProductionCatalog.Find("BP_TRANSPORTER_GENERAL", "0.2")!;
    private readonly string path = Path.Combine(Path.GetTempPath(), $"eg-production-{Guid.NewGuid():N}.json");
    private readonly Guid pilotAccount = Guid.NewGuid();
    private readonly Guid buyerAccount = Guid.NewGuid();
    private readonly Guid rivalAccount = Guid.NewGuid();
    private readonly Guid pilot;
    private readonly Guid buyer;
    private readonly Guid rival;
    private bool failWrite;

    public ShipProductionTests()
    {
        var store = new AccountStore(path, null);
        pilot = CreatePilot(store, pilotAccount, "Builder");
        buyer = CreatePilot(store, buyerAccount, "Buyer");
        rival = CreatePilot(store, rivalAccount, "Rival");
    }

    [Fact]
    public void KernChecksEntireBomCancelsRestartsConsumesAtStartAndRegistersOnce()
    {
        var store = Open();
        var purchase = new BlueprintPurchaseRequest(Guid.NewGuid(), "kern");
        var receipt = store.PurchaseNpcBlueprint(pilotAccount, pilot, purchase, Now);
        var blueprint = Assert.IsType<BlueprintInstance>(receipt.Blueprint);
        Assert.Equal(17, receipt.Trade!.RemainingCredits);

        var missing = Kern.Inputs[^1];
        Supply(Kern, pilot, omit: missing.ItemId, surplus: 1);
        Credit("LEGACY_ALLOY_MIX", ResourceCategory.Legacy, "EA", 500, pilot, InputLocation(Kern));
        Credit(missing.ItemId, missing.Category, missing.Unit, missing.Quantity, pilot, "ANOTHER_WAREHOUSE");
        var request = new BuildOrderRequest(Guid.NewGuid(), blueprint.BlueprintInstanceId, Kern.SiteId);
        long ledgerRevision = Read().ResourceLedger.Revision;
        var rejected = store.RequestShipBuild(pilotAccount, pilot, request, Now);
        Assert.Equal("production-inputs-missing", rejected.Error);
        Assert.Equal(missing, Assert.Single(rejected.Shortfalls!).Input);
        Assert.Equal(ledgerRevision, Read().ResourceLedger.Revision);
        Assert.Empty(Read().ShipProduction.Orders);

        Credit(missing.ItemId, missing.Category, missing.Unit, missing.Quantity + 1, pilot, InputLocation(Kern));
        store = Open();
        Assert.Equal(rejected.Error, store.RequestShipBuild(pilotAccount, pilot, request, Now.AddSeconds(1)).Error);
        var first = store.RequestShipBuild(pilotAccount, pilot, request with { RequestId = Guid.NewGuid() }, Now).Order!;
        Assert.Equal("MATERIALS_RESERVED", first.State);
        AssertInputs(Kern, pilot, 1, reserved: true, consumed: false);
        var cancelled = Open().CancelShipBuild(pilotAccount, pilot, first.BuildOrderId, Guid.NewGuid(), Now).Order!;
        Assert.Equal("CANCELLED", cancelled.State);
        var returned = Assert.Single(Open().GetBlueprints(pilotAccount, pilot, null)!);
        Assert.Equal(blueprint.BlueprintInstanceId, returned.BlueprintInstanceId);
        Assert.Equal("AVAILABLE", returned.State);
        AssertInputs(Kern, pilot, 1, reserved: false, consumed: false);

        var finalRequest = request with { RequestId = Guid.NewGuid() };
        var order = Open().RequestShipBuild(pilotAccount, pilot, finalRequest, Now).Order!;
        AssertPhase(order, "QUEUED", 1);
        AssertPhase(order, "IN_PROGRESS", 2);
        AssertInputs(Kern, pilot, 1, reserved: false, consumed: true);
        Assert.Equal("CONSUMED", Read().ShipProduction.Blueprints[blueprint.BlueprintInstanceId].State);
        Assert.Equal("build-already-started",
            Open().CancelShipBuild(pilotAccount, pilot, order.BuildOrderId, Guid.NewGuid(), Now.AddSeconds(2)).Error);
        Assert.Equal("blueprint-unavailable", Open().RequestShipBuild(pilotAccount, pilot,
            finalRequest with { RequestId = Guid.NewGuid() }, Now.AddSeconds(2)).Error);
        Assert.Equal("MATERIALS_RESERVED",
            Open().RequestShipBuild(pilotAccount, pilot, finalRequest, Now.AddSeconds(2)).Order!.State);
        Assert.Equal(blueprint, Open().PurchaseNpcBlueprint(pilotAccount, pilot, purchase, Now.AddSeconds(2)).Blueprint);

        AssertPhase(order, "IN_PROGRESS", 6);
        Assert.Equal(0, Read().ShipProduction.Orders[order.BuildOrderId].CompletedTicks);
        AssertPhase(order, "IN_PROGRESS", 7);
        AssertPhase(order, "IN_PROGRESS", 7);
        Assert.Equal(1, Read().ShipProduction.Orders[order.BuildOrderId].CompletedTicks);
        AssertPhase(order, "READY", 12);
        Assert.Empty(Read().MeridianShips.Ships);
        AssertPhase(order, "REGISTERED", 13);

        var finishId = Guid.NewGuid();
        var finished = Open().RegisterBuildFromTrustedSystem(pilotAccount, pilot, order.BuildOrderId,
            finishId, Now.AddSeconds(14)).Order!;
        Assert.Equal(finished.ShipId, Open().RegisterBuildFromTrustedSystem(pilotAccount, pilot,
            order.BuildOrderId, finishId, Now.AddSeconds(15)).Order!.ShipId);
        Assert.Equal(new[] { "REQUESTED", "VALIDATING", "MATERIALS_RESERVED", "QUEUED", "IN_PROGRESS", "READY", "REGISTERED" },
            finished.History.Select(x => x.State));
        AssertPhase(order, "REGISTERED", 20);
        var ship = Assert.Single(Open().ListMeridianShips(pilotAccount, pilot));
        Assert.Equal(finished.ShipId, ship.Id);
        Assert.Equal("INDUSTRIAL_KERN", ship.VariantId);
        Assert.Equal("INDUSTRIAL", ship.ClassId);
        Assert.Equal(new MeridianShipDimensions(360, 180, 90), ship.HullEnvelope);
        Assert.Equal(("new-eden-arrivals", "SURFACE"), (ship.LocationId, ship.LocationKind));
        Assert.Equal(order.BuildOrderId, ship.ProductionOrderId);
        Assert.Equal(500m, ResourceLedger.Available(Read().ResourceLedger, "LEGACY_ALLOY_MIX",
            "CHARACTER", pilot.ToString("N"), InputLocation(Kern)));
        AssertInputs(Kern, pilot, 1, reserved: false, consumed: true);
        Assert.Equal(0, Read().ResourceLedgerMigrationVersion);
    }

    [Fact]
    public void MeridianBuildRequiresItsSiteAndKeepsVariantAcrossRestart()
    {
        var blueprint = Grant(Freighter);
        var missing = Freighter.Inputs[^1];
        Supply(Freighter, pilot, omit: missing.ItemId);
        var request = new BuildOrderRequest(Guid.NewGuid(), blueprint.BlueprintInstanceId, Kern.SiteId);
        Assert.Equal("wrong-production-site", Open().RequestShipBuild(pilotAccount, pilot, request, Now).Error);
        request = request with { RequestId = Guid.NewGuid(), SiteId = Freighter.SiteId };
        var incomplete = Open().RequestShipBuild(pilotAccount, pilot, request, Now);
        Assert.Equal("production-inputs-missing", incomplete.Error);
        Assert.Equal(missing, Assert.Single(incomplete.Shortfalls!).Input);
        Assert.All(Read().ResourceLedger.Balances.Values, balance => Assert.Equal(0m, balance.Reserved));

        Credit(missing.ItemId, missing.Category, missing.Unit, missing.Quantity, pilot, InputLocation(Freighter));
        var reserved = Open().RequestShipBuild(pilotAccount, pilot, request with { RequestId = Guid.NewGuid() }, Now).Order!;
        var cancelled = Open().CancelShipBuild(pilotAccount, pilot, reserved.BuildOrderId, Guid.NewGuid(), Now).Order!;
        Assert.Equal("CANCELLED", cancelled.State);
        Assert.Equal(blueprint.BlueprintInstanceId, Assert.Single(Open().GetBlueprints(pilotAccount, pilot, null)!).BlueprintInstanceId);
        AssertInputs(Freighter, pilot, 0, reserved: false, consumed: false);

        var order = Open().RequestShipBuild(pilotAccount, pilot, request with { RequestId = Guid.NewGuid() }, Now).Order!;
        AssertPhase(order, "QUEUED", 1);
        AssertPhase(order, "IN_PROGRESS", 2);
        AssertPhase(order, "IN_PROGRESS", 7);
        AssertPhase(order, "READY", 12);
        AssertPhase(order, "REGISTERED", 13);
        var ship = Assert.Single(Open().ListMeridianShips(pilotAccount, pilot));
        Assert.Equal(("TRANSPORTER", "TRANSPORTER_GENERAL", "MERIDIAN_ORBIT_TEST", "SPACE"),
            (ship.ClassId, ship.VariantId, ship.LocationId, ship.LocationKind));
        AssertInputs(Freighter, pilot, 0, reserved: false, consumed: true);
    }

    [Theory]
    [InlineData("BP_TRANSPORTER_ORE")]
    [InlineData("BP_TRANSPORTER_GAS")]
    public void PersistedSpecialisedTransporterBlueprintBuildsTheUniversalHull(string legacyBlueprintId)
    {
        var data = Read();
        var legacy = new BlueprintInstance(Guid.NewGuid(), legacyBlueprintId, "0.2",
            "CHARACTER", pilot, new("CONTRACT", "legacy-import", legacyBlueprintId), Now, 1, "AVAILABLE");
        data.ShipProduction.Blueprints.Add(legacy.BlueprintInstanceId, legacy);
        AccountStore.WriteSnapshot(path, data, overwrite: true);
        Supply(Freighter, pilot);

        var result = Open().RequestShipBuild(pilotAccount, pilot,
            new(Guid.NewGuid(), legacy.BlueprintInstanceId, Freighter.SiteId), Now);

        Assert.Null(result.Error);
        Assert.Equal(legacyBlueprintId, result.Order!.BlueprintId);
        Assert.Equal("TRANSPORTER_GENERAL", result.Order.VariantId);
        Assert.Equal(Freighter.Inputs, result.Order.Inputs);
        AssertPhase(result.Order, "QUEUED", 1);
        AssertPhase(result.Order, "IN_PROGRESS", 2);
        AssertPhase(result.Order, "IN_PROGRESS", 7);
        AssertPhase(result.Order, "READY", 12);
        AssertPhase(result.Order, "REGISTERED", 13);
        var registered = Open().GetShipBuild(pilotAccount, pilot, result.Order.BuildOrderId)!;
        AssertPhase(result.Order, "REGISTERED", 14);
        var ship = Assert.Single(Open().ListMeridianShips(pilotAccount, pilot));
        Assert.Equal(registered.ShipId, ship.Id);
        Assert.Equal(result.Order.BuildOrderId, ship.ProductionOrderId);
        Assert.Equal("TRANSPORTER_GENERAL", ship.VariantId);
    }

    [Fact]
    public void LedgerDefinitionMismatchDoesNotReserveEarlierPositions()
    {
        var blueprint = Grant(Freighter);
        var wrongUnit = Freighter.Inputs[^1];
        Supply(Freighter, pilot, omit: wrongUnit.ItemId);
        Credit(wrongUnit.ItemId, wrongUnit.Category, "PU", wrongUnit.Quantity, pilot, InputLocation(Freighter));
        var state = Read();
        var result = Open().RequestShipBuild(pilotAccount, pilot,
            new(Guid.NewGuid(), blueprint.BlueprintInstanceId, Freighter.SiteId), Now);
        Assert.True(Assert.Single(result.Shortfalls!).DefinitionConflict);
        Assert.Equal(state.ResourceLedger.Revision, Read().ResourceLedger.Revision);
        Assert.All(Read().ResourceLedger.Balances.Values, x => Assert.Equal(0m, x.Reserved));
    }

    [Fact]
    public async Task ConcurrentPlayerSalesTransferOneInstanceAndConserveCreditsAcrossStores()
    {
        var blueprint = Grant(Kern);
        var store = Open();
        var listing = store.ListBlueprintForSale(pilotAccount, pilot,
            new(Guid.NewGuid(), blueprint.BlueprintInstanceId, 6, Now.AddMinutes(1)), Now).Listing!;
        Assert.Equal("blueprint-not-found", store.ListBlueprintForSale(buyerAccount, buyer,
            new(Guid.NewGuid(), blueprint.BlueprintInstanceId, 6, Now.AddMinutes(1)), Now).Error);
        Assert.Equal("blueprint-unavailable", store.RequestShipBuild(pilotAccount, pilot,
            new(Guid.NewGuid(), blueprint.BlueprintInstanceId, Kern.SiteId), Now).Error);

        var buyerStore = Open();
        var rivalStore = Open();
        var purchase = new BlueprintBuyRequest(Guid.NewGuid());
        var otherPurchase = new BlueprintBuyRequest(Guid.NewGuid());
        using var start = new ManualResetEventSlim();
        var first = Task.Run(() =>
        {
            start.Wait();
            return buyerStore.BuyBlueprintListing(buyerAccount, buyer, listing.ListingId, purchase, Now);
        });
        var second = Task.Run(() =>
        {
            start.Wait();
            return rivalStore.BuyBlueprintListing(rivalAccount, rival, listing.ListingId, otherPurchase, Now);
        });
        start.Set();
        var results = await Task.WhenAll(first, second);
        var sold = Assert.Single(results, x => x.Error is null);
        Assert.Equal("blueprint-listing-unavailable", Assert.Single(results, x => x.Error is not null).Error);
        Guid winner = sold.Blueprint!.OwnerId;
        Guid winnerAccount = winner == buyer ? buyerAccount : rivalAccount;
        var winningRequest = winner == buyer ? purchase : otherPurchase;
        Assert.Equal(blueprint.BlueprintInstanceId, sold.Blueprint.BlueprintInstanceId);
        Assert.Equal(blueprint.Source, sold.Blueprint.Source);

        var after = Open();
        Assert.Equal(sold, after.BuyBlueprintListing(winnerAccount, winner, listing.ListingId, winningRequest, Now.AddSeconds(1)));
        Assert.Equal("request-id-conflict", after.BuyBlueprintListing(winnerAccount, winner, Guid.NewGuid(),
            winningRequest, Now.AddSeconds(1)).Error);
        Assert.Equal("request-id-conflict", after.CancelBlueprintListing(pilotAccount, pilot, listing.ListingId,
            winningRequest.RequestId, Now.AddSeconds(1)).Error);
        var saved = Read();
        Assert.Equal(26, saved.EdenCitizens[pilot].Credits);
        Assert.Equal(14, saved.EdenCitizens[winner].Credits);
        Assert.Equal(40, saved.EdenCitizens[pilot].Credits + saved.EdenCitizens[winner].Credits);
        Assert.Single(saved.ShipProduction.Blueprints);
        Assert.Empty(after.GetBlueprints(pilotAccount, pilot, null)!);
    }

    [Fact]
    public void EmptyOffersAreDisabledAndExplicitStockRestocksAndPersists()
    {
        var empty = Open(new());
        Assert.Empty(empty.GetBlueprintOffers(pilotAccount, pilot, Now)!);
        Assert.All(empty.GetShipProductionSites(Now), site => Assert.False(site.Operational));
        var options = Options();
        var offer = options.Offers[0];
        offer.InitialStock = 1;
        offer.MaximumStock = 2;
        offer.RestockAmount = 1;
        offer.RestockSeconds = 10;
        var store = Open(options);
        Assert.NotNull(store.PurchaseNpcBlueprint(pilotAccount, pilot, new(Guid.NewGuid(), "kern"), Now).Blueprint);
        Assert.Equal("blueprint-offer-out-of-stock", Open(options).PurchaseNpcBlueprint(pilotAccount, pilot,
            new(Guid.NewGuid(), "kern"), Now.AddSeconds(9)).Error);
        Assert.Equal(1, Assert.Single(Open(options).GetBlueprintOffers(pilotAccount, pilot, Now.AddSeconds(10))!).RemainingStock);
        Assert.NotNull(Open(options).PurchaseNpcBlueprint(pilotAccount, pilot,
            new(Guid.NewGuid(), "kern"), Now.AddSeconds(10)).Blueprint);
        Assert.Equal(0, Assert.Single(Open(options).GetBlueprintOffers(pilotAccount, pilot, Now.AddSeconds(10))!).RemainingStock);
        Assert.Empty(Open(new()).GetBlueprintOffers(pilotAccount, pilot, Now)!);
    }

    [Fact]
    public void UnaffordablePurchaseAndEscrowCancelOrExpiryPreserveOriginalInstance()
    {
        var blueprint = Grant(Kern);
        var store = Open();
        var listing = store.ListBlueprintForSale(pilotAccount, pilot,
            new(Guid.NewGuid(), blueprint.BlueprintInstanceId, 21, Now.AddSeconds(2)), Now).Listing!;
        Assert.Equal("insufficient-credits", Open().BuyBlueprintListing(buyerAccount, buyer,
            listing.ListingId, new(Guid.NewGuid()), Now).Error);
        Assert.Empty(Read().EdenCitizens);
        var cancel = Open().CancelBlueprintListing(pilotAccount, pilot, listing.ListingId, Guid.NewGuid(), Now);
        Assert.Equal("CANCELLED", cancel.Listing!.State);
        Assert.Equal(blueprint.BlueprintInstanceId, cancel.Blueprint!.BlueprintInstanceId);
        var expiry = Open().ListBlueprintForSale(pilotAccount, pilot,
            new(Guid.NewGuid(), blueprint.BlueprintInstanceId, 7, Now.AddSeconds(2)), Now).Listing!;
        Open().AdvanceShipProduction(Now.AddSeconds(2));
        Assert.Equal("EXPIRED", Read().ShipProduction.Listings[expiry.ListingId].State);
        Assert.Equal("AVAILABLE", Assert.Single(Open().GetBlueprints(pilotAccount, pilot, null)!).State);
        Assert.Empty(Read().EdenCitizens);
    }

    [Theory]
    [InlineData("RESEARCH")]
    [InlineData("CONTRACT")]
    [InlineData("MISSION")]
    [InlineData("EXPEDITION")]
    public void TrustedAwardsRequireProvenanceAndDeduplicateTheSourceEvent(string kind)
    {
        var request = new BlueprintGrantRequest(Guid.NewGuid(), Kern.BlueprintId, Kern.Version, null,
            new(kind, "source-a", "event-a"));
        var result = Open().GrantBlueprintFromTrustedSystem(pilotAccount, pilot, request, Now);
        Assert.Equal(request.Source, result.Blueprint!.Source);
        Assert.Equal(result, Open().GrantBlueprintFromTrustedSystem(pilotAccount, pilot, request, Now.AddMinutes(1)));
        Assert.Equal("blueprint-event-already-granted", Open().GrantBlueprintFromTrustedSystem(buyerAccount, buyer,
            request with { RequestId = Guid.NewGuid() }, Now.AddMinutes(1)).Error);
        Assert.Equal("request-id-conflict", Open().GrantBlueprintFromTrustedSystem(pilotAccount, pilot,
            request with { Source = request.Source with { EventId = "event-b" } }, Now).Error);
        Assert.Equal("invalid-blueprint-provenance", Open().GrantBlueprintFromTrustedSystem(pilotAccount, pilot,
            request with { RequestId = Guid.NewGuid(), Source = request.Source with { EventId = "" } }, Now).Error);
    }

    [Fact]
    public void OrganizationUsesItsOwnLedgerBalancesAndOnlyAnAuthorizedOwnerCanOrder()
    {
        var store = Open();
        var org = store.CreateOrganization(pilotAccount, new("Builders Guild", "shipbuilding", "New Eden"), Now).Organization!;
        var blueprint = Grant(Freighter, org.Id);
        Supply(Freighter, pilot);
        var request = new BuildOrderRequest(Guid.NewGuid(), blueprint.BlueprintInstanceId, Freighter.SiteId);
        Assert.Equal("blueprint-not-found", store.RequestShipBuild(buyerAccount, buyer, request with { RequestId = Guid.NewGuid() }, Now).Error);
        Assert.Equal("production-inputs-missing", store.RequestShipBuild(pilotAccount, pilot, request, Now).Error);
        Supply(Freighter, org.Id, ownerKind: "ORGANIZATION");
        var order = store.RequestShipBuild(pilotAccount, pilot, request with { RequestId = Guid.NewGuid() }, Now).Order!;
        Assert.Equal(org.Id, order.OrganizationId);
        Assert.NotNull(Open().GetShipBuild(pilotAccount, pilot, order.BuildOrderId));
        Assert.Null(Open().GetShipBuild(buyerAccount, buyer, order.BuildOrderId));
        AssertInputs(Freighter, pilot, 0, reserved: false, consumed: false);
        AssertInputs(Freighter, org.Id, 0, reserved: true, consumed: false, ownerKind: "ORGANIZATION");
    }

    [Fact]
    public void StaffAndEquipmentPauseTheSameOrderBeforeAndAfterConsumption()
    {
        var blueprint = Grant(Kern);
        Supply(Kern, pilot);
        var order = Open().RequestShipBuild(pilotAccount, pilot,
            new(Guid.NewGuid(), blueprint.BlueprintInstanceId, Kern.SiteId), Now).Order!;
        AssertPhase(order, "QUEUED", 1);
        var equipmentDown = Options();
        equipmentDown.Sites[0].EquipmentOperational = false;
        Open(equipmentDown).AdvanceShipProduction(Now.AddSeconds(2));
        Assert.Equal("BLOCKED", Read().ShipProduction.Orders[order.BuildOrderId].State);
        AssertInputs(Kern, pilot, 0, reserved: true, consumed: false);
        AssertPhase(order, "QUEUED", 3);
        AssertPhase(order, "IN_PROGRESS", 4);

        var noStaff = Options();
        noStaff.Sites[0].StaffedShiftsUtc = [];
        Open(noStaff).AdvanceShipProduction(Now.AddSeconds(10));
        Assert.Equal("production-shift-unavailable", Read().ShipProduction.Orders[order.BuildOrderId].Reason);
        AssertInputs(Kern, pilot, 0, reserved: false, consumed: true);
        AssertPhase(order, "IN_PROGRESS", 11);
        AssertPhase(order, "IN_PROGRESS", 15);
        Assert.Equal(0, Read().ShipProduction.Orders[order.BuildOrderId].CompletedTicks);
        AssertPhase(order, "IN_PROGRESS", 16);
        AssertPhase(order, "READY", 21);
        AssertPhase(order, "REGISTERED", 22);
    }

    [Fact]
    public void RestartInAnotherStaffedWindowDoesNotCreditWorkAcrossAnUnstaffedGap()
    {
        var blueprint = Grant(Kern);
        Supply(Kern, pilot);
        var options = Options();
        options.Sites[0].StaffedShiftsUtc =
        [
            new() { StartMinute = 540, EndMinute = 541 },
            new() { StartMinute = 542, EndMinute = 543 }
        ];
        var store = Open(options);
        var order = store.RequestShipBuild(pilotAccount, pilot,
            new(Guid.NewGuid(), blueprint.BlueprintInstanceId, Kern.SiteId), Now).Order!;
        store.AdvanceShipProduction(Now.AddSeconds(55));
        store.AdvanceShipProduction(Now.AddSeconds(57));
        var restarted = Open(options);
        restarted.AdvanceShipProduction(Now.AddSeconds(121));
        Assert.Equal(0, restarted.GetShipBuild(pilotAccount, pilot, order.BuildOrderId)!.CompletedTicks);
        restarted.AdvanceShipProduction(Now.AddSeconds(126));
        Assert.Equal(1, restarted.GetShipBuild(pilotAccount, pilot, order.BuildOrderId)!.CompletedTicks);
    }

    [Fact]
    public void FailedStartKeepsOtherReservesAndCanBeRetriedAfterReconciliation()
    {
        var blueprint = Grant(Kern);
        Supply(Kern, pilot);
        var order = Open().RequestShipBuild(pilotAccount, pilot,
            new(Guid.NewGuid(), blueprint.BlueprintInstanceId, Kern.SiteId), Now).Order!;
        AssertPhase(order, "QUEUED", 1);
        var input = Kern.Inputs[^1];
        var saved = Read();
        Assert.Null(ResourceLedger.Release(saved.ResourceLedger, Guid.NewGuid(), input.ItemId, "CHARACTER",
            pilot.ToString("N"), InputLocation(Kern), input.Quantity, Now));
        AccountStore.WriteSnapshot(path, saved, overwrite: true);
        AssertPhase(order, "FAILED", 2);
        var failed = Read();
        Assert.Equal(saved.ResourceLedger.Revision, failed.ResourceLedger.Revision);
        Assert.Equal("reservation-not-found", failed.ShipProduction.Orders[order.BuildOrderId].Reason);
        Assert.Equal("RESERVED_FOR_BUILD", failed.ShipProduction.Blueprints[blueprint.BlueprintInstanceId].State);
        Assert.Null(ResourceLedger.Reserve(failed.ResourceLedger, Guid.NewGuid(), input.ItemId, "CHARACTER",
            pilot.ToString("N"), InputLocation(Kern), input.Quantity, Now));
        AccountStore.WriteSnapshot(path, failed, overwrite: true);
        Assert.Equal("QUEUED", Open().RetryFailedBuildFromTrustedSystem(pilotAccount, pilot, order.BuildOrderId,
            Guid.NewGuid(), Now.AddSeconds(3)).Order!.State);
        AssertPhase(order, "IN_PROGRESS", 4);
        AssertInputs(Kern, pilot, 0, reserved: false, consumed: true);
    }

    [Fact]
    public void PublishFailuresRollBackWalletEscrowReserveConsumptionAndShipRegistration()
    {
        var sellerBlueprint = Grant(Kern);
        var listing = Open().ListBlueprintForSale(pilotAccount, pilot,
            new(Guid.NewGuid(), sellerBlueprint.BlueprintInstanceId, 7, Now.AddMinutes(5)), Now).Listing!;
        var purchase = new BlueprintBuyRequest(Guid.NewGuid());
        var store = Open();
        FailPublish(() => store.BuyBlueprintListing(buyerAccount, buyer, listing.ListingId, purchase, Now));
        Assert.Equal("LISTED_ESCROW", Read().ShipProduction.Blueprints[sellerBlueprint.BlueprintInstanceId].State);
        Assert.Empty(Read().EdenCitizens);
        var bought = Open().BuyBlueprintListing(buyerAccount, buyer, listing.ListingId, purchase, Now);
        Assert.Null(bought.Error);

        Supply(Kern, buyer);
        var request = new BuildOrderRequest(Guid.NewGuid(), bought.Blueprint!.BlueprintInstanceId, Kern.SiteId);
        FailPublish(() => store.RequestShipBuild(buyerAccount, buyer, request, Now));
        AssertInputs(Kern, buyer, 0, reserved: false, consumed: false);
        var order = Open().RequestShipBuild(buyerAccount, buyer, request, Now).Order!;
        AssertPhase(order, "QUEUED", 1);
        FailPublish(() => store.AdvanceShipProduction(Now.AddSeconds(2)));
        AssertInputs(Kern, buyer, 0, reserved: true, consumed: false);
        AssertPhase(order, "IN_PROGRESS", 2);
        AssertPhase(order, "IN_PROGRESS", 7);
        AssertPhase(order, "READY", 12);
        FailPublish(() => store.AdvanceShipProduction(Now.AddSeconds(13)));
        Assert.Empty(Read().MeridianShips.Ships);
        AssertPhase(order, "REGISTERED", 13);
        Assert.Single(Read().MeridianShips.Ships);
    }

    [Fact]
    public async Task ConcurrentBuildRequestsAndTicksUseOneBlueprintAndOneMaterialSet()
    {
        var blueprint = Grant(Kern);
        Supply(Kern, pilot);
        var stores = new[] { Open(), Open(), Open(), Open() };
        var requests = stores.Select(_ => new BuildOrderRequest(Guid.NewGuid(), blueprint.BlueprintInstanceId, Kern.SiteId)).ToArray();
        var results = await Task.WhenAll(stores.Select((store, i) => Task.Run(() =>
            store.RequestShipBuild(pilotAccount, pilot, requests[i], Now))));
        Assert.Equal(3, results.Count(x => x.Error == "blueprint-unavailable"));
        var order = Assert.Single(results, x => x.Order is not null).Order!;
        AssertPhase(order, "QUEUED", 1);
        await Task.WhenAll(stores.Select(store => Task.Run(() => store.AdvanceShipProduction(Now.AddSeconds(2)))));
        AssertInputs(Kern, pilot, 0, reserved: false, consumed: true);
        AssertPhase(order, "IN_PROGRESS", 7);
        AssertPhase(order, "READY", 12);
        await Task.WhenAll(stores.Select(store => Task.Run(() => store.AdvanceShipProduction(Now.AddSeconds(13)))));
        Assert.Single(Read().MeridianShips.Ships);
        Assert.Equal("REGISTERED", Read().ShipProduction.Orders[order.BuildOrderId].State);
    }

    [Fact]
    public void CatalogAllVariantsUseVersionedFinishedUnitsAndExpandNestedRecipes()
    {
        Assert.Equal(11, ShipProductionCatalog.All.Count);
        Assert.Equal(10, ShipProductionCatalog.All.Count(x => x.SiteId == ShipProductionCatalog.Meridian));
        var transporterBlueprints = ShipProductionCatalog.All.Where(x => x.ClassId == "TRANSPORTER").ToArray();
        Assert.Single(transporterBlueprints);
        Assert.Equal("TRANSPORTER_GENERAL", transporterBlueprints[0].VariantId);
        Assert.All(new[] { "MODULE_CARGO_GOODS_M", "MODULE_CARGO_ORE_M", "MODULE_CARGO_GAS_M" }, itemId =>
        {
            var module = ShipModuleCatalog.Find(itemId)!;
            Assert.True(ShipModuleCatalog.IsClassCompatible(module, "TRANSPORTER"));
        });
        Assert.Equal("TRANSPORTER_GENERAL", ShipProductionCatalog.Find("BP_TRANSPORTER_ORE", "0.2")!.VariantId);
        Assert.Equal("TRANSPORTER_GENERAL", ShipProductionCatalog.Find("BP_TRANSPORTER_GAS", "0.2")!.VariantId);
        Assert.False(ProductionBlueprintCatalog.IsKnown("BP_TRANSPORTER_ORE", "0.2"));
        Assert.False(ProductionBlueprintCatalog.IsKnown("BP_TRANSPORTER_GAS", "0.2"));
        Assert.Equal(76, Kern.Inputs.Sum(x => x.Quantity));
        Assert.Equal((100, 4000), (Kern.GeneralCargoM3, Kern.IndustrialCargoM3));
        Assert.All(ShipProductionCatalog.All, blueprint =>
        {
            Assert.NotNull(ShipProductionCatalog.Find(blueprint.BlueprintId, blueprint.Version));
            Assert.True(MeridianShipClassCatalog.TryGet(blueprint.ClassId, out _));
            Assert.All(blueprint.Inputs, input =>
            {
                Assert.StartsWith("COMP_", input.ItemId);
                Assert.Equal("EA", input.Unit);
                Assert.Equal(ResourceCategory.Component, input.Category);
                Assert.True(input.Quantity > 0);
            });
            var expanded = ShipProductionCatalog.ExpandComponentInputs(blueprint);
            Assert.Equal(expanded, ShipProductionCatalog.ExpandComponentInputs(blueprint));
            Assert.All(expanded, input =>
            {
                Assert.Equal("PU", input.Unit);
                Assert.Contains(input.Category, new[] { ResourceCategory.Metal, ResourceCategory.Alloy, ResourceCategory.Material });
            });
        });
        Assert.Equal(32, ShipProductionCatalog.ExpandComponentInputs(Freighter)
            .Single(x => x.ItemId == "METAL_COPPER").Quantity);
        var ledger = new ResourceLedgerState();
        Assert.Null(ResourceLedger.Credit(ledger, Guid.NewGuid(), "GAS_HELIUM", ResourceCategory.Gas,
            "CHARACTER", pilot.ToString("N"), "TEST", 1m, "GU", Now));
        Assert.Null(ResourceLedger.ValidateInvariants(ledger));
    }

    [Fact]
    public async Task ProductionHostServesAuthenticatedCatalogMarketAndOrdersWithoutEnablingMigration()
    {
        var liveNow = DateTimeOffset.UtcNow;
        var store = new AccountStore(path, null);
        var session = store.SignIn("ship-production-test", liveNow);
        Guid account = store.Authenticate(session.Token, liveNow)!.Value;
        Guid character = CreatePilot(store, account, "Api Pilot");
        var blueprint = store.GrantBlueprintFromTrustedSystem(account, character, new(Guid.NewGuid(),
            Freighter.BlueprintId, Freighter.Version, null, new("CONTRACT", "test", "http-event")), liveNow).Blueprint!;
        Supply(Freighter, character, surplus: 25);
        var seeded = Open(new() { Sites = [Site(Freighter, "MERIDIAN_ORBIT_TEST")] });
        var pending = seeded.RequestShipBuild(account, character,
            new(Guid.NewGuid(), blueprint.BlueprintInstanceId, Freighter.SiteId), liveNow).Order!;
        var secondBlueprint = seeded.GrantBlueprintFromTrustedSystem(account, character, new(Guid.NewGuid(),
            Freighter.BlueprintId, Freighter.Version, null, new("RESEARCH", "test", "http-event-2")), liveNow).Blueprint!;
        var module = ShipModuleCatalog.FindBlueprint("BP_MODULE_ENGINE_S", "0.1")!;
        var moduleBlueprint = seeded.GrantBlueprintFromTrustedSystem(account, character, new(Guid.NewGuid(),
            module.BlueprintId, module.Version, null, new("CONTRACT", "test", "http-module")), liveNow).Blueprint!;
        var data = Read();
        foreach (var input in module.Inputs)
            Assert.Null(ResourceLedger.Credit(data.ResourceLedger, Guid.NewGuid(), input.ItemId, input.Category,
                "CHARACTER", character.ToString("N"), InputLocation(Freighter), input.Quantity, input.Unit, liveNow));
        AccountStore.WriteSnapshot(path, data, overwrite: true);
        using var factory = StartProductionHost(Freighter, "MERIDIAN_ORBIT_TEST");
        using var client = factory.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        string endpoint = $"/characters/{character}/ship-production";
        using var unauthorized = await client.GetAsync($"{endpoint}/catalog");
        Assert.Equal(HttpStatusCode.Unauthorized, unauthorized.StatusCode);
        using var unauthorizedModules = await client.GetAsync($"{endpoint}/module-orders");
        Assert.Equal(HttpStatusCode.Unauthorized, unauthorizedModules.StatusCode);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session.Token);
        using var workerDeadline = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        while (seeded.GetShipBuild(account, character, pending.BuildOrderId)!.State == "MATERIALS_RESERVED")
            await Task.Delay(20, workerDeadline.Token);
        Assert.Equal("QUEUED", seeded.GetShipBuild(account, character, pending.BuildOrderId)!.State);
        using var catalog = await client.GetFromJsonAsync<JsonDocument>($"{endpoint}/catalog");
        Assert.Equal(11, catalog!.RootElement.GetProperty("blueprints").GetArrayLength());
        using var offers = await client.GetFromJsonAsync<JsonDocument>($"{endpoint}/offers");
        Assert.Equal(0, offers!.RootElement.GetArrayLength());
        using var preview = await client.GetFromJsonAsync<JsonDocument>(
            $"{endpoint}/preview?blueprintId={secondBlueprint.BlueprintInstanceId}&siteId=MERIDIAN");
        Assert.Equal(0, preview!.RootElement.GetProperty("shortfalls").GetArrayLength());
        using var response = await client.PostAsJsonAsync($"{endpoint}/orders",
            new BuildOrderRequest(Guid.NewGuid(), secondBlueprint.BlueprintInstanceId, "MERIDIAN"));
        response.EnsureSuccessStatusCode();
        var order = (await response.Content.ReadFromJsonAsync<ShipProductionResult>())!.Order!;
        using var fetched = await client.GetAsync($"{endpoint}/orders/{order.BuildOrderId}");
        Assert.Equal(HttpStatusCode.OK, fetched.StatusCode);
        using var moduleCatalog = await client.GetFromJsonAsync<JsonDocument>($"{endpoint}/module-catalog");
        Assert.Equal(53, moduleCatalog!.RootElement.GetProperty("blueprints").GetArrayLength());
        var moduleRequest = new ModuleBuildRequest(Guid.NewGuid(), moduleBlueprint.BlueprintInstanceId, module.SiteId);
        using var submittedModule = await client.PostAsJsonAsync($"{endpoint}/module-orders", moduleRequest);
        submittedModule.EnsureSuccessStatusCode();
        var moduleOrder = (await submittedModule.Content.ReadFromJsonAsync<ShipProductionResult>())!.ModuleOrder!;
        using var repeatedModule = await client.PostAsJsonAsync($"{endpoint}/module-orders", moduleRequest);
        repeatedModule.EnsureSuccessStatusCode();
        Assert.Equal(moduleOrder.OrderId,
            (await repeatedModule.Content.ReadFromJsonAsync<ShipProductionResult>())!.ModuleOrder!.OrderId);
        var moduleOrders = await client.GetFromJsonAsync<ModuleProductionOrder[]>($"{endpoint}/module-orders");
        Assert.Equal(moduleOrder.OrderId, Assert.Single(moduleOrders!).OrderId);
        Assert.Equal(moduleOrder.OrderId, (await client.GetFromJsonAsync<ModuleProductionOrder>(
            $"{endpoint}/module-orders/{moduleOrder.OrderId}"))!.OrderId);
        Assert.Equal(0, Read().ResourceLedgerMigrationVersion);
    }

    [Fact]
    public async Task HostedWorkerResumesKernAcrossProductionHostRestarts()
    {
        const string delivery = "new-eden-arrivals";
        var blueprint = Grant(Kern);
        Supply(Kern, pilot);
        var seeded = Open();
        var order = seeded.RequestShipBuild(pilotAccount, pilot,
            new(Guid.NewGuid(), blueprint.BlueprintInstanceId, Kern.SiteId), Now).Order!;
        seeded.AdvanceShipProduction(Now.AddSeconds(1));

        await BootAndObserve("IN_PROGRESS", 0, 2);
        AssertInputs(Kern, pilot, 0, reserved: false, consumed: true);
        await BootAndObserve("IN_PROGRESS", 1, 100);
        await BootAndObserve("READY", 2, 105);
        await BootAndObserve("REGISTERED", 2, 106);
        var shipId = Assert.Single(Open().ListMeridianShips(pilotAccount, pilot)).Id;
        using (var restarted = StartProductionHost(Kern, delivery, Now.AddSeconds(107)))
        using (var client = restarted.CreateClient(new() { BaseAddress = new Uri("https://localhost") }))
        {
            using var health = await client.GetAsync("/health");
            Assert.Equal(HttpStatusCode.OK, health.StatusCode);
        }
        Assert.Equal(shipId, Assert.Single(Open().ListMeridianShips(pilotAccount, pilot)).Id);
        Assert.Equal(0, Read().ResourceLedgerMigrationVersion);

        async Task BootAndObserve(string expectedState, int completedTicks, int seconds)
        {
            using var factory = StartProductionHost(Kern, delivery, Now.AddSeconds(seconds));
            using var client = factory.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
            using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            while (true)
            {
                var current = seeded.GetShipBuild(pilotAccount, pilot, order.BuildOrderId)!;
                if (current.State == expectedState && current.CompletedTicks == completedTicks)
                    return;
                await Task.Delay(20, deadline.Token);
            }
        }
    }

    private WebApplicationFactory<Program> StartProductionHost(ProductionBlueprint blueprint, string delivery,
        DateTimeOffset? instant = null) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Production");
            builder.UseSetting("Storage:Path", path);
            builder.UseSetting("Auth:Stage", "alpha");
            builder.UseSetting("ShipProduction:Sites:0:SiteId", blueprint.SiteId);
            builder.UseSetting("ShipProduction:Sites:0:InputLocationId", InputLocation(blueprint));
            builder.UseSetting("ShipProduction:Sites:0:DeliveryLocationId", delivery);
            builder.UseSetting("ShipProduction:Sites:0:EquipmentOperational", "true");
            builder.UseSetting("ShipProduction:Sites:0:ConcurrentOrders", "1");
            builder.UseSetting("ShipProduction:Sites:0:TickSeconds", "5");
            builder.UseSetting("ShipProduction:Sites:0:WorkTicks", "2");
            builder.UseSetting("ShipProduction:Sites:0:StaffedShiftsUtc:0:StartMinute", "0");
            builder.UseSetting("ShipProduction:Sites:0:StaffedShiftsUtc:0:EndMinute", "1440");
            if (instant is { } time)
                builder.ConfigureTestServices(services =>
                {
                    services.RemoveAll<TimeProvider>();
                    services.AddSingleton<TimeProvider>(new FixedClock(time));
                });
        });

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private BlueprintInstance Grant(ProductionBlueprint blueprint, Guid? org = null) =>
        Open().GrantBlueprintFromTrustedSystem(pilotAccount, pilot,
            new(Guid.NewGuid(), blueprint.BlueprintId, blueprint.Version, org,
                new("CONTRACT", "fixture", Guid.NewGuid().ToString("N"))), Now).Blueprint!;

    private void AssertPhase(BuildOrder order, string expected, int seconds)
    {
        var store = Open();
        store.AdvanceShipProduction(Now.AddSeconds(seconds));
        Assert.Equal(expected, store.GetShipBuild(order.AccountId, order.CharacterId, order.BuildOrderId)!.State);
    }

    private static Guid CreatePilot(AccountStore store, Guid account, string name) =>
        store.Create(account, new(name, false, 0, 0, 0)).Result!.Id;

    private AccountStore Open(ShipProductionOptions? options = null)
    {
        var store = new AccountStore(path, null, beforeCommit: () =>
        {
            if (failWrite)
                throw new IOException("Synthetic failure after flush.");
        });
        store.InitializeShipProduction(options ?? Options(), Now);
        return store;
    }

    private void FailPublish(Action action)
    {
        byte[] before = File.ReadAllBytes(path);
        failWrite = true;
        try
        {
            Assert.Throws<IOException>(action);
        }
        finally
        {
            failWrite = false;
        }
        Assert.Equal(before, File.ReadAllBytes(path));
    }

    private void Supply(ProductionBlueprint blueprint, Guid owner, string? omit = null, int surplus = 0,
        string ownerKind = "CHARACTER")
    {
        var data = Read();
        foreach (var input in blueprint.Inputs.Where(x => x.ItemId != omit))
            Assert.Null(ResourceLedger.Credit(data.ResourceLedger, Guid.NewGuid(), input.ItemId,
                input.Category, ownerKind, owner.ToString("N"), InputLocation(blueprint),
                input.Quantity + surplus, input.Unit, Now, "SYNTHETIC_PRODUCTION_INPUT"));
        AccountStore.WriteSnapshot(path, data, overwrite: true);
    }

    private void Credit(string itemId, ResourceCategory category, string unit, int quantity, Guid owner, string location)
    {
        var data = Read();
        Assert.Null(ResourceLedger.Credit(data.ResourceLedger, Guid.NewGuid(), itemId, category, "CHARACTER",
            owner.ToString("N"), location, quantity, unit, Now, "SYNTHETIC_PRODUCTION_INPUT"));
        AccountStore.WriteSnapshot(path, data, overwrite: true);
    }

    private void AssertInputs(ProductionBlueprint blueprint, Guid owner, int surplus, bool reserved, bool consumed,
        string ownerKind = "CHARACTER")
    {
        var ledger = Read().ResourceLedger;
        Assert.Null(ResourceLedger.ValidateInvariants(ledger));
        Assert.All(blueprint.Inputs, input =>
        {
            var balance = ledger.Balances[ResourceLedgerState.Key(input.ItemId, ownerKind, owner.ToString("N"),
                InputLocation(blueprint))];
            Assert.Equal(surplus + (consumed ? 0 : input.Quantity), balance.Quantity);
            Assert.Equal(reserved ? input.Quantity : 0, balance.Reserved);
        });
    }

    private AccountStore.StoreData Read() =>
        JsonSerializer.Deserialize<AccountStore.StoreData>(File.ReadAllText(path), Json)!;

    private static string InputLocation(ProductionBlueprint blueprint) => blueprint.SiteId == "NEW_EDEN"
        ? MeridianLogistics.PlanetWorkshopWarehouse : MeridianLogistics.StationCargoTerminal;

    private static ShipProductionOptions Options() => new()
    {
        Offers =
        [
            new() { OfferId = "kern", BlueprintId = Kern.BlueprintId, Version = Kern.Version,
                PriceCredits = 3, InitialStock = 2 }
        ],
        Sites = [Site(Kern, "new-eden-arrivals"), Site(Freighter, "MERIDIAN_ORBIT_TEST")]
    };

    private static ProductionSiteOptions Site(ProductionBlueprint blueprint, string delivery) => new()
    {
        SiteId = blueprint.SiteId,
        InputLocationId = InputLocation(blueprint),
        DeliveryLocationId = delivery,
        EquipmentOperational = true,
        ConcurrentOrders = 1,
        WorkTicks = 2,
        TickSeconds = 5,
        StaffedShiftsUtc = [new() { StartMinute = 0, EndMinute = 1440 }]
    };

    public void Dispose() => File.Delete(path);
}
