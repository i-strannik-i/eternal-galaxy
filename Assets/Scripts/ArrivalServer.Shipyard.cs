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
        }

        [Serializable] internal sealed class ShipyardDesign
        {
            public string blueprintId, version, siteId;
        }

        [Serializable] internal sealed class ShipyardBlueprints
        {
            public ShipyardBlueprint[] items;
        }

        [Serializable] internal sealed class ShipyardBlueprint
        {
            public string blueprintInstanceId, blueprintId, version, state;
        }

        [Serializable] internal sealed class ShipyardOrders
        {
            public ShipyardOrder[] items;
        }

        [Serializable] internal sealed class ShipyardOrder
        {
            public string buildOrderId, blueprintId, version, state, shipId, startedAt;
            public int completedTicks, workTicks;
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

        internal static IEnumerator ReadShipyard<T>(string character, string route, Action<T, string> complete,
            bool list = false, bool preview = false) where T : class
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
