using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace EternalGalaxy
{
    internal sealed class MeridianVisualMesh
    {
        private readonly List<Vector3> vertices = new();
        private readonly List<Vector3> normals = new();
        private readonly List<Color32> colours = new();
        private readonly List<Vector2> surfaces = new();
        private readonly List<int> indices = new();

        internal void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, Color32 colour,
            float metal = 0.5f, float glow = 0f)
        {
            Quad(a, b, c, d, normal, normal, normal, normal, colour, metal, glow);
        }

        internal void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 na, Vector3 nb,
            Vector3 nc, Vector3 nd, Color32 colour, float metal = 0.5f, float glow = 0f)
        {
            int start = vertices.Count;
            Point(a, na, colour, metal, glow);
            Point(b, nb, colour, metal, glow);
            Point(c, nc, colour, metal, glow);
            Point(d, nd, colour, metal, glow);
            bool faceOut = Vector3.Dot(Vector3.Cross(b - a, c - a), na) > 0f;
            indices.Add(start);
            indices.Add(start + (faceOut ? 1 : 2));
            indices.Add(start + (faceOut ? 2 : 1));
            indices.Add(start);
            indices.Add(start + (faceOut ? 2 : 3));
            indices.Add(start + (faceOut ? 3 : 2));
        }

        private void Point(Vector3 point, Vector3 normal, Color32 colour, float metal, float glow)
        {
            vertices.Add(point);
            normals.Add(normal);
            colours.Add(colour);
            surfaces.Add(new Vector2(metal, glow));
        }

        internal void Box(Vector3 centre, Quaternion orientation, Vector3 size, Color32 colour,
            float bevel = 0.2f, float metal = 0.5f, float glow = 0f)
        {
            float x = size.x * 0.5f, y = size.y * 0.5f, z = size.z * 0.5f;
            float b = Mathf.Min(bevel, x * 0.42f, y * 0.42f);
            Vector3 r = orientation * Vector3.right, u = orientation * Vector3.up, f = orientation * Vector3.forward;
            Vector3 back = centre - f * z, front = centre + f * z;
            if (b <= 0.001f)
            {
                Vector3 p = r * x + u * y, q = r * x - u * y;
                Quad(front - p, front + q, front + p, front - q, f, colour, metal, glow);
                Quad(back - p, back + q, back + p, back - q, -f, colour, metal, glow);
                Quad(back + p, back + q, front + q, front + p, r, colour, metal, glow);
                Quad(back - p, back - q, front - q, front - p, -r, colour, metal, glow);
                Quad(back + p, back - q, front - q, front + p, u, colour, metal, glow);
                Quad(back + q, back - p, front - p, front + q, -u, colour, metal, glow);
                return;
            }

            // Equal cuts at the four corners keep the structural panels crisp under directional light.
            var perimeter = new[]
            {
                r * x + u * (y - b), r * (x - b) + u * y,
                -r * (x - b) + u * y, -r * x + u * (y - b),
                -r * x - u * (y - b), -r * (x - b) - u * y,
                r * (x - b) - u * y, r * x - u * (y - b)
            };
            for (int i = 0; i < perimeter.Length; i++)
            {
                Vector3 a = perimeter[i], next = perimeter[(i + 1) % perimeter.Length];
                Vector3 side = Vector3.Cross(next - a, f).normalized;
                Quad(back + a, back + next, front + next, front + a, side, colour, metal, glow);
                if (i % 2 == 0)
                {
                    Vector3 middle = perimeter[(i + 2) % perimeter.Length];
                    Quad(front, front + a, front + next, front + middle, f, colour, metal, glow);
                    Quad(back, back + a, back + next, back + middle, -f, colour, metal, glow);
                }
            }
        }

        internal void Beam(Vector3 start, Vector3 end, float width, float height, Color32 colour,
            float glow = 0f)
        {
            Vector3 axis = end - start;
            Vector3 up = Mathf.Abs(Vector3.Dot(axis.normalized, Vector3.up)) > 0.99f ? Vector3.forward : Vector3.up;
            Box((start + end) * 0.5f, Quaternion.LookRotation(axis, up), new Vector3(width, height, axis.magnitude),
                colour, Mathf.Min(width, height) * 0.19f, 0.62f, glow);
        }

        internal Mesh Build(string name)
        {
            var mesh = new Mesh { name = name, indexFormat = vertices.Count > ushort.MaxValue ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetColors(colours);
            mesh.SetUVs(0, surfaces);
            mesh.SetTriangles(indices, 0);
            return mesh;
        }
    }
}
