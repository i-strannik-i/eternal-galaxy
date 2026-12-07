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
        private static readonly Rect EskinButton = new Rect(24, 208, 64, 64);
        private static readonly Rect EskinPanel = new Rect(99, 174, 245, 139);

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

        private void DrawEskin()
        {
            if (DrawHudButton(EskinButton, "", eskinOpen))
                eskinOpen = !eskinOpen;
            if (Event.current.type == EventType.Repaint)
            {
                Color icon = eskinOpen ? new Color32(16, 43, 52, 255) : Aqua;
                Vector2 center = EskinButton.center + Vector2.up * -7f;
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
                eskinCaption.normal.textColor = eskinOpen ? icon : Color.white;
                GUI.Label(new Rect(EskinButton.x, EskinButton.y + 35, EskinButton.width, 22), "Эскин", eskinCaption);
            }
            if (!eskinOpen)
                return;

            DrawHudCard(EskinPanel, Aqua);
            GUI.Label(new Rect(111, 184, 160, 25), "Навигатор EGO", dialogueTitle);
            if (DrawHudButton(new Rect(304, 183, 28, 27), "×"))
                eskinOpen = false;
            bool hasGoal = TryNavigationGoal(out _, out string name, out _);
            GUI.Label(new Rect(111, 214, 221, 23), hasGoal ? name : "Нет активной цели", dialogueText);
            string status = !hasGoal ? "Выберите место на карте."
                : goalNearby ? "Цель рядом"
                : !showRoute ? "Маршрут скрыт"
                : groundBake != null ? "Строю карту района…"
                : routeFound ? $"{routeDistance:0} м по маршруту" : "Проход не найден";
            GUI.Label(new Rect(111, 240, 221, 21), status, hudCaption);
            if (DrawHudButton(new Rect(111, 269, 221, 32), showRoute ? "Скрыть маршрут" : "Показать маршрут"))
            {
                showRoute = !showRoute;
                PlayerPrefs.SetInt(RoutePreference, showRoute ? 1 : 0);
                routeAnchor = null;
            }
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
        }
    }
}
