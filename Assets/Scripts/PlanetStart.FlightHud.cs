using UnityEngine;

namespace EternalGalaxy
{
    public sealed partial class PlanetStart
    {
        private static readonly Rect FlightBrief = new Rect(24, 23, 370, 111);
        private static readonly Rect FlightActions = new Rect(726, 74, 250, 288);
        private static readonly Rect FlightTools = new Rect(726, 23, 250, 40);
        private static readonly Rect FlightReadout = new Rect(397, 390, 279, 72);
        private static readonly Rect FlightNavigatorButton = new Rect(24, 146, 158, 34);
        private static readonly Rect FlightNavigatorPanel = new Rect(96, 188, 266, 258);
        private bool flightNavigatorOpen;
        private Vector2 flightNavigatorScroll;
        private GUIStyle flightBriefText;
        private GUIStyle flightMarkerText;
        private GUIStyle flightSpeedText;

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

            if (DrawHudButton(new Rect(726, 23, 119, 39), "Карта"))
                orbitalMapOpen = true;
            if (DrawHudButton(new Rect(852, 23, 124, 39), "В космопорт"))
            {
                EndAcademyFlight();
                return;
            }
            if (DrawHudButton(FlightNavigatorButton, flightNavigatorOpen ? "Скрыть маршрут" : "Навигатор"))
                flightNavigatorOpen = !flightNavigatorOpen;
            if (flightNavigatorOpen)
                DrawFlightNavigator();
            DrawFlightActions();
            DrawFlightReadout();
            DrawOrbitMarker();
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
            GUI.Label(new Rect(108, top + 9, 209, 25), "Маршрут · Гелиос", dialogueTitle);
            if (DrawHudButton(new Rect(320, top + 8, 29, 28), "×"))
                flightNavigatorOpen = false;
            if (flightStage == FlightStage.FreeFlight)
            {
                var layout = new Rect(108, top + 46, 242, FlightNavigatorPanel.height - 61);
                flightNavigatorScroll = GUI.BeginScrollView(layout, flightNavigatorScroll,
                    new Rect(0, 0, 222, OrbitalDestinations.Length * 34f), false, true);
                for (int i = 0; i < OrbitalDestinations.Length; i++)
                {
                    float y = i * 34f;
                    if (DrawHudButton(new Rect(0, y, 147, 30), OrbitalDestinations[i].Name, i == orbitalTarget)
                        && i != orbitalTarget)
                        SelectOrbitalDestination(i);
                    float distance = Vector3.Distance(trainingShip.localPosition, OrbitalDestinations[i].Approach);
                    GUI.Label(new Rect(155, y, 65, 30), $"{distance:0} м", hudCaption);
                }
                GUI.EndScrollView();
                return;
            }

            GUI.Label(new Rect(111, top + 51, 224, 29), FlightTargetName(), dialogueTitle);
            GUI.Label(new Rect(111, top + 89, 224, 38), FlightRouteReady
                ? $"{Vector3.Distance(trainingShip.localPosition, FlightTarget):0} м до цели"
                : "Маршрут ещё не проложен", hudCaption);
            if (flightStage == FlightStage.Survey && !surveyRouteSet &&
                DrawHudButton(new Rect(111, top + 145, 237, 36), "Выбрать Селену", true))
                SelectOrbitalDestination(MoonIndex);
        }

        private void DrawFlightActions()
        {
            DrawHudCard(FlightActions, Aqua);
            GUI.Label(new Rect(738, 87, 225, 28), FlightTargetName(), dialogueTitle);
            GUI.Label(new Rect(738, 119, 225, 22), FlightRouteReady
                ? $"{Vector3.Distance(trainingShip.localPosition, FlightTarget):0} м до цели"
                : "Цель доступна в навигаторе", hudCaption);
            bool enabled = GUI.enabled;
            GUI.enabled = enabled && FlightRouteReady;
            if (DrawHudButton(new Rect(738, 155, 226, 37), "Подойти", flightOrder == FlightOrder.Approach))
                StartFlightOrder(FlightOrder.Approach);
            if (DrawHudButton(new Rect(738, 200, 226, 37), $"Орбита · {OrbitalRange:0} м", flightOrder == FlightOrder.Orbit))
                StartFlightOrder(FlightOrder.Orbit);
            if (DrawHudButton(new Rect(738, 245, 226, 37), $"Держать · {HoldingRange:0} м", flightOrder == FlightOrder.Hold))
                StartFlightOrder(FlightOrder.Hold);
            GUI.enabled = enabled;
            if (SelectedStation &&
                DrawHudButton(new Rect(738, 304, 226, 39), flightOrder == FlightOrder.Dock ? "Заходим в створ…" : "Стыковка", true))
            {
                if (CanDock)
                    DockAtMeridian();
                else if (flightOrder != FlightOrder.Dock)
                    StartFlightOrder(FlightOrder.Dock);
            }
            if (flightStage == FlightStage.Freight && trainingCargo)
            {
                GUI.enabled = enabled && CanDeliverTrainingCargo;
                if (DrawHudButton(new Rect(738, 304, 226, 39), "Передать груз", true))
                    DeliverTrainingCargo();
                GUI.enabled = enabled;
            }
        }

        private void DrawFlightReadout()
        {
            DrawHudCard(FlightReadout, Aqua);
            flightSpeedText ??= HudStyle(22, FontStyle.Bold, Color.white);
            GUI.Label(new Rect(411, 399, 107, 28), $"{shipSpeed:0} м/с", flightSpeedText);
            string status = flightOrder switch
            {
                FlightOrder.Approach => "Подход",
                FlightOrder.Orbit => "Орбита",
                FlightOrder.Hold => "Дистанция",
                FlightOrder.Dock => "Стыковка",
                FlightOrder.Manual => "Ручной курс",
                _ => shipSpeed > 0.1f ? "Торможение" : "Стоп"
            };
            GUI.Label(new Rect(411, 432, 152, 21), status, hudCaption);
            const int segments = 13;
            int filled = Mathf.CeilToInt(segments * Mathf.Clamp01(shipSpeed / MaximumSchoolSpeed));
            for (int i = 0; i < segments; i++)
                FillPanel(new Rect(520 + i * 5, 414, 3, 10), i < filled ? Aqua : Frame);
            if (DrawHudButton(new Rect(593, 409, 70, 38), "Стоп"))
                BrakeTrainingShip();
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
            !FlightBrief.Contains(point) && !FlightTools.Contains(point) && !FlightActions.Contains(point)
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
