using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using EternalGalaxy.Server;
using Xunit;

namespace EternalGalaxy.Server.Tests;

public sealed class ShipModuleFittingProductionTests : IDisposable
{
    private static readonly DateTimeOffset Now = new(2026, 12, 14, 10, 0, 0, TimeSpan.Zero);
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private readonly string path = Path.Combine(Path.GetTempPath(), $"eg-module-fit-{Guid.NewGuid():N}.json");
    private readonly Guid account = Guid.NewGuid();
    private readonly Guid buyerAccount = Guid.NewGuid();
    private readonly Guid character;
    private readonly Guid buyerCharacter;
    private const string Delivery = "MERIDIAN_ORBIT_TEST";
    private const string Input = MeridianLogistics.StationCargoTerminal;

    public ShipModuleFittingProductionTests()
    {
        var store = new AccountStore(path, null);
        character = CreatePilot(store, account, "Module Builder");
        buyerCharacter = CreatePilot(store, buyerAccount, "Module Buyer");
    }

    [Fact]
    public void FittingProfilesCoverEveryCanonicalHullAndMatchAcceptedSlotMatrix()
    {
        Assert.Equal(MeridianShipClassCatalog.ClassIds.OrderBy(x => x, StringComparer.Ordinal),
            ShipFittingCatalog.AllProfiles.Select(x => x.ClassId).OrderBy(x => x, StringComparer.Ordinal));
        Assert.Equal(34, ShipModuleCatalog.All.Count);
        Assert.Equal(53, ShipModuleCatalog.Blueprints.Count);
        var expectedSlots = new Dictionary<string, int[]>(StringComparer.Ordinal)
        {
            ["SHUTTLE"] = [0, 1, 2, 1, 0],
            ["FIGHTER"] = [3, 1, 2, 0, 2],
            ["INTERCEPTOR"] = [3, 2, 2, 0, 2],
            ["CORVETTE"] = [3, 2, 3, 1, 1],
            ["FRIGATE"] = [4, 3, 3, 1, 1],
            ["DESTROYER"] = [5, 3, 3, 2, 2],
            ["CRUISER"] = [6, 4, 4, 2, 2],
            ["HEAVY_CRUISER"] = [7, 4, 4, 2, 3],
            ["BATTLESHIP"] = [8, 5, 5, 3, 3],
            ["TRANSPORTER"] = [1, 3, 5, 4, 0],
            ["MINER"] = [2, 3, 4, 4, 0],
            ["EXPLORER"] = [2, 4, 3, 3, 0],
            ["SCIENCE"] = [2, 4, 4, 3, 1],
            ["ENGINEERING"] = [2, 4, 5, 4, 1],
            ["INDUSTRIAL"] = [3, 4, 5, 5, 1],
            ["KBT"] = [6, 5, 5, 5, 3],
            ["CARRIER"] = [4, 6, 5, 4, 5],
            ["DREADNOUGHT"] = [10, 6, 6, 4, 5]
        };
        foreach (var profile in ShipFittingCatalog.AllProfiles)
        {
            Assert.Equal(expectedSlots[profile.ClassId], new[]
            {
                profile.WeaponSlots, profile.MediumSlots, profile.SmallSlots,
                profile.EngineeringRigSlots, profile.CombatRigSlots
            });
            Assert.True(profile.PwrBudget > 0);
            Assert.True(profile.CpuBudget > 0);
            Assert.True(profile.HeatBudget > 0);
            Assert.Equal(profile.WeaponSlots + profile.MediumSlots + profile.SmallSlots
                + profile.EngineeringRigSlots + profile.CombatRigSlots,
                ShipFittingCatalog.Slots(profile).Count);
        }

        var transporter = ShipFittingCatalog.FindProfile("TRANSPORTER")!;
        Assert.Equal(1, transporter.WeaponSlots);
        Assert.Equal(3, transporter.MediumSlots);
        Assert.Equal(5, transporter.SmallSlots);
        Assert.Equal(4, transporter.EngineeringRigSlots);
        Assert.Equal(0, transporter.CombatRigSlots);
        Assert.True(ShipModuleCatalog.IsClassCompatible(ShipModuleCatalog.Find("MODULE_COMBAT_RIG_S")!, "FIGHTER"));
        Assert.False(ShipModuleCatalog.IsClassCompatible(ShipModuleCatalog.Find("MODULE_CARGO_GOODS_M")!, "FIGHTER"));
    }

    [Fact]
    public void ModuleAndComponentBlueprintsUseTypedExistingBomInputs()
    {
        Assert.Equal(34, ShipModuleCatalog.Blueprints.Count(x => x.ProductCategory == ResourceCategory.Module));
        Assert.Equal(19, ShipModuleCatalog.Blueprints.Count(x => x.ProductCategory == ResourceCategory.Component));
        var componentIds = ShipProductionCatalog.ComponentIds
            .Concat(["COMP_WEAPON_ASSEMBLY", "COMP_SHIELD_EMITTER", "COMP_REPAIR_ASSEMBLY"])
            .ToHashSet(StringComparer.Ordinal);

        foreach (var blueprint in ShipModuleCatalog.Blueprints)
        {
            Assert.Equal("0.1", blueprint.Version);
            Assert.Equal("MERIDIAN", blueprint.SiteId);
            Assert.Equal("EA", blueprint.ProductUnit);
            Assert.Equal(1, blueprint.ProductQuantity);
            Assert.NotEmpty(blueprint.Inputs);
            foreach (var input in blueprint.Inputs)
            {
                Assert.Contains(input.Unit, new[] { "EA", "PU", "GU" });
                Assert.True(input.Quantity > 0);
                if (input.Category == ResourceCategory.Component)
                    Assert.Contains(input.ItemId, componentIds);
                else
                {
                    Assert.Contains(input.Category, new[]
                    {
                        ResourceCategory.Metal, ResourceCategory.Alloy, ResourceCategory.Material
                    });
                    Assert.Contains(input.ItemId, ShipProductionCatalog.MaterialIds);
                }
            }
        }
    }


    [Fact]
    public void TypedMaterialsCanProduceAComponentThenThatComponentCanProduceAModule()
    {
        var options = Options();
        options.Sites[0].DeliveryLocationId = Input;
        var store = Open(options);

        var componentBp = ShipModuleCatalog.FindBlueprint("BP_COMP_WEAPON_ASSEMBLY", "0.1")!;
        var componentInstance = store.GrantBlueprintFromTrustedSystem(account, character,
            new(Guid.NewGuid(), componentBp.BlueprintId, componentBp.Version, null,
                new("RESEARCH", "component-lab", Guid.NewGuid().ToString("N"))), Now).Blueprint!;
        Supply(componentBp);
        var componentOrder = store.RequestModuleProduction(account, character,
            new(Guid.NewGuid(), componentInstance.BlueprintInstanceId, "MERIDIAN"), Now).ModuleOrder!;
        store.AdvanceModuleProduction(Now.AddSeconds(1));
        store.AdvanceModuleProduction(Now.AddSeconds(6));
        store.AdvanceModuleProduction(Now.AddSeconds(12));
        Assert.Equal("COMPLETED", Open().GetModuleProductionOrder(account, character, componentOrder.OrderId)!.State);
        Assert.Equal(1m, ResourceLedger.Available(Read().ResourceLedger, "COMP_WEAPON_ASSEMBLY",
            "CHARACTER", character.ToString("N"), Input));

        var moduleBp = ShipModuleCatalog.FindBlueprint("BP_MODULE_WEAPON_S", "0.1")!;
        var moduleInstance = Open(options).GrantBlueprintFromTrustedSystem(account, character,
            new(Guid.NewGuid(), moduleBp.BlueprintId, moduleBp.Version, null,
                new("CONTRACT", "weapon-module", Guid.NewGuid().ToString("N"))), Now.AddSeconds(13)).Blueprint!;
        foreach (var input in moduleBp.Inputs.Where(x => x.ItemId != "COMP_WEAPON_ASSEMBLY"))
            Credit(input.ItemId, input.Category, input.Unit, input.Quantity);
        var moduleOrder = Open(options).RequestModuleProduction(account, character,
            new(Guid.NewGuid(), moduleInstance.BlueprintInstanceId, "MERIDIAN"), Now.AddSeconds(13)).ModuleOrder!;
        store = Open(options);
        store.AdvanceModuleProduction(Now.AddSeconds(14));
        store.AdvanceModuleProduction(Now.AddSeconds(19));
        store.AdvanceModuleProduction(Now.AddSeconds(25));
        Assert.Equal("COMPLETED", Open(options).GetModuleProductionOrder(account, character, moduleOrder.OrderId)!.State);
        Assert.Equal(1m, ResourceLedger.Available(Read().ResourceLedger, "MODULE_WEAPON_S",
            "CHARACTER", character.ToString("N"), Input));
    }

    [Fact]
    public void ModuleProductionReservesConsumesBlueprintAndCreditsOneItemToLedger()
    {
        var blueprintDefinition = ShipModuleCatalog.FindBlueprint("BP_MODULE_CARGO_ORE_M", "0.1")!;
        var store = Open();
        var instance = store.GrantBlueprintFromTrustedSystem(account, character,
            new(Guid.NewGuid(), blueprintDefinition.BlueprintId, blueprintDefinition.Version, null,
                new("CONTRACT", "module-test", Guid.NewGuid().ToString("N"))), Now).Blueprint!;
        Supply(blueprintDefinition);

        var request = new ModuleBuildRequest(Guid.NewGuid(), instance.BlueprintInstanceId, "MERIDIAN");
        var order = store.RequestModuleProduction(account, character, request, Now).ModuleOrder!;
        Assert.Equal("MATERIALS_RESERVED", order.State);
        AssertInputs(blueprintDefinition, reserved: true, consumed: false);

        store.AdvanceModuleProduction(Now.AddSeconds(1));
        Assert.Equal("IN_PROGRESS", Open().GetModuleProductionOrder(account, character, order.OrderId)!.State);
        Assert.Equal("CONSUMED", Read().ShipProduction.Blueprints[instance.BlueprintInstanceId].State);
        AssertInputs(blueprintDefinition, reserved: false, consumed: true);

        store.AdvanceModuleProduction(Now.AddSeconds(6));
        Assert.Equal(1, Open().GetModuleProductionOrder(account, character, order.OrderId)!.CompletedTicks);
        store.AdvanceModuleProduction(Now.AddSeconds(12));
        var completed = Open().GetModuleProductionOrder(account, character, order.OrderId)!;
        Assert.Equal("COMPLETED", completed.State);
        Assert.Equal(1m, ResourceLedger.Available(Read().ResourceLedger, "MODULE_CARGO_ORE_M",
            "CHARACTER", character.ToString("N"), Delivery));
        Assert.Equal(0m, ResourceLedger.Available(Read().ResourceLedger, "MODULE_CARGO_ORE_M",
            "CHARACTER", character.ToString("N"), Input));
        AssertInputs(blueprintDefinition, reserved: false, consumed: true);
        Assert.Equal(0, Read().ResourceLedgerMigrationVersion);
    }

    [Theory]
    [InlineData(true, "EA", false, false, "resource-definition-conflict")]
    [InlineData(false, "PU", false, false, "resource-definition-conflict")]
    [InlineData(false, "EA", true, false, "resource-quantity-out-of-range")]
    [InlineData(true, "EA", false, true, "resource-definition-conflict")]
    public void FailedModuleOutputCreditRemainsPendingAndRetriesWithoutRepeatingInputs(
        bool mismatchedCategory, string unit, bool atLimit, bool legacy, string error)
    {
        var definition = ShipModuleCatalog.FindBlueprint("BP_MODULE_CARGO_ORE_M", "0.1")!;
        var store = Open();
        var instance = store.GrantBlueprintFromTrustedSystem(account, character,
            new(Guid.NewGuid(), definition.BlueprintId, definition.Version, null,
                new("CONTRACT", "module-output-recovery", Guid.NewGuid().ToString("N"))), Now).Blueprint!;
        Supply(definition);

        var data = Read();
        Assert.Null(ResourceLedger.Credit(data.ResourceLedger, Guid.NewGuid(), definition.ProductItemId,
            mismatchedCategory ? ResourceCategory.Component : ResourceCategory.Module,
            "CHARACTER", character.ToString("N"), Delivery,
            atLimit ? decimal.MaxValue : 1m, unit, Now, "SYNTHETIC_CONFLICT"));
        AccountStore.WriteSnapshot(path, data, overwrite: true);

        var request = new ModuleBuildRequest(Guid.NewGuid(), instance.BlueprintInstanceId, "MERIDIAN");
        var order = Open().RequestModuleProduction(account, character, request, Now).ModuleOrder!;
        Open().AdvanceModuleProduction(Now.AddSeconds(1));
        Open().AdvanceModuleProduction(Now.AddSeconds(6));
        Open().AdvanceModuleProduction(Now.AddSeconds(12));

        var pending = Open().GetModuleProductionOrder(account, character, order.OrderId)!;
        Assert.Equal("OUTPUT_PENDING", pending.State);
        Assert.Equal(error, pending.Reason);
        Assert.Equal(order.WorkTicks, pending.CompletedTicks);
        Assert.Null(pending.NextWorkAt);
        AssertInputs(definition, reserved: false, consumed: true);
        data = Read();
        var consumed = data.ShipProduction.Blueprints[instance.BlueprintInstanceId];
        Assert.Equal("CONSUMED", consumed.State);
        long ledgerRevision = data.ResourceLedger.Revision;
        if (legacy)
        {
            data.ModuleProduction.Orders[order.OrderId] = pending with
            {
                State = "FAILED",
                NextWorkAt = pending.UpdatedAt,
                History = [.. pending.History.SkipLast(1), new("FAILED", pending.UpdatedAt, error)]
            };
            AccountStore.WriteSnapshot(path, data, overwrite: true);
        }

        Open().AdvanceModuleProduction(Now.AddSeconds(13));
        var retried = Open().GetModuleProductionOrder(account, character, order.OrderId)!;
        Assert.Equal("OUTPUT_PENDING", retried.State);
        Assert.Equal(error, retried.Reason);
        Assert.Equal(order.WorkTicks, retried.CompletedTicks);
        Assert.Equal(pending.StartedAt, retried.StartedAt);
        Assert.Single(retried.History, x => x.State == "OUTPUT_PENDING");
        Assert.Equal(ledgerRevision, Read().ResourceLedger.Revision);

        var other = ShipModuleCatalog.FindBlueprint("BP_COMP_WEAPON_ASSEMBLY", "0.1")!;
        Supply(other);
        var otherOrder = Open().RequestModuleProduction(account, character,
            new(Guid.NewGuid(), Grant(Open(), other).BlueprintInstanceId, "MERIDIAN"), Now.AddSeconds(13)).ModuleOrder!;
        Open().AdvanceModuleProduction(Now.AddSeconds(14));
        Assert.Equal("IN_PROGRESS", Open().GetModuleProductionOrder(account, character, otherOrder.OrderId)!.State);

        // Remove the synthetic conflict and verify that the deterministic output receipt is written once.
        data = Read();
        data.ResourceLedger.Balances.Remove(ResourceLedgerState.Key(definition.ProductItemId,
            "CHARACTER", character.ToString("N"), Delivery));
        AccountStore.WriteSnapshot(path, data, overwrite: true);

        Open().AdvanceModuleProduction(Now.AddSeconds(15));
        var completed = Open().GetModuleProductionOrder(account, character, order.OrderId)!;
        Assert.Equal("COMPLETED", completed.State);
        Assert.Null(completed.Reason);
        Assert.Equal(order.WorkTicks, completed.CompletedTicks);
        Open().AdvanceModuleProduction(Now.AddSeconds(15));
        Open().AdvanceModuleProduction(Now.AddSeconds(16));
        var replay = Open().RequestModuleProduction(account, character, request, Now.AddSeconds(16));
        Assert.Equal(order.OrderId, replay.ModuleOrder!.OrderId);
        Assert.Equal("COMPLETED", Open().GetModuleProductionOrder(account, character, order.OrderId)!.State);

        var outputLedger = Read().ResourceLedger;
        Assert.Equal(1m, ResourceLedger.Available(outputLedger, definition.ProductItemId,
            "CHARACTER", character.ToString("N"), Delivery));
        var outputBalance = outputLedger.Balances[ResourceLedgerState.Key(definition.ProductItemId,
            "CHARACTER", character.ToString("N"), Delivery)];
        Assert.Equal(definition.ProductCategory, outputBalance.Category);
        Assert.Equal(definition.ProductUnit, outputBalance.Unit);
        var output = Assert.Single(outputLedger.Transactions.Values, x => x.Operation == "MODULE_PRODUCTION_OUTPUT");
        Assert.Equal(ExpectedLedgerRequest(order.OrderId, "OUTPUT", definition.ProductItemId), output.RequestId);
        Assert.Equal(consumed, Read().ShipProduction.Blueprints[instance.BlueprintInstanceId]);
        AssertInputs(definition, reserved: false, consumed: true);
        Assert.Null(ResourceLedger.ValidateInvariants(Read().ResourceLedger));
    }

    [Fact]
    public void ModuleBlueprintOfferUsesTheExistingConsumableBlueprintMarket()
    {
        var definition = ShipModuleCatalog.FindBlueprint("BP_MODULE_ENGINE_S", "0.1")!;
        var options = Options();
        options.Offers =
        [
            new BlueprintOfferOptions
            {
                OfferId = "engine-s", BlueprintId = definition.BlueprintId,
                Version = definition.Version, PriceCredits = 1, InitialStock = 1
            }
        ];
        var store = Open(options);
        var offer = Assert.Single(store.GetBlueprintOffers(account, character, Now)!);
        Assert.Equal(definition.BlueprintId, offer.BlueprintId);
        var purchase = store.PurchaseNpcBlueprint(account, character,
            new(Guid.NewGuid(), offer.OfferId), Now);
        Assert.Equal(definition.BlueprintId, purchase.Blueprint!.BlueprintId);
        Assert.Equal("AVAILABLE", purchase.Blueprint.State);
    }

    [Fact]
    public void FittingInstallAndRemovalMoveTheSameModuleThroughResourceLedger()
    {
        var options = Options();
        options.Sites[0].DeliveryLocationId = Input;
        var store = Open(options);
        Guid shipId = Guid.NewGuid();
        Assert.Null(store.RegisterMeridianShipFromTrustedSystem(account, character, shipId,
            "TRANSPORTER", Delivery, "SPACE", Now).Error);

        var data = Read();
        data.MeridianShips.Ships[shipId].StationPresence = "DOCKED";
        AccountStore.WriteSnapshot(path, data, overwrite: true);

        var definition = ShipModuleCatalog.FindBlueprint("BP_MODULE_ENGINE_S", "0.1")!;
        var blueprint = Grant(store, definition);
        Supply(definition);
        var order = store.RequestModuleProduction(account, character,
            new(Guid.NewGuid(), blueprint.BlueprintInstanceId, "MERIDIAN"), Now).ModuleOrder!;
        store.AdvanceModuleProduction(Now);
        store.AdvanceModuleProduction(Now.AddSeconds(5));
        store.AdvanceModuleProduction(Now.AddSeconds(10));
        Assert.Equal("COMPLETED", store.GetModuleProductionOrder(account, character, order.OrderId)!.State);

        var fittingAt = Now.AddSeconds(11);
        var request = new ShipModuleInstallRequest(Guid.NewGuid(), "SMALL-01", "MODULE_ENGINE_S");
        var installed = Open().InstallShipModule(account, character, shipId, request, fittingAt);
        Assert.Null(installed.Error);
        Assert.Equal("MODULE_ENGINE_S", installed.Fitting!.Slots.Single(x => x.SlotId == "SMALL-01").ItemId);
        Assert.Equal(0m, ResourceLedger.Available(Read().ResourceLedger, "MODULE_ENGINE_S",
            "CHARACTER", character.ToString("N"), Input));

        var replay = Open().InstallShipModule(account, character, shipId, request, fittingAt.AddSeconds(1));
        Assert.Null(replay.Error);
        Assert.Equal(installed.Fitting!.Revision, replay.Fitting!.Revision);

        var removed = Open().RemoveShipModule(account, character, shipId,
            new(Guid.NewGuid(), "SMALL-01"), fittingAt.AddSeconds(2));
        Assert.Null(removed.Error);
        Assert.Null(removed.Fitting!.Slots.Single(x => x.SlotId == "SMALL-01").ItemId);
        Assert.Equal(1m, ResourceLedger.Available(Read().ResourceLedger, "MODULE_ENGINE_S",
            "CHARACTER", character.ToString("N"), Input));
    }


    [Fact]
    public void HangarLoadAndUnloadRespectHcuAndConserveInventory()
    {
        var store = Open();
        Guid shipId = Guid.NewGuid();
        Assert.Null(store.RegisterMeridianShipFromTrustedSystem(account, character, shipId,
            "KBT", Delivery, "SPACE", Now).Error);
        var data = Read();
        data.MeridianShips.Ships[shipId].StationPresence = "DOCKED";
        Assert.Null(ResourceLedger.Credit(data.ResourceLedger, Guid.NewGuid(), "MODULE_FIGHTER_LIGHT",
            ResourceCategory.Module, "CHARACTER", character.ToString("N"), Input, 3, "EA", Now));
        Assert.Null(ResourceLedger.Credit(data.ResourceLedger, Guid.NewGuid(), "MODULE_MINING_DRONE_S",
            ResourceCategory.Module, "CHARACTER", character.ToString("N"), Input, 4, "EA", Now));
        AccountStore.WriteSnapshot(path, data, overwrite: true);

        var loaded = Open().LoadShipHangarUnit(account, character, shipId,
            new(Guid.NewGuid(), "MODULE_FIGHTER_LIGHT", 2), Now);
        Assert.Null(loaded.Error);
        Assert.Equal(20, loaded.Fitting!.FighterHangarHcuUsed);
        Assert.Equal(20, loaded.Fitting.FighterHangarHcu);

        var overflow = Open().LoadShipHangarUnit(account, character, shipId,
            new(Guid.NewGuid(), "MODULE_FIGHTER_LIGHT", 1), Now.AddSeconds(1));
        Assert.Equal("hangar-capacity-exceeded", overflow.Error);
        var overflowGuard = Open().LoadShipHangarUnit(account, character, shipId,
            new(Guid.NewGuid(), "MODULE_FIGHTER_HEAVY", int.MaxValue), Now.AddSeconds(1));
        Assert.Equal("hangar-capacity-exceeded", overflowGuard.Error);

        var drones = Open().LoadShipHangarUnit(account, character, shipId,
            new(Guid.NewGuid(), "MODULE_MINING_DRONE_S", 3), Now.AddSeconds(2));
        Assert.Null(drones.Error);
        Assert.Equal(3, drones.Fitting!.DroneHangarHcuUsed);

        var unloaded = Open().UnloadShipHangarUnit(account, character, shipId,
            new(Guid.NewGuid(), "MODULE_FIGHTER_LIGHT", 1), Now.AddSeconds(3));
        Assert.Null(unloaded.Error);
        Assert.Equal(10, unloaded.Fitting!.FighterHangarHcuUsed);
        Assert.Equal(2m, ResourceLedger.Available(Read().ResourceLedger, "MODULE_FIGHTER_LIGHT",
            "CHARACTER", character.ToString("N"), Input));
        Assert.Equal(1m, ResourceLedger.Available(Read().ResourceLedger, "MODULE_MINING_DRONE_S",
            "CHARACTER", character.ToString("N"), Input));
    }


    [Fact]
    public void ModuleBlueprintCanBeEscrowedAndTransferredWithoutCreatingACopy()
    {
        var definition = ShipModuleCatalog.FindBlueprint("BP_MODULE_ENGINE_S", "0.1")!;
        var store = Open();
        var granted = store.GrantBlueprintFromTrustedSystem(account, character,
            new(Guid.NewGuid(), definition.BlueprintId, definition.Version, null,
                new("RESEARCH", "lab-01", Guid.NewGuid().ToString("N"))), Now).Blueprint!;
        var listing = store.ListBlueprintForSale(account, character,
            new(Guid.NewGuid(), granted.BlueprintInstanceId, 2, Now.AddMinutes(5)), Now).Listing!;
        Assert.Equal("LISTED_ESCROW", Open().GetBlueprints(account, character, null)!.Single().State);

        var bought = Open().BuyBlueprintListing(buyerAccount, buyerCharacter, listing.ListingId,
            new(Guid.NewGuid()), Now.AddSeconds(1));
        Assert.Null(bought.Error);
        Assert.Equal(granted.BlueprintInstanceId, bought.Blueprint!.BlueprintInstanceId);
        Assert.Equal("AVAILABLE", bought.Blueprint.State);
        Assert.Empty(Open().GetBlueprints(account, character, null)!);
        Assert.Equal(granted.BlueprintInstanceId,
            Assert.Single(Open().GetBlueprints(buyerAccount, buyerCharacter, null)!).BlueprintInstanceId);
    }

    [Fact]
    public void CancellingModuleOrderBeforeStartReturnsBlueprintAndReleasesEveryInput()
    {
        var definition = ShipModuleCatalog.FindBlueprint("BP_MODULE_CARGO_GOODS_M", "0.1")!;
        var store = Open();
        var instance = store.GrantBlueprintFromTrustedSystem(account, character,
            new(Guid.NewGuid(), definition.BlueprintId, definition.Version, null,
                new("CONTRACT", "cancel-module", Guid.NewGuid().ToString("N"))), Now).Blueprint!;
        Supply(definition);
        var order = store.RequestModuleProduction(account, character,
            new(Guid.NewGuid(), instance.BlueprintInstanceId, "MERIDIAN"), Now).ModuleOrder!;
        var cancelled = Open().CancelModuleProduction(account, character, order.OrderId,
            Guid.NewGuid(), Now.AddSeconds(1));
        Assert.Equal("CANCELLED", cancelled.ModuleOrder!.State);
        Assert.Equal(instance.BlueprintInstanceId,
            Assert.Single(Open().GetBlueprints(account, character, null)!).BlueprintInstanceId);
        Assert.Equal("AVAILABLE", Assert.Single(Open().GetBlueprints(account, character, null)!).State);
        AssertInputs(definition, reserved: false, consumed: false);
    }

    [Fact]
    public async Task CompetingRequestsAndTicksCommitOnlyOneOrderAndOneOutput()
    {
        var first = Open();
        var second = Open();
        var definition = ShipModuleCatalog.FindBlueprint("BP_MODULE_ENGINE_S", "0.1")!;
        var blueprint = Grant(first, definition);
        Supply(definition);
        var request = new ModuleBuildRequest(Guid.NewGuid(), blueprint.BlueprintInstanceId, "MERIDIAN");

        var results = await Task.WhenAll(
            Task.Run(() => first.RequestModuleProduction(account, character, request, Now)),
            Task.Run(() => second.RequestModuleProduction(account, character, request, Now)));
        Assert.All(results, result => Assert.Null(result.Error));
        var order = Assert.Single(first.GetModuleProductionOrders(account, character)!);
        Assert.All(results, result => Assert.Equal(order.OrderId, result.ModuleOrder!.OrderId));
        Assert.Equal("request-id-conflict", first.RequestModuleProduction(account, character,
            request with { SiteId = "NEW_EDEN" }, Now).Error);
        AssertInputs(definition, reserved: true, consumed: false);

        foreach (var time in new[] { Now, Now.AddSeconds(5), Now.AddSeconds(10) })
            await Task.WhenAll(Task.Run(() => first.AdvanceModuleProduction(time)),
                Task.Run(() => second.AdvanceModuleProduction(time)));

        Assert.Equal("COMPLETED", second.GetModuleProductionOrder(account, character, order.OrderId)!.State);
        Assert.Equal("blueprint-unavailable", first.RequestModuleProduction(account, character,
            request with { RequestId = Guid.NewGuid() }, Now.AddSeconds(11)).Error);
        AssertInputs(definition, reserved: false, consumed: true);
        Assert.Single(Read().ResourceLedger.Transactions.Values, x => x.Operation == "MODULE_PRODUCTION_OUTPUT");
    }

    [Fact]
    public void MissingInputsAndInvalidBlueprintsLeaveOrdersAndLedgerUntouched()
    {
        var store = Open();
        var definition = ShipModuleCatalog.FindBlueprint("BP_MODULE_ENGINE_S", "0.1")!;
        var blueprint = Grant(store, definition);
        var request = new ModuleBuildRequest(Guid.NewGuid(), blueprint.BlueprintInstanceId, "MERIDIAN");
        Assert.Equal("blueprint-not-found", store.RequestModuleProduction(account, character,
            new(Guid.NewGuid(), Guid.NewGuid(), "MERIDIAN"), Now).Error);
        Assert.Equal("blueprint-not-found", store.RequestModuleProduction(buyerAccount, buyerCharacter,
            request with { RequestId = Guid.NewGuid() }, Now).Error);
        Assert.Equal("wrong-production-site", store.RequestModuleProduction(account, character,
            request with { RequestId = Guid.NewGuid(), SiteId = "NEW_EDEN" }, Now).Error);
        var shortage = store.RequestModuleProduction(account, character, request, Now);
        Assert.Equal("production-inputs-missing", shortage.Error);
        Assert.Equal(definition.Inputs.Count, shortage.Shortfalls!.Length);
        var data = Read();
        Assert.Equal("AVAILABLE", data.ShipProduction.Blueprints[blueprint.BlueprintInstanceId].State);
        data.ShipProduction.Blueprints[blueprint.BlueprintInstanceId] = blueprint with { Version = "unknown" };
        AccountStore.WriteSnapshot(path, data, overwrite: true);
        Assert.Equal("blueprint-version-not-found", store.RequestModuleProduction(account, character,
            request with { RequestId = Guid.NewGuid() }, Now).Error);
        Assert.Empty(Read().ModuleProduction.Orders);
        Assert.Empty(Read().ResourceLedger.Transactions);
    }

    [Fact]
    public void QueuedOrganizationOrderDoesNotSpendResourcesAfterOwnerLosesAccess()
    {
        var store = Open();
        var org = store.CreateOrganization(account, new("Builders Guild", "shipbuilding", "New Eden"), Now).Organization!;
        var definition = ShipModuleCatalog.FindBlueprint("BP_MODULE_ENGINE_S", "0.1")!;
        var blueprint = Grant(store, definition, org.Id);
        var data = Read();
        foreach (var input in definition.Inputs)
            Assert.Null(ResourceLedger.Credit(data.ResourceLedger, Guid.NewGuid(), input.ItemId, input.Category,
                "ORGANIZATION", org.Id.ToString("N"), Input, input.Quantity, input.Unit, Now));
        AccountStore.WriteSnapshot(path, data, overwrite: true);
        var order = store.RequestModuleProduction(account, character,
            new(Guid.NewGuid(), blueprint.BlueprintInstanceId, "MERIDIAN"), Now).ModuleOrder!;
        data = Read();
        var organization = Assert.Single(data.Organizations);
        var member = Assert.Single(organization.Members);
        organization.Members.Clear();
        long ledgerRevision = data.ResourceLedger.Revision;
        AccountStore.WriteSnapshot(path, data, overwrite: true);

        store.AdvanceModuleProduction(Now.AddSeconds(1));
        data = Read();
        Assert.Equal("build-owner-authorization-lost", data.ModuleProduction.Orders[order.OrderId].Reason);
        Assert.Equal("RESERVED_FOR_BUILD", data.ShipProduction.Blueprints[blueprint.BlueprintInstanceId].State);
        Assert.Equal(ledgerRevision, data.ResourceLedger.Revision);
        Assert.Single(data.Organizations).Members.Add(member);
        AccountStore.WriteSnapshot(path, data, overwrite: true);

        store.AdvanceModuleProduction(Now.AddSeconds(2));
        data = Read();
        Assert.Equal("IN_PROGRESS", data.ModuleProduction.Orders[order.OrderId].State);
        Assert.Equal("CONSUMED", data.ShipProduction.Blueprints[blueprint.BlueprintInstanceId].State);
        Assert.All(data.ResourceLedger.Balances.Values, balance => Assert.Equal(0m, balance.Quantity));
    }

    [Fact]
    public void ChangedSiteAndShiftPreserveInProgressPhaseAndRestartOnlyTheTick()
    {
        var options = Options();
        options.Sites[0].StaffedShiftsUtc =
            [new() { StartMinute = 600, EndMinute = 601 }, new() { StartMinute = 602, EndMinute = 605 }];
        var store = Open(options);
        var definition = ShipModuleCatalog.FindBlueprint("BP_MODULE_ENGINE_S", "0.1")!;
        var blueprint = Grant(store, definition);
        Supply(definition);
        var order = store.RequestModuleProduction(account, character,
            new(Guid.NewGuid(), blueprint.BlueprintInstanceId, "MERIDIAN"), Now).ModuleOrder!;
        store.AdvanceModuleProduction(Now.AddSeconds(50));
        store.AdvanceModuleProduction(Now.AddSeconds(55));
        store.AdvanceModuleProduction(Now.AddMinutes(1));
        Assert.Equal("production-shift-unavailable", store.GetModuleProductionOrder(account, character, order.OrderId)?.Reason);

        var unconfigured = Open(new());
        unconfigured.AdvanceModuleProduction(Now.AddMinutes(2));
        var relocated = Options();
        relocated.Sites[0].DeliveryLocationId = "NEW_OUTPUT_LOCATION";
        Open(relocated).AdvanceModuleProduction(Now.AddMinutes(2));
        var blocked = store.GetModuleProductionOrder(account, character, order.OrderId)!;
        Assert.Equal("production-site-location-changed", blocked.Reason);
        Assert.Equal("IN_PROGRESS", blocked.SuspendedState);
        Assert.Equal(1, blocked.CompletedTicks);

        var resumesAt = Now.AddMinutes(2);
        store.AdvanceModuleProduction(resumesAt);
        var resumed = Open(options).GetModuleProductionOrder(account, character, order.OrderId)!;
        Assert.Equal("IN_PROGRESS", resumed.State);
        Assert.Equal(blocked.StartedAt, resumed.StartedAt);
        Assert.Equal(resumesAt.AddSeconds(5), resumed.NextWorkAt);
        store.AdvanceModuleProduction(resumesAt.AddSeconds(4));
        Assert.Equal(1, store.GetModuleProductionOrder(account, character, order.OrderId)!.CompletedTicks);
        store.AdvanceModuleProduction(resumesAt.AddSeconds(5));
        Assert.Equal("COMPLETED", store.GetModuleProductionOrder(account, character, order.OrderId)!.State);
        AssertInputs(definition, reserved: false, consumed: true);
    }

    [Fact]
    public void FailedSnapshotWriteLeavesFinalTickAndCreditSafeToRetry()
    {
        var store = Open();
        var definition = ShipModuleCatalog.FindBlueprint("BP_MODULE_ENGINE_S", "0.1")!;
        var blueprint = Grant(store, definition);
        Supply(definition);
        var order = store.RequestModuleProduction(account, character,
            new(Guid.NewGuid(), blueprint.BlueprintInstanceId, "MERIDIAN"), Now).ModuleOrder!;
        store.AdvanceModuleProduction(Now);
        store.AdvanceModuleProduction(Now.AddSeconds(5));
        var failing = new AccountStore(path, null, beforeCommit: () => throw new IOException("Synthetic commit failure"));
        failing.InitializeShipProduction(Options(), Now);

        Assert.Throws<IOException>(() => failing.AdvanceModuleProduction(Now.AddSeconds(10)));
        Assert.Equal(1, Open().GetModuleProductionOrder(account, character, order.OrderId)!.CompletedTicks);
        Assert.DoesNotContain(Read().ResourceLedger.Transactions.Values, x => x.Operation == "MODULE_PRODUCTION_OUTPUT");
        Open().AdvanceModuleProduction(Now.AddSeconds(10));
        Assert.Equal("COMPLETED", store.GetModuleProductionOrder(account, character, order.OrderId)!.State);
        Assert.Single(Read().ResourceLedger.Transactions.Values, x => x.Operation == "MODULE_PRODUCTION_OUTPUT");
    }

    [Fact]
    public void ConflictingInputReceiptDiscardsTentativeConsumptionAndAllowsCancellation()
    {
        var store = Open();
        var definition = ShipModuleCatalog.FindBlueprint("BP_MODULE_ENGINE_S", "0.1")!;
        var blueprint = Grant(store, definition);
        Supply(definition);
        var order = store.RequestModuleProduction(account, character,
            new(Guid.NewGuid(), blueprint.BlueprintInstanceId, "MERIDIAN"), Now).ModuleOrder!;
        var data = Read();
        Assert.Null(ResourceLedger.Credit(data.ResourceLedger,
            ExpectedLedgerRequest(order.OrderId, "CONSUME", definition.Inputs[1].ItemId),
            "SYNTHETIC_CONFLICT", ResourceCategory.Component, "CHARACTER",
            character.ToString("N"), Delivery, 1, "EA", Now));
        long ledgerRevision = data.ResourceLedger.Revision;
        AccountStore.WriteSnapshot(path, data, overwrite: true);

        store.AdvanceModuleProduction(Now.AddSeconds(1));
        var failed = store.GetModuleProductionOrder(account, character, order.OrderId)!;
        Assert.Equal("FAILED", failed.State);
        Assert.Equal("idempotency-conflict", failed.Reason);
        Assert.Null(failed.StartedAt);
        Assert.Equal(ledgerRevision, Read().ResourceLedger.Revision);
        AssertInputs(definition, reserved: true, consumed: false);
        Assert.Equal("RESERVED_FOR_BUILD", Read().ShipProduction.Blueprints[blueprint.BlueprintInstanceId].State);
        var cancelled = store.CancelModuleProduction(account, character, order.OrderId, Guid.NewGuid(), Now.AddSeconds(2));
        Assert.Null(cancelled.Error);
        Assert.Equal("AVAILABLE", cancelled.Blueprint!.State);
        AssertInputs(definition, reserved: false, consumed: false);
    }

    private static Guid ExpectedLedgerRequest(Guid orderId, string operation, string itemId)
    {
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes($"MODULE_PRODUCTION:{orderId:N}:{operation}:{itemId}"));
        return new Guid(hash.AsSpan(0, 16));
    }

    private BlueprintInstance Grant(AccountStore store, ModuleProductionBlueprint definition, Guid? organizationId = null) =>
        store.GrantBlueprintFromTrustedSystem(account, character,
            new(Guid.NewGuid(), definition.BlueprintId, definition.Version, organizationId,
                new("CONTRACT", "module-test", Guid.NewGuid().ToString("N"))), Now).Blueprint!;

    private AccountStore Open(ShipProductionOptions? options = null)
    {
        var store = new AccountStore(path, null);
        store.InitializeShipProduction(options ?? Options(), Now);
        return store;
    }

    private static ShipProductionOptions Options() => new()
    {
        Sites =
        [
            new ProductionSiteOptions
            {
                SiteId = "MERIDIAN", InputLocationId = Input, DeliveryLocationId = Delivery,
                EquipmentOperational = true, ConcurrentOrders = 1, TickSeconds = 5, WorkTicks = 2,
                StaffedShiftsUtc = [new() { StartMinute = 0, EndMinute = 1440 }]
            }
        ]
    };

    private void Supply(ModuleProductionBlueprint blueprint)
    {
        var data = Read();
        foreach (var input in blueprint.Inputs)
            Assert.Null(ResourceLedger.Credit(data.ResourceLedger, Guid.NewGuid(), input.ItemId,
                input.Category, "CHARACTER", character.ToString("N"), Input,
                input.Quantity, input.Unit, Now, "SYNTHETIC_MODULE_INPUT"));
        AccountStore.WriteSnapshot(path, data, overwrite: true);
    }

    private void Credit(string itemId, ResourceCategory category, string unit, int quantity)
    {
        var data = Read();
        Assert.Null(ResourceLedger.Credit(data.ResourceLedger, Guid.NewGuid(), itemId, category,
            "CHARACTER", character.ToString("N"), Input, quantity, unit, Now, "SYNTHETIC_MODULE_INPUT"));
        AccountStore.WriteSnapshot(path, data, overwrite: true);
    }

    private void AssertInputs(ModuleProductionBlueprint blueprint, bool reserved, bool consumed)
    {
        var ledger = Read().ResourceLedger;
        Assert.Null(ResourceLedger.ValidateInvariants(ledger));
        foreach (var input in blueprint.Inputs)
        {
            var balance = ledger.Balances[ResourceLedgerState.Key(input.ItemId, "CHARACTER",
                character.ToString("N"), Input)];
            Assert.Equal(consumed ? 0m : input.Quantity, balance.Quantity);
            Assert.Equal(reserved ? input.Quantity : 0m, balance.Reserved);
        }
    }

    private AccountStore.StoreData Read() =>
        JsonSerializer.Deserialize<AccountStore.StoreData>(File.ReadAllText(path), Json)!;

    private static Guid CreatePilot(AccountStore store, Guid account, string name)
    {
        var (pilot, error) = store.Create(account, new(name, false, 0, 0, 0));
        Assert.Null(error);
        return pilot!.Id;
    }

    public void Dispose()
    {
        if (File.Exists(path))
            File.Delete(path);
    }
}
