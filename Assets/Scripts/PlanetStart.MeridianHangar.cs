using System;
using UnityEngine;

namespace EternalGalaxy
{
    public sealed partial class PlanetStart
    {
        private MeridianHangarInterior dockedHangar;
        private HangarInbox hangarInbox;
        private bool hangarPreview;
        private bool hangarMailOpen;
        private bool hangarEgoOpen;
        private Vector2 hangarMailScroll;
        private GUIStyle hangarPilotName;
        private GUIStyle hangarActionText;
        private GUIStyle hangarNoticeText;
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
            Transform ship = kernManualFlight ? KernVisual.Create(dockedHangar.Root, MeridianHangarInterior.Cradle, 6.7f)
                : BuildCadet(dockedHangar.Root, MeridianHangarInterior.Cradle, 1f);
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
            hangarMailOpen = false;
            hangarEgoOpen = false;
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
            if (meridianEgoOpen)
            {
                DrawMeridianEgo();
                return;
            }

            hangarPilotName ??= new GUIStyle(dialogueTitle)
            {
                fontSize = 21, richText = false, clipping = TextClipping.Clip
            };
            hangarActionText ??= new GUIStyle(hudCaption)
            {
                alignment = TextAnchor.MiddleLeft, richText = false, wordWrap = false, fontSize = 15
            };
            hangarNoticeText ??= new GUIStyle(dialogueText) { fontSize = 14, richText = false, wordWrap = true };
            DrawHangarHeader();
            if (DrawHangarServices())
                return;

            if (DrawHudButton(new Rect(383, 420, 108, 34), "Камера ◀"))
                dockedHangar?.Rotate(-26f);
            if (DrawHudButton(new Rect(504, 420, 108, 34), "Камера ▶"))
                dockedHangar?.Rotate(26f);

            if (hangarMailOpen)
                DrawHangarMail();
            else if (hangarEgoOpen)
                DrawHangarEgo();
            else
                DrawWorldChat();
        }

        private void DrawHangarHeader()
        {
            DrawHudCard(new Rect(25, 30, 272, 135), DialogueBrass);
            string pilot = string.IsNullOrWhiteSpace(creator.Nickname) ? "Пилот" : creator.Nickname;
            GUI.Label(new Rect(37, 39, 248, 28), pilot, hangarPilotName);
            GUI.Label(new Rect(37, 66, 248, 19), "Гелиос / Меридиан / Ангар", hudCaption);
            FillPanel(new Rect(37, 89, 248, 1), HudRule);

            if (DrawHudButton(new Rect(37, 99, 248, 26), "EGO · Эскин", hangarEgoOpen))
            {
                SetChatOpen(false);
                hangarEgoOpen = !hangarEgoOpen;
                hangarMailOpen = false;
            }

            int unread = 0;
            foreach (HangarNotice notice in ReadHangarInbox().notices)
                if (notice is { read: false })
                    unread++;
            string players = heliosPlayers?.ToString() ?? "—";
            GUI.Label(new Rect(37, 132, 164, 24), $"Игроки в системе · {players}", hangarActionText);
            if (DrawHudButton(new Rect(207, 131, 78, 26), unread > 0 ? $"Почта · {unread}" : "Почта", hangarMailOpen))
            {
                SetChatOpen(false);
                hangarMailOpen = !hangarMailOpen;
                hangarEgoOpen = false;
                hangarMailScroll = Vector2.zero;
            }
            if (!heliosPlayers.HasValue)
            {
                string status = string.IsNullOrEmpty(worldCharacterId) ? "Автономный режим" : "Нет данных о присутствии";
                GUI.Label(new Rect(37, 166, 240, 20), status, hudSmall);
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

            bool freight = flightStage == FlightStage.Freight;
            DrawHudCard(new Rect(756, 30, 220, freight ? 198 : 144), Aqua);
            GUI.Label(new Rect(769, 40, 194, 25), kernManualFlight ? "«Керн»" : "КВ-01 «Кадет»", dialogueTitle);
            GUI.Label(new Rect(769, 66, 194, 20), "Учебная стоянка", hudCaption);
            if (DrawHudButton(new Rect(769, 95, 194, 34), "Отстыковаться", primary: true))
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

        private void DrawHangarEgo()
        {
            DrawHudCard(new Rect(25, 188, 252, 135), Aqua);
            GUI.Label(new Rect(37, 197, 200, 26), "Эскин · стоянка", dialogueTitle);
            if (DrawHudButton(new Rect(236, 196, 29, 26), "×"))
                hangarEgoOpen = false;
            bool server = ArrivalServer.SignedIn && !string.IsNullOrEmpty(worldCharacterId);
            if (server && DrawHudButton(new Rect(37, 231, 228, 30), "Реестр «Меридиана»"))
            {
                hangarEgoOpen = false;
                OpenMeridianEgo();
            }
            if (DrawHudButton(new Rect(37, server ? 268 : 231, 228, 30), "Каналы связи"))
            {
                hangarEgoOpen = false;
                SetChatOpen(true);
            }
        }

        private void DrawHangarMail()
        {
            var panel = new Rect(25, 188, 298, 218);
            DrawHudCard(panel, Aqua);
            GUI.Label(new Rect(37, 195, 220, 30), "Почта", dialogueTitle);
            if (DrawHudButton(new Rect(282, 195, 29, 27), "×"))
                hangarMailOpen = false;
            GUI.Label(new Rect(37, 225, 273, 21), "Бортовые уведомления", hudCaption);

            var frame = new Rect(37, 253, 272, 142);
            HangarNotice[] notices = ReadHangarInbox().notices;
            if (notices.Length == 0)
            {
                GUI.Label(frame, "Сообщений пока нет", hangarNoticeText);
                return;
            }
            hangarMailScroll = GUI.BeginScrollView(frame, hangarMailScroll,
                new Rect(0, 0, frame.width - 18, notices.Length * 74), false, true);
            int i = 0;
            foreach (HangarNotice notice in notices)
            {
                if (notice == null)
                    continue;
                float y = i++ * 74;
                if (DrawHudButton(new Rect(0, y, 250, 28), notice.subject, !notice.read) && !notice.read)
                {
                    notice.read = true;
                    SaveHangarInbox();
                }
                GUI.Label(new Rect(5, y + 30, 240, 40), notice.content, hangarNoticeText);
            }
            GUI.EndScrollView();
        }
    }
}
