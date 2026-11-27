using System.IO;
using UnityEditor;
using UnityEngine;

namespace Tindahan.EditorTools
{
    /// <summary>
    /// Menu: Tindahan > Fix SQLite Plugin Settings.
    /// Makes the native SQLite libraries load in the right places:
    ///   Assets/Plugins/SQLite/Windows/x86_64/sqlite3.dll          -> Windows 64-bit (Editor and builds)
    ///   Assets/Plugins/SQLite/Android/arm64-v8a/libsqlite3.so     -> Android ARM64
    /// Run it again if the plugin settings ever look wrong in the Inspector.
    /// </summary>
    public static class SQLitePluginSetup
    {
        private const string WindowsDll = "Assets/Plugins/SQLite/Windows/x86_64/sqlite3.dll";
        private const string AndroidSo = "Assets/Plugins/SQLite/Android/arm64-v8a/libsqlite3.so";

        [MenuItem("Tindahan/Fix SQLite Plugin Settings")]
        public static void Apply()
        {
            ConfigureWindows();
            ConfigureAndroid();
            AssetDatabase.SaveAssets();
            Debug.Log("SQLite plugin settings applied (Windows x64 + Android ARM64).");
        }

        private static void ConfigureWindows()
        {
            var importer = AssetImporter.GetAtPath(WindowsDll) as PluginImporter;
            if (importer == null) { Debug.LogError("Missing " + WindowsDll); return; }

            importer.SetCompatibleWithAnyPlatform(false);
            importer.SetCompatibleWithEditor(true);
            importer.SetEditorData("CPU", "x86_64");
            importer.SetEditorData("OS", "Windows");
            importer.SetCompatibleWithPlatform(BuildTarget.StandaloneWindows64, true);
            importer.SetPlatformData(BuildTarget.StandaloneWindows64, "CPU", "x86_64");
            importer.SaveAndReimport();
        }

        private static void ConfigureAndroid()
        {
            var importer = AssetImporter.GetAtPath(AndroidSo) as PluginImporter;
            if (importer == null) { Debug.LogError("Missing " + AndroidSo); return; }

            importer.SetCompatibleWithAnyPlatform(false);
            importer.SetCompatibleWithEditor(false);
            importer.SetCompatibleWithPlatform(BuildTarget.Android, true);
            importer.SetPlatformData(BuildTarget.Android, "CPU", "ARM64");
            importer.SaveAndReimport();
        }

        [MenuItem("Tindahan/Delete Save File")]
        public static void DeleteSaveFile()
        {
            string path = Path.Combine(Application.persistentDataPath, "save.db");
            if (!File.Exists(path)) { Debug.Log("No save file at " + path); return; }
            if (!EditorUtility.DisplayDialog("Delete save file?", path, "Delete", "Cancel")) return;
            File.Delete(path);
            Debug.Log("Deleted " + path);
        }
    }
}
