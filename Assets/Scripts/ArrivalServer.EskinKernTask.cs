using System;
using System.Collections;
using UnityEngine;

namespace EternalGalaxy
{
    internal static partial class ArrivalServer
    {
        [Serializable] internal sealed class EskinKernTask
        {
            public string taskId, state, reason, blueprintInstanceId, buildOrderId, shipId, lastStepState;
            public int completedTicks, workTicks, materialsMissing;
            public EskinKernStep lastStep;
        }

        [Serializable] internal sealed class EskinKernStep
        {
            public string kind, at;
            public long spentCredits;
            public EskinKernItem[] items;
        }

        [Serializable] internal sealed class EskinKernItem
        {
            public string itemId;
            public int quantity;
        }

        internal static IEnumerator ReadEskinKernTask(string character, bool start, Action<EskinKernTask, long> complete)
        {
            using var request = Request(start ? "POST" : "GET",
                $"/characters/{character}/eskin/kern-task", start ? "{}" : null);
            request.Timeout = 8;
            yield return request.Send();
            EskinKernTask task = null;
            if (request.Success)
                try { task = JsonUtility.FromJson<EskinKernTask>(request.Text); }
                catch (ArgumentException) { }
            complete(task, request.ResponseCode);
        }
    }
}
