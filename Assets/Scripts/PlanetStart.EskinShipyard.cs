using System;
using System.Collections;
using System.Linq;
using UnityEngine;

namespace EternalGalaxy
{
    public sealed partial class PlanetStart
    {
        private bool eskinShipyardOpen, shipyardLoading, shipyardChecking;
        private string shipyardCharacter, shipyardMessage;
        private ArrivalServer.ShipyardDesign[] shipyardDesigns = Array.Empty<ArrivalServer.ShipyardDesign>();
        private ArrivalServer.ShipyardBlueprint[] shipyardBlueprints = Array.Empty<ArrivalServer.ShipyardBlueprint>();
        private ArrivalServer.ShipyardOrder[] shipyardOrders = Array.Empty<ArrivalServer.ShipyardOrder>();
        private ArrivalServer.ShipyardBlueprint shipyardSelected;
        private ArrivalServer.ShipyardPreview shipyardPreview;
        private Vector2 shipyardBlueprintScroll, shipyardOrderScroll;
        private float shipyardRefreshAfter;
        private GUIStyle shipyardLine;

        private void OpenEskinShipyard()
        {
            eskinShipyardOpen = true;
            if (shipyardCharacter != worldCharacterId)
            {
                shipyardCharacter = worldCharacterId;
                shipyardDesigns = Array.Empty<ArrivalServer.ShipyardDesign>();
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
            yield return ArrivalServer.ReadShipyard<ArrivalServer.ShipyardBlueprints>(character, "blueprints", (data, error) =>
            {
                if (shipyardCharacter == character && data?.items != null)
                {
                    shipyardBlueprints = data.items.Where(item => item.state == "AVAILABLE").ToArray();
                    if (shipyardSelected != null && !shipyardBlueprints.Any(item =>
                        item.blueprintInstanceId == shipyardSelected.blueprintInstanceId))
                    {
                        shipyardSelected = null;
                        shipyardPreview = null;
                    }
                }
                failure ??= error;
            }, list: true);
            yield return ArrivalServer.ReadShipyard<ArrivalServer.ShipyardOrders>(character, "orders", (data, error) =>
            {
                if (shipyardCharacter == character && data?.items != null)
                    shipyardOrders = data.items.Reverse().ToArray();
                failure ??= error;
            }, list: true);
            if (shipyardCharacter == character)
                shipyardMessage = failure;
            shipyardLoading = false;
            shipyardRefreshAfter = Time.unscaledTime + 4f;
        }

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
            GUI.Label(new Rect(47, 134, 550, 32), "Чертежи и заказы верфи", eskinTitle);
            if (DrawEskinButton(new Rect(686, 134, 116, 30), "Обновить"))
                RefreshShipyard();
            if (DrawEskinButton(new Rect(815, 134, 139, 30), "К имуществу"))
                eskinShipyardOpen = false;

            GUI.Label(new Rect(47, 169, 343, 23), "Доступные чертежи", eskinText);
            GUI.Label(new Rect(485, 169, 462, 23), "Производственные заказы", eskinText);
            DrawShipyardBlueprints();
            DrawShipyardOrders();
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
                    QueueMarketAction($"ship-production/orders/{order.buildOrderId}/cancel", new ArrivalServer.MarketRequest());
            }
            GUI.EndScrollView();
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
