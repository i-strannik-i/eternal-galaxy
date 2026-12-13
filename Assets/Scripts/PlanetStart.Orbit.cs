using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace EternalGalaxy
{
    public sealed partial class PlanetStart
    {
        private readonly struct OrbitalDestination
        {
            public readonly string Name;
            public readonly string Kind;
            public readonly Vector3 Position;
            public readonly Vector3 Approach;

            public OrbitalDestination(string name, string kind, Vector3 position, Vector3 approach)
            {
                Name = name;
                Kind = kind;
                Position = position;
                Approach = approach;
            }
        }

        private const int StationIndex = 5;
        private const int MoonIndex = 3;
        private static readonly Vector3 DockPoint = new Vector3(0, 9, 281);
        private static readonly Vector3 FreightPoint = new Vector3(55, 11, 236);
        private static readonly Vector3[] OrbitGates =
        {
            new Vector3(0, 0, 54),
            new Vector3(13, 6, 116),
            new Vector3(1, 11, 179)
        };
        private static readonly OrbitalDestination[] OrbitalDestinations =
        {
            new OrbitalDestination("Гелиос", "Звезда", new Vector3(-376, 122, 760), new Vector3(-302, 100, 635)),
            new OrbitalDestination("Пепел", "Каменистая планета", new Vector3(-286, -24, 528), new Vector3(-245, -17, 472)),
            new OrbitalDestination("Новая Эдем", "Обитаемая планета", new Vector3(117, -130, 393), new Vector3(70, 5, 392)),
            new OrbitalDestination("Селена", "Спутник Новой Эдем", new Vector3(-150, 49, 462), new Vector3(-120, 45, 431)),
            new OrbitalDestination("Грань", "Газовый гигант", new Vector3(341, 170, 667), new Vector3(306, 134, 552)),
            new OrbitalDestination("Меридиан", "Транспорт и торговля", new Vector3(0, 9, 305), DockPoint),
            new OrbitalDestination("Каменный пояс", "Астероидное поле", new Vector3(-154, -45, 264), new Vector3(-120, -26, 220)),
            new OrbitalDestination("Дальний пояс", "Астероидное поле", new Vector3(270, -48, 539), new Vector3(229, -23, 505)),
            new OrbitalDestination("Врата Гелиоса", "Межсистемный портал", new Vector3(-73, 78, 620), new Vector3(-73, 78, 580))
        };
        private readonly List<Material> orbitMaterials = new List<Material>();
        private readonly List<Mesh> orbitMeshes = new List<Mesh>();
        private Transform orbitMarker;
        private int orbitalTarget;
        private bool surveyRouteSet;

        private void BuildOrbit()
        {
            orbit = Building(transform, "Система Гелиос", new Vector3(0, 100, 2200));
            orbitalTarget = StationIndex;
            surveyRouteSet = false;
            trainingShip = BuildCadet(orbit, Vector3.zero, 1f);
            BuildOrbitalBody(0, HeliosRadius, null, 3f);
            BuildOrbitalBody(1, 31f, Resources.Load<Texture2D>("Colony/AshSurface"), 0f, longitude: 0.21f);
            BuildOrbitalBody(2, 126f, Resources.Load<Texture2D>("Colony/EdenSurface"), 1f,
                new Color(0.15f, 0.45f, 1f, 0.91f), 0.57f);
            BuildOrbitalBody(3, 22f, selenaMap, 0f, longitude: 0.22f);
            BuildOrbitalBody(4, 88f, granMap, 2f, new Color(0.57f, 0.66f, 0.79f, 0.36f), 0.52f);
            MeridianStationBlockout.Create(orbit, OrbitalDestinations[StationIndex].Position);
            BuildBelt(6, 714);
            BuildBelt(7, 2056);
            Transform portal = Building(orbit, "Врата Гелиоса", OrbitalDestinations[8].Position);
            BuildOrbitRing(portal, 17f, 22, new Color(0.26f, 0.59f, 0.75f), 0.38f);
            BuildOrbitRing(portal, 13f, 24, Frame, 0.12f);
            Transform cargo = Building(orbit, "Грузовой буй М-02", FreightPoint);
            Panel(cargo, Vector3.up * -3f, new Vector3(2f, 2f, 2f), Alloy);
            Panel(cargo, Vector3.up * -1.6f, new Vector3(0.28f, 0.54f, 0.28f), Safety, glow: 0.95f);
            orbitMarker = Building(orbit, "Курсовой маяк", Vector3.zero);
            BuildOrbitRing(orbitMarker, 10.5f, 18, Aqua, 0.80f);
            orbitMarker.localScale = Vector3.one * 0.9f;
            MarkFlightHull(trainingShip);
        }

        private void BuildStation()
        {
            Transform station = Building(orbit, "Транспортно-торговый центр «Меридиан»", OrbitalDestinations[StationIndex].Position);
            Color ceramicPaint = new Color32(196, 194, 179, 255);
            Color insulation = new Color32(186, 144, 84, 255);
            Part(station, PrimitiveType.Cylinder, Vector3.zero, new Vector3(14, 14, 14), Alloy, false, gloss: 0.46f);
            Part(station, PrimitiveType.Sphere, Vector3.up * 15, new Vector3(17, 11, 17), Glass, false, gloss: 0.59f);
            Panel(station, new Vector3(0, -6.5f, 0), new Vector3(64, 3.8f, 9), Ceramic);
            Panel(station, new Vector3(0, 0, -11), new Vector3(11, 9, 21), Frame);
            Panel(station, new Vector3(0, 0, -21.7f), new Vector3(10, 7.6f, 0.35f), Glass);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 29f;
                Panel(station, new Vector3(x, -6, -7), new Vector3(13, 13, 22f), Alloy);
                Panel(station, new Vector3(x, -6, -18.3f), new Vector3(11, 8, 0.55f), Frame);
                Panel(station, new Vector3(x, -2f, -18.7f), new Vector3(11, 0.52f, 0.65f), Safety, glow: 0.67f);
                Panel(station, new Vector3(side * 5, 0, -22f), new Vector3(0.48f, 8, 0.5f), Aqua, glow: 0.91f);
                Transform wing = Building(station, "Photovoltaic wing", new Vector3(side * 51f, 4, 1));
                wing.localRotation = Quaternion.Euler(25f, side * 4f, side * 7f);
                Panel(wing, Vector3.zero, new Vector3(35, 0.73f, 10.1f), Ceramic);
                for (int row = -1; row <= 1; row++)
                for (int section = -3; section <= 3; section++)
                {
                    float blue = (section + row) % 2 == 0 ? 0.044f : 0f;
                    Panel(wing, new Vector3(section * 4.93f, 0.42f, row * 3.17f),
                        new Vector3(4.70f, 0.21f, 2.98f), new Color(0.106f, 0.19f + blue, 0.31f + blue),
                        gloss: 0.58f, glow: 0.19f);
                }
            }
            Panel(station, new Vector3(0, 4f, -22f), new Vector3(10f, 0.44f, 0.45f), Aqua, glow: 0.95f);
            Panel(station, new Vector3(0, 24, 0), new Vector3(0.65f, 14, 0.65f), Alloy);
            Panel(station, new Vector3(0, 31, 0), new Vector3(1.8f, 1f, 1.8f), Safety, glow: 0.90f);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int section = 0; section < 5; section++)
                {
                    float bay = 10f + section * 3.28f;
                    Panel(station, new Vector3(side * bay, -6.5f, -4.7f),
                        new Vector3(2.94f, 2.45f, 0.21f), Frame);
                    Panel(station, new Vector3(side * bay, -5.9f, -4.85f),
                        new Vector3(1.63f, 0.35f, 0.13f), new Color32(252, 208, 144, 255), glow: 0.8f);
                    Vector3 pin = new Vector3(side * (bay - 1.56f), -3.1f, 4.4f);
                    StationBeam(station, pin, pin + new Vector3(side * 3.12f, -2.35f, 3.1f), 0.19f, ceramicPaint);
                }
                for (int line = -1; line <= 1; line++)
                {
                    Panel(station, new Vector3(side * 29f, -6.0f + line * 2.3f, -18.65f),
                        new Vector3(9.7f, 0.14f, 0.33f), Alloy);
                }
                Panel(station, new Vector3(side * 9f, 12.5f, 0), new Vector3(2.1f, 9.5f, 2.1f), Alloy);
                Part(station, PrimitiveType.Cylinder, new Vector3(side * 9f, 17.5f, 0),
                    new Vector3(5.1f, 0.24f, 5.1f), Ceramic, false, gloss: 0.52f)
                    .transform.localRotation = Quaternion.Euler(25f, 0, side * 23f);
                for (int pod = 0; pod < 2; pod++)
                {
                    Vector3 placement = new Vector3(side * (18.8f + pod * 9.6f), 0.9f + pod * 0.28f, 7.5f);
                    StationBeam(station, placement + Vector3.back * 6.4f, placement + Vector3.forward * 6.4f,
                        5.3f - pod * 0.52f, ceramicPaint);
                    for (int seam = -1; seam <= 1; seam++)
                        StationBeam(station, placement + Vector3.forward * (seam * 3.55f - 0.32f),
                            placement + Vector3.forward * (seam * 3.55f + 0.32f), 5.45f - pod * 0.52f, insulation);
                    Panel(station, placement + Vector3.back * 6.47f,
                        new Vector3(2.55f, 1.48f, 0.45f), Glass);
                }
                for (int rung = 0; rung < 6; rung++)
                {
                    float level = -14f + rung * 3.12f;
                    Panel(station, new Vector3(side * 5.26f, level, -10.78f),
                        new Vector3(0.26f, 1.26f, 0.27f), ceramicPaint);
                }
            }
            StationBeam(station, new Vector3(0, 9.3f, 0), new Vector3(0, 10.4f, 0), 15.1f, ceramicPaint);
            StationBeam(station, new Vector3(0, -11.9f, 0), new Vector3(0, -10.3f, 0), 14.8f, insulation);
            Panel(station, new Vector3(0, -0.5f, -22.02f), new Vector3(7.7f, 5.7f, 0.31f), Frame);
            Panel(station, new Vector3(0, -0.4f, -22.22f), new Vector3(6.6f, 4.75f, 0.30f), Alloy);
            Panel(station, new Vector3(0, -0.4f, -22.44f), new Vector3(0.26f, 4.69f, 0.17f), Frame);
            MarkFlightHull(station);
        }

        private GameObject StationBeam(Transform station, Vector3 from, Vector3 to, float diameter, Color tint)
        {
            Vector3 axis = to - from;
            GameObject beam = Part(station, PrimitiveType.Cylinder, (from + to) * 0.5f,
                new Vector3(diameter, axis.magnitude * 0.5f, diameter), tint, false, gloss: 0.42f);
            beam.transform.localRotation = Quaternion.FromToRotation(Vector3.up, axis);
            return beam;
        }

        private static void MarkFlightHull(Transform assembly)
        {
            var properties = new MaterialPropertyBlock();
            foreach (Renderer renderer in assembly.GetComponentsInChildren<Renderer>())
            {
                renderer.GetPropertyBlock(properties);
                properties.SetFloat("_HullDetail", 1f);
                renderer.SetPropertyBlock(properties);
            }
        }

        private void BuildOrbitRing(Transform parent, float radius, int segments, Color tint, float glow)
        {
            for (int i = 0; i < segments; i++)
            {
                float yaw = i * (360f / segments);
                Quaternion rotation = Quaternion.Euler(0, 0, yaw);
                GameObject segment = Panel(parent, rotation * Vector3.up * radius,
                    new Vector3(radius * 4.65f / segments, radius * 0.035f, radius * 0.055f), tint, glow: glow);
                segment.transform.localRotation = rotation;
            }
        }

        private void BuildOrbitalBody(int index, float radius, Texture2D texture, float style,
            Color atmosphere = default, float longitude = 0)
        {
            OrbitalDestination body = OrbitalDestinations[index];
            GameObject sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphere.name = body.Name;
            sphere.transform.SetParent(orbit, false);
            sphere.transform.localPosition = body.Position;
            sphere.transform.localScale = Vector3.one * (radius * 2f);
            Destroy(sphere.GetComponent<Collider>());
            var material = new Material(Resources.Load<Shader>("Colony/OrbitalBody"));
            orbitMaterials.Add(material);
            if (texture != null)
                material.mainTexture = texture;
            if (style == 1f)
                material.SetTexture("_Clouds", Resources.Load<Texture2D>("Colony/EdenClouds"));
            Vector3 sunlight = (OrbitalDestinations[0].Position - body.Position).normalized;
            material.SetVector("_LightDirection", sunlight);
            material.SetColor("_Atmosphere", atmosphere);
            material.SetFloat("_Longitude", longitude);
            material.SetFloat("_Style", style);
            MeshRenderer renderer = sphere.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            if (atmosphere.a > 0)
                BuildAtmosphere(sphere.transform, atmosphere, sunlight, style == 1f ? 1.038f : 1.018f);
        }

        private void BuildAtmosphere(Transform body, Color tint, Vector3 sunlight, float scale)
        {
            Transform shell = Building(body, "Atmosphere", Vector3.zero);
            shell.localScale = Vector3.one * scale;
            var material = new Material(Resources.Load<Shader>("Colony/OrbitalAtmosphere"));
            orbitMaterials.Add(material);
            material.SetColor("_Atmosphere", tint);
            material.SetVector("_LightDirection", sunlight);
            material.SetFloat("_GroundRadiusRatio", 1 / scale);
            shell.gameObject.AddComponent<MeshFilter>().sharedMesh = body.GetComponent<MeshFilter>().sharedMesh;
            MeshRenderer renderer = shell.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        private void BuildBelt(int index, int seed)
        {
            Transform belt = Building(orbit, OrbitalDestinations[index].Name, OrbitalDestinations[index].Position);
            var random = new System.Random(seed);
            var rockMeshes = new Mesh[3];
            for (int i = 0; i < 29; i++)
            {
                float size = Mathf.Lerp(0.7f, 6f, (float)random.NextDouble());
                Vector3 position = new Vector3((float)random.NextDouble() * 100 - 50, (float)random.NextDouble() * 18 - 9,
                    (float)random.NextDouble() * 58 - 29);
                GameObject rock = Part(belt, PrimitiveType.Sphere, position, new Vector3(size, size * 0.62f, size * 0.91f),
                    Color.Lerp(new Color32(54, 51, 53, 255), new Color32(125, 108, 94, 255),
                        (float)random.NextDouble()), false, groundTexture, 0.83f);
                rock.transform.localRotation = Quaternion.Euler(i * 41, i * 19, i * 13);
                MeshFilter rockFilter = rock.GetComponent<MeshFilter>();
                int shape = i % rockMeshes.Length;
                rockMeshes[shape] ??= CreateAsteroidMesh(rockFilter.sharedMesh, seed + 17 * shape);
                rockFilter.sharedMesh = rockMeshes[shape];
            }
        }

        private Mesh CreateAsteroidMesh(Mesh original, int seed)
        {
            Mesh mesh = Instantiate(original);
            mesh.name = "Asteroid rock";
            Vector3[] points = mesh.vertices;
            Vector3[] normals = mesh.normals;
            for (int i = 0; i < points.Length; i++)
            {
                Vector3 point = points[i];
                float jagged = Mathf.PerlinNoise(seed * 0.22f + point.x * 6.7f + point.y * 1.94f, point.z * 7.1f);
                float shear = Mathf.PerlinNoise(point.x * 3.14f - point.z, seed * 0.07f + point.y * 4.12f);
                points[i] = point * (0.72f + jagged * 0.58f) + Vector3.right * (shear - 0.5f) * 0.23f;
                normals[i] = Vector3.Lerp(normals[i], new Vector3(shear - 0.5f, -0.5f + jagged, jagged - shear),
                    0.22f).normalized;
            }
            mesh.vertices = points;
            mesh.normals = normals;
            mesh.RecalculateBounds();
            orbitMeshes.Add(mesh);
            return mesh;
        }

        private void DestroyOrbit()
        {
            if (orbit != null)
            {
                orbit.gameObject.SetActive(false);
                Destroy(orbit.gameObject);
                orbit = null;
            }
            foreach (Material material in orbitMaterials)
                Destroy(material);
            foreach (Mesh mesh in orbitMeshes)
                Destroy(mesh);
            orbitMaterials.Clear();
            orbitMeshes.Clear();
        }
    }
}
