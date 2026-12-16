using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using EternalGalaxy;
using Unity.Profiling;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

[InitializeOnLoad]
internal static class NewEdenFoliageProfile
{
    private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.NonPublic;
    private const string Running = "NewEdenFoliageProfile.Running";
    private const int Width = 1440;
    private const int Height = 810;

    static NewEdenFoliageProfile()
    {
        if (SessionState.GetBool(Running, false))
            EditorApplication.playModeStateChanged += EnteredPlayMode;
    }

    public static void Run()
    {
        if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("EG_FOLIAGE_PROFILE_DIR")))
            throw new InvalidOperationException("Set EG_FOLIAGE_PROFILE_DIR before starting Unity.");
        EternalGalaxy.Editor.World.NewEdenTerrainGridImporter.ImportFromRepository();
        EditorSceneManager.OpenScene("Assets/Scenes/PlanetStart.unity", OpenSceneMode.Single);
        SessionState.SetBool(Running, true);
        EditorApplication.playModeStateChanged -= EnteredPlayMode;
        EditorApplication.playModeStateChanged += EnteredPlayMode;
        EditorApplication.isPlaying = true;
    }

    private static void EnteredPlayMode(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.EnteredPlayMode)
            return;
        var game = Object.FindFirstObjectByType<PlanetStart>();
        if (game != null)
            game.StartCoroutine(Complete(Measure(game)));
        else
            EditorApplication.Exit(1);
    }

    private static IEnumerator Complete(IEnumerator scenario)
    {
        int exitCode;
        for (;;)
        {
            object current;
            try
            {
                if (!scenario.MoveNext())
                {
                    exitCode = 0;
                    break;
                }
                current = scenario.Current;
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                exitCode = 1;
                break;
            }
            yield return current;
        }
        SessionState.SetBool(Running, false);
        EditorApplication.Exit(exitCode);
    }

    private static IEnumerator Measure(PlanetStart game)
    {
        string output = Environment.GetEnvironmentVariable("EG_FOLIAGE_PROFILE_DIR");
        Directory.CreateDirectory(output);
        var server = typeof(PlanetStart).Assembly.GetType("EternalGalaxy.ArrivalServer", throwOnError: true);
        server.GetProperty("OfflineMode", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).SetValue(null, true);
        Invoke(game, "Spawn");
        yield return null;
        game.enabled = false;
        Invoke(game, "ApplyColonyWeather", 1440d * .655);
        Camera view = Read<Camera>(game, "view");
        view.enabled = false;

        using var calls = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
        using var batches = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count");
        using var triangles = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
        using var memory = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Total Used Memory");
        using var report = new StreamWriter(Path.Combine(output, "profile.csv"));
        report.WriteLine("pose,frame,editor_frame_ms,camera_submit_ms,draw_calls,batches,triangles,used_memory_bytes,agl_m,speed_m_s");
        RenderTexture target = RenderTexture.GetTemporary(Width, Height, 24);
        view.targetTexture = target;
        var timer = new Stopwatch();
        try
        {
            string[] names = { "arrival", "riverbank", "low-flight", "high-flight" };
            for (int pose = 0; pose < names.Length; pose++)
            {
                if (pose < 2)
                {
                    view.transform.position = pose == 0 ? new Vector3(14, 3.9f, -14) : new Vector3(37.8f, 3.8f, 3);
                    view.transform.LookAt(pose == 0 ? new Vector3(-45, 7, 42) : new Vector3(48, 4.5f, 72));
                }
                if (pose == 2)
                {
                    Invoke(game, "BeginValleyFlight");
                    Invoke(game, "TickValleyFlight", 1.81f);
                    Write(game, "valleyTargetSpeed", 28f);
                    for (int i = 0; i < 80 && Read<object>(game, "valleyFlightPhase").ToString() == "Cruise"; i++)
                        Invoke(game, "StepValleyCruise", .1f, Vector2.zero);
                    Invoke(game, "TickValleyFlight", 2.41f);
                    if (Read<object>(game, "planetFlight") == null)
                        throw new InvalidOperationException("The scripted route did not reach planetary flight.");
                }
                if (pose >= 2)
                {
                    Write(game, "valleyDaylight", true);
                    Write(game, "nextWeatherUpdate", 0f);
                    Invoke(game, "UpdateColonyWeather");
                    Write(game, "planetAltitude", pose == 2 ? .09f : 3.2f);
                    Write(game, "planetTargetThrottle", pose == 2 ? .29f : 2.4f);
                    for (int i = 0; i < (pose == 2 ? 80 : 250); i++)
                        Invoke(game, "StepPlanetCruise", .06f, Vector2.zero);
                }
                for (int i = 0; i < 70; i++)
                {
                    if (pose >= 2)
                    {
                        Invoke(game, "StepPlanetCruise", .06f, Vector2.zero);
                        Invoke(game, "FollowTrainingShip", .06f);
                    }
                    timer.Restart();
                    view.Render();
                    timer.Stop();
                    double renderMs = timer.Elapsed.TotalMilliseconds;
                    if (i == 69)
                        Capture(target, Path.Combine(output, names[pose] + ".jpg"));
                    yield return null;
                    if (i >= 20)
                        report.WriteLine(FormattableString.Invariant(
                            $"{names[pose]},{i - 20},{Time.unscaledDeltaTime * 1000f:F3},{renderMs:F3},{Value(calls)},{Value(batches)},{Value(triangles)},{Value(memory)},{(pose < 2 ? 0f : Read<float>(game, "valleyAgl")):F2},{(pose < 2 ? 0f : Read<float>(game, "shipSpeed")):F2}"));
                }
                report.Flush();
                Debug.Log($"[New Eden profile] {names[pose]}: 50 samples at {Width} × {Height}, {SystemInfo.graphicsDeviceName}.");
            }
        }
        finally
        {
            view.targetTexture = null;
            RenderTexture.ReleaseTemporary(target);
        }
    }

    private static string Value(ProfilerRecorder recorder) =>
        recorder.Valid && recorder.Count > 0 ? recorder.LastValue.ToString() : "";

    private static void Capture(RenderTexture target, string path)
    {
        RenderTexture previous = RenderTexture.active;
        var frame = new Texture2D(Width, Height, TextureFormat.RGB24, false);
        try
        {
            RenderTexture.active = target;
            frame.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            frame.Apply();
            File.WriteAllBytes(path, frame.EncodeToJPG(90));
        }
        finally
        {
            RenderTexture.active = previous;
            Object.Destroy(frame);
        }
    }

    private static T Read<T>(PlanetStart game, string field) =>
        (T)typeof(PlanetStart).GetField(field, Instance).GetValue(game);

    private static void Write(PlanetStart game, string field, object value) =>
        typeof(PlanetStart).GetField(field, Instance).SetValue(game, value);

    private static void Invoke(PlanetStart game, string method, params object[] args) =>
        typeof(PlanetStart).GetMethod(method, Instance).Invoke(game, args);
}
