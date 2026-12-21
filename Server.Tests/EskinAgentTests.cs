using System.Text.Json;
using EternalGalaxy.Server;
using Xunit;

namespace EternalGalaxy.Server.Tests;

public sealed class EskinAgentTests : IDisposable
{
    private const string Item = "MAT_MINERAL_TAILINGS";
    private const string Ore = "ORE_IRON";
    private const string Deposit = "AGENT_TEST_IRON";
    private const string Workshop = "NEW_EDEN_WORKSHOP_WAREHOUSE";
    private const string Station = "MERIDIAN_CARGO_TERMINAL";
    private const string Crew = "NEW_EDEN_QUARRY_CREW";
    private readonly string path = Path.Combine(Path.GetTempPath(), $"eg-agents-{Guid.NewGuid():N}.json");
    private readonly JsonSerializerOptions json = new(JsonSerializerDefaults.Web);
    private static readonly DateTimeOffset Now = new(2026, 12, 17, 14, 0, 0, TimeSpan.Zero);

    [Fact]
    public void QueuedAgentsSurviveRestartAndUseTheMarketAndMiningLedgerExactlyOnce()
    {
        var fixture = SetUp();
        var (store, account, pilot, sellerAccount, seller, ship, lot, now) = fixture;
        var trade = new EskinAgentCommand(Guid.NewGuid(), "TRADE_BUY", ship.ToString(), lot.ToString(), 3, null, 0);
        var mine = new EskinAgentCommand(Guid.NewGuid(), "MINE_SURFACE", null, null, 2, Deposit, 2, Crew);

        Assert.Equal("agent-price-limit", store.QueueEskinAgent(account, pilot, trade with { MaxCredits = 2 }, now).Error);
        Assert.Equal("agent-trade-ship-unavailable", store.QueueEskinAgent(sellerAccount, seller, trade, now).Error);
        Assert.Equal("permit-required", store.QueueEskinAgent(sellerAccount, seller, mine, now).Error);
        Assert.Equal("mining-crew-required", store.QueueEskinAgent(account, pilot, mine with { ContractorId = null }, now).Error);
        Assert.Equal("agent-price-limit", store.QueueEskinAgent(account, pilot, mine with { MaxCredits = 1 }, now).Error);
        long balance = store.GetEskinAgents(account, pilot, now)!.Credits;
        var first = store.QueueEskinAgent(account, pilot, trade, now).Order!;
        Assert.Equal("QUEUED", first.State);
        Assert.Equal(first, store.QueueEskinAgent(account, pilot, trade, now).Order);
        Assert.Equal("request-id-conflict", store.QueueEskinAgent(account, pilot, trade with { MaxCredits = 4 }, now).Error);
        Assert.Equal("agent-busy", store.QueueEskinAgent(account, pilot, trade with { RequestId = Guid.NewGuid() }, now).Error);
        Assert.Equal("QUEUED", store.QueueEskinAgent(account, pilot, mine, now).Order!.State);
        Assert.Equal(Crew, Assert.Single(store.GetEskinAgents(account, pilot, now)!.Orders, order => order.Command == mine).MiningCrew!.Id);
        Assert.True(store.GetEskinAgents(account, pilot, now)!.MiningCrewBusy);
        Assert.Equal(balance, store.GetEskinAgents(account, pilot, now)!.Credits);
        Assert.Empty(store.GetEskinAgents(sellerAccount, seller, now)!.Orders);
        Assert.Equal(0m, Available(Read(), Item, pilot, Station));

        var restarted = Open(now);
        restarted.AdvanceWorld(now.AddSeconds(15));
        restarted.AdvanceWorld(now.AddSeconds(30));
        var state = restarted.GetEskinAgents(account, pilot, now.AddSeconds(30))!;
        Assert.Equal(balance - 5, state.Credits);
        Assert.Equal(20 - 2, Assert.Single(state.Deposits).RemainingPu);
        Assert.Equal(2, state.Orders.Length);
        Assert.All(state.Orders, order => Assert.Equal("COMPLETED", order.State));
        Assert.Equal(new EskinAgentReceipt(Item, 2, Station, 3), state.Orders.Single(x => x.Command == trade).Receipt);
        Assert.Equal(new EskinAgentReceipt(Ore, 2, Workshop, 2), state.Orders.Single(x => x.Command == mine).Receipt);
        Assert.Equal("COMPLETED", restarted.QueueEskinAgent(account, pilot, mine, now.AddSeconds(31)).Order!.State);
        Assert.False(state.MiningCrewBusy);
        Assert.Equal("COMPLETED", restarted.QueueEskinAgent(account, pilot, trade, now.AddSeconds(31)).Order!.State);
        var data = Read();
        Assert.Equal(2m, Available(data, Item, pilot, Station));
        Assert.Equal(2m, Available(data, Ore, pilot, Workshop));
        Assert.Equal(1m, Available(data, Item, seller, Station));
        Assert.Null(ResourceLedger.ValidateInvariants(data.ResourceLedger));
    }

    [Fact]
    public void AnUnavailableLotFailsWithoutChargingOrBlockingMining()
    {
        var (store, account, pilot, sellerAccount, seller, ship, lot, now) = SetUp();
        var trade = new EskinAgentCommand(Guid.NewGuid(), "TRADE_BUY", ship.ToString(), lot.ToString(), 3, null, 0);
        var mine = new EskinAgentCommand(Guid.NewGuid(), "MINE_SURFACE", null, null, 1, Deposit, 1, Crew);
        Assert.NotNull(store.QueueEskinAgent(account, pilot, trade, now).Order);
        Assert.NotNull(store.QueueEskinAgent(account, pilot, mine, now).Order);
        Assert.Null(store.CancelMarketGoods(sellerAccount, seller, lot, Guid.NewGuid(), now).Error);
        long balance = store.GetEskinAgents(account, pilot, now)!.Credits;
        store.AdvanceWorld(now.AddSeconds(15));
        var state = store.GetEskinAgents(account, pilot, now.AddSeconds(15))!;
        Assert.Equal(balance - 1, state.Credits);
        var failed = state.Orders.Single(x => x.Command == trade);
        Assert.Equal("FAILED", failed.State);
        Assert.Equal("agent-station-lot-unavailable", failed.Error);
        Assert.Equal("COMPLETED", state.Orders.Single(x => x.Command == mine).State);
        Assert.Equal(3m, Available(Read(), Item, seller, Station));
    }

    [Fact]
    public void MiningCrewOrderDoesNotChargeWhenDepositIsExhaustedBeforeExecution()
    {
        var (store, account, pilot, _, _, _, _, now) = SetUp();
        var mine = new EskinAgentCommand(Guid.NewGuid(), "MINE_SURFACE", null, null, 2, Deposit, 2, Crew);
        Assert.NotNull(store.QueueEskinAgent(account, pilot, mine, now).Order);
        var before = store.GetEskinAgents(account, pilot, now)!;
        var saved = Read();
        saved.NewEdenIndustry.Deposits[Deposit] = saved.NewEdenIndustry.Deposits[Deposit] with { RemainingPu = 0 };
        AccountStore.WriteSnapshot(path, saved, overwrite: true);

        store.AdvanceWorld(now.AddSeconds(15));
        var after = store.GetEskinAgents(account, pilot, now.AddSeconds(15))!;
        var order = Assert.Single(after.Orders);
        Assert.Equal("FAILED", order.State);
        Assert.Equal("deposit-exhausted", order.Error);
        Assert.Null(order.Receipt);
        Assert.Equal(before.Credits, after.Credits);
        Assert.False(after.MiningCrewBusy);
        Assert.Equal(0m, Available(Read(), Ore, pilot, Workshop));
    }

    [Fact]
    public void HistoryKeepsCompletedReceiptsAndFailureReasonsAfterRestart()
    {
        var (store, account, pilot, sellerAccount, seller, ship, lot, now) = SetUp();
        var trade = new EskinAgentCommand(Guid.NewGuid(), "TRADE_BUY", ship.ToString(), lot.ToString(), 3, null, 0);
        var mine = new EskinAgentCommand(Guid.NewGuid(), "MINE_SURFACE", null, null, 1, Deposit, 1, Crew);
        Assert.NotNull(store.QueueEskinAgent(account, pilot, trade, now).Order);
        Assert.NotNull(store.QueueEskinAgent(account, pilot, mine, now).Order);
        Assert.Empty(store.GetEskinAgentHistory(account, pilot, null).History!.Orders);

        Assert.Null(store.CancelMarketGoods(sellerAccount, seller, lot, Guid.NewGuid(), now).Error);
        store.AdvanceWorld(now.AddSeconds(15));

        var reopened = Open(now.AddSeconds(16));
        var history = reopened.GetEskinAgentHistory(account, pilot, null).History!;
        Assert.Equal(2, history.Orders.Length);
        Assert.Null(history.NextBefore);

        var failed = history.Orders.Single(order => order.Command.RequestId == trade.RequestId);
        Assert.Equal("agent-station-lot-unavailable", failed.Error);
        Assert.Equal(3, failed.Command.MaxCredits);
        Assert.Null(failed.Receipt);

        var completed = history.Orders.Single(order => order.Command.RequestId == mine.RequestId);
        Assert.Equal(new EskinAgentReceipt(Ore, 1, Workshop, 1), completed.Receipt);
        Assert.Equal(now.AddSeconds(15), completed.CompletedAt);
        Assert.Empty(reopened.GetEskinAgentHistory(sellerAccount, seller, null).History!.Orders);
        Assert.Equal("character-not-found", reopened.GetEskinAgentHistory(sellerAccount, pilot, null).Error);
        Assert.Equal("invalid-history-cursor", reopened.GetEskinAgentHistory(sellerAccount, seller, mine.RequestId).Error);
    }

    [Fact]
    public void HistoryPagesStablyAcrossEqualTimestampsAndNewCompletions()
    {
        var (store, account, pilot, sellerAccount, seller, _, _, now) = SetUp();
        var data = Read();
        var expected = new List<Guid>();
        var at = now.AddSeconds(15);
        for (int i = 0; i < 27; i++)
        {
            var id = Guid.NewGuid();
            var command = new EskinAgentCommand(id, "MINE_SURFACE", null, null, 1, Deposit, 1, Crew);
            data.EskinAgentOrders.Add(id, new EskinAgentOrder(account, pilot, command, now,
                "COMPLETED", at, new EskinAgentReceipt(Ore, 1, Workshop, 0)));
            expected.Add(id);
        }

        Guid other = Guid.NewGuid();
        var another = new EskinAgentCommand(other, "MINE_SURFACE", null, null, 1, Deposit, 1, Crew);
        data.EskinAgentOrders.Add(other, new EskinAgentOrder(sellerAccount, seller, another, now, "FAILED", at));
        AccountStore.WriteSnapshot(path, data, overwrite: true);
        var first = store.GetEskinAgentHistory(account, pilot, null).History!;
        Assert.Equal(20, first.Orders.Length);
        Assert.NotNull(first.NextBefore);

        Guid newest = Guid.NewGuid();
        data.EskinAgentOrders.Add(newest, new EskinAgentOrder(account, pilot, another with { RequestId = newest },
            at, "FAILED", at.AddSeconds(1), Error: "quota-exhausted"));
        AccountStore.WriteSnapshot(path, data, overwrite: true);
        var second = store.GetEskinAgentHistory(account, pilot, first.NextBefore).History!;
        Assert.Null(second.NextBefore);
        Assert.Equal(expected.OrderDescending(), first.Orders.Concat(second.Orders).Select(order => order.Command.RequestId));
        Assert.Equal(newest, store.GetEskinAgentHistory(account, pilot, null).History!.Orders[0].Command.RequestId);
    }

    private (AccountStore Store, Guid Account, Guid Pilot, Guid SellerAccount, Guid Seller, Guid Ship, Guid Lot, DateTimeOffset At) SetUp()
    {
        var store = Open(Now);
        Guid account = Guid.NewGuid(), sellerAccount = Guid.NewGuid(), ship = Guid.NewGuid();
        Guid pilot = store.Create(account, new("Agent Pilot", false, 0, 0, 0)).Result!.Id;
        Guid seller = store.Create(sellerAccount, new("Agent Seller", false, 0, 0, 0)).Result!.Id;
        var state = store.Eden(account, pilot, Now).State!;
        Assert.Null(store.Eden(account, pilot, Now, new("office", "permit", state.Revision)).Error);
        var snapshot = Read();
        Assert.Null(ResourceLedger.Credit(snapshot.ResourceLedger, Guid.NewGuid(), Item,
            ResourceCategory.Material, "CHARACTER", seller.ToString("N"), Station, 3, "PU", Now, "AGENT_TEST"));
        AccountStore.WriteSnapshot(path, snapshot, overwrite: true);
        Guid lot = store.ListMarketGoods(sellerAccount, seller, new(Guid.NewGuid(), Item, Station, 2, 3), Now).GoodsListing!.Id;
        Assert.Null(store.RegisterMeridianShipFromTrustedSystem(account, pilot, ship, "TRANSPORTER",
            "MERIDIAN_APPROACH", "SPACE", Now).Error);
        Assert.Null(store.RequestMeridianDocking(account, pilot, ship, Guid.NewGuid(), Now).Error);
        DateTimeOffset tick = Now;
        for (int i = 0; i < 12; i++)
            store.AdvanceWorld(tick = tick.AddSeconds(15));
        Assert.Equal(ship, Assert.Single(store.GetEskinAgents(account, pilot, tick)!.Ships).ShipId);
        return (store, account, pilot, sellerAccount, seller, ship, lot, tick);
    }

    private AccountStore Open(DateTimeOffset now)
    {
        var store = new AccountStore(path, null);
        store.InitializeShipProduction(new()
        {
            Sites = [new()
            {
                SiteId = "NEW_EDEN", InputLocationId = Workshop, DeliveryLocationId = Workshop,
                EquipmentOperational = true, ConcurrentOrders = 1, TickSeconds = 1, WorkTicks = 1
            }]
        }, now);
        store.InitializeNewEdenIndustry(new()
        {
            DailyExtractionLimitPu = 4,
            Deposits = [new()
            {
                DepositId = Deposit, OreItemId = Ore, RegionId = "AGENT_TEST", InitialReservePu = 20, Accessible = true
            }]
        });
        return store;
    }

    private AccountStore.StoreData Read() => JsonSerializer.Deserialize<AccountStore.StoreData>(File.ReadAllText(path), json)!;

    private static decimal Available(AccountStore.StoreData data, string item, Guid owner, string location) =>
        ResourceLedger.Available(data.ResourceLedger, item, "CHARACTER", owner.ToString("N"), location);

    public void Dispose() => File.Delete(path);
}
