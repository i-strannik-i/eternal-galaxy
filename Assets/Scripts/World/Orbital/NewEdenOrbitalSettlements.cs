using System;
using System.Collections.Generic;
using EternalGalaxy.World.Cities;
using EternalGalaxy.World.Topology;
using UnityEngine;

namespace EternalGalaxy.World.Orbital
{
    public sealed partial class NewEdenOrbitalVisualSlice
    {
        [SerializeField] private TextAsset settlementCatalog;
        [SerializeField] private Shader regionalShader;
        [SerializeField] private Texture2D regionalSurfaceAtlas;

        private CityDefinition[] settlements = Array.Empty<CityDefinition>();
        private CityDefinition activeSettlement;
        private NewEdenRegionalView regionalView;
        private KernJourney regionalFreight;
        private int freightLookFinger = -1;
        private Vector2 freightTouchPointer;
        private bool freightMouseLook;
        private Vector2 freightPointer;
        private Action<string, string, float, float> surfaceAction;
        private Func<KernSurfaceVisit> readSurfaceVisit;
        private float nextSurfaceWalk;
        private int surfaceWalkFinger = -1;
        private Vector2 surfaceWalkOrigin;
        private KernSurfaceVisit SurfaceVisit
        {
            get
            {
                var visit = readSurfaceVisit?.Invoke();
                return visit?.tripId == regionalFreight?.id && visit?.site == activeSettlement?.id ? visit : null;
            }
        }

        internal void SetSurfaceActions(Action<string, string, float, float> action, Func<KernSurfaceVisit> visit)
        {
            surfaceAction = action;
            readSurfaceVisit = visit;
        }
        private Camera orbitCamera;
        private bool catalogueOpen;
        private Vector2 catalogueScroll;
        private GUIStyle markerStyle;
        private readonly List<Rect> markerControls = new();

        public int SettlementCount => settlements.Length;
        public string ActiveSettlementId => activeSettlement?.id;
        public int RegionalBuildingCount => regionalView?.BuildingCount ?? 0;

        private void LoadSettlements()
        {
            if (settlementCatalog == null || regionalShader == null)
            {
                Debug.LogError("[New Eden orbital] Settlement catalogue or regional material is missing.");
                return;
            }

            var registry = JsonUtility.FromJson<CityRegistryAsset>(settlementCatalog.text);
            var unique = new HashSet<string>();
            var valid = new List<CityDefinition>();
            foreach (CityDefinition site in registry.cities)
            {
                if (site != null && site.IsValid() && unique.Add(site.id))
                    valid.Add(site);
                else
                    Debug.LogError("[New Eden orbital] Invalid or duplicate site in settlement catalogue.");
            }
            settlements = valid.ToArray();
        }

        public bool OpenSettlement(string id)
        {
            CityDefinition site = Array.Find(settlements, candidate => candidate.id == id);
            if (site == null)
                return false;
            if (activeSettlement?.id == id)
                return true;

            var cell = AnchorCell(site);
            if (cell.surfaceType != NewEdenSurfaceType.Land)
                return false;

            CloseSettlement();
            orbit.SetView(site.longitude, site.latitude, RegionDistance, true);
            SetSun(site.longitude - 33f, site.latitude + 12f);
            regionalView = new NewEdenRegionalView(transform, orbitCamera, regionalShader, regionalSurfaceAtlas,
                terrain.ImportedGrid, site, cell);
            activeSettlement = site;
            orbitCamera.enabled = false;
            orbit.enabled = false;
            catalogueOpen = false;
            return true;
        }

        public void CloseSettlement()
        {
            if (regionalView == null)
                return;
            regionalView.Dispose();
            regionalView = null;
            regionalFreight = null;
            activeSettlement = null;
            orbitCamera.enabled = true;
            orbit.enabled = true;
        }

        internal bool ShowKernTerminal(KernJourney journey)
        {
            string terminal = journey.status == "LOADING" ? journey.origin : journey.destination;
            if (!OpenSettlement(terminal))
                return false;
            regionalFreight = journey;
            regionalView.ShowFreight(journey, SurfaceVisit);
            return true;
        }

        private void ReadFreightLook()
        {
            if (Input.touchCount == 2)
            {
                Touch first = Input.GetTouch(0);
                Touch second = Input.GetTouch(1);
                if (first.fingerId != surfaceWalkFinger && second.fingerId != surfaceWalkFinger
                    && !OverControls(first.position) && !OverControls(second.position))
                {
                    float current = Vector2.Distance(first.position, second.position);
                    float previous = Vector2.Distance(first.position - first.deltaPosition, second.position - second.deltaPosition);
                    if (current > 1f && previous > 1f)
                        regionalView.LookAtFreight(Vector2.zero, previous / current);
                    freightLookFinger = -1;
                    return;
                }
            }
            if (Input.touchCount > 0)
            {
                for (int i = 0; i < Input.touchCount; i++)
                {
                    Touch touch = Input.GetTouch(i);
                    Vector2 origin = touch.position - touch.deltaPosition;
                    if (freightLookFinger < 0 && StartsFreightDrag(touch) && !OverControls(origin)
                        && (SurfaceVisit == null || origin.x >= Screen.safeArea.center.x))
                    {
                        freightLookFinger = touch.fingerId;
                        freightTouchPointer = origin;
                    }
                    if (touch.fingerId != freightLookFinger)
                        continue;
                    if (touch.phase != TouchPhase.Canceled)
                        regionalView.LookAtFreight((touch.position - freightTouchPointer) / HeliosSurvey.SurveyUiScale, 1f);
                    freightTouchPointer = touch.position;
                    if (touch.phase is TouchPhase.Ended or TouchPhase.Canceled)
                        freightLookFinger = -1;
                }
                return;
            }

            freightLookFinger = -1;
            Vector2 point = Input.mousePosition;
            if (Input.GetMouseButtonDown(1))
            {
                freightMouseLook = !OverControls(point);
                freightPointer = point;
            }
            if (!Input.GetMouseButton(1))
                freightMouseLook = false;
            if (freightMouseLook || !OverControls(point))
                regionalView.LookAtFreight(freightMouseLook ? (point - freightPointer) / HeliosSurvey.SurveyUiScale
                    : Vector2.zero, Mathf.Pow(.86f, Input.mouseScrollDelta.y));
            freightPointer = point;
        }

        private static bool StartsFreightDrag(Touch touch) => touch.phase == TouchPhase.Began
            || touch.phase is TouchPhase.Moved or TouchPhase.Ended && touch.deltaPosition.sqrMagnitude > 1f;

        private void ReadSurfaceWalk(KernSurfaceVisit visit)
        {
            if (visit == null)
            {
                surfaceWalkFinger = -1;
                return;
            }
            Vector2 steer = new(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            bool walkingTouch = false;
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch touch = Input.GetTouch(i);
                Vector2 origin = touch.position - touch.deltaPosition;
                if (surfaceWalkFinger < 0 && StartsFreightDrag(touch)
                    && origin.x < Screen.safeArea.center.x && !OverControls(origin))
                {
                    surfaceWalkFinger = touch.fingerId;
                    surfaceWalkOrigin = origin;
                }
                if (touch.fingerId != surfaceWalkFinger || touch.phase == TouchPhase.Canceled)
                    continue;
                walkingTouch = touch.phase != TouchPhase.Ended;
                steer += Vector2.ClampMagnitude((touch.position - surfaceWalkOrigin) / (48f * HeliosSurvey.SurveyUiScale), 1f);
            }
            if (!walkingTouch)
                surfaceWalkFinger = -1;
            if (steer.sqrMagnitude < .01f || Time.unscaledTime < nextSurfaceWalk)
                return;
            nextSurfaceWalk = Time.unscaledTime + .25f;
            Vector2 move = regionalView.FreightWalkDirection(Vector2.ClampMagnitude(steer, 1f));
            surfaceAction?.Invoke(visit.tripId, "walk", visit.x + move.x, visit.z + move.y);
        }

        private NewEdenTerrainCell AnchorCell(CityDefinition site)
        {
            int x = Mathf.Clamp(Mathf.FloorToInt(site.longitude + 180f), 0, 359);
            int y = Mathf.Clamp(Mathf.FloorToInt(site.latitude + 90f), 0, 179);
            return terrain.ImportedGrid.GetCell(x, y);
        }

        private Rect CatalogueRect()
        {
            Rect safe = Screen.safeArea;
            float scale = HeliosSurvey.SurveyUiScale;
            float width = Mathf.Min(safe.width / scale - 24f, 306f);
            return new Rect(safe.xMax / scale - width - 12f, (Screen.height - safe.yMax) / scale + 14f, width,
                Mathf.Min(510f, safe.height / scale - 28f));
        }

        private void DrawCatalogue()
        {
            Rect panel = CatalogueRect();
            PaintPanel(panel);
            GUI.Label(new Rect(panel.x + 10, panel.y + 6, panel.width - 47, 25), "Города и поселения", titleStyle);
            if (GUI.Button(new Rect(panel.xMax - 34, panel.y + 6, 25, 25), "×", controlStyle))
            {
                catalogueOpen = false;
                return;
            }

            GUI.Label(new Rect(panel.x + 10, panel.y + 32, panel.width - 20, 22), "Проектные площадки из реестра", infoStyle);
            var frame = new Rect(panel.x + 8, panel.y + 60, panel.width - 16, panel.height - 68);
            catalogueScroll = GUI.BeginScrollView(frame, catalogueScroll,
                new Rect(0, 0, frame.width - 18, settlements.Length * 32f), false, true);
            string chosen = null;
            for (int i = 0; i < settlements.Length; i++)
            {
                var site = settlements[i];
                bool previous = GUI.enabled;
                GUI.enabled = previous && AnchorCell(site).surfaceType == NewEdenSurfaceType.Land;
                if (GUI.Button(new Rect(0, i * 32f, frame.width - 20, 29), site.displayName, controlStyle))
                    chosen = site.id;
                GUI.enabled = previous;
            }
            GUI.EndScrollView();
            if (chosen != null)
                OpenSettlement(chosen);
        }

        private bool IsSettlementControl(Vector2 position)
        {
            if (catalogueOpen && CatalogueRect().Contains(position))
                return true;
            foreach (Rect marker in markerControls)
                if (marker.Contains(position))
                    return true;
            return false;
        }

        private void DrawSettlementMarkers()
        {
            markerStyle ??= new GUIStyle(GUI.skin.button)
            {
                fontSize = 14,
                normal = { textColor = new Color(0.94f, 0.961f, 0.80f) }
            };
            Vector3 localCamera = transform.InverseTransformPoint(orbitCamera.transform.position);
            float horizon = terrain.planetRadius / localCamera.magnitude;
            Vector3 observer = localCamera.normalized;
            Rect controls = Controls();
            Rect catalogue = CatalogueRect();
            markerControls.Clear();
            float scale = HeliosSurvey.SurveyUiScale;
            foreach (CityDefinition site in settlements)
            {
                Vector3 normal = Direction(site.longitude, site.latitude);
                if (Vector3.Dot(normal, observer) < horizon + 0.025f)
                    continue;
                NewEdenTerrainCell cell = AnchorCell(site);
                float radius = terrain.planetRadius + Mathf.Max(0, cell.surfaceElevationMeters) * terrain.verticalScalePerMeter;
                Vector3 screen = orbitCamera.WorldToScreenPoint(transform.TransformPoint(normal * radius));
                var pin = new Rect(screen.x / scale - 4f, (Screen.height - screen.y) / scale - 4f, 8f, 8f);
                if (screen.z <= 0f || !Screen.safeArea.Contains(new Vector2(screen.x, screen.y))
                    || controls.Overlaps(pin) || (catalogueOpen && catalogue.Overlaps(pin)))
                    continue;

                Color previous = GUI.color;
                GUI.color = site.kind == SettlementKind.City ? new Color(1f, 0.82f, 0.47f) : new Color(0.51f, 0.92f, 0.85f);
                GUI.DrawTexture(pin, Texture2D.whiteTexture);
                GUI.color = previous;

                bool showName = site.kind == SettlementKind.City || IsNearOrbit;
                Rect click = showName
                    ? new Rect(pin.xMax + 3f, pin.y - 7f, markerStyle.CalcSize(new GUIContent(site.displayName)).x + 8f, 23f)
                    : new Rect(pin.x - 7f, pin.y - 7f, 22f, 22f);
                if (click.xMax > Screen.safeArea.xMax / scale || controls.Overlaps(click)
                    || (catalogueOpen && catalogue.Overlaps(click))
                    || markerControls.Exists(previousMarker => previousMarker.Overlaps(click)))
                    continue;
                markerControls.Add(click);
                if (GUI.Button(click, showName ? site.displayName : "", showName ? markerStyle : GUIStyle.none)
                    && OpenSettlement(site.id))
                    return;
            }
        }

        private void DrawRegion()
        {
            Rect panel = Controls();
            PaintPanel(panel);
            float x = panel.x + 8, y = panel.y + 6, w = panel.width - 16;
            GUI.Label(new Rect(x, y, w, 22), activeSettlement.displayName, titleStyle);
            if (regionalFreight != null)
            {
                string phase = regionalFreight.status switch
                {
                    "LOADING" => "Погрузка на площадке",
                    "LANDING" => "Посадка «Керна»",
                    "UNLOADING" => "Посадка завершена · разгрузка",
                    _ => regionalFreight.cargo || regionalFreight.HasTypedFreight
                        ? "Груз принят на складе" : "Корабль на площадке"
                };
                var cargo = regionalFreight.freight;
                var visit = SurfaceVisit;
                GUI.Label(new Rect(x, y + 31, w, 25), phase, titleStyle);
                string details = visit != null ? "Пешком · обзор справа, движение слева"
                    : regionalFreight.HasTypedFreight ? $"{cargo.name} · {cargo.quantity} {cargo.unit}"
                    : regionalFreight.cargo ? "Служебный контейнер · 1 ед." : "Площадка прибытия";
                GUI.Label(new Rect(x, y + 62, w, 36), details, infoStyle);
                if (regionalFreight.status == "ARRIVED" && surfaceAction != null)
                {
                    float half = (w - 4f) * .5f;
                    if (visit == null && GUI.Button(new Rect(x, y + 103, w, 31), "Покинуть корабль", controlStyle))
                        surfaceAction(regionalFreight.id, "exit", 0f, 0f);
                    if (visit != null && Mathf.Abs(visit.z) <= KernNetwork.SurfaceBoardRange
                        && GUI.Button(new Rect(x, y + 103, half, 31), "На борт", controlStyle))
                        surfaceAction(regionalFreight.id, "board", 0f, 0f);
                    if (visit != null && visit.z < -2.7f && openFreight != null
                        && GUI.Button(new Rect(x + half + 4f, y + 103, half, 31), "Грузовой терминал", controlStyle))
                        openFreight(activeSettlement.id);
                }
                if (GUI.Button(new Rect(x, y + 137, w, 31), "К планете", controlStyle))
                    CloseSettlement();
                return;
            }
            string status = activeSettlement.isProvisionalAnchor ? "Проектная площадка" : "Площадка";
            GUI.Label(new Rect(x, y + 23, w, 19), $"{status} · {activeSettlement.latitude:0.0}°, {activeSettlement.longitude:0.0}°", infoStyle);
            GUI.Label(new Rect(x, y + 48, w, 18),
                $"Проектный штат · {KernNetwork.Residents(activeSettlement.id)}  |  На улице · {regionalView.VisibleResidents}", infoStyle);
            float button = (w - 8) / 3;
            if (GUI.Button(new Rect(x, y + 72, button, 27), "Поворот влево", controlStyle))
                regionalView.Rotate(-36f);
            if (GUI.Button(new Rect(x + button + 4, y + 72, button, 27), "Поворот вправо", controlStyle))
                regionalView.Rotate(36f);
            if (GUI.Button(new Rect(x + 2 * button + 8, y + 72, button, 27),
                regionalView.IsBroad ? "Застройка" : "Окрестности", controlStyle))
                regionalView.ToggleScale();
            if (GUI.Button(new Rect(x, y + 105, (w - 4) * .5f, 27), regionalView.Street ? "Облёт" : "Улица", controlStyle))
                regionalView.ToggleStreet();
            if (regionalView.Street && GUI.RepeatButton(new Rect(x + (w + 4) * .5f, y + 105, (w - 4) * .5f, 27),
                "Вдоль улицы", controlStyle))
                regionalView.WalkStreet();
            if (openFreight != null && GUI.Button(new Rect(x, y + 137, (w - 4) * .5f, 31), "Терминал «Керна»", controlStyle))
                openFreight(activeSettlement.id);
            if (GUI.Button(new Rect(x + (w + 4) * .5f, y + 137, (w - 4) * .5f, 31), "К планете", controlStyle))
                CloseSettlement();
        }

        private static void PaintPanel(Rect panel)
        {
            if (Event.current.type != EventType.Repaint)
                return;
            Color previous = GUI.color;
            GUI.color = new Color(0.036f, 0.070f, 0.112f, 0.94f);
            GUI.DrawTexture(panel, Texture2D.whiteTexture);
            GUI.color = previous;
        }
    }
}
