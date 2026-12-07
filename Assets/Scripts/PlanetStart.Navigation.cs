using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

namespace EternalGalaxy
{
    public sealed partial class PlanetStart
    {
        private const float WalkMinX = -29f;
        private const float WalkMaxX = 29f;
        private const float WalkMinZ = -28f;
        private const float WalkMaxZ = 34f;
        private const string RoutePreference = "new-eden.show-route";
        private const float MarkerSpacing = 1.12f;
        private static readonly Rect EskinPanel = new Rect(99, 141, 245, 158);
        private static readonly Color ServerOnline = new Color32(75, 235, 123, 255);
        private static readonly Color ServerOffline = new Color32(251, 100, 91, 255);

        private NavMeshPath groundPath;
        private readonly List<Vector3> routePoints = new List<Vector3>(256);
        private readonly List<int> routeIndices = new List<int>(384);
        private NavMeshData groundNavMesh;
        private NavMeshDataInstance groundNavInstance;
        private NavMeshQueryFilter groundFilter;
        private AsyncOperation groundBake;
        private Mesh routeMesh;
        private Material routeMaterial;
        private MeshRenderer routeRenderer;
        private Transform routeAnchor;
        private Vector3 previousRouteStart;
        private Vector3 previousRouteEnd;
        private float refreshRouteAt;
        private float routeDistance;
        private bool routeFound;
        private bool goalNearby;
        private bool showRoute;
        private bool eskinOpen;
        private bool serverReachable;
        private Texture2D serverRing;
        private float updateProgress = -1f;
        private bool updateDownloaded;
        private string updateMessage;
#if UNITY_ANDROID && ETERNAL_GALAXY_LAN_ALPHA && !UNITY_EDITOR
        private ArrivalClientUpdate.Release clientUpdate;
#endif
        private GUIStyle eskinCaption;

        private void PrepareGroundNavigation(Transform outpost)
        {
            groundPath = new NavMeshPath();
            showRoute = PlayerPrefs.GetInt(RoutePreference, 1) != 0;
            var sources = new List<NavMeshBuildSource>();
            NavMeshBuilder.CollectSources(outpost, Physics.DefaultRaycastLayers, NavMeshCollectGeometry.PhysicsColliders,
                0, new List<NavMeshBuildMarkup>(), sources);

            var settings = NavMesh.GetSettingsByID(0);
            settings.agentRadius = 0.34f;
            settings.agentHeight = 1.8f;
            settings.agentClimb = 0.28f;
            settings.agentSlope = 45f;
            settings.overrideVoxelSize = true;
            settings.voxelSize = 0.14f;

            var bounds = new Bounds(
                new Vector3((WalkMinX + WalkMaxX) * 0.5f, 4f, (WalkMinZ + WalkMaxZ) * 0.5f),
                new Vector3(WalkMaxX - WalkMinX, 18f, WalkMaxZ - WalkMinZ));
            groundFilter = new NavMeshQueryFilter { agentTypeID = settings.agentTypeID, areaMask = NavMesh.AllAreas };
            groundNavMesh = new NavMeshData(settings.agentTypeID) { name = "New Eden pedestrian routes" };
            groundBake = NavMeshBuilder.UpdateNavMeshDataAsync(groundNavMesh, settings, sources, bounds);

            var route = new GameObject("Eskin ground route");
            route.transform.SetParent(transform, false);
            routeMesh = new Mesh { name = "Eskin route chevrons" };
            routeMesh.MarkDynamic();
            route.AddComponent<MeshFilter>().sharedMesh = routeMesh;
            routeMaterial = new Material(Resources.Load<Shader>("Colony/RouteMarkers"));
            routeRenderer = route.AddComponent<MeshRenderer>();
            routeRenderer.sharedMaterial = routeMaterial;
            routeRenderer.shadowCastingMode = ShadowCastingMode.Off;
            routeRenderer.receiveShadows = false;
            routeRenderer.enabled = false;
        }

        private bool TryNavigationGoal(out Transform anchor, out string name, out float labelHeight)
        {
            if (edenDestination != null)
            {
                anchor = edenDestination.Anchor;
                name = edenDestination.Name;
                labelHeight = 2.15f;
                return true;
            }
            if (NearestSite(true, float.PositiveInfinity) is { } site)
            {
                anchor = site.Anchor;
                name = site.Name;
                labelHeight = site.LabelHeight;
                return true;
            }
            anchor = null;
            name = null;
            labelHeight = 0f;
            return false;
        }

        private void UpdateGroundRoute()
        {
            if (groundBake != null && groundBake.isDone)
            {
                groundNavInstance = NavMesh.AddNavMeshData(groundNavMesh);
                groundBake = null;
            }

            bool hasGoal = TryNavigationGoal(out Transform goal, out _, out _);
            Vector3 start = walker.transform.position;
            goalNearby = hasGoal && (goal.position - start).sqrMagnitude <= InteractionRange * InteractionRange;
            if (!showRoute || !hasGoal || goalNearby || !groundNavInstance.valid)
            {
                routeAnchor = null;
                routeFound = false;
                routeRenderer.enabled = false;
                return;
            }

            Vector3 end = goal.position;
            bool moved = (start - previousRouteStart).sqrMagnitude > 0.36f
                || (end - previousRouteEnd).sqrMagnitude > 0.36f;
            if (goal != routeAnchor || (moved && Time.unscaledTime >= refreshRouteAt))
            {
                routeAnchor = goal;
                previousRouteStart = start;
                previousRouteEnd = end;
                refreshRouteAt = Time.unscaledTime + 0.25f;
                routeFound = NavMesh.SamplePosition(start, out NavMeshHit origin, 1.1f, groundFilter)
                    && NavMesh.SamplePosition(end, out NavMeshHit destination, InteractionRange, groundFilter)
                    && NavMesh.CalculatePath(origin.position, destination.position, groundFilter, groundPath)
                    && groundPath.status == NavMeshPathStatus.PathComplete;
                if (routeFound)
                    RebuildRouteMarkers(groundPath.corners);
            }

            routeRenderer.enabled = routeFound && routeMesh.vertexCount > 0
                && activeDialogue == null && edenOpen == null && !edenMapOpen;
        }

        private void RebuildRouteMarkers(Vector3[] corners)
        {
            routePoints.Clear();
            routeIndices.Clear();
            routeDistance = 0f;
            float nextMarker = 1.15f;
            for (int i = 1; i < corners.Length; i++)
            {
                Vector3 from = corners[i - 1];
                Vector3 segment = corners[i] - from;
                float length = segment.magnitude;
                if (length < 0.01f)
                    continue;

                Vector3 direction = segment / length;
                for (; nextMarker <= length; nextMarker += MarkerSpacing)
                {
                    if (i == corners.Length - 1 && length - nextMarker < 0.35f)
                        break;
                    AddRouteMarker(from + direction * nextMarker, direction);
                }
                nextMarker -= length;
                routeDistance += length;
            }

            routeMesh.Clear();
            routeMesh.SetVertices(routePoints);
            routeMesh.SetTriangles(routeIndices, 0);
        }

        private void AddRouteMarker(Vector3 position, Vector3 direction)
        {
            if (Physics.Raycast(position + Vector3.up * 0.58f, Vector3.down, out RaycastHit floor, 1.2f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && floor.collider != walker)
                position.y = floor.point.y;

            Vector3 forward = new Vector3(direction.x, 0, direction.z).normalized;
            Vector3 cross = Vector3.Cross(Vector3.up, forward);
            Vector3 center = position + Vector3.up * 0.10f;
            int vertex = routePoints.Count;
            routePoints.Add(center + forward * 0.25f);
            routePoints.Add(center + cross * 0.25f - forward * 0.13f);
            routePoints.Add(center + cross * 0.17f - forward * 0.22f);
            routePoints.Add(center + forward * 0.07f);
            routePoints.Add(center - cross * 0.17f - forward * 0.22f);
            routePoints.Add(center - cross * 0.25f - forward * 0.13f);
            for (int i = 1; i < 5; i++)
            {
                routeIndices.Add(vertex);
                routeIndices.Add(vertex + i);
                routeIndices.Add(vertex + i + 1);
            }
        }

        private IEnumerator WatchServer()
        {
            var interval = new WaitForSecondsRealtime(6f);
#if UNITY_ANDROID && ETERNAL_GALAXY_LAN_ALPHA && !UNITY_EDITOR
            float nextUpdateCheck = 0f;
#endif
            while (true)
            {
                yield return ArrivalServer.EntryMode(_ => SetServerReachability(true), _ => SetServerReachability(false), 3);
#if UNITY_ANDROID && ETERNAL_GALAXY_LAN_ALPHA && !UNITY_EDITOR
                if (serverReachable && updateProgress < 0f && !updateDownloaded && Time.realtimeSinceStartup >= nextUpdateCheck)
                {
                    nextUpdateCheck = Time.realtimeSinceStartup + 24f;
                    yield return ArrivalClientUpdate.Find(release => clientUpdate = release);
                }
#endif
                yield return interval;
            }
        }

        private void SetServerReachability(bool reachable)
        {
            if (serverReachable != reachable)
                AddSystemLine(reachable ? "Связь с сервером установлена." : "Связь с сервером потеряна.");
            serverReachable = reachable;
        }

        private void HandleEskin()
        {
            if (!eskinPlacement.Drag(eskinPlacement.Area))
                return;
            eskinOpen = false;
            SetChatOpen(!chatOpen);
        }

        private void DrawEskin()
        {
            Rect buttonArea = eskinPlacement.Area;
            if (Event.current.type == EventType.Repaint)
            {
                DrawHudCard(buttonArea, chatOpen ? Aqua : default);
                if (serverRing == null)
                    serverRing = MakeControlDisc(true);
                Color previous = GUI.color;
                GUI.color = serverReachable ? ServerOnline : ServerOffline;
                GUI.DrawTexture(buttonArea, serverRing);
                GUI.color = previous;
                if (updateProgress >= 0f)
                    DrawDownloadArc(buttonArea.center, Mathf.Clamp01(updateProgress));
                if (updateDownloaded)
                {
                    var alert = new Rect(buttonArea.xMax - 17, buttonArea.y - 2, 20, 20);
                    FillPanel(alert, DialogueBrass);
                    GUI.Label(alert, "!", hudPrimaryText);
                }

                Color icon = Aqua;
                Vector2 center = buttonArea.center + Vector2.up * -7f;
                var left = center + Vector2.left * 16;
                var right = center + Vector2.right * 16;
                var top = center + Vector2.up * -8;
                var bottom = center + Vector2.up * 8;
                DrawCompassLine(left, top, 1.75f, icon);
                DrawCompassLine(top, right, 1.75f, icon);
                DrawCompassLine(right, bottom, 1.75f, icon);
                DrawCompassLine(bottom, left, 1.75f, icon);
                FillPanel(new Rect(center.x - 3, center.y - 3, 6, 6), icon);
                eskinCaption ??= new GUIStyle(hudSmall) { alignment = TextAnchor.MiddleCenter };
                eskinCaption.normal.textColor = chatOpen ? icon : Color.white;
                GUI.Label(new Rect(buttonArea.x, buttonArea.y + 35, buttonArea.width, 22), "Эскин", eskinCaption);
            }
            if (!eskinOpen)
                return;

            DrawHudCard(EskinHitArea(), Aqua);
            GUI.Label(new Rect(111, 148, 221, 21), serverReachable ? "Сервер в сети" : "Сервер недоступен", hudSmall);
            GUI.Label(new Rect(111, 173, 190, 25), "Навигатор EGO", dialogueTitle);
            if (DrawHudButton(new Rect(304, 172, 28, 27), "×"))
                eskinOpen = false;
            if (inAcademyFlight)
            {
                GUI.Label(new Rect(111, 203, 221, 23), $"Курс · {shipHeading:0}°", dialogueText);
                GUI.Label(new Rect(111, 229, 221, 21), $"До маяка · {Vector3.Distance(trainingShip.localPosition, FlightTarget):0} м", hudCaption);
                if (DrawHudButton(new Rect(111, 258, 221, 32), "Карта системы"))
                {
                    eskinOpen = false;
                    orbitalMapOpen = true;
                }
                DrawEskinUpdate();
                return;
            }
            bool hasGoal = TryNavigationGoal(out _, out string name, out _);
            GUI.Label(new Rect(111, 203, 221, 23), hasGoal ? name : "Нет активной цели", dialogueText);
            string status = !hasGoal ? "Выберите место на карте."
                : goalNearby ? "Цель рядом"
                : !showRoute ? "Маршрут скрыт"
                : groundBake != null ? "Строю карту района…"
                : routeFound ? $"{routeDistance:0} м по маршруту" : "Проход не найден";
            GUI.Label(new Rect(111, 229, 221, 21), status, hudCaption);
            if (DrawHudButton(new Rect(111, 258, 221, 32), showRoute ? "Скрыть маршрут" : "Показать маршрут"))
            {
                showRoute = !showRoute;
                PlayerPrefs.SetInt(RoutePreference, showRoute ? 1 : 0);
                routeAnchor = null;
            }
            DrawEskinUpdate();
        }

        private Rect EskinHitArea()
        {
            Rect panel = EskinPanel;
#if UNITY_ANDROID && ETERNAL_GALAXY_LAN_ALPHA && !UNITY_EDITOR
            if (clientUpdate != null || updateDownloaded || updateProgress >= 0f)
                panel.yMin -= 37f;
#endif
            return panel;
        }

        private static void DrawDownloadArc(Vector2 center, float progress)
        {
            const int segments = 28;
            const float radius = 34f;
            Vector2 previous = center + Vector2.down * radius;
            float angle = Mathf.PI * 2f * progress;
            for (int i = 1; i <= segments * progress + 1f && i <= segments; i++)
            {
                float step = Mathf.Min(angle, i * Mathf.PI * 2f / segments);
                var point = center + new Vector2(Mathf.Sin(step), -Mathf.Cos(step)) * radius;
                if (previous != point)
                    DrawCompassLine(previous, point, 2.4f, Aqua);
                previous = point;
            }
        }

        private void DrawEskinUpdate()
        {
#if UNITY_ANDROID && ETERNAL_GALAXY_LAN_ALPHA && !UNITY_EDITOR
            if (clientUpdate == null && !updateDownloaded && updateProgress < 0f)
                return;
            if (updateProgress >= 0f)
            {
                string status = updateProgress >= 1f ? "Проверяем APK…" : $"Загрузка · {updateProgress:P0}";
                GUI.Label(new Rect(111, 106, 221, 28), status, hudCaption);
                return;
            }
            string action = updateMessage ?? (updateDownloaded ? "Открыть загрузки" : "Скачать обновление");
            if (!DrawHudButton(new Rect(111, 112, 221, 29), action, primary: true))
                return;
            if (updateDownloaded)
            {
                if (!ArrivalClientUpdate.OpenDownloads())
                    updateMessage = "APK в «Загрузках» Android";
            }
            else if (clientUpdate.HasPackage && ArrivalClientUpdate.CanSaveDownload())
            {
                updateMessage = null;
                updateProgress = 0f;
                StartCoroutine(ArrivalClientUpdate.Download(clientUpdate, p => updateProgress = p, saved =>
                {
                    updateProgress = -1f;
                    updateDownloaded = saved;
                    updateMessage = saved ? null : "Повторить загрузку";
                }));
            }
            else
                Application.OpenURL("https://github.com/i-strannik-i/eternal-galaxy/releases");
#endif
        }

        private static Texture2D MakeControlDisc(bool outline)
        {
            const int size = 96;
            const float radius = 44f;
            const float thickness = 3.8f;
            var pixels = new Color32[size * size];
            var center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float distance = (new Vector2(x, y) - center).magnitude;
                float alpha = Mathf.Clamp01(outline ? thickness * 0.5f + 0.5f - Mathf.Abs(distance - radius) :
                    radius + 0.5f - distance);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
            }
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = outline ? "HUD ring" : "HUD disc" };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private void DisposeGroundNavigation()
        {
            if (groundBake != null && !groundBake.isDone)
                NavMeshBuilder.Cancel(groundNavMesh);
            if (groundNavInstance.valid)
                groundNavInstance.Remove();
            Destroy(groundNavMesh);
            Destroy(routeMesh);
            Destroy(routeMaterial);
            Destroy(serverRing);
            Destroy(joystickDisc);
        }
    }
}
