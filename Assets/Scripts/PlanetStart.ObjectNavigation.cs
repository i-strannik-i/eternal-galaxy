using System;
using EternalGalaxy.World.Cities;
using EternalGalaxy.World.Orbital;
using UnityEngine;

namespace EternalGalaxy
{
    public sealed partial class PlanetStart
    {
        private readonly ObjectEdgeMenu planetObjectMenu = new();
        private ObjectEdgeMenu.Entry[] planetObjects;
        private CityDefinition queuedPlanetSite;
        private bool queuedPlanetLanding, startingPortDescent;
        private CityDefinition airportDestination;

        private bool CanOrderPlanetFlight => valleyFlightPhase == ValleyFlightPhase.Cruise ||
            (HasPlanetCruise && planetSurfaceAction is SurfaceAction.Flight or SurfaceAction.Parked);

        private void DrawPlanetObjectRail()
        {
            if (!CanOrderPlanetFlight || planetMapOpen)
            {
                planetObjectMenu.Reset();
                return;
            }

            LoadKernCities();
            planetObjects ??= Array.ConvertAll(kernCities, site => new ObjectEdgeMenu.Entry(
                site.id, site.displayName, site.kind switch
                {
                    SettlementKind.City => ObjectEdgeMenu.Kind.City,
                    SettlementKind.RegionalSettlement => ObjectEdgeMenu.Kind.Settlement,
                    _ => ObjectEdgeMenu.Kind.Outpost
                }));
            planetObjectMenu.Draw(ObjectMenuViewport(out _, out _), planetObjects,
                entry => PlanetObjectActions(FindPlanetSite(entry.Id)),
                (entry, action) => OrderPlanetObject(FindPlanetSite(entry.Id), action));
        }

        private CityDefinition FindPlanetSite(string id) => Array.Find(kernCities, site => site.id == id);

        private static SpaceTargetActions PlanetObjectActions(CityDefinition site)
        {
            if (site == null)
                return SpaceTargetActions.None;
            return SpaceTargetActions.Fly | SpaceTargetActions.Land;
        }

        private void OrderPlanetObject(CityDefinition site, SpaceTargetActions action)
        {
            if (!CanOrderPlanetFlight || (PlanetObjectActions(site) & action) == 0)
                return;
            bool landing = action == SpaceTargetActions.Land;
            if (!HasPlanetCruise || planetSurfaceAction == SurfaceAction.Parked)
            {
                if (!HasPlanetCruise && !BeginPlanetDeparture())
                    return;
                queuedPlanetSite = site;
                queuedPlanetLanding = landing;
                if (HasPlanetCruise)
                    TakeOffFromPlanet();
                return;
            }

            SetPlanetCourse(site);
            if (planetDistanceToTarget > 24f)
                planetRateIndex = Mathf.Max(planetRateIndex, 2);
            if (!landing)
                return;
            if (site.id != KernNetwork.Valley && !planetFlight.PrepareAirport(site))
            {
                StopSurfaceFlight();
                planetFlightNotice = "Площадка космопорта недоступна";
                return;
            }
            airportDestination = site;
            planetDistanceToTarget = planetFlight.DistanceTo(PlanetCourseDirection(site));
            if (planetDistanceToTarget > 24f)
                planetRateIndex = Mathf.Max(planetRateIndex, 2);
        }

        private void ApplyQueuedPlanetOrder()
        {
            if (queuedPlanetSite == null)
                return;
            CityDefinition site = queuedPlanetSite;
            queuedPlanetSite = null;
            OrderPlanetObject(site, queuedPlanetLanding ? SpaceTargetActions.Land : SpaceTargetActions.Fly);
        }

        private Vector3 PlanetCourseDirection(CityDefinition site) =>
            airportDestination != null && site.id != KernNetwork.Valley
                ? planetFlight.AirportDirection : NewEdenOrbitalVisualSlice.Direction(site.longitude, site.latitude);

        private void TickStartingPortDescent()
        {
            float t = Mathf.SmoothStep(0f, 1f, valleyFlightElapsed / 4f);
            trainingShip.position = SpaceportPad + Vector3.up * Mathf.Lerp(13f, 2.4f, t);
            valleyAgl = trainingShip.position.y - SampleLandscapeSurface(trainingShip.position.x, trainingShip.position.z);
            if (valleyFlightElapsed >= 4f)
                EndAcademyFlight();
        }
    }
}
