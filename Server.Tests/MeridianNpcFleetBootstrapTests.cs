using EternalGalaxy.Server;
using Xunit;

namespace EternalGalaxy.Server.Tests;

public sealed class MeridianNpcFleetBootstrapTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 14, 12, 0, 0, TimeSpan.Zero);

    private static MeridianNpcFleetBootstrapOptions Configuration(Guid? shipId = null) => new()
    {
        Vessels =
        [
            new MeridianNpcVesselBootstrapOptions
            {
                ShipId = shipId ?? Guid.Parse("a4c8f72e-13d5-4e8d-a6d2-8b5d7c9e0101"),
                OwnerNpcId = MeridianNpcOperations.OrbitalFreightCarrierId,
                ClassId = "TRANSPORTER",
                LocationId = "HELIOS_ORBIT"
            }
        ]
    };

    [Fact]
    public void EmptyFleetConfigurationDoesNotCreateNpcShips()
    {
        string path = Path.Combine(Path.GetTempPath(), $"meridian-npc-bootstrap-{Guid.NewGuid():N}.json");
        try
        {
            var store = new AccountStore(path, null);
            Assert.Equal(0, MeridianNpcFleetBootstrap.Apply(new(), store, Now));
            Assert.Null(store.GetMeridianNpcVesselFromTrustedSystem(
                Guid.Parse("a4c8f72e-13d5-4e8d-a6d2-8b5d7c9e0101")));
        }
        finally { if (File.Exists(path)) File.Delete(path); }
    }

    [Fact]
    public void FleetBootstrapIsIdempotentAndPreservesRuntimeMissionState()
    {
        string path = Path.Combine(Path.GetTempPath(), $"meridian-npc-bootstrap-{Guid.NewGuid():N}.json");
        try
        {
            Guid shipId = Guid.Parse("a4c8f72e-13d5-4e8d-a6d2-8b5d7c9e0101");
            var store = new AccountStore(path, null);
            Assert.Equal(1, MeridianNpcFleetBootstrap.Apply(Configuration(shipId), store, Now));
            Assert.Equal(0, MeridianNpcFleetBootstrap.Apply(Configuration(shipId), store, Now.AddMinutes(1)));

            var restarted = new AccountStore(path, null);
            Assert.Equal(0, MeridianNpcFleetBootstrap.Apply(Configuration(shipId), restarted, Now.AddMinutes(2)));
            var ship = restarted.GetMeridianNpcVesselFromTrustedSystem(shipId);
            Assert.NotNull(ship);
            Assert.Equal("NPC-MERIDIAN-TRAFFIC-01", MeridianNpcOperations.TrafficDispatcherId);
            Assert.Equal("TRANSPORTER", ship!.ClassId);
            Assert.Equal("ARRIVAL_REQUESTED", ship.MissionState);
        }
        finally { if (File.Exists(path)) File.Delete(path); }
    }

    [Fact]
    public void FleetBootstrapRejectsDuplicateIdsAndConflictingExistingIdentity()
    {
        string path = Path.Combine(Path.GetTempPath(), $"meridian-npc-bootstrap-{Guid.NewGuid():N}.json");
        try
        {
            var store = new AccountStore(path, null);
            Guid shipId = Guid.Parse("a4c8f72e-13d5-4e8d-a6d2-8b5d7c9e0101");
            var duplicate = Configuration(shipId);
            duplicate.Vessels.Add(Configuration(Guid.Parse("a4c8f72e-13d5-4e8d-a6d2-8b5d7c9e0101")).Vessels[0]);
            Assert.Throws<InvalidOperationException>(() => MeridianNpcFleetBootstrap.Apply(duplicate, store, Now));

            MeridianNpcFleetBootstrap.Apply(Configuration(shipId), store, Now);
            var conflict = Configuration(shipId);
            conflict.Vessels[0].ClassId = "FIGHTER";
            Assert.Throws<InvalidOperationException>(() => MeridianNpcFleetBootstrap.Apply(conflict, store, Now.AddMinutes(1)));
        }
        finally { if (File.Exists(path)) File.Delete(path); }
    }

    [Fact]
    public void FleetBootstrapRejectsUnknownOwnerAndInvalidClass()
    {
        string path = Path.Combine(Path.GetTempPath(), $"meridian-npc-bootstrap-{Guid.NewGuid():N}.json");
        try
        {
            var store = new AccountStore(path, null);
            var unknownOwner = Configuration();
            unknownOwner.Vessels[0].OwnerNpcId = "NPC-UNKNOWN";
            Assert.Throws<InvalidOperationException>(() => MeridianNpcFleetBootstrap.Apply(unknownOwner, store, Now));

            var invalidClass = Configuration();
            invalidClass.Vessels[0].ClassId = "CAPITAL";
            Assert.Throws<InvalidOperationException>(() => MeridianNpcFleetBootstrap.Apply(invalidClass, store, Now));
        }
        finally { if (File.Exists(path)) File.Delete(path); }
    }
}
