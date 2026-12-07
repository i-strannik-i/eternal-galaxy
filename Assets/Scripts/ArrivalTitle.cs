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
            if (nicknameEntry)
                DrawNicknameEntry();
            else
                DrawTitleEntry();
            GUI.matrix = previous;
        }

        private void PollEntryControls()
        {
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
            bool hovered = StartButton.Contains(Event.current.mousePosition);
            Fill(StartButton, hovered ? Color.Lerp(Accent, Color.white, 0.2f) : Accent);
            if (GUI.Button(StartButton, ArrivalServer.Configured ? "Начать игру" : "Создать персонажа", action))
                BeginEntry();
            if (!ArrivalServer.Configured || !string.IsNullOrEmpty(signInStatus))
                GUI.Label(new Rect(56, 382, 460, 28),
                    ArrivalServer.Configured ? signInStatus : "Локальная версия", caption);
        }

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
            if (!ArrivalServer.Configured || ArrivalServer.SignedIn)
            {
                OpenArrival();
                return;
            }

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
