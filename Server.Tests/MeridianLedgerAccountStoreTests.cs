using System.Text.Json;
using EternalGalaxy.Server;
using Xunit;

namespace EternalGalaxy.Server.Tests;

public sealed class MeridianLedgerAccountStoreTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 14, 9, 0, 0, TimeSpan.Zero);
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    [Fact]
    public void MigratedCargoRoundTripPersistsLedgerAndRetriesAcrossAccountStoreRestarts()
    {
        string path = Path.Combine(Path.GetTempPath(), $"meridian-ledger-{Guid.NewGuid():N}.json");
        try
        {
            Guid account = Guid.NewGuid();
            Guid character = Guid.NewGuid();
            var data = new AccountStore.StoreData
            {
                EdenDistrict = new EdenDistrict
                {
                    OreStock = 0, AlloyStock = 0, Quarry = 0, WorkshopInputInitialized = true
                }
            };
            data.Characters.Add(new AccountStore.CharacterRecord(account, "PILOT",
                new Character(character, "Pilot", false, 0, 0, 0, "new-eden-arrivals")));
            data.EdenLogistics.WorkshopWarehouseOre = 8;
            data.MeridianCargo.StationOreWarehouse = 5;
            data.MeridianCargo.StationOreWarehouseCapacity = 12;
            Assert.True(ResourceLedgerMigration.Apply(data, true, true, Now).Applied);
            File.WriteAllText(path, JsonSerializer.Serialize(data, Json));

            AccountStore store = new(path, null);
            var outboundRequest = new MeridianCargoRequest(Guid.NewGuid(), 4);
            var (outbound, outboundError) = store.ReserveMeridianCargo(account, character, outboundRequest, true, Now);
            Assert.Null(outboundError);
            Assert.NotNull(outbound);
            Assert.Equal(4m, Workshop(Read(path)));
            Assert.Equal(4m, Cargo(Read(path), character, MeridianLogistics.PlanetWorkshopWarehouse));

            Advance(store, 1, 2);
            store = new AccountStore(path, null);
            var beforeRetry = Read(path);
            store.AdvanceWorld(Now.AddSeconds(30));
            store.AdvanceWorld(Now.AddSeconds(15));
            Assert.Equal(beforeRetry.ResourceLedger.Revision, Read(path).ResourceLedger.Revision);
            var (firstRetry, firstRetryError) = store.ReserveMeridianCargo(account, character,
                outboundRequest, true, Now.AddSeconds(30));
            Assert.Null(firstRetryError);
            Assert.Equal(outbound.Id, firstRetry!.Id);
            Assert.Equal(2, firstRetry.RouteLeg);
            Assert.Equal(4m, Cargo(Read(path), character, MeridianLogistics.PlanetMainSpaceport));
            Assert.Equal(4m, Workshop(Read(path)));
            Assert.Equal("idempotency-conflict", store.ReserveMeridianCargo(account, character,
                outboundRequest with { Quantity = 5 }, true, Now.AddSeconds(30)).Error);

            Advance(store, 3, 4);
            var unloading = store.GetMeridianLogistics(account, character).State!;
            Assert.Equal("AWAITING_STATION_UNLOADING", Assert.Single(unloading.Shipments).Status);
            Assert.Equal("QUEUED", Assert.Single(unloading.CargoWorkOrders).Status);
            Assert.Equal(5, unloading.StationOreWarehouse);
            Assert.Equal(4m, Cargo(Read(path), character, MeridianLogistics.StationCargoTerminal));

            Advance(store, 5, 6);
            Assert.Equal(9m, Station(Read(path)));
            Assert.Equal(0m, Cargo(Read(path), character, MeridianLogistics.StationCargoTerminal));
            Assert.Equal("DELIVERED", store.ReserveMeridianCargo(account, character,
                outboundRequest, true, Now.AddSeconds(90)).Shipment!.Status);

            var inboundRequest = new MeridianCargoRequest(Guid.NewGuid(), 3);
            var (inbound, inboundError) = store.ReserveMeridianCargo(account, character,
                inboundRequest, false, Now.AddSeconds(90));
            Assert.Null(inboundError);
            Assert.NotNull(inbound);
            Assert.Equal("AWAITING_STATION_LOADING", inbound.Status);
            Assert.Equal(6m, Station(Read(path)));
            Assert.Equal(3m, Cargo(Read(path), character, MeridianLogistics.StationCargoTerminal));

            Advance(store, 7, 7);
            store = new AccountStore(path, null);
            store.AdvanceWorld(Now.AddSeconds(105));
            var loading = store.GetMeridianLogistics(account, character).State!;
            Assert.Equal("IN_PROGRESS", loading.CargoWorkOrders.Single(x => x.Operation == "LOAD").Status);
            var (inboundRetry, inboundRetryError) = store.ReserveMeridianCargo(account, character,
                inboundRequest, false, Now.AddSeconds(105));
            Assert.Null(inboundRetryError);
            Assert.Equal(inbound.Id, inboundRetry!.Id);
            Assert.Equal("AWAITING_STATION_LOADING", inboundRetry.Status);
            Assert.Equal(6m, Station(Read(path)));

            Advance(store, 8, 11);
            var arriving = store.GetMeridianLogistics(account, character).State!;
            Assert.Equal("COMPLETED", arriving.CargoWorkOrders.Single(x => x.Operation == "LOAD").Status);
            var enRoute = arriving.Shipments.Single(x => x.Id == inbound.Id);
            Assert.Equal(MeridianLogistics.PlanetRegionalAirHub, enRoute.CurrentNode);
            Assert.Equal(3m, Cargo(Read(path), character, MeridianLogistics.PlanetRegionalAirHub));
            Assert.Equal(4m, Workshop(Read(path)));

            Advance(store, 12, 12);
            store = new AccountStore(path, null);
            Advance(store, 12, 13);
            var saved = Read(path);
            var delivered = store.GetMeridianLogistics(account, character).State!;
            Assert.All(delivered.Shipments, shipment => Assert.Equal("DELIVERED", shipment.Status));
            Assert.Equal(6, delivered.StationOreWarehouse);
            Assert.Equal(7, store.EdenLogistics(account, character, Now.AddSeconds(195)).State!.WorkshopWarehouseOre);
            Assert.Equal(6m, Station(saved));
            Assert.Equal(7m, Workshop(saved));
            Assert.Equal(13m, saved.ResourceLedger.Balances.Values.Sum(x => x.Quantity));
            Assert.All(MeridianLogistics.CargoRoute("PLANET_TO_STATION"),
                node => Assert.Equal(0m, Cargo(saved, character, node)));
            Assert.Null(ResourceLedger.ValidateInvariants(saved.ResourceLedger));
        }
        finally
        {
            File.Delete(path);
        }
    }

    private static void Advance(AccountStore store, int firstTick, int lastTick)
    {
        for (int tick = firstTick; tick <= lastTick; tick++)
            store.AdvanceWorld(Now.AddSeconds(tick * 15));
    }

    private static AccountStore.StoreData Read(string path) =>
        JsonSerializer.Deserialize<AccountStore.StoreData>(File.ReadAllText(path), Json)!;

    private static decimal Station(AccountStore.StoreData data) =>
        ResourceLedger.Available(data.ResourceLedger, "LEGACY_ORE_MIX", "STATION", "MERIDIAN",
            "MERIDIAN_STATION_ORE_WAREHOUSE");

    private static decimal Workshop(AccountStore.StoreData data) =>
        ResourceLedger.Available(data.ResourceLedger, "LEGACY_ORE_MIX", "LOGISTICS", "NEW_EDEN_LOGISTICS",
            MeridianLogistics.PlanetWorkshopWarehouse);

    private static decimal Cargo(AccountStore.StoreData data, Guid character, string node) =>
        ResourceLedger.Available(data.ResourceLedger, "LEGACY_ORE_MIX", "CHARACTER", character.ToString("N"), node);
}
