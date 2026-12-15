using System.Text.Json;
using EternalGalaxy.Server;
using Xunit;

namespace EternalGalaxy.Server.Tests;

public sealed class NewEdenIndustryTests : IDisposable
{
    private static readonly DateTimeOffset Now = new(2026, 12, 14, 10, 0, 0, TimeSpan.Zero);
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private const string Warehouse = "NEW_EDEN_WORKSHOP_WAREHOUSE";
    private readonly string path = Path.Combine(Path.GetTempPath(), $"eg-kern-industry-{Guid.NewGuid():N}.json");
    private readonly Guid account = Guid.NewGuid();

    [Fact]
    public void FiniteDepositsProduceOneKernThroughExistingLedgerAndShipRegistry()
    {
        (string Ore, int Quantity)[] ores =
        [
            ("IRON", 640), ("CARBON", 20), ("NICKEL", 120), ("CHROMIUM", 40), ("COBALT", 20),
            ("TUNGSTEN", 30), ("TITANIUM", 300), ("ALUMINUM", 180), ("VANADIUM", 20),
            ("MAGNESIUM", 10), ("SILICON", 80), ("COPPER", 110), ("RARE_EARTH", 80), ("PLATINUM", 10)
        ];
        // Geologic coordinates and operational limits below are isolated test fixtures.
        var industry = Industry(ores);
        var store = Open(industry);
        Guid character = CreatePilotWithPermit(store);
        Assert.Empty(Read().ResourceLedger.Balances);

        foreach (var (ore, quantity) in ores)
        {
            var extraction = new NewEdenExtractRequest(Guid.NewGuid(), $"TEST_{ore}", quantity);
            var mined = store.ExtractNewEdenOre(account, character, extraction, Now);
            Assert.Null(mined.Error);
            Assert.Equal(0, mined.Industry!.Deposit!.RemainingPu);
            Assert.Equal(quantity, Balance(Read(), character, $"ORE_{ore}"));
            Assert.Equal("deposit-exhausted", store.ExtractNewEdenOre(account, character,
                extraction with { RequestId = Guid.NewGuid(), QuantityPu = 1 }, Now).Error);
            store = Open(industry);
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

        store = Open(industry);
        var blueprint = Grant(kern.BlueprintId, kern.Version);
        var request = new BuildOrderRequest(Guid.NewGuid(), blueprint.BlueprintInstanceId, "NEW_EDEN");
        var build = store.RequestShipBuild(account, character, request, time).Order!;
        store.AdvanceShipProduction(time = time.AddSeconds(1)); // Queued.
        store.AdvanceShipProduction(time = time.AddSeconds(1)); // Started.
        store = Open(industry);
        store.AdvanceShipProduction(time = time.AddSeconds(1)); // Ready.
        store.AdvanceShipProduction(time = time.AddSeconds(1)); // Registered.
        store.AdvanceShipProduction(time = time.AddSeconds(1));
        Assert.Equal(build.BuildOrderId, store.RequestShipBuild(account, character, request, time).Order!.BuildOrderId);
        Assert.Equal("blueprint-unavailable", store.RequestShipBuild(account, character,
            request with { RequestId = Guid.NewGuid() }, time).Error);

        var ship = Assert.Single(store.ListMeridianShips(account, character));
        Assert.Equal("INDUSTRIAL_KERN", ship.VariantId);
        Assert.Equal(build.BuildOrderId, ship.ProductionOrderId);
        Assert.Equal("SURFACE", ship.LocationKind);
        var final = Read();
        Assert.Equal("CONSUMED", final.ShipProduction.Blueprints[blueprint.BlueprintInstanceId].State);
        Assert.Null(ResourceLedger.ValidateInvariants(final.ResourceLedger));
        Assert.All(final.NewEdenIndustry.Deposits.Values, deposit => Assert.Equal(0, deposit.RemainingPu));
        Assert.All(final.ResourceLedger.Balances.Values, balance => Assert.Equal(0, balance.Reserved));
        Assert.All(kern.Inputs, input => Assert.Equal(0, Balance(final, character, input.ItemId)));
        Assert.Equal(680, Balance(final, character, "MAT_MINERAL_TAILINGS"));
        Assert.Equal(253, final.ResourceLedger.Balances.Values.Where(x => x.Category == ResourceCategory.Alloy)
            .Sum(x => x.Quantity));
        Assert.Equal(86, final.ModuleProduction.Orders.Count);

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

            var component = Grant(recipe.BlueprintId, recipe.Version);
            var result = store.RequestModuleProduction(account, character,
                new(Guid.NewGuid(), component.BlueprintInstanceId, "NEW_EDEN"), time);
            Assert.Null(result.Error);
            store.AdvanceModuleProduction(time = time.AddSeconds(1));
            store.AdvanceModuleProduction(time = time.AddSeconds(1));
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

    private AccountStore Open(NewEdenIndustryOptions industry)
    {
        var store = new AccountStore(path, null);
        store.InitializeShipProduction(new()
        {
            Sites =
            [
                new()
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

    private static decimal Balance(AccountStore.StoreData data, Guid character, string itemId) =>
        ResourceLedger.Available(data.ResourceLedger, itemId, "CHARACTER", character.ToString("N"), Warehouse);

    public void Dispose()
    {
        if (File.Exists(path)) File.Delete(path);
    }
}
