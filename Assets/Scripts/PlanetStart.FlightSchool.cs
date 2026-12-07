using UnityEngine;

namespace EternalGalaxy
{
    public sealed partial class PlanetStart
    {
        private const float MaximumSchoolSpeed = 46f;
        private const float DockRange = 13f;
        private const float DockSpeed = 4f;
        private static readonly Rect LaunchControls = new Rect(24, 348, 286, 104);
        private int flightStickFinger = -1;
        private bool flightMouseStick;

        private Vector3 FlightTarget => flightStage switch
        {
            FlightStage.Gates => OrbitGates[gateIndex],
            FlightStage.Dock => DockPoint,
            FlightStage.Freight => trainingCargo ? FreightPoint : DockPoint,
            FlightStage.Survey => OrbitalDestinations[MoonIndex].Approach,
            FlightStage.FreeFlight => OrbitalDestinations[orbitalTarget].Approach,
            _ => OrbitGates[0]
        };

        private bool CanDock => !stationDocked && shipSpeed <= DockSpeed
            && Vector3.Distance(trainingShip.localPosition, DockPoint) <= DockRange
            && Vector3.Dot(trainingShip.forward, Vector3.forward) > 0.90f;

        private void RefreshFlightTarget()
        {
            orbitMarker.localPosition = FlightTarget;
            orbitMarker.gameObject.SetActive(flightStage != FlightStage.Launch && !stationDocked
                && (flightStage != FlightStage.Survey || surveyRouteSet));
        }

        private void TickAcademyFlight(float dt)
        {
            if (departureCadet != null)
            {
                departureElapsed += dt;
                float lift = departureElapsed * departureElapsed;
                departureCadet.position = departurePoint + new Vector3(0, lift * 4.2f, lift * 0.78f);
                departureCadet.rotation = Quaternion.Euler(-departureElapsed * 9f, 0, 0);
                if (departureElapsed >= 2.4f)
                    EnterTrainingOrbit();
                return;
            }
            if (stationDocked || orbitalMapOpen || chatOpen || eskinOpen)
            {
                joystickPosition = Vector2.zero;
                flightStickFinger = -1;
                flightMouseStick = false;
                return;
            }

            if (Input.GetKeyDown(KeyCode.W))
                SetSchoolThrottle(throttle + 0.25f);
            if (Input.GetKeyDown(KeyCode.S))
                SetSchoolThrottle(throttle - 0.25f);
            if (Input.GetKeyDown(KeyCode.Space))
                BrakeTrainingShip();
            Vector2 steer = ReadFlightStick();
            Vector2 keys = new Vector2((Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D) ? 1 : 0)
                - (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A) ? 1 : 0),
                (Input.GetKey(KeyCode.UpArrow) ? 1 : 0) - (Input.GetKey(KeyCode.DownArrow) ? 1 : 0));
            steer = Vector2.ClampMagnitude(steer + keys, 1);
            if (steer.sqrMagnitude > 0.015f)
                autoApproach = false;
            AdvanceTrainingShip(dt, steer);
        }

        private void AdvanceTrainingShip(float dt, Vector2 steer)
        {
            Vector3 position = trainingShip.localPosition;
            Vector3 delta = FlightTarget - position;
            float distance = delta.magnitude;
            float wantedSpeed = throttle * MaximumSchoolSpeed;
            if (autoApproach)
            {
                bool dockTarget = FlightTarget == DockPoint;
                Vector3 aim = dockTarget && distance < 8f ? Vector3.forward : delta;
                if (aim.sqrMagnitude > 0.001f)
                {
                    float yaw = Mathf.Atan2(aim.x, aim.z) * Mathf.Rad2Deg;
                    float pitch = -Mathf.Atan2(aim.y, new Vector2(aim.x, aim.z).magnitude) * Mathf.Rad2Deg;
                    shipHeading = Mathf.MoveTowardsAngle(shipHeading, yaw, 74f * dt);
                    flightPitch = Mathf.MoveTowards(flightPitch, pitch, 63f * dt);
                }
                float align = aim.sqrMagnitude > 0.001f ? Vector3.Dot(trainingShip.forward, aim.normalized) : 1;
                wantedSpeed = align > 0.89f ? Mathf.Min(32f, Mathf.Max(0, (distance - (dockTarget ? 7f : 4f)) * 1.16f)) : 0f;
            }
            else
            {
                shipHeading = Mathf.Repeat(shipHeading + steer.x * 58f * dt, 360f);
                flightPitch = Mathf.Clamp(flightPitch - steer.y * 48f * dt, -79f, 79f);
            }

            trainingShip.localRotation = Quaternion.Euler(flightPitch, shipHeading, 0);
            shipSpeed = Mathf.MoveTowards(shipSpeed, braking ? 0f : wantedSpeed, (braking || autoApproach ? 29f : 11f) * dt);
            Vector3 movement = trainingShip.forward * (shipSpeed * dt);
            Vector3 next = position + movement;
            if (next.sqrMagnitude > 850f * 850f)
            {
                BrakeTrainingShip();
                shipSpeed = 0f;
                return;
            }
            trainingShip.localPosition = next;
            UpdateLessonProgress(next);
        }

        private void UpdateLessonProgress(Vector3 position)
        {
            if (flightStage == FlightStage.Launch && position.z >= 18f && shipSpeed >= 8f)
                CompleteFlightStage(FlightStage.Gates);
            if (flightStage == FlightStage.Gates && Vector3.Distance(position, OrbitGates[gateIndex]) <= 10f)
            {
                gateIndex++;
                if (gateIndex == OrbitGates.Length)
                    CompleteFlightStage(FlightStage.Dock);
                else
                    RefreshFlightTarget();
            }
            if (flightStage == FlightStage.Survey && surveyRouteSet
                && Vector3.Distance(position, OrbitalDestinations[MoonIndex].Approach) <= 14f && shipSpeed <= 9f)
            {
                BrakeTrainingShip();
                CompleteFlightStage(FlightStage.FreeFlight);
                orbitalTarget = StationIndex;
                RefreshFlightTarget();
                AddSystemLine("Курс завершён. Открыт свободный полёт на «Кадете».");
            }
        }

        private void SetSchoolThrottle(float value)
        {
            throttle = Mathf.Clamp01(value);
            braking = autoApproach = false;
        }

        private void BrakeTrainingShip()
        {
            throttle = 0f;
            autoApproach = false;
            braking = true;
        }

        private Vector2 ReadFlightStick()
        {
            Rect area = InterfaceArea(out float scale);
            joystickPosition = Vector2.zero;
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch touch = Input.GetTouch(i);
                Vector2 point = InterfacePoint(touch.position, area, scale);
                if (touch.phase == TouchPhase.Began && flightStickFinger < 0 && OnJoystick(point)
                    && !eskinPlacement.Area.Contains(point))
                    flightStickFinger = touch.fingerId;
                if (touch.fingerId != flightStickFinger)
                    continue;
                if (touch.phase is TouchPhase.Ended or TouchPhase.Canceled)
                {
                    flightStickFinger = -1;
                    break;
                }
                return ReadJoystick(point);
            }
            if (Input.touchCount > 0)
                return Vector2.zero;
            flightStickFinger = -1;
            Vector2 pointer = InterfacePoint(Input.mousePosition, area, scale);
            if (Input.GetMouseButtonDown(0))
                flightMouseStick = OnJoystick(pointer) && !eskinPlacement.Area.Contains(pointer);
            if (!Input.GetMouseButton(0))
                flightMouseStick = false;
            return flightMouseStick ? ReadJoystick(pointer) : Vector2.zero;
        }

        private void FollowTrainingShip(float dt)
        {
            if (departureCadet != null)
            {
                Vector3 target = departureCadet.position;
                Vector3 camera = target + new Vector3(6, 3.8f, -8);
                view.transform.position = Vector3.Lerp(view.transform.position, camera, 1 - Mathf.Exp(-4f * dt));
                view.transform.LookAt(target);
                return;
            }
            Vector3 goal = trainingShip.position - trainingShip.forward * 10f + trainingShip.up * 3.1f;
            float smoothing = 1 - Mathf.Exp(-8f * dt);
            view.transform.position = Vector3.Lerp(view.transform.position, goal, smoothing);
            view.transform.rotation = Quaternion.Slerp(view.transform.rotation,
                Quaternion.LookRotation(trainingShip.position + trainingShip.forward * 17f - view.transform.position), smoothing);
        }

        private void DockAtMeridian()
        {
            if (!CanDock)
                return;
            stationDocked = true;
            BrakeTrainingShip();
            shipSpeed = 0f;
            trainingShip.localPosition = DockPoint;
            trainingShip.localRotation = Quaternion.identity;
            shipHeading = flightPitch = 0;
            if (flightStage == FlightStage.Dock)
                CompleteFlightStage(FlightStage.Freight);
            RefreshFlightTarget();
            AddSystemLine("«Меридиан»: стыковка подтверждена.");
        }

        private void UndockFromMeridian()
        {
            stationDocked = stationMarketOpen = false;
            trainingShip.localPosition = DockPoint - Vector3.forward * 18f;
            RefreshFlightTarget();
        }

        private void DrawFlightHud()
        {
            if (departureCadet != null)
            {
                DrawHudCard(new Rect(24, 23, 366, 81), DialogueBrass);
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
            DrawHudCard(new Rect(24, 23, 366, 113), DialogueBrass);
            string title = flightStage == FlightStage.FreeFlight ? "Гелиос · Свободный полёт" : LessonNames[(int)flightStage];
            GUI.Label(new Rect(36, 34, 340, 26), title, dialogueTitle);
            GUI.Label(new Rect(36, 64, 340, 49), FlightInstruction(), dialogueText);
            GUI.Label(new Rect(36, 110, 340, 20), $"КВ-01 «Кадет»    {shipSpeed:0} м/с    Тяга {throttle:P0}", hudCaption);
            if (DrawHudButton(new Rect(789, 23, 187, 39), "Карта системы"))
                orbitalMapOpen = true;
            if (DrawHudButton(new Rect(789, 69, 187, 35), "В космопорт"))
            {
                EndAcademyFlight();
                return;
            }
            DrawOrbitMarker();
            DrawJoystick();
            DrawHudCard(LaunchControls);
            if (DrawHudButton(new Rect(34, 357, 84, 36), "Тяга +"))
                SetSchoolThrottle(throttle + 0.25f);
            if (DrawHudButton(new Rect(124, 357, 82, 36), "Тяга −"))
                SetSchoolThrottle(throttle - 0.25f);
            if (DrawHudButton(new Rect(212, 357, 88, 36), "Тормоз"))
                BrakeTrainingShip();
            bool hasRoute = flightStage != FlightStage.Launch && (flightStage != FlightStage.Survey || surveyRouteSet);
            if (hasRoute && DrawHudButton(new Rect(34, 403, 266, 38), autoApproach ? "Отключить автопилот" : "Автопилот к цели", autoApproach))
            {
                if (autoApproach)
                    BrakeTrainingShip();
                else
                {
                    braking = false;
                    autoApproach = true;
                }
            }
            if (CanDock && DrawHudButton(new Rect(400, 379, 201, 49), "Стыковаться", true))
                DockAtMeridian();
            if (CanDeliverTrainingCargo && DrawHudButton(new Rect(370, 379, 260, 49), "Передать груз бую М-02", true))
                DeliverTrainingCargo();
            DrawChatAndEskin();
        }

        private string FlightInstruction() => flightStage switch
        {
            FlightStage.Launch => "Добавьте тягу и пройдите прямо 18 м. Справа находится ручка курса.",
            FlightStage.Gates => $"Пройдите световой маяк {gateIndex + 1} из {OrbitGates.Length}.",
            FlightStage.Dock => "Подойдите к «Меридиану» по курсу маяка, сбросьте скорость до 4 м/с и состыкуйтесь.",
            FlightStage.Freight => trainingCargo ? "Доставьте контейнер грузовому бую М-02. Сбавьте ход до 6 м/с."
                : "Возьмите контейнер в логистическом терминале «Меридиана».",
            FlightStage.Survey => surveyRouteSet ? "Подойдите к контрольной точке Селены на скорости до 9 м/с."
                : "Откройте карту системы и выберите спутник Селену.",
            _ => $"Цель · {OrbitalDestinations[orbitalTarget].Name}"
        };

        private void DrawOrbitMarker()
        {
            if (!orbitMarker.gameObject.activeSelf || Event.current.type != EventType.Repaint)
                return;
            Vector3 point = view.WorldToViewportPoint(orbitMarker.position);
            bool ahead = point.z > 0f;
            Vector2 logical = new Vector2(point.x * 1000f, (1f - point.y) * 480f);
            if (!ahead)
            {
                Vector3 direction = view.transform.InverseTransformPoint(orbitMarker.position);
                logical = new Vector2(direction.x >= 0 ? 886 : 114, 222);
            }
            logical.x = Mathf.Clamp(logical.x, 120, 880);
            logical.y = Mathf.Clamp(logical.y, 147, 321);
            float meters = Vector3.Distance(trainingShip.localPosition, FlightTarget);
            var labelArea = new Rect(logical.x - 68, logical.y - 32, 136, 27);
            DrawHudCard(labelArea, Aqua);
            GUI.Label(labelArea, ahead ? $"Цель · {meters:0} м" : $"Разворот · {meters:0} м", hudButtonText);
        }

        private void DrawOrbitalMap()
        {
            DrawHudCard(new Rect(211, 37, 578, 405), Aqua);
            GUI.Label(new Rect(229, 49, 420, 26), "Гелиос · Карта системы", dialogueTitle);
            GUI.Label(new Rect(229, 78, 530, 22), "Выберите объект, чтобы поставить орбитальный маяк.", hudCaption);
            if (DrawHudButton(new Rect(743, 49, 29, 28), "×"))
                orbitalMapOpen = false;
            for (int i = 0; i < OrbitalDestinations.Length; i++)
            {
                OrbitalDestination entry = OrbitalDestinations[i];
                float y = 110 + 35 * i;
                bool canSet = flightStage == FlightStage.FreeFlight || (flightStage == FlightStage.Survey && i == MoonIndex);
                bool enabled = GUI.enabled;
                GUI.enabled = enabled && canSet;
                if (DrawHudButton(new Rect(229, y, 229, 30), entry.Name, canSet && (i == orbitalTarget || flightStage == FlightStage.Survey)))
                {
                    SelectOrbitalDestination(i);
                }
                GUI.enabled = enabled;
                GUI.Label(new Rect(473, y, 281, 30), entry.Kind, hudSmall);
            }
        }

        private void DrawMeridian()
        {
            DrawHudCard(new Rect(224, 97, 552, 333), Aqua);
            GUI.Label(new Rect(241, 109, 519, 27), "Меридиан · Орбитальный терминал", dialogueTitle);
            GUI.Label(new Rect(241, 143, 515, 22), "Ангар 01 · Транспорт, торговля и обработка грузов", hudCaption);
            if (stationMarketOpen)
                DrawMeridianMarket();
            else
            {
                string text = flightStage == FlightStage.Freight
                    ? trainingCargo ? "Контейнер на борту. Вылетайте к грузовому бую М-02."
                        : "Учебный контейнер с запчастями готов к отправке на грузовой буй М-02."
                    : "Стыковочный узел обслуживает орбитальные перевозки и рынок колонии.";
                GUI.Label(new Rect(241, 179, 511, 55), text, dialogueText);
                if (flightStage == FlightStage.Freight && !trainingCargo
                    && DrawHudButton(new Rect(241, 238, 317, 37), "Принять учебный контейнер", true))
                {
                    LoadTrainingCargo();
                }
                if (DrawHudButton(new Rect(241, 287, 274, 36), "Торговый терминал"))
                {
                    stationMarketOpen = true;
                    SendEdenOrder();
                }
            }
            if (DrawHudButton(new Rect(241, 375, 241, 39), "Отстыковаться", true))
                UndockFromMeridian();
            if (DrawHudButton(new Rect(491, 375, 266, 39), "Вернуться в космопорт"))
                EndAcademyFlight();
        }

        private bool CanDeliverTrainingCargo => flightStage == FlightStage.Freight && trainingCargo && shipSpeed <= 6f
            && Vector3.Distance(trainingShip.localPosition, FreightPoint) <= 12f;

        private void DeliverTrainingCargo()
        {
            if (!CanDeliverTrainingCargo)
                return;
            trainingCargo = false;
            BrakeTrainingShip();
            CompleteFlightStage(FlightStage.Survey);
        }

        private void LoadTrainingCargo()
        {
            if (!stationDocked || flightStage != FlightStage.Freight || trainingCargo)
                return;
            trainingCargo = true;
            AddSystemLine("«Меридиан»: учебный контейнер погружен.");
        }

        private void SelectOrbitalDestination(int index)
        {
            orbitalTarget = index;
            surveyRouteSet |= index == MoonIndex;
            BrakeTrainingShip();
            RefreshFlightTarget();
            orbitalMapOpen = false;
        }

        private void DrawMeridianMarket()
        {
            if (string.IsNullOrEmpty(worldCharacterId))
                GUI.Label(new Rect(241, 177, 506, 48), "Рынок колонии доступен после входа на сервер.", dialogueText);
            else if (edenState != null)
            {
                GUI.Label(new Rect(241, 177, 503, 28), $"{edenState.credits} кр. · Руда {edenState.ore} · Сплав {edenState.alloy}", hudCaption);
                bool enabled = GUI.enabled;
                GUI.enabled = enabled && !edenWaiting;
                DrawMarketRow(241, 208, "Руда", edenState.oreStock, edenState.buyOre, edenState.sellOre, "ore");
                DrawMarketRow(241, 247, "Сплав", edenState.alloyStock, edenState.buyAlloy, edenState.sellAlloy, "alloy");
                GUI.enabled = enabled;
            }
            GUI.Label(new Rect(241, 294, 506, 25), edenNotice, hudSmall);
            if (DrawHudButton(new Rect(241, 322, 138, 30), "К логистике"))
                stationMarketOpen = false;
        }
    }
}
