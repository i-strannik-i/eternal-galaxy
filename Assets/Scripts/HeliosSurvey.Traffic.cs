using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace EternalGalaxy
{
    internal sealed partial class HeliosSurvey
    {
        private sealed class TrafficContact
        {
            public Transform model;
            public ArrivalServer.HeliosTrafficShip ship;
            public Vector3 originalScale;
            public bool placed;
        }

        private readonly Dictionary<string, TrafficContact> traffic = new();
        private readonly HashSet<string> currentTraffic = new();
        private readonly List<string> lostTraffic = new();
        private double trafficEpoch;

        private IEnumerator RefreshTraffic()
        {
            var cadence = new WaitForSecondsRealtime(1.5f);
            while (!offline && ArrivalServer.SignedIn)
            {
                ArrivalServer.HeliosTrafficFrame frame = null;
                yield return ArrivalServer.ReadHeliosTraffic(value => frame = value);
                ApplyTraffic(frame);
                yield return cadence;
            }
            ApplyTraffic(null);
        }

        private void ApplyTraffic(ArrivalServer.HeliosTrafficFrame frame)
        {
            currentTraffic.Clear();
            if (frame?.ships != null)
            {
                trafficEpoch = frame.julianYearsFromEpoch;
                foreach (var ship in frame.ships)
                {
                    if (ship == null || string.IsNullOrEmpty(ship.shipId) ||
                        ship.positionAu == null || ship.forward == null)
                        continue;
                    currentTraffic.Add(ship.shipId);
                    if (!traffic.TryGetValue(ship.shipId, out var contact))
                    {
                        Transform model = ship.variantId == "INDUSTRIAL_KERN"
                            ? KernVisual.Create(transform, Vector3.zero, 14f, true)
                            : CreateTrafficMarker();
                        model.name = "Helios traffic " + ship.shipId;
                        SetRenderLayer(model);
                        model.gameObject.SetActive(false);
                        traffic.Add(ship.shipId, contact = new TrafficContact
                        {
                            model = model,
                            originalScale = model.localScale
                        });
                    }
                    contact.ship = ship;
                }
            }

            lostTraffic.Clear();
            foreach (var id in traffic.Keys)
                if (!currentTraffic.Contains(id))
                    lostTraffic.Add(id);
            foreach (var id in lostTraffic)
            {
                Destroy(traffic[id].model.gameObject);
                traffic.Remove(id);
            }
        }

        private Transform CreateTrafficMarker()
        {
            var marker = new GameObject("Traffic contact").transform;
            marker.SetParent(transform, false);
            var label = marker.gameObject.AddComponent<TextMesh>();
            label.text = "◆";
            label.anchor = TextAnchor.MiddleCenter;
            label.alignment = TextAlignment.Center;
            label.fontSize = 48;
            label.characterSize = .6f;
            label.color = Color.cyan;
            return marker;
        }

        private void DrawTraffic(ArrivalServer.HeliosObject origin, float scale, KernJourney ownFreight)
        {
            double elapsed = trafficEpoch - snapshot.julianYearsFromEpoch;
            var center = origin?.positionAu;
            var velocity = origin?.velocityAuPerYear;
            foreach (var contact in traffic.Values)
            {
                var ship = contact.ship;
                var point = ship.positionAu;
                var target = new Vector3(
                    Component(point.x, center?.x, 0, velocity?.x, elapsed, scale),
                    Component(point.z, center?.z, 0, velocity?.z, elapsed, scale),
                    Component(point.y, center?.y, 0, velocity?.y, elapsed, scale));
                bool duplicate = ship.ownedByViewer && ownFreight?.id == ship.orderId;
                bool visible = detail == null && !duplicate && target.sqrMagnitude < 1350f * 1350f;
                contact.model.gameObject.SetActive(visible);
                if (!visible)
                {
                    contact.placed = false;
                    continue;
                }

                bool kern = ship.variantId == "INDUSTRIAL_KERN";
                float size = Mathf.Clamp(cameraControls.Distance * (kern ? .065f : .035f), .45f, 20f);
                contact.model.localScale = contact.originalScale * (kern ? size / 14f : size);
                contact.model.localPosition = contact.placed
                    ? Vector3.Lerp(contact.model.localPosition, target, 1f - Mathf.Exp(-5f * Time.unscaledDeltaTime)) : target;
                if (kern)
                {
                    Vector3 direction = Project(ship.forward, 1f);
                    if (direction.sqrMagnitude > .00001f)
                        contact.model.localRotation = Quaternion.LookRotation(direction);
                }
                else
                    contact.model.rotation = view.transform.rotation;
                contact.placed = true;
            }
        }
    }
}
