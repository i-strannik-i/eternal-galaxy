using System.Collections.Generic;
using UnityEngine;

namespace EternalGalaxy
{
    /// <summary>
    /// Placeholder-only visual blockout 0.3 for Meridian. Values are relative scene units,
    /// not physical dimensions and must not be used for ship-fit or capacity claims.
    /// </summary>
    public sealed class MeridianStationBlockout : MonoBehaviour
    {
        private readonly List<Object> owned = new List<Object>();

        private bool surveyIllumination;

        public static GameObject Create(Transform parent, Vector3 localPosition, bool surveyLighting = false)
        {
            var root = new GameObject("Meridian toroidal station");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPosition;
            var blockout = root.AddComponent<MeridianStationBlockout>();
            blockout.surveyIllumination = surveyLighting;
            blockout.Build();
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
            Material approachRoute = MakeMaterial(new Color(0.18f, 0.78f, 0.92f));
            Material dockingRoute = MakeMaterial(new Color(0.92f, 0.76f, 0.24f));
            Material freightRoute = MakeMaterial(new Color(0.28f, 0.78f, 0.42f));
            Material serviceRoute = MakeMaterial(new Color(0.72f, 0.76f, 0.82f));

            if (surveyIllumination)
            {
                smallMedium.color = new Color(.32f,.48f,.54f);
                large.color = new Color(.53f,.48f,.39f);
                heavy.color = new Color(.45f,.40f,.39f);
                cargo.color = new Color(.37f,.46f,.40f);
                foreach (Material hull in new[] { structure, smallMedium, large, heavy, cargo, command, link })
                    hull.SetFloat("_HullDetail", 1f);
            }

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
            AddInnerPortal("Small / medium internal hall portal", 38f, majorRadius, tubeRadius, 13f, 7f, 20f, smallMedium, access);
            AddInnerPortal("Large internal hall portal", 112f, majorRadius, tubeRadius, 19f, 9f, 22f, large, access);
            AddInnerPortal("Heavy internal hall portal — isolated", 182f, majorRadius, tubeRadius, 25f, 11f, 26f, heavy, access);
            AddInnerPortal("Cargo / industrial internal portal", 260f, majorRadius, tubeRadius, 21f, 10f, 22f, cargo, access);

            if (surveyIllumination)
                AddOuterHullDetails(majorRadius, tubeRadius, structure, command, access);
            else
            {
                // Four visually separate traffic networks in the station's central void.
                // Their radii and offsets are diagrammatic scene units, not navigable dimensions.
                AddArc("APPROACH ROUTE — independent traffic loop", 50f, 0.55f, 0f, 360f, 64, approachRoute, new Vector3(0f, 9f, 0f));
                AddArc("DOCKING ROUTE — independent traffic loop", 44f, 0.55f, 0f, 360f, 64, dockingRoute, new Vector3(0f, 3f, 0f));
                AddArc("FREIGHT ROUTE — independent cargo loop", 38f, 0.55f, 0f, 360f, 64, freightRoute, new Vector3(0f, -3f, 0f));
                AddArc("SERVICE / EMERGENCY ROUTE — independent loop", 32f, 0.55f, 0f, 360f, 64, serviceRoute, new Vector3(0f, -9f, 0f));

                AddRouteSpokes("Approach branch", new[] { 38f, 112f, 182f, 260f }, 50f, 9f, majorRadius, tubeRadius, approachRoute, 0.65f);
                AddRouteSpokes("Docking branch", new[] { 38f, 112f, 182f, 260f }, 44f, 3f, majorRadius, tubeRadius, dockingRoute, 0.65f);
                AddRouteSpokes("Freight branch", new[] { 260f }, 38f, -3f, majorRadius, tubeRadius, freightRoute, 0.8f);
                AddRouteSpokes("Service / emergency branch", new[] { 38f, 112f, 182f, 260f }, 32f, -9f, majorRadius, tubeRadius, serviceRoute, 0.65f);
            }

            // Simplified service and emergency markers distributed around the shell.
            for (int i = 0; i < 8; i++)
            {
                float angle = (22.5f + i * 45f) * Mathf.Deg2Rad;
                Vector3 position = new Vector3(Mathf.Cos(angle), tubeRadius * 0.72f,
                    Mathf.Sin(angle)) * (majorRadius + tubeRadius * 0.36f);
                AddMarker("Service / emergency marker " + (i + 1), position, structure);
            }
        }

        private void AddOuterHullDetails(float major, float tube, Material structure,
            Material panels, Material rail)
        {
            for (int i = 0; i < 32; i++)
            {
                float azimuth = i * (360f / 32);
                Quaternion heading = Quaternion.Euler(0, -azimuth, 0);
                Vector3 radial = heading * Vector3.right;
                if (i % 4 == 0)
                    AddArc("Outer hull expansion joint", major, tube + .42f, azimuth - .48f, azimuth + .48f, 3, rail);

                // Repeated matte thermal panels and narrow ribs follow the existing toroidal hull.
                for (int deck = -1; deck <= 1; deck += 2)
                {
                    Vector3 center = radial * (major + tube*.78f) + Vector3.up*(deck*tube*.62f);
                    AddHullPanel("Thermal panel", center, heading * Quaternion.Euler(0, 0, deck*48),
                        new Vector3(.35f, 5.4f, 8.6f), i % 4 == 0 ? panels : structure);
                    AddHullPanel("Panel frame", center + radial * .25f,
                        heading * Quaternion.Euler(0, 0, deck*48), new Vector3(.42f,.31f,8.85f), rail);
                }
            }

            for (int side = -1; side <= 1; side += 2)
                AddArc("Recessed external service ring", major + tube * .68f, .43f, 0, 360,
                    112, rail, new Vector3(0, side*tube*.77f, 0));
        }

        private void AddHullPanel(string objectName, Vector3 position, Quaternion rotation, Vector3 size, Material material)
        {
            var panel = GameObject.CreatePrimitive(PrimitiveType.Cube);
            panel.name = objectName;
            Destroy(panel.GetComponent<Collider>());
            panel.transform.SetParent(transform, false);
            panel.transform.localPosition = position;
            panel.transform.localRotation = rotation;
            panel.transform.localScale = size;
            panel.GetComponent<Renderer>().sharedMaterial = material;
        }

        private Material MakeMaterial(Color color)
        {
            Shader shader = Resources.Load<Shader>("Colony/ColonySurface");
            var material = new Material(shader) { color = color };
            material.SetFloat("_SurveyLight", surveyIllumination ? 1f : 0f);
            owned.Add(material);
            return material;
        }

        private void AddArc(string objectName, float majorRadius, float tubeRadius,
            float startDegrees, float endDegrees, int segments, Material material,
            Vector3 offset = default(Vector3))
        {
            var mesh = new Mesh { name = objectName + " mesh" };
            int ringSegments = 20;
            var vertices = new Vector3[(segments + 1) * (ringSegments + 1)];
            var coordinates = new Vector2[vertices.Length];
            var triangles = new int[segments * ringSegments * 6];

            for (int i = 0; i <= segments; i++)
            {
                float theta = Mathf.Lerp(startDegrees, endDegrees, (float)i / segments) * Mathf.Deg2Rad;
                for (int j = 0; j <= ringSegments; j++)
                {
                    float phi = (float)j / ringSegments * Mathf.PI * 2f;
                    float radial = majorRadius + tubeRadius * Mathf.Cos(phi);
                    int vertex = i * (ringSegments + 1) + j;
                    coordinates[vertex] = new Vector2(theta * 1.8f, j / (float)ringSegments);
                    vertices[vertex] = offset +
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
            mesh.uv = coordinates;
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
            float tubeRadius, float width, float height, float depth,
            Material frameMaterial, Material doorMaterial)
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

            // Open-frame hall volume extends outward from the inner face into the toroidal shell.
            // It is a visual placeholder; no ship fit, collision passage or engineering scale is implied.
            AddDockHallTunnel(objectName, center, radial, tangent, width, height, depth, frameMaterial);
        }

        private void AddDockHallTunnel(string objectName, Vector3 entrance, Vector3 radial,
            Vector3 tangent, float width, float height, float depth, Material frameMaterial)
        {
            Vector3 end = entrance + radial * depth;
            float halfWidth = width * 0.5f;
            float halfHeight = height * 0.5f;

            Vector3[] corners =
            {
                -tangent * halfWidth - Vector3.up * halfHeight,
                -tangent * halfWidth + Vector3.up * halfHeight,
                 tangent * halfWidth - Vector3.up * halfHeight,
                 tangent * halfWidth + Vector3.up * halfHeight
            };

            for (int i = 0; i < corners.Length; i++)
            {
                AddBeam(objectName + " internal hall longitudinal frame " + (i + 1),
                    entrance + corners[i], end + corners[i], 1.6f, frameMaterial);
            }

            AddHallCrossFrame(objectName + " intermediate hall rib", entrance + radial * (depth * 0.5f),
                tangent, width, height, frameMaterial);
            AddHallCrossFrame(objectName + " inner rear bulkhead frame", end,
                tangent, width, height, frameMaterial);
        }

        private void AddHallCrossFrame(string objectName, Vector3 center, Vector3 tangent,
            float width, float height, Material material)
        {
            Vector3 left = center - tangent * (width * 0.5f);
            Vector3 right = center + tangent * (width * 0.5f);
            Vector3 up = Vector3.up * (height * 0.5f);

            AddBeam(objectName + " left upright", left - up, left + up, 1.6f, material);
            AddBeam(objectName + " right upright", right - up, right + up, 1.6f, material);
            AddBeam(objectName + " upper crossbeam", left + up, right + up, 1.6f, material);
            AddBeam(objectName + " lower crossbeam", left - up, right - up, 1.6f, material);
        }

        private void AddRouteSpokes(string prefix, float[] angles, float routeRadius, float routeHeight,
            float majorRadius, float tubeRadius, Material material, float diameter)
        {
            float innerFaceRadius = majorRadius - tubeRadius * 0.88f;
            foreach (float angleDegrees in angles)
            {
                float angle = angleDegrees * Mathf.Deg2Rad;
                Vector3 radial = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                Vector3 from = radial * innerFaceRadius;
                Vector3 to = radial * routeRadius + Vector3.up * routeHeight;
                AddBeam(prefix + " " + angleDegrees.ToString("0") + " degrees",
                    from, to, diameter, material);
            }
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
