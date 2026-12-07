using UnityEngine;
using UnityEngine.SceneManagement;

namespace EternalGalaxy
{
    public sealed class ArrivalTitle : MonoBehaviour
    {
        private const string ArrivalScene = "PlanetStart";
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
        private string signInStatus;
        private string nickname;
        private bool nicknameEntry;
        private TouchScreenKeyboard keyboard;
        private GUIStyle nameInput;
#if UNITY_ANDROID && ETERNAL_GALAXY_LAN_ALPHA && !UNITY_EDITOR
        private static bool showServerEntryOnLoad;
        private bool serverEntry;
        private string serverCode;
        private bool discovering;
        private string discoveredCode;
        private string checkedServerCode;
        private bool updateReady;
#endif

        internal static void ReturnToServerEntry()
        {
#if UNITY_ANDROID && ETERNAL_GALAXY_LAN_ALPHA && !UNITY_EDITOR
            showServerEntryOnLoad = true;
#endif
            SceneManager.LoadSceneAsync("ArrivalTitle", LoadSceneMode.Single);
        }

        private void Awake()
        {
            Screen.orientation = ScreenOrientation.LandscapeLeft;
            Application.targetFrameRate = 60;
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
#if UNITY_ANDROID && ETERNAL_GALAXY_LAN_ALPHA && !UNITY_EDITOR
            if (showServerEntryOnLoad)
            {
                showServerEntryOnLoad = false;
                OpenServerEntry();
            }
            else if (!ArrivalServer.Configured || ArrivalServer.LanCode.Length > 0)
                StartCoroutine(FindLanServer());
#endif
        }

        private void Update()
        {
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

            Fill(new Rect(57, 78, 40, 4), Accent);
            GUI.Label(new Rect(48, 96, 505, 87), "ETERNAL", title);
            GUI.Label(new Rect(48, 172, 505, 87), "GALAXY", title);
            GUI.Label(new Rect(56, 263, 350, 29), "Новая Эдем", caption);
#if UNITY_ANDROID && ETERNAL_GALAXY_LAN_ALPHA && !UNITY_EDITOR
            if (updateReady)
                DrawUpdateReady();
            else if (serverEntry)
                DrawServerEntry();
            else
#endif
            if (nicknameEntry)
                DrawNicknameEntry();
            else
                DrawTitleEntry();
            GUI.matrix = previous;
        }

        private void PollEntryControls()
        {
#if UNITY_ANDROID && ETERNAL_GALAXY_LAN_ALPHA && !UNITY_EDITOR
            if (updateReady)
                return;
            if (serverEntry)
            {
                if (keyboard != null && keyboard.status != TouchScreenKeyboard.Status.Visible)
                {
                    if (keyboard.status == TouchScreenKeyboard.Status.Done)
                        serverCode = keyboard.text.Trim();
                    keyboard = null;
                }
                return;
            }
#endif
            if (keyboard != null)
            {
                if (keyboard.status != TouchScreenKeyboard.Status.Canceled)
                    nickname = keyboard.text;
                if (keyboard.status != TouchScreenKeyboard.Status.Visible)
                    keyboard = null;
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
#if UNITY_ANDROID && ETERNAL_GALAXY_LAN_ALPHA && !UNITY_EDITOR
            if (!configured)
            {
                if (GUI.Button(StartButton, "Подключиться по Wi-Fi", action))
                    OpenServerEntry();
                GUI.Label(new Rect(56, 382, 460, 28), discovering ? "Ищем сервер по Wi-Fi…" :
                    "Сервер нужен для торговли и сохранения персонажа.", caption);
                if (GUI.Button(new Rect(56, 415, 305, 37), "Играть без сервера", caption))
                    OpenArrival();
                return;
            }
#endif

            if (GUI.Button(StartButton, configured ? "Начать игру" : "Создать персонажа", action))
                BeginEntry();
            if (!configured || !string.IsNullOrEmpty(signInStatus))
                GUI.Label(new Rect(56, 382, 460, 28),
                    signInStatus ?? "Локальная версия", caption);
#if UNITY_ANDROID && ETERNAL_GALAXY_LAN_ALPHA && !UNITY_EDITOR
            if (!opening && !signingIn && GUI.Button(new Rect(56, 415, 305, 37), "Сервер по Wi-Fi", caption))
                OpenServerEntry();
#endif
        }

#if UNITY_ANDROID && ETERNAL_GALAXY_LAN_ALPHA && !UNITY_EDITOR
        private void OpenServerEntry()
        {
            serverCode = ArrivalServer.LanCode;
            signInStatus = null;
            serverEntry = true;
            if (!discovering)
                StartCoroutine(FindLanServer());
        }

        private void DrawUpdateReady()
        {
            GUI.Label(new Rect(56, 292, 515, 30), "Доступна новая версия клиента.", caption);
            var releases = new Rect(56, 331, 225, 45);
            Fill(releases, Accent);
            if (GUI.Button(releases, "Открыть GitHub Releases", action))
                Application.OpenURL("https://github.com/i-strannik-i/eternal-galaxy/releases");
            if (GUI.Button(new Rect(296, 331, 120, 45), "Позже", caption))
            {
                updateReady = false;
                BeginEntry();
            }
        }

        private System.Collections.IEnumerator CheckClientUpdate()
        {
            signingIn = true;
            signInStatus = "Проверяем версию клиента…";
            yield return ArrivalClientUpdate.Check(available => updateReady = available);
            signingIn = false;
            if (!updateReady)
                StartCoroutine(ChooseEntry());
        }

        private System.Collections.IEnumerator FindLanServer()
        {
            discovering = true;
            discoveredCode = null;
            yield return ArrivalLanDiscovery.Find(matches =>
            {
                if (ArrivalServer.TryParseLanCode(ArrivalServer.LanCode, out _, out string trustedHash))
                {
                    foreach (string match in matches)
                    {
                        if (ArrivalServer.TryParseLanCode(match, out _, out string hash) && hash == trustedHash)
                        {
                            if (match != ArrivalServer.LanCode && !signingIn && !opening)
                                ArrivalServer.UseLanCode(match);
                            return;
                        }
                    }
                }
                if (matches.Count == 1)
                {
                    discoveredCode = matches[0];
                    if (!serverEntry && !ArrivalServer.Configured && !opening && keyboard == null)
                    {
                        serverCode = "";
                        serverEntry = true;
                    }
                }
                else if (serverEntry && keyboard == null)
                    signInStatus = matches.Count == 0 ? "Сервер не найден. Можно ввести полный код." :
                        "Найдено несколько серверов. Введите код нужного.";
            });
            discovering = false;
        }

        private void DrawServerEntry()
        {
            if (discoveredCode != null && keyboard == null &&
                ArrivalServer.TryParseLanCode(discoveredCode, out string address, out string hash))
            {
                string fingerprint = System.BitConverter.ToString(System.Convert.FromBase64String(hash), 0, 8).Replace("-", "");
                GUI.Label(new Rect(56, 290, 515, 30), "Найден сервер · " + new System.Uri(address).Authority, caption);
                GUI.Label(new Rect(56, 320, 515, 30), "Сверьте код в окне сервера · " + fingerprint, caption);
                var trust = new Rect(56, 365, 193, 42);
                Fill(trust, Accent);
                if (GUI.Button(trust, "Код совпадает", action))
                    ConnectLan(discoveredCode);
                if (GUI.Button(new Rect(258, 365, 145, 42), "Ввести код", caption))
                    discoveredCode = null;
                if (GUI.Button(new Rect(414, 365, 82, 42), "Назад", caption))
                    serverEntry = false;
                return;
            }

            GUI.Label(new Rect(56, 292, 515, 30), discovering ? "Ищем сервер по Wi-Fi…" : "Вставьте код из окна сервера", caption);
            var field = new Rect(56, 325, 468, 43);
            Fill(field, new Color32(33, 54, 65, 255));
            GUI.Label(new Rect(67, 325, 447, 43), string.IsNullOrEmpty(serverCode) ? "Код сервера" : serverCode, caption);
            if (keyboard == null && GUI.Button(field, "", GUIStyle.none))
                keyboard = TouchScreenKeyboard.Open(serverCode, TouchScreenKeyboardType.ASCIICapable,
                    false, false, false, false, "Код сервера", 96);

            var connect = new Rect(56, 382, 185, 42);
            Fill(connect, Accent);
            if (keyboard == null && GUI.Button(connect, "Подключиться", action))
                ConnectLan(serverCode);
            if (keyboard == null && GUI.Button(new Rect(252, 382, 105, 42), "Вставить", caption))
                serverCode = GUIUtility.systemCopyBuffer.Trim();
            if (keyboard == null && GUI.Button(new Rect(375, 382, 90, 42), "Назад", caption))
            {
                serverEntry = false;
                signInStatus = null;
            }
            if (!string.IsNullOrEmpty(signInStatus))
                GUI.Label(new Rect(56, 426, 515, 30), signInStatus, caption);
        }

        private void ConnectLan(string code)
        {
            if (!ArrivalServer.UseLanCode(code ?? ""))
            {
                signInStatus = "Проверьте код из окна сервера.";
                return;
            }
            serverEntry = false;
            BeginEntry();
        }
#endif

        private void DrawNicknameEntry()
        {
            GUI.Label(new Rect(56, 294, 380, 28), "Ник · до двух слов, цифры в конце", caption);
            Fill(new Rect(56, 326, 350, 43), new Color32(33, 54, 65, 255));
            bool wasEnabled = GUI.enabled;
            GUI.enabled = wasEnabled && !signingIn;
            float width = Application.isMobilePlatform ? 252 : 325;
            if (keyboard == null)
                nickname = GUI.TextField(new Rect(70, 326, width, 43), nickname ?? "", 24, nameInput);
            else
                GUI.Label(new Rect(70, 326, width, 43), nickname, nameInput);
            if (Application.isMobilePlatform)
            {
                var openKeyboard = new Rect(334, 329, 69, 37);
                Fill(openKeyboard, Accent);
                if (GUI.Button(openKeyboard, "Ввод", action))
                    keyboard = TouchScreenKeyboard.Open(nickname ?? "", TouchScreenKeyboardType.Default,
                        false, false, false, false, "", 24);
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
            yield return ArrivalServer.RegisterByNickname(nickname, OpenArrival, ShowMessage);
            signingIn = false;
        }

        private void ShowMessage(string message) => signInStatus = message;

        private void BeginEntry()
        {
            if (opening || signingIn)
                return;
#if UNITY_ANDROID && ETERNAL_GALAXY_LAN_ALPHA && !UNITY_EDITOR
            if (!ArrivalServer.Configured)
            {
                OpenServerEntry();
                return;
            }
#endif
            if (!ArrivalServer.Configured || ArrivalServer.SignedIn)
            {
                OpenArrival();
                return;
            }

#if UNITY_ANDROID && ETERNAL_GALAXY_LAN_ALPHA && !UNITY_EDITOR
            string lanCode = ArrivalServer.LanCode;
            if (lanCode.Length > 0 && lanCode != checkedServerCode)
            {
                checkedServerCode = lanCode;
                StartCoroutine(CheckClientUpdate());
                return;
            }
#endif
            StartCoroutine(ChooseEntry());
        }

        private System.Collections.IEnumerator ChooseEntry()
        {
            signingIn = true;
            signInStatus = "Подключаемся…";
            string mode = null;
            yield return ArrivalServer.EntryMode(value => mode = value, ShowMessage);
            if (mode == "nickname")
            {
                nickname = ArrivalServer.LastNickname;
                nicknameEntry = true;
                signInStatus = null;
            }
            else if (mode == "yandex")
                yield return ArrivalServer.SignIn(OpenArrival, ShowMessage);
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
