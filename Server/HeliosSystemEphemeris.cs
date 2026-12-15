using System.Globalization;
using System.Reflection;
using System.Text.Json;

namespace EternalGalaxy.Server;

internal readonly record struct HeliosVector3(double X, double Y, double Z)
{
    internal static HeliosVector3 Zero => new(0, 0, 0);
    internal double LengthSquared => X * X + Y * Y + Z * Z;
    internal bool IsFinite => double.IsFinite(X) && double.IsFinite(Y) && double.IsFinite(Z);

    public static HeliosVector3 operator +(HeliosVector3 a, HeliosVector3 b) =>
        new(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
    public static HeliosVector3 operator -(HeliosVector3 a, HeliosVector3 b) =>
        new(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
    public static HeliosVector3 operator -(HeliosVector3 value) =>
        new(-value.X, -value.Y, -value.Z);
    public static HeliosVector3 operator *(HeliosVector3 a, double scale) =>
        new(a.X * scale, a.Y * scale, a.Z * scale);
    public static HeliosVector3 operator *(double scale, HeliosVector3 a) => a * scale;
    public static HeliosVector3 operator /(HeliosVector3 a, double scale) =>
        new(a.X / scale, a.Y / scale, a.Z / scale);
}

internal sealed record HeliosBodySnapshot(
    string Id, string Name, double MassSolar, double CatalogMassEarth,
    bool IsMasslessTracer, HeliosVector3 PositionAu, HeliosVector3 VelocityAuPerYear, double RadiusKm);

internal sealed record HeliosStationSnapshot(
    string Id, string Name, string ParentId, double MassSolar,
    bool GravitationallyIntegrated, double OrbitalRadiusKm, double AltitudeKm,
    double OrbitalPeriodHours, double InclinationToEquatorDegrees,
    HeliosVector3 PositionAu, HeliosVector3 VelocityAuPerYear);

internal sealed record HeliosBeltSnapshot(
    string Id, string Name, string Parent, double TotalMassEarth, int RecommendedParticleCount,
    double MinimumSemiMajorAxisAu, double MaximumSemiMajorAxisAu,
    double MeanEccentricity, double MaximumEccentricity,
    double MeanInclinationDegrees, double MaximumInclinationDegrees,
    IReadOnlyList<double> ResonanceGapsAu, IReadOnlyList<string> LibrationCenters,
    string? DynamicalStatus, string? ValidationNote);

internal sealed record HeliosReferenceFrame(
    string Id, HeliosVector3 PositionAu, HeliosVector3 VelocityAuPerYear);

internal sealed record HeliosOrbitGuide(string Id, string ParentId, IReadOnlyList<HeliosVector3> PointsAu);

internal sealed record HeliosSystemSnapshot(
    double JulianYearsFromEpoch,
    IReadOnlyList<HeliosBodySnapshot> MassiveBodies,
    IReadOnlyList<HeliosBodySnapshot> Tracers,
    IReadOnlyList<HeliosStationSnapshot> Stations,
    IReadOnlyList<HeliosBeltSnapshot> Belts,
    IReadOnlyList<HeliosReferenceFrame> ReferenceFrames);

/// <summary>
/// Deterministic hierarchical Kepler ephemeris backed by the canonical Triad v4.1 data.
/// The independent N-body integrator is used for stability validation, not per-frame runtime motion.
/// Stations are returned separately and never enter the massive-body set.
/// </summary>
internal sealed class HeliosSystemEphemeris
{
    internal const double GravitationalConstantAu = 39.47841760435743;
    internal const double AstronomicalUnitKm = 149597870.7;
    internal const double JulianYearDays = 365.25636;
    internal const double EarthMassToSolar = 3.003496654350276e-6;
    private const string ResourceName = "EternalGalaxy.Server.Data.helios_triad_v4_1.json";

    private readonly BodyDefinition[] stars;
    private readonly BodyDefinition[] planets;
    private readonly BodyDefinition[] moons;
    private readonly BodyDefinition[] comets;
    private readonly BeltDefinition[] belts;
    private readonly StationDefinition[] stations;
    private readonly OrbitDefinition abBarycenterOrbit;
    private readonly DateTimeOffset epochUtc;

    internal DateTimeOffset EpochUtc => epochUtc;

    private HeliosSystemEphemeris(
        BodyDefinition[] stars, BodyDefinition[] planets, BodyDefinition[] moons,
        BodyDefinition[] comets, BeltDefinition[] belts, StationDefinition[] stations,
        OrbitDefinition abBarycenterOrbit, DateTimeOffset epochUtc)
    {
        this.stars = stars;
        this.planets = planets;
        this.moons = moons;
        this.comets = comets;
        this.belts = belts;
        this.stations = stations;
        this.abBarycenterOrbit = abBarycenterOrbit;
        this.epochUtc = epochUtc;
    }

    internal static HeliosSystemEphemeris LoadDefault()
    {
        using Stream stream = Assembly.GetExecutingAssembly()
            .GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"Missing embedded Helios system data: {ResourceName}");
        using JsonDocument document = JsonDocument.Parse(stream);
        JsonElement root = document.RootElement;
        JsonElement units = root.GetProperty("units");
        DateTimeOffset epochUtc = DateTimeOffset.Parse(Text(root, "epoch_utc"),
            CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);
        ValidateUnit(Number(units, "G"), GravitationalConstantAu, 1e-12, "G");
        ValidateUnit(Number(units, "au_in_km"), AstronomicalUnitKm, 1e-9, "AU");
        ValidateUnit(Number(units, "earth_mass_to_solar"), EarthMassToSolar, 1e-15, "Earth-mass conversion");
        ValidateUnit(Number(units, "julian_year_days"), JulianYearDays, 1e-9, "Julian year");

        JsonElement[] starElements = root.GetProperty("stars").EnumerateArray().ToArray();
        BodyDefinition[] stars = starElements.Select(x => new BodyDefinition(
            Text(x, "id"), Text(x, "name"), Text(x, "parent"),
            Number(x, "mass_msun"), 0, ReadOrbit(x.GetProperty("orbit")), Number(x, "radius_rsun") * 695700)).ToArray();

        JsonElement[] planetElements = root.GetProperty("planets").EnumerateArray().ToArray();
        BodyDefinition[] planets = planetElements.Select(x =>
        {
            double massEarth = Number(x, "mass_mearth");
            return new BodyDefinition(Text(x, "id"), Text(x, "name"), Text(x, "parent"),
                massEarth * EarthMassToSolar, massEarth, ReadOrbit(x.GetProperty("orbit")), Number(x, "radius_rearth") * 6371);
        }).ToArray();

        JsonElement[] moonElements = root.GetProperty("moons").EnumerateArray().ToArray();
        BodyDefinition[] moons = moonElements.Select(x =>
        {
            double massEarth = Number(x, "mass_mearth");
            return new BodyDefinition(Text(x, "id"), Text(x, "name"), Text(x, "parent"),
                massEarth * EarthMassToSolar, massEarth, ReadOrbit(x.GetProperty("orbit")), Number(x, "radius_rearth") * 6371);
        }).ToArray();

        BodyDefinition starA = stars.Single(x => x.Id == "Star_A");
        BodyDefinition starB = stars.Single(x => x.Id == "Star_B");
        BodyDefinition starC = stars.Single(x => x.Id == "Star_C");
        double massAB = starA.MassSolar + starB.MassSolar;
        double massABC = massAB + starC.MassSolar;

        ValidateOppositeOrbitPair(starA.Orbit, starB.Orbit, "A/B");
        double periodAB = CalculatePeriodDays(
            starA.Orbit.SemiMajorAxisAu + starB.Orbit.SemiMajorAxisAu, massAB);
        JsonElement starAOrbitJson = starElements.Single(x => Text(x, "id") == "Star_A").GetProperty("orbit");
        JsonElement starBOrbitJson = starElements.Single(x => Text(x, "id") == "Star_B").GetProperty("orbit");
        ValidateUnit(Number(starAOrbitJson, "period_days"), periodAB, 0.0001, "Star A/B period");
        ValidateUnit(Number(starBOrbitJson, "period_days"), periodAB, 0.0001, "Star B/A period");

        JsonElement[] barycenterElements = root.GetProperty("barycenters").EnumerateArray().ToArray();
        JsonElement ab = barycenterElements.Single(x => Text(x, "id") == "AB");
        JsonElement abc = barycenterElements.Single(x => Text(x, "id") == "ABC");
        OrbitDefinition abOrbit = ReadOrbit(ab.GetProperty("orbit"));
        ValidateOppositeOrbitPair(abOrbit, starC.Orbit, "AB/C");
        double periodOuterYears = CalculatePeriodDays(
            abOrbit.SemiMajorAxisAu + starC.Orbit.SemiMajorAxisAu, massABC) / JulianYearDays;
        ValidateUnit(Number(ab.GetProperty("orbit"), "period_years"),
            periodOuterYears, 0.0001, "AB/C barycentre period");
        JsonElement starCOrbitJson = starElements.Single(x => Text(x, "id") == "Star_C").GetProperty("orbit");
        ValidateUnit(Number(starCOrbitJson, "period_years"),
            periodOuterYears, 0.0001, "Star C period");
        ValidateUnit(Number(ab, "total_mass"), massAB, 1e-9, "AB barycentre mass");
        ValidateUnit(Number(abc, "total_mass"), massABC, 1e-9, "ABC barycentre mass");

        for (int i = 0; i < planets.Length; i++)
        {
            BodyDefinition planet = planets[i];
            double parentMass = planet.Parent switch
            {
                "AB" => massAB,
                "C" => starC.MassSolar,
                "ABC" => massABC,
                _ => throw new InvalidDataException($"Unknown parent barycentre for {planet.Id}: {planet.Parent}")
            };
            JsonElement orbitJson = planetElements[i].GetProperty("orbit");
            ValidateUnit(Number(orbitJson, "period_days"),
                CalculatePeriodDays(planet.Orbit.SemiMajorAxisAu, parentMass + planet.MassSolar),
                0.001, $"{planet.Id} orbital period");
            ValidateUnit(Number(orbitJson, "hill_radius_au"),
                CalculateHillRadiusAu(planet.Orbit.SemiMajorAxisAu, planet.Orbit.Eccentricity,
                    planet.MassSolar, parentMass),
                1e-7, $"{planet.Id} Hill radius");
        }

        for (int i = 0; i < moons.Length; i++)
        {
            BodyDefinition moon = moons[i];
            BodyDefinition parent = planets.Single(x => x.Id == moon.Parent);
            JsonElement orbitJson = moonElements[i].GetProperty("orbit");
            ValidateUnit(Number(orbitJson, "period_days"),
                CalculatePeriodDays(moon.Orbit.SemiMajorAxisAu, parent.MassSolar + moon.MassSolar),
                0.001, $"{moon.Id} orbital period");
            ValidateUnit(Number(orbitJson, "hill_radius_au"),
                CalculateHillRadiusAu(moon.Orbit.SemiMajorAxisAu, moon.Orbit.Eccentricity,
                    moon.MassSolar, parent.MassSolar),
                1e-9, $"{moon.Id} Hill radius");
        }

        BodyDefinition[] comets = root.GetProperty("comets").EnumerateArray()
            .Select(x => new BodyDefinition(Text(x, "id"), Text(x, "name"), Text(x, "parent"),
                0, 0, ReadOrbit(x.GetProperty("orbit")), Number(x, "radius_km")))
            .ToArray();

        BeltDefinition[] belts = root.GetProperty("asteroid_belts").EnumerateArray()
            .Select(x =>
            {
                JsonElement distribution = x.GetProperty("distribution");
                JsonElement gaps = x.GetProperty("kirkwood_gaps_au");
                JsonElement centers = x.GetProperty("libration_centers_deg");
                BodyDefinition? notable = null;
                if (x.TryGetProperty("notable_body", out JsonElement n))
                {
                    double massEarth = Number(n, "mass_mearth");
                    var orbit = new OrbitDefinition(Number(n, "a"), Number(n, "e"),
                        Number(n, "i"), Number(n, "Omega"), Number(n, "omega"), Number(n, "M0"));
                    notable = new BodyDefinition(Text(x, "id") + "_NOTABLE",
                        Text(n, "name"), Text(x, "parent"), 0, massEarth, orbit, Number(n, "radius_km"));
                }

                return new BeltDefinition(
                    Text(x, "id"), Text(x, "name"), Text(x, "parent"),
                    Number(x, "total_mass_mearth"), (int)Number(x, "recommended_particle_count"),
                    Number(distribution, "a_min_au"), Number(distribution, "a_max_au"),
                    Number(distribution, "e_mean"), Number(distribution, "e_max"),
                    Number(distribution, "i_mean_deg"), Number(distribution, "i_max_deg"),
                    gaps.EnumerateArray().Select(v => v.GetDouble()).ToArray(),
                    centers.EnumerateArray().Select(v => v.GetString() ?? "").ToArray(),
                    x.TryGetProperty("dynamical_status", out JsonElement status) ? status.GetString() : null,
                    x.TryGetProperty("validation_note", out JsonElement note) ? note.GetString() : null,
                    notable);
            }).ToArray();

        StationDefinition[] stations = root.GetProperty("stations").EnumerateArray()
            .Select(x =>
            {
                JsonElement orbit = x.GetProperty("orbit");
                string parentId = Text(x, "parent");
                JsonElement parentPlanet = planetElements.Single(p => Text(p, "id") == parentId);
                return new StationDefinition(
                    Text(x, "id"), Text(x, "name"), parentId, Number(x, "mass_msun"),
                    Number(orbit, "radius_km"), Number(orbit, "altitude_km"),
                    Number(orbit, "period_hours"), Number(parentPlanet, "sidereal_rotation_hours"),
                    Number(orbit, "inclination_to_equator_deg"),
                    Number(orbit, "spin_axis_obliquity_deg"), Number(orbit, "spin_axis_node_deg"),
                    Number(orbit, "phase_deg"));
            }).ToArray();

        return new HeliosSystemEphemeris(stars, planets, moons, comets, belts, stations,
            abOrbit, epochUtc);
    }

    internal HeliosSystemSnapshot At(double julianYearsFromEpoch)
    {
        if (!double.IsFinite(julianYearsFromEpoch))
            throw new ArgumentOutOfRangeException(nameof(julianYearsFromEpoch));

        BodyDefinition starA = stars.Single(x => x.Id == "Star_A");
        BodyDefinition starB = stars.Single(x => x.Id == "Star_B");
        BodyDefinition starC = stars.Single(x => x.Id == "Star_C");
        double massA = starA.MassSolar;
        double massB = starB.MassSolar;
        double massC = starC.MassSolar;
        double massAB = massA + massB;
        double massABC = massAB + massC;

        OrbitState relativeAB = EvaluateOrbit(
            starA.Orbit with { SemiMajorAxisAu = starA.Orbit.SemiMajorAxisAu + starB.Orbit.SemiMajorAxisAu },
            GravitationalConstantAu * massAB, julianYearsFromEpoch);
        OrbitState relativeOuter = EvaluateOrbit(
            starC.Orbit with { SemiMajorAxisAu = abBarycenterOrbit.SemiMajorAxisAu + starC.Orbit.SemiMajorAxisAu },
            GravitationalConstantAu * massABC, julianYearsFromEpoch);

        HeliosVector3 abPosition = relativeOuter.Position * (-massC / massABC);
        HeliosVector3 abVelocity = relativeOuter.Velocity * (-massC / massABC);
        HeliosVector3 cPosition = relativeOuter.Position * (massAB / massABC);
        HeliosVector3 cVelocity = relativeOuter.Velocity * (massAB / massABC);

        var rawMassive = new List<HeliosBodySnapshot>
        {
            MakeMassive(starA, abPosition + relativeAB.Position * (massB / massAB),
                abVelocity + relativeAB.Velocity * (massB / massAB)),
            MakeMassive(starB, abPosition - relativeAB.Position * (massA / massAB),
                abVelocity - relativeAB.Velocity * (massA / massAB)),
            MakeMassive(starC, cPosition, cVelocity)
        };

        var parentCenters = new Dictionary<string, (HeliosVector3 Position, HeliosVector3 Velocity, double Mass)>(StringComparer.Ordinal)
        {
            ["AB"] = (abPosition, abVelocity, massAB),
            ["C"] = (cPosition, cVelocity, massC),
            ["ABC"] = (HeliosVector3.Zero, HeliosVector3.Zero, massABC)
        };
        var bodyById = new Dictionary<string, HeliosBodySnapshot>(StringComparer.Ordinal);

        foreach (BodyDefinition planet in planets)
        {
            var parent = parentCenters[planet.Parent];
            OrbitState relative = EvaluateOrbit(planet.Orbit,
                GravitationalConstantAu * (parent.Mass + planet.MassSolar), julianYearsFromEpoch);
            HeliosBodySnapshot body = MakeMassive(planet,
                parent.Position + relative.Position, parent.Velocity + relative.Velocity);
            rawMassive.Add(body);
            bodyById[planet.Id] = body;
        }

        foreach (BodyDefinition moon in moons)
        {
            HeliosBodySnapshot parent = bodyById[moon.Parent];
            OrbitState relative = EvaluateOrbit(moon.Orbit,
                GravitationalConstantAu * (parent.MassSolar + moon.MassSolar), julianYearsFromEpoch);
            HeliosBodySnapshot body = MakeMassive(moon,
                parent.PositionAu + relative.Position, parent.VelocityAuPerYear + relative.Velocity);
            rawMassive.Add(body);
            bodyById[moon.Id] = body;
        }

        double totalMass = rawMassive.Sum(x => x.MassSolar);
        HeliosVector3 systemCom = rawMassive.Aggregate(HeliosVector3.Zero,
            (sum, body) => sum + body.PositionAu * body.MassSolar) / totalMass;
        HeliosVector3 systemComVelocity = rawMassive.Aggregate(HeliosVector3.Zero,
            (sum, body) => sum + body.VelocityAuPerYear * body.MassSolar) / totalMass;

        HeliosBodySnapshot[] massiveBodies = rawMassive.Select(x => x with
        {
            PositionAu = x.PositionAu - systemCom,
            VelocityAuPerYear = x.VelocityAuPerYear - systemComVelocity
        }).ToArray();
        var massiveById = massiveBodies.ToDictionary(x => x.Id, StringComparer.Ordinal);

        var adjustedParentCenters = new Dictionary<string, (HeliosVector3 Position, HeliosVector3 Velocity, double Mass)>(StringComparer.Ordinal)
        {
            ["AB"] = (abPosition - systemCom, abVelocity - systemComVelocity, massAB),
            ["C"] = (cPosition - systemCom, cVelocity - systemComVelocity, massC),
            ["ABC"] = (-systemCom, -systemComVelocity, massABC)
        };

        var tracers = new List<HeliosBodySnapshot>();
        foreach (BodyDefinition tracer in comets.Concat(belts.Where(x => x.NotableBody is not null)
            .Select(x => x.NotableBody!)))
        {
            var parent = adjustedParentCenters[tracer.Parent];
            double mu = GravitationalConstantAu * parent.Mass;
            OrbitState relative = EvaluateOrbit(tracer.Orbit, mu, julianYearsFromEpoch);
            tracers.Add(new HeliosBodySnapshot(tracer.Id, tracer.Name, 0,
                tracer.CatalogMassEarth, true,
                parent.Position + relative.Position, parent.Velocity + relative.Velocity, tracer.RadiusKm));
        }

        var stationSnapshots = new List<HeliosStationSnapshot>();
        foreach (StationDefinition station in stations)
        {
            if (station.MassSolar != 0)
                throw new InvalidOperationException("Orbital stations must have zero gravitational mass.");
            HeliosBodySnapshot parent = massiveById[station.Parent];
            double radiusAu = station.RadiusKm / AstronomicalUnitKm;
            OrbitDefinition stationOrbit = MakeStationOrbit(station);
            OrbitState relative = EvaluateOrbit(stationOrbit,
                GravitationalConstantAu * parent.MassSolar, julianYearsFromEpoch);
            double calculatedPeriodHours = CalculatePeriodDays(radiusAu, parent.MassSolar) * 24;
            if (Math.Abs(station.PeriodHours - station.ParentRotationHours) > 0.001)
                throw new InvalidOperationException(
                    $"Station {station.Id} period does not match its parent planet rotation.");
            if (Math.Abs(calculatedPeriodHours - station.PeriodHours) > 0.001)
                throw new InvalidOperationException(
                    $"Station {station.Id} orbital period does not match its declared period.");
            stationSnapshots.Add(new HeliosStationSnapshot(
                station.Id, station.Name, station.Parent, 0, false,
                station.RadiusKm, station.AltitudeKm, calculatedPeriodHours,
                station.InclinationToEquatorDegrees,
                parent.PositionAu + relative.Position, parent.VelocityAuPerYear + relative.Velocity));
        }

        HeliosBeltSnapshot[] beltSnapshots = belts.Select(x => new HeliosBeltSnapshot(
            x.Id, x.Name, x.Parent, x.TotalMassEarth, x.RecommendedParticleCount,
            x.MinimumSemiMajorAxisAu, x.MaximumSemiMajorAxisAu,
            x.MeanEccentricity, x.MaximumEccentricity,
            x.MeanInclinationDegrees, x.MaximumInclinationDegrees,
            x.ResonanceGapsAu, x.LibrationCenters, x.DynamicalStatus, x.ValidationNote)).ToArray();

        return new HeliosSystemSnapshot(julianYearsFromEpoch, massiveBodies,
            tracers, stationSnapshots, beltSnapshots,
            adjustedParentCenters.Select(pair =>
                new HeliosReferenceFrame(pair.Key, pair.Value.Position, pair.Value.Velocity)).ToArray());
    }

    internal IReadOnlyList<HeliosOrbitGuide> CreateOrbitGuides()
    {
        BodyDefinition a = stars.Single(star => star.Id == "Star_A");
        BodyDefinition b = stars.Single(star => star.Id == "Star_B");
        BodyDefinition c = stars.Single(star => star.Id == "Star_C");
        double massAB = a.MassSolar + b.MassSolar;
        double innerRadius = a.Orbit.SemiMajorAxisAu + b.Orbit.SemiMajorAxisAu;
        double outerRadius = abBarycenterOrbit.SemiMajorAxisAu + c.Orbit.SemiMajorAxisAu;
        var guides = new List<HeliosOrbitGuide>
        {
            SampleGuide(a.Id, "AB", a.Orbit with { SemiMajorAxisAu = innerRadius * b.MassSolar / massAB }),
            SampleGuide(b.Id, "AB", a.Orbit with { SemiMajorAxisAu = innerRadius * a.MassSolar / massAB }, -1),
            SampleGuide(c.Id, "ABC", abBarycenterOrbit with
            {
                SemiMajorAxisAu = outerRadius * massAB / (massAB + c.MassSolar)
            })
        };
        foreach (BodyDefinition body in planets.Concat(moons).Concat(comets)
            .Concat(belts.Where(belt => belt.NotableBody is not null).Select(belt => belt.NotableBody!)))
        {
            guides.Add(SampleGuide(body.Id, body.Parent, body.Orbit));
        }
        foreach (StationDefinition station in stations)
            guides.Add(SampleGuide(station.Id, station.Parent, MakeStationOrbit(station)));
        return guides;
    }

    private static OrbitDefinition MakeStationOrbit(StationDefinition station) =>
        new(station.RadiusKm / AstronomicalUnitKm, 0,
            station.SpinAxisObliquityDegrees + station.InclinationToEquatorDegrees,
            station.SpinAxisNodeDegrees, 0, station.PhaseDegrees);

    private static HeliosOrbitGuide SampleGuide(string id, string parent, OrbitDefinition orbit, double direction = 1)
    {
        const int pointCount = 128;
        var points = new HeliosVector3[pointCount];
        for (int i = 0; i < pointCount; i++)
        {
            // At the reference epoch, a sweep of mean anomaly traces the same
            // parent-relative ellipse regardless of the period or parent mass.
            var sample = orbit with { MeanAnomalyDegrees = 360d * i / pointCount };
            points[i] = EvaluateOrbit(sample, GravitationalConstantAu, 0).Position * direction;
        }

        return new HeliosOrbitGuide(id, parent, points);
    }

    internal static double CalculatePeriodDays(double semiMajorAxisAu, double totalMassSolar) =>
        2 * Math.PI * Math.Sqrt(Math.Pow(semiMajorAxisAu, 3)
            / (GravitationalConstantAu * totalMassSolar)) * JulianYearDays;

    internal static double CalculateHillRadiusAu(
        double semiMajorAxisAu, double eccentricity, double bodyMassSolar, double parentMassSolar) =>
        semiMajorAxisAu * (1 - eccentricity)
            * Math.Pow(bodyMassSolar / (3 * parentMassSolar), 1.0 / 3.0);

    private static HeliosBodySnapshot MakeMassive(
        BodyDefinition body, HeliosVector3 position, HeliosVector3 velocity) =>
        new(body.Id, body.Name, body.MassSolar, body.CatalogMassEarth, false, position, velocity, body.RadiusKm);

    private static OrbitState EvaluateOrbit(
        OrbitDefinition orbit, double mu, double julianYearsFromEpoch)
    {
        double e = orbit.Eccentricity;
        if (orbit.SemiMajorAxisAu <= 0 || e < 0 || e >= 1 || mu <= 0)
            throw new InvalidOperationException("Helios orbital elements must describe a bound elliptic orbit.");

        double meanMotion = Math.Sqrt(mu / Math.Pow(orbit.SemiMajorAxisAu, 3));
        double meanAnomaly = NormalizeRadians(
            orbit.MeanAnomalyDegrees * Math.PI / 180 + meanMotion * julianYearsFromEpoch);
        double low = 0;
        double high = 2 * Math.PI;
        double eccentricAnomaly = meanAnomaly;
        for (int i = 0; i < 64; i++)
        {
            double residual = eccentricAnomaly - e * Math.Sin(eccentricAnomaly) - meanAnomaly;
            if (Math.Abs(residual) < 1e-13)
                break;
            if (residual > 0) high = eccentricAnomaly;
            else low = eccentricAnomaly;

            double candidate = eccentricAnomaly
                - residual / (1 - e * Math.Cos(eccentricAnomaly));
            if (!double.IsFinite(candidate) || candidate <= low || candidate >= high)
                candidate = (low + high) * 0.5;
            eccentricAnomaly = candidate;
        }

        double cosE = Math.Cos(eccentricAnomaly);
        double sinE = Math.Sin(eccentricAnomaly);
        double denominator = 1 - e * cosE;
        double x = orbit.SemiMajorAxisAu * (cosE - e);
        double y = orbit.SemiMajorAxisAu * Math.Sqrt(1 - e * e) * sinE;
        double vx = -orbit.SemiMajorAxisAu * meanMotion * sinE / denominator;
        double vy = orbit.SemiMajorAxisAu * meanMotion * Math.Sqrt(1 - e * e) * cosE / denominator;

        double inclination = orbit.InclinationDegrees * Math.PI / 180;
        double ascendingNode = orbit.AscendingNodeDegrees * Math.PI / 180;
        double argument = orbit.ArgumentOfPeriapsisDegrees * Math.PI / 180;
        double cO = Math.Cos(ascendingNode), sO = Math.Sin(ascendingNode);
        double cw = Math.Cos(argument), sw = Math.Sin(argument);
        double ci = Math.Cos(inclination), si = Math.Sin(inclination);
        var p = new HeliosVector3(cO * cw - sO * sw * ci,
            sO * cw + cO * sw * ci, sw * si);
        var q = new HeliosVector3(-cO * sw - sO * cw * ci,
            -sO * sw + cO * cw * ci, cw * si);
        return new OrbitState(p * x + q * y, p * vx + q * vy);
    }

    private static void ValidateUnit(double actual, double expected, double tolerance, string label)
    {
        if (Math.Abs(actual - expected) > tolerance)
            throw new InvalidDataException($"Helios v4.1 {label} value does not match the server ephemeris.");
    }

    private static void ValidateOppositeOrbitPair(
        OrbitDefinition first, OrbitDefinition second, string label)
    {
        ValidateUnit(second.Eccentricity, first.Eccentricity, 1e-9, $"{label} eccentricity");
        ValidateUnit(second.InclinationDegrees, first.InclinationDegrees, 1e-9, $"{label} inclination");
        ValidateUnit(NormalizeDegrees(second.AscendingNodeDegrees - first.AscendingNodeDegrees),
            0, 1e-9, $"{label} ascending node");
        ValidateUnit(NormalizeDegrees(second.MeanAnomalyDegrees - first.MeanAnomalyDegrees),
            0, 1e-9, $"{label} mean anomaly");
        ValidateUnit(NormalizeDegrees(second.ArgumentOfPeriapsisDegrees - first.ArgumentOfPeriapsisDegrees),
            180, 1e-9, $"{label} opposite periapsis direction");
    }

    private static double NormalizeDegrees(double angle)
    {
        angle %= 360;
        return angle < 0 ? angle + 360 : angle;
    }

    private static double NormalizeRadians(double angle)
    {
        double full = 2 * Math.PI;
        angle %= full;
        return angle < 0 ? angle + full : angle;
    }

    private static OrbitDefinition ReadOrbit(JsonElement element) =>
        new(Number(element, "a"), Number(element, "e"), Number(element, "i"),
            Number(element, "Omega"), Number(element, "omega"), Number(element, "M0"));

    private static double Number(JsonElement element, string name) => element.GetProperty(name).GetDouble();
    private static string Text(JsonElement element, string name) => element.GetProperty(name).GetString() ?? "";

    private sealed record BodyDefinition(
        string Id, string Name, string Parent, double MassSolar, double CatalogMassEarth,
        OrbitDefinition Orbit, double RadiusKm);
    private sealed record OrbitDefinition(
        double SemiMajorAxisAu, double Eccentricity, double InclinationDegrees,
        double AscendingNodeDegrees, double ArgumentOfPeriapsisDegrees, double MeanAnomalyDegrees);
    private sealed record OrbitState(HeliosVector3 Position, HeliosVector3 Velocity);
    private sealed record BeltDefinition(
        string Id, string Name, string Parent, double TotalMassEarth, int RecommendedParticleCount,
        double MinimumSemiMajorAxisAu, double MaximumSemiMajorAxisAu,
        double MeanEccentricity, double MaximumEccentricity,
        double MeanInclinationDegrees, double MaximumInclinationDegrees,
        double[] ResonanceGapsAu, string[] LibrationCenters,
        string? DynamicalStatus, string? ValidationNote, BodyDefinition? NotableBody);
    private sealed record StationDefinition(
        string Id, string Name, string Parent, double MassSolar,
        double RadiusKm, double AltitudeKm, double PeriodHours, double ParentRotationHours,
        double InclinationToEquatorDegrees, double SpinAxisObliquityDegrees,
        double SpinAxisNodeDegrees, double PhaseDegrees);
}


/// <summary>
/// Thread-safe, UTC-driven current Helios snapshot. The world clock is 1:1 with UTC,
/// matching the existing NewEdenWorldTicker and requiring no persisted orbital state.
/// </summary>
internal sealed class HeliosSystemState(HeliosSystemEphemeris ephemeris)
{
    private HeliosSystemSnapshot? current;
    private readonly Lazy<IReadOnlyList<HeliosOrbitGuide>> orbitGuides = new(ephemeris.CreateOrbitGuides);

    internal IReadOnlyList<HeliosOrbitGuide> OrbitGuides => orbitGuides.Value;

    internal HeliosSystemSnapshot Current =>
        Volatile.Read(ref current) ?? ephemeris.At(0);

    internal void Refresh(DateTimeOffset now)
    {
        double julianYears = (now - ephemeris.EpochUtc).TotalDays
            / HeliosSystemEphemeris.JulianYearDays;
        Volatile.Write(ref current, ephemeris.At(julianYears));
    }
}
