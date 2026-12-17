#if ETERNAL_GALAXY_HTTPS_ALPHA
using System.Collections;
using UnityEngine;

namespace EternalGalaxy
{
    public sealed partial class ArrivalTitle
    {
        private bool httpsEntry;
        private string httpsAddress;
        private TouchScreenKeyboard httpsKeyboard;

        private void OpenHttpsEntry()
        {
            httpsEntry = true;
            httpsAddress = ArrivalServer.HttpsServerAddress;
            signInStatus = null;
        }

        private void DrawHttpsEntry()
        {
            GUI.Label(new Rect(56, 292, 560, 27), "Адрес сервера через HTTPS", caption);
            var field = new Rect(56, 325, 566, 43);
            Fill(field, new Color32(33, 54, 65, 255));
            bool enabled = GUI.enabled;
            GUI.enabled = enabled && !signingIn;
            if (TouchScreenKeyboard.isSupported)
            {
                if (GUI.Button(field, string.IsNullOrEmpty(httpsAddress) ? "https://…" : httpsAddress, nameInput))
                    httpsKeyboard = TouchScreenKeyboard.Open(httpsAddress, TouchScreenKeyboardType.URL, false,
                        false, false, false, "", 253);
            }
            else
                httpsAddress = GUI.TextField(field, httpsAddress, 253);
            Fill(new Rect(56, 379, 195, 43), Accent);
            if (GUI.Button(new Rect(56, 379, 195, 43), "Подключиться", action))
                StartCoroutine(ConnectHttps());
            if (GUI.Button(new Rect(262, 379, 119, 43), "Вставить", caption))
            {
                httpsAddress = GUIUtility.systemCopyBuffer?.Trim() ?? "";
                if (httpsAddress.Length > 253)
                    httpsAddress = httpsAddress[..253];
            }
            if (GUI.Button(new Rect(394, 379, 93, 43), "Назад", caption))
            {
                httpsEntry = false;
                signInStatus = null;
            }
            GUI.enabled = enabled;
            if (!string.IsNullOrEmpty(signInStatus))
                GUI.Label(new Rect(56, 427, 637, 30), signInStatus, caption);
        }

        private void PollHttpsKeyboard()
        {
            if (httpsKeyboard == null)
                return;
            if (httpsKeyboard.status == TouchScreenKeyboard.Status.Visible)
                return;
            if (httpsKeyboard.status == TouchScreenKeyboard.Status.Done)
                httpsAddress = httpsKeyboard.text;
            httpsKeyboard = null;
        }

        private IEnumerator ConnectHttps()
        {
            signingIn = true;
            signInStatus = "Проверяем защищённое соединение…";
            string error = null;
            yield return ArrivalServer.ConnectHttpsServer(httpsAddress, result => error = result);
            signingIn = false;
            signInStatus = error;
            if (error == null)
            {
                httpsEntry = false;
                BeginEntry();
            }
        }
    }
}
#endif
