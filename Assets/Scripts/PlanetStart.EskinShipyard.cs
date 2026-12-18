using System;
using System.Collections;
using System.Linq;
using UnityEngine;

namespace EternalGalaxy
{
    public sealed partial class PlanetStart
    {
        private bool eskinShipyardOpen, shipyardLoading, shipyardChecking, shipyardIndustryOpen;
        private string shipyardCharacter, shipyardMessage;
        private ArrivalServer.ShipyardDesign[] shipyardDesigns = Array.Empty<ArrivalServer.ShipyardDesign>();
        private ArrivalServer.ShipyardDesign[] workshopDesigns = Array.Empty<ArrivalServer.ShipyardDesign>();
        private ArrivalServer.ShipyardIndustry shipyardIndustry;
        private ArrivalServer.ShipyardBlueprint[] shipyardBlueprints = Array.Empty<ArrivalServer.ShipyardBlueprint>();
        private ArrivalServer.ShipyardOrder[] shipyardOrders = Array.Empty<ArrivalServer.ShipyardOrder>();
        private ArrivalServer.ShipyardBlueprint shipyardSelected;
        private ArrivalServer.ShipyardPreview shipyardPreview;
        private Vector2 shipyardBlueprintScroll, shipyardOrderScroll;
        private float shipyardRefreshAfter;
        private GUIStyle shipyardLine;
        private int shipyardDepositIndex, shipyardRecipeIndex;
        private string extractionQuantity = "20", refineryBatches = "1";

        private void OpenEskinShipyard()
        {
            eskinShipyardOpen = true;
            if (shipyardCharacter != worldCharacterId)
            {
                shipyardCharacter = worldCharacterId;
                shipyardDesigns = Array.Empty<ArrivalServer.ShipyardDesign>();
                workshopDesigns = Array.Empty<ArrivalServer.ShipyardDesign>();
                shipyardIndustry = null;
                shipyardIndustryOpen = false;
                shipyardBlueprints = Array.Empty<ArrivalServer.ShipyardBlueprint>();
                shipyardOrders = Array.Empty<ArrivalServer.ShipyardOrder>();
                shipyardSelected = null;
                shipyardPreview = null;
                shipyardBlueprintScroll = shipyardOrderScroll = Vector2.zero;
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
                        shipyardDesigns = data?.blueprints ?? Array.Empty<ArrivalServer.ShipyardDesign>();
                    failure = error;
                });
            if (workshopDesigns.Length == 0)
                yield return ArrivalServer.ReadShipyard<ArrivalServer.ShipyardCatalog>(character, "module-catalog", (data, error) =>
                {
                    if (shipyardCharacter == character)
                        workshopDesigns = data?.blueprints ?? Array.Empty<ArrivalServer.ShipyardDesign>();
                    failure ??= error;
                });
            if (shipyardIndustryOpen)
                yield return ArrivalServer.ReadShipyard<ArrivalServer.ShipyardIndustry>(character, "industry", (data, error) =>
                {
                    if (shipyardCharacter == character)
                        shipyardIndustry = data;
                    failure ??= error;
                });
            yield return ArrivalServer.ReadShipyard<ArrivalServer.ShipyardBlueprints>(character, "blueprints", (data, error) =>
            {
                if (shipyardCharacter == character && data?.items != null)
                {
                    string selectedId = shipyardSelected?.blueprintInstanceId;
                    shipyardBlueprints = data.items.Where(item => item.state == "AVAILABLE")
                        .GroupBy(item => (item.blueprintId, item.version)).Select(group => group.First()).ToArray();
                    shipyardSelected = shipyardBlueprints.FirstOrDefault(item => item.blueprintInstanceId == selectedId);
                    if (shipyardSelected == null)
                    {
                        shipyardSelected = null;
                        shipyardPreview = null;
                    }
                }
                failure ??= error;
            }, list: true);
            ArrivalServer.ShipyardOrder[] hullOrders = null;
            yield return ArrivalServer.ReadShipyard<ArrivalServer.ShipyardOrders>(character, "orders", (data, error) =>
            {
                hullOrders = data?.items;
                failure ??= error;
            }, list: true);
            yield return ArrivalServer.ReadShipyard<ArrivalServer.ShipyardOrders>(character, "module-orders", (data, error) =>
            {
                if (shipyardCharacter == character)
                {
                    shipyardOrders = (hullOrders ?? Array.Empty<ArrivalServer.ShipyardOrder>())
                        .Concat(data?.items ?? Array.Empty<ArrivalServer.ShipyardOrder>()).Reverse().ToArray();
                    campaignKernProduced |= shipyardOrders.Any(order =>
                        order.blueprintId == "BP_INDUSTRIAL_KERN" && order.state == "REGISTERED");
                }
                failure ??= error;
            }, list: true);
            if (shipyardCharacter == character)
                shipyardMessage = failure;
            shipyardLoading = false;
            shipyardRefreshAfter = Time.unscaledTime + 4f;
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
                if (shipyardCharacter != character || shipyardSelected != blueprint)
                    return;
                shipyardPreview = data;
                shipyardMessage = error;
            }, preview: true);
            shipyardChecking = false;
        }

        private void DrawEskinShipyard()
        {
            shipyardLine ??= new GUIStyle(eskinDim) { clipping = TextClipping.Clip };
            if (Event.current.type == EventType.Repaint && Time.unscaledTime >= shipyardRefreshAfter)
                RefreshShipyard();
            DrawEskinFrame(new Rect(30, 120, 940, 279), EskinPanelBlue, EskinEdge);
            GUI.Label(new Rect(47, 134, 460, 32), shipyardIndustryOpen ? "Сырьё и переработка" : "Чертежи и заказы верфи", eskinTitle);
            if (DrawEskinButton(new Rect(500, 134, 172, 30), shipyardIndustryOpen ? "К чертежам" : "Сырьё и переработка"))
            {
                shipyardIndustryOpen = !shipyardIndustryOpen;
                RefreshShipyard();
            }
            if (DrawEskinButton(new Rect(686, 134, 116, 30), "Обновить"))
                RefreshShipyard();
            if (DrawEskinButton(new Rect(815, 134, 139, 30), "К имуществу"))
                eskinShipyardOpen = false;

            if (shipyardIndustryOpen)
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
                if (!marketSending && DrawEskinButton(new Rect(483, 359, 203, 30), "Проверить операцию"))
                    SendPendingMarketAction();
            }
            string message = shipyardMessage ?? marketMessage;
            GUI.Label(new Rect(47, 373, 421, 24), message ?? (shipyardLoading ? "Запрашиваем данные верфи…" : ""),
                shipyardLine);
        }

        private void DrawShipyardBlueprints()
        {
            if (shipyardBlueprints.Length == 0)
                GUI.Label(new Rect(47, 195, 407, 26), "Чертежи можно купить во вкладке «Рынок».", shipyardLine);
            shipyardBlueprintScroll = GUI.BeginScrollView(new Rect(47, 192, 421, 98), shipyardBlueprintScroll,
                new Rect(0, 0, 400, Math.Max(98, shipyardBlueprints.Length * 32)));
            for (int i = 0; i < shipyardBlueprints.Length; i++)
            {
                var blueprint = shipyardBlueprints[i];
                if (!shipyardChecking && DrawEskinButton(new Rect(0, i * 32, 396, 29),
                    ShipyardName(blueprint.blueprintId, blueprint.version), blueprint == shipyardSelected))
                {
                    shipyardSelected = blueprint;
                    shipyardPreview = null;
                }
            }
            GUI.EndScrollView();
            if (shipyardSelected == null)
                return;
            if (WorkshopDesign(shipyardSelected) is { } component)
            {
                GUI.Label(new Rect(47, 294, 421, 23), FormatShipyardInputs(component.inputs), shipyardLine);
                if (pendingMarketAction == null && marketCharacter == worldCharacterId &&
                    DrawEskinButton(new Rect(47, 324, 421, 33), "Изготовить деталь в мастерской"))
                    QueueMarketAction("ship-production/module-orders", new ArrivalServer.MarketRequest
                    {
                        blueprintInstanceId = shipyardSelected.blueprintInstanceId,
                        siteId = "NEW_EDEN"
                    });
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
        }

        private void DrawShipyardOrders()
        {
            if (shipyardOrders.Length == 0)
                GUI.Label(new Rect(485, 195, 447, 26), "Заказов пока нет.", shipyardLine);
            shipyardOrderScroll = GUI.BeginScrollView(new Rect(485, 192, 469, 163), shipyardOrderScroll,
                new Rect(0, 0, 448, Math.Max(163, shipyardOrders.Length * 52)));
            for (int i = 0; i < shipyardOrders.Length; i++)
            {
                var order = shipyardOrders[i];
                int y = i * 52;
                GUI.Label(new Rect(0, y, 440, 23), ShipyardName(order.blueprintId, order.version), eskinText);
                string status = order.state switch
                {
                    "REQUESTED" or "MATERIALS_RESERVED" or "QUEUED" => "В очереди",
                    "IN_PROGRESS" => $"В работе · {order.completedTicks}/{order.workTicks}",
                    "REGISTERED" => "Передан в реестр · " + ShortAgentId(order.shipId),
                    "FAILED" => "Заказ не выполнен",
                    "CANCELLED" => "Отменён",
                    "BLOCKED" => "Работы приостановлены",
                    _ => order.state
                };
                GUI.Label(new Rect(0, y + 23, 316, 24), status, shipyardLine);
                if (pendingMarketAction == null && marketCharacter == worldCharacterId && string.IsNullOrEmpty(order.startedAt)
                    && order.state is "REQUESTED" or "MATERIALS_RESERVED" or "QUEUED" or "BLOCKED"
                    && DrawEskinButton(new Rect(331, y + 24, 112, 25), "Отменить"))
                    QueueMarketAction(string.IsNullOrEmpty(order.orderId) ? $"ship-production/orders/{order.buildOrderId}/cancel"
                        : $"ship-production/module-orders/{order.orderId}/cancel", new ArrivalServer.MarketRequest());
            }
            GUI.EndScrollView();
        }

        private string FormatShipyardInputs(ArrivalServer.ShipyardInput[] inputs) =>
            string.Join(" · ", (inputs ?? Array.Empty<ArrivalServer.ShipyardInput>())
                .Select(input => $"{ShipyardItemName(input.itemId)} {input.quantity} {input.unit}"));

        private string ShipyardItemName(string id) =>
            marketSnapshot?.items?.FirstOrDefault(item => item.key == id)?.name ?? id;

        private void DrawShipyardIndustry()
        {
            if (shipyardIndustry == null)
                return;
            var deposits = (shipyardIndustry.deposits ?? Array.Empty<ArrivalServer.ShipyardDepositView>())
                .Where(entry => entry.accessible && entry.deposit.remainingPu > 0).ToArray();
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
                GUI.Label(new Rect(47, 251, 407, 26), deposit.regionId, shipyardLine);
                extractionQuantity = GUI.TextField(new Rect(47, 282, 89, 32), extractionQuantity, 6);
                if (ready && int.TryParse(extractionQuantity, out int pu) && pu > 0 && pu <= deposit.remainingPu &&
                    DrawEskinButton(new Rect(148, 282, 306, 32), "Добыть указанное количество PU"))
                    QueueMarketAction("ship-production/industry/extract", new ArrivalServer.MarketRequest
                    {
                        depositId = deposit.depositId,
                        quantityPu = pu
                    });
            }

            if (recipes.Length == 0)
                return;
            shipyardRecipeIndex %= recipes.Length;
            var recipe = recipes[shipyardRecipeIndex];
            if (DrawEskinButton(new Rect(485, 212, 449, 34), FormatShipyardInputs(recipe.outputs) + "  ›"))
                shipyardRecipeIndex = (shipyardRecipeIndex + 1) % recipes.Length;
            GUI.Label(new Rect(485, 251, 449, 26), FormatShipyardInputs(recipe.inputs), shipyardLine);
            refineryBatches = GUI.TextField(new Rect(485, 282, 89, 32), refineryBatches, 6);
            if (ready && int.TryParse(refineryBatches, out int batches) && batches > 0 &&
                DrawEskinButton(new Rect(585, 282, 349, 32), "Переработать указанное число партий"))
                QueueMarketAction("ship-production/industry/process", new ArrivalServer.MarketRequest
                {
                    recipeId = recipe.id,
                    version = recipe.version,
                    batches = batches
                });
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
                null or "" when shipyardPreview.shortfalls?.FirstOrDefault() is { input: { } input } missing =>
                    $"Не хватает {input.itemId} · {missing.available:g}/{input.quantity} {input.unit}",
                null or "" => "Комплектующие доступны. Можно оформить заказ.",
                _ => "Верфь отклонила проверку чертежа."
            };
        }
    }
}
