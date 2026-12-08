using System;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

namespace EternalGalaxy
{
    internal static class PrototypeBuild
    {
        private const string Output = "Builds/Android/EternalGalaxy.apk";

        [MenuItem("Eternal Galaxy/Build Android prototype")]
        public static void BuildAndroid()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                throw new BuildFailedException("Select Android as the active build target first.");

            string[] scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled)
                .Select(scene => scene.path).ToArray();
            if (scenes.Length == 0)
                throw new BuildFailedException("Enable the prototype scene in Build Profiles.");

            PlayerSettings.productName = "Eternal Galaxy";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.eternalgalaxy.prototype");
            int stage = ReadBuildNumber("EG_ALPHA_STAGE", 5, 0, 9);
            int revision = ReadBuildNumber("EG_ALPHA_REVISION", 17, 0, 999);
            PlayerSettings.Android.bundleVersionCode = ReadBuildNumber("EG_ANDROID_VERSION_CODE", 27, 3, 2100000000);
            PlayerSettings.bundleVersion = string.Format(CultureInfo.InvariantCulture, "{0},{1:D3}", stage, revision);
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.X86_64;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
            // The outpost creates Unity primitive colliders at runtime.
            PlayerSettings.stripEngineCode = false;
            EditorUserBuildSettings.buildAppBundle = false;

            Directory.CreateDirectory(Path.GetDirectoryName(Output));
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = Output,
                target = BuildTarget.Android,
                options = BuildOptions.None,
                extraScriptingDefines = new[] { "ETERNAL_GALAXY_LAN_ALPHA" }
            });

            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException($"APK build result: {report.summary.result}.");

            Debug.Log($"APK: {Path.GetFullPath(Output)}");
        }

        private static int ReadBuildNumber(string name, int fallback, int min, int max)
        {
            string value = Environment.GetEnvironmentVariable(name);
            if (value == null)
                return fallback;
            if (int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out int number) && number >= min && number <= max)
                return number;
            throw new BuildFailedException($"{name} must be an integer between {min} and {max}.");
        }
    }
}
