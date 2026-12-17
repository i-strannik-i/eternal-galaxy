using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace EternalGalaxy.Editor
{
    public static class NewEdenAndroidBuild
    {
        internal const string IntegrationCandidateVersion = "0.2.20";
        internal const string FlightTestProductName = "ETERNAL GALAXY - Flight Test";

        private static readonly string[] OfflineScenes =
        {
            "Assets/Scenes/ArrivalTitle.unity",
            "Assets/Scenes/PlanetStart.unity",
            "Assets/Scenes/NewEdenOrbitalVisualSliceV1.unity"
        };

        public static void Build() => BuildPlayer("Build/NewEden-Offline-Android.apk",
            "ETERNAL GALAXY - New Eden Offline", "com.eternalgalaxy.neweden.offline", "0.1.0", null);

        public static void BuildVegetationMapAcceptance() => BuildPlayer("Builds/Android/NewEden-VegetationMap-Acceptance.apk",
            "ETERNAL GALAXY - New Eden Map", "com.eternalgalaxy.neweden.vegetationmap", "0.2.20", 3);

        public static void BuildInteractiveSpaceAcceptance() => BuildPlayer("Builds/Android/NewEden-InteractiveSpace.apk",
            "ETERNAL GALAXY - New Eden Map", "com.eternalgalaxy.neweden.vegetationmap", "0.2.20", 4);

        public static void BuildFlightTest() => BuildPlayer("Builds/Android/EternalGalaxy-FlightTest-0.1.2.apk",
            "ETERNAL GALAXY - Flight Test", "com.eternalgalaxy.neweden.flighttest", "0.1.2", 2);

        public static void BuildVisualFlightTest() => BuildPlayer("Builds/Android/EternalGalaxy-FlightTest-0.2.1.apk",
            "ETERNAL GALAXY - Flight Test", "com.eternalgalaxy.neweden.flighttest", "0.2.1", 3, lanAlpha: true);

        public static void BuildHeliosVisualRefresh() => BuildPlayer("Builds/Android/EternalGalaxy-FlightTest-0.2.2.apk",
            "ETERNAL GALAXY - Flight Test", "com.eternalgalaxy.neweden.flighttest", "0.2.2", 4, lanAlpha: true);

        public static void BuildNewEdenSettlements() => BuildPlayer("Builds/Android/EternalGalaxy-FlightTest-0.2.3.apk",
            "ETERNAL GALAXY - Flight Test", "com.eternalgalaxy.neweden.flighttest", "0.2.3", 5, lanAlpha: true);

        public static void BuildMeridianVisual() => BuildPlayer("Builds/Android/EternalGalaxy-FlightTest-0.2.4.apk",
            "ETERNAL GALAXY - Flight Test", "com.eternalgalaxy.neweden.flighttest", "0.2.4", 6, lanAlpha: true);

        public static void BuildMeridianHangar() => BuildPlayer("Builds/Android/EternalGalaxy-FlightTest-0.2.5.apk",
            "ETERNAL GALAXY - Flight Test", "com.eternalgalaxy.neweden.flighttest", "0.2.5", 7, lanAlpha: true);

        public static void BuildHeliosStarlight() => BuildPlayer("Builds/Android/EternalGalaxy-FlightTest-0.2.6.apk",
            "ETERNAL GALAXY - Flight Test", "com.eternalgalaxy.neweden.flighttest", "0.2.6", 9, lanAlpha: true);

        public static void BuildNewEdenValley() => BuildPlayer("Builds/Android/EternalGalaxy-FlightTest-0.2.7.apk",
            "ETERNAL GALAXY - Flight Test", "com.eternalgalaxy.neweden.flighttest", "0.2.7", 10, lanAlpha: true);

        public static void BuildKernRoutes() => BuildPlayer("Builds/Android/EternalGalaxy-FlightTest-0.2.8.apk",
            "ETERNAL GALAXY - Flight Test", "com.eternalgalaxy.neweden.flighttest", "0.2.8", 11, lanAlpha: true);

        public static void BuildEskinHud() => BuildPlayer("Builds/Android/EternalGalaxy-FlightTest-0.2.9.apk",
            "ETERNAL GALAXY - Flight Test", "com.eternalgalaxy.neweden.flighttest", "0.2.9", 12, lanAlpha: true);

        public static void BuildHeliosScale() => BuildPlayer("Builds/Android/EternalGalaxy-FlightTest-0.2.10.apk",
            "ETERNAL GALAXY - Flight Test", "com.eternalgalaxy.neweden.flighttest", "0.2.10", 13, lanAlpha: true);

        public static void BuildValleyFlight() => BuildPlayer("Builds/Android/EternalGalaxy-FlightTest-0.2.11.apk",
            "ETERNAL GALAXY - Flight Test", "com.eternalgalaxy.neweden.flighttest", "0.2.11", 14, lanAlpha: true);

        public static void BuildPlanetaryFlight() => BuildPlayer("Builds/Android/EternalGalaxy-FlightTest-0.2.12.apk",
            "ETERNAL GALAXY - Flight Test", "com.eternalgalaxy.neweden.flighttest", "0.2.12", 15, lanAlpha: true);

        public static void BuildMeridianDeparture() => BuildPlayer("Builds/Android/EternalGalaxy-FlightTest-0.2.13.apk",
            "ETERNAL GALAXY - Flight Test", "com.eternalgalaxy.neweden.flighttest", "0.2.13", 16, lanAlpha: true);

        public static void BuildPlanetSurfaceLanding() => BuildPlayer("Builds/Android/EternalGalaxy-FlightTest-0.2.14.apk",
            "ETERNAL GALAXY - Flight Test", "com.eternalgalaxy.neweden.flighttest", "0.2.14", 17, lanAlpha: true);

        public static void BuildSurveyReadability() => BuildPlayer("Builds/Android/EternalGalaxy-FlightTest-0.2.15.apk",
            "ETERNAL GALAXY - Flight Test", "com.eternalgalaxy.neweden.flighttest", "0.2.15", 18, lanAlpha: true);

        public static void BuildWoodlandWindFix() => BuildPlayer("Builds/Android/EternalGalaxy-FlightTest-0.2.16.apk",
            "ETERNAL GALAXY - Flight Test", "com.eternalgalaxy.neweden.flighttest", "0.2.16", 19, lanAlpha: true);

        public static void BuildKernOverflight() => BuildPlayer("Builds/Android/EternalGalaxy-FlightTest-0.2.17.apk",
            "ETERNAL GALAXY - Flight Test", "com.eternalgalaxy.neweden.flighttest", "0.2.17", 20, lanAlpha: true);

        public static void BuildTerrainCruise() => BuildPlayer("Builds/Android/EternalGalaxy-FlightTest-0.2.19.apk",
            "ETERNAL GALAXY - Flight Test", "com.eternalgalaxy.neweden.flighttest", "0.2.19", 22, lanAlpha: true);

        public static void BuildIntegrationCandidate() => BuildPlayer(
            "Builds/Android/EternalGalaxy-FlightTest-" + IntegrationCandidateVersion + ".apk",
            FlightTestProductName, "com.eternalgalaxy.neweden.flighttest", IntegrationCandidateVersion, 23, lanAlpha: true);

        public static void BuildHttpsTunnelCandidate() => BuildPlayer(
            "Builds/Android/EternalGalaxy-TunnelTest-0.2.21.apk",
            "ETERNAL GALAXY - Tunnel Test", "com.eternalgalaxy.neweden.tunneltest", "0.2.21", 24, httpsAlpha: true);

        private static void BuildPlayer(string output, string productName, string applicationId,
            string version, int? flightBuildNumber, bool lanAlpha = false, bool httpsAlpha = false)
        {
            foreach (string scene in OfflineScenes)
            {
                if (!File.Exists(scene))
                    throw new FileNotFoundException("Required New Eden offline gameplay scene is missing.", scene);
            }

            World.NewEdenTerrainGridImporter.ImportFromRepository();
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
                extraScriptingDefines = lanAlpha ? new[] { "ETERNAL_GALAXY_LAN_ALPHA" }
                    : httpsAlpha ? new[] { "ETERNAL_GALAXY_HTTPS_ALPHA" } : System.Array.Empty<string>(),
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
