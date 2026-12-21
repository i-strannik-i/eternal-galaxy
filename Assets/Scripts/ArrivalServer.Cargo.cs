using System;
using System.Collections;
using UnityEngine;

namespace EternalGalaxy
{
    internal static partial class ArrivalServer
    {
        [Serializable]
        internal sealed class CargoStock
        {
            public string itemId, locationId, unit;
            public int available;
        }

        [Serializable]
        internal sealed class CargoShipment
        {
            public string id, resource, shipId, holdId, status, direction, currentNode, voyageReceiptId;
            public int quantity;
            public bool loadedOnShip, firstVoyage, voyageReturned;
        }

        [Serializable]
        internal sealed class CargoLogistics
        {
            public CargoShipment[] shipments;
        }

        [Serializable]
        internal sealed class CargoNavigation
        {
            public string id, status, currentLocationId, nextLocationId, updatedAt;
            public int currentLeg, remainingTicks;
        }

        [Serializable]
        internal sealed class ProducedCargoRequest
        {
            public string requestId, shipId, holdId, itemId, destinationLocationId, route;
            public int quantity;
            public bool firstVoyage;
        }

        [Serializable]
        private sealed class CargoReply
        {
            public string error;
            public CargoShipment shipment;
            public CargoNavigation order;
        }

        internal static string ProducedCargoPreference(string character) =>
            "meridian-cargo-pending-" + AlphaDevice.StorageId($"{serverIdentity}|{character}");

        internal static IEnumerator ReadProducedCargo(string character,
            Action<MeridianShipStatus[], CargoLogistics, CargoStock[]> complete)
        {
            using var request = Request("GET", $"/characters/{character}/meridian/overview", null);
            request.Timeout = 10;
            yield return request.Send();

            MeridianOverview overview = null;
            if (request.Success)
                try { overview = JsonUtility.FromJson<MeridianOverviewReply>(request.Text)?.overview; }
                catch (ArgumentException) { }
            complete(overview?.ships, overview?.logistics, overview?.cargoStock);
        }

        internal static IEnumerator PostProducedCargo(string character, ProducedCargoRequest cargo,
            Action<string, bool> complete)
        {
            using var request = Request("POST", $"/characters/{character}/{cargo.route}", JsonUtility.ToJson(cargo));
            request.Timeout = 10;
            yield return request.Send();

            CargoReply reply = null;
            if (!string.IsNullOrEmpty(request.Text))
                try { reply = JsonUtility.FromJson<CargoReply>(request.Text); }
                catch (ArgumentException) { }

            if (request.Success && (!string.IsNullOrEmpty(reply?.shipment?.id) || !string.IsNullOrEmpty(reply?.order?.id)))
                complete(null, false);
            else
                complete(reply?.error ?? (request.Success ? "invalid-server-response" : Explain(request)),
                    request.Success || request.ConnectionFailed || request.ResponseCode >= 500);
        }
    }
}
