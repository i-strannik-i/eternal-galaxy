using EternalGalaxy.World.Cities;
using EternalGalaxy.World.Topology;
using UnityEngine;

namespace EternalGalaxy.World.Orbital
{
    // One kilometre per unit. The DEM supplies the anchor and regional trend.
    // Features below its resolution are a deterministic presentation model.
    internal sealed class NewEdenRegionalTerrain
    {
        internal const float HalfWidth = 17f;
        internal const int Steps = 224;
        private const float KilometresPerDegree = 116.75f;
        private readonly NewEdenTerrainGridAsset grid;
        private readonly CityDefinition site;
        private readonly float lonScale;
        private readonly float seed;
        private readonly float amplitude;
        private readonly Vector2 downstream;
        private readonly float channelWidth;
        private readonly bool wetland;
        private readonly Color climate;

        internal float CentreElevation { get; }
        internal float BankOffset => HasChannel ? -0.57f : 0f;
        internal bool HasChannel => channelWidth > 0;
        internal bool HasWetland => wetland;
        internal Vector2 RiverAcross => new Vector2(downstream.y, -downstream.x);
        internal Vector2 RiverAlong => downstream;

        internal NewEdenRegionalTerrain(NewEdenTerrainGridAsset grid, CityDefinition site, NewEdenTerrainCell cell)
        {
            this.grid = grid;
            this.site = site;
            lonScale = KilometresPerDegree * Mathf.Max(0.1f, Mathf.Cos(site.latitude * Mathf.Deg2Rad));
            seed = (site.longitude + 180f) * 0.317f + (site.latitude + 90f) * 0.571f;
            CentreElevation = cell.surfaceElevationMeters * 0.001f;
            amplitude = Mathf.Clamp(CentreElevation * 0.94f, 0.12f, 1.15f);
            climate = NewEdenOrbitalDemOptics.ClimateFor(cell, site.latitude, site.longitude);
            wetland = site.specialization.Contains("wetland");
            if (cell.riverChannelIndex >= 0)
                channelWidth = Mathf.Clamp(0.035f + 0.009f * Mathf.Sqrt(cell.flowAccumulationCells), 0.04f, 0.27f);
            float bearing = (Mathf.Max(1, (int)cell.flowDirection) - 1) * 45f * Mathf.Deg2Rad;
            downstream = new Vector2(Mathf.Sin(bearing), Mathf.Cos(bearing));
        }

        internal float Noise(float x, float z, float frequency, float shift = 0f) =>
            Mathf.PerlinNoise(seed + shift + x * frequency, 31.7f + seed + z * frequency);

        internal float Curve(float along) =>
            0.44f + 0.34f * Mathf.Sin(along * 0.69f + seed) + 0.16f * Mathf.Sin(along * 1.83f);

        internal float RiverDistance(float x, float z)
        {
            Vector2 point = new Vector2(x, z);
            return Mathf.Abs(Vector2.Dot(point, RiverAcross) - Curve(Vector2.Dot(point, downstream)));
        }

        internal float WaterLevel(float x, float z) =>
            CentreElevation - 0.042f - Vector2.Dot(new Vector2(x, z), downstream) * 0.0015f;

        internal float Height(float x, float z)
        {
            float dem = SampleElevation(site.longitude + x / lonScale, site.latitude + z / KilometresPerDegree);
            float fold = 1f - Mathf.Abs(Noise(x + z * 0.44f, z, 0.117f) * 2f - 1f);
            float broad = (Noise(x, z, 0.077f, 41f) - 0.48f) * 0.78f
                + (fold * fold * fold - 0.36f) * 0.72f;
            float distance = new Vector2(x, z).magnitude;
            float taper = Mathf.SmoothStep(0.13f, 1f, distance / 5.4f);
            float fine = (Noise(x, z, 0.48f, 12f) - 0.5f) * 0.12f
                + (Noise(x, z, 1.45f, 21f) - 0.5f) * 0.035f;
            float elevation = dem + (broad + fine) * amplitude * taper;
            if (HasChannel)
            {
                float bank = RiverDistance(x, z);
                float river = WaterLevel(x, z) - 0.015f;
                elevation = Mathf.Lerp(river, Mathf.Max(elevation, river + 0.029f),
                    Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(channelWidth * 0.38f, channelWidth * 2.45f, bank)));
                return elevation;
            }
            if (wetland)
            {
                float pool = Mathf.Sqrt(Mathf.Pow((x - 0.73f) * 0.84f, 2) + Mathf.Pow((z + 0.28f) * 0.48f, 2));
                float shore = pool + (Noise(x, z, 1.6f, 8f) - 0.55f) * 0.32f;
                elevation = Mathf.Lerp(CentreElevation - 0.095f, Mathf.Max(elevation, CentreElevation - 0.012f),
                    Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.26f, 0.57f, shore)));
            }
            return elevation;
        }

        internal float WaterHalfWidth => channelWidth * 0.89f;

        internal Color Cover(float x, float z, float height, float slope)
        {
            float variation = (Noise(x, z, 0.29f, 30f) - 0.5f) * 0.65f + (Noise(x, z, 1.95f, 2f) - 0.5f) * 0.21f;
            float drainage = HasChannel ? 1f - Mathf.SmoothStep(0f, 1f, RiverDistance(x, z) / 0.96f) : 0f;
            if (wetland)
                drainage = Mathf.Max(drainage, 1f - Mathf.Clamp01(new Vector2(x - 0.73f, z + 0.28f).magnitude / 1.65f));
            float forest = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.40f, 0.75f, climate.g + variation));
            float rock = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.10f, 0.33f, slope + height * 0.13f));
            float wet = Mathf.Max(drainage, (climate.g - 0.49f + variation * 0.4f) * 0.68f) * (1f - 0.7f * rock);
            float snow = Mathf.InverseLerp(0.34f, 0.1f, climate.r - (height - CentreElevation) * 0.16f);
            return new Color(forest, rock, wet, snow);
        }

        private float SampleElevation(float longitude, float latitude)
        {
            float u = Mathf.Repeat(longitude + 179.5f, 360f);
            float v = Mathf.Clamp(latitude + 89.5f, 0f, 179f);
            int x = Mathf.FloorToInt(u);
            int y = Mathf.Min(178, Mathf.FloorToInt(v));
            int nextX = (x + 1) % 360;
            float south = Mathf.Lerp(Elevation(x, y), Elevation(nextX, y), u - x);
            float north = Mathf.Lerp(Elevation(x, y + 1), Elevation(nextX, y + 1), u - x);
            return Mathf.Lerp(south, north, v - y);
        }

        private float Elevation(int x, int y)
        {
            var cell = grid.GetCell(x, y);
            return cell.surfaceType == NewEdenSurfaceType.Land ? cell.surfaceElevationMeters * 0.001f : 0f;
        }
    }
}
