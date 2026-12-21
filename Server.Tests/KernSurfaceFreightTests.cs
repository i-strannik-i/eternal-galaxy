using System.Text.Json;
using EternalGalaxy;
using EternalGalaxy.Server;
using Xunit;

namespace EternalGalaxy.Server.Tests;

public sealed class KernSurfaceFreightTests : IDisposable
{
    private const string Item = "MAT_MINERAL_TAILINGS";
    private const string Source = "NEW_EDEN_WORKSHOP_WAREHOUSE";
    private const string City = "NE-CITY-002";
    private const string Settlement = "NE-SET-003";
    private static readonly DateTimeOffset Now = new(2026, 12, 17, 15, 0, 0, TimeSpan.Zero);
    private readonly string path = Path.Combine(Path.GetTempPath(), $"eg-surface-freight-{Guid.NewGuid():N}.json");
    private readonly Guid account = Guid.NewGuid();

    [Fact]
    public void CargoLoadsLandsAndUnloadsAcrossTwoTerminalsAfterRestart()
    {
        var (store, pilot, ship) = Seed();
        Guid requestId = Guid.NewGuid();
        var request = new KernDispatchRequest(requestId, City, false, Item, 4);
        Assert.Equal("surface-freight-route",
            store.DispatchStarterKern(account, pilot, request with { Destination = KernNetwork.Meridian }, Now).Error);
        var queued = store.DispatchStarterKern(account, pilot, request, Now).State!;
        Assert.Equal("LOADING", queued.Trip!.Status);
        Assert.Equal("kern-not-landed",
            store.ChangeKernSurfaceMode(account, pilot, new(requestId, "exit"), Now).Error);
        Assert.Equal(0m, Available(pilot, Source));
        Assert.Equal(0m, Available(pilot, queued.Trip.Freight!.HoldId));
        Assert.Equal("idempotency-conflict",
            store.DispatchStarterKern(account, pilot, request with { Quantity = 2 }, Now).Error);
        Assert.Equal("LOADING", store.DispatchStarterKern(account, pilot, request, Now).State!.Trip!.Status);

        store = Open();
        var air = store.ReadKernService(account, pilot, Now.AddSeconds(6)).State!;
        Assert.Equal("IN_TRANSIT", air.Trip!.Status);
        Assert.Equal(4m, Available(pilot, air.Trip.Freight!.HoldId));
        Assert.Equal(0m, Available(pilot, City));
        var landing = store.ReadKernService(account, pilot, Now.AddSeconds(24)).State!;
        Assert.Equal("LANDING", landing.Trip!.Status);
        Assert.Equal(4m, Available(pilot, landing.Trip.Freight!.HoldId));
        var unloading = store.ReadKernService(account, pilot, Now.AddSeconds(31)).State!;
        Assert.Equal("UNLOADING", unloading.Trip!.Status);
        Assert.Equal(City, unloading.LocationId);
        Assert.NotNull(unloading.Trip.Freight!.LandedAt);
        Assert.Equal(0m, Available(pilot, City));
        var delivered = Open().ReadKernService(account, pilot, Now.AddSeconds(37)).State!;
        Assert.Equal("ARRIVED", delivered.Trip!.Status);
        Assert.Equal(4m, Available(pilot, City));
        Assert.Equal(0m, Available(pilot, delivered.Trip.Freight!.HoldId));
        Assert.Equal(4, Assert.Single(delivered.SurfaceStock!).Available);

        var exit = store.ChangeKernSurfaceMode(account, pilot, new(requestId, "exit"), Now.AddSeconds(38));
        Assert.Equal(City, exit.State!.SurfaceVisit!.Site);
        store = Open();
        Assert.Equal(exit.State.SurfaceVisit, store.ReadKernService(account, pilot, Now.AddSeconds(39)).State!.SurfaceVisit);
        var onward = new KernDispatchRequest(Guid.NewGuid(), Settlement, false, Item, 2);
        Assert.Equal("return-to-ship-first", store.DispatchStarterKern(account, pilot, onward, Now.AddSeconds(39)).Error);
        for (int step = 0; step < 3; step++)
            Assert.Null(store.ChangeKernSurfaceMode(account, pilot, new(requestId, "walk", 4f, -100f),
                Now.AddSeconds(39 + step)).Error);
        Assert.Equal("ship-door-out-of-range",
            store.ChangeKernSurfaceMode(account, pilot, new(requestId, "board"), Now.AddSeconds(43)).Error);
        for (int step = 0; step < 3; step++)
            Assert.Null(store.ChangeKernSurfaceMode(account, pilot, new(requestId, "walk", 4f, 0f),
                Now.AddSeconds(44 + step)).Error);
        Assert.Null(store.ChangeKernSurfaceMode(account, pilot, new(requestId, "board"),
            Now.AddSeconds(47)).State!.SurfaceVisit);
        Assert.Equal("LOADING", store.DispatchStarterKern(account, pilot, onward, Now.AddSeconds(48)).State!.Trip!.Status);
        var end = store.ReadKernService(account, pilot, Now.AddSeconds(90)).State!;
        Assert.Equal("ARRIVED", end.Trip!.Status);
        Assert.Equal(ship, end.ShipId);
        Assert.Equal(Settlement, end.LocationId);
        Assert.Equal(2, end.Deliveries);
        Assert.Equal(2m, Available(pilot, City));
        Assert.Equal(2m, Available(pilot, Settlement));
        Assert.Equal(0m, Available(pilot, end.Trip.Freight!.HoldId));
        Assert.Null(ResourceLedger.ValidateInvariants(Read().ResourceLedger));
    }

    [Theory]
    [InlineData(2, Source)]
    [InlineData(9, Source)]
    [InlineData(32, City)]
    public void ShipLossRecoversGoodsExactlyOnceAndReleasesAnyReservation(int seconds, string warehouse)
    {
        var (store, pilot, ship) = Seed();
        var request = new KernDispatchRequest(Guid.NewGuid(), City, false, Item, 4);
        var trip = store.DispatchStarterKern(account, pilot, request, Now).State!.Trip!;
        DateTimeOffset lossAt = Now.AddSeconds(seconds);
        var beforeLoss = store.ReadKernService(account, pilot, lossAt).State!;
        Assert.Equal("ship-in-navigation", store.UpdateMeridianShipFromTrustedSystem(ship,
            beforeLoss.LocationId, "SURFACE", "OPERATIONAL", lossAt).Error);
        Assert.Null(store.UpdateMeridianShipFromTrustedSystem(ship,
            beforeLoss.LocationId, "SURFACE", "DESTROYED", lossAt).Error);
        Assert.Null(store.UpdateMeridianShipFromTrustedSystem(ship,
            beforeLoss.LocationId, "SURFACE", "DESTROYED", lossAt.AddSeconds(1)).Error);
        var afterLoss = store.ReadKernService(account, pilot, lossAt.AddMinutes(1)).State!;
        Assert.Equal("LOST", afterLoss.Trip!.Status);
        Assert.Equal(0, afterLoss.Deliveries);
        Assert.Equal(4m, Available(pilot, warehouse));
        Assert.Equal(0m, Available(pilot, trip.Freight!.HoldId));
        Assert.Equal(0m, Available(pilot, warehouse == City ? Source : City));
        Assert.Null(ResourceLedger.ValidateInvariants(Read().ResourceLedger));
    }

    private (AccountStore Store, Guid Pilot, Guid Ship) Seed()
    {
        var store = Open();
        var pilot = store.Create(account, new("Surface Pilot", false, 0, 0, 0)).Result!.Id;
        var ship = store.ClaimStarterKern(account, pilot, Now).State!.ShipId!.Value;
        var data = Read();
        Assert.Null(ResourceLedger.Credit(data.ResourceLedger, Guid.NewGuid(), Item,
            ResourceCategory.Material, "CHARACTER", pilot.ToString("N"), Source, 4, "PU", Now, "SURFACE_TEST"));
        AccountStore.WriteSnapshot(path, data, overwrite: true);
        return (store, pilot, ship);
    }

    private AccountStore Open()
    {
        var store = new AccountStore(path, null);
        store.InitializeMeridianTypedCargo(new()
        {
            PlanetWarehouseVolumeM3 = 1000, StationWarehouseVolumeM3 = 1000,
            Items = [new() { ItemId = Item, Unit = "PU", VolumeM3PerUnit = 1 }]
        });
        return store;
    }

    private AccountStore.StoreData Read() =>
        JsonSerializer.Deserialize<AccountStore.StoreData>(File.ReadAllText(path), new JsonSerializerOptions(JsonSerializerDefaults.Web))!;

    private decimal Available(Guid owner, string location) =>
        ResourceLedger.Available(Read().ResourceLedger, Item, "CHARACTER", owner.ToString("N"), location);

    public void Dispose() => File.Delete(path);
}
