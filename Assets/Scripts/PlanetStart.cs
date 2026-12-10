using UnityEngine;

namespace EternalGalaxy
{
    public sealed partial class PlanetStart : MonoBehaviour
    {
        private static readonly Color Signal = new Color(1f, 0.71f, 0.26f);
        private static readonly Vector3 Arrival = new Vector3(0, 0, -13);
        private static readonly Vector3 Relay = new Vector3(0, 0, 14);
        private static readonly Vector2 JoystickCenter = new Vector2(886, 375);
        private static readonly Vector2 VerticalJoystickCenter = new Vector2(114, 375);
        private const float VerticalJoystickRadius = 75f;
        private const float VerticalSpeed = 4.5f;
        private const float JoystickRadius = 75f;
        private static readonly Vector3 LookArm = new Vector3(0, 3.19f, -7.65f);
        private const float LookSensitivity = 0.21f;
        private const float MinCameraZoom = 0.42f;
        private const float MaxCameraZoom = 1.65f;

        private readonly CharacterCreator creator = new CharacterCreator();
        private Material surface;
        private Material sky;
        private Shader colonyShader;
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
        private NewEdenWildlife wildlife;
        private readonly RaycastHit[] cameraHits = new RaycastHit[8];
        private Vector3 cameraPivot;
        private float cameraDistance;
        private float desiredCameraZoom = 1f;
        private float cameraZoom = 1f;
        private float cameraYaw;
        private float cameraTilt;
        private int lookFinger = -1;
        private int movementFinger = -1;
        private int verticalFinger = -1;
        private Vector2 verticalJoystickPosition;
        private float verticalInput;
        private int pinchFirstFinger = -1;
        private int pinchSecondFinger = -1;
        private float pinchDistance;
        private bool mouseLooking;
        private bool mouseMoving;
        private Vector2 joystickPosition;
        private Vector2 lastLookPointer;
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
            Input.simulateMouseWithTouches = false;
            Application.targetFrameRate = 60;
            Rect layout = InterfaceArea(out float scale);
            UpdateHudPlacementBounds(layout, scale);
            compassPlacement.Load();
            mapPlacement.Load();
            eskinPlacement.Load();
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
            view.farClipPlane = 260f;
            BuildDawnLight();
            BuildOutpost();
            previewAnchor = new GameObject("Character preview").transform;
            previewAnchor.position = Arrival + Vector3.up * 0.13f;
            view.transform.position = previewAnchor.position + new Vector3(-1.48f, 1.24f, -2.95f);
            view.transform.LookAt(previewAnchor.position + new Vector3(-1.48f, 0.94f, 0));
            RefreshPreview();

            // Offline entry is a direct "play now" route: create the default colonist
            // immediately so the player is not left looking at an empty landscape.
            // Spawn also switches the camera to the character and enables the world HUD
            // with its on-screen mobile controls.
            if (ArrivalServer.OfflineMode)
            {
                Debug.Log("[New Eden] Offline entry: spawning the default colonist and enabling world controls.");
                Spawn();
                return;
            }

            if (ArrivalServer.Configured)
            {
                creator.SuggestName(ArrivalServer.Nickname);
                if (ArrivalServer.SignedIn)
                    LoadRoster();
                else
                    rosterMessage = "Войдите с главного экрана.";
            }
        }

        private void BuildOutpost()
        {
            var outpost = new GameObject("New Eden · Arrival Outpost").transform;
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
            PrepareGroundNavigation(outpost);
            BuildWildlife(outpost);
        }

        private void BuildWildlife(Transform outpost)
        {
            var habitat = new GameObject("New Eden · native fauna").transform;
            habitat.SetParent(outpost, false);
            wildlife = habitat.gameObject.AddComponent<NewEdenWildlife>();
            wildlife.Initialize(SampleLandscapeSurface,
                new NewEdenWildlife.SpawnPoint(NewEdenWildlife.Species.LeafTail,
                    new Vector3(-43f, SampleLandscapeSurface(-43f, 8f), 8f), 7f),
                new NewEdenWildlife.SpawnPoint(NewEdenWildlife.Species.LeafTail,
                    new Vector3(-55f, SampleLandscapeSurface(-55f, 42f), 42f), 8f),
                new NewEdenWildlife.SpawnPoint(NewEdenWildlife.Species.LeafTail,
                    new Vector3(-35f, SampleLandscapeSurface(-35f, 66f), 66f), 6f),
                new NewEdenWildlife.SpawnPoint(NewEdenWildlife.Species.ValleyStag,
                    new Vector3(24f, SampleLandscapeSurface(24f, 65f), 65f), 9f),
                new NewEdenWildlife.SpawnPoint(NewEdenWildlife.Species.ValleyStag,
                    new Vector3(31f, SampleLandscapeSurface(31f, 71f), 71f), 8f),
                new NewEdenWildlife.SpawnPoint(NewEdenWildlife.Species.RiverOtter,
                    new Vector3(RiverCenter(-20f) - 6f, SampleLandscapeSurface(RiverCenter(-20f) - 6f, -20f), -20f), 4f),
                new NewEdenWildlife.SpawnPoint(NewEdenWildlife.Species.RiverOtter,
                    new Vector3(RiverCenter(20f) + 6f, SampleLandscapeSurface(RiverCenter(20f) + 6f, 20f), 20f), 4f),
                new NewEdenWildlife.SpawnPoint(NewEdenWildlife.Species.Glasswing,
                    new Vector3(-17f, SampleLandscapeSurface(-17f, 41f) + 0.72f, 41f), 5f),
                new NewEdenWildlife.SpawnPoint(NewEdenWildlife.Species.Glasswing,
                    new Vector3(-7f, SampleLandscapeSurface(-7f, 54f) + 0.72f, 54f), 4f),
                new NewEdenWildlife.SpawnPoint(NewEdenWildlife.Species.Glasswing,
                    new Vector3(12f, SampleLandscapeSurface(12f, 47f) + 0.72f, 47f), 5f));
        }

        private void Spawn()
        {
            var actor = new GameObject("Arrival character");
            actor.transform.position = Arrival + Vector3.up * 0.15f;
            walker = actor.AddComponent<CharacterController>();
            walker.height = 1.8f;
            walker.radius = 0.31f;
            walker.center = Vector3.up * 0.9f;
            wildlife?.SetPlayer(walker.transform);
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
        }

        private void Update()
        {
            SampleFrameRate(Time.unscaledDeltaTime);
            UpdateColonyWeather();
            TickResidentsAndPortrait();
            if (walker == null)
            {
                creator.PollNickname();
                RefreshPreview();
                return;
            }

            TickChat();
            if (inAcademyFlight)
            {
                TickAcademyFlight(Time.deltaTime);
                return;
            }
            if (!chatTyping && Input.GetKeyDown(KeyCode.E))
                Interact();
            if (activeDialogue != null || edenOpen != null || edenMapOpen)
            {
                lookFinger = -1;
                movementFinger = -1;
                ResetPinch();
                mouseLooking = false;
                mouseMoving = false;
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
            Vector3 direction = Quaternion.Euler(0, cameraYaw, 0) * new Vector3(input.x, 0, input.y);
            float acceleration = input.sqrMagnitude > 0.001f ? 25f : 31f;
            movementVelocity = Vector3.MoveTowards(movementVelocity, direction * WalkSpeed, acceleration * dt);
            if (Mathf.Abs(verticalInput) > 0.05f) fallSpeed = 0f;
            else fallSpeed = walker.isGrounded ? -2 : fallSpeed - 19f * dt;
            Vector3 position = walker.transform.position;
            Vector3 destination = position + movementVelocity * dt;
            destination.x = Mathf.Clamp(destination.x, WalkMinX, WalkMaxX);
            destination.z = Mathf.Clamp(destination.z, WalkMinZ, WalkMaxZ);
            walker.Move(destination - position + Vector3.up * ((fallSpeed + verticalInput * VerticalSpeed) * dt));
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
            float distance = travel.magnitude;
            float speed = dt > 0f ? distance / (dt * WalkSpeed) : 0f;
            appearance.Animate(walker.transform.position.y, speed, distance, dt, turn: actorTurn);
        }

        private Vector2 ReadPointerMovement()
        {
            Rect area = InterfaceArea(out float scale);
            var movement = Vector2.zero;
            joystickPosition = Vector2.zero;
            verticalJoystickPosition = Vector2.zero;
            verticalInput = 0f;
            if (Input.touchCount > 0)
            {
                mouseLooking = false;
                mouseMoving = false;
                if (pinchFirstFinger >= 0)
                {
                    UpdatePinch();
                    return Vector2.zero;
                }
                if (TryStartPinch(area, scale))
                    return Vector2.zero;
                bool movementSeen = false;
                bool verticalSeen = false;
                for (int i = 0; i < Input.touchCount; i++)
                {
                    Touch touch = Input.GetTouch(i);
                    Vector2 point = InterfacePoint(touch.position, area, scale);
                    if (touch.phase == TouchPhase.Began)
                    {
                        if (movementFinger == -1 && CanStartMovement(point)) movementFinger = touch.fingerId;
                        else if (verticalFinger == -1 && CanStartVerticalMovement(point)) verticalFinger = touch.fingerId;
                        else if (lookFinger == -1 && CanStartLook(point)) lookFinger = touch.fingerId;
                    }
                    if (touch.fingerId == lookFinger)
                    {
                        if (touch.phase is TouchPhase.Ended or TouchPhase.Canceled)
                            lookFinger = -1;
                        else if (touch.phase == TouchPhase.Moved)
                            RotateView(touch.deltaPosition / scale);
                    }
                    else if (touch.fingerId == movementFinger && touch.phase is not (TouchPhase.Ended or TouchPhase.Canceled))
                    {
                        movementSeen = true;
                        movement = ReadJoystick(point);
                    }
                    else if (touch.fingerId == verticalFinger && touch.phase is not (TouchPhase.Ended or TouchPhase.Canceled))
                    {
                        verticalSeen = true;
                        verticalInput = ReadVerticalJoystick(point);
                    }
                }
                if (!movementSeen) movementFinger = -1;
                if (!verticalSeen) verticalFinger = -1;
                return movement;
            }

            lookFinger = -1;
            movementFinger = -1;
            verticalFinger = -1;
            ResetPinch();
            Vector2 pointer = Input.mousePosition;
            Vector2 pointUnderMouse = InterfacePoint(pointer, area, scale);
            float wheel = Input.mouseScrollDelta.y;
            if (wheel != 0f && !chatTyping && CanStartLook(pointUnderMouse))
                ApplyCameraZoom(Mathf.Pow(0.86f, wheel));
            bool mobile = Application.isMobilePlatform;
            int lookButton = mobile ? 0 : 1;
            if (Input.GetMouseButtonDown(0))
                mouseMoving = CanStartMovement(pointUnderMouse);
            if (!Input.GetMouseButton(0))
                mouseMoving = false;
            if (Input.GetMouseButtonDown(lookButton))
            {
                mouseLooking = !mobile || CanStartLook(pointUnderMouse);
                lastLookPointer = pointer;
            }
            if (!Input.GetMouseButton(lookButton))
                mouseLooking = false;
            if (mouseLooking)
            {
                RotateView((pointer - lastLookPointer) / scale);
                lastLookPointer = pointer;
            }
            return mouseMoving ? ReadJoystick(pointUnderMouse) : Vector2.zero;
        }

        private bool TryStartPinch(Rect area, float scale, bool orbitCamera = false)
        {
            Touch first = default;
            bool foundFirst = false;
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch touch = Input.GetTouch(i);
                Vector2 point = InterfacePoint(touch.position, area, scale);
                bool available = IsActiveTouch(touch) && (orbitCamera ? CanStartOrbitLook(point) : CanStartPinch(point));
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
                verticalFinger = -1;
                verticalInput = 0f;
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

        private bool CanStartLook(Vector2 point) =>
            !OnJoystick(point) && !OnVerticalJoystick(point)
            && !eskinPlacement.Area.Contains(point)
            && (!eskinOpen || !EskinHitArea().Contains(point))
            && (!chatOpen || !ChatHitArea.Contains(point))
            && !compassPlacement.Area.Contains(point)
            && (!InteractionButton.Contains(point) || (NearestSite(false, InteractionRange) == null && NearestEdenService() == null));

        // Pinch zoom is restricted to the free screen area; both virtual joystick zones are excluded.
        // Interactive HUD panels also remain excluded so zoom cannot steal their input.
        private bool CanStartPinch(Vector2 point) =>
            !OnJoystick(point) && !OnVerticalJoystick(point)
            && !eskinPlacement.Area.Contains(point)
            && (!eskinOpen || !EskinHitArea().Contains(point))
            && (!chatOpen || !ChatHitArea.Contains(point))
            && !compassPlacement.Area.Contains(point)
            && (!InteractionButton.Contains(point) || (NearestSite(false, InteractionRange) == null && NearestEdenService() == null));


        private bool CanStartMovement(Vector2 point) => OnJoystick(point) && !eskinPlacement.Area.Contains(point)
            && (!chatOpen || !ChatHitArea.Contains(point)) && (!eskinOpen || !EskinHitArea().Contains(point))
            && !compassPlacement.Area.Contains(point);

        private bool CanStartVerticalMovement(Vector2 point) => OnVerticalJoystick(point)
            && !eskinPlacement.Area.Contains(point) && (!chatOpen || !ChatHitArea.Contains(point))
            && (!eskinOpen || !EskinHitArea().Contains(point)) && !compassPlacement.Area.Contains(point);

        private static bool OnVerticalJoystick(Vector2 point) =>
            (point - VerticalJoystickCenter).sqrMagnitude <= VerticalJoystickRadius * VerticalJoystickRadius;

        private float ReadVerticalJoystick(Vector2 point)
        {
            const float maxTravel = 43f;
            const float deadZone = 7f;
            // IMGUI Y grows downward, so dragging toward the top must ascend.
            float delta = Mathf.Clamp(point.y - VerticalJoystickCenter.y, -maxTravel, maxTravel);
            verticalJoystickPosition = new Vector2(0f, delta);
            float strength = Mathf.InverseLerp(deadZone, maxTravel, Mathf.Abs(delta));
            return Mathf.Abs(delta) <= deadZone ? 0f : -Mathf.Sign(delta) * strength;
        }

        private void RotateView(Vector2 delta)
        {
            float turn = delta.x * LookSensitivity;
            cameraYaw = Mathf.Repeat(cameraYaw + turn, 360f);
            actorYaw = Mathf.Repeat(actorYaw + turn, 360f);
            movementVelocity = Quaternion.Euler(0, turn, 0) * movementVelocity;
            cameraTilt = Mathf.Clamp(cameraTilt - delta.y * LookSensitivity, -18f, 35f);
        }

        private static Vector2 InterfacePoint(Vector2 screen, Rect area, float scale) =>
            new Vector2((screen.x - area.x) / scale,
                (Screen.height - screen.y - area.y) / scale);

        private static bool OnJoystick(Vector2 point) =>
            (point - JoystickCenter).sqrMagnitude <= JoystickRadius * JoystickRadius;

        private Vector2 ReadJoystick(Vector2 point)
        {
            const float maxTravel = 43f;
            const float deadZone = 7f;
            Vector2 delta = point - JoystickCenter;
            joystickPosition = Vector2.ClampMagnitude(delta, maxTravel);
            float strength = Mathf.InverseLerp(deadZone, maxTravel, delta.magnitude);
            Vector2 direction = delta.normalized;
            return new Vector2(direction.x, -direction.y) * strength;
        }

        private void LateUpdate()
        {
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
            Vector3 arm = yaw * Quaternion.Euler(cameraTilt, 0, 0) * LookArm;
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
            view.transform.LookAt(cameraPivot + yaw * Vector3.forward * (4.5f * cameraDistance / arm.magnitude));
        }

        private void OnGUI()
        {
            label ??= new GUIStyle(GUI.skin.box) { fontSize = 21, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            button ??= new GUIStyle(GUI.skin.button) { fontSize = 22 };
            Rect area = InterfaceArea(out float scale);
            UpdateHudPlacementBounds(area, scale);
            Matrix4x4 previous = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(new Vector3(area.x, area.y, 0), Quaternion.identity,
                new Vector3(scale, scale, 1));

            if (walker == null)
            {
                DrawCharacterEntry();
            }
            else
                DrawSettlementHud(area, scale);

            if (Event.current.type == EventType.Repaint)
                DrawFrameRate();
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

        private void DrawFrameRate()
        {
            if (frameRateStyle == null)
            {
                frameRateStyle = HudStyle(14, FontStyle.Bold, new Color32(222, 234, 237, 255));
                frameRateStyle.alignment = TextAnchor.MiddleCenter;
            }
            var area = new Rect(454, 7, 92, 23);
            DrawHudCard(area);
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
                    Spawn();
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
                {
                    waitingForServer = true;
                    rosterMessage = "Сохраняем персонажа…";
                    StartCoroutine(ArrivalServer.Save(creator.Draft(), EnterCharacter, ShowServerError));
                }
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
                ArrivalServer.OfflineMode = true;
                UnityEngine.SceneManagement.SceneManager.LoadSceneAsync("PlanetStart");
            }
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
            preview?.Dispose();
            appearance?.Dispose();
            DisposeResidents();
            DisposePortrait();
            DisposeGroundNavigation();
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
            Destroy(surface);
        }
    }
}
