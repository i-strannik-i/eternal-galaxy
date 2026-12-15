using System;
using System.Collections.Generic;
using EternalGalaxy.World.Cities;
using EternalGalaxy.World.Topology;
using UnityEngine;
using Object = UnityEngine.Object;

namespace EternalGalaxy.World.Orbital
{
    internal sealed class NewEdenRegionalView : IDisposable
    {
        private const int RegionalLayer = 30;
        private const float ViewHeight = 1.53f;
        private static readonly Vector3 Sun = new Vector3(-0.54f, 0.62f, -0.57f).normalized;
        private readonly GameObject root;
        private readonly List<Mesh> meshes = new();
        private readonly List<Material> materials = new();
        private readonly NewEdenRegionalTerrain terrain;
        private readonly bool small;
        private float angle = -26f;
        private bool broadView;

        internal Camera Camera { get; }
        internal int BuildingCount { get; }

        internal NewEdenRegionalView(Transform owner, Camera orbitCamera, Shader shader, Texture2D texture,
            NewEdenTerrainGridAsset grid, CityDefinition site, NewEdenTerrainCell cell)
        {
            terrain = new NewEdenRegionalTerrain(grid, site, cell);
            small = site.kind != SettlementKind.City;
            root = new GameObject("Regional landscape " + site.id) { layer = RegionalLayer };
            root.transform.SetParent(owner, false);

            var mapMaterial = CreateMaterial(shader, "Climate and ground", 0);
            if (texture != null)
            {
                mapMaterial.SetTexture("_SurfaceAtlas", texture);
                mapMaterial.SetFloat("_UseAtlas", 1f);
            }
            Show("Terrain", CreateTerrain(), mapMaterial);

            if (terrain.HasChannel || terrain.HasWetland)
                Show("Regional hydrography", CreateWater(), CreateMaterial(shader, "River and wetland", 2));

            var settlement = new NewEdenRegionalStructures(terrain, site);
            Show("Settlement", settlement.Build(site, Sun), CreateMaterial(shader, "Buildings and roads", 1));
            BuildingCount = settlement.BuildingCount;

            var cameraObject = new GameObject("Regional survey camera");
            cameraObject.transform.SetParent(root.transform, false);
            Camera = cameraObject.AddComponent<Camera>();
            Camera.targetDisplay = orbitCamera.targetDisplay;
            Camera.clearFlags = CameraClearFlags.SolidColor;
            Camera.backgroundColor = new Color(0.52f, 0.65f, 0.75f);
            Camera.cullingMask = 1 << RegionalLayer;
            Camera.depth = orbitCamera.depth;
            Camera.nearClipPlane = 0.018f;
            Camera.farClipPlane = 47f;
            Camera.fieldOfView = 47f;
            Camera.allowHDR = false;
            Aim();
        }

        internal void ToggleScale()
        {
            broadView = !broadView;
            Aim();
        }

        internal bool IsBroad => broadView;

        internal void Rotate(float change)
        {
            angle += change;
            Aim();
        }

        private void Aim()
        {
            float scale = broadView ? 3.2f : small ? 0.53f : 1.15f;
            Vector2 site = terrain.RiverAcross * terrain.BankOffset;
            Vector3 target = root.transform.TransformPoint(new Vector3(site.x, terrain.CentreElevation, site.y));
            Vector3 offset = Quaternion.Euler(0, angle, 0) * new Vector3(0, ViewHeight, broadView ? -1.62f : -1.11f) * scale;
            Camera.transform.SetPositionAndRotation(target + offset, Quaternion.LookRotation(-offset));
        }

        private Mesh CreateTerrain()
        {
            const int steps = NewEdenRegionalTerrain.Steps;
            const int stride = steps + 1;
            var vertices = new Vector3[stride * stride];
            var colours = new Color[vertices.Length];
            var triangles = new int[steps * steps * 6];
            int face = 0;
            for (int z = 0; z <= steps; z++)
            for (int x = 0; x <= steps; x++)
            {
                int i = z * stride + x;
                float px = Axis(x);
                float pz = Axis(z);
                float y = terrain.Height(px, pz);
                vertices[i] = new Vector3(px, y, pz);
                float slope = (Mathf.Abs(terrain.Height(px + 0.042f, pz) - y)
                    + Mathf.Abs(terrain.Height(px, pz + 0.042f) - y)) / 0.084f;
                colours[i] = terrain.Cover(px, pz, y, slope);
                if (x != steps && z != steps)
                {
                    triangles[face++] = i;
                    triangles[face++] = i + stride;
                    triangles[face++] = i + 1;
                    triangles[face++] = i + 1;
                    triangles[face++] = i + stride;
                    triangles[face++] = i + stride + 1;
                }
            }

            var mesh = new Mesh { name = "Regional DEM and visual detail", vertices = vertices,
                colors = colours, triangles = triangles };
            mesh.RecalculateNormals();
            return mesh;
        }

        private static float Axis(int i)
        {
            float t = i * (2f / NewEdenRegionalTerrain.Steps) - 1f;
            return NewEdenRegionalTerrain.HalfWidth * t * (0.25f + 0.75f * t * t);
        }

        private Mesh CreateWater()
        {
            if (terrain.HasWetland)
            {
                const float yOffset = -0.051f;
                float level = terrain.CentreElevation + yOffset;
                return new Mesh
                {
                    name = "Proposed wetland water level",
                    vertices = new[] { new Vector3(-0.4f, level, -1.9f), new Vector3(-0.4f, level, 1.3f),
                        new Vector3(1.9f, level, 1.3f), new Vector3(1.9f, level, -1.9f) },
                    triangles = new[] { 0, 1, 2, 0, 2, 3 },
                    colors = new[] { Color.black, Color.black, Color.black, Color.black },
                    normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up }
                };
            }

            const int segments = 720;
            float limit = NewEdenRegionalTerrain.HalfWidth * 1.42f;
            var vertices = new Vector3[(segments + 1) * 2];
            var normals = new Vector3[vertices.Length];
            var colours = new Color[vertices.Length];
            var triangles = new int[segments * 6];
            for (int i = 0; i <= segments; i++)
            {
                float distance = Mathf.Lerp(-limit, limit, i / (float)segments);
                Vector2 centre = terrain.RiverAlong * distance + terrain.RiverAcross * terrain.Curve(distance);
                Vector2 across = terrain.RiverAcross * terrain.WaterHalfWidth;
                float y = terrain.WaterLevel(centre.x, centre.y);
                vertices[i * 2] = new Vector3(centre.x - across.x, y, centre.y - across.y);
                vertices[i * 2 + 1] = new Vector3(centre.x + across.x, y, centre.y + across.y);
                normals[i * 2] = normals[i * 2 + 1] = Vector3.up;
                colours[i * 2] = new Color(0, 1, 0, 1);
                colours[i * 2 + 1] = new Color(1, 1, 0, 1);
                if (i < segments)
                {
                    int start = i * 2;
                    int face = i * 6;
                    triangles[face] = start;
                    triangles[face + 1] = start + 2;
                    triangles[face + 2] = start + 1;
                    triangles[face + 3] = start + 1;
                    triangles[face + 4] = start + 2;
                    triangles[face + 5] = start + 3;
                }
            }
            return new Mesh { name = "Regional river preview", vertices = vertices, triangles = triangles, normals = normals, colors = colours };
        }

        private Material CreateMaterial(Shader shader, string name, float mode)
        {
            var material = new Material(shader) { name = name };
            material.SetFloat("_Mode", mode);
            material.SetVector("_SunDirection", Sun);
            materials.Add(material);
            return material;
        }

        private void Show(string name, Mesh mesh, Material material)
        {
            var visual = new GameObject(name) { layer = RegionalLayer };
            visual.transform.SetParent(root.transform, false);
            visual.AddComponent<MeshFilter>().sharedMesh = mesh;
            visual.AddComponent<MeshRenderer>().sharedMaterial = material;
            meshes.Add(mesh);
        }

        public void Dispose()
        {
            Camera.enabled = false;
            Object.Destroy(root);
            foreach (Mesh mesh in meshes)
                Object.Destroy(mesh);
            foreach (Material material in materials)
                Object.Destroy(material);
        }
    }
}
