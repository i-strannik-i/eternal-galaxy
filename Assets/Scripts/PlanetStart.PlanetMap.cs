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
            return planetMapOpen && new Rect(chart.x, chart.y - 30f, chart.width, chart.height + 55f).Contains(point);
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

        private void DrawPlanetMap()
        {
            Rect chart = PlanetMapChart;
            float top = chart.y - 28f;
            float right = chart.xMax;
            Color glass = new(.04f, .14f, .19f, .55f);
            FillPanel(new Rect(chart.x, top, chart.width, 27f), glass);
            FillPanel(new Rect(chart.x, chart.yMax, chart.width, 25f), glass);
            FillPanel(new Rect(chart.x, chart.y, chart.width, 1f), Aqua);

            if (CanShowColonyMap && DrawHudButton(new Rect(chart.x, top, 115f, 27f), ShowingColonyMap ? "Планета" : "Колония"))
            {
                planetMapAtlas = !planetMapAtlas;
                planetMapFollowsPlayer = true;
            }
            if (DrawHudButton(new Rect(right - 30f, top, 30f, 27f), "×"))
            {
                ClosePlanetMap();
                return;
            }

            bool local = ShowingColonyMap;
            NewEdenMapViewport viewport = ActiveMapView;
            Vector3 player = walker.transform.position;
            Vector2 geographicPosition = CurrentPlanetMapPosition(out float heading, out bool aboard);
            Vector2 position = local ? GroundMapPoint(player) : geographicPosition;
            if (planetMapFollowsPlayer)
                viewport.CentreOn(position);
            ReadPlanetMapPointer();
            if (DrawHudButton(new Rect(right - 166f, top, 32f, 27f), "−"))
                viewport.ZoomAt(.5f, Vector2.one * .5f);
            if (DrawHudButton(new Rect(right - 132f, top, 32f, 27f), "+"))
                viewport.ZoomAt(2f, Vector2.one * .5f);
            if (DrawHudButton(new Rect(right - 98f, top, 66f, 27f), "К себе", planetMapFollowsPlayer))
            {
                planetMapFollowsPlayer = true;
                viewport.CentreOn(position);
            }
            if (!CanShowColonyMap)
                GUI.Label(new Rect(chart.x + 7f, top, 120f, 27f), $"Новая Эдем ×{viewport.Zoom:0.#}", hudCaption);

            planetMapRegionStyle ??= new GUIStyle(hudCaption)
                { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, fontSize = 11 };
            planetMapSiteStyle ??= new GUIStyle(hudCaption) { wordWrap = false, clipping = TextClipping.Clip, fontSize = 11 };

            Transform goal = null;
            string goalName = null;
            if (CanShowColonyMap)
                TryNavigationGoal(out goal, out goalName, out _);
            if (local)
                DrawColonyMap(chart, goal);
            else
            {
                GUI.BeginGroup(chart);
                DrawPlanetMapAtlas(chart.size);
                GUI.EndGroup();
                if (goal != null)
                {
                    Vector2 goalCoordinates = NewEdenPlanetFlight.ToCoordinates(DirectionAtValleyPosition(planetMapOrigin, goal.position));
                    DrawMapGoal(chart, viewport.PointAt(goalCoordinates) * chart.size + chart.position, 8f);
                }
            }
            DrawPlanetMapPosition(viewport, position, heading, aboard, chart);

            Rect footer = new(chart.x + 7f, chart.yMax, chart.width - 14f, 25f);
            if (local)
            {
                float distance = goal != null ? Vector2.Distance(position, GroundMapPoint(goal.position)) : 0f;
                GUI.Label(new Rect(footer.x, footer.y, footer.width - 87f, footer.height),
                    goal != null ? $"Цель · {goalName} · {distance:0} м" : "Нет цели", planetMapSiteStyle);
                GUI.Label(new Rect(footer.xMax - 86f, footer.y, 86f, footer.height),
                    $"Ширина {viewport.Span.x:0} м", planetMapSiteStyle);
            }
            else
            {
                string text = goal != null
                    ? $"Цель · {goalName} · {Vector2.Distance(GroundMapPoint(player), GroundMapPoint(goal.position)):0} м · Колония"
                    : $"{(aboard ? "Корабль" : "Пешком")} · {geographicPosition.y:0.00000}° / {geographicPosition.x:0.00000}°";
                if (CanShowColonyMap)
                {
                    GUI.Label(new Rect(footer.x, footer.y, footer.width - 54f, footer.height), text, planetMapSiteStyle);
                    GUI.Label(new Rect(footer.xMax - 49f, footer.y, 49f, footer.height), $"×{viewport.Zoom:0.#}", hudSmall);
                }
                else
                    GUI.Label(footer, text, planetMapSiteStyle);
                string location = PlanetMapNearby(geographicPosition);
                if (location.Length > 0)
                    GUI.Label(new Rect(footer.x, footer.yMax, footer.width, 20f), location, planetMapSiteStyle);
            }
        }

        private void DrawColonyMap(Rect chart, Transform goal)
        {
            FillPanel(chart, new Color(.035f, .11f, .15f, .75f));
            Vector2 Point(Vector2 metres) => colonyMapView.PointAt(metres) * chart.size + chart.position;
            float pixelsPerMetre = chart.width / colonyMapView.Span.x;
            foreach (var road in colonyMapRoads)
                DrawClippedMapLine(chart, Point(road.Start), Point(road.End), Mathf.Min(12f, road.Width * pixelsPerMetre), HudRule);

            foreach (EdenSite site in edenSites)
            {
                Vector2 marker = Point(GroundMapPoint(site.Anchor.position));
                if (chart.Contains(marker))
                    FillPanel(new Rect(marker.x - 2f, marker.y - 2f, 4f, 4f), HudMuted);
            }

            if (goal != null)
            {
                if (routeFound && routeAnchor == goal)
                    for (int i = 1; i < groundRouteCorners.Length; i++)
                        DrawClippedMapLine(chart, Point(GroundMapPoint(groundRouteCorners[i - 1])),
                            Point(GroundMapPoint(groundRouteCorners[i])), 2f, Aqua);

                DrawMapGoal(chart, Point(GroundMapPoint(goal.position)), 6f);
            }
            GUI.Label(new Rect(chart.xMax - 25f, chart.y + 2f, 19f, 21f), "С", planetMapRegionStyle);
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

        private static void DrawMapGoal(Rect chart, Vector2 actual, float radius)
        {
            const float edge = 10f;
            Vector2 pin = new(Mathf.Clamp(actual.x, chart.xMin + edge, chart.xMax - edge),
                Mathf.Clamp(actual.y, chart.yMin + edge, chart.yMax - edge));
            DrawCompassLine(pin + Vector2.up * radius, pin + Vector2.right * radius, 2.4f, Signal);
            DrawCompassLine(pin + Vector2.right * radius, pin + Vector2.down * radius, 2.4f, Signal);
            DrawCompassLine(pin + Vector2.down * radius, pin + Vector2.left * radius, 2.4f, Signal);
            DrawCompassLine(pin + Vector2.left * radius, pin + Vector2.up * radius, 2.4f, Signal);
            if ((actual - pin).sqrMagnitude > 1f)
                DrawCompassLine(pin, pin + (actual - pin).normalized * (edge - 1f), 1.8f, Signal);
        }

        private void DrawPlanetMapAtlas(Vector2 size)
        {
            float zoom = planetMapView.Zoom;
            Vector2 centre = planetMapView.Centre;
            float left = .5f + centre.x / 360f - .5f / zoom;
            float bottom = .5f + centre.y / 180f - .5f / zoom;
            Color previous = GUI.color;
            GUI.color = new Color(.78f, .94f, 1f, .54f);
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
                    DrawPlanetMapLabel(new Vector2(145f, 17f), size, "Вост. океан", false);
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
            if (site)
            {
                FillPanel(new Rect(point.x - 2, point.y - 2, 4, 4), HudMuted);
                GUI.Label(new Rect(point.x + 5, point.y - 10, 227, 20), title, planetMapSiteStyle);
            }
            else
                GUI.Label(new Rect(point.x - 88, point.y - 12, 176, 24), title, planetMapRegionStyle);
        }

        private void DrawPlanetMapPosition(NewEdenMapViewport viewport, Vector2 coordinates, float heading, bool aboard, Rect chart)
        {
            Vector2 position = viewport.PointAt(coordinates) * chart.size + chart.position;
            const float edge = 14f;
            Vector2 marker = new(Mathf.Clamp(position.x, chart.xMin + edge, chart.xMax - edge),
                Mathf.Clamp(position.y, chart.yMin + edge, chart.yMax - edge));
            Vector2 bearing = position - marker;
            if (bearing.sqrMagnitude < 1f)
            {
                float radians = heading * Mathf.Deg2Rad;
                bearing = new Vector2(Mathf.Sin(radians), -Mathf.Cos(radians));
            }
            bearing.Normalize();
            Vector2 side = new(-bearing.y, bearing.x);
            Color tint = Aqua;
            Vector2 tip = marker + bearing * 12f;
            DrawCompassLine(marker, tip, 2f, tint);
            DrawCompassLine(tip, marker + bearing * 6f + side * 4f, 2f, tint);
            DrawCompassLine(tip, marker + bearing * 6f - side * 4f, 2f, tint);
            if (aboard)
                DrawCompassLine(marker - side * 7f, marker + side * 7f, 3f, tint);
            else
                FillPanel(new Rect(marker.x - 4f, marker.y - 4f, 8f, 8f), tint);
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
