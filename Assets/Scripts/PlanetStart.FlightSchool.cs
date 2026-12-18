using UnityEngine;

namespace EternalGalaxy
{
    public sealed partial class PlanetStart
    {
        private const float MaximumSchoolSpeed = 46f;
        private const float DockRange = 3.2f;
        private const float DockSpeed = 4f;
        private const float DefaultOrbitalRange = 32f;
        private const int MinimumOrbitalRange = 16;
        private const int MaximumOrbitalRange = 120;
        private const float MaximumWarpSpeed = 165f;
        private const float WarpAcceleration = 95f;
        private const int MinimumWarpRange = 20;
        private const int MaximumWarpRange = 120;
        private const float HoldingRange = 24f;
        private const float ManualAcceleration = 11f;
        private const float FlightBraking = 29f;
        private const float DockTransitSeconds = 9f;
        private const float LocalSectorRadius = 1200f;
        private static Vector3 DockEntry => MeridianCenter + MeridianBayRadial * 83f + Vector3.up * 24f;
        private enum FlightOrder { Stop, Manual, Approach, Orbit, Hold, Dock, Warp, Land }
        private FlightOrder flightOrder;
        private float orbitalRange = DefaultOrbitalRange;
        private float flightSpeedLimit = MaximumSchoolSpeed;
        private float warpRange = 35f;
        private Vector3 warpExit;
        private Vector3 flightVelocity;
        private enum DockTransit { None, Arrival, Departure }
        private DockTransit dockTransit;
        private float dockTransitElapsed;
        private bool OnDockCorridor => dockTransit != DockTransit.None;
        private bool OnLocalOrbit => flightStage == FlightStage.FreeFlight && flightOrder == FlightOrder.Orbit;
        private Vector3 LocalOrbitCenter => flightStage switch
        {
            FlightStage.FreeFlight => OrbitalDestinations[orbitalTarget].Position,
            FlightStage.Survey => OrbitalDestinations[MoonIndex].Position,
            _ => FlightTarget
        };
        private int OrbitMinimum => flightStage is FlightStage.FreeFlight or FlightStage.Survey
            ? Mathf.Max(MinimumOrbitalRange, Mathf.CeilToInt(
                OrbitalDestinations[flightStage == FlightStage.Survey ? MoonIndex : orbitalTarget].VisualRadius + 14f))
            : MinimumOrbitalRange;
        private int OrbitMaximum => Mathf.Max(MaximumOrbitalRange, OrbitMinimum + 48);
        private float OrbitRadius => Mathf.Clamp(orbitalRange, OrbitMinimum, OrbitMaximum);
        private bool LocalOrbitEstablished => OnLocalOrbit
            && Mathf.Abs(Vector3.ProjectOnPlane(trainingShip.localPosition - LocalOrbitCenter, Vector3.up).magnitude - OrbitRadius) < 3f
            && Mathf.Abs(trainingShip.localPosition.y - LocalOrbitCenter.y) < 2f && shipSpeed > 2f;
        private float orbitCameraYaw;
        private float orbitCameraPitch;
        private float orbitCameraDistance;
        private ArrivalServer.HeliosSnapshot heliosEphemeris;
        private bool readingHeliosEphemeris;
        private Vector2 heliosEphemerisScroll;
        private Vector2 orbitalMapScroll;

        private Vector3 FlightTarget => flightStage switch
        {
            FlightStage.Gates => OrbitGates[gateIndex],
            FlightStage.Dock => DockEntry,
            FlightStage.Freight => trainingCargo ? FreightPoint : DockEntry,
            FlightStage.Survey => OrbitalDestinations[MoonIndex].Approach,
            FlightStage.FreeFlight when flightOrder == FlightOrder.Land => planetLandingGate,
            FlightStage.FreeFlight => OrbitalDestinations[orbitalTarget].Approach,
            _ => OrbitGates[0]
        };

        private bool CanDock => !stationDocked && shipSpeed <= DockSpeed
            && Vector3.Distance(trainingShip.localPosition, DockPoint) <= DockRange
            && Vector3.Dot(trainingShip.forward, MeridianBayRadial) > 0.90f;
        private bool FlightRouteReady => flightStage != FlightStage.Survey || surveyRouteSet;
        private bool CanWarp => flightStage == FlightStage.FreeFlight &&
            Vector3.Distance(trainingShip.localPosition, FlightTarget) >= MinimumWarpRange + 55f;
        private bool SelectedStation => flightStage == FlightStage.Dock ||
            (flightStage == FlightStage.Freight && !trainingCargo) ||
            (flightStage == FlightStage.FreeFlight && orbitalTarget == StationIndex);

        private void RefreshFlightTarget()
        {
            orbitMarker.localPosition = FlightTarget;
            orbitMarker.gameObject.SetActive(!MeridianFreightActive && !stationDocked && !OnDockCorridor &&
                FlightRouteReady && !OnLocalOrbit);
        }

        private void TickAcademyFlight(float dt)
        {
            if (ValleyFlightActive)
            {
                TickValleyFlight(dt);
                return;
            }
            if (departureShip != null)
            {
                departureElapsed += dt;
                float lift = departureElapsed * departureElapsed;
                departureShip.position = departurePoint + new Vector3(0, lift * 4.2f, lift * 0.78f);
                departureShip.rotation = Quaternion.Euler(-departureElapsed * 9f, 0, 0);
                if (departureElapsed >= 2.4f)
                    EnterTrainingOrbit();
                return;
            }

            if (OnDockCorridor)
            {
                ReadOrbitCamera();
                TickDockCorridor(dt);
                return;
            }

            if (stationDocked || orbitalMapOpen || chatOpen || eskinOpen || meridianEgoOpen)
            {
                CancelFlightAdjustment();
                lookFinger = movementFinger = -1;
                joystickPosition = Vector2.zero;
                orbitLookButton = -1;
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
                ResetFlightVelocity();
                BrakeTrainingShip();
                return;
            }
            float wantedSpeed = 0f;
            Vector3 orbitVelocity = Vector3.zero;
            if (flightOrder == FlightOrder.Manual)
            {
                wantedSpeed = throttle * MaximumSchoolSpeed;
                shipHeading = Mathf.Repeat(shipHeading + steer.x * 58f * dt, 360f);
                flightPitch = Mathf.Clamp(flightPitch - steer.y * 48f * dt, -79f, 79f);
            }
            else if (flightOrder != FlightOrder.Stop)
            {
                Vector3 aim;
                if (OnLocalOrbit)
                {
                    orbitVelocity = LocalOrbitVelocity(position);
                    aim = orbitVelocity;
                }
                else
                    aim = FlightGuidance(position, out wantedSpeed);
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
            Vector3 next;
            if (OnLocalOrbit || flightOrder is FlightOrder.Manual or FlightOrder.Stop)
            {
                Vector3 requested = OnLocalOrbit ? orbitVelocity : trainingShip.forward * wantedSpeed;
                float acceleration = flightOrder == FlightOrder.Manual && wantedSpeed >= shipSpeed
                    ? ManualAcceleration : FlightBraking;
                Vector3 oldVelocity = flightVelocity;
                flightVelocity = Vector3.MoveTowards(flightVelocity, requested, acceleration * dt);
                shipSpeed = flightVelocity.magnitude;
                next = position + (oldVelocity + flightVelocity) * (.5f * dt);
            }
            else
            {
                float acceleration = warping ? WarpAcceleration : FlightBraking;
                shipSpeed = Mathf.MoveTowards(shipSpeed, wantedSpeed, acceleration * dt);
                flightVelocity = trainingShip.forward * shipSpeed;
                next = position + flightVelocity * dt;
            }
            if (warping && Vector3.Dot(warpExit - position, warpExit - next) <= 0f)
            {
                trainingShip.localPosition = warpExit;
                ResetFlightVelocity();
                BrakeTrainingShip();
                return;
            }
            if (next.sqrMagnitude > LocalSectorRadius * LocalSectorRadius)
            {
                BrakeTrainingShip();
                ResetFlightVelocity();
                return;
            }
            trainingShip.localPosition = next;
            UpdateLessonProgress(next);
            if (flightOrder == FlightOrder.Dock && shipSpeed <= DockSpeed && (next - DockEntry).sqrMagnitude <= 1f)
                BeginDockCorridor(DockTransit.Arrival);
            else if (flightOrder == FlightOrder.Land && shipSpeed <= DockSpeed && (next - planetLandingGate).sqrMagnitude <= 9f)
                EndAcademyFlight();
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
                    Vector3 offset = position - LocalOrbitCenter;
                    Vector3 radial = Vector3.ProjectOnPlane(offset, Vector3.up);
                    float radius = radial.magnitude;
                    radial = radius >= 0.1f ? radial / radius : Vector3.back;
                    Vector3 tangent = Vector3.Cross(Vector3.up, radial);
                    float correction = Mathf.Clamp((OrbitRadius - radius) / 8f, -1.7f, 1.7f);
                    speed = Mathf.Clamp((offset.magnitude - OrbitRadius + 13f) * 2f, 5f, 16f);
                    return tangent + radial * correction - Vector3.up * Mathf.Clamp(offset.y / 8f, -1.7f, 1.7f);
                case FlightOrder.Hold:
                    float error = distance - HoldingRange;
                    speed = Mathf.Min(22f, Mathf.Max(0f, Mathf.Abs(error) - 0.65f) * 1.1f);
                    if (distance < 0.1f)
                        return Vector3.back;
                    return error >= 0f ? delta : -delta;
                case FlightOrder.Land:
                    Vector3 descent = planetLandingGate - position;
                    speed = Mathf.Min(28f, descent.magnitude * 1.5f);
                    return descent;
                case FlightOrder.Dock:
                    Vector3 entry = DockEntry - position;
                    speed = Mathf.Min(23f, entry.magnitude * 1.65f);
                    return entry;
                default:
                    speed = Mathf.Min(32f, Mathf.Max(0f, distance - 4f) * 1.16f);
                    return delta;
            }
        }

        private Vector3 LocalOrbitVelocity(Vector3 position)
        {
            Vector3 offset = position - LocalOrbitCenter;
            Vector3 radial = Vector3.ProjectOnPlane(offset, Vector3.up);
            float radius = radial.magnitude;
            radial = radius >= .1f ? radial / radius : Vector3.back;
            float radiusError = OrbitRadius - radius;
            float tangentSpeed = Mathf.Lerp(16f, 4f, Mathf.InverseLerp(6f, OrbitRadius * .5f, Mathf.Abs(radiusError)));
            Vector3 tangent = Vector3.Cross(Vector3.up, radial);
            Vector3 desired = tangent * tangentSpeed + radial * Mathf.Clamp(radiusError * .85f, -23f, 23f)
                - Vector3.up * Mathf.Clamp(offset.y * .85f, -18f, 18f);
            return Vector3.ClampMagnitude(desired, flightSpeedLimit);
        }

        private void ResetFlightVelocity()
        {
            flightVelocity = Vector3.zero;
            shipSpeed = 0f;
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
                if (quests.AcademyDebriefDue)
                    AddSystemLine("Пять уроков зачтены. Вернитесь на Новую Эдем и пройдите итоговый разбор у Таи.");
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
            {
                flightVelocity = Vector3.ClampMagnitude(flightVelocity, MaximumSchoolSpeed);
                shipSpeed = flightVelocity.magnitude;
            }
            if (order != FlightOrder.Stop && flightSpeedLimit <= 0f)
                flightSpeedLimit = MaximumSchoolSpeed;
            bool wasOnLocalOrbit = OnLocalOrbit;
            flightOrder = order;
            if (orbitMarker != null && wasOnLocalOrbit != OnLocalOrbit)
                RefreshFlightTarget();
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
            if (departureShip != null)
            {
                Vector3 target = departureShip.position;
                Vector3 camera = target + new Vector3(6, 3.8f, -8);
                view.transform.position = Vector3.Lerp(view.transform.position, camera, 1 - Mathf.Exp(-4f * dt));
                view.transform.LookAt(target);
                return;
            }
            bool onFoot = planetWalker != null;
            Vector3 targetPosition = onFoot ? planetWalker.position + Vector3.up * .016f : trainingShip.position;
            float distance = onFoot ? orbitCameraDistance * .0034f
                : HasPlanetCruise ? orbitCameraDistance * Mathf.Max(.031f, trainingShip.localScale.x / planetCruiseHullScale.x)
                : orbitCameraDistance;
            Vector3 goal = targetPosition + Quaternion.Euler(orbitCameraPitch, orbitCameraYaw, 0) *
                (Vector3.back * distance);
            if (planetFlight != null)
            {
                Vector3 p = goal - planetFlight.WorldOrigin;
                float floor = planetFlight.PointOnSurface(new Vector2(p.x, p.z)).y;
                goal.y = Mathf.Max(goal.y, floor + (onFoot ? .016f : .042f));
            }
            float smoothing = 1 - Mathf.Exp(-8f * dt);
            Vector3 smoothed = Vector3.Lerp(view.transform.position, goal, smoothing);
            Vector3 offset = smoothed - targetPosition;
            if (planetFlight == null && Physics.SphereCast(targetPosition, 0.3f, offset.normalized, out var obstruction,
                offset.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                smoothed = targetPosition + offset.normalized * Mathf.Max(0.35f, obstruction.distance - 0.15f);
            if (planetFlight != null)
            {
                Vector3 p = smoothed - planetFlight.WorldOrigin;
                float floor = planetFlight.PointOnSurface(new Vector2(p.x, p.z)).y;
                planetFlight.ApplyContactShadows(trainingShip.position, valleyAgl, planetWalker);
                smoothed.y = Mathf.Max(smoothed.y, floor + (onFoot ? .012f : .024f));
            }
            view.transform.position = smoothed;
            Quaternion look = Quaternion.LookRotation(targetPosition - view.transform.position);
            view.transform.rotation = ValleyFlightActive ? look : Quaternion.Slerp(view.transform.rotation, look, smoothing);
            FollowOfflineSky();
        }

        private void DockAtMeridian()
        {
            if (!CanDock)
                return;
            stationDocked = true;
            orbitalMapOpen = false;
            BrakeTrainingShip();
            ResetFlightVelocity();
            trainingShip.localPosition = DockPoint;
            FaceFlightDirection(MeridianBayRadial);
            if (flightStage == FlightStage.Dock)
                CompleteFlightStage(FlightStage.Freight);
            RefreshFlightTarget();
            OpenDockedHangar();
            if (MeridianFreightActive)
            {
                completedMeridianFreightTrip = meridianFreightTrip;
                freightDockedShip = IsLocalKern ? null : kernState.shipId;
                freightDockMessage = "Стыковка подтверждена";
                meridianFreightTrip = null;
                string detail = kernState.trip.cargo
                    ? "«Керн» у причала. Контейнер принят терминалом." : "«Керн» у причала.";
                AddSystemLine("EGO · " + detail);
                AddHangarNotice("Стыковка подтверждена", detail);
                return;
            }
            AddSystemLine("Учебный режим: стыковка с «Меридианом».");
            AddHangarNotice("Стыковка подтверждена", kernManualFlight ? "Диспетчер «Меридиана» перевёл «Керн» на учебную стоянку."
                : "Диспетчер «Меридиана» перевёл «Керн» на учебную стоянку.");
        }

        private void UndockFromMeridian()
        {
            if (!stationDocked || OnDockCorridor)
                return;
            stationDocked = false;
            CloseDockedHangar(true);
            orbitCameraYaw = shipHeading;
            orbitCameraPitch = 12f;
            view.transform.position = trainingShip.position - MeridianBayRadial * 11f + Vector3.up * 2.3f;
            view.transform.LookAt(trainingShip.position);
            BeginDockCorridor(DockTransit.Departure);
        }

        private void BeginDockCorridor(DockTransit transit)
        {
            dockTransit = transit;
            dockTransitElapsed = 0f;
            BrakeTrainingShip();
            ResetFlightVelocity();
            ResetFlightCameraInput();
            RefreshFlightTarget();
        }

        private void TickDockCorridor(float dt)
        {
            dockTransitElapsed = Mathf.Min(dockTransitElapsed + dt, DockTransitSeconds);
            float progress = dockTransitElapsed / DockTransitSeconds;
            bool departing = dockTransit == DockTransit.Departure;
            float travel = departing ? progress * progress : 1f - Mathf.SmoothStep(0f, 1f, progress);
            Vector3 position = DockCorridorPosition(travel);
            flightVelocity = (position - trainingShip.localPosition) / Mathf.Max(dt, .001f);
            shipSpeed = flightVelocity.magnitude;
            trainingShip.localPosition = position;
            if (travel > .30f || !departing)
            {
                Vector3 direction = !departing && travel < .30f ? MeridianBayRadial : flightVelocity;
                if (travel > .94f && departing)
                    direction = MeridianBayRadial;
                if (direction.sqrMagnitude > .01f)
                {
                    Quaternion desired = Quaternion.LookRotation(direction);
                    Quaternion heading = Quaternion.RotateTowards(trainingShip.localRotation, desired, 78f * dt);
                    FaceFlightDirection(heading * Vector3.forward);
                }
            }
            if (progress < 1f)
                return;

            dockTransit = DockTransit.None;
            if (!departing)
            {
                FaceFlightDirection(MeridianBayRadial);
                ResetFlightVelocity();
                DockAtMeridian();
                return;
            }
            FaceFlightDirection(MeridianBayRadial);
            SetSchoolThrottle(shipSpeed / MaximumSchoolSpeed);
            RefreshFlightTarget();
        }

        private static Vector3 DockCorridorPosition(float travel)
        {
            Vector3 throat = MeridianCenter + MeridianBayRadial * 25f;
            if (travel <= .30f)
                return Vector3.Lerp(DockPoint, throat, travel / .30f);

            float t = (travel - .30f) / .70f;
            Vector3 lift = MeridianCenter + MeridianBayRadial * 12f;
            Vector3 clear = DockEntry - MeridianBayRadial * 34f;
            Vector3 start = Vector3.Lerp(Vector3.Lerp(throat, lift, t), Vector3.Lerp(lift, clear, t), t);
            Vector3 end = Vector3.Lerp(Vector3.Lerp(lift, clear, t), Vector3.Lerp(clear, DockEntry, t), t);
            return Vector3.Lerp(start, end, t);
        }

        private void FaceFlightDirection(Vector3 direction)
        {
            shipHeading = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
            flightPitch = -Mathf.Asin(Mathf.Clamp(direction.y, -1f, 1f)) * Mathf.Rad2Deg;
            trainingShip.localRotation = Quaternion.Euler(flightPitch, shipHeading, 0f);
        }

        private void DrawOrbitalMap()
        {
            DrawHudCard(new Rect(24, 98, 315, 345), Aqua);
            GUI.Label(new Rect(36, 105, 242, 26), "Гелиос · Карта системы", dialogueTitle);
            GUI.Label(new Rect(36, 137, 287, 22), "Учебный маршрут · локальные цели", hudCaption);
            if (DrawHudButton(new Rect(298, 105, 29, 28), "×"))
                orbitalMapOpen = false;
            orbitalMapScroll = GUI.BeginScrollView(new Rect(36, 157, 294, 278), orbitalMapScroll,
                new Rect(0, 0, 276, OrbitalDestinations.Length * 32));
            for (int i = 0; i < OrbitalDestinations.Length; i++)
            {
                OrbitalDestination entry = OrbitalDestinations[i];
                float y = 32 * i;
                bool canSet = flightStage == FlightStage.FreeFlight || (flightStage == FlightStage.Survey && i == MoonIndex);
                bool enabled = GUI.enabled;
                GUI.enabled = enabled && canSet;
                if (DrawHudButton(new Rect(0, y, 154, 28), entry.Name, canSet && (i == orbitalTarget || flightStage == FlightStage.Survey)))
                {
                    SelectOrbitalDestination(i);
                }
                GUI.enabled = enabled;
                GUI.Label(new Rect(164, y, 112, 28), entry.Kind, hudSmall);
            }
            GUI.EndScrollView();
            DrawHeliosEphemeris();
            if (DrawHudButton(new Rect(350, 452, 266, 32), "Новая Эдем с орбиты"))
                StartCoroutine(OpenOrbitalTerrain());
            if (DrawHudButton(new Rect(624, 452, 276, 32), "Гелиос в 3D"))
                OpenSystemSurvey();
            if (ArrivalServer.SignedIn && !string.IsNullOrEmpty(worldCharacterId) &&
                DrawHudButton(new Rect(624, 489, 276, 32), "EGO · Реестр «Меридиана»"))
                OpenMeridianEgo();
        }

        private void RefreshHeliosEphemeris()
        {
            if (!ArrivalServer.SignedIn)
            {
                heliosEphemeris = ArrivalServer.OfflineHelios()?.system;
                return;
            }
            if (readingHeliosEphemeris)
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
            GUI.Label(new Rect(364, 106, 365, 28), ArrivalServer.SignedIn ? "Гелиос · Серверная эфемерида" : "Гелиос · Офлайн-снимок v4.1", dialogueTitle);
            if (ArrivalServer.SignedIn && !readingHeliosEphemeris &&
                DrawHudButton(new Rect(778, 105, 107, 30), "Обновить"))
                RefreshHeliosEphemeris();

            var snapshot = ArrivalServer.SignedIn ? heliosEphemeris : ArrivalServer.OfflineHelios()?.system;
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
            AddHangarNotice("Контейнер на борту", "Терминал подтвердил погрузку. Доставьте учебный контейнер к бую М-02.");
        }

        private void SelectOrbitalDestination(int index)
        {
            orbitalTarget = index;
            spaceObjectMenu.Reset();
            RefreshNearbySpaceBody(index);
            orbitalRange = Mathf.Clamp(orbitalRange, OrbitMinimum, OrbitMaximum);
            surveyRouteSet |= index == MoonIndex;
            BrakeTrainingShip();
            RefreshFlightTarget();
            orbitalMapOpen = false;
        }

    }
}
