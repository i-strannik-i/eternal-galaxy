using System;
using EternalGalaxy.World.Cities;
using EternalGalaxy.World.Orbital;
using UnityEngine;

namespace EternalGalaxy
{
    internal sealed class NewEdenMapViewport
    {
        private readonly bool local;

        internal NewEdenMapViewport(bool local = false) => this.local = local;

        internal Vector2 Centre { get; private set; }
        internal float Zoom { get; private set; } = 1f;
        internal Vector2 Span => (local ? new Vector2(64f, 32f) : new Vector2(360f, 180f)) / Zoom;

        internal Vector2 CoordinatesAt(Vector2 fraction)
        {
            Vector2 offset = (fraction - Vector2.one * .5f) * Span;
            Vector2 coordinates = Centre + new Vector2(offset.x, -offset.y);
            if (!local)
                coordinates.x = Mathf.DeltaAngle(0f, coordinates.x);
            return coordinates;
        }

        internal Vector2 PointAt(Vector2 coordinates) => new(
            .5f + LongitudeDifference(Centre.x, coordinates.x) / Span.x,
            .5f - (coordinates.y - Centre.y) / Span.y);

        internal void CentreOn(Vector2 coordinates)
        {
            float halfHeight = Span.y * .5f;
            Centre = local ? coordinates : new Vector2(Mathf.DeltaAngle(0f, coordinates.x),
                Mathf.Clamp(coordinates.y, -90f + halfHeight, 90f - halfHeight));
        }

        internal void Pan(Vector2 fraction) => CentreOn(CoordinatesAt(Vector2.one * .5f - fraction));

        internal void ZoomAt(float factor, Vector2 fraction)
        {
            Vector2 anchor = CoordinatesAt(fraction);
            Zoom = Mathf.Clamp(Zoom * factor, local ? .5f : 1f, local ? 8f : 2048f);
            Vector2 after = CoordinatesAt(fraction);
            CentreOn(Centre + new Vector2(LongitudeDifference(after.x, anchor.x), anchor.y - after.y));
        }

        private float LongitudeDifference(float from, float to) => local ? to - from : Mathf.DeltaAngle(from, to);
    }

    public sealed partial class PlanetStart
    {
        private Rect PlanetMapChart => new(683f, inAcademyFlight ? 57f : 137f, 294f, 147f);
        private bool PlanetMapCaptures(Vector2 point)
        {
            Rect chart = PlanetMapChart;
            return planetMapOpen && new Rect(chart.x, chart.y - 36f, chart.width, chart.height + 70f).Contains(point);
        }
        private const string PlanetMapTexturePath = "World/NewEdenNavigationMap_0_3";
        private const string PlanetMapLabelsPath = "World/NewEdenNavigationLabels_0_3";
        private readonly NewEdenMapViewport planetMapView = new();
        private readonly NewEdenMapViewport colonyMapView = new(local: true);
        private readonly System.Collections.Generic.List<(Vector2 Start, Vector2 End, float Width)> colonyMapRoads = new();
        private bool planetMapAtlas;
        private bool planetMapFollowsPlayer;
        private bool planetMapOpen;
        private Texture2D planetMapTexture;
        private CityDefinition[] planetMapCities;
        private CityDefinition planetMapOrigin;
        private MapLabel[] planetMapLabels;
        private GUIStyle planetMapRegionStyle;
        private GUIStyle planetMapSiteStyle;
        private int planetMapFirstFinger = -1;
        private int planetMapSecondFinger = -1;
        private int planetMapPanControl;
        private Vector2 planetMapPointer;
        private bool CanShowColonyMap => !inAcademyFlight && planetFlight == null;
        private bool ShowingColonyMap => CanShowColonyMap && !planetMapAtlas;
        private NewEdenMapViewport ActiveMapView => ShowingColonyMap ? colonyMapView : planetMapView;

        [Serializable]
        private sealed class MapLabel
        {
            public string name;
            public float longitude;
            public float latitude;
        }

        [Serializable]
        private sealed class MapLabels
        {
            public MapLabel[] labels;
        }

        private bool CanOpenNewEdenMap => walker != null && !hangarPreview && !surveySceneOpen && !kernPanel
            && kernRideTerrain == null && !eskinOpen && !meridianEgoOpen && !chatOpen && edenOpen == null && activeDialogue == null
            && !edenMapOpen && (!inAcademyFlight || ValleyFlightActive && !ValleyTransferActive);

        private bool LoadPlanetMap()
        {
            if (planetMapTexture != null)
                return planetMapOrigin != null;
            planetMapTexture = Resources.Load<Texture2D>(PlanetMapTexturePath);
            TextAsset mapLabels = Resources.Load<TextAsset>(PlanetMapLabelsPath);
            planetMapLabels = mapLabels != null ? JsonUtility.FromJson<MapLabels>(mapLabels.text).labels
                : Array.Empty<MapLabel>();
            TextAsset registry = Resources.Load<TextAsset>("World/new_eden_city_registry_0_1");
            planetMapCities = registry != null ? JsonUtility.FromJson<CityRegistryAsset>(registry.text).cities
                : Array.Empty<CityDefinition>();
            planetMapOrigin = Array.Find(planetMapCities, site => site.id == KernNetwork.Valley);
            return planetMapTexture != null && planetMapOrigin != null;
        }

        private void TogglePlanetMap()
        {
            if (planetMapOpen)
                ClosePlanetMap();
            else
                OpenPlanetMap();
        }

        private void OpenPlanetMap()
        {
            if (!CanOpenNewEdenMap || !LoadPlanetMap())
                return;
            planetMapOpen = true;
            planetMapFollowsPlayer = true;
            planetMapAtlas = !CanShowColonyMap;
            eskinOpen = edenMapOpen = false;
            planetMapFirstFinger = planetMapSecondFinger = -1;
            movementFinger = lookFinger = -1;
            mouseMoving = mouseLooking = false;
            ResetPinch();
            ResetFlightCameraInput();
        }

        private static Vector2 GroundMapPoint(Vector3 position) => new(position.x, position.z);

        private void RegisterColonyMapRoad(Transform parent, Vector2 start, Vector2 end, float width)
        {
            Vector2 WorldPoint(Vector2 point) => GroundMapPoint(parent.TransformPoint(new Vector3(point.x, 0f, point.y)));
            colonyMapRoads.Add((WorldPoint(start), WorldPoint(end), width));
        }

        private void ClosePlanetMap()
        {
            planetMapOpen = false;
            if (planetMapPanControl != 0 && GUIUtility.hotControl == planetMapPanControl)
                GUIUtility.hotControl = 0;
        }

        private static Vector3 DirectionAtValleyPosition(CityDefinition origin, Vector3 position)
        {
            Vector3 anchor = NewEdenOrbitalVisualSlice.Direction(origin.longitude, origin.latitude);
            Vector3 north = NewEdenPlanetFlight.NorthAt(anchor);
            Vector3 east = Vector3.Cross(anchor, north);
            Vector3 relative = position - SpaceportPad;
            return (anchor * NewEdenPlanetFlight.RadiusKm + (east * relative.x + north * relative.z) * .001f).normalized;
        }

        private Vector2 CurrentPlanetMapPosition(out float heading, out bool aboard)
        {
            aboard = ValleyFlightActive && (planetWalker == null || planetSurfaceAction != SurfaceAction.Walking);
            if (planetFlight != null)
            {
                if (aboard)
                {
                    heading = Vector3.SignedAngle(NewEdenPlanetFlight.NorthAt(planetFlight.Up), planetFlight.Forward, planetFlight.Up);
                    return planetFlight.Coordinates;
                }

                heading = planetFlight.MapHeading(planetWalkerOffset, planetWalker.eulerAngles.y + 180f);
                return planetFlight.MapCoordinates(planetWalkerOffset);
            }

            Vector3 position = aboard ? trainingShip.position : walker.transform.position;
            heading = aboard ? shipHeading : actorYaw + 180f;
            return NewEdenPlanetFlight.ToCoordinates(DirectionAtValleyPosition(planetMapOrigin, position));
        }

        private void ReadPlanetMapInput()
        {
            Rect area = InterfaceArea(out float scale);
            Vector2 ChartPoint(Vector2 screen) => new((screen.x - area.x) / scale,
                (Screen.height - screen.y - area.y) / scale);
            Vector2 Fraction(Vector2 point) => (point - PlanetMapChart.min) / PlanetMapChart.size;

            if (Input.touchCount < 2)
            {
                planetMapFirstFinger = planetMapSecondFinger = -1;
                return;
            }

            Touch? first = null;
            Touch? second = null;
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch touch = Input.GetTouch(i);
                if (!IsActiveTouch(touch))
                    continue;
                if (touch.fingerId == planetMapFirstFinger)
                    first = touch;
                else if (touch.fingerId == planetMapSecondFinger)
                    second = touch;
            }
            if (!first.HasValue || !second.HasValue)
            {
                Touch a = Input.GetTouch(0);
                Touch b = Input.GetTouch(1);
                if (IsActiveTouch(a) && IsActiveTouch(b) && PlanetMapChart.Contains(ChartPoint(a.position))
                    && PlanetMapChart.Contains(ChartPoint(b.position)))
                {
                    planetMapFirstFinger = a.fingerId;
                    planetMapSecondFinger = b.fingerId;
                }
                return;
            }

            Touch primary = first.Value;
            Touch secondary = second.Value;
            Vector2 nowA = ChartPoint(primary.position);
            Vector2 oldA = ChartPoint(primary.position - primary.deltaPosition);
            Vector2 nowB = ChartPoint(secondary.position);
            Vector2 oldB = ChartPoint(secondary.position - secondary.deltaPosition);
            Vector2 previous = (oldA + oldB) * .5f;
            Vector2 current = (nowA + nowB) * .5f;
            float oldDistance = Vector2.Distance(oldA, oldB);
            if (primary.deltaPosition.sqrMagnitude + secondary.deltaPosition.sqrMagnitude < .01f)
                return;
            planetMapFollowsPlayer = false;
            if (oldDistance > 3f)
                ActiveMapView.ZoomAt(Vector2.Distance(nowA, nowB) / oldDistance, Fraction(previous));
            ActiveMapView.Pan((current - previous) / PlanetMapChart.size);
        }

        private void ReadPlanetMapPointer()
        {
            Event input = Event.current;
            int control = GUIUtility.GetControlID(FocusType.Passive, PlanetMapChart);
            if (planetMapSecondFinger >= 0)
            {
                if (GUIUtility.hotControl == control)
                    GUIUtility.hotControl = 0;
                return;
            }
            Vector2 point = input.mousePosition;
            if (input.type == EventType.MouseDown && input.button == 0 && PlanetMapChart.Contains(point))
            {
                planetMapPanControl = GUIUtility.hotControl = control;
                planetMapPointer = point;
                input.Use();
            }
            else if (GUIUtility.hotControl == control && input.type is EventType.MouseDrag or EventType.MouseUp)
            {
                if (point != planetMapPointer)
                {
                    planetMapFollowsPlayer = false;
                    ActiveMapView.Pan((point - planetMapPointer) / PlanetMapChart.size);
                }
                planetMapPointer = point;
                if (input.type == EventType.MouseUp)
                    GUIUtility.hotControl = 0;
                input.Use();
            }
            else if (input.type == EventType.ScrollWheel && PlanetMapChart.Contains(point))
            {
                Vector2 fraction = (point - PlanetMapChart.min) / PlanetMapChart.size;
                planetMapFollowsPlayer = false;
                ActiveMapView.ZoomAt(Mathf.Pow(1.16f, -input.delta.y), fraction);
                input.Use();
            }
        }

        // DrawCompassLine rotates the root GUI matrix. Clip before drawing to keep lines inside the overlay.
        private static void DrawClippedMapLine(Rect chart, Vector2 from, Vector2 to, float width, Color tint)
        {
            float start = 0f;
            float end = 1f;
            float inset = width * .5f;
            Vector2 delta = to - from;
            if (ClipMapAxis(chart.xMin + inset, chart.xMax - inset, from.x, delta.x, ref start, ref end)
                && ClipMapAxis(chart.yMin + inset, chart.yMax - inset, from.y, delta.y, ref start, ref end))
                DrawCompassLine(from + delta * start, from + delta * end, width, tint);
        }

        private static bool ClipMapAxis(float min, float max, float origin, float delta, ref float start, ref float end)
        {
            if (Mathf.Abs(delta) < .001f)
                return origin >= min && origin <= max;
            float near = (min - origin) / delta;
            float far = (max - origin) / delta;
            start = Mathf.Max(start, Mathf.Min(near, far));
            end = Mathf.Min(end, Mathf.Max(near, far));
            return start < end;
        }

        private void DrawPlanetMapAtlas(Vector2 size)
        {
            float zoom = planetMapView.Zoom;
            Vector2 centre = planetMapView.Centre;
            float left = .5f + centre.x / 360f - .5f / zoom;
            float bottom = .5f + centre.y / 180f - .5f / zoom;
            Color previous = GUI.color;
            GUI.color = new Color(.84f, .97f, 1f, .87f);
            GUI.DrawTextureWithTexCoords(new Rect(Vector2.zero, size), planetMapTexture, new Rect(left, bottom, 1f / zoom, 1f / zoom));
            GUI.color = previous;
            DrawPlanetMapLabels(size);
        }

        private void DrawPlanetMapLabels(Vector2 size)
        {
            if (planetMapView.Zoom <= 8f)
            {
                foreach (MapLabel label in planetMapLabels)
                    DrawPlanetMapLabel(new Vector2(label.longitude, label.latitude), size, label.name, false);
                if (planetMapView.Zoom <= 2f)
                {
                    DrawPlanetMapLabel(new Vector2(-140f, -4f), size, "Зап. океан", false);
                    DrawPlanetMapLabel(new Vector2(145f, -23f), size, "Вост. океан", false);
                }
            }
            if (planetMapView.Zoom >= 2f)
                foreach (CityDefinition site in planetMapCities)
                    if (site == planetMapOrigin || planetMapView.Zoom >= 5f)
                        DrawPlanetMapLabel(new Vector2(site.longitude, site.latitude), size, site.displayName, true);

            if (planetMapView.Zoom >= 128f)
                foreach (EdenSite site in edenSites)
                {
                    Vector2 point = NewEdenPlanetFlight.ToCoordinates(DirectionAtValleyPosition(planetMapOrigin, site.Anchor.position));
                    DrawPlanetMapLabel(point, size, site.Name, true);
                }
        }

        private void DrawPlanetMapLabel(Vector2 coordinates, Vector2 size, string title, bool site)
        {
            Vector2 point = planetMapView.PointAt(coordinates) * size;
            if (point.x < 0f || point.x > size.x || point.y < 0f || point.y > size.y)
                return;
            GUIStyle style = site ? planetMapSiteStyle : planetMapRegionStyle;
            float width = Mathf.Min(size.x - 56f, style.CalcSize(new GUIContent(title)).x + 6f);
            float left = Mathf.Clamp(site ? point.x + 5f : point.x - width * .5f, 3f, size.x - 43f - width);
            float top = Mathf.Clamp(point.y - 9f, 1f, size.y - 20f);
            if (site)
                NavigatorDisc(point, 2f, NavigatorQuiet);
            Rect label = new(left, top, width, 18f);
            if (navigatorLabels.Exists(used => used.Overlaps(label)))
                label.y = Mathf.Clamp(top - 25f, 1f, size.y - 20f);
            if (navigatorLabels.Exists(used => used.Overlaps(label)))
                label.y = Mathf.Clamp(top + 23f, 1f, size.y - 20f);
            if (navigatorLabels.Exists(used => used.Overlaps(label)))
                return;
            navigatorLabels.Add(label);
            GUI.Label(label, title, style);
        }

        private string PlanetMapNearby(Vector2 coordinates)
        {
            Vector3 direction = NewEdenOrbitalVisualSlice.Direction(coordinates.x, coordinates.y);
            CityDefinition nearest = null;
            float range = 180f;
            foreach (CityDefinition site in planetMapCities)
            {
                float distance = NewEdenPlanetFlight.DistanceKm(direction,
                    NewEdenOrbitalVisualSlice.Direction(site.longitude, site.latitude));
                if (distance < range)
                {
                    range = distance;
                    nearest = site;
                }
            }
            return nearest == null ? "" : $"{nearest.displayName}{(nearest == planetMapOrigin ? "" : " (ориентир)")}";
        }
    }
}
