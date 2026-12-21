using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace EternalGalaxy
{
    public sealed partial class PlanetStart
    {
        private enum EskinSection { Overview, Finance, Market, Assets, Production, Tasks, Contracts, Navigation, Development, Social, Settings }

        private static readonly string[] EskinTabs =
            { "Обзор", "Финансы", "Рынок", "Имущество", "Производство", "Задания", "Контракты", "Навигация", "Развитие", "Общение", "Настройки" };
        private static readonly Color EskinBlue = new Color32(99, 215, 255, 255);
        private static readonly Color EskinEdge = new Color32(41, 101, 149, 255);
        private static readonly Color EskinPanelBlue = new Color32(9, 29, 50, 250);
        private static readonly Color EskinTileBlue = new Color32(15, 44, 71, 255);
        private static readonly Color EskinSelected = new Color32(26, 82, 122, 255);
        private const string EskinMotionPreference = "new-eden.eskin.motion";

        private EskinSection eskinSection;
        private Texture2D eskinPortrait, eskinBlinkPortrait;
        private Texture2D eskinRoundPortrait, eskinRoundBlinkPortrait;
        private GUIStyle eskinTitle, eskinText, eskinDim, eskinCentered, eskinField, eskinTabStyle;
        private GUIStyle eskinPilotName;
        private float[] eskinTabWidths;
        private string eskinSearch = "";
        private TouchScreenKeyboard eskinKeyboard;
        private string eskinFeedback;
        private HangarNotice eskinNotice;
        private bool eskinBalanceWaiting;
        private long? eskinCredits;
        private Vector2 eskinMailScroll;
        private bool eskinInMotion = true;
        private static readonly SettlementQuests.Mission[] EskinMissions =
            { SettlementQuests.Mission.FirstSignal, SettlementQuests.Mission.FieldSamples };
        private readonly List<(string Destination, int Seconds)> eskinCargoRoutes = new();
        private bool eskinContractsWaiting;
        private string eskinContractsMessage;
        private string eskinCargoOrigin;
        private Vector2 eskinContractsScroll;
        private Vector2 eskinNavigationScroll;

        private bool EskinOffline => ArrivalServer.OfflineMode || string.IsNullOrEmpty(worldCharacterId);
        private string EskinConnection => EskinOffline ? "Автономно" : serverReachable ? "На связи" : "Связь недоступна";
        private Color EskinSignal => EskinOffline ? EskinBlue : serverReachable ? ServerOnline : ServerOffline;
        private string EskinLocation => activeSystemSurvey != null ? "Гелиос / Карта системы"
            : activePlanetSurvey != null ? "Гелиос / Новая Эдем / Обзор с орбиты"
            : stationDocked || hangarPreview ? "Гелиос / Меридиан / Ангар"
            : MeridianFreightActive && FreightOrbitReached ? "Гелиос / Новая Эдем / Орбитальный рейс"
            : ValleyFlightActive ? "Гелиос / Новая Эдем / Полёт"
            : inAcademyFlight ? "Гелиос / Учебный полёт" : "Гелиос / Новая Эдем / " + GroundDistrict;

        private void HandleEskin()
        {
            if (eskinPlacement.Drag(eskinPlacement.Area))
                OpenEskin();
        }

        private void OpenEskin(EskinSection section = EskinSection.Overview)
        {
            SetChatOpen(false);
            eskinOpen = true;
            eskinAgentsOpen = false;
            eskinShipyardOpen = false;
            eskinSection = section;
            eskinSearch = "";
            eskinFeedback = null;
            eskinNotice = null;
            eskinMailScroll = Vector2.zero;
            if (!EskinOffline && eskinSection is EskinSection.Overview or EskinSection.Finance)
                RefreshEskinFinance();
            if (eskinSection == EskinSection.Contracts)
                StartEskinContractsRefresh();
            if (eskinSection is EskinSection.Market or EskinSection.Assets)
                RefreshEskinMarket();
            if (eskinSection == EskinSection.Production)
                OpenEskinShipyard();
        }

        private void CloseEskin()
        {
            eskinOpen = false;
            eskinAgentsOpen = false;
            eskinShipyardOpen = false;
            if (eskinKeyboard != null)
                eskinKeyboard.active = false;
            eskinKeyboard = null;
            CloseMarketKeyboard();
            if (Event.current != null)
                GUI.FocusControl(null);
        }

        private void DrawEskin() => PaintEskinIcon(eskinPlacement.Area, 60f);

        private void PaintEskinIcon(Rect hit, float size = 30f)
        {
            if (Event.current.type != EventType.Repaint)
                return;
            float half = size * .5f;
            Vector2 center = hit.center;
            var portrait = new Rect(center.x - half, center.y - half, size, size);
            float inset = size * .045f;
            portrait = Rect.MinMaxRect(portrait.xMin + inset, portrait.yMin + inset,
                portrait.xMax - inset, portrait.yMax - inset);
            bool hover = hit.Contains(Event.current.mousePosition);
            joystickDisc ??= MakeControlDisc(false);
            serverRing ??= MakeControlDisc(true);
            DrawStickTexture(joystickDisc, center, half, hover ? EskinSelected : EskinPanelBlue);
            DrawEskinPortrait(portrait, compact: true);
            DrawStickTexture(serverRing, center, half, hover ? Color.Lerp(EskinSignal, Color.white, .2f) : EskinSignal);
#if UNITY_ANDROID && ETERNAL_GALAXY_LAN_ALPHA && !UNITY_EDITOR
            if (offeredClientVersion > 0)
                DrawStickTexture(joystickDisc, center + new Vector2(.31f, -.31f) * size, size / 12f, DialogueBrass);
#endif
        }

        private void DrawEskinPortrait(Rect rect, bool compact = false)
        {
            eskinPortrait ??= Resources.Load<Texture2D>("Colony/EskinPortrait");
            if (eskinPortrait != null)
            {
                PaintEskinPortraitFrame(rect, eskinPortrait, compact, ref eskinRoundPortrait);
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
                            PaintEskinPortraitFrame(rect, eskinBlinkPortrait, compact, ref eskinRoundBlinkPortrait);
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
                float sweepY = Mathf.Lerp(rect.y, rect.yMax - 2, sweep);
                float edgeDistance = Mathf.Abs(sweepY + .5f - rect.center.y);
                float halfWidth = compact ? Mathf.Sqrt(Mathf.Max(0f, rect.width * rect.width * .25f - edgeDistance * edgeDistance))
                    : rect.width * .5f;
                FillPanel(new Rect(rect.center.x - halfWidth, sweepY, 2f * halfWidth, compact ? 1 : 2),
                    new Color(.40f, .82f, 1f, compact ? .32f : .19f));
            }
        }

        private static void PaintEskinPortraitFrame(Rect rect, Texture2D portrait, bool compact, ref Texture2D roundPortrait)
        {
            if (compact)
            {
                roundPortrait ??= CreateRoundEskinPortrait(portrait);
                GUI.DrawTexture(rect, roundPortrait);
            }
            else
                GUI.DrawTexture(rect, portrait, ScaleMode.ScaleAndCrop);
        }

        private static Texture2D CreateRoundEskinPortrait(Texture2D portrait)
        {
            const int size = 96;
            const float radius = size * .5f - 1f;
            var round = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = portrait.name + " HUD" };
            var previous = RenderTexture.active;
            var crop = RenderTexture.GetTemporary(size, size, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            try
            {
                Graphics.Blit(portrait, crop, new Vector2(.72f, .48f), new Vector2(.14f, .34f));
                RenderTexture.active = crop;
                round.ReadPixels(new Rect(0f, 0f, size, size), 0, 0, false);
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(crop);
            }
            Color32[] pixels = round.GetPixels32();
            var center = Vector2.one * ((size - 1) * .5f);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float distance = (new Vector2(x, y) - center).magnitude;
                pixels[y * size + x].a = (byte)(255f * Mathf.Clamp01(radius + .5f - distance));
            }
            round.SetPixels32(pixels);
            round.Apply(false, true);
            return round;
        }

        private void TickEskinSearch()
        {
            TickMarketKeyboard();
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

        private void EnsureEskinStyles()
        {
            eskinTitle ??= HudStyle(25, FontStyle.Bold, new Color32(226, 246, 255, 255));
            eskinPilotName ??= new GUIStyle(eskinTitle) { wordWrap = false, clipping = TextClipping.Clip };
            eskinText ??= HudStyle(16, FontStyle.Bold, new Color32(222, 243, 255, 255));
            eskinDim ??= HudStyle(14, FontStyle.Normal, new Color32(166, 202, 228, 255));
            eskinCentered ??= new GUIStyle(eskinText) { alignment = TextAnchor.MiddleCenter, wordWrap = false, clipping = TextClipping.Clip };
            eskinTabStyle ??= new GUIStyle(eskinCentered) { fontSize = 14 };
            if (eskinTabWidths == null)
            {
                eskinTabWidths = new float[EskinTabs.Length];
                float measuredWidth = 0f;
                for (int i = 0; i < EskinTabs.Length; ++i)
                {
                    eskinTabWidths[i] = eskinTabStyle.CalcSize(new GUIContent(EskinTabs[i])).x;
                    measuredWidth += eskinTabWidths[i];
                }
                float padding = (940f - 3f * (EskinTabs.Length - 1) - measuredWidth) / EskinTabs.Length;
                for (int i = 0; i < EskinTabs.Length; ++i)
                    eskinTabWidths[i] += padding;
            }
            eskinField ??= new GUIStyle(GUI.skin.textField) { fontSize = 17, padding = new RectOffset(10, 10, 7, 5) };
        }

        private void DrawSurveyEskin(Rect area)
        {
            EnsureEskinStyles();
            if (DrawEskinButton(area, "Эскин"))
                OpenEskin(EskinSection.Navigation);
            PaintEskinIcon(new Rect(area.x, area.y, 37f, area.height));
        }

        private void DrawEskinDashboard()
        {
            EnsureEskinStyles();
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
            GUI.Label(new Rect(351, 34, 178, 26), EskinConnection, eskinDim);
            GUI.Label(new Rect(528, 33, 349, 25), EskinLocation, eskinDim);
            GUI.Label(new Rect(886, 33, 72, 25), $"{colonyMinutes / 60:00}:{colonyMinutes % 60:00}", eskinText);

            const float gap = 3f;
            float tabX = 30f;
            for (int i = 0; i < EskinTabs.Length; ++i)
            {
                float width = eskinTabWidths[i];
                if (DrawEskinButton(new Rect(tabX, 73, width, 38), EskinTabs[i], (int)eskinSection == i, eskinTabStyle))
                    SelectEskinSection((EskinSection)i);
                tabX += width + gap;
            }

            if (eskinSection == EskinSection.Production)
                DrawEskinShipyard();
            else if (eskinSection == EskinSection.Overview)
                DrawEskinOverview();
            else if (eskinSection == EskinSection.Market)
                DrawEskinMarket();
            else
                DrawEskinSection();

            if (eskinSection == EskinSection.Production && !shipyardIndustryOpen && !shipyardMissingOpen
                && shipyardSelected != null && WorkshopDesign(shipyardSelected) is { } component)
            {
                DrawWorkshopActions(component);
                if (DrawEskinButton(new Rect(840, 411, 130, 35), "Закрыть"))
                    CloseEskin();
                return;
            }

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
            var pilot = new GUIContent(string.IsNullOrWhiteSpace(creator.Nickname) ? "Пилот" : creator.Nickname);
            var nameArea = new Rect(250, 149, 399, 31);
            eskinPilotName.fontSize = eskinTitle.fontSize;
            while (eskinPilotName.fontSize > 1 && eskinPilotName.CalcSize(pilot).x > nameArea.width)
                --eskinPilotName.fontSize;
            GUI.Label(new Rect(250, 130, 399, 18), "Добрый день", eskinDim);
            GUI.Label(nameArea, pilot, eskinPilotName);
            GUI.Label(new Rect(250, 180, 395, 20), eskinFeedback ?? quests.Title, eskinDim);
            DrawEskinTile(new Rect(250, 201, 192, 69), "Финансы", EskinBalance(), EskinSection.Finance);
            DrawEskinTile(new Rect(454, 201, 195, 69), "Имущество", "Корабли и грузы", EskinSection.Assets);
            DrawEskinTile(new Rect(250, 278, 192, 69), "Задания", "Принятые и доступные", EskinSection.Tasks);
            DrawEskinTile(new Rect(454, 278, 195, 69), "Уведомления", $"Непрочитанных · {EskinUnread()}", EskinSection.Social);
            if (DrawEskinButton(new Rect(250, 355, 399, 33), "Карта и маршрут"))
                SelectEskinSection(EskinSection.Navigation);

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
                    DrawEskinInventory();
                    break;
                case EskinSection.Tasks:
                    DrawEskinTasks();
                    break;
                case EskinSection.Contracts:
                    if (eskinAgentsOpen)
                        DrawEskinAgents();
                    else
                        DrawEskinContracts();
                    break;
                case EskinSection.Navigation:
                    DrawEskinNavigation();
                    break;
                case EskinSection.Development:
                    string lesson = ValleyFlightActive ? "Свободный полёт над Новой Эдем"
                        : inAcademyFlight ? $"Текущий этап · {FlightInstruction()}" : "Академия ВКС · Стартовая долина";
                    GUI.Label(new Rect(47, 203, 890, 32), lesson, eskinText);
                    if (DrawEskinButton(new Rect(47, 254, 286, 38), "Карта долины или маршрута"))
                        OpenEskinMap();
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
                    if (DrawEskinButton(new Rect(47, 302, 286, 38), "Открыть карту"))
                        OpenEskinMap();
                    DrawEskinLink(350, "Главное меню", ArrivalTitle.ReturnToTitle);
                    DrawEskinUpdate();
                    break;
            }
        }

        private void DrawEskinNavigation()
        {
            if (activePlanetSurvey != null)
            {
                DrawEskinLink(203, "Карта Гелиоса", () => StartCoroutine(LeavePlanetSurvey(OpenSystemSurvey)));
                if (DrawEskinButton(new Rect(47, 251, 286, 38), "К обзору Новой Эдем"))
                    CloseEskin();
                return;
            }
            if (activeSystemSurvey == null)
            {
                if (stationDocked || hangarPreview || inAcademyFlight && !ValleyFlightActive)
                {
                    if (DrawEskinButton(new Rect(47, 203, 286, 38), "Карта Гелиоса"))
                        OpenEskinMap();
                }
                else if (DrawEskinButton(new Rect(47, 203, 286, 38), "Местная карта"))
                    OpenEskinMap();
                return;
            }

            if (DrawEskinButton(new Rect(755, 134, 197, 34), "К карте Гелиоса"))
                CloseEskin();

            HeliosSurvey survey = activeSystemSurvey;
            var catalog = survey.Catalog;
            if (catalog == null)
            {
                GUI.Label(new Rect(47, 185, 600, 33), "Загружаем объекты Гелиоса…", eskinDim);
                return;
            }

            eskinNavigationScroll = GUI.BeginScrollView(new Rect(47, 178, 905, 204), eskinNavigationScroll,
                new Rect(0, 0, 880, Mathf.Max(204, ((catalog.Count + 1) / 2) * 41)));
            string selected = null;
            for (int i = 0; i < catalog.Count; i++)
                if (DrawEskinButton(new Rect(i % 2 * 443, i / 2 * 41, 435, 36), catalog[i].Name))
                    selected = catalog[i].Id;
            GUI.EndScrollView();
            if (selected != null)
            {
                survey.FocusCatalogObject(selected);
                CloseEskin();
            }
        }

        private void DrawEskinTasks()
        {
            DrawEskinFrame(new Rect(47, 175, 447, 208), EskinTileBlue, EskinEdge);
            DrawEskinFrame(new Rect(506, 175, 447, 208), EskinTileBlue, EskinEdge);
            GUI.Label(new Rect(60, 184, 421, 27), "Принятые задания", eskinText);
            GUI.Label(new Rect(519, 184, 421, 27), "Доступные задания", eskinText);
            bool active = false;
            bool available = false;
            int completed = 0;
            foreach (SettlementQuests.Mission mission in EskinMissions)
            {
                string title = SettlementQuests.MissionTitle(mission);
                switch (quests.Status(mission))
                {
                    case SettlementQuests.MissionStatus.Active:
                        active = true;
                        DrawEskinTaskCard(60, title, "К цели");
                        break;
                    case SettlementQuests.MissionStatus.Available:
                        available = true;
                        DrawEskinTaskCard(519, title, "К месту получения");
                        break;
                    case SettlementQuests.MissionStatus.Completed:
                        GUI.Label(new Rect(60, 311 + completed++ * 24, 421, 24), $"{title} · Завершено", eskinDim);
                        break;
                }
            }
            if (FirstContractInProgress)
            {
                active = true;
                DrawEskinTaskCard(60, "Служебный пакет · в пути", "К терминалу Льва",
                    firstContractError ?? (firstContractBusy ? "Проверяем сдачу пакета…" : "Передайте пакет терминалу Льва."));
            }
            else if (firstContract?.receiptId != null)
                GUI.Label(new Rect(60, 311 + completed * 24, 421, 24), "Служебный пакет · завершено", eskinDim);
            if (!active)
                GUI.Label(new Rect(60, 219, 421, 30), questProgressSyncPending || questProgressSyncFailed
                    ? "Журнал заданий недоступен" : "Активных заданий нет", eskinDim);
            if (!available)
                GUI.Label(new Rect(519, 219, 421, 30), "Новых заданий пока нет", eskinDim);
        }

        private void DrawEskinTaskCard(float x, string title, string action, string instruction = null)
        {
            GUI.Label(new Rect(x, 218, 421, 30), title, eskinText);
            GUI.Label(new Rect(x, 248, 421, 46), instruction ?? quests.Instruction, eskinDim);
            if (CanShowColonyMap && DrawEskinButton(new Rect(x, 296, 205, 31), action))
            {
                edenDestination = null;
                CloseEskin();
                if (activePlanetSurvey != null)
                {
                    StartCoroutine(LeavePlanetSurvey(OpenPlanetMap));
                    return;
                }
                if (activeSystemSurvey != null)
                {
                    kernTracking = false;
                    CloseKernSystemView();
                }
                OpenPlanetMap();
            }
        }

        private void StartEskinContractsRefresh()
        {
            if (eskinContractsWaiting)
                return;
            eskinContractsScroll = Vector2.zero;
            StartCoroutine(RefreshEskinContracts());
        }

        private IEnumerator RefreshEskinContracts()
        {
            eskinContractsWaiting = true;
            eskinCargoRoutes.Clear();
            eskinCargoOrigin = null;
            LoadKernCities();
            while (kernBusy)
                yield return null;
            yield return KernRequest(null);
            if (kernError != null || kernState == null)
                eskinContractsMessage = "Не удалось получить доступные контракты";
            else if (string.IsNullOrEmpty(kernState.shipId) || kernState.shipStatus == "DESTROYED")
                eskinContractsMessage = kernState.canBindProducedKern ? "«Керн» зарегистрирован. Откройте терминал рейсов."
                    : kernState.starterClaimRequiresProduction ? "Для первого рейса изготовьте и зарегистрируйте «Керн»."
                    : "Получите «Керн» в терминале рейсов.";
            else if (kernState.trip?.status == "IN_TRANSIT")
                eskinContractsMessage = $"Рейс в пути · {KernPlace(kernState.trip.destination)}";
            else if (kernState.shipStatus != "OPERATIONAL" || kernState.cargoLocation != kernState.locationId)
                eskinContractsMessage = "Для перевозки нужен исправный корабль у контейнера";
            else
            {
                eskinContractsMessage = null;
                if (!IsLocalKern)
                {
                    ArrivalServer.MeridianShipStatus[] ships = null;
                    yield return ArrivalServer.ReadMeridianShips(worldCharacterId, result => ships = result);
                    var ship = Array.Find(ships ?? Array.Empty<ArrivalServer.MeridianShipStatus>(),
                        item => item?.ship?.id == kernState.shipId)?.ship;
                    if (ship == null || string.IsNullOrEmpty(ship.stationPresence) || ship.locationId != kernState.locationId)
                        eskinContractsMessage = "Не удалось подтвердить, что корабль готов к рейсу";
                    else if (ship.stationPresence != "NONE" || ship.locationKind == "TRANSIT" || ship.operationalStatus != "OPERATIONAL")
                        eskinContractsMessage = "Корабль занят. Состояние видно в реестре «Меридиана»";
                }
                if (eskinContractsMessage == null)
                {
                    eskinCargoOrigin = kernState.locationId;
                    foreach (var city in kernCities)
                        AddEskinCargoRoute(city.id);
                    AddEskinCargoRoute(KernNetwork.Meridian);
                    AddEskinCargoRoute(KernNetwork.Selena);
                    eskinCargoRoutes.Sort((left, right) => left.Seconds.CompareTo(right.Seconds));
                }
            }
            eskinContractsWaiting = false;
        }

        private void AddEskinCargoRoute(string destination)
        {
            int seconds = KernRouteSeconds(KernNetwork.Plan(eskinCargoOrigin, destination));
            if (seconds > 0)
                eskinCargoRoutes.Add((destination, seconds));
        }

        private void DrawEskinContracts()
        {
            GUI.Label(new Rect(47, 175, 570, 29), "Доступные контракты", eskinText);
            if (!eskinContractsWaiting && DrawEskinButton(new Rect(770, 174, 182, 31), "Обновить"))
                StartEskinContractsRefresh();
            if (MeridianFreightActive)
            {
                GUI.Label(new Rect(47, 221, 898, 35), "Рейс «Керна» к «Меридиану» выполняется", eskinDim);
                return;
            }
            if (eskinContractsWaiting || eskinCargoRoutes.Count == 0)
                GUI.Label(new Rect(47, 221, 898, 35), eskinContractsWaiting ? "Загружаем контракты…"
                    : eskinContractsMessage ?? "Доступных контрактов пока нет", eskinDim);
            else
            {
                GUI.Label(new Rect(47, 208, 898, 24), $"Служебный контейнер · {KernPlace(eskinCargoOrigin)} · выберите один маршрут", eskinDim);
                eskinContractsScroll = GUI.BeginScrollView(new Rect(47, 237, 905, 104), eskinContractsScroll,
                    new Rect(0, 0, 887, eskinCargoRoutes.Count * 36));
                for (int i = 0; i < eskinCargoRoutes.Count; i++)
                {
                    var (destination, seconds) = eskinCargoRoutes[i];
                    GUI.Label(new Rect(10, i * 36, 655, 32), $"{KernPlace(eskinCargoOrigin)} → {KernPlace(destination)} · {seconds} с", eskinText);
                    if (DrawEskinButton(new Rect(680, i * 36, 196, 32), "Условия рейса"))
                        OpenKernDispatcher(destination);
                }
                GUI.EndScrollView();
            }
            if (DrawEskinButton(new Rect(47, 350, 286, 38), "Терминал рейсов «Керна»"))
                OpenKernDispatcher();
            if (DrawEskinButton(new Rect(348, 350, 230, 38), "Поручения агентам"))
                OpenEskinAgents();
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
            else if (MatchesEskin(query, "агенты", "поручения", "добыча"))
            {
                SelectEskinSection(EskinSection.Contracts);
                OpenEskinAgents();
            }
            else if (MatchesEskin(query, "принятые задания", "доступные задания"))
                SelectEskinSection(EskinSection.Tasks);
            else if (MatchesEskin(query, "доступные контракты", "перевозки"))
                SelectEskinSection(EskinSection.Contracts);
            else if (MatchesEskin(query, "корабли", "керн", "рейсы"))
                SelectEskinSection(EskinSection.Assets);
            else if (MatchesEskin(query, "верфь", "изготовить", "переработка"))
                SelectEskinSection(EskinSection.Production);
            else if (MatchesEskin(query, "чертежи", "оборудование", "материалы"))
            {
                SetMarketKind(query.Equals("чертежи", StringComparison.OrdinalIgnoreCase) ? "blueprints"
                    : query.Equals("материалы", StringComparison.OrdinalIgnoreCase) ? "materials" : "equipment");
                SelectEskinSection(EskinSection.Market);
            }
            else if (MatchesEskin(query, "ордера", "мои ордера"))
            {
                SetMarketMode(MarketMode.Orders);
                SelectEskinSection(EskinSection.Market);
            }
            else if (MatchesEskin(query, "баланс", "кредиты"))
                SelectEskinSection(EskinSection.Finance);
            else if (MatchesEskin(query, "карта", "маршрут"))
                SelectEskinSection(EskinSection.Navigation);
            else
                eskinFeedback = "Раздел не найден. Попробуйте «почта», «Керн» или «баланс».";
        }

        private static bool MatchesEskin(string query, string first, string second, string third = null) =>
            first.Equals(query, StringComparison.OrdinalIgnoreCase) || second.Equals(query, StringComparison.OrdinalIgnoreCase)
                || (third != null && third.Equals(query, StringComparison.OrdinalIgnoreCase));

        private void SelectEskinSection(EskinSection section)
        {
            eskinSection = section;
            eskinAgentsOpen = false;
            eskinShipyardOpen = false;
            eskinNotice = null;
            eskinFeedback = null;
            eskinMailScroll = Vector2.zero;
            if (section == EskinSection.Finance && !eskinCredits.HasValue)
                RefreshEskinFinance();
            if (section == EskinSection.Contracts)
                StartEskinContractsRefresh();
            if (section is EskinSection.Market or EskinSection.Assets)
                RefreshEskinMarket();
            if (section == EskinSection.Production)
                OpenEskinShipyard();
            if (section != EskinSection.Market)
                CloseMarketKeyboard();
        }

        private void OpenEskinMap()
        {
            var origin = eskinSection;
            CloseEskin();
            if (activeSystemSurvey != null || activePlanetSurvey != null)
                return;
            if (stationDocked || hangarPreview)
                OpenSystemSurveyAt(true);
            else if (ValleyFlightActive)
                TogglePlanetMap();
            else if (inAcademyFlight)
                OpenFlightMap();
            else
            {
                edenMapOpen = true;
                edenMapReturnSection = origin;
            }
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

        private bool DrawEskinButton(Rect area, string text, bool active = false, GUIStyle style = null)
        {
            bool hover = area.Contains(Event.current.mousePosition);
            DrawEskinFrame(area, active || hover ? EskinSelected : EskinTileBlue, active || hover ? EskinBlue : EskinEdge);
            return GUI.Button(area, text, style ?? eskinCentered);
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
