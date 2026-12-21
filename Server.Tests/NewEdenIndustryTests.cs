using System.Text.Json;
using EternalGalaxy.Server;
using Xunit;
using Xunit.Abstractions;

namespace EternalGalaxy.Server.Tests;

public sealed class NewEdenIndustryTests(ITestOutputHelper evidence) : IDisposable
{
    private static readonly DateTimeOffset Now = new(2026, 12, 14, 10, 0, 0, TimeSpan.Zero);
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private const string Warehouse = "NEW_EDEN_WORKSHOP_WAREHOUSE";
    private readonly string path = Path.Combine(Path.GetTempPath(), $"eg-kern-industry-{Guid.NewGuid():N}.json");
    private readonly Guid account = Guid.NewGuid();

    [Fact]
    public void AcceptedServicePacketPaysOnceWhenDistrictTreasuryIsEmpty()
    {
        var profile = NewEdenKernProfile.Load();
        var store = Open(profile.Industry, profile.Site);
        Guid character = CreatePilotWithPermit(store);
        foreach (int progress in new[] { 8, 16, 24, 32, 33, 35, 47, 55, 63, 71, 79, 87, 95, 103, 111, 119 })
            Assert.Null(store.SaveNewEdenQuestProgress(account, character, progress).Error);
        var contract = store.ExecuteFirstContract(account, character, false, true, Now);
        Assert.Null(contract.Error);
        Assert.Null(contract.State!.Contract!.ReceiptId);

        var existing = Read();
        existing.EdenDistrict.Treasury = 0;
        existing.EdenDistrict.TreasuryInitialized = true;
        AccountStore.WriteSnapshot(path, existing, overwrite: true);
        long balance = existing.EdenCitizens[character].Credits;

        store = Open(profile.Industry, profile.Site);
        var delivery = store.ExecuteFirstContract(account, character, true, true, Now);
        Assert.Null(delivery.Error);
        Assert.NotNull(delivery.State!.Contract!.ReceiptId);
        Assert.Equal(delivery, store.ExecuteFirstContract(account, character, true, true, Now));
        Assert.Equal(0, Read().EdenDistrict.Treasury);
        Assert.Equal(balance + AccountStore.FirstContractReward, Read().EdenCitizens[character].Credits);
        Assert.Null(ResourceLedger.ValidateInvariants(Read().ResourceLedger));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void FiniteDepositsProduceOneKernThroughExistingLedgerAndShipRegistry(bool configuredProfile)
    {
        (string Ore, int Quantity)[] ores =
        [
            ("IRON", 640), ("CARBON", 20), ("NICKEL", 120), ("CHROMIUM", 40), ("COBALT", 20),
            ("TUNGSTEN", 30), ("TITANIUM", 300), ("ALUMINUM", 180), ("VANADIUM", 20),
            ("MAGNESIUM", 10), ("SILICON", 80), ("COPPER", 110), ("RARE_EARTH", 80), ("PLATINUM", 10)
        ];
        var profile = configuredProfile ? NewEdenKernProfile.Load() : null;
        var industry = profile?.Industry ?? Industry(ores);
        var store = Open(industry, profile?.Site);
        int tickSeconds = profile?.Site.TickSeconds ?? 1;
        int workTicks = profile?.Site.WorkTicks ?? 1;
        Assert.Equal(ores.Length, industry.Deposits.Length);
        Guid character = CreatePilotWithPermit(store);
        Assert.Empty(Read().ResourceLedger.Balances);
        if (profile is not null)
        {
            store.RequireProducedFirstKern = true;
            Assert.Equal("kern-production-required", store.ClaimStarterKern(account, character, Now).Error);
            foreach (int progress in new[] { 8, 16, 24, 32, 33, 35, 47, 55, 63, 71, 79, 87, 95, 103, 111, 119 })
                Assert.Null(store.SaveNewEdenQuestProgress(account, character, progress).Error);
            Assert.Null(store.ExecuteFirstContract(account, character, false, true, Now).Error);
            Assert.Null(store.ExecuteFirstContract(account, character, true, true, Now).Error);
        }

        foreach (var (ore, quantity) in ores)
        {
            var deposit = Assert.Single(industry.Deposits, item => item.OreItemId == $"ORE_{ore}");
            int remaining = configuredProfile ? quantity : 0;
            Assert.Equal(quantity + remaining, deposit.InitialReservePu);
            var extraction = new NewEdenExtractRequest(Guid.NewGuid(), deposit.DepositId, quantity);
            var mined = store.ExtractNewEdenOre(account, character, extraction, Now);
            Assert.Null(mined.Error);
            Assert.Equal(remaining, mined.Industry!.Deposit!.RemainingPu);
            Assert.Equal(quantity, Balance(Read(), character, $"ORE_{ore}"));
            Assert.Equal("deposit-exhausted", store.ExtractNewEdenOre(account, character,
                extraction with { RequestId = Guid.NewGuid(), QuantityPu = remaining + 1 }, Now).Error);
            store = Open(industry, profile?.Site);
            Assert.Null(store.ExtractNewEdenOre(account, character, extraction, Now).Error);
            Assert.Equal(quantity, Balance(Read(), character, $"ORE_{ore}"));

            var refining = new NewEdenProcessRequest(Guid.NewGuid(), $"REFINE_ORE_{ore}", "1", quantity / 10);
            Assert.Null(store.ProcessNewEdenMaterials(account, character, refining, Now).Error);
            Assert.Null(store.ProcessNewEdenMaterials(account, character, refining, Now).Error);
            Assert.Equal(0, Balance(Read(), character, $"ORE_{ore}"));
        }

        foreach (var (alloy, batches) in new (string, int)[]
        {
            ("STRUCTURAL_STEEL", 3), ("HIGH_STRENGTH_STEEL", 1), ("NICKEL_SUPER", 1),
            ("TITANIUM_AERO", 2), ("ALUMINUM_LIGHT", 1)
        })
            Assert.Null(store.ProcessNewEdenMaterials(account, character,
                new(Guid.NewGuid(), $"SMELT_ALLOY_{alloy}", "1", batches), Now).Error);

        var kern = ShipProductionCatalog.Find("BP_INDUSTRIAL_KERN", "1")!;
        var time = Now;
        foreach (var input in kern.Inputs)
            for (int i = 0; i < input.Quantity; i++)
                ProduceComponent(input.ItemId);

        store = Open(industry, profile?.Site);
        var blueprint = profile is null ? Grant(kern.BlueprintId, kern.Version) : BuyBlueprint(kern.BlueprintId, kern.Version);
        BlueprintInstance BuyBlueprint(string id, string version)
        {
            store.InitializeShipProduction(new() { Sites = [profile!.Site], Offers = profile.BlueprintOffers().ToArray() }, time);
            var offer = Assert.Single(store.GetBlueprintOffers(account, character, time)!,
                candidate => candidate.BlueprintId == id && candidate.Version == version);
            long before = Read().EdenCitizens[character].Credits;
            var purchase = new BlueprintPurchaseRequest(Guid.NewGuid(), offer.OfferId);
            var result = store.PurchaseNpcBlueprint(account, character, purchase, time);
            Assert.Null(result.Error);
            Assert.Equal(before - offer.PriceCredits, result.Trade!.RemainingCredits);
            Assert.Equal(result, store.PurchaseNpcBlueprint(account, character, purchase, time));
            return Assert.IsType<BlueprintInstance>(result.Blueprint);
        }
        var request = new BuildOrderRequest(Guid.NewGuid(), blueprint.BlueprintInstanceId, "NEW_EDEN");
        if (configuredProfile)
        {
            Assert.Equal("production-shift-unavailable", store.PreviewShipBuild(account, character,
                blueprint.BlueprintInstanceId, request.SiteId!, Now.AddHours(10)).Error);
            var first = Assert.IsType<BuildOrder>(store.RequestShipBuild(account, character, request, time).Order);
            Guid cancellation = Guid.NewGuid();
            store = Open(industry, profile?.Site);
            Assert.Equal("CANCELLED", store.CancelShipBuild(account, character, first.BuildOrderId, cancellation, time).Order!.State);
            Assert.Equal("CANCELLED", store.CancelShipBuild(account, character, first.BuildOrderId, cancellation, time).Order!.State);
            Assert.All(kern.Inputs, input => Assert.Equal(input.Quantity, Balance(Read(), character, input.ItemId)));
            request = request with { RequestId = Guid.NewGuid() };
        }
        var build = Assert.IsType<BuildOrder>(store.RequestShipBuild(account, character, request, time).Order);
        store.AdvanceShipProduction(time = time.AddSeconds(tickSeconds)); // Queued.
        store.AdvanceShipProduction(time = time.AddSeconds(tickSeconds)); // Started.
        store = Open(industry, profile?.Site);
        for (int i = 0; i < workTicks; i++)
            store.AdvanceShipProduction(time = time.AddSeconds(tickSeconds));
        store.AdvanceShipProduction(time = time.AddSeconds(tickSeconds)); // Registered.
        store.AdvanceShipProduction(time);
        Assert.Equal(build.BuildOrderId, store.RequestShipBuild(account, character, request, time).Order!.BuildOrderId);
        Assert.Equal("blueprint-unavailable", store.RequestShipBuild(account, character,
            request with { RequestId = Guid.NewGuid() }, time).Error);

        var ship = Assert.Single(store.ListMeridianShips(account, character));
        Assert.Equal("INDUSTRIAL_KERN", ship.VariantId);
        Assert.Equal(build.BuildOrderId, ship.ProductionOrderId);
        Assert.Equal("SURFACE", ship.LocationKind);
        Assert.Equal(profile?.Site.ShipOutputLocation ?? Warehouse, ship.LocationId);
        var final = Read();
        Assert.Equal(ship.Id, Assert.Single(final.ShipProduction.Orders.Values, x => x.State == "REGISTERED").ShipId);
        Assert.Equal(0, final.ResourceLedgerMigrationVersion);
        Assert.Equal("CONSUMED", final.ShipProduction.Blueprints[blueprint.BlueprintInstanceId].State);
        Assert.Null(ResourceLedger.ValidateInvariants(final.ResourceLedger));
        Assert.All(final.NewEdenIndustry.Deposits.Values, deposit =>
            Assert.Equal(configuredProfile ? deposit.InitialReservePu / 2 : 0, deposit.RemainingPu));
        if (configuredProfile)
        {
            var next = industry.Deposits[0];
            Assert.Equal("quota-exhausted", store.ExtractNewEdenOre(account, character,
                new(Guid.NewGuid(), next.DepositId, 1), time).Error);
        }
        Assert.All(final.ResourceLedger.Balances.Values, balance => Assert.Equal(0, balance.Reserved));
        Assert.All(kern.Inputs, input => Assert.Equal(0, Balance(final, character, input.ItemId)));
        Assert.Equal(680, Balance(final, character, "MAT_MINERAL_TAILINGS"));
        Assert.Equal(253, final.ResourceLedger.Balances.Values.Where(x => x.Category == ResourceCategory.Alloy)
            .Sum(x => x.Quantity));
        Assert.Equal(86, final.ModuleProduction.Orders.Count);
        evidence.WriteLine((configuredProfile ? "RC62_PRODUCTION " : "RC60_PRODUCTION ") + JsonSerializer.Serialize(new
        {
            fixture = !configuredProfile,
            isolatedSave = true,
            blueprintSource = configuredProfile ? "PROFILE_NPC_MARKET" : "TRUSTED_CONTRACT_TEST_SETUP",
            ship.Id, ship.VariantId, ship.ProductionOrderId, ship.LocationId, ship.LocationKind,
            blueprint.BlueprintInstanceId,
            deposits = final.NewEdenIndustry.Deposits.Values,
            componentOrders = final.ModuleProduction.Orders.Count,
            ledgerRevision = final.ResourceLedger.Revision,
            balances = final.ResourceLedger.Balances.Values.Where(balance => balance.Quantity != 0),
            transactions = final.ResourceLedger.Transactions.Values.Select(entry =>
                new { entry.RequestId, entry.Operation, entry.Result })
        }, Json));

        if (profile is not null)
        {
            VerifyShipBoundCargo(profile, character, ship, time);
            return;
        }

        // Distinct volumes below are explicit fixture values, not the game's cargo catalog.
        var cargoOptions = new MeridianTypedCargoOptions
        {
            StationWarehouseVolumeM3 = 1m,
            PlanetWarehouseVolumeM3 = 10000m,
            Items = final.ResourceLedger.Balances.Values.Where(x => x.Quantity > 0)
                .Select(x => new MeridianCargoItemOptions
                {
                    ItemId = x.ItemId, Unit = x.Unit,
                    VolumeM3PerUnit = x.ItemId == "MAT_MINERAL_TAILINGS" ? 0.6m : 2m
                }).ToArray()
        };
        store.InitializeMeridianTypedCargo(cargoOptions);
        var outbound = new MeridianCargoRequest(Guid.NewGuid(), 2, "MAT_MINERAL_TAILINGS");
        var departure = store.ReserveMeridianCargo(account, character, outbound, true, time);
        Assert.Null(departure.Error);
        Assert.Equal("PU", departure.Shipment!.TypedItem!.Unit);
        Assert.Equal(678, Balance(Read(), character, "MAT_MINERAL_TAILINGS"));
        Assert.Equal("idempotency-conflict", store.ReserveMeridianCargo(account, character,
            outbound with { ItemId = null }, true, time).Error);
        for (int i = 0; i < 7; i++)
            store.AdvanceWorld(time = time.AddSeconds(15));
        var waiting = Assert.Single(store.GetMeridianLogistics(account, character).State!.Shipments);
        Assert.Equal("ARRIVED_AWAITING_STATION_CAPACITY", waiting.Status);
        Assert.Equal(MeridianLogistics.StationCargoTerminal, waiting.CurrentNode);
        Assert.Equal(2, ResourceLedger.Available(Read().ResourceLedger, "MAT_MINERAL_TAILINGS", "SHIPMENT",
            waiting.Id.ToString("N"), waiting.CurrentNode));
        Assert.Equal(0, Balance(Read(), character, "MAT_MINERAL_TAILINGS", MeridianLogistics.StationCargoTerminal));

        cargoOptions.StationWarehouseVolumeM3 = 1.2m;
        store = Open(industry);
        store.InitializeMeridianTypedCargo(cargoOptions);
        for (int i = 0; i < 4; i++)
            store.AdvanceWorld(time = time.AddSeconds(15));
        Assert.Equal("DELIVERED", store.ReserveMeridianCargo(account, character, outbound, true, time).Shipment!.Status);
        Assert.Equal(2, Balance(Read(), character, "MAT_MINERAL_TAILINGS", MeridianLogistics.StationCargoTerminal));
        Assert.Contains(store.GetMeridianLogistics(account, character).State!.CargoWorkOrders,
            order => order.Operation == "UNLOAD" && order.Status == "COMPLETED");

        var inbound = new MeridianCargoRequest(Guid.NewGuid(), 2, "MAT_MINERAL_TAILINGS");
        Assert.Null(store.ReserveMeridianCargo(account, character, inbound, false, time).Error);
        for (int i = 0; i < 8; i++)
            store.AdvanceWorld(time = time.AddSeconds(15));
        Assert.Equal("DELIVERED", store.ReserveMeridianCargo(account, character, inbound, false, time).Shipment!.Status);
        Assert.Contains(store.GetMeridianLogistics(account, character).State!.CargoWorkOrders,
            order => order.Operation == "LOAD" && order.Status == "COMPLETED");
        final = Read();
        Assert.Equal(680, Balance(final, character, "MAT_MINERAL_TAILINGS"));
        Assert.Equal(0, Balance(final, character, "MAT_MINERAL_TAILINGS", MeridianLogistics.StationCargoTerminal));
        Assert.All(final.ResourceLedger.Balances.Values.Where(x => x.OwnerType == "SHIPMENT"),
            balance => Assert.Equal(0, balance.Quantity));
        Assert.Null(ResourceLedger.ValidateInvariants(final.ResourceLedger));
        Assert.Single(store.ListMeridianShips(account, character));
        var delivered = store.GetMeridianLogistics(account, character).State!;
        evidence.WriteLine("RC60_CARGO " + JsonSerializer.Serialize(new
        {
            fixture = true,
            producedShipId = ship.Id,
            waiting,
            delivered.Shipments,
            delivered.CargoWorkOrders,
            ledgerRevision = final.ResourceLedger.Revision,
            workshopTailingsPu = Balance(final, character, "MAT_MINERAL_TAILINGS"),
            stationTailingsPu = Balance(final, character, "MAT_MINERAL_TAILINGS", MeridianLogistics.StationCargoTerminal),
            shipmentBalances = final.ResourceLedger.Balances.Values.Where(balance => balance.OwnerType == "SHIPMENT")
        }, Json));

        BlueprintInstance Grant(string id, string version)
        {
            var granted = store.GrantBlueprintFromTrustedSystem(account, character,
                new(Guid.NewGuid(), id, version, null, new("CONTRACT", "test-kern", Guid.NewGuid().ToString("N"))),
                time);
            Assert.Null(granted.Error);
            return granted.Blueprint!;
        }

        void ProduceComponent(string itemId)
        {
            var recipe = ShipModuleCatalog.FindBlueprint($"BP_{itemId}", "0.1")!;
            foreach (var input in recipe.Inputs.Where(x => x.Category == ResourceCategory.Component))
                for (int i = 0; i < input.Quantity; i++)
                    ProduceComponent(input.ItemId);

            var component = profile is null ? Grant(recipe.BlueprintId, recipe.Version)
                : BuyBlueprint(recipe.BlueprintId, recipe.Version);
            var result = store.RequestModuleProduction(account, character,
                new(Guid.NewGuid(), component.BlueprintInstanceId, "NEW_EDEN"), time);
            Assert.Null(result.Error);
            store.AdvanceModuleProduction(time = time.AddSeconds(tickSeconds));
            for (int i = 0; i < workTicks; i++)
                store.AdvanceModuleProduction(time = time.AddSeconds(tickSeconds));
            Assert.Equal("COMPLETED", store.GetModuleProductionOrder(account, character, result.ModuleOrder!.OrderId)!.State);
        }
    }

    [Fact]
    public async Task CompetingExtractionAndProcessingFailureConserveOreAndQuota()
    {
        var config = Industry([("IRON", 10)]);
        var store = Open(config);
        Guid character = CreatePilotWithPermit(store);
        var request = new NewEdenExtractRequest(Guid.NewGuid(), "TEST_IRON", 10);
        var parallel = Open(config);
        var results = await Task.WhenAll(Task.Run(() => store.ExtractNewEdenOre(account, character, request, Now)),
            Task.Run(() => parallel.ExtractNewEdenOre(account, character,
                request with { RequestId = Guid.NewGuid() }, Now)));
        Assert.Single(results, x => x.Error is null);
        Assert.Single(results, x => x.Error == "deposit-exhausted");
        Assert.Equal(10, Balance(Read(), character, "ORE_IRON"));

        var corrupted = Read();
        Assert.Null(ResourceLedger.Credit(corrupted.ResourceLedger, Guid.NewGuid(), "MAT_MINERAL_TAILINGS",
            ResourceCategory.Ore, "CHARACTER", character.ToString("N"), Warehouse, 1, "PU", Now));
        AccountStore.WriteSnapshot(path, corrupted, overwrite: true);
        var processing = new NewEdenProcessRequest(Guid.NewGuid(), "REFINE_ORE_IRON", "1", 1);
        Assert.Equal("resource-definition-conflict",
            store.ProcessNewEdenMaterials(account, character, processing, Now).Error);
        Assert.Equal(10, Balance(Read(), character, "ORE_IRON"));
        Assert.Equal(0, Balance(Read(), character, "METAL_IRON"));
        Assert.Equal(0, Assert.Single(Open(config).GetNewEdenDeposits(account, character)!).Deposit.RemainingPu);
    }

    [Fact]
    public void EmptyConfigurationCreatesNoStockAndReconfigurationDoesNotRefillADeposit()
    {
        var store = Open(new());
        Guid character = CreatePilotWithPermit(store);
        Assert.Empty(store.GetNewEdenDeposits(account, character)!);
        Assert.Empty(Read().ResourceLedger.Balances);

        var config = Industry([("IRON", 10)]);
        config.DailyExtractionLimitPu = 5;
        store = Open(config);
        var request = new NewEdenExtractRequest(Guid.NewGuid(), "TEST_IRON", 5);
        Assert.Null(store.ExtractNewEdenOre(account, character, request, Now).Error);
        Assert.Equal("request-id-conflict",
            store.ExtractNewEdenOre(account, character, request with { QuantityPu = 1 }, Now).Error);
        store = Open(config);
        Assert.Equal("quota-exhausted", store.ExtractNewEdenOre(account, character,
            request with { RequestId = Guid.NewGuid() }, Now).Error);
        Assert.Null(store.ExtractNewEdenOre(account, character,
            request with { RequestId = Guid.NewGuid() }, Now.AddDays(1)).Error);
        config.Deposits[0].InitialReservePu = 100;
        Assert.Throws<InvalidOperationException>(() => Open(config));
        Assert.Equal(0, Read().NewEdenIndustry.Deposits["TEST_IRON"].RemainingPu);
    }

    private void VerifyShipBoundCargo(NewEdenKernProfile profile, Guid character, MeridianShipSnapshot ship,
        DateTimeOffset time)
    {
        const string item = "MAT_MINERAL_TAILINGS";
        string hold = Assert.IsType<string>(ship.CargoHoldId);
        Assert.Equal(100, ship.CargoHoldVolumeM3);
        profile.Cargo.StationWarehouseVolumeM3 = 0.5m;
        AccountStore store = Reopen();
        var request = new MeridianCargoRequest(Guid.NewGuid(), 2, item, ship.Id, hold);
        var stock = store.GetMeridianStationOverview(account, character).Overview!.CargoStock;
        Assert.Contains(stock, entry => entry is { ItemId: item, LocationId: Warehouse, Available: 680 });

        var strangerAccount = Guid.NewGuid();
        var (stranger, _) = store.Create(strangerAccount, new("Visiting Pilot", false, 0, 0, 0));
        Assert.Equal("ship-not-owned", store.ReserveMeridianCargo(strangerAccount, stranger!.Id, request, true, time).Error);
        Assert.Empty(store.GetMeridianStationOverview(strangerAccount, stranger.Id).Overview!.CargoStock);
        Assert.Equal("invalid-meridian-cargo-request", store.ReserveMeridianCargo(account, character,
            request with { HoldId = "ANOTHER_HOLD" }, true, time).Error);
        Assert.Equal("cargo-hold-capacity", store.ReserveMeridianCargo(account, character,
            request with { Quantity = 201 }, true, time).Error);

        var secondStore = Reopen();
        var competing = new (MeridianCargoShipmentSnapshot? Shipment, string? Error)[2];
        var firstFullRequest = request with { RequestId = Guid.NewGuid(), Quantity = 200 };
        var secondFullRequest = firstFullRequest with { RequestId = Guid.NewGuid() };
        Parallel.Invoke(
            () => competing[0] = store.ReserveMeridianCargo(account, character, firstFullRequest, true, time),
            () => competing[1] = secondStore.ReserveMeridianCargo(account, character, secondFullRequest, true, time));
        var full = Assert.Single(competing, result => result.Error is null).Shipment!;
        Assert.Single(competing, result => result.Error == "cargo-hold-capacity");
        Assert.Equal("cargo-hold-capacity", store.ReserveMeridianCargo(account, character, request, true, time).Error);
        Tick(1);
        Assert.Equal(480, Balance(Read(), character, item));
        Assert.Equal("CANCELLED", store.CancelKernCargo(account, character, full.Id, time).Shipment!.Status);
        Assert.Equal("CANCELLED", store.CancelKernCargo(account, character, full.Id, time).Shipment!.Status);
        Assert.Equal(680, Balance(Read(), character, item));

        request = request with { FirstVoyage = true };
        var batch = store.ReserveMeridianCargo(account, character, request, true, time).Shipment!;
        Assert.Equal(ship.Id, batch.ShipId);
        Assert.Equal(character, batch.OwnerCharacterId);
        Assert.Equal(hold, batch.HoldId);
        Assert.Equal(batch.Id, store.ReserveMeridianCargo(account, character, request, true, time).Shipment!.Id);
        Assert.Equal("idempotency-conflict", store.ReserveMeridianCargo(account, character,
            request with { ShipId = null, HoldId = null }, true, time).Error);

        var flight = new MeridianNavigationRequest(Guid.NewGuid(), EternalGalaxy.KernNetwork.Meridian);
        Assert.Equal("ship-cargo-not-ready-for-navigation",
            store.RequestMeridianNavigation(account, character, ship.Id, flight, time).Error);
        Tick(5);
        Assert.Equal(2, HoldQuantity());
        Assert.True(Snapshot().LoadedOnShip);
        Assert.Equal("ship-cargo-already-loaded", store.CancelKernCargo(account, character, batch.Id, time).Error);
        Assert.Null(store.RequestMeridianNavigation(account, character, ship.Id, flight, time).Error);
        Tick(1);
        store.AdvanceWorld(time); // Duplicate tick while the ship is still in transit.
        Assert.Equal("TRANSIT", store.GetMeridianShip(account, character, ship.Id)!.LocationKind);
        var helios = HeliosSystemEphemeris.LoadDefault().At(0);
        var firstPose = Assert.Single(store.ReadHeliosTraffic(account, helios, time));
        var laterPose = Assert.Single(store.ReadHeliosTraffic(strangerAccount, helios, time.AddSeconds(5)));
        Assert.True(firstPose.OwnedByViewer);
        Assert.False(laterPose.OwnedByViewer);
        Assert.Equal(ship.Id, laterPose.ShipId);
        Assert.Equal(firstPose.OrderId, laterPose.OrderId);
        Assert.NotEqual(firstPose.PositionAu, laterPose.PositionAu);
        Assert.Equal(1, laterPose.Forward.LengthSquared, 10);
        store = Reopen();
        Assert.Equal(2, HoldQuantity());
        Tick(3);
        Assert.Equal(EternalGalaxy.KernNetwork.Meridian, store.GetMeridianShip(account, character, ship.Id)!.LocationId);
        Assert.Empty(store.ReadHeliosTraffic(strangerAccount, helios, time));
        Assert.Equal(0, Balance(Read(), character, item, MeridianLogistics.StationCargoTerminal));

        var docking = store.RequestMeridianDocking(account, character, ship.Id, Guid.NewGuid(), time);
        Assert.Null(docking.Error);
        Tick(5);
        var waiting = Snapshot();
        Assert.Equal("ARRIVED_AWAITING_STATION_CAPACITY", waiting.Status);
        Assert.Equal(2, HoldQuantity());
        Assert.Equal("ship-cargo-awaiting-unload", store.RequestMeridianDeparture(account, character, ship.Id, time).Error);

        profile.Cargo.StationWarehouseVolumeM3 = 1m;
        store = Reopen();
        Tick(4);
        store.AdvanceWorld(time);
        Assert.Equal("DELIVERED", Snapshot().Status);
        Guid payment = Assert.IsType<Guid>(Snapshot().VoyageReceiptId);
        Assert.False(Snapshot().VoyageReturned);
        Assert.False(Snapshot().LoadedOnShip);
        Assert.Equal(0, HoldQuantity());
        var final = Read();
        Assert.Equal(678, Balance(final, character, item));
        Assert.Equal(2, Balance(final, character, item, MeridianLogistics.StationCargoTerminal));
        Assert.All(final.ResourceLedger.Balances.Values.Where(x => x.OwnerType == "SHIPMENT"),
            balance => Assert.Equal(0, balance.Quantity));
        Assert.Null(ResourceLedger.ValidateInvariants(final.ResourceLedger));
        var state = store.GetMeridianLogistics(account, character).State!;
        Assert.Equal(2, state.CargoWorkOrders.Count(x => x.ShipmentId == batch.Id && x.Status == "COMPLETED"));
        evidence.WriteLine("RC62_CARGO " + JsonSerializer.Serialize(new
        {
            ship.Id, ship.ProductionOrderId, hold, waiting, delivered = Snapshot(), docking.Order,
            route = MeridianLogistics.CargoRoute(batch.Direction), workOrders = state.CargoWorkOrders,
            sourcePu = Balance(final, character, item), holdPu = HoldQuantity(),
            stationPu = Balance(final, character, item, MeridianLogistics.StationCargoTerminal),
            ledger = final.ResourceLedger.Transactions.Values.Where(x =>
                x.Operation == "TRANSFER" || x.Operation.StartsWith("MERIDIAN", StringComparison.Ordinal))
        }, Json));

        var returnRequest = request with { RequestId = Guid.NewGuid(), FirstVoyage = false };
        var inbound = store.ReserveMeridianCargo(account, character, returnRequest, false, time).Shipment!;
        Assert.Equal("ship-cargo-awaiting-load", store.RequestMeridianDeparture(account, character, ship.Id, time).Error);
        Tick(2);
        Assert.Equal(2, ResourceLedger.Available(Read().ResourceLedger, item, "SHIPMENT", inbound.Id.ToString("N"), hold));
        Assert.Null(store.RequestMeridianDeparture(account, character, ship.Id, time).Error);
        Tick(2);
        var returnNavigation = new MeridianNavigationRequest(Guid.NewGuid(), MeridianLogistics.PlanetMainSpaceport);
        Assert.Null(store.RequestMeridianNavigation(account, character, ship.Id, returnNavigation, time).Error);
        Tick(2);
        Assert.Equal("TRANSIT", store.GetMeridianShip(account, character, ship.Id)!.LocationKind);
        store = Reopen();
        Tick(3);
        Assert.Equal("SURFACE", store.GetMeridianShip(account, character, ship.Id)!.LocationKind);
        Assert.True(Snapshot().VoyageReturned);
        Assert.Equal(payment, Snapshot().VoyageReceiptId);
        profile.Cargo.PlanetWarehouseVolumeM3 = 100m;
        store = Reopen();
        Tick(5);
        var waitingForWorkshop = store.ReserveMeridianCargo(account, character, returnRequest, false, time).Shipment!;
        Assert.Equal("ARRIVED_AWAITING_PLANET_CAPACITY", waitingForWorkshop.Status);
        Assert.Equal(678, Balance(Read(), character, item));
        Assert.Equal(2, ResourceLedger.Available(Read().ResourceLedger, item, "SHIPMENT",
            inbound.Id.ToString("N"), Warehouse));
        profile.Cargo.PlanetWarehouseVolumeM3 = 10000m;
        store = Reopen();
        Tick(1);
        var returned = store.ReserveMeridianCargo(account, character, returnRequest, false, time).Shipment!;
        Assert.Equal("DELIVERED", returned.Status);
        Assert.Equal(inbound.Id, returned.Id);
        Assert.Equal(ship.Id, returned.ShipId);
        Assert.Equal(hold, returned.HoldId);
        Assert.Equal(680, Balance(Read(), character, item));
        Assert.Equal(0, Balance(Read(), character, item, MeridianLogistics.StationCargoTerminal));
        final = Read();
        Assert.Equal(2, final.ResourceLedger.Transactions.Values.Count(tx => tx.Operation == "CREDIT_SETTLEMENT"));
        Assert.All(final.ResourceLedger.Balances.Values.Where(x => x.OwnerType == "SHIPMENT"),
            balance => Assert.Equal(0, balance.Quantity));
        Assert.Null(ResourceLedger.ValidateInvariants(final.ResourceLedger));
        state = store.GetMeridianLogistics(account, character).State!;
        Assert.Equal(2, state.CargoWorkOrders.Count(x => x.ShipmentId == returned.Id && x.Status == "COMPLETED"));
        evidence.WriteLine("RC62_CARGO_RETURN " + JsonSerializer.Serialize(new
        {
            ship.Id, ship.ProductionOrderId, hold, waitingForWorkshop, returned,
            route = MeridianLogistics.CargoRoute(returned.Direction),
            workOrders = state.CargoWorkOrders.Where(x => x.ShipmentId == returned.Id),
            sourcePu = Balance(final, character, item),
            holdPu = ResourceLedger.Available(final.ResourceLedger, item, "SHIPMENT", returned.Id.ToString("N"), hold),
            stationPu = Balance(final, character, item, MeridianLogistics.StationCargoTerminal),
            ledger = final.ResourceLedger.Transactions.Values.Where(x =>
                x.Operation == "TRANSFER" || x.Operation.StartsWith("MERIDIAN", StringComparison.Ordinal))
        }, Json));

        store.RequireProducedFirstKern = true;
        var regional = store.ClaimStarterKern(account, character, time).State!;
        Assert.Equal(ship.Id, regional.ShipId);
        Assert.Single(store.ListMeridianShips(account, character));
        var regionalRequest = new KernDispatchRequest(Guid.NewGuid(), "NE-CITY-002", false, item, 1);
        Assert.Equal("LOADING", store.DispatchStarterKern(account, character, regionalRequest, time).State!.Trip!.Status);
        store = Reopen();
        Tick(6);
        Assert.Equal("ARRIVED", store.ReadKernService(account, character, time).State!.Trip!.Status);
        Assert.Equal("NE-CITY-002", store.ChangeKernSurfaceMode(account, character,
            new(regionalRequest.RequestId, "exit"), time).State!.SurfaceVisit!.Site);
        store = Reopen();
        Assert.NotNull(store.ReadKernService(account, character, time).State!.SurfaceVisit);
        Assert.Null(store.ChangeKernSurfaceMode(account, character,
            new(regionalRequest.RequestId, "board"), time).State!.SurfaceVisit);

        AccountStore Reopen()
        {
            var next = Open(profile.Industry, profile.Site);
            next.InitializeMeridian(new(), time);
            next.InitializeMeridianTypedCargo(profile.Cargo);
            return next;
        }
        void Tick(int count)
        {
            for (int i = 0; i < count; i++)
                store.AdvanceWorld(time = time.AddSeconds(15));
        }
        decimal HoldQuantity() => ResourceLedger.Available(Read().ResourceLedger, item, "SHIPMENT",
            batch.Id.ToString("N"), hold);
        MeridianCargoShipmentSnapshot Snapshot() => store.GetMeridianLogistics(account, character)
            .State!.Shipments.Single(x => x.Id == batch.Id);
    }

    private Guid CreatePilotWithPermit(AccountStore store)
    {
        var (pilot, error) = store.Create(account, new("Kern Pilot", false, 0, 0, 0));
        Assert.Null(error);
        Guid character = pilot!.Id;
        var state = store.Eden(account, character, Now).State!;
        Assert.Null(store.Eden(account, character, Now, new("office", "permit", state.Revision)).Error);
        return character;
    }

    private static NewEdenIndustryOptions Industry((string Ore, int Quantity)[] ores) => new()
    {
        DailyExtractionLimitPu = ores.Sum(x => x.Quantity),
        Deposits = ores.Select((entry, index) => new NewEdenDepositOptions
        {
            DepositId = $"TEST_{entry.Ore}",
            OreItemId = $"ORE_{entry.Ore}",
            RegionId = "SYNTHETIC_KERN_GEOLOGY",
            Latitude = index,
            Longitude = index,
            Accessible = true,
            InitialReservePu = entry.Quantity
        }).ToArray()
    };

    private AccountStore Open(NewEdenIndustryOptions industry, ProductionSiteOptions? site = null)
    {
        var store = new AccountStore(path, null);
        store.InitializeShipProduction(new()
        {
            Sites =
            [
                site ?? new()
                {
                    SiteId = "NEW_EDEN", InputLocationId = Warehouse, DeliveryLocationId = Warehouse,
                    EquipmentOperational = true, ConcurrentOrders = 1, TickSeconds = 1, WorkTicks = 1,
                    StaffedShiftsUtc = [new() { StartMinute = 0, EndMinute = 1440 }],
                    EnableMaterialProcessing = true, EnableComponentProduction = true
                }
            ]
        }, Now);
        store.InitializeNewEdenIndustry(industry);
        return store;
    }

    private AccountStore.StoreData Read() =>
        JsonSerializer.Deserialize<AccountStore.StoreData>(File.ReadAllText(path), Json)!;

    private static decimal Balance(AccountStore.StoreData data, Guid character, string itemId, string location = Warehouse) =>
        ResourceLedger.Available(data.ResourceLedger, itemId, "CHARACTER", character.ToString("N"), location);

    public void Dispose()
    {
        if (File.Exists(path)) File.Delete(path);
    }
}
