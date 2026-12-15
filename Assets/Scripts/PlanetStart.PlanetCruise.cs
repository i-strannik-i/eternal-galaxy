using System;
using EternalGalaxy.World.Cities;
using EternalGalaxy.World.Orbital;
using EternalGalaxy.World.Topology;
using UnityEngine;

namespace EternalGalaxy
{
    public sealed partial class PlanetStart
    {
        private const float PlanetHandoffSeconds = 2.4f;
        private const float PlanetMinAltitude = .30f;
        private const float PlanetMaxAltitude = 40f;
        private static readonly float[] PlanetRates = { 30f, 120f, 480f };
        private static readonly Rect PlanetCoursePanel = new Rect(363, 21, 308, 283);
        private const string PlanetGridResource = "World/NewEdenTerrainGrid_1deg_0_1";

        private NewEdenPlanetFlight planetFlight;
        private Vector3 planetHandoffStart;
        private Vector3 planetHandoffEnd;
        private CityDefinition planetDestination;
        private CityDefinition planetStartSite;
        private CityDefinition planetCurrentSite;
        private string planetFlightNotice;
        private bool planetCourseOpen;
        private bool planetReturnToPort;
        private Vector2 planetCourseScroll;
        private float planetAltitude;
        private float planetTargetThrottle;
        private float planetThrottle;
        private float planetDistanceToTarget;
        private int planetRateIndex;

        private bool HasPlanetCruise => valleyFlightPhase == ValleyFlightPhase.PlanetCruise;
        private float PlanetWorldGround => planetFlight.WorldOrigin.y + planetFlight.GroundKm * NewEdenPlanetFlight.UnitsPerKm;

        private bool BeginPlanetDeparture()
        {
            if (valleyFlightPhase != ValleyFlightPhase.Cruise)
                return false;
            if (Resources.Load<NewEdenTerrainGridAsset>(PlanetGridResource) is not { IsValid: true })
            {
                planetFlightNotice = "Глобальный рельеф недоступен в этой сборке.";
                return false;
            }
            kernCities ??= JsonUtility.FromJson<CityRegistryAsset>(
                Resources.Load<TextAsset>("World/new_eden_city_registry_0_1").text).cities;
            planetStartSite = Array.Find(kernCities, site => site.id == KernNetwork.Valley);
            if (planetStartSite == null)
                return false;

            planetHandoffStart = trainingShip.position;
            Vector3 forward = Quaternion.Euler(0, shipHeading, 0) * Vector3.forward;
            planetHandoffEnd = ClampValleyPosition(planetHandoffStart + forward * 29f);
            planetHandoffEnd.y = planetHandoffStart.y + 46f;
            valleyFlightElapsed = 0f;
            planetFlightNotice = null;
            planetCourseOpen = false;
            valleyFlightPhase = ValleyFlightPhase.PlanetDeparture;
            return true;
        }

        private void TickPlanetDeparture()
        {
            float t = Mathf.Clamp01(valleyFlightElapsed / PlanetHandoffSeconds);
            trainingShip.position = Vector3.Lerp(planetHandoffStart, planetHandoffEnd, Mathf.SmoothStep(0f, 1f, t));
            valleyAgl = trainingShip.position.y - SampleLandscapeSurface(trainingShip.position.x, trainingShip.position.z);
            if (t < 1f)
                return;

            var grid = Resources.Load<NewEdenTerrainGridAsset>(PlanetGridResource);
            Vector3 anchor = NewEdenOrbitalVisualSlice.Direction(planetStartSite.longitude, planetStartSite.latitude);
            Vector3 north = NewEdenPlanetFlight.NorthAt(anchor);
            Vector3 east = Vector3.Cross(anchor, north);
            Vector3 relative = trainingShip.position - SpaceportPad;
            Vector3 position = (anchor * NewEdenPlanetFlight.RadiusKm
                + (east * relative.x + north * relative.z) * .001f).normalized;
            planetAltitude = 1.65f;
            planetFlight = new NewEdenPlanetFlight(transform, grid, kernCities, trainingShip.position, position, shipHeading);
            Vector3 handoff = trainingShip.position;
            // Keep the hull and the camera in the same position while changing terrain frames.
            planetFlight.MoveOrigin(handoff - Vector3.up * (planetFlight.GroundKm + planetAltitude) * NewEdenPlanetFlight.UnitsPerKm);
            planetCurrentSite = planetStartSite;
            planetDestination = null;
            planetReturnToPort = false;
            planetTargetThrottle = .45f;
            planetThrottle = 0f;
            planetRateIndex = 0;
            valleyFlightElapsed = 0f;
            valleyFlightPhase = ValleyFlightPhase.PlanetCruise;
            valleyOutpost.gameObject.SetActive(false);
            view.farClipPlane = 9600f;
            valleyAgl = planetAltitude * 1000f;
        }

        private void StepPlanetCruise(float dt, Vector2 steer)
        {
            float targetThrottle = planetTargetThrottle;
            Vector3 target = Vector3.zero;
            if (Mathf.Abs(steer.x) > .12f)
            {
                planetDestination = null;
                planetReturnToPort = false;
            }

            if (planetDestination != null)
            {
                target = NewEdenOrbitalVisualSlice.Direction(planetDestination.longitude, planetDestination.latitude);
                planetDistanceToTarget = planetFlight.DistanceTo(target);
                planetFlight.SteerToward(target, 80f * dt);
                if (planetDistanceToTarget > .45f)
                {
                    float acceleration = PlanetRates[planetRateIndex];
                    targetThrottle = Mathf.Min(targetThrottle, Mathf.Max(.008f, planetDistanceToTarget / (acceleration * .55f)));
                }
                else
                {
                    CityDefinition arrived = planetDestination;
                    planetDestination = null;
                    planetTargetThrottle = planetThrottle = 0f;
                    if (planetReturnToPort)
                    {
                        BeginPlanetLanding();
                        return;
                    }
                    planetFlightNotice = "Над пунктом «" + arrived.displayName + "»";
                    targetThrottle = 0f;
                }
            }
            else
                planetFlight.Turn(steer.x * 72f * dt);

            planetThrottle = Mathf.MoveTowards(planetThrottle, targetThrottle, .88f * dt);
            float speed = planetThrottle * PlanetRates[planetRateIndex];
            float distance = speed * dt;
            if (target != Vector3.zero)
                distance = Mathf.Min(distance, planetDistanceToTarget * .7f);
            planetFlight.Advance(distance);
            planetFlight.RefreshPatch(speed);
            planetAltitude = Mathf.Clamp(planetAltitude + steer.y * 1.45f * dt, PlanetMinAltitude, PlanetMaxAltitude);
            trainingShip.position = planetFlight.WorldOrigin + Vector3.up *
                ((planetFlight.GroundKm + planetAltitude) * NewEdenPlanetFlight.UnitsPerKm);
            shipHeading = planetFlight.DisplayHeading;
            flightPitch = Mathf.MoveTowards(flightPitch, -steer.y * 13f, 39f * dt);
            trainingShip.rotation = Quaternion.Euler(flightPitch, shipHeading, -steer.x * 16f);
            valleyAgl = planetAltitude * 1000f;
            shipSpeed = planetThrottle * 1000f;
            planetCurrentSite = NearestPlanetSite();
        }

        private CityDefinition NearestPlanetSite()
        {
            CityDefinition nearest = null;
            float best = 31f;
            foreach (var site in kernCities)
            {
                float distance = planetFlight.DistanceTo(NewEdenOrbitalVisualSlice.Direction(site.longitude, site.latitude));
                if (distance < best)
                {
                    best = distance;
                    nearest = site;
                }
            }
            return nearest;
        }

        private void SetPlanetCourse(CityDefinition destination, bool returnToPort = false)
        {
            planetDestination = destination;
            planetReturnToPort = returnToPort;
            planetTargetThrottle = Mathf.Max(planetTargetThrottle, .47f);
            planetDistanceToTarget = planetFlight.DistanceTo(
                NewEdenOrbitalVisualSlice.Direction(destination.longitude, destination.latitude));
            planetCourseOpen = false;
            planetFlightNotice = null;
        }

        private void BeginPlanetLanding()
        {
            valleyFlightPhase = ValleyFlightPhase.PlanetLanding;
            valleyFlightElapsed = 0f;
            planetHandoffStart = trainingShip.position;
            planetHandoffEnd = SpaceportPad + Vector3.up * 13f;
            planetReturnToPort = false;
        }

        private void TickPlanetLanding()
        {
            float t = Mathf.Clamp01(valleyFlightElapsed / PlanetHandoffSeconds);
            if (t >= .53f && planetFlight != null)
            {
                DisposePlanetFlight();
                valleyOutpost.gameObject.SetActive(true);
                view.farClipPlane = ValleyViewDistance;
                trainingShip.position = planetHandoffEnd;
                shipHeading = 0f;
                trainingShip.rotation = Quaternion.identity;
                view.transform.position = trainingShip.position +
                    Quaternion.Euler(orbitCameraPitch, orbitCameraYaw, 0f) * (Vector3.back * orbitCameraDistance);
                view.transform.LookAt(trainingShip.position);
            }
            else if (planetFlight != null)
                trainingShip.position = planetHandoffStart - Vector3.up * Mathf.SmoothStep(0f, 3f, t * 1.9f);
            if (t < 1f)
                return;

            valleyFlightPhase = ValleyFlightPhase.Cruise;
            valleyFlightElapsed = 0f;
            valleyTargetSpeed = shipSpeed = flightPitch = 0f;
            valleyAgl = trainingShip.position.y - SampleLandscapeSurface(trainingShip.position.x, trainingShip.position.z);
            planetFlightNotice = "Космопорт стартовой колонии";
        }

        private void DisposePlanetFlight()
        {
            planetFlight?.Dispose();
            planetFlight = null;
            planetCourseOpen = false;
            planetDestination = null;
        }

        private void DrawPlanetCruiseDetails()
        {
            Vector2 point = planetFlight.Coordinates;
            GUI.Label(new Rect(36, 92, 293, 24),
                $"{Mathf.Abs(point.y):0.000}° {(point.y >= 0 ? "с. ш." : "ю. ш.")}   " +
                $"{Mathf.Abs(point.x):0.000}° {(point.x >= 0 ? "в. д." : "з. д.")}", hudSmall);
            string status = planetFlightNotice ?? (planetDestination != null
                ? $"{planetDestination.displayName} · {planetDistanceToTarget:0.#} км"
                : planetCurrentSite?.displayName ?? "Ручной курс");
            GUI.Label(new Rect(36, 116, 296, 26), status, hudSmall);
        }

        private void DrawPlanetCourse()
        {
            if (!planetCourseOpen)
                return;
            DrawHudCard(PlanetCoursePanel, Aqua);
            GUI.Label(new Rect(375, 30, 240, 26), "Курс по Новой Эдем", dialogueTitle);
            if (DrawHudButton(new Rect(627, 30, 28, 27), "×"))
                planetCourseOpen = false;
            var scroll = new Rect(375, 66, 280, 225);
            planetCourseScroll = GUI.BeginScrollView(scroll, planetCourseScroll, new Rect(0, 0, 255, kernCities.Length * 32));
            for (int i = 0; i < kernCities.Length; ++i)
            {
                CityDefinition site = kernCities[i];
                float y = i * 32f;
                if (DrawHudButton(new Rect(0, y, 250, 29), site.displayName, site == planetDestination))
                    SetPlanetCourse(site, site.id == KernNetwork.Valley);
            }
            GUI.EndScrollView();
        }
    }
}
