using UnityEngine;

namespace EternalGalaxy
{
    public sealed partial class PlanetStart
    {
        private static readonly Rect FlightBrief = new Rect(24, 23, 370, 111);
        private static readonly Rect FlightActions = new Rect(748, 74, 228, 172);
        private static readonly Rect FlightTools = new Rect(726, 23, 250, 40);
        private static readonly Rect FlightReadout = new Rect(331, 388, 338, 74);
        private static readonly Rect FlightSpeedControl = new Rect(338, 393, 98, 64);
        private static readonly Rect FlightNavigatorButton = new Rect(24, 146, 133, 34);
        private bool flightNavigatorOpen;
        private Vector2 flightNavigatorScroll;
        private GUIStyle flightBriefText;
        private GUIStyle flightMarkerText;
        private GUIStyle flightSpeedText;
        private GUIStyle flightSystemText;
        private enum FlightAdjustment { None, Orbit, Speed }
        private FlightAdjustment flightAdjustment;
        private int flightAdjustmentControl;
        private float flightAdjustmentStart;
        private int flightAdjustmentInitialValue;
        private int flightAdjustmentValue;
        private bool flightAdjustmentDragged;

        private Rect FlightNavigatorPanel => new Rect(24, 188, 249, flightStage == FlightStage.FreeFlight ? 241f
            : flightStage == FlightStage.Survey && !surveyRouteSet ? 137f : 100f);

        private bool FlightContextAction => SelectedStation || (flightStage == FlightStage.Freight && trainingCargo);

        private void DrawFlightHud()
        {
            if (departureCadet != null)
            {
                DrawHudCard(FlightBrief, DialogueBrass);
                GUI.Label(new Rect(36, 34, 340, 26), "КВ-01 «Кадет» · Старт", dialogueTitle);
                GUI.Label(new Rect(36, 65, 340, 28), "Выход на учебную орбиту", hudCaption);
                return;
            }
            if (orbitalMapOpen)
            {
                DrawOrbitalMap();
                return;
            }
            if (stationDocked)
            {
                DrawMeridian();
                return;
            }

            HandleEskin();
            flightBriefText ??= new GUIStyle(dialogueText) { alignment = TextAnchor.UpperLeft };
            DrawHudCard(FlightBrief, DialogueBrass);
            string title = flightStage == FlightStage.FreeFlight ? "Гелиос · Свободный полёт" : LessonNames[(int)flightStage];
            GUI.Label(new Rect(36, 34, 346, 26), title, dialogueTitle);
            GUI.Label(new Rect(36, 65, 346, 62), FlightInstruction(), flightBriefText);
            DrawFlightReadout();

            if (DrawHudButton(new Rect(726, 23, 119, 39), "Карта"))
                orbitalMapOpen = true;
            if (DrawHudButton(new Rect(852, 23, 124, 39), "В космопорт"))
            {
                EndAcademyFlight();
                return;
            }
            if (DrawHudButton(FlightNavigatorButton, "    Навигатор", flightNavigatorOpen))
                flightNavigatorOpen = !flightNavigatorOpen;
            DrawFlightIcon(FlightNavigatorButton.position + new Vector2(17, 17), "route",
                flightNavigatorOpen ? HudSurface : Aqua);
            if (flightNavigatorOpen)
                DrawFlightNavigator();
            DrawFlightActions();
            DrawOrbitMarker();
            DrawFlightAdjustmentPreview();
            DrawChatAndEskin();
        }

        private string FlightInstruction() => flightStage switch
        {
            FlightStage.Launch => "Нажмите «Подойти», чтобы выйти на курс к первому маяку.",
            FlightStage.Gates => $"Пройдите маяк {gateIndex + 1} из {OrbitGates.Length}. Курс обновится на каждом маяке.",
            FlightStage.Dock => "Выберите «Стыковка». Корабль сам зайдёт в створ и сбросит скорость.",
            FlightStage.Freight => trainingCargo ? "Подойдите к бую М-02 и передайте контейнер."
                : "Состыкуйтесь с «Меридианом» и возьмите учебный контейнер.",
            FlightStage.Survey => surveyRouteSet ? "Подойдите к Селене. Корабль сам сбавит ход у контрольной точки."
                : "Выберите Селену в навигаторе или на карте системы.",
            _ => "Выберите цель в навигаторе. Свайп вращает камеру."
        };

        private string FlightTargetName() => flightStage switch
        {
            FlightStage.Launch => "Стартовый маяк",
            FlightStage.Gates => $"Маяк {gateIndex + 1} / {OrbitGates.Length}",
            FlightStage.Dock => "Меридиан",
            FlightStage.Freight => trainingCargo ? "Грузовой буй М-02" : "Меридиан",
            FlightStage.Survey => "Селена",
            _ => OrbitalDestinations[orbitalTarget].Name
        };

        private void DrawFlightNavigator()
        {
            DrawHudCard(FlightNavigatorPanel, Aqua);
            float top = FlightNavigatorPanel.y;
            GUI.Label(new Rect(36, top + 9, 190, 25), "Маршрут", dialogueTitle);
            if (DrawHudButton(new Rect(231, top + 8, 29, 28), "×"))
                flightNavigatorOpen = false;
            if (flightStage == FlightStage.FreeFlight)
            {
                var layout = new Rect(36, top + 43, 224, FlightNavigatorPanel.height - 54);
                flightNavigatorScroll = GUI.BeginScrollView(layout, flightNavigatorScroll,
                    new Rect(0, 0, 204, OrbitalDestinations.Length * 34f), false, true);
                for (int i = 0; i < OrbitalDestinations.Length; i++)
                {
                    float y = i * 34f;
                    if (DrawHudButton(new Rect(0, y, 139, 30), OrbitalDestinations[i].Name, i == orbitalTarget)
                        && i != orbitalTarget)
                        SelectOrbitalDestination(i);
                    float distance = Vector3.Distance(trainingShip.localPosition, OrbitalDestinations[i].Approach);
                    GUI.Label(new Rect(146, y, 58, 30), $"{distance:0} м", hudCaption);
                }
                GUI.EndScrollView();
                return;
            }

            GUI.Label(new Rect(36, top + 42, 221, 26), FlightTargetName(), dialogueTitle);
            GUI.Label(new Rect(36, top + 70, 221, 22), FlightRouteReady
                ? $"{Vector3.Distance(trainingShip.localPosition, FlightTarget):0} м до цели"
                : "Маршрут ещё не проложен", hudCaption);
            if (flightStage == FlightStage.Survey && !surveyRouteSet &&
                DrawHudButton(new Rect(36, top + 94, 224, 32), "Выбрать Селену", true))
                SelectOrbitalDestination(MoonIndex);
        }

        private void DrawFlightActions()
        {
            var panel = FlightActions;
            if (FlightContextAction)
                panel.height += 40;
            DrawHudCard(panel, Aqua);
            GUI.Label(new Rect(758, 82, 208, 26), FlightTargetName(), dialogueTitle);
            GUI.Label(new Rect(758, 110, 208, 20), FlightRouteReady
                ? $"{Vector3.Distance(trainingShip.localPosition, FlightTarget):0} м до цели"
                : "Цель доступна в навигаторе", hudCaption);
            bool enabled = GUI.enabled;
            GUI.enabled = enabled && FlightRouteReady;
            if (DrawHudButton(new Rect(758, 135, 208, 31), "Подойти", flightOrder == FlightOrder.Approach))
                StartFlightOrder(FlightOrder.Approach);
            var orbitControl = new Rect(758, 170, 208, 31);
            UpdateFlightAdjustment(orbitControl, FlightAdjustment.Orbit, Mathf.RoundToInt(orbitalRange),
                MinimumOrbitalRange, MaximumOrbitalRange);
            bool orbitSelected = flightOrder == FlightOrder.Orbit;
            FillPanel(orbitControl, orbitSelected ? Aqua : new Color32(34, 57, 72, 255));
            int range = flightAdjustment == FlightAdjustment.Orbit ? flightAdjustmentValue : Mathf.RoundToInt(orbitalRange);
            GUI.Label(orbitControl, $"Орбита · {range} м  ↕", orbitSelected ? hudPrimaryText : hudButtonText);
            if (DrawHudButton(new Rect(758, 205, 208, 31), $"Держать · {HoldingRange:0} м", flightOrder == FlightOrder.Hold))
                StartFlightOrder(FlightOrder.Hold);
            GUI.enabled = enabled;
            if (SelectedStation &&
                DrawHudButton(new Rect(758, 245, 208, 31), flightOrder == FlightOrder.Dock ? "Заходим в створ…" : "Стыковка", true))
            {
                if (CanDock)
                    DockAtMeridian();
                else if (flightOrder != FlightOrder.Dock)
                    StartFlightOrder(FlightOrder.Dock);
            }
            if (flightStage == FlightStage.Freight && trainingCargo)
            {
                GUI.enabled = enabled && CanDeliverTrainingCargo;
                if (DrawHudButton(new Rect(758, 245, 208, 31), "Передать груз", true))
                    DeliverTrainingCargo();
                GUI.enabled = enabled;
            }
        }

        private void DrawFlightReadout()
        {
            DrawHudCard(FlightReadout, Aqua);
            int currentSetting = Mathf.RoundToInt(flightOrder == FlightOrder.Stop ? shipSpeed : flightSpeedLimit);
            UpdateFlightAdjustment(FlightSpeedControl, FlightAdjustment.Speed, currentSetting, 0, (int)MaximumSchoolSpeed);
            flightSpeedText ??= new GUIStyle(hudButtonText) { wordWrap = false, fontSize = 14 };
            DrawSpeedDial(new Vector2(369, 424));
            GUI.Label(new Rect(386, 401, 50, 23), $"{shipSpeed:0} м/с", flightSpeedText);
            flightSystemText ??= new GUIStyle(flightSpeedText) { fontSize = 12 };
            GUI.Label(new Rect(387, 427, 44, 22), "Тяга ↕", flightSystemText);
            DrawFlightSystem(460, "shield", "Щиты", Aqua);
            DrawFlightSystem(514, "armor", "Броня", DialogueBrass);
            DrawFlightSystem(568, "power", "Энергия", Aqua);
            if (DrawHudButton(new Rect(604, 406, 55, 37), "Стоп"))
                BrakeTrainingShip();
        }

        private void DrawFlightAdjustmentPreview()
        {
            if (flightAdjustment == FlightAdjustment.None)
                return;
            bool speed = flightAdjustment == FlightAdjustment.Speed;
            var preview = speed ? new Rect(342, 325, 182, 55) : new Rect(552, 155, 184, 55);
            DrawHudCard(preview, Aqua);
            string value = speed ? $"{flightAdjustmentValue} м/с" : $"{flightAdjustmentValue} м";
            GUI.Label(new Rect(preview.x + 10, preview.y + 4, preview.width - 20, 25),
                speed ? $"Задано · {value}" : $"Орбита · {value}", hudButtonText);
            GUI.Label(new Rect(preview.x + 24, preview.y + 30, preview.width - 28, 17),
                "Вверх +   Вниз −", hudSmall);
        }

        private void UpdateFlightAdjustment(Rect area, FlightAdjustment kind, int value, int minimum, int maximum)
        {
            int id = GUIUtility.GetControlID(FocusType.Passive, area);
            Event input = Event.current;
            if (input.GetTypeForControl(id) == EventType.MouseDown && GUI.enabled && input.button == 0
                && area.Contains(input.mousePosition))
            {
                flightAdjustment = kind;
                flightAdjustmentControl = GUIUtility.hotControl = id;
                flightAdjustmentStart = input.mousePosition.y;
                flightAdjustmentInitialValue = flightAdjustmentValue = value;
                flightAdjustmentDragged = false;
                input.Use();
            }
            if (flightAdjustment != kind || GUIUtility.hotControl != id)
                return;
            EventType type = input.GetTypeForControl(id);
            if (type != EventType.MouseDrag && type != EventType.MouseUp)
                return;
            float delta = flightAdjustmentStart - input.mousePosition.y;
            flightAdjustmentDragged |= Mathf.Abs(delta) >= 5f;
            if (flightAdjustmentDragged)
                flightAdjustmentValue = Mathf.Clamp(flightAdjustmentInitialValue + Mathf.RoundToInt(delta / 3f), minimum, maximum);
            if (type == EventType.MouseUp)
            {
                if (kind == FlightAdjustment.Orbit && (flightAdjustmentDragged || area.Contains(input.mousePosition)))
                {
                    orbitalRange = flightAdjustmentValue;
                    StartFlightOrder(FlightOrder.Orbit);
                }
                else if (kind == FlightAdjustment.Speed && flightAdjustmentDragged)
                    SetFlightSpeed(flightAdjustmentValue);
                CancelFlightAdjustment();
            }
            input.Use();
        }

        private void CancelFlightAdjustment()
        {
            if (flightAdjustment == FlightAdjustment.None)
                return;
            if (GUIUtility.hotControl == flightAdjustmentControl)
                GUIUtility.hotControl = 0;
            flightAdjustment = FlightAdjustment.None;
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused)
                CancelFlightAdjustment();
        }

        private void DrawSpeedDial(Vector2 center)
        {
            if (Event.current.type != EventType.Repaint)
                return;
            const int marks = 16;
            int filled = Mathf.RoundToInt(marks * shipSpeed / MaximumSchoolSpeed);
            for (int i = 0; i < marks; i++)
            {
                float angle = (135f + i * 18f) * Mathf.Deg2Rad;
                var axis = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                DrawCompassLine(center + axis * 17f, center + axis * 24f, 2.4f, i < filled ? Aqua : Frame);
            }
            DrawFlightIcon(center, "speed", Aqua);
        }

        private void DrawFlightSystem(float x, string icon, string label, Color color)
        {
            DrawFlightIcon(new Vector2(x, 413), icon, color);
            GUI.Label(new Rect(x - 26, 430, 52, 18), label, flightSystemText);
        }

        private static void DrawFlightIcon(Vector2 center, string icon, Color color)
        {
            if (Event.current.type != EventType.Repaint)
                return;
            void Stroke(float x1, float y1, float x2, float y2) =>
                DrawCompassLine(center + new Vector2(x1, y1), center + new Vector2(x2, y2), 1.8f, color);
            switch (icon)
            {
                case "route":
                    Stroke(-8, -4, 8, -8); Stroke(8, -8, 3, 8); Stroke(3, 8, 0, 0); Stroke(0, 0, -8, -4);
                    break;
                case "speed":
                    Stroke(-7, 5, -4, -2); Stroke(-4, -2, 4, -2); Stroke(4, -2, 7, 5); Stroke(0, 4, 5, -6);
                    break;
                case "shield":
                    Stroke(-7, -5, 0, -9); Stroke(0, -9, 7, -5); Stroke(7, -5, 6, 3);
                    Stroke(6, 3, 0, 9); Stroke(0, 9, -6, 3); Stroke(-6, 3, -7, -5);
                    break;
                case "armor":
                    Stroke(-8, -6, 0, -1); Stroke(0, -1, 8, -6);
                    Stroke(-8, 1, 0, 6); Stroke(0, 6, 8, 1);
                    break;
                case "power":
                    Stroke(1, -9, -5, 1); Stroke(-5, 1, 3, -1); Stroke(3, -1, -1, 9);
                    break;
            }
        }

        private void DrawOrbitMarker()
        {
            if (!orbitMarker.gameObject.activeSelf || Event.current.type != EventType.Repaint || stationDocked)
                return;
            Vector3 point = view.WorldToScreenPoint(orbitMarker.position);
            Rect layout = InterfaceArea(out float scale);
            Vector2 logical = InterfacePoint(point, layout, scale);
            if (point.z <= 0f)
            {
                Vector3 relative = view.transform.InverseTransformPoint(orbitMarker.position);
                logical = new Vector2(relative.x >= 0f ? 665f : 176f, 238f);
            }
            logical.x = Mathf.Clamp(logical.x, flightNavigatorOpen ? 429f : 166f, 659f);
            logical.y = Mathf.Clamp(logical.y, 147f, 365f);
            var labelArea = new Rect(logical.x - 62, logical.y - 14, 124, 28);
            if (labelArea.Overlaps(eskinPlacement.Area))
                return;
            flightMarkerText ??= new GUIStyle(hudButtonText) { wordWrap = false, fontSize = 15 };
            DrawHudCard(labelArea, Aqua);
            float meters = Vector3.Distance(trainingShip.localPosition, FlightTarget);
            GUI.Label(labelArea, point.z > 0f ? $"Цель · {meters:0} м" : $"Позади · {meters:0} м", flightMarkerText);
        }

        private bool CanStartOrbitLook(Vector2 point) =>
            flightAdjustment == FlightAdjustment.None &&
            !FlightBrief.Contains(point) && !FlightTools.Contains(point) && !FlightActions.Contains(point)
            && (!FlightContextAction || !new Rect(FlightActions.x, FlightActions.yMax, FlightActions.width, 40).Contains(point))
            && !FlightReadout.Contains(point) && !FlightNavigatorButton.Contains(point)
            && (!flightNavigatorOpen || !FlightNavigatorPanel.Contains(point))
            && !eskinPlacement.Area.Contains(point);

        private void ReadOrbitCamera()
        {
            Rect area = InterfaceArea(out float scale);
            if (Input.touchCount > 0)
            {
                mouseLooking = false;
                if (pinchFirstFinger >= 0)
                {
                    UpdatePinch(orbitCamera: true);
                    return;
                }
                if (TryStartPinch(area, scale, orbitCamera: true))
                    return;
                for (int i = 0; i < Input.touchCount; i++)
                {
                    Touch touch = Input.GetTouch(i);
                    if (touch.phase == TouchPhase.Began && lookFinger < 0 &&
                        CanStartOrbitLook(InterfacePoint(touch.position, area, scale)))
                        lookFinger = touch.fingerId;
                    if (touch.fingerId != lookFinger)
                        continue;
                    if (!IsActiveTouch(touch))
                        lookFinger = -1;
                    else if (touch.phase == TouchPhase.Moved)
                        RotateOrbitCamera(touch.deltaPosition / scale);
                }
                return;
            }

            lookFinger = -1;
            ResetPinch();
            Vector2 pointer = Input.mousePosition;
            bool available = CanStartOrbitLook(InterfacePoint(pointer, area, scale));
            float wheel = Input.mouseScrollDelta.y;
            if (available && wheel != 0f)
                ZoomOrbitCamera(Mathf.Pow(0.86f, wheel));
            int button = Application.isMobilePlatform ? 0 : 1;
            if (Input.GetMouseButtonDown(button))
            {
                mouseLooking = available;
                lastLookPointer = pointer;
            }
            if (!Input.GetMouseButton(button))
                mouseLooking = false;
            if (mouseLooking)
            {
                RotateOrbitCamera((pointer - lastLookPointer) / scale);
                lastLookPointer = pointer;
            }
        }

        private void RotateOrbitCamera(Vector2 delta)
        {
            orbitCameraYaw = Mathf.Repeat(orbitCameraYaw + delta.x * LookSensitivity, 360f);
            orbitCameraPitch = Mathf.Clamp(orbitCameraPitch - delta.y * LookSensitivity, -65f, 70f);
        }

        private void ZoomOrbitCamera(float factor) =>
            orbitCameraDistance = Mathf.Clamp(orbitCameraDistance * factor, 5f, 31f);
    }
}
