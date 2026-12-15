using System.Collections.Generic;
using EternalGalaxy.World.Cities;
using UnityEngine;
using UnityEngine.Rendering;

namespace EternalGalaxy.World.Orbital
{
    internal sealed class NewEdenRegionalStructures
    {
        private readonly NewEdenRegionalTerrain terrain;
        private readonly List<Vector3> vertices = new();
        private readonly List<Color> colours = new();
        private readonly List<int> triangles = new();
        private readonly Vector2 centre;
        private readonly Vector2 right;
        private readonly Vector2 forward;
        private readonly System.Random random;

        internal int BuildingCount { get; private set; }

        internal NewEdenRegionalStructures(NewEdenRegionalTerrain terrain, CityDefinition site)
        {
            this.terrain = terrain;
            random = new System.Random((int)((site.longitude + 180f) * 157f + (site.latitude + 90f) * 631f));
            forward = terrain.HasChannel ? terrain.RiverAlong : new Vector2(0.27f, 0.96f).normalized;
            right = new Vector2(forward.y, -forward.x);
            centre = right * terrain.BankOffset;
        }

        internal Mesh Build(CityDefinition site, Vector3 sun)
        {
            string role = site.specialization;
            bool small = site.kind != SettlementKind.City;
            bool farming = role.Contains("farm") || role.Contains("agriculture");
            bool industrial = role.Contains("quarry") || role.Contains("mining") || role.Contains("engineering")
                || role.Contains("repair") || role.Contains("cargo");
            bool central = role.Contains("capital");
            bool research = role.Contains("science") || role.Contains("biotechnology");
            int blocks = small ? 1 : central ? 5 : 3;
            float cell = small ? 0.102f : 0.222f;
            float edge = (blocks + 0.54f) * cell;
            Color asphalt = Tone(0.20f, 0.218f, 0.222f);
            Color verge = Tone(0.39f, 0.375f, 0.34f);
            Color pad = Tone(0.44f, 0.43f, 0.39f);
            for (int i = -blocks; i <= blocks + 1; i++)
            {
                float offset = (i - 0.5f) * cell;
                if (terrain.HasChannel && offset > 0.16f)
                    break;
                Strip(new Vector2(offset, -edge), new Vector2(offset, edge), 0.021f, verge, 0.003f);
                Strip(new Vector2(offset, -edge), new Vector2(offset, edge), 0.013f, asphalt, 0.004f);
            }
            float easternEdge = terrain.HasChannel ? Mathf.Min(edge, 0.16f) : edge;
            for (int i = -blocks; i <= blocks + 1; i++)
            {
                float offset = (i - 0.5f) * cell;
                Strip(new Vector2(-edge, offset), new Vector2(easternEdge, offset), 0.022f, verge, 0.003f);
                Strip(new Vector2(-edge, offset), new Vector2(easternEdge, offset), 0.014f, asphalt, 0.004f);
            }

            for (int z = -blocks; z <= blocks; z++)
            for (int x = -blocks; x <= blocks; x++)
            {
                if (terrain.HasChannel && x * cell > 0.065f)
                    continue;
                float density = Mathf.Clamp01(1.13f - new Vector2(x, z).magnitude / (blocks + 1.7f));
                if (random.NextDouble() > density + 0.24f)
                    continue;

                Vector2 block = new Vector2(x, z) * cell;
                Vector2 world = Place(block);
                if (terrain.HasChannel && terrain.RiverDistance(world.x, world.y) < terrain.WaterHalfWidth + 0.125f)
                    continue;
                if ((farming && (x + z) % 2 == 0) || (!small && density < 0.43f && z > 0 && x > 0))
                    continue;

                bool workYard = industrial && (x + z) % 3 != 0;
                bool civicBlock = (x == 0 && z == 0) || (research && (x + z) % 4 == 0);
                if (civicBlock || workYard)
                    GroundQuad(block, cell * 0.72f, cell * 0.64f, pad, 0.005f);
                int rows = small || civicBlock || workYard ? 1 : 2;
                for (int row = 0; row < rows; row++)
                for (int col = 0; col < 2; col++)
                {
                    Vector2 position = block + new Vector2(cell * ((col - 0.5f) * 0.39f + Range(-0.035f, 0.035f)),
                        cell * ((row - (rows - 1) * 0.5f) * 0.41f + Range(-0.058f, 0.058f)));
                    float width = cell * Range(0.23f, workYard ? 0.36f : 0.30f);
                    float length = cell * Range(0.20f, workYard ? 0.54f : 0.34f);
                    float height = small ? Range(0.008f, 0.027f) : Range(0.016f, 0.048f) * (0.7f + density);
                    if (civicBlock && central)
                        height *= 2.2f;
                    if (workYard)
                        height *= 0.54f;
                    BuildModule(position, width, length, height, workYard, civicBlock, sun);
                }
            }

            if (farming)
                AddFields(edge, terrain.HasChannel);

            Strip(new Vector2(-edge, 0.5f * cell), new Vector2(-edge - (small ? 0.64f : 1.6f), 0.5f * cell),
                0.014f, asphalt, 0.004f);
            AddTrees(edge, easternEdge, farming);

            var mesh = new Mesh { name = "Roads, structures and surrounding land use", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(vertices);
            mesh.SetColors(colours);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            return mesh;
        }

        private void AddFields(float edge, bool river)
        {
            for (int row = -3; row <= 3; row++)
            for (int col = 0; col < 4; col++)
            {
                float direction = river || row <= 0 ? -1f : 1f;
                Vector2 plot = new Vector2(direction * (edge + 0.30f + col * 0.28f), row * 0.31f);
                Color earth = Tone(Range(0.23f, 0.39f), Range(0.24f, 0.36f), Range(0.11f, 0.22f));
                GroundQuad(plot, 0.235f, 0.277f, earth, 0.004f);
                for (int line = -5; line <= 5; line++)
                {
                    Vector2 offset = new Vector2(line * 0.018f, 0);
                    Strip(plot + offset - Vector2.up * 0.121f, plot + offset + Vector2.up * 0.121f,
                        0.006f, earth * 1.29f, 0.006f);
                }
            }
        }

        private void BuildModule(Vector2 point, float width, float length, float height, bool works, bool civic, Vector3 sun)
        {
            Vector2 location = Place(point);
            if (terrain.HasChannel && terrain.RiverDistance(location.x, location.y) < terrain.WaterHalfWidth + width * 0.8f)
                return;
            float baseY = terrain.Height(location.x, location.y) - 0.006f;
            Color facade = Color.Lerp(Tone(0.31f, 0.34f, 0.35f), Tone(0.69f, 0.65f, 0.57f), Range(0f, 1f));
            facade = Color.Lerp(facade, Tone(0.52f, 0.32f, 0.24f), Range(0f, works ? 0.05f : 0.47f));
            Color roof = civic ? Tone(0.55f, 0.64f, 0.64f)
                : works ? Tone(0.39f, 0.48f, 0.51f) : Color.Lerp(facade, Tone(0.36f, 0.29f, 0.22f), Range(0.2f, 0.8f));
            Vector2 away = new Vector2(-sun.x, -sun.z) * height * 1.1f / sun.y;
            Vector2 offset = new Vector2(Vector2.Dot(away, right), Vector2.Dot(away, forward));
            GroundQuad(point + offset * 0.55f, width + Mathf.Abs(offset.x), length + Mathf.Abs(offset.y),
                Tone(0.17f, 0.20f, 0.15f), 0.004f);
            if (height > 0.039f && random.NextDouble() > 0.53)
            {
                Box(point, baseY, width * 1.17f, height * 0.38f, length * 1.1f, facade, roof);
                Box(point + Vector2.right * width * 0.13f, baseY + height * 0.35f,
                    width * 0.76f, height * 0.65f, length, facade, roof);
            }
            else
                Box(point, baseY, width, height, length, facade, roof);
            Box(point, baseY + height * 0.85f, width * 1.04f, height * 0.15f, length * 1.07f, roof, roof);
            float plantHeight = civic ? 0.011f : 0.0055f;
            Box(point + new Vector2(width * 0.19f, length * 0.15f), baseY + height,
                width * 0.37f, plantHeight, length * 0.32f, Tone(0.28f, 0.35f, 0.37f), Tone(0.49f, 0.51f, 0.48f));
            if (height >= 0.029f && height <= 0.039f)
            {
                Color glazing = Tone(0.16f, 0.25f, 0.29f);
                for (float band = 0.013f; band < height * 0.8f; band += 0.010f)
                {
                    Box(point, baseY + band, width * 1.013f, 0.003f, length * 1.013f, glazing, glazing);
                }
            }
            BuildingCount++;
        }

        private void AddTrees(float edge, float easternEdge, bool farming)
        {
            // Each crown is a small tapered mesh. Sampling the same moisture and slope field as the ground ties
            // the distribution to the prevailing biome, with a clearing at built and cultivated sites.
            for (int i = 0; i < 14500; i++)
            {
                var point = new Vector2(Range(-6.0f, 6.0f), Range(-6.0f, 6.0f));
                if (point.x > -edge - 0.018f && point.x < easternEdge + 0.018f && Mathf.Abs(point.y) < edge + 0.018f)
                    continue;
                if (Mathf.Abs(point.y - (edge < 0.2f ? 0.051f : 0.111f)) < 0.04f && point.x < -edge)
                    continue;
                if (farming && Mathf.Abs(point.y) < 1.15f && Mathf.Abs(point.x) < edge + 1.32f)
                    continue;
                Vector2 world = Place(point);
                if (terrain.HasChannel && terrain.RiverDistance(world.x, world.y) < terrain.WaterHalfWidth + 0.027f)
                    continue;
                float y = terrain.Height(world.x, world.y);
                if (terrain.HasWetland && y < terrain.CentreElevation - 0.045f)
                    continue;
                float slope = Mathf.Abs(terrain.Height(world.x + 0.07f, world.y) - y) / 0.07f;
                Color cover = terrain.Cover(world.x, world.y, y, slope);
                float grove = terrain.Noise(world.x, world.y, 1.9f, 26f);
                float chance = Mathf.Clamp01(cover.r * 0.74f + cover.b * 0.43f + grove * 0.79f - 0.51f) * (1f - cover.g);
                if (random.NextDouble() > chance)
                    continue;
                float height = Range(0.012f, 0.027f);
                float radius = height * Range(0.29f, 0.60f);
                Color leaf = Color.Lerp(Tone(0.145f, 0.223f, 0.13f), Tone(0.29f, 0.36f, 0.18f), Range(0f, 1f));
                Crown(world, y, height, radius, leaf);
            }
        }

        private void Crown(Vector2 world, float y, float height, float radius, Color colour)
        {
            const int sides = 6;
            int start = vertices.Count;
            float rotation = Range(0, Mathf.PI * 2f);
            var centre = new Vector3(world.x, y, world.y);
            vertices.Add(centre + new Vector3(radius * 0.22f, height, -radius * 0.19f));
            colours.Add(colour * 1.17f);
            for (int ring = 0; ring < 2; ring++)
            for (int side = 0; side < sides; side++)
            {
                float angle = rotation + side * Mathf.PI * 2f / sides;
                float scale = radius * Range(0.83f, 1.18f) * (ring == 0 ? 0.83f : 1f);
                vertices.Add(centre + new Vector3(Mathf.Cos(angle) * scale, height * Range(
                    ring == 0 ? 0.68f : 0.33f, ring == 0 ? 0.81f : 0.51f), Mathf.Sin(angle) * scale));
                colours.Add(colour * Range(ring == 0 ? 0.92f : 0.64f, ring == 0 ? 1.12f : 0.84f));
            }

            for (int side = 0; side < sides; side++)
            {
                int a = start + 1 + side;
                int b = start + 1 + (side + 1) % sides;
                triangles.Add(start);
                triangles.Add(b);
                triangles.Add(a);
                triangles.Add(a);
                triangles.Add(b);
                triangles.Add(a + sides);
                triangles.Add(b);
                triangles.Add(b + sides);
                triangles.Add(a + sides);
            }
        }

        private void GroundQuad(Vector2 centre, float width, float length, Color colour, float lift)
        {
            Vector2 left = centre - Vector2.right * width * 0.5f;
            Vector2 rightEdge = centre + Vector2.right * width * 0.5f;
            Vector2 depth = Vector2.up * length * 0.5f;
            Quad(Ground(left - depth, lift), Ground(left + depth, lift), Ground(rightEdge + depth, lift),
                Ground(rightEdge - depth, lift), colour);
        }

        private void Strip(Vector2 from, Vector2 to, float width, Color colour, float lift)
        {
            Vector2 line = to - from;
            Vector2 side = new Vector2(line.y, -line.x).normalized * width * 0.5f;
            int steps = Mathf.CeilToInt(line.magnitude / 0.055f);
            for (int i = 0; i < steps; i++)
            {
                Vector2 a = from + line * (i / (float)steps);
                Vector2 b = from + line * ((i + 1) / (float)steps);
                Quad(Ground(a - side, lift), Ground(b - side, lift), Ground(b + side, lift), Ground(a + side, lift), colour);
            }
        }

        private void Box(Vector2 point, float y, float width, float height, float length, Color walls, Color roof)
        {
            Vector2 a = point + new Vector2(-width, -length) * 0.5f;
            Vector2 b = point + new Vector2(-width, length) * 0.5f;
            Vector2 c = point + new Vector2(width, length) * 0.5f;
            Vector2 d = point + new Vector2(width, -length) * 0.5f;
            Vector3 a0 = At(a, y), b0 = At(b, y), c0 = At(c, y), d0 = At(d, y);
            Vector3 a1 = a0 + Vector3.up * height, b1 = b0 + Vector3.up * height;
            Vector3 c1 = c0 + Vector3.up * height, d1 = d0 + Vector3.up * height;
            Quad(a1, b1, c1, d1, roof);
            Quad(a0, b0, b1, a1, walls);
            Quad(b0, c0, c1, b1, walls);
            Quad(c0, d0, d1, c1, walls);
            Quad(d0, a0, a1, d1, walls);
        }

        private void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color colour)
        {
            int index = vertices.Count;
            vertices.Add(a);
            vertices.Add(b);
            vertices.Add(c);
            vertices.Add(d);
            for (int i = 0; i < 4; i++)
                colours.Add(colour);
            triangles.Add(index);
            triangles.Add(index + 1);
            triangles.Add(index + 2);
            triangles.Add(index);
            triangles.Add(index + 2);
            triangles.Add(index + 3);
        }

        private Vector2 Place(Vector2 local)
        {
            float extent = Mathf.Clamp01(local.magnitude * 2.4f);
            float across = local.x + (Mathf.Sin(local.y * 3.4f) * 0.074f + Mathf.Sin(local.y * 7.7f) * 0.016f) * extent;
            float along = local.y + (Mathf.Sin(local.x * 2.9f) * 0.068f + Mathf.Sin(local.x * 5.4f) * 0.02f) * extent;
            return centre + right * across + forward * along;
        }

        private Vector3 At(Vector2 local, float height)
        {
            Vector2 point = Place(local);
            return new Vector3(point.x, height, point.y);
        }

        private Vector3 Ground(Vector2 local, float lift)
        {
            Vector2 point = Place(local);
            return new Vector3(point.x, terrain.Height(point.x, point.y) + lift, point.y);
        }

        private float Range(float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());

        private static Color Tone(float r, float g, float b) => new Color(r, g, b, 1f);
    }
}
