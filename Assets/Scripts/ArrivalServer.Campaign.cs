using System;
using System.Collections;
using UnityEngine;

namespace EternalGalaxy
{
    internal static partial class ArrivalServer
    {
        [Serializable]
        internal sealed class NewEdenQuestProgressRequest
        {
            public int progress;
        }

        [Serializable]
        internal sealed class NewEdenQuestProgressState
        {
            public int progress;
        }

        [Serializable]
        private sealed class NewEdenQuestProgressReply
        {
            public NewEdenQuestProgressState state;
            public string error;
        }

        internal static IEnumerator ReadNewEdenQuestProgress(string characterId,
            Action<int> complete, Action<string> failure)
        {
            using var request = Request("GET", $"/characters/{characterId}/campaign/new-eden", null);
            yield return request.Send();
            NewEdenQuestProgressReply reply = ParseNewEdenQuestProgress(request.Text);
            if (request.Success && reply?.state != null)
                complete(reply.state.progress);
            else
                failure(reply?.error ?? Explain(request));
        }

        internal static IEnumerator SaveNewEdenQuestProgress(string characterId, int progress,
            Action<int> complete, Action<string> failure)
        {
            var payload = new NewEdenQuestProgressRequest { progress = progress };
            using var request = Request("POST", $"/characters/{characterId}/campaign/new-eden",
                JsonUtility.ToJson(payload));
            yield return request.Send();
            NewEdenQuestProgressReply reply = ParseNewEdenQuestProgress(request.Text);
            if (request.Success && reply?.state != null)
                complete(reply.state.progress);
            else
                failure(reply?.error ?? Explain(request));
        }

        private static NewEdenQuestProgressReply ParseNewEdenQuestProgress(string text)
        {
            if (string.IsNullOrWhiteSpace(text) || !text.TrimStart().StartsWith("{", StringComparison.Ordinal))
                return null;
            try { return JsonUtility.FromJson<NewEdenQuestProgressReply>(text); }
            catch (ArgumentException) { return null; }
        }
    }
}
