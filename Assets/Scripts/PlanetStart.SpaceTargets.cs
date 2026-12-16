using System;
using UnityEngine;

namespace EternalGalaxy
{
    [Flags]
    internal enum SpaceTargetActions { None = 0, Orbit = 1, Dock = 2, Land = 4 }

    public sealed partial class PlanetStart
    {
        private static readonly Rect SpaceOrderMenu = new(714, 77, 262, 100);
        private const int GiantIndex = 4;
        private int selectedSpaceTarget = -1;
        private Vector2? spaceSelectionPress;
        private Transform nearbySpaceBody;
        private int nearbySpaceBodyIndex = -1;
        private Vector3 planetLandingGate;

        private bool CanOrderSpaceFlight => inAcademyFlight && flightStage == FlightStage.FreeFlight
            && orbit != null && trainingShip != null && !ValleyFlightActive && !stationDocked && !OnDockCorridor;

        private static SpaceTargetActions SpaceActions(int target)
        {
            if (target == StationIndex)
                return SpaceTargetActions.Dock;
            if (target == EdenIndex)
                return SpaceTargetActions.Orbit | SpaceTargetActions.Land;
            return OrbitalDestinations[target].VisualRadius > 0f ? SpaceTargetActions.Orbit : SpaceTargetActions.None;
        }

        private static int SurveyFlightTarget(string id) => id switch
        {
            "Planet_2" => EdenIndex,
            "Moon_2_1" => MoonIndex,
            "Planet_6" => GiantIndex,
            "MERIDIAN" => StationIndex,
            _ => -1
        };

        private SpaceTargetActions SurveySpaceActions(string id)
        {
            int target = SurveyFlightTarget(id);
            return CanOrderSpaceFlight && target >= 0 ? SpaceActions(target) : SpaceTargetActions.None;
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
            if (!CanOrderSpaceFlight || target < 0 || target >= OrbitalDestinations.Length ||
                (SpaceActions(target) & action) == 0)
                return;
            selectedSpaceTarget = -1;
            SelectOrbitalDestination(target);
            flightActionsOpen = false;
            switch (action)
            {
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

        private static string SpaceBackdropId(int target) => target switch
        {
            EdenIndex => "Planet_2",
            MoonIndex => "Moon_2_1",
            GiantIndex => "Planet_6",
            _ => null
        };

        private void RefreshNearbySpaceBody(int target)
        {
            if (offlineSkyBodies == null || flightStage != FlightStage.FreeFlight || target == nearbySpaceBodyIndex)
                return;

            if (nearbySpaceBody != null)
            {
                nearbySpaceBody.gameObject.SetActive(false);
                string oldId = SpaceBackdropId(nearbySpaceBodyIndex);
                if (oldId != null && offlineSkyBodies.Find(oldId) is Transform oldBackdrop)
                    oldBackdrop.gameObject.SetActive(true);
            }

            nearbySpaceBody = null;
            nearbySpaceBodyIndex = target;
            string id = SpaceBackdropId(target);
            if (id == null)
                return;

            nearbySpaceBody = orbit.Find(OrbitalDestinations[target].Name);
            if (nearbySpaceBody == null)
            {
                switch (target)
                {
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
                }
                nearbySpaceBody = orbit.Find(OrbitalDestinations[target].Name);
            }
            nearbySpaceBody.gameObject.SetActive(true);
            if (offlineSkyBodies.Find(id) is Transform backdrop)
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
                selectedSpaceTarget = -1;
                return;
            }

            if (selectedSpaceTarget >= 0)
            {
                SpaceTargetActions actions = SpaceActions(selectedSpaceTarget);
                DrawHudCard(SpaceOrderMenu, Aqua);
                GUI.Label(new Rect(726, 83, 207, 27), OrbitalDestinations[selectedSpaceTarget].Name, dialogueTitle);
                if (DrawHudButton(new Rect(939, 81, 31, 26), "×"))
                    selectedSpaceTarget = -1;
                else if ((actions & SpaceTargetActions.Orbit) != 0 &&
                    DrawHudButton(new Rect(726, 110, 231, 27), "Выйти на орбиту"))
                    OrderSpaceTarget(selectedSpaceTarget, SpaceTargetActions.Orbit);
                else if ((actions & SpaceTargetActions.Dock) != 0 &&
                    DrawHudButton(new Rect(726, 110, 231, 27), "Стыковка"))
                    OrderSpaceTarget(selectedSpaceTarget, SpaceTargetActions.Dock);
                else if ((actions & SpaceTargetActions.Land) != 0 &&
                    DrawHudButton(new Rect(726, 142, 231, 27), "Высадка"))
                    OrderSpaceTarget(selectedSpaceTarget, SpaceTargetActions.Land);
                else if (actions == SpaceTargetActions.None)
                    GUI.Label(new Rect(726, 114, 231, 26), "Действия недоступны", hudCaption);
            }

            Event input = Event.current;
            if (input.button != 0)
                return;
            if (input.type == EventType.MouseDown)
                spaceSelectionPress = CanStartOrbitLook(input.mousePosition) ? input.mousePosition : null;
            else if (input.type == EventType.MouseUp && spaceSelectionPress is Vector2 press)
            {
                spaceSelectionPress = null;
                if ((input.mousePosition - press).sqrMagnitude <= 36f && CanStartOrbitLook(input.mousePosition))
                {
                    int target = PickLocalSpaceTarget(input.mousePosition);
                    if (target >= 0)
                    {
                        selectedSpaceTarget = target;
                        flightActionsOpen = false;
                        input.Use();
                    }
                }
            }
        }
    }
}
