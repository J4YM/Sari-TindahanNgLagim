using System.Collections.Generic;
using System.IO;
using System.Linq;
using Tindahan.Loc;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Metadata;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;

namespace Tindahan.EditorTools
{
    /// <summary>
    /// Menu: Tindahan > Setup Localization.
    /// Creates (or updates) everything Unity Localization needs:
    ///   Assets/Localization/LocalizationSettings.asset
    ///   the Filipino ("fil") and English ("en") locales
    ///   the "UI" string table, filled from UiStrings.All
    /// Safe to run again: it only adds missing keys and refreshes the texts from UiStrings.
    /// </summary>
    public static class LocalizationSetup
    {
        private const string Folder = "Assets/Localization";

        [MenuItem("Tindahan/Setup Localization")]
        public static void Run()
        {
            EnsureFolder(Folder);
            EnsureFolder(Folder + "/Locales");
            EnsureFolder(Folder + "/Tables");

            // 1) Settings: find the project's, or make one, and make it the active one.
            LocalizationSettings settings = FindOrCreateSettings();
            LocalizationEditorSettings.ActiveLocalizationSettings = settings;

            // 2) Locales.
            Locale fil = EnsureLocale(UiText.Filipino);
            Locale en = EnsureLocale(UiText.English);

            // 3) The UI string table, with both languages.
            StringTableCollection collection = LocalizationEditorSettings.GetStringTableCollection(K.TableName)
                ?? LocalizationEditorSettings.CreateStringTableCollection(K.TableName, Folder + "/Tables",
                       new List<Locale> { fil, en });
            FillTables(collection);

            AssetDatabase.SaveAssets();
            Debug.Log($"Localization ready: {UiStrings.All.Count} texts in the \"{K.TableName}\" table (Filipino + English).");
        }

        private static LocalizationSettings FindOrCreateSettings()
        {
            string[] found = AssetDatabase.FindAssets("t:LocalizationSettings", new[] { "Assets" });
            if (found.Length > 0)
                return AssetDatabase.LoadAssetAtPath<LocalizationSettings>(AssetDatabase.GUIDToAssetPath(found[0]));

            var settings = ScriptableObject.CreateInstance<LocalizationSettings>();
            AssetDatabase.CreateAsset(settings, Folder + "/LocalizationSettings.asset");
            return settings;
        }

        private static Locale EnsureLocale(string code)
        {
            Locale existing = LocalizationEditorSettings.GetLocales().FirstOrDefault(l => l.Identifier.Code == code);
            if (existing != null) return existing;

            Locale locale = Locale.CreateLocale(new LocaleIdentifier(code));
            locale.name = code == UiText.Filipino ? "Filipino (fil)" : "English (en)";   // a new locale has no name, and assets need one
            AssetDatabase.CreateAsset(locale, $"{Folder}/Locales/{locale.name}.asset");
            LocalizationEditorSettings.AddLocale(locale, true);
            return locale;
        }

        // Writes every key. Each language is matched by its code, never by position.
        private static void FillTables(StringTableCollection collection)
        {
            SharedTableData shared = collection.SharedData;

            foreach (UiStrings.Entry e in UiStrings.All)
            {
                SharedTableData.SharedTableEntry key = shared.GetEntry(e.Key) ?? shared.AddKey(e.Key);

                // The context note helps translators understand where a text appears.
                var comment = key.Metadata.GetMetadata<Comment>();
                if (comment == null) key.Metadata.AddMetadata(new Comment { CommentText = e.Context });
                else comment.CommentText = e.Context;

                foreach (StringTable table in collection.StringTables)
                {
                    string text = table.LocaleIdentifier.Code == UiText.Filipino ? e.Fil : e.En;
                    StringTableEntry entry = table.GetEntry(key.Id) ?? table.AddEntry(key.Id, text);
                    entry.Value = text;
                    entry.IsSmart = true;   // so {0}, {1} are filled in by the game
                }
            }

            // Texts that are no longer in UiStrings are removed, so the table never keeps old wording.
            var wanted = new HashSet<string>();
            foreach (UiStrings.Entry e in UiStrings.All) wanted.Add(e.Key);
            foreach (SharedTableData.SharedTableEntry old in shared.Entries.Where(en => !wanted.Contains(en.Key)).ToList())
            {
                foreach (StringTable table in collection.StringTables) table.RemoveEntry(old.Id);
                shared.RemoveKey(old.Key);
            }

            // Tell the Editor the tables changed, otherwise its windows show stale data.
            EditorUtility.SetDirty(collection);
            EditorUtility.SetDirty(shared);
            foreach (StringTable table in collection.StringTables) EditorUtility.SetDirty(table);
            LocalizationEditorSettings.EditorEvents.RaiseCollectionModified(null, collection);
        }

        private static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }

        /// <summary>
        /// Menu: Tindahan > Check Localization Tables.
        /// Lists every key that has no text in some language. A gap would show a developer message in the game UI.
        /// </summary>
        [MenuItem("Tindahan/Check Localization Tables")]
        public static void CheckCompleteness()
        {
            Debug.Log(FindGaps());
        }

        /// <summary>Returns "COMPLETE ..." or a list of gaps. Used by the menu and by the tests.</summary>
        public static string FindGaps()
        {
            var gaps = new List<string>();
            int checkedCount = 0;

            foreach (StringTableCollection col in LocalizationEditorSettings.GetStringTableCollections())
            {
                foreach (SharedTableData.SharedTableEntry key in col.SharedData.Entries)
                {
                    foreach (StringTable table in col.StringTables)
                    {
                        checkedCount++;
                        StringTableEntry entry = table.GetEntry(key.Id);
                        if (entry == null || string.IsNullOrWhiteSpace(entry.Value))
                            gaps.Add($"{col.TableCollectionName} / {table.LocaleIdentifier.Code} / {key.Key}");
                    }
                }
            }

            if (checkedCount == 0) return "INCONCLUSIVE: no table entries found. Run Tindahan > Setup Localization first.";
            return gaps.Count == 0
                ? $"COMPLETE: {checkedCount} entries checked, no gaps"
                : $"GAPS ({gaps.Count} of {checkedCount} checked):\n  " + string.Join("\n  ", gaps);
        }
    }
}
