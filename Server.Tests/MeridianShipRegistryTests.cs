using EternalGalaxy.Server;
using Xunit;

namespace EternalGalaxy.Server.Tests;

public sealed class MeridianShipRegistryTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 13, 14, 0, 0, TimeSpan.Zero);

    private static (string Path, AccountStore Store, Guid Account, Character Character) CreateStore()
    {
        string path = Path.Combine(Path.GetTempPath(), $"eternal-galaxy-ship-registry-{Guid.NewGuid():N}.json");
        var store = new AccountStore(path, null);
        Guid account = Guid.NewGuid();
        Character character = store.Create(account,
            new CharacterDraft($"Pilot{Random.Shared.Next(100000, 999999)}", false, 0, 0, 0)).Result!;
        return (path, store, account, character);
    }

    [Fact]
    public void TrustedRegistrationStoresCanonicalClassAndRejectsUnknownClass()
    {
        var fixture = CreateStore();
        try
        {
            var invalid = fixture.Store.RegisterMeridianShipFromTrustedSystem(
                fixture.Account, fixture.Character.Id, Guid.NewGuid(),
                "CAPITAL", "HELIOS_SPACE", "SPACE", Now);
            Assert.Equal("unsupported-ship-class", invalid.Error);

            Guid shipId = Guid.NewGuid();
            var registered = fixture.Store.RegisterMeridianShipFromTrustedSystem(
                fixture.Account, fixture.Character.Id, shipId,
                " fighter ", "HELIOS_SPACE", "SPACE", Now);

            Assert.Null(registered.Error);
            Assert.Equal(shipId, registered.Ship!.Id);
            Assert.Equal("FIGHTER", registered.Ship.ClassId);
            Assert.Equal("Истребитель", registered.Ship.DisplayName);
            Assert.Equal(new MeridianShipDimensions(24, 18, 7), registered.Ship.HullEnvelope);
            Assert.Equal("NONE", registered.Ship.StationPresence);

            var duplicate = fixture.Store.RegisterMeridianShipFromTrustedSystem(
                fixture.Account, fixture.Character.Id, shipId,
                "FIGHTER", "HELIOS_SPACE", "SPACE", Now.AddMinutes(1));
            Assert.Equal("ship-already-registered", duplicate.Error);

            var wrongOwner = fixture.Store.RegisterMeridianShipFromTrustedSystem(
                Guid.NewGuid(), fixture.Character.Id, Guid.NewGuid(),
                "FIGHTER", "HELIOS_SPACE", "SPACE", Now.AddMinutes(1));
            Assert.Equal("character-not-found", wrongOwner.Error);
        }
        finally
        {
            if (File.Exists(fixture.Path)) File.Delete(fixture.Path);
        }
    }

    [Fact]
    public void DockingRequestUsesRegistryClassAndCannotAcceptClientClassOverride()
    {
        var fixture = CreateStore();
        try
        {
            fixture.Store.ConfigureMeridianBerth("H-01", "HEAVY", ["DREADNOUGHT"], Now);
            Guid shipId = Guid.NewGuid();
            fixture.Store.RegisterMeridianShipFromTrustedSystem(
                fixture.Account, fixture.Character.Id, shipId,
                "FIGHTER", "HELIOS_SPACE", "SPACE", Now);

            var result = fixture.Store.RequestMeridianDocking(
                fixture.Account, fixture.Character.Id, shipId, Guid.NewGuid(), Now);

            Assert.Null(result.Error);
            Assert.Equal("FIGHTER", result.Order!.ShipClass);
            var station = fixture.Store.MeridianDockingState();
            Assert.Null(Assert.Single(station.Berths, berth => berth.Id == "H-01").DockingOrderId);
            var assigned = Assert.Single(station.Berths, berth => berth.Id == result.Order.BerthId);
            Assert.StartsWith("VIRTUAL-", assigned.Id);
            Assert.Equal("SMALL_MEDIUM", assigned.Zone);
            Assert.Equal("RESERVED", fixture.Store.GetMeridianShip(
                fixture.Account, fixture.Character.Id, shipId)!.StationPresence);
        }
        finally
        {
            if (File.Exists(fixture.Path)) File.Delete(fixture.Path);
        }
    }

    [Theory]
    [InlineData("SURFACE", "OPERATIONAL", "ship-not-in-space")]
    [InlineData("TRANSIT", "OPERATIONAL", "ship-not-in-space")]
    [InlineData("SPACE", "DAMAGED", "ship-not-operational")]
    [InlineData("SPACE", "DISABLED", "ship-not-operational")]
    [InlineData("SPACE", "DESTROYED", "ship-not-operational")]
    public void DockingRequiresAnOperationalShipInSpace(
        string locationKind, string operationalStatus, string expectedError)
    {
        var fixture = CreateStore();
        try
        {
            fixture.Store.ConfigureMeridianBerth("SM-01", "SMALL_MEDIUM", ["FIGHTER"], Now);
            Guid shipId = Guid.NewGuid();
            fixture.Store.RegisterMeridianShipFromTrustedSystem(
                fixture.Account, fixture.Character.Id, shipId,
                "FIGHTER", "TEST_LOCATION", "SPACE", Now);
            fixture.Store.UpdateMeridianShipFromTrustedSystem(
                shipId, "TEST_LOCATION", locationKind, operationalStatus, Now.AddMinutes(1));

            var result = fixture.Store.RequestMeridianDocking(
                fixture.Account, fixture.Character.Id, shipId, Guid.NewGuid(), Now.AddMinutes(2));

            Assert.Equal(expectedError, result.Error);
        }
        finally
        {
            if (File.Exists(fixture.Path)) File.Delete(fixture.Path);
        }
    }

    [Fact]
    public void DockingLifecycleSynchronizesAuthoritativeShipPresence()
    {
        var fixture = CreateStore();
        try
        {
            fixture.Store.ConfigureMeridianBerth("SM-01", "SMALL_MEDIUM", ["FIGHTER"], Now);
            Guid shipId = Guid.NewGuid();
            fixture.Store.RegisterMeridianShipFromTrustedSystem(
                fixture.Account, fixture.Character.Id, shipId,
                "FIGHTER", "HELIOS_SPACE", "SPACE", Now);

            var request = fixture.Store.RequestMeridianDocking(
                fixture.Account, fixture.Character.Id, shipId, Guid.NewGuid(), Now.AddMinutes(1));
            Assert.Null(request.Error);
            Assert.Equal("RESERVED", fixture.Store.GetMeridianShip(
                fixture.Account, fixture.Character.Id, shipId)!.StationPresence);
            var duplicateFlow = fixture.Store.RequestMeridianDocking(
                fixture.Account, fixture.Character.Id, shipId, Guid.NewGuid(), Now.AddMinutes(1));
            Assert.Equal("ship-already-in-station-flow", duplicateFlow.Error);

            var approaching = fixture.Store.AdvanceMeridianDocking(
                request.Order!.Id, "BEGIN_APPROACH", Now.AddMinutes(2));
            Assert.Null(approaching.Error);
            Assert.Equal("APPROACHING", fixture.Store.GetMeridianShip(
                fixture.Account, fixture.Character.Id, shipId)!.StationPresence);

            var docked = fixture.Store.AdvanceMeridianDocking(
                request.Order.Id, "COMPLETE_DOCKING", Now.AddMinutes(3));
            Assert.Null(docked.Error);
            var dockedShip = fixture.Store.GetMeridianShip(
                fixture.Account, fixture.Character.Id, shipId)!;
            Assert.Equal("DOCKED", dockedShip.StationPresence);
            Assert.Equal(request.Order.Id, dockedShip.ActiveDockingOrderId);

            var departing = fixture.Store.AdvanceMeridianDocking(
                request.Order.Id, "BEGIN_DEPARTURE", Now.AddMinutes(4));
            Assert.Null(departing.Error);
            Assert.Equal("DEPARTING", fixture.Store.GetMeridianShip(
                fixture.Account, fixture.Character.Id, shipId)!.StationPresence);

            var departed = fixture.Store.AdvanceMeridianDocking(
                request.Order.Id, "COMPLETE_DEPARTURE", Now.AddMinutes(5));
            Assert.Null(departed.Error);
            var departedShip = fixture.Store.GetMeridianShip(
                fixture.Account, fixture.Character.Id, shipId)!;
            Assert.Equal("NONE", departedShip.StationPresence);
            Assert.Null(departedShip.ActiveDockingOrderId);
        }
        finally
        {
            if (File.Exists(fixture.Path)) File.Delete(fixture.Path);
        }
    }

    [Fact]
    public void RegistryAndStationPresenceSurviveRestartAndAreOwnerScoped()
    {
        var fixture = CreateStore();
        try
        {
            Guid shipId = Guid.NewGuid();
            fixture.Store.RegisterMeridianShipFromTrustedSystem(
                fixture.Account, fixture.Character.Id, shipId,
                "CRUISER", "HELIOS_SPACE", "SPACE", Now);

            var restarted = new AccountStore(fixture.Path, null);
            var saved = restarted.GetMeridianShip(fixture.Account, fixture.Character.Id, shipId);

            Assert.NotNull(saved);
            Assert.Equal("CRUISER", saved!.ClassId);
            Assert.Equal("HELIOS_SPACE", saved.LocationId);
            Assert.Single(restarted.ListMeridianShips(fixture.Account, fixture.Character.Id));
            Assert.Empty(restarted.ListMeridianShips(Guid.NewGuid(), fixture.Character.Id));
            Assert.Null(restarted.GetMeridianShip(Guid.NewGuid(), fixture.Character.Id, shipId));
        }
        finally
        {
            if (File.Exists(fixture.Path)) File.Delete(fixture.Path);
        }
    }

    [Fact]
    public void TrustedLocationUpdateCannotMoveShipDuringStationFlow()
    {
        var fixture = CreateStore();
        try
        {
            fixture.Store.ConfigureMeridianBerth("SM-01", "SMALL_MEDIUM", ["FIGHTER"], Now);
            Guid shipId = Guid.NewGuid();
            fixture.Store.RegisterMeridianShipFromTrustedSystem(
                fixture.Account, fixture.Character.Id, shipId,
                "FIGHTER", "HELIOS_SPACE", "SPACE", Now);
            var request = fixture.Store.RequestMeridianDocking(
                fixture.Account, fixture.Character.Id, shipId, Guid.NewGuid(), Now.AddMinutes(1));
            Assert.Null(request.Error);

            var update = fixture.Store.UpdateMeridianShipFromTrustedSystem(
                shipId, "OTHER_LOCATION", "SPACE", "OPERATIONAL", Now.AddMinutes(2));

            Assert.Equal("ship-in-station-flow", update.Error);
            Assert.Equal("HELIOS_SPACE", fixture.Store.GetMeridianShip(
                fixture.Account, fixture.Character.Id, shipId)!.LocationId);
        }
        finally
        {
            if (File.Exists(fixture.Path)) File.Delete(fixture.Path);
        }
    }
}
