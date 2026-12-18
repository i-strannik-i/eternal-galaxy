using System;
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
        private const float WalkMaxX = 42f;
        private const float WalkMinZ = -28f;
        private const float WalkMaxZ = 34f;
        private const string RoutePreference = "new-eden.show-route";
        private const float MarkerSpacing = 1.12f;
        private static readonly Color ServerOnline = new Color32(75, 235, 123, 255);
        private static readonly Color ServerOffline = new Color32(251, 100, 91, 255);

        private NavMeshPath groundPath;
        private Vector3[] groundRouteCorners = Array.Empty<Vector3>();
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
#if UNITY_ANDROID && ETERNAL_GALAXY_LAN_ALPHA && !UNITY_EDITOR
        private int offeredClientVersion;
#endif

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
            if (quests.VisitAcademy)
            {
                foreach (EdenSite academy in edenSites)
                {
                    if (academy.Id != AcademyId)
                        continue;
                    anchor = academy.Anchor;
                    name = academy.Name;
                    labelHeight = 2.15f;
                    return true;
                }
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
            bool showGroundRoute = showRoute || FollowingMiningPermitRoute;
            bool needsRoute = showGroundRoute || planetMapOpen && ShowingColonyMap;
            if (!needsRoute || !hasGoal || goalNearby || !groundNavInstance.valid)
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
                {
                    groundRouteCorners = groundPath.corners;
                    RebuildRouteMarkers(groundRouteCorners);
                }
            }

            routeRenderer.enabled = showGroundRoute && routeFound && routeMesh.vertexCount > 0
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
                if (serverReachable && Time.realtimeSinceStartup >= nextUpdateCheck)
                {
                    nextUpdateCheck = Time.realtimeSinceStartup + 24f;
                    yield return ArrivalClientUpdate.Check(version => offeredClientVersion = version);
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
