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
        private Material riverMaterial;

        private static float RiverCenter(float z) => 41f + 4f * Mathf.Sin(z * 0.045f) + Mathf.Sin(z * 0.094f + 1f);
        private static float RiverHalfWidth(float z) => 3.8f + 0.45f * Mathf.Sin(z * 0.071f + 0.8f);
        private static float RiverLevel(float z) => 0.45f + (z - TerrainStartZ) * 0.008f;
        private static float DistanceFromRiverBank(float x, float z) => Mathf.Abs(x - RiverCenter(z)) - RiverHalfWidth(z);

        private static float ShapeRiverChannel(float x, float z, float terrain)
        {
            if (x <= 28f)
                return terrain;

            float bankDistance = DistanceFromRiverBank(x, z);
            float bankBlend = Mathf.SmoothStep(0f, 1f, (bankDistance - 0.95f) / 3.2f);
            float crossSection = Mathf.Clamp(bankDistance * 0.43f, -0.85f, 0.9f);
            float bankHeight = RiverLevel(z) + crossSection;
            return Mathf.Lerp(bankHeight, Mathf.Max(terrain, bankHeight), bankBlend)
                + Mathf.Min(0f, terrain - bankHeight) * Mathf.SmoothStep(0f, 1f, (bankDistance - 2f) / 2.15f);
        }

        private void BuildVisualDevelopmentPass(Transform outpost)
        {
            BuildDistantRidge(outpost, 0, 174f, 0.82f,
                new Color32(110, 125, 117, 255), new Color32(119, 130, 137, 255));
            BuildDistantRidge(outpost, 1, 197f, 1.15f,
                new Color32(98, 115, 124, 255), new Color32(107, 125, 139, 255));
            BuildDistantRidge(outpost, 2, 222f, 1.48f,
                new Color32(90, 110, 126, 255), new Color32(121, 142, 157, 255));
            BuildValleyRiver(outpost);
            BuildRiverMargins(outpost);
            BuildRiverReeds(outpost);
            BuildRiverStones(outpost);
        }

        private void BuildDistantRidge(Transform parent, int layer, float depth, float heightScale,
            Color lowerColor, Color upperColor)
        {
            const int columns = 65;
            float[] depths = { -19f, -10f, -3f, 0f, 7f, 17f };
            float[] profile = { 0f, 0.25f, 0.68f, 1f, 0.58f, 0f };
            var vertices = new List<Vector3>(columns * depths.Length);
            var colors = new List<Color>(vertices.Capacity);
            var triangles = new List<int>((columns - 1) * (depths.Length - 1) * 6);

            for (int row = 0; row < depths.Length; row++)
            for (int col = 0; col < columns; col++)
            {
                float t = col / (float)(columns - 1);
                float x = Mathf.Lerp(-139f, 139f, t);
                float crest = 1f - Mathf.Abs(Mathf.Sin(t * (layer == 0 ? 8.3f : 10.1f) + layer * 1.8f));
                float strata = Mathf.PerlinNoise(t * 19f + layer * 13.1f, 0.37f + layer * 4.2f);
                float shoulder = Mathf.PerlinNoise(t * 9f + layer * 6f, row * 0.81f);
                float peak = (9f + crest * 22f + strata * 18f) * heightScale;
                float z = depth + depths[row] + Mathf.Sin(t * 15f + layer) * 5f;
                float toe = Mathf.Min(0f, 9f - GroundHeight(x, z));
                float mountain = Mathf.Lerp(toe, 5f + peak * (0.82f + shoulder * 0.36f), profile[row]);
                vertices.Add(new Vector3(x, mountain, z));
                Color stone = Color.Lerp(lowerColor, upperColor, profile[row]);
                colors.Add(stone * (0.86f + strata * 0.23f));

                if (row < depths.Length - 1 && col < columns - 1)
                    AddLandscapeQuad(triangles, row * columns + col, columns);
            }

            var mesh = new Mesh { name = $"New Eden distant mountain ridge {layer + 1}" };
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            AddTerrainDetail(parent, mesh, seasonalSurface: 1f).receiveShadows = false;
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
                renderer.sharedMaterial = riverMaterial;
            }
            else
            {
                ApplySurface(renderer, new Color32(61, 110, 116, 255), gloss: 0.65f);
            }
        }

        private void BuildRiverMargins(Transform parent)
        {
            const float marginWidth = 3.4f;
            const float surfaceOffset = 0.025f;
            Color dampSoil = new Color32(68, 78, 61, 255);
            Color wetGrass = new Color32(105, 117, 78, 255);
            Color dryGrass = new Color32(129, 139, 94, 255);

            // Separate strips keep both banks correctly front-facing while following the actual terrain mesh.
            for (int side = -1; side <= 1; side += 2)
            {
                var vertices = new List<Vector3>(TerrainRows * 2);
                var colors = new List<Color>(vertices.Capacity);
                var triangles = new List<int>((TerrainRows - 1) * 6);

                for (int row = 0; row < TerrainRows; row++)
                {
                    float z = TerrainStartZ + row * TerrainStride;
                    float center = RiverCenter(z);
                    float inner = RiverHalfWidth(z) + 2.45f;
                    float outer = inner + marginWidth;
                    float innerX = center + side * inner;
                    float outerX = center + side * outer;
                    vertices.Add(new Vector3(innerX, SampleLandscapeSurface(innerX, z) + surfaceOffset, z));
                    vertices.Add(new Vector3(outerX, SampleLandscapeSurface(outerX, z) + surfaceOffset, z));
                    colors.Add(dampSoil);
                    colors.Add(Color.Lerp(wetGrass, dryGrass, 0.42f));

                    if (row < TerrainRows - 1)
                    {
                        int first = row * 2;
                        if (side > 0)
                            AddLandscapeQuad(triangles, first, 2);
                        else
                        {
                            int count = triangles.Count;
                            AddLandscapeQuad(triangles, first, 2);
                            for (int i = count; i < triangles.Count; i += 3)
                            {
                                int swap = triangles[i];
                                triangles[i] = triangles[i + 2];
                                triangles[i + 2] = swap;
                            }
                        }
                    }
                }

                var mesh = new Mesh { name = side < 0 ? "New Eden west wet riverbank" : "New Eden east wet riverbank" };
                mesh.SetVertices(vertices);
                mesh.SetColors(colors);
                mesh.SetTriangles(triangles, 0);
                MeshRenderer renderer = AddLandscapeMesh(parent, mesh, Color.white, gloss: 0.09f);
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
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
                float y = SampleLandscapeSurface(x, z) + height * 0.42f;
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
            MeshRenderer renderer = AddLandscapeMesh(parent, mesh, Color.white, gloss: 0.12f);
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
            AddTerrainDetail(parent, mesh, windWeight: 0.78f);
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

        private MeshRenderer AddTerrainDetail(Transform parent, Mesh mesh,
            float windWeight = 0f, float seasonalSurface = 0f)
        {
            MeshRenderer renderer = AddLandscapeMesh(parent, mesh, Color.white,
                windWeight: windWeight, seasonalSurface: seasonalSurface);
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
