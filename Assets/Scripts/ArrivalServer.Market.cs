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
            public string key, name, kind, category, subcategory, unit, version;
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
            public MarketItem[] items;
            public MarketOffer[] offers;
            public MarketHolding[] holdings;
        }

        [Serializable]
        internal sealed class MarketRequest
        {
            public string requestId, offerId, blueprintInstanceId, itemId, locationId, expiresAt;
            public int quantity;
            public long priceCredits;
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
                request.ResponseCode == 0 || request.ResponseCode >= 500);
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
