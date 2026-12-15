using System;
using EternalGalaxy.World.Cities;
using EternalGalaxy.World.Orbital;
using EternalGalaxy.World.Topology;
using UnityEngine;

namespace EternalGalaxy
{
    public sealed partial class PlanetStart
    {
        private static readonly Rect KernRideStatus = new(25, 20, 349, 103);
        private static readonly Rect KernRideClose = new(789, 23, 182, 38);
        private static readonly Rect KernRideLight = new(789, 68, 182, 38);
        private NewEdenPlanetFlight kernRideTerrain;
        private bool kernRideDaylight;
        private Transform kernRideShip;
        private CityDefinition kernRideFrom, kernRideTo;
        private float kernRideLength, kernRideDistance, kernRideHeight, kernRidePitch, kernRideYaw, kernRideZoom;
        private float kernRideOriginalClip, kernRideOriginalYaw, kernRideOriginalPitch, kernRideOriginalZoom;
        private bool kernRideCameraPlaced;
        private Vector3 kernRideOriginalPosition;
        private Quaternion kernRideOriginalRotation;

        private bool ShowKernOverflight(KernJourney trip)
        {
            if (kernRideTerrain != null && kernRideFrom.id == trip.legFrom && kernRideTo.id == trip.legTo)
                return true;

            CloseKernOverflight();
            if (hangarPreview || stationDocked ||
                Resources.Load<NewEdenTerrainGridAsset>(PlanetGridResource) is not { IsValid: true } grid)
                return false;
            kernRideFrom = Array.Find(kernCities, site => site.id == trip.legFrom);
            kernRideTo = Array.Find(kernCities, site => site.id == trip.legTo);
            if (kernRideFrom == null || kernRideTo == null)
                return false;

            kernRideOriginalPosition = view.transform.position;
            kernRideOriginalRotation = view.transform.rotation;
            kernRideOriginalClip = view.farClipPlane;
            kernRideOriginalYaw = orbitCameraYaw;
            kernRideOriginalPitch = orbitCameraPitch;
            kernRideOriginalZoom = orbitCameraDistance;
            orbitCameraYaw = 0f;
            orbitCameraPitch = 22f;
            orbitCameraDistance = 14f;
            kernRideDaylight = IsLocalKern;
            ResetFlightCameraInput();

            Vector3 start = NewEdenOrbitalVisualSlice.Direction(kernRideFrom.longitude, kernRideFrom.latitude);
            Vector3 kernRideDestination = NewEdenOrbitalVisualSlice.Direction(kernRideTo.longitude, kernRideTo.latitude);
            kernRideLength = NewEdenPlanetFlight.DistanceKm(start, kernRideDestination);
            float progress = trip.Progress(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() * .001d);
            Vector3 up = Vector3.Slerp(start, kernRideDestination, progress);
            Vector3 along = Vector3.ProjectOnPlane(kernRideDestination, up);
            if (along.sqrMagnitude < 1e-10f)
                along = -Vector3.ProjectOnPlane(start, up);
            float heading = Vector3.SignedAngle(NewEdenPlanetFlight.NorthAt(up), along, up);
            kernRideDistance = kernRideLength * progress;
            kernRideTerrain = new NewEdenPlanetFlight(transform, grid, kernCities, new Vector3(3200f, 0f, 0f), up, heading, wideWoodland: true);
            kernRideShip = KernVisual.Create(transform, kernRideTerrain.WorldOrigin, 3.6f);
            MarkFlightHull(kernRideShip);
            kernRideHeight = kernRideTerrain.GroundKm + .25f;
            kernRideCameraPlaced = false;
            kernRideYaw = kernRidePitch = kernRideZoom = 0f;
            view.farClipPlane = 9600f;
            nextWeatherUpdate = 0f;
            UpdateColonyWeather();
            TickKernOverflight(0f);
            return true;
        }

        private void TickKernOverflight(float dt)
        {
            KernJourney trip = ActiveKernJourney;
            if (trip == null || trip.legFrom != kernRideFrom.id || trip.legTo != kernRideTo.id)
                return;

            if (dt > 0f)
                ReadOrbitCamera();
            float progress = trip.Progress(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() * .001d);
            float distance = kernRideLength * progress;
            if (distance > kernRideDistance)
            {
                kernRideTerrain.Advance(distance - kernRideDistance);
                kernRideDistance = distance;
                kernRideTerrain.RefreshPatch(kernRideLength / Mathf.Max(1f, trip.legEndUnix - trip.legStartUnix));
            }

            float ground = kernRideTerrain.GroundKm;
            float clearance = Mathf.Lerp(.14f, .33f, Mathf.Sin(Mathf.PI * progress));
            kernRideHeight = Mathf.Max(ground + .10f,
                Mathf.Lerp(kernRideHeight, ground + clearance, 1f - Mathf.Exp(-2.2f * dt)));
            kernRideShip.position = kernRideTerrain.WorldOrigin + Vector3.up * (kernRideHeight * NewEdenPlanetFlight.UnitsPerKm);
            float heading = kernRideTerrain.DisplayHeading;
            kernRideShip.rotation = Quaternion.Euler(0, heading, 0);
            float blend = kernRideCameraPlaced ? 1f - Mathf.Exp(-9f * dt) : 1f;
            kernRidePitch = Mathf.Lerp(kernRidePitch, orbitCameraPitch, blend);
            kernRideYaw = Mathf.LerpAngle(kernRideYaw, orbitCameraYaw + heading, blend);
            kernRideZoom = Mathf.Lerp(kernRideZoom, orbitCameraDistance, blend);
            Vector3 camera = kernRideShip.position + Quaternion.Euler(kernRidePitch, kernRideYaw, 0) *
                (Vector3.back * kernRideZoom);
            Vector3 offset = camera - kernRideTerrain.WorldOrigin;
            camera.y = Mathf.Max(camera.y, kernRideTerrain.PointOnSurface(new Vector2(offset.x, offset.z)).y + .04f);
            view.transform.position = camera;
            view.transform.LookAt(kernRideShip.position + kernRideShip.forward * (kernRideZoom * .15f));
            kernRideCameraPlaced = true;
        }

        private void DrawKernOverflight()
        {
            DrawHudCard(KernRideStatus, Aqua);
            GUI.Label(new Rect(37, 29, 325, 29), "Перелёт над Новой Эдем", dialogueTitle);
            GUI.Label(new Rect(37, 62, 325, 45),
                $"{kernRideFrom.displayName} → {kernRideTo.displayName}", dialogueText);
            if (DrawHudButton(KernRideLight, kernRideDaylight ? "Время мира" : "Дневной обзор"))
            {
                kernRideDaylight = !kernRideDaylight;
                nextWeatherUpdate = 0f;
            }
            if (DrawHudButton(KernRideClose, "Закрыть камеру"))
            {
                kernTracking = false;
                CloseKernOverflight();
            }
        }

        private void CloseKernOverflight()
        {
            if (kernRideTerrain == null)
                return;
            kernRideTerrain.Dispose();
            kernRideTerrain = null;
            kernRideShip.gameObject.SetActive(false);
            Destroy(kernRideShip.gameObject);
            kernRideShip = null;
            view.transform.SetPositionAndRotation(kernRideOriginalPosition, kernRideOriginalRotation);
            view.farClipPlane = kernRideOriginalClip;
            nextWeatherUpdate = 0f;
            orbitCameraYaw = kernRideOriginalYaw;
            orbitCameraPitch = kernRideOriginalPitch;
            orbitCameraDistance = kernRideOriginalZoom;
            ResetFlightCameraInput();
        }
    }
}
