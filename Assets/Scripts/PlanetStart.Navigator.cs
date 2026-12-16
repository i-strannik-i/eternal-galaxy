using System.Collections.Generic;
using EternalGalaxy.World.Orbital;
using UnityEngine;

namespace EternalGalaxy
{
    public sealed partial class PlanetStart
    {
        private static readonly Color NavigatorFrame = new(.035f, .075f, .092f, .96f);
        private static readonly Color NavigatorRule = new(.26f, .48f, .48f, .50f);
        private static readonly Color NavigatorRoute = new(.36f, .94f, .79f);
        private static readonly Color NavigatorGoal = new(1f, .76f, .38f);
        private static readonly Color NavigatorText = new(.88f, .96f, .94f);
        private static readonly Color NavigatorQuiet = new(.60f, .74f, .74f);
        private static readonly Rect ColonyMapCoverage = new(-96f, -86f, 192f, 192f);
        private Texture2D colonyMapTerrain;
        private Texture2D navigatorArrow;
        private GUIStyle navigatorTitle;
        private GUIStyle navigatorCaption;
        private GUIStyle navigatorRight;
        private readonly List<Rect> navigatorLabels = new();
        private readonly List<Rect> mapBuildings = new();

        private void DrawPlanetMap()
        {
            Rect chart = PlanetMapChart;
            float top = chart.y - 36f;
            float right = chart.xMax;
            Rect card = new(chart.x - 1f, top, chart.width + 2f, chart.height + 70f);
            NavigatorBox(card, NavigatorFrame, 11f);
            FillPanel(new Rect(chart.x, chart.y - 1f, chart.width, 1f), NavigatorRule);

            navigatorTitle ??= NavigatorStyle(13, NavigatorText, TextAnchor.MiddleLeft, FontStyle.Bold);
            navigatorCaption ??= NavigatorStyle(10, NavigatorQuiet, TextAnchor.MiddleLeft);
            navigatorRight ??= NavigatorStyle(11, NavigatorText, TextAnchor.MiddleRight, FontStyle.Bold);
            planetMapRegionStyle ??= NavigatorStyle(10, NavigatorText, TextAnchor.MiddleCenter, FontStyle.Bold);
            planetMapSiteStyle ??= NavigatorStyle(10, NavigatorText, TextAnchor.MiddleLeft);

            GUI.Label(new Rect(chart.x + 10f, top + 2f, 90f, 31f),
                ShowingColonyMap ? "Колония" : "Новая Эдем", navigatorTitle);
            if (CanShowColonyMap && NavigatorButton(new Rect(right - 168f, top + 4f, 64f, 28f),
                ShowingColonyMap ? "Атлас" : "Колония"))
            {
                planetMapAtlas = !planetMapAtlas;
                planetMapFollowsPlayer = true;
            }
            if (NavigatorButton(new Rect(right - 31f, top + 4f, 27f, 28f), "×", 17))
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
            if (NavigatorButton(new Rect(right - 100f, top + 4f, 65f, 28f),
                "К себе", active: planetMapFollowsPlayer))
            {
                planetMapFollowsPlayer = true;
                viewport.CentreOn(position);
            }

            Rect plus = new(right - 38f, chart.y + 43f, 30f, 28f);
            Rect minus = new(right - 38f, chart.y + 75f, 30f, 28f);
            if (NavigatorButton(plus, "+", 17, deferPaint: true))
                viewport.ZoomAt(2f, Vector2.one * .5f);
            if (NavigatorButton(minus, "−", 17, deferPaint: true))
                viewport.ZoomAt(.5f, Vector2.one * .5f);
            ReadPlanetMapPointer();

            Transform goal = null;
            string goalName = null;
            if (CanShowColonyMap)
                TryNavigationGoal(out goal, out goalName, out _);
            Vector2 playerMarker = viewport.PointAt(position) * chart.size + chart.position;
            // Keep pins away from the action column. The route and terrain can still span the chart.
            Rect pins = new(chart.x + 4f, chart.y + 3f, chart.width - 47f, chart.height - 21f);
            Vector2 goalMarker = Vector2.zero;
            if (goal != null)
            {
                Vector2 goalPosition = local ? GroundMapPoint(goal.position)
                    : NewEdenPlanetFlight.ToCoordinates(DirectionAtValleyPosition(planetMapOrigin, goal.position));
                goalMarker = viewport.PointAt(goalPosition) * chart.size + chart.position;
            }

            if (local)
                DrawNavigatorColony(chart, playerMarker, goal != null ? goalMarker : playerMarker, goal);
            else
            {
                GUI.BeginGroup(chart);
                navigatorLabels.Clear();
                Vector2 localMarker = PinInside(pins, playerMarker) - chart.position;
                navigatorLabels.Add(new Rect(localMarker.x - 12f, localMarker.y - 12f, 24f, 24f));
                DrawPlanetMapAtlas(chart.size);
                GUI.EndGroup();
            }

            if (goal != null && (local || (goalMarker - playerMarker).sqrMagnitude >= 24f * 24f))
                DrawNavigatorGoal(pins, goalMarker, playerMarker);
            DrawNavigatorPlayer(pins, playerMarker, heading, aboard);
            DrawNavigatorScale(chart, viewport, local);
            DrawNavigatorNorth(chart);

            // The zoom controls own the pointer above. Repaint them over the map artwork.
            if (Event.current.type == EventType.Repaint)
            {
                DrawNavigatorButton(plus, "+", 17, false);
                DrawNavigatorButton(minus, "−", 17, false);
            }
            DrawNavigatorFooter(chart, player, geographicPosition, goal, goalName, aboard);
        }

        private void DrawNavigatorColony(Rect chart, Vector2 player, Vector2 goal, Transform destination)
        {
            if (colonyMapTerrain == null)
                PrepareNavigatorCartography();
            Vector2 Point(Vector2 metres) => colonyMapView.PointAt(metres) * chart.size + chart.position;
            Vector2 span = colonyMapView.Span;
            Vector2 min = colonyMapView.Centre - span * .5f;
            Rect coverage = ColonyMapCoverage;
            GUI.DrawTextureWithTexCoords(chart, colonyMapTerrain,
                new Rect((min.x - coverage.x) / coverage.width, (min.y - coverage.y) / coverage.height,
                    span.x / coverage.width, span.y / coverage.height));
            GUI.DrawTexture(chart, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0,
                new Color(.035f, .09f, .12f, .13f), 0, 0);

            float scale = chart.width / span.x;
            foreach (var road in colonyMapRoads)
            {
                float width = Mathf.Clamp(road.Width * scale, 2.5f, 22f);
                DrawClippedMapLine(chart, Point(road.Start), Point(road.End), width + 1.6f, new Color(.12f, .22f, .23f));
                DrawClippedMapLine(chart, Point(road.Start), Point(road.End), width, new Color(.28f, .40f, .40f));
                DrawClippedMapLine(chart, Point(road.Start), Point(road.End), .75f, new Color(.43f, .54f, .51f));
            }

            DrawNavigatorPad(AcademySite, AcademyFoundation, "Академия");
            DrawNavigatorPad(SpaceportSite, SpaceportFoundation, "Космопорт");

            void DrawNavigatorPad(Vector3 location, Vector2 size, string name)
            {
                Vector2 metre = GroundMapPoint(location);
                Vector2 a = Point(metre + new Vector2(-size.x, size.y) * .5f);
                Vector2 b = Point(metre + new Vector2(size.x, -size.y) * .5f);
                Rect apron = Rect.MinMaxRect(Mathf.Max(chart.xMin, a.x), Mathf.Max(chart.yMin, a.y),
                    Mathf.Min(chart.xMax, b.x), Mathf.Min(chart.yMax, b.y));
                if (apron.width <= 0f || apron.height <= 0f)
                    return;
                NavigatorBox(apron, new Color(.22f, .36f, .37f), 3f);
                if (apron.width >= 47f && apron.height >= 20f && apron.xMax < chart.xMax - 38f)
                {
                    NavigatorBox(new Rect(apron.x + 3f, apron.y + 3f, apron.width - 6f, apron.height - 6f),
                        new Color(.17f, .29f, .31f), 2f);
                    GUI.Label(apron, name, planetMapRegionStyle);
                }
            }

            foreach (Rect building in mapBuildings)
            {
                Vector2 a = Point(new Vector2(building.xMin, building.yMax));
                Vector2 b = Point(new Vector2(building.xMax, building.yMin));
                float left = Mathf.Max(chart.xMin, a.x);
                float right = Mathf.Min(chart.xMax, b.x);
                float top = Mathf.Max(chart.yMin, a.y);
                float bottom = Mathf.Min(chart.yMax, b.y);
                if (right <= left || bottom <= top)
                    continue;
                Rect shape = Rect.MinMaxRect(left, top, right, bottom);
                NavigatorBox(shape, new Color(.42f, .54f, .53f, .88f), 2f);
                if (shape.width > 4f && shape.height > 4f)
                    NavigatorBox(new Rect(left + 1f, top + 1f, shape.width - 2f, shape.height - 2f),
                        new Color(.24f, .34f, .36f), 1f);
            }

            navigatorLabels.Clear();
            navigatorLabels.Add(new Rect(player.x - 31f, player.y - 25f, 62f, 50f));
            navigatorLabels.Add(new Rect(goal.x - 30f, goal.y - 24f, 60f, 48f));
            foreach (EdenSite site in edenSites)
            {
                Vector2 marker = Point(GroundMapPoint(site.Anchor.position));
                if (!chart.Contains(marker) || Vector2.SqrMagnitude(marker - goal) < 225f)
                    continue;
                NavigatorBox(new Rect(marker.x - 2f, marker.y - 2f, 4f, 4f), NavigatorQuiet, 2f);
                float width = navigatorCaption.CalcSize(new GUIContent(site.Name)).x + 9f;
                Rect label = new(marker.x + 5f, marker.y - 8f, width, 16f);
                if (label.xMax > chart.xMax - 43f || label.yMin < chart.yMin + 3f || label.yMax > chart.yMax - 20f ||
                    navigatorLabels.Exists(other => other.Overlaps(label)))
                    continue;
                NavigatorBox(label, new Color(.04f, .10f, .12f, .88f), 4f);
                GUI.Label(new Rect(label.x + 4f, label.y, width - 8f, label.height), site.Name, navigatorCaption);
                navigatorLabels.Add(label);
            }

            if (destination == null || !routeFound || routeAnchor != destination)
                return;
            for (int i = 1; i < groundRouteCorners.Length; i++)
            {
                Vector2 from = Point(GroundMapPoint(groundRouteCorners[i - 1]));
                Vector2 to = Point(GroundMapPoint(groundRouteCorners[i]));
                DrawClippedMapLine(chart, from, to, 6f, new Color(.02f, .13f, .15f, .92f));
                DrawClippedMapLine(chart, from, to, 3f, NavigatorRoute);
                if (chart.Contains(to))
                    NavigatorDisc(to, 1.45f, NavigatorRoute);
            }
        }

        private void PrepareNavigatorCartography()
        {
            // Bake topography once from the same world data as the playable valley.
            const int size = 224;
            Rect coverage = ColonyMapCoverage;
            var pixels = new Color32[size * size];
            var heights = new float[size * size];
            for (int row = 0; row < size; row++)
            for (int column = 0; column < size; column++)
            {
                float x = coverage.x + (column + .5f) * coverage.width / size;
                float z = coverage.y + (row + .5f) * coverage.height / size;
                heights[row * size + column] = GroundHeight(x, z);
            }
            for (int row = 0; row < size; row++)
            {
                float z = coverage.y + (row + .5f) * coverage.height / size;
                float river = RiverCenter(z);
                float water = RiverHalfWidth(z);
                for (int column = 0; column < size; column++)
                {
                    float x = coverage.x + (column + .5f) * coverage.width / size;
                    float height = heights[row * size + column];
                    float slope = height - heights[Mathf.Min(row + 1, size - 1) * size + Mathf.Max(0, column - 1)];
                    float scrub = Mathf.PerlinNoise(x * .075f + 32f, z * .082f + 14f);
                    Color ground = Color.Lerp(new Color(.12f, .22f, .21f), new Color(.22f, .33f, .27f), scrub);
                    float contour = height > 2f && slope > .06f ? 1f - .12f * Mathf.SmoothStep(0f, 1f,
                        Mathf.InverseLerp(.80f, 1f, Mathf.Repeat(height / 4f, 1f))) : 1f;
                    ground *= Mathf.Clamp(1f + slope * .12f, .74f, 1.24f) * contour;
                    float bank = Mathf.Abs(x - river) - water;
                    if (bank < 3f)
                        ground = Color.Lerp(new Color(.09f, .30f, .36f), ground, Mathf.SmoothStep(0f, 1f, (bank + .55f) / 3.55f));
                    pixels[row * size + column] = ground;
                }
            }

            colonyMapTerrain = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "New Eden local topography",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            colonyMapTerrain.SetPixels32(pixels);
            colonyMapTerrain.Apply(false, true);

            foreach (BoxCollider footprint in valleyOutpost.GetComponentsInChildren<BoxCollider>())
            {
                Bounds bounds = footprint.bounds;
                if (bounds.size.x >= 1.5f && bounds.size.z >= 1.5f && bounds.size.y >= 1.3f && bounds.size.y < 8f)
                    mapBuildings.Add(Rect.MinMaxRect(bounds.min.x, bounds.min.z, bounds.max.x, bounds.max.z));
            }
        }

        private static Vector2 PinInside(Rect area, Vector2 point) =>
            new(Mathf.Clamp(point.x, area.xMin + 13f, area.xMax - 13f),
                Mathf.Clamp(point.y, area.yMin + 13f, area.yMax - 13f));

        private static Vector2 PlaceNavigatorGoal(Rect area, Vector2 actual, Vector2 player)
        {
            Vector2 pin = PinInside(area, actual);
            Vector2 playerPin = PinInside(area, player);
            Vector2 offset = pin - playerPin;
            if (offset.sqrMagnitude >= 24f * 24f)
                return pin;

            Vector2 direction = offset.sqrMagnitude > .25f ? offset.normalized : Vector2.down;
            Vector2 shifted = PinInside(area, playerPin + direction * 26f);
            if ((shifted - playerPin).sqrMagnitude < 24f * 24f)
                shifted = PinInside(area, playerPin - direction * 26f);
            return shifted;
        }

        private static void DrawNavigatorGoal(Rect area, Vector2 actual, Vector2 player)
        {
            Vector2 pin = PlaceNavigatorGoal(area, actual, player);
            if ((actual - pin).sqrMagnitude > 9f)
                DrawClippedMapLine(area, pin, actual, 1.3f, NavigatorGoal);
            NavigatorDisc(pin, 10f, NavigatorFrame);
            NavigatorDisc(pin, 8f, NavigatorGoal);
            NavigatorDisc(pin, 5.2f, NavigatorFrame);
            NavigatorDisc(pin, 2.2f, NavigatorGoal);
        }

        private void DrawNavigatorPlayer(Rect area, Vector2 actual, float heading, bool aboard)
        {
            Vector2 pin = PinInside(area, actual);
            Vector2 bearing = actual - pin;
            float angle = bearing.sqrMagnitude > 2f ? Mathf.Atan2(bearing.x, -bearing.y) * Mathf.Rad2Deg : heading;
            NavigatorDisc(pin, 11f, NavigatorFrame);
            if (navigatorArrow == null)
            {
                const int size = 48;
                navigatorArrow = new Texture2D(size, size, TextureFormat.RGBA32, false)
                { name = "Navigator heading", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
                var pixels = new Color32[size * size];
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float wing = (size - 3 - y) * .46f - Mathf.Abs(x - 23.5f);
                    float tail = y - 11.5f + Mathf.Abs(x - 23.5f) * .48f;
                    pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(Mathf.Min(wing, tail) + .5f));
                }
                navigatorArrow.SetPixels32(pixels);
                navigatorArrow.Apply(false, true);
            }
            Matrix4x4 previous = GUI.matrix;
            GUIUtility.RotateAroundPivot(angle, pin);
            GUI.DrawTexture(new Rect(pin.x - 11f, pin.y - 11f, 22f, 22f), navigatorArrow, ScaleMode.StretchToFill,
                true, 0f, aboard ? NavigatorText : NavigatorRoute, 0f, 0f);
            GUI.matrix = previous;
        }

        private void DrawNavigatorNorth(Rect chart)
        {
            Vector2 compass = new(chart.xMax - 23f, chart.y + 19f);
            NavigatorDisc(compass, 12f, NavigatorFrame);
            DrawCompassLine(compass + new Vector2(0f, -9f), compass + new Vector2(0f, -6.5f), 1.1f, NavigatorGoal);
            GUI.Label(new Rect(compass.x - 8f, compass.y - 6f, 16f, 15f), "С", planetMapRegionStyle);
        }

        private void DrawNavigatorScale(Rect chart, NewEdenMapViewport viewport, bool local)
        {
            if (!local)
                return;
            float visible = viewport.Span.x;
            int metres = visible >= 64f ? 10 : visible >= 24f ? 5 : visible >= 12f ? 2 : 1;
            float width = chart.width * metres / visible;
            float x = chart.x + 11f;
            float y = chart.yMax - 7f;
            NavigatorBox(new Rect(x - 4f, y - 15f, Mathf.Max(width + 8f, 32f), 19f), NavigatorFrame, 4f);
            FillPanel(new Rect(x, y, width, 1f), NavigatorQuiet);
            FillPanel(new Rect(x, y - 2f, 1f, 3f), NavigatorQuiet);
            FillPanel(new Rect(x + width - 1f, y - 2f, 1f, 3f), NavigatorQuiet);
            GUI.Label(new Rect(x, y - 15f, 40f, 14f), $"{metres} м", navigatorCaption);
        }

        private void DrawNavigatorFooter(Rect chart, Vector3 player, Vector2 geographicPosition,
            Transform goal, string name, bool aboard)
        {
            float y = chart.yMax;
            FillPanel(new Rect(chart.x, y, chart.width, 1f), NavigatorRule);
            if (goal == null)
            {
                string location = PlanetMapNearby(geographicPosition);
                GUI.Label(new Rect(chart.x + 11f, y, chart.width - 22f, 33f),
                    location.Length > 0 ? location : aboard ? "Корабль" : "Пешком", navigatorTitle);
                return;
            }

            bool followsRoute = routeFound && routeAnchor == goal && ShowingColonyMap;
            float distance = followsRoute ? routeDistance : Vector2.Distance(GroundMapPoint(player), GroundMapPoint(goal.position));
            NavigatorDisc(new Vector2(chart.x + 16f, y + 16f), 4f, NavigatorGoal);
            GUI.Label(new Rect(chart.x + 27f, y + 1f, chart.width - 109f, 31f), name, navigatorTitle);
            GUI.Label(new Rect(chart.xMax - 83f, y + 1f, 73f, 31f),
                distance <= InteractionRange ? "Рядом" : $"{distance:0} м", navigatorRight);
        }

        private static GUIStyle NavigatorStyle(int size, Color text, TextAnchor anchor, FontStyle weight = FontStyle.Normal) =>
            new(GUI.skin.label)
            {
                fontSize = size, alignment = anchor, fontStyle = weight, wordWrap = false, clipping = TextClipping.Clip,
                padding = new RectOffset(), normal = { textColor = text }
            };

        private bool NavigatorButton(Rect rect, string title, int size = 11, bool active = false, bool deferPaint = false)
        {
            if (!deferPaint && Event.current.type == EventType.Repaint)
                DrawNavigatorButton(rect, title, size, active);
            return GUI.Button(rect, GUIContent.none, GUIStyle.none);
        }

        private GUIStyle navigatorButtonText;
        private void DrawNavigatorButton(Rect rect, string title, int size, bool active)
        {
            bool hover = rect.Contains(Event.current.mousePosition);
            NavigatorBox(rect, active ? new Color(.13f, .32f, .31f) : hover ? new Color(.15f, .26f, .30f)
                : new Color(.08f, .17f, .20f, .97f), 6f);
            navigatorButtonText ??= NavigatorStyle(size, NavigatorText, TextAnchor.MiddleCenter, FontStyle.Bold);
            navigatorButtonText.fontSize = size;
            navigatorButtonText.normal.textColor = active ? NavigatorRoute : NavigatorText;
            GUI.Label(rect, title, navigatorButtonText);
        }

        private static void NavigatorBox(Rect rect, Color tint, float radius) =>
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, tint, 0f, radius);

        private static void NavigatorDisc(Vector2 center, float radius, Color tint) =>
            NavigatorBox(new Rect(center.x - radius, center.y - radius, radius * 2f, radius * 2f), tint, radius);
    }
}
