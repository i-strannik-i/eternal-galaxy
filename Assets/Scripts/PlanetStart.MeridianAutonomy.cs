using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace EternalGalaxy
{
    public sealed partial class PlanetStart
    {
        private const float MeridianAutonomyPollInterval = 8f;
        private const float MeridianAutonomyRetryInterval = 30f;
        private const string MeridianAutonomyRequestPrefix = "ego-meridian-dock-request.";
        private const string MeridianAutonomySuppressedPrefix = "ego-meridian-dock-suppressed.";

        private bool meridianAutonomyBusy;
        private float meridianAutonomyNextPoll;
        private readonly Dictionary<string, float> meridianAutonomyRetryAt = new();

        private void TickMeridianAutonomy()
        {
            if (!ArrivalServer.SignedIn || string.IsNullOrEmpty(worldCharacterId))
                return;
            if (meridianAutonomyBusy || meridianBusy || Time.unscaledTime < meridianAutonomyNextPoll)
                return;

            meridianAutonomyNextPoll = Time.unscaledTime + MeridianAutonomyPollInterval;
            StartCoroutine(RunMeridianAutonomyCycle(worldCharacterId));
        }

        private IEnumerator RunMeridianAutonomyCycle(string characterId)
        {
            meridianAutonomyBusy = true;
            meridianBusy = true;

            ArrivalServer.MeridianShipStatus[] snapshot = null;
            yield return ArrivalServer.ReadMeridianShips(characterId, result => snapshot = result);

            if (characterId != worldCharacterId || snapshot == null)
            {
                if (snapshot == null)
                    meridianMessage = "EGO · не удалось обновить реестр «Меридиана»; повторю проверку.";
                meridianBusy = false;
                meridianAutonomyBusy = false;
                yield break;
            }

            meridianShips = snapshot;
            foreach (ArrivalServer.MeridianShipStatus item in snapshot)
            {
                ArrivalServer.MeridianShip ship = item?.ship;
                if (ship == null || string.IsNullOrEmpty(ship.id))
                    continue;

                string requestKey = MeridianAutonomyRequestKey(characterId, ship.id);
                string suppressionKey = MeridianAutonomySuppressionKey(characterId, ship.id);
                ArrivalServer.MeridianOrder order = item.ActiveOrder;

                if (order != null)
                {
                    // Once the server confirms an active order, the persisted request ID
                    // is no longer needed. The server snapshot is the source of truth.
                    if (PlayerPrefs.HasKey(requestKey))
                    {
                        PlayerPrefs.DeleteKey(requestKey);
                        PlayerPrefs.Save();
                    }
                    meridianAutonomyRetryAt.Remove(ship.id);
                    meridianMessage = $"EGO · {ship.displayName}: {DockingStatus(order.status)}" +
                        (string.IsNullOrEmpty(order.berthId) ? "" : $" · {MeridianBerthLabel(order.berthId)}") +
                        (order.queuePosition > 0 ? $" · очередь {order.queuePosition}" : "");
                    continue;
                }

                bool atMeridianApproach = string.Equals(ship.locationId, KernNetwork.Meridian,
                    StringComparison.OrdinalIgnoreCase);
                if (!atMeridianApproach)
                {
                    // Leaving the approach zone re-arms automatic docking for the next arrival.
                    bool hadSuppression = PlayerPrefs.HasKey(suppressionKey);
                    bool hadRequest = PlayerPrefs.HasKey(requestKey);
                    if (hadSuppression || hadRequest)
                    {
                        PlayerPrefs.DeleteKey(suppressionKey);
                        PlayerPrefs.DeleteKey(requestKey);
                        PlayerPrefs.Save();
                    }
                    meridianAutonomyRetryAt.Remove(ship.id);
                    continue;
                }

                if (PlayerPrefs.GetInt(suppressionKey, 0) != 0)
                {
                    meridianMessage = $"EGO · {ship.displayName}: ожидание выхода из зоны подхода.";
                    continue;
                }

                if (string.Equals(ship.locationKind, "TRANSIT", StringComparison.OrdinalIgnoreCase) ||
                    !string.Equals(ship.operationalStatus, "OPERATIONAL", StringComparison.OrdinalIgnoreCase))
                    continue;

                if (meridianAutonomyRetryAt.TryGetValue(ship.id, out float retryAt) &&
                    Time.unscaledTime < retryAt)
                    continue;

                string requestId = GetOrCreateMeridianDockRequestId(characterId, ship.id);
                ArrivalServer.MeridianOrder acceptedOrder = null;
                string error = null;
                bool uncertain = false;

                meridianMessage = $"EGO · {ship.displayName}: автоматически запрашиваю причал…";
                yield return ArrivalServer.SendMeridianOrder(characterId, ship.id, requestId, false,
                    (result, failure, responseUncertain) =>
                    {
                        acceptedOrder = result;
                        error = failure;
                        uncertain = responseUncertain;
                    });

                // Keep the same request ID until a later overview confirms the active
                // order. This makes retries safe after a lost response or client restart.
                meridianAutonomyRetryAt[ship.id] = Time.unscaledTime +
                    (uncertain ? 10f : MeridianAutonomyRetryInterval);

                if (acceptedOrder != null)
                    meridianMessage = $"EGO · {ship.displayName}: заявка принята · {DockingStatus(acceptedOrder.status)}.";
                else
                    meridianMessage = $"EGO · {ship.displayName}: сервер не подтвердил заявку ({error ?? "нет ответа"}); повторю проверку.";
            }

            meridianBusy = false;
            meridianAutonomyBusy = false;
        }

        private static string MeridianAutonomyRequestKey(string characterId, string shipId) =>
            MeridianAutonomyRequestPrefix + characterId + "." + shipId;

        private static string MeridianAutonomySuppressionKey(string characterId, string shipId) =>
            MeridianAutonomySuppressedPrefix + characterId + "." + shipId;

        private static string GetOrCreateMeridianDockRequestId(string characterId, string shipId)
        {
            string key = MeridianAutonomyRequestKey(characterId, shipId);
            string stored = PlayerPrefs.GetString(key, "");
            if (Guid.TryParse(stored, out Guid existing) && existing != Guid.Empty)
                return existing.ToString("D");

            string requestId = Guid.NewGuid().ToString("D");
            PlayerPrefs.SetString(key, requestId);
            PlayerPrefs.Save();
            return requestId;
        }

        private void SetMeridianAutoDockSuppressed(string shipId, bool suppressed)
        {
            if (string.IsNullOrEmpty(worldCharacterId) || string.IsNullOrEmpty(shipId))
                return;

            string key = MeridianAutonomySuppressionKey(worldCharacterId, shipId);
            if (suppressed)
                PlayerPrefs.SetInt(key, 1);
            else
                PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();
        }

        private bool IsMeridianAutoDockSuppressed(string shipId) =>
            !string.IsNullOrEmpty(worldCharacterId) && !string.IsNullOrEmpty(shipId) &&
            PlayerPrefs.GetInt(MeridianAutonomySuppressionKey(worldCharacterId, shipId), 0) != 0;
    }
}
