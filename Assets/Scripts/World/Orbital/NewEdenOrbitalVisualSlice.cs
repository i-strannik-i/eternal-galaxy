using System.Collections.Generic;
using EternalGalaxy.World.Topology;
using UnityEngine;

namespace EternalGalaxy.World.Orbital
{
    [DisallowMultipleComponent]
    public sealed class NewEdenOrbitalVisualSlice : MonoBehaviour
    {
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

        private static readonly string[] CoastLabels = { "DEM shore", "Partition 0.7", "Group 5 relocation" };
        private readonly List<Material> materials = new List<Material>();
        private readonly Dictionary<NewEdenSurfaceType, Material> surface = new Dictionary<NewEdenSurfaceType, Material>();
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

            sky.material = OwnMaterial(spaceShader, "New Eden space");
            coastlines = new NewEdenOrbitalCoastlines(partitionMask, relocationMask);
            surface.Add(NewEdenSurfaceType.Land, OwnMaterial(landShader, "Land mineral and slope palette"));
            surface.Add(NewEdenSurfaceType.Ocean, CreateWater("Ocean", new Color(0.09f, 0.34f, 0.35f),
                new Color(0.012f, 0.07f, 0.16f), 0f));
            surface.Add(NewEdenSurfaceType.Water, CreateWater("Inland and coastal water", new Color(0.105f, 0.37f, 0.33f),
                new Color(0.028f, 0.115f, 0.17f), 0f));
            surface.Add(NewEdenSurfaceType.Lake, CreateWater("Lakes", new Color(0.16f, 0.51f, 0.48f),
                new Color(0.038f, 0.15f, 0.18f), 0.9f));

            var air = OwnMaterial(atmosphereShader, "Atmospheric scattering");
            air.SetFloat("_Strength", atmosphereDensity);
            var clouds = OwnMaterial(cloudsShader, "Procedural cloud cover");
            clouds.SetFloat("_Strength", cloudOpacity);
            shells = new NewEdenOrbitalShells(transform, terrain.planetRadius, air, clouds);
            foreach (Material material in surface.Values)
                material.SetFloat("_Radius", terrain.planetRadius);

            if (!terrain.BuildPreview(kind => surface[kind]))
            {
                enabled = false;
                return;
            }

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

        private Material CreateWater(string name, Color shallow, Color deep, float visualLevel)
        {
            Material material = OwnMaterial(oceanShader, name);
            material.SetColor("_Shallow", shallow);
            material.SetColor("_Deep", deep);
            material.SetFloat("_WaterLevel", visualLevel);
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
            foreach (Material material in materials)
                if (material.HasProperty("_SunDirection"))
                    material.SetVector("_SunDirection", direction);
        }

        public void SetCoastMode(int mode)
        {
            coastMode = Mathf.Clamp(mode, 0, CoastLabels.Length - 1);
            foreach (Material material in surface.Values)
                coastlines.Apply(material, coastMode);
        }

        public void SetClouds(bool visible) => shells.Clouds.SetActive(visible);

        public void SetAtmosphere(bool visible) => shells.Atmosphere.SetActive(visible);

        private void Update()
        {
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
                orbit.SetView(96f, -31f, RegionDistance);
        }

        private static Rect Controls()
        {
            Rect safe = Screen.safeArea;
            float width = Mathf.Min(safe.width - 24f, 274f);
            return new Rect(safe.xMin + 12f, Screen.height - safe.yMin - 113f, width, 101f);
        }

        private static bool OverControls(Vector2 position) =>
            Controls().Contains(new Vector2(position.x, Screen.height - position.y));

        private void OnGUI()
        {
            Rect panel = Controls();
            if (panel.width < 120 || panel.y < 0 || shells == null)
                return;

            titleStyle ??= new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleLeft, fontSize = 14, fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.87f, 0.94f, 1f) }
            };
            infoStyle ??= new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleLeft, fontSize = 12,
                normal = { textColor = new Color(0.70f, 0.80f, 0.88f) }
            };
            controlStyle ??= new GUIStyle(GUI.skin.button) { fontSize = 12 };
            if (Event.current.type == EventType.Repaint)
            {
                Color previous = GUI.color;
                GUI.color = new Color(0.036f, 0.070f, 0.112f, 0.94f);
                GUI.DrawTexture(panel, Texture2D.whiteTexture);
                GUI.color = previous;
            }

            float x = panel.x + 8;
            float y = panel.y + 6;
            float w = panel.width - 16;
            GUI.Label(new Rect(x, y, w, 20), IsNearOrbit ? "NEW EDEN  /  L1 NEAR ORBIT" : "NEW EDEN  /  L0 FAR ORBIT", titleStyle);
            GUI.Label(new Rect(x, y + 20, w, 17), "DEM — design data", infoStyle);
            if (GUI.Button(new Rect(x, y + 40, w, 22),
                coastMode == 0 ? CoastLabels[0] : CoastLabels[coastMode] + " — candidate", controlStyle))
                SetCoastMode((coastMode + 1) % CoastLabels.Length);
            float button = (w - 8) / 3;
            if (GUI.Button(new Rect(x, y + 66, button, 22), CloudsVisible ? "Clouds on" : "Clouds off", controlStyle))
                SetClouds(!CloudsVisible);
            if (GUI.Button(new Rect(x + button + 4, y + 66, button, 22), AtmosphereVisible ? "Air on" : "Air off", controlStyle))
                SetAtmosphere(!AtmosphereVisible);
            if (GUI.Button(new Rect(x + 2 * button + 8, y + 66, button, 22),
                IsNearOrbit ? "Full disk" : "Targon", controlStyle))
                ShowOtherScale();
        }

        private void OnDestroy()
        {
            coastlines?.Dispose();
            shells?.Dispose();
            foreach (Material material in materials)
                Destroy(material);
        }
    }
}
