using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace EternalGalaxy
{
    public sealed partial class PlanetStart
    {
        private readonly List<Mesh> landscapeMeshes = new List<Mesh>();
        private const int TerrainColumns = 105;
        private Light colonySun;
        private ShadowQuality previousShadows;
        private float previousShadowDistance;
        private bool dawnReady;

        private void BuildDawnLight()
        {
            previousShadows = QualitySettings.shadows;
            previousShadowDistance = QualitySettings.shadowDistance;
            QualitySettings.shadows = ShadowQuality.All;
            QualitySettings.shadowDistance = 36f;
            dawnReady = true;

            var lamp = new GameObject("New Eden sun").AddComponent<Light>();
            lamp.transform.SetParent(transform);
            colonySun = lamp;
            lamp.type = LightType.Directional;
            lamp.shadows = LightShadows.Soft;
            lamp.shadowStrength = 0.86f;
            lamp.shadowBias = 0.08f;
            lamp.shadowNormalBias = 0.35f;
            lamp.shadowCustomResolution = 1024;
            UpdateColonyWeather();
        }

        private void RestoreDawnQuality()
        {
            if (!dawnReady)
                return;
            QualitySettings.shadows = previousShadows;
            QualitySettings.shadowDistance = previousShadowDistance;
        }

        // Shared by the Editor terrain exporter. Samples the exact runtime terrain function;
        // values are local Unity units and are not georeferenced planetary elevations.
        public static float ExportTerrainHeight(float x, float z) => GroundHeight(x, z);
        public static int ExportTerrainColumns => TerrainColumns;
        public static int ExportTerrainRows => TerrainRows;
        public static float ExportTerrainStride => TerrainStride;
        public static float ExportTerrainStartZ => TerrainStartZ;

        private static float GroundHeight(float x, float z)
        {
            float edge = Mathf.Max(Mathf.Abs(x) - 25f, Mathf.Max(z - 31f, -z - 22f));
            float foothills = Mathf.SmoothStep(0f, 1f, edge / 18f);
            float ridges = Mathf.SmoothStep(0f, 1f, (edge - 13f) / 46f);
            float rolling = Mathf.PerlinNoise(x * 0.036f + 19f, z * 0.036f + 51f);
            float detail = Mathf.PerlinNoise(x * 0.128f + 6f, z * 0.128f + 8f);
            float mainRidge = 1f - Mathf.Abs(2f * Mathf.PerlinNoise(x * 0.018f + 91f, z * 0.024f + 20f) - 1f);
            float valley = 0.28f + 0.72f * Mathf.SmoothStep(0f, 1f, Mathf.Abs(x + 13f) / 50f);
            float height = -0.035f + foothills * (rolling * 3.2f + detail * 0.9f)
                + ridges * Mathf.Pow(mainRidge, 3f) * rolling * valley * 48f;
            return ShapeRiverChannel(x, z, height);
        }

        private void BuildLandscape(Transform outpost)
        {
            const int columns = TerrainColumns;
            const int rows = TerrainRows;
            const float stride = TerrainStride;
            var points = new Vector3[columns * rows];
            var colors = new Color[points.Length];
            var indices = new int[(columns - 1) * (rows - 1) * 6];
            Color moss = new Color32(137, 156, 120, 255);
            Color soil = new Color32(141, 122, 91, 255);
            Color shale = new Color32(111, 126, 129, 255);
            Color alluvium = new Color32(95, 107, 82, 255);

            int face = 0;
            for (int row = 0; row < rows; row++)
            for (int col = 0; col < columns; col++)
            {
                int index = row * columns + col;
                float x = (col - (columns - 1) * 0.5f) * stride;
                float z = row * stride + TerrainStartZ;
                float y = GroundHeight(x, z);
                points[index] = new Vector3(x, y, z);
                float broadPatch = Mathf.PerlinNoise(x * 0.031f + 89f, z * 0.031f + 46f);
                float finePatch = Mathf.PerlinNoise(x * 0.112f + 17f, z * 0.112f + 63f);
                float patch = Mathf.SmoothStep(0f, 1f, broadPatch * 0.68f + finePatch * 0.32f);
                Color groundTone = Color.Lerp(Color.Lerp(soil, moss, patch), shale,
                    Mathf.InverseLerp(7f, 29f, y) * 0.72f);

                // Expose mineral bedrock on steep slopes and higher ridgelines without changing terrain geometry.
                float slopeX = (GroundHeight(x + stride, z) - GroundHeight(x - stride, z)) / (2f * stride);
                float slopeZ = (GroundHeight(x, z + stride) - GroundHeight(x, z - stride)) / (2f * stride);
                float slope = Mathf.Sqrt(slopeX * slopeX + slopeZ * slopeZ);
                float rockExposure = Mathf.Clamp01(Mathf.InverseLerp(0.24f, 0.82f, slope) * 0.78f
                    + Mathf.InverseLerp(23f, 43f, y) * 0.38f);
                Color mineral = Color.Lerp(shale, new Color32(151, 145, 128, 255),
                    Mathf.SmoothStep(0f, 1f, finePatch));
                groundTone = Color.Lerp(groundTone, mineral, rockExposure * 0.82f);
                colors[index] = groundTone;

                if (x > 28f)
                {
                    float moisture = 1f - Mathf.SmoothStep(0f, 1f, (DistanceFromRiverBank(x, z) + 0.6f) / 3.1f);
                    colors[index] = Color.Lerp(colors[index], alluvium, moisture * 0.85f);
                }
                if (row == rows - 1 || col == columns - 1)
                    continue;

                indices[face++] = index;
                indices[face++] = index + columns;
                indices[face++] = index + 1;
                indices[face++] = index + 1;
                indices[face++] = index + columns;
                indices[face++] = index + columns + 1;
            }

            Mesh ground = new Mesh { name = "New Eden terrain", vertices = points, colors = colors, triangles = indices };
            MeshRenderer terrain = AddLandscapeMesh(outpost, ground, Color.white, groundTexture, 0.48f, seasonalSurface: 1f);
            terrain.gameObject.AddComponent<MeshCollider>().sharedMesh = ground;
            terrain.shadowCastingMode = ShadowCastingMode.Off;

            BuildGroundCover(outpost);
            BuildGranite(outpost);
            BuildShrubLayer(outpost);
            BuildSilverleaf(outpost);
            var rng = new System.Random(43);
            for (int i = 0; i < 60; i++)
            {
                float x = (i % 2 == 0 ? -1 : 1) * rng.Next(18, 66);
                float z = rng.Next(-34, 96);
                if (x < -13 && z > 10 && z < 29)
                    continue;
                float height = rng.Next(34, 69) * 0.1f;
                int turn = rng.Next(360);
                if (x <= 28f || DistanceFromRiverBank(x, z) > 2.5f)
                    BuildTree(outpost, new Vector3(x, SampleLandscapeSurface(x, z) - 0.12f, z), height, turn);
            }
        }

        private MeshRenderer AddLandscapeMesh(Transform parent, Mesh mesh, Color tint,
            Texture2D texture = null, float tiling = 0, float gloss = 0.04f,
            float windWeight = 0f, float seasonalSurface = 0f)
        {
            if (!mesh.HasVertexAttribute(VertexAttribute.Normal))
                mesh.RecalculateNormals();
            landscapeMeshes.Add(mesh);
            var item = new GameObject(mesh.name);
            item.transform.SetParent(parent, false);
            item.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = item.AddComponent<MeshRenderer>();
            ApplySurface(renderer, tint, texture, tiling, gloss, vertexTint: mesh.HasVertexAttribute(VertexAttribute.Color));
            var properties = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(properties);
            properties.SetFloat("_WindWeight", windWeight);
            properties.SetFloat("_SeasonWeight", seasonalSurface);
            renderer.SetPropertyBlock(properties);
            return renderer;
        }

        private void BuildGroundCover(Transform parent)
        {
            var rng = new System.Random(302);
            var points = new List<Vector3>();
            var colors = new List<Color>();
            var indices = new List<int>();
            Color shadow = new Color32(53, 65, 38, 255);
            Color sunlit = new Color32(117, 129, 67, 255);

            for (int i = 0; i < 2600; i++)
            {
                float x = rng.Next(-450, 450) * 0.1f;
                float z = rng.Next(-205, 485) * 0.1f;
                if (Mathf.Abs(x) < 3.1f || (new Vector2(x, z) - new Vector2(Arrival.x, Arrival.z)).sqrMagnitude < 16f
                    || (z > 9f && z < 19f && x > -18f && x < 5f)
                    || (z > 2f && z < 5f && x > 0f && x < 10f)
                    || (x < -13f && x > -30f && z > 12f && z < 28f)
                    || (x > 28f && DistanceFromRiverBank(x, z) < 1.2f))
                    continue;
                if (Mathf.PerlinNoise(x * 0.16f + 14f, z * 0.16f + 63f) < 0.43f)
                    continue;

                var root = new Vector3(x, GroundHeight(x, z) - 0.04f, z);
                Color tip = Color.Lerp(shadow, sunlit, rng.Next(36, 100) * 0.01f);
                for (int blade = 0; blade < 4; blade++)
                {
                    float angle = rng.Next(360) * Mathf.Deg2Rad;
                    var side = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                    float height = rng.Next(14, 53) * 0.01f;
                    int first = points.Count;
                    points.Add(root - side * 0.028f);
                    points.Add(root + side * 0.028f);
                    points.Add(root + new Vector3(side.z * height * 0.43f, height, -side.x * height * 0.43f));
                    colors.Add(shadow);
                    colors.Add(shadow);
                    colors.Add(tip);
                    indices.AddRange(new[] { first, first + 1, first + 2, first + 2, first + 1, first });
                }
            }

            var mesh = new Mesh { name = "Clumped meadow grasses" };
            mesh.SetVertices(points);
            mesh.SetColors(colors);
            var normals = new List<Vector3>(points.Count);
            for (int i = 0; i < points.Count; i++)
                normals.Add(Vector3.up);
            mesh.SetNormals(normals);
            mesh.SetTriangles(indices, 0);
            MeshRenderer grass = AddLandscapeMesh(parent, mesh, Color.white, windWeight: 0.92f);
            grass.shadowCastingMode = ShadowCastingMode.Off;
        }

        private void BuildShrubLayer(Transform parent)
        {
            const int clusters = 360;
            var vertices = new List<Vector3>(clusters * 3 * 6);
            var colors = new List<Color>(vertices.Capacity);
            var triangles = new List<int>(clusters * 3 * 8 * 3);
            var rng = new System.Random(9147);
            Color deep = new Color32(48, 75, 57, 255);
            Color leaf = new Color32(91, 119, 72, 255);
            Color sunlit = new Color32(139, 145, 83, 255);

            for (int i = 0; i < clusters; i++)
            {
                float x = rng.Next(-510, 510) * 0.1f;
                float z = rng.Next(-760, 760) * 0.1f;
                if (Mathf.Abs(x) < 5.2f && z > -17f && z < 28f)
                    continue;
                if (Mathf.Abs(x) < 19f && z > 8f && z < 30f)
                    continue;
                if (x > 28f && DistanceFromRiverBank(x, z) < 5.8f)
                    continue;
                if (Mathf.PerlinNoise(x * 0.052f + 32f, z * 0.052f + 71f) < 0.34f)
                    continue;

                float ground = GroundHeight(x, z);
                float size = rng.Next(45, 105) * 0.01f;
                int lobes = 2 + rng.Next(3);
                for (int lobe = 0; lobe < lobes; lobe++)
                {
                    float angle = rng.Next(360) * Mathf.Deg2Rad;
                    float radius = size * rng.Next(18, 46) * 0.01f;
                    float lobeX = x + Mathf.Cos(angle) * radius;
                    float lobeZ = z + Mathf.Sin(angle) * radius;
                    // Sample each lobe independently so shrub crowns follow sloped terrain instead of floating on a flat cluster base.
                    Vector3 center = new Vector3(lobeX, GroundHeight(lobeX, lobeZ) - 0.025f, lobeZ);
                    float width = size * rng.Next(48, 78) * 0.01f;
                    float height = size * rng.Next(55, 105) * 0.01f;
                    int first = vertices.Count;
                    vertices.Add(center + Vector3.up * height);
                    vertices.Add(center + Vector3.right * width);
                    vertices.Add(center - Vector3.right * width * 0.72f + Vector3.up * height * 0.28f);
                    vertices.Add(center + Vector3.forward * width);
                    vertices.Add(center - Vector3.forward * width * 0.78f + Vector3.up * height * 0.25f);
                    vertices.Add(center);
                    Color shade = Color.Lerp(deep, leaf, rng.Next(100) * 0.01f);
                    Color crown = Color.Lerp(leaf, sunlit, rng.Next(100) * 0.01f);
                    colors.Add(crown);
                    colors.Add(shade);
                    colors.Add(shade);
                    colors.Add(Color.Lerp(shade, crown, 0.65f));
                    colors.Add(shade);
                    colors.Add(deep);
                    int[] faces = { 0, 1, 3, 0, 3, 2, 0, 2, 4, 0, 4, 1, 1, 5, 3, 3, 5, 2, 2, 5, 4, 4, 5, 1 };
                    for (int face = 0; face < faces.Length; face++)
                        triangles.Add(first + faces[face]);
                }
            }

            var mesh = new Mesh { name = "New Eden native shrub clusters" };
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            MeshRenderer renderer = AddLandscapeMesh(parent, mesh, Color.white, windWeight: 0.48f);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        // FL-ED-001 "Серебролист": a cool-toned, low-growing shrub of forest edges and foothills.
        // Kept separate from the generic native shrub layer so its habitat and silhouette remain legible.
        private void BuildSilverleaf(Transform parent)
        {
            const int candidates = 132;
            var vertices = new List<Vector3>(candidates * 4 * 6);
            var colors = new List<Color>(vertices.Capacity);
            var triangles = new List<int>(candidates * 4 * 24);
            var rng = new System.Random(41001);
            Color deep = new Color32(65, 83, 82, 255);
            Color silver = new Color32(139, 158, 151, 255);
            Color pale = new Color32(180, 188, 169, 255);

            for (int site = 0; site < candidates; site++)
            {
                float x = rng.Next(-540, 541) * 0.1f;
                float z = rng.Next(-690, 1061) * 0.1f;
                float foothillEdge = Mathf.Max(Mathf.Abs(x) - 25f,
                    Mathf.Max(z - 31f, -z - 22f));

                // Restrict the species to the transition from valley floor to rolling foothills.
                if (foothillEdge < 5.5f || foothillEdge > 38f)
                    continue;
                if (Mathf.Abs(x) < 13f && z > -18f && z < 31f)
                    continue;
                if (x > 28f && DistanceFromRiverBank(x, z) < 8f)
                    continue;

                const float sample = 1f;
                float dx = (GroundHeight(x + sample, z) - GroundHeight(x - sample, z)) / (2f * sample);
                float dz = (GroundHeight(x, z + sample) - GroundHeight(x, z - sample)) / (2f * sample);
                float slope = Mathf.Sqrt(dx * dx + dz * dz);
                if (slope > 0.66f)
                    continue;

                float habitatNoise = Mathf.PerlinNoise(x * 0.041f + 14.2f, z * 0.039f + 61.8f);
                if (habitatNoise < 0.37f)
                    continue;

                int lobes = 3 + rng.Next(3);
                float spread = rng.Next(42, 76) * 0.01f;
                for (int lobe = 0; lobe < lobes; lobe++)
                {
                    float angle = rng.Next(360) * Mathf.Deg2Rad;
                    float offset = spread * rng.Next(18, 55) * 0.01f;
                    float lx = x + Mathf.Cos(angle) * offset;
                    float lz = z + Mathf.Sin(angle) * offset * 0.82f;
                    Vector3 ground = new Vector3(lx, SampleLandscapeSurface(lx, lz) - 0.018f, lz);
                    float radius = rng.Next(20, 39) * 0.01f;
                    float height = rng.Next(19, 34) * 0.01f;
                    int first = vertices.Count;

                    // Faceted six-point leaf mound: broad at the base, softly peaked and slightly irregular.
                    vertices.Add(ground + Vector3.up * height);
                    vertices.Add(ground + Vector3.right * radius);
                    vertices.Add(ground - Vector3.right * radius * 0.88f);
                    vertices.Add(ground + Vector3.forward * radius * 0.82f);
                    vertices.Add(ground - Vector3.forward * radius * 0.76f);
                    vertices.Add(ground + Vector3.up * (height * 0.18f));
                    Color crown = Color.Lerp(silver, pale, rng.Next(100) * 0.01f);
                    colors.Add(crown);
                    colors.Add(deep);
                    colors.Add(Color.Lerp(deep, silver, 0.42f));
                    colors.Add(silver);
                    colors.Add(deep);
                    colors.Add(Color.Lerp(silver, pale, 0.42f));

                    int[] faces = {
                        0, 1, 3, 0, 3, 2, 0, 2, 4, 0, 4, 1,
                        1, 5, 3, 3, 5, 2, 2, 5, 4, 4, 5, 1
                    };
                    for (int face = 0; face < faces.Length; face++)
                        triangles.Add(first + faces[face]);
                }
            }

            var mesh = new Mesh { name = "FL-ED-001 Silverleaf foothill shrubs" };
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            MeshRenderer renderer = AddLandscapeMesh(parent, mesh, Color.white, windWeight: 0.36f, seasonalSurface: 0.12f);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private void BuildGranite(Transform parent)
        {
            var rng = new System.Random(147);
            var points = new List<Vector3>();
            var indices = new List<int>();
            var colors = new List<Color>();
            var slate = new Color32(119, 124, 120, 255);
            var moss = new Color32(111, 121, 71, 255);
            var outcrops = new[]
            {
                new Vector2(-5.3f, -10.8f), new Vector2(5.2f, -9.1f), new Vector2(4.0f, -3.2f),
                new Vector2(-5.3f, 9.2f), new Vector2(15.7f, 9.5f), new Vector2(-15.2f, 18.3f),
                new Vector2(-24.4f, 25.9f), new Vector2(13.4f, 21.3f), new Vector2(5.8f, 26.4f),
                new Vector2(-10f, 34f), new Vector2(20.3f, 28.7f), new Vector2(24.4f, 0.4f)
            };
            const int sides = 6;
            foreach (Vector2 cluster in outcrops)
            for (int rock = 0; rock < 6; rock++)
            {
                float x = cluster.x + rng.Next(-23, 24) * 0.1f;
                float z = cluster.y + rng.Next(-16, 17) * 0.1f;
                float scale = (rock == 0 ? 1f : 0.40f) * rng.Next(32, 99) * 0.01f;
                Vector3 center = new Vector3(x, GroundHeight(x, z), z);
                int start = points.Count;
                points.Add(center + Vector3.up * scale * 0.78f + Vector3.right * scale * 0.19f);
                colors.Add(Color.Lerp(slate, moss, rock % 3 * 0.31f));
                for (int side = 0; side < sides; side++)
                {
                    float angle = (side * 60 + rock * 23) * Mathf.Deg2Rad;
                    float radius = scale * rng.Next(60, 110) * 0.01f;
                    points.Add(center + new Vector3(Mathf.Cos(angle) * radius,
                        scale * rng.Next(-8, 24) * 0.01f, Mathf.Sin(angle) * radius * 0.69f));
                    colors.Add(Color.Lerp(slate, moss, rng.Next(0, 60) * 0.01f));
                    indices.Add(start);
                    indices.Add(start + 1 + (side + 1) % sides);
                    indices.Add(start + 1 + side);
                }
            }

            var mesh = new Mesh { name = "Granite and moss outcrops" };
            mesh.SetVertices(points);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices, 0);
            AddLandscapeMesh(parent, mesh, Color.white, concreteTexture, 1.75f);
        }

        private void AddConiferCrown(Transform tree, float height, float turn)
        {
            const int segments = 9;
            var points = new List<Vector3>(60);
            var colors = new List<Color>(60);
            var indices = new List<int>(252);
            var shaded = new Color32(49, 74, 63, 255);
            var needles = new Color32(108, 136, 99, 255);
            for (int tier = 0; tier < 4; tier++)
            {
                int start = points.Count;
                float lower = 0.39f + tier * 0.135f;
                float radius = height * (0.25f - tier * 0.049f);
                for (int segment = 0; segment < segments; segment++)
                {
                    float angle = segment * (2f * Mathf.PI / segments) + tier * 0.81f;
                    float spread = 0.77f + 0.25f * Mathf.PerlinNoise(segment * 1.41f, turn + tier);
                    points.Add(new Vector3(Mathf.Cos(angle) * radius * spread,
                        height * (lower + Mathf.Sin(segment * 2.3f + turn) * 0.031f),
                        Mathf.Sin(angle) * radius * spread));
                    colors.Add(Color.Lerp(shaded, needles, spread * 0.81f));
                }
                points.Add(new Vector3(0, height * (lower + 0.275f), 0));
                colors.Add(needles);
                points.Add(new Vector3(0, height * (lower - 0.036f), 0));
                colors.Add(shaded);

                for (int segment = 0; segment < segments; segment++)
                {
                    int current = start + segment;
                    int next = start + (segment + 1) % segments;
                    indices.Add(current);
                    indices.Add(start + segments);
                    indices.Add(next);
                    indices.Add(current);
                    indices.Add(next);
                    indices.Add(start + segments + 1);
                }
            }

            var mesh = new Mesh { name = "Conifer crown" };
            mesh.SetVertices(points);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices, 0);
            AddLandscapeMesh(tree, mesh, Color.white, windWeight: 0.42f);
        }

        private void AddBroadleafCrown(Transform tree, float height, float turn)
        {
            // One combined low-poly canopy mesh: several overlapping lobes create a broad,
            // irregular deciduous silhouette without spawning per-leaf GameObjects.
            var vertices = new List<Vector3>(5 * 6);
            var colors = new List<Color>(5 * 6);
            var triangles = new List<int>(5 * 24);
            Color deep = new Color32(42, 75, 58, 255);
            Color mid = new Color32(78, 112, 73, 255);
            Color light = new Color32(126, 145, 86, 255);
            int lobes = 4 + Mathf.Abs(Mathf.RoundToInt(turn)) % 2;
            for (int lobe = 0; lobe < lobes; lobe++)
            {
                float angle = turn * Mathf.Deg2Rad + lobe * Mathf.PI * 2f / lobes;
                float spread = height * (0.12f + 0.035f * Mathf.Sin(lobe * 2.1f + turn));
                Vector3 center = new Vector3(Mathf.Cos(angle) * spread, height * (0.67f + 0.055f * (lobe % 2)),
                    Mathf.Sin(angle) * spread);
                float radius = height * (0.19f + 0.025f * Mathf.Sin(turn * 0.07f + lobe));
                float vertical = radius * (0.82f + 0.12f * Mathf.Cos(lobe * 1.7f));
                int first = vertices.Count;
                vertices.Add(center + Vector3.up * vertical);
                vertices.Add(center - Vector3.up * vertical * 0.82f);
                vertices.Add(center + Vector3.right * radius);
                vertices.Add(center - Vector3.right * radius);
                vertices.Add(center + Vector3.forward * radius * 0.92f);
                vertices.Add(center - Vector3.forward * radius * 0.92f);
                Color crown = Color.Lerp(mid, light, 0.25f + 0.25f * Mathf.Sin(lobe * 1.9f + turn));
                colors.Add(crown);
                colors.Add(deep);
                colors.Add(mid);
                colors.Add(deep);
                colors.Add(Color.Lerp(mid, light, 0.55f));
                colors.Add(deep);
                int[] faces = {
                    0, 2, 4, 0, 4, 3, 0, 3, 5, 0, 5, 2,
                    1, 4, 2, 1, 3, 4, 1, 5, 3, 1, 2, 5
                };
                for (int i = 0; i < faces.Length; i++)
                    triangles.Add(first + faces[i]);
            }
            var mesh = new Mesh { name = "New Eden broadleaf canopy" };
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            MeshRenderer renderer = AddLandscapeMesh(tree, mesh, Color.white, windWeight: 0.42f);
            renderer.shadowCastingMode = ShadowCastingMode.On;
        }

        private void BuildPool(Transform parent, Vector3 center)
        {
            const int segments = 40;
            const int rings = 5;
            var points = new List<Vector3>(segments * rings + 1) { center + Vector3.up * 0.07f };
            var colors = new List<Color>(points.Capacity) { new Color32(46, 85, 100, 255) };
            var indices = new List<int>();
            var shallow = new Color32(91, 131, 118, 255);
            var bank = new Color32(99, 112, 82, 255);

            for (int ring = 0; ring < rings; ring++)
            for (int segment = 0; segment < segments; segment++)
            {
                float angle = segment * (2f * Mathf.PI / segments);
                float shape = 1f + Mathf.Sin(angle * 3f) * 0.12f + Mathf.Sin(angle * 5f + 2.2f) * 0.067f;
                float radius = shape * (ring + 1) / rings;
                var radial = new Vector3(Mathf.Cos(angle) * 7.3f, 0, Mathf.Sin(angle) * 5.15f);
                points.Add(center + radial * radius + Vector3.up * (ring == rings - 1 ? 0f : 0.07f));
                Color water = Color.Lerp(colors[0], shallow, Mathf.Pow((ring + 1f) / rings, 3f));
                colors.Add(ring == rings - 1 ? bank : water * (0.93f + 0.07f * Mathf.Sin(segment * 2.4f + ring)));

                int current = 1 + ring * segments + segment;
                int next = 1 + ring * segments + (segment + 1) % segments;
                if (ring == 0)
                {
                    indices.Add(0);
                    indices.Add(next);
                    indices.Add(current);
                }
                else
                {
                    indices.Add(current - segments);
                    indices.Add(next - segments);
                    indices.Add(current);
                    indices.Add(current);
                    indices.Add(next - segments);
                    indices.Add(next);
                }
            }

            var mesh = new Mesh { name = "Wetland tarn and shoreline" };
            mesh.SetVertices(points);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices, 0);
            AddLandscapeMesh(parent, mesh, Color.white, gloss: 0.57f).shadowCastingMode = ShadowCastingMode.Off;
        }
    }
}
