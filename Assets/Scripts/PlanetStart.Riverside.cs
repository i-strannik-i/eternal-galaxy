using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace EternalGalaxy
{
    public sealed partial class PlanetStart
    {
        private const float RiversidePathWidth = 2.2f;
        private static readonly Vector2 GardenCenter = new(29.5f, 19.2f);
        private static readonly Vector2 Overlook = new(40.3f, 10.1f);
        private static readonly Vector2[] RiversideWalk =
        {
            new(11, 14), new(13.2f, 8.3f), new(18.5f, 7.3f), new(24.5f, 7.7f),
            new(30, 8.5f), new(34.5f, 9.1f), Overlook
        };

        private static readonly Color TerraceStone = new Color32(137, 128, 112, 255);
        private static readonly Color GardenMetal = new Color32(170, 172, 158, 255);
        private static readonly Color WindowAmber = new Color32(235, 169, 90, 255);
        private Material gardenGlass;

        private static bool InsideGardenTerrace(float x, float z, float margin) =>
            Mathf.Abs(x - GardenCenter.x) < 6.43f + margin &&
            Mathf.Abs(z - GardenCenter.y) < 6.33f + margin;

        private static float WestBank(float z) => RiverCenter(z) - RiverHalfWidth(z);

        private void BuildRiverside(Transform outpost)
        {
            Transform root = Building(outpost, "New Eden · Riverside terraces", Vector3.zero);
            BuildRiversideWalk(root);
            BuildGardenTerrace(root);
            BuildRiversideGrove(root);
            BuildShoreBoulders(root);
        }

        private void BuildRiversideWalk(Transform root)
        {
            var points = new List<Vector2>();
            for (int i = 1; i < RiversideWalk.Length; i++)
            {
                Vector2 a = RiversideWalk[i - 1];
                Vector2 b = RiversideWalk[i];
                RegisterColonyMapRoad(root, a, b, RiversidePathWidth);
                int divisions = Mathf.CeilToInt(Vector2.Distance(a, b) * 2f);
                for (int division = 0; division < divisions; division++)
                    points.Add(Vector2.Lerp(a, b, division / (float)divisions));
            }
            points.Add(Overlook);
            var vertices = new List<Vector3>(points.Count * 2);
            var colors = new List<Color>(vertices.Capacity);
            var indices = new List<int>();
            for (int i = 0; i < points.Count; i++)
            {
                Vector2 direction = (points[Mathf.Min(i + 1, points.Count - 1)] - points[Mathf.Max(0, i - 1)]).normalized;
                float width = Mathf.Lerp(RiversidePathWidth, 3.8f, Mathf.InverseLerp(37f, Overlook.x, points[i].x));
                Vector2 side = new Vector2(direction.y, -direction.x) * (width * .5f);
                vertices.Add(RiversideGround(points[i] - side, .032f));
                vertices.Add(RiversideGround(points[i] + side, .032f));
                Color tint = Color.Lerp(TerraceStone, new Color32(164, 151, 129, 255),
                    Mathf.PerlinNoise(points[i].x * .17f, points[i].y * .32f));
                colors.Add(tint);
                colors.Add(tint);
                if (i + 1 < points.Count)
                    AddLandscapeQuad(indices, i * 2, 2);
            }

            var path = new Mesh { name = "Riverside · stone path" };
            path.SetVertices(vertices);
            path.SetColors(colors);
            path.SetTriangles(indices, 0);
            MeshRenderer pathRenderer = AddLandscapeMesh(root, path, Color.white, LoadRiversideTexture("ShoreStone"), .54f);
            pathRenderer.shadowCastingMode = ShadowCastingMode.Off;
            AddRiversideRelief(pathRenderer, "ShoreStoneNormal", .58f);

            var rails = new RiversideMesh();
            var lanterns = new RiversideMesh();
            for (int i = 0; i <= 4; i++)
            {
                float z = 7.9f + i * 1.15f;
                Vector3 foot = RiversideGround(new Vector2(WestBank(z) - .95f, z), -.07f);
                rails.Box(foot + Vector3.up * .50f, new Vector3(.13f, 1.14f, .13f), Frame);
                lanterns.Box(foot + Vector3.up * 1.08f, new Vector3(.18f, .10f, .18f), WindowAmber);

                if (i == 4)
                    continue;
                float nextZ = z + 1.15f;
                Vector3 next = RiversideGround(new Vector2(WestBank(nextZ) - .95f, nextZ), -.07f);
                rails.Beam(foot + Vector3.up * .94f, next + Vector3.up * .94f, .12f, GardenMetal);
                rails.Beam(foot + Vector3.up * .49f, next + Vector3.up * .49f, .055f, Alloy);
            }
            AddRiversideMesh(root, rails, "Riverside · overlook railing", solid: true);
            AddRiversideMesh(root, lanterns, "Riverside · amber markers", glow: .46f);
        }

        private void BuildGardenTerrace(Transform root)
        {
            const float floor = 1.70f;
            var shell = new RiversideMesh();
            var stone = new RiversideMesh();
            var lamps = new RiversideMesh();
            var vegetation = new RiversideMesh();
            Vector3 center = new(GardenCenter.x, floor, GardenCenter.y);

            stone.Box(center - Vector3.up * 1.23f, new Vector3(12.6f, 2.46f, 12.4f), TerraceStone);
            stone.Box(center - Vector3.up * .13f, new Vector3(12.85f, .26f, 12.65f), GardenMetal);
            for (int row = 0; row < 3; row++)
            for (int block = 0; block < 10; block++)
            {
                float x = center.x - 5.55f + block * 1.23f + (row % 2 == 0 ? 0f : .38f);
                var tint = Color.Lerp(TerraceStone, Alloy, Mathf.PerlinNoise(block * 1.22f, row * 1.13f) * .48f);
                stone.Box(new Vector3(x, floor - .46f - row * .43f, center.z - 6.24f),
                    new Vector3(1.19f, .38f, .29f), tint);
            }

            // Join the path to the top with real walkable treads under the navigation climb limit.
            const int steps = 9;
            const float run = .38f;
            float stairEdge = center.z - 6.22f;
            Vector3 bottom = RiversideGround(new Vector2(center.x, stairEdge - steps * run), -.035f);
            for (int step = 0; step < steps; step++)
            {
                float top = Mathf.Lerp(bottom.y, floor, (step + 1f) / steps);
                float height = top - bottom.y + .22f;
                float z = stairEdge - (steps - step - .5f) * run;
                stone.Box(new Vector3(center.x, top - height * .5f, z), new Vector3(2.6f, height, run + .014f),
                    step % 2 == 0 ? GardenMetal : TerraceStone);
            }

            RegisterColonyMapRoad(root, new Vector2(center.x, 8.4f), new Vector2(center.x, stairEdge), 2.6f);
            AddRiversideMesh(root, stone, "Riverside · terrace and stairs", solid: true, stone: true);

            // The entrance and interior aisle align with the public terrace.
            Vector3 lanternHome = center + new Vector3(0, 0, -4.25f);
            for (int side = -1; side <= 1; side += 2)
            {
                shell.Box(lanternHome + new Vector3(side * 1.31f, 1.02f, 0), new Vector3(.22f, 2.04f, .26f), GardenMetal);
                shell.Box(center + new Vector3(side * 2.0f, .24f, .22f), new Vector3(1.28f, .48f, 5.4f), Frame);
                lamps.Box(center + new Vector3(side * 2.0f, .50f, .22f), new Vector3(1.27f, .036f, 5.37f), WindowAmber);
                for (int bed = 0; bed < 7; bed++)
                {
                    Color leaves = Color.Lerp(TerraceStone, Leaf, .65f + .30f * (bed % 2));
                    Vector3 plant = center + new Vector3(side * 2.0f, .51f, -2.05f + bed * .73f);
                    for (int leaf = 0; leaf < 6; leaf++)
                    {
                        float azimuth = leaf * 2.4f + bed * .74f;
                        Vector3 reach = new(Mathf.Cos(azimuth) * .42f, .29f + (leaf % 3) * .08f,
                            Mathf.Sin(azimuth) * .27f);
                        vegetation.Blade(plant, reach, Color.Lerp(leaves, Leaf, leaf * .13f));
                    }
                }
            }
            shell.Box(lanternHome + Vector3.up * 2.10f, new Vector3(2.88f, .20f, .55f), Ceramic);
            lamps.Box(lanternHome + new Vector3(0, 1.96f, -.26f), new Vector3(2.34f, .08f, .08f), WindowAmber);
            BuildGardenDome(root, center, shell, lamps);
            AddRiversideMesh(root, shell, "Riverside · garden structure", solid: true);
            AddRiversideMesh(root, vegetation, "Riverside · greenhouse seedlings");
            AddRiversideMesh(root, lamps, "Riverside · garden glazing lights", glow: .44f);
        }

        private void BuildGardenDome(Transform root, Vector3 center, RiversideMesh shell, RiversideMesh lamps)
        {
            const int sectors = 20;
            const int rings = 5;
            const float rim = 1.28f;
            const float rise = 3.75f;
            const float width = 5.25f;
            const float depth = 4.12f;
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var indices = new List<int>();
            Vector3 crown = center + Vector3.up * (rim + rise);
            for (int row = 0; row < rings; row++)
            for (int sector = 0; sector < sectors; sector++)
            {
                float elevation = row * Mathf.PI * .5f / rings;
                float azimuth = Mathf.PI * 2f * sector / sectors;
                float radial = Mathf.Cos(elevation);
                var unit = new Vector3(Mathf.Cos(azimuth) * radial, Mathf.Sin(elevation), Mathf.Sin(azimuth) * radial);
                vertices.Add(center + Vector3.up * rim + Vector3.Scale(unit, new Vector3(width, rise, depth)));
                normals.Add(Vector3.Scale(unit, new Vector3(1f / width, 1f / rise, 1f / depth)).normalized);
            }

            int top = vertices.Count;
            vertices.Add(crown);
            normals.Add(Vector3.up);
            for (int row = 0; row < rings; row++)
            for (int sector = 0; sector < sectors; sector++)
            {
                int a = row * sectors + sector;
                int b = row * sectors + (sector + 1) % sectors;
                if (row + 1 < rings)
                {
                    int c = a + sectors;
                    int d = b + sectors;
                    indices.AddRange(new[] { a, c, b, b, c, d });
                    if (sector % 2 == 0)
                    {
                        shell.Beam(vertices[a], vertices[c], .095f, Ceramic);
                        if (row % 2 == 0)
                            shell.Beam(vertices[b], vertices[c], .045f, GardenMetal);
                    }
                }
                else
                {
                    indices.AddRange(new[] { a, top, b });
                    if (sector % 2 == 0)
                        shell.Beam(vertices[a], crown, .08f, Ceramic);
                }
                if (row == 0 || row % 2 == 1)
                    shell.Beam(vertices[a], vertices[b], row == 0 ? .19f : .076f, GardenMetal);
                if (row != 0 || sector == 14 || sector == 15)
                    continue;
                Vector3 belowA = vertices[a] - Vector3.up * (rim - .32f);
                Vector3 belowB = vertices[b] - Vector3.up * (rim - .32f);
                shell.Beam(belowA, belowB, .57f, TerraceStone);
                shell.Beam(belowA, vertices[a], .105f, Ceramic);
                lamps.Beam(belowA + Vector3.up * .44f, belowB + Vector3.up * .44f, .086f, WindowAmber);
                indices.AddRange(new[] { a, b, vertices.Count, b, vertices.Count + 1, vertices.Count });
                vertices.Add(belowA);
                vertices.Add(belowB);
                normals.Add(normals[a]);
                normals.Add(normals[b]);
            }

            var roof = new Mesh { name = "Riverside · greenhouse glass" };
            roof.SetVertices(vertices);
            roof.SetNormals(normals);
            roof.SetTriangles(indices, 0);
            gardenGlass = new Material(Resources.Load<Shader>("Colony/RiversideGlass"));
            MeshRenderer renderer = AddLandscapeMesh(root, roof, Color.white);
            renderer.sharedMaterial = gardenGlass;
            renderer.SetPropertyBlock(null);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private void BuildRiversideGrove(Transform root)
        {
            // Clear tread, landing areas and water. Keep each trunk anchored to the terrain in both LODs.
            Vector2[] grove = { new(24.3f, 14.7f), new(23.1f, 18.4f), new(24.6f, 24.7f),
                new(34.5f, 26.1f), new(35.9f, 23.8f), new(35.4f, 14.7f), new(32.8f, 4.8f) };
            var near = new WoodlandMesh();
            var far = new WoodlandMesh();
            for (int i = 0; i < grove.Length; i++)
            {
                Vector3 trunk = RiversideGround(grove[i], -.07f);
                float height = 3.1f + (i * 3 % 5) * .68f;
                bool broadleaf = i == 2 || i == 5;
                near.Tree(trunk, height, broadleaf, new System.Random(87 + i * 41), true);
                far.AerialTree(trunk, height, broadleaf, new System.Random(87 + i * 41));
                RegisterValleyCanopy(trunk, height, broadleaf);
            }
            Transform stand = Building(root, "Riverside · mixed grove", Vector3.zero);
            ConfigureVegetationLods(stand.gameObject, new[]
            {
                new LOD(.17f, new Renderer[] { MountWoodland(stand, near, "Near", true) }) { fadeTransitionWidth = .30f },
                new LOD(.023f, new Renderer[] { MountWoodland(stand, far, "Far", false) }) { fadeTransitionWidth = .26f }
            });
        }

        private void BuildShoreBoulders(Transform root)
        {
            GameObject model = Resources.Load<GameObject>("Colony/Riverside/ShoreBoulder");
            Mesh mesh = model.GetComponentInChildren<MeshFilter>(true).sharedMesh;
            Texture2D albedo = LoadRiversideTexture("Boulder");
            var random = new System.Random(812);
            float[] positions = { -3f, -1.6f, -.3f, 1.4f, 3.2f, 4.1f, 5.2f, 6.1f, 13.5f, 15.1f, 16.8f, 19.0f };
            for (int i = 0; i < positions.Length; i++)
            {
                float z = positions[i];
                float x = WestBank(z) - Range(random, .23f, 1.65f);
                float width = i % 4 == 0 ? Range(random, 1.7f, 2.45f) : Range(random, .68f, 1.42f);
                float height = width * Range(random, .40f, .66f);
                Bounds bounds = mesh.bounds;
                var scale = new Vector3(width / bounds.size.x, height / bounds.size.y,
                    width * Range(random, .71f, 1.06f) / bounds.size.z);
                Vector3 foot = RiversideGround(new Vector2(x, z), -height * .24f);
                var rotation = Quaternion.Euler(0, Range(random, 0, 360), 0);
                Vector3 pivot = new(bounds.center.x, bounds.min.y, bounds.center.z);
                var rock = Building(root, "Riverside · scanned boulder", foot - rotation * Vector3.Scale(pivot, scale));
                rock.SetLocalPositionAndRotation(rock.localPosition, rotation);
                rock.localScale = scale;
                rock.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = rock.gameObject.AddComponent<MeshRenderer>();
                ApplySurface(renderer, new Color(.83f, .85f, .82f), albedo, gloss: .19f);
                AddRiversideRelief(renderer, "BoulderNormal", .64f);
                renderer.shadowCastingMode = width > 1.6f ? ShadowCastingMode.On : ShadowCastingMode.Off;
                if (width > 1.6f)
                {
                    var collider = rock.gameObject.AddComponent<BoxCollider>();
                    collider.center = bounds.center;
                    collider.size = bounds.size * .73f;
                }
            }
        }

        private void DressWorkshopRiverFacade(Transform root)
        {
            var cladding = new RiversideMesh();
            var glazing = new RiversideMesh();
            cladding.Box(new Vector3(3.43f, .42f, -.04f), new Vector3(.26f, .56f, 6.3f), GardenMetal);
            cladding.Box(new Vector3(3.49f, 2.87f, -.10f), new Vector3(.37f, .22f, 6.43f), Ceramic);
            for (int i = 0; i < 5; i++)
            {
                float z = -2.35f + i * 1.18f;
                cladding.Box(new Vector3(3.48f, 1.58f, z), new Vector3(.26f, 1.72f, 1.10f),
                    Color.Lerp(Ceramic, GardenMetal, .22f + .20f * (i % 3)));
                cladding.Box(new Vector3(3.62f, 2.08f, z), new Vector3(.12f, .62f, 1.02f), Frame);
                glazing.Box(new Vector3(3.686f, 2.07f, z), new Vector3(.021f, .43f, .83f),
                    Color.Lerp(Glass, WindowAmber, .48f + i * .08f));
            }

            for (int side = -1; side <= 1; side += 2)
            {
                float z = side * 3.06f;
                cladding.Beam(new Vector3(3.46f, .28f, z), new Vector3(3.46f, 2.73f, z), .27f, GardenMetal);
                cladding.Beam(new Vector3(3.46f, 2.73f, z), new Vector3(3.02f, 3.49f, z), .27f, GardenMetal);
            }
            AddRiversideMesh(root, cladding, "Workshop · ceramic river facade");
            AddRiversideMesh(root, glazing, "Workshop · recessed service windows", glow: .23f);
        }

        private static Texture2D LoadRiversideTexture(string name) =>
            Resources.Load<Texture2D>("Colony/Riverside/" + name);

        private static void AddRiversideRelief(Renderer renderer, string normal, float strength)
        {
            var properties = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(properties);
            properties.SetTexture("_PhotoNormal", LoadRiversideTexture(normal));
            properties.SetFloat("_PhotoNormalStrength", strength);
            renderer.SetPropertyBlock(properties);
        }

        private static Vector3 RiversideGround(Vector2 point, float offset) =>
            new(point.x, SampleLandscapeSurface(point.x, point.y) + offset, point.y);

        private void AddRiversideMesh(Transform root, RiversideMesh geometry, string name, bool solid = false, float glow = 0f, bool stone = false)
        {
            Mesh mesh = geometry.Build(name);
            MeshRenderer renderer = AddLandscapeMesh(root, mesh, Color.white);
            ApplySurface(renderer, Color.white, stone ? LoadRiversideTexture("WeatheredConcrete") : null, stone ? .59f : 0f,
                gloss: .21f, glow: glow, vertexTint: true);
            if (stone)
                AddRiversideRelief(renderer, "ConcreteNormal", .55f);
            if (solid)
                renderer.gameObject.AddComponent<MeshCollider>().sharedMesh = mesh;
            else
                renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        // Batch opaque details by material instead of creating a renderer for every frame member.
        private sealed class RiversideMesh
        {
            private readonly List<Vector3> vertices = new();
            private readonly List<Color> colors = new();
            private readonly List<int> indices = new();

            internal void Beam(Vector3 start, Vector3 end, float thickness, Color color)
            {
                Vector3 span = end - start;
                Box((start + end) * .5f, new Vector3(thickness, span.magnitude + thickness * .3f, thickness),
                    color, Quaternion.FromToRotation(Vector3.up, span));
            }

            internal void Box(Vector3 center, Vector3 size, Color color, Quaternion? rotation = null)
            {
                Quaternion orientation = rotation ?? Quaternion.identity;
                for (int face = 0; face < 6; face++)
                {
                    Vector3 normal = face < 2 ? Vector3.right : face < 4 ? Vector3.up : Vector3.forward;
                    if (face % 2 == 1)
                        normal = -normal;
                    Vector3 tangent = face < 2 ? Vector3.up : Vector3.right;
                    Vector3 bitangent = Vector3.Cross(normal, tangent);
                    int start = vertices.Count;
                    Vertex(normal - tangent - bitangent);
                    Vertex(normal + tangent - bitangent);
                    Vertex(normal + tangent + bitangent);
                    Vertex(normal - tangent + bitangent);
                    indices.AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
                }

                void Vertex(Vector3 corner)
                {
                    vertices.Add(center + orientation * Vector3.Scale(corner, size * .5f));
                    colors.Add(color);
                }
            }

            internal void Blade(Vector3 start, Vector3 reach, Color color)
            {
                Vector3 side = Vector3.Cross(Vector3.up, reach).normalized * .09f;
                Vector3 center = start + reach * .60f;
                int first = vertices.Count;
                vertices.Add(start);
                vertices.Add(center - side);
                vertices.Add(start + reach);
                vertices.Add(center + side);
                for (int i = 0; i < 4; i++)
                    colors.Add(color);
                indices.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
            }

            internal Mesh Build(string name)
            {
                var mesh = new Mesh { name = name };
                mesh.SetVertices(vertices);
                mesh.SetColors(colors);
                mesh.SetTriangles(indices, 0);
                return mesh;
            }
        }
    }
}
