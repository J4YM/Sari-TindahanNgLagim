using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Tindahan.EditorTools
{
    /// <summary>
    /// One-click test builds: Tindahan > Build Windows EXE and Tindahan > Build Android APK.
    /// The files go to the "Builds" folder next to Assets. Each build first sets the player settings
    /// (name, package id, app icon, landscape screen) so nothing has to be changed by hand.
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
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;   // every modern phone
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel23;
            EditorUserBuildSettings.buildAppBundle = false;                            // an APK, not an AAB
            EditorUserBuildSettings.development = false;
            Build(BuildTarget.Android, BuildTargetGroup.Android, "Builds/Android/SARI.apk");
        }

        // Name, package id, icon and a landscape-only screen (the game is a first-person view through a window).
        private static void ApplySettings()
        {
            PlayerSettings.productName = GameName;
            PlayerSettings.companyName = "RAVEN STUDIOS";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.ravenstudios.sari");
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, "com.ravenstudios.sari");
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            ApplyIcons();
        }

        // The app icon pictures are in Assets/Art/Icon: replace them there to change the icon.
        private static void ApplyIcons()
        {
            Texture2D full = LoadIcon("AppIcon");
            Texture2D back = LoadIcon("AppIcon_Background");
            Texture2D front = LoadIcon("AppIcon_Foreground");

            // The default icon: used by the Windows EXE.
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { full }, IconKind.Any);

            // Android has several icon kinds. "Adaptive" ones take two layers that the phone crops to its
            // own shape (circle, squircle...); the older kinds take one picture.
            foreach (PlatformIconKind kind in PlayerSettings.GetSupportedIconKinds(NamedBuildTarget.Android))
            {
                PlatformIcon[] icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind);
                foreach (PlatformIcon icon in icons)
                {
                    if (icon.maxLayerCount >= 2) icon.SetTextures(back, front);
                    else icon.SetTextures(full);
                }
                PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kind, icons);
            }
        }

        private static Texture2D LoadIcon(string name) =>
            AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Art/Icon/{name}.png");

        private static void Build(BuildTarget target, BuildTargetGroup group, string path)
        {
            // The Editor must already be set to the platform being built. If it is not, the translated texts
            // (Addressables) are packed for the other platform and the game stops with "Startup error".
            // Switching recompiles the scripts, so the build is started again by hand afterwards.
            if (EditorUserBuildSettings.activeBuildTarget != target)
            {
                EditorUserBuildSettings.SwitchActiveBuildTarget(group, target);
                string message = $"The Editor was switched to {target}. When it has finished loading, " +
                                 "choose the same Tindahan build menu again.";
                Debug.LogWarning(message);
                if (!Application.isBatchMode) EditorUtility.DisplayDialog("Build", message, "OK");
                return;
            }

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
