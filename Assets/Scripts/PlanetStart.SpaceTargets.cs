using System;
using UnityEngine;

namespace EternalGalaxy
{
    [Flags]
    internal enum SpaceTargetActions { None = 0, Orbit = 1, Dock = 2, Land = 4, Fly = 8, Focus = 16, Approach = 32 }

    public sealed partial class PlanetStart
    {
        private readonly ObjectEdgeMenu spaceObjectMenu = new();
        private ObjectEdgeMenu.Entry[] spaceObjects;
        private ObjectEdgeMenu.Entry[] SpaceObjects => spaceObjects ??= Array.ConvertAll(OrbitalDestinations, body =>
            new ObjectEdgeMenu.Entry(body.Name, body.Name, body.Kind switch
            {
                "Звезда" => ObjectEdgeMenu.Kind.Star,
                "Спутник Новой Эдем" => ObjectEdgeMenu.Kind.Moon,
                "Транспорт и торговля" or "Межсистемный портал" => ObjectEdgeMenu.Kind.Station,
                "Астероидное поле" => ObjectEdgeMenu.Kind.Belt,
                _ => ObjectEdgeMenu.Kind.Planet
            }));
        private static int FindLocalTarget(string name) => Array.FindIndex(OrbitalDestinations, item => item.Name == name);

        internal static Rect ObjectMenuViewport(out Rect layout, out float scale)
        {
            layout = InterfaceArea(out scale);
            Rect safe = HudDragBounds(Screen.safeArea, Screen.height, layout, scale);
            safe.xMax = (Screen.safeArea.xMax - layout.x) / scale;
            return safe;
        }
        private const int GiantIndex = 4;

        private Vector2? spaceSelectionPress;
        private Transform nearbySpaceBody;
        private int nearbySpaceBodyIndex = -1;
        private Vector3 planetLandingGate;

        private bool CanPilotInOrbit => inAcademyFlight && orbit != null && trainingShip != null
            && !ValleyFlightActive && !stationDocked && !OnDockCorridor;
        private bool CanOrderSpaceFlight => CanPilotInOrbit && flightStage == FlightStage.FreeFlight;

        private static SpaceTargetActions SpaceActions(int target)
        {
            if (target == StationIndex)
                return SpaceTargetActions.Dock;
            if (target == EdenIndex)
                return SpaceTargetActions.Approach | SpaceTargetActions.Orbit | SpaceTargetActions.Land;
            return OrbitalDestinations[target].VisualRadius > 0f
                ? SpaceTargetActions.Approach | SpaceTargetActions.Orbit : SpaceTargetActions.None;
        }

        private static int SurveyFlightTarget(string id) => string.IsNullOrEmpty(id) ? -1 :
            Array.FindIndex(OrbitalDestinations, body => body.CatalogId == id);

        private SpaceTargetActions ActiveSpaceActions(int target)
        {
            if (target < 0 || target >= OrbitalDestinations.Length || !CanPilotInOrbit)
                return SpaceTargetActions.None;
            if (CanOrderSpaceFlight)
                return SpaceActions(target);
            return flightStage == FlightStage.Survey && target == MoonIndex
                ? SpaceTargetActions.Approach : SpaceTargetActions.None;
        }

        private SpaceTargetActions SurveySpaceActions(string id) => ActiveSpaceActions(SurveyFlightTarget(id));

        private SpaceTargetActions InactiveSurveyManeuvers(string id)
        {
            int target = SurveyFlightTarget(id);
            if (target < 0)
                return SpaceTargetActions.None;
            return SpaceActions(target) & ~ActiveSpaceActions(target) &
                (SpaceTargetActions.Approach | SpaceTargetActions.Orbit);
        }

        private void ExecuteSurveySpaceAction(string id, SpaceTargetActions action)
        {
            if ((SurveySpaceActions(id) & action) == 0)
                return;
            CloseKernSystemView();
            OrderSpaceTarget(SurveyFlightTarget(id), action);
        }

        private void OrderSpaceTarget(int target, SpaceTargetActions action)
        {
            if ((ActiveSpaceActions(target) & action) == 0)
                return;

            SelectOrbitalDestination(target);
            flightActionsOpen = false;
            switch (action)
            {
                case SpaceTargetActions.Approach:
                    StartFlightOrder(FlightOrder.Approach);
                    break;
                case SpaceTargetActions.Orbit:
                    StartFlightOrder(FlightOrder.Orbit);
                    break;
                case SpaceTargetActions.Dock:
                    if (CanDock)
                        DockAtMeridian();
                    else
                        StartFlightOrder(FlightOrder.Dock);
                    break;
                case SpaceTargetActions.Land:
                    Vector3 centre = OrbitalDestinations[EdenIndex].Position;
                    Vector3 radial = trainingShip.localPosition - centre;
                    Vector3 direction = radial.sqrMagnitude > .01f ? radial.normalized : Vector3.up;
                    planetLandingGate = centre + direction * (OrbitalDestinations[EdenIndex].VisualRadius + 24f);
                    orbitMarker.localPosition = planetLandingGate;
                    StartFlightOrder(FlightOrder.Land);
                    break;
            }
        }

        private static string SpaceBackdropId(int target) =>
            target >= 0 && target < OrbitalDestinations.Length ? OrbitalDestinations[target].CatalogId : null;

        private void RefreshNearbySpaceBody(int target)
        {
            if (flightStage != FlightStage.FreeFlight || target == nearbySpaceBodyIndex)
                return;

            if (nearbySpaceBody != null)
            {
                if (offlineSkyBodies != null)
                {
                    nearbySpaceBody.gameObject.SetActive(false);
                    string oldId = SpaceBackdropId(nearbySpaceBodyIndex);
                    if (oldId != null && offlineSkyBodies.Find(oldId) is Transform oldBackdrop)
                        oldBackdrop.gameObject.SetActive(true);
                }
            }

            nearbySpaceBody = null;
            nearbySpaceBodyIndex = target;
            string id = SpaceBackdropId(target);
            if (id == null || target == StationIndex)
                return;

            nearbySpaceBody = orbit.Find(OrbitalDestinations[target].Name);
            if (nearbySpaceBody == null)
            {
                switch (target)
                {
                    case 1:
                        BuildOrbitalBody(target, Resources.Load<Texture2D>("Colony/AshSurface"), 0f, longitude: .21f);
                        break;
                    case EdenIndex:
                        BuildOrbitalBody(target, Resources.Load<Texture2D>("Colony/EdenSurface"), 1f,
                            new Color(.15f, .45f, 1f, .91f), .57f);
                        break;
                    case MoonIndex:
                        BuildOrbitalBody(target, selenaMap, 0f, longitude: .22f);
                        break;
                    case GiantIndex:
                        BuildOrbitalBody(target, granMap, 2f, new Color(.57f, .66f, .79f, .36f), .52f);
                        break;
                    default:
                        BuildCatalogPlanet(target);
                        break;
                }
                nearbySpaceBody = orbit.Find(OrbitalDestinations[target].Name);
            }
            nearbySpaceBody.gameObject.SetActive(true);
            if (offlineSkyBodies != null && offlineSkyBodies.Find(id) is Transform backdrop)
                backdrop.gameObject.SetActive(false);
        }

        private int PickLocalSpaceTarget(Vector2 logical)
        {
            Rect layout = InterfaceArea(out float scale);
            Vector2 screen = new(layout.x + logical.x * scale, Screen.height - layout.y - logical.y * scale);
            int best = -1;
            float depth = float.PositiveInfinity;
            for (int i = 0; i < OrbitalDestinations.Length; i++)
            {
                OrbitalDestination destination = OrbitalDestinations[i];
                Transform local = orbit.Find(destination.Name);
                float radius = i == StationIndex ? 45f : Mathf.Max(8f, destination.VisualRadius);
                Vector3 world = i == StationIndex ? orbit.TransformPoint(destination.Position) : Vector3.zero;
                if (i != StationIndex)
                {
                    if (local == null || !local.gameObject.activeInHierarchy)
                    {
                        string id = SpaceBackdropId(i);
                        local = id != null && offlineSkyBodies != null ? offlineSkyBodies.Find(id) : null;
                        if (local == null || !local.gameObject.activeInHierarchy)
                            continue;
                        radius = local.lossyScale.x * .5f;
                    }
                    world = local.position;
                }

                Vector3 point = view.WorldToScreenPoint(world);
                if (point.z <= view.nearClipPlane || point.z >= depth)
                    continue;
                float pixels = Vector2.Distance(point, view.WorldToScreenPoint(world + view.transform.right * radius));
                if (Vector2.Distance(screen, point) > Mathf.Max(18f * scale, pixels))
                    continue;
                best = i;
                depth = point.z;
            }
            return best;
        }

        private void DrawSpaceObjectMenu()
        {
            if (!CanOrderSpaceFlight)
            {
                spaceSelectionPress = null;
                spaceObjectMenu.Reset();
                return;
            }

            spaceObjectMenu.Draw(ObjectMenuViewport(out _, out _), SpaceObjects,
                entry => SpaceActions(FindLocalTarget(entry.Id)),
                (entry, action) => OrderSpaceTarget(FindLocalTarget(entry.Id), action));

            Event input = Event.current;
            if (input.button != 0)
                return;
            if (input.type == EventType.MouseDown)
                spaceSelectionPress = CanStartOrbitLook(input.mousePosition) ? input.mousePosition : null;
            else if (input.type == EventType.MouseUp && spaceSelectionPress is Vector2 press)
            {
                spaceSelectionPress = null;
                if ((input.mousePosition - press).sqrMagnitude <= FlightPointerDragDistanceSquared && CanStartOrbitLook(input.mousePosition))
                {
                    int target = PickLocalSpaceTarget(input.mousePosition);
                    if (target >= 0)
                    {
                        spaceObjectMenu.Select(SpaceObjects[target]);
                        flightActionsOpen = false;
                        input.Use();
                    }
                }
            }
        }
    }
}
