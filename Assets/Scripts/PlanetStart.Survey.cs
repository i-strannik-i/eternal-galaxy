using System;
using System.Collections;
using EternalGalaxy.World.Orbital;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EternalGalaxy
{
    public sealed partial class PlanetStart
    {
        private bool surveySceneOpen;
        private bool SurveyOverlayOpen => eskinOpen || kernPanel || meridianEgoOpen;

        private void SuspendFlightView()
        {
            surveySceneOpen = true;
            view.enabled = false;
            if (dockedHangar != null)
                dockedHangar.Camera.enabled = false;
        }

        private void RestoreFlightView()
        {
            surveySceneOpen = false;
            view.enabled = dockedHangar == null;
            if (dockedHangar != null)
                dockedHangar.Camera.enabled = true;
        }

        private IEnumerator OpenOrbitalTerrain()
        {
            if (surveySceneOpen || MeridianFreightActive)
                yield break;

            SuspendFlightView();
            var load = SceneManager.LoadSceneAsync(NewEdenOrbitalVisualSlice.SceneName, LoadSceneMode.Additive);
            if (load == null)
            {
                RestoreFlightView();
                yield break;
            }
            yield return load;
            Scene scene = SceneManager.GetSceneByName(NewEdenOrbitalVisualSlice.SceneName);
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.TryGetComponent(out NewEdenOrbitalVisualSlice slice))
                {
                    activePlanetSurvey = slice;
                    slice.SetTravelActions(OpenKernDispatcher, () => ActiveKernJourney);
                    slice.SetSurfaceActions(ChangeKernSurfaceMode, () => kernState?.surfaceVisit);
                    slice.AttachEskin(() => SurveyOverlayOpen, DrawSurveyEskin, KernPlace);
                    slice.SetReturnAction(() =>
                    {
                        kernTracking = false;
                        StartCoroutine(CloseOrbitalTerrain(scene));
                    });
                    yield return null;
                    yield break;
                }
            }

            yield return CloseOrbitalTerrain(scene);
        }

        private IEnumerator CloseOrbitalTerrain(Scene scene)
        {
            activePlanetSurvey = null;
            yield return SceneManager.UnloadSceneAsync(scene);
            RestoreFlightView();
        }

        private IEnumerator LeavePlanetSurvey(Action next)
        {
            kernTracking = false;
            yield return CloseOrbitalTerrain(activePlanetSurvey.gameObject.scene);
            next();
        }

        private void OpenSystemSurvey() => OpenSystemSurveyAt(false);

        private void OpenSystemSurveyAt(bool station)
        {
            if (surveySceneOpen || MeridianFreightActive)
                return;

            SuspendFlightView();
            var root = new GameObject("Helios server survey");
            activeSystemSurvey = root.AddComponent<HeliosSurvey>();
            activeSystemSurvey.Initialize(() =>
            {
                activeSystemSurvey = null;
                kernTracking = false;
                RestoreFlightView();
            }, () =>
            {
                activeSystemSurvey = null;
                kernTracking = false;
                RestoreFlightView();
                StartCoroutine(OpenOrbitalTerrain());
            }, () =>
            {
                activeSystemSurvey = null;
                kernTracking = false;
                OpenMeridianHangarPreview();
            }, station, !ArrivalServer.SignedIn);
            activeSystemSurvey.AttachCourier(() => ActiveKernJourney, CargoLocation);
            activeSystemSurvey.AttachEskin(() => SurveyOverlayOpen, DrawSurveyEskin);
            activeSystemSurvey.AttachFlightOrders(SurveySpaceActions, ExecuteSurveySpaceAction, InactiveSurveyManeuvers);
        }
        private void DrawExplorationMenu()
        {
            DrawHudCard(new Rect(24f, 24f, 300f, 69f), Aqua);
            GUI.Label(new Rect(36f, 28f, 276f, 25f), "Обзор мира", dialogueTitle);
            if (DrawHudButton(new Rect(36f, 54f, 276f, 27f), "Города Новой Эдем"))
            {
                LoadKernCities();
                edenCitiesOpen = true;
                edenCitiesScroll = Vector2.zero;
            }
        }

        private bool meridianEgoOpen;
        private EskinSection? meridianReturnSection;
        private bool meridianBusy;
        private ArrivalServer.MeridianShipStatus[] meridianShips;
        private string meridianMessage;
        private Vector2 meridianScroll;

        private void OpenMeridianEgo()
        {
            meridianReturnSection = eskinOpen ? eskinSection : (EskinSection?)null;
            if (eskinOpen)
                CloseEskin();
            meridianEgoOpen = true;
            if (!meridianBusy)
                StartCoroutine(RefreshMeridianEgo());
        }

        private void CloseMeridianEgo()
        {
            meridianEgoOpen = false;
            var origin = meridianReturnSection;
            meridianReturnSection = null;
            if (origin is { } section)
            {
                eskinSection = section;
                eskinOpen = true;
            }
        }

        private IEnumerator RefreshMeridianEgo()
        {
            meridianBusy = true;
            yield return ArrivalServer.ReadMeridianShips(worldCharacterId, result => meridianShips = result);
            meridianBusy = false;
        }

        private IEnumerator SendMeridianOrder(string ship, bool departure)
        {
            meridianBusy = true;
            if (departure)
                SetMeridianAutoDockSuppressed(ship, true);
            yield return ArrivalServer.SendMeridianOrder(worldCharacterId, ship, null, departure,
                (order, error, uncertain) =>
                {
                    meridianMessage = order != null
                        ? $"EGO · реестр подтвердил · {DockingStatus(order.status)}"
                        : $"Ответ сервера · {error}";
                });
            yield return RefreshMeridianEgo();
        }

        private static string DockingStatus(string status) => status switch
        {
            "QUEUED" => "в очереди",
            "RESERVED" => "слот зарезервирован",
            "APPROACHING" => "подход",
            "DOCKED" => "пристыкован",
            "DEPARTING" => "отстыковка",
            "DEPARTED" => "отошёл",
            null or "" => "нет активной заявки",
            _ => status
        };

        private static string MeridianBerthLabel(string berth) =>
            berth != null && berth.StartsWith("VIRTUAL-", StringComparison.Ordinal)
                ? "Вирт. причал " + berth.Substring(8, Math.Min(8, berth.Length - 8))
                : berth;

        private void DrawMeridianEgo()
        {
            DrawHudCard(new Rect(173, 100, 654, 400), Aqua);
            GUI.Label(new Rect(190, 110, 397, 27), "Реестр «Меридиана»", dialogueTitle);
            bool escape = Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape;
            if (DrawHudButton(new Rect(728, 110, 84, 29), "Назад") || escape)
            {
                if (escape)
                    Event.current.Use();
                CloseMeridianEgo();
                return;
            }

            bool wasEnabled = GUI.enabled;
            GUI.enabled = wasEnabled && !meridianBusy;
            if (DrawHudButton(new Rect(601, 110, 116, 29), "Обновить"))
                StartCoroutine(RefreshMeridianEgo());
            GUI.enabled = wasEnabled;
            if (meridianShips == null || meridianShips.Length == 0)
                GUI.Label(new Rect(190, 155, 617, 40), meridianBusy ? "Читаю реестр…" :
                    meridianShips == null ? "Реестр недоступен." : "У персонажа нет кораблей в реестре.", dialogueText);
            else
            {
                const int rowHeight = 76;
                meridianScroll = GUI.BeginScrollView(new Rect(190, 152, 620, 280), meridianScroll,
                    new Rect(0, 0, 600, Mathf.Max(280, rowHeight * meridianShips.Length)));
                for (int i = 0; i < meridianShips.Length; i++)
                {
                    var item = meridianShips[i];
                    var ship = item.ship;
                    var order = item.ActiveOrder;
                    int y = i * rowHeight;
                    GUI.Label(new Rect(0, y, 427, 27), ship.displayName, dialogueTitle);
                    GUI.Label(new Rect(0, y + 27, 429, 26),
                        $"{ship.locationId} · {DockingStatus(order?.status)}", hudCaption);
                    string id = ship.id ?? "";
                    if (id.Length > 8)
                        id = id[..8];
                    string berth = MeridianBerthLabel(order?.berthId);
                    GUI.Label(new Rect(0, y + 50, 429, 22), string.IsNullOrEmpty(berth) ? id : $"{id} · {berth}", hudSmall);
                    if (order?.status == "QUEUED" && order.queuePosition > 0)
                        GUI.Label(new Rect(446, y + 30, 147, 23), $"Очередь · {order.queuePosition}", hudSmall);
                    GUI.enabled = wasEnabled && !meridianBusy &&
                        !(MeridianFreightActive && ship.id == kernState.shipId) && ship.id != freightDockedShip;
                    if (order?.status == "DOCKED" && DrawHudButton(new Rect(446, y + 8, 151, 34), "Отстыковаться"))
                        StartCoroutine(SendMeridianOrder(ship.id, true));
                    else if (order == null && string.Equals(ship.locationId, KernNetwork.Meridian, StringComparison.OrdinalIgnoreCase))
                    {
                        string egoStatus = IsMeridianAutoDockSuppressed(ship.id) ? "Ожидает выхода" :
                            !string.Equals(ship.operationalStatus, "OPERATIONAL", StringComparison.OrdinalIgnoreCase)
                                ? "Корабль не готов" :
                            string.Equals(ship.locationKind, "TRANSIT", StringComparison.OrdinalIgnoreCase)
                                ? "Завершает перелёт" : "EGO · автоподход";
                        GUI.Label(new Rect(446, y + 8, 151, 34), egoStatus, hudSmall);
                    }
                    GUI.enabled = wasEnabled;
                }
                GUI.EndScrollView();
            }
            GUI.Label(new Rect(190, 445, 617, 36), meridianMessage, hudCaption);
        }

    }
}
