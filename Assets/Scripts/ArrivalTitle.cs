using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EternalGalaxy
{
    public sealed class ArrivalTitle : MonoBehaviour
    {
        private const string ArrivalScene = "PlanetStart";
        private const string LaunchModePreference = "arrival.offline-selected";
        private static bool showManualMenuOnLoad;
        private static readonly Color Ink = new Color32(12, 23, 34, 255);
        private static readonly Color White = new Color32(243, 244, 234, 255);
        private static readonly Color Accent = new Color32(121, 223, 206, 255);
        private static readonly Rect StartButton = new Rect(56, 321, 305, 55);

        private Texture2D panorama;
        private Texture2D shade;
        private GUIStyle title;
        private GUIStyle caption;
        private GUIStyle action;
        private bool opening;
        private bool signingIn;
        private bool automaticEntry;
        private bool awaitingBrowserSignIn;
        private float retryEntryAt;
        private bool OfflineSelected => PlayerPrefs.GetInt(LaunchModePreference) == 1;
        private string signInStatus;
        private string nickname;
        private bool nicknameEntry;
        private readonly NicknameInput nicknameInput = new NicknameInput();
        private GUIStyle nameInput;
        private string buildCaption;
#if UNITY_EDITOR || UNITY_STANDALONE_WIN || (UNITY_ANDROID && ETERNAL_GALAXY_LAN_ALPHA)
        private static bool showServerEntryOnLoad;
        private bool serverEntry;
        private bool discovering;
        private bool autoShowServer = true;

        private string bundledLanServer;
        private string[] bundledLanTls = Array.Empty<string>();
        private float nextDiscovery;
        private string discoveryFailure;
        private GUIStyle connectionMessage;
        private GUIStyle connectionHeading;
        private int discoveryGeneration;
        private string reachableLanCode;
#endif

        internal static void ReturnToServerEntry()
        {
#if UNITY_EDITOR || UNITY_STANDALONE_WIN || (UNITY_ANDROID && ETERNAL_GALAXY_LAN_ALPHA)
            showServerEntryOnLoad = true;
#endif
            SceneManager.LoadSceneAsync("ArrivalTitle", LoadSceneMode.Single);
        }

        internal static void ReturnToTitle()
        {
            showManualMenuOnLoad = true;
            SceneManager.LoadSceneAsync("ArrivalTitle", LoadSceneMode.Single);
        }

        internal static void SetLaunchMode(bool offline)
        {
            ArrivalServer.OfflineMode = offline;
            if (offline)
                ArrivalServer.ClearSession();
            PlayerPrefs.SetInt(LaunchModePreference, offline ? 1 : 0);
            PlayerPrefs.Save();
        }

        private void StartOffline()
        {
            if (opening)
                return;
            SetLaunchMode(true);
            OpenArrival();
        }

        private void OpenOnlineArrival()
        {
            if (opening)
                return;
            SetLaunchMode(false);
            OpenArrival();
        }

        private void Awake()
        {
            ArrivalServer.OfflineMode = false;
            Screen.orientation = ScreenOrientation.LandscapeLeft;
            Application.targetFrameRate = 60;
            buildCaption = $"Новая Эдем · Альфа {Application.version}";
            panorama = Resources.Load<Texture2D>("Arrival/NewEdenDawn");
            shade = new Texture2D(128, 1, TextureFormat.RGBA32, false)
            {
                name = "Title contrast gradient",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            for (int x = 0; x < shade.width; x++)
            {
                float t = x / (float)(shade.width - 1);
                var color = Ink;
                color.a = 0.94f * (1f - Mathf.SmoothStep(0f, 1f, (t - 0.18f) / 0.53f));
                shade.SetPixel(x, 0, color);
            }
            shade.Apply(false, true);
            bool allowAutomaticEntry = !showManualMenuOnLoad && !OfflineSelected;
            showManualMenuOnLoad = false;
#if UNITY_EDITOR || UNITY_STANDALONE_WIN || (UNITY_ANDROID && ETERNAL_GALAXY_LAN_ALPHA)
            string provisioning = Resources.Load<TextAsset>("Arrival/TrustedLanServer")?.text;
#if UNITY_EDITOR
            string testTrust = Environment.GetEnvironmentVariable("EG_ARRIVAL_TEST_TRUST");
            if (!string.IsNullOrEmpty(testTrust))
                provisioning = System.IO.File.ReadAllText(testTrust);
#endif
            if (!string.IsNullOrWhiteSpace(provisioning))
            {
                string[] entries = provisioning.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                bundledLanServer = entries[0].Trim();
                var routes = new List<string>();
                for (int i = 1; i < entries.Length; i++)
                    if (ArrivalServer.TryParseLanCode(entries[i].Trim(), out _, out _))
                        routes.Add(entries[i].Trim());
                bundledLanTls = routes.ToArray();
            }
            if (showServerEntryOnLoad)
            {
                showServerEntryOnLoad = false;
                OpenServerEntry();
            }
            else if (allowAutomaticEntry)
            {
                if (!ArrivalServer.Configured || ArrivalServer.LanCode.Length > 0 || !string.IsNullOrEmpty(bundledLanServer))
                    OpenServerEntry();
                else
                    StartVerifiedEntry(automatic: true);
            }
            else
                autoShowServer = false;
#else
            if (allowAutomaticEntry && ArrivalServer.Configured)
                StartVerifiedEntry(automatic: true);
#endif
        }

        private void Update()
        {
#if UNITY_EDITOR || UNITY_STANDALONE_WIN || (UNITY_ANDROID && ETERNAL_GALAXY_LAN_ALPHA)
            if (!discovering && !opening && !signingIn && serverEntry && autoShowServer &&
                Time.realtimeSinceStartup >= nextDiscovery)
                StartCoroutine(FindLanServer());
#endif
            if (retryEntryAt > 0f && !opening && !signingIn && Time.realtimeSinceStartup >= retryEntryAt)
            {
                retryEntryAt = 0f;
                StartVerifiedEntry(automatic: true);
            }
            PollEntryControls();
        }

        private void OnGUI()
        {
            var screen = new Rect(0, 0, Screen.width, Screen.height);
            Fill(screen, Ink);
            if (panorama != null)
                GUI.DrawTexture(screen, panorama, ScaleMode.ScaleAndCrop);
            GUI.DrawTexture(screen, shade, ScaleMode.StretchToFill, true);

            title ??= TextStyle(78, White, FontStyle.Bold);
            caption ??= TextStyle(18, new Color32(207, 220, 220, 255));
            action ??= TextStyle(19, Ink, FontStyle.Bold, TextAnchor.MiddleCenter);
            nameInput ??= TextStyle(21, White);
            Rect safe = Screen.safeArea;
            float scale = Mathf.Min(safe.width / 1000f, safe.height / 460f);
            var position = new Vector3(safe.xMin, Screen.height - safe.center.y - 230f * scale, 0);
            Matrix4x4 previous = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(position, Quaternion.identity, new Vector3(scale, scale, 1));

            if (nicknameInput.IsEditing)
            {
                DrawNicknameEntry();
                GUI.matrix = previous;
                return;
            }

            Fill(new Rect(57, 78, 40, 4), Accent);
            GUI.Label(new Rect(48, 96, 505, 87), "ETERNAL", title);
            GUI.Label(new Rect(48, 172, 505, 87), "GALAXY", title);
            string version = ArrivalServer.ServerVersion;
            GUI.Label(new Rect(56, 263, 505, 29), version == null ? buildCaption : $"{buildCaption} · Сервер {version}", caption);
#if UNITY_EDITOR || UNITY_STANDALONE_WIN || (UNITY_ANDROID && ETERNAL_GALAXY_LAN_ALPHA)
            if (serverEntry)
                DrawServerEntry();
            else
#endif
            if (nicknameEntry)
                DrawNicknameEntry();
            else
                DrawTitleEntry();
            DrawOfflineEntry();
            GUI.matrix = previous;
        }

        private void PollEntryControls()
        {
#if UNITY_EDITOR || UNITY_STANDALONE_WIN || (UNITY_ANDROID && ETERNAL_GALAXY_LAN_ALPHA)

            if (serverEntry)
            {
                if (Input.GetKeyDown(KeyCode.Return) && !discovering)
                    StartCoroutine(FindLanServer());
                return;
            }
#endif
            if (nicknameInput.IsEditing)
            {
                nickname = nicknameInput.Poll(nickname);
                return;
            }

            if (!Input.GetKeyDown(KeyCode.Return) && !Input.GetKeyDown(KeyCode.KeypadEnter))
                return;
            if (nicknameEntry)
                SubmitNickname();
            else
                BeginEntry();
        }

        private void DrawTitleEntry()
        {
            bool configured = ArrivalServer.Configured;
            bool hovered = StartButton.Contains(Event.current.mousePosition);
            Fill(StartButton, hovered ? Color.Lerp(Accent, Color.white, 0.2f) : Accent);
#if UNITY_EDITOR || UNITY_STANDALONE_WIN || (UNITY_ANDROID && ETERNAL_GALAXY_LAN_ALPHA)
            if (!configured)
            {
                if (GUI.Button(StartButton, "Найти сервер", action))
                    OpenServerEntry();
                GUI.Label(new Rect(56, 381, 460, 32), discovering ? "Ищем сервер по Wi-Fi…" :
                    "Поиск в локальной сети. Офлайн доступен отдельно.", caption);
                return;
            }
#endif

            string startLabel = awaitingBrowserSignIn ? "Войти через Яндекс ID" :
                signingIn ? "Подключаемся…" : configured ? "Играть онлайн" : "Создать персонажа";
            if (GUI.Button(StartButton, startLabel, action))
                BeginEntry();
            if (!configured || !string.IsNullOrEmpty(signInStatus))
                GUI.Label(new Rect(56, 382, 460, 28),
                    signInStatus ?? "Локальная версия", caption);
#if UNITY_EDITOR || UNITY_STANDALONE_WIN || (UNITY_ANDROID && ETERNAL_GALAXY_LAN_ALPHA)
            if (!opening && !signingIn && GUI.Button(new Rect(56, 415, 305, 37), "Сервер в локальной сети", caption))
                OpenServerEntry();
#endif
        }

        private void DrawOfflineEntry()
        {
            if (opening)
                return;
            var area = new Rect(713, 422, 249, 35);
            Fill(area, Ink);
            if (GUI.Button(new Rect(area.x + 14, area.y, area.width - 22, area.height), "Играть офлайн", caption))
                StartOffline();
        }

#if UNITY_EDITOR || UNITY_STANDALONE_WIN || (UNITY_ANDROID && ETERNAL_GALAXY_LAN_ALPHA)
        private void OpenServerEntry()
        {
            signInStatus = null;
            retryEntryAt = 0f;
            awaitingBrowserSignIn = false;
            serverEntry = true;
            autoShowServer = true;
            if (!discovering)
                StartCoroutine(FindLanServer());
        }

        private System.Collections.IEnumerator FindLanServer()
        {
            discovering = true;
            int generation = discoveryGeneration;
            string saved = ArrivalServer.LanCode;
            string savedIdentity = ArrivalServer.LanIdentity;
            ArrivalServer.TryParseLanCode(bundledLanServer, out _, out string builtIdentity);
            string identity = builtIdentity ?? savedIdentity;
            var candidates = new List<string>();
            if (identity == savedIdentity && AllowedSignedRoute(saved, builtIdentity != null))
                AddCandidate(saved);
            foreach (string route in bundledLanTls)
                AddCandidate(route);

            if (!string.IsNullOrEmpty(identity))
            {
                List<string> signed = null;
                var discoveryHosts = new List<string>(candidates) { bundledLanServer };
                yield return ArrivalLanDiscovery.Find(identity, discoveryHosts, result => signed = result);
                foreach (string candidate in signed)
                    if (AllowedSignedRoute(candidate, identity == builtIdentity))
                        AddCandidate(candidate);

                foreach (string candidate in candidates)
                {
                    if (opening || signingIn || generation != discoveryGeneration)
                        break;
                    bool reachable = false;
                    yield return ArrivalServer.VerifyTrustedLanServer(candidate, (trusted, message) =>
                    {
                        reachable = trusted;
                        if (!trusted)
                            discoveryFailure = message;
                    });
                    if (opening || signingIn || generation != discoveryGeneration)
                        break;
                    if (!reachable || !ArrivalServer.UseLanCode(candidate, identity))
                        continue;
                    reachableLanCode = candidate;
                    discoveryFailure = null;
                    serverEntry = false;
                    discovering = false;
                    StartVerifiedEntry(automatic: true);
                    yield break;
                }
            }

            discovering = false;
            nextDiscovery = Time.realtimeSinceStartup + 4f;

            void AddCandidate(string code)
            {
                if (!string.IsNullOrEmpty(code) && !candidates.Contains(code))
                    candidates.Add(code);
            }
        }

        private bool AllowedSignedRoute(string code, bool useBundledWorld)
        {
            if (!useBundledWorld || !ArrivalServer.TryParseLanCode(code, out string address, out _))
                return !useBundledWorld;
            var candidate = new Uri(address);
            if (ArrivalServer.TryParseLanCode(bundledLanServer, out string primary, out _) &&
                new Uri(primary).Port == candidate.Port)
                return true;
            foreach (string route in bundledLanTls)
                if (ArrivalServer.TryParseLanCode(route, out string endpoint, out _) &&
                    new Uri(endpoint).Port == candidate.Port)
                    return true;
            return false;
        }

        private void DrawServerEntry()
        {
            if (GUI.Button(new Rect(473, 409, 73, 36), "Назад", caption))
            {
                serverEntry = false;
                autoShowServer = false;
                discoveryGeneration++;
                signInStatus = null;
                return;
            }

            GUI.Label(new Rect(56, 294, 520, 32), discovering
                ? "Ищем и проверяем сервер…" : "Сервер пока недоступен", caption);
            if (discovering)
                return;
            GUI.Label(new Rect(56, 333, 520, 32), "Поиск продолжится автоматически.", caption);
            var retry = new Rect(56, 377, 205, 42);
            Fill(retry, Accent);
            if (GUI.Button(retry, "Искать сейчас", action))
                StartCoroutine(FindLanServer());
            if (!string.IsNullOrEmpty(discoveryFailure))
                DrawConnectionMessage(discoveryFailure);
        }

        private void DrawConnectionMessage(string message)
        {
            connectionMessage ??= new GUIStyle(caption)
            {
                fontSize = 21,
                wordWrap = true,
                alignment = TextAnchor.UpperLeft
            };
            connectionMessage.normal.textColor = White;
            connectionHeading ??= TextStyle(21, Accent, FontStyle.Bold);
            var panel = new Rect(577, 282, 385, 135);
            Fill(panel, Ink);
            Fill(new Rect(panel.x, panel.y, panel.width, 3), Accent);
            GUI.Label(new Rect(593, 292, 353, 28), "Состояние соединения", connectionHeading);
            GUI.Label(new Rect(593, 328, 353, 78), message, connectionMessage);
        }

#endif

        private void DrawNicknameEntry()
        {
            bool editing = nicknameInput.IsEditing;
            float top = editing ? 18 : 294;
            if (editing)
                Fill(new Rect(42, top - 8, 449, 85), Ink);
            GUI.Label(new Rect(56, top, 415, 28), "Ник · до двух слов, цифры в конце", caption);
            var field = new Rect(56, top + 32, 421, 43);
            Fill(field, new Color32(33, 54, 65, 255));
            bool wasEnabled = GUI.enabled;
            GUI.enabled = wasEnabled && !signingIn;
            field.xMin += 12;
            nickname = nicknameInput.Draw(field, nickname, nameInput, caption);
            if (editing || nicknameInput.IsEditing)
            {
                GUI.enabled = wasEnabled;
                return;
            }
            var register = new Rect(56, 379, 245, 42);
            Fill(register, Accent);
            if (GUI.Button(register, "Войти · зарегистрироваться", action))
                SubmitNickname();
            if (GUI.Button(new Rect(310, 379, 90, 42), "Назад", caption))
            {
                nicknameEntry = false;
                signInStatus = null;
            }
            GUI.enabled = wasEnabled;
            if (!string.IsNullOrEmpty(signInStatus))
                GUI.Label(new Rect(56, 425, 515, 30), signInStatus, caption);
        }

        private void SubmitNickname()
        {
            if (opening || signingIn)
                return;
            if (string.IsNullOrWhiteSpace(nickname))
            {
                signInStatus = "Введите ник.";
                return;
            }
            StartCoroutine(Register());
        }

        private System.Collections.IEnumerator Register()
        {
            signingIn = true;
            signInStatus = "Подключаемся…";
            yield return ArrivalServer.RegisterByNickname(nickname, OpenOnlineArrival, ShowMessage);
            signingIn = false;
        }

        private void ShowMessage(string message) => signInStatus = message;

        private void BeginEntry()
        {
            if (opening || signingIn)
                return;
#if UNITY_EDITOR || UNITY_STANDALONE_WIN || (UNITY_ANDROID && ETERNAL_GALAXY_LAN_ALPHA)
            if (!ArrivalServer.Configured || (ArrivalServer.LanCode.Length > 0 && reachableLanCode != ArrivalServer.LanCode))
            {
                OpenServerEntry();
                return;
            }
#endif
            if (!ArrivalServer.Configured)
            {
                StartOffline();
                return;
            }
            StartVerifiedEntry(automatic: false);
        }

        private void StartVerifiedEntry(bool automatic)
        {
            if (opening || signingIn)
                return;
            if (!ArrivalServer.Configured)
            {
                signInStatus = "Сервер входа недоступен.";
                return;
            }
            automaticEntry = automatic;
            retryEntryAt = 0f;
            if (ArrivalServer.SignedIn)
            {
                OpenOnlineArrival();
                return;
            }
            StartCoroutine(ChooseEntry());
        }

        private System.Collections.IEnumerator ChooseEntry()
        {
            signingIn = true;
            signInStatus = "Подключаемся…";
            string mode = null;
            yield return ArrivalServer.EntryMode(value => mode = value, ShowMessage, timeout: 6);
            if (opening)
                yield break;
            if (mode == "nickname")
            {
                nickname = ArrivalServer.LastNickname;
                nicknameEntry = true;
                signInStatus = null;
                if (!string.IsNullOrWhiteSpace(nickname))
                {
                    yield return Register();
                    yield break;
                }
            }
            else if (mode == "yandex")
            {
                awaitingBrowserSignIn = automaticEntry;
                if (awaitingBrowserSignIn)
                    signInStatus = "Сервер найден. Для входа нужен Яндекс ID.";
                else
                    yield return ArrivalServer.SignIn(OpenOnlineArrival, ShowMessage);
            }
            else if (automaticEntry)
            {
#if UNITY_EDITOR || UNITY_STANDALONE_WIN || (UNITY_ANDROID && ETERNAL_GALAXY_LAN_ALPHA)
                if (ArrivalServer.LanCode.Length > 0)
                {
                    reachableLanCode = null;
                    discoveryFailure = signInStatus;
                    serverEntry = true;
                    nextDiscovery = Time.realtimeSinceStartup + 4f;
                }
                else
#endif
                    retryEntryAt = Time.realtimeSinceStartup + 6f;
            }
            signingIn = false;
        }
        private void OpenArrival()
        {
            if (opening)
                return;
            opening = true;
            SceneManager.LoadSceneAsync(ArrivalScene, LoadSceneMode.Single);
        }

        private static GUIStyle TextStyle(int size, Color text, FontStyle weight = FontStyle.Normal,
            TextAnchor alignment = TextAnchor.MiddleLeft)
        {
            var style = new GUIStyle(GUI.skin.label)
            {
                fontSize = size,
                fontStyle = weight,
                alignment = alignment,
                clipping = TextClipping.Clip
            };
            style.normal.textColor = text;
            style.hover.textColor = text;
            style.active.textColor = text;
            style.focused.textColor = text;
            return style;
        }

        private static void Fill(Rect area, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = previous;
        }

        private void OnDestroy()
        {
            Destroy(shade);
        }
    }
}
