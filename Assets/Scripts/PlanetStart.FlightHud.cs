using UnityEngine;

namespace EternalGalaxy
{
    public sealed partial class PlanetStart
    {
        private const float FlightPointerDragDistanceSquared = 36f;
        private int orbitLookButton = -1;
        private bool orbitMouseDragging;
        private Vector2 lastOrbitLookPoint;
        private static readonly Rect DepartureBrief = new Rect(105, 75, 358, 119);
        private static readonly GUIContent OrbitLocationLabel = new("Гелиос · Орбита Новой Эдем", "Открыть орбитальную карту");
        private static readonly Rect DockCorridorPanel = new Rect(105, 75, 358, 112);
        private bool flightBriefOpen;
        private bool flightActionsOpen;
        private bool flightNavigatorOpen;
        private string flightSystemDetail;
        private float flightSystemDetailUntil;
        private Vector2 flightNavigatorScroll;
        private GUIStyle flightBriefText;
        private GUIStyle flightSpeedText;
        private GUIStyle flightTargetText;
        private GUIStyle flightDistanceText;
        private enum FlightAdjustment { None, Orbit, Warp }
        private FlightAdjustment flightAdjustment;
        private int flightAdjustmentControl;
        private Vector2 flightAdjustmentStart;
        private int flightAdjustmentInitialValue;
        private int flightAdjustmentValue;
        private bool flightAdjustmentDragged;
        private float flightAdjustmentStartedAt;
        private const float FlightHoldSeconds = 0.4f;
        private bool FlightAdjustmentPreview => flightAdjustment != FlightAdjustment.None &&
            (flightAdjustmentDragged || Time.unscaledTime - flightAdjustmentStartedAt >= FlightHoldSeconds);

        private Vector2 FlightToolCenter(int row) =>
            FlightToolsOrigin + new Vector2(24f, 24f + 50f * row);

        private Vector2 FlightToolsOrigin => chatSafeBounds.min + new Vector2(13f, 80f);
        private Rect FlightBrief => new Rect(ChatDockArea.x, ChatDockArea.yMin - 145f, 320f, 136f);
        private bool FlightBriefVisible => flightBriefOpen && (!chatOpen || !ChatHitArea.Overlaps(FlightBrief));
        private Rect FlightNavigatorPanel
        {
            get
            {
                Vector2 top = FlightToolsOrigin + new Vector2(60f, 0f);
                float height = flightStage == FlightStage.FreeFlight ? 241f : 109f;
                if (FlightBriefVisible)
                    height = Mathf.Min(height, FlightBrief.yMin - top.y - 8f);
                return new Rect(top, new Vector2(249f, height));
            }
        }

        private Rect FlightActions => new Rect(368f, chatSafeBounds.yMax - 52f, 264f, 48f);
        private float FlightReadoutOffset => Mathf.Min(0f, FlightActions.yMin - 478f);
        private Rect ReadoutRect(float x, float y, float width, float height) =>
            new Rect(x, y + FlightReadoutOffset, width, height);
        private Rect SpaceFlightStatus => ReadoutRect(362f, 300f, 276f, 35f);
        private Rect FlightTargetChip => ReadoutRect(362f, 260f, 276f, 32f);
        private Rect FlightReadout => ReadoutRect(344f, 346f, 312f, 125f);

        private void DrawFlightHud()
        {
            if (flightHudHidden)
            {
                if (DrawHudButton(new Rect(426, 447, 148, 29), "Показать HUD"))
                    flightHudHidden = false;
                return;
            }
            if (MeridianFreightActive)
            {
                DrawMeridianFreightHud();
                return;
            }
            if (ValleyFlightActive)
            {
                DrawValleyFlightHud();
                DrawFlightViewMenu();
                return;
            }
            if (departureShip != null)
            {
                DrawHudCard(DepartureBrief, DialogueBrass);
                GUI.Label(new Rect(117, 87, 332, 26), kernManualFlight ? "«Керн»" : "Учебный «Кадет»", dialogueTitle);
                GUI.Label(new Rect(117, 121, 332, 28), "Выход на орбиту", hudCaption);
                return;
            }
            if (OnDockCorridor)
            {
                DrawHudCard(DockCorridorPanel, DialogueBrass);
                string phase = dockTransit == DockTransit.Arrival ? "Стыковка"
                    : dockTransitElapsed < DockTransitSeconds * .55f ? "Отход от причала" : "Выход из дока";
                GUI.Label(new Rect(117, 85, 334, 26), phase, dialogueTitle);
                GUI.Label(new Rect(117, 116, 334, 22), $"Скорость {shipSpeed:0} м/с", hudCaption);
                GUI.Label(new Rect(117, 146, 334, 22), "Управление у диспетчера «Меридиана»", hudCaption);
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
            if (DrawHudIdentity(OrbitLocationLabel, opensMap: true))
                OpenFlightMap();
            DrawFlightReadout();
            if (Application.isMobilePlatform && !chatOpen && !eskinOpen)
                DrawJoystick();

            Vector2 helpCenter = FlightToolCenter(2);
            if (DrawFlightPad(FlightToolCenter(0), "route", Aqua, flightNavigatorOpen))
                flightNavigatorOpen = !flightNavigatorOpen;
            if (DrawFlightPad(FlightToolCenter(1), "map", Aqua, false))
                OpenFlightMap();
            if (DrawFlightPad(helpCenter, "help", DialogueBrass, flightBriefOpen))
                flightBriefOpen = !flightBriefOpen;
            if (FlightBriefVisible && DrawFlightBrief())
                return;
            if (flightNavigatorOpen)
                DrawFlightNavigator();
            if (flightStage != FlightStage.FreeFlight)
                GUI.Label(new Rect(helpCenter.x - 12f, helpCenter.y + 24f, 40f, 21f),
                    $"{(int)flightStage + 1}/{LessonNames.Length}", hudCaption);
            DrawFlightTarget();
            if (flightActionsOpen)
                DrawFlightActions();
            if (DrawAcademyFlightAction())
                return;
            DrawOrbitMarker();
            DrawFlightAdjustmentPreview();
            DrawFlightViewMenu();
            DrawChatAndEskin();
            DrawSpaceObjectMenu();
        }

        private void OpenFlightMap()
        {
            orbitalMapTarget = flightStage == FlightStage.Survey ? MoonIndex : orbitalTarget;
            orbitalMapOpen = true;
        }

        private Rect AcademyFlightActionArea => CanDeliverTrainingCargo ? InteractionAboveChat : SpaceFlightStatus;

        private bool DrawAcademyFlightAction()
        {
            bool needsDock = flightStage == FlightStage.Dock || flightStage == FlightStage.Freight && !trainingCargo;
            string action = flightStage switch
            {
                FlightStage.FreeFlight => quests.AcademyDebriefDue ? "К Тае на итоговый разбор" : null,
                _ when needsDock => "Стыковка с «Меридианом»",
                FlightStage.Freight => CanDeliverTrainingCargo ? "Передать учебный груз" : "Подойти к бую М-02",
                FlightStage.Survey => surveyRouteSet ? "Подойти к Селене" : "Выбрать Селену для зачёта",
                _ => "Подойти к маяку"
            };
            Rect area = AcademyFlightActionArea;
            if (action == null || (chatOpen && ChatHitArea.Overlaps(area)) || !DrawHudButton(area, action, primary: true))
                return false;
            if (flightStage == FlightStage.FreeFlight)
            {
                EndAcademyFlight();
                return true;
            }
            if (needsDock)
                RequestStationDock();
            else if (CanDeliverTrainingCargo)
                DeliverTrainingCargo();
            else if (flightStage == FlightStage.Survey && !surveyRouteSet)
                SelectOrbitalDestination(MoonIndex);
            else
                StartFlightOrder(FlightOrder.Approach);
            return false;
        }

        private bool DrawFlightBrief()
        {
            flightBriefText ??= new GUIStyle(dialogueText) { alignment = TextAnchor.UpperLeft };
            Rect brief = FlightBrief;
            DrawHudCard(brief, DialogueBrass);
            string title = flightStage == FlightStage.FreeFlight ? "Свободный полёт" : LessonNames[(int)flightStage];
            GUI.Label(new Rect(brief.x + 12f, brief.y + 9f, brief.width - 24f, 26), title, dialogueTitle);
            GUI.Label(new Rect(brief.x + 12f, brief.y + 38f, brief.width - 24f, 60), FlightInstruction(), flightBriefText);
            if (!DrawHudButton(new Rect(brief.x + 12f, brief.y + 100f, 145, 29), "В космопорт"))
                return false;
            EndAcademyFlight();
            return true;
        }

        private string FlightInstruction() => flightStage switch
        {
            FlightStage.Launch => "Стрелка — подход. Потяните шкалу, чтобы задать скорость.",
            FlightStage.Gates => $"Пройдите маяк {gateIndex + 1} из {OrbitGates.Length} командой подхода.",
            FlightStage.Dock => "Значок ангара запускает автоматическую стыковку.",
            FlightStage.Freight => trainingCargo ? "Подойдите к бую М-02 и передайте груз."
                : "Состыкуйтесь с «Меридианом» и возьмите груз.",
            FlightStage.Survey => surveyRouteSet ? "Подойдите к Селене." : "Выберите Селену в навигаторе.",
            _ => "± меняют ход, «Стоп» тормозит.\nВыберите цель и нажмите «Орбита»."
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
            Rect panel = FlightNavigatorPanel;
            DrawHudCard(panel, Aqua);
            float left = panel.x + 12;
            float top = panel.y;
            GUI.Label(new Rect(left, top + 9, 190, 25), "Учебные цели", dialogueTitle);
            if (DrawHudButton(new Rect(panel.xMax - 42, top + 8, 29, 28), "×"))
                flightNavigatorOpen = false;
            if (flightStage == FlightStage.FreeFlight)
            {
                var layout = new Rect(left, top + 43, 224, panel.height - 54);
                flightNavigatorScroll = GUI.BeginScrollView(layout, flightNavigatorScroll,
                    new Rect(0, 0, 204, OrbitalDestinations.Length * 34f), false, true);
                for (int i = 0; i < OrbitalDestinations.Length; i++)
                {
                    float y = i * 34f;
                    if (DrawHudButton(new Rect(0, y, 139, 30), OrbitalDestinations[i].Name, i == orbitalTarget)
                        && i != orbitalTarget)
                    {
                        SelectOrbitalDestination(i);
                        flightActionsOpen = true;
                    }
                    float distance = Vector3.Distance(trainingShip.localPosition, OrbitalDestinations[i].Approach);
                    GUI.Label(new Rect(146, y, 58, 30), $"{distance:0} м", hudCaption);
                }
                GUI.EndScrollView();
                return;
            }

            if (FlightRouteReady)
            {
                GUI.Label(new Rect(left, top + 43, 221, 26), FlightTargetName(), dialogueTitle);
                GUI.Label(new Rect(left, top + 73, 221, 21), $"Курс {shipHeading:0}°", hudCaption);
            }
            if (flightStage == FlightStage.Survey && !surveyRouteSet &&
                DrawHudButton(new Rect(left, top + 50, 224, 33), "Выбрать Селену", true))
            {
                SelectOrbitalDestination(MoonIndex);
                flightActionsOpen = true;
            }
        }

        private void DrawFlightTarget()
        {
            Rect chip = FlightTargetChip;
            DrawHudCard(chip, flightActionsOpen ? Aqua : null);
            if (GUI.Button(chip, GUIContent.none, GUIStyle.none))
            {
                spaceObjectMenu.Reset();
                if (FlightRouteReady)
                    flightActionsOpen = !flightActionsOpen;
                else
                    flightNavigatorOpen = true;
            }
            flightTargetText ??= new GUIStyle(dialogueTitle) { wordWrap = false, fontSize = 17, clipping = TextClipping.Clip };
            flightDistanceText ??= new GUIStyle(hudCaption) { wordWrap = false };
            string distance = FlightRouteReady ? $"{Vector3.Distance(trainingShip.localPosition, FlightTarget):0} м" : "Выбрать цель";
            if (OnLocalOrbit)
                distance = $"Радиус {FormatOrbitHudRadius(OrbitRadius)}";
            float distanceWidth = Mathf.Ceil(flightDistanceText.CalcSize(new GUIContent(distance)).x) + 4f;
            float distanceX = chip.xMax - 34f - distanceWidth;
            GUI.Label(new Rect(chip.x + 12f, chip.y, distanceX - chip.x - 20f, chip.height), FlightTargetName(), flightTargetText);
            GUI.Label(new Rect(distanceX, chip.y, distanceWidth, chip.height), distance, flightDistanceText);
            DrawFlightIcon(new Vector2(chip.xMax - 21f, chip.center.y), flightActionsOpen ? "collapse" : "expand", HudMuted);
        }

        private void DrawFlightActions()
        {
            Vector2 center = FlightActions.center;
            Vector2 approach = center - Vector2.right * 54f;
            Vector2 orbitAction = center;
            Vector2 hold = center + Vector2.right * 54f;
            Vector2 context = center + Vector2.right * 108f;
            Vector2 warp = center - Vector2.right * 108f;
            bool enabled = GUI.enabled;
            GUI.enabled = enabled && FlightRouteReady;
            if (DrawFlightPad(approach, "approach", Aqua, flightOrder == FlightOrder.Approach))
                StartFlightOrder(FlightOrder.Approach);
            if (flightStage == FlightStage.Survey ||
                (flightStage == FlightStage.FreeFlight && (SpaceActions(orbitalTarget) & SpaceTargetActions.Orbit) != 0))
            {
                UpdateFlightAdjustment(FlightPadArea(orbitAction), FlightAdjustment.Orbit, Mathf.RoundToInt(OrbitRadius),
                    OrbitMinimum, OrbitMaximum);
                PaintFlightPad(orbitAction, "orbit", Aqua, flightOrder == FlightOrder.Orbit || flightAdjustment == FlightAdjustment.Orbit);
            }
            if (DrawFlightPad(hold, "hold", Aqua, flightOrder == FlightOrder.Hold))
                StartFlightOrder(FlightOrder.Hold);
            GUI.enabled = enabled;
            if (flightStage == FlightStage.FreeFlight)
            {
                bool engaged = flightOrder == FlightOrder.Warp;
                GUI.enabled = enabled && (CanWarp || flightAdjustment == FlightAdjustment.Warp) && !engaged;
                int maxExitRange = Mathf.Clamp(Mathf.FloorToInt(Vector3.Distance(trainingShip.localPosition, FlightTarget) - 25f),
                    MinimumWarpRange, MaximumWarpRange);
                UpdateFlightAdjustment(FlightPadArea(warp), FlightAdjustment.Warp,
                    Mathf.Min(Mathf.RoundToInt(warpRange), maxExitRange), MinimumWarpRange, maxExitRange);
                PaintFlightPad(warp, "warp", new Color32(189, 168, 255, 255),
                    engaged || flightAdjustment == FlightAdjustment.Warp);
                GUI.enabled = enabled;
            }
            if (SelectedStation && DrawFlightPad(context, "dock", DialogueBrass, flightOrder == FlightOrder.Dock))
                RequestStationDock();
            if (flightStage == FlightStage.Freight && trainingCargo)
            {
                GUI.enabled = enabled && CanDeliverTrainingCargo;
                if (DrawFlightPad(context, "cargo", DialogueBrass, false))
                    DeliverTrainingCargo();
                GUI.enabled = enabled;
            }
        }

        private void RequestStationDock()
        {
            if (CanDock)
                DockAtMeridian();
            else if (flightOrder != FlightOrder.Dock)
                StartFlightOrder(FlightOrder.Dock);
        }

        private void DrawFlightReadout()
        {
            Vector2 speedDialCenter = new Vector2(500f, 404f + FlightReadoutOffset);
            float currentSetting = flightOrder == FlightOrder.Stop ? shipSpeed : flightSpeedLimit;
            if (flightOrder != FlightOrder.Warp)
                UpdateSpeedSelection(speedDialCenter, 55f, SpeedMode.Space, currentSetting, MaximumSchoolSpeed);
            if (flightStage == FlightStage.FreeFlight && !quests.AcademyDebriefDue &&
                flightSystemDetail == null && !FlightAdjustmentPreview)
                DrawFlightHint(SpaceFlightStatus, SpaceFlightMode());
            DrawSpeedDial(speedDialCenter);
            flightSpeedText ??= new GUIStyle(hudButtonText) { wordWrap = false, fontSize = 27 };
            GUI.Label(ReadoutRect(465, 385, 70, 33), $"{shipSpeed:0}", flightSpeedText);
            GUI.Label(ReadoutRect(473, 416, 54, 18), "м/с", hudButtonText);
            DrawProtectionLegend(ReadoutRect(353, 360, 85, 55));
            DrawFlightViewButton(new Vector2(383, 440f + FlightReadoutOffset));
            GUI.Label(ReadoutRect(558, 389, 89, 17), "Энергия", hudSmall);
            GUI.Label(ReadoutRect(558, 405, 62, 17), "100%", hudSmall);
            if (DrawFlightPad(new Vector2(624, 431f + FlightReadoutOffset), "stop", new Color32(255, 147, 131, 255), flightOrder == FlightOrder.Stop))
                BrakeTrainingShip();
            if (flightStage == FlightStage.FreeFlight)
                GUI.Label(ReadoutRect(600, 452, 49, 18), "Стоп", hudButtonText);
            if (flightSystemDetail != null && Time.unscaledTime >= flightSystemDetailUntil)
                flightSystemDetail = null;
            if (flightSystemDetail != null && !FlightAdjustmentPreview)
                DrawFlightHint(SpaceFlightStatus, flightSystemDetail);
        }

        private string SpaceFlightMode() => flightOrder switch
        {
            FlightOrder.Stop => shipSpeed > .05f ? "Торможение" : "Корабль остановлен",
            FlightOrder.Manual => shipSpeed < throttle * MaximumSchoolSpeed - .4f ? "Разгон"
                : shipSpeed > throttle * MaximumSchoolSpeed + .4f ? "Торможение" : "Ручной полёт",
            FlightOrder.Orbit => LocalOrbitEstablished ? "Орбита цели" : "Выход на орбиту цели",
            FlightOrder.Land => "Подход к Новой Эдем · высадка",
            FlightOrder.Dock => "Подход к шлюзу",
            FlightOrder.Hold => "Удержание дистанции",
            FlightOrder.Warp => "Варп",
            _ => "Подход к цели"
        };

        private void DrawFlightAdjustmentPreview()
        {
            if (!FlightAdjustmentPreview)
                return;
            bool warp = flightAdjustment == FlightAdjustment.Warp;
            Vector2 center = new(845, 207);
            Color color = warp ? new Color32(189, 168, 255, 255) : Aqua;
            string value = warp ? $"{flightAdjustmentValue} м" : FormatOrbitHudRadius(flightAdjustmentValue);
            if (Event.current.type == EventType.Repaint)
            {
                DrawFlightDisc(center, 75f, color, true);
                DrawStickTexture(serverRing, center, 59f, Frame);
                DrawFlightIcon(center + new Vector2(0, -32), warp ? "warp" : "orbit", color);
            }
            GUI.Label(new Rect(center.x - 75, center.y - 17, 150, 35), value, flightSpeedText);
            GUI.Label(new Rect(center.x - 59, center.y + 21, 118, 24),
                warp ? "Варп" : "Орбита", hudButtonText);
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
                flightAdjustmentStart = input.mousePosition;
                flightAdjustmentStartedAt = Time.unscaledTime;
                flightAdjustmentInitialValue = flightAdjustmentValue = value;
                flightAdjustmentDragged = false;
                input.Use();
            }
            if (flightAdjustment != kind || GUIUtility.hotControl != id)
                return;
            EventType type = input.GetTypeForControl(id);
            if (type != EventType.MouseDrag && type != EventType.MouseUp)
                return;
            Vector2 offset = flightAdjustmentStart - input.mousePosition;
            float delta = Mathf.Abs(offset.x) > Mathf.Abs(offset.y) ? offset.x : offset.y;
            flightAdjustmentDragged |= Mathf.Abs(delta) >= 5f;
            if (flightAdjustmentDragged)
                flightAdjustmentValue = Mathf.Clamp(flightAdjustmentInitialValue + Mathf.RoundToInt(delta / 3f), minimum, maximum);
            if (type == EventType.MouseUp)
            {
                bool activate = flightAdjustmentDragged || (!FlightAdjustmentPreview && area.Contains(input.mousePosition));
                if (kind == FlightAdjustment.Orbit && activate)
                {
                    orbitalRange = flightAdjustmentValue;
                    StartFlightOrder(FlightOrder.Orbit);
                }
                else if (kind == FlightAdjustment.Warp && activate)
                    StartWarp(flightAdjustmentValue);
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
            {
                CancelFlightAdjustment();
                CancelSpeedSelection();
            }
        }

        private void DrawSpeedDial(Vector2 center)
        {
            if (Event.current.type != EventType.Repaint)
                return;
            DrawFlightDisc(center, 57, Aqua, speedMode == SpeedMode.Space);
            bool warping = flightOrder == FlightOrder.Warp;
            DrawProtectionArcs(center, 46f);
            DrawEnergyArc(center, 46f);
            DrawFlightIcon(center + new Vector2(0, -26), warping ? "warp" : "speed", Aqua);
        }

        private static Rect FlightPadArea(Vector2 center) => new Rect(center.x - 24, center.y - 24, 48, 48);

        private bool DrawFlightPad(Vector2 center, string icon, Color color, bool selected)
        {
            PaintFlightPad(center, icon, color, selected);
            return GUI.Button(FlightPadArea(center), GUIContent.none, GUIStyle.none);
        }

        private void PaintFlightPad(Vector2 center, string icon, Color color, bool selected)
        {
            if (Event.current.type != EventType.Repaint)
                return;
            if (!GUI.enabled)
                color = HudMuted;
            DrawFlightDisc(center, 24, color, selected);
            DrawFlightIcon(center, icon, color);
        }

        private void DrawFlightDisc(Vector2 center, float radius, Color accent, bool selected)
        {
            joystickDisc ??= MakeControlDisc(false);
            serverRing ??= MakeControlDisc(true);
            Color fill = selected ? new Color32(27, 62, 70, 251) : HudSurface;
            Color outline = selected ? accent : Color.Lerp(Frame, accent, 0.42f);
            DrawStickTexture(joystickDisc, center, radius, fill);
            DrawStickTexture(serverRing, center, radius, outline);
        }

        private void DrawFlightSystem(Vector2 center, string icon, string label, Color color)
        {
            string detail = $"{label} · учебный режим";
            if (DrawFlightPad(center, icon, color, flightSystemDetail == detail))
                ToggleFlightDetail(detail);
        }

        private void ToggleFlightDetail(string detail)
        {
            flightSystemDetail = flightSystemDetail == detail ? null : detail;
            flightSystemDetailUntil = Time.unscaledTime + 3f;
        }

        private void DrawFlightHint(Rect area, string detail)
        {
            DrawHudCard(area, Aqua);
            GUI.Label(area, detail, hudButtonText);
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
                case "map":
                    Stroke(-9, 6, -5, -5); Stroke(-5, -5, 3, 5); Stroke(3, 5, 8, -5);
                    Stroke(-9, 6, 3, 5); Stroke(-5, -5, 8, -5);
                    FillPanel(new Rect(center.x + 5, center.y - 8, 6, 6), color);
                    break;
                case "help":
                    Stroke(-5, -6, -1, -8); Stroke(-1, -8, 5, -6); Stroke(5, -6, 5, -1);
                    Stroke(5, -1, 0, 3); Stroke(0, 3, 0, 4);
                    FillPanel(new Rect(center.x - 1, center.y + 7, 2, 2), color);
                    break;
                case "approach":
                    Stroke(-9, 0, 5, 0); Stroke(1, -5, 6, 0); Stroke(6, 0, 1, 5); Stroke(9, -5, 9, 5);
                    break;
                case "warp":
                    Stroke(-9, -6, -2, 0); Stroke(-2, 0, -9, 6);
                    Stroke(-3, -6, 4, 0); Stroke(4, 0, -3, 6);
                    Stroke(3, -6, 10, 0); Stroke(10, 0, 3, 6);
                    break;
                case "orbit":
                    Stroke(-8, -1, -5, -6); Stroke(-5, -6, 5, -6); Stroke(5, -6, 8, 1);
                    Stroke(8, 1, 4, 7); Stroke(4, 7, -4, 7);
                    Stroke(-8, -1, -8, -6); Stroke(-8, -1, -2, -2);
                    FillPanel(new Rect(center.x - 1, center.y - 1, 2, 2), color);
                    break;
                case "hold":
                    Stroke(-8, -7, -8, 7); Stroke(8, -7, 8, 7); Stroke(-5, 0, 5, 0);
                    Stroke(-5, 0, -2, -3); Stroke(-5, 0, -2, 3); Stroke(5, 0, 2, -3); Stroke(5, 0, 2, 3);
                    break;
                case "dock":
                    Stroke(-8, 7, -8, -2); Stroke(-8, -2, 0, -8); Stroke(0, -8, 8, -2);
                    Stroke(8, -2, 8, 7); Stroke(-8, 7, 8, 7); Stroke(0, 0, 0, 6);
                    break;
                case "cargo":
                    Stroke(-7, -6, 7, -6); Stroke(7, -6, 7, 7); Stroke(7, 7, -7, 7);
                    Stroke(-7, 7, -7, -6); Stroke(0, -6, 0, 2);
                    break;
                case "expand":
                    Stroke(-5, -2, 0, 3); Stroke(0, 3, 5, -2);
                    break;
                case "collapse":
                    Stroke(-5, 2, 0, -3); Stroke(0, -3, 5, 2);
                    break;
                case "stop":
                    FillPanel(new Rect(center.x - 6, center.y - 6, 12, 12), color);
                    break;
                case "speed":
                    Stroke(-7, 5, -4, -2); Stroke(-4, -2, 4, -2); Stroke(4, -2, 7, 5); Stroke(0, 4, 5, -6);
                    break;
                case "view":
                    Stroke(-9, -6, 9, -6); Stroke(-9, -6, -9, 6);
                    Stroke(9, -6, 9, 6); Stroke(-9, 6, 9, 6);
                    Stroke(-4, 0, 4, 0); Stroke(0, -3, 0, 3);
                    break;
                case "shield":
                    Stroke(-7, -5, 0, -9); Stroke(0, -9, 7, -5); Stroke(7, -5, 6, 3);
                    Stroke(6, 3, 0, 9); Stroke(0, 9, -6, 3); Stroke(-6, 3, -7, -5);
                    break;
                case "armor":
                    Stroke(-8, -6, 0, -1); Stroke(0, -1, 8, -6);
                    Stroke(-8, 1, 0, 6); Stroke(0, 6, 8, 1);
                    break;
                case "hull":
                    Stroke(-8, -4, 0, -8); Stroke(0, -8, 8, -4); Stroke(8, -4, 8, 5);
                    Stroke(8, 5, 0, 9); Stroke(0, 9, -8, 5); Stroke(-8, 5, -8, -4);
                    Stroke(-5, 1, 5, 1);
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
            if (point.z > 0f && new Rect(24, 76, 952, 268).Contains(logical))
                return;
            Vector2 edge = new Vector2(Mathf.Clamp(logical.x, 33f, 967f), Mathf.Clamp(logical.y, 83f, 330f));
            Rect marker = FlightPadArea(edge);
            if (!marker.Overlaps(eskinPlacement.Area)
                && !marker.Overlaps(HudLocationArea)
                && !marker.Overlaps(FlightTargetChip)
                && !marker.Overlaps(SpaceFlightStatus)
                && !marker.Overlaps(FlightReadout)
                && !marker.Overlaps(FlightPadArea(FlightToolCenter(0)))
                && !marker.Overlaps(FlightPadArea(FlightToolCenter(1)))
                && !marker.Overlaps(FlightPadArea(FlightToolCenter(2)))
                && (!flightNavigatorOpen || !marker.Overlaps(FlightNavigatorPanel))
                && (!FlightBriefVisible || !marker.Overlaps(FlightBrief))
                && (!flightActionsOpen || !marker.Overlaps(FlightActions)))
                DrawFlightIcon(edge, "route", Aqua);
        }

        private bool CanStartOrbitLook(Vector2 point)
        {
            if (PlanetMapCaptures(point) || (kernRideTerrain == null && ChatHitArea.Contains(point)) ||
                (CanOrderSpaceFlight && spaceObjectMenu.Contains(point)) ||
                (CanOrderPlanetFlight && planetObjectMenu.Contains(point)) ||
                speedMode != SpeedMode.None || (flightViewMenu && FlightViewMenuArea.Contains(point)))
                return false;
            if (kernRideTerrain != null)
                return !KernRideStatus.Contains(point) && !KernRideClose.Contains(point) && !KernRideLight.Contains(point);
            if (MeridianFreightActive)
                return !FreightStatusArea.Contains(point) && !eskinPlacement.Area.Contains(point);
            if (ValleyFlightActive)
                return !ValleyFlightPanel.Contains(point) && (ValleyTransferActive ||
                    (!PlanetFlightMapButton.Contains(point) && !(HasPlanetCruise ? ActivePlanetCommands : ValleyCommands).Contains(point) &&
                        !(HasPlanetCruise ? PlanetSpeedPanel : ValleyThrottle).Contains(point) &&
                        !eskinPlacement.Area.Contains(point)
                        && (!Application.isMobilePlatform || !OnJoystick(point))));
            if (OnDockCorridor)
                return !DockCorridorPanel.Contains(point);
            return
            flightAdjustment == FlightAdjustment.None &&
            (!(flightStage != FlightStage.FreeFlight || quests.AcademyDebriefDue) ||
                !AcademyFlightActionArea.Contains(point)) &&
            (!Application.isMobilePlatform || !OnJoystick(point)) &&
            !HudLocationArea.Contains(point) && !FlightPadArea(FlightToolCenter(0)).Contains(point)
            && !FlightPadArea(FlightToolCenter(1)).Contains(point) && !FlightPadArea(FlightToolCenter(2)).Contains(point)
            && (!FlightBriefVisible || !FlightBrief.Contains(point)) && !FlightTargetChip.Contains(point)
            && (!flightActionsOpen || !FlightActions.Contains(point)) && !FlightReadout.Contains(point)
            && (!flightNavigatorOpen || !FlightNavigatorPanel.Contains(point))
            && !eskinPlacement.Area.Contains(point);
        }

        private Vector2 mobileFlightSteering;

        private Vector2 ReadFlightStick()
        {
            joystickPosition = Vector2.zero;
            if (!Application.isMobilePlatform)
                return Vector2.zero;
            Rect area = InterfaceArea(out float scale);
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch touch = Input.GetTouch(i);
                Vector2 point = InterfacePoint(touch.position, area, scale);
                if (movementFinger < 0 && touch.phase == TouchPhase.Began && CanStartMovement(point))
                    movementFinger = touch.fingerId;
                if (touch.fingerId == movementFinger && IsActiveTouch(touch))
                    return ReadJoystick(point, forwardOnly: true);
            }

            movementFinger = -1;
            return Vector2.zero;
        }

        private void ReadOrbitCamera(bool steerShip = false)
        {
            mobileFlightSteering = Vector2.zero;
            Rect area = InterfaceArea(out float scale);
            if (Input.touchCount > 0)
            {
                orbitLookButton = -1;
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
                    TrackOrbitTouch(touch, InterfacePoint(touch.position, area, scale), scale, steerShip);
                }
                return;
            }

            lookFinger = -1;
            ResetPinch();
            float wheel = Input.mouseScrollDelta.y;
            if (wheel != 0f && CanStartOrbitLook(InterfacePoint(Input.mousePosition, area, scale)))
                ZoomOrbitCamera(Mathf.Pow(0.86f, wheel));
        }

        private void TrackOrbitTouch(Touch touch, Vector2 point, float scale, bool steerShip)
        {
            if (touch.phase == TouchPhase.Began && lookFinger < 0 && CanStartOrbitLook(point))
                lookFinger = touch.fingerId;
            if (touch.fingerId != lookFinger)
                return;
            if (touch.phase is TouchPhase.Moved or TouchPhase.Ended)
            {
                Vector2 delta = touch.deltaPosition / scale;
                if (steerShip && movementFinger >= 0)
                    mobileFlightSteering = Vector2.ClampMagnitude(delta / 12f, 1f);
                else
                    RotateOrbitCamera(delta);
            }
            if (!IsActiveTouch(touch))
                lookFinger = -1;
        }

        private bool TrackOrbitMouse(EventType phase, int button, Vector2 position)
        {
            if (phase == EventType.MouseDown && button is 0 or 1)
            {
                orbitLookButton = CanStartOrbitLook(position) ? button : -1;
                orbitMouseDragging = false;
                lastOrbitLookPoint = position;
                return false; // A click can still select a body in the flight view.
            }
            if (button != orbitLookButton || phase is not (EventType.MouseDrag or EventType.MouseUp))
                return false;

            Vector2 delta = position - lastOrbitLookPoint;
            if (orbitMouseDragging || delta.sqrMagnitude > FlightPointerDragDistanceSquared)
            {
                orbitMouseDragging = true;
                RotateOrbitCamera(new Vector2(delta.x, -delta.y));
                lastOrbitLookPoint = position;
            }
            if (phase == EventType.MouseUp)
                orbitLookButton = -1;
            return orbitMouseDragging;
        }

        private void RotateOrbitCamera(Vector2 delta)
        {
            orbitCameraYaw = Mathf.Repeat(orbitCameraYaw + delta.x * LookSensitivity, 360f);
            orbitCameraPitch = Mathf.Clamp(orbitCameraPitch - delta.y * LookSensitivity, -65f,
                ValleyFlightActive ? 82f : 70f);
        }

        private void ZoomOrbitCamera(float factor) =>
            orbitCameraDistance = Mathf.Clamp(orbitCameraDistance * factor, 5.5f, ValleyFlightActive || kernRideTerrain != null ? 54f : 31f);
    }
}
