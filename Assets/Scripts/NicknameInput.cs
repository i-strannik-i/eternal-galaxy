using UnityEngine;

namespace EternalGalaxy
{
    internal sealed class NicknameInput
    {
        private const int MaxLength = 24;
        private TouchScreenKeyboard keyboard;

        public bool IsEditing => keyboard != null;

        public string Poll(string value)
        {
            if (keyboard == null)
                return value;

            var status = keyboard.status;
            if (status != TouchScreenKeyboard.Status.Canceled)
                value = keyboard.text ?? "";
            if (status != TouchScreenKeyboard.Status.Visible)
                keyboard = null;
            return value;
        }

        public string Draw(Rect field, string value, GUIStyle text, GUIStyle button)
        {
            value ??= "";
            var clear = new Rect(field.xMax - 48, field.y, 48, field.height);
            field.width -= clear.width + 7f;
            if (TouchScreenKeyboard.isSupported)
            {
                if (GUI.Button(field, value.Length == 0 ? "Введите ник" : value, text) && keyboard == null)
                {
                    TouchScreenKeyboard.hideInput = false;
                    keyboard = TouchScreenKeyboard.Open(value, TouchScreenKeyboardType.Default,
                        false, false, false, false, "", MaxLength);
                }
            }
            else
                value = GUI.TextField(field, value, MaxLength, text);

            bool enabled = GUI.enabled;
            GUI.enabled = enabled && value.Length > 0;
            if (GUI.Button(clear, "×", button))
            {
                value = "";
                if (keyboard != null)
                    keyboard.text = value;
            }
            GUI.enabled = enabled;
            return value;
        }
    }
}
