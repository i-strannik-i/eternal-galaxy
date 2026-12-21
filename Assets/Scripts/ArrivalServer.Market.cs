using System;
using System.Collections;
using UnityEngine;

namespace EternalGalaxy
{
    internal static partial class ArrivalServer
    {
        [Serializable]
        internal sealed class MarketItem
        {
            public string key, name, kind, category, subcategory, unit, version, note;
        }

        [Serializable]
        internal sealed class MarketOffer
        {
            public string id, itemKey, source, locationId, expiresAt;
            public int quantity;
            public long priceCredits;
            public bool canBuy, canCancel;
        }

        [Serializable]
        internal sealed class MarketHolding
        {
            public string id, itemKey, locationId;
            public int quantity;
        }

        [Serializable]
        internal sealed class MarketSnapshot
        {
            public string serverTime;
            public long credits;
            public bool goodsCartSupported;
            public MarketItem[] items;
            public MarketOffer[] offers;
            public MarketHolding[] holdings;
        }

        [Serializable]
        internal sealed class GoodsPurchaseLine
        {
            public string offerId;
            public int quantity;
            public long priceCredits;
        }

        [Serializable]
        internal sealed class MarketRequest
        {
            public string requestId, offerId, blueprintInstanceId, itemId, locationId, expiresAt, siteId;
            public string depositId, recipeId, version, eskinKernTaskId;
            public int quantity, quantityPu, batches;
            public long priceCredits;
            public GoodsPurchaseLine[] lines;
            public long maxPriceCredits;
        }

        [Serializable]
        internal sealed class PendingMarketAction
        {
            public string route;
            public MarketRequest request;
            public MarketRequest[] remainingRequests;
            public int acceptedCount;
        }

        private static string MarketActionPreference(string characterId) =>
            "market-pending-" + AlphaDevice.StorageId($"{serverIdentity}|{characterId}");

        internal static PendingMarketAction RestoreMarketAction(string characterId)
        {
            string saved = PlayerPrefs.GetString(MarketActionPreference(characterId), "");
            if (string.IsNullOrEmpty(saved))
                return null;

            PendingMarketAction pending;
            try { pending = JsonUtility.FromJson<PendingMarketAction>(saved); }
            catch (ArgumentException) { return null; }
            return pending?.request != null && Guid.TryParse(pending.request.requestId, out var requestId)
                && requestId != Guid.Empty && IsMarketActionRoute(pending.route) ? pending : null;
        }

        internal static void SaveMarketAction(string characterId, PendingMarketAction pending)
        {
            string key = MarketActionPreference(characterId);
            if (pending == null)
                PlayerPrefs.DeleteKey(key);
            else
                PlayerPrefs.SetString(key, JsonUtility.ToJson(pending));
            PlayerPrefs.Save();
        }

        private static bool IsMarketActionRoute(string route)
        {
            if (route is "ship-production/listings" or "ship-production/offers/purchase" or "market/goods/listings"
                or "market/goods/cart/purchase" or "ship-production/orders" or "ship-production/module-orders"
                or "ship-production/industry/extract" or "ship-production/industry/process")
                return true;
            if (route == null)
                return false;

            string[] parts = route.Split('/');
            if (parts.Length == 4 && parts[0] == "ship-production" && parts[1] == "listings")
                return Guid.TryParseExact(parts[2], "D", out _) && parts[3] is "purchase" or "cancel";
            if (parts.Length == 4 && parts[0] == "ship-production" && parts[1] is "orders" or "module-orders")
                return Guid.TryParseExact(parts[2], "D", out _) && parts[3] == "cancel";
            return parts.Length == 5 && parts[0] == "market" && parts[1] == "goods" && parts[2] == "listings"
                && Guid.TryParseExact(parts[3], "D", out _) && parts[4] is "purchase" or "cancel";
        }

        internal static IEnumerator ReadMarket(string characterId, Action<MarketSnapshot, string> complete)
        {
            using var request = Request("GET", $"/characters/{characterId}/market", null);
            request.Timeout = 8;
            yield return request.Send();
            MarketSnapshot market = null;
            if (request.Success)
                try { market = JsonUtility.FromJson<MarketSnapshot>(request.Text); }
                catch (ArgumentException) { }
            complete(market, market?.items != null ? null : MarketFailure(request));
        }

        internal static IEnumerator PostMarket(string characterId, string route, MarketRequest body,
            Action<string, bool> complete)
        {
            using var request = Request("POST", $"/characters/{characterId}/{route}", JsonUtility.ToJson(body));
            request.Timeout = 8;
            yield return request.Send();
            complete(request.Success ? null : MarketFailure(request),
                request.ResponseCode is 0 or 401 or 408 or 429 || request.ResponseCode >= 500);
        }

        private static string MarketFailure(ArrivalRequest request)
        {
            if (request.ResponseCode == 401)
                return Explain(request);
            if (request.ResponseCode == 0 || request.ResponseCode >= 500)
                return "Нет ответа от рынка. Проверьте связь.";
            string error = null;
            if (!string.IsNullOrEmpty(request.Text) && request.Text.TrimStart().StartsWith("{", StringComparison.Ordinal))
                try { error = JsonUtility.FromJson<ErrorReply>(request.Text)?.error; }
                catch (ArgumentException) { }
            return error switch
            {
                "blueprint-quote-changed" => "Цена чертежа изменилась. Запросите новые условия.",
                "goods-quote-changed" => "Цена или остаток лота изменились. Проверьте предложения снова.",
                "eskin-task-not-found" => "Сервер не нашёл поручение. Скажи Эскину «Продолжи».",
                "eskin-kern-already-ordered" => "Заказ на «Керн» уже существует. Проверь «Производство».",
                "eskin-kern-blueprint-owned" => "Чертёж «Керна» уже в запасах.",
                "eskin-supply-changed" => "Потребность в деталях изменилась. Попроси Эскина пересчитать её.",
                "eskin-task-invalid-step" => "Эта операция не соответствует текущему поручению о «Керне».",
                "production-inputs-missing" => "На складе верфи не хватает комплектующих.",
                "permit-required" => "Оформите разрешение у Наи в земельном бюро.",
                "production-site-unconfigured" => "Верфь недоступна на этом сервере.",
                "production-shift-unavailable" => "Рабочая смена на верфи ещё не началась.",
                "build-already-started" => "Работы уже начались, заказ нельзя отменить.",
                "insufficient-credits" => "Недостаточно кредитов.",
                "insufficient-resource" => "На складе больше нет указанного количества.",
                "blueprint-unavailable" or "blueprint-escrow-unavailable" => "Экземпляр чертежа сейчас недоступен.",
                "blueprint-listing-unavailable" or "goods-listing-unavailable" or "blueprint-offer-out-of-stock"
                    => "Предложение уже недоступно.",
                "invalid-goods-listing" or "invalid-blueprint-listing" => "Проверьте цену и количество.",
                "blueprint-self-purchase" or "goods-self-purchase" => "Свой лот можно снять с продажи.",
                _ when request.ResponseCode == 404 => "Рынок или выбранный лот недоступен.",
                _ => "Рынок отклонил запрос. Обновите список."
            };
        }
    }
}
