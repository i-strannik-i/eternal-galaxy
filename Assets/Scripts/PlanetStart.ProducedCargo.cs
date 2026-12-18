using System;
using System.Collections;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace EternalGalaxy
{
    public sealed partial class PlanetStart
    {
        private const string CargoWorkshop = "NEW_EDEN_WORKSHOP_WAREHOUSE";
        private const string CargoSpaceport = "NEW_EDEN_MAIN_SPACEPORT";
        private const string CargoMeridian = "MERIDIAN_CARGO_TERMINAL";

        private bool cargoPanel, cargoBusy, cargoRefreshing, cargoWatching;
        private float cargoNextRefresh;
        private int cargoItemIndex;
        private string cargoCharacter, cargoShipId, cargoMessage;
        private string cargoQuantity = "1";
        private ArrivalServer.MeridianShipStatus[] cargoShips = Array.Empty<ArrivalServer.MeridianShipStatus>();
        private ArrivalServer.CargoStock[] cargoStock = Array.Empty<ArrivalServer.CargoStock>();
        private ArrivalServer.CargoShipment[] cargoShipments = Array.Empty<ArrivalServer.CargoShipment>();
        private ArrivalServer.ProducedCargoRequest cargoPending;
        private KernJourney cargoJourney;
        private bool firstVoyageReturned;
        private bool campaignKernProduced;

        private void OpenProducedCargo()
        {
            cargoPanel = true;
            cargoNextRefresh = 0f;
        }

        private void TickProducedCargo()
        {
            if (cargoCharacter != worldCharacterId)
            {
                cargoCharacter = worldCharacterId;
                cargoShipId = null;
                cargoShipments = Array.Empty<ArrivalServer.CargoShipment>();
                cargoShips = Array.Empty<ArrivalServer.MeridianShipStatus>();
                cargoStock = Array.Empty<ArrivalServer.CargoStock>();
                cargoJourney = null;
                cargoWatching = false;
                cargoPending = null;
                cargoMessage = null;
                firstVoyageReturned = false;
                cargoNextRefresh = 0f;
                if (!string.IsNullOrEmpty(cargoCharacter))
                {
                    string saved = PlayerPrefs.GetString(ArrivalServer.ProducedCargoPreference(cargoCharacter), "");
                    if (!string.IsNullOrEmpty(saved))
                        try { cargoPending = JsonUtility.FromJson<ArrivalServer.ProducedCargoRequest>(saved); }
                        catch (ArgumentException) { }
                }
            }

            if (IsLocalKern || !ArrivalServer.SignedIn || cargoRefreshing || cargoBusy
                || (!(kernPanel && cargoPanel) && !cargoWatching) || Time.unscaledTime < cargoNextRefresh)
                return;
            StartCoroutine(RefreshProducedCargo(cargoCharacter));
        }

        private IEnumerator RefreshProducedCargo(string character)
        {
            cargoRefreshing = true;
            yield return ArrivalServer.ReadProducedCargo(character, (ships, logistics, stock) =>
            {
                if (character != worldCharacterId)
                    return;
                if (ships == null || logistics == null || stock == null)
                {
                    cargoMessage = "Реестр груза недоступен. Повторяем подключение.";
                    return;
                }

                cargoShips = ships.Where(entry => !string.IsNullOrEmpty(entry?.ship?.cargoHoldId)).ToArray();
                if (cargoShipId == null || !cargoShips.Any(entry => entry.ship.id == cargoShipId))
                    cargoShipId = cargoShips.FirstOrDefault()?.ship.id;
                cargoShipments = logistics.shipments ?? Array.Empty<ArrivalServer.CargoShipment>();
                if (!firstVoyageReturned && cargoShipments.Any(batch => batch.voyageReturned))
                {
                    firstVoyageReturned = true;
                    AddSystemLine("Эскин: Первый самостоятельный рейс завершён. Теперь выбирайте свои маршруты и работу: торговля, промышленность, добыча или логистика.");
                }
                cargoStock = stock;
                if (cargoMessage == "Реестр груза недоступен. Повторяем подключение.")
                    cargoMessage = null;

                if (cargoWatching)
                {
                    var navigation = cargoShips.FirstOrDefault(entry => entry.ship.id == cargoShipId)?.navigationOrder;
                    if (navigation?.status == "IN_TRANSIT")
                        UpdateCargoJourney(navigation);
                    else
                    {
                        cargoJourney = null;
                        cargoWatching = false;
                        if (navigation?.status == "ARRIVED")
                            AddSystemLine("«Керн» прибыл. Статус груза доступен в терминале рейсов.");
                    }
                }
            });
            cargoRefreshing = false;
            cargoNextRefresh = Time.unscaledTime + 2f;
        }

        private void UpdateCargoJourney(ArrivalServer.CargoNavigation order)
        {
            if (!DateTimeOffset.TryParse(order.updatedAt, CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var updated))
                return;
            long time = updated.ToUnixTimeSeconds();
            if (cargoJourney?.id != order.id || cargoJourney.legFrom != order.currentLocationId
                || cargoJourney.legTo != order.nextLocationId)
            {
                cargoJourney = new KernJourney
                {
                    id = order.id,
                    status = order.status,
                    orbitalCargo = true,
                    cargo = true,
                    legFrom = order.currentLocationId,
                    legTo = order.nextLocationId,
                    legStartUnix = time
                };
            }
            cargoJourney.legEndUnix = time + Math.Max(1, order.remainingTicks) * 15L;
        }

        private IEnumerator WatchProducedCargo(ArrivalServer.CargoNavigation order)
        {
            UpdateCargoJourney(order);
            if (cargoJourney == null)
                yield break;
            cargoWatching = true;
            kernTracking = false;
            kernPanel = false;
            if (activePlanetSurvey != null)
                yield return CloseOrbitalTerrain(activePlanetSurvey.gameObject.scene);
            if (activeSystemSurvey == null)
                OpenSystemSurvey();
        }

        private IEnumerator SubmitProducedCargo(ArrivalServer.ProducedCargoRequest request)
        {
            string character = cargoCharacter;
            cargoBusy = true;
            cargoPending = request;
            string key = ArrivalServer.ProducedCargoPreference(character);
            PlayerPrefs.SetString(key, JsonUtility.ToJson(request));
            PlayerPrefs.Save();
            yield return ArrivalServer.PostProducedCargo(character, request, (error, uncertain) =>
            {
                if (!uncertain)
                {
                    PlayerPrefs.DeleteKey(key);
                    PlayerPrefs.Save();
                }
                if (character != worldCharacterId)
                    return;
                if (!uncertain)
                    cargoPending = null;
                cargoMessage = error == null ? null : CargoFailure(error, uncertain);
            });
            cargoBusy = false;
            cargoNextRefresh = Time.unscaledTime + 2f;
        }

        private static string CargoFailure(string error, bool uncertain)
        {
            if (uncertain)
                return "Ответ не подтверждён. Повтор отправит тот же запрос.";
            return error switch
            {
                "ship-cargo-not-ready-for-navigation" => "Дождитесь окончания погрузки.",
                "ship-cargo-awaiting-load" => "Идёт погрузка. Отстыковка пока недоступна.",
                "cargo-hold-capacity" => "В трюме недостаточно места.",
                "ledger-insufficient-balance" or "insufficient-balance" => "На складе недостаточно свободного груза.",
                _ => "Операция отклонена · " + error
            };
        }

        private void DrawProducedCargo()
        {
            DrawHudCard(new Rect(342, 34, 406, 418), Aqua);
            GUI.Label(new Rect(356, 44, 285, 31), "Груз своего «Керна»", dialogueTitle);
            if (DrawHudButton(new Rect(650, 44, 84, 31), "Назад"))
            {
                cargoPanel = false;
                return;
            }

            var shipEntry = cargoShips.FirstOrDefault(entry => entry.ship.id == cargoShipId);
            if (shipEntry == null)
            {
                GUI.Label(new Rect(356, 88, 378, 38), cargoMessage ?? "В реестре пока нет произведённого «Керна».", dialogueText);
                return;
            }

            var ship = shipEntry.ship;
            if (DrawHudButton(new Rect(356, 80, 378, 33), $"{ship.displayName} · {ship.id[..8]}"))
            {
                cargoShipId = cargoShips[(Array.IndexOf(cargoShips, shipEntry) + 1) % cargoShips.Length].ship.id;
                cargoItemIndex = 0;
            }

            bool atPlanet = ship.locationId == CargoSpaceport && ship.locationKind == "SURFACE";
            bool atStation = ship.locationId == "MERIDIAN" && ship.stationPresence == "DOCKED";
            string source = atPlanet ? CargoWorkshop : CargoMeridian;
            var holdings = cargoStock.Where(item => item.locationId == source).ToArray();
            var active = cargoShipments.LastOrDefault(batch => batch.shipId == ship.id
                && batch.status is not ("DELIVERED" or "CANCELLED"));
            var latest = active ?? cargoShipments.LastOrDefault(batch => batch.shipId == ship.id);
            var firstVoyage = cargoShipments.FirstOrDefault(batch => batch.firstVoyage && batch.status != "CANCELLED");
            bool offerFirstVoyage = atPlanet && firstVoyage == null
                && !string.IsNullOrEmpty(firstContract?.receiptId);
            bool returning = firstVoyage?.shipId == ship.id && firstVoyage.status == "DELIVERED" && !firstVoyage.voyageReturned;
            var order = shipEntry.navigationOrder;

            GUI.Label(new Rect(356, 117, 378, 25), CargoLocation(ship.locationId), hudCaption);
            if (latest != null)
            {
                GUI.Label(new Rect(356, 146, 378, 24), $"{latest.resource} · {latest.quantity} · {CargoStatus(latest.status)}", hudSmall);
                GUI.Label(new Rect(356, 173, 378, 24), $"Участок · {CargoLocation(latest.currentNode)}", hudSmall);
            }

            bool canAct = GUI.enabled && !cargoBusy && !cargoRefreshing;
            bool guiEnabled = GUI.enabled;
            GUI.enabled = canAct;
            if (cargoPending != null)
            {
                if (DrawHudButton(new Rect(356, 218, 378, 35), "Повторить неподтверждённый запрос"))
                    StartCoroutine(SubmitProducedCargo(cargoPending));
            }
            else if (order?.status == "IN_TRANSIT")
            {
                if (DrawHudButton(new Rect(356, 218, 378, 35), "Камера грузового рейса"))
                    StartCoroutine(WatchProducedCargo(order));
            }
            else if (returning && atStation)
            {
                if (DrawHudButton(new Rect(356, 218, 378, 35), "Отстыковаться для возвращения"))
                    StartCoroutine(SendMeridianOrder(ship.id, true));
            }
            else if (returning && ship.locationId == KernNetwork.Meridian && ship.stationPresence == "NONE")
            {
                if (DrawHudButton(new Rect(356, 218, 378, 35), "Вернуться на Новую Эдем"))
                    StartCoroutine(SubmitProducedCargo(new ArrivalServer.ProducedCargoRequest
                    {
                        requestId = Guid.NewGuid().ToString("D"), shipId = ship.id,
                        destinationLocationId = CargoSpaceport, route = $"ships/{ship.id}/navigation"
                    }));
            }
            else if (active == null && (atPlanet || atStation) && holdings.Length > 0)
            {
                cargoItemIndex %= holdings.Length;
                var item = holdings[cargoItemIndex];
                if (DrawHudButton(new Rect(356, 208, 378, 33), $"{item.itemId} · {item.available} {item.unit}"))
                    cargoItemIndex = (cargoItemIndex + 1) % holdings.Length;
                cargoQuantity = GUI.TextField(new Rect(356, 252, 86, 34), cargoQuantity, 9);
                bool validQuantity = int.TryParse(cargoQuantity, out int quantity)
                    && quantity > 0 && quantity <= item.available;
                GUI.enabled = canAct && validQuantity;
                if (DrawHudButton(new Rect(454, 252, 280, 34),
                    offerFirstVoyage ? "Принять первый рейс · Меридиан" : "Заказать погрузку"))
                    StartCoroutine(SubmitProducedCargo(new ArrivalServer.ProducedCargoRequest
                    {
                        requestId = Guid.NewGuid().ToString("D"), shipId = ship.id, holdId = ship.cargoHoldId,
                        itemId = item.itemId, quantity = quantity, firstVoyage = offerFirstVoyage,
                        route = "meridian/logistics/" + (atPlanet ? "outbound" : "inbound")
                    }));
            }
            else if (active?.loadedOnShip == true)
            {
                if (atStation && active.direction == "STATION_TO_PLANET")
                {
                    if (DrawHudButton(new Rect(356, 218, 378, 35), "Отстыковаться"))
                        StartCoroutine(SendMeridianOrder(ship.id, true));
                }
                else if (ship.stationPresence == "NONE"
                    && (atPlanet || ship.locationId == KernNetwork.Meridian && active.direction == "STATION_TO_PLANET"))
                {
                    if (DrawHudButton(new Rect(356, 218, 378, 35), "Отправить гружёный корабль"))
                        StartCoroutine(SubmitProducedCargo(new ArrivalServer.ProducedCargoRequest
                        {
                            requestId = Guid.NewGuid().ToString("D"), shipId = ship.id,
                            destinationLocationId = atPlanet ? KernNetwork.Meridian : CargoSpaceport,
                            route = $"ships/{ship.id}/navigation"
                        }));
                }
            }
            else if (active == null && (atPlanet || atStation))
                GUI.Label(new Rect(356, 207, 378, 36), "На складе нет свободного груза для этого маршрута.", dialogueText);
            GUI.enabled = guiEnabled;

            if (firstVoyage?.shipId == ship.id && !string.IsNullOrEmpty(firstVoyage.voyageReceiptId))
                GUI.Label(new Rect(356, 307, 378, 30), $"Оплата подтверждена · {firstVoyage.voyageReceiptId[..8]}", hudSmall);
            string message = cargoMessage ?? (cargoBusy ? "Отправка запроса…" : cargoRefreshing ? "Обновление…" : null);
            if (message != null)
                GUI.Label(new Rect(356, 345, 378, 60), message, hudSmall);
        }

        private string CargoLocation(string id) => id switch
        {
            CargoWorkshop => "Мастерская Новой Эдем",
            CargoSpaceport => "Космопорт Новой Эдем",
            CargoMeridian => "Грузовой терминал «Меридиана»",
            "MERIDIAN" => "Причал «Меридиана»",
            "NEW_EDEN_ORBITAL_CARGO_TERMINAL" => "Орбитальный терминал Новой Эдем",
            "NEW_EDEN_REGIONAL_AIR_LOGISTICS_CENTER" => "Региональный терминал Новой Эдем",
            _ => KernPlace(id)
        };

        private static string CargoStatus(string status) => status switch
        {
            "RESERVED" => "Зарезервирован",
            "AWAITING_SHIP_LOADING" or "AWAITING_STATION_LOADING" => "Погрузка",
            "AWAITING_SHIP_UNLOADING" or "AWAITING_STATION_UNLOADING" => "Разгрузка",
            "ARRIVED_AWAITING_PLANET_CAPACITY" or "ARRIVED_AWAITING_STATION_CAPACITY" => "Ожидает места на складе",
            "IN_TRANSIT" => "В пути",
            "ARRIVED" => "Прибыл",
            "DELIVERED" => "Доставлен",
            "CANCELLED" => "Отменён",
            _ => status
        };
    }
}
