using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace EternalGalaxy.World.Orbital
{
    internal sealed partial class NewEdenPlanetFlight
    {
        private const float FlightTreeStep = .00043f;
        private const int GroveTileSide = 20;
        private const int FlightTilesPerUpdate = 2;
        private static readonly int WoodlandVisibility = Shader.PropertyToID("_WoodlandVisibility");
        private readonly Dictionary<Vector2Int, FlightGrove> flightGroves = new();
        private readonly MaterialPropertyBlock woodlandVisibility = new();
        private readonly HashSet<Vector2Int> desiredFlightGroves = new();
        private readonly Queue<Vector2Int> pendingFlightGroves = new();
        private readonly List<Vector2Int> groveChanges = new();
        private Vector3 previousGroveFocus;
        private float foliageAltitudeKm;
        private float foliageStep = 1f / 60f;
        private int flightGroveLodBand;

        internal int FlightWoodlandTileCount { get; private set; }

        internal void SetWoodlandView(float altitudeKm, float deltaTime)
        {
            foliageAltitudeKm = altitudeKm;
            foliageStep = Mathf.Clamp(deltaTime, 0f, .10f);
        }

        private sealed class FlightGrove
        {
            internal Frame Frame;
            internal LODGroup Group;
            internal Mesh[] Meshes;
            internal Renderer[] Renderers;
            internal float Visibility;
        }

        private void RefreshFlightWoodland(float speedKmPerSecond, float refreshDistance)
        {
            bool initializing = !hasFoliage;
            if (initializing)
            {
                ClearNearWoodland();
                groves.Clear();
            }
            if (initializing || DistanceKm(Up, foliageFrame.Up) > refreshDistance)
            {
                foliageFrame = CurrentFrame;
                BuildGroves(physicalOnly: true);
                hasFoliage = true;
            }

            float aheadKm = Mathf.Min(speedKmPerSecond * 1.65f, 1.7f);
            float aheadAngle = aheadKm / RadiusKm;
            Vector3 focus = (Up * Mathf.Cos(aheadAngle) + Forward * Mathf.Sin(aheadAngle)).normalized;
            if (initializing || DistanceKm(focus, previousGroveFocus) > .39f)
            {
                previousGroveFocus = focus;
                desiredFlightGroves.Clear();
                CollectGroveTiles(Up, 34);
                CollectGroveTiles(focus, 28);
                groveChanges.Clear();
                foreach (Vector2Int key in desiredFlightGroves)
                    if (!flightGroves.ContainsKey(key))
                        groveChanges.Add(key);
                groveChanges.Sort((a, b) => DistanceKm(TileDirection(a), focus).CompareTo(DistanceKm(TileDirection(b), focus)));
                pendingFlightGroves.Clear();
                foreach (Vector2Int key in groveChanges)
                    pendingFlightGroves.Enqueue(key);
            }

            float load = Mathf.Max(foliageAltitudeKm, speedKmPerSecond * .33f);
            int band = flightGroveLodBand;
            if (band < 2 && load > (band == 0 ? .27f : .91f))
                band++;
            else if (band > 0 && load < (band == 2 ? .72f : .18f))
                band--;
            if (band != flightGroveLodBand)
            {
                flightGroveLodBand = band;
                foreach (var tile in flightGroves.Values)
                    if (tile.Group != null)
                        ConfigureFlightGroveLods(tile.Group);
            }

            Frame current = CurrentFrame;
            int budget = initializing ? 6 : FlightTilesPerUpdate;
            while (budget-- > 0 && pendingFlightGroves.Count > 0)
                BuildFlightGrove(pendingFlightGroves.Dequeue(), current);

            groveChanges.Clear();
            foreach (var entry in flightGroves)
            {
                FlightGrove tile = entry.Value;
                bool keep = desiredFlightGroves.Contains(entry.Key)
                    || pendingFlightGroves.Count != 0 && DistanceKm(tile.Frame.Up, focus) <= 3.9f;
                if (tile.Group != null)
                {
                    float next = Mathf.MoveTowards(tile.Visibility, keep ? 1f : 0f, foliageStep / .42f);
                    if (next != tile.Visibility)
                        SetGroveVisibility(tile, next);
                    Position(tile.Group.transform, tile.Frame, current);
                }
                if (!keep && tile.Visibility <= 0f)
                    groveChanges.Add(entry.Key);
            }
            foreach (Vector2Int key in groveChanges)
                RemoveFlightGrove(key);
        }

        private void CollectGroveTiles(Vector3 focus, int radius)
        {
            Vector2 location = ToCoordinates(focus);
            int centreRow = Mathf.FloorToInt(location.y / FlightTreeStep);
            // Sample more densely than a tile width so wrapping and latitude-band changes retain the edge tiles.
            for (int dy = -radius; dy <= radius; dy += 6)
            {
                int row = centreRow + dy;
                if (Mathf.Abs(row * FlightTreeStep) >= 89.997f)
                    continue;
                int count = GroveLongitudeCount(row, FlightTreeStep);
                int centreColumn = Mathf.FloorToInt(location.x * count / 360f);
                for (int dx = -radius; dx <= radius; dx += 6)
                {
                    if (dx * dx + dy * dy > radius * radius)
                        continue;
                    int column = WrapGroveColumn(centreColumn + dx, count);
                    desiredFlightGroves.Add(new Vector2Int(column / GroveTileSide,
                        Mathf.FloorToInt(row / (float)GroveTileSide)));
                }
            }
        }

        private static Vector3 TileDirection(Vector2Int key)
        {
            int row = key.y * GroveTileSide + GroveTileSide / 2;
            int count = GroveLongitudeCount(row, FlightTreeStep);
            float column = Mathf.Min(count - .5f, key.x * GroveTileSide + GroveTileSide * .5f);
            return NewEdenOrbitalVisualSlice.Direction(column * 360f / count,
                Mathf.Clamp(row * FlightTreeStep, -89.997f, 89.997f));
        }

        private void BuildFlightGrove(Vector2Int key, Frame current)
        {
            Vector3 direction = TileDirection(key);
            var frame = new Frame(direction, NorthAt(direction));
            var near = new PlanetStart.WoodlandMesh();
            var middle = new PlanetStart.WoodlandMesh();
            var distant = new PlanetStart.WoodlandMesh();
            int firstColumn = key.x * GroveTileSide;
            int firstRow = key.y * GroveTileSide;
            const int farStride = 3;
            const int farSide = (GroveTileSide + farStride - 1) / farStride;
            var occupiedFarCells = new bool[farSide * farSide];
            for (int row = firstRow; row < firstRow + GroveTileSide; row++)
            {
                int count = GroveLongitudeCount(row, FlightTreeStep);
                int endColumn = Mathf.Min(firstColumn + GroveTileSide, count);
                for (int column = firstColumn; column < endColumn; column++)
                {
                    if (!TrySampleGroveTree(row, column, FlightTreeStep, count, out GroveTree tree))
                        continue;
                    Vector3 feet = RenderedSurfacePoint(tree.Direction, frame) - Vector3.up * .016f;
                    near.AerialTree(feet, tree.Size, tree.Broadleaf, new System.Random((int)tree.Seed));
                    middle.AerialTree(feet, tree.Size, tree.Broadleaf, new System.Random((int)tree.Seed), silhouette: true);
                    int farCell = (row - firstRow) / farStride * farSide + (column - firstColumn) / farStride;
                    if (!occupiedFarCells[farCell])
                    {
                        occupiedFarCells[farCell] = true;
                        distant.AerialTree(feet, tree.Size, tree.Broadleaf, new System.Random((int)tree.Seed),
                            silhouette: true, crownSpread: 1.6f);
                    }
                }
            }
            if (near.Count == 0)
            {
                flightGroves.Add(key, new FlightGrove { Frame = frame });
                return;
            }

            EnsureWoodlandMaterial();
            var tile = new GameObject("Flight woodland " + key);
            tile.transform.SetParent(root.transform, false);
            var meshes = new[] { near.Build("Near crowns"), middle.Build("Middle crowns"), distant.Build("Far crowns") };
            var renderers = new Renderer[meshes.Length];
            for (int i = 0; i < meshes.Length; i++)
            {
                Mesh mesh = meshes[i];
                Transform part = CreateMeshObject(mesh.name, mesh);
                part.SetParent(tile.transform, false);
                var renderer = part.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = nearWoodlandMaterial;
                renderers[i] = renderer;
                mesh.UploadMeshData(true);
            }
            var group = tile.AddComponent<LODGroup>();
            group.fadeMode = LODFadeMode.CrossFade;
            ConfigureFlightGroveLods(group);
            group.RecalculateBounds();
            Position(tile.transform, frame, current);
            var grove = new FlightGrove { Frame = frame, Group = group, Meshes = meshes, Renderers = renderers };
            SetGroveVisibility(grove, 0f);
            flightGroves.Add(key, grove);
            FlightWoodlandTileCount++;
        }

        private void SetGroveVisibility(FlightGrove tile, float visibility)
        {
            tile.Visibility = visibility;
            woodlandVisibility.SetFloat(WoodlandVisibility, visibility);
            foreach (Renderer renderer in tile.Renderers)
                renderer.SetPropertyBlock(woodlandVisibility);
        }

        private void ConfigureFlightGroveLods(LODGroup group)
        {
            float detail = flightGroveLodBand switch { 0 => 1f, 1 => 1.38f, _ => 1.8f };
            // AGL and speed move the near and middle transitions inward. The distant ring keeps its coverage.
            group.SetLODs(new[]
            {
                new LOD(Mathf.Min(.96f, .75f * detail), new Renderer[] { group.transform.GetChild(0).GetComponent<MeshRenderer>() })
                    { fadeTransitionWidth = .30f },
                new LOD(.39f * detail, new Renderer[] { group.transform.GetChild(1).GetComponent<MeshRenderer>() })
                    { fadeTransitionWidth = .30f },
                new LOD(.15f, new Renderer[] { group.transform.GetChild(2).GetComponent<MeshRenderer>() })
                    { fadeTransitionWidth = .30f }
            });
        }

        private void RemoveFlightGrove(Vector2Int key)
        {
            var tile = flightGroves[key];
            flightGroves.Remove(key);
            if (tile.Group == null)
                return;
            tile.Group.gameObject.SetActive(false);
            Object.Destroy(tile.Group.gameObject);
            foreach (Mesh mesh in tile.Meshes)
                Object.Destroy(mesh);
            FlightWoodlandTileCount--;
        }

        private void ClearFlightWoodland()
        {
            pendingFlightGroves.Clear();
            desiredFlightGroves.Clear();
            groveChanges.Clear();
            groveChanges.AddRange(flightGroves.Keys);
            foreach (Vector2Int key in groveChanges)
                RemoveFlightGrove(key);
        }

        private void EnsureWoodlandMaterial()
        {
            if (nearWoodlandMaterial != null)
                return;
            nearWoodlandMaterial = new Material(Resources.Load<Shader>("Colony/ValleyFoliage"));
            nearWoodlandMaterial.SetTexture("_BranchAtlas", Resources.Load<Texture2D>("Colony/ValleyBranchAtlas"));
        }

        private readonly struct GroveTree
        {
            internal readonly Vector3 Direction;
            internal readonly uint Seed;
            internal readonly float Size;
            internal readonly float Turn;
            internal readonly bool Broadleaf;
            internal readonly Color Crown;

            internal GroveTree(Vector3 direction, uint seed, float size, float turn, bool broadleaf, Color crown)
            {
                Direction = direction;
                Seed = seed;
                Size = size;
                Turn = turn;
                Broadleaf = broadleaf;
                Crown = crown;
            }
        }

        private static int GroveLongitudeCount(int row, float latitudeStep)
        {
            float band = Mathf.Floor(row * latitudeStep / 6f) * 6f + 3f;
            return Mathf.CeilToInt(360f * Mathf.Max(.12f, Mathf.Cos(band * Mathf.Deg2Rad)) / latitudeStep);
        }

        private static int WrapGroveColumn(int column, int count) => ((column % count) + count) % count;

        private bool TrySampleGroveTree(int row, int column, float latitudeStep, int longitudeCount, out GroveTree tree)
        {
            tree = default;
            int wrapped = WrapGroveColumn(column, longitudeCount);
            uint seed = unchecked((uint)(wrapped * 92837111 ^ row * 689287499));
            float a = RandomCell(seed);
            float b = RandomCell(seed ^ 0x7f4a7c15u);
            float latitude = (row + b) * latitudeStep;
            if (Mathf.Abs(latitude) >= 89.997f)
                return false;

            // Normalize to the same signed longitude before evaluating trigonometric coordinates.
            int signedColumn = wrapped > longitudeCount / 2 ? wrapped - longitudeCount : wrapped;
            float longitude = (signedColumn + a) * (360f / longitudeCount);
            Vector3 direction = NewEdenOrbitalVisualSlice.Direction(longitude, latitude);
            float height = Sample(direction, out var cell, out Vector2 coordinates, out float detail);
            if (height < .012f || InValleyWater(direction) || (!wideWoodland && InDevelopedArea(direction)))
                return false;

            Color climate = NewEdenOrbitalDemOptics.ClimateFor(cell, coordinates.y, coordinates.x);
            float forestChance = WoodlandDensity(direction, coordinates, cell, detail);
            if (ValleyCoordinates(direction, out Vector2 valleyPoint))
            {
                float riparian = Mathf.Abs(valleyPoint.x - RiverEast(valleyPoint.y));
                forestChance *= Mathf.Lerp(.28f, 1f, Mathf.InverseLerp(.27f, 1.1f, riparian));
            }
            if (climate.r < .25f || RandomCell(seed ^ 0x51b2db37u) > forestChance * .86f)
                return false;

            float size = Mathf.Lerp(.085f, .295f, Mathf.Pow(a, .73f));
            Color crown = Color.Lerp(new Color(.08f, .23f, .10f), new Color(.28f, .44f, .15f), b);
            bool broadleaf = climate.r + .24f * b >= .59f + height * .09f;
            tree = new GroveTree(direction, seed, size, a + b, broadleaf, crown);
            return true;
        }
    }
}
