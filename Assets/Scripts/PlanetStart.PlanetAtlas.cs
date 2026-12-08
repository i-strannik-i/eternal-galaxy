using UnityEngine;

namespace EternalGalaxy
{
    public sealed partial class PlanetStart
    {
        private Texture2D edenOrbitalAtlas;

        private readonly struct AtlasLandmass
        {
            public readonly Vector2 Center;
            public readonly Vector2 Extent;
            public readonly Color Lowland;
            public readonly Color Upland;

            public AtlasLandmass(Vector2 center, Vector2 extent, Color32 lowland, Color32 upland)
            {
                Center = center;
                Extent = extent;
                Lowland = lowland;
                Upland = upland;
            }

            public float Distance(float longitude, float latitude)
            {
                float x = Mathf.Repeat(longitude - Center.x + 0.5f, 1f) - 0.5f;
                var radius = new Vector2(x / Extent.x, (latitude - Center.y) / Extent.y);
                return 1f - radius.magnitude;
            }
        }

        // Working atlas positions in texture space. Physical dimensions and geographic coordinates are separate.
        private static readonly AtlasLandmass[] EdenContinents =
        {
            new AtlasLandmass(new Vector2(0.50f, 0.70f), new Vector2(0.151f, 0.198f),
                new Color32(92, 116, 72, 255), new Color32(142, 142, 111, 255)), // Eden
            new AtlasLandmass(new Vector2(0.238f, 0.49f), new Vector2(0.129f, 0.222f),
                new Color32(46, 99, 69, 255), new Color32(103, 126, 87, 255)), // Veres
            new AtlasLandmass(new Vector2(0.755f, 0.65f), new Vector2(0.129f, 0.212f),
                new Color32(145, 128, 83, 255), new Color32(155, 150, 140, 255)), // Targon
            new AtlasLandmass(new Vector2(0.625f, 0.27f), new Vector2(0.174f, 0.146f),
                new Color32(135, 136, 78, 255), new Color32(159, 141, 98, 255)) // Auris
        };

        private static readonly Vector2[] EdenIslands =
        {
            new Vector2(0.353f, 0.462f), new Vector2(0.384f, 0.499f), new Vector2(0.411f, 0.495f),
            new Vector2(0.790f, 0.245f), new Vector2(0.827f, 0.215f), new Vector2(0.857f, 0.195f),
            new Vector2(0.108f, 0.343f), new Vector2(0.089f, 0.310f)
        };

        private Texture2D BuildEdenOrbitalAtlas()
        {
            if (edenOrbitalAtlas != null)
                return edenOrbitalAtlas;

            const int width = 1024;
            const int height = 512;
            var pixels = new Color32[width * height];
            var azimuth = new Vector2[width];
            for (int x = 0; x < width; x++)
            {
                float angle = (x + 0.5f) * (2f * Mathf.PI / width);
                azimuth[x] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            }

            for (int y = 0; y < height; y++)
            {
                float latitude = (y + 0.5f) / height;
                float angle = (latitude - 0.5f) * Mathf.PI;
                float ring = Mathf.Cos(angle);
                float north = Mathf.Sin(angle);
                for (int x = 0; x < width; x++)
                {
                    var point = new Vector3(azimuth[x].x * ring, north, azimuth[x].y * ring);
                    pixels[y * width + x] = AtlasSurfaceColor((x + 0.5f) / width, latitude, point);
                }
            }

            edenOrbitalAtlas = new Texture2D(width, height, TextureFormat.RGBA32, true)
            {
                name = "New Eden geographic orbital atlas",
                wrapModeU = TextureWrapMode.Repeat,
                wrapModeV = TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear
            };
            edenOrbitalAtlas.SetPixels32(pixels);
            edenOrbitalAtlas.Apply(updateMipmaps: true, makeNoLongerReadable: true);
            return edenOrbitalAtlas;
        }

        private static Color32 AtlasSurfaceColor(float longitude, float latitude, Vector3 point)
        {
            float large = Mathf.PerlinNoise(point.x * 8f + point.y * 3f + 32f, point.z * 8f + 13f);
            float coastal = Mathf.PerlinNoise(point.z * 27f + 6f, point.y * 24f + point.x * 11f + 22f);
            float detail = Mathf.PerlinNoise(point.x * 87f + point.z * 13f + 48f, point.y * 74f + 32f);
            float shoreNoise = (large - 0.5f) * 0.57f + (coastal - 0.5f) * 0.26f + (detail - 0.5f) * 0.08f;
            int continent = 0;
            float elevation = EdenContinents[0].Distance(longitude, latitude);
            for (int i = 1; i < EdenContinents.Length; i++)
            {
                float candidate = EdenContinents[i].Distance(longitude, latitude);
                if (candidate > elevation)
                {
                    continent = i;
                    elevation = candidate;
                }
            }

            foreach (Vector2 island in EdenIslands)
            {
                float islandDistance = Vector2.Distance(new Vector2(longitude, latitude), island);
                elevation = Mathf.Max(elevation, 0.16f - islandDistance * 13f);
            }

            // Carve Eden's internal sea toward the eastern strait.
            Vector2 sea = new Vector2((longitude - 0.612f) / 0.103f, (latitude - 0.655f) / 0.042f);
            elevation = Mathf.Min(elevation + shoreNoise, (sea.magnitude - 1f) * 0.42f + shoreNoise * 0.34f);
            float ice = Mathf.SmoothStep(0f, 1f, (Mathf.Abs(point.y) + (coastal - 0.5f) * 0.055f - 0.963f) * 32f);
            Color color;
            if (elevation <= 0f)
            {
                Color depth = new Color32(15, 41, 79, 255);
                Color shelf = new Color32(52, 124, 132, 255);
                color = Color.Lerp(depth, shelf, Mathf.SmoothStep(0f, 1f, 1f + elevation * 5.2f));
            }
            else
            {
                float ridge = 1f - Mathf.Abs(coastal * 2f - 1f);
                float mountain = elevation * (0.44f + ridge * 0.78f);
                if (continent == 2)
                    mountain += 0.49f * Mathf.Clamp01(1f - Mathf.Abs(longitude - 0.744f + (large - 0.5f) * 0.029f) * 19f);
                if (continent == 3)
                    mountain *= 0.68f;
                AtlasLandmass land = EdenContinents[continent];
                color = Color.Lerp(land.Lowland, land.Upland, Mathf.SmoothStep(0f, 1f, (mountain - 0.18f) * 1.65f));
                color *= 0.79f + detail * 0.23f + large * 0.16f;
                float snowline = 1.29f - Mathf.Abs(point.y) * 0.70f;
                ice = Mathf.Max(ice, Mathf.SmoothStep(0f, 1f, (mountain - snowline) * 4f));
                color = Color.Lerp(new Color32(162, 151, 110, 255), color, Mathf.Clamp01(elevation * 58f));
            }

            return Color.Lerp(color, new Color32(218, 227, 234, 255), ice);
        }
    }
}
