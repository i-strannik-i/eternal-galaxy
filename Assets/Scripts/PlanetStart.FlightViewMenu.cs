using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace EternalGalaxy
{
    public sealed partial class PlanetStart
    {
        private Rect FlightViewMenuArea => ValleyFlightActive
            ? new Rect(346, 248, 204, 96)
            : new Rect(668, 248, 204, 96);
        private bool flightViewMenu, flightHudHidden, flightCapturePending;
        private float flightCaptureNoticeUntil;
        private string flightCaptureNotice;

        private void DrawFlightViewButton(Vector2 centre)
        {
            if (DrawFlightPad(centre, "view", Aqua, flightViewMenu))
                flightViewMenu = !flightViewMenu;
        }

        private void DrawFlightViewMenu()
        {
            if (flightCaptureNotice != null && Time.unscaledTime < flightCaptureNoticeUntil)
                DrawFlightHint(new Rect(FlightViewMenuArea.x, 212, 204, 30), flightCaptureNotice);
            if (!flightViewMenu)
                return;
            Rect panel = FlightViewMenuArea;
            DrawHudCard(panel, Aqua);
            if (DrawHudButton(new Rect(panel.x + 9f, panel.y + 9f, 186, 36), "Скрыть интерфейс"))
            {
                flightHudHidden = true;
                flightViewMenu = false;
                CancelSpeedSelection();
            }
            else if (DrawHudButton(new Rect(panel.x + 9f, panel.y + 51f, 186, 36), "Снимок экрана"))
            {
                flightViewMenu = false;
                StartCoroutine(CaptureFlightFrame());
            }
        }

        private IEnumerator CaptureFlightFrame()
        {
            flightCapturePending = true;
            yield return null;
            yield return new WaitForEndOfFrame();
            Texture2D frame = null;
            try
            {
                string folder = Path.Combine(Application.persistentDataPath, "Screenshots");
                Directory.CreateDirectory(folder);
                string name = $"Flight-{DateTime.Now:yyyyMMdd-HHmmssfff}.png";
                frame = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
                frame.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0, false);
                File.WriteAllBytes(Path.Combine(folder, name), frame.EncodeToPNG());
                flightCaptureNotice = "Снимок сохранён";
            }
            catch (Exception error)
            {
                Debug.LogWarning("Flight screenshot: " + error.Message);
                flightCaptureNotice = "Ошибка сохранения снимка";
            }
            finally
            {
                if (frame != null)
                    Destroy(frame);
                flightCaptureNoticeUntil = Time.unscaledTime + 3f;
                flightCapturePending = false;
            }
        }
    }
}
