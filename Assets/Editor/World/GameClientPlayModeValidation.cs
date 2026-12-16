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
        foreach (string key in new[] { LanCode, LanIdentity, LanAccount, OfflinePilot })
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
        foreach (string key in new[] { LanCode, LanIdentity, LanAccount, OfflinePilot })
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
                    stage = 10;
                    break;
                case 10:
                    Finish(null);
                    break;
            }
        }
        catch (Exception ex) { Finish(ex.ToString()); }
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
