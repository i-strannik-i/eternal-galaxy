using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace EternalGalaxy.Editor
{
    public static class NewEdenAndroidBuild
    {
        private static readonly string[] OfflineScenes =
        {
            "Assets/Scenes/ArrivalTitle.unity",
            "Assets/Scenes/PlanetStart.unity"
        };

        public static void Build()
        {
            const string output = "Build/NewEden-Offline-Android.apk";
            foreach (string scene in OfflineScenes)
            {
                if (!File.Exists(scene))
                    throw new FileNotFoundException("Required New Eden offline gameplay scene is missing.", scene);
            }

            EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;
            EditorUserBuildSettings.buildAppBundle = false;
            PlayerSettings.productName = "ETERNAL GALAXY - New Eden Offline";
            PlayerSettings.companyName = "ETERNAL GALAXY";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.eternalgalaxy.neweden.offline");
            PlayerSettings.bundleVersion = "0.1-АЛЬФА-1.002";
            PlayerSettings.Android.bundleVersionCode = 2;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            Directory.CreateDirectory("Build");

            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                // ArrivalTitle is the first scene. "Играть без сервера" opens PlanetStart,
                // where the existing procedural terrain, river, vegetation and colony are built.
                scenes = OfflineScenes,
                locationPathName = output,
                target = BuildTarget.Android,
                options = BuildOptions.None
            });

            if (report.summary.result != BuildResult.Succeeded)
                throw new System.Exception("Android build failed: " + report.summary.result
                    + " | errors: " + report.summary.totalErrors);
            Debug.Log("[New Eden offline] APK created: " + output
                + " | scenes: " + string.Join(", ", OfflineScenes)
                + " | size: " + report.summary.totalSize + " bytes");
        }
    }
}
