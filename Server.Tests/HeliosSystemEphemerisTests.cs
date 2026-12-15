using EternalGalaxy.Server;
using Xunit;

namespace EternalGalaxy.Server.Tests;

public sealed class HeliosSystemEphemerisTests
{
    [Fact]
    public void EpochSnapshotContainsTheCompleteCoreSystemAndStationData()
    {
        HeliosSystemSnapshot snapshot = HeliosSystemEphemeris.LoadDefault().At(0);

        Assert.Equal(10, snapshot.MassiveBodies.Count);
        Assert.Equal(3, snapshot.Tracers.Count(x => x.Id.StartsWith("Comet_", StringComparison.Ordinal)));
        Assert.Equal(4, snapshot.Belts.Count);
        Assert.Single(snapshot.Stations);
        Assert.All(snapshot.MassiveBodies.Concat(snapshot.Tracers), body => Assert.True(body.RadiusKm > 0));
        Assert.Equal(0.95 * 695700, snapshot.MassiveBodies.Single(body => body.Id == "Star_A").RadiusKm, 5);
        Assert.Equal(1.05 * 6371, snapshot.MassiveBodies.Single(body => body.Id == "Planet_2").RadiusKm, 5);
        Assert.Contains(snapshot.MassiveBodies, x => x.Id == "Moon_2_1");
        Assert.Contains(snapshot.Tracers, x => x.Id == "Belt_4_NOTABLE");
    }


    [Fact]
    public void BarycentricPairsDistributeRelativeVectorsByComponentMass()
    {
        HeliosSystemSnapshot snapshot = HeliosSystemEphemeris.LoadDefault().At(0);
        HeliosBodySnapshot a = snapshot.MassiveBodies.Single(x => x.Id == "Star_A");
        HeliosBodySnapshot b = snapshot.MassiveBodies.Single(x => x.Id == "Star_B");
        HeliosBodySnapshot starC = snapshot.MassiveBodies.Single(x => x.Id == "Star_C");

        double massAB = a.MassSolar + b.MassSolar;
        HeliosVector3 abCenter = (a.PositionAu * a.MassSolar + b.PositionAu * b.MassSolar) / massAB;
        HeliosVector3 starCenter = (abCenter * massAB + starC.PositionAu * starC.MassSolar)
            / (massAB + starC.MassSolar);

        double aToAb = Math.Sqrt((a.PositionAu - abCenter).LengthSquared);
        double bToAb = Math.Sqrt((b.PositionAu - abCenter).LengthSquared);
        double abToSystem = Math.Sqrt((abCenter - starCenter).LengthSquared);
        double cToSystem = Math.Sqrt((starC.PositionAu - starCenter).LengthSquared);

        Assert.Equal(b.MassSolar / a.MassSolar, aToAb / bToAb, 10);
        Assert.Equal(starC.MassSolar / massAB, abToSystem / cToSystem, 10);
    }

    [Fact]
    public void ApprovedSelenaOrbitMatchesTheProjectPeriod()
    {
        double a = 470493.1902618087 / HeliosSystemEphemeris.AstronomicalUnitKm;
        double combinedMass = (1.15 + 0.015) * HeliosSystemEphemeris.EarthMassToSolar;

        Assert.Equal(34.44, HeliosSystemEphemeris.CalculatePeriodDays(a, combinedMass), 6);
    }

    [Fact]
    public void BarycentricPairsUseOneSharedRelativePeriod()
    {
        Assert.Equal(16.274596,
            HeliosSystemEphemeris.CalculatePeriodDays(0.15, 1.70), 5);
        Assert.Equal(534.452556,
            HeliosSystemEphemeris.CalculatePeriodDays(85.0, 2.15) / HeliosSystemEphemeris.JulianYearDays, 5);
    }

    [Fact]
    public void MeridianIsMasslessAndGeosynchronousWithElysium()
    {
        HeliosSystemSnapshot snapshot = HeliosSystemEphemeris.LoadDefault().At(0);
        HeliosStationSnapshot meridian = Assert.Single(snapshot.Stations);

        Assert.Equal("MERIDIAN", meridian.Id);
        Assert.Equal(0, meridian.MassSolar);
        Assert.False(meridian.GravitationallyIntegrated);
        Assert.InRange(meridian.OrbitalRadiusKm, 47475.9, 47476.1);
        Assert.InRange(meridian.OrbitalPeriodHours, 26.6666, 26.6668);
        Assert.DoesNotContain(snapshot.MassiveBodies, x => x.Id == "MERIDIAN");
    }

    [Fact]
    public void SnapshotAtThreeThousandYearsContainsOnlyFiniteCoordinates()
    {
        HeliosSystemSnapshot snapshot = HeliosSystemEphemeris.LoadDefault().At(3000);
        Assert.All(snapshot.MassiveBodies, body =>
        {
            Assert.True(body.PositionAu.IsFinite);
            Assert.True(body.VelocityAuPerYear.IsFinite);
        });
        Assert.All(snapshot.Tracers, body => Assert.True(body.PositionAu.IsFinite));
        Assert.True(Assert.Single(snapshot.Stations).PositionAu.IsFinite);
    }


    [Fact]
    public void UtcWorldClockRefreshesTheEphemerisFromCanonicalEpoch()
    {
        HeliosSystemEphemeris ephemeris = HeliosSystemEphemeris.LoadDefault();
        var state = new HeliosSystemState(ephemeris);

        state.Refresh(ephemeris.EpochUtc);
        Assert.Equal(0, state.Current.JulianYearsFromEpoch, 10);

        state.Refresh(ephemeris.EpochUtc.AddDays(HeliosSystemEphemeris.JulianYearDays));
        Assert.Equal(1, state.Current.JulianYearsFromEpoch, 10);
    }

    [Fact]
    public void SurveyGuidesCoverCanonicalBodiesAndKeepMeridianInItsPlanetFrame()
    {
        HeliosSystemEphemeris ephemeris = HeliosSystemEphemeris.LoadDefault();
        HeliosSystemSnapshot snapshot = ephemeris.At(0.125);
        var guides = ephemeris.CreateOrbitGuides();
        var bodyIds = snapshot.MassiveBodies.Concat(snapshot.Tracers).Select(body => body.Id)
            .Concat(snapshot.Stations.Select(station => station.Id)).Order();
        Assert.Equal(bodyIds, guides.Select(guide => guide.Id).Order());

        var referenceIds = snapshot.ReferenceFrames.Select(frame => frame.Id)
            .Concat(snapshot.MassiveBodies.Select(body => body.Id)).ToHashSet();
        Assert.All(guides, guide =>
        {
            Assert.Contains(guide.ParentId, referenceIds);
            Assert.Equal(128, guide.PointsAu.Count);
            Assert.All(guide.PointsAu, point => Assert.True(point.IsFinite));
        });

        HeliosOrbitGuide meridian = Assert.Single(guides, guide => guide.Id == "MERIDIAN");
        Assert.Equal("Planet_2", meridian.ParentId);
        double radius = Assert.Single(snapshot.Stations).OrbitalRadiusKm;
        Assert.All(meridian.PointsAu, point => Assert.Equal(radius,
            Math.Sqrt(point.LengthSquared) * HeliosSystemEphemeris.AstronomicalUnitKm, 6));
    }

    [Fact]
    public void AegisHillRadiusUsesThePericentreConvention()
    {
        double radius = HeliosSystemEphemeris.CalculateHillRadiusAu(
            260, 0.035, 420 * HeliosSystemEphemeris.EarthMassToSolar, 2.15);
        Assert.Equal(14.56374, radius, 5);
    }
}
