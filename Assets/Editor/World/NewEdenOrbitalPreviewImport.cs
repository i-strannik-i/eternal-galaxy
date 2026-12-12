using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using EternalGalaxy.World.Topology;

namespace EternalGalaxy.Editor.World
{
    [InitializeOnLoad]
    internal static class NewEdenOrbitalPreviewImport
    {
        private const string OrbitalScene = "Assets/Scenes/NewEdenOrbitalVisualSliceV1.unity";
        private const string ImportedGrid = "Assets/Resources/World/NewEdenTerrainGrid_1deg_0_1.asset";

        static NewEdenOrbitalPreviewImport()
        {
            EditorSceneManager.sceneOpened += (scene, _) => EnsureGrid(scene);
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.ExitingEditMode)
                    EnsureGrid(SceneManager.GetActiveScene());
            };
        }

        private static void EnsureGrid(Scene scene)
        {
            if (scene.path != OrbitalScene || AssetDatabase.LoadAssetAtPath<NewEdenTerrainGridAsset>(ImportedGrid) != null)
                return;

            try
            {
                NewEdenTerrainGridImporter.ImportFromRepository();
            }
            catch (Exception exception)
            {
                Debug.LogError("[New Eden orbital] Cannot import the repository DEM for the orbital scene. " + exception);
            }
        }
    }
}
