using System;
using System.Collections;
using System.Collections.Generic;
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
            activeSystemSurvey.AttachCourier(() => ActiveKernJourney, KernPlace);
            activeSystemSurvey.AttachEskin(() => SurveyOverlayOpen, DrawSurveyEskin);
            activeSystemSurvey.AttachFlightOrders(SurveySpaceActions, ExecuteSurveySpaceAction);
        }
        private void DrawExplorationMenu()
        {
            bool online = ArrivalServer.SignedIn && !string.IsNullOrEmpty(worldCharacterId);
            DrawHudCard(new Rect(24f, 24f, 300f, online ? 163f : 132f), Aqua);
            GUI.Label(new Rect(36f, 28f, 276f, 25f), "Обзор мира", dialogueTitle);
            if (DrawHudButton(new Rect(36f, 54f, 276f, 27f), "Новая Эдем с орбиты"))
                StartCoroutine(OpenOrbitalTerrain());
            if (DrawHudButton(new Rect(36f, 85f, 276f, 27f), "Гелиос в 3D"))
                OpenSystemSurvey();
            if (DrawHudButton(new Rect(36f, 116f, 276f, 27f), "Керн · города и перевозки"))
                OpenKernDispatcher();
            if (online && DrawHudButton(new Rect(36f, 147f, 276f, 27f), "EGO · Реестр «Меридиана»"))
                OpenMeridianEgo();
        }

        private bool meridianEgoOpen;
        private bool meridianBusy;
        private ArrivalServer.MeridianShipStatus[] meridianShips;
        private string meridianMessage;
        private Vector2 meridianScroll;
        private readonly Dictionary<string, string> pendingDockRequests = new();

        private void OpenMeridianEgo()
        {
            meridianEgoOpen = true;
            if (!meridianBusy)
                StartCoroutine(RefreshMeridianEgo());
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
            if (!pendingDockRequests.TryGetValue(ship, out string requestId) && !departure)
                pendingDockRequests.Add(ship, requestId = Guid.NewGuid().ToString("D"));

            yield return ArrivalServer.SendMeridianOrder(worldCharacterId, ship, requestId, departure,
                (order, error, uncertain) =>
                {
                    if (!departure && !uncertain)
                        pendingDockRequests.Remove(ship);
                    meridianMessage = order != null
                        ? $"Реестр принял заявку · {DockingStatus(order.status)}"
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

        private void DrawMeridianEgo()
        {
            DrawHudCard(new Rect(173, 100, 654, 400), Aqua);
            GUI.Label(new Rect(190, 110, 475, 27), "EGO · «Меридиан» · Серверный реестр", dialogueTitle);
            if (DrawHudButton(new Rect(784, 110, 28, 29), "×"))
            {
                meridianEgoOpen = false;
                return;
            }

            bool wasEnabled = GUI.enabled;
            GUI.enabled = wasEnabled && !meridianBusy;
            if (DrawHudButton(new Rect(658, 110, 116, 29), "Обновить"))
                StartCoroutine(RefreshMeridianEgo());
            GUI.enabled = wasEnabled;
            if (meridianShips == null || meridianShips.Length == 0)
                GUI.Label(new Rect(190, 155, 617, 40), meridianBusy ? "Читаю реестр…" :
                    meridianShips == null ? "Реестр недоступен." : "У персонажа нет кораблей в реестре.", dialogueText);
            else
            {
                meridianScroll = GUI.BeginScrollView(new Rect(190, 152, 620, 280), meridianScroll,
                    new Rect(0, 0, 600, Mathf.Max(280, 62 * meridianShips.Length)));
                for (int i = 0; i < meridianShips.Length; i++)
                {
                    var item = meridianShips[i];
                    var ship = item.ship;
                    var order = item.ActiveOrder;
                    int y = i * 62;
                    GUI.Label(new Rect(0, y, 427, 27), ship.displayName, dialogueTitle);
                    GUI.Label(new Rect(0, y + 27, 429, 26),
                        $"{ship.locationId} · {DockingStatus(order?.status)} {order?.berthId}", hudCaption);
                    if (order?.status == "QUEUED" && order.queuePosition > 0)
                        GUI.Label(new Rect(446, y + 30, 147, 23), $"Очередь · {order.queuePosition}", hudSmall);
                    GUI.enabled = wasEnabled && !meridianBusy &&
                        !(MeridianFreightActive && ship.id == kernState.shipId) && ship.id != freightDockedShip;
                    if (order?.status == "DOCKED" && DrawHudButton(new Rect(446, y + 8, 151, 34), "Отстыковаться"))
                        StartCoroutine(SendMeridianOrder(ship.id, true));
                    if (order == null && ship.locationKind == "SPACE" && ship.operationalStatus == "OPERATIONAL" &&
                        DrawHudButton(new Rect(446, y + 8, 151, 34), "Запросить слот"))
                        StartCoroutine(SendMeridianOrder(ship.id, false));
                    GUI.enabled = wasEnabled;
                }
                GUI.EndScrollView();
            }
            GUI.Label(new Rect(190, 445, 617, 36), meridianMessage, hudCaption);
        }

    }
}
