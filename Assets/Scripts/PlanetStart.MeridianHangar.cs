using System;
using UnityEngine;

namespace EternalGalaxy
{
    public sealed partial class PlanetStart
    {
        private MeridianHangarInterior dockedHangar;
        private HangarInbox hangarInbox;
        private bool hangarPreview;
        private GUIStyle hangarPilotName;
        private GUIStyle hangarActionText;
        private const int HangarMailLimit = 24;
        private string HangarMailKey => "meridian.inbox." + (worldCharacterId ?? ("offline." + creator.Nickname));

        [Serializable]
        private sealed class HangarInbox
        {
            public HangarNotice[] notices = Array.Empty<HangarNotice>();
        }

        [Serializable]
        private sealed class HangarNotice
        {
            public string subject;
            public string content;
            public bool read;
        }

        private void OpenMeridianHangarPreview()
        {
            RestoreFlightView();
            hangarPreview = true;
            SetChatOpen(false);
            eskinOpen = false;
            OpenDockedHangar();
        }

        private void CloseMeridianHangarPreview()
        {
            hangarPreview = false;
            SetChatOpen(false);
            CloseDockedHangar(true);
            OpenSystemSurveyAt(true);
        }

        private void OpenDockedHangar()
        {
            if (dockedHangar != null)
                return;
            dockedHangar = new MeridianHangarInterior(transform);
            Transform ship = KernVisual.Create(dockedHangar.Root, MeridianHangarInterior.Cradle,
                kernManualFlight ? 6.7f : TrainingKernLength);
            ship.localRotation = Quaternion.Euler(0, 27, 0);
            MeridianHangarInterior.SetShipLayer(ship);
            MarkFlightHull(ship);
            view.enabled = false;
        }

        private void CloseDockedHangar(bool restoreFlight)
        {
            if (dockedHangar != null)
            {
                dockedHangar.Dispose();
                dockedHangar = null;
                if (restoreFlight && view != null)
                    view.enabled = true;
            }
            eskinOpen = false;
            meridianEgoOpen = false;
        }

        private void AddHangarNotice(string subject, string content)
        {
            HangarInbox inbox = ReadHangarInbox();
            int retained = Mathf.Min(inbox.notices.Length, HangarMailLimit - 1);
            var next = new HangarNotice[retained + 1];
            next[0] = new HangarNotice { subject = subject, content = content };
            Array.Copy(inbox.notices, 0, next, 1, retained);
            inbox.notices = next;
            SaveHangarInbox();
        }

        private HangarInbox ReadHangarInbox()
        {
            if (hangarInbox != null)
                return hangarInbox;
            string saved = PlayerPrefs.GetString(HangarMailKey, "");
            if (!string.IsNullOrEmpty(saved))
            {
                try { hangarInbox = JsonUtility.FromJson<HangarInbox>(saved); }
                catch (ArgumentException) { hangarInbox = null; }
            }
            hangarInbox ??= new HangarInbox();
            hangarInbox.notices ??= Array.Empty<HangarNotice>();
            return hangarInbox;
        }

        private void SaveHangarInbox()
        {
            PlayerPrefs.SetString(HangarMailKey, JsonUtility.ToJson(hangarInbox));
            PlayerPrefs.Save();
        }

        private void DrawMeridian()
        {
            hangarPilotName ??= new GUIStyle(dialogueTitle)
            {
                fontSize = 21, richText = false, clipping = TextClipping.Clip
            };
            hangarActionText ??= new GUIStyle(hudCaption)
            {
                alignment = TextAnchor.MiddleLeft, richText = false, wordWrap = false, fontSize = 15
            };
            DrawHangarHeader();
            if (DrawHangarServices())
                return;

            if (DrawHudButton(new Rect(383, 420, 108, 34), "Камера ◀"))
                dockedHangar?.Rotate(-26f);
            if (DrawHudButton(new Rect(504, 420, 108, 34), "Камера ▶"))
                dockedHangar?.Rotate(26f);

            DrawWorldChat();
        }

        private void DrawHangarHeader()
        {
            DrawHudCard(new Rect(77, 30, 220, 135), DialogueBrass);
            string pilot = string.IsNullOrWhiteSpace(creator.Nickname) ? "Пилот" : creator.Nickname;
            GUI.Label(new Rect(88, 39, 199, 28), pilot, hangarPilotName);
            GUI.Label(new Rect(88, 66, 199, 19), "Гелиос / Меридиан / Ангар", hudCaption);
            FillPanel(new Rect(88, 89, 199, 1), HudRule);

            Rect layout = InterfaceArea(out float scale);
            Rect safe = HudDragBounds(Screen.safeArea, Screen.height, layout, scale);
            var eskin = new Rect(safe.xMin + 12, safe.yMin + 12, 46, 46);
            PaintEskinIcon(eskin);
            if (GUI.Button(eskin, new GUIContent("", "Эскин"), GUIStyle.none))
                OpenEskin();

            int unread = EskinUnread();
            string players = heliosPlayers?.ToString() ?? "—";
            GUI.Label(new Rect(83, 102, 194, 24), $"Игроки в системе · {players}", hangarActionText);
            if (DrawHudButton(new Rect(83, 128, 202, 28), unread > 0 ? $"Почта · {unread}" : "Почта"))
                OpenEskin(EskinSection.Social);
            if (!heliosPlayers.HasValue)
            {
                string status = string.IsNullOrEmpty(worldCharacterId) ? "Автономный режим" : "Нет данных о присутствии";
                GUI.Label(new Rect(88, 166, 205, 20), status, hudSmall);
            }
        }

        private bool DrawHangarServices()
        {
            if (hangarPreview)
            {
                DrawHudCard(new Rect(756, 30, 220, 105), Aqua);
                GUI.Label(new Rect(769, 41, 194, 25), "Учебный ангар", dialogueTitle);
                if (!DrawHudButton(new Rect(769, 78, 194, 37), "К модели станции", primary: true))
                    return false;
                CloseMeridianHangarPreview();
                return true;
            }

            if (freightDockedShip != null)
            {
                DrawHudCard(new Rect(756, 30, 220, 144), Aqua);
                GUI.Label(new Rect(769, 40, 194, 25), "«Керн»", dialogueTitle);
                GUI.Label(new Rect(769, 66, 194, 24), "Грузовой причал", hudCaption);
                if (!meridianBusy && DrawHudButton(new Rect(769, 95, 194, 34), "Выйти из дока", primary: true))
                    StartCoroutine(DepartMeridianFreight());
                GUI.Label(new Rect(769, 134, 194, 24), freightDockMessage, hudSmall);
                return false;
            }

            bool freight = flightStage == FlightStage.Freight;
            DrawHudCard(new Rect(756, 30, 220, freight ? 198 : 144), Aqua);
            GUI.Label(new Rect(769, 40, 194, 25), "«Керн»", dialogueTitle);
            GUI.Label(new Rect(769, 66, 194, 20), "Учебная стоянка", hudCaption);
            if (DrawHudButton(new Rect(769, 95, 194, 34), "Выйти из дока", primary: true))
            {
                UndockFromMeridian();
                return true;
            }

            if (freight)
            {
                if (!trainingCargo && DrawHudButton(new Rect(769, 138, 194, 31), "Принять контейнер"))
                    LoadTrainingCargo();
                if (trainingCargo)
                    GUI.Label(new Rect(769, 138, 194, 30), "Груз на борту · буй М-02", hudCaption);
            }
            if (!DrawHudButton(new Rect(769, freight ? 178 : 135, 194, 30), "В космопорт"))
                return false;
            EndAcademyFlight();
            return true;
        }

    }
}
