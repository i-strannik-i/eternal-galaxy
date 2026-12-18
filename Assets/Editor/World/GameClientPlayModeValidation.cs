using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using EternalGalaxy;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

[InitializeOnLoad]
internal static class GameClientPlayModeValidation
{
    private const string Running = "GameClientPlayModeValidation.Running";
    private const string OfflineChoice = "arrival.offline-selected";
    private const string OfflinePilot = "new-eden.offline-pilot.v1";
    private const string OfflineQuest = "new-eden.quest-progress.offline";
    private const string OfflineKern = "new-eden.offline.kern-service.v1";
    private const string LanCode = "alpha-lan-server-code";
    private const string LanIdentity = "alpha-lan-server-identity";
    private const string LanAccount = "alpha-lan-account-identity";
    private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    private const BindingFlags Static = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    private static readonly Type Server = typeof(ArrivalTitle).Assembly.GetType("EternalGalaxy.ArrivalServer", true);
    private static readonly Dictionary<string, string> SavedStrings = new();
    private static readonly Dictionary<string, int?> SavedInts = new();
    private static int stage;
    private static double deadline, actionAt;
    private static bool onlineTest, checkDiscoveryOnly;
    private static string onlineCharacter;
    private static string error;

    static GameClientPlayModeValidation()
    {
        if (SessionState.GetBool(Running, false))
            EditorApplication.playModeStateChanged += Start;
    }

    public static void Run()
    {
        EternalGalaxy.Editor.World.NewEdenTerrainGridImporter.ImportFromRepository();
        SessionState.SetBool(Running, true);
        EditorSceneManager.OpenScene("Assets/Scenes/ArrivalTitle.unity");
        EditorApplication.playModeStateChanged -= Start;
        EditorApplication.playModeStateChanged += Start;
        // Set these before Awake. Restore them after the run.
        SaveAndClearPreferences();
        EditorApplication.isPlaying = true;
    }

    private static void SaveAndClearPreferences()
    {
        foreach (string key in new[] { LanCode, LanIdentity, LanAccount, OfflinePilot, OfflineKern })
        {
            SessionState.SetBool(Running + key, PlayerPrefs.HasKey(key));
            SessionState.SetString(Running + key, PlayerPrefs.GetString(key));
            PlayerPrefs.DeleteKey(key);
        }
        string nicknameKey = TestNicknameKey();
        if (nicknameKey != null)
        {
            SessionState.SetBool(Running + nicknameKey, PlayerPrefs.HasKey(nicknameKey));
            SessionState.SetString(Running + nicknameKey, PlayerPrefs.GetString(nicknameKey));
            PlayerPrefs.DeleteKey(nicknameKey);
        }
        foreach (string key in new[] { OfflineChoice, OfflineQuest })
        {
            SessionState.SetBool(Running + key, PlayerPrefs.HasKey(key));
            SessionState.SetInt(Running + key, PlayerPrefs.GetInt(key));
            PlayerPrefs.DeleteKey(key);
        }
    }

    private static void Start(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.EnteredPlayMode)
            return;
        foreach (string key in new[] { LanCode, LanIdentity, LanAccount, OfflinePilot, OfflineKern })
            SavedStrings[key] = SessionState.GetBool(Running + key, false)
                ? SessionState.GetString(Running + key, "") : null;
        foreach (string key in new[] { OfflineChoice, OfflineQuest })
            SavedInts[key] = SessionState.GetBool(Running + key, false)
                ? SessionState.GetInt(Running + key, 0) : (int?)null;
        string nicknameKey = TestNicknameKey();
        if (nicknameKey != null)
            SavedStrings[nicknameKey] = SessionState.GetBool(Running + nicknameKey, false)
                ? SessionState.GetString(Running + nicknameKey, "") : null;
        onlineTest = Environment.GetEnvironmentVariable("EG_ARRIVAL_TEST_ONLINE") == "1";
        checkDiscoveryOnly = Environment.GetEnvironmentVariable("EG_ARRIVAL_TEST_VERIFY_ONLY") == "1";
        deadline = EditorApplication.timeSinceStartup + 100;
        Application.logMessageReceived += ReadLog;
        EditorApplication.update += Check;
    }

    private static void ReadLog(string message, string stack, LogType type)
    {
        if (type is LogType.Exception or LogType.Assert)
            error ??= message;
    }

    private static void Check()
    {
        try
        {
            if (error != null)
                throw new InvalidOperationException(error);
            if (EditorApplication.timeSinceStartup > deadline)
                throw new TimeoutException("Client setup stage " + stage + " timed out.");
            if (EditorApplication.timeSinceStartup < actionAt)
                return;
            var title = Object.FindFirstObjectByType<ArrivalTitle>();
            var planet = Object.FindFirstObjectByType<PlanetStart>();

            switch (stage)
            {
                case 0 when title != null && !onlineTest && !(bool)Read(title, "discovering"):
                    Require(!ServerFlag("SignedIn") && (bool)Read(title, "serverEntry"),
                        "The client without a server must stay on the connection screen.");
                    Capture("01-search");
                    stage = 5;
                    break;
                case 0 when title != null && (bool)Read(title, "nicknameEntry") && !(bool)Read(title, "signingIn"):
                    string saved = PlayerPrefs.GetString(LanCode);
                    Require(!string.IsNullOrEmpty(saved), "A fresh client did not establish its configured LAN connection.");
                    if (checkDiscoveryOnly)
                    {
                        string port = Environment.GetEnvironmentVariable("EG_ARRIVAL_TEST_EXPECTED_PORT");
                        Require(saved.Substring(0, saved.IndexOf('#')).EndsWith(":" + port, StringComparison.Ordinal),
                            "The client attached to another world instead of the configured server port.");
                        Debug.Log("[Game client] Fresh install reached the configured live server without any pairing or account request.");
                    }
                    else
                    {
                        Debug.Log("[Game client] Fresh install verified discovery and reached nickname entry without a PIN.");
                        title.GetType().GetField("nickname", Instance).SetValue(title,
                            "Пилот Проверки " + UnityEngine.Random.Range(10000, 99999));
                    }
                    Capture("01-connected");
                    stage = checkDiscoveryOnly ? 10 : 2;
                    break;
                case 2 when title != null:
                    Call(title, "SubmitNickname");
                    stage = 3;
                    break;
                case 3 when planet != null && Read(planet, "roster") is Array firstRoster && firstRoster.Length == 0:
                    Require(ServerFlag("SignedIn"), "The discovered client did not authenticate.");
                    Call(planet, "CreateServerPilot");
                    stage = 4;
                    break;
                case 4 when planet != null && Read(planet, "worldCharacterId") is string character &&
                    Read(planet, "walker") != null:
                    onlineCharacter = character;

                    Debug.Log("[Game client] Nickname login and server character creation passed.");
                    Server.GetMethod("ClearSession", Static).Invoke(null, null);
                    SceneManager.LoadSceneAsync("ArrivalTitle");
                    stage = 8;
                    break;
                case 8 when planet != null && Read(planet, "roster") is Array roster && roster.Length == 1:
                    var restored = roster.GetValue(0);
                    Require(ServerFlag("SignedIn") && (string)Read(restored, "id") == onlineCharacter,
                        "Automatic reconnect must reopen the same server character without a PIN or nickname prompt.");
                    Debug.Log("[Game client] Automatic discovery, trusted reconnect and unchanged online roster passed.");
                    Capture("02-online-character");
                    stage = 9;
                    break;
                case 9:
                    typeof(ArrivalTitle).GetMethod("ReturnToTitle", Static).Invoke(null, null);
                    stage = 5;
                    break;
                case 5 when title != null:
                    Call(title, "StartOffline");
                    stage = 6;
                    break;
                case 6 when planet != null:
                    Require(ServerFlag("OfflineMode") && !ServerFlag("Configured") && !ServerFlag("SignedIn"),
                        "Offline start must disable server access even if a trusted world is saved.");
                    object creator = Read(planet, "creator");
                    Call(creator, "SuggestName", "Пилот офлайн");
                    Call(creator, "SaveOfflinePilot");
                    object quests = Read(planet, "quests");
                    var place = quests.GetType().GetNestedType("Place");
                    object conversation = Call(quests, "Open", Enum.Parse(place, "Mira"));
                    Call(conversation, "Confirm");
                    Call(planet, "SaveQuestProgress", 0);
                    SceneManager.LoadSceneAsync("PlanetStart");
                    stage = 7;
                    break;
                case 7 when planet != null && Read(planet, "walker") != null:
                    Require(ServerFlag("OfflineMode") && PlayerPrefs.GetInt(OfflineChoice) == 1 &&
                        Read(planet, "worldCharacterId") == null &&
                        (string)Read(Read(planet, "creator"), "Nickname") == "Пилот офлайн" &&
                        (int)Read(Read(planet, "quests"), "Progress") == 8,
                        "The offline pilot and quest must reload from local storage, separate from the network character.");
                    Debug.Log("[Game client] Offline mode, a separate local pilot and persisted quest passed.");
                    Capture("03-offline-world");
                    AdvanceToAcademy(planet);
                    SceneManager.LoadSceneAsync("PlanetStart");
                    stage = 11;
                    break;
                case 10:
                    Finish(null);
                    break;
                case 11 when planet != null && Read(planet, "walker") != null:
                    object campaign = Read(planet, "quests");
                    Require((bool)Read(campaign, "VisitAcademy") &&
                        !(bool)Read(campaign, "AcademyEnrolled") &&
                        (string)Read(Read(planet, "edenDestination"), "Id") == "academy",
                        "A restored profile must point to Taya before the first lesson opens.");
                    Call(campaign, "EnrollInAcademy");
                    Call(planet, "SaveQuestProgress", 55);
                    Call(planet, "StartAcademyFlight", false, 0);
                    // Batch Play Mode can suspend frame updates while the editor is unfocused.
                    Call(planet, "TickAcademyFlight", 2.5f);
                    stage = 12;
                    break;
                case 12 when planet != null && Read(planet, "trainingShip") is Transform ship && ship != null:
                    ship.localPosition = new Vector3(0, 0, 19);
                    planet.GetType().GetField("shipSpeed", Instance).SetValue(planet, 10f);
                    Call(planet, "UpdateLessonProgress", ship.localPosition);
                    Require((int)Read(Read(planet, "quests"), "LessonsPassed") == 1,
                        "Reaching the first checkpoint must credit the first lesson.");
                    SceneManager.LoadSceneAsync("PlanetStart");
                    stage = 13;
                    break;
                case 13 when planet != null && Read(planet, "walker") != null:
                    Require((int)Read(Read(planet, "quests"), "LessonsPassed") == 1,
                        "The client must restore its first lesson after reloading the scene.");
                    Call(planet, "StartAcademyFlight", false, 1);
                    Require(Read(planet, "flightStage").ToString() == "Gates",
                        "The next lesson must be the orbital corridor after the first launch.");
                    Debug.Log("[Game client] Settlement handoff, Academy enrollment, first checkpoint and lesson resume passed.");
                    Call(planet, "EndAcademyFlight");
                    var service = Read(planet, "offlineKern");
                    long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                    Call(service, "Claim");
                    Require(Call(service, "Dispatch", "NE-CITY-002", false, now) == null, "Regional route was unavailable.");
                    Call(service, "Refresh", now + 200);
                    planet.StartCoroutine((System.Collections.IEnumerator)Call(planet, "OpenLandedKern"));
                    stage = 14;
                    break;
                case 14 when planet != null && Read(planet, "activePlanetSurvey") is MonoBehaviour survey &&
                    (string)Read(survey, "ActiveSettlementId") == "NE-CITY-002":
                    var kern = Read(planet, "kernState");
                    string trip = (string)Read(Read(kern, "trip"), "id");
                    Call(planet, "ChangeKernSurfaceMode", trip, "exit", 0f, 0f);
                    Require(Read(kern, "surfaceVisit") != null, "A landed pilot must be able to leave the ship.");
                    var regional = Read(survey, "regionalView");
                    var camera = (Camera)Read(regional, "Camera");
                    Call(survey, "Update");
                    Quaternion beforeLook = camera.transform.rotation;
                    Call(regional, "LookAtFreight", new Vector2(260f, 0f), 1f);
                    Call(planet, "ChangeKernSurfaceMode", trip, "walk", 4f, -1f);
                    Call(survey, "Update");
                    Require((float)Read(Read(kern, "surfaceVisit"), "z") < 0f &&
                        Quaternion.Angle(beforeLook, camera.transform.rotation) > 30f,
                        "A pilot on foot must move and turn the regional camera independently.");
                    Call(planet, "ChangeKernSurfaceMode", trip, "board", 0f, 0f);
                    Require(Read(kern, "surfaceVisit") == null, "A pilot near the exit must be able to board.");
                    Debug.Log("[Game client] Regional landing, exit, walk, camera rotation and boarding passed.");
                    stage = 10;
                    break;
            }
        }
        catch (Exception ex) { Finish(ex.ToString()); }
    }

    private static void AdvanceToAcademy(PlanetStart planet)
    {
        object campaign = Read(planet, "quests");
        var place = campaign.GetType().GetNestedType("Place");
        foreach (string step in new[] { "Relay", "Mira", "Lev", "SampleOne", "SampleTwo", "SampleThree", "Lev" })
        {
            int previous = (int)Read(campaign, "Progress");
            object dialogue = Call(campaign, "Open", Enum.Parse(place, step));
            if (dialogue != null)
                Call(dialogue, "Confirm");
            Call(planet, "SaveQuestProgress", previous);
        }
        Require((bool)Read(campaign, "VisitAcademy"), "Lev must open the Academy objective after the third sample.");
    }

    private static string TestNicknameKey()
    {
        string config = Environment.GetEnvironmentVariable("EG_ARRIVAL_TEST_TRUST");
        if (string.IsNullOrEmpty(config) && File.Exists("Assets/Resources/Arrival/TrustedLanServer.txt"))
            config = "Assets/Resources/Arrival/TrustedLanServer.txt";
        if (string.IsNullOrEmpty(config))
            return null;
        string code = File.ReadAllLines(config)[0].Trim();
        string identity = "lan:" + code.Substring(code.IndexOf('#') + 1);
        Type device = typeof(ArrivalTitle).Assembly.GetType("EternalGalaxy.AlphaDevice", true);
        string suffix = (string)device.GetMethod("StorageId", Static).Invoke(null, new object[] { identity });
        return "alpha-nickname-" + suffix;
    }

    private static void Capture(string name)
    {
        string output = Environment.GetEnvironmentVariable("EG_ARRIVAL_CLIENT_CAPTURE_DIR");
        if (Application.isBatchMode || string.IsNullOrEmpty(output))
            return;
        Directory.CreateDirectory(output);
        EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView", true)).Focus();
        ScreenCapture.CaptureScreenshot(Path.Combine(output, name + ".png"));
        actionAt = EditorApplication.timeSinceStartup + .6;
    }

    private static object Read(object instance, string name)
    {
        Type type = instance.GetType();
        var field = type.GetField(name, Instance);
        return field != null ? field.GetValue(instance) : type.GetProperty(name, Instance).GetValue(instance);
    }

    private static object Call(object instance, string method, params object[] arguments) =>
        instance.GetType().GetMethod(method, Instance).Invoke(instance, arguments);

    private static bool ServerFlag(string name) => (bool)Server.GetProperty(name, Static).GetValue(null);

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }

    private static void Finish(string failure)
    {
        EditorApplication.update -= Check;
        Application.logMessageReceived -= ReadLog;
        foreach (var item in SavedStrings)
            if (item.Value == null)
                PlayerPrefs.DeleteKey(item.Key);
            else
                PlayerPrefs.SetString(item.Key, item.Value);
        foreach (var item in SavedInts)
            if (item.Value.HasValue)
                PlayerPrefs.SetInt(item.Key, item.Value.Value);
            else
                PlayerPrefs.DeleteKey(item.Key);
        PlayerPrefs.Save();
        SessionState.SetBool(Running, false);
        if (failure == null)
            Debug.Log("[Game client] PLAY MODE PASS.");
        else
            Debug.LogError("[Game client] PLAY MODE FAIL. " + failure);
        EditorApplication.Exit(failure == null ? 0 : 1);
    }
}
