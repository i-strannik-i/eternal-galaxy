using System;
using System.Collections;
using UnityEngine;

namespace EternalGalaxy
{
    public sealed partial class PlanetStart
    {
        private const float FreightTransferSeconds = 10f;
        private const float FreightApproachSeconds = 9f;
        private const float FreightOrbitRadius = 172f;
        private const float FreightOrbitTurnRate = 18f;
        private static Vector3 FreightOrbitCenter => OrbitalDestinations[EdenIndex].Position;
        private static Vector3 FreightTransferStart => FreightOrbitCenter + new Vector3(110f, -72f, -270f);
        private static Vector3 FreightExitRadial =>
            Vector3.ProjectOnPlane(DockEntry - FreightOrbitCenter, Vector3.up).normalized;

        private string meridianFreightTrip, completedMeridianFreightTrip, freightDockedShip;
        private string freightDockStatus, freightDockMessage;
        private float freightOrbitAngle;
        private bool freightDockRequested;
        private bool MeridianFreightActive => meridianFreightTrip != null;
        private bool FreightOrbitReached => valleyFlightPhase is ValleyFlightPhase.FreightOrbit
            or ValleyFlightPhase.FreightApproach || dockTransit == DockTransit.Arrival;

        private static bool IsMeridianFreightLeg(KernJourney trip) =>
            trip.destination == KernNetwork.Meridian && trip.legFrom == KernNetwork.Valley &&
            trip.legTo == KernNetwork.Meridian && trip.status is "IN_TRANSIT" or "ARRIVED";

        private bool CanResumeMeridianFreight => kernState?.trip is { } trip && trip.status == "ARRIVED" &&
            IsMeridianFreightLeg(trip) && trip.id != completedMeridianFreightTrip &&
            kernState.shipStatus == "OPERATIONAL" && !inAcademyFlight;

        private IEnumerator FlyMeridianFreight(KernJourney trip)
        {
            CloseKernSystemView();
            CloseKernOverflight();
            if (activePlanetSurvey != null)
                yield return CloseOrbitalTerrain(activePlanetSurvey.gameObject.scene);
            if (!kernTracking)
                yield break;

            if (inAcademyFlight)
                EndAcademyFlight();
            if (hangarPreview)
            {
                hangarPreview = false;
                CloseDockedHangar(true);
            }
            ClosePlanetMap();
            eskinOpen = false;
            meridianEgoOpen = false;
            meridianFreightTrip = trip.id;
            freightDockRequested = false;
            freightDockStatus = null;
            freightDockMessage = "Рейс к «Меридиану»";
            BeginValleyFlight();

            string shipId = kernState.shipId;
            while (MeridianFreightActive)
            {
                if (!kernBusy && kernState.trip?.status == "IN_TRANSIT")
                    yield return KernRequest(null);
                if (kernState.trip?.id != trip.id || kernState.shipStatus != "OPERATIONAL" ||
                    kernState.trip.status == "LOST")
                {
                    EndAcademyFlight();
                    AddSystemLine("EGO · Рейс «Керна» прерван.");
                    break;
                }

                if (FreightOrbitReached && kernState.trip.status == "ARRIVED" && !meridianBusy &&
                    freightDockStatus != "DOCKED")
                    yield return UpdateFreightDocking(trip.id, shipId);

                if (freightDockStatus is "CANCELLED" or "DEPARTED")
                {
                    completedMeridianFreightTrip = trip.id;
                    EndAcademyFlight();
                    AddSystemLine("EGO · Заявка «Меридиана» закрыта.");
                    break;
                }
                yield return new WaitForSecondsRealtime(1.25f);
            }
            kernTracking = false;
        }

        private IEnumerator UpdateFreightDocking(string tripId, string shipId)
        {
            if (IsLocalKern)
            {
                freightDockStatus = freightDockRequested ? "DOCKED" : "APPROACHING";
                if (!freightDockRequested)
                    AnnounceFreightDockRequest();
                yield break;
            }

            meridianBusy = true;
            yield return ArrivalServer.ReadMeridianShips(worldCharacterId, result => meridianShips = result);
            if (meridianFreightTrip == tripId)
            {
                var item = Array.Find(meridianShips ?? Array.Empty<ArrivalServer.MeridianShipStatus>(),
                    entry => entry?.ship?.id == shipId);
                if (item?.ActiveOrder is { } existing)
                    freightDockStatus = existing.status;
                else if (item?.ship is { locationKind: "SPACE", locationId: KernNetwork.Meridian,
                    operationalStatus: "OPERATIONAL", stationPresence: "NONE" })
                {
                    if (!freightDockRequested)
                        AnnounceFreightDockRequest();
                    // The trip ID stays stable across retries and client restarts.
                    yield return ArrivalServer.SendMeridianOrder(worldCharacterId, shipId, tripId, false,
                        (order, error, uncertain) =>
                        {
                            if (meridianFreightTrip != tripId)
                                return;
                            freightDockStatus = order?.status;
                            if (order == null)
                                freightDockMessage = uncertain ? "Связь прервалась. EGO повторяет запрос"
                                    : "EGO уточняет разрешение у диспетчера";
                        });
                }
                else if (item == null)
                    freightDockMessage = "EGO ждёт ответа «Меридиана»";
            }
            meridianBusy = false;
        }

        private IEnumerator DepartMeridianFreight()
        {
            string shipId = freightDockedShip;
            yield return SendMeridianOrder(shipId, true);
            meridianBusy = true;
            freightDockMessage = "EGO · Запрос на вылет";
            for (float until = Time.realtimeSinceStartup + 40f; Time.realtimeSinceStartup < until;)
            {
                var item = Array.Find(meridianShips ?? Array.Empty<ArrivalServer.MeridianShipStatus>(),
                    entry => entry?.ship?.id == shipId);
                if (item?.ship is { locationKind: "SPACE", stationPresence: "NONE" })
                {
                    freightDockedShip = null;
                    UndockFromMeridian();
                    break;
                }
                if (item?.ActiveOrder?.status == "DOCKED")
                    break;

                yield return new WaitForSecondsRealtime(1.5f);
                yield return ArrivalServer.ReadMeridianShips(worldCharacterId, result => meridianShips = result);
            }
            meridianBusy = false;
            if (freightDockedShip != null)
                freightDockMessage = "Ожидаем разрешение";
        }

        private void AnnounceFreightDockRequest()
        {
            freightDockRequested = true;
            freightDockMessage = "EGO запрашивает стыковку";
            AddSystemLine("EGO · Запрашиваю стыковку с «Меридианом».");
        }

        private void TickFreightTransfer(float dt)
        {
            float t = Mathf.Clamp01(valleyFlightElapsed / FreightTransferSeconds);
            Vector3 entryRadial = Quaternion.AngleAxis(-54f, Vector3.up) * FreightExitRadial;
            Vector3 entry = FreightOrbitCenter + entryRadial * FreightOrbitRadius;
            Vector3 entryTangent = Vector3.Cross(Vector3.up, entryRadial);
            Vector3 position = FreightCurve(FreightTransferStart, FreightTransferStart,
                entry - entryTangent * (FreightOrbitRadius * FreightOrbitTurnRate * Mathf.Deg2Rad * FreightTransferSeconds / 3f),
                entry, t);
            MoveFreightShip(position, dt);
            if (t < 1f)
                return;
            freightOrbitAngle = -54f;
            valleyFlightPhase = ValleyFlightPhase.FreightOrbit;
            valleyFlightElapsed = 0f;
            freightDockMessage = "EGO связывается с «Меридианом»";
        }

        private void TickFreightOrbit(float dt)
        {
            float turn = FreightOrbitTurnRate * dt;
            bool cleared = freightDockStatus is "APPROACHING" or "DOCKED";
            float toExit = Mathf.Repeat(-freightOrbitAngle, 360f);
            bool departing = cleared && toExit <= turn;
            freightOrbitAngle = departing ? 0f : Mathf.Repeat(freightOrbitAngle + turn, 360f);
            Vector3 radial = Quaternion.AngleAxis(freightOrbitAngle, Vector3.up) * FreightExitRadial;
            MoveFreightShip(FreightOrbitCenter + radial * FreightOrbitRadius, dt);
            if (!departing)
                return;
            valleyFlightPhase = ValleyFlightPhase.FreightApproach;
            valleyFlightElapsed = 0f;
        }

        private void TickFreightApproach(float dt)
        {
            float t = Mathf.Clamp01(valleyFlightElapsed / FreightApproachSeconds);
            Vector3 start = FreightOrbitCenter + FreightExitRadial * FreightOrbitRadius;
            Vector3 tangent = Vector3.Cross(Vector3.up, FreightExitRadial);
            Vector3 position = FreightCurve(start,
                start + tangent * (FreightOrbitRadius * FreightOrbitTurnRate * Mathf.Deg2Rad * FreightApproachSeconds / 3f),
                DockEntry, DockEntry, t);
            MoveFreightShip(position, dt);
            if (t < 1f || freightDockStatus != "DOCKED")
                return;

            valleyFlightPhase = ValleyFlightPhase.None;
            eskinOpen = false;
            SetChatOpen(false);
            meridianEgoOpen = false;
            BeginDockCorridor(DockTransit.Arrival);
        }

        private void MoveFreightShip(Vector3 position, float dt)
        {
            Vector3 step = position - trainingShip.localPosition;
            shipSpeed = step.magnitude / Mathf.Max(dt, .001f);
            trainingShip.localPosition = position;
            if (step.sqrMagnitude > .000001f)
            {
                Quaternion heading = Quaternion.RotateTowards(trainingShip.localRotation,
                    Quaternion.LookRotation(step), 65f * dt);
                FaceFlightDirection(heading * Vector3.forward);
            }
        }

        private static Vector3 FreightCurve(Vector3 start, Vector3 a, Vector3 b, Vector3 end, float t)
        {
            Vector3 middle = Vector3.Lerp(a, b, t);
            return Vector3.Lerp(Vector3.Lerp(Vector3.Lerp(start, a, t), middle, t),
                Vector3.Lerp(middle, Vector3.Lerp(b, end, t), t), t);
        }

        private Rect FreightStatusArea
        {
            get
            {
                Rect card = LowerLeftFlightPanel(350f, 76f);
                Rect chat = ChatHitArea;
                if (card.Overlaps(chat))
                    card.y = chat.yMin - card.height - 8f;
                return card;
            }
        }

        private void DrawMeridianFreightHud()
        {
            string phase = valleyFlightPhase switch
            {
                ValleyFlightPhase.Lift => "Взлёт с космопорта",
                ValleyFlightPhase.Ascent => "Набор высоты",
                ValleyFlightPhase.FreightTransit => "Перелёт к «Меридиану»",
                ValleyFlightPhase.FreightOrbit => "Орбита Новой Эдем",
                ValleyFlightPhase.FreightApproach => "Подход к «Меридиану»",
                _ => "Вход в док"
            };
            string detail = OnDockCorridor ? "Управление у диспетчера «Меридиана»" : freightDockStatus switch
            {
                "QUEUED" => "EGO · В очереди на стыковку",
                "RESERVED" => "EGO · Слот зарезервирован",
                "APPROACHING" => "EGO · Подход разрешён",
                "DOCKED" => "EGO · Вход в док разрешён",
                _ => freightDockMessage
            };
            if (valleyFlightPhase is ValleyFlightPhase.Ascent or ValleyFlightPhase.FreightTransit)
                DrawAscentHaze();
            Rect card = FreightStatusArea;
            DrawHudCard(card, Aqua);
            GUI.Label(new Rect(card.x + 12, card.y + 9, card.width - 24, 27), phase, dialogueTitle);
            GUI.Label(new Rect(card.x + 12, card.y + 40, card.width - 24, 25), detail, hudCaption);
            HandleEskin();
            DrawChatAndEskin();
        }
    }
}
