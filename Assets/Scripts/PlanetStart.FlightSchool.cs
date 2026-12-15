using UnityEngine;

namespace EternalGalaxy
{
    public sealed partial class PlanetStart
    {
        private const float MaximumSchoolSpeed = 46f;
        private const float DockRange = 13f;
        private const float DockSpeed = 4f;
        private const float DefaultOrbitalRange = 32f;
        private const int MinimumOrbitalRange = 16;
        private const int MaximumOrbitalRange = 120;
        private const float MaximumWarpSpeed = 165f;
        private const float WarpAcceleration = 95f;
        private const int MinimumWarpRange = 20;
        private const int MaximumWarpRange = 120;
        private const float HoldingRange = 24f;
        private static readonly Vector3 DockEntry = DockPoint - Vector3.forward * 29f;
        private enum FlightOrder { Stop, Manual, Approach, Orbit, Hold, Dock, Warp }
        private FlightOrder flightOrder;
        private float orbitalRange = DefaultOrbitalRange;
        private float flightSpeedLimit = MaximumSchoolSpeed;
        private float warpRange = 35f;
        private Vector3 warpExit;
        private bool dockFinal;
        private float orbitCameraYaw;
        private float orbitCameraPitch;
        private float orbitCameraDistance;
        private ArrivalServer.HeliosSnapshot heliosEphemeris;
        private bool readingHeliosEphemeris;
        private Vector2 heliosEphemerisScroll;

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
        private bool CanWarp => flightStage == FlightStage.FreeFlight &&
            Vector3.Distance(trainingShip.localPosition, FlightTarget) >= MinimumWarpRange + 55f;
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
                CancelFlightAdjustment();
                lookFinger = movementFinger = -1;
                joystickPosition = Vector2.zero;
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
            var steer = ReadFlightStick() + new Vector2((Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D) ? 1 : 0)
                - (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A) ? 1 : 0),
                (Input.GetKey(KeyCode.UpArrow) ? 1 : 0) - (Input.GetKey(KeyCode.DownArrow) ? 1 : 0));
            if (steer.sqrMagnitude > 0.015f && flightOrder != FlightOrder.Manual)
                StartFlightOrder(FlightOrder.Manual);
            AdvanceTrainingShip(dt, Vector2.ClampMagnitude(steer, 1));
        }

        private void AdvanceTrainingShip(float dt, Vector2 steer)
        {
            Vector3 position = trainingShip.localPosition;
            bool warping = flightOrder == FlightOrder.Warp;
            if (warping && (position - warpExit).sqrMagnitude <= 4f)
            {
                trainingShip.localPosition = warpExit;
                shipSpeed = 0f;
                BrakeTrainingShip();
                return;
            }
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

            if (!warping && flightOrder != FlightOrder.Dock)
                wantedSpeed = Mathf.Min(wantedSpeed, flightSpeedLimit);
            trainingShip.localRotation = Quaternion.Euler(flightPitch, shipHeading, 0);
            float acceleration = warping ? WarpAcceleration : flightOrder == FlightOrder.Manual ? 11f : 29f;
            shipSpeed = Mathf.MoveTowards(shipSpeed, wantedSpeed, acceleration * dt);
            Vector3 next = position + trainingShip.forward * (shipSpeed * dt);
            if (warping && Vector3.Dot(warpExit - position, warpExit - next) <= 0f)
            {
                trainingShip.localPosition = warpExit;
                shipSpeed = 0f;
                BrakeTrainingShip();
                return;
            }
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
                case FlightOrder.Warp:
                    Vector3 warpDelta = warpExit - position;
                    speed = Mathf.Min(MaximumWarpSpeed, Mathf.Sqrt(2f * WarpAcceleration * warpDelta.magnitude));
                    return warpDelta;
                case FlightOrder.Orbit:
                    Vector3 radial = Vector3.ProjectOnPlane(position - FlightTarget, Vector3.up);
                    float radius = radial.magnitude;
                    radial = radius >= 0.1f ? radial / radius : Vector3.back;
                    Vector3 tangent = Vector3.Cross(Vector3.up, radial);
                    float correction = Mathf.Clamp((orbitalRange - radius) / 8f, -1.7f, 1.7f);
                    speed = Mathf.Min(16f, Mathf.Max(0f, (distance - orbitalRange + 13f) * 2f));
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
            flightSpeedLimit = MaximumSchoolSpeed;
            throttle = Mathf.Clamp01(value);
            StartFlightOrder(FlightOrder.Manual);
        }

        private void SetFlightSpeed(float value)
        {
            if (flightOrder == FlightOrder.Warp)
                return;
            flightSpeedLimit = value;
            if (value <= 0f)
                BrakeTrainingShip();
            else if (flightOrder == FlightOrder.Stop || flightOrder == FlightOrder.Manual)
            {
                throttle = value / MaximumSchoolSpeed;
                StartFlightOrder(FlightOrder.Manual);
            }
        }

        private void BrakeTrainingShip()
        {
            throttle = 0f;
            StartFlightOrder(FlightOrder.Stop);
        }

        private void StartFlightOrder(FlightOrder order)
        {
            if (flightOrder == FlightOrder.Warp && order != FlightOrder.Warp)
                shipSpeed = Mathf.Min(shipSpeed, MaximumSchoolSpeed);
            if (order != FlightOrder.Stop && flightSpeedLimit <= 0f)
                flightSpeedLimit = MaximumSchoolSpeed;
            flightOrder = order;
            dockFinal = false;
        }

        private void StartWarp(int range)
        {
            if (!CanWarp)
                return;
            warpRange = range;
            Vector3 radial = trainingShip.localPosition - FlightTarget;
            float exitRange = Mathf.Min(warpRange, radial.magnitude - 25f);
            warpExit = FlightTarget + radial.normalized * exitRange;
            StartFlightOrder(FlightOrder.Warp);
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
            Vector3 targetPosition = trainingShip.position;
            Vector3 goal = targetPosition + Quaternion.Euler(orbitCameraPitch, orbitCameraYaw, 0) *
                (Vector3.back * orbitCameraDistance);
            float smoothing = 1 - Mathf.Exp(-8f * dt);
            Vector3 smoothed = Vector3.Lerp(view.transform.position, goal, smoothing);
            Vector3 offset = smoothed - targetPosition;
            if (Physics.SphereCast(targetPosition, 0.3f, offset.normalized, out var obstruction,
                offset.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                smoothed = targetPosition + offset.normalized * Mathf.Max(0.35f, obstruction.distance - 0.15f);
            view.transform.position = smoothed;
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
            AddSystemLine("Учебный режим: стыковка с «Меридианом».");
        }

        private void UndockFromMeridian()
        {
            stationDocked = stationMarketOpen = false;
            trainingShip.localPosition = DockPoint - Vector3.forward * 18f;
            RefreshFlightTarget();
        }


        private void DrawOrbitalMap()
        {
            DrawHudCard(new Rect(24, 98, 315, 69 + OrbitalDestinations.Length * 32), Aqua);
            GUI.Label(new Rect(36, 105, 242, 26), "Гелиос · Карта системы", dialogueTitle);
            GUI.Label(new Rect(36, 137, 287, 22), "Учебный маршрут · локальные цели", hudCaption);
            if (DrawHudButton(new Rect(298, 105, 29, 28), "×"))
                orbitalMapOpen = false;
            for (int i = 0; i < OrbitalDestinations.Length; i++)
            {
                OrbitalDestination entry = OrbitalDestinations[i];
                float y = 157 + 32 * i;
                bool canSet = flightStage == FlightStage.FreeFlight || (flightStage == FlightStage.Survey && i == MoonIndex);
                bool enabled = GUI.enabled;
                GUI.enabled = enabled && canSet;
                if (DrawHudButton(new Rect(36, y, 154, 28), entry.Name, canSet && (i == orbitalTarget || flightStage == FlightStage.Survey)))
                {
                    SelectOrbitalDestination(i);
                }
                GUI.enabled = enabled;
                GUI.Label(new Rect(200, y, 127, 28), entry.Kind, hudSmall);
            }
            DrawHeliosEphemeris();
        }

        private void RefreshHeliosEphemeris()
        {
            if (readingHeliosEphemeris || !ArrivalServer.SignedIn)
                return;
            readingHeliosEphemeris = true;
            StartCoroutine(ArrivalServer.ReadHelios(snapshot =>
            {
                heliosEphemeris = snapshot;
                readingHeliosEphemeris = false;
            }));
        }

        private void DrawHeliosEphemeris()
        {
            var panel = new Rect(350, 98, 550, 347);
            DrawHudCard(panel, Aqua);
            GUI.Label(new Rect(364, 106, 365, 28), "Гелиос · Серверная эфемерида", dialogueTitle);
            if (ArrivalServer.SignedIn && !readingHeliosEphemeris &&
                DrawHudButton(new Rect(778, 105, 107, 30), "Обновить"))
                RefreshHeliosEphemeris();

            var snapshot = ArrivalServer.SignedIn ? heliosEphemeris : null;
            if (snapshot?.massiveBodies == null || snapshot.stations == null)
            {
                string status = readingHeliosEphemeris ? "Загрузка…" : ArrivalServer.SignedIn
                    ? "Серверная эфемерида недоступна." : "Для серверной эфемериды войдите в аккаунт.";
                GUI.Label(new Rect(364, 145, 506, 29), status, hudCaption);
                return;
            }

            GUI.Label(new Rect(364, 139, 508, 23),
                $"Барицентрические X, Y, Z в а.е. · {snapshot.julianYearsFromEpoch:F6} юлианского года от эпохи",
                hudSmall);
            int rowCount = snapshot.massiveBodies.Length + snapshot.stations.Length;
            heliosEphemerisScroll = GUI.BeginScrollView(new Rect(364, 168, 520, 262), heliosEphemerisScroll,
                new Rect(0, 0, 497, Mathf.Max(262, rowCount * 25)), false, rowCount * 25 > 262);
            int row = 0;
            foreach (var body in snapshot.massiveBodies)
                DrawHeliosPosition(body, row++);
            foreach (var station in snapshot.stations)
                DrawHeliosPosition(station, row++);
            GUI.EndScrollView();
        }

        private void DrawHeliosPosition(ArrivalServer.HeliosObject body, int row)
        {
            if (body?.positionAu == null)
                return;
            float y = row * 25f;
            GUI.Label(new Rect(0, y, 143, 24), body.name, hudCaption);
            var position = body.positionAu;
            GUI.Label(new Rect(149, y, 345, 24), $"{position.x:G7}   {position.y:G7}   {position.z:G7}", hudSmall);
        }

        private void DrawMeridian()
        {
            HandleEskin();
            DrawHudCard(new Rect(24, 23, 276, 69), DialogueBrass);
            GUI.Label(new Rect(36, 35, 249, 25), "КВ-01 «Кадет»", dialogueTitle);
            GUI.Label(new Rect(36, 63, 249, 20), "Пристыкован · Ангар 01", hudCaption);

            DrawHudCard(new Rect(744, 23, 232, 247), Aqua);
            GUI.Label(new Rect(756, 31, 208, 26), "«Меридиан»", dialogueTitle);
            GUI.Label(new Rect(756, 57, 208, 22), "Логистический терминал", hudCaption);
            if (DrawHudButton(new Rect(756, 86, 208, 31), "Отстыковаться", true))
            {
                UndockFromMeridian();
                return;
            }
            if (DrawHudButton(new Rect(756, 122, 208, 31), "Торговый терминал", stationMarketOpen))
            {
                stationMarketOpen = !stationMarketOpen;
                if (stationMarketOpen)
                    SendEdenOrder();
            }
            if (flightStage == FlightStage.Freight && !trainingCargo &&
                DrawHudButton(new Rect(756, 158, 208, 31), "Принять контейнер"))
                LoadTrainingCargo();
            string cargoStatus = flightStage == FlightStage.Freight
                ? (trainingCargo ? "Груз на борту · буй М-02" : "Контейнер готов к погрузке")
                : "Транспорт и рынок колонии";
            GUI.Label(new Rect(756, 193, 208, 27), cargoStatus, hudSmall);
            if (DrawHudButton(new Rect(756, 227, 208, 31), "В космопорт"))
            {
                EndAcademyFlight();
                return;
            }
            if (stationMarketOpen)
            {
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
            if (flightOrder == FlightOrder.Warp)
                BrakeTrainingShip();
            orbitalTarget = index;
            surveyRouteSet |= index == MoonIndex;
            BrakeTrainingShip();
            RefreshFlightTarget();
            orbitalMapOpen = false;
        }

        private void DrawMeridianMarket()
        {
            DrawHudCard(new Rect(291, 276, 410, 188), Aqua);
            GUI.Label(new Rect(303, 285, 340, 26), "Рынок колонии", dialogueTitle);
            if (DrawHudButton(new Rect(660, 283, 29, 28), "×"))
            {
                stationMarketOpen = false;
                return;
            }
            if (string.IsNullOrEmpty(worldCharacterId))
                GUI.Label(new Rect(303, 317, 386, 48), "Рынок колонии доступен после входа на сервер.", dialogueText);
            else if (edenState != null)
            {
                GUI.Label(new Rect(303, 315, 386, 23), $"{edenState.credits} кр. · Руда {edenState.ore} · Сплав {edenState.alloy}", hudCaption);
                bool enabled = GUI.enabled;
                GUI.enabled = enabled && !edenWaiting;
                DrawMarketRow(303, 341, "Руда", edenState.oreStock, edenState.buyOre, edenState.sellOre, "ore");
                DrawMarketRow(303, 374, "Сплав", edenState.alloyStock, edenState.buyAlloy, edenState.sellAlloy, "alloy");
                GUI.enabled = enabled;
            }
            GUI.Label(new Rect(303, 412, 386, 42), edenNotice, hudSmall);
        }
    }
}
