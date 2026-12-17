using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using EternalGalaxy.World.Topology;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Debug = UnityEngine.Debug;

namespace EternalGalaxy.Editor.World
{
    public static class UnityValidation
    {
        private const string Arrival = "Assets/Scenes/ArrivalTitle.unity";
        private const string Planet = "Assets/Scenes/PlanetStart.unity";
        private const string OrbitalSlice = "Assets/Scenes/NewEdenOrbitalVisualSliceV1.unity";
        private const string Flight = "Assets/Scenes/FlightPrototype.unity";
        private const string BasePreview = "Assets/Scenes/NewEdenPlanetPreview.unity";
        private const string CandidatePreview = "Assets/Scenes/NewEdenPlanetPreview_Group5RelocationCandidate.unity";
        private const string TerrainAsset = "Assets/Resources/World/NewEdenTerrainGrid_1deg_0_1.asset";

        public static void Validate()
        {
            RequireSceneComponent<PlanetStart>(Planet);
            RequireSceneComponent<ArrivalTitle>(Arrival);
            RequireSceneComponent<FlightPrototype>(Flight);
            RequireSceneComponent<EternalGalaxy.World.Orbital.NewEdenOrbitalVisualSlice>(OrbitalSlice);
            CheckPreview(BasePreview, "candidate_not_approved");
            CheckPreview(CandidatePreview, "candidate_relocation_not_approved");
            CheckPreview(BasePreview, "candidate_not_approved");
            CheckTerrainImport();
        }

        public static void BuildWindowsIntegrationCandidate()
        {
            string originalCompanyName = PlayerSettings.companyName;
            string originalProductName = PlayerSettings.productName;
            string originalVersion = PlayerSettings.bundleVersion;
            try
            {
                PlayerSettings.companyName = "ETERNAL GALAXY";
                PlayerSettings.productName = NewEdenAndroidBuild.FlightTestProductName;
                PlayerSettings.bundleVersion = NewEdenAndroidBuild.IntegrationCandidateVersion;
                NewEdenTerrainGridImporter.ImportFromRepository();
                BuildWindows();
            }
            finally
            {
                PlayerSettings.companyName = originalCompanyName;
                PlayerSettings.productName = originalProductName;
                PlayerSettings.bundleVersion = originalVersion;
            }
        }

        public static void BuildAlphaRcClients()
        {
            BuildWindowsGameClient(NewEdenAndroidBuild.AlphaRcProductName, NewEdenAndroidBuild.AlphaRcVersion,
                "Builds/Windows/AlphaRC/EternalGalaxy-AlphaRC.exe");
            NewEdenAndroidBuild.BuildAlphaRc();
        }

        public static void BuildWindowsGameClient() =>
            BuildWindowsGameClient(NewEdenAndroidBuild.GameClientProductName, NewEdenAndroidBuild.GameClientVersion,
                "Builds/Windows/EternalGalaxy/EternalGalaxy.exe");

        private static void BuildWindowsGameClient(string productName, string buildVersion, string output)
        {
            NewEdenAndroidBuild.RequireGameServerConfiguration();
            string company = PlayerSettings.companyName;
            string product = PlayerSettings.productName;
            string version = PlayerSettings.bundleVersion;
            try
            {
                PlayerSettings.companyName = "ETERNAL GALAXY";
                PlayerSettings.productName = productName;
                PlayerSettings.bundleVersion = buildVersion;
                NewEdenTerrainGridImporter.ImportFromRepository();
                BuildWindowsPlayer(output,
                    new[] { Arrival, Planet, OrbitalSlice });
            }
            finally
            {
                PlayerSettings.companyName = company;
                PlayerSettings.productName = product;
                PlayerSettings.bundleVersion = version;
            }
        }

        public static void BuildWindows()
        {
            BuildWindowsPlayer("Build/NewEden-Windows/NewEden.exe",
                new[] { Arrival, Planet, OrbitalSlice, BasePreview, CandidatePreview, Flight });
            Validate();
        }

        private static void BuildWindowsPlayer(string output, string[] scenes)
        {

            Directory.CreateDirectory(Path.GetDirectoryName(output));
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = output,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.StrictMode
            });
            Require(report.summary.result == BuildResult.Succeeded,
                $"Windows x64 build failed: {report.summary.result}, errors: {report.summary.totalErrors}.");
            Debug.Log($"[Unity validation] Windows x64 Player built: {report.summary.totalSize} bytes.");
        }

        private static void RequireSceneComponent<T>(string path) where T : MonoBehaviour
        {
            Require(CheckScene(path).Any(root => root.GetComponent<T>() != null),
                $"{path}: {typeof(T).Name} component not found.");
        }

        private static GameObject[] CheckScene(string path)
        {
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            Require(scene.IsValid() && scene.isLoaded, $"Unable to open {path}.");
            GameObject[] roots = scene.GetRootGameObjects();
            Require(roots.Length > 0, $"No root objects in {path}.");
            int missing = roots.SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                .Sum(item => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(item.gameObject));
            Require(missing == 0, $"{path}: unexpected missing script count {missing}.");
            Debug.Log($"[Unity validation] {path}: opened with no missing scripts.");
            return roots;
        }

        private static void CheckPreview(string path, string expectedStatus)
        {
            var preview = CheckScene(path).Select(root => root.GetComponent<NewEdenPlanetTopologyPreview>())
                .Single(component => component != null);
            Require(preview.planetRadius == 100f && preview.buildOnStart, $"Unexpected preview settings: {path}.");
            var timer = Stopwatch.StartNew();
            preview.BuildPreview();
            timer.Stop();

            var mask = JsonUtility.FromJson<NewEdenTopologyMaskData>(preview.topologyMaskJson.text);
            Require(mask.IsValid && mask.status == expectedStatus, $"Unexpected mask in {path}.");
            var meshes = preview.GetComponentsInChildren<MeshFilter>();
            Require(meshes.Length == 19, $"Unexpected mesh count in {path}: {meshes.Length}.");
            int vertices = 0;
            foreach (MeshFilter filter in meshes)
            {
                Mesh mesh = filter.sharedMesh;
                Require(mesh.vertexCount <= 64000 && mesh.indexFormat == IndexFormat.UInt16,
                    $"Mesh index limit exceeded: {mesh.name}.");
                Require(mesh.GetIndexCount(0) * 2 == mesh.vertexCount * 3L,
                    $"Unexpected mesh index count: {mesh.name}.");
                vertices += mesh.vertexCount;
            }
            int materials = meshes.Select(filter => filter.GetComponent<MeshRenderer>().sharedMaterial)
                .Where(material => material != null).Distinct().Count();
            Require(vertices == 1036800 && materials == 5 && Camera.main != null,
                $"Unexpected vertex, material or camera count in {path}.");
            Debug.Log($"[Unity validation] {path}: {meshes.Length} meshes, {vertices} vertices, "
                + $"{materials} materials, generation {timer.ElapsedMilliseconds} ms (Edit Mode).");
        }

        private static void CheckTerrainImport()
        {
            string guid = null;
            for (int attempt = 0; attempt < 2; attempt++)
            {
                NewEdenTerrainGridImporter.ImportFromRepository();
                AssetDatabase.ImportAsset(TerrainAsset, ImportAssetOptions.ForceUpdate);
                var asset = AssetDatabase.LoadAssetAtPath<NewEdenTerrainGridAsset>(TerrainAsset);
                Require(asset != null && asset.IsValid && asset.drainageBasinNames.Length > 0,
                    "Invalid imported terrain grid.");
                string currentGuid = AssetDatabase.AssetPathToGUID(TerrainAsset);
                Require(!string.IsNullOrEmpty(currentGuid) && (guid == null || currentGuid == guid),
                    "Terrain asset GUID changed on repeat import.");
                guid = currentGuid;
            }
            Debug.Log("[Unity validation] Terrain grid imported twice at the same path and GUID.");
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
                throw new InvalidOperationException(message);
        }
    }
}
