using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using EternalGalaxy.World.Topology;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace EternalGalaxy
{
    internal sealed class HeliosSurvey : MonoBehaviour
    {
        internal const int RenderLayer = 31;
        private const double SecondsPerYear = 365.25636 * 86400;
        private const float RefreshSeconds = 15f;
        private const float SystemScale = 1.8f;
        private const float SystemDistance = 1110f;
        private const float LocalScale = 22000f;

        private readonly Dictionary<string, ArrivalServer.HeliosObject> frames = new();
        private readonly Dictionary<string, Transform> models = new();
        private readonly List<(string ParentId, LineRenderer Line)> plots = new();
        private readonly List<Object> owned = new();
        private ArrivalServer.HeliosSnapshot snapshot;
        private NewEdenMacroOrbitControls cameraControls;
        private Material lineMaterial;
        private Material rockMaterial;
        private Action close;
        private string focus;
        private float receivedAt;
        private bool connected;
        private Vector2 listScroll;

        internal void Initialize(Action onClose)
        {
            close = onClose;
            var target = new GameObject("Survey center").transform;
            target.SetParent(transform, false);

            var rig = new GameObject("Survey camera");
            rig.SetActive(false);
            rig.transform.SetParent(transform, false);
            var view = rig.AddComponent<Camera>();
            view.cullingMask = 1 << RenderLayer;
            view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = new Color(0.008f, 0.013f, 0.026f);
            view.nearClipPlane = 0.15f;
            view.farClipPlane = 3500f;
            view.fieldOfView = 53f;
            cameraControls = rig.AddComponent<NewEdenMacroOrbitControls>();
            cameraControls.SetTarget(target, 5f, 1600f);
            rig.SetActive(true);
            cameraControls.Configure(11f, 85f, OverControls, true);
            cameraControls.SetView(30f, 44f, SystemDistance, true);

            var lightObject = new GameObject("Survey illumination");
            lightObject.transform.SetParent(transform, false);
            lightObject.transform.localRotation = Quaternion.Euler(38f, -27f, 0f);
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.25f;
            light.cullingMask = 1 << RenderLayer;
            lineMaterial = MaterialFor(Shader.Find("Sprites/Default"), Color.white);
            rockMaterial = MaterialFor(Resources.Load<Shader>("Colony/ColonySurface"), new Color(0.66f, 0.58f, 0.48f));
            rockMaterial.SetFloat("_SurveyLight", 1f);
            StartCoroutine(Refresh());
        }

        private IEnumerator Refresh()
        {
            while (true)
            {
                bool geometry = snapshot == null;
                ArrivalServer.HeliosReply reply = null;
                yield return ArrivalServer.ReadHelios(geometry, value => reply = value);
                connected = reply?.system?.referenceFrames != null && reply.system.belts != null &&
                    reply.system.massiveBodies != null && reply.system.stations != null && reply.system.tracers != null &&
                    (!geometry || reply.orbitGuides != null);
                if (connected)
                {
                    bool first = snapshot == null;
                    bool epochChanged = first || snapshot.julianYearsFromEpoch != reply.system.julianYearsFromEpoch;
                    snapshot = reply.system;
                    if (epochChanged)
                        receivedAt = Time.unscaledTime;
                    frames.Clear();
                    foreach (var item in Bodies().Concat(snapshot.referenceFrames))
                        frames.Add(item.id, item);
                    if (first)
                        Build(reply.orbitGuides);
                }
                yield return new WaitForSecondsRealtime(RefreshSeconds);
            }
        }

        private IEnumerable<ArrivalServer.HeliosObject> Bodies() =>
            snapshot.massiveBodies.Concat(snapshot.stations).Concat(snapshot.tracers);

        private Material MaterialFor(Shader shader, Color color)
        {
            var material = new Material(shader);
            if (material.HasProperty("_Color"))
                material.color = color;
            owned.Add(material);
            return material;
        }

        private void Build(ArrivalServer.HeliosOrbitGuide[] guides)
        {
            foreach (var body in Bodies())
            {
                GameObject model;
                if (body.id == "MERIDIAN")
                {
                    model = MeridianStationBlockout.Create(transform, Vector3.zero, true);
                }
                else
                {
                    model = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    model.transform.SetParent(transform, false);
                    Destroy(model.GetComponent<Collider>());
                    bool star = body.id.StartsWith("Star_", StringComparison.Ordinal);
                    var material = MaterialFor(Resources.Load<Shader>(star ? "Colony/OrbitalBody" : "Colony/ColonySurface"),
                        BodyColor(body.id));
                    if (star)
                    {
                        material.SetFloat("_Style", 3f);
                        material.SetColor("_StarTint", BodyColor(body.id));
                    }
                    else
                        material.SetFloat("_SurveyLight", 1f);
                    if (body.id == "Planet_2")
                        material.mainTexture = Resources.Load<Texture2D>("Colony/EdenSurface");
                    model.GetComponent<Renderer>().sharedMaterial = material;
                }
                model.name = body.name;
                model.transform.localScale = Vector3.one * BodySize(body.id);
                SetRenderLayer(model.transform);
                models.Add(body.id, model.transform);
            }

            foreach (var guide in guides)
                AddPlot(guide.id, guide.parentId, guide.pointsAu, new Color(0.42f, 0.61f, 0.74f, 0.48f));
            foreach (var belt in snapshot.belts)
            {
                AddPlot(belt.id + " inner", belt.parent, BeltBand(belt, belt.minimumSemiMajorAxisAu),
                    new Color(0.65f, 0.47f, 0.34f, 0.62f));
                AddPlot(belt.id + " outer", belt.parent, BeltBand(belt, belt.maximumSemiMajorAxisAu),
                    new Color(0.65f, 0.47f, 0.34f, 0.62f));
                AddBeltParticles(belt);
            }
        }

        private static Color BodyColor(string id) => id switch
        {
            "Star_A" => new Color(1f, 0.91f, 0.72f),
            "Star_B" => new Color(1f, 0.69f, 0.36f),
            "Star_C" => new Color(1f, 0.49f, 0.36f),
            "Planet_1" => new Color(0.63f, 0.35f, 0.26f),
            "Planet_2" => Color.white,
            "Planet_3" => new Color(0.70f, 0.82f, 0.93f),
            "Planet_4" => new Color(0.58f, 0.31f, 0.32f),
            "Planet_5" => new Color(0.74f, 0.57f, 0.29f),
            "Planet_6" => new Color(0.48f, 0.70f, 0.86f),
            _ => new Color(0.69f, 0.66f, 0.63f)
        };

        private static float BodySize(string id) => id switch
        {
            "MERIDIAN" => 0.017f,
            "Moon_2_1" => 0.75f,
            _ when id.StartsWith("Star_", StringComparison.Ordinal) => 4f,
            _ when id.StartsWith("Planet_", StringComparison.Ordinal) => 2.5f,
            _ => 0.55f
        };

        internal static void SetRenderLayer(Transform root)
        {
            root.gameObject.layer = RenderLayer;
            foreach (Transform child in root)
                SetRenderLayer(child);
        }

        private void AddPlot(string name, string parent, ArrivalServer.HeliosVector[] offsets, Color color)
        {
            var lineObject = new GameObject(name + " guide") { layer = RenderLayer };
            lineObject.transform.SetParent(transform, false);
            var line = lineObject.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.loop = true;
            line.positionCount = offsets.Length;
            line.widthMultiplier = 0.10f;
            line.sharedMaterial = lineMaterial;
            line.startColor = line.endColor = color;
            line.shadowCastingMode = ShadowCastingMode.Off;
            plots.Add((parent, line));
            for (int i = 0; i < offsets.Length; i++)
                line.SetPosition(i, Project(offsets[i], SystemScale));
        }

        private static ArrivalServer.HeliosVector[] BeltBand(ArrivalServer.HeliosBelt belt, double radius)
        {
            var points = new ArrivalServer.HeliosVector[96];
            for (int i = 0; i < points.Length; i++)
                points[i] = BeltPoint(belt, radius, i * (2 * Math.PI / points.Length));
            return points;
        }

        private static ArrivalServer.HeliosVector BeltPoint(ArrivalServer.HeliosBelt belt, double radius, double angle)
        {
            double e = belt.meanEccentricity;
            double planar = Math.Sin(angle) * radius * Math.Sqrt(1 - e * e);
            double inclination = belt.meanInclinationDegrees * (Math.PI / 180);
            return new ArrivalServer.HeliosVector
            {
                x = radius * (Math.Cos(angle) - e),
                y = planar * Math.Cos(inclination),
                z = planar * Math.Sin(inclination)
            };
        }

        private readonly List<(Transform Root, string Parent)> beltClouds = new();

        private void AddBeltParticles(ArrivalServer.HeliosBelt belt)
        {
            const int count = 124;
            double width = belt.maximumSemiMajorAxisAu - belt.minimumSemiMajorAxisAu;
            var root = new GameObject(belt.name + " representative particles").transform;
            root.SetParent(transform, false);
            var random = new System.Random(2719 + beltClouds.Count);
            var vertices = new List<Vector3>(count * 6);
            var indices = new List<int>(count * 24);
            for (int i = 0; i < count; i++)
            {
                double radius = belt.minimumSemiMajorAxisAu + random.NextDouble() * width;
                if (belt.resonanceGapsAu?.Any(gap => Math.Abs(gap - radius) < width * 0.012) == true)
                    continue;
                Vector3 p = Project(BeltPoint(belt, radius, random.NextDouble() * (2 * Math.PI)), SystemScale);
                float size = 0.10f + (float)random.NextDouble() * 0.16f;
                int first = vertices.Count;
                vertices.AddRange(new[] { p + Vector3.up * size, p + Vector3.down * size,
                    p + Vector3.right * size, p + Vector3.forward * size,
                    p + Vector3.left * size, p + Vector3.back * size });
                for (int j = 0; j < 4; j++)
                {
                    int a = first + 2 + j;
                    int b = first + 2 + (j + 1) % 4;
                    indices.AddRange(new[] { first, b, a, first + 1, a, b });
                }
            }

            var mesh = new Mesh { name = belt.name + " rock field" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateNormals();
            owned.Add(mesh);
            root.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            root.gameObject.AddComponent<MeshRenderer>().sharedMaterial = rockMaterial;
            SetRenderLayer(root);
            beltClouds.Add((root, belt.parent));
        }

        private static Vector3 Project(ArrivalServer.HeliosVector point, float scale) =>
            new((float)(point.x * scale), (float)(point.z * scale), (float)(point.y * scale));

        private static Vector3 FromOrigin(ArrivalServer.HeliosObject item, ArrivalServer.HeliosObject origin,
            double elapsedYears, float scale)
        {
            var position = item.positionAu;
            var velocity = item.velocityAuPerYear;
            var originPosition = origin?.positionAu;
            var originVelocity = origin?.velocityAuPerYear;
            return new Vector3(
                Component(position.x, originPosition?.x, velocity.x, originVelocity?.x, elapsedYears, scale),
                Component(position.z, originPosition?.z, velocity.z, originVelocity?.z, elapsedYears, scale),
                Component(position.y, originPosition?.y, velocity.y, originVelocity?.y, elapsedYears, scale));
        }

        private static float Component(double position, double? origin, double speed, double? originSpeed,
            double elapsedYears, float scale) =>
            (float)(((position - (origin ?? 0)) + (speed - (originSpeed ?? 0)) * elapsedYears) * scale);

        private void LateUpdate()
        {
            if (snapshot == null)
                return;

            double elapsed = Math.Min(RefreshSeconds, Time.unscaledTime - receivedAt) / SecondsPerYear;
            frames.TryGetValue(focus ?? "ABC", out var origin);
            bool local = focus is "Planet_2" or "Moon_2_1" or "MERIDIAN";
            float scale = local ? LocalScale : SystemScale;
            foreach (var pair in models)
            {
                Vector3 position = FromOrigin(frames[pair.Key], origin, elapsed, scale);
                pair.Value.localPosition = position;
                bool overlapsFocus = focus != null && models.ContainsKey(focus) && pair.Key != focus &&
                    !local && position.magnitude < (BodySize(focus) + BodySize(pair.Key)) * 0.6f;
                pair.Value.gameObject.SetActive(position.sqrMagnitude < 1350f * 1350f && !overlapsFocus &&
                    (local || pair.Key == focus || (pair.Key != "MERIDIAN" && pair.Key != "Moon_2_1")));
            }

            foreach (var plot in plots)
            {
                bool show = !local || plot.ParentId == "Planet_2";
                plot.Line.enabled = show;
                if (!show)
                    continue;
                plot.Line.transform.localPosition = FromOrigin(frames[plot.ParentId], origin, elapsed, scale);
                plot.Line.transform.localScale = Vector3.one * (scale / SystemScale);
                plot.Line.widthMultiplier = Mathf.Lerp(0.09f, 0.70f, Mathf.InverseLerp(30, SystemDistance, cameraControls.Distance));
            }

            foreach (var belt in beltClouds)
            {
                belt.Root.gameObject.SetActive(!local);
                if (!local)
                    belt.Root.localPosition = FromOrigin(frames[belt.Parent], origin, elapsed, scale);
            }
        }

        private static Rect Panel()
        {
            Rect safe = Screen.safeArea;
            return new Rect(safe.xMin + 8, Screen.height - safe.yMax + 8, Mathf.Min(270, safe.width * 0.40f),
                Mathf.Min(500, safe.height - 16));
        }

        private static bool OverControls(Vector2 point) =>
            Panel().Contains(new Vector2(point.x, Screen.height - point.y));

        private void OnGUI()
        {
            Rect safe = Screen.safeArea;
            if (Time.smoothDeltaTime > 0)
                GUI.Box(new Rect(safe.center.x - 50, Screen.height - safe.yMax + 8, 100, 25),
                    $"{Mathf.RoundToInt(1f / Time.smoothDeltaTime)} FPS");
            GUILayout.BeginArea(Panel(), GUI.skin.box);
            GUILayout.Label("Гелиос · Эфемерида сервера");
            if (GUILayout.Button("Закрыть обзор") || (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape))
            {
                GUILayout.EndArea();
                gameObject.SetActive(false);
                close?.Invoke();
                Destroy(gameObject);
                return;
            }

            if (snapshot == null)
                GUILayout.Label(connected ? "Загрузка…" : "Ожидаем серверную геометрию Гелиоса.");
            else
            {
                if (!connected || Time.unscaledTime - receivedAt > RefreshSeconds * 2.5f)
                    GUILayout.Label("Показан последний полученный снимок");
                GUILayout.Label($"Эпоха + {snapshot.julianYearsFromEpoch:F8} ю. г.");
                GUILayout.Label("Размеры объектов увеличены. Пояса условны.");
                if (GUILayout.Button("Вся система"))
                    FocusOn(null, SystemDistance);
                listScroll = GUILayout.BeginScrollView(listScroll);
                foreach (var body in Bodies())
                    if (GUILayout.Button(body.name))
                        FocusOn(body.id, body.id == "MERIDIAN" ? 11f : 20f);
                foreach (var belt in snapshot.belts)
                    if (GUILayout.Button(belt.name))
                        FocusOn(belt.parent, Mathf.Clamp((float)belt.maximumSemiMajorAxisAu * 4f, 17f, 400f));
                GUILayout.EndScrollView();
            }
            GUILayout.EndArea();
        }

        private void FocusOn(string id, float zoom)
        {
            focus = id;
            cameraControls.SetView(30f, 44f, zoom);
        }

        private void OnDestroy()
        {
            foreach (Object item in owned)
                Destroy(item);
        }
    }
}
