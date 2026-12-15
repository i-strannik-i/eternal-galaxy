using UnityEngine;
using UnityEngine.Rendering;

namespace EternalGalaxy
{
    internal sealed class KernSafetyField
    {
        private static readonly Vector2 Radii = new(.108f, .163f);
        private const float Height = .09f;
        private static readonly int Contact = Shader.PropertyToID("_Contact");
        private static readonly int Strength = Shader.PropertyToID("_Strength");

        private readonly GameObject shell;
        private readonly Mesh mesh;
        private readonly Material material;
        private Vector2 contactDirection;
        private float contactStrength;

        internal KernSafetyField(Transform ship, Vector3 ground)
        {
            shell = new GameObject("Керн · посадочное поле");
            shell.transform.SetPositionAndRotation(ground + Vector3.up * (Height * .74f), ship.rotation);
            shell.transform.localScale = new Vector3(Radii.x, Height, Radii.y);
            mesh = CreateShell();
            shell.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = shell.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            material = new Material(Resources.Load<Shader>("Colony/KernSafetyField"));
            renderer.sharedMaterial = material;
        }

        internal Vector2 Constrain(Vector2 candidate, out bool contact)
        {
            Vector3 local = Quaternion.Inverse(shell.transform.rotation) * new Vector3(candidate.x, 0f, candidate.y);
            Vector2 normalized = new(local.x / Radii.x, local.z / Radii.y);
            contact = normalized.sqrMagnitude < 1f;
            if (!contact)
                return candidate;

            contactDirection = normalized.normalized;
            contactStrength = 1f;
            Vector3 edge = shell.transform.rotation *
                new Vector3(contactDirection.x * Radii.x, 0f, contactDirection.y * Radii.y);
            return new Vector2(edge.x, edge.z);
        }

        internal void Animate(float dt, float distance)
        {
            material.SetFloat(Strength, Mathf.Lerp(.85f, .26f, Mathf.InverseLerp(.16f, .45f, distance)));
            material.SetVector(Contact, new Vector4(contactDirection.x, 0f, contactDirection.y, contactStrength));
            contactStrength = Mathf.MoveTowards(contactStrength, 0f, dt * 1.8f);
        }

        internal void Dispose()
        {
            shell.SetActive(false);
            Object.Destroy(shell);
            Object.Destroy(material);
            Object.Destroy(mesh);
        }

        private static Mesh CreateShell()
        {
            const int segments = 48;
            float[] heights = { -.96f, -.65f, -.05f, .34f, .67f, .9f, 1f };
            float[] widths = { 1f, 1f, 1f, .94f, .76f, .46f, .001f };
            var points = new Vector3[segments * heights.Length];
            var triangles = new int[segments * (heights.Length - 1) * 6];
            int face = 0;
            for (int ring = 0; ring < heights.Length; ring++)
            for (int side = 0; side < segments; side++)
            {
                float angle = side * Mathf.PI * 2f / segments;
                int a = ring * segments + side;
                points[a] = new Vector3(Mathf.Cos(angle) * widths[ring], heights[ring], Mathf.Sin(angle) * widths[ring]);
                if (ring == heights.Length - 1)
                    continue;
                int b = ring * segments + (side + 1) % segments;
                triangles[face++] = a;
                triangles[face++] = a + segments;
                triangles[face++] = b;
                triangles[face++] = b;
                triangles[face++] = a + segments;
                triangles[face++] = b + segments;
            }
            var result = new Mesh { name = "Kern landing perimeter", vertices = points, triangles = triangles };
            result.RecalculateNormals();
            return result;
        }
    }
}
