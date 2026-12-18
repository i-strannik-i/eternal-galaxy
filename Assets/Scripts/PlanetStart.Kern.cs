using System;
using System.Collections;
using EternalGalaxy.World.Cities;
using EternalGalaxy.World.Orbital;
using UnityEngine;

namespace EternalGalaxy
{
    public sealed partial class PlanetStart
    {
        private KernOfflineService offlineKern;
        private KernServiceState kernState;
        private CityDefinition[] kernCities;
        private NewEdenOrbitalVisualSlice activePlanetSurvey;
        private HeliosSurvey activeSystemSurvey;
        private bool kernPanel, kernBusy, kernTracking, kernManualFlight;
        private EskinSection? kernReturnSection;
        private string kernError, kernDestination;
        private ArrivalServer.KernDispatch pendingKernDispatch;
        private Vector2 kernScroll;

        private bool IsLocalKern => ArrivalServer.OfflineMode || string.IsNullOrEmpty(worldCharacterId);
        private KernJourney ActiveKernJourney => cargoJourney ?? (kernTracking ? kernState?.trip : null);
        private static long KernNow => DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        private void OpenKernDispatcher(string suggested = null)
        {
            if (MeridianFreightActive)
                return;
            kernReturnSection = eskinOpen ? eskinSection : (EskinSection?)null;
            if (eskinOpen)
                CloseEskin();
            LoadKernCities();
            kernPanel = true;
            cargoPanel = false;
            surfaceFreightPanel = false;
            kernError = null;
            if (suggested != KernNetwork.Valley || kernState?.locationId != KernNetwork.Valley)
                kernDestination = suggested;
            if (!kernBusy)
                StartCoroutine(KernRequest(null));
        }

        private void CloseKernDispatcher()
        {
            kernPanel = cargoPanel = surfaceFreightPanel = false;
            var origin = kernReturnSection;
            kernReturnSection = null;
            if (origin is { } section)
            {
                eskinSection = section;
                eskinOpen = true;
                if (section == EskinSection.Contracts)
                    StartEskinContractsRefresh();
            }
        }

        private void OpenKernShipyard()
        {
            kernPanel = cargoPanel = surfaceFreightPanel = false;
            kernReturnSection = null;
            OpenEskin(EskinSection.Assets);
            OpenEskinShipyard();
        }

        private void LoadKernCities() => kernCities ??= JsonUtility.FromJson<CityRegistryAsset>(
            Resources.Load<TextAsset>("World/new_eden_city_registry_0_1").text).cities;

        private IEnumerator KernRequest(string operation, ArrivalServer.KernDispatch request = null)
        {
            kernBusy = true;
            kernError = null;
            if (IsLocalKern)
            {
                offlineKern ??= new KernOfflineService();
                offlineKern.Refresh(KernNow);
                if (operation == "claim")
                    offlineKern.Claim();
                if (operation == "dispatch")
                    kernError = offlineKern.Dispatch(request.destination, request.cargo, KernNow);
                if (operation == "surface")
                    kernError = offlineKern.ChangeSurfaceMode(request);
                kernState = offlineKern.State;
            }
            else
            {
                yield return ArrivalServer.ExchangeKern(worldCharacterId, operation, request, (state, error) =>
                {
                    if (state != null)
                        kernState = state;
                    kernError = error;
                });
            }
            kernBusy = false;
            if (operation == "dispatch" && kernError == null)
            {
                pendingKernDispatch = null;
                FollowKernJourney();
            }
        }

        private void DispatchKern(bool cargo)
        {
            if (pendingKernDispatch == null || pendingKernDispatch.destination != kernDestination ||
                pendingKernDispatch.cargo != cargo || !string.IsNullOrEmpty(pendingKernDispatch.itemId))
                pendingKernDispatch = new ArrivalServer.KernDispatch
                {
                    requestId = Guid.NewGuid().ToString("D"), cargo = cargo, destination = kernDestination
                };
            StartCoroutine(KernRequest("dispatch", pendingKernDispatch));
        }

        private void FollowKernJourney()
        {
            kernPanel = false;
            if (!kernTracking && (kernState?.trip?.Active == true || CanResumeMeridianFreight))
            {
                kernTracking = true;
                StartCoroutine(TrackKernJourney());
            }
        }

        private IEnumerator TrackKernJourney()
        {
            while (kernTracking && kernState?.trip is { } trip)
            {
                if (IsMeridianFreightLeg(trip))
                {
                    yield return FlyMeridianFreight(trip);
                    yield break;
                }
                if (!trip.Active)
                    break;
                bool orbital = KernNetwork.IsOrbital(trip.legFrom) || KernNetwork.IsOrbital(trip.legTo);
                if (orbital)
                {
                    CloseKernOverflight();
                    if (activePlanetSurvey != null)
                        yield return CloseOrbitalTerrain(activePlanetSurvey.gameObject.scene);
                    if (activeSystemSurvey == null)
                        OpenSystemSurvey();
                }
                else
                {
                    CloseKernSystemView();
                    CloseKernOverflight();
                    if (activePlanetSurvey == null)
                        yield return OpenOrbitalTerrain();
                    if (trip.freight != null && trip.status != "IN_TRANSIT")
                        activePlanetSurvey?.ShowKernTerminal(trip);
                    else
                        activePlanetSurvey?.CloseSettlement();
                }

                yield return new WaitForSecondsRealtime(.8f);
                if (kernTracking && !kernBusy)
                    yield return KernRequest(null);
            }

            CloseKernOverflight();
            if (!kernTracking)
                yield break;
            kernTracking = false;
            if (kernState?.trip?.status != "ARRIVED")
                yield break;

            string destination = kernState.locationId;
            if (kernState.trip.freight != null)
            {
                if (activePlanetSurvey == null)
                    yield return OpenOrbitalTerrain();
                activePlanetSurvey?.ShowKernTerminal(kernState.trip);
                AddSystemLine($"Товар принят в {KernPlace(destination)}.");
                yield break;
            }
            AddSystemLine("«Керн» прибыл. " + (kernState.trip.cargo ? "Контейнер принят терминалом." : "Рейс завершён."));
            if (KernNetwork.IsOrbital(destination))
            {
                if (activePlanetSurvey != null)
                    yield return CloseOrbitalTerrain(activePlanetSurvey.gameObject.scene);
                if (activeSystemSurvey == null)
                    OpenSystemSurvey();
                activeSystemSurvey?.InspectFreightTerminal(destination);
                yield break;
            }

            CloseKernSystemView();
            if (destination == KernNetwork.Valley && !inAcademyFlight)
            {
                if (activePlanetSurvey != null)
                    yield return CloseOrbitalTerrain(activePlanetSurvey.gameObject.scene);
                ArriveAtSpaceport();
                Follow(true);
                yield break;
            }
            if (activePlanetSurvey == null)
                yield return OpenOrbitalTerrain();
            activePlanetSurvey?.ShowKernTerminal(kernState.trip);
        }

        private IEnumerator RestoreKernSurfaceVisit()
        {
            if (IsLocalKern && !ArrivalServer.OfflineMode)
                yield break;
            yield return KernRequest(null);
            if (!string.IsNullOrEmpty(kernState?.surfaceVisit?.tripId))
                yield return OpenLandedKern();
        }

        private IEnumerator OpenLandedKern()
        {
            if (kernState?.trip is not { status: "ARRIVED" } trip || KernNetwork.IsOrbital(trip.destination))
                yield break;
            kernPanel = surfaceFreightPanel = false;
            if (activePlanetSurvey == null)
                yield return OpenOrbitalTerrain();
            activePlanetSurvey?.ShowKernTerminal(trip);
        }

        private void ChangeKernSurfaceMode(string trip, string action, float x, float z)
        {
            if (!kernBusy && kernState?.trip?.id == trip)
                StartCoroutine(KernRequest("surface", new ArrivalServer.KernDispatch
                    { tripId = trip, action = action, x = x, z = z }));
        }

        private void CloseKernSystemView()
        {
            if (activeSystemSurvey == null)
                return;
            var survey = activeSystemSurvey;
            activeSystemSurvey = null;
            survey.gameObject.SetActive(false);
            Destroy(survey.gameObject);
            RestoreFlightView();
        }

        private string KernPlace(string id)
        {
            if (id == KernNetwork.Meridian)
                return "Орбита «Меридиана»";
            if (id == KernNetwork.Selena)
                return "Орбита Селены-II";
            if (id == "ONBOARD")
                return "на борту";
            if (id == null)
                return "—";
            return Array.Find(kernCities ?? Array.Empty<CityDefinition>(), city => city.id == id)?.displayName ?? id;
        }

        private void DrawKernPanel()
        {
            if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape)
            {
                if (surfaceFreightPanel || cargoPanel)
                    surfaceFreightPanel = cargoPanel = false;
                else
                    CloseKernDispatcher();
                Event.current.Use();
                return;
            }
            if (surfaceFreightPanel)
            {
                DrawSurfaceFreightPanel();
                return;
            }
            if (cargoPanel && !IsLocalKern)
            {
                DrawProducedCargo();
                return;
            }

            bool issued = !string.IsNullOrEmpty(kernState?.shipId) && kernState.shipStatus != "DESTROYED";
            bool waitingForShip = !issued && kernState?.starterClaimRequiresProduction == true && !kernState.canBindProducedKern;
            bool showCargo = !IsLocalKern && kernState != null && !waitingForShip;
            float backWidth = kernReturnSection.HasValue ? 84 : 34;
            float backX = 734 - backWidth;
            float cargoX = backX - 119;
            DrawHudCard(new Rect(342, 34, 406, 418), Aqua);
            GUI.Label(new Rect(356, 44, (showCargo ? cargoX : backX) - 361, 31),
                IsLocalKern ? "Керн · офлайн-стенд" : "Рейсы «Керна»", dialogueTitle);
            if (DrawHudButton(new Rect(backX, 44, backWidth, 31), kernReturnSection.HasValue ? "Назад" : "×"))
            {
                CloseKernDispatcher();
                return;
            }

            if (showCargo && DrawHudButton(new Rect(cargoX, 44, 114, 31), "Свой груз"))
            {
                OpenProducedCargo();
                return;
            }

            if (kernBusy)
                GUI.Label(new Rect(356, 75, 378, 26), "Обновление…", hudCaption);
            if (kernError != null)
                GUI.Label(new Rect(356, 394, 378, 42), KernErrorText(kernError), hudSmall);

            if (kernState == null)
            {
                if (!kernBusy && DrawHudButton(new Rect(356, 115, 378, 32), "Повторить подключение"))
                    StartCoroutine(KernRequest(null));
                return;
            }

            if (!issued)
            {
                if (waitingForShip)
                {
                    const string instruction = "Для первого рейса нужен зарегистрированный «Керн». Закажите корпус или проверьте производство на верфи.";
                    float height = MeasureHudText(instruction, 378, dialogueText);
                    GUI.Label(new Rect(356, 103, 378, height), instruction, dialogueText);
                    if (DrawHudButton(new Rect(356, 115 + height, 378, 36), "К чертежам и заказам", true))
                    {
                        OpenKernShipyard();
                        return;
                    }
                    if (!kernBusy && DrawHudButton(new Rect(356, 160 + height, 378, 33), "Обновить статус корабля"))
                        StartCoroutine(KernRequest(null));
                    return;
                }
                if (kernState.canBindProducedKern)
                {
                    const string instruction = "«Керн» зарегистрирован. Откройте «Свой груз» для первого рейса или подключите корабль к наземным перевозкам.";
                    float height = MeasureHudText(instruction, 378, dialogueText);
                    GUI.Label(new Rect(356, 103, 378, height), instruction, dialogueText);
                    if (!kernBusy && DrawHudButton(new Rect(356, 115 + height, 378, 36), "Подключить к наземным рейсам"))
                        StartCoroutine(KernRequest("claim"));
                    return;
                }
                GUI.Label(new Rect(356, 105, 378, 50), "Первый промышленный корабль. Замена после подтверждённой потери бесплатна.", dialogueText);
                if (!kernBusy && DrawHudButton(new Rect(356, 168, 378, 36), "Получить «Керн» · 0 кр.", true))
                    StartCoroutine(KernRequest("claim"));
                return;
            }

            if (!kernBusy)
                GUI.Label(new Rect(356, 75, 378, 26), "Положение · " + KernPlace(kernState.locationId), hudCaption);
            GUI.Label(new Rect(356, 102, 378, 24),
                $"Контейнер · {KernPlace(kernState.cargoLocation)}  |  Доставок: {kernState.deliveries}", hudSmall);
            if (kernState.trip?.Active == true)
            {
                GUI.Label(new Rect(356, 133, 378, 29), $"{KernPlace(kernState.trip.legFrom)} → {KernPlace(kernState.trip.legTo)}", hudCaption);
                if (DrawHudButton(new Rect(356, 172, 378, 34), "Камера рейса", true))
                    FollowKernJourney();
                if (!kernBusy && DrawHudButton(new Rect(356, 215, 378, 33), "Обновить статус"))
                    StartCoroutine(KernRequest(null));
                return;
            }

            if (kernState.trip is { status: "ARRIVED" } landed && !KernNetwork.IsOrbital(landed.destination) && !kernBusy
                && DrawHudButton(new Rect(356, 377, 378, 31), "К посадочной площадке"))
            {
                StartCoroutine(OpenLandedKern());
                return;
            }
            if (CanResumeMeridianFreight && !kernBusy &&
                DrawHudButton(new Rect(356, 377, 378, 31), "Камера подлёта к «Меридиану»"))
            {
                FollowKernJourney();
                return;
            }
            var viewport = new Rect(356, 132, 378, 184);
            kernScroll = GUI.BeginScrollView(viewport, kernScroll, new Rect(0, 0, 355, (kernCities.Length + 2) * 32));
            for (int i = 0; i < kernCities.Length; i++)
                DrawKernStop(kernCities[i].id, i);
            DrawKernStop(KernNetwork.Meridian, kernCities.Length);
            DrawKernStop(KernNetwork.Selena, kernCities.Length + 1);
            GUI.EndScrollView();
            string[] route = KernNetwork.Plan(kernState.locationId, kernDestination);
            bool selectable = !kernBusy && route.Length > 1 && kernState.shipStatus == "OPERATIONAL";
            bool enabled = GUI.enabled;
            GUI.enabled = enabled && selectable;
            if (DrawHudButton(new Rect(356, 324, 183, 34), "Перелёт", true))
                DispatchKern(false);
            GUI.enabled = enabled && selectable && kernState.cargoLocation == kernState.locationId;
            if (DrawHudButton(new Rect(547, 324, 187, 34), "Доставить груз"))
                DispatchKern(true);
            GUI.enabled = enabled;
            if (route.Length > 1 && !CanResumeMeridianFreight)
            {
                GUI.Label(new Rect(356, 362, 378, 24), $"{KernPlace(kernDestination)} · {KernRouteSeconds(route)} с · участков: {route.Length - 1}", hudSmall);
            }
            if (IsLocalKern && !kernBusy)
            {
                if (!surveySceneOpen && !inAcademyFlight &&
                    DrawHudButton(new Rect(356, 409, 201, 31), "Планетарный полёт"))
                {
                    kernPanel = false;
                    StartKernTestFlight();
                }
                if (DrawHudButton(new Rect(566, 409, 168, 31), "Тест потери"))
                    offlineKern.SimulateLoss();
            }
            else if (!IsLocalKern && !kernBusy)
            {
                if (DrawHudButton(new Rect(356, 414, 183, 29), "Обновить"))
                    StartCoroutine(KernRequest(null));
                if (!KernNetwork.IsOrbital(kernState.locationId)
                    && DrawHudButton(new Rect(547, 414, 187, 29), "Товар по планете"))
                    surfaceFreightPanel = true;
            }
        }

        private static int KernRouteSeconds(string[] route)
        {
            int duration = 0;
            for (int i = 1; i < route.Length; i++)
                duration += KernNetwork.LegSeconds(route[i - 1], route[i]);
            return duration;
        }

        private void DrawKernStop(string id, int row)
        {
            bool enabled = GUI.enabled;
            GUI.enabled = enabled && id != kernState.locationId;
            if (DrawHudButton(new Rect(0, row * 32, 352, 29), KernPlace(id), id == kernDestination))
                kernDestination = id;
            GUI.enabled = enabled;
        }

        private static string KernErrorText(string code) => code switch
        {
            "kern-busy" => "Корабль занят. Откройте активный рейс или освободите причал.",
            "kern-cargo-unavailable" => "Контейнер находится в другом терминале.",
            "surface-freight-route" => "Для товара выберите другой терминал на Новой Эдем.",
            "cargo-hold-capacity" => "Товар не помещается в трюм «Керна».",
            "insufficient-resource" => "На складе отправления недостаточно товара.",
            "typed-cargo-item-unconfigured" => "Перевозка этого товара ещё не настроена.",
            "kern-route-unavailable" => "Выберите доступный терминал назначения.",
            "kern-not-operational" => "Корабль пока не готов к рейсу.",
            _ => "Операция пока не подтверждена. Обновите состояние и повторите."
        };

        private void StartKernTestFlight()
        {
            BeginValleyFlight();
        }
    }
}
