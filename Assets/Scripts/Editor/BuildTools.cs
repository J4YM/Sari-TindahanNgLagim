using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Tindahan.EditorTools
{
    /// <summary>
    /// One-click test builds: Tindahan > Build Windows EXE and Tindahan > Build Android APK.
    /// The files go to the "Builds" folder next to Assets. Each build first sets the player settings
    /// (name, package id, landscape screen) so nothing has to be changed by hand.
    /// The APK is signed with Unity's debug key, which is fine for testing on a phone but not for the Play Store.
    /// </summary>
    public static class BuildTools
    {
        private const string GameName = "SARI";

        private static readonly string[] Scenes =
        {
            "Assets/Scenes/MainMenu.unity",   // the menu must come first
            "Assets/Scenes/Game.unity",
        };

        [MenuItem("Tindahan/Build Windows EXE")]
        public static void BuildWindows()
        {
            ApplySettings();
            Build(BuildTarget.StandaloneWindows64, BuildTargetGroup.Standalone, "Builds/Windows/SARI.exe");
        }

        [MenuItem("Tindahan/Build Android APK")]
        public static void BuildAndroid()
        {
            ApplySettings();
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;   // every modern phone
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel23;
            EditorUserBuildSettings.buildAppBundle = false;                            // an APK, not an AAB
            EditorUserBuildSettings.development = false;
            Build(BuildTarget.Android, BuildTargetGroup.Android, "Builds/Android/SARI.apk");
        }

        // Name, package id and a landscape-only screen (the game is a first-person view through a window).
        private static void ApplySettings()
        {
            PlayerSettings.productName = GameName;
            PlayerSettings.companyName = "RAVEN STUDIOS";
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, "com.ravenstudios.sari");
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone, "com.ravenstudios.sari");
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
        }

        private static void Build(BuildTarget target, BuildTargetGroup group, string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var options = new BuildPlayerOptions
            {
                scenes = Scenes,
                locationPathName = path,
                target = target,
                targetGroup = group,
                options = BuildOptions.None,
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;
            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"Build finished: {Path.GetFullPath(path)}  ({summary.totalSize / (1024 * 1024)} MB, {summary.totalTime.TotalSeconds:F0} s)");
                EditorUtility.RevealInFinder(path);
            }
            else
            {
                Debug.LogError($"Build failed: {summary.result}, {summary.totalErrors} errors. See the Console above.");
            }
        }
    }
}
