using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Random = System.Random;

namespace EternalGalaxy
{
    public sealed partial class PlanetStart
    {
        private Material woodlandMaterial;
        private Texture2D woodlandAtlas;

        private void BuildWoodland(Transform parent)
        {
            var random = new Random(4309);
            const int plotSize = 32;
            for (int north = -80; north < 176; north += plotSize)
            for (int east = -124; east < 108; east += plotSize)
            {
                var stand = new WoodlandMesh();
                var middle = new WoodlandMesh();
                var distant = new WoodlandMesh();
                for (int z = 2; z < plotSize; z += 3)
                for (int x = 2; x < plotSize; x += 3)
                {
                    float worldX = east + x + Range(random, -1.15f, 1.15f);
                    float worldZ = north + z + Range(random, -1.15f, 1.15f);
                    if (worldX > 126f)
                        continue;
                    // Preserve the established arrival, quarry, industry and wetland routes.
                    if (Mathf.Abs(worldX) < 33 && worldZ > -27 && worldZ < 44)
                        continue;
                    float bank = worldX > 28f ? DistanceFromRiverBank(worldX, worldZ) : 14f;
                    if (bank < 5f)
                        continue;
                    float y = SampleLandscapeSurface(worldX, worldZ);
                    float eastRise = GroundHeight(worldX + 1, worldZ) - GroundHeight(worldX - 1, worldZ);
                    float northRise = GroundHeight(worldX, worldZ + 1) - GroundHeight(worldX, worldZ - 1);
                    float slope = new Vector2(eastRise, northRise).magnitude * .5f;
                    float grove = Mathf.PerlinNoise(worldX * .039f + 36f, worldZ * .042f + 17f);
                    float upland = Mathf.InverseLerp(13, 42, y);
                    float chance = Mathf.SmoothStep(0f, .84f, Mathf.InverseLerp(.25f, .68f, grove));
                    chance *= (1 - Mathf.InverseLerp(.65f, 1.45f, slope)) * (1 - upland * .78f);
                    if (random.NextDouble() > chance)
                        continue;
                    float height = Range(random, 3.65f, 10.1f) * (1 - upland * .44f);
                    bool broadleaf = random.NextDouble() < Mathf.Lerp(.49f, .07f, upland);
                    if (OverlapsLaunchSite(worldX, worldZ, height * .74f))
                        continue;
                    float groundDistance = Mathf.Max(Mathf.Abs(worldX), worldZ);
                    var root = new Vector3(worldX, y - .12f, worldZ);
                    stand.Tree(root, height, broadleaf, random, groundDistance < 78);
                    int seed = unchecked((east + x) * 73856093 ^ (north + z) * 19349663);
                    middle.AerialTree(root, height, broadleaf, new Random(seed));
                    distant.AerialTree(root, height, broadleaf, new Random(seed), silhouette: true);
                    RegisterValleyCanopy(root, height, broadleaf);
                }
                if (stand.Count == 0)
                    continue;

                var patch = new GameObject($"New Eden forest patch {east},{north}");
                patch.transform.SetParent(parent, false);
                ConfigureVegetationLods(patch, new[]
                {
                    new LOD(.28f, new Renderer[] { MountWoodland(patch.transform, stand, "Near", east > -68 && north < 76) })
                        { fadeTransitionWidth = .16f },
                    new LOD(.12f, new Renderer[] { MountWoodland(patch.transform, middle, "Middle", false) })
                        { fadeTransitionWidth = .22f },
                    new LOD(.075f, new Renderer[] { MountWoodland(patch.transform, distant, "Distant", false) })
                        { fadeTransitionWidth = .28f }
                });
            }
        }

        private void BuildTree(Transform outpost, Vector3 position, float height, float turn, bool? broadleaf = null)
        {
            float treeHeight = height * 1.28f;
            if (OverlapsLaunchSite(position.x, position.z, treeHeight * .74f))
                return;
            bool rounded = broadleaf ?? Mathf.RoundToInt(turn / 7f) % 3 == 0;
            var tree = new WoodlandMesh();
            tree.Tree(position, treeHeight, rounded, new Random(Mathf.RoundToInt(turn) + 71), true);
            RegisterValleyCanopy(outpost.TransformPoint(position), treeHeight, rounded);
            MeshRenderer renderer = MountWoodland(outpost, tree, rounded ? "New Eden broadleaf" : "New Eden conifer", true);
            var trunk = renderer.gameObject.AddComponent<CapsuleCollider>();
            trunk.center = position + Vector3.up * (height * .38f);
            trunk.radius = height * .047f;
            trunk.height = height * .86f;
        }

        private MeshRenderer MountWoodland(Transform parent, WoodlandMesh stand, string name, bool castsShadows)
        {
            if (woodlandMaterial == null)
            {
                woodlandMaterial = new Material(Resources.Load<Shader>("Colony/ValleyFoliage"))
                {
                    name = "New Eden bark and foliage"
                };
                woodlandAtlas = Resources.Load<Texture2D>("Colony/Riverside/ValleyPhotographicBranchAtlas");
            }
            MeshRenderer renderer = AddLandscapeMesh(parent, stand.Build(name), Color.white);
            renderer.sharedMaterial = woodlandMaterial;
            woodlandMaterial.SetTexture("_BranchAtlas", woodlandAtlas);
            renderer.SetPropertyBlock(null);
            renderer.shadowCastingMode = castsShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            renderer.GetComponent<MeshFilter>().sharedMesh.UploadMeshData(true);
            return renderer;
        }

        private static void ConfigureVegetationLods(GameObject root, LOD[] lods)
        {
            var group = root.AddComponent<LODGroup>();
            group.fadeMode = LODFadeMode.CrossFade;
            group.SetLODs(lods);
            group.RecalculateBounds();
        }

        private static float Range(Random rng, float from, float to) =>
            Mathf.Lerp(from, to, (float)rng.NextDouble());

        internal sealed class WoodlandMesh
        {
            private readonly List<Vector3> vertices = new();
            private readonly List<Vector3> normals = new();
            private readonly List<Vector2> uvs = new();
            private readonly List<Color> colors = new();
            private readonly List<Vector2> wind = new();
            private float windMargin;
            private readonly List<int> indices = new();
            internal int Count => vertices.Count;

            internal void Tree(Vector3 root, float height, bool broadleaf, Random rng, bool detailed)
            {
                float rotation = Range(rng, 0, Mathf.PI * 2);
                windMargin = Mathf.Max(windMargin, height * .05f);
                Vector3 lean = new Vector3(Range(rng, -.09f, .09f), 0, Range(rng, -.09f, .09f)) * height;
                Trunk(root, height, lean, rotation);
                int tiers = detailed ? 14 : 9;
                float baseWidth = height * (broadleaf ? Range(rng, .22f, .38f) : Range(rng, .18f, .255f));
                float tone = Range(rng, .77f, 1.17f);
                for (int tier = 0; tier < tiers; tier++)
                {
                    float ratio = tier / (float)(tiers - 1);
                    float y = Mathf.Lerp(broadleaf ? .37f : .19f, .94f, ratio);
                    float width = broadleaf ? baseWidth * (.23f + .78f * Mathf.Sin(Mathf.PI * ratio))
                        : baseWidth * Mathf.Lerp(1f, .08f, Mathf.Pow(ratio, .85f));
                    int arms = detailed && broadleaf ? 5 : 4;
                    for (int branch = 0; branch < arms; branch++)
                    {
                        float angle = rotation + tier * 1.17f + branch * 2 * Mathf.PI / arms + Range(rng, -.32f, .32f);
                        Vector3 outward = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                        float length = width * Range(rng, .73f, 1.29f);
                        Vector3 start = root + Vector3.up * (height * y) + lean * y - outward * length * .09f;
                        Vector3 end = start + outward * length + Vector3.up * (length * (broadleaf ? .38f : Mathf.Lerp(-.14f, .31f, ratio)));
                        float spread = length * (broadleaf ? .51f : .74f);
                        float shade = tone * Mathf.Lerp(.59f, 1.04f, ratio);
                        if (detailed && tier % 4 == 0 && ratio < .75f)
                            Branch(start, Vector3.Lerp(start, end, .73f), height, length, root, rotation);
                        Card(start, end, outward, spread, broadleaf, shade, .76f, root, rotation);
                        if (detailed)
                            Card(start, end, outward, spread * .9f, broadleaf, shade * .91f, -.96f, root, rotation);
                    }
                }
            }

            internal void AerialTree(Vector3 root, float height, bool broadleaf, Random rng, bool silhouette = false,
                float crownSpread = 1f)
            {
                float rotation = Range(rng, 0, Mathf.PI * 2f);
                windMargin = Mathf.Max(windMargin, height * .05f);
                Vector3 lean = new Vector3(Range(rng, -.07f, .07f), 0f, Range(rng, -.07f, .07f)) * height;
                if (!silhouette)
                    Trunk(root, height, lean, rotation);
                int tiers = silhouette ? 3 : 5;
                int arms = silhouette ? 2 : 3;
                float crownWidth = height * crownSpread * (broadleaf ? Range(rng, .27f, .38f) : Range(rng, .20f, .28f));
                float tone = Range(rng, .76f, 1.04f);
                for (int tier = 0; tier < tiers; tier++)
                {
                    float ratio = tier / (float)(tiers - 1);
                    float level = Mathf.Lerp(broadleaf ? .38f : .23f, .93f, ratio);
                    float width = crownWidth * (broadleaf
                        ? .39f + .65f * Mathf.Sin((.12f + ratio * .80f) * Mathf.PI)
                        : Mathf.Lerp(1f, .13f, ratio));
                    for (int arm = 0; arm < arms; arm++)
                    {
                        float angle = rotation + tier * 1.31f + arm * (2f * Mathf.PI / arms);
                        Vector3 outward = new(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                        Vector3 joint = root + (Vector3.up * height + lean) * level;
                        Vector3 tip = joint + (outward + Vector3.up * (broadleaf ? .55f : .27f)) * width;
                        Card(joint, tip, outward, width * .68f, broadleaf, tone, .8f, root, rotation);
                    }
                }
            }

            private void Trunk(Vector3 root, float height, Vector3 lean, float rotation)
            {
                const int sides = 6;
                int first = vertices.Count;
                for (int ring = 0; ring < 3; ring++)
                for (int side = 0; side <= sides; side++)
                {
                    float fraction = ring * .5f;
                    float angle = rotation + side * 2 * Mathf.PI / sides;
                    var normal = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                    float radius = height * Mathf.Lerp(.022f, .0028f, fraction);
                    vertices.Add(root + normal * radius + Vector3.up * (height * fraction) + lean * fraction);
                    normals.Add(normal);
                    uvs.Add(new Vector2(.012f + side / (float)sides * .474f, .018f + fraction * .469f));
                    colors.Add(new Color(.83f, .85f, .82f, 0));
                    wind.Add(new Vector2(rotation, height * fraction));
                    if (ring < 2 && side < sides)
                        AddLandscapeQuad(indices, first + ring * (sides + 1) + side, sides + 1);
                }
            }

            private void Branch(Vector3 start, Vector3 end, float height, float length, Vector3 root, float phase)
            {
                const int sides = 4;
                int first = vertices.Count;
                Vector3 axis = (end - start).normalized;
                Vector3 across = Vector3.Cross(Vector3.up, axis).normalized;
                Vector3 above = Vector3.Cross(axis, across);
                float baseRadius = Mathf.Min(height * .009f, length * .045f);
                for (int ring = 0; ring < 2; ring++)
                for (int side = 0; side <= sides; side++)
                {
                    float angle = side * 2f * Mathf.PI / sides;
                    Vector3 normal = across * Mathf.Cos(angle) + above * Mathf.Sin(angle);
                    float radius = baseRadius * (ring == 0 ? 1f : .16f);
                    AddWoodlandVertex(Vector3.Lerp(start, end, ring) + normal * radius, normal,
                        new Vector2(.012f + side / (float)sides * .474f, .018f + ring * .469f),
                        new Color(.83f, .85f, .82f, 0), root, phase);
                    if (ring == 0 && side < sides)
                        AddLandscapeQuad(indices, first + side, sides + 1);
                }
            }

            private void Card(Vector3 start, Vector3 end, Vector3 outward, float width,
                bool broadleaf, float shade, float twist, Vector3 root, float phase)
            {
                int first = vertices.Count;
                Vector3 side = Quaternion.AngleAxis(twist * Mathf.Rad2Deg, outward) *
                    Vector3.Cross(Vector3.up, outward) * width;
                Vector3 normal = (Vector3.up + outward * .48f).normalized;
                Color baseColor = new Color(shade * .87f, shade * .94f, shade, .32f);
                Color tipColor = new Color(shade, shade * 1.04f, shade * .97f, 1);
                float u = broadleaf ? .5f : 0f;
                // Keep the base of each leaf fan close to the branch attachment.
                AddWoodlandVertex(start - side * .11f, normal, new Vector2(u + .007f, .507f), baseColor, root, phase);
                AddWoodlandVertex(start + side * .11f, normal, new Vector2(u + .007f, .993f), baseColor, root, phase);
                AddWoodlandVertex(end - side, normal, new Vector2(u + .493f, .507f), tipColor, root, phase);
                AddWoodlandVertex(end + side, normal, new Vector2(u + .493f, .993f), tipColor, root, phase);
                AddLandscapeQuad(indices, first, 2);
            }

            private void AddWoodlandVertex(Vector3 vertex, Vector3 normal, Vector2 uv, Color color,
                Vector3 root, float phase)
            {
                vertices.Add(vertex);
                normals.Add(normal);
                uvs.Add(uv);
                colors.Add(color);
                wind.Add(new Vector2(phase, Mathf.Max(0, vertex.y - root.y)));
            }

            internal Mesh Build(string name)
            {
                var mesh = new Mesh { name = name, indexFormat = vertices.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                mesh.SetVertices(vertices);
                mesh.SetNormals(normals);
                mesh.SetUVs(0, uvs);
                mesh.SetUVs(1, wind);
                mesh.SetColors(colors);
                mesh.SetTriangles(indices, 0);
                Bounds bounds = mesh.bounds;
                bounds.Expand(new Vector3(windMargin * 2f, 0f, windMargin * 2f));
                mesh.bounds = bounds;
                return mesh;
            }
        }
    }
}
