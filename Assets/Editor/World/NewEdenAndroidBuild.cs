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

        internal const string GameClientProductName = "ETERNAL GALAXY";
        internal const string GameClientVersion = "0.2.20";

        internal const string AlphaRcProductName = "ETERNAL GALAXY - Alpha RC";
        internal const string AlphaRcVersion = "0.2.22";

        public static void BuildAlphaRc()
        {
            RequireGameServerConfiguration();
            BuildPlayer("Builds/Android/EternalGalaxy-AlphaRC.apk", AlphaRcProductName,
                "com.eternalgalaxy.neweden.alpharc", AlphaRcVersion, 31, lanAlpha: true, clientRelease: true);
        }

        public static void BuildAlphaRcPublic()
        {
            const string assetPath = "Assets/Resources/Arrival/ServerEndpoint.txt";
            string configured = RequiredEnvironment("EG_ALPHA_RC_PUBLIC_URL").Trim();
            if (!System.Uri.TryCreate(configured, System.UriKind.Absolute, out var address)
                || address.Scheme != "https" || address.HostNameType != System.UriHostNameType.Dns
                || address.IsLoopback || !address.Host.Contains(".") || address.AbsolutePath != "/"
                || address.UserInfo.Length != 0 || address.Query.Length != 0 || address.Fragment.Length != 0)
                throw new System.InvalidOperationException("Set EG_ALPHA_RC_PUBLIC_URL to the root HTTPS address of the public test server.");

            byte[] previous = File.Exists(assetPath) ? File.ReadAllBytes(assetPath) : null;
            bool hadMeta = File.Exists(assetPath + ".meta");
            try
            {
                File.WriteAllText(assetPath, address.GetLeftPart(System.UriPartial.Authority));
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
                BuildPlayer("Builds/Android/EternalGalaxy-AlphaRC-Public.apk",
                    "ETERNAL GALAXY - Alpha RC Internet", "com.eternalgalaxy.neweden.alpharc.internet",
                    "0.2.23", 32, clientRelease: true);
            }
            finally
            {
                if (previous != null)
                    File.WriteAllBytes(assetPath, previous);
                else
                {
                    File.Delete(assetPath);
                    if (!hadMeta)
                        File.Delete(assetPath + ".meta");
                }
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            }
        }

        public static void BuildGameClient()
        {
            RequireGameServerConfiguration();
            BuildPlayer("Builds/Android/EternalGalaxy-GameClient.apk", GameClientProductName,
                "com.eternalgalaxy.neweden.riverside", GameClientVersion, 30, lanAlpha: true, clientRelease: true);
        }

        public static void BuildGooglePlayGameClient()
        {
            RequireGameServerConfiguration();
            string keystore = RequiredEnvironment("EG_PLAY_KEYSTORE");
            if (!File.Exists(keystore))
                throw new FileNotFoundException("Use the registered Google Play upload keystore.", keystore);
            string storePassword = RequiredEnvironment("EG_PLAY_KEYSTORE_PASSWORD");
            string alias = RequiredEnvironment("EG_PLAY_KEY_ALIAS");
            string keyPassword = RequiredEnvironment("EG_PLAY_KEY_PASSWORD");
            bool custom = PlayerSettings.Android.useCustomKeystore;
            string previousStore = PlayerSettings.Android.keystoreName;
            string previousStorePassword = PlayerSettings.Android.keystorePass;
            string previousAlias = PlayerSettings.Android.keyaliasName;
            string previousKeyPassword = PlayerSettings.Android.keyaliasPass;
            try
            {
                PlayerSettings.Android.useCustomKeystore = true;
                PlayerSettings.Android.keystoreName = keystore;
                PlayerSettings.Android.keystorePass = storePassword;
                PlayerSettings.Android.keyaliasName = alias;
                PlayerSettings.Android.keyaliasPass = keyPassword;
                BuildPlayer("Builds/Android/EternalGalaxy-GooglePlay.aab", GameClientProductName,
                    "com.eternalgalaxy.neweden.riverside", GameClientVersion, 30, lanAlpha: true,
                    clientRelease: true, appBundle: true);
            }
            finally
            {
                PlayerSettings.Android.useCustomKeystore = custom;
                PlayerSettings.Android.keystoreName = previousStore;
                PlayerSettings.Android.keystorePass = previousStorePassword;
                PlayerSettings.Android.keyaliasName = previousAlias;
                PlayerSettings.Android.keyaliasPass = previousKeyPassword;
            }
        }

        internal static void RequireGameServerConfiguration()
        {
            const string server = "Assets/Resources/Arrival/ServerEndpoint.txt";
            const string trust = "Assets/Resources/Arrival/TrustedLanServer.txt";
            if (File.Exists(server) && System.Uri.TryCreate(File.ReadAllText(server).Trim(),
                System.UriKind.Absolute, out var endpoint) && endpoint.Scheme == "https" &&
                endpoint.UserInfo.Length == 0 && endpoint.Query.Length == 0 && endpoint.Fragment.Length == 0)
                return;
            if (File.Exists(trust) && !string.IsNullOrWhiteSpace(File.ReadAllText(trust)))
                return;
            throw new System.InvalidOperationException("Configure the HTTPS endpoint or the trusted LAN server before building the game client.");
        }

        private static string RequiredEnvironment(string name)
        {
            string value = System.Environment.GetEnvironmentVariable(name);
            return !string.IsNullOrWhiteSpace(value) ? value
                : throw new System.InvalidOperationException("Missing Google Play upload configuration: " + name);
        }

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

        private static void BuildPlayer(string output, string productName, string applicationId,
            string version, int? flightBuildNumber, bool lanAlpha = false, bool clientRelease = false, bool appBundle = false)
        {
            foreach (string scene in OfflineScenes)
            {
                if (!File.Exists(scene))
                    throw new FileNotFoundException("Required New Eden offline gameplay scene is missing.", scene);
            }

            World.NewEdenTerrainGridImporter.ImportFromRepository();
            EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;
            EditorUserBuildSettings.buildAppBundle = appBundle;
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
            if (clientRelease)
            {
                PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)36;
                PlayerSettings.Android.forceInternetPermission = true;
            }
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
                extraScriptingDefines = lanAlpha ? new[] { "ETERNAL_GALAXY_LAN_ALPHA" } : System.Array.Empty<string>(),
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
