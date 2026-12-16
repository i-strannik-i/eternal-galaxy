using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace EternalGalaxy
{
    public sealed partial class PlanetStart
    {
        private const float TerrainStartZ = -82f;
        private const float TerrainStride = 2.45f;
        private const int TerrainRows = 107;
        private const float RiverGrade = .008f;
        private Material riverMaterial;

        private static float Backwater(float z)
        {
            float distance = (z - 91f) / 18f;
            return Mathf.Exp(-distance * distance);
        }

        private static float RiverCenter(float z) => 43f + 5.3f * Mathf.Sin(z * .038f)
            + 1.4f * Mathf.Sin(z * .102f + 1f) + 4.2f * Backwater(z);
        private static float RiverHalfWidth(float z) => 3.75f + .42f * Mathf.Sin(z * .071f + .8f)
            + 5.6f * Backwater(z);
        private static float RiverLevel(float z) => 0.45f + (z - TerrainStartZ) * RiverGrade;
        private static float DistanceFromRiverBank(float x, float z) => Mathf.Abs(x - RiverCenter(z)) - RiverHalfWidth(z);

        private static float ShapeRiverChannel(float x, float z, float terrain)
        {
            if (x <= 28f && z < 44f)
                return terrain;

            float bankDistance = DistanceFromRiverBank(x, z);
            float bankBlend = Mathf.SmoothStep(0f, 1f, (bankDistance - 1.15f) / 24f);
            float crossSection = Mathf.Clamp(bankDistance * .27f, -.94f, .62f);
            float floodplain = RiverLevel(z) + crossSection;
            float channel = Mathf.Lerp(floodplain, terrain, bankBlend);
            float influence = Mathf.Max(Mathf.SmoothStep(0, 1, (x - 28) / 7),
                Mathf.SmoothStep(0, 1, (z - 40) / 14));
            return Mathf.Lerp(terrain, channel, influence);
        }

        private void BuildVisualDevelopmentPass(Transform outpost)
        {
            BuildAlpineBackdrop(outpost);
            BuildValleyRiver(outpost);
            BuildRiverReeds(outpost);
            BuildRiverStones(outpost);
            BuildRiverMeadows(outpost);
        }

        private void BuildAlpineBackdrop(Transform parent)
        {
            // A resampled relief mesh for the visible horizon, outside the playable terrain.
            const int columns = 153;
            const int rows = 65;
            byte[] elevation = Resources.Load<TextAsset>("Colony/Riverside/AlpineRelief").bytes;
            var vertices = new List<Vector3>(columns * rows);
            var colors = new List<Color>(vertices.Capacity);
            var triangles = new List<int>((columns - 1) * (rows - 1) * 6);
            Color forest = new Color32(85, 109, 105, 255);
            Color rock = new Color32(170, 172, 172, 255);
            Color snow = new Color32(239, 230, 219, 255);

            for (int row = 0; row < rows; row++)
            for (int col = 0; col < columns; col++)
            {
                int index = row * columns + col;
                int metres = elevation[index * 2] | elevation[index * 2 + 1] << 8;
                float u = col / (float)(columns - 1);
                float v = row / (float)(rows - 1);
                float edge = Mathf.Min(Mathf.Min(u, 1f - u), v);
                float fade = Mathf.SmoothStep(0f, 1f, edge / .115f);
                float x = Mathf.Lerp(-285f, 200f, u);
                float z = Mathf.Lerp(164f, 344f, v);
                float height = Mathf.Max(0f, metres - 1250f) * .034f;
                vertices.Add(new Vector3(x, Mathf.Lerp(-2f, height, fade), z));
                Color tint = Color.Lerp(forest, rock, Mathf.InverseLerp(1800f, 2990f, metres));
                float line = 2930f + 280f * Mathf.PerlinNoise(u * 15f + 4f, v * 16f + 6f);
                float ice = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(line, line + 600f, metres));
                tint = Color.Lerp(tint, snow, ice);
                tint.a = ice;
                colors.Add(tint);
                if (row + 1 < rows && col + 1 < columns)
                    AddLandscapeQuad(triangles, index, columns);
            }

            var mesh = new Mesh { name = "New Eden · alpine horizon relief" };
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            MeshRenderer ridge = AddLandscapeMesh(parent, mesh, Color.white, LoadRiversideTexture("Cliff"), .031f);
            ridge.shadowCastingMode = ShadowCastingMode.Off;
            ridge.receiveShadows = false;
            SetTerrainDetail(ridge, 3f);
        }

        private void BuildValleyRiver(Transform parent)
        {
            var vertices = new List<Vector3>(TerrainRows * 2);
            var uv = new List<Vector2>(vertices.Capacity);
            var triangles = new List<int>((TerrainRows - 1) * 6);
            for (int row = 0; row < TerrainRows; row++)
            {
                float z = TerrainStartZ + row * TerrainStride;
                float x = RiverCenter(z);
                float width = RiverHalfWidth(z) + 2.4f;
                float level = RiverLevel(z);
                vertices.Add(new Vector3(x - width, level, z));
                vertices.Add(new Vector3(x + width, level, z));
                uv.Add(new Vector2(0f, z));
                uv.Add(new Vector2(1f, z));
                if (row < TerrainRows - 1)
                    AddLandscapeQuad(triangles, row * 2, 2);
            }

            var mesh = new Mesh { name = "New Eden winding valley river" };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(triangles, 0);
            MeshRenderer renderer = AddTerrainDetail(parent, mesh);
            renderer.receiveShadows = false;
            Shader riverShader = Resources.Load<Shader>("Colony/NewEdenRiver");
            if (riverShader != null && riverShader.isSupported)
            {
                riverMaterial = new Material(riverShader);
                riverMaterial.SetTexture("_CloudReflection", sky.GetTexture("_MainTex"));
                renderer.sharedMaterial = riverMaterial;
                renderer.gameObject.AddComponent<NewEdenRiverReflection>().Initialize(view, renderer,
                    new Vector3(0, RiverLevel(0), 0), RiverGrade);
            }
            else
            {
                ApplySurface(renderer, new Color32(61, 110, 116, 255), gloss: 0.65f);
            }
        }

        private void BuildRiverStones(Transform parent)
        {
            const int stones = 112;
            const int ringSegments = 6;
            var vertices = new List<Vector3>(stones * 8);
            var colors = new List<Color>(vertices.Capacity);
            var triangles = new List<int>(stones * ringSegments * 6);
            var random = new System.Random(27183);
            Color[] stonePalette =
            {
                new Color32(91, 101, 99, 255),
                new Color32(117, 112, 99, 255),
                new Color32(137, 132, 116, 255),
                new Color32(78, 91, 91, 255)
            };

            for (int i = 0; i < stones; i++)
            {
                float z = -72f + (float)random.NextDouble() * 144f;
                int side = random.Next(2) == 0 ? -1 : 1;
                float bankDistance = RiverHalfWidth(z) + 2.7f + (float)random.NextDouble() * 3.2f;
                float x = RiverCenter(z) + side * bankDistance;
                float radius = 0.18f + (float)random.NextDouble() * 0.42f;
                float height = radius * (0.28f + (float)random.NextDouble() * 0.34f);
                float y = SampleLandscapeSurface(x, z) - height * .11f;
                float rotation = (float)random.NextDouble() * Mathf.PI * 2f;
                float firstRadius = radius * (0.72f + (float)random.NextDouble() * 0.48f);
                int first = vertices.Count;

                vertices.Add(new Vector3(x, y + height, z));
                vertices.Add(new Vector3(x, y - height * 0.72f, z));
                colors.Add(stonePalette[random.Next(stonePalette.Length)] * 1.12f);
                colors.Add(stonePalette[random.Next(stonePalette.Length)] * 0.72f);

                for (int segment = 0; segment < ringSegments; segment++)
                {
                    float angle = rotation + segment * Mathf.PI * 2f / ringSegments;
                    float variation = 0.78f + (float)random.NextDouble() * 0.38f;
                    vertices.Add(new Vector3(
                        x + Mathf.Cos(angle) * firstRadius * variation,
                        y + ((float)random.NextDouble() - 0.5f) * height * 0.22f,
                        z + Mathf.Sin(angle) * radius * variation));
                    colors.Add(stonePalette[random.Next(stonePalette.Length)]);
                }

                for (int segment = 0; segment < ringSegments; segment++)
                {
                    int current = first + 2 + segment;
                    int next = first + 2 + (segment + 1) % ringSegments;
                    triangles.Add(first);
                    triangles.Add(next);
                    triangles.Add(current);
                    triangles.Add(first + 1);
                    triangles.Add(current);
                    triangles.Add(next);
                }
            }

            var mesh = new Mesh { name = "New Eden scattered river cobbles" };
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            MeshRenderer renderer = AddLandscapeMesh(parent, mesh, Color.white, concreteTexture, 1.2f, .11f);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private void BuildRiverReeds(Transform parent)
        {
            const int clumps = 144;
            const int blades = 6;
            var vertices = new List<Vector3>(clumps * blades * 3);
            var colors = new List<Color>(vertices.Capacity);
            var normals = new List<Vector3>(vertices.Capacity);
            var triangles = new List<int>(clumps * blades * 6);
            var random = new System.Random(6801);
            Color stem = new Color32(56, 76, 43, 255);
            Color green = new Color32(124, 145, 73, 255);
            Color straw = new Color32(163, 145, 91, 255);

            // Use the same triangle interpolation as the terrain mesh to root plants on its visible banks.
            for (int clump = 0; clump < clumps; clump++)
            {
                float z = -62f + clump * 1.46f + random.Next(-9, 10) * 0.2f;
                float x = RiverCenter(z) + (clump % 2 == 0 ? -1f : 1f) * (RiverHalfWidth(z) + random.Next(12, 27) * 0.1f);
                float y = SampleLandscapeSurface(x, z);
                if (y < RiverLevel(z) + 0.06f)
                    continue;

                for (int blade = 0; blade < blades; blade++)
                {
                    float angle = random.Next(360) * Mathf.Deg2Rad;
                    var side = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                    var lean = new Vector3(side.z, 0f, -side.x);
                    float height = random.Next(29, 86) * 0.01f;
                    var root = new Vector3(x, y - 0.055f, z) + side * random.Next(-13, 14) * 0.01f;
                    int first = vertices.Count;
                    vertices.Add(root - side * 0.024f);
                    vertices.Add(root + side * 0.024f);
                    vertices.Add(root + Vector3.up * height + lean * height * 0.37f);
                    colors.Add(stem);
                    colors.Add(stem);
                    colors.Add(Color.Lerp(green, straw, random.Next(101) * 0.01f));
                    normals.Add(Vector3.up);
                    normals.Add(Vector3.up);
                    normals.Add(Vector3.up);
                    triangles.Add(first);
                    triangles.Add(first + 1);
                    triangles.Add(first + 2);
                    triangles.Add(first + 2);
                    triangles.Add(first + 1);
                    triangles.Add(first);
                }
            }

            var mesh = new Mesh { name = "New Eden riparian reeds" };
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetNormals(normals);
            mesh.SetTriangles(triangles, 0);
            AddTerrainDetail(parent, mesh);
        }

        private static float SampleLandscapeSurface(float x, float z)
        {
            float x0 = Mathf.Floor(x / TerrainStride) * TerrainStride;
            float z0 = TerrainStartZ + Mathf.Floor((z - TerrainStartZ) / TerrainStride) * TerrainStride;
            float u = (x - x0) / TerrainStride;
            float v = (z - z0) / TerrainStride;
            float east = GroundHeight(x0 + TerrainStride, z0);
            float north = GroundHeight(x0, z0 + TerrainStride);
            if (u + v <= 1f)
                return GroundHeight(x0, z0) * (1f - u - v) + east * u + north * v;
            return GroundHeight(x0 + TerrainStride, z0 + TerrainStride) * (u + v - 1f)
                + east * (1f - v) + north * (1f - u);
        }

        private MeshRenderer AddTerrainDetail(Transform parent, Mesh mesh)
        {
            MeshRenderer renderer = AddLandscapeMesh(parent, mesh, Color.white);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return renderer;
        }

        private static void AddLandscapeQuad(List<int> triangles, int index, int columns)
        {
            triangles.Add(index);
            triangles.Add(index + columns);
            triangles.Add(index + 1);
            triangles.Add(index + 1);
            triangles.Add(index + columns);
            triangles.Add(index + columns + 1);
        }
    }
}
