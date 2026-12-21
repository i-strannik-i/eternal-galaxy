using System.Collections.Generic;
using UnityEngine;

namespace EternalGalaxy
{
    public sealed partial class PlanetStart
    {
        private enum ValleyFlightPhase { None, Lift, Cruise, PlanetDeparture, PlanetCruise, PlanetLanding, PortDescent, Ascent, Approach, FreightTransit, FreightOrbit, FreightApproach }

        private const float LiftSeconds = 1.8f;
        private const float AscentSeconds = 8.5f;
        private const float ApproachSeconds = 14f;
        private const float ValleyMaxSpeed = 28f;
        private const float ValleyClearance = 5f;
        private const float ValleyCeiling = 105f;
        private static readonly Rect ValleyFlightPanel = new Rect(77, 21, 273, 128);
        private static Rect ValleyCommands => LowerLeftFlightPanel(292f, 212f);
        private static readonly Rect PlanetFlightMapButton = new(353f, 22f, 97f, 35f);
        private static Rect ValleyThrottle => SurfaceSpeedHud();
        private static readonly Vector3 ApproachStart = new Vector3(0, -117, -570);
        private static readonly Vector3 ApproachEnd = new Vector3(0, 9, 209);

        private readonly List<Vector4> valleyCanopies = new();
        private Transform valleyOutpost;
        private ValleyFlightPhase valleyFlightPhase;
        private float valleyFlightElapsed;
        private float valleyTargetSpeed;
        private float valleyAgl;
        private Vector3 valleyAscentStart;
        private Vector3 valleyAscentEnd;
        private float valleyTransferHeading;
        private bool valleyDaylight;

        private bool ValleyFlightActive => valleyFlightPhase != ValleyFlightPhase.None;
        private bool ValleyTransferActive => valleyFlightPhase is ValleyFlightPhase.PlanetDeparture
            or ValleyFlightPhase.PlanetLanding or ValleyFlightPhase.PortDescent or ValleyFlightPhase.Ascent or ValleyFlightPhase.Approach;

        private void BeginValleyFlight()
        {
            kernPanel = edenMapOpen = eskinOpen = stationDocked = orbitalMapOpen = false;
            edenOpen = null;
            SetChatOpen(false);
            inAcademyFlight = kernManualFlight = true;
            flightStage = FlightStage.FreeFlight;
            flightOrder = FlightOrder.Stop;
            flightActionsOpen = true;
            flightNavigatorOpen = flightBriefOpen = false;
            shipSpeed = flightPitch = shipHeading = 0f;
            ResetFlightCameraInput();
            orbitCameraYaw = -12f;
            orbitCameraPitch = 24f;
            orbitCameraDistance = 16f;
            valleyTargetSpeed = 12f;
            valleyFlightElapsed = 0f;
            valleyDaylight = false;
            planetFlightNotice = null;
            valleyFlightPhase = ValleyFlightPhase.Lift;
            trainingShip = KernVisual.Create(transform, SpaceportPad + Vector3.up * 2.4f, 6.7f);
            MarkFlightHull(trainingShip);
            view.transform.position = trainingShip.position +
                Quaternion.Euler(orbitCameraPitch, orbitCameraYaw, 0) * (Vector3.back * orbitCameraDistance);
            view.transform.LookAt(trainingShip.position);
            nextWeatherUpdate = 0;
            valleyAgl = trainingShip.position.y - SampleLandscapeSurface(trainingShip.position.x, trainingShip.position.z);
        }

        private void TickValleyFlight(float dt)
        {
            if (eskinOpen || chatOpen)
                ResetFlightCameraInput();
            else
                ReadOrbitCamera(steerShip: (valleyFlightPhase is ValleyFlightPhase.Cruise or ValleyFlightPhase.PlanetCruise)
                    && !OnPlanetSurface);

            valleyFlightElapsed += dt;
            switch (valleyFlightPhase)
            {
                case ValleyFlightPhase.Lift:
                    float lift = Mathf.SmoothStep(0f, 1f, valleyFlightElapsed / LiftSeconds);
                    trainingShip.position = SpaceportPad + Vector3.up * Mathf.Lerp(2.4f, 13f, lift);
                    valleyAgl = trainingShip.position.y - SampleLandscapeSurface(trainingShip.position.x, trainingShip.position.z);
                    if (valleyFlightElapsed >= LiftSeconds)
                    {
                        valleyFlightPhase = ValleyFlightPhase.Cruise;
                        valleyFlightElapsed = 0f;
                        if (MeridianFreightActive)
                            BeginMeridianTransfer();
                    }
                    break;
                case ValleyFlightPhase.Cruise:
                case ValleyFlightPhase.PlanetCruise:
                    Vector2 steer = Vector2.zero;
                    if (!eskinOpen && !chatOpen)
                    {
                        if (HasPlanetCruise && planetSurfaceAction == SurfaceAction.Walking)
                        {
                            if (pinchFirstFinger < 0)
                                steer = ReadFlightStick();
                            steer.x += (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1f : 0f)
                                - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
                            steer.y += (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1f : 0f)
                                - (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1f : 0f);
                            if (Input.GetKeyDown(KeyCode.E))
                                BoardPlanetShip();
                        }
                        else if (!OnPlanetSurface)
                        {
                            float speedInput = (Input.GetKey(KeyCode.W) ? 1f : 0f) - (Input.GetKey(KeyCode.S) ? 1f : 0f);
                            ChangeValleySpeed(speedInput * 20f * dt);
                            if (Input.GetKeyDown(KeyCode.Space)) StopSurfaceFlight();
                            if (pinchFirstFinger < 0)
                            {
                                ChangeValleySpeed(ReadFlightStick().y * 20f * dt);
                                steer = mobileFlightSteering;
                            }
                            steer.x += (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1f : 0f)
                                - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
                            steer.y += (Input.GetKey(KeyCode.E) || Input.GetKey(KeyCode.UpArrow) ? 1f : 0f)
                                - (Input.GetKey(KeyCode.Q) || Input.GetKey(KeyCode.DownArrow) ? 1f : 0f);
                        }
                    }
                    steer = Vector2.ClampMagnitude(steer, 1f);
                    if (HasPlanetCruise)
                        StepPlanetCruise(dt, steer);
                    else
                        StepValleyCruise(dt, steer);
                    break;
                case ValleyFlightPhase.PlanetDeparture:
                    TickPlanetDeparture();
                    break;
                case ValleyFlightPhase.PlanetLanding:
                    TickPlanetLanding();
                    break;
                case ValleyFlightPhase.PortDescent:
                    TickStartingPortDescent();
                    break;
                case ValleyFlightPhase.Ascent:
                    TickValleyAscent(dt);
                    break;
                case ValleyFlightPhase.Approach:
                    TickMeridianApproach(dt);
                    break;
                case ValleyFlightPhase.FreightTransit:
                    TickFreightTransfer(dt);
                    break;
                case ValleyFlightPhase.FreightOrbit:
                    TickFreightOrbit(dt);
                    break;
                case ValleyFlightPhase.FreightApproach:
                    TickFreightApproach(dt);
                    break;
            }
        }

        private void ChangeValleySpeed(float delta)
        {
            if (HasPlanetCruise)
                planetTargetThrottle = Mathf.Clamp(planetTargetThrottle + delta * .013f, 0f, PlanetMaximumThrottle);
            else
                valleyTargetSpeed = Mathf.Clamp(valleyTargetSpeed + delta, 0f, ValleyMaxSpeed);
        }

        private void StopSurfaceFlight()
        {
            valleyTargetSpeed = planetTargetThrottle = 0f;
            planetDestination = null;
            planetReturnToPort = false;
            airportDestination = null;
        }

        private void StepValleyCruise(float dt, Vector2 steer)
        {
            Vector3 position = trainingShip.position;
            shipHeading = Mathf.Repeat(shipHeading + steer.x * 72f * dt, 360f);
            shipSpeed = Mathf.MoveTowards(shipSpeed, valleyTargetSpeed, 10f * dt);
            Vector3 forward = Quaternion.Euler(0, shipHeading, 0) * Vector3.forward;
            Vector3 intended = position + forward * shipSpeed * dt;
            Vector3 next = ClampValleyPosition(intended);
            if ((intended - next).sqrMagnitude > .0001f && BeginPlanetDeparture())
                return;
            Vector3 ahead = ClampValleyPosition(next + forward * Mathf.Max(0f, shipSpeed * .75f));
            float floor = ValleySafeHeight(next);
            float needed = Mathf.Max(floor, ValleySafeHeight(ahead));
            float ceiling = SampleLandscapeSurface(next.x, next.z) + ValleyCeiling;
            float altitude = Mathf.Min(ceiling, position.y + steer.y * 19f * dt);
            float eased = Mathf.MoveTowards(altitude, Mathf.Max(altitude, needed), 17f * dt);
            if (eased < floor)
            {
                next = position;
                floor = ValleySafeHeight(next);
                shipSpeed = 0f;
            }
            next.y = Mathf.Max(floor, eased);
            float horizontalTravel = new Vector2(next.x - position.x, next.z - position.z).magnitude;
            shipSpeed = Mathf.Min(shipSpeed, horizontalTravel / Mathf.Max(.001f, dt));
            trainingShip.position = next;
            flightPitch = Mathf.MoveTowards(flightPitch, -steer.y * 14f, 40f * dt);
            trainingShip.rotation = Quaternion.Euler(flightPitch, shipHeading, -steer.x * 18f);
            valleyAgl = next.y - SampleLandscapeSurface(next.x, next.z);
        }

        private static Vector3 ClampValleyPosition(Vector3 point)
        {
            float edge = (TerrainColumns - 1) * TerrainStride * .5f - 6f;
            point.x = Mathf.Clamp(point.x, -edge, edge);
            point.z = Mathf.Clamp(point.z, TerrainStartZ + 6f, TerrainStartZ + (TerrainRows - 1) * TerrainStride - 6f);
            return point;
        }

        private float ValleySafeHeight(Vector3 position)
        {
            float surface = SampleLandscapeSurface(position.x, position.z);
            Vector3 origin = new Vector3(position.x, surface + 120f, position.z);
            int hits = Physics.SphereCastNonAlloc(origin, 2.4f, Vector3.down, cameraHits, 121f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits; ++i)
                if (cameraHits[i].collider != walker)
                    surface = Mathf.Max(surface, cameraHits[i].point.y);
            foreach (Vector4 canopy in valleyCanopies)
            {
                float dx = position.x - canopy.x;
                float dz = position.z - canopy.z;
                if (dx * dx + dz * dz < canopy.w * canopy.w)
                    surface = Mathf.Max(surface, canopy.y);
            }
            return surface + ValleyClearance;
        }

        private void RegisterValleyCanopy(Vector3 root, float height, bool broadleaf) =>
            valleyCanopies.Add(new Vector4(root.x, root.y + height * 1.12f, root.z,
                height * (broadleaf ? .47f : .34f) + 2.3f));

        private void BeginMeridianTransfer()
        {
            if (valleyFlightPhase != ValleyFlightPhase.Cruise && !HasPlanetCruise)
                return;
            valleyAscentStart = trainingShip.position;
            valleyTransferHeading = shipHeading;
            valleyAscentEnd = HasPlanetCruise ? valleyAscentStart + Vector3.forward * 42f
                : ClampValleyPosition(valleyAscentStart + Vector3.forward * 64f);
            valleyAscentEnd.y = HasPlanetCruise ? valleyAscentStart.y + 205f
                : Mathf.Max(265f, valleyAscentStart.y + 175f);
            planetObjectMenu.Reset();
            valleyFlightElapsed = 0f;
            valleyFlightPhase = ValleyFlightPhase.Ascent;
        }

        private void TickValleyAscent(float dt)
        {
            float t = Mathf.Clamp01(valleyFlightElapsed / AscentSeconds);
            Vector3 last = trainingShip.position;
            trainingShip.position = Vector3.Lerp(valleyAscentStart, valleyAscentEnd, Mathf.SmoothStep(0f, 1f, t));
            shipSpeed = Vector3.Distance(last, trainingShip.position) / Mathf.Max(.001f, dt);
            shipHeading = Mathf.LerpAngle(valleyTransferHeading, 0f, Mathf.SmoothStep(0f, 1f, t));
            flightPitch = MeridianFreightActive ? -23f * Mathf.Sin(Mathf.PI * t) : Mathf.Lerp(-23f, 0f, t);
            trainingShip.rotation = Quaternion.Euler(flightPitch, shipHeading, 0f);
            valleyAgl = planetFlight != null ? (trainingShip.position.y - PlanetWorldGround) * 100f
                : trainingShip.position.y - SampleLandscapeSurface(trainingShip.position.x, trainingShip.position.z);
            if (t < 1f)
                return;

            DisposePlanetFlight();
            valleyFlightPhase = MeridianFreightActive ? ValleyFlightPhase.FreightTransit : ValleyFlightPhase.Approach;
            valleyFlightElapsed = 0f;
            valleyOutpost.gameObject.SetActive(false);
            Vector3 start = MeridianFreightActive ? FreightTransferStart : ApproachStart;
            BuildOrbit(trainingShip, trainingShip.position - start);
            ActivateTrainingOrbitView(preserveCamera: true);
            if (MeridianFreightActive)
                orbitMarker.gameObject.SetActive(false);
            else
                UpdateOfflineSkyRange(.38f);
        }

        private void TickMeridianApproach(float dt)
        {
            float t = Mathf.Clamp01(valleyFlightElapsed / ApproachSeconds);
            float eased = Mathf.SmoothStep(0f, 1f, t);
            Vector3 last = trainingShip.localPosition;
            trainingShip.localPosition = Vector3.Lerp(ApproachStart, ApproachEnd, eased);
            shipSpeed = Vector3.Distance(last, trainingShip.localPosition) / Mathf.Max(.001f, dt);
            UpdateOfflineSkyRange(Mathf.Lerp(.38f, 1f, eased));
            if (t < 1f)
                return;
            valleyFlightPhase = ValleyFlightPhase.None;
            BrakeTrainingShip();
            shipSpeed = 0f;
            AddSystemLine("«Керн» вышел в зону подхода к «Меридиану».");
        }

        private void RestoreValleyAfterFlight()
        {
            if (ValleyFlightActive && orbit == null && trainingShip != null)
                Destroy(trainingShip.gameObject);
            trainingShip = null;
            DisposePlanetFlight();
            valleyFlightPhase = ValleyFlightPhase.None;
            if (valleyOutpost != null)
                valleyOutpost.gameObject.SetActive(true);
        }

        private void ResetFlightCameraInput()
        {
            CancelSpeedSelection();
            lookFinger = movementFinger = -1;
            orbitLookButton = -1;
            mouseMoving = false;
            ResetPinch();
            joystickPosition = Vector2.zero;
        }

        private static Rect LowerLeftFlightPanel(float width, float height)
        {
            Rect layout = InterfaceArea(out float scale);
            Rect safe = HudDragBounds(Screen.safeArea, Screen.height, layout, scale);
            const float inset = 10f;
            return new Rect(safe.xMin + inset, safe.yMax - height - inset, width, height);
        }

        private void DrawValleyFlightHud()
        {
            if ((ValleyTransferActive && valleyFlightPhase != ValleyFlightPhase.PortDescent) || HasPlanetCruise)
                DrawAscentHaze();
            DrawHudCard(ValleyFlightPanel, Aqua);
            string phase = valleyFlightPhase switch
            {
                ValleyFlightPhase.Lift => "Взлёт с площадки",
                ValleyFlightPhase.PlanetDeparture => "Выход на маршрут",
                ValleyFlightPhase.PlanetCruise => planetSurfaceAction switch
                {
                    SurfaceAction.Align => "Торможение перед посадкой",
                    SurfaceAction.Descend => "Посадка",
                    SurfaceAction.Parked => "«Керн» на поверхности",
                    SurfaceAction.Walking => "Прогулка по Новой Эдем",
                    SurfaceAction.Lift => "Взлёт с поверхности",
                    _ => "Планетарный полёт"
                },
                ValleyFlightPhase.PlanetLanding => "Возвращение в долину",
                ValleyFlightPhase.PortDescent => "Посадка в космопорту",
                ValleyFlightPhase.Ascent => "Набор высоты",
                ValleyFlightPhase.Approach => "Подход к «Меридиану»",
                _ => "Полёт над долиной"
            };
            GUI.Label(new Rect(88, 31, 252, 28), phase, dialogueTitle);
            string data = valleyFlightPhase == ValleyFlightPhase.Approach
                ? $"{Vector3.Distance(trainingShip.localPosition, DockEntry):0} м до зоны стыковки"
                : planetSurfaceAction is SurfaceAction.Parked or SurfaceAction.Walking
                    ? "На поверхности"
                    : $"{Mathf.Max(0, valleyAgl):0} м над рельефом";
            GUI.Label(new Rect(88, 63, 252, 25), data, hudCaption);
            if (HasPlanetCruise)
                DrawPlanetCruiseDetails();
            else
                GUI.Label(new Rect(88, 93, 252, 45), planetFlightNotice ??
                    "Проведите пальцем для обзора\nДвумя пальцами меняйте зум", hudSmall);
            if (ValleyTransferActive)
                return;

            HandleEskin();
            DrawChatAndEskin();
            DrawPlanetObjectRail();
            if (HasPlanetCruise && chatOpen)
                return;
            if (OnPlanetSurface)
            {
                DrawPlanetSurfaceControls();
                return;
            }

            Rect commands = HasPlanetCruise ? ActivePlanetCommands : ValleyCommands;
            Rect CommandRow(float top, float height) => new(commands.x + 12f, commands.y + top, commands.width - 24f, height);
            DrawHudCard(commands, Aqua);
            GUI.Label(CommandRow(10f, 24f), "Управление «Керном»", dialogueTitle);
            bool enabled = GUI.enabled;
            GUI.enabled = enabled && (valleyFlightPhase == ValleyFlightPhase.Cruise || HasPlanetCruise);
            if (DrawHudButton(CommandRow(42f, 36f), "К станции «Меридиан»", primary: true))
                BeginMeridianTransfer();
            GUI.enabled = enabled;
            if (DrawHudButton(CommandRow(84f, 35f), valleyDaylight ? "Вернуть время мира" : "Дневной обзор"))
            {
                valleyDaylight = !valleyDaylight;
                nextWeatherUpdate = 0;
            }
            if (HasPlanetCruise)
                DrawPlanetSpeed();
            else
            {
                if (DrawHudButton(CommandRow(125f, 35f), "Полёт над планетой"))
                {
                    BeginPlanetDeparture();
                    return;
                }
                if (DrawHudButton(CommandRow(166f, 35f), "В космопорт"))
                {
                    EndAcademyFlight();
                    return;
                }
                DrawHudCard(ValleyThrottle, Aqua);
                GUI.enabled = enabled && valleyFlightPhase == ValleyFlightPhase.Cruise;
                DrawSurfaceSpeedDial(SpeedMode.Valley, valleyTargetSpeed, ValleyMaxSpeed, ValleyThrottle);
                GUI.enabled = enabled;
            }
            if (Application.isMobilePlatform)
            {
                DrawJoystick();
                Vector2 stick = JoystickCenter;
                GUI.Label(new Rect(stick.x - 59, stick.y - JoystickRadius - 28, 118, 24), "Тяга вперёд", hudSmall);
            }
        }

        private void DrawAscentHaze()
        {
            float density = valleyFlightPhase switch
            {
                ValleyFlightPhase.Ascent => Mathf.SmoothStep(0f, 1f,
                    Mathf.InverseLerp(AscentSeconds - 1.7f, AscentSeconds, valleyFlightElapsed)),
                ValleyFlightPhase.PlanetDeparture => Mathf.SmoothStep(0f, 1f,
                    Mathf.InverseLerp(PlanetHandoffSeconds - .85f, PlanetHandoffSeconds, valleyFlightElapsed)),
                ValleyFlightPhase.PlanetCruise => 1f - Mathf.SmoothStep(0f, 1f, valleyFlightElapsed / .95f),
                ValleyFlightPhase.FreightTransit => 1f - Mathf.SmoothStep(0f, 1f, valleyFlightElapsed / 1.75f),
                ValleyFlightPhase.PlanetLanding => 1f - Mathf.SmoothStep(.05f, 1f,
                    Mathf.Abs(valleyFlightElapsed / PlanetHandoffSeconds - .53f) * 2f),
                _ => 1f - Mathf.SmoothStep(0f, 1f, valleyFlightElapsed / 1.75f)
            };
            if (density <= 0f || Event.current.type != EventType.Repaint)
                return;
            Matrix4x4 matrix = GUI.matrix;
            GUI.matrix = Matrix4x4.identity;
            FillPanel(new Rect(0, 0, Screen.width, Screen.height), new Color(.40f, .62f, .85f, density * .94f));
            GUI.matrix = matrix;
        }
    }
}
