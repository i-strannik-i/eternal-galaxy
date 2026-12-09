using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace EternalGalaxy.Editor
{
    public static class NewEdenAndroidBuild
    {
        public static void Build()
        {
            const string scene = "Assets/Scenes/NewEdenPlanetPreview_Group5RelocationCandidate.unity";
            const string output = "Build/NewEden-Offline-Android.apk";
            if (!File.Exists(scene))
                throw new FileNotFoundException("New Eden offline preview scene is missing.", scene);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(scene, true)
            };

            EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;
            EditorUserBuildSettings.buildAppBundle = false;
            PlayerSettings.productName = "ETERNAL GALAXY - New Eden Offline";
            PlayerSettings.companyName = "ETERNAL GALAXY";
            PlayerSettings.applicationIdentifier = "com.eternalgalaxy.neweden.offline";
            PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            Directory.CreateDirectory("Build");

            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { scene },
                locationPathName = output,
                target = BuildTarget.Android,
                options = BuildOptions.None
            });

            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException("Android build failed: " + report.summary.result
                    + " | errors: " + report.summary.totalErrors);
            Debug.Log("[New Eden offline] APK created: " + output
                + " | size: " + report.summary.totalSize + " bytes");
        }
    }
}
