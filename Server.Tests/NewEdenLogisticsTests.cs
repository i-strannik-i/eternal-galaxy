using System.Text.Json;
using EternalGalaxy.Server;
using Xunit;

namespace EternalGalaxy.Server.Tests;

public sealed class NewEdenLogisticsTests
{
    private static readonly DateTimeOffset Morning = new(2026, 1, 1, 8, 0, 0, TimeSpan.Zero);

    [Fact]
    public void RomanMinesIntoQuarryBuffer_WithoutFeedingWorkshopOrMarket()
    {
        var district = new EdenDistrict { Quarry = 10, OreStock = 12 };
        var logistics = new EdenLogisticsState();

        Assert.True(NewEdenLogistics.Advance(district, logistics, Morning));
        Assert.True(NewEdenLogistics.Advance(district, logistics, Morning.AddMinutes(30)));

        Assert.Equal(9, district.Quarry);
        Assert.Equal(1, logistics.QuarryBufferOre);
        Assert.Equal(12, district.OreStock);
        Assert.Equal(0, district.WorkshopJobsCompleted);
        Assert.Equal(1, logistics.RomanUnitsMined);
        var snapshot = NewEdenLogistics.Snapshot(district, logistics, Morning.AddMinutes(30));
        Assert.Equal(NewEdenLogistics.RomanNpcId, snapshot.QuarryOperatorNpcId);
        Assert.Equal("MINING", snapshot.QuarryTaskStatus);
    }

    [Fact]
    public void RomanRespectsShiftBreak_AndDoesNotMineOutsideShift()
    {
        var district = new EdenDistrict { Quarry = 10 };
        var logistics = new EdenLogisticsState();
        NewEdenLogistics.Advance(district, logistics, Morning);
        NewEdenLogistics.Advance(district, logistics, Morning.AddHours(4));

        Assert.Equal(4, logistics.QuarryBufferOre);
        Assert.Equal(6, district.Quarry);
        Assert.Equal("BREAK", NewEdenLogistics.Snapshot(district, logistics,
            new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero)).QuarryTaskStatus);
        NewEdenLogistics.Advance(district, logistics,
            new DateTimeOffset(2026, 1, 1, 13, 30, 0, TimeSpan.Zero));
        Assert.Equal(5, logistics.QuarryBufferOre);
        Assert.Equal(5, district.Quarry);
    }

    [Fact]
    public void RomanStopsWhenBufferIsFullOrDepositIsEmpty()
    {
        var fullDistrict = new EdenDistrict { Quarry = 10 };
        var full = new EdenLogisticsState { QuarryBufferOre = EdenLogisticsState.QuarryBufferCapacity };
        NewEdenLogistics.Advance(fullDistrict, full, Morning);
        NewEdenLogistics.Advance(fullDistrict, full, Morning.AddMinutes(30));
        Assert.Equal(10, fullDistrict.Quarry);
        Assert.Equal(EdenLogisticsState.QuarryBufferCapacity, full.QuarryBufferOre);
        Assert.Equal("BUFFER_FULL", NewEdenLogistics.Snapshot(fullDistrict, full,
            Morning.AddMinutes(30)).QuarryTaskStatus);

        var emptyDistrict = new EdenDistrict { Quarry = 0 };
        var empty = new EdenLogisticsState();
        NewEdenLogistics.Advance(emptyDistrict, empty, Morning);
        NewEdenLogistics.Advance(emptyDistrict, empty, Morning.AddMinutes(30));
        Assert.Equal(0, empty.QuarryBufferOre);
        Assert.Equal("DEPOSIT_DEPLETED", NewEdenLogistics.Snapshot(emptyDistrict, empty,
            Morning.AddMinutes(30)).QuarryTaskStatus);
    }

    [Fact]
    public void LogisticsStatePersistsAcrossAccountStoreRestart()
    {
        string path = Path.Combine(Path.GetTempPath(), $"eternal-galaxy-logistics-{Guid.NewGuid():N}.json");
        try
        {
            var store = new AccountStore(path, null);
            Guid account = Guid.NewGuid();
            var character = store.Create(account, new CharacterDraft("LogisticsPilot", false, 0, 0, 0)).Result!;
            store.AdvanceWorld(Morning);
            store.AdvanceWorld(Morning.AddMinutes(30));

            var restarted = new AccountStore(path, null);
            var snapshot = restarted.EdenLogistics(account, character.Id, Morning.AddMinutes(30));
            Assert.Null(snapshot.Error);
            Assert.Equal(1, snapshot.State!.QuarryBufferOre);
            Assert.Equal(1, snapshot.State.QuarryUnitsMined);
            Assert.Equal(NewEdenLogistics.RomanNpcId, snapshot.State.QuarryOperatorNpcId);

            restarted.AdvanceWorld(Morning.AddMinutes(30));
            var afterSameTick = restarted.EdenLogistics(account, character.Id, Morning.AddMinutes(30));
            Assert.Equal(1, afterSameTick.State!.QuarryBufferOre);
            Assert.Equal(1, afterSameTick.State.QuarryUnitsMined);
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    [Fact]
    public void LegacySaveWithoutLogisticsSection_UsesEmptyState()
    {
        var data = JsonSerializer.Deserialize<AccountStore.StoreData>(
            """{"edenDistrict":{"quarry":5}}""",
            new JsonSerializerOptions(JsonSerializerDefaults.Web));
        Assert.NotNull(data);
        Assert.NotNull(data.EdenLogistics);
        Assert.Equal(0, data.EdenLogistics.QuarryBufferOre);
        Assert.Equal(0, data.EdenLogistics.RomanUnitsMined);
    }
}
