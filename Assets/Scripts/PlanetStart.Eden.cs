using System.Collections.Generic;
using UnityEngine;

namespace EternalGalaxy
{
    public sealed partial class PlanetStart
    {
        private sealed class EdenSite
        {
            public readonly string Id;
            public readonly string Name;
            public readonly string Contact;
            public readonly string Rules;
            public readonly Transform Anchor;

            public EdenSite(string id, string name, string contact, string rules, Transform anchor)
            {
                Id = id;
                Name = name;
                Contact = contact;
                Rules = rules;
                Anchor = anchor;
            }
        }

        private readonly List<EdenSite> edenSites = new List<EdenSite>();
        private EdenSite edenDestination;
        private EdenSite edenOpen;
        private bool edenMapOpen;
        private bool edenWaiting;
        private string worldCharacterId;
        private ArrivalServer.EdenState edenState;
        private string edenNotice;

        private void BuildEdenDistricts(Transform outpost)
        {
            var admin = Building(outpost, "Land office", new Vector3(-8.6f, 0, 9.5f));
            Part(admin, PrimitiveType.Cube, new Vector3(0, 1.18f, 1.15f), new Vector3(4.4f, 2.36f, 3.2f),
                Alloy, true, concreteTexture, 0.48f);
            Panel(admin, new Vector3(0, 2.47f, 0.8f), new Vector3(4.85f, 0.23f, 4.1f), Ceramic);
            Panel(admin, new Vector3(0, 1.22f, -0.5f), new Vector3(2.1f, 1.4f, 0.15f), Glass, gloss: 0.52f);
            AddFacilitySign(admin, new Vector3(0, 2.44f, -1.32f), "ЗЕМЕЛЬНОЕ БЮРО", Aqua);
            AddEdenSite(admin, new Vector3(0, 0, -1.7f), "office", "Бюро", "Ная · инспектор",
                "Разрешение действует в Каменном карьере. Суточная квота — 4 единицы. Заводь охраняется.",
                true, Aqua);

            var refinery = Building(outpost, "Refinery service", new Vector3(11.9f, 0, 1.1f));
            Part(refinery, PrimitiveType.Cube, new Vector3(0, 0.9f, 0.6f), new Vector3(2.2f, 1.8f, 1.6f), Frame);
            Panel(refinery, new Vector3(0, 1.23f, -0.24f), new Vector3(1.70f, 0.36f, 0.10f), Safety, glow: 0.36f);
            AddFacilitySign(refinery, new Vector3(0, 2.03f, -0.39f), "ПЕРЕРАБОТКА", Safety);
            AddEdenSite(refinery, new Vector3(0, 0, -0.66f), "refinery", "Переработка", "Терминал Льва",
                "Из 2 единиц руды получается 1 пластина сплава.", null, Safety);

            var market = Building(outpost, "Trading courtyard", new Vector3(18.9f, 0, 12.5f));
            Part(market, PrimitiveType.Cube, new Vector3(0, 0.035f, 0.5f), new Vector3(7.7f, 0.075f, 5.2f),
                Alloy, false, concreteTexture, 0.54f);
            for (int side = -1; side <= 1; side += 2)
            {
                Panel(market, new Vector3(side * 3.1f, 1.56f, -0.55f), new Vector3(0.19f, 3.2f, 0.25f), Frame);
                Panel(market, new Vector3(side * 3.1f, 1.56f, 2.22f), new Vector3(0.19f, 3.2f, 0.25f), Frame);
                AddCargoCrate(market, new Vector3(side * 2.43f, 0, 1.75f), side * 8f);
            }
            Panel(market, new Vector3(0, 3.22f, 0.84f), new Vector3(6.7f, 0.22f, 3.85f), Glass, gloss: 0.34f);
            Panel(market, new Vector3(0, 0.51f, 0.22f), new Vector3(3.55f, 1.04f, 0.63f), Frame);
            Panel(market, new Vector3(0, 1.04f, 0.22f), new Vector3(3.78f, 0.15f, 0.82f), Ceramic);
            AddFacilitySign(market, new Vector3(0, 3.0f, -1.11f), "ТОРГОВЫЙ ДВОР", Aqua);
            AddEdenSite(market, new Vector3(0.9f, 0.075f, -0.95f), "market", "Торговый двор", "Кира · торговец",
                "Покупаю и продаю руду и сплав. Чем больше запас, тем ниже цена закупки.",
                true, new Color32(58, 158, 133, 255));

            var quarry = Building(outpost, "Stone quarry", new Vector3(21.3f, 0, 29.7f));
            Part(quarry, PrimitiveType.Cube, new Vector3(0, 0.035f, 0), new Vector3(8.9f, 0.07f, 6.7f),
                Alloy, false, concreteTexture, 0.48f);
            for (int side = -1; side <= 1; side += 2)
            {
                Panel(quarry, new Vector3(side * 3.2f, 2.11f, 2.0f), new Vector3(0.32f, 4.22f, 0.44f), Frame);
                Panel(quarry, new Vector3(side * 2.7f, 1.01f, -0.2f), new Vector3(0.34f, 2.04f, 0.59f), Alloy);
                AddCargoCrate(quarry, new Vector3(side * 3.2f, 0, -1.9f), side * 12f);
            }
            Panel(quarry, new Vector3(0, 4.25f, 2.0f), new Vector3(6.95f, 0.46f, 0.58f), Safety);
            Panel(quarry, new Vector3(0.65f, 3.02f, 2.0f), new Vector3(0.09f, 2.21f, 0.10f), Frame);
            Panel(quarry, new Vector3(0.65f, 1.84f, 2.0f), new Vector3(0.76f, 0.55f, 0.49f), Alloy);
            AddFacilitySign(quarry, new Vector3(0, 3.81f, 1.68f), "КАМЕННЫЙ КАРЬЕР", Safety);
            AddEdenSite(quarry, new Vector3(0, 0.075f, -1.4f), "quarry", "Карьер", "Роман · мастер карьера",
                "Нужно разрешение бюро. За одну операцию можно добыть 1 единицу руды.",
                false, Safety);

            var reserve = Building(outpost, "Wetland conservation marker", new Vector3(-14.6f, 0, 17.45f));
            Panel(reserve, Vector3.up * 0.77f, new Vector3(0.14f, 1.55f, 0.19f), Frame);
            AddFacilitySign(reserve, new Vector3(0, 1.64f, -0.14f), "ЗАПОВЕДНИК", Aqua);
            AddEdenSite(reserve, Vector3.zero, "reserve", "Заводь", "Правила заповедника",
                "Промышленная добыча запрещена. Научные образцы можно собирать по поручению Льва.",
                null, Aqua);

            AddEdenRoad(outpost, new Vector2(10.4f, 14f), new Vector2(20.3f, 14f));
            AddEdenRoad(outpost, new Vector2(20.3f, 14f), new Vector2(21.3f, 27.1f));
        }

        private void AddEdenRoad(Transform outpost, Vector2 start, Vector2 finish)
        {
            const float roadWidth = 2.25f;
            RegisterColonyMapRoad(outpost, start, finish, roadWidth);
            Vector2 delta = finish - start;
            Vector2 middle = (start + finish) * 0.5f;
            GameObject road = Part(outpost, PrimitiveType.Cube, new Vector3(middle.x, 0.012f, middle.y),
                new Vector3(roadWidth, 0.062f, delta.magnitude), Alloy, false, concreteTexture, 0.64f);
            road.transform.localRotation = Quaternion.Euler(0, Mathf.Atan2(delta.x, delta.y) * Mathf.Rad2Deg, 0);
        }

        private void AddEdenSite(Transform parent, Vector3 position, string id, string name, string contact,
            string rules, bool? female, Color outfit)
        {
            Transform anchor = Building(parent, contact, position);
            edenSites.Add(new EdenSite(id, name, contact, rules, anchor));
            if (female.HasValue)
                AddSettlementResident(anchor, female.Value, outfit,
                    patrolOffset: id == "quarry" ? Vector3.right * 1.65f : Vector3.zero);
        }

        private EdenSite NearestEdenService()
        {
            EdenSite closest = null;
            float distance = InteractionRange * InteractionRange;
            foreach (EdenSite site in edenSites)
            {
                float candidate = (site.Anchor.position - walker.transform.position).sqrMagnitude;
                if (candidate <= distance)
                {
                    closest = site;
                    distance = candidate;
                }
            }
            return closest;
        }

        private bool UseEdenService(Site questSite, bool open, out string caption)
        {
            caption = null;
            EdenSite nearby = NearestEdenService();
            if (nearby == null)
                return false;
            Vector3 position = walker.transform.position;
            if (questSite != null && (questSite.Anchor.position - position).sqrMagnitude
                < (nearby.Anchor.position - position).sqrMagnitude)
                return false;

            caption = nearby.Name;
            if (open)
            {
                dialogueScroll = Vector2.zero;
                edenOpen = nearby;
                if (edenDestination == nearby)
                    edenDestination = null;
                edenNotice = null;
                edenState = null;
                if (nearby.Id is not ("reserve" or AcademyId or SpaceportId))
                    SendEdenOrder();
            }
            return true;
        }

        private void SendEdenOrder(string action = null, int price = -1)
        {
            if (edenWaiting || string.IsNullOrEmpty(worldCharacterId))
                return;
            ArrivalServer.EdenOrder order = action == null ? null : new ArrivalServer.EdenOrder
            {
                site = edenOpen.Id,
                action = action,
                revision = edenState.revision,
                price = price
            };
            edenWaiting = true;
            edenNotice = "Связь с колонией…";
            StartCoroutine(ArrivalServer.Eden(worldCharacterId, order, (snapshot, error) =>
            {
                edenState = snapshot;
                edenNotice = error == null ? action == null ? null : "Операция проведена." : EdenError(error);
                if (!string.IsNullOrEmpty(edenNotice))
                    AddSystemLine(edenNotice);
                edenWaiting = false;
            }));
        }

        private Vector2 edenDistrictScroll;

        private void DrawEdenMap()
        {
            DrawExplorationMenu();
            Rect panel = mapPlacement.Area;
            mapPlacement.Drag(new Rect(panel.x, panel.y, panel.width - 55, 31));
            panel = mapPlacement.Area;
            DrawHudCard(panel, Aqua);
            GUI.Label(new Rect(panel.x + 12, panel.y + 4, 223, 25), "Районы колонии", dialogueTitle);
            if (DrawHudButton(new Rect(panel.xMax - 38f, panel.y + 4, 28, 25), "×"))
                edenMapOpen = false;
            const float rowHeight = 24f;
            const float visibleRows = rowHeight * 7;
            float rowsWidth = panel.width - (edenSites.Count > 7 ? 35f : 24f);
            edenDistrictScroll = GUI.BeginScrollView(new Rect(panel.x + 12f, panel.y + 31f, panel.width - 24f, visibleRows),
                edenDistrictScroll, new Rect(0f, 0f, rowsWidth, Mathf.Max(visibleRows, edenSites.Count * rowHeight)));
            for (int i = 0; i < edenSites.Count; i++)
            {
                EdenSite site = edenSites[i];
                Vector3 offset = site.Anchor.position - walker.transform.position;
                float distance = new Vector2(offset.x, offset.z).magnitude;
                if (DrawHudButton(new Rect(0f, i * rowHeight, rowsWidth, rowHeight - 2f),
                    $"{site.Name} · {distance:0} м", edenDestination == site))
                {
                    edenDestination = site;
                    edenMapOpen = false;
                }
            }
            GUI.EndScrollView();
            if (DrawHudButton(new Rect(panel.x + 12f, panel.yMax - 31f, panel.width - 24f, 25f), "Вернуть цель задания"))
            {
                edenDestination = null;
                edenMapOpen = false;
            }
        }

        private void DrawEdenService()
        {
            if (edenOpen.Id == AcademyId)
            {
                DrawAcademyBriefing();
                return;
            }
            if (edenOpen.Id == SpaceportId)
            {
                DrawSpaceport();
                return;
            }
            const float width = 414;
            const float x = (1000f - width) * 0.5f;
            const float left = x + 14;
            const float content = width - 28;
            EdenSite site = edenOpen;
            ArrivalServer.EdenState state = edenState;
            bool reserve = site.Id == "reserve";
            bool market = site.Id == "market";
            bool offline = string.IsNullOrEmpty(worldCharacterId);
            string notice = offline ? "Вы играете без сервера. При переходе ко входу местные задания начнутся заново." : edenNotice;
            bool retry = !reserve && state == null && !edenWaiting && !offline;
            float body = Mathf.Min(63f, MeasureHudText(site.Rules, content, dialogueText) + 6f);
            float status = reserve || string.IsNullOrEmpty(notice) ? 0 : MeasureHudText(notice, content, hudCaption) + 10;
            float operations = reserve ? 0 : state == null ? (retry || offline ? 38 : 0)
                : market ? 145 : site.Id == "refinery" ? 112 : 88;
            float height = 50 + body + operations + status;
            float y = 455f - height;
            bool hasPortrait = residents.ContainsKey(site.Anchor);
            DrawHudCard(new Rect(x, y, width, height), hasPortrait ? DialogueBrass : Aqua);
            if (hasPortrait)
                DrawPortraitFrame(new Rect(left, y + 7, 29, 29));
            float titleInset = hasPortrait ? 39f : 0f;
            GUI.Label(new Rect(left + titleInset, y + 8, content - 43 - titleInset, 26), site.Contact, dialogueTitle);
            if (DrawHudButton(new Rect(x + width - 44, y + 8, 30, 28), "×"))
            {
                edenOpen = null;
                return;
            }
            DrawCompactDialogueText(new Rect(left, y + 41, content, body), site.Rules);
            if (reserve)
                return;

            float row = y + 46 + body;
            if (state == null)
            {
                if (status > 0)
                    GUI.Label(new Rect(left, row, content, status - 10), notice, hudCaption);
                var buttonArea = new Rect(left, row + status, content, 32);
                if (offline && DrawHudButton(buttonArea, "Перейти ко входу", primary: true))
                    ArrivalTitle.ReturnToServerEntry();
                else if (retry && DrawHudButton(buttonArea, "Повторить запрос"))
                    SendEdenOrder();
                return;
            }

            FillPanel(new Rect(left, row + 2, content, 27), new Color32(23, 45, 59, 255));
            GUI.Label(new Rect(left + 8, row + 2, content - 16, 27),
                $"{state.credits} кр.     Руда {state.ore}     Сплав {state.alloy}", hudCaption);

            bool wasEnabled = GUI.enabled;
            GUI.enabled = wasEnabled && !edenWaiting;
            var action = new Rect(left, row + 54, content, 30);
            switch (site.Id)
            {
                case "office":
                    GUI.Label(new Rect(left, row + 32, content, 22),
                        state.permit ? "Разрешение действует" : "Разрешение ещё не оформлено", hudSmall);
                    if (!state.permit && DrawHudButton(action,
                        $"Оформить разрешение · {state.permitFee} кр.", primary: true))
                        SendEdenOrder("permit");
                    break;
                case "quarry":
                    GUI.Label(new Rect(left, row + 32, content, 22),
                        $"Запас {state.quarry} ед.   Остаток квоты {state.remainingQuota} ед.", hudSmall);
                    if (DrawHudButton(action, "Добыть 1 ед. руды", primary: true))
                        SendEdenOrder("extract");
                    break;
                case "refinery":
                    GUI.Label(new Rect(left, row + 32, content, 22),
                        $"Лев · {state.workshopJobsCompleted} партий · склад {state.oreStock} руды / {state.alloyStock} сплава", hudSmall);
                    if (DrawHudButton(new Rect(left, row + 58, content, 30), $"Руда → сплав · {state.refineryFee} кр.", primary: true))
                        SendEdenOrder("refine");
                    break;
                case "market":
                    GUI.Label(new Rect(left, row + 32, content, 23),
                        $"Сбор при продаже {state.salesLevy} кр. уже учтён в цене.", hudSmall);
                    DrawMarketRow(left, row + 53, "Руда", state.oreStock, state.buyOre, state.sellOre, "ore");
                    DrawMarketRow(left, row + 86, "Сплав", state.alloyStock, state.buyAlloy, state.sellAlloy, "alloy");
                    GUI.Label(new Rect(left, row + 119, content, 22),
                        $"Фонд колонии: {state.treasury} кр. · сбор уже включён в цену продажи", hudSmall);
                    break;
            }
            GUI.enabled = wasEnabled;
            if (status > 0)
                GUI.Label(new Rect(left, row + operations - 1, content, status - 10), notice, hudCaption);
        }

        private void DrawMarketRow(float x, float y, string name, int stock, int buy, int sell, string item)
        {
            GUI.Label(new Rect(x, y, 102, 30), $"{name} · {stock}", hudSmall);
            if (DrawHudButton(new Rect(x + 105, y, 135, 30), $"Купить · {buy} кр."))
                SendEdenOrder("buy-" + item, buy);
            if (DrawHudButton(new Rect(x + 245, y, 141, 30), $"Продать · {sell} кр."))
                SendEdenOrder("sell-" + item, sell);
        }

        private static string EdenError(string error) => error switch
        {
            "permit-required" => "Сначала получите разрешение в земельном бюро.",
            "permit-already-issued" => "Разрешение уже действует.",
            "protected-area" => "Промышленная добыча в заповеднике запрещена.",
            "quota-exhausted" => "Суточная квота исчерпана. Она обновится в полночь UTC.",
            "quarry-empty" => "Карьер выработан. Запас восстанавливается.",
            "insufficient-credits" => "На счёте недостаточно кредитов.",
            "insufficient-material" => "Не хватает материала.",
            "cargo-full" => "Инвентарь заполнен.",
            "market-empty" => "Товар закончился.",
            "market-full" => "Торговый двор пока не принимает этот товар.",
            "treasury-insufficient" => "В фонде колонии пока недостаточно кредитов для этой закупки.",
            "quote-changed" => "Цена изменилась. Проверьте сумму и подтвердите сделку снова.",
            "state-changed" => "Данные обновились. Проверьте баланс перед повтором.",
            _ => error
        };
    }
}
