using System.Collections.Generic;
using UnityEngine;

namespace EternalGalaxy
{
    public sealed partial class PlanetStart
    {
        private enum ValleyFlightPhase { None, Lift, Cruise, Ascent, Approach }

        private const float LiftSeconds = 1.8f;
        private const float AscentSeconds = 8.5f;
        private const float ApproachSeconds = 14f;
        private const float ValleyMaxSpeed = 28f;
        private const float ValleyClearance = 5f;
        private const float ValleyCeiling = 105f;
        private static readonly Rect ValleyFlightPanel = new Rect(24, 21, 322, 128);
        private static readonly Rect ValleyCommands = new Rect(684, 21, 292, 175);
        private static readonly Rect ValleyThrottle = new Rect(397, 406, 206, 49);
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
        private bool ValleyTransferActive => valleyFlightPhase is ValleyFlightPhase.Ascent or ValleyFlightPhase.Approach;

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
                ReadOrbitCamera();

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
                    }
                    break;
                case ValleyFlightPhase.Cruise:
                    Vector2 steer = Vector2.zero;
                    if (!eskinOpen && !chatOpen)
                    {
                        if (Input.GetKeyDown(KeyCode.W)) ChangeValleySpeed(6f);
                        if (Input.GetKeyDown(KeyCode.S)) ChangeValleySpeed(-6f);
                        if (Input.GetKeyDown(KeyCode.Space)) valleyTargetSpeed = 0f;
                        if (pinchFirstFinger < 0)
                            steer = ReadFlightStick();
                        steer.x += (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1f : 0f)
                            - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
                        steer.y += (Input.GetKey(KeyCode.E) || Input.GetKey(KeyCode.UpArrow) ? 1f : 0f)
                            - (Input.GetKey(KeyCode.Q) || Input.GetKey(KeyCode.DownArrow) ? 1f : 0f);
                    }
                    StepValleyCruise(dt, Vector2.ClampMagnitude(steer, 1f));
                    break;
                case ValleyFlightPhase.Ascent:
                    TickValleyAscent(dt);
                    break;
                case ValleyFlightPhase.Approach:
                    TickMeridianApproach(dt);
                    break;
            }
        }

        private void ChangeValleySpeed(float delta) =>
            valleyTargetSpeed = Mathf.Clamp(valleyTargetSpeed + delta, 0f, ValleyMaxSpeed);

        private void StepValleyCruise(float dt, Vector2 steer)
        {
            Vector3 position = trainingShip.position;
            shipHeading = Mathf.Repeat(shipHeading + steer.x * 72f * dt, 360f);
            shipSpeed = Mathf.MoveTowards(shipSpeed, valleyTargetSpeed, 10f * dt);
            Vector3 forward = Quaternion.Euler(0, shipHeading, 0) * Vector3.forward;
            Vector3 next = ClampValleyPosition(position + forward * shipSpeed * dt);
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
            if (valleyFlightPhase != ValleyFlightPhase.Cruise)
                return;
            valleyAscentStart = trainingShip.position;
            valleyTransferHeading = shipHeading;
            valleyAscentEnd = ClampValleyPosition(valleyAscentStart + Vector3.forward * 64f);
            valleyAscentEnd.y = Mathf.Max(265f, valleyAscentStart.y + 175f);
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
            flightPitch = Mathf.Lerp(-23f, 0f, t);
            trainingShip.rotation = Quaternion.Euler(flightPitch, shipHeading, 0f);
            valleyAgl = trainingShip.position.y - SampleLandscapeSurface(trainingShip.position.x, trainingShip.position.z);
            if (t < 1f)
                return;

            valleyFlightPhase = ValleyFlightPhase.Approach;
            valleyFlightElapsed = 0f;
            valleyOutpost.gameObject.SetActive(false);
            BuildOrbit(trainingShip, trainingShip.position - ApproachStart);
            ActivateTrainingOrbitView(preserveCamera: true);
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
            valleyFlightPhase = ValleyFlightPhase.None;
            if (valleyOutpost != null)
                valleyOutpost.gameObject.SetActive(true);
        }

        private void ResetFlightCameraInput()
        {
            lookFinger = movementFinger = -1;
            mouseLooking = mouseMoving = false;
            ResetPinch();
            joystickPosition = Vector2.zero;
        }

        private void DrawValleyFlightHud()
        {
            if (ValleyTransferActive)
                DrawAscentHaze();
            DrawHudCard(ValleyFlightPanel, Aqua);
            string phase = valleyFlightPhase switch
            {
                ValleyFlightPhase.Lift => "Взлёт с площадки",
                ValleyFlightPhase.Ascent => "Набор высоты",
                ValleyFlightPhase.Approach => "Подход к «Меридиану»",
                _ => "Полёт над долиной"
            };
            GUI.Label(new Rect(36, 31, 300, 28), phase, dialogueTitle);
            string data = valleyFlightPhase == ValleyFlightPhase.Approach
                ? $"{Vector3.Distance(trainingShip.localPosition, DockPoint):0} м до зоны стыковки"
                : $"{Mathf.Max(0, valleyAgl):0} м над рельефом";
            GUI.Label(new Rect(36, 63, 300, 25), data, hudCaption);
            GUI.Label(new Rect(36, 93, 298, 45), "Проведите пальцем для обзора\nДвумя пальцами меняйте зум", hudSmall);
            if (ValleyTransferActive)
                return;

            HandleEskin();
            DrawChatAndEskin();
            DrawHudCard(ValleyCommands, Aqua);
            GUI.Label(new Rect(696, 31, 268, 24), "Управление «Керном»", dialogueTitle);
            bool enabled = GUI.enabled;
            GUI.enabled = enabled && valleyFlightPhase == ValleyFlightPhase.Cruise;
            if (DrawHudButton(new Rect(696, 63, 268, 36), "К станции «Меридиан»", primary: true))
                BeginMeridianTransfer();
            GUI.enabled = enabled;
            if (DrawHudButton(new Rect(696, 105, 268, 35), valleyDaylight ? "Вернуть время мира" : "Дневной обзор"))
            {
                valleyDaylight = !valleyDaylight;
                nextWeatherUpdate = 0;
            }
            if (DrawHudButton(new Rect(696, 146, 268, 35), "В космопорт"))
            {
                EndAcademyFlight();
                return;
            }

            DrawHudCard(ValleyThrottle, Aqua);
            GUI.enabled = enabled && valleyFlightPhase == ValleyFlightPhase.Cruise;
            if (DrawHudButton(new Rect(401, 411, 44, 38), "−"))
                ChangeValleySpeed(-6f);
            if (DrawHudButton(new Rect(555, 411, 44, 38), "+"))
                ChangeValleySpeed(6f);
            if (DrawHudButton(new Rect(450, 411, 100, 38), $"{shipSpeed:0} м/с"))
                valleyTargetSpeed = 0f;
            GUI.enabled = enabled;
            if (Application.isMobilePlatform)
            {
                DrawJoystick();
                GUI.Label(new Rect(795, 437, 192, 34), "Курс и высота", hudSmall);
            }
        }

        private void DrawAscentHaze()
        {
            float density = valleyFlightPhase == ValleyFlightPhase.Ascent
                ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(AscentSeconds - 1.7f, AscentSeconds, valleyFlightElapsed))
                : 1f - Mathf.SmoothStep(0f, 1f, valleyFlightElapsed / 1.75f);
            if (density <= 0f || Event.current.type != EventType.Repaint)
                return;
            Matrix4x4 matrix = GUI.matrix;
            GUI.matrix = Matrix4x4.identity;
            FillPanel(new Rect(0, 0, Screen.width, Screen.height), new Color(.40f, .62f, .85f, density * .94f));
            GUI.matrix = matrix;
        }
    }
}
