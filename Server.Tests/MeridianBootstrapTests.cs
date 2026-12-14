using EternalGalaxy.Server;
using Xunit;

namespace EternalGalaxy.Server.Tests;

public sealed class MeridianBootstrapTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 12, 14, 8, 0, 0, TimeSpan.Zero);

    private static MeridianBootstrapOptions ApprovedConfiguration(int? oreCapacity = 50) => new()
    {
        Berths =
        [
            new MeridianBerthBootstrapOptions
            {
                Id = "MERIDIAN-SM-LOGICAL-01",
                Zone = "SMALL_MEDIUM",
                AcceptedShipClasses = ["SHUTTLE", "FIGHTER", "INTERCEPTOR"],
                Operational = true
            }
        ],
        Warehouse = new MeridianWarehouseBootstrapOptions { OreCapacity = oreCapacity }
    };

    [Fact]
    public void EmptyStartupConfigurationDoesNotInventBerthsOrWarehouseCapacity()
    {
        string path = Path.Combine(Path.GetTempPath(), $"meridian-bootstrap-empty-{Guid.NewGuid():N}.json");
        try
        {
            var store = new AccountStore(path, null);
            var snapshot = store.InitializeMeridian(new MeridianBootstrapOptions(), Now);

            Assert.Equal(0, snapshot.ConfiguredBerths);
            Assert.Equal(0, snapshot.AvailableBerths);
            Assert.Null(snapshot.OreWarehouseCapacity);
            Assert.Null(snapshot.ManifestFingerprint);
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    [Fact]
    public void StartupManifestAndWarehouseCapacityPersistAndBootstrapIsIdempotent()
    {
        string path = Path.Combine(Path.GetTempPath(), $"meridian-bootstrap-persist-{Guid.NewGuid():N}.json");
        try
        {
            var configuration = ApprovedConfiguration();
            var store = new AccountStore(path, null);
            var first = store.InitializeMeridian(configuration, Now);

            Assert.Equal(1, first.SchemaVersion);
            Assert.Equal(1, first.ConfiguredBerths);
            Assert.Equal(1, first.AvailableBerths);
            Assert.Equal(50, first.OreWarehouseCapacity);
            Assert.NotNull(first.ManifestFingerprint);

            Assert.Null(store.SetMeridianBerthOperational(
                "MERIDIAN-SM-LOGICAL-01", false, Now.AddSeconds(1)).Error);

            var restarted = new AccountStore(path, null);
            var second = restarted.InitializeMeridian(configuration, Now.AddMinutes(1));

            Assert.Equal(1, second.ConfiguredBerths);
            Assert.Equal(0, second.AvailableBerths);
            Assert.Equal(1, second.OutOfServiceBerths);
            Assert.Equal(50, second.OreWarehouseCapacity);
            Assert.Equal(first.LastAppliedAt, second.LastAppliedAt);
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    [Fact]
    public void ManifestCanAddSlotsWithoutDeletingOrResettingExistingRuntimeState()
    {
        string path = Path.Combine(Path.GetTempPath(), $"meridian-bootstrap-add-{Guid.NewGuid():N}.json");
        try
        {
            var store = new AccountStore(path, null);
            var initial = ApprovedConfiguration(oreCapacity: null);
            store.InitializeMeridian(initial, Now);
            Assert.Null(store.SetMeridianBerthOperational(
                "MERIDIAN-SM-LOGICAL-01", false, Now.AddSeconds(1)).Error);

            var expanded = ApprovedConfiguration(oreCapacity: null);
            expanded.Berths.Add(new MeridianBerthBootstrapOptions
            {
                Id = "MERIDIAN-L-LOGICAL-01",
                Zone = "LARGE",
                AcceptedShipClasses = ["CRUISER", "HEAVY_CRUISER", "BATTLESHIP"],
                Operational = true
            });

            var result = store.InitializeMeridian(expanded, Now.AddMinutes(1));

            Assert.Equal(2, result.ConfiguredBerths);
            Assert.Equal(1, result.OutOfServiceBerths);
            Assert.Equal(1, result.AvailableBerths);
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    [Fact]
    public void StartupCannotChangeBerthDefinitionWhileItHasAReservation()
    {
        string path = Path.Combine(Path.GetTempPath(), $"meridian-bootstrap-busy-{Guid.NewGuid():N}.json");
        try
        {
            var store = new AccountStore(path, null);
            var configuration = ApprovedConfiguration(oreCapacity: null);
            store.InitializeMeridian(configuration, Now);

            Guid account = Guid.NewGuid();
            var character = store.Create(account,
                new CharacterDraft("MeridianBootstrapPilot", false, 0, 0, 0)).Result!;
            Guid shipId = Guid.NewGuid();
            Assert.Null(store.RegisterMeridianShipFromTrustedSystem(account, character.Id,
                shipId, "FIGHTER", "HELIOS_ORBIT", "SPACE", Now).Error);
            Assert.Null(store.RequestMeridianDocking(account, character.Id,
                shipId, Guid.NewGuid(), Now).Error);

            configuration.Berths[0].AcceptedShipClasses = ["CORVETTE"];
            Assert.Throws<InvalidOperationException>(() =>
                store.InitializeMeridian(configuration, Now.AddMinutes(1)));

            Assert.Equal("RESERVED", store.GetMeridianShipDockingOrder(
                account, character.Id, shipId).Order!.Status);
            Assert.Equal(1, store.MeridianDockingState().ConfiguredBerths);
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    
    [Fact]
    public void CargoIndustrialZoneAcceptsTransporterMinerAndIndustrialClasses()
    {
        var configuration = new MeridianBootstrapOptions
        {
            Berths =
            [
                new MeridianBerthBootstrapOptions
                {
                    Id = "MERIDIAN-CARGO-01",
                    Zone = "CARGO_INDUSTRIAL",
                    AcceptedShipClasses = ["TRANSPORTER", "MINER", "INDUSTRIAL"],
                    Operational = true
                }
            ]
        };

        Assert.Null(MeridianBootstrap.Validate(configuration));
    }

    [Fact]
    public void InvalidManifestAndWarehouseValuesAreRejectedBeforeMutation()
    {
        string path = Path.Combine(Path.GetTempPath(), $"meridian-bootstrap-invalid-{Guid.NewGuid():N}.json");
        try
        {
            var store = new AccountStore(path, null);
            var invalidZone = ApprovedConfiguration();
            invalidZone.Berths[0].Zone = "NOT_A_ZONE";
            Assert.Throws<InvalidOperationException>(() =>
                store.InitializeMeridian(invalidZone, Now));
            Assert.Equal(0, store.MeridianDockingState().ConfiguredBerths);

            var invalidCapacity = ApprovedConfiguration(oreCapacity: 0);
            Assert.Throws<InvalidOperationException>(() =>
                store.InitializeMeridian(invalidCapacity, Now));
            Assert.Null(store.GetMeridianBootstrapSnapshot().OreWarehouseCapacity);
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }
}
