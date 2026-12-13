using EternalGalaxy.Server;
using Xunit;

namespace EternalGalaxy.Server.Tests;

public sealed class MeridianBerthGeometryTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 12, 13, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void HeavyBerthRejectsClearEnvelopeSmallerThanItsAcceptedHull()
    {
        var state = new MeridianStationState();

        var result = MeridianDocking.ConfigureBerth(
            state, "HEAVY-01", "HEAVY", ["DREADNOUGHT"], Now,
            clearEnvelope: new MeridianShipDimensions(1685, 750, 405));

        Assert.Equal("berth-clear-envelope-too-small", result.Error);
        Assert.Empty(state.Berths);
    }

    [Fact]
    public void HeavyBerthAcceptsDreadnoughtOnlyWhenAllClearDimensionsFit()
    {
        var state = new MeridianStationState();
        var envelope = new MeridianShipDimensions(1690, 750, 405);

        var configured = MeridianDocking.ConfigureBerth(
            state, "HEAVY-01", "HEAVY", ["DREADNOUGHT"], Now,
            clearEnvelope: envelope);

        Assert.Null(configured.Error);
        Assert.Equal(envelope, configured.Snapshot!.Berths.Single().ClearEnvelope);

        var request = MeridianDocking.Request(
            state, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            "DREADNOUGHT", Now);

        Assert.Null(request.Error);
        Assert.Equal("RESERVED", request.Order!.Status);
        Assert.Equal("HEAVY-01", request.Order.BerthId);
    }

    [Fact]
    public void SharedBerthEnvelopeMustFitEveryAcceptedClass()
    {
        var state = new MeridianStationState();

        var result = MeridianDocking.ConfigureBerth(
            state, "LARGE-01", "LARGE", ["CRUISER", "BATTLESHIP"], Now,
            clearEnvelope: new MeridianShipDimensions(500, 300, 150));

        Assert.Equal("berth-clear-envelope-too-small", result.Error);
        Assert.Empty(state.Berths);
    }

    [Fact]
    public void BerthWithoutMeasuredEnvelopeRemainsExplicitlyUnverified()
    {
        var state = new MeridianStationState();

        var configured = MeridianDocking.ConfigureBerth(
            state, "SM-LOGICAL-01", "SMALL_MEDIUM", ["FIGHTER"], Now);

        Assert.Null(configured.Error);
        Assert.Null(configured.Snapshot!.Berths.Single().ClearEnvelope);
    }
}
