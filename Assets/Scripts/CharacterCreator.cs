using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

namespace EternalGalaxy
{
    internal sealed class CharacterCreator
    {
        private const string OfflinePilotPreference = "new-eden.offline-pilot.v1";
        private static readonly Regex NicknamePattern = new Regex(@"\A\p{L}+(?: \p{L}+)?(?: ?[0-9]+)?\z",
            RegexOptions.CultureInvariant);

        private static readonly string[] BodyTypes = { "Мужской", "Женский" };
        private static readonly string[] Backgrounds = { "Инженер", "Исследователь", "Торговец" };
        private static readonly string[] Uniforms = { "Графит", "Лазурь", "Охра" };
        private static readonly Color32[] UniformColors = { new Color32(59, 74, 94, 255),
            new Color32(24, 119, 125, 255), new Color32(172, 91, 48, 255) };
        private static readonly string[] Complexions = { "Светлый", "Тёплый", "Глубокий" };
        private static readonly Color[] SkinColors = { new Color(1.11f, 1.05f, 1.02f),
            new Color(0.95f, 0.79f, 0.65f), new Color(0.67f, 0.51f, 0.45f) };
        private static readonly Color Panel = new Color32(15, 23, 34, 249);
        private static readonly Color Field = new Color32(27, 38, 51, 255);
        private static readonly Color Accent = new Color32(105, 227, 205, 255);
        private static readonly Color Muted = new Color32(164, 184, 197, 255);

        private GUIStyle title;
        private GUIStyle caption;
        private GUIStyle centered;
        private GUIStyle input;
        private readonly NicknameInput nicknameInput = new NicknameInput();
        private int background;
        private int uniform = 1;
        private int complexion;

        public bool Female { get; private set; }
        public string Nickname { get; private set; } = "странник";
        public string Background => Backgrounds[background];
        public Color Outfit => UniformColors[uniform];
        public Color Skin => SkinColors[complexion];
        public float Angle { get; private set; }
        public bool EditingName => nicknameInput.IsEditing;

        public void PollNickname() => Nickname = nicknameInput.Poll(Nickname);

        public void SuggestName(string name)
        {
            Nickname = name ?? "";
        }

        public ArrivalServer.Character Draft() => new ArrivalServer.Character
        {
            name = Nickname,
            female = Female,
            complexion = complexion,
            uniform = uniform,
            background = background
        };

        public void Apply(ArrivalServer.Character character)
        {
            Nickname = character.name;
            Female = character.female;
            complexion = character.complexion;
            uniform = character.uniform;
            background = character.background;
        }

        internal void SaveOfflinePilot()
        {
            PlayerPrefs.SetString(OfflinePilotPreference, JsonUtility.ToJson(Draft()));
            PlayerPrefs.Save();
        }

        internal bool RestoreOfflinePilot()
        {
            string saved = PlayerPrefs.GetString(OfflinePilotPreference);
            if (string.IsNullOrEmpty(saved))
                return false;
            ArrivalServer.Character pilot;
            try { pilot = JsonUtility.FromJson<ArrivalServer.Character>(saved); }
            catch (System.ArgumentException) { return false; }
            if (pilot == null || string.IsNullOrEmpty(pilot.name) || pilot.name.Length > 24 ||
                !NicknamePattern.IsMatch(pilot.name))
                return false;
            pilot.complexion = Mathf.Clamp(pilot.complexion, 0, Complexions.Length - 1);
            pilot.uniform = Mathf.Clamp(pilot.uniform, 0, Uniforms.Length - 1);
            pilot.background = Mathf.Clamp(pilot.background, 0, Backgrounds.Length - 1);
            Apply(pilot);
            return true;
        }

        public bool Draw()
        {
            InitializeStyles();
            float panelHeight = EditingName ? 165 : 480;
            Fill(new Rect(0, 0, 490, panelHeight), Panel);
            Fill(new Rect(488, 0, 2, panelHeight), new Color32(54, 91, 98, 255));
            GUI.Label(new Rect(32, 19, 411, 43), "Создание персонажа", title);
            GUI.Label(new Rect(34, 68, 410, 23), "Имя", caption);
            var nameField = new Rect(34, 94, 420, 40);
            Fill(nameField, Field);
            Nickname = nicknameInput.Draw(nameField, Nickname, input, centered);
            string normalized = Nickname.Trim().Normalize(NormalizationForm.FormC);
            bool valid = normalized.Length <= 24 && NicknamePattern.IsMatch(normalized);
            GUI.Label(new Rect(34, 137, 420, 21), valid
                ? "До двух слов, цифры в конце"
                : "Введите одно или два слова и до 24 символов", caption);
            if (EditingName)
                return false;
            GUI.Label(new Rect(34, 162, 420, 20), "Облик", caption);
            Female = Select(185, BodyTypes, Female ? 1 : 0) == 1;
            GUI.Label(new Rect(34, 230, 420, 20), "Тон кожи", caption);
            complexion = Select(253, Complexions, complexion);
            GUI.Label(new Rect(34, 298, 420, 20), "Цвет костюма", caption);
            uniform = Select(321, Uniforms, uniform);
            GUI.Label(new Rect(34, 366, 420, 20), "Предыстория", caption);
            background = Select(389, Backgrounds, background);

            Fill(new Rect(688, 22, 267, 41), Panel);
            GUI.Label(new Rect(688, 22, 267, 41), "НОВАЯ ЭДЕМ", centered);
            if (Action(new Rect(688, 376, 49, 39), "‹"))
                Angle -= 24f;
            if (Action(new Rect(906, 376, 49, 39), "›"))
                Angle += 24f;
            Fill(new Rect(688, 427, 267, 41), valid ? Accent : Field);
            Color previous = centered.normal.textColor;
            centered.normal.textColor = valid ? Panel : Muted;
            bool start = GUI.Button(new Rect(688, 427, 267, 41), "Высадиться", centered);
            centered.normal.textColor = previous;
            if (!start || !valid)
                return false;
            Nickname = normalized;
            return true;
        }

        private int Select(float y, string[] options, int index)
        {
            float width = (420 - (options.Length - 1) * 7) / options.Length;
            for (int i = 0; i < options.Length; i++)
            {
                var rect = new Rect(34 + (width + 7) * i, y, width, 38);
                bool selected = i == index;
                Fill(rect, selected ? new Color32(32, 72, 76, 255) : Field);
                if (selected)
                    Fill(new Rect(rect.x, rect.yMax - 2, rect.width, 2), Accent);
                centered.normal.textColor = selected ? Accent : Color.white;
                if (GUI.Button(rect, options[i], centered))
                    index = i;
            }
            centered.normal.textColor = Color.white;
            return index;
        }

        private bool Action(Rect rect, string text)
        {
            Fill(rect, Panel);
            return GUI.Button(rect, text, centered);
        }

        private void InitializeStyles()
        {
            if (title != null)
                return;
            title = Style(31, TextAnchor.MiddleLeft, Color.white);
            title.fontStyle = FontStyle.Bold;
            caption = Style(15, TextAnchor.MiddleLeft, Muted);
            centered = Style(17, TextAnchor.MiddleCenter, Color.white);
            input = Style(21, TextAnchor.MiddleLeft, Color.white);
            input.padding = new RectOffset(12, 12, 0, 0);
        }

        private static GUIStyle Style(int size, TextAnchor anchor, Color color)
        {
            var style = new GUIStyle(GUI.skin.label) { fontSize = size, alignment = anchor,
                clipping = TextClipping.Clip };
            style.normal.textColor = color;
            style.hover.textColor = color;
            style.active.textColor = color;
            style.focused.textColor = color;
            return style;
        }

        private static void Fill(Rect rect, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
        }
    }
}
