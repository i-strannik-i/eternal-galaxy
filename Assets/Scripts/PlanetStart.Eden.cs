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

        private static readonly Rect EdenMapButton = new Rect(688, 346, 289, 43);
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
                "Разрешение действует в Каменном карьере. Суточная квота составляет четыре единицы. В заводи промышленная добыча запрещена.",
                true, Aqua);

            var refinery = Building(outpost, "Refinery service", new Vector3(11.9f, 0, 1.1f));
            Part(refinery, PrimitiveType.Cube, new Vector3(0, 0.9f, 0.6f), new Vector3(2.2f, 1.8f, 1.6f), Frame);
            Panel(refinery, new Vector3(0, 1.23f, -0.24f), new Vector3(1.70f, 0.36f, 0.10f), Safety, glow: 0.36f);
            AddFacilitySign(refinery, new Vector3(0, 2.03f, -0.39f), "ПЕРЕРАБОТКА", Safety);
            AddEdenSite(refinery, new Vector3(0, 0, -0.66f), "refinery", "Переработка", "Терминал Льва",
                "Терминал прессует две единицы руды в одну пластину сплава. Сплав можно продать Кире.", null, Safety);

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
                "Закупаю руду и сплав. Когда запас растёт, закупочная цена падает. На табло указана сумма к получению после сбора.",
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
                "Для работы нужно разрешение земельного бюро. Добываем по одной единице за операцию, из общего запаса.",
                false, Safety);

            var reserve = Building(outpost, "Wetland conservation marker", new Vector3(-14.6f, 0, 17.45f));
            Panel(reserve, Vector3.up * 0.77f, new Vector3(0.14f, 1.55f, 0.19f), Frame);
            AddFacilitySign(reserve, new Vector3(0, 1.64f, -0.14f), "ЗАПОВЕДНИК", Aqua);
            AddEdenSite(reserve, Vector3.zero, "reserve", "Заводь", "Правила заповедника",
                "Промышленная добыча запрещена даже с разрешением на карьер. Научные образцы собирают только по поручению Льва.",
                null, Aqua);

            AddEdenRoad(outpost, new Vector2(10.4f, 14f), new Vector2(20.3f, 14f));
            AddEdenRoad(outpost, new Vector2(20.3f, 14f), new Vector2(21.3f, 27.1f));
        }

        private void AddEdenRoad(Transform outpost, Vector2 start, Vector2 finish)
        {
            Vector2 delta = finish - start;
            Vector2 middle = (start + finish) * 0.5f;
            GameObject road = Part(outpost, PrimitiveType.Cube, new Vector3(middle.x, 0.012f, middle.y),
                new Vector3(2.25f, 0.062f, delta.magnitude), Alloy, false, concreteTexture, 0.64f);
            road.transform.localRotation = Quaternion.Euler(0, Mathf.Atan2(delta.x, delta.y) * Mathf.Rad2Deg, 0);
        }

        private void AddEdenSite(Transform parent, Vector3 position, string id, string name, string contact,
            string rules, bool? female, Color outfit)
        {
            Transform anchor = Building(parent, contact, position);
            edenSites.Add(new EdenSite(id, name, contact, rules, anchor));
            if (female.HasValue)
                AddSettlementResident(anchor, female.Value, outfit);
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
                edenOpen = nearby;
                if (edenDestination == nearby)
                    edenDestination = null;
                edenNotice = null;
                edenState = null;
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
                edenWaiting = false;
            }));
        }

        private void DrawEdenMap()
        {
            FillPanel(new Rect(224, 139, 552, 322), Ink);
            GUI.Label(new Rect(242, 151, 320, 30), "Районы колонии", dialogueTitle);
            if (GUI.Button(new Rect(587, 149, 172, 33), "Закрыть", button))
                edenMapOpen = false;
            for (int i = 0; i < edenSites.Count; i++)
            {
                EdenSite site = edenSites[i];
                Vector3 offset = site.Anchor.position - walker.transform.position;
                float distance = new Vector2(offset.x, offset.z).magnitude;
                if (GUI.Button(new Rect(242, 189 + i * 41, 517, 37),
                    $"{site.Name} · {distance:0} м", button))
                {
                    edenDestination = site;
                    edenMapOpen = false;
                }
            }
            if (GUI.Button(new Rect(242, 403, 517, 39), "Вернуть цель задания", button))
            {
                edenDestination = null;
                edenMapOpen = false;
            }
        }

        private void DrawEdenService()
        {
            EdenSite site = edenOpen;
            FillPanel(new Rect(224, 142, 552, 320), Ink);
            GUI.Label(new Rect(242, 150, 360, 32), site.Contact, dialogueTitle);
            if (GUI.Button(new Rect(621, 151, 138, 31), "Закрыть", button))
            {
                edenOpen = null;
                return;
            }
            GUI.Label(new Rect(242, 187, 514, 60), site.Rules, dialogueText);

            if (edenState == null)
            {
                string message = string.IsNullOrEmpty(worldCharacterId)
                    ? "Войдите на сервер, чтобы совершать операции."
                    : edenNotice;
                GUI.Label(new Rect(242, 253, 514, 55), message, hudCaption);
                if (!edenWaiting && !string.IsNullOrEmpty(worldCharacterId) &&
                    GUI.Button(new Rect(242, 315, 230, 41), "Повторить запрос", button))
                    SendEdenOrder();
                return;
            }

            ArrivalServer.EdenState state = edenState;
            GUI.Label(new Rect(242, 253, 514, 25),
                $"Кредиты {state.credits}     Руда {state.ore}     Сплав {state.alloy}", dialogueTitle);
            bool wasEnabled = GUI.enabled;
            GUI.enabled = wasEnabled && !edenWaiting;
            switch (site.Id)
            {
                case "office":
                    GUI.Label(new Rect(242, 286, 514, 34),
                        state.permit ? "Разрешение действует" : "Разрешение ещё не оформлено", dialogueText);
                    if (!state.permit && GUI.Button(new Rect(242, 324, 517, 42),
                        $"Оформить разрешение · {state.permitFee} кр.", button))
                        SendEdenOrder("permit");
                    break;
                case "quarry":
                    GUI.Label(new Rect(242, 286, 514, 34),
                        $"Запас карьера {state.quarry}     Остаток квоты {state.remainingQuota}", dialogueText);
                    if (GUI.Button(new Rect(242, 324, 517, 42), "Добыть единицу руды", button))
                        SendEdenOrder("extract");
                    break;
                case "refinery":
                    if (GUI.Button(new Rect(242, 309, 517, 44),
                        $"Переработать 2 ед. руды · {state.refineryFee} кр.", button))
                        SendEdenOrder("refine");
                    break;
                case "market":
                    GUI.Label(new Rect(242, 282, 514, 26),
                        $"Запас рынка     Руда {state.oreStock}     Сплав {state.alloyStock}     Сбор {state.salesLevy} кр.", dialogueText);
                    DrawTradeButton(new Rect(242, 312, 249, 37), "Купить руду", "buy-ore", state.buyOre);
                    DrawTradeButton(new Rect(507, 312, 252, 37), "Продать руду", "sell-ore", state.sellOre);
                    DrawTradeButton(new Rect(242, 357, 249, 37), "Купить сплав", "buy-alloy", state.buyAlloy);
                    DrawTradeButton(new Rect(507, 357, 252, 37), "Продать сплав", "sell-alloy", state.sellAlloy);
                    break;
            }
            GUI.enabled = wasEnabled;
            if (!string.IsNullOrEmpty(edenNotice))
                GUI.Label(new Rect(242, 400, 514, 44), edenNotice, hudCaption);
        }

        private void DrawTradeButton(Rect area, string title, string action, int price)
        {
            if (GUI.Button(area, $"{title} · {price}", button))
                SendEdenOrder(action, price);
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
            "quote-changed" => "Цена изменилась. Проверьте сумму и подтвердите сделку снова.",
            "state-changed" => "Данные обновились. Проверьте баланс перед повтором.",
            _ => error
        };
    }
}
