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

        private static bool OverlapsLaunchSite(float x, float z, float margin) =>
            Inside(x, z, AcademySite, AcademyFoundation, margin) ||
            Inside(x, z, SpaceportSite, SpaceportFoundation, margin);

        private static bool Inside(float x, float z, Vector3 center, Vector2 size, float margin) =>
            Mathf.Abs(x - center.x) <= size.x * .5f + margin &&
            Mathf.Abs(z - center.z) <= size.y * .5f + margin;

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
            Color moss = new Color32(116, 144, 78, 255);
            Color soil = new Color32(143, 126, 87, 255);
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
                    float moisture = 1f - Mathf.SmoothStep(0f, 1f, (DistanceFromRiverBank(x, z) + 0.52f) / 5.3f);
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
            MeshRenderer terrain = AddLandscapeMesh(outpost, ground, Color.white, LoadRiversideTexture("Meadow"), .36f);
            AddRiversideRelief(terrain, "MeadowNormal", .43f);
            terrain.gameObject.AddComponent<MeshCollider>().sharedMesh = ground;
            terrain.shadowCastingMode = ShadowCastingMode.Off;
            SetTerrainDetail(terrain, 1);

            BuildValleyHorizon(outpost);
            BuildGroundCover(outpost);
            BuildGranite(outpost);
            BuildShrubLayer(outpost);
            BuildWoodland(outpost);
        }

        private void BuildValleyHorizon(Transform parent)
        {
            float edge = (TerrainColumns - 1) * TerrainStride * .5f;
            float north = TerrainStartZ + (TerrainRows - 1) * TerrainStride;
            const float horizon = 150f;
            AddHorizonStrip(parent, "West foothills", -edge, TerrainStartZ, -horizon, 0,
                0, TerrainStride, TerrainRows, false);
            AddHorizonStrip(parent, "East foothills", edge, TerrainStartZ, horizon, 0,
                0, TerrainStride, TerrainRows, true);
            AddHorizonStrip(parent, "North foothills", -edge - horizon, north, 0, horizon,
                (edge + horizon) * 2 / 148f, 0, 149, false);
            AddHorizonStrip(parent, "South foothills", -edge - horizon, TerrainStartZ, 0, -horizon,
                (edge + horizon) * 2 / 148f, 0, 149, true);
        }

        private void AddHorizonStrip(Transform parent, string name, float xStart, float zStart,
            float outwardX, float outwardZ, float stepX, float stepZ, int count, bool reverse)
        {
            const int bands = 24;
            var vertices = new List<Vector3>(bands * count);
            var triangles = new List<int>((bands - 1) * (count - 1) * 6);
            var colors = new List<Color>(vertices.Capacity);
            var shaded = new Color32(68, 87, 67, 255);
            var sunlit = new Color32(116, 117, 91, 255);
            for (int band = 0; band < bands; band++)
            for (int point = 0; point < count; point++)
            {
                int sample = reverse ? count - 1 - point : point;
                float fraction = band / (float)(bands - 1);
                float x = xStart + sample * stepX + outwardX * fraction;
                float z = zStart + sample * stepZ + outwardZ * fraction;
                float rolling = Mathf.PerlinNoise(x * .018f + 32, z * .024f + 16);
                float edgeHeight = GroundHeight(x - outwardX * fraction, z - outwardZ * fraction);
                float foothill = 1 + 29 * Mathf.Pow(rolling, 2.3f);
                float y = Mathf.Lerp(edgeHeight - .07f, foothill, Mathf.SmoothStep(0, 1, fraction * 3.1f));
                vertices.Add(new Vector3(x,y,z));
                colors.Add(Color.Lerp(shaded,sunlit,rolling));
                if (band < bands - 1 && point < count - 1)
                    AddLandscapeQuad(triangles, band * count + point, count);
            }
            var mesh = new Mesh { name = "New Eden horizon · " + name };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles,0);
            mesh.SetColors(colors);
            MeshRenderer renderer = AddLandscapeMesh(parent, mesh, Color.white, groundTexture, .27f);
            renderer.receiveShadows = false;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            SetTerrainDetail(renderer, 1);
        }

        private static void SetTerrainDetail(Renderer renderer, float mode)
        {
            var properties = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(properties);
            properties.SetFloat("_TerrainDetail", mode);
            renderer.SetPropertyBlock(properties);
        }

        private MeshRenderer AddLandscapeMesh(Transform parent, Mesh mesh, Color tint,
            Texture2D texture = null, float tiling = 0, float gloss = 0.04f)
        {
            if (!mesh.HasVertexAttribute(VertexAttribute.Normal))
                mesh.RecalculateNormals();
            landscapeMeshes.Add(mesh);
            var item = new GameObject(mesh.name);
            item.transform.SetParent(parent, false);
            item.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = item.AddComponent<MeshRenderer>();
            ApplySurface(renderer, tint, texture, tiling, gloss, vertexTint: mesh.HasVertexAttribute(VertexAttribute.Color));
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

            for (int i = 0; i < 6100; i++)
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

                var root = new Vector3(x, SampleLandscapeSurface(x,z) - 0.025f, z);
                Color tip = Color.Lerp(shadow, sunlit, rng.Next(36, 100) * 0.01f);
                bool clear = OverlapsLaunchSite(x, z, .2f) || InsideGardenTerrace(x, z, .15f);
                for (int blade = 0; blade < 4; blade++)
                {
                    float angle = rng.Next(360) * Mathf.Deg2Rad;
                    var side = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                    float height = rng.Next(11, 42) * 0.01f;
                    if (clear)
                        continue;
                    int first = points.Count;
                    points.Add(root - side * 0.016f);
                    points.Add(root + side * 0.016f);
                    points.Add(root + new Vector3(side.z * height * 0.43f, height, -side.x * height * 0.43f));
                    colors.Add(shadow);
                    colors.Add(shadow);
                    colors.Add(tip);
                    indices.AddRange(new[] { first, first + 1, first + 2, first + 2, first + 1, first });
                }
            }

            MountGroundVegetation(parent, "Clumped meadow grasses", points, colors, indices, .10f, flatNormals: true);
        }

        private void BuildRiverMeadows(Transform parent)
        {
            var random = new System.Random(5213);
            Color stem = new Color32(68, 96, 42, 255);
            Color pollen = new Color32(197, 174, 86, 255);
            Color violet = new Color32(130, 95, 170, 255);
            Color ivory = new Color32(213, 216, 177, 255);
            for (int section = -3; section < 6; section++)
            {
                var vertices = new List<Vector3>();
                var colors = new List<Color>();
                var indices = new List<int>();
                var normals = new List<Vector3>();
                for (int plant = 0; plant < 690; plant++)
                {
                    float z = section * 26 + Range(random, 0, 26);
                    float bank = Range(random, 2.8f, 9.5f);
                    float x = RiverCenter(z) + (plant % 2 == 0 ? 1f : -1f) * (RiverHalfWidth(z) + bank);
                    if (Mathf.PerlinNoise(x * .33f + 6, z * .23f + 5) < .41f || x < 30f)
                        continue;
                    float y = SampleLandscapeSurface(x,z);
                    if (y <= RiverLevel(z) + .11f)
                        continue;

                    var root = new Vector3(x,y-.025f,z);
                    float height = Range(random,.12f,.47f);
                    float angle = Range(random,0,Mathf.PI*2);
                    var right = new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                    Vector3 tip = root + Vector3.up * height + right * (.14f * height);
                    int first = vertices.Count;
                    vertices.Add(root - right * .023f);
                    vertices.Add(root + right * .023f);
                    vertices.Add(tip);
                    colors.Add(stem * .65f);
                    colors.Add(stem * .74f);
                    colors.Add(stem * 1.24f);
                    indices.Add(first);
                    indices.Add(first + 1);
                    indices.Add(first + 2);
                    indices.Add(first + 2);
                    indices.Add(first + 1);
                    indices.Add(first);
                    if (plant % 2 == 0)
                    {
                        Color petals = Color.Lerp(violet, ivory, plant % 4 == 0 ? .92f : Range(random,0,.24f));
                        float radius = Range(random,.036f,.085f);
                        for (int petal = 0; petal < 5; petal++)
                        {
                            float yaw = angle + petal * Mathf.PI * .4f;
                            var ray = new Vector3(Mathf.Cos(yaw), .32f, Mathf.Sin(yaw));
                            var tangent = Vector3.Cross(ray, Vector3.up);
                            int face = vertices.Count;
                            vertices.Add(tip);
                            vertices.Add(tip + (ray - tangent * .36f) * radius * .70f);
                            vertices.Add(tip + ray * radius);
                            vertices.Add(tip + (ray + tangent * .36f) * radius * .70f);
                            colors.Add(pollen);
                            colors.Add(petals);
                            colors.Add(petals * 1.09f);
                            colors.Add(petals);
                            indices.Add(face);
                            indices.Add(face + 2);
                            indices.Add(face + 1);
                            indices.Add(face);
                            indices.Add(face + 3);
                            indices.Add(face + 2);
                        }
                    }
                }
                for (int i = 0; i < vertices.Count; i++)
                    normals.Add(Vector3.up);
                var mesh = new Mesh { name = $"New Eden riverside meadow {section}" };
                mesh.SetVertices(vertices);
                mesh.SetNormals(normals);
                mesh.SetColors(colors);
                mesh.SetTriangles(indices,0);
                AddTerrainDetail(parent, mesh);
            }
        }

        private void BuildShrubLayer(Transform parent)
        {
            const int clusters = 240;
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
                    Color shade = Color.Lerp(deep, leaf, rng.Next(100) * 0.01f);
                    if (OverlapsLaunchSite(lobeX, lobeZ, width) || InsideGardenTerrace(lobeX, lobeZ, width))
                        continue;
                    int first = vertices.Count;
                    vertices.Add(center + Vector3.up * height);
                    vertices.Add(center + Vector3.right * width);
                    vertices.Add(center - Vector3.right * width * 0.72f + Vector3.up * height * 0.28f);
                    vertices.Add(center + Vector3.forward * width);
                    vertices.Add(center - Vector3.forward * width * 0.78f + Vector3.up * height * 0.25f);
                    vertices.Add(center);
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

            MountGroundVegetation(parent, "New Eden native shrub clusters", vertices, colors, triangles, .062f);
        }

        private void MountGroundVegetation(Transform parent, string name, List<Vector3> vertices, List<Color> colors,
            List<int> triangles, float minimumScreenFraction, bool flatNormals = false)
        {
            // Keep each connected tuft or shrub in a single cell, including where it straddles a border.
            var cells = new Dictionary<Vector2Int, (List<Vector3> Points, List<Color> Colors,
                List<int> Triangles, Dictionary<int, int> Remap)>();
            const float cellSize = 24f;
            int verticesPerPlant = flatNormals ? 12 : 6;
            for (int i = 0; i < triangles.Count; i += 3)
            {
                int plantStart = triangles[i] / verticesPerPlant * verticesPerPlant;
                Vector3 root = vertices[plantStart];
                Vector2Int key = new(Mathf.FloorToInt(root.x / cellSize), Mathf.FloorToInt(root.z / cellSize));
                if (!cells.TryGetValue(key, out var cell))
                {
                    cell = (new(), new(), new(), new());
                    cells.Add(key, cell);
                }

                for (int corner = 0; corner < 3; corner++)
                {
                    int original = triangles[i + corner];
                    if (!cell.Remap.TryGetValue(original, out int local))
                    {
                        local = cell.Points.Count;
                        cell.Remap.Add(original, local);
                        cell.Points.Add(vertices[original]);
                        cell.Colors.Add(colors[original]);
                    }
                    cell.Triangles.Add(local);
                }
            }

            foreach (var entry in cells)
            {
                var cell = entry.Value;
                var mesh = new Mesh { name = $"{name} {entry.Key.x},{entry.Key.y}" };
                mesh.SetVertices(cell.Points);
                mesh.SetColors(cell.Colors);
                mesh.SetTriangles(cell.Triangles, 0);
                if (flatNormals)
                {
                    var normals = new Vector3[cell.Points.Count];
                    System.Array.Fill(normals, Vector3.up);
                    mesh.normals = normals;
                }
                MeshRenderer renderer = AddLandscapeMesh(parent, mesh, Color.white);
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = flatNormals;
                mesh.UploadMeshData(true);
                ConfigureVegetationLods(renderer.gameObject, new[]
                {
                    new LOD(minimumScreenFraction, new Renderer[] { renderer }) { fadeTransitionWidth = .25f }
                });
            }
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

        private void BuildPool(Transform parent, Vector3 center)
        {
            const int segments = 40;
            const int rings = 5;
            var points = new List<Vector3>(segments * rings + 1) { center + Vector3.up * 0.07f };
            var colors = new List<Color>(points.Capacity) { new Color32(46, 85, 100, 255) };
            var uv = new List<Vector2>(points.Capacity) { new Vector2(.5f, 0) };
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
                uv.Add(new Vector2(.5f + (ring + 1f) / (rings * 2), 0));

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
            mesh.SetUVs(0, uv);
            MeshRenderer waterSurface = AddTerrainDetail(parent, mesh);
            if (riverMaterial != null)
                waterSurface.sharedMaterial = riverMaterial;
            waterSurface.receiveShadows = false;
        }
    }
}
