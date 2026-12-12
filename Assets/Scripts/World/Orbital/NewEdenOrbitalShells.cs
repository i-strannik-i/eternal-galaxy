using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace EternalGalaxy.World.Orbital
{
    internal sealed class NewEdenOrbitalShells : IDisposable
    {
        private readonly Mesh sphere;
        public readonly GameObject Atmosphere;
        public readonly GameObject Clouds;

        public NewEdenOrbitalShells(Transform root, float radius, Material atmosphere, Material clouds)
        {
            sphere = CreateSphere();
            Atmosphere = CreateLayer(root, "Atmosphere", radius, 1.074f, atmosphere);
            Clouds = CreateLayer(root, "Clouds", radius, 1.044f, clouds);
        }

        private GameObject CreateLayer(Transform root, string name, float radius, float multiplier, Material material)
        {
            var layer = new GameObject(name);
            layer.transform.SetParent(root, false);
            layer.transform.localScale = Vector3.one * (radius * multiplier);
            layer.AddComponent<MeshFilter>().sharedMesh = sphere;
            var renderer = layer.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return layer;
        }

        private static Mesh CreateSphere()
        {
            const int columns = 160;
            const int rings = 80;
            int north = (rings - 1) * columns + 1;
            var vertices = new Vector3[north + 1];
            var indices = new int[(rings - 1) * columns * 6];
            vertices[0] = Vector3.down;
            vertices[north] = Vector3.up;

            for (int row = 1; row < rings; row++)
                for (int x = 0; x < columns; x++)
                    vertices[Vertex(row, x)] = NewEdenOrbitalVisualSlice.Direction(
                        360f * x / columns - 180f, 180f * row / rings - 90f);

            int triangle = 0;
            for (int row = 0; row < rings; row++)
                for (int x = 0; x < columns; x++)
                {
                    int sw = Vertex(row, x);
                    int nw = Vertex(row + 1, x);
                    int ne = Vertex(row + 1, x + 1);
                    int se = Vertex(row, x + 1);
                    if (row != rings - 1)
                        Append(sw, nw, ne);
                    if (row != 0)
                        Append(sw, ne, se);
                }

            var mesh = new Mesh { name = "New Eden stitched optical shell", vertices = vertices, triangles = indices };
            mesh.RecalculateBounds();
            return mesh;

            int Vertex(int row, int x) => row == 0 ? 0
                : row == rings ? north : 1 + (row - 1) * columns + x % columns;
            void Append(int a, int b, int c)
            {
                indices[triangle++] = a;
                indices[triangle++] = b;
                indices[triangle++] = c;
            }
        }

        public void Dispose() => UnityEngine.Object.Destroy(sphere);
    }
}
