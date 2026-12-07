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
            BuildStarfield();
            BuildOrbitalBody(0, 76f, new Color(1f, 0.62f, 0.14f), new Color(1f, 0.92f, 0.53f), 3f);
            BuildOrbitalBody(1, 31f, new Color(0.35f, 0.16f, 0.10f), new Color(0.88f, 0.48f, 0.25f), 0);
            BuildOrbitalBody(2, 126f, new Color(0.08f, 0.35f, 0.62f), new Color(0.32f, 0.60f, 0.34f), 1f);
            BuildOrbitalBody(3, 22f, new Color(0.26f, 0.29f, 0.37f), new Color(0.62f, 0.65f, 0.69f), 0);
            BuildOrbitalBody(4, 88f, new Color(0.81f, 0.59f, 0.36f), new Color(0.70f, 0.47f, 0.28f), 2f);
            BuildStation();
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
        }

        private void BuildStation()
        {
            Transform station = Building(orbit, "Транспортно-торговый центр «Меридиан»", OrbitalDestinations[StationIndex].Position);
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
                Panel(station, new Vector3(side * 51, 2, 0), new Vector3(34, 0.65f, 9), Glass, gloss: 0.64f);
                Panel(station, new Vector3(side * 5, 0, -22f), new Vector3(0.48f, 8, 0.5f), Aqua, glow: 0.91f);
                for (int section = 0; section < 6; section++)
                    Panel(station, new Vector3(side * (36f + section * 5.3f), 2.4f, 0),
                        new Vector3(0.17f, 0.22f, 9.2f), Frame);
            }
            Panel(station, new Vector3(0, 4f, -22f), new Vector3(10f, 0.44f, 0.45f), Aqua, glow: 0.95f);
            Panel(station, new Vector3(0, 24, 0), new Vector3(0.65f, 14, 0.65f), Alloy);
            Panel(station, new Vector3(0, 31, 0), new Vector3(1.8f, 1f, 1.8f), Safety, glow: 0.90f);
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

        private void BuildOrbitalBody(int index, float radius, Color baseColor, Color highlights, float style)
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
            material.SetColor("_BaseColor", baseColor);
            material.SetColor("_HighColor", highlights);
            material.SetFloat("_Style", style);
            material.SetFloat("_Seed", index * 2.37f);
            MeshRenderer renderer = sphere.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        private void BuildBelt(int index, int seed)
        {
            Transform belt = Building(orbit, OrbitalDestinations[index].Name, OrbitalDestinations[index].Position);
            var random = new System.Random(seed);
            for (int i = 0; i < 29; i++)
            {
                float size = Mathf.Lerp(0.7f, 6f, (float)random.NextDouble());
                Vector3 position = new Vector3((float)random.NextDouble() * 100 - 50, (float)random.NextDouble() * 18 - 9,
                    (float)random.NextDouble() * 58 - 29);
                GameObject rock = Part(belt, PrimitiveType.Sphere, position, new Vector3(size, size * 0.62f, size * 0.91f),
                    Color.Lerp(Frame, Alloy, (float)random.NextDouble()), false);
                rock.transform.localRotation = Quaternion.Euler(i * 41, i * 19, i * 13);
            }
        }

        private void BuildStarfield()
        {
            const int count = 630;
            var random = new System.Random(15);
            var points = new Vector3[count * 3];
            var indices = new int[points.Length];
            for (int i = 0; i < count; i++)
            {
                float y = (float)random.NextDouble() * 2 - 1;
                float angle = (float)random.NextDouble() * 2 * Mathf.PI;
                float radius = Mathf.Sqrt(Mathf.Max(0, 1 - y * y));
                Vector3 direction = new Vector3(radius * Mathf.Cos(angle), y, radius * Mathf.Sin(angle));
                Vector3 right = Vector3.Cross(direction, Vector3.up).normalized;
                Vector3 up = Vector3.Cross(right, direction);
                float size = Mathf.Lerp(0.44f, 1.55f, (float)random.NextDouble());
                int first = i * 3;
                points[first] = direction * 1050 + up * size;
                points[first + 1] = direction * 1050 - right * size - up * size;
                points[first + 2] = direction * 1050 + right * size - up * size;
                indices[first] = first;
                indices[first + 1] = first + 1;
                indices[first + 2] = first + 2;
            }
            var mesh = new Mesh { name = "Helios sky stars", vertices = points, triangles = indices };
            orbitMeshes.Add(mesh);
            var material = new Material(Resources.Load<Shader>("Colony/OrbitalBody"));
            orbitMaterials.Add(material);
            material.SetFloat("_Style", 4f);
            Transform field = Building(orbit, "Звёздный фон", Vector3.zero);
            field.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = field.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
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
