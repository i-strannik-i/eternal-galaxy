using System.Collections.Generic;
using EternalGalaxy.World.Topology;
using UnityEngine;

namespace EternalGalaxy.World.Topology
{
    public sealed class NewEdenPlanetTopologyPreview : MonoBehaviour
    {
        private const int MaxCellsPerMesh = 16000;

        public NewEdenTerrainGridAsset gridAsset;
        [Min(1f)] public float planetRadius = 100f;
        public bool buildOnStart = true;

        private readonly List<Mesh> generatedMeshes = new List<Mesh>();
        private readonly List<Material> generatedMaterials = new List<Material>();

        private void Start()
        {
            if (buildOnStart)
                BuildPreview();
        }

        public void BuildPreview()
        {
            if (gridAsset == null)
                gridAsset = Resources.Load<NewEdenTerrainGridAsset>(
                    "World/NewEdenTerrainGrid_1deg_0_1");

            if (gridAsset == null || !gridAsset.IsValid)
            {
                Debug.LogError(
                    "[New Eden topology] Terrain grid asset is missing or invalid. "
                    + "Run the Unity menu: Eternal Galaxy/World/Import New Eden 1° terrain grid.");
                return;
            }

            EnsurePreviewCamera();
            EnsurePreviewLight();
            ClearGeneratedSurface();

            Transform surfaceRoot = new GameObject("Generated Planet Surface").transform;
            surfaceRoot.SetParent(transform, false);

            CreateSurface(surfaceRoot, NewEdenSurfaceType.Ocean, "Ocean",
                new Color(0.018f, 0.075f, 0.16f));
            CreateSurface(surfaceRoot, NewEdenSurfaceType.Water, "Inland Water",
                new Color(0.035f, 0.22f, 0.30f));
            CreateSurface(surfaceRoot, NewEdenSurfaceType.Lake, "Lakes",
                new Color(0.08f, 0.34f, 0.39f));
            CreateSurface(surfaceRoot, NewEdenSurfaceType.Land, "Land",
                new Color(0.20f, 0.34f, 0.20f));

            Debug.Log(
                "[New Eden topology] Global 1-degree topology preview built. "
                + "This is a coarse land/water blockout; no local relief or coastline detail is inferred.");
        }

        private void CreateSurface(
            Transform parent,
            NewEdenSurfaceType surfaceType,
            string objectName,
            Color color)
        {
            List<int> cellIndices = new List<int>();
            NewEdenTerrainCell[] cells = gridAsset.cells;

            for (int i = 0; i < cells.Length; i++)
                if (cells[i].surfaceType == surfaceType)
                    cellIndices.Add(i);

            if (cellIndices.Count == 0)
                return;

            Material material = CreateMaterial(objectName, color);
            int chunkCount = Mathf.CeilToInt(cellIndices.Count / (float)MaxCellsPerMesh);

            for (int chunkIndex = 0; chunkIndex < chunkCount; chunkIndex++)
            {
                int firstCell = chunkIndex * MaxCellsPerMesh;
                int cellsInChunk = Mathf.Min(MaxCellsPerMesh, cellIndices.Count - firstCell);

                Vector3[] vertices = new Vector3[cellsInChunk * 4];
                Vector3[] normals = new Vector3[cellsInChunk * 4];
                Vector2[] uv = new Vector2[cellsInChunk * 4];
                int[] triangles = new int[cellsInChunk * 6];

                int vertex = 0;
                int triangle = 0;

                for (int localCell = 0; localCell < cellsInChunk; localCell++)
                {
                    int gridIndex = cellIndices[firstCell + localCell];
                    int latitudeIndex = gridIndex / NewEdenTerrainGridAsset.LongitudeCount;
                    int longitudeIndex = gridIndex % NewEdenTerrainGridAsset.LongitudeCount;

                    float latitude = NewEdenTerrainGridAsset.GetLatitudeCenter(latitudeIndex);
                    float longitude = NewEdenTerrainGridAsset.GetLongitudeCenter(longitudeIndex);
                    float west = longitude - 0.5f;
                    float east = longitude + 0.5f;
                    float south = Mathf.Max(-90f, latitude - 0.5f);
                    float north = Mathf.Min(90f, latitude + 0.5f);

                    AddVertex(vertices, normals, uv, vertex++, west, south);
                    AddVertex(vertices, normals, uv, vertex++, west, north);
                    AddVertex(vertices, normals, uv, vertex++, east, north);
                    AddVertex(vertices, normals, uv, vertex++, east, south);

                    // Counter-clockwise winding when viewed from outside the sphere.
                    triangles[triangle++] = vertex - 4;
                    triangles[triangle++] = vertex - 3;
                    triangles[triangle++] = vertex - 2;
                    triangles[triangle++] = vertex - 4;
                    triangles[triangle++] = vertex - 2;
                    triangles[triangle++] = vertex - 1;
                }

                Mesh mesh = new Mesh();
                mesh.name = "New Eden " + objectName + " topology chunk " + (chunkIndex + 1);
                // Each chunk stays below 65,535 vertices and uses the mobile-compatible 16-bit index format.
                mesh.vertices = vertices;
                mesh.normals = normals;
                mesh.uv = uv;
                mesh.triangles = triangles;
                mesh.RecalculateBounds();
                generatedMeshes.Add(mesh);

                GameObject surfaceObject = new GameObject(
                    objectName + " " + (chunkIndex + 1).ToString("00"));
                surfaceObject.transform.SetParent(parent, false);
                MeshFilter filter = surfaceObject.AddComponent<MeshFilter>();
                MeshRenderer renderer = surfaceObject.AddComponent<MeshRenderer>();
                filter.sharedMesh = mesh;
                renderer.sharedMaterial = material;
            }
        }

        private void AddVertex(
            Vector3[] vertices,
            Vector3[] normals,
            Vector2[] uv,
            int index,
            float longitude,
            float latitude)
        {
            float lonRadians = longitude * Mathf.Deg2Rad;
            float latRadians = latitude * Mathf.Deg2Rad;
            float cosLatitude = Mathf.Cos(latRadians);

            Vector3 direction = new Vector3(
                cosLatitude * Mathf.Cos(lonRadians),
                Mathf.Sin(latRadians),
                cosLatitude * Mathf.Sin(lonRadians)).normalized;

            // Constant radius is intentional: this first pass validates topology only.
            // The 1-degree DEM is retained as data and is not interpolated into false local detail.
            vertices[index] = direction * planetRadius;
            normals[index] = direction;
            uv[index] = new Vector2(
                (longitude + 180f) / 360f,
                (latitude + 90f) / 180f);
        }

        private Material CreateMaterial(string materialName, Color color)
        {
            Shader shader = Shader.Find("Standard");
            if (shader == null)
                shader = Shader.Find("Unlit/Color");

            if (shader == null)
            {
                Debug.LogError("[New Eden topology] No supported built-in shader was found.");
                return null;
            }

            Material material = new Material(shader);
            material.name = "New Eden " + materialName + " preview material";
            material.color = color;
            generatedMaterials.Add(material);
            return material;
        }

        private void EnsurePreviewCamera()
        {
            if (Camera.main != null)
                return;

            GameObject cameraObject = new GameObject("Topology Preview Camera");
            cameraObject.tag = "MainCamera";
            Camera camera = cameraObject.AddComponent<Camera>();
            cameraObject.transform.position = new Vector3(0f, 0f, -planetRadius * 3.2f);
            cameraObject.transform.rotation = Quaternion.identity;
            camera.fieldOfView = 38f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = planetRadius * 10f;
            camera.clearFlags = CameraClearFlags.Skybox;
        }

        private void EnsurePreviewLight()
        {
            if (FindObjectOfType<Light>() != null)
                return;

            GameObject lightObject = new GameObject("Topology Preview Sun");
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.15f;
            lightObject.transform.rotation = Quaternion.Euler(28f, -32f, 0f);
        }

        private void ClearGeneratedSurface()
        {
            Transform existing = transform.Find("Generated Planet Surface");
            if (existing != null)
            {
                if (Application.isPlaying)
                    Destroy(existing.gameObject);
                else
                    DestroyImmediate(existing.gameObject);
            }

            for (int i = 0; i < generatedMeshes.Count; i++)
            {
                if (generatedMeshes[i] == null)
                    continue;
                if (Application.isPlaying)
                    Destroy(generatedMeshes[i]);
                else
                    DestroyImmediate(generatedMeshes[i]);
            }
            generatedMeshes.Clear();

            for (int i = 0; i < generatedMaterials.Count; i++)
            {
                if (generatedMaterials[i] == null)
                    continue;
                if (Application.isPlaying)
                    Destroy(generatedMaterials[i]);
                else
                    DestroyImmediate(generatedMaterials[i]);
            }
            generatedMaterials.Clear();
        }

        private void OnDestroy()
        {
            if (!Application.isPlaying)
                return;

            for (int i = 0; i < generatedMeshes.Count; i++)
                if (generatedMeshes[i] != null)
                    Destroy(generatedMeshes[i]);
            for (int i = 0; i < generatedMaterials.Count; i++)
                if (generatedMaterials[i] != null)
                    Destroy(generatedMaterials[i]);
        }
    }
}
