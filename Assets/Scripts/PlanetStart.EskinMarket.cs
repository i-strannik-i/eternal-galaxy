using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace EternalGalaxy
{
    public sealed partial class PlanetStart
    {
        private enum MarketMode { Buy, Sell, Orders }

        private const int MarketCategoryHeight = 35;
        private const int MarketCategoryViewportHeight = 164;

        private sealed class MarketRow
        {
            public ArrivalServer.MarketItem Item;
            public ArrivalServer.MarketOffer Offer;
            public ArrivalServer.MarketHolding Holding;
        }

        private ArrivalServer.MarketSnapshot marketSnapshot;
        private string marketCharacter, marketMessage;
        private string marketKind = "equipment", marketGroup, marketSubgroup;
        private string marketProductionItem;
        private bool marketFromProduction;
        private int productionPurchaseQuantity = 1;
        private string productionPurchaseLocation;
        private const string GoodsCartRoute = "market/goods/cart/purchase";
        private MarketMode marketMode;
        private Vector2 marketCategoriesScroll, marketRowsScroll;
        private MarketRow[] marketRows = Array.Empty<MarketRow>();
        private KeyValuePair<string, string[]>[] marketCategories = Array.Empty<KeyValuePair<string, string[]>>();
        private MarketRow marketSelection;
        private bool marketLoading, marketRefreshQueued, marketSending;
        private ArrivalServer.PendingMarketAction pendingMarketAction;
        private string marketPrice = "", marketQuantity = "1";
        private TouchScreenKeyboard marketKeyboard;
        private bool marketEditingQuantity;
        private GUIStyle marketRowText, marketDetailTitle, marketCategoryStyle;
        private string inventoryLocation, inventoryItem;
        private bool inventorySortByQuantity;
        private Vector2 inventoryPlacesScroll, inventoryCardsScroll;
        private GUIStyle inventoryCardTitle;

        private void RefreshEskinMarket()
        {
            if (marketCharacter != worldCharacterId)
            {
                marketSnapshot = null;
                inventoryLocation = inventoryItem = null;
                inventoryPlacesScroll = inventoryCardsScroll = Vector2.zero;
                marketCharacter = worldCharacterId;
                pendingMarketAction = string.IsNullOrEmpty(marketCharacter) ? null
                    : ArrivalServer.RestoreMarketAction(marketCharacter);
                marketMessage = pendingMarketAction == null ? null : "Есть сделка без подтверждения.";
                RebuildMarketRows();
            }
            if (EskinOffline || !ArrivalServer.SignedIn)
                return;
            if (marketLoading)
                marketRefreshQueued = true;
            else
                StartCoroutine(LoadEskinMarket(marketCharacter));
        }

        private IEnumerator LoadEskinMarket(string character)
        {
            marketLoading = true;
            yield return ArrivalServer.ReadMarket(character, (snapshot, error) =>
            {
                if (character != worldCharacterId)
                    return;
                marketSnapshot = snapshot?.items == null ? null : snapshot;
                if (error != null)
                    marketMessage = error;
                if (marketSnapshot != null)
                    eskinCredits = marketSnapshot.credits;
                RebuildMarketRows();
            });
            marketLoading = false;
            if (marketRefreshQueued)
            {
                marketRefreshQueued = false;
                RefreshEskinMarket();
            }
        }

        private void SetMarketKind(string kind)
        {
            if (marketKind == kind)
                return;
            marketKind = kind;
            marketProductionItem = null;
            marketGroup = null;
            marketSubgroup = null;
            marketCategoriesScroll = Vector2.zero;
            CloseMarketKeyboard();
            RebuildMarketRows();
        }

        private void DrawEskinInventory()
        {
            if (DrawEskinButton(new Rect(47, 203, 286, 38), "Рейсы «Керна» и груз"))
                OpenKernDispatcher();
            if (EskinOffline || !ArrivalServer.SignedIn)
                return;

            if (DrawEskinButton(new Rect(47, 251, 286, 38), "Реестр «Меридиана»"))
                OpenMeridianEgo();
            if (DrawEskinButton(new Rect(47, 299, 286, 38), "Открыть производство"))
                OpenEskinShipyard();

            GUI.Label(new Rect(353, 134, 220, 34), "Инвентарь", eskinText);
            if (DrawEskinButton(new Rect(666, 136, 152, 30), inventorySortByQuantity ? "По остатку" : "По названию",
                false, eskinTabStyle))
            {
                inventorySortByQuantity = !inventorySortByQuantity;
                inventoryCardsScroll = Vector2.zero;
            }
            if (DrawEskinButton(new Rect(826, 136, 126, 30), "Обновить", false, eskinTabStyle))
                RefreshEskinMarket();

            var holdings = marketSnapshot?.holdings;
            if (holdings == null)
            {
                GUI.Label(new Rect(353, 178, 598, 23), marketLoading ? "Загружаем остатки…"
                    : marketMessage ?? "Остатки недоступны.", eskinDim);
                return;
            }

            var positions = holdings.Where(holding => holding.quantity > 0).ToArray();
            var places = positions.Select(holding => holding.locationId ?? "").Distinct()
                .OrderBy(place => MarketLocation(place) ?? "Чертежи").ToArray();
            if (inventoryLocation != null && !places.Contains(inventoryLocation))
                inventoryLocation = null;

            inventoryPlacesScroll = GUI.BeginScrollView(new Rect(353, 177, 182, 183), inventoryPlacesScroll,
                new Rect(0, 0, 161, Math.Max(183, (places.Length + 1) * 36)));
            if (DrawEskinButton(new Rect(0, 0, 159, 32), "Все запасы", inventoryLocation == null, eskinTabStyle))
                SelectInventoryPlace(null);
            for (int i = 0; i < places.Length; i++)
            {
                string place = places[i];
                string name = place switch
                {
                    CargoWorkshop => "Мастерская",
                    "MERIDIAN_CARGO_TERMINAL" => "Терминал",
                    "NEW_EDEN_MAIN_SPACEPORT" => "Космопорт",
                    "" => "Чертежи",
                    _ => place
                };
                if (DrawEskinButton(new Rect(0, (i + 1) * 36, 159, 32), name, inventoryLocation == place, eskinTabStyle))
                    SelectInventoryPlace(place);
            }
            GUI.EndScrollView();

            var stock = positions.Where(holding => inventoryLocation == null || (holding.locationId ?? "") == inventoryLocation)
                .GroupBy(holding => holding.itemKey).ToDictionary(group => group.Key, group => group.Sum(holding => holding.quantity));
            var items = marketSnapshot.items.Where(item => stock.ContainsKey(item.key));
            var cards = (inventorySortByQuantity ? items.OrderByDescending(item => stock[item.key]).ThenBy(item => item.name)
                : items.OrderBy(item => item.name)).ToArray();
            if (cards.Length == 0)
                GUI.Label(new Rect(541, 177, 411, 28), "Здесь пока нет доступных предметов.", eskinDim);
            DrawInventoryCards(cards, stock);
            var selected = cards.FirstOrDefault(item => item.key == inventoryItem);
            if (selected != null)
                GUI.Label(new Rect(353, 367, 598, 22), $"{MarketName(selected)} · Доступно {MarketQuantity(selected, stock[selected.key])}", eskinDim);
        }

        private void SelectInventoryPlace(string place)
        {
            inventoryLocation = place;
            inventoryItem = null;
            inventoryCardsScroll = Vector2.zero;
        }

        private void DrawInventoryCards(ArrivalServer.MarketItem[] cards, Dictionary<string, int> stock)
        {
            const int columns = 3;
            const int rowHeight = 91;
            const int viewportHeight = rowHeight * 2;
            inventoryCardTitle ??= new GUIStyle(eskinDim)
            {
                alignment = TextAnchor.UpperLeft,
                padding = new RectOffset()
            };
            inventoryCardsScroll = GUI.BeginScrollView(new Rect(541, 177, 411, viewportHeight), inventoryCardsScroll,
                new Rect(0, 0, 389, Math.Max(viewportHeight, (cards.Length + columns - 1) / columns * rowHeight)));
            for (int i = 0; i < cards.Length; i++)
            {
                var item = cards[i];
                var tile = new Rect(i % columns * 130, i / columns * rowHeight, 125, 85);
                if (GUI.Button(tile, GUIContent.none, GUIStyle.none))
                    inventoryItem = item.key;
                DrawEskinFrame(tile, item.key == inventoryItem ? EskinSelected : EskinTileBlue, EskinEdge);
                var title = new Rect(tile.x + 5, tile.y + 4, 115, 52);
                var caption = new GUIContent(item.name);
                while (caption.text.Length > 1 && inventoryCardTitle.CalcHeight(caption, title.width) > title.height)
                {
                    int end = caption.text.TrimEnd('…').LastIndexOf(' ');
                    caption.text = end > 0 ? caption.text.Substring(0, end) + "…" : "…";
                }
                GUI.Label(title, caption, inventoryCardTitle);
                string quantity = MarketQuantity(item, stock[item.key]);
                GUI.Label(new Rect(tile.x + 5, tile.y + 59, 115, 22), quantity, eskinText);
            }
            GUI.EndScrollView();
        }

        private void SetMarketMode(MarketMode mode)
        {
            if (marketMode == mode)
                return;
            marketMode = mode;
            marketProductionItem = null;
            CloseMarketKeyboard();
            RebuildMarketRows();
        }

        private void RebuildMarketRows()
        {
            marketRowsScroll = Vector2.zero;
            marketSelection = null;
            marketPrice = "";
            marketQuantity = "1";
            if (marketSnapshot?.items == null)
            {
                marketRows = Array.Empty<MarketRow>();
                marketCategories = Array.Empty<KeyValuePair<string, string[]>>();
                return;
            }

            var kindItems = marketSnapshot.items.Where(item => item.kind == marketKind).ToArray();
            marketCategories = kindItems.GroupBy(item => item.category).Select(group =>
                new KeyValuePair<string, string[]>(group.Key, group.Select(item => item.subcategory).Distinct().ToArray())).ToArray();
            var catalog = kindItems.Where(item => (marketProductionItem == null || item.key == marketProductionItem)
                && (marketGroup == null || item.category == marketGroup)
                && (marketSubgroup == null || item.subcategory == marketSubgroup)).ToArray();
            var itemsByKey = catalog.ToDictionary(item => item.key);
            var offers = (marketSnapshot.offers ?? Array.Empty<ArrivalServer.MarketOffer>())
                .Where(offer => itemsByKey.ContainsKey(offer.itemKey));

            if (marketMode == MarketMode.Sell)
            {
                marketRows = (marketSnapshot.holdings ?? Array.Empty<ArrivalServer.MarketHolding>())
                    .Where(holding => itemsByKey.ContainsKey(holding.itemKey))
                    .Select(holding => new MarketRow { Item = itemsByKey[holding.itemKey], Holding = holding })
                    .OrderBy(row => row.Item.name).ThenBy(row => row.Holding.locationId).ToArray();
            }
            else if (marketMode == MarketMode.Orders)
            {
                marketRows = offers.Where(offer => offer.canCancel)
                    .Select(offer => new MarketRow { Item = itemsByKey[offer.itemKey], Offer = offer })
                    .OrderBy(row => row.Item.name).ToArray();
            }
            else
            {
                var byItem = offers.ToLookup(offer => offer.itemKey);
                marketRows = catalog.SelectMany(item => byItem[item.key].DefaultIfEmpty()
                    .Select(offer => new MarketRow { Item = item, Offer = offer }))
                    .OrderBy(row => row.Offer == null).ThenBy(row => row.Item.name)
                    .ThenBy(row => row.Offer?.priceCredits).ToArray();
            }
            if (marketProductionItem != null)
            {
                marketSelection = marketRows.FirstOrDefault(row => row.Offer?.canBuy == true
                    && (productionPurchaseLocation == null || row.Offer.locationId == productionPurchaseLocation))
                    ?? marketRows.FirstOrDefault();
                marketQuantity = productionPurchaseQuantity.ToString(CultureInfo.InvariantCulture);
            }
        }

        private void OpenProductionMarket(string kind, string item = null, int quantity = 1, string location = null)
        {
            marketKind = marketSnapshot?.items?.FirstOrDefault(entry => entry.key == item)?.kind ?? kind;
            productionPurchaseQuantity = quantity;
            productionPurchaseLocation = location;
            marketMode = MarketMode.Buy;
            marketGroup = marketSubgroup = null;
            marketCategoriesScroll = Vector2.zero;
            marketProductionItem = item;
            marketFromProduction = true;
            RebuildMarketRows();
            SelectEskinSection(EskinSection.Market);
        }

        private void DrawEskinMarket()
        {
            marketRowText ??= new GUIStyle(eskinText) { wordWrap = false, clipping = TextClipping.Clip };
            marketDetailTitle ??= new GUIStyle(eskinText) { wordWrap = true, clipping = TextClipping.Clip };
            marketCategoryStyle ??= new GUIStyle(eskinDim)
            {
                alignment = TextAnchor.MiddleLeft, wordWrap = true, clipping = TextClipping.Clip,
                padding = new RectOffset(9, 6, 0, 0)
            };
            DrawEskinFrame(new Rect(30, 120, 940, 279), EskinPanelBlue, EskinEdge);
            DrawMarketTab(new Rect(43, 130, 128, 34), "Оборудование", "equipment");
            DrawMarketTab(new Rect(175, 130, 112, 34), "Материалы", "materials");
            DrawMarketTab(new Rect(291, 130, 111, 34), "Чертежи", "blueprints");
            DrawMarketMode(new Rect(419, 130, 94, 34), "Купить", MarketMode.Buy);
            DrawMarketMode(new Rect(517, 130, 94, 34), "Продать", MarketMode.Sell);
            DrawMarketMode(new Rect(615, 130, 133, 34), "Мои ордера", MarketMode.Orders);

            GUI.Label(new Rect(758, 132, 194, 31),
                marketSnapshot == null ? "— кредитов" : $"{marketSnapshot.credits:N0} кр.", marketRowText);
            if (EskinOffline || !ArrivalServer.SignedIn)
            {
                GUI.Label(new Rect(47, 183, 900, 31), "Войдите на сервер, чтобы открыть рынок.", eskinText);
                return;
            }

            GUI.Label(new Rect(47, 169, 210, 27), "Категории", eskinText);
            GUI.Label(new Rect(272, 169, 385, 27), marketMode switch
            {
                MarketMode.Sell => "На ваших складах",
                MarketMode.Orders => "Активные лоты",
                _ => marketProductionItem != null ? "Материал для заказа" : marketSubgroup ?? marketGroup ?? "Товары и предложения"
            }, eskinText);
            if (marketFromProduction && DrawEskinButton(new Rect(669, 167, 146, 29), "К производству", false, eskinTabStyle))
            {
                marketFromProduction = false;
                marketProductionItem = null;
                RebuildMarketRows();
                SelectEskinSection(EskinSection.Production);
                RefreshSelectedHull();
                return;
            }
            if (DrawEskinButton(new Rect(820, 167, 133, 29), "Обновить") && !marketSending)
            {
                if (pendingMarketAction == null)
                    marketMessage = null;
                RefreshEskinMarket();
            }

            if (marketSnapshot != null)
            {
                DrawMarketCategories();
                DrawMarketRows();
                DrawMarketDetails();
            }
            else if (marketLoading)
                GUI.Label(new Rect(272, 206, 400, 29), "Загружаем рынок…", eskinDim);

            if (pendingMarketAction != null && !marketSending)
            {
                if (DrawEskinButton(new Rect(790, 371, 163, 25), "Проверить сделку"))
                    SendPendingMarketAction();
            }
            GUI.Label(new Rect(47, 371, pendingMarketAction == null ? 899 : 737, 25),
                marketSending ? "Отправляем операцию…" : marketMessage ?? "", marketRowText);
        }

        private void DrawMarketTab(Rect area, string title, string kind)
        {
            if (DrawEskinButton(area, title, marketKind == kind))
                SetMarketKind(kind);
        }

        private void DrawMarketMode(Rect area, string title, MarketMode mode)
        {
            if (DrawEskinButton(area, title, marketMode == mode))
                SetMarketMode(mode);
        }

        private void DrawMarketCategories()
        {
            var groups = marketCategories;
            const int height = MarketCategoryHeight;
            int expandedCount = groups.FirstOrDefault(group => group.Key == marketGroup).Value?.Length ?? 0;
            var bounds = new Rect(47, 199, 215, MarketCategoryViewportHeight);
            marketCategoriesScroll = GUI.BeginScrollView(bounds, marketCategoriesScroll,
                new Rect(0, 0, 197, Mathf.Max(bounds.height, (1 + groups.Length + expandedCount) * height)));
            if (DrawMarketCategoryButton(new Rect(0, 0, 197, height - 2), "Все категории", marketGroup == null))
                SelectMarketCategory(null, null);
            int y = height;
            foreach (var group in groups)
            {
                bool expanded = marketGroup == group.Key;
                if (DrawMarketCategoryButton(new Rect(0, y, 197, height - 2),
                        (expanded ? "▾ " : "› ") + group.Key, expanded))
                    SelectMarketCategory(expanded ? null : group.Key, null);
                y += height;
                if (!expanded)
                    continue;

                foreach (string subgroup in group.Value)
                {
                    if (DrawMarketCategoryButton(new Rect(12, y, 185, height - 2), subgroup, marketSubgroup == subgroup))
                        SelectMarketCategory(group.Key, marketSubgroup == subgroup ? null : subgroup);
                    y += height;
                }
            }
            GUI.EndScrollView();
        }

        private bool DrawMarketCategoryButton(Rect area, string title, bool selected)
        {
            bool highlighted = selected || area.Contains(Event.current.mousePosition);
            DrawEskinFrame(area, highlighted ? EskinSelected : EskinTileBlue, highlighted ? EskinBlue : EskinEdge);
            return GUI.Button(area, title, marketCategoryStyle);
        }

        private void SelectMarketCategory(string group, string subgroup)
        {
            marketProductionItem = null;
            marketGroup = group;
            marketSubgroup = subgroup;
            CloseMarketKeyboard();
            RebuildMarketRows();

            int groupIndex = Array.FindIndex(marketCategories, category => category.Key == group);
            if (groupIndex < 0)
            {
                marketCategoriesScroll = Vector2.zero;
                return;
            }

            string[] children = marketCategories[groupIndex].Value;
            int row = groupIndex + 1;
            int visibleRows = 1;
            if (subgroup != null)
                row += Array.IndexOf(children, subgroup) + 1;
            else if (children.Length > 0)
                visibleRows = 2;

            float top = row * MarketCategoryHeight;
            float bottom = top + visibleRows * MarketCategoryHeight;
            marketCategoriesScroll.y = Mathf.Clamp(marketCategoriesScroll.y,
                Mathf.Max(0, bottom - MarketCategoryViewportHeight), top);

        }

        private void DrawMarketRows()
        {
            var bounds = new Rect(271, 199, 388, 164);
            if (marketRows.Length == 0)
            {
                GUI.Label(bounds, marketMode switch
                {
                    MarketMode.Sell => "На складе нет доступных товаров в этой категории.",
                    MarketMode.Orders => "У вас нет активных ордеров в этой категории.",
                    _ => "В этой категории пока нет товаров."
                }, eskinDim);
                return;
            }

            const int rowHeight = 42;
            marketRowsScroll = GUI.BeginScrollView(bounds, marketRowsScroll,
                new Rect(0, 0, 371, Mathf.Max(bounds.height, marketRows.Length * rowHeight)));
            int from = Mathf.Max(0, Mathf.FloorToInt(marketRowsScroll.y / rowHeight));
            int to = Mathf.Min(marketRows.Length, from + 6);
            for (int i = from; i < to; i++)
            {
                var row = marketRows[i];
                var rect = new Rect(0, i * rowHeight, 371, rowHeight - 3);
                if (DrawEskinButton(rect, "", marketSelection == row))
                {
                    marketSelection = row;
                    marketQuantity = (marketProductionItem == null ? 1 : productionPurchaseQuantity).ToString(CultureInfo.InvariantCulture);
                    marketPrice = "";
                    CloseMarketKeyboard();
                }
                GUI.Label(new Rect(9, rect.y + 1, 352, 19), MarketName(row.Item), marketRowText);
                GUI.Label(new Rect(9, rect.y + 20, 352, 17), MarketSummary(row), eskinDim);
            }
            GUI.EndScrollView();
        }

        private void DrawMarketDetails()
        {
            DrawEskinFrame(new Rect(667, 199, 286, 164), EskinTileBlue, EskinEdge);
            var row = marketSelection;
            if (row == null)
            {
                GUI.Label(new Rect(678, 208, 264, 52), "Выберите товар или лот.", eskinDim);
                return;
            }

            GUI.Label(new Rect(678, 205, 264, 44), MarketName(row.Item), marketDetailTitle);
            string summary = row.Holding is { } stock
                ? $"Доступно: {MarketQuantity(row.Item, stock.quantity)}" : MarketSummary(row);
            GUI.Label(new Rect(678, 245, 264, 21), summary, eskinDim);
            bool ready = !marketLoading && !marketSending && pendingMarketAction == null;
            if (row.Holding is { } holding)
            {
                GUI.Label(new Rect(678, 268, 117, 20), "Цена лота, кр.", eskinDim);
                DrawMarketNumber(new Rect(678, 286, 117, 26), false);
                if (row.Item.kind != "blueprints")
                {
                    GUI.Label(new Rect(804, 268, 137, 20), "Количество", eskinDim);
                    DrawMarketNumber(new Rect(804, 286, 137, 26), true);
                }
                bool hasPrice = long.TryParse(marketPrice, NumberStyles.None, CultureInfo.InvariantCulture, out long price)
                    && price > 0;
                int quantity = 1;
                bool hasQuantity = row.Item.kind == "blueprints"
                    || (int.TryParse(marketQuantity, NumberStyles.None, CultureInfo.InvariantCulture, out quantity)
                    && quantity > 0 && quantity <= holding.quantity);
                if (MarketActionButton("Выставить лот", ready && hasPrice && hasQuantity))
                    ListMarketSelection(row, holding, price, quantity);
            }
            else if (row.Offer is { } offer)
            {
                if (offer.source == "NPC_BLUEPRINT" && offer.canBuy && marketMode == MarketMode.Buy)
                {
                    DrawNpcPurchase(offer, ready);
                    return;
                }
                if (offer.source == "PLAYER_GOODS" && offer.canBuy && marketMode == MarketMode.Buy
                    && marketSnapshot.goodsCartSupported)
                {
                    DrawGoodsPurchase(offer, ready);
                    return;
                }
                string location = MarketLocation(offer.locationId);
                if (location != null || row.Item.note != null)
                    GUI.Label(new Rect(678, 267, 264, 24), location ?? row.Item.note, eskinDim);
                if (DateTimeOffset.TryParse(offer.expiresAt, CultureInfo.InvariantCulture,
                        DateTimeStyles.None, out DateTimeOffset expires))
                    GUI.Label(new Rect(678, 291, 264, 22), $"До {expires.ToLocalTime():dd.MM HH:mm}", eskinDim);
                if (marketMode == MarketMode.Orders)
                {
                    if (MarketActionButton("Снять с продажи", ready && offer.canCancel))
                        ActOnMarketOffer(offer, true);
                }
                else if (offer.canBuy)
                {
                    bool affordable = marketSnapshot.credits >= offer.priceCredits;
                    if (MarketActionButton(affordable ? $"Купить за {offer.priceCredits:N0} кр." : "Недостаточно кредитов",
                        ready && affordable))
                        ActOnMarketOffer(offer, false);
                }
                else
                    GUI.Label(new Rect(678, 318, 264, 26), "Лот вашего аккаунта", eskinDim);
            }
        }

        private static ArrivalServer.GoodsPurchaseLine QuoteGoods(ArrivalServer.MarketOffer offer, int quantity)
        {
            if (quantity <= 0 || quantity > offer.quantity)
                return null;
            long price = (long)Math.Ceiling((decimal)offer.priceCredits * quantity / offer.quantity);
            if (price <= 0 || quantity < offer.quantity && price >= offer.priceCredits)
                return null;
            return new ArrivalServer.GoodsPurchaseLine { offerId = offer.id, quantity = quantity, priceCredits = price };
        }

        private void DrawGoodsPurchase(ArrivalServer.MarketOffer offer, bool ready)
        {
            GUI.Label(new Rect(678, 268, 117, 19), "Количество", eskinDim);
            DrawMarketNumber(new Rect(678, 287, 117, 26), true);
            GUI.Label(new Rect(803, 267, 140, 50), MarketLocation(offer.locationId) ?? offer.locationId, eskinDim);
            var line = int.TryParse(marketQuantity, NumberStyles.None, CultureInfo.InvariantCulture, out int quantity)
                ? QuoteGoods(offer, quantity) : null;
            string label = line == null ? $"Проверьте количество (до {offer.quantity:N0})"
                : line.priceCredits > marketSnapshot.credits ? $"Нужно {line.priceCredits:N0} кр."
                : $"Купить за {line.priceCredits:N0} кр.";
            if (MarketActionButton(label, ready && line != null && line.priceCredits <= marketSnapshot.credits))
            {
                CloseMarketKeyboard();
                QueueMarketAction(GoodsCartRoute, new ArrivalServer.MarketRequest { lines = new[] { line } });
            }
        }

        private void DrawNpcPurchase(ArrivalServer.MarketOffer offer, bool ready)
        {
            long maximum = offer.priceCredits > 0
                ? Math.Min(offer.quantity, marketSnapshot.credits / offer.priceCredits) : offer.quantity;
            GUI.Label(new Rect(678, 268, 120, 19), "Количество", eskinDim);
            DrawMarketNumber(new Rect(678, 287, 117, 26), true);
            GUI.Label(new Rect(803, 287, 138, 26), $"Можно купить: {maximum:N0}", eskinDim);

            bool valid = int.TryParse(marketQuantity, NumberStyles.None, CultureInfo.InvariantCulture, out int quantity)
                && quantity > 0 && quantity <= maximum;
            string label = valid ? $"Купить за {offer.priceCredits * quantity:N0} кр."
                : maximum == 0 ? "Недостаточно кредитов" : $"Укажите от 1 до {maximum:N0} шт.";
            if (!MarketActionButton(label, ready && valid))
                return;

            CloseMarketKeyboard();
            var requests = Enumerable.Range(0, quantity)
                .Select(_ => new ArrivalServer.MarketRequest { offerId = offer.id }).ToArray();
            QueueMarketAction("ship-production/offers/purchase", requests[0], requests.Skip(1).ToArray());
        }

        private bool MarketActionButton(string text, bool enabled)
        {
            var area = new Rect(678, 320, 263, 32);
            if (enabled)
                return DrawEskinButton(area, text);

            GUI.Label(area, text, eskinDim);
            return false;
        }

        private void DrawMarketNumber(Rect area, bool quantity)
        {
            string value = quantity ? marketQuantity : marketPrice;
            string prompt = quantity ? "Количество" : "Цена лота";
            if (TouchScreenKeyboard.isSupported)
            {
                if (DrawEskinButton(area, string.IsNullOrEmpty(value) ? "—" : value))
                {
                    CloseMarketKeyboard();
                    marketEditingQuantity = quantity;
                    marketKeyboard = TouchScreenKeyboard.Open(value, TouchScreenKeyboardType.NumberPad,
                        false, false, false, false, prompt, quantity ? 10 : 19);
                }
                return;
            }

            GUI.SetNextControlName(quantity ? "MarketQuantity" : "MarketPrice");
            string edited = GUI.TextField(area, value, quantity ? 10 : 19, eskinField);
            if (quantity)
                marketQuantity = edited;
            else
                marketPrice = edited;
        }

        private void TickMarketKeyboard()
        {
            if (marketKeyboard == null)
                return;
            if (marketKeyboard.status == TouchScreenKeyboard.Status.Visible)
                return;
            if (marketKeyboard.status == TouchScreenKeyboard.Status.Done)
            {
                if (marketEditingQuantity)
                    marketQuantity = marketKeyboard.text;
                else
                    marketPrice = marketKeyboard.text;
            }
            marketKeyboard = null;
        }

        private void CloseMarketKeyboard()
        {
            if (marketKeyboard != null)
                marketKeyboard.active = false;
            marketKeyboard = null;
        }

        private static string MarketName(ArrivalServer.MarketItem item) =>
            string.IsNullOrEmpty(item.version) ? item.name : $"{item.name} · v{item.version}";

        private static string MarketUnit(ArrivalServer.MarketItem item) =>
            string.IsNullOrEmpty(item.unit) || item.unit == "EA" ? "шт." : item.unit;

        private static string MarketQuantity(ArrivalServer.MarketItem item, int quantity) =>
            $"{quantity:N0} {MarketUnit(item)}";

        private static string MarketSummary(MarketRow row)
        {
            if (row.Holding is { } owned)
            {
                string location = MarketLocation(owned.locationId);
                return location == null ? MarketQuantity(row.Item, owned.quantity)
                    : $"{MarketQuantity(row.Item, owned.quantity)} · {location}";
            }
            if (row.Offer is not { } offer)
                return "Нет предложений";
            bool npc = offer.source == "NPC_BLUEPRINT";
            string source = npc ? "NPC" : "Игрок";
            decimal unitPrice = offer.source == "PLAYER_GOODS" && offer.quantity > 0
                ? (decimal)offer.priceCredits / offer.quantity : offer.priceCredits;
            decimal rounded = Math.Round(unitPrice, 2, MidpointRounding.AwayFromZero);
            string price = unitPrice > 0 && rounded == 0 ? $"<{0.01m:0.##}"
                : (rounded != unitPrice ? "≈" : "") + rounded.ToString("#,0.##");
            return $"{price} кр./{MarketUnit(row.Item)} · {(npc ? "В наличии " : "")}{MarketQuantity(row.Item, offer.quantity)} · {source}";
        }

        private static string MarketLocation(string id) => id switch
        {
            null or "" => null,
            "MERIDIAN_CARGO_TERMINAL" => "Меридиан · грузовой терминал",
            "NEW_EDEN_WORKSHOP_WAREHOUSE" => "Новая Эдем · склад мастерской",
            "NEW_EDEN_MAIN_SPACEPORT" => "Новая Эдем · космопорт",
            _ => id
        };

        private void ListMarketSelection(MarketRow row, ArrivalServer.MarketHolding holding, long price, int quantity)
        {
            var request = new ArrivalServer.MarketRequest { priceCredits = price };
            if (row.Item.kind == "blueprints")
            {
                request.blueprintInstanceId = holding.id;
                if (!DateTimeOffset.TryParse(marketSnapshot.serverTime, CultureInfo.InvariantCulture,
                        DateTimeStyles.None, out DateTimeOffset serverTime))
                    return;
                request.expiresAt = serverTime.AddDays(7).ToString("O", CultureInfo.InvariantCulture);
                QueueMarketAction("ship-production/listings", request);
                return;
            }

            request.itemId = holding.itemKey;
            request.locationId = holding.locationId;
            request.quantity = quantity;
            QueueMarketAction("market/goods/listings", request);
        }

        private void ActOnMarketOffer(ArrivalServer.MarketOffer offer, bool cancel)
        {
            string root = offer.source == "PLAYER_GOODS" ? "market/goods/listings" : "ship-production/listings";
            QueueMarketAction($"{root}/{offer.id}/{(cancel ? "cancel" : "purchase")}", new ArrivalServer.MarketRequest());
        }

        private void QueueMarketAction(string route, ArrivalServer.MarketRequest request,
            params ArrivalServer.MarketRequest[] remaining) =>
            QueueMarketAction(route, request, null, remaining);

        private void QueueMarketAction(string route, ArrivalServer.MarketRequest request, Action<string> completion,
            params ArrivalServer.MarketRequest[] remaining)
        {
            if (pendingMarketAction != null || !ArrivalServer.SignedIn || marketCharacter != worldCharacterId)
            {
                completion?.Invoke("Сначала завершите текущую рыночную операцию.");
                return;
            }

            request.requestId = Guid.NewGuid().ToString("D");
            foreach (var next in remaining)
                next.requestId = Guid.NewGuid().ToString("D");
            var action = new ArrivalServer.PendingMarketAction
            {
                route = route, request = request, remainingRequests = remaining
            };
            try { ArrivalServer.SaveMarketAction(worldCharacterId, action); }
            catch (PlayerPrefsException)
            {
                marketMessage = "Не удалось сохранить номер сделки на устройстве.";
                completion?.Invoke(marketMessage);
                return;
            }

            pendingMarketAction = action;
            StartCoroutine(CommitEskinMarket(marketCharacter, action, completion));
        }

        private void SendPendingMarketAction()
        {
            if (marketSending || pendingMarketAction == null || marketCharacter != worldCharacterId
                || !ArrivalServer.SignedIn)
                return;
            StartCoroutine(CommitEskinMarket(marketCharacter, pendingMarketAction));
        }

        private IEnumerator CommitEskinMarket(string character, ArrivalServer.PendingMarketAction action, Action<string> completion = null)
        {
            marketSending = true;
            bool confirmed = false;
            string message = null;
            string outcomeError = "Связь прервалась. Проверьте ту же операцию в Эскине.";
            bool purchases = action.route == "ship-production/offers/purchase";
            while (worldCharacterId == character && ArrivalServer.SignedIn)
            {
                string error = null;
                bool uncertain = true;
                yield return ArrivalServer.PostMarket(character, action.route, action.request, (failure, retry) =>
                {
                    error = failure;
                    uncertain = retry;
                });
                int accepted = action.acceptedCount + (error == null && !uncertain ? 1 : 0);
                bool batch = action.acceptedCount > 0 || action.remainingRequests?.Length > 0;
                if (uncertain)
                {
                    outcomeError = "Результат не подтверждён. Проверьте ту же операцию в Эскине.";
                    string acceptedLabel = purchases ? "Куплено" : "Принято заказов";
                    message = batch ? $"{acceptedLabel}: {accepted}. Проверьте операцию. {error}" : error;
                    break;
                }

                ArrivalServer.PendingMarketAction next = null;
                if (error == null && action.remainingRequests?.Length > 0)
                    next = new ArrivalServer.PendingMarketAction
                    {
                        route = action.route,
                        request = action.remainingRequests[0],
                        remainingRequests = action.remainingRequests.Skip(1).ToArray(),
                        acceptedCount = accepted
                    };
                try { ArrivalServer.SaveMarketAction(character, next); }
                catch (PlayerPrefsException)
                {
                    outcomeError = message = "Не удалось записать подтверждение. Проверьте ту же операцию.";
                    break;
                }

                if (worldCharacterId == character)
                    pendingMarketAction = next;
                if (next != null)
                {
                    action = next;
                    continue;
                }

                confirmed = true;
                outcomeError = error;
                message = batch ? $"{(purchases ? "Куплено" : "Принято заказов")}: {accepted}. {error}".TrimEnd()
                    : error ?? (action.route is "ship-production/orders" or "ship-production/module-orders"
                    ? "Заказ передан производству."
                    : action.route == "ship-production/industry/extract" ? "Руда отправлена на склад мастерской."
                    : action.route == "ship-production/industry/process" ? "Материалы зачислены на склад мастерской."
                    : action.route.StartsWith("ship-production/", StringComparison.Ordinal)
                        && action.route.EndsWith("/cancel", StringComparison.Ordinal) ? "Заказ отменён."
                    : action.route.EndsWith("/purchase", StringComparison.Ordinal)
                    ? "Покупка выполнена." : action.route.EndsWith("/cancel", StringComparison.Ordinal)
                        ? "Лот снят с продажи." : "Лот выставлен.");
                break;
            }
            marketSending = false;
            if (worldCharacterId != character)
                yield break;
            marketMessage = message;
            if (confirmed)
            {
                RefreshEskinMarket();
                if (eskinShipyardOpen)
                {
                    RefreshShipyard();
                    RefreshSelectedHull();
                }
            }
            completion?.Invoke(outcomeError);
        }
    }
}
