using UnityEngine;

namespace EternalGalaxy
{
    public sealed partial class PlanetStart
    {
        private const string AcademyId = "academy";
        private enum FlightStage { Launch, Gates, Dock, Freight, Survey, FreeFlight }
        private static readonly string[] LessonNames =
        {
            "Первый взлёт", "Орбитальный коридор", "Стандартный подход", "Учебный рейс", "Проверка навигации"
        };
        private bool inAcademyFlight;
        private bool orbitalMapOpen;
        private bool stationDocked;
        private bool trainingCargo;
        private FlightStage flightStage;
        private int gateIndex;
        private int academyRecord;
        private float shipSpeed;
        private float throttle;
        private float shipHeading;
        private float flightPitch;
        private Transform orbit;
        private Transform trainingShip;
        private Transform departureCadet;
        private Transform academyDisplay;
        private Vector3 departurePoint;
        private float departureElapsed;
        private string AcademyPreference => "new-eden.academy.record." + (worldCharacterId ?? ("offline." + creator.Nickname));

        private void BuildAcademy(Transform outpost)
        {
            Transform academy = Building(outpost, "Академия ВКС", new Vector3(-16.5f, 0.18f, -11.9f));
            Part(academy, PrimitiveType.Cube, new Vector3(0, -0.10f, 0), new Vector3(11.6f, 0.2f, 8.6f),
                Alloy, true, concreteTexture, 0.45f);
            Panel(academy, new Vector3(0, 0.02f, -0.36f), new Vector3(7.7f, 0.09f, 6.4f), Frame);
            for (int side = -1; side <= 1; side += 2)
            {
                Panel(academy, new Vector3(side * 4.5f, 0.76f, 1.65f), new Vector3(0.31f, 1.65f, 0.35f), Alloy);
                Panel(academy, new Vector3(side * 4.5f, 1.64f, 1.65f), new Vector3(0.36f, 0.14f, 0.42f), Aqua, glow: 0.75f);
                Panel(academy, new Vector3(side * 3.65f, 0.085f, -0.62f), new Vector3(0.10f, 0.035f, 5.7f), Safety, glow: 0.42f);
            }
            Panel(academy, new Vector3(0, 2.26f, 2.8f), new Vector3(10.3f, 0.23f, 1.45f), Ceramic);
            Panel(academy, new Vector3(0, 1.78f, 3.25f), new Vector3(10.5f, 0.73f, 0.28f), Frame);
            AddFacilitySign(academy, new Vector3(0, 2.04f, 2.96f), "АКАДЕМИЯ ВКС", Aqua);
            academyDisplay = BuildCadet(academy, new Vector3(-1.1f, 0.78f, 0.25f), 0.82f);
            academyDisplay.localRotation = Quaternion.Euler(0, 160, 0);
            AddEdenSite(academy, new Vector3(4.05f, 0, -2.57f), AcademyId, "Академия ВКС", "Тая · инструктор полётов",
                "Курс пилота Вооружённых космических сил. Учебный «Кадет» доступен бесплатно при каждом вылете.",
                true, new Color32(68, 96, 143, 255));
            AddEdenRoad(outpost, new Vector2(-12.2f, -14.9f), new Vector2(-3.28f, -14.9f));
        }

        private Transform BuildCadet(Transform parent, Vector3 position, float scale)
        {
            Transform ship = Building(parent, "КВ-01 «Кадет»", position);
            ship.localScale = Vector3.one * scale;
            Part(ship, PrimitiveType.Sphere, Vector3.zero, new Vector3(1.82f, 0.72f, 4.75f), Ceramic, false, gloss: 0.44f);
            Part(ship, PrimitiveType.Sphere, new Vector3(0, 0.29f, 0.74f), new Vector3(1.24f, 0.64f, 2.25f), Glass, false, gloss: 0.68f);
            Panel(ship, new Vector3(0, -0.26f, -0.05f), new Vector3(1.43f, 0.26f, 2.7f), Frame);
            for (int side = -1; side <= 1; side += 2)
            {
                GameObject wing = Panel(ship, new Vector3(side * 1.41f, -0.02f, -0.53f),
                    new Vector3(2.07f, 0.12f, 0.85f), Alloy, gloss: 0.46f);
                wing.transform.localRotation = Quaternion.Euler(0, side * 23, 0);
                Part(ship, PrimitiveType.Sphere, new Vector3(side * 1.33f, 0, -1.02f),
                    new Vector3(0.68f, 0.68f, 2.53f), Frame, false);
                Panel(ship, new Vector3(side * 1.33f, 0.04f, -2.09f), new Vector3(0.34f, 0.18f, 0.13f), Aqua, glow: 0.92f);
                Panel(ship, new Vector3(side * 2.22f, 0.05f, -0.85f), new Vector3(0.19f, 0.08f, 0.38f), Safety, glow: 0.72f);
            }
            return ship;
        }

        private void DrawAcademyBriefing()
        {
            DrawHudCard(new Rect(302, 209, 396, 255), DialogueBrass);
            GUI.Label(new Rect(314, 219, 335, 26), "Академия ВКС · Курс пилота", dialogueTitle);
            GUI.Label(new Rect(314, 250, 372, 25), "Учебный «Кадет» всегда бесплатен", hudCaption);
            if (DrawHudButton(new Rect(657, 217, 29, 28), "×"))
            {
                edenOpen = null;
                return;
            }
            int record = PlayerPrefs.GetInt(AcademyPreference, 0);
            for (int i = 0; i < LessonNames.Length; i++)
                GUI.Label(new Rect(315, 282 + 24 * i, 371, 22),
                    $"{(i < record ? "✓" : (i + 1).ToString())}   {LessonNames[i]}", i < record ? hudCaption : hudSmall);
            bool launch = DrawHudButton(new Rect(314, 419, record >= 5 ? 151 : 372, 33),
                record >= 5 ? "Повторить курс" : "Вылететь на «Кадете» · 0 кр.", primary: true);
            bool free = record >= 5 && DrawHudButton(new Rect(472, 419, 214, 33), "Свободный полёт · 0 кр.");
            if (launch || free)
                StartAcademyFlight(free);
        }

        private void StartAcademyFlight(bool free) => ConfigureFlight(free, false);

        private void ConfigureFlight(bool free, bool kern)
        {
            kernManualFlight = kern;
            bool fromPort = kern || edenOpen?.Id == SpaceportId;
            StartFlight(free, fromPort);
        }

        private void StartFlight(bool free, bool fromPort)
        {
            academyRecord = PlayerPrefs.GetInt(AcademyPreference, 0);
            edenOpen = null;
            SetChatOpen(false);
            eskinOpen = false;
            lookFinger = movementFinger = -1;
            mouseLooking = mouseMoving = false;
            movementVelocity = Vector3.zero;
            joystickPosition = Vector2.zero;
            stationDocked = orbitalMapOpen = trainingCargo = false;
            CancelFlightAdjustment();
            orbitalRange = DefaultOrbitalRange;
            warpRange = 35f;
            flightSpeedLimit = MaximumSchoolSpeed;
            BrakeTrainingShip();
            ResetPinch();
            orbitCameraYaw = 0f;
            orbitCameraPitch = 15f;
            orbitCameraDistance = 13f;
            flightNavigatorOpen = false;
            flightBriefOpen = false;
            flightActionsOpen = true;
            flightSystemDetail = null;
            flightNavigatorScroll = Vector2.zero;
            flightStage = free ? FlightStage.FreeFlight : FlightStage.Launch;
            gateIndex = 0;
            throttle = shipSpeed = shipHeading = flightPitch = 0;
            inAcademyFlight = true;
            departureElapsed = 0f;
            departurePoint = fromPort ? SpaceportPad : new Vector3(-17.6f, 0.96f, -11.65f);
            departureCadet = kernManualFlight ? KernVisual.Create(transform, departurePoint, 6.7f)
                : BuildCadet(transform, departurePoint, 1f);
            if (!fromPort)
                academyDisplay.gameObject.SetActive(false);
            view.transform.position = departurePoint + new Vector3(6, 3.8f, -8);
            view.transform.LookAt(departurePoint + Vector3.up);
            AddSystemLine(kernManualFlight ? "Офлайн-полёт на «Керне»." : "«Кадет» выделен академией бесплатно.");
        }

        private void EnterTrainingOrbit()
        {
            if (departureCadet != null)
            {
                Destroy(departureCadet.gameObject);
                departureCadet = null;
            }
            academyDisplay.gameObject.SetActive(true);
            BuildOrbit();
            ActivateTrainingOrbitView(false);
        }

        private void ActivateTrainingOrbitView(bool preserveCamera)
        {
            ShowOrbitSky();
            view.farClipPlane = 1250f;
            if (!preserveCamera)
            {
                view.transform.position = trainingShip.position + new Vector3(0, 3.4f, -12.6f);
                view.transform.LookAt(trainingShip.position);
            }
            FollowOfflineSky();
            Vector3 orbitLight = offlineSunlight ??
                (OrbitalDestinations[0].Position - OrbitalDestinations[StationIndex].Position).normalized;
            if (offlineSunlight.HasValue)
                orbit.GetComponentInChildren<MeridianStationVisual>().ExteriorMaterial.SetVector("_Sun", orbitLight);
            colonySun.transform.rotation = Quaternion.LookRotation(-orbitLight);
            colonySun.intensity = 0.9f;
            colonySun.color = new Color(1f, 0.88f, 0.73f);
            Shader.SetGlobalVector("_ColonySunDirection", orbitLight);
            SetColonyLighting(new Color(0.32f, 0.41f, 0.54f), new Color(1.0f, 0.88f, 0.73f), Color.black, 0f);
            RefreshFlightTarget();
        }

        private void EndAcademyFlight()
        {
            CancelFlightAdjustment();
            CancelSpeedSelection();
            flightHudHidden = flightViewMenu = false;
            inAcademyFlight = false;
            kernManualFlight = false;
            SetChatOpen(false);
            eskinOpen = false;
            RestoreValleyAfterFlight();
            DestroyOrbit();
            HideOrbitSky();
            view.clearFlags = CameraClearFlags.Skybox;
            view.farClipPlane = ValleyViewDistance;
            nextWeatherUpdate = 0;
            UpdateColonyWeather();
            ArriveAtSpaceport();
            Follow(true);
            stationDocked = orbitalMapOpen = false;
            AddSystemLine("Вы вернулись в космопорт Новой Эдем.");
        }

        private void CompleteFlightStage(FlightStage next)
        {
            CancelFlightAdjustment();
            int completed = (int)next;
            if (completed > academyRecord)
            {
                academyRecord = completed;
                PlayerPrefs.SetInt(AcademyPreference, academyRecord);
                PlayerPrefs.Save();
            }
            AddSystemLine($"Академия ВКС · {LessonNames[(int)flightStage]} пройдено.");
            flightStage = next;
            if (next == FlightStage.Dock)
                BrakeTrainingShip();
            RefreshFlightTarget();
        }
    }
}
