using UnityEngine;
using UnityEngine.SceneManagement;

namespace EternalGalaxy
{
    public sealed partial class ArrivalTitle : MonoBehaviour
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
        private readonly NicknameInput nicknameInput = new NicknameInput();
        private GUIStyle nameInput;
        private string buildCaption;
#if UNITY_ANDROID && ETERNAL_GALAXY_LAN_ALPHA && !UNITY_EDITOR
        private static bool showServerEntryOnLoad;
        private bool serverEntry;
        private bool discovering;
        private bool autoShowServer = true;
        private bool autoLanSignIn;
        private string bundledLanServer;
        private string bundledLanTls;
        private float nextDiscovery;
        private System.Collections.Generic.List<string> foundServers;
        private string pendingServer;
        private string expectedPin;
        private string enteredPin = "";
        private float pinExpires;
        private bool requestingPin;
        private string discoveryFailure;
        private GUIStyle connectionMessage;
        private GUIStyle connectionHeading;
        private GUIStyle serverAddressLabel;
        private int pinAttempts;
        private int pairingGeneration;
        private string checkedServerCode;
        private int offeredUpdate;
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
#if UNITY_ANDROID && ETERNAL_GALAXY_LAN_ALPHA && !UNITY_EDITOR
            string[] bundledCodes = Resources.Load<TextAsset>("Arrival/TrustedLanServer")?.text.Split(
                new[] { '\r', '\n' }, System.StringSplitOptions.RemoveEmptyEntries);
            if (bundledCodes != null && bundledCodes.Length > 0)
            {
                bundledLanServer = bundledCodes[0].Trim();
                if (bundledCodes.Length > 1 &&
                    ArrivalServer.TryParseLanCode(bundledLanServer, out string identityAddress, out _) &&
                    ArrivalServer.TryParseLanCode(bundledCodes[1].Trim(), out string tlsAddress, out _) &&
                    identityAddress == tlsAddress)
                    bundledLanTls = bundledCodes[1].Trim();
            }
            if (showServerEntryOnLoad)
            {
                showServerEntryOnLoad = false;
                OpenServerEntry();
            }
            else if (!ArrivalServer.Configured || ArrivalServer.LanCode.Length > 0 || !string.IsNullOrEmpty(bundledLanServer))
                StartCoroutine(FindLanServer());
#endif
        }

        private void Update()
        {
#if UNITY_ANDROID && ETERNAL_GALAXY_LAN_ALPHA && !UNITY_EDITOR
            if (!discovering && !opening && !signingIn && !nicknameEntry && offeredUpdate == 0 && pendingServer == null &&
                (serverEntry || autoShowServer && (!ArrivalServer.Configured || ArrivalServer.LanCode.Length > 0)) &&
                Time.realtimeSinceStartup >= nextDiscovery)
                StartCoroutine(FindLanServer());
#endif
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
            GUI.Label(new Rect(56, 263, 350, 29), buildCaption, caption);
#if UNITY_ANDROID && ETERNAL_GALAXY_LAN_ALPHA && !UNITY_EDITOR
            if (offeredUpdate > 0)
                DrawUpdateReady();
            else if (serverEntry)
                DrawServerEntry();
            else
#endif
            if (nicknameEntry)
                DrawNicknameEntry();
#if ETERNAL_GALAXY_HTTPS_ALPHA
            else if (httpsEntry)
                DrawHttpsEntry();
#endif
            else
                DrawTitleEntry();
            DrawOfflineEntry();
            GUI.matrix = previous;
        }

        private void PollEntryControls()
        {
#if ETERNAL_GALAXY_HTTPS_ALPHA
            if (httpsEntry)
            {
                PollHttpsKeyboard();
                return;
            }
#endif
#if UNITY_ANDROID && ETERNAL_GALAXY_LAN_ALPHA && !UNITY_EDITOR
            if (offeredUpdate > 0)
                return;
            if (serverEntry)
            {
                if (expectedPin != null)
                {
                    foreach (char character in Input.inputString)
                    {
                        if (character >= '0' && character <= '9')
                            AppendPinDigit(character);
                        else if (character == '\b')
                            ErasePinDigit();
                        if (expectedPin == null || !serverEntry)
                            break;
                    }
                }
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
#if ETERNAL_GALAXY_HTTPS_ALPHA
            if (!configured)
            {
                if (GUI.Button(StartButton, "Указать HTTPS-сервер", action))
                    OpenHttpsEntry();
                return;
            }
            if (!opening && !signingIn && GUI.Button(new Rect(56, 415, 305, 37), "Адрес сервера", caption))
                OpenHttpsEntry();
#endif
#if UNITY_ANDROID && ETERNAL_GALAXY_LAN_ALPHA && !UNITY_EDITOR
            if (!configured)
            {
                if (GUI.Button(StartButton, "Подключиться по Wi-Fi", action))
                    OpenServerEntry();
                GUI.Label(new Rect(56, 381, 460, 32), discovering ? "Ищем сервер по Wi-Fi…" :
                    "Для торговли нужен сервер.", caption);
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

        private void DrawOfflineEntry()
        {
            if (opening)
                return;
            var area = new Rect(713, 422, 249, 35);
            Fill(area, Ink);
            if (GUI.Button(new Rect(area.x + 14, area.y, area.width - 22, area.height), "Играть без сервера", caption))
            {
                ArrivalServer.OfflineMode = true;
                OpenArrival();
            }
        }

#if UNITY_ANDROID && ETERNAL_GALAXY_LAN_ALPHA && !UNITY_EDITOR
        private void OpenServerEntry()
        {
            signInStatus = null;
            serverEntry = true;
            autoShowServer = true;
            if (!discovering)
                StartCoroutine(FindLanServer());
        }

        private void DrawUpdateReady()
        {
            GUI.Label(new Rect(56, 292, 515, 30), "Доступна новая версия. Скачать?", caption);
            var releases = new Rect(56, 331, 130, 45);
            Fill(releases, Accent);
            if (GUI.Button(releases, "Да", action))
                ArrivalClientUpdate.OpenReleases();
            if (GUI.Button(new Rect(202, 331, 120, 45), "Нет", caption))
            {
                ArrivalClientUpdate.Skip(offeredUpdate);
                offeredUpdate = 0;
                BeginEntry();
            }
        }

        private System.Collections.IEnumerator CheckClientUpdate()
        {
            signingIn = true;
            signInStatus = "Проверяем версию клиента…";
            yield return ArrivalClientUpdate.Check(version => offeredUpdate = version);
            signingIn = false;
            if (offeredUpdate == 0)
                StartCoroutine(ChooseEntry());
        }

        private System.Collections.IEnumerator FindLanServer()
        {
            discovering = true;
            string failedProbe = null;
            int generation = pairingGeneration;
            System.Collections.Generic.List<string> matches = null;
            System.Collections.Generic.Dictionary<string, string> verified = null;
            ArrivalServer.TryParseLanCode(bundledLanServer, out _, out string bundledIdentity);
            string[] identities = { ArrivalServer.LanIdentity, bundledIdentity };
            string[] trust = { ArrivalServer.LanCode, bundledLanServer };
            yield return ArrivalLanDiscovery.Find(identities, trust, (result, proofs) =>
            {
                matches = result;
                verified = proofs;
            });
            foundServers = matches;
            if (!opening && !signingIn && generation == pairingGeneration && pendingServer == null)
            {
                var tried = new System.Collections.Generic.HashSet<string>();
                bool knowsServer = false;
                foreach (string candidate in verified.Keys)
                    tried.Add(candidate);
                var candidates = new System.Collections.Generic.List<string>(verified.Keys);
                if (bundledLanTls != null && tried.Add(bundledLanTls))
                    candidates.Add(bundledLanTls);
                foreach (string known in trust)
                {
                    if (!ArrivalServer.TryParseLanCode(known, out _, out string trustedHash))
                        continue;
                    knowsServer = true;
                    foreach (string match in matches)
                        if (ArrivalServer.TryParseLanCode(match, out _, out string hash) && hash == trustedHash && tried.Add(match))
                            candidates.Add(match);
                    if (tried.Add(known))
                        candidates.Add(known);
                }
                foreach (string candidate in candidates)
                {
                    bool reachable = false;
                    yield return ArrivalServer.VerifyTrustedLanServer(candidate, (trusted, error) =>
                    {
                        reachable = trusted;
                        failedProbe ??= error;
                    });
                    if (opening || signingIn || generation != pairingGeneration)
                    {
                        discovering = false;
                        yield break;
                    }
                    verified.TryGetValue(candidate, out string identity);
                    if (identity == null && candidate == bundledLanTls)
                        identity = bundledIdentity;
                    if (!reachable || !ArrivalServer.UseLanCode(candidate, identity))
                        continue;
                    discoveryFailure = null;
                    serverEntry = false;
                    discovering = false;
                    autoLanSignIn = autoShowServer;
                    BeginEntry();
                    yield break;
                }
                discoveryFailure = failedProbe;
                if (matches.Count > 0 && (serverEntry || autoShowServer && !ArrivalServer.Configured))
                {
                    serverEntry = true;
                    if (matches.Count == 1 && !knowsServer)
                        StartCoroutine(RequestPin(matches[0]));
                }
                else if (discoveryFailure != null && autoShowServer)
                    serverEntry = true;
            }
            discovering = false;
            nextDiscovery = Time.realtimeSinceStartup + 3f;
        }

        private System.Collections.IEnumerator RequestPin(string server)
        {
            int generation = ++pairingGeneration;
            requestingPin = true;
            pendingServer = server;
            enteredPin = "";
            expectedPin = null;
            pinAttempts = 0;
            signInStatus = null;
            discoveryFailure = null;
            yield return ArrivalServer.PairWithServer(server, (pin, error) =>
            {
                if (generation != pairingGeneration)
                    return;
                requestingPin = false;
                expectedPin = pin;
                pinExpires = Time.realtimeSinceStartup + 120f;
                signInStatus = error;
                if (error != null)
                {
                    pendingServer = null;
                    nextDiscovery = Time.realtimeSinceStartup + 5f;
                }
            });
        }

        private void DrawServerEntry()
        {
            var back = new Rect(473, 409, 73, 36);
            if (GUI.Button(back, "Назад", caption))
            {
                serverEntry = false;
                autoShowServer = false;
                requestingPin = false;
                pendingServer = null;
                expectedPin = null;
                pairingGeneration++;
                signInStatus = null;
                return;
            }

            if (pendingServer == null)
            {
                int count = foundServers?.Count ?? 0;
                string failure = discoveryFailure ?? signInStatus;
                if (discovering)
                {
                    if (failure != null)
                        DrawConnectionMessage(failure);
                    GUI.Label(new Rect(56, 294, 520, 32), "Ищем и проверяем сервер по Wi-Fi…", caption);
                    return;
                }
                if (failure != null)
                {
                    DrawConnectionMessage(failure);
                    if (PrimaryServerButton(new Rect(56, 331, 195, 43), "Найти заново"))
                    {
                        signInStatus = null;
                        StartCoroutine(FindLanServer());
                    }
                    serverAddressLabel ??= new GUIStyle(caption)
                    {
                        wordWrap = false,
                        alignment = TextAnchor.MiddleLeft
                    };
                    for (int i = 0; i < Mathf.Min(count, 3); i++)
                    {
                        string server = foundServers[i];
                        if (ArrivalServer.TryParseLanCode(server, out string address, out _) &&
                            GUI.Button(new Rect(56 + i * 168, 376, 166, 29), new System.Uri(address).Authority, serverAddressLabel))
                            StartCoroutine(RequestPin(server));
                    }
                    return;
                }
                GUI.Label(new Rect(56, 294, 520, 28), count > 0 ? "Выберите сервер" : "Поиск сервера по Wi-Fi", caption);
                if (count > 0)
                {
                    for (int i = 0; i < Mathf.Min(count, 3); i++)
                    {
                        string server = foundServers[i];
                        if (ArrivalServer.TryParseLanCode(server, out string address, out _) &&
                            GUI.Button(new Rect(56, 325 + i * 31, 325, 29), new System.Uri(address).Authority, caption))
                            StartCoroutine(RequestPin(server));
                    }
                }
                else
                {
                    GUI.Label(new Rect(56, 327, 555, 38), "Запустите сервер на ПК в той же сети Wi-Fi.", caption);
                    if (PrimaryServerButton(new Rect(56, 379, 195, 43), "Найти сервер") && !discovering)
                        StartCoroutine(FindLanServer());
                }
                return;
            }

            if (requestingPin)
            {
                GUI.Label(new Rect(56, 300, 510, 34), "Запрашиваем код на компьютере…", caption);
                return;
            }
            if (expectedPin == null || Time.realtimeSinceStartup >= pinExpires)
            {
                DrawConnectionMessage(signInStatus ?? "Срок действия кода истёк.");
                if (!discovering && PrimaryServerButton(new Rect(56, 331, 195, 43), "Найти заново"))
                {
                    pendingServer = null;
                    expectedPin = null;
                    signInStatus = null;
                    StartCoroutine(FindLanServer());
                }
                return;
            }

            GUI.Label(new Rect(56, 292, 510, 33), "Введите 4 цифры со страницы сервера на ПК", caption);
            for (int i = 0; i < 4; i++)
            {
                var cell = new Rect(56 + i * 45, 332, 39, 43);
                Fill(cell, new Color32(33, 54, 65, 255));
                GUI.Label(new Rect(cell.x + 12, cell.y, 26, 43),
                    i < enteredPin.Length ? enteredPin[i].ToString() : "·", nameInput);
            }
            DrawPinPad();
            if (!string.IsNullOrEmpty(signInStatus))
                GUI.Label(new Rect(56, 386, 221, 52), signInStatus, caption);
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
            GUI.Label(new Rect(593, 292, 353, 28), "Ошибка подключения", connectionHeading);
            GUI.Label(new Rect(593, 328, 353, 78), message, connectionMessage);
        }

        private void DrawPinPad()
        {
            for (int i = 0; i < 10; i++)
            {
                int column = i == 9 ? 1 : i % 3;
                char digit = i == 9 ? '0' : (char)('1' + i);
                var cell = new Rect(289 + column * 55, 323 + i / 3 * 31, 51, 28);
                if (PinButton(cell, digit.ToString()))
                {
                    AppendPinDigit(digit);
                    return;
                }
            }
            if (PinButton(new Rect(399, 416, 51, 28), "⌫"))
                ErasePinDigit();
        }

        private bool PinButton(Rect area, string value)
        {
            Fill(area, area.Contains(Event.current.mousePosition) ? Accent : new Color32(99, 178, 169, 255));
            return GUI.Button(area, value, action);
        }

        private void AppendPinDigit(char digit)
        {
            if (enteredPin.Length >= 4)
                return;
            enteredPin += digit;
            signInStatus = null;
            if (enteredPin.Length == 4)
                ConfirmPin();
        }

        private void ErasePinDigit()
        {
            if (enteredPin.Length > 0)
                enteredPin = enteredPin.Substring(0, enteredPin.Length - 1);
        }

        private bool PrimaryServerButton(Rect area, string text)
        {
            Fill(area, Accent);
            return GUI.Button(area, text, action);
        }

        private void ConfirmPin()
        {
            if (expectedPin == null || Time.realtimeSinceStartup >= pinExpires)
                return;
            if (!string.Equals(enteredPin, expectedPin, System.StringComparison.Ordinal))
            {
                enteredPin = "";
                if (++pinAttempts >= 3)
                {
                    expectedPin = null;
                    signInStatus = "Запросите новый код.";
                }
                else
                    signInStatus = "Код не совпал. Проверьте страницу на ПК.";
                return;
            }
            if (!ArrivalServer.UseLanCode(pendingServer))
                return;
            expectedPin = null;
            pendingServer = null;
            serverEntry = false;
            BeginEntry();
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
            yield return ArrivalServer.RegisterByNickname(nickname, OpenArrival, ShowMessage);
            signingIn = false;
        }

        private void ShowMessage(string message) => signInStatus = message;

        private void BeginEntry()
        {
            if (opening || signingIn)
                return;
#if ETERNAL_GALAXY_HTTPS_ALPHA
            if (!ArrivalServer.Configured)
            {
                OpenHttpsEntry();
                return;
            }
#endif
#if UNITY_ANDROID && ETERNAL_GALAXY_LAN_ALPHA && !UNITY_EDITOR
            if (!ArrivalServer.Configured)
            {
                OpenServerEntry();
                return;
            }
            if (discovering && ArrivalServer.LanCode.Length > 0)
            {
                signInStatus = "Проверяем сертификат сервера…";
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
#if UNITY_ANDROID && ETERNAL_GALAXY_LAN_ALPHA && !UNITY_EDITOR
                bool useSavedName = autoLanSignIn && !string.IsNullOrWhiteSpace(nickname);
                autoLanSignIn = false;
                if (useSavedName)
                {
                    yield return Register();
                    yield break;
                }
#endif
            }
            else if (mode == "yandex")
#if ETERNAL_GALAXY_HTTPS_ALPHA
                ShowMessage("Для этой сборки нужен сервер Eternal Galaxy Alpha.");
#else
                yield return ArrivalServer.SignIn(OpenArrival, ShowMessage);
#endif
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
