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
        private bool eskinShipyardOpen, shipyardLoading, shipyardChecking, shipyardIndustryOpen, shipyardMissingOpen, recipeMissingOpen;
        private string shipyardCharacter, shipyardMessage, eskinProductionTaskId;
        private ArrivalServer.ShipyardSite[] shipyardSites = Array.Empty<ArrivalServer.ShipyardSite>();
        private (string Name, long Needed, long Available)[] productionCartRows;
        private ArrivalServer.GoodsPurchaseLine[] productionCartLines;
        private decimal productionCartTotal;
        private ArrivalServer.ShipyardDesign[] shipyardDesigns = Array.Empty<ArrivalServer.ShipyardDesign>();
        private ArrivalServer.ShipyardDesign[] workshopDesigns = Array.Empty<ArrivalServer.ShipyardDesign>();
        private ArrivalServer.ShipyardIndustry shipyardIndustry;
        private ArrivalServer.ShipyardBlueprint[] shipyardBlueprints = Array.Empty<ArrivalServer.ShipyardBlueprint>();
        private ArrivalServer.ShipyardBlueprint[] shipyardAvailablePlans = Array.Empty<ArrivalServer.ShipyardBlueprint>();
        private ArrivalServer.ShipyardOrder[] shipyardOrders = Array.Empty<ArrivalServer.ShipyardOrder>();
        private ArrivalServer.ShipyardBlueprint shipyardSelected;
        private ArrivalServer.ShipyardPreview shipyardPreview;
        private Vector2 shipyardBlueprintScroll, shipyardInputsScroll, shipyardOrderScroll, shipyardMissingScroll;
        private readonly Stack<(ArrivalServer.ShipyardBlueprint Plan, int Quantity)> supplyParents = new();
        private int shipyardQuantity = 1;
        private float shipyardRefreshAfter;
        private GUIStyle shipyardLine;
        private int shipyardDepositIndex, shipyardRecipeIndex;
        private string extractionQuantity = "20", refineryBatches = "1";
        private bool? shipyardMiningPermit;

        private void OpenEskinShipyard()
        {
            eskinSection = EskinSection.Production;
            eskinShipyardOpen = true;
            eskinProductionTaskId = null;
            productionCartRows = null;
            if (shipyardCharacter != worldCharacterId)
            {
                shipyardCharacter = worldCharacterId;
                shipyardDesigns = Array.Empty<ArrivalServer.ShipyardDesign>();
                workshopDesigns = Array.Empty<ArrivalServer.ShipyardDesign>();
                shipyardIndustry = null;
                shipyardMiningPermit = null;
                shipyardIndustryOpen = false;
                shipyardMissingOpen = recipeMissingOpen = false;
                supplyParents.Clear();
                shipyardBlueprints = Array.Empty<ArrivalServer.ShipyardBlueprint>();
                shipyardAvailablePlans = Array.Empty<ArrivalServer.ShipyardBlueprint>();
                shipyardOrders = Array.Empty<ArrivalServer.ShipyardOrder>();
                shipyardSelected = null;
                shipyardPreview = null;
                shipyardBlueprintScroll = shipyardInputsScroll = shipyardOrderScroll = Vector2.zero;
                shipyardQuantity = 1;
            }
            RefreshEskinMarket();
            RefreshShipyard();
        }

        private void RefreshShipyard()
        {
            if (!shipyardLoading && !EskinOffline && ArrivalServer.SignedIn)
                StartCoroutine(LoadShipyard(worldCharacterId));
        }

        private IEnumerator LoadShipyard(string character)
        {
            shipyardLoading = true;
            string failure = null;
            if (shipyardDesigns.Length == 0)
                yield return ArrivalServer.ReadShipyard<ArrivalServer.ShipyardCatalog>(character, "catalog", (data, error) =>
                {
                    if (shipyardCharacter == character)
                    {
                        shipyardDesigns = data?.blueprints ?? Array.Empty<ArrivalServer.ShipyardDesign>();
                        shipyardSites = data?.sites ?? Array.Empty<ArrivalServer.ShipyardSite>();
                    }
                    failure = error;
                });
            if (workshopDesigns.Length == 0)
                yield return ArrivalServer.ReadShipyard<ArrivalServer.ShipyardCatalog>(character, "module-catalog", (data, error) =>
                {
                    if (shipyardCharacter == character)
                        workshopDesigns = data?.blueprints ?? Array.Empty<ArrivalServer.ShipyardDesign>();
                    failure ??= error;
                });
            if (shipyardIndustryOpen || shipyardIndustry == null)
                yield return ArrivalServer.ReadShipyard<ArrivalServer.ShipyardIndustry>(character, "industry", (data, error) =>
                {
                    if (shipyardCharacter == character)
                        shipyardIndustry = data;
                    failure ??= error;
                });
            if (shipyardIndustryOpen)
                yield return ArrivalServer.Eden(character, null, (state, _) =>
                {
                    if (shipyardCharacter == character)
                        shipyardMiningPermit = state?.permit;
                });
            yield return ArrivalServer.ReadShipyardList<ArrivalServer.ShipyardBlueprint>(character, "blueprints", (data, error) =>
            {
                if (shipyardCharacter == character && data != null)
                {
                    var previous = shipyardSelected;
                    shipyardAvailablePlans = data.Where(item => item.state == "AVAILABLE").ToArray();
                    shipyardBlueprints = shipyardAvailablePlans
                        .GroupBy(item => (item.blueprintId, item.version)).Select(group => group.First()).ToArray();
                    shipyardSelected = previous == null ? null : shipyardBlueprints.FirstOrDefault(item =>
                        item.blueprintId == previous.blueprintId && item.version == previous.version);
                    if (shipyardSelected?.blueprintInstanceId != previous?.blueprintInstanceId)
                    {
                        shipyardPreview = null;
                        shipyardInputsScroll = Vector2.zero;
                        shipyardQuantity = 1;
                    }
                }
                failure ??= error;
            });
            ArrivalServer.ShipyardOrder[] hullOrders = null;
            yield return ArrivalServer.ReadShipyardList<ArrivalServer.ShipyardOrder>(character, "orders", (data, error) =>
            {
                hullOrders = data;
                failure ??= error;
            });
            bool outputArrived = false;
            yield return ArrivalServer.ReadShipyardList<ArrivalServer.ShipyardOrder>(character, "module-orders", (data, error) =>
            {
                if (shipyardCharacter == character)
                {
                    var completed = shipyardOrders.Where(order => order.state is "COMPLETED" or "REGISTERED")
                        .Select(order => (order.orderId, order.buildOrderId)).ToHashSet();
                    shipyardOrders = (hullOrders ?? Array.Empty<ArrivalServer.ShipyardOrder>())
                        .Concat(data ?? Array.Empty<ArrivalServer.ShipyardOrder>()).Reverse()
                        .OrderBy(order => order.state switch
                        {
                            "IN_PROGRESS" => 0,
                            "REQUESTED" or "MATERIALS_RESERVED" or "QUEUED" => 1,
                            _ => 2
                        }).ToArray();
                    outputArrived = shipyardOrders.Any(order => (order.state is "COMPLETED" or "REGISTERED")
                        && !completed.Contains((order.orderId, order.buildOrderId)));
                    campaignKernProduced |= shipyardOrders.Any(order =>
                        order.blueprintId == "BP_INDUSTRIAL_KERN" && order.state == "REGISTERED");
                }
                failure ??= error;
            });
            if (shipyardCharacter == character)
                shipyardMessage = failure;
            shipyardLoading = false;
            shipyardRefreshAfter = Time.unscaledTime + 4f;
            if (eskinOpen && eskinSection == EskinSection.Production && character == worldCharacterId)
            {
                if (outputArrived)
                    RefreshEskinMarket();
                if (outputArrived || shipyardMissingOpen && !recipeMissingOpen && shipyardPreview == null
                    && shipyardSelected != null && WorkshopDesign(shipyardSelected) == null)
                    RefreshSelectedHull();
            }
        }

        private ArrivalServer.ShipyardDesign WorkshopDesign(ArrivalServer.ShipyardBlueprint blueprint) =>
            workshopDesigns.FirstOrDefault(design => design.blueprintId == blueprint.blueprintId
                && design.version == blueprint.version && design.productItemId?.StartsWith("COMP_", StringComparison.Ordinal) == true);

        private string ShipyardSite(ArrivalServer.ShipyardBlueprint blueprint) =>
            shipyardDesigns.FirstOrDefault(design => design.blueprintId == blueprint.blueprintId
                && design.version == blueprint.version)?.siteId;

        private IEnumerator CheckShipyard(string character, ArrivalServer.ShipyardBlueprint blueprint, string site)
        {
            shipyardChecking = true;
            shipyardPreview = null;
            shipyardMessage = null;
            string query = $"preview?blueprintId={Uri.EscapeDataString(blueprint.blueprintInstanceId)}&siteId={Uri.EscapeDataString(site)}";
            yield return ArrivalServer.ReadShipyard<ArrivalServer.ShipyardPreview>(character, query, (data, error) =>
            {
                if (shipyardCharacter != character || shipyardSelected?.blueprintInstanceId != blueprint.blueprintInstanceId)
                    return;
                shipyardPreview = data;
                shipyardMessage = error;
            }, preview: true);
            shipyardChecking = false;
        }

        private void DrawEskinShipyard()
        {
            shipyardLine ??= new GUIStyle(eskinDim) { clipping = TextClipping.Clip, wordWrap = false };
            if (Event.current.type == EventType.Repaint && Time.unscaledTime >= shipyardRefreshAfter)
                RefreshShipyard();
            DrawEskinFrame(new Rect(30, 120, 940, 279), EskinPanelBlue, EskinEdge);
            GUI.Label(new Rect(47, 134, 420, 32), shipyardMissingOpen ? "Недостающие материалы"
                : shipyardIndustryOpen ? "Сырьё и переработка" : "Чертежи и заказы верфи", eskinTitle);
            if (EskinOffline || !ArrivalServer.SignedIn)
            {
                GUI.Label(new Rect(47, 178, 850, 35), "Подключитесь к серверу, чтобы открыть производство.", eskinDim);
                return;
            }
            if (DrawEskinButton(new Rect(472, 134, 199, 30),
                recipeMissingOpen ? "К переработке" : shipyardMissingOpen || shipyardIndustryOpen
                    ? "К чертежам" : "Сырьё и переработка", false, eskinTabStyle))
            {
                shipyardIndustryOpen = recipeMissingOpen || !shipyardMissingOpen && !shipyardIndustryOpen;
                shipyardMissingOpen = recipeMissingOpen = false;
                RefreshShipyard();
            }
            if (DrawEskinButton(new Rect(686, 134, 116, 30), "Обновить"))
            {
                RefreshEskinMarket();
                RefreshShipyard();
                RefreshSelectedHull();
            }
            if (DrawEskinButton(new Rect(815, 134, 139, 30), supplyParents.Count > 0 ? "К основному" : "К имуществу", false, eskinTabStyle))
            {
                if (supplyParents.Count == 0)
                    SelectEskinSection(EskinSection.Assets);
                else
                {
                    var parent = supplyParents.Pop();
                    SelectShipyardPlan(shipyardBlueprints.FirstOrDefault(plan => plan.blueprintId == parent.Plan.blueprintId
                        && plan.version == parent.Plan.version));
                    shipyardQuantity = parent.Quantity;
                    shipyardMissingOpen = true;
                    shipyardIndustryOpen = recipeMissingOpen = false;
                    RefreshEskinMarket();
                }
                return;
            }

            if (shipyardMissingOpen && productionCartRows != null)
                DrawProductionCart();
            else if (shipyardMissingOpen)
                DrawProductionShortages();
            else if (shipyardIndustryOpen)
                DrawShipyardIndustry();
            else
            {
                GUI.Label(new Rect(47, 169, 343, 23), "Доступные чертежи", eskinText);
                GUI.Label(new Rect(485, 169, 462, 23), "Производственные заказы", eskinText);
                DrawShipyardBlueprints();
                DrawShipyardOrders();
            }
            if (pendingMarketAction != null)
            {
                if (!marketSending && DrawEskinButton(new Rect(702, 379, 252, 19), "Проверить операцию", false, eskinTabStyle))
                    SendPendingMarketAction();
            }
            string message = shipyardMessage ?? marketMessage;
            GUI.Label(new Rect(47, 373, 421, 24), message ?? (shipyardLoading ? "Запрашиваем данные верфи…" : ""),
                shipyardLine);
        }

        private void DrawShipyardBlueprints()
        {
            if (shipyardBlueprints.Length == 0)
            {
                GUI.Label(new Rect(47, 195, 407, 26), "Доступных чертежей пока нет.", shipyardLine);
                if (DrawEskinButton(new Rect(47, 229, 248, 32), "За чертежами на рынок"))
                    OpenProductionMarket("blueprints");
                return;
            }
            shipyardBlueprintScroll = GUI.BeginScrollView(new Rect(47, 192, 421, 98), shipyardBlueprintScroll,
                new Rect(0, 0, 400, Math.Max(98, shipyardBlueprints.Length * 32)));
            for (int i = 0; i < shipyardBlueprints.Length; i++)
            {
                var blueprint = shipyardBlueprints[i];
                if (!shipyardChecking && DrawEskinButton(new Rect(0, i * 32, 396, 29),
                    ShipyardName(blueprint.blueprintId, blueprint.version), blueprint == shipyardSelected, eskinTabStyle)
                    && blueprint != shipyardSelected)
                {
                    SelectShipyardPlan(blueprint);
                }
            }
            GUI.EndScrollView();
            if (shipyardSelected == null)
                return;
            if (WorkshopDesign(shipyardSelected) is { } component)
            {
                DrawWorkshopMaterials(component);
                DrawShortageLink();
                return;
            }
            string site = ShipyardSite(shipyardSelected);
            string siteLabel = site switch { "NEW_EDEN" => "Новая Эдем", "MERIDIAN" => "Меридиан", _ => "Верфь недоступна" };
            GUI.Label(new Rect(47, 294, 421, 23), ShipyardPreviewLabel(siteLabel), shipyardLine);
            if (site == null || shipyardChecking || pendingMarketAction != null || marketCharacter != worldCharacterId)
                return;
            if (DrawEskinButton(new Rect(47, 324, 196, 33), "Проверить детали"))
                StartCoroutine(CheckShipyard(worldCharacterId, shipyardSelected, site));
            if (shipyardPreview != null && string.IsNullOrEmpty(shipyardPreview.error)
                && shipyardPreview.shortfalls?.Length == 0 && DrawEskinButton(new Rect(253, 324, 203, 33), "Заказать корпус"))
            {
                QueueMarketAction("ship-production/orders", new ArrivalServer.MarketRequest
                {
                    blueprintInstanceId = shipyardSelected.blueprintInstanceId,
                    siteId = site
                });
                shipyardPreview = null;
            }
            DrawShortageLink();
        }

        private void SelectShipyardPlan(ArrivalServer.ShipyardBlueprint blueprint)
        {
            shipyardSelected = blueprint;
            shipyardPreview = null;
            shipyardInputsScroll = Vector2.zero;
            shipyardQuantity = 1;
            RefreshSelectedHull();
        }

        private void RefreshSelectedHull()
        {
            if (!shipyardChecking && shipyardSelected is { } plan && ShipyardSite(plan) is { } site)
                StartCoroutine(CheckShipyard(worldCharacterId, plan, site));
        }

        private void DrawShortageLink()
        {
            if (DrawEskinButton(new Rect(244, 169, 224, 22), "Недостающие материалы", false, eskinTabStyle))
            {
                shipyardMissingScroll = Vector2.zero;
                productionCartRows = null;
                shipyardMissingOpen = true;
            }
        }

        private void DrawProductionShortages()
        {
            var recipes = shipyardIndustry?.recipes ?? Array.Empty<ArrivalServer.ShipyardRecipe>();
            var recipe = recipeMissingOpen && shipyardRecipeIndex < recipes.Length ? recipes[shipyardRecipeIndex] : null;
            var component = shipyardSelected == null ? null : WorkshopDesign(shipyardSelected);
            if (recipe == null && shipyardSelected == null)
            {
                GUI.Label(new Rect(47, 179, 880, 27), "Выберите доступный чертёж.", eskinDim);
                return;
            }
            bool usesWorkshopStock = recipe != null || component != null;
            string siteId = shipyardSelected == null ? null : ShipyardSite(shipyardSelected);
            string location = usesWorkshopStock ? CargoWorkshop
                : shipyardSites.FirstOrDefault(site => site.siteId == siteId)?.inputLocationId;
            if (usesWorkshopStock ? marketSnapshot == null : shipyardPreview?.shortfalls == null)
            {
                GUI.Label(new Rect(47, 179, 880, 27), shipyardChecking || marketLoading
                    ? "Проверяем склад…" : "Обновите данные, чтобы проверить наличие материалов.", eskinDim);
                return;
            }

            var inputs = recipe?.inputs ?? component?.inputs ?? Array.Empty<ArrivalServer.ShipyardInput>();
            int amount = recipe == null ? shipyardQuantity
                : int.TryParse(refineryBatches, out int batches) && batches > 0 ? batches : 1;
            var shortages = usesWorkshopStock
                ? inputs.Select(input => (Input: input, Required: (long)input.quantity * amount,
                    Available: (decimal)WorkshopStock(input.itemId), Conflict: false))
                    .Where(row => row.Required > row.Available).ToArray()
                : shipyardPreview.shortfalls.Select(row => (Input: row.input, Required: (long)row.input.quantity,
                    Available: (decimal)Math.Max(0, row.available), Conflict: row.definitionConflict)).ToArray();

            string title = recipe != null ? $"{FormatShipyardInputs(recipe.outputs.Take(1))} · Партий: {amount:N0}"
                : $"{ShipyardName(shipyardSelected.blueprintId, shipyardSelected.version)} · {amount:N0} шт.";
            GUI.Label(new Rect(47, 168, 890, 25), title, eskinText);
            if (shortages.Length == 0)
            {
                GUI.Label(new Rect(47, 200, 891, 29), "Все материалы для выбранного количества доступны.", eskinDim);
                return;
            }

            string warehouse = MarketLocation(location) ?? location ?? "Склад верфи";
            GUI.Label(new Rect(47, 192, 500, 21), warehouse, eskinDim);
            GUI.Label(new Rect(409, 192, 390, 21), "Нужно / На складе / Не хватает", eskinDim);
            var deposits = AvailableProductionDeposits();
            const int rowHeight = 46;
            Action supply = null;
            shipyardMissingScroll = GUI.BeginScrollView(new Rect(47, 216, 907, 117), shipyardMissingScroll,
                new Rect(0, 0, 880, Math.Max(117, shortages.Length * rowHeight)));
            for (int i = 0; i < shortages.Length; i++)
            {
                var row = shortages[i];
                var input = row.Input;
                int y = i * rowHeight;
                decimal missing = Math.Max(0, row.Required - row.Available);
                string unit = input.unit == "EA" ? "шт." : input.unit;
                GUI.Label(new Rect(4, y, 356, 23), ShipyardItemName(input.itemId), shipyardLine);
                long elsewhere = location == null ? 0 : (marketSnapshot?.holdings ?? Array.Empty<ArrivalServer.MarketHolding>())
                    .Where(stock => stock.itemKey == input.itemId && stock.locationId != location)
                    .Sum(stock => (long)stock.quantity);
                if (elsewhere > 0)
                    GUI.Label(new Rect(4, y + 22, 353, 22), $"На других складах: {elsewhere:N0} {unit}", shipyardLine);
                GUI.Label(new Rect(362, y, 196, 27), row.Conflict ? "Проверьте тип запаса"
                    : $"{row.Required:N0} / {row.Available:N0} / {missing:N0} {unit}", shipyardLine);
                if (row.Conflict)
                    continue;
                if (DrawEskinButton(new Rect(557, y, 89, 28), "Рынок", false, eskinTabStyle))
                    supply = () => OpenProductionMarket("materials", input.itemId, PurchaseQuantity(missing), location);
                var design = workshopDesigns.FirstOrDefault(entry => entry.productItemId == input.itemId);
                int recipeIndex = Array.FindIndex(recipes, entry => entry.outputs.Any(output => output.itemId == input.itemId));
                bool ore = Array.Exists(deposits, entry => entry.deposit.oreItemId == input.itemId);
                string action = design != null ? "Изготовить" : recipeIndex >= 0 ? "Переработать" : ore ? "Добыть" : null;
                if (action != null && DrawEskinButton(new Rect(653, y, 161, 28), action, false, eskinTabStyle))
                    supply = () => OpenProductionSupply(input.itemId, missing, design, recipes, recipeIndex);
            }
            GUI.EndScrollView();
            supply?.Invoke();
            if (location != null && marketSnapshot?.goodsCartSupported == true && !marketLoading
                && pendingMarketAction == null
                && DrawEskinButton(new Rect(47, 337, 276, 30), "Рассчитать покупку всех материалов"))
                PrepareProductionCart(shortages.Select(row => (row.Input.itemId,
                    PurchaseQuantity(row.Required - row.Available), row.Conflict)), location);
            else if (marketSnapshot != null && !marketSnapshot.goodsCartSupported)
                GUI.Label(new Rect(47, 337, 900, 28), "Для общей корзины требуется обновление сервера.", eskinDim);
        }

        private static int PurchaseQuantity(decimal missing) =>
            (int)Math.Min(int.MaxValue, Math.Max(1, Math.Ceiling(missing)));

        private void PrepareProductionCart(IEnumerable<(string ItemId, int Needed, bool Conflict)> shortages,
            string location)
        {
            (productionCartRows, productionCartLines, productionCartTotal) = QuoteProductionCart(marketSnapshot, shortages, location);
            shipyardMissingScroll = Vector2.zero;
        }

        private static ((string Name, long Needed, long Available)[] Rows, ArrivalServer.GoodsPurchaseLine[] Lines, decimal Total)
            QuoteProductionCart(ArrivalServer.MarketSnapshot market, IEnumerable<(string ItemId, int Needed, bool Conflict)> shortages,
                string location)
        {
            var rows = new List<(string, long, long)>();
            var lines = new List<ArrivalServer.GoodsPurchaseLine>();
            var names = (market.items ?? Array.Empty<ArrivalServer.MarketItem>()).ToLookup(item => item.key);
            var offers = (market.offers ?? Array.Empty<ArrivalServer.MarketOffer>())
                .Where(offer => offer.source == "PLAYER_GOODS" && offer.canBuy
                    && offer.locationId == location && offer.quantity > 0)
                .OrderBy(offer => (decimal)offer.priceCredits / offer.quantity).ToLookup(offer => offer.itemKey);
            foreach (var group in shortages.GroupBy(row => row.ItemId))
            {
                long needed = group.Sum(row => (long)row.Needed);
                long remaining = needed;
                if (!group.Any(row => row.Conflict))
                {
                    foreach (var offer in offers[group.Key])
                    {
                        var line = QuoteGoods(offer, (int)Math.Min(remaining, offer.quantity));
                        if (line == null)
                            continue;
                        lines.Add(line);
                        remaining -= line.quantity;
                        if (remaining == 0)
                            break;
                    }
                }
                rows.Add((names[group.Key].FirstOrDefault()?.name ?? group.Key, needed, needed - remaining));
            }
            return (rows.ToArray(), lines.ToArray(), lines.Sum(line => (decimal)line.priceCredits));
        }

        private void DrawProductionCart()
        {
            GUI.Label(new Rect(47, 166, 900, 27), "Корзина · покупка на складе производства", eskinText);
            shipyardMissingScroll = GUI.BeginScrollView(new Rect(47, 195, 900, 128), shipyardMissingScroll,
                new Rect(0, 0, 874, Math.Max(128, productionCartRows.Length * 30)));
            for (int i = 0; i < productionCartRows.Length; ++i)
            {
                var row = productionCartRows[i];
                GUI.Label(new Rect(4, i * 30, 470, 27), row.Name, shipyardLine);
                GUI.Label(new Rect(481, i * 30, 386, 27),
                    $"В корзине {row.Available:N0} из {row.Needed:N0} · не хватает {row.Needed - row.Available:N0}", shipyardLine);
            }
            GUI.EndScrollView();
            bool complete = productionCartRows.All(row => row.Needed == row.Available);
            bool affordable = marketSnapshot != null && productionCartTotal <= marketSnapshot.credits;
            bool validSize = productionCartLines.Length <= 100;
            string total = $"Итого {productionCartTotal:N0} кр.";
            string label = !complete ? $"{total} · недоступные позиции указаны выше"
                : !validSize ? $"{total} · больше 100 лотов"
                : !affordable ? $"{total} · недостаточно кредитов" : total;
            GUI.Label(new Rect(47, 324, 900, 24), label, eskinDim);
            if (DrawEskinButton(new Rect(47, 349, 180, 28), "К списку материалов"))
            {
                productionCartRows = null;
                shipyardMissingScroll = Vector2.zero;
            }
            if (complete && affordable && validSize && !marketLoading && pendingMarketAction == null
                && DrawEskinButton(new Rect(648, 349, 300, 28), "Подтвердить покупку"))
            {
                QueueMarketAction(GoodsCartRoute, new ArrivalServer.MarketRequest { lines = productionCartLines });
                productionCartRows = null;
            }
        }

        private void OpenProductionSupply(string itemId, decimal missing, ArrivalServer.ShipyardDesign design,
            ArrivalServer.ShipyardRecipe[] recipes, int recipeIndex)
        {
            if (design != null)
            {
                var plans = shipyardAvailablePlans.Where(plan => plan.blueprintId == design.blueprintId && plan.version == design.version).ToArray();
                if (plans.Length == 0)
                {
                    OpenProductionMarket("blueprints", $"{design.blueprintId}@{design.version}", PurchaseQuantity(missing));
                    return;
                }
                if (shipyardSelected != null)
                    supplyParents.Push((shipyardSelected, shipyardQuantity));
                SelectShipyardPlan(shipyardBlueprints.First(plan => plan.blueprintId == design.blueprintId && plan.version == design.version));
                shipyardQuantity = (int)Math.Min(plans.Length, Math.Max(1, Math.Ceiling(missing)));
                shipyardMissingOpen = recipeMissingOpen = false;
                return;
            }

            shipyardMissingOpen = recipeMissingOpen = false;
            shipyardIndustryOpen = true;
            if (recipeIndex >= 0)
            {
                shipyardRecipeIndex = recipeIndex;
                int output = recipes[recipeIndex].outputs.First(entry => entry.itemId == itemId).quantity;
                refineryBatches = Math.Min(999999, Math.Ceiling(missing / Math.Max(1, output))).ToString(CultureInfo.InvariantCulture);
            }
            else
            {
                int index = Array.FindIndex(AvailableProductionDeposits(), entry => entry.deposit.oreItemId == itemId);
                if (index >= 0)
                    shipyardDepositIndex = index;
                extractionQuantity = Math.Min(999999, Math.Ceiling(missing)).ToString(CultureInfo.InvariantCulture);
            }
        }

        private int WorkshopStock(string itemId) =>
            (int)Math.Min(int.MaxValue, marketSnapshot?.holdings?
                .Where(item => item.locationId == CargoWorkshop && item.itemKey == itemId)
                .Sum(item => (long)item.quantity) ?? 0);

        private void DrawWorkshopMaterials(ArrivalServer.ShipyardDesign component)
        {
            var inputs = component.inputs ?? Array.Empty<ArrivalServer.ShipyardInput>();
            GUI.Label(new Rect(51, 293, 400, 18), "Материалы · нужно / доступно на складе", eskinDim);
            shipyardInputsScroll = GUI.BeginScrollView(new Rect(47, 313, 421, 59), shipyardInputsScroll,
                new Rect(0, 0, 400, Math.Max(59, inputs.Length * 20)));
            for (int i = 0; i < inputs.Length; ++i)
            {
                var input = inputs[i];
                string available = marketSnapshot == null ? "—" : WorkshopStock(input.itemId).ToString("N0");
                string unit = input.unit == "EA" ? "шт." : input.unit;
                GUI.Label(new Rect(4, i * 20, 267, 20), ShipyardItemName(input.itemId), shipyardLine);
                GUI.Label(new Rect(273, i * 20, 123, 20), $"{(long)input.quantity * shipyardQuantity:N0} / {available} {unit}", shipyardLine);
            }
            GUI.EndScrollView();
        }

        private void DrawWorkshopActions(ArrivalServer.ShipyardDesign component)
        {
            var plans = shipyardAvailablePlans.Where(plan => plan.blueprintId == component.blueprintId
                && plan.version == component.version).ToArray();
            int maximum = marketSnapshot == null ? 0 : plans.Length;
            foreach (var input in component.inputs ?? Array.Empty<ArrivalServer.ShipyardInput>())
            {
                if (input.quantity > 0)
                    maximum = Math.Min(maximum, WorkshopStock(input.itemId) / input.quantity);
            }

            shipyardQuantity = Mathf.Clamp(shipyardQuantity, 1, Math.Max(1, plans.Length));
            GUI.Label(new Rect(47, 411, 470, 35), marketSnapshot == null ? "Загружаем остатки мастерской…"
                : $"Чертежей: {plans.Length:N0} · Можно изготовить: {maximum:N0} шт.", eskinDim);
            GUI.Label(new Rect(521, 411, 84, 35), "Количество", eskinDim);
            if (DrawEskinButton(new Rect(608, 411, 30, 35), "−") && shipyardQuantity > 1)
                --shipyardQuantity;
            GUI.Label(new Rect(638, 411, 37, 35), shipyardQuantity.ToString("N0"), eskinCentered);
            if (DrawEskinButton(new Rect(675, 411, 30, 35), "+") && shipyardQuantity < plans.Length)
                ++shipyardQuantity;

            var button = new Rect(714, 411, 116, 35);
            if (shipyardQuantity > maximum || pendingMarketAction != null || marketCharacter != worldCharacterId || marketLoading)
                GUI.Label(button, "Изготовить", eskinDim);
            else if (DrawEskinButton(button, "Изготовить", true, eskinTabStyle))
            {
                var requests = plans.Take(shipyardQuantity).Select(plan => new ArrivalServer.MarketRequest
                {
                    blueprintInstanceId = plan.blueprintInstanceId,
                    siteId = "NEW_EDEN",
                    eskinKernTaskId = supplyParents.Count == 1 ? eskinProductionTaskId : null
                }).ToArray();
                QueueMarketAction("ship-production/module-orders", requests[0], requests.Skip(1).ToArray());
            }
        }

        private void DrawShipyardOrders()
        {
            if (shipyardOrders.Length == 0)
                GUI.Label(new Rect(485, 195, 447, 26), "Заказов пока нет.", shipyardLine);
            const int rowHeight = 62;
            const int viewportHeight = rowHeight * 3;
            var now = DateTimeOffset.UtcNow;
            shipyardOrderScroll = GUI.BeginScrollView(new Rect(485, 192, 469, viewportHeight), shipyardOrderScroll,
                new Rect(0, 0, 448, Math.Max(viewportHeight, shipyardOrders.Length * rowHeight)));
            for (int i = 0; i < shipyardOrders.Length; i++)
            {
                var order = shipyardOrders[i];
                int y = i * rowHeight;
                GUI.Label(new Rect(0, y, 440, 23), ShipyardName(order.blueprintId, order.version), eskinText);
                bool queued = order.state is "REQUESTED" or "MATERIALS_RESERVED" or "QUEUED";
                bool complete = order.state is "COMPLETED" or "REGISTERED" or "OUTPUT_PENDING" or "COMPLETED_UNREGISTERED";
                string duration = ProductionTime(order, now);
                string status = order.state switch
                {
                    "REQUESTED" or "MATERIALS_RESERVED" or "QUEUED" => duration == null
                        ? "В очереди" : $"В очереди · ≈ {duration} после старта",
                    "IN_PROGRESS" => duration == null ? "В работе" : $"В работе · осталось ≈ {duration}",
                    "COMPLETED" => "Готово · результат на складе",
                    "OUTPUT_PENDING" or "COMPLETED_UNREGISTERED" => "Изготовлено · выдача результата",
                    "REGISTERED" => "Передан в реестр · " + ShortAgentId(order.shipId),
                    "FAILED" => "Заказ не выполнен",
                    "CANCELLED" => "Отменён",
                    "BLOCKED" => "Работы приостановлены",
                    _ => order.state
                };
                GUI.Label(new Rect(0, y + 23, 316, 24), status, shipyardLine);
                if (order.workTicks > 0 && (queued || complete || order.state is "IN_PROGRESS" or "BLOCKED"))
                {
                    float progress = complete ? 1f : Mathf.Clamp01((float)order.completedTicks / order.workTicks);
                    FillPanel(new Rect(0, y + 49, 314, 5), EskinEdge);
                    if (progress > 0)
                        FillPanel(new Rect(0, y + 49, 314 * progress, 5), EskinBlue);
                }
                if (pendingMarketAction == null && marketCharacter == worldCharacterId && string.IsNullOrEmpty(order.startedAt)
                    && order.state is "REQUESTED" or "MATERIALS_RESERVED" or "QUEUED" or "BLOCKED"
                    && DrawEskinButton(new Rect(331, y + 24, 112, 25), "Отменить"))
                    QueueMarketAction(string.IsNullOrEmpty(order.orderId) ? $"ship-production/orders/{order.buildOrderId}/cancel"
                        : $"ship-production/module-orders/{order.orderId}/cancel", new ArrivalServer.MarketRequest());
            }
            GUI.EndScrollView();
        }

        private static string ProductionTime(ArrivalServer.ShipyardOrder order, DateTimeOffset now)
        {
            int remaining = Math.Max(0, order.workTicks - order.completedTicks);
            if (order.tickSeconds <= 0 || remaining == 0)
                return null;
            double seconds = (double)remaining * order.tickSeconds;
            if (order.state == "IN_PROGRESS" && DateTimeOffset.TryParse(order.nextWorkAt, CultureInfo.InvariantCulture,
                DateTimeStyles.None, out DateTimeOffset next))
                seconds = (remaining - 1d) * order.tickSeconds + Math.Max(0, (next - now).TotalSeconds);
            var duration = TimeSpan.FromSeconds(Math.Ceiling(seconds));
            return duration.TotalHours >= 1 ? $"{(int)duration.TotalHours}:{duration.Minutes:00}:{duration.Seconds:00}"
                : $"{duration.Minutes}:{duration.Seconds:00}";
        }

        private string FormatShipyardInputs(IEnumerable<ArrivalServer.ShipyardInput> inputs) =>
            string.Join(" · ", (inputs ?? Array.Empty<ArrivalServer.ShipyardInput>())
                .Select(input => $"{ShipyardItemName(input.itemId)} {input.quantity} {input.unit}"));

        private string ShipyardItemName(string id) =>
            marketSnapshot?.items?.FirstOrDefault(item => item.key == id)?.name ?? id;

        private ArrivalServer.ShipyardDepositView[] AvailableProductionDeposits() =>
            (shipyardIndustry?.deposits ?? Array.Empty<ArrivalServer.ShipyardDepositView>())
                .Where(entry => entry.accessible && entry.deposit.remainingPu > 0).ToArray();

        private void DrawShipyardIndustry()
        {
            if (shipyardIndustry == null)
                return;
            LoadKernCities();
            var deposits = AvailableProductionDeposits();
            var recipes = shipyardIndustry.recipes ?? Array.Empty<ArrivalServer.ShipyardRecipe>();
            bool ready = pendingMarketAction == null && marketCharacter == worldCharacterId;
            GUI.Label(new Rect(47, 178, 410, 25), "Добыча по разрешению земельного бюро", eskinText);
            GUI.Label(new Rect(485, 178, 440, 25), "Переработка на складе мастерской", eskinText);
            if (deposits.Length == 0)
                GUI.Label(new Rect(47, 215, 415, 28), "Нет доступных месторождений", shipyardLine);
            else
            {
                shipyardDepositIndex %= deposits.Length;
                var deposit = deposits[shipyardDepositIndex].deposit;
                if (DrawEskinButton(new Rect(47, 212, 407, 34),
                    $"{ShipyardItemName(deposit.oreItemId)} · {deposit.remainingPu} PU  ›"))
                    shipyardDepositIndex = (shipyardDepositIndex + 1) % deposits.Length;
                GUI.Label(new Rect(47, 251, 407, 26), KernPlace(deposit.regionId), shipyardLine);
                extractionQuantity = GUI.TextField(new Rect(47, 282, 89, 32), extractionQuantity, 6);
                if (ready && shipyardMiningPermit == true && int.TryParse(extractionQuantity, out int pu)
                    && pu > 0 && pu <= deposit.remainingPu &&
                    DrawEskinButton(new Rect(148, 282, 306, 32), "Добыть самостоятельно"))
                    QueueMarketAction("ship-production/industry/extract", new ArrivalServer.MarketRequest
                    {
                        depositId = deposit.depositId,
                        quantityPu = pu
                    });
                else if (shipyardMiningPermit == false && CanRouteToLandOffice
                    && DrawEskinButton(new Rect(148, 282, 306, 32), "За разрешением в бюро", false, eskinTabStyle))
                    RouteToLandOffice();
                else if (shipyardMiningPermit != true)
                    GUI.Label(new Rect(148, 282, 306, 32), shipyardMiningPermit == null
                        ? "Проверяем разрешение…" : "Разрешение выдаёт земельное бюро.", eskinDim);
                if (DrawEskinButton(new Rect(47, 322, 407, 31), "Нанять бригаду Романа"))
                {
                    agentDepositId = deposit.depositId;
                    agentQuantity = extractionQuantity;
                    SelectEskinSection(EskinSection.Contracts);
                    OpenEskinAgents();
                    agentMining = true;
                }
            }

            if (recipes.Length == 0)
                return;
            shipyardRecipeIndex %= recipes.Length;
            var recipe = recipes[shipyardRecipeIndex];
            if (DrawEskinButton(new Rect(485, 212, 449, 34), FormatShipyardInputs(recipe.outputs.Take(1)) + "  ›", false, eskinTabStyle))
                shipyardRecipeIndex = (shipyardRecipeIndex + 1) % recipes.Length;
            if (recipe.outputs.Length > 1)
                GUI.Label(new Rect(485, 246, 449, 17), "Также на выходе · " + FormatShipyardInputs(recipe.outputs.Skip(1)), shipyardLine);
            GUI.Label(new Rect(485, 263, 449, 18), FormatShipyardInputs(recipe.inputs), shipyardLine);
            refineryBatches = GUI.TextField(new Rect(485, 282, 89, 32), refineryBatches, 6);
            bool validBatches = int.TryParse(refineryBatches, out int batches) && batches > 0;
            bool supplied = validBatches && marketSnapshot != null && recipe.inputs.All(input =>
                WorkshopStock(input.itemId) >= (long)input.quantity * batches);
            var refineArea = new Rect(585, 282, 349, 32);
            if (supplied && ready && DrawEskinButton(refineArea, "Переработать"))
                QueueMarketAction("ship-production/industry/process", new ArrivalServer.MarketRequest
                {
                    recipeId = recipe.id,
                    version = recipe.version,
                    batches = batches
                });
            else if (!supplied)
                GUI.Label(refineArea, validBatches ? "Проверьте наличие сырья" : "Введите число партий", eskinDim);
            if (DrawEskinButton(new Rect(485, 322, 449, 31), "Недостающие материалы для переработки"))
            {
                shipyardMissingScroll = Vector2.zero;
                shipyardMissingOpen = recipeMissingOpen = true;
            }
        }

        private string ShipyardName(string id, string version) =>
            marketSnapshot?.items?.FirstOrDefault(item => item.key == $"{id}@{version}")?.name
            ?? (id == "BP_INDUSTRIAL_KERN" ? "«Керн»" : id);

        private string ShipyardPreviewLabel(string site)
        {
            if (shipyardChecking)
                return site + " · проверяем склад";
            if (shipyardPreview == null)
                return site;
            return shipyardPreview.error switch
            {
                "production-site-unconfigured" => "Верфь недоступна на этом сервере.",
                "production-shift-unavailable" => "Рабочая смена на верфи ещё не началась.",
                null or "" when shipyardPreview.shortfalls?.Length > 0 =>
                    $"Не хватает материалов · {shipyardPreview.shortfalls.Length} поз.",
                null or "" => "Комплектующие доступны. Можно оформить заказ.",
                _ => "Верфь отклонила проверку чертежа."
            };
        }
    }
}
