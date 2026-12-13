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

            // Build configuration is temporary: Unity Editor settings are global state.
            // Snapshot every setting changed below and restore it even when the build throws.
            AndroidBuildSystem previousAndroidBuildSystem = EditorUserBuildSettings.androidBuildSystem;
            bool previousBuildAppBundle = EditorUserBuildSettings.buildAppBundle;
            string previousProductName = PlayerSettings.productName;
            string previousCompanyName = PlayerSettings.companyName;
            string previousApplicationIdentifier =
                PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android);
            string previousBundleVersion = PlayerSettings.bundleVersion;
            AndroidSdkVersions previousMinSdkVersion = PlayerSettings.Android.minSdkVersion;
            AndroidArchitecture previousTargetArchitectures = PlayerSettings.Android.targetArchitectures;
            ScriptingImplementation previousScriptingBackend =
                PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android);

            try
            {
                EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;
                EditorUserBuildSettings.buildAppBundle = false;
                PlayerSettings.productName = "ETERNAL GALAXY - New Eden Offline";
                PlayerSettings.companyName = "ETERNAL GALAXY";
                PlayerSettings.SetApplicationIdentifier(
                    NamedBuildTarget.Android, "com.eternalgalaxy.neweden.offline");
                PlayerSettings.bundleVersion = "0.1.0";
                PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
                PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
                PlayerSettings.SetScriptingBackend(
                    NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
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
            finally
            {
                // Restore in reverse order so a failed build cannot leak Android settings
                // into subsequent Editor operations or other build targets.
                PlayerSettings.SetScriptingBackend(
                    NamedBuildTarget.Android, previousScriptingBackend);
                PlayerSettings.Android.targetArchitectures = previousTargetArchitectures;
                PlayerSettings.Android.minSdkVersion = previousMinSdkVersion;
                PlayerSettings.bundleVersion = previousBundleVersion;
                PlayerSettings.SetApplicationIdentifier(
                    NamedBuildTarget.Android, previousApplicationIdentifier);
                PlayerSettings.companyName = previousCompanyName;
                PlayerSettings.productName = previousProductName;
                EditorUserBuildSettings.buildAppBundle = previousBuildAppBundle;
                EditorUserBuildSettings.androidBuildSystem = previousAndroidBuildSystem;
            }
        }
    }
}
