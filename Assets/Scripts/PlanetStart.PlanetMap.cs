using System;
using EternalGalaxy.World.Cities;
using EternalGalaxy.World.Orbital;
using UnityEngine;

namespace EternalGalaxy
{
    internal sealed class NewEdenMapViewport
    {
        internal Vector2 Centre { get; private set; }
        internal float Zoom { get; private set; } = 1f;

        internal Vector2 CoordinatesAt(Vector2 fraction) => new(
            Mathf.DeltaAngle(0f, Centre.x + (fraction.x - .5f) * 360f / Zoom),
            Centre.y - (fraction.y - .5f) * 180f / Zoom);

        internal Vector2 PointAt(Vector2 coordinates) => new(
            .5f + Mathf.DeltaAngle(Centre.x, coordinates.x) * Zoom / 360f,
            .5f - (coordinates.y - Centre.y) * Zoom / 180f);

        internal void CentreOn(Vector2 coordinates)
        {
            float halfHeight = 90f / Zoom;
            Centre = new Vector2(Mathf.DeltaAngle(0f, coordinates.x),
                Mathf.Clamp(coordinates.y, -90f + halfHeight, 90f - halfHeight));
        }

        internal void Pan(Vector2 fraction) => CentreOn(CoordinatesAt(Vector2.one * .5f - fraction));

        internal void ZoomAt(float factor, Vector2 fraction)
        {
            Vector2 anchor = CoordinatesAt(fraction);
            Zoom = Mathf.Clamp(Zoom * factor, 1f, 2048f);
            Vector2 after = CoordinatesAt(fraction);
            CentreOn(Centre + new Vector2(Mathf.DeltaAngle(after.x, anchor.x), anchor.y - after.y));
        }
    }

    public sealed partial class PlanetStart
    {
        private Rect PlanetMapChart => new(683f, inAcademyFlight ? 57f : 137f, 294f, 147f);
        private bool PlanetMapCaptures(Vector2 point)
        {
            Rect chart = PlanetMapChart;
            return planetMapOpen && new Rect(chart.x, chart.y - 30f, chart.width, chart.height + 57f).Contains(point);
        }
        private const string PlanetMapTexturePath = "World/NewEdenNavigationMap_0_3";
        private const string PlanetMapLabelsPath = "World/NewEdenNavigationLabels_0_3";
        private readonly NewEdenMapViewport planetMapView = new();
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
            eskinOpen = edenMapOpen = false;
            planetMapFirstFinger = planetMapSecondFinger = -1;
            movementFinger = lookFinger = -1;
            mouseMoving = mouseLooking = false;
            ResetPinch();
            ResetFlightCameraInput();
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
            if (oldDistance > 3f)
                planetMapView.ZoomAt(Vector2.Distance(nowA, nowB) / oldDistance, Fraction(previous));
            planetMapView.Pan((current - previous) / PlanetMapChart.size);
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
                planetMapView.Pan((point - planetMapPointer) / PlanetMapChart.size);
                planetMapPointer = point;
                if (input.type == EventType.MouseUp)
                    GUIUtility.hotControl = 0;
                input.Use();
            }
            else if (input.type == EventType.ScrollWheel && PlanetMapChart.Contains(point))
            {
                Vector2 fraction = (point - PlanetMapChart.min) / PlanetMapChart.size;
                planetMapView.ZoomAt(Mathf.Pow(1.16f, -input.delta.y), fraction);
                input.Use();
            }
        }

        private void DrawPlanetMap()
        {
            ReadPlanetMapPointer();
            Vector2 coordinates = CurrentPlanetMapPosition(out float heading, out bool aboard);
            Rect chart = PlanetMapChart;
            float top = chart.y - 28f;
            float right = chart.xMax;
            Color glass = new(.04f, .14f, .19f, .55f);
            FillPanel(new Rect(chart.x, top, chart.width, 27f), glass);
            FillPanel(new Rect(chart.x, chart.yMax, chart.width, 25f), glass);
            FillPanel(new Rect(chart.x, chart.y, chart.width, 1f), Aqua);
            GUI.Label(new Rect(chart.x + 7f, top, 122f, 27f), $"Новая Эдем ×{planetMapView.Zoom:0.#}", hudCaption);
            if (DrawHudButton(new Rect(right - 166f, top, 32f, 27f), "−"))
                planetMapView.ZoomAt(.5f, Vector2.one * .5f);
            if (DrawHudButton(new Rect(right - 132f, top, 32f, 27f), "+"))
                planetMapView.ZoomAt(2f, Vector2.one * .5f);
            if (DrawHudButton(new Rect(right - 98f, top, 66f, 27f), "К себе"))
                planetMapView.CentreOn(coordinates);
            if (DrawHudButton(new Rect(right - 30f, top, 30f, 27f), "×"))
                ClosePlanetMap();

            planetMapRegionStyle ??= new GUIStyle(hudCaption)
                { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, fontSize = 11 };
            planetMapSiteStyle ??= new GUIStyle(hudCaption) { wordWrap = false, clipping = TextClipping.Clip, fontSize = 11 };

            GUI.BeginGroup(chart);
            Vector2 size = chart.size;
            float zoom = planetMapView.Zoom;
            Vector2 centre = planetMapView.Centre;
            float left = .5f + centre.x / 360f - .5f / zoom;
            float bottom = .5f + centre.y / 180f - .5f / zoom;
            Color previous = GUI.color;
            GUI.color = new Color(.78f, .94f, 1f, .54f);
            GUI.DrawTextureWithTexCoords(new Rect(Vector2.zero, size), planetMapTexture, new Rect(left, bottom, 1f / zoom, 1f / zoom));
            GUI.color = previous;
            DrawPlanetMapLabels(size);
            GUI.EndGroup();
            DrawPlanetMapPosition(coordinates, heading, aboard, size);

            string location = PlanetMapNearby(coordinates);
            GUI.Label(new Rect(chart.x + 7f, chart.yMax, chart.width - 14f, 25f),
                $"{(aboard ? "Корабль" : "Пешком")}  ·  {coordinates.y:0.00000}° / {coordinates.x:0.00000}°",
                hudSmall);
            if (location.Length > 0)
                GUI.Label(new Rect(chart.x + 7f, chart.yMax + 25f, chart.width - 14f, 20f), location, planetMapSiteStyle);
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

        private void DrawPlanetMapPosition(Vector2 coordinates, float heading, bool aboard, Vector2 size)
        {
            Vector2 position = planetMapView.PointAt(coordinates) * size;
            Vector2 marker = new(Mathf.Clamp(position.x, 12f, size.x - 12f), Mathf.Clamp(position.y, 12f, size.y - 12f));
            Vector2 bearing = position - marker;
            if (bearing.sqrMagnitude < 1f)
            {
                float radians = heading * Mathf.Deg2Rad;
                bearing = new Vector2(Mathf.Sin(radians), -Mathf.Cos(radians));
            }
            marker += PlanetMapChart.position;
            bearing.Normalize();
            Vector2 side = new(-bearing.y, bearing.x);
            Color tint = aboard ? Aqua : Signal;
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
