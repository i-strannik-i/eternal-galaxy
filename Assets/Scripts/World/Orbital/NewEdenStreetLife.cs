using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace EternalGalaxy.World.Orbital
{
    // A visible subset of the provisional settlement roster follows short street loops near the hub.
    internal sealed class NewEdenStreetLife : IDisposable
    {
        private static readonly Color32[] Coats =
        {
            new(74,114,124,255), new(159,112,70,255), new(127,149,137,255), new(107,98,133,255)
        };
        private readonly GameObject root;
        private readonly Material material;
        private readonly Mesh mesh;
        private readonly List<Vector3> vertices = new();
        private readonly List<Color> colors = new();
        private readonly List<int> triangles = new();
        private readonly NewEdenRegionalTerrain terrain;
        private readonly Func<Vector2, Vector2> place;
        private readonly int visibleCount;
        private readonly float laneZ;
        private float refreshAfter;

        internal NewEdenStreetLife(Transform parent, int layer, Shader shader, NewEdenRegionalTerrain surface,
            Func<Vector2, Vector2> projection, int residents, float sidewalk)
        {
            root = new GameObject("Residents near the logistics terminal") { layer = layer };
            root.transform.SetParent(parent, false);
            material = new Material(shader);
            material.SetFloat("_Mode", 1);
            material.SetVector("_SunDirection", new Vector3(-.54f,.62f,-.57f).normalized);
            terrain = surface;
            place = projection;
            visibleCount = Mathf.Clamp(residents / 7, 3, 14);
            laneZ = sidewalk;

            mesh = new Mesh { name = "Animated street residents" };
            mesh.MarkDynamic();
            root.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = root.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            root.SetActive(false);
        }

        internal int VisibleCount => visibleCount;

        internal void Visible(bool value) => root.SetActive(value);

        internal void Update()
        {
            if (!root.activeSelf || Time.unscaledTime < refreshAfter)
                return;
            refreshAfter = Time.unscaledTime + .065f;
            vertices.Clear();
            colors.Clear();
            triangles.Clear();
            for (int resident = 0; resident < visibleCount; resident++)
            {
                float phase = Time.unscaledTime * (.044f + resident % 3 * .009f) + resident * .37625f;
                float drift = Mathf.Repeat(phase, 2f);
                float pace = (drift < 1 ? 1f : -1f);
                float path = Mathf.PingPong(phase, 1f);
                Vector2 local = new Vector2(-.26f + path * .31f, laneZ + (resident % 2 == 0 ? -.016f : .016f));
                Vector2 point = place(local);
                float y = terrain.Height(point.x, point.y) + .0055f;
                Vector2 direction = (place(local + Vector2.right) - point).normalized;
                Vector3 forward = new Vector3(direction.x, 0, direction.y) * pace;
                Vector3 right = Vector3.Cross(Vector3.up, forward);
                Vector3 foot = new Vector3(point.x, y, point.y);
                const float scale = .0027f;
                Color coat = Coats[resident % Coats.Length];
                Box(foot + Vector3.up * scale * .58f, right, forward, new Vector3(.26f,.24f,.13f) * scale, coat);
                Box(foot + Vector3.up * scale * .87f, right, forward, new Vector3(.119f,.13f,.106f) * scale,
                    Color.Lerp(new Color32(158,106,82,255), new Color32(214,175,144,255), resident % 3 * .32f));
                float motion = Mathf.Sin(phase * 138f) * .16f;
                for (int side = -1; side <= 1; side += 2)
                {
                    Box(foot + (Vector3.up * .22f + right * (.095f * side) + forward * (motion * side)) * scale,
                        right, forward, new Vector3(.076f,.22f,.079f) * scale, new Color32(49,60,67,255));
                    Box(foot + (Vector3.up * .52f + right * (.289f * side) - forward * (motion * side)) * scale,
                        right, forward, new Vector3(.065f,.16f,.072f) * scale, coat * .83f);
                }
            }

            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
        }

        private static readonly int[] Faces =
        {
            0,2,1,1,2,3, 4,5,6,5,7,6, 0,1,4,1,5,4,
            2,6,3,3,6,7, 0,4,2,2,4,6, 1,3,5,3,7,5
        };

        private void Box(Vector3 center, Vector3 right, Vector3 forward, Vector3 half, Color color)
        {
            int first = vertices.Count;
            for (int i = 0; i < 8; i++)
            {
                vertices.Add(center + right * ((i & 1) == 0 ? -half.x : half.x)
                    + Vector3.up * ((i & 2) == 0 ? -half.y : half.y)
                    + forward * ((i & 4) == 0 ? -half.z : half.z));
                colors.Add(color);
            }
            foreach (int index in Faces)
                triangles.Add(first + index);
        }

        public void Dispose()
        {
            Object.Destroy(root);
            Object.Destroy(mesh);
            Object.Destroy(material);
        }
    }
}
