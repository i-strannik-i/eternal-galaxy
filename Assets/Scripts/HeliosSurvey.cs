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
    internal sealed partial class HeliosSurvey : MonoBehaviour
    {
        internal const int RenderLayer = 31;
        private const double SecondsPerYear = 365.25636 * 86400;
        private const float RefreshSeconds = 15f;
        private const float SystemScale = 1.8f;
        private const float SystemDistance = 2250f;
        private const float MaximumMapDistance = 2500f;
        private const float LocalScale = 22000f;
        private const float InnerSubsystemDistance = 19f;
        private const float OuterSubsystemDistance = 12f;
        internal const double KmPerAu = 149597870.7;
        private const float DetailDiameter = 5.3f;
        private const float SurveyFieldOfView = 53f;
        private readonly HeliosStarlight starlight = new();
        private Material skyMaterial;

        private readonly Dictionary<string, ArrivalServer.HeliosObject> frames = new();
        private readonly Dictionary<string, Transform> models = new();
        private readonly List<(string Id, string ParentId, LineRenderer Line)> plots = new();
        private readonly List<Object> owned = new();
        private ArrivalServer.HeliosSnapshot snapshot;
        internal IReadOnlyList<(string Id, string Name)> Catalog { get; private set; }
        private NewEdenMacroOrbitControls cameraControls;
        private Camera view;
        private Transform cameraTarget;
        private int stationSector = -1;
        private Action showNewEden;
        private Action showHangar;
        private Func<string, SpaceTargetActions> availableFlightOrders;
        private Func<string, SpaceTargetActions> unavailableFlightOrders;
        private Action<string, SpaceTargetActions> sendFlightOrder;
        private string selectedObject;
        private readonly ObjectEdgeMenu objectMenu = new();
        private ObjectEdgeMenu.Entry[] objectEntries;
        private Vector2? selectionStart;
        private bool startAtStation;
        private bool offline;
        private Transform routeMarker;
        private Vector3 routeModelScale;
        private Func<KernJourney> routeJourney;
        private Func<string, string> freightPlace;
        private string framedFreightLeg;
        private bool followingFreighter;
        private Func<bool> overlayOpen;
        private Action<Rect> drawEskin;
        private string detail;
        private bool widePhase;
        private string selectedBelt;
        private string selectedBeltName;
        private readonly Dictionary<string, Material> bodyMaterials = new();
        private readonly List<(Rect Area, string Id)> markerLabels = new();
        private Material lineMaterial;
        private Material rockMaterial;
        private Action close;
        private string focus;
        private float receivedAt;
        private bool connected;

        internal void Initialize(Action onClose, Action openNewEden, Action openHangar, bool openStation, bool localPreview = false)
        {
            close = onClose;
            showNewEden = openNewEden;
            showHangar = openHangar;
            startAtStation = openStation;
            offline = localPreview;
            cameraTarget = new GameObject("Survey center").transform;
            cameraTarget.SetParent(transform, false);

            var rig = new GameObject("Survey camera");
            rig.SetActive(false);
            rig.transform.SetParent(transform, false);
            view = rig.AddComponent<Camera>();
            view.cullingMask = 1 << RenderLayer;
            view.clearFlags = CameraClearFlags.Skybox;
            skyMaterial = MaterialFor(Resources.Load<Shader>("Colony/OrbitSky"), Color.white);
            skyMaterial.SetTexture("_GalacticMap", Resources.Load<Texture2D>("Colony/GalacticSky"));
            Quaternion galacticTilt = Quaternion.Euler(97f, 172f, -23f);
            skyMaterial.SetVector("_GalacticRotation",
                new Vector4(galacticTilt.x, galacticTilt.y, galacticTilt.z, galacticTilt.w));
            skyMaterial.SetFloat("_UseSkyStars", 1f);
            rig.AddComponent<Skybox>().material = skyMaterial;
            view.nearClipPlane = 0.15f;
            view.farClipPlane = 3500f;
            view.fieldOfView = SurveyFieldOfView;
            cameraControls = rig.AddComponent<NewEdenMacroOrbitControls>();
            cameraControls.SetTarget(cameraTarget, 4.1f, MaximumMapDistance);
            rig.SetActive(true);
            cameraControls.Configure(11f, 85f, OverControls, true);
            cameraControls.SetView(30f, 44f, SystemDistance, true);

            lineMaterial = MaterialFor(Shader.Find("Sprites/Default"), Color.white);
            rockMaterial = MaterialFor(Resources.Load<Shader>("Colony/HeliosTerrain"), new Color(.26f,.21f,.17f));
            rockMaterial.SetColor("_Secondary", new Color(.51f,.46f,.40f));
            rockMaterial.SetFloat("_Style", 3f);
            StartCoroutine(Refresh());
            if (!offline)
                StartCoroutine(RefreshTraffic());
        }

        internal void AttachFlightOrders(Func<string, SpaceTargetActions> available, Action<string, SpaceTargetActions> send,
            Func<string, SpaceTargetActions> unavailable)
        {
            availableFlightOrders = available;
            unavailableFlightOrders = unavailable;
            sendFlightOrder = send;
        }

        private string PickSurveyObject(Vector2 point)
        {
            Vector2 screen = new(point.x, Screen.height - point.y);
            float nearest = float.PositiveInfinity;
            string selected = null;
            foreach (var body in Bodies())
            {
                if (!models.TryGetValue(body.id, out Transform model) || (detail != null && detail != body.id))
                    continue;
                Vector3 centre = view.WorldToScreenPoint(model.position);
                if (centre.z <= view.nearClipPlane || centre.z >= view.farClipPlane)
                    continue;
                float radius = model.gameObject.activeInHierarchy ? Vector2.Distance(centre,
                    view.WorldToScreenPoint(model.position + view.transform.right * (model.lossyScale.x * .5f))) : 0f;
                float distance = Vector2.Distance(screen, centre);
                if (distance > Mathf.Max(19f, radius) || distance >= nearest)
                    continue;
                nearest = distance;
                selected = body.id;
            }
            return selected;
        }

        private void ReadSurveySelection()
        {
            Event input = Event.current;
            if (snapshot == null || input.button != 0)
                return;
            if (input.type == EventType.MouseDown)
                selectionStart = OverGui(input.mousePosition) ? null : input.mousePosition;
            else if (input.type == EventType.MouseUp && selectionStart is Vector2 start)
            {
                selectionStart = null;
                if ((input.mousePosition - start).sqrMagnitude <= 64f && !OverGui(input.mousePosition))
                {
                    string id = null;
                    foreach (var marker in markerLabels)
                        if (marker.Area.Contains(input.mousePosition))
                        {
                            id = marker.Id;
                            break;
                        }
                    id ??= PickSurveyObject(input.mousePosition);
                    if (id != null)
                    {
                        selectedObject = id;
                        if (objectEntries != null)
                            foreach (var entry in objectEntries)
                                if (entry.Id == id)
                                {
                                    objectMenu.Select(entry);
                                    break;
                                }
                        input.Use();
                    }
                }
            }
        }

        private IEnumerator Refresh()
        {
            while (true)
            {
                bool geometry = snapshot == null;
                ArrivalServer.HeliosReply reply = null;
                if (offline)
                    reply = ArrivalServer.OfflineHelios();
                else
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
                    {
                        Catalog = Bodies().Select(body => (body.id, BodyName(body)))
                            .Concat(snapshot.belts.Select(belt => (belt.id, belt.name))).ToArray();
                        objectEntries = Bodies().Select(body => new ObjectEdgeMenu.Entry(body.id, BodyName(body),
                            ObjectKind(body.id)))
                            .Concat(snapshot.belts.Select(belt => new ObjectEdgeMenu.Entry(belt.id, belt.name,
                                ObjectEdgeMenu.Kind.Belt))).ToArray();
                        Build(reply.orbitGuides);
                        if (startAtStation && models.ContainsKey("MERIDIAN"))
                            Inspect("MERIDIAN");
                        else if (offline)
                            FocusOn("AB", InnerSubsystemDistance, true);
                    }
                }
                if (offline)
                    yield break;
                yield return new WaitForSecondsRealtime(RefreshSeconds);
            }
        }

        private IEnumerable<ArrivalServer.HeliosObject> Bodies() =>
            snapshot.massiveBodies.Concat(snapshot.stations).Concat(snapshot.tracers);

        private static string BodyName(ArrivalServer.HeliosObject body) => body.id switch
        {
            "Planet_2" => "Новая Эдем",
            "Moon_2_1" => "Селена-II",
            _ => body.name
        };

        internal void FocusCatalogObject(string id)
        {
            if (frames.TryGetValue(id, out var body))
            {
                bool local = UsesLocalScale(id);
                float diameter = (float)(body.radiusKm * 2 * (local ? LocalScale : SystemScale) / KmPerAu);
                FocusOn(id, Mathf.Max(local ? 34f : 5f, diameter * 3f));
                selectedObject = id;
                return;
            }

            var belt = Array.Find(snapshot.belts, item => item.id == id);
            if (belt == null)
                return;
            FocusOn(belt.parent, Mathf.Clamp((float)belt.maximumSemiMajorAxisAu * 5.2f, 15f, 1500f));
            selectedObject = null;
            selectedBelt = belt.id;
            selectedBeltName = belt.name;
        }

        private ObjectEdgeMenu.Kind ObjectKind(string id)
        {
            if (snapshot.stations.Any(station => station.id == id))
                return ObjectEdgeMenu.Kind.Station;
            if (id.StartsWith("Star_", StringComparison.Ordinal))
                return ObjectEdgeMenu.Kind.Star;
            if (id.StartsWith("Planet_", StringComparison.Ordinal))
                return ObjectEdgeMenu.Kind.Planet;
            return id.StartsWith("Moon_", StringComparison.Ordinal)
                ? ObjectEdgeMenu.Kind.Moon : ObjectEdgeMenu.Kind.Tracer;
        }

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
                    model = MeridianStationVisual.Create(transform, Vector3.zero, true);
                    bodyMaterials.Add(body.id, model.GetComponent<MeridianStationVisual>().ExteriorMaterial);
                }
                else
                {
                    model = new GameObject(body.name);
                    model.transform.SetParent(transform, false);
                    bool star = body.id.StartsWith("Star_", StringComparison.Ordinal);
                    bool gas = body.id == "Planet_6";
                    bool rock = !star && body.radiusKm > 0 && body.radiusKm < 300;
                    var mesh = HeliosBodyModels.Create(body.id, models.Count + 11, rock, gas, star);
                    owned.Add(mesh);
                    model.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var surface = HeliosBodyModels.Surface(body.id);
                    var material = MaterialFor(Resources.Load<Shader>(star ? "Colony/OrbitalBody" : "Colony/HeliosTerrain"),
                        surface.baseColor);
                    if (star)
                    {
                        material.SetFloat("_Style", 3f);
                        material.SetColor("_StarTint", HeliosStarlight.Tint(body.id));
                        material.SetFloat("_Longitude", Array.IndexOf(HeliosStarlight.Ids, body.id) * .27f);
                    }
                    else
                    {
                        material.SetFloat("_Style", surface.style);
                        material.SetFloat("_Seed", models.Count + 11);
                        material.SetColor("_Secondary", surface.highlights);
                        if (body.id == "Planet_2")
                        {
                            material.SetTexture("_SurfaceMap", Resources.Load<Texture2D>("Colony/EdenSurface"));
                            material.SetTexture("_CloudMap", Resources.Load<Texture2D>("Colony/EdenClouds"));
                        }
                        bodyMaterials.Add(body.id, material);
                    }
                    var renderer = model.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial = material;
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                }
                model.name = body.name;
                SetRenderLayer(model.transform);
                models.Add(body.id, model.transform);
            }

            foreach (var guide in guides)
                AddPlot(guide.id, guide.parentId, guide.pointsAu, new Color(0.42f, 0.61f, 0.74f, 0.48f));
            foreach (var belt in snapshot.belts)
            {
                bool trojan = belt.librationCenters?.Length == 2;
                AddPlot(belt.id, belt.parent, BeltBand(belt, belt.minimumSemiMajorAxisAu, trojan ? 60 : 0),
                    new Color(.55f,.42f,.31f,.42f), !trojan);
                AddPlot(belt.id, belt.parent, BeltBand(belt, belt.maximumSemiMajorAxisAu, trojan ? -60 : 0),
                    new Color(.55f,.42f,.31f,.42f), !trojan);
                AddBeltParticles(belt);
            }
        }

        internal static void SetRenderLayer(Transform root)
        {
            root.gameObject.layer = RenderLayer;
            foreach (Transform child in root)
                SetRenderLayer(child);
        }

        private void AddPlot(string name, string parent, ArrivalServer.HeliosVector[] offsets, Color color, bool loop = true)
        {
            var lineObject = new GameObject(name + " guide") { layer = RenderLayer };
            lineObject.transform.SetParent(transform, false);
            var line = lineObject.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.loop = loop;
            line.positionCount = offsets.Length;
            line.widthMultiplier = 0.10f;
            line.sharedMaterial = lineMaterial;
            line.startColor = line.endColor = color;
            line.shadowCastingMode = ShadowCastingMode.Off;
            plots.Add((name, parent, line));
            for (int i = 0; i < offsets.Length; i++)
                line.SetPosition(i, Project(offsets[i], SystemScale));
        }

        private static ArrivalServer.HeliosVector[] BeltBand(ArrivalServer.HeliosBelt belt, double radius, float librationDegrees)
        {
            var points = new ArrivalServer.HeliosVector[96];
            for (int i = 0; i < points.Length; i++)
                points[i] = BeltPoint(belt, radius, librationDegrees == 0
                    ? i * (2 * Math.PI / points.Length)
                    : (librationDegrees - 23f + 46f * i / (points.Length - 1)) * Mathf.Deg2Rad);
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

        private readonly List<(string Id, Transform Root, string Parent, Material Material)> beltClouds = new();

        private void AddBeltParticles(ArrivalServer.HeliosBelt belt)
        {
            bool trojan = belt.librationCenters?.Length == 2;
            int count = trojan ? 460 : 310;
            double width = belt.maximumSemiMajorAxisAu - belt.minimumSemiMajorAxisAu;
            var root = new GameObject(belt.name + " rock field").transform;
            root.SetParent(transform, false);
            var random = new System.Random(2719 + beltClouds.Count);
            var vertices = new List<Vector3>();
            var indices = new List<int>();
            var variants = new (Vector3[] Points, int[] Indices)[6];
            for (int i = 0; i < variants.Length; i++)
            {
                Mesh rock = HeliosBodyModels.Create("Belt fragment", i+57, true, false, false, true);
                variants[i] = (rock.vertices, rock.triangles);
                Destroy(rock);
            }
            for (int i = 0; i < count; i++)
            {
                double radius = belt.minimumSemiMajorAxisAu + random.NextDouble() * width;
                if (belt.resonanceGapsAu?.Any(gap => Math.Abs(gap - radius) < width * .011) == true)
                    continue;
                double angle = trojan
                    ? ((i % 2 == 0 ? 60 : -60) + (random.NextDouble() - .5) * 46) * Mathf.Deg2Rad
                    : random.NextDouble() * 2 * Math.PI;
                Vector3 p = Project(BeltPoint(belt, radius, angle), SystemScale);
                p.y += (float)((random.NextDouble() - .5) * radius * SystemScale * .026);
                float size = (float)belt.maximumSemiMajorAxisAu * SystemScale *
                    Mathf.Lerp(.0012f, .007f, Mathf.Pow((float)random.NextDouble(), 2.4f));
                Quaternion rotation = Quaternion.Euler(i*87.7f, i*53.1f, i*39.7f);
                var shape = variants[i % variants.Length];
                foreach (int index in shape.Indices)
                    indices.Add(vertices.Count + index);
                foreach (Vector3 point in shape.Points)
                    vertices.Add(p + rotation * (point*size));
            }

            var mesh = new Mesh { name = belt.name + " porous fragments", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateNormals();
            owned.Add(mesh);
            root.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = root.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = new Material(rockMaterial);
            owned.Add(renderer.sharedMaterial);
            SetRenderLayer(root);
            beltClouds.Add((belt.id, root, belt.parent, renderer.sharedMaterial));
        }

        private static Vector3 Project(ArrivalServer.HeliosVector point, float scale) =>
            new((float)(point.x * scale), (float)(point.z * scale), (float)(point.y * scale));

        internal static Vector3 FromOrigin(ArrivalServer.HeliosObject item, ArrivalServer.HeliosObject origin,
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

            double elapsed = (offline ? Time.unscaledTime - receivedAt :
                Math.Min(RefreshSeconds, Time.unscaledTime - receivedAt)) / SecondsPerYear;
            frames.TryGetValue(focus ?? "ABC", out var origin);
            bool local = UsesLocalScale(focus);
            KernJourney freight = OrbitalJourney;
            if (freight != null)
            {
                string key = freight.legFrom + "/" + freight.legTo;
                if (framedFreightLeg != key)
                {
                    framedFreightLeg = key;
                    FocusOnFreighter();
                    frames.TryGetValue("MERIDIAN", out origin);
                    local = true;
                }
            }
            else
            {
                followingFreighter = false;
                framedFreightLeg = null;
            }
            bool inspecting = detail != null;
            float scale = local ? LocalScale : SystemScale;
            foreach (var pair in models)
            {
                var body = frames[pair.Key];
                bool station = pair.Key == "MERIDIAN";
                Vector3 position = FromOrigin(body, origin, elapsed, scale);
                float diameter = (float)(body.radiusKm * 2 * scale / KmPerAu);
                pair.Value.localPosition = inspecting && detail == pair.Key ? Vector3.zero : position;
                float size = inspecting ? station ? MeridianStationVisual.SurveyScale : DetailDiameter : diameter;
                pair.Value.localScale = Vector3.one * Mathf.Max(0.00001f, size);
                pair.Value.gameObject.SetActive(inspecting ? detail == pair.Key :
                    !station && diameter > cameraControls.Distance * .00018f && position.sqrMagnitude < 1350f*1350f);
                if (pair.Value.gameObject.activeSelf && bodyMaterials.TryGetValue(pair.Key, out Material material))
                {
                    LightFromStars(body, elapsed, material);
                }
            }

            UpdateFreightMarker(freight, origin, elapsed, scale);
            DrawTraffic(origin, scale, freight);
            UpdateSky(origin, elapsed, scale);
            Vector3 trojanAxis = FromOrigin(frames["Planet_6"], frames["ABC"], elapsed, 1f);
            float trojanRotation = Mathf.Atan2(trojanAxis.z, trojanAxis.x) * Mathf.Rad2Deg;
            Quaternion trojanOrientation = Quaternion.Euler(0, -trojanRotation, 0);
            foreach (var plot in plots)
            {
                bool inView = focus switch
                {
                    "AB" => plot.ParentId == "AB",
                    "C" => plot.ParentId == "C",
                    _ => !local || plot.ParentId == "Planet_2"
                };
                bool show = !inspecting && inView && (selectedBelt == null || plot.Id == selectedBelt);
                plot.Line.enabled = show;
                if (!show)
                    continue;
                plot.Line.transform.localPosition = FromOrigin(frames[plot.ParentId], origin, elapsed, scale);
                plot.Line.transform.localScale = Vector3.one * (scale / SystemScale);
                plot.Line.transform.localRotation = plot.Id == "Belt_2" ? trojanOrientation : Quaternion.identity;
                plot.Line.widthMultiplier = Mathf.Clamp(cameraControls.Distance * .00085f, .007f, 1.8f);
            }

            foreach (var belt in beltClouds)
            {
                bool filtered = focus is "AB" or "C" && belt.Parent != focus;
                bool visible = !inspecting && !local && !filtered && (selectedBelt == null || belt.Id == selectedBelt);
                belt.Root.gameObject.SetActive(visible);
                if (!visible)
                    continue;
                var parent = frames[belt.Parent];
                belt.Root.localPosition = FromOrigin(parent, origin, elapsed, scale);
                starlight.ApplyPositions(belt.Material);
                belt.Root.localRotation = belt.Id == "Belt_2" ? trojanOrientation : Quaternion.identity;
            }
        }

        internal void AttachCourier(Func<KernJourney> source, Func<string, string> place)
        {
            routeJourney = source;
            freightPlace = place;
        }

        internal void AttachEskin(Func<bool> isOpen, Action<Rect> draw)
        {
            overlayOpen = isOpen;
            drawEskin = draw;
        }

        private static bool UsesLocalScale(string id) => id is "Planet_2" or "Moon_2_1" or "MERIDIAN";

        private KernJourney OrbitalJourney
        {
            get
            {
                KernJourney trip = routeJourney?.Invoke();
                return trip?.status == "IN_TRANSIT" &&
                    (trip.orbitalCargo || KernNetwork.IsOrbital(trip.legFrom) || KernNetwork.IsOrbital(trip.legTo)) ? trip : null;
            }
        }

        private void FocusOnFreighter()
        {
            FocusOn("MERIDIAN", 17f, true);
            selectedObject = null;
            followingFreighter = true;
        }

        internal void InspectFreightTerminal(string location)
        {
            if (snapshot != null)
                Inspect(KernFrame(location));
            else
                StartCoroutine(InspectWhenReady(location));
        }

        private IEnumerator InspectWhenReady(string location)
        {
            float until = Time.unscaledTime + 12;
            while (snapshot == null && Time.unscaledTime < until)
                yield return null;
            if (snapshot != null)
                Inspect(KernFrame(location));
        }

        private static string KernFrame(string terminal) => terminal == KernNetwork.Meridian ? "MERIDIAN"
            : terminal == KernNetwork.Selena ? "Moon_2_1" : "Planet_2";

        private void UpdateFreightMarker(KernJourney trip, ArrivalServer.HeliosObject origin, double elapsed, float scale)
        {
            bool visible = detail == null && trip != null;
            if (routeMarker != null)
                routeMarker.gameObject.SetActive(visible);
            if (!visible)
                return;
            if (routeMarker == null)
            {
                routeMarker = KernVisual.Create(transform, Vector3.zero, 14f, true);
                routeModelScale = routeMarker.localScale;
                SetRenderLayer(routeMarker);
            }

            var from = FromOrigin(frames[KernFrame(trip.legFrom)], origin, elapsed, scale);
            var to = FromOrigin(frames[KernFrame(trip.legTo)], origin, elapsed, scale);
            float progress = trip.Progress(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() / 1000d);
            Vector3 offset = Vector3.up * ((Mathf.Sin(Mathf.PI * progress) * 9f + 1.5f) * scale / LocalScale);
            routeMarker.localPosition = Vector3.Lerp(from, to, progress) + offset;
            float size = Mathf.Clamp(cameraControls.Distance * (followingFreighter ? .29f : .022f), .73f, 43f);
            routeMarker.localScale = routeModelScale * (size / 14f);
            if ((to - from).sqrMagnitude > .00001f)
                routeMarker.localRotation = Quaternion.LookRotation(to - from);
            if (followingFreighter)
            {
                cameraTarget.localPosition = routeMarker.localPosition;
                cameraControls.RefreshTargetPosition();
            }
        }

        private void LightFromStars(ArrivalServer.HeliosObject body, double elapsed, Material material)
        {
            for (int i = 0; i < HeliosStarlight.Ids.Length; i++)
                starlight.SetSource(i, FromOrigin(frames[HeliosStarlight.Ids[i]], body, elapsed, 1f));
            starlight.Apply(material);
        }

        private void UpdateSky(ArrivalServer.HeliosObject origin, double elapsed, float scale)
        {
            for (int i = 0; i < HeliosStarlight.Ids.Length; i++)
            {
                string id = HeliosStarlight.Ids[i];
                var star = frames[id];
                Transform model = models[id];
                bool closeup = detail == id;
                float skyScale = detail != null ? 1f : scale;
                Vector3 position = FromOrigin(star, origin, elapsed, skyScale);
                Vector3 offset = closeup ? model.position - view.transform.position
                    : detail != null ? transform.TransformDirection(position)
                    : transform.TransformPoint(position) - view.transform.position;
                float radius = closeup ? DetailDiameter * .5f : (float)(star.radiusKm * skyScale / KmPerAu);
                starlight.SetSkyStar(i, offset, radius);
                starlight.SetPosition(i, transform.TransformPoint(position));
            }
            starlight.ApplySky(skyMaterial);
        }

        private void DrawMapMarkers()
        {
            Rect panel = Panel();
            Rect safe = Screen.safeArea;
            markerLabels.Clear();
            foreach (var body in Bodies())
            {
                Vector3 projected = view.WorldToScreenPoint(models[body.id].position);
                if (projected.z <= view.nearClipPlane || projected.z >= view.farClipPlane ||
                    !safe.Contains(new Vector2(projected.x, projected.y)))
                    continue;
                Vector2 pixel = new(projected.x, Screen.height - projected.y);
                if (panel.Contains(pixel))
                    continue;
                var name = new GUIContent(BodyName(body));
                Vector2 labelSize = mapLabel.CalcSize(name) + new Vector2(6f, 4f);
                float left = pixel.x + 7f;
                if (left + labelSize.x > safe.xMax)
                    left = pixel.x - 7f - labelSize.x;
                float top = Mathf.Clamp(pixel.y - labelSize.y * .5f,
                    Screen.height - safe.yMax, Screen.height - safe.yMin - labelSize.y);
                var area = new Rect(left, top, labelSize.x, labelSize.y);
                Color previous = GUI.color;
                bool star = body.id.StartsWith("Star_", StringComparison.Ordinal);
                bool selected = body.id == selectedObject;
                GUI.color = selected ? new Color(.49f, 1f, .9f)
                    : star ? HeliosStarlight.Tint(body.id) : new Color(.63f, .83f, .94f);
                float pointSize = selected ? 8f : star ? 6f : 4f;
                GUI.DrawTexture(new Rect(pixel.x - pointSize * .5f, pixel.y - pointSize * .5f, pointSize, pointSize),
                    Texture2D.whiteTexture);
                if (area.xMin >= safe.xMin && !area.Overlaps(panel) && !markerLabels.Any(marker => marker.Area.Overlaps(area)))
                {
                    markerLabels.Add((area, body.id));
                    GUI.Label(area, name, mapLabel);
                }
                GUI.color = previous;
            }
        }

        private void DrawMapScale()
        {
            bool local = UsesLocalScale(focus);
            double kilometresPerUnit = KmPerAu / (local ? LocalScale : SystemScale);
            Vector3 center = cameraTarget.position;
            float pixelsPerUnit = (view.WorldToScreenPoint(center + view.transform.right) -
                view.WorldToScreenPoint(center)).magnitude;
            double unit = local ? 1d : KmPerAu;
            double rough = 105 * kilometresPerUnit / (Mathf.Max(pixelsPerUnit, .0001f) * unit);
            double decade = Math.Pow(10, Math.Floor(Math.Log10(rough)));
            double firstDigit = rough / decade;
            double count = decade * (firstDigit >= 5 ? 5 : firstDigit >= 2 ? 2 : 1);
            float width = (float)(count * unit / kilometresPerUnit * pixelsPerUnit);
            Rect safe = Screen.safeArea;
            float right = safe.xMax - 26f;
            float y = Screen.height - safe.yMin - 24f;
            GUI.Box(new Rect(right - 115, y - 25, 115, 21), local ? $"{count:N0} км" : $"{count:G} а. е.");
            GUI.DrawTexture(new Rect(right - width, y, width, 2), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(right - width, y - 4, 2, 6), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(right - 2, y - 4, 2, 6), Texture2D.whiteTexture);
        }

        internal static float SurveyUiScale => Mathf.Clamp(Screen.safeArea.height / 640f, .65f, 1.8f);

        private GUIStyle surveyLabel;
        private GUIStyle surveyButton;
        private GUIStyle surveyTitle;
        private GUIStyle mapLabel;
        private Vector2 surveyScroll;

        private static Rect Panel()
        {
            Rect safe = Screen.safeArea;
            float scale = SurveyUiScale;
            return new Rect(safe.xMin + 8, Screen.height - safe.yMax + 8,
                Mathf.Min(278f * scale, safe.width * .42f), Mathf.Min(483f * scale, safe.height - 16f));
        }

        private void EnsureSurveyStyles()
        {
            surveyLabel ??= new GUIStyle(GUI.skin.label)
            {
                fontSize = 14, wordWrap = true, normal = { textColor = new Color(.85f, .92f, .97f) }
            };
            surveyTitle ??= new GUIStyle(surveyLabel) { fontStyle = FontStyle.Bold, fontSize = 16 };
            surveyButton ??= new GUIStyle(GUI.skin.button)
            {
                fontSize = 14, wordWrap = true, fixedHeight = 0f, padding = new RectOffset(7, 7, 6, 6)
            };
            mapLabel ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft };
            mapLabel.fontSize = Mathf.Max(12, Mathf.RoundToInt(13f * SurveyUiScale));
        }

        private bool SurveyButton(string text) => GUILayout.Button(text, surveyButton, GUILayout.MinHeight(31f));

        private bool OverControls(Vector2 point) => overlayOpen?.Invoke() == true ||
            OverGui(new Vector2(point.x, Screen.height - point.y));

        private bool OverGui(Vector2 point)
        {
            PlanetStart.ObjectMenuViewport(out Rect layout, out float scale);
            return Panel().Contains(point) || objectMenu.Contains((point - layout.position) / scale);
        }

        private void DrawObjectRail(Matrix4x4 previous)
        {
            if (objectEntries == null || !gameObject.activeSelf || overlayOpen?.Invoke() == true)
                return;
            Rect safe = PlanetStart.ObjectMenuViewport(out Rect layout, out float scale);
            GUI.matrix = Matrix4x4.TRS(layout.position, Quaternion.identity, new Vector3(scale, scale, 1));
            try
            {
                objectMenu.Draw(safe, objectEntries,
                    entry => SpaceTargetActions.Focus | (availableFlightOrders?.Invoke(entry.Id) ?? SpaceTargetActions.None),
                    (entry, action) =>
                    {
                        if (action == SpaceTargetActions.Focus)
                            FocusCatalogObject(entry.Id);
                        else
                            sendFlightOrder?.Invoke(entry.Id, action);
                    }, entry => unavailableFlightOrders?.Invoke(entry.Id) ?? SpaceTargetActions.None);
            }
            finally
            {
                GUI.matrix = previous;
            }
        }

        private void OnGUI()
        {
            if (overlayOpen?.Invoke() == true)
            {
                selectionStart = null;
                return;
            }
            ReadSurveySelection();
            EnsureSurveyStyles();
            if (snapshot != null && detail == null && Event.current.type == EventType.Repaint)
            {
                DrawMapMarkers();
                DrawMapScale();
            }
            DrawObjectRail(GUI.matrix);
            if (!gameObject.activeSelf)
                return;
            Rect panel = Panel();
            float scale = SurveyUiScale;
            Matrix4x4 matrix = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(new Vector3(panel.x, panel.y), Quaternion.identity, new Vector3(scale, scale, 1f));
            try
            {
                DrawSurveyPanel(new Rect(0f, 0f, panel.width / scale, panel.height / scale));
            }
            finally
            {
                GUI.matrix = matrix;
            }
        }

        private void DrawSurveyPanel(Rect area)
        {
            GUILayout.BeginArea(area, GUI.skin.box);
            if (drawEskin != null)
                drawEskin(GUILayoutUtility.GetRect(0f, 37f, GUILayout.ExpandWidth(true)));
            GUILayout.Label("Карта Гелиоса", surveyTitle);
            if (SurveyButton("Закрыть обзор") || (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape))
            {
                GUILayout.EndArea();
                gameObject.SetActive(false);
                close?.Invoke();
                Destroy(gameObject);
                return;
            }

            if (snapshot == null)
                GUILayout.Label("Загружаем карту…", surveyLabel);
            else
            {
                surveyScroll = GUILayout.BeginScrollView(surveyScroll, false, true);
                if (!offline && (!connected || Time.unscaledTime - receivedAt > RefreshSeconds * 2.5f))
                    GUILayout.Label("Показан последний полученный снимок", surveyLabel);
                if (OrbitalJourney is { } trip)
                {
                    string destination = freightPlace?.Invoke(trip.legTo);
                    GUILayout.Label(trip.cargo ? "«Керн» · доставка груза" : "«Керн» · перелёт", surveyTitle);
                    long seconds = Math.Max(0, trip.legEndUnix - DateTimeOffset.UtcNow.ToUnixTimeSeconds());
                    GUILayout.Label($"{destination} · {seconds} с", surveyLabel);
                    if (SurveyButton("К кораблю"))
                        FocusOnFreighter();
                }
                if (DrawSelectedObject())
                {
                    GUILayout.EndScrollView();
                    GUILayout.EndArea();
                    return;
                }
                if (detail != null)
                {
                    GUILayout.Label(BodyName(frames[detail]), surveyTitle);
                    if (detail == "MERIDIAN")
                    {
                        if (showHangar != null && SurveyButton("Осмотреть ангар изнутри"))
                        {
                            GUILayout.EndScrollView();
                            GUILayout.EndArea();
                            OpenHangar();
                            return;
                        }
                        DrawStationViews();
                    }
                    if (detail != "MERIDIAN" && !detail.StartsWith("Star_", StringComparison.Ordinal) &&
                        SurveyButton(widePhase ? "Освещённая сторона" : "Звезда и фаза"))
                        ViewBodyPhase(detail, !widePhase);
                    if (SurveyButton("Положение на орбите"))
                        FocusOn(detail, detail is "MERIDIAN" or "Moon_2_1" ? 65f : detail == "Planet_6" ? 155f : 20f);
                }
                else if (selectedBeltName != null)
                    GUILayout.Label(selectedBeltName, surveyTitle);
                if (SurveyButton("Вся система"))
                    FocusOn(null, SystemDistance);
                GUILayout.BeginHorizontal();
                if (SurveyButton("Подсистема AB"))
                    FocusOn("AB", InnerSubsystemDistance);
                if (SurveyButton("Подсистема C"))
                    FocusOn("C", OuterSubsystemDistance);
                GUILayout.EndHorizontal();
                if (SurveyButton("Окрестности Новой Эдем"))
                    FocusOn("Planet_2", 190f);
                GUILayout.EndScrollView();
            }
            GUILayout.EndArea();
        }

        private bool DrawSelectedObject()
        {
            string id = selectedObject;
            if (id == null || !frames.TryGetValue(id, out var body))
                return false;
            if (detail != id)
                GUILayout.Label(BodyName(body), surveyTitle);
            if (detail != id && SurveyButton("Осмотреть объект"))
                Inspect(id);
            if (id == "Planet_2" && showNewEden != null && SurveyButton("Новая Эдем с орбиты"))
            {
                gameObject.SetActive(false);
                showNewEden();
                Destroy(gameObject);
                return true;
            }
            return false;
        }

        private void FocusOn(string id, float zoom, bool immediate = false)
        {
            followingFreighter = false;
            view.fieldOfView = SurveyFieldOfView;
            cameraTarget.localPosition = Vector3.zero;
            cameraControls.SetTarget(cameraTarget, 4.1f, MaximumMapDistance);
            stationSector = -1;
            focus = id;
            widePhase = false;
            detail = selectedBelt = selectedBeltName = null;
            cameraControls.SetView(30f, 44f, zoom, immediate);
        }

        private void Inspect(string id)
        {
            FocusOn(id, 9.5f, true);
            detail = id;
            if (id == "MERIDIAN")
            {
                ViewStation(-1);
                return;
            }
            if (!id.StartsWith("Star_", StringComparison.Ordinal))
                ViewBodyPhase(id, false);
        }

        private void ViewBodyPhase(string id, bool includeStar)
        {
            var body = frames[id];
            Vector3 sunlight = Vector3.zero;
            float strongest = 0f;
            for (int i = 0; i < HeliosStarlight.Ids.Length; i++)
            {
                Vector3 offset = FromOrigin(frames[HeliosStarlight.Ids[i]], body, 0f, 1f);
                float flux = HeliosStarlight.Flux(i, offset);
                if (flux > strongest)
                {
                    strongest = flux;
                    sunlight = offset.normalized;
                }
            }

            // Offset from the source to frame both the crescent and its key star.
            Vector3 tangent = Vector3.Cross(sunlight, Vector3.up).normalized;
            if (includeStar)
                tangent = -tangent; // Keep the star on the side opposite the survey controls.
            widePhase = includeStar;
            float phaseFieldOfView = 2f * Mathf.Atan(Mathf.Tan(53f * Mathf.Deg2Rad) / view.aspect) * Mathf.Rad2Deg;
            view.fieldOfView = includeStar ? Mathf.Max(68f, phaseFieldOfView) : SurveyFieldOfView;
            float angle = (includeStar ? 133f : 52f) * Mathf.Deg2Rad;
            Vector3 viewpoint = (sunlight * Mathf.Cos(angle) + tangent * Mathf.Sin(angle)
                + Vector3.up * (includeStar ? .08f : .32f)).normalized;
            float longitude = Mathf.Atan2(viewpoint.z, viewpoint.x) * Mathf.Rad2Deg;
            float latitude = Mathf.Asin(viewpoint.y) * Mathf.Rad2Deg;
            float distance = id == "Planet_6" && !includeStar ? 7.6f : 9.5f;
            cameraControls.SetView(longitude, latitude, distance, !includeStar);
        }

        private void OpenHangar()
        {
            gameObject.SetActive(false);
            showHangar?.Invoke();
            Destroy(gameObject);
        }

        private void DrawStationViews()
        {
            if (stationSector != -1 && SurveyButton("Вся станция"))
                ViewStation(-1);
            if (stationSector != -2 && SurveyButton("Командный узел"))
                ViewStation(-2);
            GUILayout.Label(stationSector >= 0 ? MeridianStationVisual.Sectors[stationSector].Name : "Внутренние ангары", surveyLabel);
            for (int row = 0; row < 2; row++)
            {
                GUILayout.BeginHorizontal();
                for (int col = 0; col < 2; col++)
                {
                    int sector = row * 2 + col;
                    if (SurveyButton(MeridianStationVisual.Sectors[sector].Name))
                        ViewStation(sector);
                }
                GUILayout.EndHorizontal();
            }
        }

        private void ViewStation(int sector)
        {
            stationSector = sector;
            cameraTarget.localPosition = sector >= 0 ? MeridianStationVisual.SurveyHangarPoint(sector) : Vector3.zero;
            cameraControls.SetTarget(cameraTarget, sector == -1 ? 4.1f : .89f, 50f);
            if (sector == -1)
                cameraControls.SetView(31f, 38f, 6.18f, true);
            else if (sector == -2)
                cameraControls.SetView(12f, 32f, 2.92f, true);
            else
                cameraControls.SetView(MeridianStationVisual.Sectors[sector].Heading + 173f, 11f, 1.18f, true);
        }

        private void OnDestroy()
        {
            foreach (Object item in owned)
                Destroy(item);
        }
    }
}
