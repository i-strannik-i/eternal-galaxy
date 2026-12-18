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
            public readonly string CatalogId;
            public readonly string Kind;
            public readonly Vector3 Position;
            public readonly Vector3 Approach;
            public readonly float VisualRadius;

            public OrbitalDestination(string name, string kind, Vector3 position, Vector3 approach,
                float visualRadius = 0f, string catalogId = null)
            {
                Name = name;
                CatalogId = catalogId;
                Kind = kind;
                Position = position;
                Approach = approach;
                VisualRadius = visualRadius;
            }
        }

        private const int StationIndex = 5;
        private const int EdenIndex = 2;
        private const int MoonIndex = 3;
        private static readonly Vector3 MeridianCenter = new Vector3(0, 9, 305);
        private static readonly Vector3 MeridianBayRadial = MeridianStationVisual.HangarRadial(3);
        private static readonly Vector3 DockPoint = MeridianCenter + MeridianBayRadial * 42f;
        private static readonly Vector3 FreightPoint = new Vector3(55, 11, 236);
        private static readonly Vector3[] OrbitGates =
        {
            new Vector3(0, 0, 54),
            new Vector3(13, 6, 116),
            new Vector3(1, 11, 179)
        };
        private static readonly OrbitalDestination[] OrbitalDestinations =
        {
            new OrbitalDestination("Гелиос", "Звезда", new Vector3(-376, 122, 760), new Vector3(-302, 100, 635), HeliosRadius),
            new OrbitalDestination("Пепел", "Каменистая планета", new Vector3(-286, -24, 528), new Vector3(-245, -17, 472), 31f, "Planet_1"),
            new OrbitalDestination("Новая Эдем", "Обитаемая планета", new Vector3(117, -130, 393), new Vector3(70, 5, 392), 126f, "Planet_2"),
            new OrbitalDestination("Селена", "Спутник Новой Эдем", new Vector3(-150, 49, 462), new Vector3(-120, 45, 431), 22f, "Moon_2_1"),
            new OrbitalDestination("Грань", "Газовый гигант", new Vector3(341, 170, 667), new Vector3(306, 134, 552), 88f, "Planet_6"),
            new OrbitalDestination("Меридиан", "Транспорт и торговля", MeridianCenter, DockEntry, catalogId: "MERIDIAN"),
            new OrbitalDestination("Каменный пояс", "Астероидное поле", new Vector3(-154, -45, 264), new Vector3(-120, -26, 220)),
            new OrbitalDestination("Дальний пояс", "Астероидное поле", new Vector3(270, -48, 539), new Vector3(229, -23, 505)),
            new OrbitalDestination("Врата Гелиоса", "Межсистемный портал", new Vector3(-73, 78, 620), new Vector3(-73, 78, 580)),
            // These are waypoints in the compressed flight sector. The map uses the catalog ephemeris.
            new OrbitalDestination("Boreas", "Ледяная планета", new Vector3(365, -62, 395), new Vector3(307, -62, 349), 52f, "Planet_3"),
            new OrbitalDestination("Rubin", "Каменистая планета", new Vector3(-506, 30, 665), new Vector3(-474, 30, 615), 28f, "Planet_4"),
            new OrbitalDestination("Aura", "Планета", new Vector3(-650, -68, 490), new Vector3(-590, -68, 419), 62f, "Planet_5")
        };
        private readonly List<Material> orbitMaterials = new List<Material>();
        private readonly List<Mesh> orbitMeshes = new List<Mesh>();
        private Transform orbitMarker;
        private int orbitalTarget;
        private bool surveyRouteSet;

        private void BuildOrbit(Transform existingShip = null, Vector3? sectorOrigin = null)
        {
            ResetFlightVelocity();
            orbit = Building(transform, "Система Гелиос", sectorOrigin ?? new Vector3(0, 100, 2200));
            orbitalTarget = StationIndex;
            spaceObjectMenu.Reset();
            surveyRouteSet = false;
            trainingShip = existingShip ?? KernVisual.Create(orbit, Vector3.zero, kernManualFlight ? 6.7f : TrainingKernLength);
            if (existingShip != null)
                trainingShip.SetParent(orbit, true);
            if (ArrivalServer.SignedIn)
            {
                BuildOrbitalBody(0, null, 3f);
                BuildOrbitalBody(1, Resources.Load<Texture2D>("Colony/AshSurface"), 0f, longitude: 0.21f);

                BuildOrbitalBody(3, selenaMap, 0f, longitude: 0.22f);
                BuildOrbitalBody(4, granMap, 2f, new Color(0.57f, 0.66f, 0.79f, 0.36f), 0.52f);
            }
            if (ArrivalServer.SignedIn || MeridianFreightActive)
                BuildOrbitalBody(EdenIndex, Resources.Load<Texture2D>("Colony/EdenSurface"), 1f,
                    new Color(0.15f, 0.45f, 1f, 0.91f), 0.57f);
            BuildStation();
            if (ArrivalServer.SignedIn)
            {
                BuildBelt(6, 714);
                BuildBelt(7, 2056);
            }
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
            GameObject station = MeridianStationVisual.Create(orbit, OrbitalDestinations[StationIndex].Position);
            station.transform.localScale = Vector3.one * 0.64f;
            Vector3 sunlight = (OrbitalDestinations[0].Position - OrbitalDestinations[StationIndex].Position).normalized;
            station.GetComponent<MeridianStationVisual>().ExteriorMaterial.SetVector("_Sun", sunlight);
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

        private void BuildOrbitalBody(int index, Texture2D texture, float style,
            Color atmosphere = default, float longitude = 0)
        {
            OrbitalDestination body = OrbitalDestinations[index];
            float radius = body.VisualRadius;
            GameObject sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphere.name = body.Name;
            sphere.transform.SetParent(orbit, false);
            sphere.transform.localPosition = body.Position;
            sphere.transform.localScale = Vector3.one * (radius * 2f);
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

        private void BuildCatalogPlanet(int target)
        {
            OrbitalDestination body = OrbitalDestinations[target];
            Transform planet = Building(orbit, body.Name, body.Position);
            planet.localScale = Vector3.one * (body.VisualRadius * 2f);
            Mesh mesh = HeliosBodyModels.Create(body.CatalogId, 17, false, false, false);
            orbitMeshes.Add(mesh);
            planet.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var surface = HeliosBodyModels.Surface(body.CatalogId);
            var material = new Material(Resources.Load<Shader>("Colony/HeliosTerrain")) { color = surface.baseColor };
            orbitMaterials.Add(material);
            material.SetFloat("_Style", surface.style);
            material.SetFloat("_Seed", 17f);
            material.SetColor("_Secondary", surface.highlights);
            var light = new HeliosStarlight();
            light.SetSource(0, OrbitalDestinations[0].Position - body.Position);
            light.Apply(material);
            MeshRenderer renderer = planet.gameObject.AddComponent<MeshRenderer>();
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
            dockTransit = DockTransit.None;
            ResetFlightVelocity();
            CloseDockedHangar(true);
            DisposePlanetFlight();
            offlineSkyBodies = null;
            nearbySpaceBody = null;
            nearbySpaceBodyIndex = -1;
            spaceObjectMenu.Reset();
            spaceSelectionPress = null;
            offlineSkyCatalog.Clear();
            offlineSunlight = null;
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
