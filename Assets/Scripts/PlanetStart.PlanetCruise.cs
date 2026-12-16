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
        private const float PlanetMinAltitude = .075f;
        private const float PlanetMaxAltitude = 40f;
        private static readonly float[] PlanetRates = { 1f, 30f, 120f, 480f };
        private const float PlanetMaximumThrottle = 2.4f;
        private const float TerrainClimbRate = .48f;
        private const float TerrainDescentRate = .21f;
        private const float PlanetClearanceKm = .064f;
        private static Rect PlanetSpeedPanel => SurfaceSpeedHud();
        private static readonly Rect PlanetSurfacePanel = new Rect(684, 21, 292, 261);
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
        private float planetTravelSpeed;
        private float planetHeightKm;
        private float planetHeightDamp;
        private Vector3 planetCruiseHullScale;
        private float planetFlightNearClip;
        private enum SurfaceAction { Flight, Align, Descend, Parked, Walking, Lift }
        private SurfaceAction planetSurfaceAction;
        private float planetSurfaceSeconds;
        private float planetApproachHeight;
        private float planetSurfaceDuration;
        private Vector2 planetWalkerOffset;
        private Vector2 planetWalkVelocity;
        private Transform planetWalker;
        private ColonistAppearance planetWalkerAppearance;
        private KernSafetyField kernSafetyField;
        private Rect ActivePlanetCommands
        {
            get
            {
                if (planetSurfaceAction is not (SurfaceAction.Parked or SurfaceAction.Walking))
                    return PlanetSurfacePanel;

                Rect layout = InterfaceArea(out float scale);
                Rect safe = HudDragBounds(Screen.safeArea, Screen.height, layout, scale);
                return new Rect(safe.xMin + 10f, safe.yMax - 104f, 228f, 94f);
            }
        }
        private const float PlanetWalkUnitsPerMetre = NewEdenPlanetFlight.UnitsPerKm / 1000f;
        private float planetParkHeight;
        private const float PlanetParkHullScale = .039f;
        private const float PlanetAirborneHullScale = .22f;
        private float planetHullFactor;
        private bool OnPlanetSurface => HasPlanetCruise && planetSurfaceAction != SurfaceAction.Flight;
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
            planetAltitude = .32f;
            planetCruiseHullScale = trainingShip.localScale;
            planetHullFactor = 1f;
            planetFlightNearClip = view.nearClipPlane;
            planetSurfaceAction = SurfaceAction.Flight;
            planetHeightDamp = 0f;
            planetTravelSpeed = 0f;
            planetFlight = new NewEdenPlanetFlight(transform, grid, kernCities, trainingShip.position, position, shipHeading);
            Vector3 handoff = trainingShip.position;
            // Keep the hull and the camera in the same position while changing terrain frames.
            planetHeightKm = planetFlight.GroundKm + planetAltitude;
            planetFlight.MoveOrigin(handoff - Vector3.up * planetHeightKm * NewEdenPlanetFlight.UnitsPerKm);
            planetCurrentSite = planetStartSite;
            planetDestination = null;
            planetReturnToPort = false;
            planetTargetThrottle = .055f;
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
            if (OnPlanetSurface && planetSurfaceAction != SurfaceAction.Align)
            {
                TickPlanetSurface(dt, steer);
                return;
            }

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
                if (planetDistanceToTarget <= .060f && planetTravelSpeed <= .21f)
                {
                    CityDefinition arrived = planetDestination;
                    planetDestination = null;
                    planetTargetThrottle = planetThrottle = planetTravelSpeed = 0f;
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

            bool aligning = planetSurfaceAction == SurfaceAction.Align;
            if (aligning)
                targetThrottle = 0f;
            float effectiveRate = target != Vector3.zero ? PlanetRates[planetRateIndex] : 1f;
            float turnDot = target != Vector3.zero
                ? Vector3.Dot(planetFlight.Forward, Vector3.ProjectOnPlane(target, planetFlight.Up).normalized) : 1f;
            if (target != Vector3.zero)
                targetThrottle *= Mathf.InverseLerp(.2f, .92f, turnDot);
            float boost = Mathf.Clamp01(Mathf.Max(planetThrottle, targetThrottle) - .42f);
            planetThrottle = Mathf.MoveTowards(planetThrottle, targetThrottle,
                (targetThrottle < planetThrottle ? Mathf.Lerp(.14f, .8f, boost) : Mathf.Lerp(.087f, .48f, boost)) * dt);
            float requestedTravel = planetThrottle * effectiveRate;
            if (target != Vector3.zero)
                requestedTravel = Mathf.Min(requestedTravel, Mathf.Max(0f, planetDistanceToTarget * 1.4f));
            float oldTravel = planetTravelSpeed;
            float travelResponse = target != Vector3.zero ? 3f : 5f;
            float nextSpeed = Mathf.Lerp(oldTravel, requestedTravel, 1f - Mathf.Exp(-travelResponse * dt));
            if (requestedTravel <= 0f && nextSpeed < .0008f)
                nextSpeed = 0f;
            float distance = (oldTravel + nextSpeed) * .5f * dt;
            if (target != Vector3.zero)
                distance = Mathf.Min(distance, planetDistanceToTarget * .68f);

            float climb = Mathf.Lerp(.040f, .78f, Mathf.InverseLerp(.16f, 3f, planetAltitude));
            planetAltitude = Mathf.Clamp(planetAltitude + (aligning ? 0f : steer.y) * climb * dt,
                PlanetMinAltitude, PlanetMaxAltitude);
            float clearance = planetAltitude;
            if (effectiveRate > 1f && planetDistanceToTarget > 2f)
                clearance = Mathf.Max(clearance, Mathf.Lerp(.25f, 1.65f,
                    Mathf.InverseLerp(2f, 24f, planetDistanceToTarget)));
            float predictedHeight = planetFlight.RequiredCruiseHeight(
                Mathf.Max(Mathf.Max(oldTravel, nextSpeed), requestedTravel), clearance, TerrainClimbRate);
            float smoothedHeight = Mathf.SmoothDamp(planetHeightKm, predictedHeight, ref planetHeightDamp,
                .85f, TerrainClimbRate, dt);
            float availableHeight = Mathf.Clamp(smoothedHeight,
                planetHeightKm - TerrainDescentRate * dt, planetHeightKm + TerrainClimbRate * dt);
            availableHeight = Mathf.Max(availableHeight, planetFlight.GroundKm + PlanetClearanceKm);
            float safeDistance = planetFlight.ClearTravel(distance, availableHeight, PlanetClearanceKm);
            if (safeDistance > .000001f)
                planetFlight.Advance(safeDistance);
            planetTravelSpeed = distance > .000001f && safeDistance < distance
                ? Mathf.Min(nextSpeed, safeDistance / Mathf.Max(.001f, dt)) : nextSpeed;
            planetHeightKm = availableHeight;
            planetFlight.SetWoodlandAltitude(Mathf.Max(0f, planetHeightKm - planetFlight.GroundKm));
            planetFlight.RefreshPatch(planetTravelSpeed);
            PositionPlanetHull(dt);
            shipHeading = planetFlight.DisplayHeading;
            flightPitch = Mathf.MoveTowards(flightPitch, -steer.y * 11f, 36f * dt);
            Quaternion attitude = Quaternion.Euler(flightPitch, shipHeading, -steer.x * 13f);
            trainingShip.rotation = Quaternion.Slerp(trainingShip.rotation, attitude, 1f - Mathf.Exp(-8f * dt));
            shipSpeed = planetTravelSpeed * 1000f;
            planetCurrentSite = NearestPlanetSite();
            if (aligning && planetTravelSpeed == 0f)
                BeginVerticalLanding();
        }

        private void PositionPlanetHull(float dt)
        {
            trainingShip.position = planetFlight.WorldOrigin + Vector3.up * (planetHeightKm * NewEdenPlanetFlight.UnitsPerKm);
            valleyAgl = (planetHeightKm - planetFlight.GroundKm) * 1000f;
            float ease = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(6f, 82f, valleyAgl));
            planetHullFactor = planetSurfaceAction is SurfaceAction.Descend or SurfaceAction.Lift
                ? Mathf.Lerp(PlanetParkHullScale, PlanetAirborneHullScale, ease)
                : Mathf.MoveTowards(planetHullFactor, PlanetAirborneHullScale, dt * .7f);
            trainingShip.localScale = planetCruiseHullScale * planetHullFactor;
            view.nearClipPlane = Mathf.Lerp(.002f, planetFlightNearClip, planetHullFactor);
        }

        private void RequestPlanetLanding()
        {
            if (planetSurfaceAction != SurfaceAction.Flight)
                return;
            StopSurfaceFlight();
            planetCourseOpen = false;
            planetSurfaceAction = SurfaceAction.Align;
            planetFlightNotice = null;
        }

        private void BeginVerticalLanding()
        {
            if (!planetFlight.CanLand(out planetFlightNotice))
            {
                planetSurfaceAction = SurfaceAction.Flight;
                return;
            }

            trainingShip.rotation = Quaternion.Euler(0, shipHeading, 0);
            float lowest = trainingShip.position.y;
            foreach (var renderer in trainingShip.GetComponentsInChildren<MeshRenderer>())
                lowest = Mathf.Min(lowest, renderer.bounds.min.y);
            float normalizedScale = trainingShip.localScale.x / planetCruiseHullScale.x;
            planetParkHeight = (trainingShip.position.y - lowest) * PlanetParkHullScale
                / (normalizedScale * NewEdenPlanetFlight.UnitsPerKm);
            planetFlight.CentreLandingTerrain();
            planetSurfaceAction = SurfaceAction.Descend;
            planetApproachHeight = planetHeightKm;
            planetSurfaceDuration = Mathf.Clamp(3.2f + Mathf.Sqrt(Mathf.Max(0f, valleyAgl)) * .19f, 4f, 16f);
            planetSurfaceSeconds = 0f;
        }

        private void TickPlanetSurface(float dt, Vector2 steer)
        {
            if (planetSurfaceAction == SurfaceAction.Walking)
            {
                StepPlanetWalk(dt, steer);
                return;
            }
            if (planetSurfaceAction == SurfaceAction.Parked)
                return;

            planetSurfaceSeconds += dt;
            float progress = Mathf.Clamp01(planetSurfaceSeconds / planetSurfaceDuration);
            float ground = planetFlight.GroundKm;
            bool ascending = planetSurfaceAction == SurfaceAction.Lift;
            float target = ground + (ascending ? PlanetMinAltitude : planetParkHeight);
            planetHeightKm = Mathf.Lerp(planetApproachHeight, target, Mathf.SmoothStep(0f, 1f, progress));
            trainingShip.rotation = Quaternion.Slerp(trainingShip.rotation, Quaternion.Euler(0, shipHeading, 0), 1f - Mathf.Exp(-4f * dt));
            PositionPlanetHull(dt);
            if (progress < 1f)
                return;
            planetSurfaceAction = ascending ? SurfaceAction.Flight : SurfaceAction.Parked;
            planetAltitude = PlanetMinAltitude;
            planetHeightDamp = 0f;
        }

        private void TakeOffFromPlanet()
        {
            if (planetSurfaceAction != SurfaceAction.Parked)
                return;
            planetSurfaceAction = SurfaceAction.Lift;
            planetApproachHeight = planetHeightKm;
            planetSurfaceSeconds = 0f;
            planetSurfaceDuration = 4.5f;
            planetFlightNotice = null;
        }

        private void DisembarkOnPlanet()
        {
            if (planetSurfaceAction != SurfaceAction.Parked)
                return;

            Vector3 right = trainingShip.right;
            for (int i = 0; i < 8; i++)
            {
                Vector3 side = Quaternion.Euler(0, i * 45f, 0) * right;
                planetWalkerOffset = new Vector2(side.x, side.z) * .205f;
                if (planetFlight.CanWalk(planetWalkerOffset))
                    break;
                if (i == 7)
                {
                    planetFlightNotice = "У борта нет безопасного выхода";
                    return;
                }
            }

            planetWalker = new GameObject("Пилот «Керна» на поверхности").transform;
            planetWalker.SetParent(transform, false);
            planetWalker.position = planetFlight.PointOnSurface(planetWalkerOffset);
            kernSafetyField = new KernSafetyField(trainingShip, planetFlight.PointOnSurface(Vector2.zero));
            kernSafetyField.Animate(0f, planetWalkerOffset.magnitude);
            planetWalkerAppearance = new ColonistAppearance(planetWalker, creator.Female, creator.Outfit, creator.Skin, colonyShader);
            // Scale the container after construction so appearance calibration uses normal character units.
            planetWalker.localScale = Vector3.one * PlanetWalkUnitsPerMetre;
            planetWalker.rotation = Quaternion.Euler(0, orbitCameraYaw + 180f, 0);
            planetWalkerAppearance.Animate(planetWalker.position.y, 0f, 0f, 0f);
            planetWalkVelocity = Vector2.zero;
            planetSurfaceAction = SurfaceAction.Walking;
            planetFlightNotice = null;
            ResetFlightCameraInput();
        }

        private bool CanBoardPlanetShip => planetSurfaceAction == SurfaceAction.Walking && planetWalkerOffset.magnitude <= .31f;

        private void BoardPlanetShip()
        {
            if (!CanBoardPlanetShip)
                return;
            DisposePlanetWalker();
            planetSurfaceAction = SurfaceAction.Parked;
            planetFlightNotice = null;
            ResetFlightCameraInput();
        }

        private void DisposePlanetWalker()
        {
            planetWalkerAppearance?.Dispose();
            planetWalkerAppearance = null;
            if (planetWalker != null)
                Destroy(planetWalker.gameObject);
            planetWalker = null;
            kernSafetyField?.Dispose();
            kernSafetyField = null;
        }

        private void StepPlanetWalk(float dt, Vector2 steer)
        {
            Vector3 direction = Quaternion.Euler(0, orbitCameraYaw, 0) * new Vector3(steer.x, 0f, steer.y);
            planetWalkVelocity = Vector2.MoveTowards(planetWalkVelocity, new Vector2(direction.x, direction.z) * 4.1f, dt * 19f);
            Vector2 previous = planetWalkerOffset;
            Vector2 requested = previous + planetWalkVelocity * PlanetWalkUnitsPerMetre * dt;
            Vector2 next = kernSafetyField.Constrain(Vector2.ClampMagnitude(requested, 1.65f), out bool contact);
            bool walkable = planetFlight.CanWalk(next);
            if (walkable)
                planetWalkerOffset = next;
            bool walkingInput = steer.sqrMagnitude > .01f;
            planetFlightNotice = walkingInput
                ? contact ? "Посадочное поле «Керна»"
                    : requested.sqrMagnitude > 1.65f * 1.65f ? "Граница пешей зоны · 165 м"
                    : !walkable ? "Преграда на поверхности" : null
                : null;
            kernSafetyField.Animate(dt, planetWalkerOffset.magnitude);
            Vector3 position = planetFlight.PointOnSurface(planetWalkerOffset);
            planetWalker.position = position;
            float distance = Vector2.Distance(previous, planetWalkerOffset) / PlanetWalkUnitsPerMetre;
            if (distance > .0001f)
            {
                Vector2 path = planetWalkerOffset - previous;
                float yaw = Mathf.Atan2(-path.x, -path.y) * Mathf.Rad2Deg;
                planetWalker.rotation = Quaternion.RotateTowards(planetWalker.rotation, Quaternion.Euler(0, yaw, 0), 700f * dt);
            }
            planetWalkerAppearance.Animate(position.y, distance / Mathf.Max(.001f, 4.1f * dt), distance, dt);
        }

        private void DrawPlanetSurfaceControls()
        {
            Rect panel = ActivePlanetCommands;
            if (planetSurfaceAction == SurfaceAction.Align)
            {
                DrawHudCard(new Rect(panel.x, panel.y, panel.width, 84f), Aqua);
                GUI.Label(new Rect(panel.x + 12, panel.y + 8, panel.width - 24, 23), "Посадка «Керна»", dialogueTitle);
                if (DrawHudButton(new Rect(panel.x + 12, panel.y + 39, panel.width - 24, 34), "Отменить посадку"))
                    planetSurfaceAction = SurfaceAction.Flight;
            }
            else if (planetSurfaceAction is SurfaceAction.Parked or SurfaceAction.Walking)
            {
                DrawHudCard(panel, Aqua);
                Rect first = new(panel.x + 8, panel.y + 29, panel.width - 16, 25);
                Rect second = new(panel.x + 8, panel.y + 59, panel.width - 16, 27);
                if (planetSurfaceAction == SurfaceAction.Parked)
                {
                    GUI.Label(new Rect(panel.x + 9, panel.y + 5, panel.width - 18, 22), "«Керн» · на стоянке", hudCaption);
                    if (DrawHudButton(first, "Выйти из корабля", primary: true))
                        DisembarkOnPlanet();
                    else if (DrawHudButton(second, "Взлететь"))
                        TakeOffFromPlanet();
                }
                else
                {
                    float distance = planetWalkerOffset.magnitude / PlanetWalkUnitsPerMetre;
                    GUI.Label(first, $"До «Керна» · {distance:0} м", hudCaption);
                    if (CanBoardPlanetShip && DrawHudButton(second, "На борт", primary: true))
                        BoardPlanetShip();
                    if (Application.isMobilePlatform)
                        DrawJoystick();
                }
            }
        }

        private void DrawPlanetSpeed()
        {
            Rect panel = PlanetSpeedPanel;
            DrawHudCard(panel, Aqua);
            DrawSurfaceSpeedDial(SpeedMode.Planet, planetTargetThrottle * 1000f,
                PlanetMaximumThrottle * 1000f, panel);
            if (planetDestination != null && DrawHudButton(new Rect(panel.xMax - 101f, panel.yMax - 37f, 91f, 29f), $"Темп ×{PlanetRates[planetRateIndex]:0}"))
                planetRateIndex = (planetRateIndex + 1) % PlanetRates.Length;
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
            planetTargetThrottle = Mathf.Max(planetTargetThrottle, .33f);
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
            DisposePlanetWalker();
            if (planetFlight != null)
            {
                if (trainingShip != null)
                    trainingShip.localScale = planetCruiseHullScale;
                view.nearClipPlane = planetFlightNearClip;
                planetFlight.Dispose();
            }
            planetSurfaceAction = SurfaceAction.Flight;
            planetFlight = null;
            planetCourseOpen = false;
            planetDestination = null;
        }

        private void DrawPlanetCruiseDetails()
        {
            Vector2 point = planetFlight.Coordinates;
            GUI.Label(new Rect(88, 92, 252, 24),
                $"{Mathf.Abs(point.y):0.000}° {(point.y >= 0 ? "с. ш." : "ю. ш.")}   " +
                $"{Mathf.Abs(point.x):0.000}° {(point.x >= 0 ? "в. д." : "з. д.")}", hudSmall);
            string status = planetFlightNotice ?? (planetDestination != null
                ? $"{planetDestination.displayName} · {planetDistanceToTarget:0.#} км"
                : planetCurrentSite?.displayName ?? "Ручной курс");
            GUI.Label(new Rect(88, 116, 252, 26), status, hudSmall);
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
