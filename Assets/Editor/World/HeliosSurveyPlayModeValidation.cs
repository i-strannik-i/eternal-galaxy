using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using EternalGalaxy.World.Orbital;
using EternalGalaxy;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

[InitializeOnLoad]
internal static class HeliosSurveyPlayModeValidation
{
    private const string Running = "HeliosSurveyPlayModeValidation.Running";
    private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.NonPublic;
    private const BindingFlags Static = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    private static double deadline;
    private static string runtimeError;

    static HeliosSurveyPlayModeValidation()
    {
        if (SessionState.GetBool(Running, false))
            EditorApplication.playModeStateChanged += RunInPlayMode;
    }

    public static void Run()
    {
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

        game.StartCoroutine(Check(Scenario(game)));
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

    private static IEnumerator Scenario(PlanetStart game)
    {
        var server = typeof(PlanetStart).Assembly.GetType("EternalGalaxy.ArrivalServer", throwOnError: true);
        server.GetField("endpoint", Static).SetValue(null, "http://127.0.0.1:17881");
        server.GetField("serverIdentity", Static).SetValue(null, "HeliosSurveyPlayModeValidation");
        string signInError = null;
        bool signedIn = false;
        yield return game.StartCoroutine((IEnumerator)server.GetMethod("RegisterByNickname", Static).Invoke(null,
            new object[] { "HeliosSurveyValidation", (Action)(() => signedIn = true),
                (Action<string>)(error => signInError = error) }));
        Require(signedIn, "Alpha sign-in failed: " + signInError);

        Call(game, "Spawn");
        Call(game, "StartAcademyFlight", false);
        float flightUntil = Time.realtimeSinceStartup + 20;
        while (Get<object>(game, "trainingShip") == null && Time.realtimeSinceStartup < flightUntil)
            yield return null;
        var cadet = Get<Transform>(game, "trainingShip");
        var camera = Get<Camera>(game, "view");
        Require(cadet != null && camera.enabled, "Training flight never reached its orbital scene.");
        Require(Object.FindObjectsByType<MeridianStationBlockout>(FindObjectsSortMode.None).Length == 1,
            "The toroidal blockout is missing from the training flight.");
        Debug.Log("[Helios acceptance] Training Cadet and toroidal blockout reached in running PlanetStart.");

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
        Call(survey, "FocusOn", "MERIDIAN", 11f);
        yield return new WaitForSecondsRealtime(1.0f);
        Vector3 earthBefore = models["Planet_2"].localPosition;
        yield return new WaitForSecondsRealtime(2.0f);
        Require(Vector3.Distance(earthBefore, models["Planet_2"].localPosition) > 0.00001f,
            "The local server frame did not visibly advance relative to Meridian.");
        Require(models["MERIDIAN"].GetComponent<MeridianStationBlockout>() != null,
            "The authoritative station marker lacks the toroidal station model.");
        Debug.Log($"[Helios acceptance] Live authenticated snapshot drew {models.Count} bodies, virtual station and four belts. Motion verified.");

        Object.Destroy(surveyObject);
        Call(game, "RestoreFlightView");
        Call(game, "EndAcademyFlight");
        Require(camera.enabled && !Get<bool>(game, "inAcademyFlight"), "Training return failed.");
        Debug.Log("[Helios acceptance] Training return and camera restoration confirmed.");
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
