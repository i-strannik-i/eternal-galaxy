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
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
                BeginEntry();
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
            Rect safe = Screen.safeArea;
            float scale = Mathf.Min(safe.width / 1000f, safe.height / 460f);
            var position = new Vector3(safe.xMin, Screen.height - safe.center.y - 230f * scale, 0);
            Matrix4x4 previous = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(position, Quaternion.identity, new Vector3(scale, scale, 1));

            Fill(new Rect(57, 78, 40, 4), Accent);
            GUI.Label(new Rect(48, 96, 505, 87), "ETERNAL", title);
            GUI.Label(new Rect(48, 172, 505, 87), "GALAXY", title);
            GUI.Label(new Rect(56, 263, 350, 29), "Новая Эдем", caption);
            bool hovered = StartButton.Contains(Event.current.mousePosition);
            Fill(StartButton, hovered ? Color.Lerp(Accent, Color.white, 0.2f) : Accent);
            if (GUI.Button(StartButton, ArrivalServer.Configured ? "Войти через Яндекс ID" : "Создать персонажа", action))
                BeginEntry();
            if (!ArrivalServer.Configured || !string.IsNullOrEmpty(signInStatus))
                GUI.Label(new Rect(56, 382, 460, 28),
                    ArrivalServer.Configured ? signInStatus : "Локальная версия", caption);
            GUI.matrix = previous;
        }

        private void BeginEntry()
        {
            if (opening || signingIn)
                return;
            if (!ArrivalServer.Configured || ArrivalServer.SignedIn)
            {
                OpenArrival();
                return;
            }

            StartCoroutine(SignIn());
        }

        private System.Collections.IEnumerator SignIn()
        {
            signingIn = true;
            yield return ArrivalServer.SignIn(OpenArrival, message => signInStatus = message);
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
