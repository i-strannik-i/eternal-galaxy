using System.Collections.Generic;
using UnityEngine;

namespace EternalGalaxy
{
    /// <summary>
    /// Placeholder-only visual blockout for Meridian. Values are relative scene units,
    /// not physical dimensions and must not be used for ship-fit or capacity claims.
    /// </summary>
    public sealed class MeridianStationBlockout : MonoBehaviour
    {
        private readonly List<Object> owned = new List<Object>();

        public static GameObject Create(Transform parent, Vector3 localPosition)
        {
            var root = new GameObject("Meridian — toroidal station blockout 0.1");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPosition;
            root.AddComponent<MeridianStationBlockout>().Build();
            return root;
        }

        private void Build()
        {
            // Proportional placeholders only. No ship envelope or engineering scale is implied.
            const float majorRadius = 72f;
            const float tubeRadius = 16f;

            Material structure = MakeMaterial(new Color(0.30f, 0.35f, 0.40f));
            Material smallMedium = MakeMaterial(new Color(0.20f, 0.62f, 0.78f));
            Material large = MakeMaterial(new Color(0.82f, 0.58f, 0.22f));
            Material heavy = MakeMaterial(new Color(0.72f, 0.29f, 0.25f));
            Material cargo = MakeMaterial(new Color(0.34f, 0.62f, 0.38f));
            Material command = MakeMaterial(new Color(0.72f, 0.78f, 0.84f));
            Material link = MakeMaterial(new Color(0.48f, 0.57f, 0.67f));
            Material access = MakeMaterial(new Color(0.08f, 0.13f, 0.18f));

            // Continuous structural torus, split into functional visual neighborhoods.
            AddArc("Small and medium internal hangars", majorRadius, tubeRadius, 0f, 78f, 32, smallMedium);
            AddArc("Large ship internal hall", majorRadius, tubeRadius, 78f, 146f, 28, large);
            AddArc("Heavy ship internal hall — isolated", majorRadius, tubeRadius, 146f, 218f, 30, heavy);
            AddArc("Cargo and industrial sector", majorRadius, tubeRadius, 218f, 302f, 34, cargo);
            AddArc("Station utilities and structural sectors", majorRadius, tubeRadius, 302f, 360f, 24, structure);

            // Command core and four independent structural links.
            AddSphere("Central command core", Vector3.zero, new Vector3(25f, 17f, 25f), command);
            AddSphere("Command core upper module", new Vector3(0f, 13f, 0f),
                new Vector3(12f, 7f, 12f), link);

            for (int i = 0; i < 4; i++)
            {
                float angle = (45f + i * 90f) * Mathf.Deg2Rad;
                Vector3 end = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * (majorRadius - tubeRadius * 0.72f);
                AddBeam("Independent command link " + (i + 1), Vector3.zero, end, 3.2f, link);
            }

            // Flush visual access markers on the shell. These are not operational apertures.
            AddAccessMarkers(majorRadius, tubeRadius, 0f, 78f, 7, smallMedium, access, "SM access");
            AddAccessMarkers(majorRadius, tubeRadius, 78f, 146f, 3, large, access, "Large access");
            AddAccessMarkers(majorRadius, tubeRadius, 146f, 218f, 3, heavy, access, "Heavy access");
            AddAccessMarkers(majorRadius, tubeRadius, 218f, 302f, 5, cargo, access, "Cargo access");

            // Representative portals face the inner central void: all halls remain inside the torus.
            // These are visual placeholders only; they do not cut operational openings through the shell.
            AddInnerPortal("Small / medium internal hall portal", 38f, majorRadius, tubeRadius, 13f, 7f, smallMedium, access);
            AddInnerPortal("Large internal hall portal", 112f, majorRadius, tubeRadius, 19f, 9f, large, access);
            AddInnerPortal("Heavy internal hall portal — isolated", 182f, majorRadius, tubeRadius, 25f, 11f, heavy, access);
            AddInnerPortal("Cargo / industrial internal portal", 260f, majorRadius, tubeRadius, 21f, 10f, cargo, access);

            // Simplified service and emergency markers distributed around the shell.
            for (int i = 0; i < 8; i++)
            {
                float angle = (22.5f + i * 45f) * Mathf.Deg2Rad;
                Vector3 position = new Vector3(Mathf.Cos(angle), tubeRadius * 0.72f,
                    Mathf.Sin(angle)) * (majorRadius + tubeRadius * 0.36f);
                AddMarker("Service / emergency marker " + (i + 1), position, structure);
            }
        }

        private Material MakeMaterial(Color color)
        {
            Shader shader = Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
            var material = new Material(shader) { color = color };
            owned.Add(material);
            return material;
        }

        private void AddArc(string objectName, float majorRadius, float tubeRadius,
            float startDegrees, float endDegrees, int segments, Material material)
        {
            var mesh = new Mesh { name = objectName + " mesh" };
            int ringSegments = 20;
            var vertices = new Vector3[(segments + 1) * (ringSegments + 1)];
            var triangles = new int[segments * ringSegments * 6];

            for (int i = 0; i <= segments; i++)
            {
                float theta = Mathf.Lerp(startDegrees, endDegrees, (float)i / segments) * Mathf.Deg2Rad;
                for (int j = 0; j <= ringSegments; j++)
                {
                    float phi = (float)j / ringSegments * Mathf.PI * 2f;
                    float radial = majorRadius + tubeRadius * Mathf.Cos(phi);
                    vertices[i * (ringSegments + 1) + j] =
                        new Vector3(radial * Mathf.Cos(theta), tubeRadius * Mathf.Sin(phi),
                            radial * Mathf.Sin(theta));
                }
            }

            int t = 0;
            for (int i = 0; i < segments; i++)
            for (int j = 0; j < ringSegments; j++)
            {
                int a = i * (ringSegments + 1) + j;
                int b = a + ringSegments + 1;
                // Reverse winding so the torus normals face outward.
                triangles[t++] = a;
                triangles[t++] = a + 1;
                triangles[t++] = b;
                triangles[t++] = a + 1;
                triangles[t++] = b + 1;
                triangles[t++] = b;
            }

            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            owned.Add(mesh);

            var section = new GameObject(objectName);
            section.transform.SetParent(transform, false);
            section.AddComponent<MeshFilter>().sharedMesh = mesh;
            section.AddComponent<MeshRenderer>().sharedMaterial = material;
        }

        private void AddSphere(string objectName, Vector3 position, Vector3 scale, Material material)
        {
            var item = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            item.name = objectName;
            item.transform.SetParent(transform, false);
            item.transform.localPosition = position;
            item.transform.localScale = scale;
            Collider collider = item.GetComponent<Collider>();
            if (collider != null) Destroy(collider);
            item.GetComponent<Renderer>().sharedMaterial = material;
        }

        private void AddBeam(string objectName, Vector3 from, Vector3 to, float diameter, Material material)
        {
            Vector3 axis = to - from;
            var beam = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            beam.name = objectName;
            beam.transform.SetParent(transform, false);
            beam.transform.localPosition = (from + to) * 0.5f;
            beam.transform.localRotation = Quaternion.FromToRotation(Vector3.up, axis);
            beam.transform.localScale = new Vector3(diameter, axis.magnitude * 0.5f, diameter);
            Collider collider = beam.GetComponent<Collider>();
            if (collider != null) Destroy(collider);
            beam.GetComponent<Renderer>().sharedMaterial = material;
        }

        private void AddAccessMarkers(float majorRadius, float tubeRadius, float start, float end,
            int count, Material sectorMaterial, Material darkMaterial, string prefix)
        {
            for (int i = 0; i < count; i++)
            {
                float angle = Mathf.Lerp(start + 5f, end - 5f, count == 1 ? 0.5f : (float)i / (count - 1));
                float radians = angle * Mathf.Deg2Rad;
                Vector3 radial = new Vector3(Mathf.Cos(radians), 0f, Mathf.Sin(radians));
                Vector3 position = radial * (majorRadius + tubeRadius * 0.94f);
                var marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
                marker.name = prefix + " " + (i + 1) + " — visual only";
                marker.transform.SetParent(transform, false);
                marker.transform.localPosition = position;
                marker.transform.localRotation = Quaternion.LookRotation(radial, Vector3.up);
                marker.transform.localScale = new Vector3(7f, 5f, 0.8f);
                Collider collider = marker.GetComponent<Collider>();
                if (collider != null) Destroy(collider);
                marker.GetComponent<Renderer>().sharedMaterial = darkMaterial;
                AddMarker(prefix + " frame " + (i + 1), position + radial * 0.45f, sectorMaterial);
            }
        }

        private void AddInnerPortal(string objectName, float angleDegrees, float majorRadius,
            float tubeRadius, float width, float height, Material frameMaterial, Material doorMaterial)
        {
            float angle = angleDegrees * Mathf.Deg2Rad;
            Vector3 radial = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            Vector3 tangent = new Vector3(-Mathf.Sin(angle), 0f, Mathf.Cos(angle));
            float innerFaceRadius = majorRadius - tubeRadius * 0.88f;
            Vector3 center = radial * innerFaceRadius;
            Quaternion facing = Quaternion.LookRotation(-radial, Vector3.up);

            var door = GameObject.CreatePrimitive(PrimitiveType.Cube);
            door.name = objectName + " — visual placeholder";
            door.transform.SetParent(transform, false);
            door.transform.localPosition = center;
            door.transform.localRotation = facing;
            door.transform.localScale = new Vector3(width, height, 1.2f);
            Collider doorCollider = door.GetComponent<Collider>();
            if (doorCollider != null) Destroy(doorCollider);
            door.GetComponent<Renderer>().sharedMaterial = doorMaterial;

            AddPortalFramePiece(objectName + " left frame", center - tangent * (width * 0.5f),
                facing, new Vector3(1.8f, height + 2.4f, 2.2f), frameMaterial);
            AddPortalFramePiece(objectName + " right frame", center + tangent * (width * 0.5f),
                facing, new Vector3(1.8f, height + 2.4f, 2.2f), frameMaterial);
            AddPortalFramePiece(objectName + " upper frame", center + Vector3.up * (height * 0.5f),
                facing, new Vector3(width + 2f, 1.8f, 2.2f), frameMaterial);
            AddPortalFramePiece(objectName + " lower threshold", center - Vector3.up * (height * 0.5f),
                facing, new Vector3(width + 2f, 1.2f, 2.2f), frameMaterial);
        }

        private void AddPortalFramePiece(string objectName, Vector3 position, Quaternion rotation,
            Vector3 scale, Material material)
        {
            var piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
            piece.name = objectName;
            piece.transform.SetParent(transform, false);
            piece.transform.localPosition = position;
            piece.transform.localRotation = rotation;
            piece.transform.localScale = scale;
            Collider collider = piece.GetComponent<Collider>();
            if (collider != null) Destroy(collider);
            piece.GetComponent<Renderer>().sharedMaterial = material;
        }

        private void AddMarker(string objectName, Vector3 position, Material material)
        {
            var marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
            marker.name = objectName;
            marker.transform.SetParent(transform, false);
            marker.transform.localPosition = position;
            marker.transform.localScale = new Vector3(2.2f, 1.1f, 2.2f);
            Collider collider = marker.GetComponent<Collider>();
            if (collider != null) Destroy(collider);
            marker.GetComponent<Renderer>().sharedMaterial = material;
        }

        private void OnDestroy()
        {
            foreach (Object item in owned)
            {
                if (item != null) Destroy(item);
            }
            owned.Clear();
        }
    }
}
