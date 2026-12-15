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

        public static void Build() => BuildPlayer("Build/NewEden-Offline-Android.apk",
            "ETERNAL GALAXY - New Eden Offline", "com.eternalgalaxy.neweden.offline", "0.1.0", null);

        public static void BuildFlightTest() => BuildPlayer("Builds/Android/EternalGalaxy-FlightTest-0.1.1.apk",
            "ETERNAL GALAXY - Flight Test", "com.eternalgalaxy.neweden.flighttest", "0.1.1", 1);

        private static void BuildPlayer(string output, string productName, string applicationId,
            string version, int? flightBuildNumber)
        {
            foreach (string scene in OfflineScenes)
            {
                if (!File.Exists(scene))
                    throw new FileNotFoundException("Required New Eden offline gameplay scene is missing.", scene);
            }

            EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;
            EditorUserBuildSettings.buildAppBundle = false;
            PlayerSettings.productName = productName;
            PlayerSettings.companyName = "ETERNAL GALAXY";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, applicationId);
            PlayerSettings.bundleVersion = version;
            if (flightBuildNumber is int buildNumber)
            {
                PlayerSettings.Android.bundleVersionCode = buildNumber;
                PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            }
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            Directory.CreateDirectory(Path.GetDirectoryName(output));

            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                // ArrivalTitle is the first scene. "Играть без сервера" opens PlanetStart,
                // where the existing procedural terrain, river, vegetation and colony are built.
                scenes = OfflineScenes,
                locationPathName = output,
                target = BuildTarget.Android,
                options = flightBuildNumber.HasValue ? BuildOptions.StrictMode : BuildOptions.None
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
