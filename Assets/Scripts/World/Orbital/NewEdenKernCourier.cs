using System;
using EternalGalaxy.World.Cities;
using UnityEngine;
using UnityEngine.Rendering;

namespace EternalGalaxy.World.Orbital
{
    public sealed partial class NewEdenOrbitalVisualSlice
    {
        private Action<string> openFreight;
        private Func<KernJourney> readJourney;
        private Transform courier;
        private Vector3 courierScale;
        private LineRenderer track;
        private string trackLeg;

        internal void SetTravelActions(Action<string> open, Func<KernJourney> journey)
        {
            openFreight = open;
            readJourney = journey;
        }

        private void UpdateCourier()
        {
            KernJourney journey = readJourney?.Invoke();
            CityDefinition from = journey == null ? null : Array.Find(settlements, site => site.id == journey.legFrom);
            CityDefinition to = journey == null ? null : Array.Find(settlements, site => site.id == journey.legTo);
            bool visible = regionalView == null && journey?.status == "IN_TRANSIT" && from != null && to != null;
            if (courier != null)
                courier.gameObject.SetActive(visible);
            if (track != null)
                track.enabled = visible;
            if (!visible)
                return;

            if (courier == null)
            {
                courier = KernVisual.Create(transform, Vector3.zero, 4.4f, true);
                courierScale = courier.localScale;
                HeliosSurvey.SetRenderLayer(courier);
                var guide = new GameObject("Kern planetary route");
                guide.transform.SetParent(transform, false);
                HeliosSurvey.SetRenderLayer(guide.transform);
                track = guide.AddComponent<LineRenderer>();
                track.useWorldSpace = false;
                track.positionCount = 49;
                track.widthMultiplier = .48f;
                track.startColor = new Color(.22f, .92f, .86f, .81f);
                track.endColor = new Color(.22f, .92f, .86f, .48f);
                track.sharedMaterial = OwnMaterial(Shader.Find("Sprites/Default"), "Kern air corridor");
                track.shadowCastingMode = ShadowCastingMode.Off;
            }

            Vector3 a = Direction(from.longitude, from.latitude);
            Vector3 b = Direction(to.longitude, to.latitude);
            string key = from.id + "/" + to.id;
            if (trackLeg != key)
            {
                for (int i = 0; i < track.positionCount; i++)
                    track.SetPosition(i, FlightPoint(a, b, i / (float)(track.positionCount - 1)));
                trackLeg = key;
            }
            double now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() / 1000d;
            float fraction = journey.Progress(now);
            Vector3 point = FlightPoint(a, b, fraction);
            Vector3 ahead = FlightPoint(a, b, fraction + .002f);
            courier.localPosition = point;
            courier.localScale = courierScale;
            if ((ahead - point).sqrMagnitude > .00001f)
                courier.localRotation = Quaternion.LookRotation(ahead - point, point.normalized);
            Vector3 viewDirection = Vector3.Slerp(a, b, fraction);
            float longitude = Mathf.Atan2(viewDirection.z, viewDirection.x) * Mathf.Rad2Deg;
            float latitude = Mathf.Asin(viewDirection.y) * Mathf.Rad2Deg;
            orbit.SetView(longitude, latitude, RegionDistance, true);
        }

        private Vector3 FlightPoint(Vector3 from, Vector3 to, float progress) =>
            Vector3.SlerpUnclamped(from, to, progress) *
            (terrain.planetRadius + 1.6f + Mathf.Sin(Mathf.PI * progress) * 5.3f);
    }
}
