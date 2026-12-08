using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace EternalGalaxy
{
    /// <summary>
    /// First visual-development pass for New Eden.
    /// Adds distant geological silhouettes and a terrain-following river ribbon
    /// without changing gameplay navigation, spawn points, or server state.
    /// </summary>
    public sealed partial class PlanetStart
    {
        private void BuildVisualDevelopmentPass(Transform outpost)
        {
            BuildDistantRidge(outpost, 0, 174f, 0.82f,
                new Color32(92, 111, 119, 255), new Color32(67, 87, 99, 255));
            BuildDistantRidge(outpost, 1, 190f, 1.08f,
                new Color32(72, 91, 103, 255), new Color32(53, 72, 87, 255));
            BuildDistantRidge(outpost, 2, 207f, 1.24f,
                new Color32(54, 72, 87, 255), new Color32(41, 58, 75, 255));
            BuildValleyRiver(outpost);
        }

        private void BuildDistantRidge(Transform parent, int layer, float depth, float heightScale,
            Color lowerColor, Color upperColor)
        {
            const int segments = 64;
            const float halfWidth = 128f;
            var vertices = new List<Vector3>((segments + 1) * 2);
            var colors = new List<Color>((segments + 1) * 2);
            var triangles = new List<int>(segments * 6);

            for (int i = 0; i <= segments; i++)
            {
                float t = i / (float)segments;
                float x = Mathf.Lerp(-halfWidth, halfWidth, t);
                float broad = 0.5f + 0.5f * Mathf.Sin(t * Mathf.PI * (layer == 0 ? 3.2f : 4.1f) + layer * 1.7f);
                float detail = Mathf.PerlinNoise(t * 11.7f + layer * 13.1f, 0.37f + layer * 4.2f);
                float peak = (12f + broad * 18f + detail * 13f) * heightScale;
                float baseHeight = 3.5f + detail * 2.4f;
                int index = vertices.Count;
                vertices.Add(new Vector3(x, baseHeight, depth));
                vertices.Add(new Vector3(x, baseHeight + peak, depth));
                colors.Add(lowerColor);
                colors.Add(Color.Lerp(lowerColor, upperColor, 0.72f + detail * 0.22f));

                if (i == 0)
                    continue;
                int previous = index - 2;
                triangles.Add(previous);
                triangles.Add(previous + 1);
                triangles.Add(index);
                triangles.Add(index);
                triangles.Add(previous + 1);
                triangles.Add(index + 1);
            }

            var mesh = new Mesh { name = $"New Eden distant mountain ridge {layer + 1}" };
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            MeshRenderer renderer = AddLandscapeMesh(parent, mesh, Color.white, gloss: 0.08f);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private void BuildValleyRiver(Transform parent)
        {
            const int segments = 48;
            const float halfWidth = 1.75f;
            var vertices = new List<Vector3>((segments + 1) * 2);
            var colors = new List<Color>((segments + 1) * 2);
            var triangles = new List<int>(segments * 6);

            for (int i = 0; i <= segments; i++)
            {
                float t = i / (float)segments;
                float z = Mathf.Lerp(-78f, 124f, t);
                float x = 35f + Mathf.Sin(t * Mathf.PI * 2.15f) * 5.2f
                    + Mathf.Sin(t * Mathf.PI * 5.1f) * 1.15f;
                float width = halfWidth * (0.78f + 0.22f * Mathf.Sin(t * Mathf.PI * 6f + 0.7f));
                float leftX = x - width;
                float rightX = x + width;
                float centerHeight = GroundHeight(x, z) + 0.19f;
                float leftHeight = Mathf.Max(centerHeight - 0.035f, GroundHeight(leftX, z) + 0.13f);
                float rightHeight = Mathf.Max(centerHeight - 0.035f, GroundHeight(rightX, z) + 0.13f);
                int index = vertices.Count;
                vertices.Add(new Vector3(leftX, leftHeight, z));
                vertices.Add(new Vector3(rightX, rightHeight, z));

                float bank = 0.5f + 0.5f * Mathf.Sin(t * Mathf.PI * 13f);
                colors.Add(Color.Lerp(new Color32(69, 111, 119, 255), new Color32(91, 139, 143, 255), bank * 0.24f));
                colors.Add(Color.Lerp(new Color32(51, 91, 111, 255), new Color32(83, 133, 145, 255), bank * 0.34f));

                if (i == 0)
                    continue;
                int previous = index - 2;
                triangles.Add(previous);
                triangles.Add(index);
                triangles.Add(previous + 1);
                triangles.Add(previous + 1);
                triangles.Add(index);
                triangles.Add(index + 1);
            }

            var mesh = new Mesh { name = "New Eden winding valley river" };
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            MeshRenderer water = AddLandscapeMesh(parent, mesh, Color.white, gloss: 0.72f);
            water.shadowCastingMode = ShadowCastingMode.Off;
            water.receiveShadows = false;
        }
    }
}
