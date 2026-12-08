using UnityEngine;
using System.Globalization;

namespace EternalGalaxy
{
    internal sealed class NicknameInput
    {
        private const int MaxLength = 24;
        private TouchScreenKeyboard keyboard;
        private bool placeCaret;

        public bool IsEditing => keyboard != null;

        public string Poll(string value)
        {
            if (keyboard == null)
                return value;

            var status = keyboard.status;
            if (status != TouchScreenKeyboard.Status.Canceled)
            {
                string edited = keyboard.text ?? "";
                if (status == TouchScreenKeyboard.Status.Visible)
                {
                    if (placeCaret && keyboard.canSetSelection)
                    {
                        keyboard.selection = new RangeInt(edited.Length, 0);
                        placeCaret = false;
                    }
                    if (edited == value && !TouchScreenKeyboard.visible)
                    {
                        string typed = ApplyHardwareInput(edited);
                        if (typed != edited)
                        {
                            keyboard.text = typed;
                            edited = typed;
                            placeCaret = true;
                        }
                    }
                    if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
                        Close();
                }
                value = edited;
            }
            if (status != TouchScreenKeyboard.Status.Visible)
                keyboard = null;
            return value;
        }

        private static string ApplyHardwareInput(string value)
        {
            foreach (char character in Input.inputString)
            {
                if (character == '\b' && value.Length > 0)
                    value = value.Substring(0, StringInfo.ParseCombiningCharacters(value)[^1]);
                else if (!char.IsControl(character) && value.Length < MaxLength)
                    value += character;
            }
            return value;
        }

        private void Close()
        {
            keyboard.active = false;
            keyboard = null;
        }

        public string Draw(Rect field, string value, GUIStyle text, GUIStyle button)
        {
            value ??= "";
            if (IsEditing)
            {
                var done = new Rect(field.xMax - 82, field.y, 82, field.height);
                field.width -= done.width + 7f;
                if (GUI.Button(done, "Готово", button))
                {
                    value = keyboard.text ?? value;
                    Close();
                }
            }
            var clear = new Rect(field.xMax - 48, field.y, 48, field.height);
            field.width -= clear.width + 7f;
            if (TouchScreenKeyboard.isSupported)
            {
                if (GUI.Button(field, value.Length == 0 ? "Введите ник" : value, text) && keyboard == null)
                {
                    TouchScreenKeyboard.hideInput = false;
                    keyboard = TouchScreenKeyboard.Open(value, TouchScreenKeyboardType.Default,
                        false, false, false, false, "", MaxLength);
                    placeCaret = true;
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
