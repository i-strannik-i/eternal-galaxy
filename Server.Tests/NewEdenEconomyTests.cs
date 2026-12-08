using System.Text.Json;
using System.Text.Json.Nodes;
using EternalGalaxy.Server;
using Xunit;

namespace EternalGalaxy.Server.Tests;

public sealed class NewEdenEconomyTests
{
    private static readonly DateTimeOffset Morning = new(2026, 1, 1, 8, 0, 0, TimeSpan.Zero);

    [Fact]
    public void LegacyZeroTreasury_IsSeededOnce_AndPositiveBalanceIsPreserved()
    {
        var legacy = new EdenDistrict { Treasury = 0 };
        Assert.True(NewEdenEconomy.Advance(legacy, new EdenCitizen(), Morning));
        Assert.Equal(250, legacy.Treasury);
        Assert.True(legacy.TreasuryInitialized);
        legacy.Treasury = 73;
        NewEdenEconomy.Advance(legacy, new EdenCitizen(), Morning.AddMinutes(1));
        Assert.Equal(73, legacy.Treasury);
    }

    [Fact]
    public void OldJsonWithoutTreasuryFields_UsesSafeDefaults()
    {
        var district = JsonSerializer.Deserialize<EdenDistrict>(
            """{"quarry":3}""", new JsonSerializerOptions(JsonSerializerDefaults.Web));
        Assert.NotNull(district);
        Assert.Equal(250, district.Treasury);
        Assert.False(district.TreasuryInitialized);
        Assert.Equal(1, district.WorkshopWorkersAssigned);
    }

    [Fact]
    public void PermitMiningAndRefining_MoveCreditsAndMaterialsCorrectly()
    {
        var district = new EdenDistrict { Treasury = 250, TreasuryInitialized = true };
        var citizen = new EdenCitizen { Credits = 20 };
        Assert.Null(NewEdenEconomy.Apply(district, citizen, new EdenOrder("office", "permit")));
        Assert.Equal(12, citizen.Credits);
        Assert.Equal(258, district.Treasury);
        Assert.Null(NewEdenEconomy.Apply(district, citizen, new EdenOrder("quarry", "extract")));
        Assert.Equal(1, citizen.Ore);
        Assert.Equal(NewEdenEconomy.QuarryCapacity - 1, district.Quarry);
        Assert.Equal("insufficient-material", NewEdenEconomy.Apply(district, citizen,
            new EdenOrder("refinery", "refine")));
        citizen.Ore = 2;
        Assert.Null(NewEdenEconomy.Apply(district, citizen, new EdenOrder("refinery", "refine")));
        Assert.Equal(1, citizen.Alloy);
        Assert.Equal(0, citizen.Ore);
        Assert.Equal(10, citizen.Credits);
        Assert.Equal(260, district.Treasury);
    }

    [Fact]
    public void MarketBuyAndSell_SettleAgainstSameColonyTreasury()
    {
        var district = new EdenDistrict { Treasury = 250, TreasuryInitialized = true };
        var citizen = new EdenCitizen { Credits = 20 };
        Assert.Null(NewEdenEconomy.Apply(district, citizen, new EdenOrder("market", "buy-ore", Price: 11)));
        Assert.Equal(9, citizen.Credits);
        Assert.Equal(261, district.Treasury);
        Assert.Equal(1, citizen.Ore);
        Assert.Equal(11, district.OreStock);
        Assert.Null(NewEdenEconomy.Apply(district, citizen, new EdenOrder("market", "sell-ore", Price: 7)));
        Assert.Equal(16, citizen.Credits);
        Assert.Equal(254, district.Treasury);
        Assert.Equal(0, citizen.Ore);
        Assert.Equal(12, district.OreStock);
    }

    [Fact]
    public void SaleWithoutTreasuryFunds_IsRejectedWithoutMutation()
    {
        var district = new EdenDistrict { Treasury = 0, TreasuryInitialized = true };
        var citizen = new EdenCitizen { Credits = 20, Ore = 1 };
        int quotedPrice = NewEdenEconomy.Snapshot(district, citizen, Morning).SellOre;
        var result = NewEdenEconomy.Apply(district, citizen, new EdenOrder("market", "sell-ore", Price: quotedPrice));
        Assert.Equal("treasury-insufficient", result);
        Assert.Equal(20, citizen.Credits);
        Assert.Equal(1, citizen.Ore);
        Assert.Equal(12, district.OreStock);
        Assert.Equal(0, district.Treasury);
    }

    [Fact]
    public void StaleQuote_IsRejectedWithoutMutation()
    {
        var district = new EdenDistrict { Treasury = 250, TreasuryInitialized = true };
        var citizen = new EdenCitizen { Credits = 20 };
        Assert.Equal("quote-changed", NewEdenEconomy.Apply(district, citizen,
            new EdenOrder("market", "buy-ore", Price: 999)));
        Assert.Equal(20, citizen.Credits);
        Assert.Equal(12, district.OreStock);
        Assert.Equal(250, district.Treasury);
    }

    [Fact]
    public void AccountStore_PersistsCitizenAndSharedDistrictAcrossRestart()
    {
        string path = Path.Combine(Path.GetTempPath(), $"eternal-galaxy-economy-{Guid.NewGuid():N}.json");
        try
        {
            Guid account = Guid.NewGuid();
            var store = new AccountStore(path, null);
            var created = store.Create(account, new CharacterDraft("Pilot", false, 0, 0, 0));
            Assert.Null(created.Error);
            Assert.NotNull(created.Result);

            var initial = store.Eden(account, created.Result.Id, Morning);
            Assert.Null(initial.Error);
            var permit = store.Eden(account, created.Result.Id, Morning,
                new EdenOrder("office", "permit", initial.State!.Revision));
            Assert.Null(permit.Error);
            var mined = store.Eden(account, created.Result.Id, Morning,
                new EdenOrder("quarry", "extract", permit.State!.Revision));
            Assert.Null(mined.Error);
            Assert.Equal(1, mined.State!.Ore);

            var restartedStore = new AccountStore(path, null);
            var restored = restartedStore.Eden(account, created.Result.Id, Morning.AddMinutes(1));
            Assert.Null(restored.Error);
            Assert.True(restored.State!.Permit);
            Assert.Equal(1, restored.State.Ore);
            Assert.Equal(12, restored.State.Credits);
            Assert.Equal(258, restored.State.Treasury);

            Guid secondAccount = Guid.NewGuid();
            var secondCharacter = restartedStore.Create(secondAccount,
                new CharacterDraft("PilotTwo", false, 0, 0, 0));
            Assert.Null(secondCharacter.Error);
            var shared = restartedStore.Eden(secondAccount, secondCharacter.Result!.Id, Morning.AddMinutes(1));
            Assert.Equal(258, shared.State!.Treasury);
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    [Fact]
    public async Task AccountStore_ConcurrentBuyersCannotBothSpendTheSameMarketQuote()
    {
        string path = Path.Combine(Path.GetTempPath(), $"eternal-galaxy-market-race-{Guid.NewGuid():N}.json");
        try
        {
            var store = new AccountStore(path, null);
            Guid accountA = Guid.NewGuid();
            Guid accountB = Guid.NewGuid();
            var characterA = store.Create(accountA, new CharacterDraft("PilotA", false, 0, 0, 0)).Result!;
            var characterB = store.Create(accountB, new CharacterDraft("PilotB", false, 0, 0, 0)).Result!;
            var stateA = store.Eden(accountA, characterA.Id, Morning).State!;
            var stateB = store.Eden(accountB, characterB.Id, Morning).State!;
            Assert.Equal(stateA.BuyOre, stateB.BuyOre);

            var results = await Task.WhenAll(
                Task.Run(() => store.Eden(accountA, characterA.Id, Morning,
                    new EdenOrder("market", "buy-ore", stateA.Revision, stateA.BuyOre))),
                Task.Run(() => store.Eden(accountB, characterB.Id, Morning,
                    new EdenOrder("market", "buy-ore", stateB.Revision, stateB.BuyOre))));

            Assert.Single(results.Where(x => x.Error is null));
            Assert.Single(results.Where(x => x.Error == "quote-changed"));
            var afterA = store.Eden(accountA, characterA.Id, Morning).State!;
            var afterB = store.Eden(accountB, characterB.Id, Morning).State!;
            Assert.Equal(11, afterA.OreStock);
            Assert.Equal(261, afterA.Treasury);
            Assert.Equal(afterA.OreStock, afterB.OreStock);
            Assert.Equal(afterA.Treasury, afterB.Treasury);
            Assert.Equal(1, afterA.Ore + afterB.Ore);
            Assert.Equal(29, afterA.Credits + afterB.Credits);
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    [Fact]
    public void WorldTicker_AdvancesWorkshopWithoutPlayerApiRequest()
    {
        string path = Path.Combine(Path.GetTempPath(), $"eternal-galaxy-world-tick-{Guid.NewGuid():N}.json");
        try
        {
            Guid account = Guid.NewGuid();
            var store = new AccountStore(path, null);
            var character = store.Create(account, new CharacterDraft("TickerPilot", false, 0, 0, 0)).Result!;
            var initial = store.Eden(account, character.Id, Morning).State!;
            var permitted = store.Eden(account, character.Id, Morning,
                new EdenOrder("office", "permit", initial.Revision)).State!;

            JsonNode saved = JsonNode.Parse(File.ReadAllText(path))!;
            saved["edenDistrict"]!["oreStock"] = 5;
            saved["edenDistrict"]!["alloyStock"] = 0;
            File.WriteAllText(path, saved.ToJsonString());

            // Simulates the hosted server ticker: no player endpoint is called during this interval.
            store.AdvanceWorld(Morning.AddMinutes(30));

            var afterTick = store.Eden(account, character.Id, Morning.AddMinutes(30)).State!;
            Assert.Equal(0, afterTick.OreStock);
            Assert.Equal(1, afterTick.AlloyStock);
            Assert.Equal(1, afterTick.WorkshopJobsCompleted);
            Assert.Equal(2, afterTick.WorkshopOreConsumed);
            Assert.True(afterTick.Permit);
            Assert.Equal(permitted.Revision, afterTick.Revision);
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    [Fact]
    public void Workshop_ProducesOneBatchAtShiftStart_WhenStaffedAndSupplied()
    {
        var district = new EdenDistrict { OreStock = 4, AlloyStock = 6 };
        long currentTick = Morning.ToUnixTimeSeconds() / 60 / 30;
        district.WorkshopTick = currentTick - 1;
        NewEdenEconomy.Advance(district, new EdenCitizen(), Morning);
        Assert.Equal(2, district.OreStock);
        Assert.Equal(7, district.AlloyStock);
        Assert.Equal(1, district.WorkshopJobsCompleted);
        Assert.Equal(2, district.WorkshopOreConsumed);
    }

    [Fact]
    public void Workshop_DoesNotProduceOutsideShiftOrWithoutActiveOperator()
    {
        var outsideShift = new EdenDistrict { OreStock = 8, AlloyStock = 0 };
        long atSixteen = new DateTimeOffset(2026, 1, 1, 16, 0, 0, TimeSpan.Zero).ToUnixTimeSeconds() / 60 / 30;
        outsideShift.WorkshopTick = atSixteen - 1;
        NewEdenEconomy.Advance(outsideShift, new EdenCitizen(), new DateTimeOffset(2026, 1, 1, 16, 0, 0, TimeSpan.Zero));
        Assert.Equal(0, outsideShift.WorkshopJobsCompleted);
        var absent = new EdenDistrict { OreStock = 8, AlloyStock = 0, WorkshopEmployeeActive = false };
        long atEight = Morning.ToUnixTimeSeconds() / 60 / 30;
        absent.WorkshopTick = atEight - 1;
        NewEdenEconomy.Advance(absent, new EdenCitizen(), Morning);
        Assert.Equal(0, absent.WorkshopJobsCompleted);
        Assert.Equal(8, absent.OreStock);
    }

    [Fact]
    public void Workshop_CatchUpIsBoundedByResourcesAndOutputCapacity()
    {
        var district = new EdenDistrict { OreStock = 24, AlloyStock = 0 };
        long startTick = Morning.ToUnixTimeSeconds() / 60 / 30;
        district.WorkshopTick = startTick;
        NewEdenEconomy.Advance(district, new EdenCitizen(), Morning.AddDays(10));
        Assert.Equal(12, district.WorkshopJobsCompleted);
        Assert.Equal(0, district.OreStock);
        Assert.Equal(12, district.AlloyStock);
    }
}
