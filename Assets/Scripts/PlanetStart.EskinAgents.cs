using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace EternalGalaxy
{
    public sealed partial class PlanetStart
    {
        private bool eskinAgentsOpen, agentMining, agentRefreshing, agentSending, agentReadFailed;
        private string agentCharacter, agentMessage, agentShipId, agentListingId, agentDepositId;
        private string agentQuantity = "1";
        private Vector2 agentHistoryScroll;
        private ArrivalServer.EskinAgentSnapshot agentSnapshot;
        private ArrivalServer.EskinAgentHistory agentHistory;
        private readonly Stack<string> agentHistoryBack = new Stack<string>();
        private string agentHistoryBefore;
        private int agentHistoryGeneration;
        private bool agentHistoryOpen, agentHistoryLoading, agentHistoryFailed;
        private ArrivalServer.EskinAgentCommand pendingAgent;
        private string miningPermitRouteCharacter;
        private EskinSection miningPermitReturnSection;

        private bool ReturningToAgentMining => miningPermitRouteCharacter != null
            && miningPermitRouteCharacter == worldCharacterId;
        private bool FollowingMiningPermitRoute => ReturningToAgentMining && edenDestination?.Id == LandOfficeId;
        private bool CanRouteToLandOffice => walker != null && !inAcademyFlight && !surveySceneOpen && !hangarPreview;

        private void OpenEskinAgents()
        {
            eskinAgentsOpen = true;
            SwitchAgentHistory(false);
            if (!ArrivalServer.SignedIn || EskinOffline)
                return;
            if (agentCharacter != worldCharacterId)
            {
                agentCharacter = worldCharacterId;
                agentSnapshot = null;
                agentReadFailed = false;
                agentMessage = null;
                string saved = PlayerPrefs.GetString(ArrivalServer.AgentPendingPreference(agentCharacter), "");
                pendingAgent = null;
                if (!string.IsNullOrEmpty(saved))
                    try { pendingAgent = JsonUtility.FromJson<ArrivalServer.EskinAgentCommand>(saved); }
                    catch (ArgumentException) { }
            }
            if (!agentRefreshing)
                StartCoroutine(RefreshAgentOrders());
        }

        private IEnumerator RefreshAgentOrders()
        {
            agentRefreshing = true;
            string character = agentCharacter;
            while (eskinAgentsOpen && eskinOpen && ArrivalServer.SignedIn && character == worldCharacterId)
            {
                ArrivalServer.EskinAgentSnapshot snapshot = null;
                yield return ArrivalServer.ReadEskinAgents(character, value => snapshot = value);
                if (character != worldCharacterId)
                    break;
                agentReadFailed = snapshot == null;
                agentSnapshot = snapshot;
                if (pendingAgent != null && snapshot?.orders?.Any(x => x.command?.requestId == pendingAgent.requestId) == true)
                    ClearPendingAgent(character);
                yield return new WaitForSecondsRealtime(2);
            }
            agentRefreshing = false;
            if (eskinAgentsOpen && eskinOpen && ArrivalServer.SignedIn && agentCharacter != character)
                StartCoroutine(RefreshAgentOrders());
        }

        private void QueueAgent(ArrivalServer.EskinAgentCommand command)
        {
            if (pendingAgent != null || agentSending)
                return;
            command.requestId = Guid.NewGuid().ToString("D");
            try
            {
                PlayerPrefs.SetString(ArrivalServer.AgentPendingPreference(agentCharacter), JsonUtility.ToJson(command));
                PlayerPrefs.Save();
            }
            catch (PlayerPrefsException)
            {
                agentMessage = "Не удалось сохранить номер поручения.";
                return;
            }
            pendingAgent = command;
            StartCoroutine(SubmitAgent());
        }

        private void ClearPendingAgent(string character)
        {
            try
            {
                PlayerPrefs.DeleteKey(ArrivalServer.AgentPendingPreference(character));
                PlayerPrefs.Save();
            }
            catch (PlayerPrefsException)
            {
                if (agentCharacter == character)
                    agentMessage = "Запись поручения не удалось обновить. Повтор безопасен.";
            }
            if (agentCharacter == character)
                pendingAgent = null;
        }

        private IEnumerator SubmitAgent()
        {
            if (agentSending || pendingAgent == null || agentCharacter != worldCharacterId)
                yield break;
            agentSending = true;
            string character = agentCharacter;
            var command = pendingAgent;
            yield return ArrivalServer.SendEskinAgent(character, command, (order, error, uncertain) =>
            {
                if (!uncertain)
                    ClearPendingAgent(character);
                if (agentCharacter == character)
                {
                    agentMessage = uncertain ? "Ответ не подтверждён. Повторите то же поручение."
                        : order != null ? "Поручение принято сервером." : AgentError(error);
                    if (!uncertain && order != null && agentSnapshot != null)
                    {
                        var known = agentSnapshot.orders ?? Array.Empty<ArrivalServer.EskinAgentOrder>();
                        if (!known.Any(x => x.command?.requestId == command.requestId))
                            agentSnapshot.orders = new[] { order }.Concat(known).Take(20).ToArray();
                    }
                }
            });
            agentSending = false;
        }

        private void DrawEskinAgents()
        {
            if (DrawEskinButton(new Rect(770, 135, 182, 33), "К контрактам"))
            {
                eskinAgentsOpen = false;
                return;
            }
            if (EskinOffline || agentSnapshot == null)
            {
                GUI.Label(new Rect(47, 207, 899, 29), EskinOffline
                    ? "Поручения доступны при подключении к серверу."
                    : agentReadFailed ? "Раздел недоступен. Повторяем запрос…" : "Ожидаем данные поручений…", eskinText);
                return;
            }
            if (DrawEskinButton(new Rect(47, 173, 205, 34), "Торговый агент", !agentMining))
                agentMining = false;
            if (DrawEskinButton(new Rect(260, 173, 205, 34), "Наземная добыча", agentMining))
                agentMining = true;

            if (agentMining)
                DrawAgentMining();
            else
                DrawAgentTrade();

            if (pendingAgent != null && !agentSending
                && DrawEskinButton(new Rect(47, 360, 232, 33), "Сверить поручение"))
                StartCoroutine(SubmitAgent());
            else if (agentMessage != null)
                GUI.Label(new Rect(47, 360, 418, 32), agentMessage, eskinDim);
            if (DrawEskinButton(new Rect(492, 173, 176, 33), "Последние", !agentHistoryOpen) && agentHistoryOpen)
                SwitchAgentHistory(false);
            if (DrawEskinButton(new Rect(675, 173, 277, 33), "Журнал поручений", agentHistoryOpen) && !agentHistoryOpen)
                SwitchAgentHistory(true);

            if (agentHistoryOpen)
                DrawAgentArchive();
            else
                DrawAgentHistory();
        }

        private void DrawAgentTrade()
        {
            var ships = agentSnapshot.ships ?? Array.Empty<ArrivalServer.EskinAgentShip>();
            var offers = agentSnapshot.offers ?? Array.Empty<ArrivalServer.EskinAgentOffer>();
            GUI.Label(new Rect(47, 209, 418, 24), $"Склад «Меридиана» · баланс {agentSnapshot.credits} кр.", eskinDim);
            if (ships.Length == 0 || offers.Length == 0)
            {
                GUI.Label(new Rect(47, 245, 418, 53), ships.Length == 0
                    ? "Нужен пристыкованный торговый корабль." : "На складе станции нет доступных лотов.", eskinText);
                return;
            }
            int shipIndex = Math.Max(0, Array.FindIndex(ships, x => x.shipId == agentShipId));
            var ship = ships[shipIndex];
            if (DrawEskinButton(new Rect(47, 237, 418, 31), $"{ship.displayName} · {ShortAgentId(ship.shipId)}  ›"))
                ship = ships[(shipIndex + 1) % ships.Length];
            agentShipId = ship.shipId;

            int offerIndex = Math.Max(0, Array.FindIndex(offers, x => x.listingId == agentListingId));
            var offer = offers[offerIndex];
            if (DrawEskinButton(new Rect(47, 272, 418, 32), $"{offer.itemName} × {offer.quantity} · {offer.priceCredits} кр.  ›"))
                offer = offers[(offerIndex + 1) % offers.Length];
            agentListingId = offer.listingId;
            if (pendingAgent == null && !agentSending && agentSnapshot.credits >= offer.priceCredits
                && DrawEskinButton(new Rect(47, 315, 418, 35), $"Поручить покупку · до {offer.priceCredits} кр."))
                QueueAgent(new ArrivalServer.EskinAgentCommand
                {
                    action = "TRADE_BUY", shipId = ship.shipId, listingId = offer.listingId, maxCredits = offer.priceCredits
                });
        }

        private void DrawAgentMining()
        {
            var deposits = agentSnapshot.deposits ?? Array.Empty<ArrivalServer.EskinAgentDeposit>();
            GUI.Label(new Rect(47, 209, 418, 24), "Новая Эдем · добыча на склад мастерской", eskinDim);
            if (!agentSnapshot.miningPermit)
            {
                GUI.Label(new Rect(47, 239, 418, 27), "Требуется разрешение на добычу", eskinText);
                GUI.Label(new Rect(47, 267, 418, 40),
                    "Разрешение выдаёт инспектор Ная в земельном бюро Стартовой долины. Стоимость покажет бюро.", eskinDim);
                if (CanRouteToLandOffice)
                {
                    if (DrawEskinButton(new Rect(47, 315, 418, 35), "Проложить маршрут к земельному бюро", true))
                        RouteToLandOffice();
                }
                else
                    GUI.Label(new Rect(47, 315, 418, 35), "Вернитесь в Стартовую долину, чтобы посетить бюро.", eskinDim);
                return;
            }
            if (deposits.Length == 0)
            {
                GUI.Label(new Rect(47, 245, 418, 55), "Нет доступных месторождений с запасом.", eskinText);
                return;
            }
            var crew = agentSnapshot.miningCrew;
            if (crew == null)
            {
                GUI.Label(new Rect(47, 242, 418, 55), "Наём бригады недоступен. Самостоятельная добыча — во вкладке «Производство».", eskinText);
                return;
            }
            GUI.Label(new Rect(47, 234, 418, 25), $"{crew.name} · {crew.creditsPerPu:N0} кр./PU · оплата после добычи", eskinDim);
            int index = Math.Max(0, Array.FindIndex(deposits, x => x.depositId == agentDepositId));
            var deposit = deposits[index];
            if (DrawEskinButton(new Rect(47, 261, 418, 30), $"{deposit.oreName} · запас {deposit.remainingPu} PU  ›", false, eskinTabStyle))
                deposit = deposits[(index + 1) % deposits.Length];
            agentDepositId = deposit.depositId;
            GUI.Label(new Rect(47, 297, 313, 24), $"Объём, PU · баланс {agentSnapshot.credits:N0} кр.", eskinDim);
            agentQuantity = GUI.TextField(new Rect(365, 295, 100, 28), agentQuantity, 9, eskinField);
            bool valid = int.TryParse(agentQuantity, out int quantity) && quantity > 0 && quantity <= deposit.remainingPu;
            long cost = valid ? quantity * crew.creditsPerPu : 0;
            var hireArea = new Rect(47, 326, 418, 31);
            if (agentSnapshot.miningCrewBusy || !valid || cost <= 0 || agentSnapshot.credits < cost)
                GUI.Label(hireArea, agentSnapshot.miningCrewBusy ? "Бригада занята. Дождитесь окончания работ."
                    : !valid ? "Укажите объём в пределах запаса." : "Недостаточно кредитов для найма.", eskinDim);
            else if (pendingAgent == null && !agentSending
                && DrawEskinButton(hireArea, $"Нанять бригаду · {cost:N0} кр.", true))
                QueueAgent(new ArrivalServer.EskinAgentCommand
                {
                    action = "MINE_SURFACE", depositId = deposit.depositId, quantityPu = quantity,
                    contractorId = crew.id, maxCredits = cost
                });
        }

        private void RouteToLandOffice()
        {
            var office = edenSites.Find(site => site.Id == LandOfficeId);
            if (office == null)
                return;
            miningPermitRouteCharacter = worldCharacterId;
            miningPermitReturnSection = eskinSection;
            edenDestination = office;
            routeAnchor = null;
            CloseEskin();
        }

        private void ReturnToAgentMining()
        {
            miningPermitRouteCharacter = null;
            if (miningPermitReturnSection == EskinSection.Production)
            {
                OpenEskin(EskinSection.Production);
                shipyardIndustryOpen = true;
                RefreshShipyard();
                return;
            }
            agentSnapshot = null;
            agentReadFailed = false;
            OpenEskin(EskinSection.Contracts);
            OpenEskinAgents();
            agentMining = true;
        }

        private void SwitchAgentHistory(bool open)
        {
            agentHistoryOpen = open;
            agentHistoryGeneration++;
            agentHistory = null;
            agentHistoryBack.Clear();
            agentHistoryBefore = null;
            agentHistoryScroll = Vector2.zero;
            agentHistoryLoading = agentHistoryFailed = false;
            if (open)
                StartCoroutine(LoadAgentHistory(null, 0));
        }

        private IEnumerator LoadAgentHistory(string before, int direction)
        {
            agentHistoryLoading = true;
            agentHistoryFailed = false;
            int generation = agentHistoryGeneration;
            string character = agentCharacter;
            ArrivalServer.EskinAgentHistory page = null;
            yield return ArrivalServer.ReadEskinAgentHistory(character, before, value => page = value);

            if (generation != agentHistoryGeneration)
                yield break;
            agentHistoryLoading = false;
            if (character != worldCharacterId || !ArrivalServer.SignedIn)
                yield break;
            if (page?.orders == null)
            {
                agentHistoryFailed = true;
                yield break;
            }

            if (direction > 0)
                agentHistoryBack.Push(agentHistoryBefore);
            else if (direction < 0 && agentHistoryBack.Count > 0)
                agentHistoryBack.Pop();
            else
                agentHistoryBack.Clear();
            agentHistoryBefore = before;
            agentHistoryScroll = Vector2.zero;
            agentHistory = page;
        }

        private void DrawAgentArchive()
        {
            var orders = agentHistory?.orders;
            if (orders?.Length > 0)
                DrawAgentRows(orders, true);
            else
                GUI.Label(new Rect(492, 223, 450, 28), agentHistoryLoading ? "Загружаем журнал…"
                    : agentHistoryFailed ? "Журнал временно недоступен." : "Завершённых поручений пока нет.", eskinDim);

            if (agentHistoryLoading)
                return;
            if (agentHistoryBack.Count > 0 && DrawEskinButton(new Rect(492, 360, 132, 32), "‹ Новее"))
                StartCoroutine(LoadAgentHistory(agentHistoryBack.Peek(), -1));
            if (!agentHistoryLoading && DrawEskinButton(new Rect(629, 360, 168, 32),
                agentHistoryFailed ? "Повторить запрос" : "Обновить журнал"))
                StartCoroutine(LoadAgentHistory(null, 0));
            if (!agentHistoryLoading && !string.IsNullOrEmpty(agentHistory?.nextBefore)
                && DrawEskinButton(new Rect(802, 360, 150, 32), "Старше ›"))
                StartCoroutine(LoadAgentHistory(agentHistory.nextBefore, 1));
        }

        private void DrawAgentHistory()
        {
            var orders = agentSnapshot.orders ?? Array.Empty<ArrivalServer.EskinAgentOrder>();
            if (orders.Length == 0)
            {
                GUI.Label(new Rect(492, 221, 450, 30), "Поручений пока нет.", eskinDim);
                return;
            }
            DrawAgentRows(orders, false);
        }

        private void DrawAgentRows(ArrivalServer.EskinAgentOrder[] orders, bool archived)
        {
            int height = archived ? 120 : 76;
            int viewport = archived ? 141 : 182;
            agentHistoryScroll = GUI.BeginScrollView(new Rect(487, 211, 465, viewport), agentHistoryScroll,
                new Rect(0, 0, 436, Math.Max(viewport, orders.Length * height)));
            for (int i = 0; i < orders.Length; i++)
            {
                var order = orders[i];
                var command = order.command;
                int y = i * height;
                bool trade = command?.action == "TRADE_BUY";
                string name = trade ? $"Торговый агент · {ShortAgentId(command.shipId)}" : order.miningCrew?.name ?? "Наземная добыча";
                string state = order.state switch { "QUEUED" => "в очереди", "COMPLETED" => "выполнено", _ => "отклонено" };
                GUI.Label(new Rect(4, y, 428, 25), $"{name} · {state}", eskinText);
                int detailY = y + 26;
                if (archived && command != null)
                {
                    string intent = trade ? $"Лот {ShortAgentId(command.listingId)} · лимит {command.maxCredits} кр."
                        : $"{command.depositId} · заказано {command.quantityPu} PU";
                    GUI.Label(new Rect(4, detailY, 428, 22), intent, eskinDim);
                    detailY += 22;
                }

                bool completed = order.state == "COMPLETED" && order.receipt != null;
                string detail = completed
                    ? $"{order.receipt.itemName} × {order.receipt.quantity}" + (trade ? "" : " PU")
                        + (order.receipt.spentCredits > 0 ? $" · {order.receipt.spentCredits} кр." : "")
                    : order.state == "FAILED" ? AgentError(order.error) : "Ожидает серверного тика";
                GUI.Label(new Rect(4, detailY, 428, 23), detail, eskinDim);
                if (completed)
                    GUI.Label(new Rect(4, detailY + 23, 428, 22), MarketLocation(order.receipt.locationId)
                        ?? order.receipt.locationId, eskinDim);
                if (archived && DateTimeOffset.TryParse(order.completedAt, CultureInfo.InvariantCulture,
                        DateTimeStyles.None, out var completedAt))
                    GUI.Label(new Rect(4, y + 95, 428, 21), completedAt.ToLocalTime().ToString("dd.MM.yyyy HH:mm"), eskinDim);
            }
            GUI.EndScrollView();
        }

        private static string ShortAgentId(string id) => id?.Length > 8 ? id[..8] : id ?? "";

        private static string AgentError(string error) => error switch
        {
            "agent-busy" => "У агента уже есть поручение.",
            "agent-trade-ship-unavailable" => "Торговый корабль недоступен.",
            "agent-station-lot-unavailable" or "goods-listing-unavailable" => "Лот недоступен.",
            "agent-price-limit" => "Цена выше подтверждённого лимита.",
            "insufficient-credits" => "Недостаточно кредитов.",
            "permit-required" => "Оформите разрешение у Наи в земельном бюро.",
            "mining-crew-required" => "Обновите список исполнителей и выберите бригаду.",
            "mining-crew-busy" => "Бригада Романа выполняет другой заказ.",
            "mining-fee-unavailable" => "Расчёт с бригадой сейчас недоступен.",
            "deposit-inaccessible" => "Месторождение закрыто.",
            "deposit-exhausted" => "Недостаточно запаса месторождения.",
            "quota-exhausted" => "Дневная квота исчерпана.",
            "production-site-unconfigured" => "Склад мастерской не настроен.",
            _ => "Сервер отклонил поручение."
        };
    }
}
