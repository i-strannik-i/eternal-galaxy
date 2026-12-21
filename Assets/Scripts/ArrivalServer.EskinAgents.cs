using System;
using System.Collections;
using UnityEngine;

namespace EternalGalaxy
{
    internal static partial class ArrivalServer
    {
        [Serializable] internal sealed class EskinAgentCommand
        {
            public string requestId, action, shipId, listingId, depositId, contractorId;
            public long maxCredits;
            public int quantityPu;
        }

        [Serializable] internal sealed class EskinAgentShip { public string shipId, displayName; }
        [Serializable] internal sealed class EskinMiningCrew
        {
            public string id, name;
            public long creditsPerPu;
        }
        [Serializable] internal sealed class EskinAgentOffer
        {
            public string listingId, itemId, itemName;
            public int quantity;
            public long priceCredits;
        }

        [Serializable] internal sealed class EskinAgentDeposit
        {
            public string depositId, oreItemId, oreName;
            public int remainingPu;
        }

        [Serializable] internal sealed class EskinAgentReceipt
        {
            public string itemId, itemName, locationId;
            public int quantity;
            public long spentCredits;
        }

        [Serializable] internal sealed class EskinAgentOrder
        {
            public EskinAgentCommand command;
            public string state, error, completedAt;
            public EskinAgentReceipt receipt;
            public EskinMiningCrew miningCrew;
        }

        [Serializable] internal sealed class EskinAgentSnapshot
        {
            public bool miningPermit;
            public long credits;
            public EskinAgentShip[] ships;
            public EskinAgentOffer[] offers;
            public EskinAgentDeposit[] deposits;
            public EskinAgentOrder[] orders;
            public EskinMiningCrew miningCrew;
            public bool miningCrewBusy;
        }

        [Serializable] internal sealed class EskinAgentHistory
        {
            public EskinAgentOrder[] orders;
            public string nextBefore;
        }

        internal static string AgentPendingPreference(string character) =>
            "eskin-agent-pending-" + AlphaDevice.StorageId($"{serverIdentity}|{character}");

        internal static IEnumerator ReadEskinAgents(string character, Action<EskinAgentSnapshot> complete)
        {
            using var request = Request("GET", $"/characters/{character}/eskin/agents", null);
            request.Timeout = 8;
            yield return request.Send();
            EskinAgentSnapshot state = null;
            if (request.Success)
                try { state = JsonUtility.FromJson<EskinAgentSnapshot>(request.Text); }
                catch (ArgumentException) { }
            complete(state);
        }

        internal static IEnumerator ReadEskinAgentHistory(string character, string before,
            Action<EskinAgentHistory> complete)
        {
            string query = string.IsNullOrEmpty(before) ? "" : $"?before={Uri.EscapeDataString(before)}";
            using var request = Request("GET", $"/characters/{character}/eskin/agents/history{query}", null);
            request.Timeout = 8;
            yield return request.Send();
            EskinAgentHistory history = null;
            if (request.Success)
                try { history = JsonUtility.FromJson<EskinAgentHistory>(request.Text); }
                catch (ArgumentException) { }
            complete(history);
        }

        internal static IEnumerator SendEskinAgent(string character, EskinAgentCommand command,
            Action<EskinAgentOrder, string, bool> complete)
        {
            using var request = Request("POST", $"/characters/{character}/eskin/agents", JsonUtility.ToJson(command));
            request.Timeout = 8;
            yield return request.Send();
            EskinAgentOrder order = null;
            string error = null;
            try
            {
                if (request.Success)
                    order = JsonUtility.FromJson<EskinAgentOrder>(request.Text);
                else
                    error = JsonUtility.FromJson<ErrorReply>(request.Text)?.error;
            }
            catch (ArgumentException) { }
            bool uncertain = request.ResponseCode is 0 or 401 or 408 or 429 || request.ResponseCode >= 500
                || request.Success && order?.command?.requestId != command.requestId;
            complete(order, error, uncertain);
        }
    }
}
