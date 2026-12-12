using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace EternalGalaxy.World.Topology
{
    /// <summary>
    /// Global 1-degree macro-relief preview driven only by the imported DEM/hydrology asset.
    /// This deliberately does not consume the unapproved 0.5-degree land/water candidate mask.
    /// It is a diagnostic visualization, not a gameplay terrain or a geodetic planet model.
    /// </summary>
    public sealed class NewEdenPlanetMacroTerrainPreview : MonoBehaviour
    {
        private const string GridResourcePath = "World/NewEdenTerrainGrid_1deg_0_1";
        private const int MaxCellsPerMesh = 16000;
        private const int Columns = NewEdenTerrainGridAsset.LongitudeCount;
        private const int Rows = NewEdenTerrainGridAsset.LatitudeCount;
        private const float PolarCapDegrees = 16f;
        private const float PolarBlendDegrees = 28f;

        [Min(1f)] public float planetRadius = 100f;
        [Tooltip("Visual-only radial scale. This is not a conversion to real planetary radius.")]
        [Min(0f)] public float verticalScalePerMeter = 0.001f;
        public bool buildOnStart = true;

        private readonly List<Mesh> generatedMeshes = new List<Mesh>();
        private readonly List<Material> generatedMaterials = new List<Material>();
        private NewEdenTerrainGridAsset grid;

        public NewEdenTerrainGridAsset ImportedGrid => grid;

        private void Start()
        {
            if (buildOnStart)
                BuildPreview();
        }

        public void BuildPreview() => BuildPreview(null);

        public bool BuildPreview(Func<NewEdenSurfaceType, Material> surfaceMaterial) =>
            BuildPreview(surfaceMaterial, null);

        internal bool BuildPreview(Func<NewEdenSurfaceType, Material> surfaceMaterial, RectInt? excludedCells,
            Action<Vector3[], Vector3[]> captureWindow = null)
        {
            if (!TryLoadGrid())
                return false;

            return BuildLoadedPreview(surfaceMaterial, excludedCells, captureWindow);
        }

        private bool TryLoadGrid()
        {
            grid = Resources.Load<NewEdenTerrainGridAsset>(GridResourcePath);
            if (grid == null)
            {
                Debug.LogError(
                    "[New Eden macro terrain] Missing imported asset: " + GridResourcePath
                    + ". Run Eternal Galaxy > World > Import New Eden 1° terrain grid in the Editor.");
                return false;
            }

            if (!grid.IsValid)
            {
                Debug.LogError("[New Eden macro terrain] Imported 1-degree grid has an invalid schema.");
                return false;
            }

            return ValidateGridData();
        }

        internal void CaptureWindow(RectInt cells, Action<Vector3[], Vector3[]> capture)
        {
            if (!TryLoadGrid())
                throw new InvalidOperationException("Cannot sample the macro terrain.");
            CaptureWindow(cells, BuildSharedSurface(), capture);
        }

        private static void CaptureWindow(RectInt cells,
            (Vector3[] positions, Vector3[] normals) shared, Action<Vector3[], Vector3[]> capture)
        {
            var positions = new Vector3[(cells.width + 1) * (cells.height + 1)];
            var normals = new Vector3[positions.Length];
            int next = 0;
            for (int y = cells.yMin; y <= cells.yMax; y++)
                for (int x = cells.xMin; x <= cells.xMax; x++)
                {
                    int index = SharedVertexIndex(x, y);
                    positions[next] = shared.positions[index];
                    normals[next++] = shared.normals[index];
                }
            capture(positions, normals);
        }

        private bool BuildLoadedPreview(Func<NewEdenSurfaceType, Material> surfaceMaterial, RectInt? excludedCells,
            Action<Vector3[], Vector3[]> captureWindow)
        {
            var surface = BuildSharedSurface();
            if (excludedCells.HasValue && captureWindow != null)
                CaptureWindow(excludedCells.Value, surface, captureWindow);

            ClearGeneratedObjects();
            Transform root = new GameObject("Generated 1-degree Macro Terrain").transform;
            root.SetParent(transform, false);

            BuildSurface(root, surface, NewEdenSurfaceType.Ocean, "Ocean bathymetry",
                new Color(0.018f, 0.075f, 0.16f), surfaceMaterial, excludedCells);
            BuildSurface(root, surface, NewEdenSurfaceType.Water, "Inland and coastal water",
                new Color(0.025f, 0.15f, 0.25f), surfaceMaterial, excludedCells);
            BuildSurface(root, surface, NewEdenSurfaceType.Lake, "Lakes",
                new Color(0.08f, 0.34f, 0.39f), surfaceMaterial, excludedCells);
            BuildSurface(root, surface, NewEdenSurfaceType.Land, "Land relief",
                new Color(0.28f, 0.38f, 0.23f), surfaceMaterial, excludedCells);

            Debug.Log(
                "[New Eden macro terrain] Built global 360 x 180 (1-degree) diagnostic surface. "
                + "Land=" + grid.landCellCount + ", water=" + grid.waterCellCount
                + ", lakes=" + grid.lakeCellCount + ", ocean=" + grid.oceanCellCount
                + ". Relief is macro-scale only; no local terrain detail or city sites are inferred.");
            return generatedMeshes.Count > 0;
        }

        private void BuildSurface(
            Transform parent,
            (Vector3[] positions, Vector3[] normals) shared,
            NewEdenSurfaceType surfaceType,
            string objectName,
            Color color, Func<NewEdenSurfaceType, Material> surfaceMaterial, RectInt? excludedCells)
        {
            List<int> indices = new List<int>();
            for (int i = 0; i < grid.cells.Length; i++)
                if (grid.cells[i].surfaceType == surfaceType
                    && (!excludedCells.HasValue || !excludedCells.Value.Contains(new Vector2Int(i % Columns, i / Columns))))
                    indices.Add(i);

            if (indices.Count == 0)
                return;

            Material material = surfaceMaterial == null ? CreateMaterial(objectName, color) : surfaceMaterial(surfaceType);
            if (material == null)
                return;
            int chunkCount = Mathf.CeilToInt(indices.Count / (float)MaxCellsPerMesh);

            for (int chunk = 0; chunk < chunkCount; chunk++)
            {
                int first = chunk * MaxCellsPerMesh;
                int count = Mathf.Min(MaxCellsPerMesh, indices.Count - first);
                int polarCells = 0;
                for (int local = 0; local < count; local++)
                {
                    int row = indices[first + local] / NewEdenTerrainGridAsset.LongitudeCount;
                    if (row == 0 || row == NewEdenTerrainGridAsset.LatitudeCount - 1)
                        polarCells++;
                }

                Vector3[] vertices = new Vector3[count * 4 - polarCells];
                Vector3[] normals = new Vector3[vertices.Length];
                Vector2[] uv = new Vector2[vertices.Length];
                int[] triangles = new int[count * 6 - polarCells * 3];
                Vector2[] opticalData = surfaceMaterial != null && !excludedCells.HasValue && surfaceType != NewEdenSurfaceType.Land
                    ? new Vector2[vertices.Length] : null;

                float maximumLift = 0f;
                int vertex = 0;
                int triangle = 0;
                for (int local = 0; local < count; local++)
                {
                    int cellIndex = indices[first + local];
                    int latitudeIndex = cellIndex / NewEdenTerrainGridAsset.LongitudeCount;
                    int longitudeIndex = cellIndex % NewEdenTerrainGridAsset.LongitudeCount;

                    int firstVertex = vertex;
                    bool southPole = latitudeIndex == 0;
                    bool northPole = latitudeIndex == Rows - 1;

                    AddCorner(longitudeIndex, latitudeIndex);
                    AddCorner(longitudeIndex, latitudeIndex + 1);
                    if (!northPole)
                        AddCorner(longitudeIndex + 1, latitudeIndex + 1);
                    if (!southPole)
                        AddCorner(longitudeIndex + 1, latitudeIndex);
                    // Each polar tile is one triangle sharing the same point at the pole.
                    triangles[triangle++] = firstVertex;
                    triangles[triangle++] = firstVertex + 1;
                    triangles[triangle++] = firstVertex + 2;
                    if (!southPole && !northPole)
                    {
                        triangles[triangle++] = firstVertex;
                        triangles[triangle++] = firstVertex + 2;
                        triangles[triangle++] = firstVertex + 3;
                    }
                }

                void AddCorner(int x, int y)
                {
                    int corner = SharedVertexIndex(x, y);
                    vertices[vertex] = shared.positions[corner];
                    normals[vertex] = shared.normals[corner];
                    uv[vertex] = new Vector2((float)x / Columns, (float)y / Rows);
                    if (opticalData != null)
                    {
                        float lift = GetWaterLift(x, y, surfaceType, vertices[vertex].magnitude);
                        opticalData[vertex] = new Vector2(lift, 0f);
                        maximumLift = Mathf.Max(maximumLift, lift);
                    }
                    vertex++;
                }

                Mesh mesh = new Mesh();
                mesh.name = objectName + " " + (chunk + 1);
                mesh.indexFormat = IndexFormat.UInt16;
                mesh.vertices = vertices;
                mesh.uv = uv;
                if (opticalData != null)
                    mesh.uv2 = opticalData;
                mesh.triangles = triangles;
                mesh.normals = normals;
                mesh.RecalculateBounds();
                if (opticalData != null)
                {
                    Bounds bounds = mesh.bounds;
                    bounds.Expand(2f * maximumLift);
                    mesh.bounds = bounds;
                }
                generatedMeshes.Add(mesh);

                GameObject surface = new GameObject(mesh.name);
                surface.transform.SetParent(parent, false);
                MeshFilter filter = surface.AddComponent<MeshFilter>();
                filter.sharedMesh = mesh;
                MeshRenderer renderer = surface.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
            }
        }

        private static int SharedVertexIndex(int x, int y)
        {
            // One vertex per pole and one position/normal on both sides of the ±180° seam.
            return y * Columns + (y == 0 || y == Rows ? 0 : x % Columns);
        }

        private (Vector3[] positions, Vector3[] normals) BuildSharedSurface()
        {
            var positions = new Vector3[Rows * Columns + 1];
            var normals = new Vector3[positions.Length];
            positions[0] = Vector3.down * (planetRadius + GetPoleHeight(0) * verticalScalePerMeter);
            positions[Rows * Columns] = Vector3.up * (planetRadius + GetPoleHeight(Rows - 1) * verticalScalePerMeter);
            for (int y = 1; y < Rows; y++)
            {
                float latitude = (y - 90f) * Mathf.Deg2Rad;
                float cosLatitude = Mathf.Cos(latitude);
                float sinLatitude = Mathf.Sin(latitude);
                for (int x = 0; x < Columns; x++)
                {
                    float longitude = (x - 180f) * Mathf.Deg2Rad;
                    float radius = planetRadius + GetSharedVertexHeight(x, y) * verticalScalePerMeter;
                    positions[SharedVertexIndex(x, y)] = new Vector3(
                        cosLatitude * Mathf.Cos(longitude),
                        sinLatitude,
                        cosLatitude * Mathf.Sin(longitude)) * radius;
                }
            }

            // Accumulate area-weighted normals from all incident faces before splitting by material.
            for (int y = 0; y < Rows; y++)
                for (int x = 0; x < Columns; x++)
                {
                    int southWest = SharedVertexIndex(x, y);
                    int northWest = SharedVertexIndex(x, y + 1);
                    int northEast = SharedVertexIndex(x + 1, y + 1);
                    int southEast = SharedVertexIndex(x + 1, y);
                    if (y != Rows - 1)
                        Accumulate(southWest, northWest, northEast);
                    if (y != 0)
                        Accumulate(southWest, northEast, southEast);
                }

            normals[0] = Vector3.down;
            normals[Rows * Columns] = Vector3.up;
            for (int y = 1; y < Rows; y++)
            {
                float distanceFromPole = Mathf.Min(y, Rows - y);
                float reliefWeight = Mathf.SmoothStep(0f, 1f,
                    Mathf.InverseLerp(PolarCapDegrees, PolarBlendDegrees, distanceFromPole));
                for (int x = 0; x < Columns; x++)
                {
                    int i = SharedVertexIndex(x, y);
                    // Meridians converge at the pole. Fade sampled slopes into a radial normal
                    // so longitudinal DEM steps do not become lighting spikes at the apex.
                    normals[i] = Vector3.Lerp(positions[i].normalized, normals[i].normalized, reliefWeight).normalized;
                }
            }

            return (positions, normals);

            void Accumulate(int a, int b, int c)
            {
                Vector3 weighted = Vector3.Cross(positions[b] - positions[a], positions[c] - positions[a]);
                normals[a] += weighted;
                normals[b] += weighted;
                normals[c] += weighted;
            }
        }
        // Adjacent cells share the same corner height, avoiding cracks between macro tiles.
        // This averages source cell centres only; it does not create additional terrain detail.
        private float GetSharedVertexHeight(int vertexX, int vertexY)
        {
            int left = (vertexX - 1 + NewEdenTerrainGridAsset.LongitudeCount)
                % NewEdenTerrainGridAsset.LongitudeCount;
            int right = vertexX % NewEdenTerrainGridAsset.LongitudeCount;
            int south = Mathf.Clamp(vertexY - 1, 0, NewEdenTerrainGridAsset.LatitudeCount - 1);
            int north = Mathf.Clamp(vertexY, 0, NewEdenTerrainGridAsset.LatitudeCount - 1);

            float total = GetCellHeight(left, south) + GetCellHeight(right, south)
                + GetCellHeight(left, north) + GetCellHeight(right, north);
            return total * 0.25f;
        }

        // Lift the optical water surface in open water only. At a land or lake-level
        // boundary, both materials retain the original shared geometric corner.
        private float GetWaterLift(int x, int y, NewEdenSurfaceType type, float bedRadius)
        {
            bool lake = type == NewEdenSurfaceType.Lake;
            float level = lake ? grid.GetCell(x % Columns, Mathf.Min(y, Rows - 1)).surfaceElevationMeters : 0f;
            int south = Mathf.Max(0, y - 1);
            int north = Mathf.Min(y, Rows - 1);
            if (y == 0 || y == Rows)
            {
                for (int longitude = 0; longitude < Columns; longitude++)
                    if (!SameWaterLevel(grid.GetCell(longitude, south)))
                        return 0f;
            }
            else
            {
                int east = x % Columns;
                int west = (east + Columns - 1) % Columns;
                if (!SameWaterLevel(grid.GetCell(west, south)) || !SameWaterLevel(grid.GetCell(east, south))
                    || !SameWaterLevel(grid.GetCell(west, north)) || !SameWaterLevel(grid.GetCell(east, north)))
                    return 0f;
            }

            return Mathf.Max(0f, planetRadius + level * verticalScalePerMeter - bedRadius);

            bool SameWaterLevel(NewEdenTerrainCell cell) => lake
                ? cell.surfaceType == NewEdenSurfaceType.Lake && cell.surfaceElevationMeters == level
                : cell.surfaceType == NewEdenSurfaceType.Ocean || cell.surfaceType == NewEdenSurfaceType.Water;
        }

        private float GetPoleHeight(int adjacentRow)
        {
            float sum = 0f;
            for (int longitude = 0; longitude < NewEdenTerrainGridAsset.LongitudeCount; longitude++)
                sum += GetCellHeight(longitude, adjacentRow);
            return sum / NewEdenTerrainGridAsset.LongitudeCount;
        }

        private float GetCellHeight(int longitudeIndex, int latitudeIndex)
        {
            NewEdenTerrainCell cell = grid.GetCell(longitudeIndex, latitudeIndex);
            if (cell.surfaceType == NewEdenSurfaceType.Ocean
                || cell.surfaceType == NewEdenSurfaceType.Water)
                return -Mathf.Max(0f, cell.bathymetryDepthMeters);

            return cell.surfaceElevationMeters;
        }

        private bool ValidateGridData()
        {
            int land = 0;
            int water = 0;
            int lakes = 0;
            int ocean = 0;

            for (int i = 0; i < grid.cells.Length; i++)
            {
                NewEdenTerrainCell cell = grid.cells[i];
                if (float.IsNaN(cell.surfaceElevationMeters)
                    || float.IsInfinity(cell.surfaceElevationMeters)
                    || float.IsNaN(cell.bathymetryDepthMeters)
                    || float.IsInfinity(cell.bathymetryDepthMeters)
                    || cell.bathymetryDepthMeters < 0f)
                {
                    Debug.LogError("[New Eden macro terrain] Invalid elevation/depth value at cell " + i + ".");
                    return false;
                }

                switch (cell.surfaceType)
                {
                    case NewEdenSurfaceType.Land: land++; break;
                    case NewEdenSurfaceType.Water: water++; break;
                    case NewEdenSurfaceType.Lake: lakes++; break;
                    case NewEdenSurfaceType.Ocean: ocean++; break;
                    default:
                        Debug.LogError("[New Eden macro terrain] Unknown surface type at cell " + i + ".");
                        return false;
                }
            }

            if (land != grid.landCellCount || water != grid.waterCellCount
                || lakes != grid.lakeCellCount || ocean != grid.oceanCellCount
                || land + water + lakes + ocean != NewEdenTerrainGridAsset.ExpectedCellCount)
            {
                Debug.LogError(
                    "[New Eden macro terrain] Cell classification counters do not match the grid data. "
                    + "Preview was not built.");
                return false;
            }

            return true;
        }

        private Material CreateMaterial(string materialName, Color color)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
                shader = Shader.Find("Standard");
            if (shader == null)
                shader = Shader.Find("Unlit/Color");
            if (shader == null)
            {
                Debug.LogError("[New Eden macro terrain] No supported shader was found.");
                return null;
            }

            Material material = new Material(shader);
            material.name = "New Eden Macro " + materialName;
            material.color = color;
            generatedMaterials.Add(material);
            return material;
        }

        private void ClearGeneratedObjects()
        {
            for (int i = 0; i < generatedMeshes.Count; i++)
            {
                if (generatedMeshes[i] != null)
                    Destroy(generatedMeshes[i]);
            }
            generatedMeshes.Clear();

            for (int i = 0; i < generatedMaterials.Count; i++)
            {
                if (generatedMaterials[i] != null)
                    Destroy(generatedMaterials[i]);
            }
            generatedMaterials.Clear();

            Transform previous = transform.Find("Generated 1-degree Macro Terrain");
            if (previous != null)
                Destroy(previous.gameObject);
        }

        private void OnDestroy()
        {
            ClearGeneratedObjects();
        }
    }
}
