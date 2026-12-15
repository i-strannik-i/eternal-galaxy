using System;
using UnityEngine;

namespace EternalGalaxy
{
    public sealed partial class PlanetStart
    {
        private enum EskinSection { Overview, Finance, Assets, Contracts, Development, Social, Settings }

        private static readonly string[] EskinTabs =
            { "Обзор", "Финансы", "Имущество", "Контракты", "Развитие", "Общение", "Настройки" };
        private static readonly Color EskinBlue = new Color32(99, 215, 255, 255);
        private static readonly Color EskinEdge = new Color32(41, 101, 149, 255);
        private static readonly Color EskinPanelBlue = new Color32(9, 29, 50, 250);
        private static readonly Color EskinTileBlue = new Color32(15, 44, 71, 255);
        private static readonly Color EskinSelected = new Color32(26, 82, 122, 255);
        private const string EskinMotionPreference = "new-eden.eskin.motion";

        private EskinSection eskinSection;
        private Texture2D eskinPortrait, eskinBlinkPortrait;
        private GUIStyle eskinTitle, eskinText, eskinDim, eskinCentered, eskinField;
        private string eskinSearch = "";
        private TouchScreenKeyboard eskinKeyboard;
        private string eskinFeedback;
        private HangarNotice eskinNotice;
        private bool eskinBalanceWaiting;
        private long? eskinCredits;
        private Vector2 eskinMailScroll;
        private bool eskinInMotion = true;

        private bool EskinOffline => ArrivalServer.OfflineMode || string.IsNullOrEmpty(worldCharacterId);
        private string EskinConnection => EskinOffline ? "Автономно" : serverReachable ? "На связи" : "Связь недоступна";
        private Color EskinSignal => EskinOffline ? EskinBlue : serverReachable ? ServerOnline : ServerOffline;
        private string EskinLocation => stationDocked || hangarPreview ? "Гелиос / Меридиан / Ангар"
            : ValleyFlightActive ? "Гелиос / Новая Эдем / Полёт"
            : inAcademyFlight ? "Гелиос / Учебный полёт" : "Гелиос / Новая Эдем / Стартовая долина";

        private void HandleEskin()
        {
            if (eskinPlacement.Drag(eskinPlacement.Area))
                OpenEskin();
        }

        private void OpenEskin(EskinSection section = EskinSection.Overview)
        {
            SetChatOpen(false);
            eskinOpen = true;
            eskinSection = section;
            eskinSearch = "";
            eskinFeedback = null;
            eskinNotice = null;
            eskinMailScroll = Vector2.zero;
            if (!EskinOffline && eskinSection is EskinSection.Overview or EskinSection.Finance)
                RefreshEskinFinance();
        }

        private void CloseEskin()
        {
            eskinOpen = false;
            if (eskinKeyboard != null)
                eskinKeyboard.active = false;
            eskinKeyboard = null;
            GUI.FocusControl(null);
        }

        private void DrawEskin() => PaintEskinIcon(eskinPlacement.Area);

        private void PaintEskinIcon(Rect hit)
        {
            if (Event.current.type != EventType.Repaint)
                return;
            Vector2 center = hit.center;
            var frame = new Rect(center.x - 15, center.y - 15, 30, 30);
            bool hover = hit.Contains(Event.current.mousePosition);
            float pulse = eskinInMotion ? .5f + .5f * Mathf.Sin(Time.unscaledTime * 2.4f) : .6f;
            DrawEskinFrame(frame, hover ? EskinSelected : EskinPanelBlue, Color.Lerp(EskinEdge, EskinBlue, .25f + pulse * .55f));
            DrawEskinPortrait(new Rect(frame.x + 2, frame.y + 2, 26, 26), compact: true);
            FillPanel(new Rect(frame.xMax - 6, frame.yMax - 6, 5, 5), EskinSignal);
#if UNITY_ANDROID && ETERNAL_GALAXY_LAN_ALPHA && !UNITY_EDITOR
            if (offeredClientVersion > 0)
                FillPanel(new Rect(frame.xMax - 6, frame.y + 1, 5, 5), DialogueBrass);
#endif
        }

        private void DrawEskinPortrait(Rect rect, bool compact = false)
        {
            eskinPortrait ??= Resources.Load<Texture2D>("Colony/EskinPortrait");
            if (eskinPortrait != null)
            {
                PaintEskinPortraitFrame(rect, eskinPortrait, compact);
                if (eskinInMotion)
                {
                    float elapsed = Mathf.Repeat(Time.unscaledTime + .31f, 4.7f);
                    float blink = Mathf.Clamp01(Mathf.Min(elapsed / .055f, (.19f - elapsed) / .08f));
                    if (blink > 0f)
                    {
                        eskinBlinkPortrait ??= Resources.Load<Texture2D>("Colony/EskinPortraitBlink");
                        if (eskinBlinkPortrait != null)
                        {
                            Color previous = GUI.color;
                            GUI.color = new Color(1f, 1f, 1f, blink);
                            PaintEskinPortraitFrame(rect, eskinBlinkPortrait, compact);
                            GUI.color = previous;
                        }
                    }
                }
            }
            else
            {
                Vector2 c = rect.center;
                float r = Mathf.Min(rect.width, rect.height) * .28f;
                DrawCompassLine(c - Vector2.right * r, c - Vector2.up * r, 1.5f, EskinBlue);
                DrawCompassLine(c - Vector2.up * r, c + Vector2.right * r, 1.5f, EskinBlue);
                DrawCompassLine(c + Vector2.right * r, c + Vector2.up * r, 1.5f, EskinBlue);
                DrawCompassLine(c + Vector2.up * r, c - Vector2.right * r, 1.5f, EskinBlue);
            }
            if (eskinInMotion)
            {
                float sweep = Mathf.Repeat(Time.unscaledTime * .42f, 1f);
                FillPanel(new Rect(rect.x, Mathf.Lerp(rect.y, rect.yMax - 2, sweep), rect.width, compact ? 1 : 2),
                    new Color(.40f, .82f, 1f, compact ? .32f : .19f));
            }
        }

        private static void PaintEskinPortraitFrame(Rect rect, Texture2D portrait, bool compact)
        {
            if (compact)
                GUI.DrawTextureWithTexCoords(rect, portrait, new Rect(.14f, .34f, .72f, .48f));
            else
                GUI.DrawTexture(rect, portrait, ScaleMode.ScaleAndCrop);
        }

        private void TickEskinSearch()
        {
            if (eskinKeyboard == null)
                return;
            eskinSearch = eskinKeyboard.text;
            if (eskinKeyboard.status == TouchScreenKeyboard.Status.Visible)
                return;
            bool submitted = eskinKeyboard.status == TouchScreenKeyboard.Status.Done;
            eskinKeyboard = null;
            if (submitted && eskinOpen)
                SearchEskin();
        }

        private void DrawEskinDashboard()
        {
            eskinTitle ??= HudStyle(25, FontStyle.Bold, new Color32(226, 246, 255, 255));
            eskinText ??= HudStyle(16, FontStyle.Bold, new Color32(222, 243, 255, 255));
            eskinDim ??= HudStyle(14, FontStyle.Normal, new Color32(166, 202, 228, 255));
            eskinCentered ??= new GUIStyle(eskinText) { alignment = TextAnchor.MiddleCenter, wordWrap = false, clipping = TextClipping.Clip };
            eskinField ??= new GUIStyle(GUI.skin.textField) { fontSize = 17, padding = new RectOffset(10, 10, 7, 5) };

            if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape)
            {
                CloseEskin();
                Event.current.Use();
                return;
            }

            FillPanel(new Rect(0, 0, 1000, 480), new Color(0.013f, .035f, .065f, .78f));
            DrawEskinFrame(new Rect(18, 19, 964, 442), EskinPanelBlue, EskinBlue);
            PaintEskinIcon(new Rect(26, 24, 44, 44));
            GUI.Label(new Rect(72, 28, 102, 36), "Эскин", eskinTitle);
            GUI.Label(new Rect(178, 34, 157, 26), "Личный помощник", eskinDim);
            FillPanel(new Rect(351, 43, 7, 7), EskinSignal);
            GUI.Label(new Rect(366, 34, 163, 26), EskinConnection, eskinDim);
            GUI.Label(new Rect(528, 33, 349, 25), EskinLocation, eskinDim);
            GUI.Label(new Rect(886, 33, 72, 25), $"{colonyMinutes / 60:00}:{colonyMinutes % 60:00}", eskinText);

            for (int i = 0; i < EskinTabs.Length; ++i)
            {
                if (DrawEskinButton(new Rect(30 + i * 135, 73, 132, 38), EskinTabs[i], (int)eskinSection == i))
                    SelectEskinSection((EskinSection)i);
            }

            if (eskinSection == EskinSection.Overview)
                DrawEskinOverview();
            else
                DrawEskinSection();

            var searchArea = new Rect(30, 411, 681, 35);
            if (TouchScreenKeyboard.isSupported)
            {
                if (DrawEskinButton(searchArea, string.IsNullOrWhiteSpace(eskinSearch) ? "Найти раздел или действие…" : eskinSearch))
                    eskinKeyboard = TouchScreenKeyboard.Open(eskinSearch, TouchScreenKeyboardType.Default, false, false, false, false, "", 72);
            }
            else
            {
                GUI.SetNextControlName("EskinSearch");
                eskinSearch = GUI.TextField(searchArea, eskinSearch, 72, eskinField);
                if (string.IsNullOrWhiteSpace(eskinSearch) && GUI.GetNameOfFocusedControl() != "EskinSearch")
                    GUI.Label(new Rect(42, 416, 330, 26), "Найти раздел или действие…", eskinDim);
            }
            bool submit = Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Return
                && GUI.GetNameOfFocusedControl() == "EskinSearch";
            if (DrawEskinButton(new Rect(722, 411, 108, 35), "Найти") || submit)
            {
                SearchEskin();
                if (submit)
                    Event.current.Use();
            }
            if (DrawEskinButton(new Rect(840, 411, 130, 35), "Закрыть"))
                CloseEskin();
        }

        private void DrawEskinOverview()
        {
            DrawEskinFrame(new Rect(30, 120, 194, 279), EskinTileBlue, EskinEdge);
            if (Event.current.type == EventType.Repaint)
                DrawEskinPortrait(new Rect(32, 122, 190, 275));

            DrawEskinFrame(new Rect(235, 120, 429, 279), EskinPanelBlue, EskinEdge);
            string pilot = string.IsNullOrWhiteSpace(creator.Nickname) ? "пилот" : creator.Nickname;
            GUI.Label(new Rect(250, 133, 399, 36), $"Добрый день, {pilot}", eskinTitle);
            GUI.Label(new Rect(250, 171, 395, 26), eskinFeedback ?? quests.Title, eskinDim);
            DrawEskinTile(new Rect(250, 201, 192, 69), "Финансы", EskinBalance(), EskinSection.Finance);
            DrawEskinTile(new Rect(454, 201, 195, 69), "Имущество", "Корабли и грузы", EskinSection.Assets);
            DrawEskinTile(new Rect(250, 278, 192, 69), "Контракты", "Задания и перевозки", EskinSection.Contracts);
            DrawEskinTile(new Rect(454, 278, 195, 69), "Уведомления", $"Непрочитанных · {EskinUnread()}", EskinSection.Social);
            if (DrawEskinButton(new Rect(250, 355, 399, 33), "Карта и маршрут"))
            {
                CloseEskin();
                OpenEskinMap();
            }

            DrawEskinFrame(new Rect(675, 120, 295, 279), EskinTileBlue, EskinEdge);
            GUI.Label(new Rect(689, 132, 266, 30), "События", eskinTitle);
            var events = ReadHangarInbox().notices;
            if (events.Length == 0)
                GUI.Label(new Rect(689, 173, 261, 30), "Новых событий нет", eskinDim);
            for (int i = 0; i < Mathf.Min(3, events.Length); ++i)
            {
                HangarNotice notice = events[i];
                if (notice != null && DrawEskinButton(new Rect(689, 173 + i * 45, 267, 38), notice.subject, !notice.read))
                    OpenEskinNotice(notice);
            }
            if (DrawEskinButton(new Rect(689, 348, 267, 36), "Все уведомления"))
                SelectEskinSection(EskinSection.Social);
        }

        private void DrawEskinSection()
        {
            DrawEskinFrame(new Rect(30, 120, 940, 279), EskinPanelBlue, EskinEdge);
            GUI.Label(new Rect(47, 134, 890, 34), EskinTabs[(int)eskinSection], eskinTitle);
            if (!string.IsNullOrEmpty(eskinFeedback))
                GUI.Label(new Rect(47, 168, 890, 25), eskinFeedback, eskinDim);

            switch (eskinSection)
            {
                case EskinSection.Finance:
                    GUI.Label(new Rect(47, 203, 890, 30), $"Текущий баланс · {EskinBalance()}", eskinText);
                    GUI.Label(new Rect(47, 243, 880, 27), "Журнал операций и ожидаемые выплаты пока недоступны.", eskinDim);
                    if (!EskinOffline && DrawEskinButton(new Rect(47, 295, 224, 38), "Обновить баланс"))
                        RefreshEskinFinance();
                    break;
                case EskinSection.Assets:
                    DrawEskinLink(203, "Рейсы «Керна» и груз", () => OpenKernDispatcher());
                    if (!EskinOffline && ArrivalServer.SignedIn)
                        DrawEskinLink(251, "Реестр «Меридиана»", OpenMeridianEgo);
                    break;
                case EskinSection.Contracts:
                    GUI.Label(new Rect(47, 203, 890, 32), quests.Title, eskinText);
                    GUI.Label(new Rect(47, 240, 890, 36), quests.Instruction, eskinDim);
                    DrawEskinLink(297, "Перевозки «Керна»", () => OpenKernDispatcher());
                    break;
                case EskinSection.Development:
                    string lesson = ValleyFlightActive ? "Свободный полёт над Новой Эдем"
                        : inAcademyFlight ? $"Текущий этап · {FlightInstruction()}" : "Академия ВКС · Стартовая долина";
                    GUI.Label(new Rect(47, 203, 890, 32), lesson, eskinText);
                    DrawEskinLink(254, "Карта долины или маршрута", OpenEskinMap);
                    GUI.Label(new Rect(47, 307, 890, 26), "Навыки и импланты пока недоступны.", eskinDim);
                    break;
                case EskinSection.Social:
                    DrawEskinSocial();
                    break;
                case EskinSection.Settings:
                    if (DrawEskinButton(new Rect(47, 203, 286, 38), eskinInMotion ? "Анимация · вкл." : "Анимация · выкл."))
                    {
                        eskinInMotion = !eskinInMotion;
                        PlayerPrefs.SetInt(EskinMotionPreference, eskinInMotion ? 1 : 0);
                        PlayerPrefs.Save();
                    }
                    if (!inAcademyFlight && !hangarPreview
                        && DrawEskinButton(new Rect(47, 252, 286, 38), showRoute ? "Скрыть маршрут на земле" : "Показать маршрут на земле"))
                    {
                        showRoute = !showRoute;
                        PlayerPrefs.SetInt(RoutePreference, showRoute ? 1 : 0);
                        routeAnchor = null;
                    }
                    DrawEskinLink(302, "Открыть карту", OpenEskinMap);
                    DrawEskinUpdate();
                    break;
            }
        }

        private void DrawEskinSocial()
        {
            if (eskinNotice != null)
            {
                GUI.Label(new Rect(47, 203, 890, 28), eskinNotice.subject, eskinText);
                GUI.Label(new Rect(47, 237, 890, 82), eskinNotice.content, eskinDim);
                if (DrawEskinButton(new Rect(47, 343, 176, 38), "К уведомлениям"))
                    eskinNotice = null;
                return;
            }

            GUI.Label(new Rect(47, 202, 560, 26), $"Игроки в Гелиосе · {heliosPlayers?.ToString() ?? "—"}", eskinDim);
            DrawEskinLink(239, "Каналы связи", () => SetChatOpen(true));
            var notices = ReadHangarInbox().notices;
            GUI.Label(new Rect(368, 197, 546, 28), "Бортовая почта", eskinText);
            if (notices.Length == 0)
                GUI.Label(new Rect(368, 232, 546, 26), "Сообщений пока нет", eskinDim);
            eskinMailScroll = GUI.BeginScrollView(new Rect(368, 229, 579, 153), eskinMailScroll,
                new Rect(0, 0, 554, Mathf.Max(146, notices.Length * 42)));
            for (int i = 0; i < notices.Length; ++i)
            {
                HangarNotice notice = notices[i];
                if (notice != null && DrawEskinButton(new Rect(0, i * 42, 548, 37), notice.subject, !notice.read))
                    OpenEskinNotice(notice);
            }
            GUI.EndScrollView();
        }

        private void OpenEskinNotice(HangarNotice notice)
        {
            SelectEskinSection(EskinSection.Social);
            eskinNotice = notice;
            if (notice.read)
                return;
            notice.read = true;
            SaveHangarInbox();
        }

        private int EskinUnread()
        {
            int unread = 0;
            foreach (HangarNotice notice in ReadHangarInbox().notices)
                if (notice is { read: false })
                    unread++;
            return unread;
        }

        private string EskinBalance() => EskinOffline ? "Автономно"
            : eskinBalanceWaiting ? "Загрузка…" : eskinCredits.HasValue ? $"{eskinCredits.Value:N0} кр." : "Нет данных";

        private void RefreshEskinFinance()
        {
            if (EskinOffline || eskinBalanceWaiting)
                return;
            eskinBalanceWaiting = true;
            StartCoroutine(ArrivalServer.Eden(worldCharacterId, null, (snapshot, _) =>
            {
                eskinCredits = snapshot?.credits;
                eskinBalanceWaiting = false;
            }));
        }

        private void SearchEskin()
        {
            string query = eskinSearch.Trim();
            if (query.Length == 0)
                return;

            for (int i = 0; i < EskinTabs.Length; ++i)
                if (EskinTabs[i].StartsWith(query, StringComparison.OrdinalIgnoreCase))
                {
                    SelectEskinSection((EskinSection)i);
                    return;
                }

            if (MatchesEskin(query, "почта", "уведомления", "каналы"))
                SelectEskinSection(EskinSection.Social);
            else if (MatchesEskin(query, "корабли", "керн", "рейсы"))
                SelectEskinSection(EskinSection.Assets);
            else if (MatchesEskin(query, "баланс", "кредиты"))
                SelectEskinSection(EskinSection.Finance);
            else if (MatchesEskin(query, "карта", "маршрут"))
            {
                CloseEskin();
                OpenEskinMap();
            }
            else
                eskinFeedback = "Раздел не найден. Попробуйте «почта», «Керн» или «баланс».";
        }

        private static bool MatchesEskin(string query, string first, string second, string third = null) =>
            first.Equals(query, StringComparison.OrdinalIgnoreCase) || second.Equals(query, StringComparison.OrdinalIgnoreCase)
                || (third != null && third.Equals(query, StringComparison.OrdinalIgnoreCase));

        private void SelectEskinSection(EskinSection section)
        {
            eskinSection = section;
            eskinNotice = null;
            eskinFeedback = null;
            eskinMailScroll = Vector2.zero;
            if (section == EskinSection.Finance && !eskinCredits.HasValue)
                RefreshEskinFinance();
        }

        private void OpenEskinMap()
        {
            if (stationDocked || hangarPreview)
                OpenSystemSurveyAt(true);
            else if (ValleyFlightActive)
                OpenSystemSurvey();
            else if (inAcademyFlight)
            {
                orbitalMapOpen = true;
                RefreshHeliosEphemeris();
            }
            else
                edenMapOpen = true;
        }

        private void DrawEskinUpdate()
        {
#if UNITY_ANDROID && ETERNAL_GALAXY_LAN_ALPHA && !UNITY_EDITOR
            if (offeredClientVersion <= 0)
                return;
            GUI.Label(new Rect(391, 202, 540, 30), "Доступно обновление клиента", eskinText);
            if (DrawEskinButton(new Rect(391, 242, 165, 38), "Скачать"))
                ArrivalClientUpdate.OpenReleases();
            if (DrawEskinButton(new Rect(567, 242, 165, 38), "Пропустить"))
            {
                ArrivalClientUpdate.Skip(offeredClientVersion);
                offeredClientVersion = 0;
            }
#endif
        }

        private void DrawEskinTile(Rect area, string title, string detail, EskinSection section)
        {
            bool hover = area.Contains(Event.current.mousePosition);
            DrawEskinFrame(area, hover ? EskinSelected : EskinTileBlue, hover ? EskinBlue : EskinEdge);
            GUI.Label(new Rect(area.x + 11, area.y + 10, area.width - 22, 24), title, eskinText);
            GUI.Label(new Rect(area.x + 11, area.y + 38, area.width - 22, 25), detail, eskinDim);
            if (GUI.Button(area, GUIContent.none, GUIStyle.none))
                SelectEskinSection(section);
        }

        private void DrawEskinLink(float y, string title, Action open)
        {
            if (!DrawEskinButton(new Rect(47, y, 286, 38), title))
                return;
            CloseEskin();
            open();
        }

        private bool DrawEskinButton(Rect area, string text, bool active = false)
        {
            bool hover = area.Contains(Event.current.mousePosition);
            DrawEskinFrame(area, active || hover ? EskinSelected : EskinTileBlue, active || hover ? EskinBlue : EskinEdge);
            return GUI.Button(area, text, eskinCentered);
        }

        private static void DrawEskinFrame(Rect area, Color background, Color edge)
        {
            if (Event.current.type != EventType.Repaint)
                return;
            FillPanel(area, background);
            FillPanel(new Rect(area.x, area.y, area.width, 1), edge);
            FillPanel(new Rect(area.x, area.yMax - 1, area.width, 1), edge);
            FillPanel(new Rect(area.x, area.y, 1, area.height), edge);
            FillPanel(new Rect(area.xMax - 1, area.y, 1, area.height), edge);
            FillPanel(new Rect(area.x, area.y, Mathf.Min(23, area.width), 2), EskinBlue);
        }
    }
}
