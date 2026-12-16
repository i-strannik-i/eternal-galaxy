using System.Text.Json;
using EternalGalaxy.Server;
using Xunit;

namespace EternalGalaxy.Server.Tests;

public sealed class MeridianShipClassCatalogTests
{
    [Fact]
    public void CatalogContainsAllEighteenCanonicalHullClasses()
    {
        Assert.Equal(18, MeridianShipClassCatalog.All.Count);
        Assert.Equal(18, MeridianShipClassCatalog.ClassIds.Distinct(StringComparer.Ordinal).Count());

        Assert.Equal(9, MeridianShipClassCatalog.All.Count(x => x.StationZone == "SMALL_MEDIUM"));
        Assert.Equal(3, MeridianShipClassCatalog.All.Count(x => x.StationZone == "LARGE"));
        Assert.Equal(3, MeridianShipClassCatalog.All.Count(x => x.StationZone == "HEAVY"));
        Assert.Equal(3, MeridianShipClassCatalog.All.Count(x => x.StationZone == "CARGO_INDUSTRIAL"));

        using var catalogFile = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "SHIP_CLASS_DIMENSIONS_0_1.json"));
        using var catalog = JsonDocument.Parse(catalogFile);
        var documentedClasses = catalog.RootElement.GetProperty("classes").EnumerateArray().ToDictionary(
            entry => entry.GetProperty("class_id").GetString()!, entry => entry.GetProperty("station_zone").GetString());
        Assert.Equal(MeridianShipClassCatalog.All.Count, documentedClasses.Count);
        foreach (var profile in MeridianShipClassCatalog.All)
            Assert.Equal(profile.StationZone, documentedClasses[profile.ClassId]);
    }

    [Fact]
    public void DerivedStationClearancesMatchThePublishedRules()
    {
        var fighter = MeridianShipClassCatalog.GetRequired("FIGHTER");
        Assert.Equal(new MeridianShipDimensions(24, 18, 7), fighter.HullEnvelope);
        Assert.Equal(new MeridianShipAperture(30, 15), fighter.EntranceApertureClear);
        Assert.Equal(new MeridianShipDimensions(30, 30, 15), fighter.BerthClear);
        Assert.Equal(new MeridianShipDimensions(48, 36, 14), fighter.ManeuveringReserve);

        var dreadnought = MeridianShipClassCatalog.GetRequired("DREADNOUGHT");
        Assert.Equal(new MeridianShipDimensions(1350, 500, 270), dreadnought.HullEnvelope);
        Assert.Equal(new MeridianShipAperture(750, 405), dreadnought.EntranceApertureClear);
        Assert.Equal(new MeridianShipDimensions(1690, 750, 405), dreadnought.BerthClear);
        Assert.Equal(new MeridianShipDimensions(2700, 1000, 540), dreadnought.ManeuveringReserve);
    }

    [Fact]
    public void CatalogLookupIsCaseInsensitiveButReturnsCanonicalID()
    {
        Assert.True(MeridianShipClassCatalog.TryGet(" heavy_cruiser ", out var profile));
        Assert.Equal("HEAVY_CRUISER", profile.ClassId);
        Assert.False(MeridianShipClassCatalog.TryGet("CAPITAL", out _));
    }

    [Fact]
    public void BerthAcceptsOnlyCanonicalClassesFromItsApprovedZone()
    {
        var state = new MeridianStationState();

        var wrongZone = MeridianDocking.ConfigureBerth(
            state, "BAD-01", "HEAVY", ["CRUISER"],
            new DateTimeOffset(2026, 12, 13, 12, 0, 0, TimeSpan.Zero));
        var legacyAlias = MeridianDocking.ConfigureBerth(
            state, "BAD-02", "SMALL_MEDIUM", ["SMALL"],
            new DateTimeOffset(2026, 12, 13, 12, 0, 0, TimeSpan.Zero));

        Assert.Equal("invalid-berth-zone", wrongZone.Error);
        Assert.Equal("invalid-berth-classes", legacyAlias.Error);
        Assert.Empty(state.Berths);
    }
}
