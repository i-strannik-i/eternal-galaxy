using System;
using System.IO;
using EternalGalaxy.World.Orbital;
using EternalGalaxy.World.Topology;
using UnityEngine;

namespace EternalGalaxy.World.Streaming
{
    [DisallowMultipleComponent]
    public sealed class NewEdenL1Pilot : MonoBehaviour
    {
        private const float EnterDistance = 32f;
        private const float ExitDistance = 42f;
        private static readonly Color[] SurfaceColors =
        {
            new Color(0.10f, 0.24f, 0.37f), new Color(0.14f, 0.34f, 0.43f),
            new Color(0.48f, 0.51f, 0.30f), new Color(0.17f, 0.39f, 0.46f)
        };

        [SerializeField] private NewEdenPlanetMacroTerrainPreview terrain;
        [SerializeField] private Camera pilotCamera;
        [SerializeField] private Shader surfaceShader;

        private Material[] materials;
        private string stats;
        private GUIStyle titleStyle;
        private float refreshAt;
        private float averageSeconds = 1f / 60f;
        private float maxMilliseconds;
        private float distance = 245f;
        private bool synthetic;
        private bool automatic;
        private bool near;
        private bool seamView;

        internal NewEdenL1Streaming Streaming { get; private set; }
        internal double StartupMs { get; private set; }

        private void Start()
        {
            if (terrain == null || pilotCamera == null || surfaceShader == null || !surfaceShader.isSupported)
            {
                Debug.LogError("[New Eden L1] Scene references or diagnostic shader are unavailable.");
                enabled = false;
                return;
            }

            var startup = System.Diagnostics.Stopwatch.StartNew();
            materials = Array.ConvertAll(SurfaceColors, color => new Material(surfaceShader) { color = color });
            NewEdenL1PatchSource fallback = null;
            var bounds = NewEdenL1Catalog.Cells;
            if (!terrain.BuildPreview(kind => materials[(int)kind], bounds,
                    (positions, normals) => fallback = new NewEdenL1PatchSource(positions, normals)))
            {
                enabled = false;
                return;
            }
            // This fixed inland test window uses a single parent material.
            for (int y = bounds.yMin; y < bounds.yMax; y++)
                for (int x = bounds.xMin; x < bounds.xMax; x++)
                    if (terrain.ImportedGrid.GetCell(x, y).surfaceType != NewEdenSurfaceType.Land)
                    {
                        terrain.BuildPreview(kind => materials[(int)kind]);
                        Debug.LogError("[New Eden L1] TEST WINDOW no longer matches the inland catalog.");
                        enabled = false;
                        return;
                    }

            Streaming = new NewEdenL1Streaming(terrain.transform, materials[(int)NewEdenSurfaceType.Land],
                NewEdenL1Catalog.DataPath, fallback);
            SetView(245f);
            StartupMs = startup.Elapsed.TotalMilliseconds;
        }

        private void Update()
        {
            if (Streaming == null)
                return;

            if (automatic && ((!near && distance <= EnterDistance) || (near && distance >= ExitDistance)))
            {
                near = !near;
                Streaming.Request(near ? 4 : 0, synthetic);
            }

            float dt = Time.unscaledDeltaTime;
            Streaming.Tick(Mathf.Min(dt, 1f / 30f));
            if (Time.frameCount > 2)
            {
                averageSeconds += (dt - averageSeconds) * 0.1f;
                maxMilliseconds = Mathf.Max(maxMilliseconds, dt * 1000f);
            }

            if (Time.unscaledTime < refreshAt)
                return;

            refreshAt = Time.unscaledTime + 0.12f;
            UpdateStats();
        }

        internal void SetView(float altitude, bool edge = false)
        {
            distance = altitude;
            seamView = edge;
            float lon = NewEdenL1Catalog.West + 2f;
            float lat = NewEdenL1Catalog.South + 2f;
            Vector3 outward = NewEdenOrbitalVisualSlice.Direction(lon, lat);
            Vector3 up = Vector3.ProjectOnPlane(Vector3.up, outward).normalized;
            Vector3 east = Vector3.Cross(up, outward);
            Vector3 target = altitude > 100f ? Vector3.zero : outward * (terrain.planetRadius + 2.4f);
            pilotCamera.fieldOfView = altitude > 100f ? 46f : 35f;
            pilotCamera.nearClipPlane = 0.5f;
            pilotCamera.farClipPlane = 700f;
            pilotCamera.transform.position = outward * (terrain.planetRadius + altitude)
                + (edge ? 2.7f * east : Vector3.zero);
            pilotCamera.transform.rotation = Quaternion.LookRotation(target - pilotCamera.transform.position, up);
        }

        internal void Select(int count, bool useSynthetic, bool cold = false)
        {
            synthetic = useSynthetic;
            automatic = false;
            Streaming.Request(count, synthetic, cold);
            UpdateStats();
        }

        internal void SetAutomatic(bool enable)
        {
            if (automatic == enable)
                return;
            automatic = enable;
            if (enable)
            {
                near = distance <= EnterDistance;
                Streaming.Request(near ? 4 : 0, synthetic);
            }
        }

        private void UpdateStats()
        {
            stats = $"LOD: {(Streaming.ActiveCount == 0 ? "L0" : "L1 / L0")}     L1 active: {Streaming.ActiveCount}/{Streaming.DesiredCount}     Pending: {Streaming.Pending}\n"
                + $"L0 fallback: {Streaming.ParentCount}/4 visible     Morph: {Streaming.Morph:P0}\n"
                + $"CPU payload: {Streaming.SnapshotBytes} B snapshots + <= {Streaming.StagingCapacity:N0} B staging\n"
                + $"Last read: {Streaming.LoadMs:F2} ms ({Streaming.LastRead})     Prep: {Streaming.PrepareMs:F2} ms\n"
                + $"Upload max: {Streaming.MaxUploadMs:F2} ms     Activate: {Streaming.ActivationMs:F2} ms     Release: {Streaming.ReleaseMs:F2} ms\n"
                + $"FPS: {1f / Mathf.Max(0.001f, averageSeconds):F1}     Frame: {averageSeconds * 1000f:F2} ms     Peak: {maxMilliseconds:F2} ms\n"
                + $"Cancelled: {Streaming.Cancelled}     Discarded: {Streaming.Stale}     Startup: {StartupMs:F0} ms";
        }

        private void OnGUI()
        {
            if (Streaming == null)
                return;

            float scale = Mathf.Min(1.25f, Mathf.Min(Screen.width / 1020f, Screen.height / 590f));
            var previous = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            titleStyle ??= new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold };
            GUILayout.BeginArea(new Rect(14, 14, 390, 338), GUI.skin.box);
            GUILayout.Label("NEW EDEN / L1 STREAMING PILOT", titleStyle);
            GUILayout.Label("TEST WINDOW / 66–70° E, 45–49° N");
            GUILayout.Label(synthetic ? "Synthetic stress field" : "DEM 1° / subdivided surface");
            GUILayout.Label(stats, GUILayout.MinHeight(134));
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("L0")) Select(0, synthetic);
            if (GUILayout.Button("1 child")) Select(1, synthetic);
            if (GUILayout.Button("2 children")) Select(2, synthetic);
            if (GUILayout.Button("4 children")) Select(4, synthetic);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Globe")) SetView(245f);
            if (GUILayout.Button("Window")) SetView(15f);
            if (GUILayout.Button("Seam")) SetView(9f, true);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(synthetic ? "Show DEM" : "Show synthetic"))
                Select(Streaming.DesiredCount, !synthetic);
            if (GUILayout.Button("Cold reload"))
                Select(Streaming.DesiredCount == 0 ? 4 : Streaming.DesiredCount, synthetic, true);
            GUILayout.EndHorizontal();
            SetAutomatic(GUILayout.Toggle(automatic, "Automatic LOD by camera altitude"));
            float zoom = GUILayout.HorizontalSlider(Mathf.Log(distance), Mathf.Log(8f), Mathf.Log(245f));
            if (Mathf.Abs(zoom - Mathf.Log(distance)) > 0.001f)
                SetView(Mathf.Exp(zoom), seamView);
            if (Streaming.Error != null)
                GUILayout.Label(Streaming.Error);
            GUILayout.EndArea();
            GUI.matrix = previous;
        }

        private void OnDestroy()
        {
            Streaming?.Dispose();
            if (materials != null)
                foreach (var material in materials)
                    Destroy(material);
        }

#if UNITY_EDITOR
        public static string SourceSha => NewEdenL1Catalog.SourceSha;
        public static string SnapshotPath => NewEdenL1Catalog.DataPath;
        public static string SnapshotPlayerName => NewEdenL1Catalog.PlayerFile;

        public static void ExportSnapshot(NewEdenPlanetMacroTerrainPreview source)
        {
            var path = NewEdenL1Catalog.DataPath;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            source.CaptureWindow(NewEdenL1Catalog.Cells,
                (positions, normals) => new NewEdenL1PatchSource(positions, normals).Write(path));
        }
#endif
    }
}
