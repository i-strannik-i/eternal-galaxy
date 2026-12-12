using System;
using System.IO;
using System.Security.Cryptography;
using EternalGalaxy.World.Streaming;
using EternalGalaxy.World.Topology;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EternalGalaxy.Editor.World
{
    public static class NewEdenL1PilotTools
    {
        public const string ScenePath = "Assets/Scenes/NewEdenL1StreamingPilot.unity";
        private const string GridPath = "Assets/Resources/World/NewEdenTerrainGrid_1deg_0_1.asset";

        [InitializeOnLoadMethod]
        private static void Register()
        {
            EditorSceneManager.sceneOpened += (scene, _) =>
            {
                if (scene.path == ScenePath)
                    EnsureGrid();
            };
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.ExitingEditMode && SceneManager.GetActiveScene().path == ScenePath)
                    EnsureGrid();
            };
        }

        private static void EnsureGrid()
        {
            if (AssetDatabase.LoadAssetAtPath<NewEdenTerrainGridAsset>(GridPath) == null)
                NewEdenTerrainGridImporter.ImportFromRepository();
        }

        [MenuItem("Eternal Galaxy/World/Rebuild L1 TEST WINDOW snapshot")]
        public static void ExportSnapshot()
        {
            NewEdenTerrainGridImporter.ImportFromRepository();
            var grid = AssetDatabase.LoadAssetAtPath<NewEdenTerrainGridAsset>(GridPath);
            using (var stream = File.OpenRead(Path.Combine(Directory.GetParent(Application.dataPath).FullName, grid.sourcePath)))
            using (var sha = SHA256.Create())
            {
                var hash = BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "").ToLowerInvariant();
                if (hash != NewEdenL1Pilot.SourceSha)
                    throw new InvalidDataException("The DEM must match the pinned L1 catalog SHA-256.");
            }

            var root = new GameObject("Temporary L1 snapshot exporter");
            try
            {
                NewEdenL1Pilot.ExportSnapshot(root.AddComponent<NewEdenPlanetMacroTerrainPreview>());
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
            Debug.Log("[New Eden L1] Wrote " + NewEdenL1Pilot.SnapshotPath);
        }

        public static void BuildWindows()
        {
            EnsureGrid();
            string[] args = Environment.GetCommandLineArgs();
            int outputArg = Array.IndexOf(args, "-l1Player");
            if (outputArg < 0 || outputArg + 1 >= args.Length)
                throw new ArgumentException("Supply -l1Player <absolute output exe path>.");
            var exe = args[outputArg + 1];
            if (!Path.IsPathRooted(exe) || Path.GetExtension(exe) != ".exe")
                throw new ArgumentException("L1 Windows Player requires an absolute .exe output path.");
            if (!File.Exists(NewEdenL1Pilot.SnapshotPath))
                throw new FileNotFoundException("Missing L1 local snapshot.", NewEdenL1Pilot.SnapshotPath);

            var report = BuildPipeline.BuildPlayer(new[] { ScenePath }, exe,
                BuildTarget.StandaloneWindows64, BuildOptions.None);
            var result = report.summary;
            Debug.Log($"[New Eden L1] Windows x64 {result.result}; {result.totalErrors} errors, "
                + $"{result.totalWarnings} warnings, {result.totalSize} bytes.");
            if (result.result != BuildResult.Succeeded)
                throw new InvalidOperationException("Windows x64 Pilot build failed.");

            var dataDirectory = Path.Combine(Path.GetDirectoryName(exe), Path.GetFileNameWithoutExtension(exe) + "_Data");
            File.Copy(NewEdenL1Pilot.SnapshotPath, Path.Combine(dataDirectory, NewEdenL1Pilot.SnapshotPlayerName), true);
        }
    }
}
