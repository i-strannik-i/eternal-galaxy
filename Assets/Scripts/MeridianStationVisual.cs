using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace EternalGalaxy
{
    // Scene proportions describe the exterior model and its presentation cameras.
    // Portal and guide meshes are independent of virtual berth allocation.
    public sealed class MeridianStationVisual : MonoBehaviour
    {
        private const float Major = 72f;
        private const float Tube = 16f;
        internal const float SurveyScale = 5.3f / 184f;

        private static readonly Color32 Armour = new(97, 108, 116, 255);
        private static readonly Color32 Pale = new(156, 165, 169, 255);
        private static readonly Color32 Graphite = new(42, 51, 61, 255);
        private static readonly Color32 Void = new(16, 23, 31, 255);
        private static readonly Color32 Steel = new(119, 130, 139, 255);
        private static readonly Color32 WhiteLight = new(159, 223, 250, 255);
        private static readonly Color32 WarmLight = new(255, 194, 105, 255);
        private static readonly Color32 RedLight = new(225, 85, 67, 255);
        private static readonly Color32 Livery = new(218, 228, 230, 255);

        internal readonly struct Sector
        {
            internal readonly string Name;
            internal readonly int End, Heading, HalfWidth, HalfHeight;
            internal readonly Color32 Accent;
            internal readonly float Depth;

            internal Sector(string name, int end, int heading, int halfWidth, int halfHeight, float depth, Color32 accent)
            {
                Name = name;
                End = end;
                Heading = heading;
                HalfWidth = halfWidth;
                HalfHeight = halfHeight;
                Depth = depth;
                Accent = accent;
            }

            internal bool OpensAt(int theta, int phi) =>
                HalfWidth > 0 && theta >= Heading - HalfWidth && theta < Heading + HalfWidth
                && phi >= 180 - HalfHeight && phi < 180 + HalfHeight;
        }

        internal static readonly Sector[] Sectors =
        {
            new("Малые и средние", 78, 38, 7, 18, 12.5f, new Color32(68, 173, 194, 255)),
            new("Крупные", 146, 112, 9, 24, 17f, new Color32(187, 138, 64, 255)),
            new("Тяжёлые", 218, 182, 12, 30, 21f, new Color32(172, 87, 72, 255)),
            new("Грузовые", 302, 260, 10, 24, 17.5f, new Color32(109, 162, 116, 255)),
            new("Служебное кольцо", 360, 329, 0, 0, 0, new Color32(127, 149, 171, 255))
        };

        private readonly List<Mesh> owned = new();
        private Material metal;
        internal Material ExteriorMaterial => metal;

        public static GameObject Create(Transform parent, Vector3 localPosition, bool surveyLighting = false)
        {
            var root = new GameObject("Meridian toroidal station");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPosition;
            root.AddComponent<MeridianStationVisual>().Build(surveyLighting);
            return root;
        }

        private void Build(bool survey)
        {
            metal = new Material(Resources.Load<Shader>("Colony/MeridianHull")) { name = "Meridian exterior and hangars" };
            metal.SetVector("_Sun", survey ? new Vector3(-0.49f, 0.76f, 0.43f) : new Vector3(-0.61f, 0.49f, -0.62f));
            metal.SetFloat("_Fill", survey ? 0.39f : 0.32f);

            int start = 0;
            for (int i = 0; i < Sectors.Length; i++)
            {
                Sector sector = Sectors[i];
                AddHull(start, sector, i);
                if (sector.HalfWidth > 0)
                    AddHangar(sector, i);
                start = sector.End;
            }

            var hub = new MeridianVisualMesh();
            AddHub(hub);
            Mount(hub, "Command core, masts and observation decks");
            for (int i = 0; i < 4; i++)
                AddTruss(65f + 90f * i, i);
            if (!survey)
                AddTrafficGuides();
        }

        internal static Vector3 HangarRadial(int index) => Radial(Sectors[index].Heading);

        internal static Vector3 SurveyHangarPoint(int index) =>
            Radial(Sectors[index].Heading) * (Major - Tube + 2.5f) * SurveyScale;

        private static Vector3 Radial(float heading) =>
            new(Mathf.Cos(heading * Mathf.Deg2Rad), 0f, Mathf.Sin(heading * Mathf.Deg2Rad));

        private static float Section(float value) =>
            Mathf.Sign(value) * (0.57f * Mathf.Abs(value) + 0.43f * Mathf.Sqrt(Mathf.Abs(value)));

        private static Vector3 Skin(float theta, float phi, float lift = 0)
        {
            float roll = phi * Mathf.Deg2Rad;
            float radius = Tube + lift;
            return Radial(theta) * (Major + radius * Section(Mathf.Cos(roll)))
                + Vector3.up * (radius * 0.85f * Section(Mathf.Sin(roll)));
        }

        private static Vector3 Normal(float theta, float phi)
        {
            Vector3 tangent = Skin(theta + 0.14f, phi) - Skin(theta - 0.14f, phi);
            Vector3 section = Skin(theta, phi + 0.14f) - Skin(theta, phi - 0.14f);
            return Vector3.Cross(section, tangent).normalized;
        }

        private static void Plate(MeridianVisualMesh mesh, float start, float end, float low, float high,
            float lift, Color32 colour, float metallic = 0.59f, float glow = 0)
        {
            int length = Mathf.CeilToInt((end - start) / 2.2f);
            int band = Mathf.CeilToInt((high - low) / 4.2f);
            for (int x = 0; x < length; x++)
            for (int y = 0; y < band; y++)
            {
                float a = Mathf.Lerp(start, end, x / (float)length);
                float b = Mathf.Lerp(start, end, (x + 1) / (float)length);
                float c = Mathf.Lerp(low, high, y / (float)band);
                float d = Mathf.Lerp(low, high, (y + 1) / (float)band);
                mesh.Quad(Skin(a,c,lift), Skin(a,d,lift), Skin(b,d,lift), Skin(b,c,lift),
                    Normal(a,c), Normal(a,d), Normal(b,d), Normal(b,c), colour, metallic, glow);
            }
        }

        private void AddHull(int start, Sector sector, int index)
        {
            var shell = new MeridianVisualMesh();
            var fittings = new MeridianVisualMesh();
            for (int theta = start; theta < sector.End; theta++)
            for (int phi = 0; phi < 360; phi += 6)
            {
                if (sector.OpensAt(theta, phi))
                    continue;
                Color32 baseTone = phi is >= 42 and < 138 or >= 222 and < 318 ? Armour : Graphite;
                Plate(shell, theta, theta + 1, phi, phi + 6, 0, baseTone);
            }

            int bay = 0;
            for (int theta = start; theta < sector.End; theta += 6, bay++)
            {
                float t0 = theta + 0.28f, t1 = Mathf.Min(sector.End - 0.28f, theta + 5.72f);
                if (t0 >= t1)
                    continue;
                Color32 top = Color32.Lerp(Armour, Pale, (0.10f + ((bay * 29 + index * 17) % 31) / 49f));
                if (bay % 5 == 2)
                    top = Color32.Lerp(top, Graphite, 0.26f);
                // Replace silhouette-breaking primitives with a hierarchy of curved armour tiles.
                Plate(fittings, t0, t1, 44, 75, 0.46f, top);
                Plate(fittings, t0 + .11f, t1 - .11f, 77, 103, 0.51f, top);
                Plate(fittings, t0, t1, 106, 135, 0.36f, top);
                Plate(fittings, t0, t1, 224, 252, 0.34f, top);
                Plate(fittings, t0 + .16f, t1 - .14f, 255, 288, 0.43f, top);
                Plate(fittings, t0, t1, 292, 317, 0.35f, top);
                Plate(fittings, t0, t1, 6, 29, 0.31f, Color32.Lerp(Armour, top, .61f));
                Plate(fittings, t0, t1, 335, 354, 0.33f, Armour);
                Plate(fittings, t0, t1, 34, 41, 0.69f, bay % 3 == 0 ? sector.Accent : Steel);
                Plate(fittings, t0, t1, 320, 325, 0.55f, bay % 3 == 0 ? sector.Accent : Steel);
                Plate(fittings, t0, t1, 140, 146, .47f, Steel);
                Plate(fittings, t0, t1, 212, 219, .50f, Steel);

                float mid = (t0 + t1) * 0.5f;
                bool overlapsEntrance = sector.HalfWidth > 0 && t1 > sector.Heading - sector.HalfWidth - 1
                    && t0 < sector.Heading + sector.HalfWidth + 1;
                if (!overlapsEntrance)
                {
                    Plate(fittings, t0, t1, 150, 163, .47f, Color32.Lerp(Armour, Graphite, .42f));
                    Plate(fittings, t0, t1, 165, 176, .32f, Color32.Lerp(Armour, Graphite, .60f));
                    Plate(fittings, t0, t1, 182, 198, .32f, Color32.Lerp(Armour, Graphite, .52f));
                    Plate(fittings, t0, t1, 200, 210, .41f, ColourForBay(bay, sector.Accent));
                    for (int light = 0; light < 4; light++)
                    {
                        float along = Mathf.Lerp(t0 + .22f, t1 - .22f, light / 3f);
                        RoofUnit(fittings, along, 176.8f, new Vector3(.66f,.28f,.23f), light == 3 ? WarmLight : WhiteLight, .73f);
                    }
                }
                AddSectorEquipment(fittings, index, bay, mid, sector.Accent);
                RoofUnit(fittings, mid, 21, new Vector3(3.9f, 1.8f, 0.72f), Steel);
                if (bay % 3 != 1)
                    AddThermalRack(fittings, mid, (bay % 2 == 0) ? 61 : 119, index != 2);
                if (bay % 3 == 0)
                {
                    AddThermalRack(fittings, mid, 289, true);
                    RoofUnit(fittings, mid, 7, new Vector3(1.46f, .52f, .34f), WarmLight, .82f);
                    RoofUnit(fittings, mid, 144, new Vector3(1.46f, .52f, .25f), WhiteLight, .76f);
                }

                for (int signal = 0; signal < 5; signal++)
                {
                    float label = Mathf.Lerp(t0 + 0.23f, t1 - 0.23f, signal * 0.25f);
                    RoofUnit(fittings, label, 358, new Vector3(.69f,.31f,.20f),
                        (bay + signal * 7) % 7 == 1 ? WarmLight : signal % 3 == 0 ? Graphite : WhiteLight,
                        signal % 3 == 0 ? 0 : .58f);
                }
            }

            // Dark structural grooves, reinforced arches and a flush external service backbone.
            Plate(fittings, start, sector.End, 354.8f, 359.2f, .35f, Graphite);
            Plate(fittings, start, sector.End, 25f, 26.3f, .58f, Pale);
            Plate(fittings, start, sector.End, 330, 332.2f, .42f, Steel);
            foreach (float theta in new[] { start + 0.5f, sector.End - 0.54f })
            {
                Plate(fittings, theta - .27f, theta + .27f, 0, 360, .39f, Graphite);
                Plate(fittings, theta - .14f, theta + .14f, 32, 327, .63f, Steel);
            }

            Mount(shell, sector.Name + " · pressure hull");
            Mount(fittings, sector.Name + " · armour, radiators and lights");
        }

        private static Color32 ColourForBay(int bay, Color32 accent) =>
            bay % 3 == 0 ? Color32.Lerp(Graphite, accent, .59f) :
            Color32.Lerp(Armour, Graphite, .34f + ((bay * 13) % 17) * .017f);

        private static void AddSectorEquipment(MeridianVisualMesh mesh, int sector, int bay, float theta, Color32 accent)
        {
            if (sector == 3 && bay % 3 == 1)
            {
                RoofUnit(mesh, theta, 91, new Vector3(7.5f,4.0f,2.1f), Graphite);
                RoofUnit(mesh, theta, 91, new Vector3(6.8f,3.55f,2.8f), accent);
                for (int i = -2; i <= 2; i++)
                    RoofUnit(mesh, theta + i * .72f, 91, new Vector3(.38f,3.75f,3.06f), Steel);
            }
            else if (sector == 2 && bay % 3 == 0)
            {
                RoofUnit(mesh, theta, 85, new Vector3(6.5f,6.6f,1.76f), Armour);
                RoofUnit(mesh, theta, 84, new Vector3(5.52f,4.43f,2.31f), Steel);
                RoofUnit(mesh, theta, 100, new Vector3(5.84f,1.05f,1.47f), accent);
            }
            else if (sector == 4 && bay % 3 == 1)
            {
                Vector3 footing = Skin(theta, 78, .7f);
                Vector3 n = Normal(theta, 78);
                RoofUnit(mesh, theta, 78, new Vector3(4.0f,3.9f,1.7f), Graphite);
                mesh.Beam(footing, footing + n * 4.1f, .52f, .52f, Pale);
                Vector3 top = footing + n * 4.1f;
                Vector3 tangent = Vector3.Cross(n, Radial(theta));
                mesh.Beam(top - tangent * 1.8f, top + tangent * 1.8f, .23f, .29f, Steel);
                mesh.Box(top + n * .28f, Quaternion.LookRotation(n), new Vector3(.32f,.33f,.54f), RedLight, .08f, .5f, .89f);
            }
        }

        private static void RoofUnit(MeridianVisualMesh mesh, float theta, float phi, Vector3 size, Color32 colour,
            float glow = 0f)
        {
            Vector3 n = Normal(theta, phi);
            Vector3 tangent = Vector3.Cross(Radial(theta), Vector3.up).normalized;
            Quaternion frame = Quaternion.LookRotation(n, Vector3.Cross(n, tangent));
            mesh.Box(Skin(theta, phi, 0.65f) + n * size.z * 0.34f, frame, size, colour, 0.32f, 0.65f, glow);
        }

        private static void AddThermalRack(MeridianVisualMesh mesh, float theta, float phi, bool lightHousing)
        {
            RoofUnit(mesh, theta, phi, new Vector3(6.7f, 4.65f, .95f), Graphite);
            for (int i = -3; i <= 3; i++)
                RoofUnit(mesh, theta + i * .57f, phi, new Vector3(.56f, 4.07f, 1.23f), lightHousing ? Steel : Armour);
            RoofUnit(mesh, theta, phi - 6, new Vector3(6.3f, .64f, 1.17f), Steel);
            RoofUnit(mesh, theta, phi + 6, new Vector3(6.3f, .72f, 1.16f), Graphite);
        }

        private void AddHangar(Sector sector, int number)
        {
            var mesh = new MeridianVisualMesh();
            Vector3 radial = Radial(sector.Heading);
            Vector3 centre = radial * (Major - Tube);
            Vector3 inward = -radial;
            Quaternion frame = Quaternion.LookRotation(inward, Vector3.up);
            Vector3 side = frame * Vector3.right;
            float halfWidth = (Major - Tube + 0.6f) * Mathf.Sin(sector.HalfWidth * Mathf.Deg2Rad);
            float halfHeight = Skin(sector.Heading, 180f - sector.HalfHeight).y;
            float depth = sector.Depth;
            Vector3 rear = centre + radial * depth;
            float width = halfWidth * 2f, height = halfHeight * 2f;
            mesh.Box(rear, frame, new Vector3(width + 2f, height + 1.9f, 1.1f), Void, .9f);
            for (int sideIndex = -1; sideIndex <= 1; sideIndex += 2)
            {
                Vector3 wall = centre + side * halfWidth * sideIndex;
                Vector3 deck = centre + Vector3.up * halfHeight * sideIndex;
                mesh.Box(wall + radial * depth * .49f, frame, new Vector3(.63f, height + 1.35f, depth), Graphite, .16f);
                mesh.Box(deck + radial * depth * .49f, frame, new Vector3(width + 1.47f, .66f, depth + .4f), Graphite, .21f);
                mesh.Box(wall + inward * .66f, frame, new Vector3(1.18f, height + 2.78f, 1.72f), Pale, .42f);
                mesh.Box(deck + inward * .66f, frame, new Vector3(width + 1.86f, 1.43f, 1.81f), Armour, .44f);
                mesh.Box(deck + inward * 1.61f, frame, new Vector3(width + .30f, .25f, .13f), sector.Accent, .08f);
                for (int rib = 1; rib <= 4; rib++)
                {
                    Vector3 jamb = wall + radial * (rib * depth / 5f) - side * (sideIndex * .33f);
                    mesh.Box(jamb, frame, new Vector3(.78f, height - .36f, .86f), Steel, .28f);
                    mesh.Box(jamb + Vector3.up * (halfHeight * .56f) - side * (sideIndex * .47f), frame,
                        new Vector3(.17f, .42f, .94f), WarmLight, .07f, .2f, .93f);
                    Vector3 strip = deck + radial * (rib * depth / 5f) - Vector3.up * sideIndex * .39f;
                    mesh.Box(strip, frame, new Vector3(width * .86f, .23f, .44f), sideIndex > 0 ? WhiteLight : Steel, 0, .45f,
                        sideIndex > 0 ? .8f : 0);
                }

                Vector3 rim = centre + side * sideIndex * (halfWidth + .86f) + inward * 1.28f;
                for (int bar = -2; bar <= 2; bar++)
                {
                    mesh.Box(rim + Vector3.up * (bar * halfHeight * .31f), frame,
                        new Vector3(.64f, .36f, .14f), bar % 2 == 0 ? WarmLight : Graphite, 0, .65f, .30f);
                }
            }

            // The dark segmented bulkhead and light rails show actual depth from the observation camera.
            for (int x = -2; x <= 2; x++)
            {
                Vector3 bay = rear + side * (x * width * .184f) + inward * .64f;
                mesh.Box(bay, frame, new Vector3(width * .17f, height * .78f, .18f), Graphite, .25f);
                mesh.Box(bay + Vector3.up * (halfHeight * .64f) + inward * .13f, frame,
                    new Vector3(width * .12f, .14f, .11f), WhiteLight, 0, .3f, .76f);
            }

            Vector3 header = centre + Vector3.up * (halfHeight + 1.76f) + inward * .53f;
            mesh.Box(header, frame, new Vector3(7.5f, 2.65f, 1.03f), Graphite, .42f);
            Quaternion readingFrame = Quaternion.LookRotation(radial, Vector3.up);
            DrawDigits(mesh, header + inward * .57f, readingFrame, number + 1, 1.84f, Livery);
            // Lower floor rails and coloured service recesses anchor the depth in the unlit chamber.
            for (int sideIndex = -1; sideIndex <= 1; sideIndex += 2)
            {
                Vector3 rail = centre + side * (halfWidth * .66f * sideIndex) - Vector3.up * (halfHeight - .39f);
                mesh.Box(rail + radial * depth * .49f, frame, new Vector3(.3f,.11f,depth * .91f), Steel, 0, .56f, .15f);
                for (int lamp = 0; lamp < 5; lamp++)
                {
                    mesh.Box(rail + radial * (0.6f + lamp * depth * .18f) + Vector3.up * .072f, frame,
                        new Vector3(.19f,.047f,.76f), sideIndex > 0 ? WhiteLight : WarmLight, 0, .25f, .75f);
                }
                Vector3 vent = rear + side * (halfWidth + .19f) * sideIndex + inward * 1.07f;
                mesh.Box(vent, frame, new Vector3(1.17f,height * .62f,1.22f), Armour, .41f);
            }
            Mount(mesh, sector.Name + " · recessed internal hangar");
        }

        private static void DrawDigits(MeridianVisualMesh mesh, Vector3 centre, Quaternion frame,
            int digit, float height, Color32 paint)
        {
            // Seven segments, drawn as physical painted plates on the lintel.
            const int zero = 0b0111111;
            int bits = digit switch { 1 => 0b0000110, 2 => 0b1011011, 3 => 0b1001111, _ => 0b1100110 };
            DrawDigit(mesh, centre - frame * Vector3.right * (height * .39f), frame, zero, height, paint);
            DrawDigit(mesh, centre + frame * Vector3.right * (height * .39f), frame, bits, height, paint);
        }

        private static void DrawDigit(MeridianVisualMesh mesh, Vector3 centre, Quaternion frame, int bits,
            float height, Color32 paint)
        {
            for (int bit = 0; bit < 7; bit++)
            {
                if ((bits & (1 << bit)) == 0)
                    continue;
                bool horizontal = bit is 0 or 3 or 6;
                float x = horizontal ? 0f : bit is 1 or 2 ? .27f : -.27f;
                float y = bit switch { 0 => .47f, 3 => -.47f, 6 => 0, 1 or 5 => .25f, _ => -.25f };
                mesh.Box(centre + frame * new Vector3(x * height, y * height, 0), frame,
                    new Vector3(horizontal ? height * .48f : height * .085f, horizontal ? height * .085f : height * .40f, .037f),
                    paint, 0, .15f, .22f);
            }
        }

        private static void AddHub(MeridianVisualMesh mesh)
        {
            HubBand(mesh, -18, 4.2f, -13, 8.3f, Graphite);
            HubBand(mesh, -13, 8.3f, -8, 12.5f, Armour);
            HubBand(mesh, -8, 12.5f, -5, 14.7f, Pale);
            HubBand(mesh, -5, 14.7f, 5, 14.7f, Armour);
            HubBand(mesh, 5, 14.7f, 7, 13.1f, Pale);
            HubBand(mesh, 7, 13.1f, 11, 12.4f, Graphite);
            HubBand(mesh, 11, 12.4f, 12.5f, 9.0f, Armour);
            HubBand(mesh, 12.5f, 9, 16, 7.3f, Steel);
            HubBand(mesh, 16, 7.3f, 16.9f, 0f, Pale);
            HubBand(mesh, -18, 4.2f, -18.3f, 0f, Steel);
            for (int i = 0; i < 24; i++)
            {
                float angle = (i + .5f) * 15f;
                Vector3 r = Radial(angle);
                Quaternion facing = Quaternion.LookRotation(r, Vector3.up);
                mesh.Box(r * 14.65f + Vector3.up * 3.2f, facing, new Vector3(2.75f,.49f,.34f), WhiteLight, .06f, .6f, .78f);
                mesh.Box(r * 12.52f + Vector3.up * 9.1f, facing, new Vector3(1.92f,1.04f,.37f), i % 4 == 2 ? WarmLight : WhiteLight,
                    .14f, .7f, .66f);
                if (i % 6 == 0)
                {
                    Vector3 basePoint = r * 9.2f + Vector3.up * 12f;
                    Vector3 point = r * 10.1f + Vector3.up * (i % 12 == 0 ? 21.3f : 19.0f);
                    mesh.Beam(basePoint, point, .42f, .42f, Steel);
                    mesh.Box(point, Quaternion.identity, new Vector3(.47f,.49f,.42f), RedLight, .12f, .43f, .84f);
                }
            }
            mesh.Beam(Vector3.up * 16.8f, Vector3.up * 23.5f, 1.27f, 1.2f, Graphite);
            mesh.Beam(Vector3.up * 23.5f, Vector3.up * 25.2f, .36f, .31f, Livery, .5f);
        }

        private static void HubBand(MeridianVisualMesh mesh, float low, float bottom, float high, float top, Color32 paint)
        {
            for (int i = 0; i < 24; i++)
            {
                Vector3 a = Radial(i * 15f), b = Radial((i + 1) * 15f);
                Vector3 normal = (Radial((i + .5f) * 15f) * (high - low) + Vector3.up * (bottom - top)).normalized;
                // Keep the bottom cap outward when stepping downward.
                if (high < low)
                    normal = new Vector3(-normal.x, -normal.y, -normal.z);
                mesh.Quad(a * bottom + Vector3.up * low, b * bottom + Vector3.up * low,
                    b * top + Vector3.up * high, a * top + Vector3.up * high, normal, paint);
            }
        }

        private void AddTruss(float theta, int index)
        {
            var mesh = new MeridianVisualMesh();
            Vector3 line = Radial(theta);
            Vector3 side = Vector3.Cross(Vector3.up, line);
            Quaternion frame = Quaternion.LookRotation(line, Vector3.up);
            const int spans = 8;
            float x0 = 12.4f, x1 = Major - Tube + 2.4f;
            float piece = (x1 - x0) / spans;
            for (int bay = 0; bay < spans; bay++)
            {
                Vector3 a = line * (x0 + bay * piece);
                Vector3 b = a + line * piece;
                for (int signs = -1; signs <= 1; signs += 2)
                {
                    Vector3 edge = side * signs * 1.93f;
                    Vector3 top = Vector3.up * 2.2f;
                    mesh.Beam(a + edge + top, b + edge + top, .72f, .63f, Steel);
                    mesh.Beam(a + edge - top, b + edge - top, .8f, .64f, Armour);
                    mesh.Beam(a + edge - top, a + edge + top, .63f, .63f, Steel);
                    Vector3 diagonal = top * ((index + bay) % 2 == 0 ? 1f : -1f);
                    mesh.Beam(a + edge + diagonal, b + edge - diagonal, .41f, .46f, Pale);
                }
                mesh.Beam(a + side * 1.93f + Vector3.up * 2.2f, a - side * 1.93f + Vector3.up * 2.2f, .62f, .58f, Pale);
                mesh.Beam(a + side * 1.93f - Vector3.up * 2.2f, a - side * 1.93f - Vector3.up * 2.2f, .62f, .58f, Armour);
                mesh.Box(a + side * .76f, frame, new Vector3(1.15f,1.09f, piece * 1.01f), Graphite, .39f);
                if (bay % 2 == 0)
                    mesh.Box(a + Vector3.up * 2.62f, frame, new Vector3(.47f,.23f,1.25f), WhiteLight, .1f, .56f, .72f);
            }
            mesh.Box(line * x0, frame, new Vector3(7.2f,8.35f,5.6f), Armour, 1.34f);
            mesh.Box(line * (x1 + .21f), frame, new Vector3(8.67f,9.3f,4.2f), Steel, 1.11f);
            Mount(mesh, "Independent structural link " + (index + 1));
        }

        private void AddTrafficGuides()
        {
            var guides = new MeridianVisualMesh();
            for (int line = 0; line < 4; line++)
            {
                float radius = 50f - line * 6f;
                Vector3 height = Vector3.up * (9f - line * 6f);
                Color32 colour = Sectors[line].Accent;
                for (int i = 0; i < 72; i++)
                    guides.Beam(height + Radial(i * 5 + 0.9f) * radius, height + Radial(i * 5 + 3.8f) * radius,
                        .25f, .19f, colour, .63f);
            }
            Mount(guides, "Diagrammatic station traffic guides");
        }

        private void Mount(MeridianVisualMesh batch, string label)
        {
            var item = new GameObject(label);
            item.transform.SetParent(transform, false);
            Mesh mesh = batch.Build(label);
            owned.Add(mesh);
            item.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = item.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = metal;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private void OnDestroy()
        {
            foreach (Mesh mesh in owned)
                Destroy(mesh);
            Destroy(metal);
        }
    }
}
