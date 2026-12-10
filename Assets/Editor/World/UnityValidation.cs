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
        private const string Flight = "Assets/Scenes/FlightPrototype.unity";
        private const string BasePreview = "Assets/Scenes/NewEdenPlanetPreview.unity";
        private const string CandidatePreview = "Assets/Scenes/NewEdenPlanetPreview_Group5RelocationCandidate.unity";
        private const string TerrainAsset = "Assets/Resources/World/NewEdenTerrainGrid_1deg_0_1.asset";

        public static void Validate()
        {
            CheckScene("Assets/Scenes/PlanetStart.unity", 1);
            CheckScene("Assets/Scenes/ArrivalTitle.unity", 1);
            Require(CheckScene(Flight, 0).Any(root => root.GetComponent<FlightPrototype>() != null),
                "Flight prototype component not found.");
            CheckPreview(BasePreview, "candidate_not_approved");
            CheckPreview(CandidatePreview, "candidate_relocation_not_approved");
            CheckPreview(BasePreview, "candidate_not_approved");
            CheckTerrainImport();
        }

        public static void BuildWindows()
        {
            const string output = "Build/NewEden-Windows/NewEden.exe";
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { BasePreview, CandidatePreview, Flight },
                locationPathName = output,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.StrictMode
            });
            Require(report.summary.result == BuildResult.Succeeded,
                $"Windows x64 build failed: {report.summary.result}, errors: {report.summary.totalErrors}.");
            Debug.Log($"[Unity validation] Windows x64 Player built: {report.summary.totalSize} bytes.");
            Validate();
        }

        private static GameObject[] CheckScene(string path, int knownMissingScripts)
        {
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            Require(scene.IsValid() && scene.isLoaded, $"Unable to open {path}.");
            GameObject[] roots = scene.GetRootGameObjects();
            Require(roots.Length > 0, $"No root objects in {path}.");
            int missing = roots.SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                .Sum(item => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(item.gameObject));
            Require(missing == knownMissingScripts, $"{path}: unexpected missing script count {missing}.");
            if (missing > 0)
                Debug.LogWarning($"[Unity validation] {path}: {missing} known unresolved legacy component.");
            else
                Debug.Log($"[Unity validation] {path}: opened with no missing scripts.");
            return roots;
        }

        private static void CheckPreview(string path, string expectedStatus)
        {
            var preview = CheckScene(path, 0).Select(root => root.GetComponent<NewEdenPlanetTopologyPreview>())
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
