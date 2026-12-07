using UnityEngine;

namespace EternalGalaxy
{
    public sealed partial class PlanetStart
    {
        private const float MaximumSchoolSpeed = 46f;
        private const float DockRange = 13f;
        private const float DockSpeed = 4f;
        private const float OrbitalRange = 32f;
        private const float HoldingRange = 24f;
        private static readonly Vector3 DockEntry = DockPoint - Vector3.forward * 29f;
        private enum FlightOrder { Stop, Manual, Approach, Orbit, Hold, Dock }
        private FlightOrder flightOrder;
        private bool dockFinal;
        private float orbitCameraYaw;
        private float orbitCameraPitch;
        private float orbitCameraDistance;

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
        private bool FlightRouteReady => flightStage != FlightStage.Survey || surveyRouteSet;
        private bool SelectedStation => flightStage == FlightStage.Dock ||
            (flightStage == FlightStage.Freight && !trainingCargo) ||
            (flightStage == FlightStage.FreeFlight && orbitalTarget == StationIndex);

        private void RefreshFlightTarget()
        {
            orbitMarker.localPosition = FlightTarget;
            orbitMarker.gameObject.SetActive(!stationDocked && FlightRouteReady);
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
                lookFinger = -1;
                mouseLooking = false;
                ResetPinch();
                if (!stationDocked)
                    AdvanceTrainingShip(dt, Vector2.zero);
                return;
            }

            ReadOrbitCamera();
            if (Input.GetKeyDown(KeyCode.W))
                SetSchoolThrottle(throttle + 0.25f);
            if (Input.GetKeyDown(KeyCode.S))
                SetSchoolThrottle(throttle - 0.25f);
            if (Input.GetKeyDown(KeyCode.Space))
                BrakeTrainingShip();
            var steer = new Vector2((Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D) ? 1 : 0)
                - (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A) ? 1 : 0),
                (Input.GetKey(KeyCode.UpArrow) ? 1 : 0) - (Input.GetKey(KeyCode.DownArrow) ? 1 : 0));
            if (steer.sqrMagnitude > 0.015f)
                flightOrder = FlightOrder.Manual;
            AdvanceTrainingShip(dt, Vector2.ClampMagnitude(steer, 1));
        }

        private void AdvanceTrainingShip(float dt, Vector2 steer)
        {
            Vector3 position = trainingShip.localPosition;
            float wantedSpeed = 0f;
            if (flightOrder == FlightOrder.Manual)
            {
                wantedSpeed = throttle * MaximumSchoolSpeed;
                shipHeading = Mathf.Repeat(shipHeading + steer.x * 58f * dt, 360f);
                flightPitch = Mathf.Clamp(flightPitch - steer.y * 48f * dt, -79f, 79f);
            }
            else if (flightOrder != FlightOrder.Stop)
            {
                Vector3 aim = FlightGuidance(position, out wantedSpeed);
                if (aim.sqrMagnitude > 0.001f)
                {
                    float yaw = Mathf.Atan2(aim.x, aim.z) * Mathf.Rad2Deg;
                    float pitch = -Mathf.Atan2(aim.y, new Vector2(aim.x, aim.z).magnitude) * Mathf.Rad2Deg;
                    shipHeading = Mathf.MoveTowardsAngle(shipHeading, yaw, 74f * dt);
                    flightPitch = Mathf.MoveTowards(flightPitch, pitch, 63f * dt);
                    Vector3 nose = Quaternion.Euler(flightPitch, shipHeading, 0) * Vector3.forward;
                    wantedSpeed *= Mathf.InverseLerp(0.82f, 0.98f, Vector3.Dot(nose, aim.normalized));
                }
            }

            trainingShip.localRotation = Quaternion.Euler(flightPitch, shipHeading, 0);
            shipSpeed = Mathf.MoveTowards(shipSpeed, wantedSpeed, (flightOrder == FlightOrder.Manual ? 11f : 29f) * dt);
            Vector3 next = position + trainingShip.forward * (shipSpeed * dt);
            if (next.sqrMagnitude > 850f * 850f)
            {
                BrakeTrainingShip();
                shipSpeed = 0f;
                return;
            }
            trainingShip.localPosition = next;
            UpdateLessonProgress(next);
            if (flightOrder == FlightOrder.Dock && dockFinal && CanDock)
                DockAtMeridian();
        }

        private Vector3 FlightGuidance(Vector3 position, out float speed)
        {
            Vector3 delta = FlightTarget - position;
            float distance = delta.magnitude;
            switch (flightOrder)
            {
                case FlightOrder.Orbit:
                    Vector3 radial = Vector3.ProjectOnPlane(position - FlightTarget, Vector3.up);
                    float radius = radial.magnitude;
                    radial = radius >= 0.1f ? radial / radius : Vector3.back;
                    Vector3 tangent = Vector3.Cross(Vector3.up, radial);
                    float correction = Mathf.Clamp((OrbitalRange - radius) / 8f, -1.7f, 1.7f);
                    speed = Mathf.Min(16f, Mathf.Max(0f, (distance - OrbitalRange + 13f) * 2f));
                    speed = Mathf.Max(speed, 5f);
                    return tangent + radial * correction + Vector3.up * Mathf.Clamp(delta.y / 8f, -1.7f, 1.7f);
                case FlightOrder.Hold:
                    float error = distance - HoldingRange;
                    speed = Mathf.Min(22f, Mathf.Max(0f, Mathf.Abs(error) - 0.65f) * 1.1f);
                    if (distance < 0.1f)
                        return Vector3.back;
                    return error >= 0f ? delta : -delta;
                case FlightOrder.Dock:
                    Vector3 entry = DockEntry - position;
                    if (entry.sqrMagnitude <= 16f)
                        dockFinal = true;
                    if (!dockFinal)
                    {
                        speed = Mathf.Min(26f, entry.magnitude * 1.15f);
                        return entry;
                    }
                    speed = Mathf.Min(18f, Mathf.Max(0f, distance - 4f) * 1.1f);
                    return distance < 8f ? Vector3.forward : delta;
                default:
                    speed = Mathf.Min(32f, Mathf.Max(0f, distance - 4f) * 1.16f);
                    return delta;
            }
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
            flightOrder = FlightOrder.Manual;
        }

        private void BrakeTrainingShip()
        {
            throttle = 0f;
            StartFlightOrder(FlightOrder.Stop);
        }

        private void StartFlightOrder(FlightOrder order)
        {
            flightOrder = order;
            dockFinal = false;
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
            Vector3 goal = trainingShip.position + Quaternion.Euler(orbitCameraPitch, orbitCameraYaw, 0) *
                (Vector3.back * orbitCameraDistance);
            float smoothing = 1 - Mathf.Exp(-8f * dt);
            view.transform.position = Vector3.Lerp(view.transform.position, goal, smoothing);
            view.transform.rotation = Quaternion.Slerp(view.transform.rotation,
                Quaternion.LookRotation(trainingShip.position - view.transform.position), smoothing);
        }

        private void DockAtMeridian()
        {
            if (!CanDock)
                return;
            stationDocked = true;
            orbitalMapOpen = false;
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
            HandleEskin();
            DrawHudCard(new Rect(24, 23, 276, 69), DialogueBrass);
            GUI.Label(new Rect(36, 35, 249, 25), "КВ-01 «Кадет»", dialogueTitle);
            GUI.Label(new Rect(36, 63, 249, 20), "Пристыкован · Ангар 01", hudCaption);

            DrawHudCard(new Rect(721, 23, 255, 337), Aqua);
            GUI.Label(new Rect(735, 37, 227, 26), "Станция «Меридиан»", dialogueTitle);
            GUI.Label(new Rect(735, 69, 227, 24), "Логистический терминал", hudCaption);
            if (DrawHudButton(new Rect(735, 108, 227, 40), "Отстыковаться", true))
            {
                UndockFromMeridian();
                return;
            }
            if (DrawHudButton(new Rect(735, 156, 227, 37), "Торговый терминал", stationMarketOpen))
            {
                stationMarketOpen = !stationMarketOpen;
                if (stationMarketOpen)
                    SendEdenOrder();
            }
            if (flightStage == FlightStage.Freight && !trainingCargo &&
                DrawHudButton(new Rect(735, 201, 227, 40), "Принять контейнер"))
                LoadTrainingCargo();
            string cargoStatus = flightStage == FlightStage.Freight
                ? (trainingCargo ? "Контейнер на борту. Пункт назначения · буй М-02." : "Учебный контейнер готов к погрузке.")
                : "Транспорт и рынок колонии";
            GUI.Label(new Rect(735, 248, 227, 48), cargoStatus, dialogueText);
            if (DrawHudButton(new Rect(735, 307, 227, 39), "В космопорт"))
            {
                EndAcademyFlight();
                return;
            }
            if (stationMarketOpen)
            {
                DrawHudCard(new Rect(124, 151, 565, 225), Aqua);
                GUI.Label(new Rect(141, 160, 464, 27), "Рынок колонии", dialogueTitle);
                DrawMeridianMarket();
            }
            DrawChatAndEskin();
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
                GUI.Label(new Rect(141, 193, 506, 48), "Рынок колонии доступен после входа на сервер.", dialogueText);
            else if (edenState != null)
            {
                GUI.Label(new Rect(141, 193, 503, 28), $"{edenState.credits} кр. · Руда {edenState.ore} · Сплав {edenState.alloy}", hudCaption);
                bool enabled = GUI.enabled;
                GUI.enabled = enabled && !edenWaiting;
                DrawMarketRow(141, 224, "Руда", edenState.oreStock, edenState.buyOre, edenState.sellOre, "ore");
                DrawMarketRow(141, 263, "Сплав", edenState.alloyStock, edenState.buyAlloy, edenState.sellAlloy, "alloy");
                GUI.enabled = enabled;
            }
            GUI.Label(new Rect(141, 307, 518, 34), edenNotice, hudSmall);
            if (DrawHudButton(new Rect(638, 159, 32, 29), "×"))
                stationMarketOpen = false;
        }
    }
}
