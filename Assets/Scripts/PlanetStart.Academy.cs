using UnityEngine;

namespace EternalGalaxy
{
    public sealed partial class PlanetStart
    {
        private const string AcademyId = "academy";
        private const float TrainingKernLength = 4.75f;
        private const float AcademyPadTop = 0.065f;
        private static readonly Vector3 AcademySite = new(-16.5f, 0.18f, -11.9f);
        private static readonly Vector3 AcademyInstructorOffset = new(4.05f, 0, -2.57f);
        private static readonly Vector2 AcademyFoundation = new(11.6f, 8.6f);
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
        private int academyReplayLesson;
        private float shipSpeed;
        private float throttle;
        private float shipHeading;
        private float flightPitch;
        private Transform orbit;
        private Transform trainingShip;
        private Transform departureShip;
        private Transform academyDisplay;
        private Vector3 departurePoint;
        private float departureElapsed;
        private bool AcademyProgressBusy => questProgressSyncPending || questProgressSyncFailed || questProgressWriteRunning;
        private string AcademyCourseInstruction => quests.AcademyEnrolled && quests.LessonsPassed < LessonNames.Length
            ? $"Урок {quests.LessonsPassed + 1}/{LessonNames.Length}: {LessonNames[quests.LessonsPassed]}"
            : quests.Instruction;

        private void BuildAcademy(Transform outpost)
        {
            Transform academy = Building(outpost, "Академия ВКС", AcademySite);
            Part(academy, PrimitiveType.Cube, new Vector3(0, -0.10f, 0),
                new Vector3(AcademyFoundation.x, 0.2f, AcademyFoundation.y),
                Alloy, true, concreteTexture, 0.45f);
            const float padThickness = 0.09f;
            Panel(academy, new Vector3(0, AcademyPadTop - padThickness * 0.5f, -0.36f),
                new Vector3(7.7f, padThickness, 6.4f), Frame);
            for (int side = -1; side <= 1; side += 2)
            {
                Panel(academy, new Vector3(side * 4.5f, 0.76f, 1.65f), new Vector3(0.31f, 1.65f, 0.35f), Alloy);
                Panel(academy, new Vector3(side * 4.5f, 1.64f, 1.65f), new Vector3(0.36f, 0.14f, 0.42f), Aqua, glow: 0.75f);
                Panel(academy, new Vector3(side * 3.65f, 0.085f, -0.62f), new Vector3(0.10f, 0.035f, 5.7f), Safety, glow: 0.42f);
            }
            Panel(academy, new Vector3(0, 2.26f, 2.8f), new Vector3(10.3f, 0.23f, 1.45f), Ceramic);
            Panel(academy, new Vector3(0, 1.78f, 3.25f), new Vector3(10.5f, 0.73f, 0.28f), Frame);
            AddFacilitySign(academy, new Vector3(0, 2.04f, 2.96f), "АКАДЕМИЯ ВКС", Aqua);
            academyDisplay = KernVisual.Create(academy, new Vector3(-1.1f, 0, -0.36f), TrainingKernLength);
            float hullBottom = float.PositiveInfinity;
            foreach (MeshRenderer renderer in academyDisplay.GetComponentsInChildren<MeshRenderer>())
                hullBottom = Mathf.Min(hullBottom, renderer.bounds.min.y);
            academyDisplay.position += Vector3.up * (academy.position.y + AcademyPadTop - hullBottom);
            AddEdenSite(academy, AcademyInstructorOffset, AcademyId, "Академия ВКС", "Тая · инструктор полётов",
                "Курс пилота Вооружённых космических сил. Учебный «Кадет» доступен бесплатно при каждом учебном вылете.",
                true, new Color32(68, 96, 143, 255));
            AddEdenRoad(outpost, new Vector2(-12.2f, -14.9f), new Vector2(-3.28f, -14.9f));
        }

        private void DrawAcademyBriefing(Rect area)
        {
            if (AcademyProgressBusy)
            {
                GUI.Label(new Rect(area.x, area.y, area.width, 35),
                    questProgressSyncFailed ? "Журнал недоступен. Перезайдите после восстановления связи." : "Синхронизация журнала…",
                    dialogueText);
                return;
            }

            if (!quests.VisitAcademy && !quests.AcademyEnrolled)
            {
                GUI.Label(new Rect(area.x, area.y, area.width, 48),
                    "Тая · инструктор: сначала завершите вводные поручения Миры и Льва. После этого я открою вам курс пилота.",
                    dialogueText);
                return;
            }

            if (quests.VisitAcademy)
            {
                if (DrawHudButton(new Rect(area.x, area.y, area.width, 35),
                    "Принять курс ВКС", primary: true))
                {
                    int previousProgress = quests.Progress;
                    quests.EnrollInAcademy();
                    SaveQuestProgress(previousProgress);
                    AddSystemLine("Тая · инструктор: Начнём с первого взлёта. Академия выделяет вам учебный «Кадет».");
                }
                return;
            }

            var action = new Rect(area.x, area.y, area.width, 35);
            if (quests.AcademyDebriefDue)
            {
                if (DrawHudButton(action, "Пройти итоговый разбор", primary: true))
                {
                    int previousProgress = quests.Progress;
                    quests.ConfirmAcademyDebrief();
                    SaveQuestProgress(previousProgress);
                    AddSystemLine("Тая · инструктор: Все пять уроков зачтены. Квалификация пилота оформлена. Сдайте учебный «Кадет» Рэю в космопорту.");
                }
                return;
            }

            if (quests.CadetReturnDue)
            {
                GUI.Label(action, quests.Instruction, dialogueText);
                return;
            }

            int passed = quests.LessonsPassed;
            if (passed < LessonNames.Length && DrawHudButton(action, "Начать: " + LessonNames[passed], primary: true))
                StartAcademyFlight(false, passed);
            if (quests.CadetReturned && DrawHudButton(action, "Свободный учебный вылет · 0 кр.", primary: true))
                StartAcademyFlight(true);

            if (passed == 0)
                return;

            float y = area.y + 42f;
            if (DrawHudButton(new Rect(area.x, y, 35, 35), "‹"))
                academyReplayLesson = (academyReplayLesson + passed - 1) % passed;
            if (DrawHudButton(new Rect(area.xMax - 35, y, 35, 35), "›"))
                academyReplayLesson = (academyReplayLesson + 1) % passed;
            if (DrawHudButton(new Rect(area.x + 40, y, area.width - 80, 35),
                "Повторить: " + LessonNames[academyReplayLesson]))
                StartAcademyFlight(false, academyReplayLesson);
        }

        private void StartAcademyFlight(bool free, int lesson = 0)
        {
            kernManualFlight = false;
            StartFlight(free, edenOpen?.Id == SpaceportId, lesson);
        }

        private void StartFlight(bool free, bool fromPort, int lesson = 0)
        {
            edenOpen = null;
            SetChatOpen(false);
            eskinOpen = false;
            lookFinger = movementFinger = -1;
            orbitLookButton = -1;
            mouseMoving = false;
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
            flightStage = free ? FlightStage.FreeFlight : (FlightStage)lesson;
            gateIndex = 0;
            throttle = shipSpeed = shipHeading = flightPitch = 0;
            inAcademyFlight = true;
            departureElapsed = 0f;
            departurePoint = fromPort ? SpaceportPad : academyDisplay.position;
            departureShip = KernVisual.Create(transform, departurePoint, kernManualFlight ? 6.7f : TrainingKernLength);
            if (!fromPort)
                academyDisplay.gameObject.SetActive(false);
            view.transform.position = departurePoint + new Vector3(6, 3.8f, -8);
            view.transform.LookAt(departurePoint + Vector3.up);
            AddSystemLine(kernManualFlight ? "Офлайн-полёт на «Керне»." : "Академия выделила учебный «Кадет».");
        }

        private void EnterTrainingOrbit()
        {
            ClearDepartureShip();
            BuildOrbit();
            ActivateTrainingOrbitView(false);
        }

        private void ClearDepartureShip()
        {
            if (departureShip != null)
            {
                Destroy(departureShip.gameObject);
                departureShip = null;
            }
            academyDisplay.gameObject.SetActive(true);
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
            meridianFreightTrip = null;
            freightDockedShip = null;
            CancelFlightAdjustment();
            CancelSpeedSelection();
            flightHudHidden = flightViewMenu = false;
            inAcademyFlight = false;
            kernManualFlight = false;
            SetChatOpen(false);
            eskinOpen = false;
            ClearDepartureShip();
            RestoreValleyAfterFlight();
            DestroyOrbit();
            HideOrbitSky();
            view.clearFlags = CameraClearFlags.Skybox;
            view.farClipPlane = ValleyViewDistance;
            nextWeatherUpdate = 0;
            UpdateColonyWeather();
            ArriveAtSpaceport();
            bool returnToInstructor = quests.AcademyDebriefDue && flightStage == FlightStage.FreeFlight;
            if (returnToInstructor)
            {
                walker.enabled = false;
                walker.transform.position = AcademySite + AcademyInstructorOffset + new Vector3(1.7f, .12f, 0);
                walker.enabled = true;
            }
            Follow(true);
            stationDocked = orbitalMapOpen = false;
            AddSystemLine(returnToInstructor ? "Вы вернулись в Академию ВКС. Подойдите к Тае для итогового разбора."
                : "Вы вернулись в космопорт Новой Эдем.");
        }

        private void CompleteFlightStage(FlightStage next)
        {
            CancelFlightAdjustment();
            int previousProgress = quests.Progress;
            quests.RecordAcademyLesson((int)next);
            SaveQuestProgress(previousProgress);
            AddSystemLine($"Академия ВКС · {LessonNames[(int)flightStage]} пройдено.");
            flightStage = next;
            if (next == FlightStage.Dock)
                BrakeTrainingShip();
            RefreshFlightTarget();
        }
    }
}
