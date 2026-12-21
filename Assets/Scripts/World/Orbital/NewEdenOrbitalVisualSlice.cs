using System;
using System.Collections.Generic;
using EternalGalaxy.World.Topology;
using UnityEngine;

namespace EternalGalaxy.World.Orbital
{
    [DisallowMultipleComponent]
    public sealed partial class NewEdenOrbitalVisualSlice : MonoBehaviour
    {
        internal const string SceneName = "NewEdenOrbitalVisualSliceV1";

        private System.Action returnToFlight;
        private Func<bool> overlayOpen;
        private Action<Rect> drawEskin;
        private Func<string, string> freightPlace;
        private const float OverviewDistance = 380f;
        private const float RegionDistance = 207f;
        private const float NearThreshold = 330f;

        [SerializeField] private NewEdenPlanetMacroTerrainPreview terrain;
        [SerializeField] private NewEdenMacroOrbitControls orbit;
        [SerializeField] private Skybox sky;
        [SerializeField] private Shader landShader;
        [SerializeField] private Shader oceanShader;
        [SerializeField] private Shader atmosphereShader;
        [SerializeField] private Shader cloudsShader;
        [SerializeField] private Shader spaceShader;
        [SerializeField] private TextAsset partitionMask;
        [SerializeField] private TextAsset relocationMask;
        [SerializeField, Range(0, 1)] private float atmosphereDensity = 0.85f;
        [SerializeField, Range(0, 1)] private float cloudOpacity = 0.82f;
        [SerializeField, Range(0f, 3f)]
        [Tooltip("Provisional visual lighting gain on DEM slopes. The mesh and DEM elevations do not change.")]
        private float reliefContrast = 1.85f;

        private static readonly string[] CoastLabels = { "Берег по DEM", "Контур Partition 0.7", "Контур группы 5" };
        private static readonly (string Name, float Longitude, float Latitude)[] Regions =
        {
            ("Эдем", 0.5f, 42.5f), ("Верес", -63.5f, 14.5f),
            ("Таргон", 68.5f, 46.5f), ("Аурис", 25.5f, -39.5f)
        };
        private readonly List<Material> materials = new List<Material>();
        private Material orbitSky;
        private Material land;
        private Material water;
        private NewEdenOrbitalDemOptics demOptics;
        private NewEdenOrbitalCoastlines coastlines;
        private NewEdenOrbitalShells shells;
        private GUIStyle titleStyle;
        private GUIStyle infoStyle;
        private GUIStyle controlStyle;
        private int coastMode;

        public int CoastMode => coastMode;
        public bool IsNearOrbit => orbit.Distance < NearThreshold;
        public bool CloudsVisible => shells != null && shells.Clouds.activeSelf;
        public bool AtmosphereVisible => shells != null && shells.Atmosphere.activeSelf;

        private void Start()
        {
            if (terrain == null || orbit == null || sky == null
                || landShader == null || oceanShader == null || atmosphereShader == null
                || cloudsShader == null || spaceShader == null)
            {
                Debug.LogError("[New Eden orbital] Scene references are incomplete.");
                enabled = false;
                return;
            }

            orbitSky = OwnMaterial(spaceShader, "New Eden space");
            orbitSky.SetTexture("_GalacticMap", Resources.Load<Texture2D>("Colony/GalacticSky"));
            Quaternion galacticTilt = Quaternion.Euler(97f, 172f, -23f);
            orbitSky.SetVector("_GalacticRotation",
                new Vector4(galacticTilt.x, galacticTilt.y, galacticTilt.z, galacticTilt.w));
            sky.material = orbitSky;
            coastlines = new NewEdenOrbitalCoastlines(partitionMask, relocationMask);
            land = OwnMaterial(landShader, "DEM surface relief");
            water = OwnMaterial(oceanShader, "DEM optical water");

            var air = OwnMaterial(atmosphereShader, "Atmospheric scattering");
            air.SetFloat("_Strength", atmosphereDensity);
            var clouds = OwnMaterial(cloudsShader, "Procedural cloud cover");
            clouds.SetFloat("_Strength", cloudOpacity);
            shells = new NewEdenOrbitalShells(transform, terrain.planetRadius, air, clouds);

            if (!terrain.BuildPreview(kind => kind == NewEdenSurfaceType.Land ? land : water))
            {
                enabled = false;
                return;
            }

            demOptics = new NewEdenOrbitalDemOptics(terrain.ImportedGrid);
            demOptics.Apply(land, reliefContrast);
            demOptics.Apply(water, reliefContrast);

            HeliosSurvey.SetRenderLayer(transform);
            orbitCamera = sky.GetComponent<Camera>();
            orbitCamera.cullingMask = 1 << HeliosSurvey.RenderLayer;
            LoadSettlements();
            SetSun(54f, 15f);
            SetCoastMode(0);
            orbit.Configure(11f, 89.5f, OverControls, true);
            orbit.SetView(23f, 21f, OverviewDistance, true);
        }

        private Material OwnMaterial(Shader shader, string name)
        {
            var material = new Material(shader) { name = name };
            materials.Add(material);
            return material;
        }

        public static Vector3 Direction(float longitude, float latitude)
        {
            float lon = longitude * Mathf.Deg2Rad;
            float lat = latitude * Mathf.Deg2Rad;
            float horizontal = Mathf.Cos(lat);
            return new Vector3(horizontal * Mathf.Cos(lon), Mathf.Sin(lat), horizontal * Mathf.Sin(lon));
        }

        public void SetSun(float longitude, float latitude)
        {
            Vector3 direction = transform.TransformDirection(Direction(longitude, latitude));
            // The offline inspection uses a controllable sun. Its disc follows that same light.
            Vector3 position = transform.position + direction * 150000f;
            orbitSky.SetVector("_HeliosPosition", new Vector4(position.x, position.y, position.z, 697f));
            foreach (Material material in materials)
                if (material.HasProperty("_SunDirection"))
                    material.SetVector("_SunDirection", direction);
        }

        public void SetCoastMode(int mode)
        {
            coastMode = Mathf.Clamp(mode, 0, CoastLabels.Length - 1);
            coastlines.Apply(land, coastMode);
            coastlines.Apply(water, coastMode);
        }

        public void SetClouds(bool visible) => shells.Clouds.SetActive(visible);

        public void SetAtmosphere(bool visible) => shells.Atmosphere.SetActive(visible);

        private void Update()
        {
            UpdateCourier();
            if (overlayOpen?.Invoke() == true)
                return;
            if (regionalView != null)
            {
                if (regionalFreight == null)
                    regionalView.UpdateStreet();
                else
                {
                    var visit = SurfaceVisit;
                    ReadSurfaceWalk(visit);
                    ReadFreightLook();
                    regionalView.ShowFreight(regionalFreight, visit);
                }
                if (Input.GetKeyDown(KeyCode.Escape))
                    CloseSettlement();
                return;
            }

            if (Input.GetKeyDown(KeyCode.C))
                SetCoastMode((coastMode + 1) % CoastLabels.Length);
            if (Input.GetKeyDown(KeyCode.X))
                SetClouds(!CloudsVisible);
            if (Input.GetKeyDown(KeyCode.A))
                SetAtmosphere(!AtmosphereVisible);
            if (Input.GetKeyDown(KeyCode.R))
                ShowOtherScale();
        }

        private void ShowOtherScale()
        {
            if (IsNearOrbit)
                orbit.SetView(23f, 21f, OverviewDistance);
            else
                orbit.SetView(68.5f, 46.5f, RegionDistance);
        }

        internal void SetReturnAction(System.Action action)
        {
            returnToFlight = action;
        }

        internal void AttachEskin(Func<bool> isOpen, Action<Rect> draw, Func<string, string> place)
        {
            overlayOpen = isOpen;
            drawEskin = draw;
            freightPlace = place;
            if (TryGetComponent(out NewEdenMacroFrameRateDisplay diagnostics))
                diagnostics.enabled = false;
        }

        private KernJourney DisplayedJourney => courier != null && courier.gameObject.activeSelf
            && readJourney?.Invoke() is { status: "IN_TRANSIT" } journey ? journey : null;

        private Rect Controls()
        {
            Rect safe = Screen.safeArea;
            float scale = HeliosSurvey.SurveyUiScale;
            float width = Mathf.Min(safe.width / scale - 24f, 396f);
            float height = DisplayedJourney != null && drawEskin != null ? 118f
                : regionalView != null ? 191f : returnToFlight != null ? 218f : 155f;
            return new Rect(safe.xMin / scale + 12f, (Screen.height - safe.yMin) / scale - height - 12f, width, height);
        }

        private bool OverControls(Vector2 position)
        {
            var guiPoint = new Vector2(position.x, Screen.height - position.y) / HeliosSurvey.SurveyUiScale;
            return overlayOpen?.Invoke() == true || Controls().Contains(guiPoint) || IsSettlementControl(guiPoint);
        }

        private void OnGUI()
        {
            if (overlayOpen?.Invoke() == true)
                return;
            float scale = HeliosSurvey.SurveyUiScale;
            Matrix4x4 matrix = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            try
            {
                DrawOrbitalControls();
            }
            finally
            {
                GUI.matrix = matrix;
            }
        }

        private void DrawOrbitalControls()
        {
            Rect panel = Controls();
            if (panel.width < 120 || panel.y < 0)
                return;

            titleStyle ??= new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleLeft, fontSize = 16, fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.87f, 0.94f, 1f) }
            };
            infoStyle ??= new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleLeft, fontSize = 14,
                normal = { textColor = new Color(0.70f, 0.80f, 0.88f) }
            };
            controlStyle ??= new GUIStyle(GUI.skin.button) { fontSize = 14, wordWrap = true, padding = new RectOffset(4, 4, 3, 3) };
            if (regionalView != null)
            {
                DrawRegion();
                return;
            }
            PaintPanel(panel);

            float x = panel.x + 8;
            float y = panel.y + 6;
            float w = panel.width - 16;
            if (DisplayedJourney is { } trip && drawEskin != null)
            {
                drawEskin(new Rect(x, y, w, 33));
                GUI.Label(new Rect(x, y + 34, w, 21), trip.cargo ? "«Керн» · доставка груза" : "«Керн» · перелёт", titleStyle);
                long seconds = Math.Max(0, trip.legEndUnix - DateTimeOffset.UtcNow.ToUnixTimeSeconds());
                GUI.Label(new Rect(x, y + 55, w, 22), $"{freightPlace?.Invoke(trip.legTo)} · {seconds} с", infoStyle);
                if (GUI.Button(new Rect(x, y + 80, w, 25), "Закрыть обзор", controlStyle))
                    ReturnToFlight();
                else
                    DrawSettlementMarkers();
                return;
            }
            if (returnToFlight != null && GUI.Button(new Rect(x, y + 150, w, 22), "Закрыть обзор", controlStyle))
            {
                ReturnToFlight();
                return;
            }

            if (shells == null)
            {
                GUI.Label(new Rect(x, y, w, 20), "Рельеф недоступен", titleStyle);
                return;
            }
            GUI.Label(new Rect(x, y, w, 20), IsNearOrbit ? "Новая Эдем · низкая орбита" : "Новая Эдем · общий вид", titleStyle);
            GUI.Label(new Rect(x, y + 20, w, 17), "Рельеф по DEM 1° · проектная модель климата", infoStyle);
            if (GUI.Button(new Rect(x, y + 40, w, 22),
                coastMode == 0 ? CoastLabels[0] : CoastLabels[coastMode] + " · кандидат", controlStyle))
                SetCoastMode((coastMode + 1) % CoastLabels.Length);
            float button = (w - 8) / 3;
            if (GUI.Button(new Rect(x, y + 66, button, 22), CloudsVisible ? "Облака · вкл." : "Облака · выкл.", controlStyle))
                SetClouds(!CloudsVisible);
            if (GUI.Button(new Rect(x + button + 4, y + 66, button, 22), AtmosphereVisible ? "Воздух · вкл." : "Воздух · выкл.", controlStyle))
                SetAtmosphere(!AtmosphereVisible);
            if (GUI.Button(new Rect(x + 2 * button + 8, y + 66, button, 22),
                IsNearOrbit ? "Общий вид" : "Приблизить", controlStyle))
                ShowOtherScale();

            float regionWidth = (w - 12) / Regions.Length;
            for (int i = 0; i < Regions.Length; i++)
            {
                var region = Regions[i];
                if (GUI.Button(new Rect(x + i * (regionWidth + 4), y + 93, regionWidth, 22), region.Name, controlStyle))
                {
                    orbit.SetView(region.Longitude, region.Latitude, RegionDistance);
                    SetSun(region.Longitude - 33f, region.Latitude + 12f);
                }
            }
            if (settlements.Length > 0 && GUI.Button(new Rect(x, y + 121, w, 24),
                $"Города и поселения ({settlements.Length})", controlStyle))
                catalogueOpen = !catalogueOpen;

            if (openFreight != null && GUI.Button(new Rect(x, y + 176, w, 26), "Рейсы «Керна»", controlStyle))
                openFreight(null);
            DrawSettlementMarkers();
            if (catalogueOpen && regionalView == null)
                DrawCatalogue();
        }

        private void ReturnToFlight()
        {
            var action = returnToFlight;
            returnToFlight = null;
            action?.Invoke();
        }

        private void OnDestroy()
        {
            regionalView?.Dispose();
            coastlines?.Dispose();
            demOptics?.Dispose();
            shells?.Dispose();
            foreach (Material material in materials)
                Destroy(material);
        }
    }
}
