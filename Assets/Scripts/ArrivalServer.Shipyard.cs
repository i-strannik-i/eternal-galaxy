using System;
using System.Collections;
using UnityEngine;

namespace EternalGalaxy
{
    internal static partial class ArrivalServer
    {
        [Serializable] internal sealed class ShipyardCatalog
        {
            public ShipyardDesign[] blueprints;
            public ShipyardSite[] sites;
        }

        [Serializable] internal sealed class ShipyardSite
        {
            public string siteId, inputLocationId;
        }

        [Serializable] internal sealed class ShipyardDesign
        {
            public string blueprintId, version, siteId, productItemId;
            public ShipyardInput[] inputs;
        }

        [Serializable] private sealed class ShipyardList<T>
        {
            public T[] items;
        }

        [Serializable] internal sealed class ShipyardBlueprint
        {
            public string blueprintInstanceId, blueprintId, version, state;
        }

        [Serializable] internal sealed class ShipyardOrder
        {
            public string buildOrderId, orderId, blueprintId, version, state, shipId, startedAt, productItemId;
            public string nextWorkAt;
            public int completedTicks, workTicks, tickSeconds;
        }

        [Serializable] internal sealed class ShipyardPreview
        {
            public string error;
            public ShipyardShortfall[] shortfalls;
        }

        [Serializable] internal sealed class ShipyardShortfall
        {
            public ShipyardInput input;
            public float available;
            public bool definitionConflict;
        }

        [Serializable] internal sealed class ShipyardInput
        {
            public string itemId, unit;
            public int quantity;
        }

        [Serializable] internal sealed class ShipyardIndustry
        {
            public ShipyardDepositView[] deposits;
            public ShipyardRecipe[] recipes;
        }

        [Serializable] internal sealed class ShipyardDepositView
        {
            public ShipyardDeposit deposit;
            public bool accessible;
        }

        [Serializable] internal sealed class ShipyardDeposit
        {
            public string depositId, oreItemId, regionId;
            public int remainingPu;
        }

        [Serializable] internal sealed class ShipyardRecipe
        {
            public string id, version;
            public ShipyardInput[] inputs, outputs;
        }

        internal static IEnumerator ReadShipyardList<T>(string character, string route, Action<T[], string> complete) =>
            ReadShipyard<ShipyardList<T>>(character, route, (reply, error) =>
                complete(reply?.items, error ?? (reply?.items == null ? "Верфь вернула неверный формат списка." : null)),
                list: true, preview: false);

        internal static IEnumerator ReadShipyard<T>(string character, string route, Action<T, string> complete,
            bool preview = false) where T : class =>
            ReadShipyard(character, route, complete, list: false, preview: preview);

        private static IEnumerator ReadShipyard<T>(string character, string route, Action<T, string> complete,
            bool list, bool preview) where T : class
        {
            using var request = Request("GET", $"/characters/{character}/ship-production/{route}", null);
            request.Timeout = 8;
            yield return request.Send();

            T reply = null;
            if (request.Success || preview && request.ResponseCode is 400 or 404 or 409)
            {
                string json = request.Text?.Trim();
                if (list && json?.StartsWith("[", StringComparison.Ordinal) == true)
                    json = "{\"items\":" + json + "}";
                if (json?.StartsWith("{", StringComparison.Ordinal) == true)
                    try { reply = JsonUtility.FromJson<T>(json); }
                    catch (ArgumentException) { }
            }
            complete(reply, reply != null ? null : request.ResponseCode == 401 ? Explain(request)
                : "Верфь не ответила. Обновите данные.");
        }
    }
}
