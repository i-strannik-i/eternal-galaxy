using System;
using System.Collections.Generic;
using EternalGalaxy.World.Cities;
using EternalGalaxy.World.Topology;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace EternalGalaxy.World.Orbital
{
    internal sealed class NewEdenPlanetFlight : IDisposable
    {
        internal const float RadiusKm = 6689.55f;
        internal const float UnitsPerKm = 10f;
        private static readonly float[] offsets = BuildOffsets();
        private static readonly Color Ocean = new(.025f, .18f, .29f, 0f);
        private static readonly Color Coastal = new(.035f, .34f, .42f, 0f);
        private static readonly Color Grass = new(.29f, .36f, .18f);
        private static readonly Color Forest = new(.12f, .26f, .15f);
        private static readonly Color Dry = new(.57f, .44f, .27f);
        private static readonly Color Rock = new(.45f, .44f, .42f);
        private static readonly Color Snow = new(.82f, .88f, .91f);

        private readonly NewEdenTerrainGridAsset grid;
        private readonly CityDefinition[] sites;
        private readonly GameObject root;
        private readonly Transform landscape;
        private readonly Mesh patch;
        private readonly Mesh groves;
        private readonly Transform foliage;
        private readonly Material material;
        private readonly Vector3[] vertices = new Vector3[offsets.Length * offsets.Length];
        private readonly Color[] colours = new Color[offsets.Length * offsets.Length];
        private readonly Dictionary<string, (Transform Root, Mesh Mesh, Frame Frame)> cities = new();
        private Frame anchor;
        private bool hasAnchor;
        private Vector3 transportedNorth;

        internal Vector3 Up { get; private set; }
        internal Vector3 Forward { get; private set; }
        internal Vector2 Coordinates => ToCoordinates(Up);
        internal Vector3 WorldOrigin => root.transform.position;
        internal float GroundKm => Ground(Up);
        internal float DisplayHeading => Vector3.SignedAngle(transportedNorth, Forward, Up);
        internal int PatchRevision { get; private set; }
        internal int VisibleCityCount => cities.Count;

        private readonly struct Frame
        {
            internal readonly Vector3 Up;
            internal readonly Vector3 East;
            internal readonly Vector3 North;

            internal Frame(Vector3 up, Vector3 north)
            {
                Up = up;
                North = north;
                East = Vector3.Cross(up, north).normalized;
            }

            internal Vector3 Direction(float east, float north) =>
                (Up + (East * east + North * north) / RadiusKm).normalized;

            internal Vector3 LocalDirection(Vector3 vector) =>
                new(Vector3.Dot(vector, East), Vector3.Dot(vector, Up), Vector3.Dot(vector, North));

            internal Vector3 Project(Vector3 direction, float altitude) =>
                LocalDirection((direction - Up) * RadiusKm + direction * altitude) * UnitsPerKm;
        }

        internal NewEdenPlanetFlight(Transform parent, NewEdenTerrainGridAsset grid, CityDefinition[] sites,
            Vector3 worldOrigin, Vector3 direction, float heading)
        {
            this.grid = grid;
            this.sites = sites;
            Up = direction.normalized;
            transportedNorth = NorthAt(Up);
            Forward = Quaternion.AngleAxis(heading, Up) * transportedNorth;

            root = new GameObject("New Eden · planetary flight");
            root.transform.SetParent(parent, true);
            root.transform.position = worldOrigin;
            material = new Material(Resources.Load<Shader>("Colony/PlanetFlightSurface"));
            material.SetTexture("_MainTex", Resources.Load<Texture2D>("Colony/Ground"));
            patch = new Mesh { name = "New Eden · moving DEM" };
            patch.MarkDynamic();
            landscape = CreateMeshObject("Surface", patch);
            groves = new Mesh { name = "New Eden · regional groves" };
            groves.MarkDynamic();
            foliage = CreateMeshObject("Regional groves", groves);
            RefreshPatch(0f);
        }

        internal static Vector3 NorthAt(Vector3 direction)
        {
            Vector3 north = Vector3.ProjectOnPlane(Vector3.up, direction);
            return north.sqrMagnitude > 1e-8f ? north.normalized : Vector3.ProjectOnPlane(Vector3.right, direction).normalized;
        }

        internal static Vector2 ToCoordinates(Vector3 direction) =>
            new(Mathf.Atan2(direction.z, direction.x) * Mathf.Rad2Deg,
                Mathf.Atan2(direction.y, new Vector2(direction.x, direction.z).magnitude) * Mathf.Rad2Deg);

        internal static float DistanceKm(Vector3 a, Vector3 b) =>
            Mathf.Atan2(Vector3.Cross(a, b).magnitude, Vector3.Dot(a, b)) * RadiusKm;

        internal float DistanceTo(Vector3 target) => DistanceKm(Up, target);

        internal void MoveOrigin(Vector3 position) => root.transform.position = position;

        internal void SteerToward(Vector3 target, float maxTurn)
        {
            Vector3 direction = Vector3.ProjectOnPlane(target, Up);
            if (direction.sqrMagnitude > 1e-10f)
                Turn(Mathf.Clamp(Vector3.SignedAngle(Forward, direction, Up), -maxTurn, maxTurn));
        }

        internal void Turn(float degrees) =>
            Forward = (Quaternion.AngleAxis(degrees, Up) * Forward).normalized;

        internal void Advance(float distanceKm)
        {
            var transport = Quaternion.AngleAxis(distanceKm / RadiusKm * Mathf.Rad2Deg, Vector3.Cross(Up, Forward));
            Up = (transport * Up).normalized;
            Forward = Vector3.ProjectOnPlane(transport * Forward, Up).normalized;
            transportedNorth = Vector3.ProjectOnPlane(transport * transportedNorth, Up).normalized;
        }

        internal void RefreshPatch(float speedKmPerSecond)
        {
            // Keep the high-resolution centre ahead of a slow pilot without rebuilding at every frame.
            if (!hasAnchor || DistanceKm(Up, anchor.Up) > Mathf.Max(1.1f, speedKmPerSecond * .48f))
            {
                anchor = new Frame(Up, transportedNorth);
                hasAnchor = true;
                BuildPatch();
                BuildGroves();
                RefreshCities();
            }

            var current = new Frame(Up, transportedNorth);
            Position(landscape, anchor, current);
            Position(foliage, anchor, current);
            foreach (var city in cities.Values)
                Position(city.Root, city.Frame, current);
        }

        private static void Position(Transform scene, Frame source, Frame current)
        {
            scene.localPosition = current.Project(source.Up, 0f);
            scene.localRotation = Quaternion.LookRotation(current.LocalDirection(source.North), current.LocalDirection(source.Up));
        }

        private static float[] BuildOffsets()
        {
            var positive = new List<float> { 0f };
            for (float distance = .18f; distance < 1150f; distance += Mathf.Max(.18f, distance * .25f))
                positive.Add(distance);
            var result = new float[positive.Count * 2 - 1];
            int middle = positive.Count - 1;
            for (int i = 0; i < positive.Count; i++)
            {
                result[middle + i] = positive[i];
                result[middle - i] = -positive[i];
            }

            return result;
        }

        private void BuildPatch()
        {
            int side = offsets.Length;
            for (int z = 0; z < side; z++)
            for (int x = 0; x < side; x++)
            {
                Vector3 direction = anchor.Direction(offsets[x], offsets[z]);
                float elevation = Sample(direction, out var cell, out Vector2 coordinates, out float detail);
                float height = Mathf.Max(0f, elevation);
                int i = z * side + x;
                vertices[i] = anchor.Project(direction, height);
                colours[i] = Cover(cell, coordinates, elevation, detail);
            }

            patch.vertices = vertices;
            patch.colors = colours;
            if (PatchRevision == 0)
            {
                var triangles = new int[(side - 1) * (side - 1) * 6];
                int face = 0;
                for (int z = 0; z < side - 1; z++)
                for (int x = 0; x < side - 1; x++)
                {
                    int i = z * side + x;
                    triangles[face++] = i;
                    triangles[face++] = i + side;
                    triangles[face++] = i + 1;
                    triangles[face++] = i + 1;
                    triangles[face++] = i + side;
                    triangles[face++] = i + side + 1;
                }

                patch.triangles = triangles;
            }

            patch.RecalculateNormals();
            patch.RecalculateBounds();
            PatchRevision++;
        }

        private float Ground(Vector3 direction) => Mathf.Max(0f, Sample(direction, out _, out _, out _));

        private float Sample(Vector3 direction, out NewEdenTerrainCell cell, out Vector2 coordinates, out float detail)
        {
            coordinates = ToCoordinates(direction);
            float longitude = Mathf.Repeat(coordinates.x + 179.5f, 360f);
            float latitude = Mathf.Clamp(coordinates.y + 89.5f, 0, 179f);
            int x = Mathf.FloorToInt(longitude);
            int y = Mathf.Min(178, Mathf.FloorToInt(latitude));
            int next = (x + 1) % 360;
            float u = longitude - x;
            float v = latitude - y;
            cell = grid.GetCell(u < .5f ? x : next, v < .5f ? y : y + 1);
            float low = Mathf.Lerp(Elevation(grid.GetCell(x, y)), Elevation(grid.GetCell(next, y)), u);
            float high = Mathf.Lerp(Elevation(grid.GetCell(x, y + 1)), Elevation(grid.GetCell(next, y + 1)), u);
            float relief = Mathf.Lerp(low, high, v);
            // Direction-based detail has no longitude seam and fades out into water.
            detail = Noise(direction, 310f) * .75f + Noise(direction, 1450f) * .25f;
            float ridge = 1f - Mathf.Abs(detail * 2f - 1f);
            return relief + Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.035f, .18f, relief))
                * (ridge * ridge - .32f) * Mathf.Clamp(relief * .53f, .10f, .85f);
        }

        private static float Noise(Vector3 p, float frequency) =>
            Mathf.PerlinNoise(40f + (p.x + p.y * .56f) * frequency, 29f + (p.z - p.y * .31f) * frequency);

        private static float Elevation(NewEdenTerrainCell cell) =>
            cell.surfaceType == NewEdenSurfaceType.Land ? Mathf.Max(.023f, cell.surfaceElevationMeters * .001f)
                : -Mathf.Clamp(cell.bathymetryDepthMeters * .00012f, .035f, .19f);

        private static Color Cover(NewEdenTerrainCell cell, Vector2 coordinates, float elevation, float detail)
        {
            if (elevation <= 0f)
                return Color.Lerp(Ocean, Coastal, Mathf.InverseLerp(-.065f, 0f, elevation));

            Color climate = NewEdenOrbitalDemOptics.ClimateFor(cell, coordinates.y, coordinates.x);
            Color land = Color.Lerp(Dry, Grass, Mathf.InverseLerp(.22f, .58f, climate.g));
            land = Color.Lerp(land, Forest, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.42f, .72f, climate.g + (detail - .5f) * .57f)));
            land = Color.Lerp(land, Rock, Mathf.InverseLerp(.68f, 2.8f, elevation) * Mathf.InverseLerp(.3f, .71f, detail));
            land = Color.Lerp(land, Snow, Mathf.InverseLerp(.34f, .11f, climate.r - elevation * .045f));
            return Color.Lerp(new Color(.49f, .43f, .33f), land, Mathf.InverseLerp(0f, .09f, elevation));
        }

        private void BuildGroves()
        {
            var points = new List<Vector3>(2800);
            var tints = new List<Color>(2800);
            var indices = new List<int>(4200);
            for (int z = -18; z <= 18; ++z)
            for (int x = -18; x <= 18; ++x)
            {
                Vector3 up = anchor.Direction(x * .42f, z * .42f);
                float height = Sample(up, out var cell, out Vector2 location, out float detail);
                if (height < .026f)
                    continue;

                Color climate = NewEdenOrbitalDemOptics.ClimateFor(cell, location.y, location.x);
                if (climate.r < .28f || climate.g + detail * .3f < .68f || detail < .46f)
                    continue;

                Vector3 localUp = anchor.LocalDirection(up);
                Vector3 basePoint = anchor.Project(up, height -.008f);
                for (int stem = 0; stem < 3; ++stem)
                {
                    Vector3 feet = basePoint + new Vector3(Mathf.Sin(stem * 2.4f), 0f, Mathf.Cos(stem * 2.4f)) * .28f;
                    float size = Mathf.Lerp(.11f, .27f, Noise(up, 3780f + stem * 23));
                    Color tint = Color.Lerp(Forest, Grass, climate.r * .4f + detail * .36f);
                    int start = points.Count;
                    points.Add(feet + localUp * (size * 1.33f));
                    for (int side = 0; side < 5; side++)
                    {
                        float angle = side * Mathf.PI * 2f / 5f;
                        points.Add(feet + localUp * (size * .40f)
                            + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * (size * .45f));
                        indices.Add(start);
                        indices.Add(start + (side + 1) % 5 + 1);
                        indices.Add(start + side + 1);
                    }
                    for (int i = 0; i < 6; i++)
                        tints.Add(tint);
                }
            }

            groves.Clear();
            groves.SetVertices(points);
            groves.SetColors(tints);
            groves.SetTriangles(indices, 0);
            groves.RecalculateNormals();
        }

        private void RefreshCities()
        {
            foreach (var site in sites)
            {
                Vector3 up = NewEdenOrbitalVisualSlice.Direction(site.longitude, site.latitude);
                float distance = DistanceTo(up);
                if (cities.TryGetValue(site.id, out var existing))
                {
                    if (distance > 54f)
                    {
                        existing.Root.gameObject.SetActive(false);
                        Object.Destroy(existing.Root.gameObject);
                        Object.Destroy(existing.Mesh);
                        cities.Remove(site.id);
                    }
                    continue;
                }

                if (distance > 42f)
                    continue;

                var frame = new Frame(up, NorthAt(up));
                Sample(up, out var cell, out _, out _);
                var terrain = new NewEdenRegionalTerrain(grid, site, cell);
                var mesh = new NewEdenRegionalStructures(terrain, site).Build(site, new Vector3(-.54f, .62f, -.57f).normalized);
                var geometry = mesh.vertices;
                for (int i = 0; i < geometry.Length; i++)
                {
                    Vector3 point = geometry[i];
                    Vector3 direction = frame.Direction(point.x, point.z);
                    float aboveGround = point.y - terrain.Height(point.x, point.z);
                    geometry[i] = frame.Project(direction, Ground(direction) + aboveGround + .024f);
                }
                mesh.vertices = geometry;
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                cities.Add(site.id, (CreateMeshObject(site.displayName, mesh), mesh, frame));
            }
        }

        private Transform CreateMeshObject(string name, Mesh mesh)
        {
            var instance = new GameObject(name);
            instance.transform.SetParent(root.transform, false);
            instance.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = instance.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return instance.transform;
        }

        public void Dispose()
        {
            root.SetActive(false);
            Object.Destroy(root);
            Object.Destroy(patch);
            Object.Destroy(groves);
            Object.Destroy(material);
            foreach (var entry in cities.Values)
                Object.Destroy(entry.Mesh);
            cities.Clear();
        }
    }
}
