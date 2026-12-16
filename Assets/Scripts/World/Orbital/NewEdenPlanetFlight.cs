using System;
using System.Collections.Generic;
using EternalGalaxy.World.Cities;
using EternalGalaxy.World.Topology;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace EternalGalaxy.World.Orbital
{
    internal sealed partial class NewEdenPlanetFlight : IDisposable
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
        private Material nearWoodlandMaterial;
        private Transform nearWoodland;
        private Mesh nearWoodlandMesh;
        private Transform groundCover;
        private Mesh groundCoverMesh;
        private readonly Frame edenValley;
        private readonly bool hasEdenValley;
        private readonly bool wideWoodland;
        private Transform river;
        private Mesh riverMesh;
        private const float RiverReachKm = 14f;
        private readonly Vector3[] vertices = new Vector3[offsets.Length * offsets.Length];
        private readonly Vector2[] textureCoordinates = new Vector2[offsets.Length * offsets.Length];
        private readonly Vector2[] terrainCover = new Vector2[offsets.Length * offsets.Length];
        private readonly Color[] colours = new Color[offsets.Length * offsets.Length];
        private readonly Dictionary<string, (Transform Root, Mesh Mesh, Frame Frame,
            NewEdenRegionalStructures.GroveExclusion Exclusion)> cities = new();
        private Frame anchor;
        private bool hasAnchor;
        private Frame foliageFrame;
        private bool hasFoliage;
        private readonly List<Vector3> trunks = new();
        private Vector3 transportedNorth;

        internal Vector3 Up { get; private set; }
        internal Vector3 Forward { get; private set; }
        internal Vector2 Coordinates => ToCoordinates(Up);
        internal Vector3 WorldOrigin => root.transform.position;
        internal float GroundKm => Ground(Up);
        internal float DisplayHeading => Vector3.SignedAngle(transportedNorth, Forward, Up);
        internal int PatchRevision { get; private set; }
        internal int VisibleCityCount => cities.Count;
        internal int TreeCount => trunks.Count;
        private Frame CurrentFrame => new Frame(Up, transportedNorth);

        internal Vector2 MapCoordinates(Vector2 offset) =>
            ToCoordinates(CurrentFrame.Direction(offset.x / UnitsPerKm, offset.y / UnitsPerKm));

        internal float MapHeading(Vector2 offset, float localHeading)
        {
            Frame frame = CurrentFrame;
            Vector3 at = frame.Direction(offset.x / UnitsPerKm, offset.y / UnitsPerKm);
            Vector3 facing = Quaternion.AngleAxis(localHeading, frame.Up) * frame.North;
            return Vector3.SignedAngle(NorthAt(at), Vector3.ProjectOnPlane(facing, at), at);
        }

        internal Vector3 PointOnSurface(Vector2 offset)
        {
            Frame frame = CurrentFrame;
            Vector3 direction = frame.Direction(offset.x / UnitsPerKm, offset.y / UnitsPerKm);
            Vector3 location = RenderedSurfacePoint(direction, frame);
            return WorldOrigin + new Vector3(offset.x, location.y, offset.y);
        }

        private Vector3 RenderedSurfacePoint(Vector3 direction, Frame frame)
        {
            float depth = Vector3.Dot(direction, anchor.Up);
            if (depth <= .01f)
                return frame.Project(direction, Ground(direction));
            float x = Vector3.Dot(direction, anchor.East) * RadiusKm / depth;
            float z = Vector3.Dot(direction, anchor.North) * RadiusKm / depth;
            if (Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) >= offsets[^1])
                return frame.Project(direction, Ground(direction));
            int ix = LowerOffset(x);
            int iz = LowerOffset(z);
            float a = Mathf.InverseLerp(offsets[ix], offsets[ix + 1], x);
            float b = Mathf.InverseLerp(offsets[iz], offsets[iz + 1], z);
            int side = offsets.Length;
            int first = iz * side + ix;
            Vector3 point = a + b <= 1f
                ? vertices[first] * (1f - a - b) + vertices[first + 1] * a + vertices[first + side] * b
                : vertices[first + side + 1] * (a + b - 1f)
                    + vertices[first + side] * (1f - a) + vertices[first + 1] * (1f - b);
            Vector3 relative = (anchor.Up - frame.Up) * (RadiusKm * UnitsPerKm)
                + anchor.East * point.x + anchor.Up * point.y + anchor.North * point.z;
            return frame.LocalDirection(relative);
        }

        private static int LowerOffset(float offset)
        {
            int index = Array.BinarySearch(offsets, offset);
            return Mathf.Clamp(index >= 0 ? index : ~index - 1, 0, offsets.Length - 2);
        }

        internal bool CanLand(out string message)
        {
            if (Sample(Up, out _, out _, out _) < .003f || InValleyWater(Up))
                message = "Посадка на воду недоступна";
            else if (!FirmGround(Vector2.zero, .075f, .20f))
                message = "Слишком крутой склон · найдите площадку";
            else if (HasTree(Vector2.zero, .082f))
                message = "Под кораблём деревья · найдите поляну";
            else
                message = null;
            return message == null;
        }

        internal bool CanWalk(Vector2 offset) =>
            FirmGround(offset, .022f, .67f) && !HasTree(offset, .009f);

        private bool FirmGround(Vector2 offset, float sampleRadius, float slope)
        {
            Frame frame = CurrentFrame;
            Vector3 OffsetDirection(Vector2 p) => frame.Direction(p.x / UnitsPerKm, p.y / UnitsPerKm);
            Vector3 at = OffsetDirection(offset);
            float centre = Sample(at, out _, out _, out _) * UnitsPerKm;
            if (centre <= .003f || InValleyWater(at))
                return false;
            for (int i = 0; i < 4; i++)
            {
                float angle = i * Mathf.PI * .5f;
                Vector2 rim = offset + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * sampleRadius;
                Vector3 edge = OffsetDirection(rim);
                float height = Sample(edge, out _, out _, out _) * UnitsPerKm;
                if (height <= 0f || InValleyWater(edge) || Mathf.Abs(height - centre) > sampleRadius * slope)
                    return false;
            }
            return true;
        }

        private bool HasTree(Vector2 offset, float radius)
        {
            var frame = CurrentFrame;
            foreach (Vector3 tree in trunks)
            {
                Vector3 p = frame.Project(tree, 0f);
                if ((new Vector2(p.x, p.z) - offset).sqrMagnitude <= radius * radius)
                    return true;
            }
            return false;
        }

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
            Vector3 worldOrigin, Vector3 direction, float heading, bool wideWoodland = false)
        {
            this.grid = grid;
            this.sites = sites;
            this.wideWoodland = wideWoodland;
            Up = direction.normalized;
            transportedNorth = NorthAt(Up);
            Forward = Quaternion.AngleAxis(heading, Up) * transportedNorth;
            var starter = Array.Find(sites, site => site.id == "NE-CITY-001");
            if (starter != null)
            {
                Vector3 site = NewEdenOrbitalVisualSlice.Direction(starter.longitude, starter.latitude);
                edenValley = new Frame(site, NorthAt(site));
                hasEdenValley = true;
            }

            root = new GameObject("New Eden · planetary flight");
            root.transform.SetParent(parent, true);
            root.transform.position = worldOrigin;
            material = new Material(Resources.Load<Shader>("Colony/PlanetFlightSurface"));
            material.SetTexture("_MainTex", Resources.Load<Texture2D>("Colony/Ground"));
            material.SetTexture("_ForestTex", Resources.Load<Texture2D>("Colony/EdenCanopy"));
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

        private float GroundAhead(float distanceKm)
        {
            float angle = distanceKm / RadiusKm;
            return Ground(Up * Mathf.Cos(angle) + Forward * Mathf.Sin(angle));
        }

        internal float RequiredCruiseHeight(float speed, float altitude, float climbRate)
        {
            const int samples = 14;
            float lookAhead = Mathf.Clamp(speed * 5.5f + .3f, .35f, 64f);
            float required = GroundKm + altitude;
            for (int n = 1; n <= samples; n++)
            {
                float fraction = n / (float)samples;
                float distance = lookAhead * fraction * fraction;
                float time = distance / Mathf.Max(.12f, speed);
                required = Mathf.Max(required, GroundAhead(distance) + altitude - climbRate * time * .48f);
            }
            return required;
        }

        internal float ClearTravel(float distance, float availableHeight, float clearance)
        {
            if (distance <= .000001f)
                return 0f;
            int samples = Mathf.Clamp(Mathf.CeilToInt(distance / .025f), 1, 48);
            float previous = 0f;
            for (int i = 1; i <= samples; i++)
            {
                float step = distance * i / samples;
                if (GroundAhead(step) + clearance > availableHeight)
                {
                    for (int refinement = 0; refinement < 5; refinement++)
                    {
                        float middle = (previous + step) * .5f;
                        if (GroundAhead(middle) + clearance > availableHeight)
                            step = middle;
                        else
                            previous = middle;
                    }
                    return previous;
                }
                previous = step;
            }
            return distance;
        }

        internal void RefreshPatch(float speedKmPerSecond)
        {
            // Keep the high-resolution centre ahead of a slow pilot without rebuilding at every frame.
            float patchSpacing = Mathf.Max(.12f, speedKmPerSecond * .72f);
            if (wideWoodland)
                patchSpacing = Mathf.Min(patchSpacing, 2.4f);
            if (!hasAnchor || DistanceKm(Up, anchor.Up) > patchSpacing)
            {
                anchor = new Frame(Up, transportedNorth);
                hasAnchor = true;
                BuildPatch();
                RefreshCities();
                RefreshRiver();
            }
            float groveSpacing = Mathf.Max(.38f, speedKmPerSecond * .9f);
            if (wideWoodland)
                groveSpacing = Mathf.Clamp(groveSpacing, .85f, 1.2f);
            else
                groveSpacing = Mathf.Min(groveSpacing, 1.05f);
            if (wideWoodland)
            {
                if (!hasFoliage || DistanceKm(Up, foliageFrame.Up) > groveSpacing)
                {
                    ClearNearWoodland();
                    foliageFrame = CurrentFrame;
                    BuildGroves();
                    hasFoliage = true;
                }
            }
            else
                RefreshFlightWoodland(speedKmPerSecond, groveSpacing);

            var current = CurrentFrame;
            Position(landscape, anchor, current);
            Position(foliage, foliageFrame, current);
            if (nearWoodland != null)
                Position(nearWoodland, foliageFrame, current);
            if (groundCover != null)
                Position(groundCover, foliageFrame, current);
            if (river != null && river.gameObject.activeSelf)
                Position(river, edenValley, current);
            PositionAirport(current);
            foreach (var city in cities.Values)
                Position(city.Root, city.Frame, current);
        }

        internal void ApplyContactShadows(Vector3 hull, float altitudeMeters, Transform pilot)
        {
            float strength = .45f * (1f - Mathf.InverseLerp(6f, 35f, altitudeMeters));
            material.SetVector("_ShipContact", new Vector4(hull.x, hull.z, .19f, strength));
            Vector3 position = pilot != null ? pilot.position : Vector3.zero;
            material.SetVector("_PilotContact", new Vector4(position.x, position.z, .018f, pilot != null ? .40f : 0f));
        }

        internal void CentreLandingTerrain()
        {
            ClearFlightWoodland();
            hasFoliage = false;
            anchor = CurrentFrame;
            BuildPatch();
            Position(landscape, anchor, anchor);
            ClearNearWoodland();
            foliageFrame = anchor;
            BuildGroves(detailAtFoot: true);
            Position(foliage, foliageFrame, anchor);
            if (nearWoodland != null)
                Position(nearWoodland, foliageFrame, anchor);
            BuildGroundCover();
        }

        private static void Position(Transform scene, Frame source, Frame current)
        {
            scene.localPosition = current.Project(source.Up, 0f);
            scene.localRotation = Quaternion.LookRotation(current.LocalDirection(source.North), current.LocalDirection(source.Up));
        }

        private static float[] BuildOffsets()
        {
            var positive = new List<float> { 0f };
            for (float distance = .008f; distance < 1150f; distance += Mathf.Max(.008f, distance * .18f))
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
            Vector2 origin = ToCoordinates(anchor.Up);
            float longitudeKm = 116.755f * Mathf.Max(.12f, Mathf.Cos(origin.y * Mathf.Deg2Rad));
            Vector2 texPhase = new Vector2(Mathf.Repeat(origin.x * longitudeKm * 2f, 8f),
                Mathf.Repeat(origin.y * 116.755f * 2f, 8f));
            for (int z = 0; z < side; z++)
            for (int x = 0; x < side; x++)
            {
                Vector3 direction = anchor.Direction(offsets[x], offsets[z]);
                float elevation = Sample(direction, out var cell, out Vector2 coordinates, out float detail);
                float height = Mathf.Max(0f, elevation);
                int i = z * side + x;
                vertices[i] = anchor.Project(direction, height);
                colours[i] = Cover(cell, coordinates, elevation, detail);
                float stands = elevation > .012f ? WoodlandDensity(direction, coordinates, cell, detail) : 0f;
                terrainCover[i] = new Vector2(stands, 0f);
                if (elevation > 0f && ValleyCoordinates(direction, out Vector2 location))
                {
                    float distance = Mathf.Abs(location.x - RiverEast(location.y));
                    float meadow = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.21f, 1.65f, distance));
                    float gravel = Mathf.InverseLerp(.18f, .0f, distance);
                    Color floodplain = Color.Lerp(new Color(.35f, .40f, .21f), new Color(.52f, .45f, .32f), gravel);
                    colours[i] = Color.Lerp(colours[i], floodplain, meadow * .53f);
                    terrainCover[i].x *= 1f - .83f * meadow;
                }
                textureCoordinates[i] = texPhase + new Vector2(offsets[x], offsets[z]) * 2f;
            }

            patch.vertices = vertices;
            patch.colors = colours;
            patch.uv = textureCoordinates;
            patch.uv2 = terrainCover;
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

        private float Sample(Vector3 direction, out NewEdenTerrainCell cell, out Vector2 coordinates, out float detail) =>
            AirportSurface(direction, NaturalSurface(direction, out cell, out coordinates, out detail));

        private float NaturalSurface(Vector3 direction, out NewEdenTerrainCell cell, out Vector2 coordinates, out float detail)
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
            float valley = 1f - Mathf.Abs(Noise(direction, 670f) * 2f - 1f);
            float foothills = Noise(direction, 2260f) - .5f;
            float terraces = Noise(direction, 10300f) - .5f;
            detail = Noise(direction, 1650f) * .69f + Noise(direction, 7900f) * .31f;
            float inland = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.023f, .15f, relief));
            float ridges = (valley * valley * valley - .39f) * Mathf.Clamp(relief * .73f, .07f, .85f);
            float elevation = relief + inland * (ridges + foothills * .147f + terraces * .038f);
            if (relief > .07f && ValleyCoordinates(direction, out Vector2 valleyPoint))
                elevation = ValleyRelief(valleyPoint, elevation, detail, terraces);
            return elevation;
        }

        // A presentation profile for the middle Eden basin, anchored on its existing colony.
        // The procedural tributary and low terraces are local features below the DEM's resolution.
        private bool ValleyCoordinates(Vector3 direction, out Vector2 location)
        {
            location = Vector2.zero;
            if (!hasEdenValley || Vector3.Dot(direction, edenValley.Up) < .99998f)
                return false;
            location = new Vector2(Vector3.Dot(direction, edenValley.East), Vector3.Dot(direction, edenValley.North)) * RadiusKm;
            return Mathf.Abs(location.x) < 16f && Mathf.Abs(location.y) < RiverReachKm + 2f;
        }

        private static float RiverEast(float north) =>
            2.92f + .66f * Mathf.Sin(north * .59f + .33f)
                + .42f * Mathf.Sin(north * .217f - .71f) + .17f * Mathf.Sin(north * 1.32f);

        private static float RiverLevel(float north) => .329f + .0052f * north;

        private static float RiverHalfWidth(float north) =>
            (.079f + .028f * (1f + Mathf.Sin(.63f * north))) *
            (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(RiverReachKm - 1.25f, RiverReachKm, Mathf.Abs(north))));

        private bool InValleyWater(Vector3 direction) => ValleyCoordinates(direction, out Vector2 p)
            && Mathf.Abs(p.x - RiverEast(p.y)) < RiverHalfWidth(p.y) + .006f && Mathf.Abs(p.y) < RiverReachKm;

        private static float ValleyRelief(Vector2 p, float dem, float detail, float fine)
        {
            float bank = Mathf.Abs(p.x - RiverEast(p.y));
            float banks = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(RiverHalfWidth(p.y) * .81f, .24f, bank));
            float terrace = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.17f, 1.7f, bank));
            float upland = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.05f, 6.2f, bank));
            float profile = p.x < RiverEast(p.y) ? .65f : 1f;
            float folds = Mathf.PerlinNoise(43f + p.x * .27f + p.y * .10f, 71f + p.y * .25f);
            float ridges = 1f - Mathf.Abs(folds * 2f - 1f);
            float northeast = Mathf.InverseLerp(-1f, 8f, p.y) * Mathf.InverseLerp(3.5f, 8.5f, p.x);
            float mountains = (ridges * ridges * .55f + folds * .18f + northeast * .49f) * upland * profile;
            float lowlands = RiverLevel(p.y) - .014f + banks * (.048f + terrace * (.102f + detail * .037f));
            float blended = lowlands + mountains + terrace * fine * .048f;
            float edge = Mathf.Max(Mathf.InverseLerp(11f, 16f, Mathf.Abs(p.x)),
                Mathf.InverseLerp(RiverReachKm - .9f, RiverReachKm + 2f, Mathf.Abs(p.y)));
            return Mathf.Lerp(blended, dem, Mathf.SmoothStep(0f, 1f, edge));
        }

        private void RefreshRiver()
        {
            if (!hasEdenValley)
                return;
            bool visible = DistanceKm(Up, edenValley.Up) < 51f;
            if (river != null)
                river.gameObject.SetActive(visible);
            if (!visible)
                return;

            const int segments = 768;
            const int across = 9;
            bool create = river == null;
            var points = new Vector3[(segments + 1) * across];
            var tex = create ? new Vector2[points.Length] : null;
            var tint = create ? new Color[points.Length] : null;
            var faces = create ? new int[segments * (across - 1) * 6] : null;
            for (int i = 0; i <= segments; i++)
            {
                float north = Mathf.Lerp(-RiverReachKm, RiverReachKm, i / (float)segments);
                float east = RiverEast(north);
                float halfWidth = RiverHalfWidth(north);
                for (int bank = 0; bank < across; bank++)
                {
                    float width = bank / (float)(across - 1);
                    float x = east + halfWidth * (width * 2f - 1f);
                    int vertex = i * across + bank;
                    Vector3 direction = edenValley.Direction(x, north);
                    Vector3 water = edenValley.Project(direction, RiverLevel(north));
                    // Follow the rendered bed between distant DEM triangles, so the water ribbon stays visible.
                    Vector3 bed = RenderedSurfacePoint(direction, edenValley);
                    points[vertex] = new Vector3(water.x, Mathf.Max(water.y, bed.y + .028f), water.z);
                    if (!create)
                        continue;
                    tex[vertex] = new Vector2(width * .18f, north * .7f);
                    tint[vertex] = Color.Lerp(new Color(.047f, .22f, .255f, 0f),
                        new Color(.105f, .32f, .29f, 0f), Mathf.Pow(Mathf.Abs(width * 2f - 1f), 3f));
                    if (i == segments || bank == across - 1)
                        continue;
                    int face = (i * (across - 1) + bank) * 6;
                    faces[face] = vertex;
                    faces[face + 1] = vertex + across;
                    faces[face + 2] = vertex + 1;
                    faces[face + 3] = vertex + 1;
                    faces[face + 4] = vertex + across;
                    faces[face + 5] = vertex + across + 1;
                }
            }

            if (create)
            {
                riverMesh = new Mesh { name = "Middle Eden valley river", vertices = points, colors = tint, uv = tex, triangles = faces };
                riverMesh.MarkDynamic();
                river = CreateMeshObject("Eden tributary and floodplain", riverMesh);
            }
            else
                riverMesh.vertices = points;
            riverMesh.RecalculateNormals();
            riverMesh.RecalculateBounds();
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
            float growth = climate.g + (detail - .48f) * .91f;
            land = Color.Lerp(land, Forest, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.39f, .72f, growth)));
            land *= Mathf.Lerp(.85f, 1.16f, Mathf.InverseLerp(.30f, .70f, detail));
            land = Color.Lerp(land, Rock, Mathf.InverseLerp(.68f, 2.8f, elevation) * Mathf.InverseLerp(.3f, .71f, detail));
            land = Color.Lerp(land, Snow, Mathf.InverseLerp(.34f, .11f, climate.r - elevation * .045f));
            return Color.Lerp(new Color(.49f, .43f, .33f), land, Mathf.InverseLerp(0f, .09f, elevation));
        }

        private static float WoodlandDensity(Vector3 direction, Vector2 coordinates, NewEdenTerrainCell cell, float detail)
        {
            Color climate = NewEdenOrbitalDemOptics.ClimateFor(cell, coordinates.y, coordinates.x);
            if (climate.r < .25f)
                return 0f;
            float stand = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.30f, .68f, Noise(direction, 4160f)));
            float patches = Noise(direction, 240f) * .68f + Noise(direction, 1270f) * .32f;
            return Mathf.InverseLerp(.42f, .83f, climate.g + (detail - .4f) * .46f
                + (stand - .42f) * .29f + (patches - .48f) * .42f);
        }

        private void BuildGroves(bool detailAtFoot = false, bool physicalOnly = false)
        {
            var points = new List<Vector3>(detailAtFoot ? 26000 : 0);
            var tints = new List<Color>(detailAtFoot ? 26000 : 0);
            var indices = new List<int>(detailAtFoot ? 41000 : 0);
            trunks.Clear();
            var nearTrees = new PlanetStart.WoodlandMesh();
            float detailedRadius = detailAtFoot ? 4.2f : wideWoodland ? 20f : 15f;
            Vector2 location = ToCoordinates(foliageFrame.Up);
            // A geographic grid keeps each trunk fixed when the render patch moves.
            // The higher route camera sees a wider patch, with the same vertex budget.
            float latitudeStep = wideWoodland ? .00112f : .00043f;
            int centreY = Mathf.FloorToInt(location.y / latitudeStep);
            for (int y = -44; y <= 44; y++)
            {
                int row = centreY + y;
                int longitudeCount = GroveLongitudeCount(row, latitudeStep);
                float longitudeStep = 360f / longitudeCount;
                int centreX = Mathf.FloorToInt(location.x / longitudeStep);
                for (int x = -44; x <= 44; x++)
                {
                    if (x * x + y * y > 44 * 44)
                        continue;
                    if (!TrySampleGroveTree(row, centreX + x, latitudeStep, longitudeCount, out GroveTree tree))
                        continue;
                    trunks.Add(tree.Direction);
                    if (physicalOnly)
                        continue;
                    Vector3 feet = RenderedSurfacePoint(tree.Direction, foliageFrame) - Vector3.up * .016f;
                    if (feet.x * feet.x + feet.z * feet.z < detailedRadius * detailedRadius && nearTrees.Count < 57000)
                    {
                        var treeRandom = new System.Random((int)tree.Seed);
                        if (detailAtFoot)
                            nearTrees.Tree(feet, tree.Size, tree.Broadleaf, treeRandom, detailed: true);
                        else
                            nearTrees.AerialTree(feet, tree.Size, tree.Broadleaf, treeRandom);
                    }
                    else if (detailAtFoot)
                        AddCrown(points, tints, indices, feet, tree.Size, tree.Crown, tree.Turn, !tree.Broadleaf);
                }
            }

            if (nearTrees.Count > 0)
            {
                EnsureWoodlandMaterial();
                nearWoodlandMesh = nearTrees.Build("Planet surface woodland – near");
                nearWoodland = CreateMeshObject("Surface woodland detail", nearWoodlandMesh);
                nearWoodland.GetComponent<MeshRenderer>().sharedMaterial = nearWoodlandMaterial;
            }

            groves.Clear();
            groves.indexFormat = IndexFormat.UInt32;
            groves.SetVertices(points);
            groves.SetColors(tints);
            groves.SetTriangles(indices, 0);
            groves.RecalculateNormals();
        }

        private void ClearNearWoodland()
        {
            if (nearWoodland != null)
            {
                nearWoodland.gameObject.SetActive(false);
                Object.Destroy(nearWoodland.gameObject);
                Object.Destroy(nearWoodlandMesh);
                nearWoodland = null;
                nearWoodlandMesh = null;
            }
            if (groundCover != null)
            {
                groundCover.gameObject.SetActive(false);
                Object.Destroy(groundCover.gameObject);
                Object.Destroy(groundCoverMesh);
                groundCover = null;
                groundCoverMesh = null;
            }
        }

        private void BuildGroundCover()
        {
            var points = new List<Vector3>(11500);
            var tints = new List<Color>(11500);
            var faces = new List<int>(23000);
            Vector2 start = ToCoordinates(foliageFrame.Up);
            uint context = unchecked((uint)(Mathf.RoundToInt(start.x * 8192f) * 397 ^ Mathf.RoundToInt(start.y * 8192f)));
            const int meadowRadius = 61;
            for (int z = -meadowRadius; z <= meadowRadius; z++)
            for (int x = -meadowRadius; x <= meadowRadius; x++)
            {
                if (x * x + z * z > meadowRadius * meadowRadius)
                    continue;
                uint seed = unchecked((uint)(x * 23511 ^ z * 98211)) ^ context;
                float a = RandomCell(seed);
                float b = RandomCell(seed ^ 0x7f4a7c15u);
                float east = (x + a) * .00285f;
                float north = (z + b) * .00285f;
                float cluster = Mathf.PerlinNoise(81f + east * 81f, 19f + north * 81f);
                if (a > Mathf.InverseLerp(.3f, .8f, cluster))
                    continue;
                Vector3 direction = foliageFrame.Direction(east, north);
                float height = Sample(direction, out var cell, out Vector2 location, out _);
                Color climate = NewEdenOrbitalDemOptics.ClimateFor(cell, location.y, location.x);
                if (height < .004f || InValleyWater(direction) || InAirportArea(direction, AirportClearance) || climate.r < .24f || climate.g < .24f)
                    continue;
                Vector3 surface = RenderedSurfacePoint(direction, foliageFrame);
                if (surface.x * surface.x + surface.z * surface.z < .09f * .09f)
                    continue;
                Color leaf = Color.Lerp(new Color(.37f, .35f, .16f), new Color(.26f, .41f, .18f),
                    climate.g * a + .31f);
                Color tip = leaf * 1.22f;
                tip.a = 1f;
                for (int blade = 0; blade < 3; blade++)
                {
                    float angle = a * 6.28f + blade * 2.0944f;
                    Vector3 side = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                    float size = Mathf.Lerp(.0011f, .0043f, b) * (1f - blade * .13f);
                    int first = points.Count;
                    points.Add(surface - side * size * .10f);
                    points.Add(surface + side * size * .10f);
                    points.Add(surface + (Vector3.up + side * .56f) * size);
                    tints.Add(leaf * new Color(.65f, .67f, .57f, 1f));
                    tints.Add(leaf);
                    tints.Add(tip);
                    faces.Add(first);
                    faces.Add(first + 1);
                    faces.Add(first + 2);
                    faces.Add(first + 2);
                    faces.Add(first + 1);
                    faces.Add(first);
                }
                if (cluster > .60f && b > .86f)
                    AddMeadowFlower(points, tints, faces, surface, a);
            }

            if (points.Count == 0)
                return;
            groundCoverMesh = new Mesh { name = "Grass, herbs and flowers near the landing site", indexFormat = IndexFormat.UInt32 };
            groundCoverMesh.SetVertices(points);
            groundCoverMesh.SetColors(tints);
            groundCoverMesh.SetTriangles(faces, 0);
            var normals = new Vector3[points.Count];
            Array.Fill(normals, Vector3.up);
            groundCoverMesh.normals = normals;
            groundCover = CreateMeshObject("Surface ground cover", groundCoverMesh);
        }

        private static void AddMeadowFlower(List<Vector3> points, List<Color> tints, List<int> faces, Vector3 surface, float seed)
        {
            float height = Mathf.Lerp(.0021f, .0048f, seed);
            Vector3 head = surface + Vector3.up * height;
            Color violet = new Color(.44f, .25f, .64f);
            Color pale = new Color(.74f, .72f, .52f);
            Color petal = seed > .56f ? violet : pale;
            int first = points.Count;
            points.Add(surface - Vector3.right * .00012f);
            points.Add(surface + Vector3.right * .00012f);
            points.Add(head);
            for (int i = 0; i < 3; i++)
                tints.Add(new Color(.22f, .34f, .11f));
            faces.Add(first);
            faces.Add(first + 1);
            faces.Add(first + 2);
            faces.Add(first + 2);
            faces.Add(first + 1);
            faces.Add(first);
            float radius = Mathf.Lerp(.00045f, .0010f, seed);
            for (int i = 0; i < 5; i++)
            {
                float angle = (seed + i * .2f) * 2 * Mathf.PI;
                Vector3 ray = new Vector3(Mathf.Cos(angle), .29f, Mathf.Sin(angle));
                Vector3 side = Vector3.Cross(ray, Vector3.up);
                int start = points.Count;
                points.Add(head);
                points.Add(head + (ray - side * .43f) * radius * .7f);
                points.Add(head + ray * radius);
                points.Add(head + (ray + side * .43f) * radius * .7f);
                tints.Add(new Color(.56f, .44f, .16f));
                tints.Add(petal);
                tints.Add(petal);
                tints.Add(petal);
                faces.Add(start);
                faces.Add(start + 2);
                faces.Add(start + 1);
                faces.Add(start);
                faces.Add(start + 3);
                faces.Add(start + 2);
            }
        }

        private static float RandomCell(uint value)
        {
            value ^= value >> 16;
            value = unchecked(value * 0x7feb352du);
            value ^= value >> 15;
            value = unchecked(value * 0x846ca68bu);
            return ((value ^ (value >> 16)) & 0xffffu) / 65536f;
        }

        private static void AddCrown(List<Vector3> points, List<Color> tints, List<int> indices,
            Vector3 feet, float height, Color tint, float turn, bool conifer)
        {
            const int sides = 6;
            int first = points.Count;
            for (int ring = 0; ring < 4; ring++)
            {
                float level = ring switch { 0 => 0f, 1 => .25f, 2 => .55f, _ => .96f };
                float width = ring switch { 0 => .047f, 1 => .075f, 2 => conifer ? .30f : .39f, _ => .087f };
                if (conifer && ring == 1)
                    width = .20f;
                for (int side = 0; side < sides; side++)
                {
                    float angle = side * Mathf.PI * 2f / sides + turn * 6f;
                    Vector3 rim = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                    points.Add(feet + (rim * width + Vector3.up * level) * height);
                    Color colour = ring == 0 ? new Color(.20f, .13f, .07f) : tint * (ring == 3 ? 1.16f : .84f);
                    colour.a = 1f;
                    tints.Add(colour);
                    if (ring == 0)
                        continue;
                    int lower = first + (ring - 1) * sides;
                    int upper = lower + sides;
                    int next = (side + 1) % sides;
                    indices.Add(lower + side);
                    indices.Add(upper + side);
                    indices.Add(lower + next);
                    indices.Add(lower + next);
                    indices.Add(upper + side);
                    indices.Add(upper + next);
                }
            }
            int top = points.Count;
            points.Add(feet + Vector3.up * height);
            tints.Add(tint);
            for (int side = 0; side < sides; side++)
            {
                indices.Add(first + 3 * sides + side);
                indices.Add(top);
                indices.Add(first + 3 * sides + (side + 1) % sides);
            }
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
                var structures = new NewEdenRegionalStructures(terrain, site);
                var mesh = structures.Build(site, new Vector3(-.54f, .62f, -.57f).normalized,
                    includeSurroundingGroves: false);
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
                cities.Add(site.id, (CreateMeshObject(site.displayName, mesh), mesh, frame, structures.VegetationExclusion));
            }
        }

        private bool InDevelopedArea(Vector3 direction)
        {
            if (InAirportArea(direction, AirportClearance))
                return true;
            foreach (var city in cities.Values)
            {
                Frame frame = city.Frame;
                float depth = Vector3.Dot(direction, frame.Up);
                if (depth <= .999998f)
                    continue;
                float scale = RadiusKm / depth;
                Vector2 regional = new(Vector3.Dot(direction, frame.East), Vector3.Dot(direction, frame.North));
                if (city.Exclusion.Contains(regional * scale))
                    return true;
            }
            return false;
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
            ClearFlightWoodland();
            ClearNearWoodland();
            Object.Destroy(nearWoodlandMaterial);
            Object.Destroy(root);
            Object.Destroy(patch);
            Object.Destroy(groves);
            Object.Destroy(airportMesh);
            Object.Destroy(airportLights);
            Object.Destroy(riverMesh);
            Object.Destroy(material);
            foreach (var entry in cities.Values)
                Object.Destroy(entry.Mesh);
            cities.Clear();
        }
    }
}
