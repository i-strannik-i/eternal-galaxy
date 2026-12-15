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

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AccountStore_PersistsCitizenAndSharedDistrictAcrossRestart(bool ledgerMode)
    {
        string path = Path.Combine(Path.GetTempPath(), $"eternal-galaxy-economy-{Guid.NewGuid():N}.json");
        try
        {
            Guid account = Guid.NewGuid();
            var store = new AccountStore(path, null);
            var created = store.Create(account, new CharacterDraft("Pilot", false, 0, 0, 0));
            Assert.Null(created.Error);
            Assert.NotNull(created.Result);
            if (ledgerMode)
            {
                var json = new JsonSerializerOptions(JsonSerializerDefaults.Web);
                var fixture = JsonSerializer.Deserialize<AccountStore.StoreData>(File.ReadAllText(path), json)!;
                Assert.True(ResourceLedgerMigration.Apply(fixture, true, true, Morning).Applied);
                File.WriteAllText(path, JsonSerializer.Serialize(fixture, json));
            }

            var initial = store.Eden(account, created.Result.Id, Morning);
            Assert.Null(initial.Error);
            var permit = store.Eden(account, created.Result.Id, Morning,
                new EdenOrder("office", "permit", initial.State!.Revision));
            Assert.Null(permit.Error);
            Assert.Equal(initial.State!.Revision + 1, permit.State!.Revision);
            var mined = store.Eden(account, created.Result.Id, Morning,
                new EdenOrder("quarry", "extract", permit.State.Revision));
            Assert.Null(mined.Error);
            Assert.Equal(1, mined.State!.Ore);
            Assert.Equal(permit.State.Revision + 1, mined.State.Revision);

            var restartedStore = new AccountStore(path, null);
            var restored = restartedStore.Eden(account, created.Result.Id, Morning.AddMinutes(1));
            Assert.Null(restored.Error);
            Assert.True(restored.State!.Permit);
            Assert.Equal(mined.State.Revision, restored.State.Revision);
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

            Assert.Single(results, x => x.Error is null);
            Assert.Single(results, x => x.Error == "quote-changed");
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
            var (permitted, error) = store.Eden(account, character.Id, Morning,
                new EdenOrder("office", "permit", initial.Revision));
            Assert.Null(error);
            Assert.NotNull(permitted);
            Assert.Equal(initial.Revision + 1, permitted.Revision);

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
        long atSeventeen = new DateTimeOffset(2026, 1, 1, 17, 0, 0, TimeSpan.Zero).ToUnixTimeSeconds() / 60 / 30;
        outsideShift.WorkshopTick = atSeventeen - 1;
        NewEdenEconomy.Advance(outsideShift, new EdenCitizen(), new DateTimeOffset(2026, 1, 1, 17, 0, 0, TimeSpan.Zero));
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

    [Theory]
    [InlineData(7, 30, "OFF_SHIFT", 0)]
    [InlineData(8, 0, "PRODUCING", 1)]
    [InlineData(11, 30, "PRODUCING", 1)]
    [InlineData(12, 0, "BREAK", 0)]
    [InlineData(12, 30, "BREAK", 0)]
    [InlineData(13, 0, "PRODUCING", 1)]
    [InlineData(16, 30, "PRODUCING", 1)]
    [InlineData(17, 0, "OFF_SHIFT", 0)]
    public void Workshop_ProductionAndSnapshotUseTheSameUtcSchedule(int hour, int minute, string status, int jobs)
    {
        var utc = new DateTimeOffset(2026, 1, 1, hour, minute, 0, TimeSpan.Zero);
        var local = utc.ToOffset(TimeSpan.FromHours(3));
        var district = new EdenDistrict { WorkshopTick = utc.ToUnixTimeSeconds() / 1800 - 1 };
        var citizen = new EdenCitizen();
        NewEdenEconomy.Advance(district, citizen, local);
        var snapshot = NewEdenEconomy.Snapshot(district, citizen, local);
        Assert.Equal(jobs, snapshot.WorkshopJobsCompleted);
        Assert.Equal(status, snapshot.WorkshopTaskStatus);
        Assert.Equal(jobs > 0, snapshot.WorkshopOperational);
        Assert.Equal(jobs > 0, snapshot.WorkshopShiftActive);
    }

    [Theory]
    [InlineData("{\"workshopLeadNpcId\":\"other\",\"workshopLeadName\":\"Мастер А\"}", "other", "Мастер А")]
    [InlineData("{\"workshopEmployeeNpcId\":\"backup\",\"workshopEmployeeName\":\"Мастер Б\"}", "backup", "Мастер Б")]
    [InlineData("{\"workshopEmployeeNpcId\":\"backup\",\"workshopLeadNpcId\":\"NPC-NE-002\"}", "backup", "Лев")]
    [InlineData("{}", "NPC-NE-002", "Лев")]
    public void Workshop_PreservesAssignmentsFromBothSaveFormats(string json, string npcId, string name)
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        var district = JsonSerializer.Deserialize<EdenDistrict>(json, options)!;
        var citizen = new EdenCitizen();
        district.WorkshopTick = Morning.ToUnixTimeSeconds() / 1800 - 1;
        NewEdenEconomy.Advance(district, citizen, Morning);
        var snapshot = NewEdenEconomy.Snapshot(district, citizen, Morning);
        Assert.Equal(npcId == "NPC-NE-002" ? 1 : 0, snapshot.WorkshopJobsCompleted);
        Assert.Equal(npcId, snapshot.WorkshopEmployeeNpcId);
        Assert.Equal(snapshot.WorkshopEmployeeNpcId, snapshot.WorkshopLeadNpcId);

        var restored = JsonSerializer.Deserialize<EdenDistrict>(JsonSerializer.Serialize(district, options), options)!;
        Assert.Equal(npcId, restored.WorkshopEmployeeNpcId);
        Assert.Equal(npcId, restored.WorkshopLeadNpcId);
        Assert.Equal(name, restored.WorkshopEmployeeName);
        Assert.Equal(name, restored.WorkshopLeadName);
        Assert.Equal(district.WorkshopTick, restored.WorkshopTick);
        Assert.Equal(district.OreStock, restored.OreStock);
        Assert.Equal(district.AlloyStock, restored.AlloyStock);
    }

    [Fact]
    public void Workshop_OfflineCatchUpMatchesRunningMarketAndProduction()
    {
        var start = Morning.AddMinutes(-10);
        var end = Morning.AddMinutes(40);
        var live = new EdenDistrict { OreStock = 10, AlloyStock = 0 };
        var replay = new EdenDistrict { OreStock = 10, AlloyStock = 0 };
        NewEdenEconomy.AdvanceDistrict(live, start);
        NewEdenEconomy.AdvanceDistrict(replay, start);
        for (var now = start.AddMinutes(10); now <= end; now = now.AddMinutes(10))
            NewEdenEconomy.AdvanceDistrict(live, now);
        NewEdenEconomy.AdvanceDistrict(replay, end);
        Assert.Equal(2, live.WorkshopJobsCompleted);
        Assert.Equal(1, live.OreStock);
        Assert.Equal(live.WorkshopJobsCompleted, replay.WorkshopJobsCompleted);
        Assert.Equal(live.WorkshopOreConsumed, replay.WorkshopOreConsumed);
        Assert.Equal(live.OreStock, replay.OreStock);
        Assert.Equal(live.AlloyStock, replay.AlloyStock);
    }

    [Theory]
    [InlineData(0, 8, 0, true, "alloy-smelting", 1, "UNSTAFFED")]
    [InlineData(1, 8, 0, true, "alloy-smelting", 0, "UNSTAFFED")]
    [InlineData(1, 8, 0, false, "alloy-smelting", 1, "WORKSTATION_UNAVAILABLE")]
    [InlineData(1, 8, 0, true, "maintenance", 1, "WORKSTATION_UNAVAILABLE")]
    [InlineData(1, 1, 0, true, "alloy-smelting", 1, "WAITING_FOR_ORE")]
    [InlineData(1, 8, 16, true, "alloy-smelting", 1, "OUTPUT_STORAGE_FULL")]
    public void Workshop_BlocksProductionAndReportsReason(int workers, int ore, int alloy, bool operational,
        string task, int skill, string status)
    {
        var district = new EdenDistrict
        {
            WorkshopTick = Morning.ToUnixTimeSeconds() / 1800 - 1,
            WorkshopWorkersAssigned = workers,
            WorkshopWorkstationOperational = operational,
            WorkshopTask = task,
            WorkshopEmployeeSkillLevel = skill,
            OreStock = ore,
            AlloyStock = alloy
        };
        var citizen = new EdenCitizen();
        NewEdenEconomy.Advance(district, citizen, Morning);
        var snapshot = NewEdenEconomy.Snapshot(district, citizen, Morning);
        Assert.Equal(status, snapshot.WorkshopTaskStatus);
        Assert.False(snapshot.WorkshopOperational);
        Assert.Equal(0, snapshot.WorkshopJobsCompleted);
        Assert.Equal(ore, snapshot.OreStock);
        Assert.Equal(alloy, snapshot.AlloyStock);
    }
}
