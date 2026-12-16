using System.Collections.Generic;
using EternalGalaxy.World.Cities;
using UnityEngine;

namespace EternalGalaxy.World.Orbital
{
    internal sealed partial class NewEdenPlanetFlight
    {
        private const float AirportHalfSize = .048f;
        private const float AirportClearance = .15f;
        private static readonly float[] AirportSearchRadii = { 2.8f, 3.8f, 4.8f, 8f, 16f, 28f, 44f };
        private Transform airport;
        private Mesh airportMesh;
        private Material airportLights;
        private float airportElevation;
        internal Vector3 AirportDirection { get; private set; }

        internal bool PrepareAirport(CityDefinition site)
        {
            Vector3 centre = NewEdenOrbitalVisualSlice.Direction(site.longitude, site.latitude);
            var region = new Frame(centre, NorthAt(centre));
            Vector3 chosen = Vector3.zero;
            float best = float.PositiveInfinity;
            float altitude = 0f;
            for (int ring = 0; ring < AirportSearchRadii.Length; ring++)
            for (int i = 0; i < 12; i++)
            {
                float angle = i * Mathf.PI / 6f;
                Vector3 candidate = region.Direction(Mathf.Cos(angle) * AirportSearchRadii[ring],
                    Mathf.Sin(angle) * AirportSearchRadii[ring]);
                var frame = new Frame(candidate, NorthAt(candidate));
                float centreHeight = NaturalSurface(candidate, out _, out _, out _);
                if (centreHeight <= .018f || InValleyWater(candidate))
                    continue;

                float max = centreHeight;
                float min = centreHeight;
                for (int corner = 0; corner < 4; corner++)
                {
                    Vector3 rim = frame.Direction((corner < 2 ? -1 : 1) * AirportClearance,
                        ((corner & 1) == 0 ? -1 : 1) * AirportClearance);
                    float elevation = NaturalSurface(rim, out _, out _, out _);
                    max = Mathf.Max(max, elevation);
                    min = Mathf.Min(min, InValleyWater(rim) ? 0f : elevation);
                }
                float score = max - min + AirportSearchRadii[ring] * .023f;
                if (min <= .018f || score >= best)
                    continue;
                best = score;
                chosen = candidate;
                altitude = max + .002f;
            }

            if (chosen == Vector3.zero)
                return false;
            if (airport != null)
            {
                airport.gameObject.SetActive(false);
                Object.Destroy(airport.gameObject);
                Object.Destroy(airportMesh);
            }
            AirportDirection = chosen;
            airportElevation = altitude;
            airportMesh = BuildAirportMesh();
            airport = CreateMeshObject("Космопорт · " + site.displayName, airportMesh);
            airportLights ??= new Material(Shader.Find("Sprites/Default"));
            airport.GetComponent<MeshRenderer>().sharedMaterials = new[] { material, airportLights };
            PositionAirport(CurrentFrame);
            hasAnchor = hasFoliage = false;
            return true;
        }

        private bool InAirportArea(Vector3 direction, float radius)
        {
            if (airport == null || Vector3.Dot(direction, AirportDirection) < .99999f)
                return false;
            return Vector3.Cross(direction, AirportDirection).sqrMagnitude * (RadiusKm * RadiusKm) < radius * radius;
        }

        private float AirportSurface(Vector3 direction, float natural)
        {
            if (!InAirportArea(direction, AirportClearance))
                return natural;
            float distance = Vector3.Cross(direction, AirportDirection).magnitude * RadiusKm;
            return Mathf.Lerp(airportElevation, natural, Mathf.SmoothStep(0f, 1f,
                Mathf.InverseLerp(.080f, AirportClearance, distance)));
        }

        private void PositionAirport(Frame current)
        {
            if (airport == null)
                return;
            airport.gameObject.SetActive(DistanceTo(AirportDirection) < 12f);
            airport.localPosition = current.Project(AirportDirection, airportElevation);
            airport.localRotation = Quaternion.LookRotation(current.LocalDirection(NorthAt(AirportDirection)),
                current.LocalDirection(AirportDirection));
        }

        private static Mesh BuildAirportMesh()
        {
            var points = new List<Vector3>();
            var colors = new List<Color>();
            var indices = new List<int>();
            var lamps = new List<int>();
            Color slate = new(.13f, .20f, .24f, 1);
            Color line = new(.66f, .86f, .82f, 1);
            float half = AirportHalfSize * UnitsPerKm;
            Quad(-half, -half, half, half, .003f, slate);
            for (int side = -1; side <= 1; side += 2)
            {
                float edge = side * (half - .035f);
                Quad(edge - .01f, -half + .034f, edge + .01f, half - .034f, .005f, line);
                Quad(-half + .034f, edge - .01f, half - .034f, edge + .01f, .005f, line);
                for (int lamp = -1; lamp <= 1; lamp++)
                {
                    float z = lamp * (half - .04f);
                    Quad(edge - .014f, z - .014f, edge + .014f, z + .014f, .008f,
                        new Color(.32f, .85f, .91f), lamps);
                }
                float post = side * .11f;
                Quad(post - .018f, -.19f, post + .018f, .19f, .005f, line);
            }
            Quad(-.11f, -.018f, .11f, .018f, .005f, line);
            var mesh = new Mesh { name = "Площадка космопорта" };
            mesh.SetVertices(points);
            mesh.SetColors(colors);
            mesh.subMeshCount = 2;
            mesh.SetTriangles(indices, 0);
            mesh.SetTriangles(lamps, 1);
            mesh.RecalculateNormals();
            return mesh;

            void Quad(float x0, float z0, float x1, float z1, float height, Color tint, List<int> target = null)
            {
                int i = points.Count;
                points.Add(new Vector3(x0, height, z0));
                points.Add(new Vector3(x0, height, z1));
                points.Add(new Vector3(x1, height, z1));
                points.Add(new Vector3(x1, height, z0));
                for (int v = 0; v < 4; v++)
                    colors.Add(tint);
                target ??= indices;
                target.Add(i);
                target.Add(i + 1);
                target.Add(i + 2);
                target.Add(i);
                target.Add(i + 2);
                target.Add(i + 3);
            }
        }
    }
}
