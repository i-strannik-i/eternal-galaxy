using System.Text.Json;
using EternalGalaxy.Server;
using Xunit;

namespace EternalGalaxy.Server.Tests;

public sealed class KernServiceTests
{
    [Fact]
    public async Task StarterIsFreeAndUniqueWhilePlanetaryAndOrbitalCargoSurviveRestart()
    {
        string path = Path.Combine(Path.GetTempPath(), $"kern-service-{Guid.NewGuid():N}.json");
        try
        {
            var account = Guid.NewGuid();
            var now = new DateTimeOffset(2026, 12, 15, 14, 0, 0, TimeSpan.Zero);
            var store = new AccountStore(path, null);
            var pilot = store.Create(account, new CharacterDraft("KernPilot", false, 0, 0, 0)).Result!;
            var first = store.ClaimStarterKern(account, pilot.Id, now).State!;
            var concurrent = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => Task.Run(() =>
                new AccountStore(path, null).ClaimStarterKern(account, pilot.Id, now).State!.ShipId)));
            Assert.All(concurrent, id => Assert.Equal(first.ShipId, id));
            Assert.Equal("Керн", Assert.Single(store.ListMeridianShips(account, pilot.Id)).DisplayName);
            Assert.Equal("character-not-found", store.ClaimStarterKern(Guid.NewGuid(), pilot.Id, now).Error);
            var planet = new KernDispatchRequest(Guid.NewGuid(), "NE-CITY-002", true);
            Assert.Equal("ONBOARD", store.DispatchStarterKern(account, pilot.Id, planet, now).State!.CargoLocation);
            Assert.Equal("idempotency-conflict",
                store.DispatchStarterKern(account, pilot.Id, planet with { Cargo = false }, now).Error);
            Assert.Equal("kern-busy",
                store.DispatchStarterKern(account, pilot.Id, planet with { RequestId = Guid.NewGuid() }, now).Error);

            store = new AccountStore(path, null);
            var planetaryArrival = store.ReadKernService(account, pilot.Id, now.AddSeconds(19)).State!;
            Assert.Equal("ARRIVED", planetaryArrival.Trip!.Status);
            Assert.Equal("NE-CITY-002", planetaryArrival.CargoLocation);
            Assert.Equal(1, planetaryArrival.Deliveries);
            var orbit = new KernDispatchRequest(Guid.NewGuid(), "SELENA_FREIGHT_ORBIT", true);
            var started = store.DispatchStarterKern(account, pilot.Id, orbit, now.AddSeconds(20));
            Assert.Equal("NE-CITY-001", started.State!.Trip!.LegTo);
            var middle = store.ReadKernService(account, pilot.Id, now.AddSeconds(40)).State!;
            Assert.Equal("MERIDIAN_APPROACH", middle.Trip!.LegTo);
            Assert.Equal("ONBOARD", middle.CargoLocation);
            var orbitalArrival = store.ReadKernService(account, pilot.Id, now.AddMinutes(2)).State!;
            Assert.Equal("SELENA_FREIGHT_ORBIT", orbitalArrival.CargoLocation);
            Assert.Equal(2, orbitalArrival.Deliveries);
            Assert.Equal("kern-outside-meridian-approach",
                store.RequestMeridianDocking(account, pilot.Id, first.ShipId!.Value, Guid.NewGuid(), now.AddMinutes(2)).Error);
            Assert.Equal(2, store.DispatchStarterKern(account, pilot.Id, orbit, now.AddMinutes(3)).State!.Deliveries);
            var ledger = JsonSerializer.Deserialize<AccountStore.StoreData>(File.ReadAllText(path),
                new JsonSerializerOptions(JsonSerializerDefaults.Web))!.ResourceLedger;
            Assert.Equal(1m, ResourceLedger.Available(ledger, "NE_SERVICE_CONTAINER", "PUBLIC_LOGISTICS",
                pilot.Id.ToString("N"), "SELENA_FREIGHT_ORBIT"));
            Assert.Null(ResourceLedger.ValidateInvariants(ledger));

            store.DispatchStarterKern(account, pilot.Id, new(Guid.NewGuid(), "MERIDIAN_APPROACH", true), now.AddMinutes(3));
            Assert.Null(store.UpdateMeridianShipFromTrustedSystem(first.ShipId!.Value,
                "SELENA_FREIGHT_ORBIT", "SPACE", "DESTROYED", now.AddMinutes(3).AddSeconds(3)).Error);
            var replacement = store.ClaimStarterKern(account, pilot.Id, now.AddMinutes(4)).State!;
            Assert.NotEqual(first.ShipId, replacement.ShipId);
            Assert.Equal("NE-CITY-001", replacement.LocationId);
            Assert.Equal("LOST", replacement.Trip!.Status);
            Assert.Equal("SELENA_FREIGHT_ORBIT", replacement.CargoLocation);
            Assert.Equal(2, replacement.Deliveries);
            Assert.Single(store.ListMeridianShips(account, pilot.Id), ship => ship.OperationalStatus == "OPERATIONAL");
        }
        finally
        {
            if (File.Exists(path))
                File.Delete(path);
        }
    }
}
