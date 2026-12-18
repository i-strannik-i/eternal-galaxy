using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.IO;
using System.Linq;
using EternalGalaxy.World.Orbital;
using EternalGalaxy.World.Topology;
using EternalGalaxy;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Networking;
using Object = UnityEngine.Object;

[InitializeOnLoad]
internal static class HeliosSurveyPlayModeValidation
{
    private const string Running = "HeliosSurveyPlayModeValidation.Running";
    private const string EskinOnly = "HeliosSurveyPlayModeValidation.EskinOnly";
    private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.NonPublic;
    private const BindingFlags Static = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    private static double deadline;
    private static string runtimeError;

    static HeliosSurveyPlayModeValidation()
    {
        if (SessionState.GetBool(Running, false))
            EditorApplication.playModeStateChanged += RunInPlayMode;
    }

    public static void Run() => StartValidation(false);

    public static void RunEskinOffline() => StartValidation(true);

    private static void StartValidation(bool eskinOnly)
    {
        SessionState.SetBool(EskinOnly, eskinOnly);
        EternalGalaxy.Editor.World.NewEdenTerrainGridImporter.ImportFromRepository();
        SessionState.SetBool(Running, true);
        EditorSceneManager.OpenScene("Assets/Scenes/PlanetStart.unity", OpenSceneMode.Single);
        EditorApplication.playModeStateChanged -= RunInPlayMode;
        EditorApplication.playModeStateChanged += RunInPlayMode;
        EditorApplication.isPlaying = true;
    }

    private static void RunInPlayMode(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.EnteredPlayMode)
            return;

        deadline = EditorApplication.timeSinceStartup + 75;
        EditorApplication.update += CheckDeadline;
        Application.logMessageReceived += ReadLog;
        var game = Object.FindFirstObjectByType<PlanetStart>();
        if (game == null)
        {
            Finish("PlanetStart is missing.");
            return;
        }

        game.StartCoroutine(Check(SessionState.GetBool(EskinOnly, false) ? EskinScenario(game) : Scenario(game)));
    }

    private static void ReadLog(string condition, string stack, LogType type)
    {
        if (type is LogType.Exception or LogType.Assert or LogType.Error)
            runtimeError ??= condition;
    }

    private static void CheckDeadline()
    {
        if (EditorApplication.timeSinceStartup > deadline)
            Finish("Play Mode timed out.");
    }

    private static IEnumerator Check(IEnumerator checks)
    {
        while (true)
        {
            object yielded;
            try
            {
                if (runtimeError != null)
                    throw new InvalidOperationException(runtimeError);
                if (!checks.MoveNext())
                    break;
                yielded = checks.Current;
            }
            catch (Exception error)
            {
                Finish(error.ToString());
                yield break;
            }
            yield return yielded;
        }

        Finish(null);
    }

    private static IEnumerator EskinScenario(PlanetStart game)
    {
        CheckSpeedSelection();
        CheckMeridianOrderPayloads();
        var server = typeof(PlanetStart).Assembly.GetType("EternalGalaxy.ArrivalServer", throwOnError: true);
        server.GetProperty("OfflineMode", Static).SetValue(null, true);
        Call(game, "Spawn");
        yield return null;
        var parked = Get<Transform>(game, "academyDisplay");
        var hull = typeof(PlanetStart).Assembly.GetType("EternalGalaxy.KernVisual", throwOnError: true);
        Require(parked.GetComponent(hull) != null &&
            Mathf.Abs(parked.GetComponentsInChildren<MeshRenderer>().Min(renderer => renderer.bounds.min.y)
                - parked.parent.position.y - .065f) < .02f,
            "The academy must display a Kern resting on its landing pad.");
        var clearance = typeof(PlanetStart).GetMethod("OverlapsLaunchSite", Static);
        Require(Get<List<Vector4>>(game, "valleyCanopies").All(tree =>
                !(bool)clearance.Invoke(null, new object[] { tree.x, tree.z, tree.w })),
            "A tree canopy overlaps the academy or spaceport foundation.");
        yield return game.StartCoroutine(CheckRiversideRoute(game));
        CheckGroundControls(game);
        CheckPlanetMap(game);
        if (!Application.isBatchMode && Environment.GetEnvironmentVariable("EG_NAVIGATOR_CAPTURE_DIR") is { } navigatorOutput)
            yield return game.StartCoroutine(CaptureNavigator(game, navigatorOutput));
        yield return game.StartCoroutine(CheckDialogueChannels(game));
        CheckQuestPrompts(game);
        CheckAcademyCourse(game);
        yield return game.StartCoroutine(CheckEskinCargoContracts(game));
        yield return game.StartCoroutine(CheckOrbitalCourierView(game));
        yield return game.StartCoroutine(CheckContinuousMeridianFreight(game));

        var placement = Get<object>(game, "eskinPlacement");
        var hit = (Rect)placement.GetType().GetProperty("Area").GetValue(placement);
        Require(hit.width == 70f && hit.height == 70f, "The larger Eskin portrait needs its 70-unit touch target.");
        Require(Resources.Load<Texture2D>("Colony/EskinPortrait") != null
            && Resources.Load<Texture2D>("Colony/EskinPortraitBlink") != null, "Both Eskin portrait frames must be packaged.");

        var section = typeof(PlanetStart).GetNestedType("EskinSection", BindingFlags.NonPublic);
        object overview = Enum.Parse(section, "Overview");
        Call(game, "OpenEskin", overview);
        Require(Get<bool>(game, "eskinOpen") && !Get<bool>(game, "chatOpen"), "Eskin should open its dashboard independently of chat.");
        yield return null;
        Require(EskinText(game, "EskinLocation").Contains("Стартовая долина"), "The dashboard context should match the valley.");
        Require(EskinText(game, "EskinConnection") == "Автономно", "Offline mode must be distinguishable from a failed connection.");

        game.GetType().GetField("eskinSearch", Instance).SetValue(game, "Керн");
        Call(game, "SearchEskin");
        Require(Get<object>(game, "eskinSection").ToString() == "Assets", "Search must open the Kern assets section.");

        foreach (string origin in new[] { "Assets", "Contracts" })
        {
            Call(game, "OpenEskin", Enum.Parse(section, origin));
            Call(game, "OpenKernDispatcher", new object[] { null });
            Require(Get<bool>(game, "kernPanel") && !Get<bool>(game, "eskinOpen"),
                "The dispatcher must take focus from Eskin.");
            Call(game, "CloseKernDispatcher");
            Require(!Get<bool>(game, "kernPanel") && Get<bool>(game, "eskinOpen")
                && Get<object>(game, "eskinSection").ToString() == origin,
                "Closing the dispatcher must restore its Eskin tab.");
        }
        Call(game, "CloseEskin");
        Call(game, "OpenKernDispatcher", new object[] { null });
        Call(game, "CloseKernDispatcher");
        Require(!Get<bool>(game, "eskinOpen") && !Get<bool>(game, "kernPanel"),
            "The dispatcher opened from the world must return to the world.");
        Debug.Log("[Eskin HUD] The dispatcher restores Contracts, Assets or the world.");

        var characterField = typeof(PlanetStart).GetField("worldCharacterId", Instance);
        var destinationField = typeof(PlanetStart).GetField("edenDestination", Instance);
        object originalCharacter = characterField.GetValue(game);
        object originalDestination = destinationField.GetValue(game);
        try
        {
            characterField.SetValue(game, "offline-mining-route-test");
            Call(game, "OpenEskin", Enum.Parse(section, "Contracts"));
            Call(game, "RouteToLandOffice");
            var office = Get<object>(game, "edenDestination");
            Require(!Get<bool>(game, "eskinOpen") && Equals(office?.GetType().GetField("Id").GetValue(office), "office"),
                "The permit action must close Eskin and set a destination at the land office.");
            Call(game, "RefreshQuestWorldState");
            Require(ReferenceEquals(office, destinationField.GetValue(game)),
                "A campaign refresh must keep the permit route until the player reaches the office.");
            Call(game, "ReturnToAgentMining");
            Require(Get<bool>(game, "eskinOpen") && Get<bool>(game, "eskinAgentsOpen") && Get<bool>(game, "agentMining"),
                "The land office must return directly to the mining order.");
        }
        finally
        {
            characterField.SetValue(game, originalCharacter);
            destinationField.SetValue(game, originalDestination);
            Call(game, "CloseEskin");
        }
        Debug.Log("[Eskin HUD] Mining permit route and return to the mining order passed.");

        string valleyOutput = Environment.GetEnvironmentVariable("EG_VALLEY_CAPTURE_DIR");
        if (!string.IsNullOrEmpty(valleyOutput))
            CheckValley(game, Get<Camera>(game, "view"), valleyOutput);
        yield return game.StartCoroutine(CheckValleyFlight(game));
        yield return game.StartCoroutine(CheckPlanetFlight(game));
        Call(game, "StartAcademyFlight", true, 0);
        Require(Get<Transform>(game, "departureShip").GetComponent(hull) != null && !parked.gameObject.activeSelf,
            "The academy launch must use the Kern without keeping its parked copy.");
        float flightUntil = Time.realtimeSinceStartup + 10;
        while (Get<object>(game, "trainingShip") == null && Time.realtimeSinceStartup < flightUntil)
            yield return null;
        Require(Get<Transform>(game, "trainingShip")?.GetComponent(hull) != null,
            "The academy must use the Kern after reaching orbit.");
        Call(game, "OpenEskin", overview);
        Require(EskinText(game, "EskinLocation").Contains("Учебный полёт"), "The shared dashboard must show the flight context.");
        yield return null;

        Call(game, "OpenDockedHangar");
        game.GetType().GetField("stationDocked", Instance).SetValue(game, true);
        Call(game, "OpenEskin", Enum.Parse(section, "Social"));
        Require(EskinText(game, "EskinLocation").Contains("Ангар") &&
            Get<object>(game, "eskinSection").ToString() == "Social", "Hangar mail must open the shared communications section.");
        yield return null;
        Debug.Log("[Eskin HUD] Offline valley, flight, hangar mail, search, portrait frames and 70-unit touch target passed.");
        object sky = Get<object>(game, "offlineSkyBodies");
        Require(sky is Transform, "Offline flight must use the ephemeris sky.");
        var catalogRoot = (Transform)sky;
        var earth = catalogRoot.Find("Planet_2");
        var moon = catalogRoot.Find("Moon_2_1");
        Require(earth != null && moon != null, "Canonical New Eden and Selena must render in the offline sky.");
        float earthAngularSine = earth.localScale.x / (earth.localPosition.magnitude * 2f);
        float moonAngularSine = moon.localScale.x / (moon.localPosition.magnitude * 2f);
        Require(earthAngularSine > .13f && earthAngularSine < .15f &&
            moonAngularSine > .003f && moonAngularSine < .006f,
            "The apparent diameters must use the catalog radii and distances from Meridian.");
        float earthMoonAngle = Vector3.Angle(earth.localPosition, moon.localPosition);
        Require(earthMoonAngle > 13f && earthMoonAngle < 15f,
            "Rotation into the training view must preserve the catalog's Earth–Moon viewing angle.");
        var material = Get<Material>(game, "orbitSky");
        Vector4[] stars = material.GetVectorArray("_SkyStars");
        Require(stars.Length == 3 && stars[2].w < stars[0].w * .05f,
            "The distant third star must retain its much smaller angular radius.");

        Call(game, "OpenSystemSurvey");
        yield return null;
        yield return null;
        var survey = Get<object>(game, "activeSystemSurvey");
        Require(survey != null && Get<string>(survey, "focus") == "AB",
            "The offline overview must start at the inner subsystem scale.");
        var models = Get<Dictionary<string, Transform>>(survey, "models");
        Require(Vector3.Distance(models["Planet_1"].localPosition, models["Planet_2"].localPosition) > 2f,
            "The inner system must keep its catalog orbital spacing.");
        float systemDistance = (float)survey.GetType().GetField("SystemDistance", Static).GetRawConstantValue();
        Call(survey, "FocusOn", null, systemDistance, true);
        yield return null;
        yield return null;
        var camera = Get<Camera>(survey, "view");
        foreach (var guide in ((Component)survey).GetComponentsInChildren<LineRenderer>())
        {
            if (guide.gameObject.name != "Belt_4 guide")
                continue;
            for (int i = 0; i < guide.positionCount; i++)
            {
                Vector3 point = camera.WorldToViewportPoint(guide.transform.TransformPoint(guide.GetPosition(i)));
                Require(point.z > 0 && point.x is >= 0 and <= 1 && point.y is >= 0 and <= 1,
                    "The outer belt must fit inside the initial whole-system frame.");
            }
        }
        float starSeparation = Vector3.Distance(models["Star_A"].localPosition, models["Star_C"].localPosition);
        Require(starSeparation > 155f && starSeparation < 160f,
            "The full view must preserve the AB–C separation with its linear AU scale.");
        Call(survey, "Inspect", "MERIDIAN");
        yield return null;
        yield return null;
        Vector3 stationPixel = camera.WorldToScreenPoint(models["MERIDIAN"].position);
        Require((string)Call(survey, "PickSurveyObject", new Vector2(stationPixel.x, Screen.height - stationPixel.y)) == "MERIDIAN",
            "The rendered station must be selectable by tapping its model.");

        var catalog = (IReadOnlyList<(string Id, string Name)>)survey.GetType()
            .GetProperty("Catalog", Instance).GetValue(survey);
        Require(models.Keys.All(id => catalog.Any(entry => entry.Id == id)) &&
            catalog.Count > models.Count && catalog.Select(entry => entry.Id).Distinct().Count() == catalog.Count,
            "Eskin must list every body, station and tracer, as well as the belts.");
        var edgeEntries = Get<Array>(survey, "objectEntries");
        Require(edgeEntries.Length == catalog.Count && edgeEntries.Cast<object>().Any(entry =>
            (string)entry.GetType().GetField("Id", Instance).GetValue(entry) == "MERIDIAN"),
            "The edge catalogue must contain the complete system, including the station.");
        string objectPictures = Environment.GetEnvironmentVariable("EG_OBJECT_MENU_CAPTURE_DIR");
        if (!Application.isBatchMode && !string.IsNullOrEmpty(objectPictures))
        {
            typeof(PlanetStart).GetField("stationDocked", Instance).SetValue(game, false);
            typeof(PlanetStart).GetField("eskinOpen", Instance).SetValue(game, false);
            var stage = typeof(PlanetStart).GetField("flightStage", Instance);
            stage.SetValue(game, Enum.Parse(stage.FieldType, "FreeFlight"));
            Call(survey, "FocusCatalogObject", "Planet_2");
            yield return game.StartCoroutine(CaptureObjectRail(Get<object>(survey, "objectMenu"),
                edgeEntries, "Planet_2", objectPictures, "space"));
            Call(survey, "FocusOn", null, systemDistance, true);
            yield return null;
        }
        Call(survey, "FocusCatalogObject", "MERIDIAN");
        yield return null;
        stationPixel = camera.WorldToScreenPoint(models["MERIDIAN"].position);
        Require(!models["MERIDIAN"].gameObject.activeSelf &&
            (string)Call(survey, "PickSurveyObject", new Vector2(stationPixel.x, Screen.height - stationPixel.y)) == "MERIDIAN",
            "A map marker must be selectable independently of its model's render scale.");

        var gameType = typeof(PlanetStart);
        var state = gameType.GetField("kernState", Instance);
        var tracking = gameType.GetField("kernTracking", Instance);
        object previousState = state.GetValue(game);
        long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        state.SetValue(game, JsonUtility.FromJson(
            "{\"trip\":{\"status\":\"IN_TRANSIT\",\"cargo\":true,\"legFrom\":\"MERIDIAN_APPROACH\",\"legTo\":\"SELENA_FREIGHT_ORBIT\","
            + $"\"legStartUnix\":{now - 20},\"legEndUnix\":{now + 5}" + "}}", state.FieldType));
        tracking.SetValue(game, true);
        yield return null;
        yield return null;
        Transform courier = Get<Transform>(survey, "routeMarker");
        Vector3 freightPixel = camera.WorldToViewportPoint(courier.position);
        Require(Get<bool>(survey, "followingFreighter") &&
            Mathf.Abs(freightPixel.x - .5f) < .01f && Mathf.Abs(freightPixel.y - .5f) < .01f,
            "The orbital cargo view must center the ship while it moves.");
        Call(survey, "FocusCatalogObject", "Planet_2");
        yield return null;
        Require(!Get<bool>(survey, "followingFreighter"), "Changing the map focus must take precedence during a leg.");
        Call(survey, "FocusOnFreighter");
        yield return null;
        Require(Get<bool>(survey, "followingFreighter"), "The player must be able to resume following the ship.");
        tracking.SetValue(game, false);
        state.SetValue(game, previousState);
        Debug.Log("[Helios courier navigation] Catalog coverage, marker picking and moving ship focus passed.");
        Debug.Log("[Offline Helios scale] Meridian angles, three stars, inner overview, object picking and full system spacing passed.");

    }

    private static void CheckMeridianOrderPayloads()
    {
        Type wire = typeof(PlanetStart).Assembly.GetType("EternalGalaxy.ArrivalServer+MeridianShipStatus",
            throwOnError: true);
        PropertyInfo activeOrder = wire.GetProperty("ActiveOrder", Instance);
        foreach (string order in new[] { "null", "{}" })
        {
            object payload = JsonUtility.FromJson("{\"dockingOrder\":" + order + "}", wire);
            Require(activeOrder.GetValue(payload) == null, "An empty docking order must allow the request action.");
        }
        object docked = JsonUtility.FromJson("{\"dockingOrder\":{\"id\":\"order-1\",\"status\":\"DOCKED\"}}", wire);
        Require(activeOrder.GetValue(docked) is object live &&
            (string)live.GetType().GetField("status").GetValue(live) == "DOCKED",
            "The active docking order and departure state must survive parsing.");
        Debug.Log("[Meridian EGO] Null and empty orders normalized, docked order retained.");
    }

    private static IEnumerator CheckOrbitalCourierView(PlanetStart game)
    {
        Type type = typeof(PlanetStart);
        FieldInfo state = type.GetField("kernState", Instance);
        FieldInfo tracking = type.GetField("kernTracking", Instance);
        object previous = state.GetValue(game);
        long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        state.SetValue(game, JsonUtility.FromJson(
            "{\"trip\":{\"status\":\"IN_TRANSIT\",\"legFrom\":\"NE-CITY-001\",\"legTo\":\"NE-CITY-002\","
                + $"\"legStartUnix\":{now},\"legEndUnix\":{now + 60}" + "}}", state.FieldType));
        tracking.SetValue(game, true);
        Coroutine journey = game.StartCoroutine((IEnumerator)Call(game, "TrackKernJourney"));
        NewEdenOrbitalVisualSlice survey = null;
        try
        {
            float until = Time.realtimeSinceStartup + 8f;
            while (survey == null && Time.realtimeSinceStartup < until)
            {
                yield return null;
                survey = Get<NewEdenOrbitalVisualSlice>(game, "activePlanetSurvey");
            }
            Require(survey != null && Get<bool>(game, "surveySceneOpen") && Get<object>(game, "kernRideTerrain") == null,
                "A scheduled surface courier leg must open the orbital globe instead of the low-altitude view.");
            until = Time.realtimeSinceStartup + 6f;
            Transform courier = Get<Transform>(survey, "courier");
            while (courier == null && Time.realtimeSinceStartup < until)
            {
                yield return null;
                courier = Get<Transform>(survey, "courier");
            }
            Require(courier != null && Get<Action<Rect>>(survey, "drawEskin") != null &&
                !survey.GetComponent<NewEdenMacroFrameRateDisplay>().enabled,
                "The route globe must display the ship and Eskin without frame diagnostics.");
            Vector3 pixel = FindSurveyCamera(survey).WorldToViewportPoint(courier.position);
            Require(Mathf.Abs(pixel.x - .5f) < .02f && Mathf.Abs(pixel.y - .5f) < .02f,
                "The planetary route must center the ship.");
        }
        finally
        {
            game.StopCoroutine(journey);
            tracking.SetValue(game, false);
            state.SetValue(game, previous);
        }
        yield return game.StartCoroutine((IEnumerator)Call(game, "CloseOrbitalTerrain", survey.gameObject.scene));
        Debug.Log("[Courier view] Scheduled surface flights use the orbital globe.");
    }

    private static IEnumerator CheckValleyFlight(PlanetStart game)
    {
        Call(game, "StartKernTestFlight");
        var ship = Get<Transform>(game, "trainingShip");
        var camera = Get<Camera>(game, "view");
        var outpost = Get<Transform>(game, "valleyOutpost");
        Require(ship != null && ship.name.Contains("INDUSTRIAL_KERN") && outpost.gameObject.activeSelf,
            "The player must launch the actual Kern into the rendered valley.");
        Require(((IList)Get<object>(game, "valleyCanopies")).Count > 300,
            "The existing forest must contribute canopy clearances.");
        Call(game, "TickValleyFlight", 1.8f);
        Vector3 launch = ship.position;
        for (int step = 0; step < 90; step++)
            Call(game, "StepValleyCruise", 1f / 30f, new Vector2(.35f, .22f));
        Require(Vector3.Distance(launch, ship.position) > 20f && ship.position.y >= 10f,
            "The flight must travel across the valley without following a fixed path.");
        Require((float)Call(game, "ValleySafeHeight", ship.position) <= ship.position.y + .05f,
            "Terrain, houses and canopies must bound the descent.");

        float initialZoom = Get<float>(game, "orbitCameraDistance");
        float initialPitch = Get<float>(game, "orbitCameraPitch");
        float initialYaw = Get<float>(game, "orbitCameraYaw");
        Call(game, "RotateOrbitCamera", new Vector2(63f, -72f));
        game.GetType().GetField("pinchDistance", Instance).SetValue(game, 100f);
        Call(game, "ApplyPinchDistance", 150f, true);
        Call(game, "FollowTrainingShip", .05f);
        Vector3 projected = camera.WorldToViewportPoint(ship.position);
        Require(Get<float>(game, "orbitCameraDistance") < initialZoom &&
            Get<float>(game, "orbitCameraPitch") > initialPitch && Get<float>(game, "orbitCameraYaw") != initialYaw &&
            Mathf.Abs(projected.x - .5f) < .02f && Mathf.Abs(projected.y - .5f) < .02f,
            "Orbit and pinch must rotate and zoom around the same ship focus.");

        object overview = Enum.Parse(typeof(PlanetStart).GetNestedType("EskinSection", BindingFlags.NonPublic), "Overview");
        Call(game, "OpenEskin", overview);
        Require(EskinText(game, "EskinLocation").EndsWith("/ Полёт"), "Eskin must identify the atmospheric flight.");
        Call(game, "OpenEskinMap");
        Require(Get<bool>(game, "planetMapOpen") && !Get<bool>(game, "surveySceneOpen") && !Get<bool>(game, "orbitalMapOpen"),
            "The atmospheric map must stay on New Eden without activating the system map or orbital flight HUD.");
        Call(game, "ClosePlanetMap");

        Call(game, "BeginMeridianTransfer");
        Call(game, "TickValleyFlight", 4f);
        Require(ship.position.y > launch.y + 45f && outpost.gameObject.activeSelf,
            "The first ascent segment must move the same ship upward while the valley is visible.");
        Call(game, "TickValleyFlight", 4.49f);
        Vector3 handoff = ship.position;
        Call(game, "TickValleyFlight", .02f);
        Require(ReferenceEquals(ship, Get<Transform>(game, "trainingShip")) &&
            Vector3.Distance(handoff, ship.position) < 1f && !outpost.gameObject.activeSelf,
            "The sector handoff must keep the original hull and world position.");
        var eden = Get<Transform>(game, "offlineSkyBodies").Find("Planet_2");
        Require(eden != null, "The orbital sector must render New Eden.");
        float apparentSize = eden.localScale.x;
        float stationRange = Vector3.Distance(ship.localPosition, new Vector3(0, 9, 281));
        Call(game, "TickValleyFlight", 7f);
        Require(eden.localScale.x < apparentSize && Vector3.Distance(ship.localPosition, new Vector3(0, 9, 281)) < stationRange * .68f,
            "The planet must visibly recede while the ship closes on Meridian.");
        Call(game, "TickValleyFlight", 7.1f);
        Require(Get<object>(game, "valleyFlightPhase").ToString() == "None" &&
            Mathf.Abs(ship.localPosition.z - 209f) < .1f && Get<float>(game, "shipSpeed") == 0f,
            "Transfer must stop on the existing local station approach.");
        CheckSpaceFlight(game, ship, camera);
        Require(outpost.gameObject.activeSelf && !Get<bool>(game, "inAcademyFlight"),
            "The valley and walking controls must return after flight.");
        yield return null;
        Debug.Log("[Valley flight] Surface control, canopy clearance, orbit/pinch, continuous ascent and Meridian approach passed.");
    }

    private static IEnumerator CheckPlanetFlight(PlanetStart game)
    {
        Call(game, "StartKernTestFlight");
        Call(game, "TickValleyFlight", 1.81f);
        var ship = Get<Transform>(game, "trainingShip");
        var type = typeof(PlanetStart);
        type.GetField("valleyTargetSpeed", Instance).SetValue(game, 28f);
        for (int i = 0; i < 80 && Get<object>(game, "valleyFlightPhase").ToString() == "Cruise"; ++i)
            Call(game, "StepValleyCruise", .1f, Vector2.zero);
        Require(Get<object>(game, "valleyFlightPhase").ToString() == "PlanetDeparture",
            "Flying past the former valley boundary must start the planetary handoff.");
        Call(game, "TickValleyFlight", 2.41f);
        object planet = Get<object>(game, "planetFlight");
        Require(planet != null && ship == Get<Transform>(game, "trainingShip")
            && !Get<Transform>(game, "valleyOutpost").gameObject.activeSelf,
            "The original ship must carry on in the planet surface scene.");

        var classType = planet.GetType();
        Vector2 At() => (Vector2)classType.GetProperty("Coordinates", Instance).GetValue(planet);
        Vector2 start = At();
        Require(Vector2.Distance(MapPosition(game, true), start) < .00001f, "The map must read the live ship coordinates.");
        Call(game, "OpenPlanetMap");
        Rect chart = (Rect)type.GetProperty("PlanetMapChart", Instance).GetValue(game);
        Require(chart.xMin > 650f && chart.width <= 300f &&
            !(bool)Call(game, "CanStartOrbitLook", chart.center) &&
            (bool)Call(game, "CanStartOrbitLook", new Vector2(510f, 245f)),
            "The projection must leave the centre of the flight view and its camera controls available.");
        Call(game, "ClosePlanetMap");
        Rect controls = (Rect)type.GetProperty("ActivePlanetCommands", Instance).GetValue(game);
        Rect throttle = (Rect)type.GetProperty("PlanetSpeedPanel", Static).GetValue(null);
        Require(controls.xMax < throttle.xMin && !controls.Overlaps((Rect)type.GetProperty("ChatHitArea", Instance).GetValue(game)) &&
            !(bool)Call(game, "CanStartOrbitLook", controls.center),
            "Flight commands must stay at the lower left and block camera input in the panel only.");
        Require(Vector2.Distance(start, new Vector2(13.5f, 38.5f)) < .003f,
            "Planetary flight must begin at the canonical start coordinates.");
        Vector3 ToDirection(Vector2 coordinates) =>
            NewEdenOrbitalVisualSlice.Direction(coordinates.x, coordinates.y);
        float DistanceKm(Vector3 a, Vector3 b) =>
            (float)classType.GetMethod("DistanceKm", Static).Invoke(null, new object[] { a, b });

        int revision = (int)classType.GetProperty("PatchRevision", Instance).GetValue(planet);
        Require((int)classType.GetProperty("TreeCount", Instance).GetValue(planet) > 40,
            "The terrain near the reported starting coordinates should contain real tree geometry.");
        Require(Get<Transform>(planet, "river") != null, "The Eden basin must render a separate visible water surface.");
        Vector3 valley = ToDirection(new Vector2(13.5f, 38.5f));
        Vector3 north = Vector3.ProjectOnPlane(Vector3.up, valley).normalized;
        Vector3 east = Vector3.Cross(valley, north);
        float centre = (float)classType.GetMethod("RiverEast", Static).Invoke(null, new object[] { 0f });
        Vector3 channel = (valley * 6689.55f + east * centre).normalized;
        Require((bool)classType.GetMethod("InValleyWater", Instance).Invoke(planet, new object[] { channel }),
            "The landing and walk checks must classify the rendered river as water.");
        type.GetField("planetTargetThrottle", Instance).SetValue(game, .21f);
        float previousHeight = ship.position.y;
        float maxVerticalStep = 0f;
        for (int i = 0; i < 80; ++i)
        {
            Call(game, "StepPlanetCruise", .1f, new Vector2(.08f, 0f));
            maxVerticalStep = Mathf.Max(maxVerticalStep, Mathf.Abs(ship.position.y - previousHeight));
            previousHeight = ship.position.y;
        }
        Require(Vector2.Distance(MapPosition(game, true), At()) < .00001f, "The map marker must move with the ship.");
        Require((int)classType.GetProperty("FlightWoodlandTileCount", Instance).GetValue(planet) > 0,
            "Manual flight must render streamed woodland after leaving the developed area.");
        float travelled = DistanceKm(ToDirection(start), ToDirection(At()));
        Require(travelled is > .65f and < 2.1f && maxVerticalStep < .5f
            && (int)classType.GetProperty("PatchRevision", Instance).GetValue(planet) > revision,
            $"Manual flight speed or terrain continuity was incorrect ({travelled:F3} km, {maxVerticalStep:F3} vertical units per 100 ms).");
        string pictures = Environment.GetEnvironmentVariable("EG_PLANET_SURFACE_CAPTURE_DIR");
        var flightCamera = Get<Camera>(game, "view");
        if (!string.IsNullOrEmpty(pictures))
        {
            type.GetField("valleyDaylight", Instance).SetValue(game, true);
            type.GetField("nextWeatherUpdate", Instance).SetValue(game, 0f);
            Call(game, "UpdateColonyWeather");
            var yawField = type.GetField("orbitCameraYaw", Instance);
            var tiltField = type.GetField("orbitCameraPitch", Instance);
            var distanceField = type.GetField("orbitCameraDistance", Instance);
            object yaw = yawField.GetValue(game);
            object tilt = tiltField.GetValue(game);
            object radius = distanceField.GetValue(game);
            yawField.SetValue(game, 49f);
            tiltField.SetValue(game, 33f);
            distanceField.SetValue(game, 33f);
            Call(game, "FollowTrainingShip", 1f);
            Capture(flightCamera, pictures, "01-woodland-overflight");
            yawField.SetValue(game, yaw);
            tiltField.SetValue(game, tilt);
            distanceField.SetValue(game, radius);
        }
        CheckSurfaceLanding(game, ship, classType, planet, pictures, flightCamera);

        var cities = (Array)Get<object>(game, "kernCities");
        object asterion = cities.GetValue(1);
        Vector2 city = new((float)asterion.GetType().GetField("longitude").GetValue(asterion),
            (float)asterion.GetType().GetField("latitude").GetValue(asterion));
        type.GetField("planetRateIndex", Instance).SetValue(game, 3);
        Call(game, "SetPlanetCourse", asterion, false);
        for (int i = 0; i < 660 && Get<object>(game, "planetDestination") != null; ++i)
            Call(game, "StepPlanetCruise", .12f, Vector2.zero);
        Require(Get<object>(game, "planetDestination") == null &&
            DistanceKm(ToDirection(city), ToDirection(At())) < .12f &&
            (int)classType.GetProperty("VisibleCityCount", Instance).GetValue(planet) > 0,
            "The ship must reach Asterion without changing scenes or skipping the intervening surface.");

        var actionsType = typeof(PlanetStart).Assembly.GetType("EternalGalaxy.SpaceTargetActions", true);
        object land = Enum.Parse(actionsType, "Land");
        string objectPictures = Environment.GetEnvironmentVariable("EG_OBJECT_MENU_CAPTURE_DIR");
        if (!Application.isBatchMode && !string.IsNullOrEmpty(objectPictures))
        {
            type.GetField("valleyDaylight", Instance).SetValue(game, true);
            type.GetField("nextWeatherUpdate", Instance).SetValue(game, 0f);
            yield return new WaitForSecondsRealtime(1.3f);
            yield return game.StartCoroutine(CaptureObjectRail(Get<object>(game, "planetObjectMenu"),
                Get<Array>(game, "planetObjects"), "NE-CITY-002", objectPictures, "planet"));
        }
        foreach (object site in cities)
        {
            if (ReferenceEquals(site, cities.GetValue(0)))
                continue;
            Require((bool)Call(planet, "PrepareAirport", site),
                "A registered site is missing a dry landing pad: " + site.GetType().GetField("id").GetValue(site));
        }
        Call(game, "OrderPlanetObject", asterion, land);
        Vector3 pad = (Vector3)classType.GetProperty("AirportDirection", Instance).GetValue(planet);
        Require(DistanceKm(ToDirection(city), pad) >= 2.6f, "Airport pad overlaps the Asterion buildings.");
        for (int i = 0; i < 720 && Get<object>(game, "planetSurfaceAction").ToString() == "Flight"; i++)
            Call(game, "StepPlanetCruise", .1f, Vector2.zero);
        Require(Get<object>(game, "planetSurfaceAction").ToString() == "Descend",
            "The Asterion command must line up with the pad and start a safe descent. " +
            $"Remaining {Get<float>(game, "planetDistanceToTarget") * 1000f:F1} m. " + Get<string>(game, "planetFlightNotice"));
        Call(game, "StepPlanetCruise", 17f, Vector2.zero);
        Require(Get<object>(game, "planetSurfaceAction").ToString() == "Parked" &&
            DistanceKm((Vector3)classType.GetProperty("Up", Instance).GetValue(planet), pad) < .02f,
            "The ship must come to rest on the selected airport.");
        if (!string.IsNullOrEmpty(objectPictures))
        {
            Call(game, "FollowTrainingShip", 1f);
            Capture(flightCamera, objectPictures, "07-asterion-pad");
            type.GetField("valleyDaylight", Instance).SetValue(game, false);
            type.GetField("nextWeatherUpdate", Instance).SetValue(game, 0f);
        }
        Call(game, "TakeOffFromPlanet");
        Call(game, "StepPlanetCruise", 5f, Vector2.zero);

        var grid = Resources.Load<NewEdenTerrainGridAsset>("World/NewEdenTerrainGrid_1deg_0_1");
        foreach (var checkpoint in new[] { (Longitude: 179.85f, Latitude: 0f, Course: 90f),
                     (Longitude: 20f, Latitude: 89.85f, Course: 0f) })
        {
            Vector3 origin = NewEdenOrbitalVisualSlice.Direction(checkpoint.Longitude, checkpoint.Latitude);
            var instance = (IDisposable)Activator.CreateInstance(classType, Instance, null,
                new object[] { game.transform, grid, cities, Vector3.zero, origin, checkpoint.Course, false }, null);
            using (instance)
            {
                if (checkpoint.Latitude == 0f)
                {
                    var warning = new object[] { null };
                    Require(!(bool)classType.GetMethod("CanLand", Instance).Invoke(instance, warning)
                        && ((string)warning[0]).Contains("воду"), "The landing check must reject ocean.");
                }
                Call(instance, "Advance", 70f);
                Vector3 end = (Vector3)classType.GetProperty("Up", Instance).GetValue(instance);
                Vector2 coordinates = (Vector2)classType.GetProperty("Coordinates", Instance).GetValue(instance);
                Require(Mathf.Abs(DistanceKm(origin, end) - 70f) < .1f && Mathf.Abs(end.magnitude - 1f) < .001f,
                    "Crossing the pole or the date line must not change speed or leave the sphere.");
                Require(checkpoint.Latitude == 0f ? coordinates.x < -179f : coordinates.x < -150f,
                    "The chart must wrap naturally at the date line or pole.");
            }
        }

        Call(game, "OrderPlanetObject", cities.GetValue(0), land);
        for (int i = 0; i < 660 && Get<object>(game, "valleyFlightPhase").ToString() == "PlanetCruise"; ++i)
            Call(game, "StepPlanetCruise", .12f, Vector2.zero);
        Require(Get<object>(game, "valleyFlightPhase").ToString() == "PlanetLanding",
            $"The return flight must reach the starter site. At {At()}, {Get<float>(game, "planetDistanceToTarget"):F3} km away, {Get<float>(game, "shipSpeed"):F1} m/s.");
        Call(game, "TickValleyFlight", 2.41f);
        Require(Get<Transform>(game, "valleyOutpost").gameObject.activeSelf && Get<object>(game, "planetFlight") == null,
            "The detailed valley must load again at the actual starter coordinates.");
        Require(Get<object>(game, "valleyFlightPhase").ToString() == "PortDescent",
            "The starter landing order must descend onto the detailed spaceport.");
        Call(game, "TickValleyFlight", 4.01f);
        Require(!Get<bool>(game, "inAcademyFlight"), "Starter spaceport touchdown must end the landing sequence.");
        CheckRecordedRidge(game, classType, grid, cities, pictures);
        Debug.Log("[Edge navigation] All registered surface sites have a pad. Asterion and starter spaceport touchdown passed.");
        yield return null;
        Debug.Log("[Planetary flight] Former edge, smooth manual flight, forest, landing, walking, Asterion, date line, pole and return passed.");
    }

    private static void CheckSpeedSelection()
    {
        Type type = typeof(PlanetStart);
        MethodInfo release = type.GetMethod("ResolveSpeedRelease", Static);
        string Outcome(bool drag, bool cancel, bool preview, bool button) =>
            release.Invoke(null, new object[] { drag, cancel, preview, button }).ToString();
        Require(Outcome(false, false, false, true) == "Stop" &&
            Outcome(true, false, true, false) == "Confirm" &&
            Outcome(true, true, true, false) == "Cancel" &&
            Outcome(false, false, true, true) == "Cancel",
            "Speed input must distinguish a stop tap, an accepted drag, a drag outside and a hold without motion.");
        Vector2 centre = (Vector2)type.GetProperty("SpeedSelectionCentre", Static).GetValue(null);
        float radius = (float)type.GetField("SpeedSelectionRadius", Static).GetValue(null);
        MethodInfo inside = type.GetMethod("InsideSpeedSelector", Static);
        MethodInfo speed = type.GetMethod("SelectSpeed", Static);
        Require((bool)inside.Invoke(null, new object[] { centre + Vector2.right * radius }) &&
            !(bool)inside.Invoke(null, new object[] { centre + Vector2.right * (radius + 2f) }) &&
            (float)speed.Invoke(null, new object[] { centre - Vector2.up * radius, 2400f }) == 2400f &&
            (float)speed.Invoke(null, new object[] { centre + Vector2.up * radius, 2400f }) == 0f,
            "The speed selector must clamp at both ends and reject releases outside the visible circle.");
        Debug.Log("[Speed selector] Tap, drag, cancel, hold and radial bounds passed.");
    }

    private static void CheckRecordedRidge(PlanetStart game, Type terrainType, NewEdenTerrainGridAsset grid,
        Array cities, string pictures)
    {
        Call(game, "StartKernTestFlight");
        Call(game, "TickValleyFlight", 1.81f);
        Call(game, "BeginPlanetDeparture");
        Call(game, "TickValleyFlight", 2.41f);
        var ship = Get<Transform>(game, "trainingShip");
        var camera = Get<Camera>(game, "view");
        object initial = Get<object>(game, "planetFlight");
        var initialOrigin = (Vector3)terrainType.GetProperty("WorldOrigin", Instance).GetValue(initial);
        ((IDisposable)initial).Dispose();
        Vector3 position = NewEdenOrbitalVisualSlice.Direction(13.626f, 38.475f);
        object terrain = Activator.CreateInstance(terrainType, Instance, null,
            new object[] { game.transform, grid, cities, initialOrigin, position, 210f, false }, null);
        Type type = typeof(PlanetStart);
        void Set(string name, object value) => type.GetField(name, Instance).SetValue(game, value);
        Set("planetFlight", terrain);
        Set("planetAltitude", .086f);
        Set("planetHeightKm", (float)terrainType.GetProperty("GroundKm", Instance).GetValue(terrain) + .086f);
        Set("planetTargetThrottle", .295f);
        Set("planetThrottle", .295f);
        Set("planetTravelSpeed", .295f);
        Call(game, "StepPlanetCruise", .06f, Vector2.zero);
        Vector3 previous = ship.position;
        for (int i = 0; i < 302; i++)
        {
            Call(game, "StepPlanetCruise", .06f, Vector2.zero);
            Require(Get<float>(game, "valleyAgl") >= 63.8f &&
                Mathf.Abs(ship.position.y - previous.y) < .30f &&
                Get<float>(game, "shipSpeed") >= 0f,
                "The route from the user's ridge recording must not penetrate terrain or rebound.");
            previous = ship.position;
            if (i == 250 && !string.IsNullOrEmpty(pictures))
            {
                Set("valleyDaylight", true);
                Set("nextWeatherUpdate", 0f);
                Call(game, "UpdateColonyWeather");
                Set("orbitCameraYaw", Get<float>(game, "shipHeading") - 22f);
                Set("orbitCameraPitch", 19f);
                Set("orbitCameraDistance", 17f);
                Call(game, "FollowTrainingShip", 1f);
                Capture(camera, pictures, "06-ridge-low-flight");
            }
        }

        Set("planetAltitude", .8f);
        Set("planetTargetThrottle", 2.4f);
        for (int i = 0; i < 220; i++)
        {
            Call(game, "StepPlanetCruise", .06f, Vector2.zero);
            Require(Get<float>(game, "valleyAgl") >= 63.8f &&
                Mathf.Abs(ship.position.y - previous.y) < .30f, "Maximum speed must retain terrain clearance.");
            previous = ship.position;
        }
        Require(Get<float>(game, "shipSpeed") > 2300f, "Full atmospheric throttle should reach 2.4 km/s when clear.");
        Debug.Log("[Terrain cruise] Recording start 38.475°N 13.626°E crossed at 295 m/s; full throttle, clearance and bounded vertical steps passed.");
        if (!string.IsNullOrEmpty(pictures))
        {
            Set("valleyDaylight", true);
            Set("nextWeatherUpdate", 0f);
            Call(game, "UpdateColonyWeather");
            Vector3 local = ship.position;
            camera.transform.position = local + new Vector3(3.2f, 4.9f, -7.8f);
            camera.transform.LookAt(local + Vector3.forward * 3f);
            Capture(camera, pictures, "05-ridge-flight");
        }
        Call(game, "EndAcademyFlight");
    }

    private static void CheckSurfaceLanding(PlanetStart game, Transform ship, Type terrainType, object planet,
        string pictures, Camera camera)
    {
        const float step = .05f;
        string Zone() => Get<object>(game, "planetSurfaceAction").ToString();
        void Tick(Vector2 steer = default) => Call(game, "StepPlanetCruise", step, steer);
        var terrainCheck = terrainType.GetMethod("CanLand", Instance);
        float speed = Get<float>(game, "shipSpeed");
        Call(game, "RequestPlanetLanding");
        Tick();
        Require(Zone() == "Align" && Get<float>(game, "shipSpeed") is > 0f
            && Get<float>(game, "shipSpeed") < speed, "Landing must brake the moving hull before descending.");
        for (int i = 0; i < 800 && Zone() is "Align" or "Descend"; i++)
            Tick();

        if (Zone() == "Flight")
        {
            // Search nearby land with the production landing check before retrying.
            for (int i = 0; i < 45 && !(bool)terrainCheck.Invoke(planet, new object[] { null }); i++)
            {
                Call(planet, "Advance", .075f);
                Call(planet, "RefreshPatch", 0f);
            }
            Call(game, "RequestPlanetLanding");
            for (int i = 0; i < 800 && Zone() is "Align" or "Descend"; i++)
                Tick();
        }

        Require(Zone() == "Parked" && Get<float>(game, "shipSpeed") == 0f && Get<float>(game, "valleyAgl") < 4f,
            "The ship could not settle onto a suitable site: " + Get<string>(game, "planetFlightNotice"));
        Vector3 parked = ship.position;
        if (!string.IsNullOrEmpty(pictures))
        {
            Call(game, "FollowTrainingShip", 1f);
            Capture(camera, pictures, "02-landed-kern");
        }
        Call(game, "DisembarkOnPlanet");
        var pilot = Get<Transform>(game, "planetWalker");
        Require(Zone() == "Walking" && pilot != null, "The pilot did not exit beside the ship.");
        var field = GameObject.Find("Керн · посадочное поле");
        Require(field != null && !ShaderUtil.ShaderHasError(field.GetComponent<MeshRenderer>().sharedMaterial.shader) &&
            ship.GetComponentsInChildren<MeshRenderer>().Any(renderer => renderer.name.Contains("graphite hardware")),
            "The landed Kern needs its detailed render model and a compiled safety-field shader.");
        Vector2 mapWalkStart = MapPosition(game, false);
        Vector2 walkStart = Get<Vector2>(game, "planetWalkerOffset");
        float walkYaw = Get<float>(game, "orbitCameraYaw");
        typeof(PlanetStart).GetField("orbitCameraYaw", Instance).SetValue(game, 0f);
        try
        {
            for (int i = 0; i < 65; i++)
                Call(game, "StepPlanetWalk", step, -walkStart.normalized);
        }
        finally
        {
            typeof(PlanetStart).GetField("orbitCameraYaw", Instance).SetValue(game, walkYaw);
        }
        Require(Get<Vector2>(game, "planetWalkerOffset").magnitude is >= .102f and <= .17f &&
            Get<string>(game, "planetFlightNotice") == "Посадочное поле «Керна»",
            "The pilot must stop at the shield ellipse and see its contact feedback.");
        if (!string.IsNullOrEmpty(pictures))
        {
            Call(game, "FollowTrainingShip", 1f);
            Capture(camera, pictures, "04-kern-field-contact");
        }
        Vector3 feet = pilot.position;
        Vector2 start = Get<Vector2>(game, "planetWalkerOffset");
        for (int i = 0; i < 130; i++)
            Tick(start.normalized);
        Require(Vector3.Distance(feet, pilot.position) > .08f && Vector3.Distance(ship.position, parked) < .001f,
            "Walking must move the pilot while leaving the ship parked.");
        Require(Vector2.Distance(MapPosition(game, false), mapWalkStart) > .000003f,
            "The map must move its walking marker independently of the parked ship.");
        if (!string.IsNullOrEmpty(pictures))
        {
            var yawField = typeof(PlanetStart).GetField("orbitCameraYaw", Instance);
            var tiltField = typeof(PlanetStart).GetField("orbitCameraPitch", Instance);
            float yaw = (float)yawField.GetValue(game);
            float tilt = (float)tiltField.GetValue(game);
            Vector3 backToShip = ship.position - pilot.position;
            yawField.SetValue(game, Mathf.Atan2(backToShip.x, backToShip.z) * Mathf.Rad2Deg + 22f);
            tiltField.SetValue(game, 12f);
            Call(game, "FollowTrainingShip", 1f);
            Capture(camera, pictures, "03-on-foot");
            yawField.SetValue(game, yaw);
            tiltField.SetValue(game, tilt);
        }
        Call(game, "BoardPlanetShip");
        Require(Zone() == "Walking", "Boarding should require approaching the ship.");
        for (int i = 0; i < 155 && Get<Vector2>(game, "planetWalkerOffset").magnitude > .27f; i++)
            Tick(-start.normalized);
        Call(game, "BoardPlanetShip");
        Require(Zone() == "Parked" && Get<Transform>(game, "planetWalker") == null, "Boarding did not restore ship controls.");
        Call(game, "TakeOffFromPlanet");
        for (int i = 0; i < 145; i++)
            Tick();
        Require(Zone() == "Flight" && Get<float>(game, "valleyAgl") > 50f && ship == Get<Transform>(game, "trainingShip"),
            "The same Kern must lift off and return to flight.");
        Debug.Log("[Planetary surface] Gradual stop, descent, parked hull, animated pilot, walk, return aboard and takeoff verified.");
    }

    private static string EskinText(PlanetStart game, string property) =>
        (string)typeof(PlanetStart).GetProperty(property, Instance).GetValue(game);

    private static Vector2 MapPosition(PlanetStart game, bool aboard)
    {
        Call(game, "OpenPlanetMap");
        Require(Get<bool>(game, "planetMapOpen"), "Surface mode must be able to open the map.");
        var args = new object[] { 0f, false };
        var coordinates = (Vector2)typeof(PlanetStart).GetMethod("CurrentPlanetMapPosition", Instance).Invoke(game, args);
        typeof(PlanetStart).GetField("planetMapOpen", Instance).SetValue(game, false);
        Require((bool)args[1] == aboard && float.IsFinite((float)args[0]), "Incorrect map marker mode or heading.");
        return coordinates;
    }

    private static IEnumerator CaptureObjectRail(object menu, Array entries, string id, string output, string prefix)
    {
        Directory.CreateDirectory(output);
        EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView", true)).Focus();
        Call(menu, "Reset");
        yield return new WaitForEndOfFrame();
        Rect rail = Get<Rect>(menu, "railHit");
        Require(rail.width > 0 && rail.width <= 44 && Get<Rect>(menu, "listHit") == Rect.zero,
            "A collapsed object menu should occupy only the icon strip.");
        Save("01-collapsed");

        object target = entries.Cast<object>().Single(entry =>
            (string)entry.GetType().GetField("Id", Instance).GetValue(entry) == id);
        Call(menu, "Select", target);
        menu.GetType().GetField("selected", Instance).SetValue(menu, null);
        yield return new WaitForSecondsRealtime(.2f);
        yield return new WaitForEndOfFrame();
        Require(Get<Rect>(menu, "listHit").xMax <= rail.x, "The catalogue should extend left of the icon strip.");
        Save("02-list");

        Call(menu, "Select", target);
        yield return new WaitForSecondsRealtime(.2f);
        yield return new WaitForEndOfFrame();
        Rect actions = Get<Rect>(menu, "actionHit");
        Require(actions.width > 0 && actions.xMax < Get<Rect>(menu, "listHit").xMin,
            "Object actions should appear beside the list, toward the left.");
        Save("03-actions");
        Call(menu, "Reset");

        void Save(string stage)
        {
            var frame = ScreenCapture.CaptureScreenshotAsTexture();
            try
            {
                Require(frame.width >= 640 && frame.height >= 360, "Game view is too small to review the object rail.");
                File.WriteAllBytes(Path.Combine(output, prefix + "-" + stage + ".jpg"), frame.EncodeToJPG(93));
            }
            finally
            {
                Object.Destroy(frame);
            }
        }
    }

    private static IEnumerator CaptureNavigator(PlanetStart game, string output)
    {
        Directory.CreateDirectory(output);
        EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView", true)).Focus();
        Call(game, "OpenPlanetMap");
        typeof(PlanetStart).GetField("nextWeatherUpdate", Instance).SetValue(game, Time.unscaledTime + 20f);
        Call(game, "ApplyColonyWeather", 1440d * .49);
        for (int i = 0; i < 12; i++)
            yield return new WaitForEndOfFrame();
        Save("01-colony-route");

        CharacterController walker = Get<CharacterController>(game, "walker");
        Vector3 original = walker.transform.position;
        var target = new object[3];
        Require((bool)typeof(PlanetStart).GetMethod("TryNavigationGoal", Instance).Invoke(game, target),
            "Navigator capture needs a goal.");
        Vector3 goal = ((Transform)target[0]).position;
        walker.enabled = false;
        walker.transform.position = goal + new Vector3(0, .04f, -1.65f);
        walker.enabled = true;
        yield return new WaitForEndOfFrame();
        Save("02-goal-nearby");
        walker.enabled = false;
        walker.transform.position = original;
        walker.enabled = true;

        typeof(PlanetStart).GetField("planetMapAtlas", Instance).SetValue(game, true);
        yield return new WaitForEndOfFrame();
        Save("03-planet-atlas");
        typeof(PlanetStart).GetField("planetMapAtlas", Instance).SetValue(game, false);
        object academy = Get<IEnumerable>(game, "edenSites").Cast<object>().Single(site =>
            (string)site.GetType().GetField("Id").GetValue(site) == "academy");
        var selected = typeof(PlanetStart).GetField("edenDestination", Instance);
        selected.SetValue(game, academy);
        yield return new WaitForEndOfFrame();
        Require(Get<bool>(game, "routeFound"), "The navigator must show a walkable route to the selected academy.");
        Save("04-academy-route");
        selected.SetValue(game, null);
        Call(game, "ClosePlanetMap");
        typeof(PlanetStart).GetField("nextWeatherUpdate", Instance).SetValue(game, 0f);

        void Save(string name)
        {
            Texture2D frame = ScreenCapture.CaptureScreenshotAsTexture();
            try
            {
                Require(frame.width >= 640 && frame.height >= 360, "Game view is too small to review the navigator.");
                File.WriteAllBytes(Path.Combine(output, name + ".jpg"), frame.EncodeToJPG(94));
            }
            finally
            {
                Object.Destroy(frame);
            }
        }
    }

    private static void CheckPlanetMap(PlanetStart game)
    {
        var location = (Rect)typeof(PlanetStart).GetProperty("HudLocationArea", Instance).GetValue(game);
        Require(!(bool)Call(game, "CanStartLook", location.center), "A tap on the location must be reserved for the map.");
        Call(game, "TogglePlanetMap");
        Require(Get<bool>(game, "planetMapOpen"), "The ground map action must open the navigator.");
        Call(game, "TogglePlanetMap");
        var placeGoal = typeof(PlanetStart).GetMethod("PlaceNavigatorGoal", Static);
        Rect usable = new(0, 0, 240, 130);
        foreach (Vector2 playerPin in new[] { new Vector2(70f, 60f), new Vector2(8f, 8f), new Vector2(230f, 120f) })
        {
            Vector2 actual = playerPin + Vector2.one;
            Vector2 pin = (Vector2)placeGoal.Invoke(null, new object[] { usable, actual, playerPin });
            Vector2 playerMarker = (Vector2)typeof(PlanetStart).GetMethod("PinInside", Static)
                .Invoke(null, new object[] { usable, playerPin });
            Require(usable.Contains(pin) && Vector2.Distance(pin, playerMarker) >= 24f,
                "The goal pin must be visible and separate from the player for a nearby target.");
        }
        Vector2 colony = MapPosition(game, false);
        object walkingMap = Get<object>(game, "colonyMapView");
        var goalArgs = new object[3];
        Require((bool)typeof(PlanetStart).GetMethod("TryNavigationGoal", Instance).Invoke(game, goalArgs)
            && (string)goalArgs[1] == "Мира", "The minimap must use the active quest target.");
        Vector3 player = Get<CharacterController>(game, "walker").transform.position;
        Vector3 goal = ((Transform)goalArgs[0]).position;
        var playerMetres = new Vector2(player.x, player.z);
        var goalMetres = new Vector2(goal.x, goal.z);
        Call(walkingMap, "CentreOn", playerMetres);
        Vector2 centrePoint = Vector2.one * .5f;
        Vector2 goalPoint = (Vector2)Call(walkingMap, "PointAt", goalMetres);
        Require(Vector2.Distance(goalPoint, centrePoint) > .05f && new Rect(0f, 0f, 1f, 1f).Contains(goalPoint),
            "The nearby quest target must be separate from the centred player and visible at walking scale.");
        Call(walkingMap, "ZoomAt", 2f, centrePoint);
        Vector2 enlarged = (Vector2)Call(walkingMap, "PointAt", goalMetres);
        Require(Vector2.Distance(enlarged - centrePoint, (goalPoint - centrePoint) * 2f) < .0001f,
            "Local zoom must double the visible separation without moving the centred player.");
        Call(walkingMap, "Pan", new Vector2(.1f, 0f));
        Require(Vector2.Distance((Vector2)Call(walkingMap, "PointAt", playerMetres), centrePoint) > .09f,
            "Panning must release the player from the centre.");
        Call(walkingMap, "CentreOn", playerMetres);
        Require(Vector2.Distance((Vector2)Call(walkingMap, "PointAt", playerMetres), centrePoint) < .0001f,
            "Player recenter must preserve the walking scale.");
        Call(walkingMap, "ZoomAt", .5f, centrePoint);
        var mapTexture = Get<Texture2D>(game, "planetMapTexture");
        Require(mapTexture.width == 1440 && mapTexture.height == 720 && mapTexture.wrapModeU == TextureWrapMode.Repeat,
            "The complete navigation map and longitude wrapping must be packaged.");
        Require(Vector2.Distance(colony, new Vector2(13.5f, 38.5f)) < .003f,
            "The valley marker must use the existing geo-reference.");
        object chart = Get<object>(game, "planetMapView");
        Vector2 centre = Vector2.one * .5f;
        Vector2 point = new(.75f, .4f);
        Call(chart, "CentreOn", new Vector2(179.9f, 12f));
        Call(chart, "ZoomAt", 16f, centre);
        Call(chart, "CentreOn", new Vector2(179.9f, 12f));
        Vector2 coordinate = (Vector2)Call(chart, "CoordinatesAt", point);
        Require(coordinate.x < -170f && Vector2.Distance((Vector2)Call(chart, "PointAt", coordinate), point) < .0001f,
            "The atlas chart must round-trip points over the date line.");
        Call(chart, "ZoomAt", 1.5f, point);
        Require(Vector2.Distance((Vector2)Call(chart, "PointAt", coordinate), point) < .0001f,
            "Zooming must preserve the geographical point under the gesture.");
        Call(chart, "Pan", new Vector2(.1f, 0f));
        Require(Vector2.Distance((Vector2)Call(chart, "PointAt", coordinate), point) > .08f,
            "Panning must move the chart.");
        Call(chart, "CentreOn", coordinate);
        Require(Vector2.Distance((Vector2)Call(chart, "PointAt", coordinate), centre) < .0001f,
            "Recenter must return the marker to the middle.");
        Call(chart, "ZoomAt", .0001f, centre);
        Call(chart, "CentreOn", Vector2.zero);
        Debug.Log("[New Eden map] Quest target, walking scale, atlas, date line, focal zoom, pan and recenter passed.");
    }

    private static IEnumerator CheckDialogueChannels(PlanetStart game)
    {
        Type feedType = typeof(PlanetStart).Assembly.GetType("EternalGalaxy.ArrivalServer+ChatFeed", true);
        object feed = JsonUtility.FromJson(
            @"{""stream"":""test-dialogues"",""messages"":[
            {""id"":1,""channel"":""system"",""author"":""Система"",""text"":""Проверка уведомлений колонии.""},
            {""id"":2,""channel"":""local"",""author"":""Илья"",""text"":""Подход к космопорту свободен. Контейнеры у площадки готовы к выдаче."",""sentAt"":""2026-12-18T10:00:00Z""},
            {""id"":3,""channel"":""rookies"",""author"":""Ника"",""text"":""Где найти инструктора для первого учебного вылета?""},
            {""id"":4,""channel"":""local"",""author"":""Илья"",""text"":""Предыдущая сводка"",""sentAt"":""2026-12-18T09:30:00Z""}]}", feedType);
        Call(game, "ReadChatFeed", feed);
        Call(game, "ReadChatFeed", feed);
        Array channels = Get<Array>(game, "channelViews");
        var system = History(1);
        var local = History(2);
        var rookies = History(3);
        Require(local.Count == 2 && rookies.Count == 1 && Unread(2) == 2 && Unread(3) == 1 &&
            Contains(system, "Проверка уведомлений колонии.") && !Contains(system, "Подход к космопорту свободен"),
            "The same network feed must not duplicate deliveries or blend channel histories.");
        var firstLine = local[0];
        var lastLine = local[1];
        var sentField = firstLine.GetType().GetField("Sent");
        var sent = (DateTimeOffset)sentField.GetValue(lastLine);
        Require((DateTimeOffset)sentField.GetValue(firstLine) < sent &&
            (string)lastLine.GetType().GetField("Time").GetValue(lastLine) ==
                sent.ToString("dd.MM.yyyy HH:mm", System.Globalization.CultureInfo.InvariantCulture),
            "The newest timestamp must be last and show both local date and time.");

        string output = Application.isBatchMode ? null : Environment.GetEnvironmentVariable("EG_DIALOGUE_CAPTURE_DIR");
        if (output != null)
        {
            Directory.CreateDirectory(output);
            EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView", true)).Focus();
            typeof(PlanetStart).GetField("nextWeatherUpdate", Instance).SetValue(game, Time.unscaledTime + 22f);
            Call(game, "ApplyColonyWeather", 1440d * .49);
            for (int i = 0; i < 12; i++)
                yield return new WaitForEndOfFrame();
            Save("01-unread-channels");
        }

        CharacterController walker = Get<CharacterController>(game, "walker");
        Vector3 previous = walker.transform.position;
        object quests = Get<object>(game, "quests");
        var progress = quests.GetType().GetProperty("Progress");
        int before = (int)progress.GetValue(quests);
        var target = new object[3];
        Require((bool)typeof(PlanetStart).GetMethod("TryNavigationGoal", Instance).Invoke(game, target)
            && (string)target[1] == "Мира", "The dialogue check starts at the initial quest.");
        Transform mira = (Transform)target[0];
        PlaceAt(mira.position - Vector3.forward * 1.15f);
        Call(game, "Interact");
        Require(Get<bool>(game, "chatOpen") && Get<int>(game, "chatChannel") == 0 &&
            Contains(History(0), "Ретранслятор на площади") && !Contains(system, "Ретранслятор на площади замолчал"),
            "NPC dialogue must open in the conversation channel without copying it to System.");
        if (output != null)
        {
            for (int i = 0; i < 3; i++)
                yield return new WaitForEndOfFrame();
            Save("02-mira-conversation");
        }

        Call(game, "SetChatOpen", false);
        Require(Get<object>(game, "activeDialogue") == null && (int)progress.GetValue(quests) == before,
            "Closing the common window must not confirm an unfinished quest.");

        object port = Get<IEnumerable>(game, "edenSites").Cast<object>().Single(site =>
            (string)site.GetType().GetField("Id").GetValue(site) == "spaceport");
        Transform portAnchor = (Transform)port.GetType().GetField("Anchor").GetValue(port);
        PlaceAt(portAnchor.position);
        Call(game, "Interact");
        Require(ReferenceEquals(Get<object>(game, "edenOpen"), port) && Contains(History(0), "выдаётся в Академии ВКС."),
            "The entire spaceport briefing must be preserved in the common transcript.");
        Call(game, "SelectChatChannel", 2);
        Require(ReferenceEquals(Get<object>(game, "edenOpen"), port) && Unread(3) == 1,
            "Changing channels must preserve an active conversation and unrelated unread messages.");
        if (output != null)
        {
            yield return new WaitForEndOfFrame();
            Require(Unread(2) == 0 && Unread(3) == 1, "Only the channel displayed in the game view becomes read.");
            yield return new WaitForEndOfFrame();
            Save("03-local-and-rookies-unread");
        }
        Call(game, "SelectChatChannel", 0);
        if (output != null)
        {
            yield return new WaitForEndOfFrame();
            yield return new WaitForEndOfFrame();
            Save("04-spaceport-window");
        }
        Call(game, "SetChatOpen", false);
        PlaceAt(previous);
        typeof(PlanetStart).GetField("nextWeatherUpdate", Instance).SetValue(game, 0f);
        Debug.Log("[Dialogue channels] Channel isolation, replay deduplication, unread isolation, quest cancel and spaceport transcript passed.");

        IList History(int index) => (IList)channels.GetValue(index).GetType().GetField("Lines").GetValue(channels.GetValue(index));
        int Unread(int index) => (int)channels.GetValue(index).GetType().GetProperty("Unread").GetValue(channels.GetValue(index));
        bool Contains(IList history, string fragment) => history.Cast<object>().Any(line =>
        {
            object message = line.GetType().GetField("Message").GetValue(line);
            return ((string)message.GetType().GetField("text").GetValue(message)).Contains(fragment, StringComparison.Ordinal);
        });

        void PlaceAt(Vector3 position)
        {
            walker.enabled = false;
            walker.transform.position = position + Vector3.up * .05f;
            walker.enabled = true;
        }

        void Save(string name)
        {
            Texture2D frame = ScreenCapture.CaptureScreenshotAsTexture();
            try
            {
                Require(frame.width >= 640 && frame.height >= 360, "Game view is too small to review conversations.");
                File.WriteAllBytes(Path.Combine(output, name + ".jpg"), frame.EncodeToJPG(94));
            }
            finally
            {
                Object.Destroy(frame);
            }
        }
    }
    private static void CheckGroundControls(PlanetStart game)
    {
        Type type = typeof(PlanetStart);
        string[] fields = { "cameraYaw", "cameraTilt", "actorYaw", "walkHeading", "walkingInput", "lookFinger",
            "movementFinger", "movementVelocity", "groundLookButton", "lastGroundLookPoint" };
        object[] saved = fields.Select(name => type.GetField(name, Instance).GetValue(game)).ToArray();
        void Set(string name, object value) => type.GetField(name, Instance).SetValue(game, value);
        try
        {
            Set("cameraYaw", 0f);
            Set("cameraTilt", 0f);
            Set("lookFinger", -1);
            Set("movementFinger", -1);
            var center = new Vector2(500f, 260f);
            var touch = new Touch { fingerId = 4, phase = TouchPhase.Began };
            Call(game, "TrackGroundTouch", touch, center, 1f);
            touch.phase = TouchPhase.Ended;
            touch.deltaPosition = new Vector2(80f, 50f);
            Call(game, "TrackGroundTouch", touch, center, 1f);
            Require(Get<float>(game, "cameraYaw") > 15f && Get<float>(game, "cameraTilt") < -9f &&
                Get<int>(game, "lookFinger") == -1, "The release of a short swipe must apply yaw and pitch.");
            Require((bool)Call(game, "TrackGroundMouse", EventType.MouseDown, 0, center),
                "A desktop drag must capture a press in the playfield.");
            Require((bool)Call(game, "TrackGroundMouse", EventType.MouseUp, 0, center + new Vector2(-80f, 50f)),
                "A desktop drag must capture its release.");
            Require(Mathf.Abs(Mathf.DeltaAngle(Get<float>(game, "cameraYaw"), 0f)) < .1f &&
                Mathf.Abs(Get<float>(game, "cameraTilt")) < .1f, "A short desktop drag must rotate both axes in the opposite direction.");

            var camera = Get<Camera>(game, "view");
            touch.phase = TouchPhase.Began;
            Call(game, "TrackGroundTouch", touch, center, 1f);
            touch.phase = TouchPhase.Moved;
            touch.deltaPosition = new Vector2(0f, 120f);
            Call(game, "TrackGroundTouch", touch, center, 1f);
            Call(game, "Follow", true);
            Vector3 raisedPosition = camera.transform.position;
            float raisedPitch = camera.transform.forward.y;
            touch.phase = TouchPhase.Ended;
            touch.deltaPosition = new Vector2(0f, 600f);
            Call(game, "TrackGroundTouch", touch, center, 1f);
            Call(game, "Follow", true);
            Require(camera.transform.forward.y > Mathf.Sin(68f * Mathf.Deg2Rad) &&
                camera.transform.forward.y > raisedPitch && camera.transform.position.y > Get<Vector3>(game, "cameraPivot").y &&
                Vector3.Distance(camera.transform.position, raisedPosition) < .001f,
                "Looking high into the sky must keep the camera above the pivot and at the same distance.");
            Call(game, "RotateView", new Vector2(0f, -700f));
            Call(game, "Follow", true);
            Require(Get<float>(game, "cameraTilt") == 35f && camera.transform.forward.y < -.5f,
                "The opposite drag must still reach the original downward limit.");
            Set("cameraTilt", 0f);

            Set("walkingInput", false);
            Vector3 first = (Vector3)Call(game, "GroundWalkDirection", Vector2.right);
            Set("actorYaw", -90f);
            Call(game, "FollowGroundHeading", 1f);
            Vector3 held = (Vector3)Call(game, "GroundWalkDirection", Vector2.right);
            Require(Mathf.Abs(Mathf.DeltaAngle(Get<float>(game, "cameraYaw"), 90f)) < 2f &&
                Vector3.Angle(first, held) < .1f, "The camera must follow a turn without steering held movement again.");
            Call(game, "GroundWalkDirection", Vector2.zero);
            Vector3 next = (Vector3)Call(game, "GroundWalkDirection", Vector2.up);
            Require(Vector3.Angle(first, next) < 2f, "A new input must use the current camera direction.");

            Call(game, "ApplyColonyWeather", 1440d * .12);
            Require(Shader.GetGlobalFloat("_ColonyLampStrength") > .95f &&
                Shader.GetGlobalVectorArray("_ColonyLamps").All(lamp => lamp.w > 0) &&
                !ShaderUtil.ShaderHasError(Resources.Load<Shader>("Colony/ColonySurface")),
                "The night cycle must illuminate the registered settlement lights with a valid shader.");
            Call(game, "ApplyColonyWeather", 1440d * .50);
            Require(Shader.GetGlobalFloat("_ColonyLampStrength") < .01f, "Settlement lights must fade out in daylight.");
            Debug.Log("[Ground controls] Quick touch and mouse yaw/pitch, expanded sky view, stable walking heading and day/night lighting passed.");
        }
        finally
        {
            for (int i = 0; i < fields.Length; i++)
                Set(fields[i], saved[i]);
            Call(game, "Follow", true);
            Set("nextWeatherUpdate", 0f);
            Call(game, "UpdateColonyWeather");
        }
    }

    private static void CheckQuestPrompts(PlanetStart game)
    {
        Type questType = Get<object>(game, "quests").GetType();
        object quest = Activator.CreateInstance(questType, nonPublic: true);
        Type place = questType.GetNestedType("Place");
        Type mission = questType.GetNestedType("Mission");
        object Site(string name) => Enum.Parse(place, name);
        string Status(string name) => questType.GetMethod("Status").Invoke(quest, new[] { Enum.Parse(mission, name) }).ToString();
        bool Available(string name) => (bool)questType.GetMethod("Available").Invoke(quest, new[] { Site(name) });
        void Confirm(string name)
        {
            object dialogue = questType.GetMethod("Open").Invoke(quest, new[] { Site(name) });
            dialogue.GetType().GetMethod("Confirm").Invoke(dialogue, null);
        }

        Require(Available("Mira") && !Available("Lev"), "Only the current quest contact should offer a quest conversation.");
        Require(Status("FirstSignal") == "Available" && Status("FieldSamples") == "Locked", "The journal must only offer the unlocked quest.");
        Confirm("Mira");
        Require(!Available("Mira") && Available("Relay"), "The completed conversation must stop offering an interaction.");
        Require(Status("FirstSignal") == "Active", "Accepting the dialogue must move the quest to accepted tasks.");
        Confirm("Relay");
        Require(Available("Mira") && !Available("Relay"), "The prompt must return when the dispatcher is the next objective.");
        Confirm("Mira");
        Require(!Available("Mira") && Available("Lev") && Available("Medic"),
            "After the handoff the technician and optional medic should be available.");
        Require(Status("FirstSignal") == "Completed" && Status("FieldSamples") == "Available", "The next quest must unlock after the handoff.");
        Confirm("Lev");
        questType.GetMethod("Open").Invoke(quest, new[] { Site("SampleOne") });
        object saved = questType.GetProperty("Progress").GetValue(quest);
        quest = Activator.CreateInstance(questType, nonPublic: true);
        questType.GetMethod("Restore").Invoke(quest, new[] { saved });
        Require(Status("FieldSamples") == "Active" && !Available("SampleOne") && Available("SampleTwo"),
            "Restoring the journal must preserve accepted quests and collected samples.");
        questType.GetMethod("Open").Invoke(quest, new[] { Site("SampleTwo") });
        questType.GetMethod("Open").Invoke(quest, new[] { Site("SampleThree") });
        object longDialogue = questType.GetMethod("Open").Invoke(quest, new[] { Site("Lev") });
        FieldInfo active = typeof(PlanetStart).GetField("activeDialogue", Instance);
        object previous = active.GetValue(game);
        try
        {
            active.SetValue(game, longDialogue);
            float actionHeight = (float)Call(game, "ConversationActionsHeight", 285f);
            Require(actionHeight > 36f && actionHeight < 110f,
                $"Lev's long reply button reserved {actionHeight} units for its wrapped label.");
        }
        finally
        {
            active.SetValue(game, previous);
        }
        Debug.Log("[Settlement quests] Interaction prompts follow the current objective and preserve optional medical dialogue.");
    }

    private static void CheckAcademyCourse(PlanetStart game)
    {
        const string progressKey = "new-eden.quest-progress.offline";
        bool hadProgress = PlayerPrefs.HasKey(progressKey);
        int savedProgress = PlayerPrefs.GetInt(progressKey);
        object quests = Get<object>(game, "quests");
        Type questType = quests.GetType();
        int initialProgress = (int)questType.GetProperty("Progress").GetValue(quests);
        void SetProgress(int value) => questType.GetMethod("Restore").Invoke(quests, new object[] { value });
        void QuestAction(string name) => questType.GetMethod(name).Invoke(quests, null);
        Type order = typeof(PlanetStart).GetNestedType("FlightOrder", BindingFlags.NonPublic);
        int Lessons() => (int)questType.GetProperty("LessonsPassed").GetValue(quests);
        bool State(string flag) => (bool)questType.GetProperty(flag).GetValue(quests);
        void SetOrder(string name) => Call(game, "StartFlightOrder", Enum.Parse(order, name));
        void AdvanceUntil(Func<bool> done, string message)
        {
            for (int step = 0; step < 4200 && !done(); step++)
                Call(game, "TickAcademyFlight", 1f / 30f);
            Require(done(), message);
        }

        try
        {
            SetProgress(55);
            QuestAction("EnrollInAcademy");
            Call(game, "StartAcademyFlight", false, 0);
            AdvanceUntil(() => Get<Transform>(game, "trainingShip") != null, "The Cadet must enter training orbit.");
            SetOrder("Approach");
            AdvanceUntil(() => Lessons() == 1, "The approach command must credit the first launch.");
            AdvanceUntil(() => Lessons() == 2, "The approach command must pass all three corridor beacons.");
            SetOrder("Dock");
            AdvanceUntil(() => Get<bool>(game, "stationDocked"), "The automatic corridor must dock the Cadet.");
            Require(Lessons() == 3, "Docking must credit the third lesson.");
            Call(game, "LoadTrainingCargo");
            Require(Get<bool>(game, "trainingCargo"), "The training terminal must load a container.");
            Call(game, "UndockFromMeridian");
            AdvanceUntil(() => Get<object>(game, "dockTransit").ToString() == "None", "The Cadet must leave the dock.");
            SetOrder("Approach");
            var deliver = typeof(PlanetStart).GetProperty("CanDeliverTrainingCargo", Instance);
            AdvanceUntil(() => (bool)deliver.GetValue(game), "The approach must reach the cargo buoy at delivery speed.");
            Rect cargoAction = (Rect)typeof(PlanetStart).GetProperty("AcademyFlightActionArea", Instance).GetValue(game);
            Rect chatDock = (Rect)typeof(PlanetStart).GetProperty("ChatDockArea", Instance).GetValue(game);
            Rect location = (Rect)typeof(PlanetStart).GetProperty("HudLocationArea", Instance).GetValue(game);
            Vector2 route = (Vector2)Call(game, "FlightToolCenter", 0);
            Vector2 map = (Vector2)Call(game, "FlightToolCenter", 1);
            Vector2 help = (Vector2)Call(game, "FlightToolCenter", 2);
            Require(route.x == map.x && map.x == help.x && route.y > location.yMax && route.y < map.y && map.y < help.y &&
                !(bool)Call(game, "CanStartOrbitLook", location.center) &&
                !(bool)Call(game, "CanStartOrbitLook", route) && !(bool)Call(game, "CanStartOrbitLook", map) &&
                !(bool)Call(game, "CanStartOrbitLook", help),
                "The orbital location and the vertical flight toolbar must own their pointer input.");
            Require(cargoAction.xMin == chatDock.xMin && cargoAction.yMax < chatDock.yMin &&
                !(bool)Call(game, "CanStartOrbitLook", cargoAction.center) &&
                (bool)Call(game, "CanStartOrbitLook", new Vector2(700f, 317f)),
                "The cargo action must sit above the chat dock and must not capture presses in the surrounding playfield.");
            Call(game, "DeliverTrainingCargo");
            Require(Lessons() == 4, "Delivering the container must credit the freight lesson.");
            Call(game, "SelectOrbitalDestination", 3);
            SetOrder("Approach");
            AdvanceUntil(() => State("AcademyDebriefDue"), "The Selena approach must complete the navigation lesson.");
            Call(game, "EndAcademyFlight");
            Require(!Get<bool>(game, "inAcademyFlight") && Lessons() == 5,
                "Returning to the Academy must preserve all five lessons.");
            QuestAction("ConfirmAcademyDebrief");
            Require(State("CadetReturnDue"), "The debrief must permit returning the Cadet to Ray.");
            QuestAction("ReturnCadet");
            Require(State("CadetReturned"), "Returning the Cadet must finish the course.");
            Debug.Log("[Academy course] All five lessons, debrief and Cadet return passed.");
        }
        finally
        {
            if (Get<bool>(game, "inAcademyFlight"))
                Call(game, "EndAcademyFlight");
            SetProgress(initialProgress);
            Call(game, "RefreshQuestWorldState");
            if (hadProgress)
                PlayerPrefs.SetInt(progressKey, savedProgress);
            else
                PlayerPrefs.DeleteKey(progressKey);
            PlayerPrefs.Save();
        }
    }

    private static IEnumerator CheckEskinCargoContracts(PlanetStart game)
    {
        Type gameType = typeof(PlanetStart);
        FieldInfo localService = gameType.GetField("offlineKern", Instance);
        FieldInfo serviceState = gameType.GetField("kernState", Instance);
        object previousService = localService.GetValue(game);
        object previousState = serviceState.GetValue(game);
        object service = Activator.CreateInstance(localService.FieldType, nonPublic: true);
        object state = service.GetType().GetProperty("State", Instance).GetValue(service);
        var routes = Get<List<(string Destination, int Seconds)>>(game, "eskinCargoRoutes");
        localService.SetValue(game, service);
        try
        {
            state.GetType().GetField("shipId").SetValue(state, "test-kern");
            state.GetType().GetField("shipStatus").SetValue(state, "OPERATIONAL");
            state.GetType().GetField("locationId").SetValue(state, "NE-CITY-001");
            state.GetType().GetField("cargoLocation").SetValue(state, "NE-CITY-002");
            state.GetType().GetField("trip").SetValue(state, null);
            yield return game.StartCoroutine((IEnumerator)Call(game, "RefreshEskinContracts"));
            Require(routes.Count == 0, "A container at another settlement must not have available cargo routes.");
            state.GetType().GetField("cargoLocation").SetValue(state, "NE-CITY-001");
            yield return game.StartCoroutine((IEnumerator)Call(game, "RefreshEskinContracts"));
            Require(routes.Count == 14 && routes.Contains(("MERIDIAN_APPROACH", 22)),
                "The board must list actual reachable destinations and their courier times.");
            Debug.Log("[Eskin contracts] Available cargo routes follow the issued ship and current container location.");
        }
        finally
        {
            routes.Clear();
            localService.SetValue(game, previousService);
            serviceState.SetValue(game, previousState);
        }
    }

    private static void CheckWoodlandWindMesh()
    {
        Type meshType = typeof(PlanetStart).GetNestedType("WoodlandMesh", BindingFlags.NonPublic);
        Vector3 root = new(7f, 2f, -3f);
        foreach (bool broadleaf in new[] { false, true })
        foreach (float height in new[] { .12f, 8f })
        {
            object woodland = Activator.CreateInstance(meshType, nonPublic: true);
            Call(woodland, "Tree", root, height, broadleaf, new System.Random(15), true);
            var mesh = (Mesh)Call(woodland, "Build", "Woodland wind regression");
            try
            {
                var wind = new List<Vector2>();
                mesh.GetUVs(1, wind);
                Vector3[] vertices = mesh.vertices;
                Color[] tints = mesh.colors;
                Require(wind.Count == vertices.Length && Mathf.Approximately(wind[0].y, 0f),
                    "The tree trunk should be planted at its base.");
                Require(Mathf.Abs(wind[20].y - height) < .00001f && Array.Exists(tints, tint => tint.a > .9f),
                    "The trunk tip and crown must both follow the shared tree sway.");
                for (int i = 0; i < vertices.Length; i++)
                {
                    Require(wind[i].x == wind[0].x &&
                        Mathf.Abs(wind[i].y - Mathf.Max(0, vertices[i].y - root.y)) < .00001f,
                        "Bark and foliage separated into different wind fields.");
                }
            }
            finally
            {
                Object.Destroy(mesh);
            }
        }
        Debug.Log("[Woodland] Shared trunk, branches and crown sway passed for both terrain scales and species.");
    }

    private static IEnumerator Scenario(PlanetStart game)
    {
        CheckWoodlandWindMesh();
        var server = typeof(PlanetStart).Assembly.GetType("EternalGalaxy.ArrivalServer", throwOnError: true);
        string endpoint = Environment.GetEnvironmentVariable("EG_HELIOS_TEST_ENDPOINT") ?? "http://127.0.0.1:17881";
        server.GetField("endpoint", Static).SetValue(null, endpoint);
        server.GetField("serverIdentity", Static).SetValue(null, "HeliosSurveyPlayModeValidation");
        string signInError = null;
        bool signedIn = false;
        yield return game.StartCoroutine((IEnumerator)server.GetMethod("RegisterByNickname", Static).Invoke(null,
            new object[] { "HeliosSurveyValidation", (Action)(() => signedIn = true),
                (Action<string>)(error => signInError = error) }));
        Require(signedIn, "Alpha sign-in failed: " + signInError);

        if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("EG_HELIOS_TEST_ENDPOINT")))
        {
            yield return ConnectTestPilot(game, server, endpoint);
            if (Environment.GetEnvironmentVariable("EG_MERIDIAN_FREIGHT_ONLINE") == "1")
            {
                deadline = EditorApplication.timeSinceStartup + 115;
                yield return game.StartCoroutine(CheckMeridianFreightOnServer(game));
                yield break;
            }
        }
        else
            Call(game, "Spawn");
        string valleyOutput = Environment.GetEnvironmentVariable("EG_VALLEY_CAPTURE_DIR");
        if (!string.IsNullOrEmpty(valleyOutput))
            CheckValley(game, Get<Camera>(game, "view"), valleyOutput);
        Call(game, "StartAcademyFlight", false, 0);
        float flightUntil = Time.realtimeSinceStartup + 20;
        while (Get<object>(game, "trainingShip") == null && Time.realtimeSinceStartup < flightUntil)
            yield return null;
        var cadet = Get<Transform>(game, "trainingShip");
        var camera = Get<Camera>(game, "view");
        Require(cadet != null && camera.enabled, "Training flight never reached its orbital scene.");
        Require(Object.FindObjectsByType<MeridianStationVisual>(FindObjectsSortMode.None).Length == 1,
            "The detailed station is missing from the training flight.");
        Debug.Log("[Helios acceptance] Training Cadet and detailed station reached in running PlanetStart.");

        string stationOutput = Environment.GetEnvironmentVariable("EG_MERIDIAN_CAPTURE_DIR");
        string starlightOutput = Environment.GetEnvironmentVariable("EG_STARLIGHT_CAPTURE_DIR");
        if (!string.IsNullOrEmpty(stationOutput))
            Capture(camera, stationOutput, "07-training-flight");

        yield return CheckDockedHangar(game, cadet, camera);

        Vector3 positionBeforeSurvey = cadet.localPosition;
        yield return game.StartCoroutine((IEnumerator)Call(game, "OpenOrbitalTerrain"));
        yield return null;
        var terrain = Object.FindFirstObjectByType<NewEdenOrbitalVisualSlice>();
        Require(terrain != null && terrain.CloudsVisible && terrain.AtmosphereVisible && !camera.enabled,
            "The additive terrain presentation or its camera isolation failed.");
        int visibleMeshes = terrain.GetComponentsInChildren<MeshRenderer>().Length;
        Require(visibleMeshes >= 9, "The four-continent DEM meshes or optical shells are missing.");
        var surface = Array.Find(terrain.GetComponentsInChildren<MeshRenderer>(),
            renderer => renderer.sharedMaterial.HasProperty("_Climate"));
        var climate = surface?.sharedMaterial.GetTexture("_Climate");
        Require(climate != null && climate.width == 360 && climate.height == 180,
            "The New Eden orbital materials did not bind the climate raster.");
        Debug.Log($"[Helios acceptance] Planetary DEM, clouds and atmosphere live, {visibleMeshes} mesh renderers.");
        if (!string.IsNullOrEmpty(starlightOutput))
            Capture(FindSurveyCamera(terrain), starlightOutput, "04-new-eden");
        yield return CheckSettlements(terrain);
        Scene terrainScene = terrain.gameObject.scene;
        yield return game.StartCoroutine((IEnumerator)Call(game, "CloseOrbitalTerrain", terrainScene));
        Require(camera.enabled && !terrainScene.isLoaded, "Flight camera was not restored.");
        Require((cadet.localPosition - positionBeforeSurvey).sqrMagnitude < 0.0001f,
            "Survey displaced the training ship.");

        Call(game, "OpenSystemSurvey");
        GameObject surveyObject = GameObject.Find("Helios server survey");
        var survey = surveyObject.GetComponent(typeof(PlanetStart).Assembly.GetType("EternalGalaxy.HeliosSurvey"));
        var models = Get<Dictionary<string, Transform>>(survey, "models");
        float surveyUntil = Time.realtimeSinceStartup + 20;
        while (!models.ContainsKey("MERIDIAN") && Time.realtimeSinceStartup < surveyUntil)
            yield return null;

        Require(models.Count >= 14 && models.ContainsKey("Planet_2") && models.ContainsKey("Star_C"),
            "The running client did not receive and draw the complete server body list.");
        Require(survey.GetComponentsInChildren<LineRenderer>(true).Length == models.Count + 8,
            "Canonical orbits or the four belt bands are missing.");
        Camera surveyCamera = Get<Camera>(survey, "view");
        IEnumerator starlightChecks = CheckStarlight(survey, surveyCamera, models, starlightOutput);
        while (starlightChecks.MoveNext())
            yield return starlightChecks.Current;
        Call(survey, "Inspect", "Moon_2_1");
        yield return null;
        yield return null;
        int visibleBodies = 0;
        foreach (Transform model in models.Values)
            if (model.gameObject.activeSelf)
                visibleBodies++;
        Require(visibleBodies == 1 && models["Moon_2_1"].gameObject.activeSelf,
            "The close-up did not isolate the selected moon.");
        Require(models["Moon_2_1"].GetComponent<MeshFilter>().sharedMesh.vertexCount > 3000,
            "The selected moon does not have a detailed surface mesh.");
        Debug.Log("[Helios acceptance] Isolated lunar inspection and climate raster verified.");
        var station = models["MERIDIAN"].GetComponent<MeridianStationVisual>();
        if (!string.IsNullOrEmpty(starlightOutput))
            Capture(surveyCamera, starlightOutput, "03-selena");
        yield return CheckMeridian(survey, station, surveyCamera, camera);
        Call(survey, "FocusOn", "MERIDIAN", 11f, false);
        yield return new WaitForSecondsRealtime(1.0f);
        Vector3 earthBefore = models["Planet_2"].localPosition;
        yield return new WaitForSecondsRealtime(2.0f);
        Require(Vector3.Distance(earthBefore, models["Planet_2"].localPosition) > 0.00001f,
            "The local server frame did not visibly advance relative to Meridian.");
        Require(models["MERIDIAN"].GetComponent<MeridianStationVisual>() != null,
            "The authoritative station marker lacks the toroidal station model.");
        Debug.Log($"[Helios acceptance] Live authenticated snapshot drew {models.Count} bodies, virtual station and four belts. Motion verified.");

        Call(survey, "Inspect", "MERIDIAN");
        Call(survey, "OpenHangar");
        yield return null;
        Require(Get<bool>(game, "hangarPreview") && !Get<bool>(game, "stationDocked") && !camera.enabled,
            "The public station inspection did not open the hangar preview.");
        Call(game, "CloseMeridianHangarPreview");
        yield return null;
        var returnedRoot = GameObject.Find("Helios server survey");
        var returnedSurvey = returnedRoot?.GetComponent(survey.GetType());
        float restoreUntil = Time.realtimeSinceStartup + 10f;
        while (returnedSurvey != null && Get<string>(returnedSurvey, "detail") != "MERIDIAN"
            && Time.realtimeSinceStartup < restoreUntil)
            yield return null;
        Require(returnedSurvey != null && Get<string>(returnedSurvey, "detail") == "MERIDIAN",
            "The preview did not return to Meridian's inspection view.");
        Object.Destroy(returnedRoot);
        Call(game, "RestoreFlightView");
        Call(game, "EndAcademyFlight");
        Require(camera.enabled && !Get<bool>(game, "inAcademyFlight"), "Training return failed.");
        Debug.Log("[Helios acceptance] Training return and camera restoration confirmed.");

        string kernOutput = Environment.GetEnvironmentVariable("EG_KERN_CAPTURE_DIR");
        if (!string.IsNullOrEmpty(kernOutput))
        {
            IEnumerator sandbox = CheckKernSandbox(game, server, kernOutput);
            while (sandbox.MoveNext())
                yield return sandbox.Current;
        }
    }

    private static IEnumerator CheckMeridianFreightOnServer(PlanetStart game)
    {
        float speed = Time.timeScale;
        bool CompletedLeg()
        {
            object trip = Get<object>(game, "kernState")?.GetType().GetField("trip")?.GetValue(Get<object>(game, "kernState"));
            return (string)trip?.GetType().GetField("status")?.GetValue(trip) == "ARRIVED";
        }

        try
        {
            Time.timeScale = .025f;
            yield return game.StartCoroutine((IEnumerator)Call(game, "KernRequest", "claim", null));
            object service = Get<object>(game, "kernState");
            string shipId = (string)service?.GetType().GetField("shipId")?.GetValue(service);
            Require(!string.IsNullOrEmpty(shipId), "The test server did not issue the Kern.");
            typeof(PlanetStart).GetField("kernDestination", Instance).SetValue(game, "MERIDIAN_APPROACH");
            Call(game, "DispatchKern", true);
            float until = Time.realtimeSinceStartup + 32f;
            while (!CompletedLeg() && Time.realtimeSinceStartup < until)
                yield return null;
            Require(CompletedLeg() && Get<object>(game, "valleyFlightPhase").ToString() == "Lift" &&
                !Get<bool>(game, "freightDockRequested"),
                "The network leg must finish during the slow lift without making any docking request.");

            IEnumerator ReadOverview() => (IEnumerator)Call(game, "RefreshMeridianEgo");
            object ActiveOrder(object item) => item?.GetType().GetProperty("ActiveOrder", Instance)?.GetValue(item);
            yield return game.StartCoroutine(ReadOverview());
            var before = Get<Array>(game, "meridianShips");
            Require(before != null && before.Length == 1 && ActiveOrder(before.GetValue(0)) == null,
                "The station must have no active docking order before orbital insertion.");

            var hull = Get<Transform>(game, "trainingShip");
            string output = Environment.GetEnvironmentVariable("EG_MERIDIAN_FREIGHT_CAPTURE_DIR");
            var camera = Get<Camera>(game, "view");
            var sampled = new HashSet<string>();
            Time.timeScale = 4f;
            until = Time.realtimeSinceStartup + 55f;
            while (!Get<bool>(game, "stationDocked") && Time.realtimeSinceStartup < until)
            {
                string phase = Get<object>(game, "valleyFlightPhase").ToString();
                if (Get<object>(game, "dockTransit").ToString() == "Arrival")
                    phase = "Dock";
                if (Get<bool>(game, "freightDockRequested"))
                    Require(phase is "FreightOrbit" or "FreightApproach" or "Dock",
                        "EGO started a network docking request before orbit.");
                if (!string.IsNullOrEmpty(output) && Get<float>(game, "valleyFlightElapsed") > 1f && sampled.Add(phase))
                    Capture(camera, output, phase);
                yield return null;
            }
            Require(Get<bool>(game, "stationDocked") && Get<Transform>(game, "trainingShip") == hull &&
                Get<string>(game, "freightDockedShip") == shipId, "The network clearance did not lead to the hangar with the same Kern.");
            yield return game.StartCoroutine(ReadOverview());
            var after = Get<Array>(game, "meridianShips");
            object order = after?.Length == 1 ? ActiveOrder(after.GetValue(0)) : null;
            Require((string)order?.GetType().GetField("status")?.GetValue(order) == "DOCKED",
                "The server must confirm DOCKED for the same flight.");
            if (!string.IsNullOrEmpty(output))
            {
                var hangar = Get<object>(game, "dockedHangar");
                Capture((Camera)hangar.GetType().GetProperty("Camera", Instance).GetValue(hangar), output, "Hangar");
            }
            Debug.Log("[Meridian freight online] No order before orbit. EGO obtained server clearance and the registry confirmed DOCKED.");
            yield return game.StartCoroutine((IEnumerator)Call(game, "DepartMeridianFreight"));
            Require(!Get<bool>(game, "stationDocked") && Get<string>(game, "freightDockedShip") == null,
                "The client did not await real departure clearance.");
            Call(game, "EndAcademyFlight");
            Debug.Log("[Meridian freight online] Server-authoritative departure verified.");
        }
        finally
        {
            Time.timeScale = speed;
        }
    }

    private static IEnumerator CheckContinuousMeridianFreight(PlanetStart game)
    {
        const string key = "new-eden.offline.kern-service.v1";
        string previous = PlayerPrefs.GetString(key, "");
        PlayerPrefs.DeleteKey(key);
        typeof(PlanetStart).GetField("offlineKern", Instance).SetValue(game, null);

        string output = Environment.GetEnvironmentVariable("EG_MERIDIAN_FREIGHT_CAPTURE_DIR");
        string Phase() => Get<object>(game, "valleyFlightPhase").ToString();
        void CapturePhase(Camera camera, string name)
        {
            if (!string.IsNullOrEmpty(output))
                Capture(camera, output, name);
        }

        try
        {
            yield return game.StartCoroutine((IEnumerator)Call(game, "KernRequest", "claim", null));
            typeof(PlanetStart).GetField("kernDestination", Instance).SetValue(game, "MERIDIAN_APPROACH");
            Call(game, "DispatchKern", true);
            yield return null;
            var hull = Get<Transform>(game, "trainingShip");
            var camera = Get<Camera>(game, "view");
            Require(Phase() == "Lift" && hull != null && hull.name.Contains("INDUSTRIAL_KERN"),
                "Dispatch did not launch the Kern model from the valley.");

            object service = Get<object>(game, "offlineKern");
            Call(service, "Refresh", DateTimeOffset.UtcNow.ToUnixTimeSeconds() + 60);
            yield return new WaitForSecondsRealtime(1.5f);
            Require(!Get<bool>(game, "freightDockRequested") && Get<string>(game, "freightDockStatus") == null,
                "A completed server leg must not trigger docking during lift or climb.");
            Call(game, "FollowTrainingShip", .5f);
            CapturePhase(camera, "01-takeoff");

            if (Phase() == "Lift")
                Call(game, "TickValleyFlight", 1.8f);
            Require(Phase() == "Ascent", "The lift must transition to climb.");
            Call(game, "TickValleyFlight", 6.2f);
            Call(game, "FollowTrainingShip", .5f);
            CapturePhase(camera, "02-climb");
            float elapsed = Get<float>(game, "valleyFlightElapsed");
            Call(game, "TickValleyFlight", Mathf.Max(0, 8.49f - elapsed));
            Call(game, "FollowTrainingShip", .2f);
            Vector3 position = hull.position;
            Vector3 viewpoint = camera.transform.position;
            Call(game, "TickValleyFlight", .02f);
            Require(Phase() == "FreightTransit" && Get<Transform>(game, "trainingShip") == hull &&
                Vector3.Distance(hull.position, position) < .15f && camera.transform.position == viewpoint &&
                camera.enabled && Get<object>(game, "activeSystemSurvey") == null,
                "Space handoff must preserve the hull, camera and world pose without an atlas cut.");

            var earth = Get<Transform>(game, "orbit").Find("Новая Эдем");
            Require(earth != null, "Freight uses the same visible planet as its orbital center.");
            for (int i = 0; i < 100; i++)
            {
                Call(game, "TickValleyFlight", .1f);
                Call(game, "FollowTrainingShip", .1f);
                Require(Vector3.Distance(hull.position, earth.position) >= 137f, "Freight transfer intersects New Eden.");
                if (i == 52)
                    CapturePhase(camera, "03-transfer");
            }
            if (Phase() == "FreightTransit")
                Call(game, "TickValleyFlight", .05f);
            Require(Phase() == "FreightOrbit" && !Get<bool>(game, "freightDockRequested"),
                "The visual orbit must be established before the request.");
            Vector3 before = hull.position - earth.position;
            Call(game, "TickValleyFlight", 1f);
            Vector3 after = hull.position - earth.position;
            Require(Mathf.Abs(before.magnitude - after.magnitude) < .01f &&
                Vector3.Angle(before, after) > 16f && Mathf.Abs(after.y) < .01f,
                "Orbital motion must stay at a fixed radius around New Eden's center.");
            Call(game, "FollowTrainingShip", .5f);
            CapturePhase(camera, "04-new-eden-orbit");

            float until = Time.realtimeSinceStartup + 5f;
            while (Get<string>(game, "freightDockStatus") != "DOCKED" && Time.realtimeSinceStartup < until)
                yield return null;
            Require(Get<bool>(game, "freightDockRequested") && Get<string>(game, "freightDockStatus") == "DOCKED",
                "EGO did not obtain offline clearance automatically after insertion.");
            for (int i = 0; i < 430 && Phase() != "None"; i++)
            {
                Call(game, "TickValleyFlight", .08f);
                Call(game, "FollowTrainingShip", .08f);
                Require(Vector3.Distance(hull.position, earth.position) >= 137f,
                    "The orbital exit or docking approach intersects New Eden.");
            }
            Require(Get<object>(game, "dockTransit").ToString() == "Arrival",
                "Cleared approach did not connect to the docking corridor.");
            for (int i = 0; i < 91 && !Get<bool>(game, "stationDocked"); i++)
            {
                Call(game, "TickDockCorridor", .1f);
                Call(game, "FollowTrainingShip", .1f);
                if (i == 35)
                    CapturePhase(camera, "05-docking");
            }
            var hangar = Get<object>(game, "dockedHangar");
            Require(Get<bool>(game, "stationDocked") && hangar != null &&
                Get<Transform>(game, "trainingShip") == hull && Get<string>(game, "meridianFreightTrip") == null,
                "Automatic docking did not finish in the Meridian hangar.");
            Call(game, "EndAcademyFlight");
            yield return null;
            Debug.Log("[Meridian freight] Lift, climb, same hull and camera, planet-centered orbit, EGO gating and automatic docking passed.");
        }
        finally
        {
            typeof(PlanetStart).GetField("offlineKern", Instance).SetValue(game, null);
            if (previous.Length == 0)
                PlayerPrefs.DeleteKey(key);
            else
                PlayerPrefs.SetString(key, previous);
        }
    }

    private static IEnumerator CheckKernSandbox(PlanetStart game, Type server, string output)
    {
        const string key = "new-eden.offline.kern-service.v1";
        string previous = PlayerPrefs.GetString(key, "");
        PlayerPrefs.DeleteKey(key);
        var offlineMode = server.GetProperty("OfflineMode", Static);
        offlineMode.SetValue(null, true);
        try
        {
            Call(game, "OpenKernDispatcher", new object[] { null });
            yield return game.StartCoroutine((IEnumerator)Call(game, "KernRequest", "claim", null));
            object state = Get<object>(game, "kernState");
            string starter = (string)state.GetType().GetField("shipId").GetValue(state);
            Require(!string.IsNullOrEmpty(starter), "Offline Kern claim did not create a hull.");
            game.GetType().GetField("kernDestination", Instance).SetValue(game, "NE-CITY-002");
            Call(game, "DispatchKern", true);
            float waitUntil = Time.realtimeSinceStartup + 6;
            while (Get<object>(game, "kernRideTerrain") == null && Time.realtimeSinceStartup < waitUntil)
                yield return null;
            var terrain = Get<object>(game, "kernRideTerrain");
            var ride = Get<Transform>(game, "kernRideShip");
            var camera = Get<Camera>(game, "view");
            Require(terrain != null && ride != null && camera.enabled &&
                (int)terrain.GetType().GetProperty("PatchRevision", Instance).GetValue(terrain) > 0 && camera.transform.position.y > ride.position.y &&
                Vector3.Dot(camera.transform.position - ride.position, ride.forward) < 0f,
                "The route must open a terrain camera behind and above Kern.");
            PropertyInfo up = terrain.GetType().GetProperty("Up", Instance);
            Vector3 routeStart = (Vector3)up.GetValue(terrain);
            for (int i = 0; i < 10; i++)
                yield return null;
            Require(Vector3.Distance(routeStart, (Vector3)up.GetValue(terrain)) > 1e-6f,
                "The camera route did not advance over geographic terrain.");
            Capture(camera, output, "01-planetary-courier");

            object localService = Get<object>(game, "offlineKern");
            MethodInfo refresh = localService.GetType().GetMethod("Refresh", Instance);
            long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            refresh.Invoke(localService, new object[] { now + 30 });
            waitUntil = Time.realtimeSinceStartup + 5;
            NewEdenOrbitalVisualSlice cityMap = null;
            while (Time.realtimeSinceStartup < waitUntil)
            {
                cityMap = Object.FindFirstObjectByType<NewEdenOrbitalVisualSlice>();
                if (cityMap?.ActiveSettlementId == "NE-CITY-002")
                    break;
                yield return null;
            }
            Require(cityMap != null && cityMap.ActiveSettlementId == "NE-CITY-002" && cityMap.RegionalBuildingCount > 40
                && Get<object>(game, "kernRideTerrain") == null,
                "Arrival did not close the ride camera and open Asterion's inhabited regional scene.");
            Capture(FindSurveyCamera(cityMap), output, "02-asterion");
            object regional = Get<object>(cityMap, "regionalView");
            Call(regional, "ToggleStreet");
            yield return null;
            yield return null;
            Require((int)regional.GetType().GetProperty("VisibleResidents", Instance).GetValue(regional) > 0,
                "Asterion street had no animated residents.");
            Capture(FindSurveyCamera(cityMap), output, "03-asterion-street");

            Call(game, "OpenKernDispatcher", "MERIDIAN_APPROACH");
            Call(game, "DispatchKern", true);
            refresh.Invoke(localService, new object[] { DateTimeOffset.UtcNow.ToUnixTimeSeconds() + 19 });
            Component review = null;
            waitUntil = Time.realtimeSinceStartup + 8;
            while (Time.realtimeSinceStartup < waitUntil)
            {
                var root = GameObject.Find("Helios server survey");
                review = root?.GetComponent(typeof(PlanetStart).Assembly.GetType("EternalGalaxy.HeliosSurvey", true));
                if (review != null && Get<Transform>(review, "routeMarker")?.gameObject.activeSelf == true)
                    break;
                yield return null;
            }
            Require(review != null && Get<bool>(review, "offline") &&
                Get<Dictionary<string, Transform>>(review, "models").Count >= 14 &&
                Get<Transform>(review, "routeMarker")?.gameObject.activeSelf == true,
                "The offline epoch and orbital freight scene did not open from the city flight.");
            Capture(Get<Camera>(review, "view"), output, "04-system-courier");
            refresh.Invoke(localService, new object[] { DateTimeOffset.UtcNow.ToUnixTimeSeconds() + 100 });
            waitUntil = Time.realtimeSinceStartup + 6;
            while (Get<string>(review, "detail") != "MERIDIAN" && Time.realtimeSinceStartup < waitUntil)
                yield return null;
            Require(Get<string>(review, "detail") == "MERIDIAN" &&
                (int)state.GetType().GetField("deliveries").GetValue(state) == 2,
                "The system delivery did not arrive at Meridian.");
            Call(game, "CloseKernSystemView");
            Call(localService, "SimulateLoss");
            Call(localService, "Claim");
            Require((string)state.GetType().GetField("shipId").GetValue(state) != starter &&
                (string)state.GetType().GetField("cargoLocation").GetValue(state) == "MERIDIAN_APPROACH",
                "Offline replacement restored cargo or reused the lost hull.");
            Call(game, "StartKernTestFlight");
            waitUntil = Time.realtimeSinceStartup + 11;
            while (Get<Transform>(game, "trainingShip") == null && Time.realtimeSinceStartup < waitUntil)
                yield return null;
            var hull = Get<Transform>(game, "trainingShip");
            Require(hull != null && hull.name.Contains("INDUSTRIAL_KERN") &&
                hull.GetComponentsInChildren<MeshRenderer>().Length >= 8,
                "The physical offline flight used the wrong ship model.");
            Call(game, "TickValleyFlight", 1.8f);
            Call(game, "BeginMeridianTransfer");
            Call(game, "TickValleyFlight", 8.5f);
            Call(game, "TickValleyFlight", 14f);
            Call(game, "SelectOrbitalDestination", 3);
            Capture(Get<Camera>(game, "view"), output, "05-offline-free-flight");
            Vector3 positionBeforeWarp = hull.localPosition;
            Call(game, "StartWarp", 35);
            waitUntil = Time.realtimeSinceStartup + 6;
            while (Vector3.Distance(positionBeforeWarp, hull.localPosition) < 20 &&
                Time.realtimeSinceStartup < waitUntil)
                yield return null;
            Require(Vector3.Distance(positionBeforeWarp, hull.localPosition) >= 20,
                "The offline ship was visible but could not travel toward Selena.");
            Call(game, "EndAcademyFlight");
            Debug.Log("[Kern sandbox] Free claim and replacement, moving relief corridor, Asterion street, orbital delivery and manual offline flight passed.");
        }
        finally
        {
            if (previous.Length == 0)
                PlayerPrefs.DeleteKey(key);
            else
                PlayerPrefs.SetString(key, previous);
            PlayerPrefs.Save();
            offlineMode.SetValue(null, false);
        }
    }

    private static IEnumerator CheckRiversideRoute(PlanetStart game)
    {
        Transform valley = GameObject.Find("New Eden · Arrival Outpost").transform;
        Transform riverside = valley.Find("New Eden · Riverside terraces");
        var glass = riverside.Find("Riverside · greenhouse glass").GetComponent<Renderer>();
        Require(!ShaderUtil.ShaderHasError(glass.sharedMaterial.shader), "The greenhouse glass shader has a compile error.");

        float deadline = Time.realtimeSinceStartup + 20f;
        while (Get<AsyncOperation>(game, "groundBake") != null && Time.realtimeSinceStartup < deadline)
        {
            Call(game, "UpdateGroundRoute");
            yield return null;
        }
        var filter = Get<UnityEngine.AI.NavMeshQueryFilter>(game, "groundFilter");
        var expected = new[]
        {
            new Vector3(40.3f, 1.15f, 10.1f), new Vector3(29.5f, 1.7f, 13.6f),
            new Vector3(-12f, .12f, -13.6f)
        };
        var route = new UnityEngine.AI.NavMeshPath();
        for (int i = 1; i < expected.Length; i++)
        {
            bool foundStart = UnityEngine.AI.NavMesh.SamplePosition(expected[i - 1], out var start, 1.2f, filter);
            bool foundFinish = UnityEngine.AI.NavMesh.SamplePosition(expected[i], out var finish, 1.2f, filter);
            Require(foundStart && foundFinish &&
                UnityEngine.AI.NavMesh.CalculatePath(start.position, finish.position, filter, route) &&
                route.status == UnityEngine.AI.NavMeshPathStatus.PathComplete,
                $"Riverside foot route is disconnected between {expected[i - 1]} and {expected[i]}.");
        }
        Debug.Log("[Riverside] Glass shader and connected pedestrian navigation from the river through the garden to the academy.");
    }
    private static void CheckValley(PlanetStart game, Camera camera, string output)
    {
        Transform valley = GameObject.Find("New Eden · Arrival Outpost").transform;
        var river = valley.Find("New Eden winding valley river").GetComponent<MeshFilter>().sharedMesh;
        Vector3[] banks = river.vertices;
        float widest = 0;
        float narrowest = float.MaxValue;
        for (int i = 0; i < banks.Length; i += 2)
        {
            float width = banks[i + 1].x - banks[i].x;
            widest = Mathf.Max(widest, width);
            narrowest = Mathf.Min(narrowest, width);
            float riverCenter = (banks[i].x + banks[i + 1].x) * .5f;
            Require(PlanetStart.ExportTerrainHeight(riverCenter, banks[i].z) < banks[i].y - .45f,
                "The visible water covered a raised section of its channel.");
            if (i > 0)
                Require(banks[i].y > banks[i - 2].y, "The river profile was not monotonic.");
        }
        Require(widest > narrowest * 1.65f, "The river does not widen at the backwater.");

        int stands = 0;
        int forestVertices = 0;
        int shadowCasters = 0;
        foreach (var group in valley.GetComponentsInChildren<LODGroup>())
        {
            if (!group.name.StartsWith("New Eden forest patch", StringComparison.Ordinal))
                continue;
            LOD[] lods = group.GetLODs();
            Require(lods.Length == 3 && group.fadeMode == LODFadeMode.CrossFade, "A forest patch must fade across three LODs.");
            int previousIndices = int.MaxValue;
            for (int i = 0; i < lods.Length; i++)
            {
                var renderer = (MeshRenderer)lods[i].renderers.Single();
                Mesh mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
                Require(mesh.GetIndexCount(0) < previousIndices && mesh.vertexCount < ushort.MaxValue &&
                    renderer.sharedMaterial.GetTexture("_BranchAtlas") != null &&
                    !ShaderUtil.ShaderHasError(renderer.sharedMaterial.shader),
                    $"Invalid forest LOD {group.name}/{i}.");
                if (renderer.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.On)
                {
                    Require(i == 0, "Only the near woodland LOD should cast shadows.");
                    shadowCasters++;
                }
                previousIndices = (int)mesh.GetIndexCount(0);
                if (i == 0)
                    forestVertices += mesh.vertexCount;
            }
            stands++;
        }
        Require(stands >= 25 && forestVertices > 12000 && forestVertices < 640000, "The valley forest was not generated.");
        Require(shadowCasters > 0 && shadowCasters < stands, "Valley woodland shadows must be selective.");
        Require(valley.GetComponentsInChildren<LODGroup>().Count(group =>
            group.name.StartsWith("Clumped meadow grasses", StringComparison.Ordinal)) > 1, "Meadow grass must be split into local bounds.");
        Require(valley.GetComponentsInChildren<LODGroup>().Count(group =>
            group.name.StartsWith("New Eden native shrub clusters", StringComparison.Ordinal)) > 1, "Shrubs must be split into local bounds.");

        Vector3 oldPosition = camera.transform.position;
        Quaternion oldRotation = camera.transform.rotation;
        try
        {
            Call(game, "ApplyColonyWeather", 1440d * .655);
            Capture(camera, output, "01-arrival");
            Call(game, "ApplyColonyWeather", 1440d * .702);
            CaptureValleyView(camera, output, "07-riverside-terrace",
                new Vector3(37.2f, 3.35f, 9.0f), new Vector3(27.5f, 3.3f, 20.3f));
            CaptureValleyView(camera, output, "08-riverside-low-flight",
                new Vector3(52, 16, -3), new Vector3(25, 1.6f, 17));
            CaptureValleyView(camera, output, "09-riverside-walk",
                new Vector3(29.7f, 2.1f, 7.5f), new Vector3(29.6f, 3.6f, 19.5f));
            CaptureValleyView(camera, output, "10-riverside-from-water",
                new Vector3(47f, 3.8f, -3.2f), new Vector3(29.4f, 4.1f, 17.4f));
            foreach (var look in new[] { (time: 1440d * .49, frame: "11-riverside-day"),
                (time: 1440d * .13, frame: "12-riverside-night"), (time: 1440d * .54, frame: "13-riverside-fog") })
            {
                Call(game, "ApplyColonyWeather", look.time);
                CaptureValleyView(camera, output, look.frame,
                    new Vector3(47f, 3.8f, -3.2f), new Vector3(29.4f, 4.1f, 17.4f));
            }
            Call(game, "ApplyColonyWeather", 1440d * .655);
            CaptureValleyView(camera, output, "05-academy-kern",
                new Vector3(-9.7f, 4.7f, -18.1f), new Vector3(-16.5f, 1.15f, -11.9f));
            CaptureValleyView(camera, output, "02-riverbank", new Vector3(37.8f, 3.8f, 3), new Vector3(48, 4.5f, 72));
            CaptureValleyView(camera, output, "03-aerial", new Vector3(34, 57, 34), new Vector3(44, 8, 118));
            var optics = new MaterialPropertyBlock();
            valley.Find("New Eden winding valley river").GetComponent<Renderer>().GetPropertyBlock(optics);
            Require(optics.GetFloat("_ReflectValley") > .5f && optics.GetTexture("_RiverReflection") is RenderTexture,
                "The run-time river reflection was missing from an eligible camera.");
            Call(game, "ApplyColonyWeather", 1440d * .34);
            CaptureValleyView(camera, output, "04-rain", new Vector3(46, 4.1f, 22), new Vector3(41, 5, 68));
        }
        finally
        {
            camera.transform.SetPositionAndRotation(oldPosition, oldRotation);
            typeof(PlanetStart).GetField("nextWeatherUpdate", Instance).SetValue(game, 0f);
            Call(game, "UpdateColonyWeather");
        }
        Debug.Log($"[New Eden valley] {banks.Length / 2} river sections, {stands} forest batches, {forestVertices} foliage vertices.");
    }

    private static void CaptureValleyView(Camera camera, string output, string filename, Vector3 position, Vector3 point)
    {
        camera.transform.position = position;
        camera.transform.LookAt(point);
        Capture(camera, output, filename);
    }

    private static IEnumerator CheckStarlight(Component survey, Camera camera,
        Dictionary<string, Transform> models, string output)
    {
        var sky = camera.GetComponent<Skybox>().material;
        Require(sky.GetTexture("_GalacticMap") != null && !ShaderUtil.ShaderHasError(sky.shader),
            "The survey camera has no working galactic panorama shader.");
        Call(survey, "FocusOn", null, 1110f, true);
        yield return null;
        yield return null;
        if (!string.IsNullOrEmpty(output))
            Capture(camera, output, "00-helios-map");

        Call(survey, "Inspect", "Star_A");
        yield return null;
        yield return null;
        Vector4[] stars = sky.GetVectorArray("_SkyStars");
        Require(stars.Length == 3 && stars[0].w > .2f && stars[1].w < .15f,
            "The primary star's corona did not follow its enlarged inspection disc.");
        var starSurface = models["Star_A"].GetComponent<MeshRenderer>().sharedMaterial;
        Require(!ShaderUtil.ShaderHasError(starSurface.shader), "The photosphere shader had compile errors.");
        if (!string.IsNullOrEmpty(output))
            Capture(camera, output, "01-helios-a");

        Call(survey, "Inspect", "Planet_6");
        yield return null;
        yield return null;
        var giant = models["Planet_6"].GetComponent<MeshRenderer>().sharedMaterial;
        Vector4[] directions = giant.GetVectorArray("_StellarDirections");
        Vector4[] colors = giant.GetVectorArray("_StellarColors");
        Require(!ShaderUtil.ShaderHasError(giant.shader) && giant.GetFloat("_UseStellarLight") > .5f &&
            directions.Length == 3 && colors.Length == 3 && directions[0].w > directions[1].w &&
            directions[1].w > directions[2].w && colors[2].x > 0,
            "Three distance-weighted stellar sources were not bound to Aegis.");
        if (!string.IsNullOrEmpty(output))
            Capture(camera, output, "02-aegis");
        Call(survey, "ViewBodyPhase", "Planet_6", true);
        yield return new WaitForSecondsRealtime(2.4f);
        stars = sky.GetVectorArray("_SkyStars");
        Vector3 stellarPoint = camera.WorldToViewportPoint(camera.transform.position + (Vector3)stars[0] * 100f);
        Require(stellarPoint.z > 0 && stellarPoint.x > .5f && stellarPoint.x < 1 &&
            stellarPoint.y > 0 && stellarPoint.y < 1, "The crescent preset did not frame its primary star.");
        if (!string.IsNullOrEmpty(output))
            Capture(camera, output, "05-aegis-and-star");

        Call(survey, "Inspect", "Planet_4");
        yield return null;
        yield return null;
        var planet = models["Planet_4"].GetComponent<MeshRenderer>().sharedMaterial;
        Vector4[] rubin = planet.GetVectorArray("_StellarDirections");
        Require(rubin[2].w > 10 * rubin[0].w,
            "Rubin should receive its dominant light from the nearby Helios C.");
        Debug.Log("[Helios acceptance] Photosphere, stellar corona, sky panorama and AU-weighted primary changes verified.");
    }

    [Serializable]
    private sealed class TestPilot
    {
        public string id;
    }

    [Serializable]
    private sealed class TestRoster
    {
        public TestPilot[] characters;
    }

    private static IEnumerator ConnectTestPilot(PlanetStart game, Type server, string endpoint)
    {
        string token = (string)server.GetField("token", Static).GetValue(null);
        string rosterUrl = endpoint + "/characters";
        using var roster = UnityWebRequest.Get(rosterUrl);
        roster.SetRequestHeader("Authorization", "Bearer " + token);
        yield return roster.SendWebRequest();
        Require(roster.result == UnityWebRequest.Result.Success, "Could not read the test pilot roster.");
        TestPilot[] pilots = JsonUtility.FromJson<TestRoster>(roster.downloadHandler.text).characters;
        string character = pilots != null && pilots.Length > 0 ? pilots[0].id : null;
        if (string.IsNullOrEmpty(character))
        {
            using var create = UnityWebRequest.Post(rosterUrl,
                "{\"name\":\"Hangar Tester\",\"female\":false,\"complexion\":0,\"uniform\":0,\"background\":0}", "application/json");
            create.SetRequestHeader("Authorization", "Bearer " + token);
            yield return create.SendWebRequest();
            Require(create.result == UnityWebRequest.Result.Success, "Could not create the dedicated test pilot.");
            character = JsonUtility.FromJson<TestPilot>(create.downloadHandler.text).id;
        }
        Require(!string.IsNullOrEmpty(character), "No test pilot ID.");
        typeof(PlanetStart).GetField("worldCharacterId", Instance).SetValue(game, character);
        Call(game, "Spawn");
        float until = Time.realtimeSinceStartup + 8f;
        while (!Get<int?>(game, "heliosPlayers").HasValue && Time.realtimeSinceStartup < until)
            yield return null;
        Require(Get<int?>(game, "heliosPlayers") == 1, "The client did not receive the one active account from the isolated server.");
        Debug.Log("[Meridian hangar] Client presence received from the updated host: 1 player.");
    }

    private static void CheckSpaceFlight(PlanetStart game, Transform ship, Camera camera)
    {
        const float step = 1f / 60f;
        var type = typeof(PlanetStart);
        var order = type.GetNestedType("FlightOrder", BindingFlags.NonPublic);
        void SetOrder(string value) => Call(game, "StartFlightOrder", Enum.Parse(order, value));
        void Tick() => Call(game, "TickAcademyFlight", step);

        SetOrder("Dock");
        for (int i = 0; i < 1800 && !Get<bool>(game, "stationDocked"); i++)
            Tick();
        Require(Get<bool>(game, "stationDocked") && !camera.enabled, "Kern did not enter the Meridian bay from the approach.");
        Vector3 berth = ship.localPosition;
        Vector3 bayRadial = (Vector3)type.GetField("MeridianBayRadial", Static).GetValue(null);
        Call(game, "UndockFromMeridian");
        Require(camera.enabled && ReferenceEquals(ship, Get<Transform>(game, "trainingShip"))
            && Vector3.Distance(ship.localPosition, berth) < .001f, "Undocking teleported the hull.");
        for (int i = 0; i < 120; i++)
            Tick();
        Require(Vector3.Dot(ship.localPosition - berth, bayRadial) < -2f && Get<float>(game, "shipSpeed") > 0f,
            "Kern did not back out through the inner bay door.");
        for (int i = 0; i < 480 && Get<object>(game, "dockTransit").ToString() != "None"; i++)
            Tick();
        Require(Get<object>(game, "dockTransit").ToString() == "None" && ship.localPosition.y > 30f
            && Vector3.Dot(ship.localPosition - berth, bayRadial) > 39f, "Kern did not clear the station ring.");
        float departureSpeed = Get<float>(game, "shipSpeed");
        Call(game, "SetSchoolThrottle", 1f);
        Tick();
        Require(Get<float>(game, "shipSpeed") > departureSpeed && Get<float>(game, "shipSpeed") < 46f,
            "Manual throttle should accelerate over multiple frames.");
        for (int i = 0; i < 96; i++)
            Tick();
        float speed = Get<float>(game, "shipSpeed");
        Vector3 brakingPoint = ship.localPosition;
        Call(game, "BrakeTrainingShip");
        Tick();
        Require(Get<float>(game, "shipSpeed") is > 0f && Get<float>(game, "shipSpeed") < speed,
            "The brake stopped the ship instantly or failed to slow down.");
        for (int i = 0; i < 120; i++)
            Tick();
        Require(Get<float>(game, "shipSpeed") == 0f && Vector3.Distance(brakingPoint, ship.localPosition) > 20f,
            "Kern did not finish its braking run.");
        var actions = type.Assembly.GetType("EternalGalaxy.SpaceTargetActions", throwOnError: true);
        int edenIndex = (int)type.GetField("EdenIndex", Static).GetRawConstantValue();
        int stationIndex = (int)type.GetField("StationIndex", Static).GetRawConstantValue();
        var actionFor = type.GetMethod("SpaceActions", Static);
        Require(actionFor.Invoke(null, new object[] { stationIndex }).ToString() == "Dock" &&
            actionFor.Invoke(null, new object[] { edenIndex }).ToString() == "Orbit, Land, Approach",
            "The station must offer docking, while New Eden offers approach, orbit and landing.");
        for (int i = 1; i <= 6; i++)
            Require(Call(game, "SurveySpaceActions", $"Planet_{i}").ToString().Contains("Approach"),
                $"Planet {i} must support flight orders on the system map.");
        Call(game, "OpenSystemSurvey");
        Call(game, "ExecuteSurveySpaceAction", "Planet_3", Enum.Parse(actions, "Approach"));
        Require(Get<object>(game, "activeSystemSurvey") == null && Get<object>(game, "flightOrder").ToString() == "Approach",
            "Approaching Boreas from the system map must return to the flight view and steer the ship.");
        var marker = Get<Transform>(game, "orbitMarker").gameObject;
        Require(marker.activeSelf && marker.GetComponentsInChildren<Renderer>(true).Length == 0 &&
            Get<Transform>(game, "orbit").Find("Врата Гелиоса") == null,
            "The approach must keep its guidance point without the world rings at the waypoint and portal.");
        Vector3 boreasApproach = (Vector3)type.GetProperty("FlightTarget", Instance).GetValue(game);
        for (int i = 0; i < 4200 && Vector3.Distance(ship.localPosition, boreasApproach) > 5f; i++)
            Tick();
        Require(Vector3.Distance(ship.localPosition, boreasApproach) <= 5f, "The ship must reach the Boreas approach point.");
        Call(game, "OpenSystemSurvey");
        Call(game, "ExecuteSurveySpaceAction", "Planet_3", Enum.Parse(actions, "Orbit"));
        Require(!marker.activeSelf, "The approach waypoint must disappear when orbital insertion begins.");
        bool boreasOrbit = false;
        for (int i = 0; i < 4200 && !boreasOrbit; i++)
        {
            Tick();
            boreasOrbit = (bool)type.GetProperty("LocalOrbitEstablished", Instance).GetValue(game);
        }
        Require(boreasOrbit && !marker.activeSelf, "The chart's orbit command must establish a clear orbit about Boreas.");
        CheckOrbitCameraInput(game, camera);
        Debug.Log("[Helios planet commands] All six approach menus, Boreas approach and Boreas orbit passed.");
        Call(game, "OrderSpaceTarget", edenIndex, Enum.Parse(actions, "Orbit"));
        Require(Get<object>(game, "flightOrder").ToString() == "Orbit", "The target menu must engage the planetary orbit.");
        string radiusLabel = (string)Call(game, "FormatOrbitHudRadius", 140f);
        Require(radiusLabel.EndsWith(" км") && new string(radiusLabel.Where(char.IsDigit).ToArray()) == "7433",
            "The New Eden orbital HUD must convert the scene radius using the planet radius in the catalog.");
        bool established = false;
        Vector3 centre = (Vector3)type.GetProperty("LocalOrbitCenter", Instance).GetValue(game);
        float travelledAngle = 0f;
        Vector3 lastRadial = Vector3.ProjectOnPlane(ship.localPosition - centre, Vector3.up);
        for (int i = 0; i < 5400; i++)
        {
            Tick();
            Vector3 radial = Vector3.ProjectOnPlane(ship.localPosition - centre, Vector3.up);
            if ((bool)type.GetProperty("LocalOrbitEstablished", Instance).GetValue(game))
            {
                established = true;
                travelledAngle += Vector3.Angle(lastRadial, radial);
            }
            lastRadial = radial;
        }
        float orbitRadius = (float)type.GetProperty("OrbitRadius", Instance).GetValue(game);
        Vector3 approach = (Vector3)type.GetProperty("FlightTarget", Instance).GetValue(game);
        Require(centre == new Vector3(117f, -130f, 393f) && Vector3.Distance(centre, approach) > 100f,
            "The orbit centre must be the planet centre, separate from the arrival marker.");
        Require(established && travelledAngle > 350f && Mathf.Abs(lastRadial.magnitude - orbitRadius) < 3f,
            "The autopilot did not establish and complete a lap around New Eden.");
        Call(game, "SetSchoolThrottle", .35f);
        Require(Get<object>(game, "flightOrder").ToString() == "Manual", "Manual throttle did not override the local orbit.");
        Require(marker.activeSelf, "Leaving orbital mode must restore the target waypoint.");
        Call(game, "OrderSpaceTarget", edenIndex, Enum.Parse(actions, "Land"));
        Require(Get<object>(game, "flightOrder").ToString() == "Land", "The planet's landing command must start descent guidance.");
        Vector3 descentGate = Get<Vector3>(game, "planetLandingGate");
        Require(Vector3.Distance(centre, descentGate) > 126f, "The descent gate must remain outside the body.");
        for (int i = 0; i < 6000 && Get<bool>(game, "inAcademyFlight"); i++)
            Tick();
        Require(!Get<bool>(game, "inAcademyFlight"), "New Eden landing did not return the pilot to the spaceport.");
        Debug.Log("[Space flight] Meridian docking, manual control, a full New Eden centre-of-mass orbit and spaceport landing passed.");
    }

    private static void CheckOrbitCameraInput(PlanetStart game, Camera camera)
    {
        Type type = typeof(PlanetStart);
        FieldInfo yaw = type.GetField("orbitCameraYaw", Instance);
        FieldInfo pitch = type.GetField("orbitCameraPitch", Instance);
        object savedYaw = yaw.GetValue(game);
        object savedPitch = pitch.GetValue(game);
        var start = new Vector2(460f, 145f);
        bool Mouse(EventType phase, int button, Vector2 position) =>
            (bool)Call(game, "TrackOrbitMouse", phase, button, position);
        try
        {
            yaw.SetValue(game, 0f);
            pitch.SetValue(game, 15f);
            Call(game, "FollowTrainingShip", 1f);
            Vector3 position = camera.transform.position;
            Require(!Mouse(EventType.MouseDown, 0, start) && !Mouse(EventType.MouseUp, 0, start + Vector2.one),
                "A left click must remain available for object selection.");
            Mouse(EventType.MouseDown, 0, start);
            Require(Mouse(EventType.MouseUp, 0, start + new Vector2(120f, 80f)) &&
                Get<float>(game, "orbitCameraYaw") > 24f && Get<float>(game, "orbitCameraPitch") > 30f,
                "A quick left drag must turn the orbital camera on both axes at release.");
            Call(game, "FollowTrainingShip", 1f);
            Require(Vector3.Distance(camera.transform.position, position) > 3f &&
                Get<object>(game, "flightOrder").ToString() == "Orbit",
                "Camera rotation must move the view without interrupting the autopilot.");

            Mouse(EventType.MouseDown, 1, start);
            Require(Mouse(EventType.MouseDrag, 1, start - new Vector2(60f, 40f)) &&
                Mouse(EventType.MouseUp, 1, start - new Vector2(120f, 80f)) &&
                Mathf.Abs(Mathf.DeltaAngle(Get<float>(game, "orbitCameraYaw"), 0f)) < .1f &&
                Mathf.Abs(Get<float>(game, "orbitCameraPitch") - 15f) < .1f,
                "Right drag must turn the camera and apply its final motion.");

            var touch = new Touch { fingerId = 8, phase = TouchPhase.Began };
            Call(game, "TrackOrbitTouch", touch, start, 1f);
            touch.phase = TouchPhase.Ended;
            touch.deltaPosition = new Vector2(-60f, 55f);
            Call(game, "TrackOrbitTouch", touch, start, 1f);
            Require(Get<float>(game, "orbitCameraYaw") > 340f && Get<float>(game, "orbitCameraPitch") < 5f &&
                Get<int>(game, "lookFinger") == -1, "A short swipe must turn on both axes and release the camera.");

            Rect targetStrip = (Rect)type.GetProperty("FlightTargetChip", Instance).GetValue(game);
            Rect status = (Rect)type.GetProperty("SpaceFlightStatus", Instance).GetValue(game);
            Rect actions = (Rect)type.GetProperty("FlightActions", Instance).GetValue(game);
            Rect readout = (Rect)type.GetProperty("FlightReadout", Instance).GetValue(game);
            Require(targetStrip.yMax < status.yMin && actions.yMin > readout.yMax,
                "The target card and the maneuver row must stay clear of the flight status and readout.");
            Mouse(EventType.MouseDown, 0, targetStrip.center);
            Require(!Mouse(EventType.MouseUp, 0, start), "A press on the flight HUD must never start a camera drag.");
            Debug.Log("[Orbit camera] Left/right drag, short touch swipe, click selection and uninterrupted Boreas orbit passed.");
        }
        finally
        {
            yaw.SetValue(game, savedYaw);
            pitch.SetValue(game, savedPitch);
            Call(game, "FollowTrainingShip", 1f);
        }
    }

    private static IEnumerator CheckDockedHangar(PlanetStart game, Transform ship, Camera flight)
    {
        string output = Environment.GetEnvironmentVariable("EG_HANGAR_CAPTURE_DIR");
        var type = typeof(PlanetStart);
        string key = (string)type.GetProperty("HangarMailKey", Instance).GetValue(game);
        string mailBefore = PlayerPrefs.GetString(key, "");
        Vector3 start = ship.localPosition;
        Quaternion orientation = ship.localRotation;
        var stage = type.GetField("flightStage", Instance);
        object previousStage = stage.GetValue(game);
        try
        {
            Call(game, "DockAtMeridian");
            Require(!Get<bool>(game, "stationDocked"), "Docking succeeded outside the teaching approach.");

            stage.SetValue(game, Enum.Parse(stage.FieldType, "Dock"));
            Vector3 dock = (Vector3)type.GetField("DockPoint", Static).GetValue(null);
            Vector3 bayRadial = (Vector3)type.GetField("MeridianBayRadial", Static).GetValue(null);
            ship.localPosition = dock - bayRadial * 3f;
            ship.localRotation = Quaternion.LookRotation(bayRadial);
            Call(game, "DockAtMeridian");
            yield return null;
            var hangar = Get<object>(game, "dockedHangar");
            Require(hangar != null && !flight.enabled && Get<bool>(game, "stationDocked"),
                "Docked flight did not switch to the interior camera.");
            var hangarType = hangar.GetType();
            var camera = (Camera)hangarType.GetProperty("Camera", Instance).GetValue(hangar);
            var root = (Transform)hangarType.GetProperty("Root", Instance).GetValue(hangar);
            Require(camera.enabled && root.Find("Керн · INDUSTRIAL_KERN") != null && root.GetComponent<MeshFilter>().sharedMesh.vertexCount > 3000,
                "The bay geometry or docked ship is missing.");
            if (!string.IsNullOrEmpty(output))
                Capture(camera, output, "01-ship-in-hangar");
            Call(hangar, "Rotate", 78f);
            if (!string.IsNullOrEmpty(output))
                Capture(camera, output, "02-hangar-alternate-view");

            Call(game, "LoadTrainingCargo");
            string mail = PlayerPrefs.GetString(key);
            Require(Get<bool>(game, "trainingCargo") && mail.Contains("Стыковка подтверждена") && mail.Contains("Контейнер на борту"),
                "The two completed dock actions did not persist their mail notices.");
            Call(game, "LoadTrainingCargo");
            Require(PlayerPrefs.GetString(key) == mail, "Repeating cargo load duplicated the notice.");

            Call(game, "UndockFromMeridian");
            yield return null;
            Require(flight.enabled && !Get<bool>(game, "stationDocked") && Get<object>(game, "dockedHangar") == null,
                "Undocking did not restore the orbital view.");
            while (Get<object>(game, "dockTransit").ToString() != "None")
                Call(game, "TickDockCorridor", .1f);
            Debug.Log("[Meridian hangar] Dock and undock, both interior angles, cargo and persistent mail verified.");
        }
        finally
        {
            Call(game, "BrakeTrainingShip");
            Call(game, "ResetFlightVelocity");
            type.GetField("trainingCargo", Instance).SetValue(game, false);
            type.GetField("hangarInbox", Instance).SetValue(game, null);
            ship.localPosition = start;
            ship.localRotation = orientation;
            stage.SetValue(game, previousStage);
            if (mailBefore.Length == 0)
                PlayerPrefs.DeleteKey(key);
            else
                PlayerPrefs.SetString(key, mailBefore);
            PlayerPrefs.Save();
            Call(game, "RefreshFlightTarget");
        }
    }

    private static IEnumerator CheckMeridian(Component survey, MeridianStationVisual station, Camera camera, Camera flightCamera)
    {
        Require(station != null, "The detailed model is missing from the survey.");
        string output = Environment.GetEnvironmentVariable("EG_MERIDIAN_CAPTURE_DIR");
        var flight = Object.FindObjectsByType<MeridianStationVisual>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        Require(flight.Length == 2, "Training and survey must instantiate the same detailed station.");
        foreach (var model in flight)
        {
            var renderers = model.GetComponentsInChildren<MeshRenderer>(true);
            Require(renderers.Length >= 19 && renderers.Length <= 24
                && model.GetComponentsInChildren<Collider>(true).Length == 0,
                "Station detail batches or collision-free visual geometry are missing.");
            foreach (var renderer in renderers)
                Require(renderer.sharedMaterial.shader.name == "EternalGalaxy/Meridian Hull"
                    && renderer.sharedMaterial.shader.isSupported, "Station shader is missing or unsupported.");
        }
        Require(!flightCamera.enabled, "Flight camera leaked into station inspection.");

        Call(survey, "Inspect", "MERIDIAN");
        yield return null;
        Require(station.gameObject.activeSelf, "Station was not visible in inspection.");
        if (!string.IsNullOrEmpty(output))
            Capture(camera, output, "01-meridian-overview");
        Call(survey, "ViewStation", -2);
        yield return null;
        if (!string.IsNullOrEmpty(output))
            Capture(camera, output, "02-command-core");
        for (int i = 0; i < 4; i++)
        {
            Call(survey, "ViewStation", i);
            yield return null;
            Require(camera.WorldToViewportPoint(Get<Transform>(survey, "cameraTarget").position).z > camera.nearClipPlane,
                "Station hangar target is behind the camera.");
            if (!string.IsNullOrEmpty(output))
                Capture(camera, output, $"0{i + 3}-hangar");
        }
        Debug.Log("[Meridian visual] Both station instances, exterior material, command core and all four hangar cameras verified.");
    }

    private static IEnumerator CheckSettlements(NewEdenOrbitalVisualSlice terrain)
    {
        Require(terrain.SettlementCount == 13 && !terrain.OpenSettlement("UNKNOWN"),
            "The orbital scene did not bind the 13 settlement anchors.");
        Camera orbit = FindSurveyCamera(terrain);
        string output = Environment.GetEnvironmentVariable("EG_REGIONAL_CAPTURE_DIR");
        if (!string.IsNullOrEmpty(output))
            Capture(orbit, output, "orbit");
        string[] ids = { "NE-CITY-001", "NE-CITY-002", "NE-CITY-003", "NE-CITY-004", "NE-CITY-005",
            "NE-CITY-006", "NE-CITY-007", "NE-CITY-008",
            "NE-SET-001", "NE-SET-002", "NE-SET-003", "NE-SET-004", "NE-SET-005" };
        foreach (string id in ids)
        {
            Require(terrain.OpenSettlement(id) && terrain.ActiveSettlementId == id && terrain.RegionalBuildingCount > 0,
                "No visible settlement geometry for " + id);
            yield return null;
            Camera regional = FindSurveyCamera(terrain);
            Require(!orbit.enabled && regional != orbit, "Regional camera isolation failed for " + id);
            var ground = terrain.transform.Find("Regional landscape " + id + "/Terrain").GetComponent<MeshFilter>().sharedMesh;
            Require(ground.vertexCount == 50625 && ground.bounds.size.y > 0.05f, "Local DEM relief is missing for " + id);
            if (id == "NE-SET-001" || id == "NE-SET-005" || id == "NE-CITY-007")
                Require(terrain.transform.Find("Regional landscape " + id + "/Regional hydrography") != null,
                    "Regional water preview is missing at " + id);
            if (!string.IsNullOrEmpty(output))
            {
                Capture(regional, output, id);
                if (id == "NE-CITY-001" || id == "NE-CITY-005" || id == "NE-CITY-007" || id == "NE-SET-001")
                {
                    var view = Get<object>(terrain, "regionalView");
                    Call(view, "ToggleScale");
                    Capture(regional, output, id + "-wide");
                    Call(view, "Rotate", 36f);
                    Call(view, "ToggleScale");
                }
            }
            Debug.Log($"[New Eden settlements] {id} rendered with {terrain.RegionalBuildingCount} structures.");
        }
        terrain.CloseSettlement();
        yield return null;
        Require(terrain.ActiveSettlementId == null && terrain.RegionalBuildingCount == 0 && orbit.enabled,
            "Returning to the orbital camera failed.");
        Debug.Log("[New Eden settlements] All 13 anchors, generated structures, water previews and return to orbit verified.");
    }

    private static Camera FindSurveyCamera(NewEdenOrbitalVisualSlice terrain)
    {
        var roots = terrain.gameObject.scene.GetRootGameObjects();
        foreach (GameObject root in roots)
            foreach (Camera camera in root.GetComponentsInChildren<Camera>())
                if (camera.enabled)
                    return camera;
        throw new InvalidOperationException("Survey camera is missing.");
    }

    private static void Capture(Camera camera, string output, string filename)
    {
        Directory.CreateDirectory(output);
        const int width = 1440, height = 810;
        RenderTexture target = RenderTexture.GetTemporary(width, height, 24);
        RenderTexture previous = RenderTexture.active;
        var pixels = new Texture2D(width, height, TextureFormat.RGB24, false);
        try
        {
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            pixels.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            pixels.Apply();
            Color baseline = pixels.GetPixel(width / 2, height / 2);
            int distinct = 0;
            for (int x = 25; x < width; x += 67)
            for (int y = 25; y < height; y += 59)
            {
                Color difference = pixels.GetPixel(x, y) - baseline;
                if (Mathf.Abs(difference.r) + Mathf.Abs(difference.g) + Mathf.Abs(difference.b) > 0.07f)
                    distinct++;
            }
            Require(distinct > 20, "Camera capture is blank for " + filename);
            File.WriteAllBytes(Path.Combine(output, filename + ".jpg"), pixels.EncodeToJPG(90));
        }
        finally
        {
            camera.targetTexture = null;
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
            Object.Destroy(pixels);
        }
    }

    private static T Get<T>(object instance, string name) =>
        (T)instance.GetType().GetField(name, Instance).GetValue(instance);

    private static object Call(object instance, string method, params object[] arguments) =>
        instance.GetType().GetMethod(method, Instance).Invoke(instance, arguments);

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }

    private static void Finish(string error)
    {
        SessionState.SetBool(Running, false);
        Application.logMessageReceived -= ReadLog;
        EditorApplication.update -= CheckDeadline;
        if (error == null)
            Debug.Log("[Helios acceptance] PLAY MODE PASS.");
        else
            Debug.LogError("[Helios acceptance] PLAY MODE FAIL. " + error);
        EditorApplication.Exit(error == null ? 0 : 1);
    }
}
