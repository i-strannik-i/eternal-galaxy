using UnityEngine;

namespace EternalGalaxy
{
    public sealed partial class PlanetStart
    {
        private enum SpeedMode { None, Space, Planet, Valley }
        private enum SpeedRelease { Cancel, Stop, Confirm }
        private const float SpeedSelectionRadius = 172f;
        private static Vector2 SpeedSelectionCentre
        {
            get
            {
                Rect layout = InterfaceArea(out float scale);
                Rect safe = HudDragBounds(Screen.safeArea, Screen.height, layout, scale);
                return new Vector2(500f, safe.yMax - SpeedSelectionRadius - 12f);
            }
        }

        private static Rect SurfaceSpeedHud()
        {
            Rect layout = InterfaceArea(out float scale);
            Rect safe = HudDragBounds(Screen.safeArea, Screen.height, layout, scale);
            return new Rect(354f, safe.yMax - 117f, 292f, 108f);
        }
        private const float SpeedDragThreshold = 6f;
        private SpeedMode speedMode;
        private int speedSelectionControl;
        private float speedSelectionStartTime, speedSelected, speedSelectionMaximum;
        private Vector2 speedSelectionStart, speedSelectionPointer;
        private bool speedDragged, speedCancelled;
        private bool SpeedSelectorOpen => speedMode != SpeedMode.None &&
            (speedDragged || Time.unscaledTime - speedSelectionStartTime >= FlightHoldSeconds);

        private void UpdateSpeedSelection(Vector2 buttonCentre, float radius, SpeedMode mode, float current, float maximum)
        {
            var bounds = new Rect(buttonCentre.x - radius, buttonCentre.y - radius, radius * 2f, radius * 2f);
            int id = GUIUtility.GetControlID(FocusType.Passive, bounds);
            Event input = Event.current;
            EventType type = input.GetTypeForControl(id);
            if (type == EventType.MouseDown && GUI.enabled && input.button == 0 &&
                (input.mousePosition - buttonCentre).sqrMagnitude <= radius * radius)
            {
                speedMode = mode;
                speedSelectionControl = GUIUtility.hotControl = id;
                speedSelectionStart = speedSelectionPointer = input.mousePosition;
                speedSelectionStartTime = Time.unscaledTime;
                speedSelectionMaximum = maximum;
                speedSelected = current;
                speedDragged = speedCancelled = false;
                input.Use();
                return;
            }

            if (speedMode != mode || GUIUtility.hotControl != id ||
                type is not (EventType.MouseDrag or EventType.MouseUp))
                return;

            speedSelectionPointer = input.mousePosition;
            speedDragged |= (speedSelectionPointer - speedSelectionStart).sqrMagnitude >= SpeedDragThreshold * SpeedDragThreshold;
            if (speedDragged)
            {
                speedCancelled |= !InsideSpeedSelector(speedSelectionPointer);
                speedSelected = SelectSpeed(speedSelectionPointer, maximum);
            }
            if (type == EventType.MouseUp)
            {
                SpeedRelease action = ResolveSpeedRelease(speedDragged, speedCancelled,
                    SpeedSelectorOpen, bounds.Contains(input.mousePosition));
                if (action != SpeedRelease.Cancel)
                    CommitSelectedSpeed(mode, action == SpeedRelease.Stop ? 0f : speedSelected);
                CancelSpeedSelection();
            }
            input.Use();
        }

        private static SpeedRelease ResolveSpeedRelease(bool dragged, bool cancelled, bool preview, bool onButton)
        {
            if (dragged)
                return cancelled ? SpeedRelease.Cancel : SpeedRelease.Confirm;
            return !preview && onButton ? SpeedRelease.Stop : SpeedRelease.Cancel;
        }

        private static bool InsideSpeedSelector(Vector2 pointer) =>
            (pointer - SpeedSelectionCentre).sqrMagnitude <= SpeedSelectionRadius * SpeedSelectionRadius;

        private static float SelectSpeed(Vector2 pointer, float maximum) =>
            Mathf.Round(maximum * Mathf.InverseLerp(SpeedSelectionCentre.y + SpeedSelectionRadius - 16f,
                SpeedSelectionCentre.y - SpeedSelectionRadius + 16f, pointer.y));

        private void CommitSelectedSpeed(SpeedMode mode, float speed)
        {
            switch (mode)
            {
                case SpeedMode.Space:
                    SetFlightSpeed(speed);
                    break;
                case SpeedMode.Planet:
                    if (speed <= 0f)
                        StopSurfaceFlight();
                    else
                        planetTargetThrottle = speed * .001f;
                    break;
                case SpeedMode.Valley:
                    if (speed <= 0f)
                        StopSurfaceFlight();
                    else
                        valleyTargetSpeed = speed;
                    break;
            }
        }

        private void CancelSpeedSelection()
        {
            if (speedMode == SpeedMode.None)
                return;
            if (GUIUtility.hotControl == speedSelectionControl)
                GUIUtility.hotControl = 0;
            speedMode = SpeedMode.None;
        }

        private void DrawSurfaceSpeedDial(SpeedMode mode, float target, float maximum, Rect panel)
        {
            Vector2 centre = panel.center;
            UpdateSpeedSelection(centre, 48f, mode, target, maximum);
            if (Event.current.type == EventType.Repaint)
            {
                DrawFlightDisc(centre, 49f, Aqua, speedMode == mode);
                DrawProtectionArcs(centre, 43f);
                DrawEnergyArc(centre, 42f);
            }
            flightSpeedText ??= new GUIStyle(hudButtonText) { wordWrap = false, fontSize = 27 };
            bool fast = shipSpeed >= 10000f;
            GUI.Label(new Rect(centre.x - 43, centre.y - 27, 86, 36),
                fast ? $"{shipSpeed * .001f:0.#}" : $"{shipSpeed:0}", flightSpeedText);
            GUI.Label(new Rect(centre.x - 36, centre.y + 8, 72, 21), fast ? "км/с" : "м/с", hudButtonText);
            DrawProtectionLegend(new Rect(panel.x + 7, panel.y + 10, 88, 55));
            GUI.Label(new Rect(centre.x + 55, centre.y - 37, 89, 21), $"{target / maximum:P0} тяги", hudSmall);
            GUI.Label(new Rect(centre.x + 55, centre.y - 19, 84, 17), "Энергия", hudSmall);
            GUI.Label(new Rect(centre.x + 55, centre.y - 3, 84, 17), "100%", hudSmall);
            DrawFlightViewButton(new Vector2(panel.x + 30f, panel.yMax - 23f));
        }

        private void DrawProtectionLegend(Rect area)
        {
            protectionLegendStyle ??= new GUIStyle(hudSmall) { wordWrap = false, fontSize = 11 };
            float width = area.width;
            GUI.Label(new Rect(area.x, area.y, width, 16), "Щиты 100%", protectionLegendStyle);
            GUI.Label(new Rect(area.x, area.y + 16, width, 16), "Броня 100%", protectionLegendStyle);
            GUI.Label(new Rect(area.x, area.y + 32, width, 16), "Корпус 100%", protectionLegendStyle);
        }

        private GUIStyle protectionLegendStyle;
        private static readonly Color EnergyTint = new Color32(130, 163, 250, 255);

        private static void DrawEnergyArc(Vector2 centre, float radius) =>
            DrawMeterArc(centre, radius, -72f, 72f, 1f, EnergyTint);

        private void DrawProtectionArcs(Vector2 centre, float radius)
        {
            // The flight test has three available protection layers with its full starting reserve.
            DrawMeterArc(centre, radius, 105f, 258f, 1f, new Color32(119, 222, 225, 255));
            DrawMeterArc(centre, radius - 5f, 105f, 258f, 1f, DialogueBrass);
            DrawMeterArc(centre, radius - 10f, 105f, 258f, 1f, new Color32(221, 229, 239, 255));
        }

        private static void DrawMeterArc(Vector2 centre, float radius, float from, float to, float fill, Color active)
        {
            const int marks = 16;
            int lit = Mathf.RoundToInt(marks * fill);
            for (int i = 0; i < marks; i++)
            {
                float angle = Mathf.Lerp(from, to, i / (float)(marks - 1)) * Mathf.Deg2Rad;
                Vector2 direction = new(Mathf.Cos(angle), Mathf.Sin(angle));
                Vector2 edge = centre + direction * radius;
                DrawCompassLine(edge, edge - direction * 3f, 1.7f, i < lit ? active : Frame);
            }
        }

        private void DrawSpeedSelector()
        {
            if (!SpeedSelectorOpen)
                return;

            Vector2 centre = SpeedSelectionCentre;
            Color accent = speedCancelled ? new Color32(246, 145, 137, 255) : Aqua;
            if (Event.current.type == EventType.Repaint)
            {
                DrawFlightDisc(centre, SpeedSelectionRadius, accent, true);
                DrawStickTexture(serverRing, centre, 132f, Color.Lerp(accent, Frame, .54f));
                DrawStickTexture(serverRing, centre, 106f, Frame);
                float y = Mathf.Clamp(speedSelectionPointer.y - centre.y, -146f, 146f);
                FillPanel(new Rect(centre.x - 91, centre.y + y, 14f, 2f), accent);
                FillPanel(new Rect(centre.x + 77, centre.y + y, 14f, 2f), accent);
                DrawFlightIcon(centre + new Vector2(0, -57), "speed", accent);
            }
            flightSpeedText ??= new GUIStyle(hudButtonText) { wordWrap = false, fontSize = 27 };
            GUI.Label(new Rect(centre.x - 106f, centre.y - 36f, 212f, 45f),
                speedCancelled ? "Отмена" : $"{speedSelected:0} м/с", flightSpeedText);
            GUI.Label(new Rect(centre.x - 118f, centre.y + 21f, 236f, 52f),
                speedCancelled ? "Скорость сохранится" : "Отпустите для выбора", hudButtonText);
            GUI.Label(new Rect(centre.x - 70f, centre.y - 133f, 140f, 26f), $"{speedSelectionMaximum:0} м/с", hudButtonText);
            GUI.Label(new Rect(centre.x - 70f, centre.y + 108f, 140f, 26f), "0 м/с", hudButtonText);
        }
    }
}
