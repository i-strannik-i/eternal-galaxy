using UnityEngine;

namespace EternalGalaxy
{
    public sealed partial class PlanetStart : MonoBehaviour
    {
        private static readonly Color Signal = new Color(1f, 0.71f, 0.26f);
        private static readonly Vector3 Arrival = new Vector3(0, 0, -13);
        private static readonly Vector3 Relay = new Vector3(0, 0, 14);
        private const float JoystickRadius = 75f;
        private static readonly Vector3 LookArm = new Vector3(0, 3.19f, -7.65f);
        private const float LookSensitivity = 0.21f;
        private const float MinGroundArmTilt = -18f;
        private const float MinGroundLookTilt = -93f;
        private const float MinCameraZoom = 0.42f;
        private const float MaxCameraZoom = 1.65f;

        private readonly CharacterCreator creator = new CharacterCreator();
        private Material surface;
        private Material sky;
        private Shader colonyShader;
        private const float ValleyViewDistance = 400f;
        private Texture2D groundTexture;
        private Texture2D concreteTexture;
        private ColonistAppearance preview;
        private ColonistAppearance appearance;
        private Transform previewAnchor;
        private bool previewFemale;
        private bool creating;
        private bool waitingForServer;
        private string rosterMessage;
        private Vector2 rosterScroll;
        private ArrivalServer.Character[] roster;
        private Camera view;
        private CharacterController walker;
        private readonly RaycastHit[] cameraHits = new RaycastHit[8];
        private Vector3 cameraPivot;
        private float cameraDistance;
        private float desiredCameraZoom = 1f;
        private float cameraZoom = 1f;
        private float cameraYaw;
        private float cameraTilt;
        private float walkHeading;
        private bool walkingInput;
        private int lookFinger = -1;
        private int movementFinger = -1;
        private int pinchFirstFinger = -1;
        private int pinchSecondFinger = -1;
        private float pinchDistance;
        private bool mouseMoving;
        private int groundLookButton = -1;
        private Vector2 lastGroundLookPoint;
        private Vector2 joystickPosition;
        private float fallSpeed;
        private const float WalkSpeed = 5.4f;
        private Vector3 movementVelocity;
        private float actorYaw = 180f;
        private float actorTurn;
        private GUIStyle label;
        private GUIStyle button;
        private GUIStyle frameRateStyle;
        private string frameRateText = "— FPS";
        private int frameRateFrames;
        private float frameRateSeconds;

        private void Awake()
        {
            Screen.orientation = ScreenOrientation.LandscapeLeft;
            Input.simulateMouseWithTouches = true;
            Application.targetFrameRate = 60;
            Rect layout = InterfaceArea(out float scale);
            UpdateHudPlacementBounds(layout, scale);
            mapPlacement.Load();
            eskinPlacement.Load();
            eskinInMotion = PlayerPrefs.GetInt(EskinMotionPreference, 1) != 0;
            chatPlacement.Load();
            colonyShader = Resources.Load<Shader>("Colony/ColonySurface");
            surface = new Material(colonyShader);
            groundTexture = Resources.Load<Texture2D>("Colony/Ground");
            concreteTexture = Resources.Load<Texture2D>("Colony/Concrete");
            sky = new Material(Resources.Load<Shader>("Colony/ColonySky"));
            sky.mainTexture = Resources.Load<Texture2D>("Colony/DaySky");
            PrepareCelestialSky();
            RenderSettings.skybox = sky;
            view = new GameObject("Survey camera").AddComponent<Camera>();
            view.cullingMask &= ~(1 << PortraitLayer);
            view.clearFlags = CameraClearFlags.Skybox;
            view.backgroundColor = new Color(0.49f, 0.68f, 0.74f);
            view.fieldOfView = 55f;
            view.farClipPlane = ValleyViewDistance;
            BuildDawnLight();
            BuildOutpost();
            previewAnchor = new GameObject("Character preview").transform;
            previewAnchor.position = Arrival + Vector3.up * 0.13f;
            view.transform.position = previewAnchor.position + new Vector3(-1.48f, 1.24f, -2.95f);
            view.transform.LookAt(previewAnchor.position + new Vector3(-1.48f, 0.94f, 0));
            RefreshPreview();
            if (ArrivalServer.Configured)
            {
                creator.SuggestName(ArrivalServer.Nickname);
                if (ArrivalServer.SignedIn)
                    LoadRoster();
                else
                    rosterMessage = "Войдите с главного экрана.";
            }
            else if (ArrivalServer.OfflineMode && creator.RestoreOfflinePilot())
            {
                LoadQuestProgress();
                Spawn();
            }
        }

        private void BuildOutpost()
        {
            var outpost = valleyOutpost = new GameObject("New Eden · Arrival Outpost").transform;
            BuildLandscape(outpost);
            BuildVisualDevelopmentPass(outpost);
            BuildArrivalRoad(outpost);
            BuildHabitat(outpost);
            BuildWorkshop(outpost);
            BuildRelay(outpost);
            BuildSettlement(outpost);
            BuildEdenDistricts(outpost);
            BuildAcademy(outpost);
            BuildSpaceport(outpost);
            BuildRiverside(outpost);
            AddColonyLamp(outpost.TransformPoint(new Vector3(-5.95f, 2.45f, -1.5f)), 6.7f);
            AddColonyLamp(outpost.TransformPoint(new Vector3(7.7f, 2.9f, 3.5f)), 7f);
            AddColonyLamp(outpost.TransformPoint(AcademySite + new Vector3(2f, 2.9f, -2.7f)), 7.5f);
            AddColonyLamp(outpost.TransformPoint(SpaceportSite + new Vector3(-5.4f, 3.24f, .45f)), 8f);
            Shader.SetGlobalVectorArray("_ColonyLamps", colonyLamps);
            PrepareGroundNavigation(outpost);
        }

        private void Spawn()
        {
            var actor = new GameObject("Arrival character");
            actor.transform.position = Arrival + Vector3.up * 0.15f;
            walker = actor.AddComponent<CharacterController>();
            walker.height = 1.8f;
            walker.radius = 0.31f;
            walker.center = Vector3.up * 0.9f;
            preview.Dispose();
            preview = null;
            Destroy(previewAnchor.gameObject);
            appearance = new ColonistAppearance(actor.transform, creator.Female, creator.Outfit, creator.Skin, colonyShader);
            appearance.Root.localRotation = Quaternion.Euler(0, 180f, 0);
            Follow(true);
            if (ArrivalServer.Configured)
                StartCoroutine(WatchServer());
            if (ArrivalServer.SignedIn && !string.IsNullOrEmpty(worldCharacterId))
                StartCoroutine(WatchWorkshopSchedule());
            BeginWorldChat();
            if (ArrivalServer.SignedIn && !string.IsNullOrEmpty(worldCharacterId))
                StartCoroutine(ReplicateArrivalWorld());
            StartCoroutine(RestoreKernSurfaceVisit());
        }

        private void Update()
        {
            SampleFrameRate(Time.unscaledDeltaTime);
            TickMeridianAutonomy();
            TickProducedCargo();
            DrawReplicatedWorld(Time.unscaledDeltaTime);
            if (planetMapOpen && (!CanOpenNewEdenMap || Input.GetKeyDown(KeyCode.Escape)))
                ClosePlanetMap();
            if (planetMapOpen)
                ReadPlanetMapInput();
            if (surveySceneOpen)
            {
                if (eskinOpen)
                    TickEskinSearch();
                return;
            }
            if (kernPanel)
                return;
            UpdateColonyWeather();
            if (kernRideTerrain != null)
                return;
            TickResidentsAndPortrait();
            if (walker == null)
            {
                creator.PollNickname();
                RefreshPreview();
                return;
            }

            TickChat();
            TickEskinSearch();
            if (hangarPreview)
                return;
            if (inAcademyFlight)
            {
                groundLookButton = -1;
                walkingInput = false;
                TickAcademyFlight(Time.deltaTime);
                return;
            }
            if (!eskinOpen && !meridianEgoOpen && !chatTyping && Input.GetKeyDown(KeyCode.E))
                Interact();
            if (eskinOpen || meridianEgoOpen || activeDialogue != null || edenOpen != null || edenMapOpen)
            {
                lookFinger = -1;
                movementFinger = -1;
                ResetPinch();
                mouseMoving = false;
                groundLookButton = -1;
                walkingInput = false;
                joystickPosition = Vector2.zero;
                movementVelocity = Vector3.zero;
                actorTurn = 0f;
                appearance.Animate(walker.transform.position.y, 0f, 0f, Time.deltaTime);
                return;
            }

            var input = chatTyping ? Vector2.zero : new Vector2(
                (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1 : 0)
                - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1 : 0),
                (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1 : 0)
                - (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1 : 0));
            input += ReadPointerMovement();
            input = Vector2.ClampMagnitude(input, 1);

            float dt = Time.deltaTime;
            Vector3 direction = GroundWalkDirection(input);
            float acceleration = input.sqrMagnitude > 0.001f ? 25f : 31f;
            movementVelocity = Vector3.MoveTowards(movementVelocity, direction * WalkSpeed, acceleration * dt);
            fallSpeed = walker.isGrounded ? -2 : fallSpeed - 19f * dt;
            Vector3 position = walker.transform.position;
            Vector3 destination = position + movementVelocity * dt;
            destination.x = Mathf.Clamp(destination.x, WalkMinX, Mathf.Min(WalkMaxX, WestBank(destination.z) - .65f));
            destination.z = Mathf.Clamp(destination.z, WalkMinZ, WalkMaxZ);
            walker.Move(destination - position + Vector3.up * (fallSpeed * dt));
            if (movementVelocity.sqrMagnitude > 0.04f)
            {
                float facing = Mathf.Atan2(-movementVelocity.x, -movementVelocity.z) * Mathf.Rad2Deg;
                actorYaw = Mathf.SmoothDampAngle(actorYaw, facing, ref actorTurn, 0.135f, 720f, dt);
            }
            else
                actorTurn = 0f;
            appearance.Root.rotation = Quaternion.Euler(0, actorYaw, 0);

            Vector3 travel = walker.transform.position - position;
            travel.y = 0f;
            if (travel.sqrMagnitude > 0.000001f && lookFinger < 0 && pinchFirstFinger < 0 &&
                (groundLookButton < 0 || !Input.GetMouseButton(groundLookButton)))
                FollowGroundHeading(dt);
            float distance = travel.magnitude;
            float speed = dt > 0f ? distance / (dt * WalkSpeed) : 0f;
            appearance.Animate(walker.transform.position.y, speed, distance, dt, turn: actorTurn);
        }

        private Vector3 GroundWalkDirection(Vector2 input)
        {
            // Hold the movement basis while steering the camera behind the pilot.
            if (!walkingInput)
                walkHeading = cameraYaw;
            walkingInput = input.sqrMagnitude > .0001f;
            float heading = Application.isMobilePlatform ? cameraYaw : walkHeading;
            return Quaternion.Euler(0, heading, 0) * new Vector3(input.x, 0, input.y);
        }

        private void FollowGroundHeading(float dt)
        {
            float blend = 1f - Mathf.Exp(-5f * dt);
            cameraYaw = Mathf.LerpAngle(cameraYaw, actorYaw + 180f, blend);
        }

        private Vector2 ReadPointerMovement()
        {
            Rect area = InterfaceArea(out float scale);
            var movement = Vector2.zero;
            joystickPosition = Vector2.zero;
            if (Input.touchCount > 0)
            {
                groundLookButton = -1;
                mouseMoving = false;
                if (pinchFirstFinger >= 0)
                {
                    UpdatePinch();
                    return Vector2.zero;
                }
                if (TryStartPinch(area, scale))
                    return Vector2.zero;
                bool movementSeen = false;
                for (int i = 0; i < Input.touchCount; i++)
                {
                    Touch touch = Input.GetTouch(i);
                    Vector2 point = InterfacePoint(touch.position, area, scale);
                    TrackGroundTouch(touch, point, scale);
                    if (touch.fingerId == movementFinger && IsActiveTouch(touch))
                    {
                        movementSeen = true;
                        movement = ReadJoystick(point, forwardOnly: true);
                    }
                }
                if (!movementSeen)
                    movementFinger = -1;
                return movement;
            }

            lookFinger = -1;
            movementFinger = -1;
            ResetPinch();
            Vector2 pointer = Input.mousePosition;
            Vector2 pointUnderMouse = InterfacePoint(pointer, area, scale);
            float wheel = Input.mouseScrollDelta.y;
            if (wheel != 0f && !chatTyping && CanStartLook(pointUnderMouse))
                ApplyCameraZoom(Mathf.Pow(0.86f, wheel));
            if (Input.GetMouseButtonDown(0))
                mouseMoving = CanStartMovement(pointUnderMouse);
            if (!Input.GetMouseButton(0))
                mouseMoving = false;
            return mouseMoving ? ReadJoystick(pointUnderMouse) : Vector2.zero;
        }

        private void TrackGroundTouch(Touch touch, Vector2 point, float scale)
        {
            if (touch.phase == TouchPhase.Began)
            {
                if (movementFinger < 0 && CanStartMovement(point))
                    movementFinger = touch.fingerId;
                else if (lookFinger < 0 && CanStartLook(point))
                    lookFinger = touch.fingerId;
            }
            if (touch.fingerId != lookFinger)
                return;
            if (touch.phase is TouchPhase.Moved or TouchPhase.Ended)
                RotateView(touch.deltaPosition / scale);
            if (!IsActiveTouch(touch))
                lookFinger = -1;
        }

        private bool TrackGroundMouse(EventType phase, int button, Vector2 position)
        {
            if (phase == EventType.MouseDown && button is 0 or 1)
            {
                if (!CanStartLook(position))
                    return false;
                groundLookButton = button;
                lastGroundLookPoint = position;
                return true;
            }
            if (button != groundLookButton || phase is not (EventType.MouseDrag or EventType.MouseUp))
                return false;
            Vector2 delta = position - lastGroundLookPoint;
            RotateView(new Vector2(delta.x, -delta.y));
            lastGroundLookPoint = position;
            if (phase == EventType.MouseUp)
                groundLookButton = -1;
            return true;
        }

        private bool TryStartPinch(Rect area, float scale, bool orbitCamera = false)
        {
            Touch first = default;
            bool foundFirst = false;
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch touch = Input.GetTouch(i);
                Vector2 point = InterfacePoint(touch.position, area, scale);
                bool available = (touch.fingerId == lookFinger && IsActiveTouch(touch))
                    || (touch.phase == TouchPhase.Began && (orbitCamera ? CanStartOrbitLook(point) : CanStartLook(point)));
                if (!available)
                    continue;
                if (!foundFirst)
                {
                    first = touch;
                    foundFirst = true;
                    continue;
                }
                pinchFirstFinger = first.fingerId;
                pinchSecondFinger = touch.fingerId;
                pinchDistance = Vector2.Distance(first.position, touch.position);
                lookFinger = -1;
                movementFinger = -1;
                return true;
            }
            return false;
        }

        private void UpdatePinch(bool orbitCamera = false)
        {
            Vector2 first = default;
            Vector2 second = default;
            int active = 0;
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch touch = Input.GetTouch(i);
                if (!IsActiveTouch(touch))
                    continue;
                if (touch.fingerId == pinchFirstFinger)
                {
                    first = touch.position;
                    active++;
                }
                else if (touch.fingerId == pinchSecondFinger)
                {
                    second = touch.position;
                    active++;
                }
            }
            if (active == 2)
                ApplyPinchDistance(Vector2.Distance(first, second), orbitCamera);
            else
                ResetPinch();
        }

        private void ApplyPinchDistance(float distance, bool orbitCamera)
        {
            if (distance > 4f && pinchDistance > 4f)
            {
                if (orbitCamera)
                    ZoomOrbitCamera(pinchDistance / distance);
                else
                    ApplyCameraZoom(pinchDistance / distance);
            }
            pinchDistance = distance;
        }

        private static bool IsActiveTouch(Touch touch) => touch.phase is not (TouchPhase.Ended or TouchPhase.Canceled);

        private void ResetPinch()
        {
            pinchFirstFinger = -1;
            pinchSecondFinger = -1;
            pinchDistance = 0;
        }

        private void ApplyCameraZoom(float factor) =>
            desiredCameraZoom = Mathf.Clamp(desiredCameraZoom * factor, MinCameraZoom, MaxCameraZoom);

        private bool CanStartLook(Vector2 point) => !PlanetMapCaptures(point) &&
            !OnJoystick(point)
            && (!CanOpenNewEdenMap || !HudLocationArea.Contains(point))
            && !eskinPlacement.Area.Contains(point)
            && !eskinOpen
            && !ChatHitArea.Contains(point)
            && (!InteractionAboveChat.Contains(point) || GroundInteractionAction() == null);

        private bool CanStartMovement(Vector2 point) => !PlanetMapCaptures(point) && OnJoystick(point) && !eskinPlacement.Area.Contains(point)
            && !ChatHitArea.Contains(point) && !eskinOpen;

        private void RotateView(Vector2 delta)
        {
            float turn = delta.x * LookSensitivity;
            cameraYaw = Mathf.Repeat(cameraYaw + turn, 360f);
            walkHeading += turn;
            actorYaw = Mathf.Repeat(actorYaw + turn, 360f);
            movementVelocity = Quaternion.Euler(0, turn, 0) * movementVelocity;
            cameraTilt = Mathf.Clamp(cameraTilt - delta.y * LookSensitivity, MinGroundLookTilt, 35f);
        }

        private static Vector2 InterfacePoint(Vector2 screen, Rect area, float scale) =>
            new Vector2((screen.x - area.x) / scale,
                (Screen.height - screen.y - area.y) / scale);

        private static Vector2 JoystickCenter
        {
            get
            {
                Rect layout = InterfaceArea(out float scale);
                Rect safe = HudDragBounds(Screen.safeArea, Screen.height, layout, scale);
                return safe.max - Vector2.one * (JoystickRadius + 10f);
            }
        }

        private static bool OnJoystick(Vector2 point) =>
            (point - JoystickCenter).sqrMagnitude <= JoystickRadius * JoystickRadius;

        private Vector2 ReadJoystick(Vector2 point, bool forwardOnly = false)
        {
            const float maxTravel = 43f;
            const float deadZone = 7f;
            Vector2 delta = point - JoystickCenter;
            if (forwardOnly)
                delta = new Vector2(0f, Mathf.Min(0f, delta.y));
            joystickPosition = Vector2.ClampMagnitude(delta, maxTravel);
            float strength = Mathf.InverseLerp(deadZone, maxTravel, delta.magnitude);
            Vector2 direction = delta.normalized;
            return new Vector2(direction.x, -direction.y) * strength;
        }

        private void LateUpdate()
        {
            if (kernRideTerrain != null)
            {
                TickKernOverflight(Time.unscaledDeltaTime);
                return;
            }
            if (hangarPreview)
                return;
            if (inAcademyFlight)
                FollowTrainingShip(Time.deltaTime);
            else if (walker != null)
            {
                Follow(false);
                UpdateGroundRoute();
            }
            UpdateFacilitySigns();
            DrawRain();
        }

        private void Follow(bool instant)
        {
            Vector3 pivot = walker.transform.position + Vector3.up * 1.46f;
            float blend = 1 - Mathf.Exp(-8f * Time.deltaTime);
            cameraPivot = instant ? pivot : Vector3.Lerp(cameraPivot, pivot, blend);
            cameraZoom = instant ? desiredCameraZoom : Mathf.Lerp(cameraZoom, desiredCameraZoom, 1 - Mathf.Exp(-13f * Time.deltaTime));
            Quaternion yaw = Quaternion.Euler(0, cameraYaw, 0);
            // Looking farther up tilts the lens while the camera arm stays above the ground.
            float armTilt = Mathf.Max(cameraTilt, MinGroundArmTilt);
            Vector3 arm = yaw * Quaternion.Euler(armTilt, 0, 0) * LookArm;
            Vector3 back = arm.normalized;
            float limit = arm.magnitude * cameraZoom;
            int hitCount = Physics.SphereCastNonAlloc(cameraPivot, 0.25f, back, cameraHits, limit,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit hit = cameraHits[i];
                if (hit.collider != walker)
                    limit = Mathf.Min(limit, Mathf.Max(0.12f, hit.distance - 0.08f));
            }
            cameraDistance = instant || limit < cameraDistance ? limit : Mathf.Lerp(cameraDistance, limit, blend);
            view.transform.position = cameraPivot + back * cameraDistance;
            Vector3 target = cameraPivot + yaw * Vector3.forward * (4.5f * cameraDistance / arm.magnitude);
            Quaternion extraPitch = Quaternion.AngleAxis(cameraTilt - armTilt, yaw * Vector3.right);
            view.transform.rotation = Quaternion.LookRotation(extraPitch * (target - view.transform.position));
        }

        private void OnGUI()
        {
            if (kernPanel)
            {
                EnsureSettlementHudStyles();
                Matrix4x4 oldMatrix = GUI.matrix;
                int depth = GUI.depth;
                Rect safe = InterfaceArea(out float panelScale);
                GUI.matrix = Matrix4x4.TRS(new Vector3(safe.x, safe.y), Quaternion.identity, new Vector3(panelScale, panelScale, 1));
                GUI.depth = -20;
                DrawKernPanel();
                GUI.depth = depth;
                GUI.matrix = oldMatrix;
                return;
            }
            if (surveySceneOpen)
            {
                if ((activeSystemSurvey != null || activePlanetSurvey != null) && (eskinOpen || meridianEgoOpen))
                {
                    Rect overlayArea = InterfaceArea(out float overlayScale);
                    Matrix4x4 oldMatrix = GUI.matrix;
                    int oldDepth = GUI.depth;
                    GUI.matrix = Matrix4x4.TRS(new Vector3(overlayArea.x, overlayArea.y), Quaternion.identity,
                        new Vector3(overlayScale, overlayScale, 1));
                    GUI.depth = -20;
                    DrawSettlementHud(overlayArea, overlayScale);
                    GUI.depth = oldDepth;
                    GUI.matrix = oldMatrix;
                }
                return;
            }
            if (flightCapturePending)
                return;
            label ??= new GUIStyle(GUI.skin.box) { fontSize = 21, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            button ??= new GUIStyle(GUI.skin.button) { fontSize = 22 };
            Rect area = InterfaceArea(out float scale);
            UpdateHudPlacementBounds(area, scale);
            Matrix4x4 previous = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(new Vector3(area.x, area.y, 0), Quaternion.identity,
                new Vector3(scale, scale, 1));

            Event pointer = Event.current;
            bool cameraAvailable = kernRideTerrain != null || inAcademyFlight && walker != null &&
                departureShip == null && !stationDocked && !orbitalMapOpen && !chatOpen && !eskinOpen && !meridianEgoOpen;
            if (cameraAvailable && Input.touchCount == 0)
            {
                if (TrackOrbitMouse(pointer.type, pointer.button, pointer.mousePosition))
                {
                    spaceSelectionPress = null;
                    pointer.Use();
                }
            }
            else
                orbitLookButton = -1;

            if (kernRideTerrain != null)
                DrawKernOverflight();
            else if (walker == null)
                DrawCharacterEntry();
            else
                DrawSettlementHud(area, scale);

            if (planetMapOpen && CanOpenNewEdenMap)
                DrawPlanetMap();
            DrawSpeedSelector();
            if (Event.current.type == EventType.Repaint && !(inAcademyFlight && flightHudHidden))
                DrawFrameRate(HudDragBounds(Screen.safeArea, Screen.height, area, scale));
            GUI.matrix = previous;
        }

        private void SampleFrameRate(float elapsed)
        {
            frameRateFrames++;
            frameRateSeconds += elapsed;
            if (frameRateSeconds < 0.5f)
                return;
            frameRateText = $"{Mathf.RoundToInt(frameRateFrames / frameRateSeconds)} FPS";
            frameRateFrames = 0;
            frameRateSeconds = 0;
        }

        private void DrawFrameRate(Rect safe)
        {
            if (frameRateStyle == null)
            {
                frameRateStyle = HudStyle(14, FontStyle.Bold, new Color32(222, 234, 237, 255));
                frameRateStyle.alignment = TextAnchor.MiddleCenter;
                frameRateStyle.wordWrap = false;
            }
            var area = new Rect(safe.center.x - 46f, safe.yMin, 92f, 23f);
            GUI.Label(area, frameRateText, frameRateStyle);
        }

        private void LoadRoster()
        {
            waitingForServer = true;
            rosterMessage = "Загружаем персонажей…";
            StartCoroutine(ArrivalServer.List(characters =>
            {
                waitingForServer = false;
                roster = characters;
                creating = characters.Length == 0;
                rosterMessage = null;
            }, ShowServerError));
        }

        private void ShowServerError(string message)
        {
            waitingForServer = false;
            rosterMessage = message;
        }

        private bool switchingCharacterEntry;

        private void DrawCharacterEntry()
        {
            if (switchingCharacterEntry)
                return;
            if (!ArrivalServer.Configured)
            {
                if (creator.Draw())
                {
                    if (ArrivalServer.OfflineMode)
                    {
                        creator.SaveOfflinePilot();
                        LoadQuestProgress();
                    }
                    Spawn();
                }
                else if (ArrivalServer.OfflineMode && !creator.EditingName &&
                    GUI.Button(new Rect(688, 313, 267, 41), "К подключению", button))
                {
                    switchingCharacterEntry = true;
                    ArrivalTitle.ReturnToServerEntry();
                }
                return;
            }

            if (creating && ArrivalServer.SignedIn)
            {
                bool wasEnabled = GUI.enabled;
                GUI.enabled = wasEnabled && !waitingForServer;
                if (creator.Draw())
                    CreateServerPilot();
                GUI.enabled = wasEnabled;
                if (!string.IsNullOrEmpty(rosterMessage))
                    GUI.Box(new Rect(520, 315, 448, 49), rosterMessage, label);
                if (!waitingForServer && !creator.EditingName &&
                    GUI.Button(new Rect(688, 266, 267, 41), "К списку персонажей", button))
                    creating = false;
                return;
            }

            GUI.Box(new Rect(20, 42, 460, 427), "", label);
            GUI.Label(new Rect(46, 60, 410, 42), "Ваши персонажи", label);
            if (roster != null && ArrivalServer.SignedIn)
            {
                rosterScroll = GUI.BeginScrollView(new Rect(46, 117, 409, 224), rosterScroll,
                    new Rect(0, 0, 389, Mathf.Max(224, roster.Length * 53)));
                for (int i = 0; i < roster.Length; i++)
                {
                    if (GUI.Button(new Rect(0, i * 53, 378, 46), roster[i].name, button))
                        EnterCharacter(roster[i]);
                }
                GUI.EndScrollView();
                if (GUI.Button(new Rect(46, 356, 409, 51), "Создать персонажа", button))
                    creating = true;
            }
            else
            {
                GUI.Box(new Rect(46, 126, 409, 62), rosterMessage ?? "", label);
                if (!waitingForServer && ArrivalServer.SignedIn &&
                    GUI.Button(new Rect(46, 210, 409, 51), "Повторить", button))
                    LoadRoster();
                if (!waitingForServer && GUI.Button(new Rect(46, 280, 409, 51), "На главный экран", button))
                    UnityEngine.SceneManagement.SceneManager.LoadSceneAsync("ArrivalTitle");
            }
            if (GUI.Button(new Rect(46, 415, 409, 39), "Играть без сервера", button))
            {
                switchingCharacterEntry = true;
                ArrivalTitle.SetLaunchMode(offline: true);
                UnityEngine.SceneManagement.SceneManager.LoadSceneAsync("PlanetStart");
            }
        }

        private void CreateServerPilot()
        {
            waitingForServer = true;
            rosterMessage = "Сохраняем персонажа…";
            StartCoroutine(ArrivalServer.Save(creator.Draft(), EnterCharacter, ShowServerError));
        }

        private void EnterCharacter(ArrivalServer.Character character)
        {
            waitingForServer = false;
            if (character == null || character.spawnPoint != "new-eden-arrivals")
            {
                rosterMessage = "Сервер не подтвердил точку высадки.";
                return;
            }
            creator.Apply(character);
            worldCharacterId = character.id;
            LoadQuestProgress();
            Spawn();
        }

        private static Rect InterfaceArea(out float scale)
        {
            Rect safe = Screen.safeArea;
            scale = Mathf.Min(safe.width / 1000, safe.height / 480);
            return new Rect(safe.center.x - 500 * scale, Screen.height - safe.center.y - 240 * scale,
                1000 * scale, 480 * scale);
        }

        private GameObject Part(Transform parent, PrimitiveType shape, Vector3 position, Vector3 size,
            Color color, bool solid = true, Texture2D texture = null, float tiling = 0f,
            float gloss = 0.06f, float glow = 0f)
        {
            GameObject part = GameObject.CreatePrimitive(shape);
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = size;
            ApplySurface(part.GetComponent<Renderer>(), color, texture, tiling, gloss, glow);
            if (!solid)
                part.GetComponent<Collider>().enabled = false;
            return part;
        }

        private void ApplySurface(Renderer renderer, Color color, Texture2D texture = null, float tiling = 0f,
            float gloss = 0.06f, float glow = 0f, bool vertexTint = false)
        {
            var properties = new MaterialPropertyBlock();
            properties.SetColor("_Color", color);
            if (texture != null)
            {
                properties.SetTexture("_MainTex", texture);
                properties.SetFloat("_WorldTile", tiling);
            }
            properties.SetFloat("_Gloss", gloss);
            properties.SetFloat("_Glow", glow);
            properties.SetFloat("_VertexTint", vertexTint ? 1f : 0f);
            renderer.sharedMaterial = surface;
            renderer.SetPropertyBlock(properties);
        }

        private void RefreshPreview()
        {
            if (preview == null || previewFemale != creator.Female)
            {
                preview?.Dispose();
                previewFemale = creator.Female;
                preview = new ColonistAppearance(previewAnchor, previewFemale, creator.Outfit, creator.Skin, colonyShader);
            }
            preview.SetColors(creator.Outfit, creator.Skin);
            preview.Root.localRotation = Quaternion.Euler(0, creator.Angle, 0);
            preview.Animate(previewAnchor.position.y, 0f, 0f, Time.deltaTime);
        }

        private void OnDestroy()
        {
            ClearReplicatedWorld();
            kernRideTerrain?.Dispose();
            kernSafetyField?.Dispose();
            if (woodlandMaterial != null)
                Destroy(woodlandMaterial);
            preview?.Dispose();
            appearance?.Dispose();
            DisposeResidents();
            DisposePortrait();
            DisposeGroundNavigation();
            Destroy(eskinRoundPortrait);
            Destroy(eskinRoundBlinkPortrait);
            DisposeColonyWeather();
            DestroyOrbit();
            RestoreDawnQuality();
            if (RenderSettings.skybox == sky)
                RenderSettings.skybox = null;
            foreach (Mesh mesh in landscapeMeshes)
                Destroy(mesh);
            Destroy(sky);
            Destroy(orbitSky);
            Destroy(riverMaterial);
            Destroy(gardenGlass);
            Destroy(colonyMapTerrain);
            Destroy(navigatorArrow);
            Destroy(surface);
        }
    }
}
