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

        [Min(1f)] public float planetRadius = 100f;
        [Tooltip("Visual-only radial scale. This is not a conversion to real planetary radius.")]
        [Min(0f)] public float verticalScalePerMeter = 0.001f;
        public bool buildOnStart = true;

        private readonly List<Mesh> generatedMeshes = new List<Mesh>();
        private readonly List<Material> generatedMaterials = new List<Material>();
        private NewEdenTerrainGridAsset grid;
        private float southPoleHeight;
        private float northPoleHeight;

        private void Start()
        {
            if (buildOnStart)
                BuildPreview();
        }

        public void BuildPreview()
        {
            grid = Resources.Load<NewEdenTerrainGridAsset>(GridResourcePath);
            if (grid == null)
            {
                Debug.LogError(
                    "[New Eden macro terrain] Missing imported asset: " + GridResourcePath
                    + ". Run Eternal Galaxy > World > Import New Eden 1° terrain grid in the Editor.");
                return;
            }

            if (!grid.IsValid)
            {
                Debug.LogError("[New Eden macro terrain] Imported 1-degree grid has an invalid schema.");
                return;
            }

            if (!ValidateGridData())
                return;

            southPoleHeight = GetPoleHeight(0);
            northPoleHeight = GetPoleHeight(NewEdenTerrainGridAsset.LatitudeCount - 1);

            ClearGeneratedObjects();
            Transform root = new GameObject("Generated 1-degree Macro Terrain").transform;
            root.SetParent(transform, false);

            BuildSurface(root, NewEdenSurfaceType.Ocean, "Ocean bathymetry",
                new Color(0.018f, 0.075f, 0.16f));
            BuildSurface(root, NewEdenSurfaceType.Water, "Inland and coastal water",
                new Color(0.025f, 0.15f, 0.25f));
            BuildSurface(root, NewEdenSurfaceType.Lake, "Lakes",
                new Color(0.08f, 0.34f, 0.39f));
            BuildSurface(root, NewEdenSurfaceType.Land, "Land relief",
                new Color(0.28f, 0.38f, 0.23f));

            Debug.Log(
                "[New Eden macro terrain] Built global 360 x 180 (1-degree) diagnostic surface. "
                + "Land=" + grid.landCellCount + ", water=" + grid.waterCellCount
                + ", lakes=" + grid.lakeCellCount + ", ocean=" + grid.oceanCellCount
                + ". Relief is macro-scale only; no local terrain detail or city sites are inferred.");
        }

        private void BuildSurface(
            Transform parent,
            NewEdenSurfaceType surfaceType,
            string objectName,
            Color color)
        {
            List<int> indices = new List<int>();
            for (int i = 0; i < grid.cells.Length; i++)
                if (grid.cells[i].surfaceType == surfaceType)
                    indices.Add(i);

            if (indices.Count == 0)
                return;

            Material material = CreateMaterial(objectName, color);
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
                Vector2[] uv = new Vector2[vertices.Length];
                int[] triangles = new int[count * 6 - polarCells * 3];

                int vertex = 0;
                int triangle = 0;
                for (int local = 0; local < count; local++)
                {
                    int cellIndex = indices[first + local];
                    int latitudeIndex = cellIndex / NewEdenTerrainGridAsset.LongitudeCount;
                    int longitudeIndex = cellIndex % NewEdenTerrainGridAsset.LongitudeCount;

                    float west = -180f + longitudeIndex;
                    float east = west + 1f;
                    float south = -90f + latitudeIndex;
                    float north = south + 1f;

                    int firstVertex = vertex;
                    bool southPole = latitudeIndex == 0;
                    bool northPole = latitudeIndex == NewEdenTerrainGridAsset.LatitudeCount - 1;

                    AddCorner(vertices, uv, ref vertex, longitudeIndex, latitudeIndex, west, south);
                    AddCorner(vertices, uv, ref vertex, longitudeIndex, latitudeIndex + 1, west, north);
                    if (!northPole)
                        AddCorner(vertices, uv, ref vertex, longitudeIndex + 1, latitudeIndex + 1, east, north);
                    if (!southPole)
                        AddCorner(vertices, uv, ref vertex, longitudeIndex + 1, latitudeIndex, east, south);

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

                Mesh mesh = new Mesh();
                mesh.name = objectName + " " + (chunk + 1);
                mesh.indexFormat = IndexFormat.UInt16;
                mesh.vertices = vertices;
                mesh.uv = uv;
                mesh.triangles = triangles;
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                generatedMeshes.Add(mesh);

                GameObject surface = new GameObject(mesh.name);
                surface.transform.SetParent(parent, false);
                MeshFilter filter = surface.AddComponent<MeshFilter>();
                filter.sharedMesh = mesh;
                MeshRenderer renderer = surface.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
            }
        }

        private void AddCorner(
            Vector3[] vertices,
            Vector2[] uv,
            ref int vertex,
            int gridVertexX,
            int gridVertexY,
            float longitude,
            float latitude)
        {
            if (gridVertexY == 0)
                vertices[vertex] = Vector3.down * (planetRadius + southPoleHeight * verticalScalePerMeter);
            else if (gridVertexY == NewEdenTerrainGridAsset.LatitudeCount)
                vertices[vertex] = Vector3.up * (planetRadius + northPoleHeight * verticalScalePerMeter);
            else
            {
                float heightMeters = GetSharedVertexHeight(gridVertexX, gridVertexY);
                float radius = planetRadius + heightMeters * verticalScalePerMeter;
                float latRadians = latitude * Mathf.Deg2Rad;
                // Keep both UVs, but evaluate the antimeridian with the same angle.
                float lonRadians = (gridVertexX == NewEdenTerrainGridAsset.LongitudeCount ? -180f : longitude)
                    * Mathf.Deg2Rad;
                float cosLat = Mathf.Cos(latRadians);

                vertices[vertex] = new Vector3(
                    cosLat * Mathf.Cos(lonRadians),
                    Mathf.Sin(latRadians),
                    cosLat * Mathf.Sin(lonRadians)) * radius;
            }
            uv[vertex] = new Vector2(
                (longitude + 180f) / 360f,
                (latitude + 90f) / 180f);
            vertex++;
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
