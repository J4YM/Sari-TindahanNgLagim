using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace Tindahan.EditorTools
{
    /// <summary>
    /// Menu: Tindahan > Setup Fonts.
    /// Creates the TextMeshPro font assets from the font files in Assets/Fonts:
    ///   Noto Sans         the safety net. TextMeshPro's default font (Liberation Sans) has no peso sign, so every
    ///                     price would show an empty box. Noto Sans is added as a fallback of the default font.
    ///   Permanent Marker  the title lettering (stand-in until the real logo art exists).
    ///   Shadows Into Light  the hand-written menu buttons.
    /// Each style font falls back to Noto Sans for characters it lacks. Licenses are next to the font files.
    /// Safe to run again.
    /// </summary>
    public static class FontSetup
    {
        public const string NotoPath = "Assets/Fonts/NotoSans SDF.asset";
        public const string TitleFontPath = "Assets/Fonts/PermanentMarker SDF.asset";
        public const string HandFontPath = "Assets/Fonts/ShadowsIntoLight SDF.asset";
        private const char PesoSign = '₱';

        [MenuItem("Tindahan/Setup Fonts")]
        public static string Run()
        {
            if (TMP_Settings.instance == null)
                return "TextMeshPro essentials are not imported yet (Window > TextMeshPro > Import TMP Essential Resources).";

            // 1) Noto Sans, and make it a fallback of the default font.
            TMP_FontAsset noto = EnsureFont("Assets/Fonts/NotoSans-Regular.ttf", NotoPath, "NotoSans");
            if (noto == null) return "Missing Assets/Fonts/NotoSans-Regular.ttf";
            noto.TryAddCharacters(new[] { (uint)PesoSign }, out _);

            TMP_FontAsset defaultFont = TMP_Settings.defaultFontAsset;
            if (defaultFont.fallbackFontAssetTable == null) defaultFont.fallbackFontAssetTable = new System.Collections.Generic.List<TMP_FontAsset>();
            if (!defaultFont.fallbackFontAssetTable.Contains(noto)) defaultFont.fallbackFontAssetTable.Add(noto);
            EditorUtility.SetDirty(defaultFont);

            // 2) The two style fonts, each with Noto Sans as its fallback.
            foreach ((string ttf, string asset, string name) in new[]
            {
                ("Assets/Fonts/PermanentMarker-Regular.ttf", TitleFontPath, "PermanentMarker"),
                ("Assets/Fonts/ShadowsIntoLight.ttf", HandFontPath, "ShadowsIntoLight"),
            })
            {
                TMP_FontAsset style = EnsureFont(ttf, asset, name);
                if (style == null) { Debug.LogWarning("Missing " + ttf); continue; }
                if (style.fallbackFontAssetTable == null) style.fallbackFontAssetTable = new System.Collections.Generic.List<TMP_FontAsset>();
                if (!style.fallbackFontAssetTable.Contains(noto)) style.fallbackFontAssetTable.Add(noto);
                EditorUtility.SetDirty(style);
            }

            AssetDatabase.SaveAssets();

            bool ok = defaultFont.HasCharacter(PesoSign, true);
            string message = ok
                ? "Fonts ready: Noto Sans fallback (peso sign available), Permanent Marker and Shadows Into Light."
                : "Noto Sans was created but the default font still lacks the peso sign. Check the font file.";
            Debug.Log(message);
            return message;
        }

        // Creates a dynamic font asset from a .ttf the first time; loads it afterwards.
        private static TMP_FontAsset EnsureFont(string ttfPath, string assetPath, string name)
        {
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
            if (existing != null) { existing.isMultiAtlasTexturesEnabled = true; return existing; }

            var font = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
            if (font == null) return null;

            // Dynamic: glyphs are added to the atlas the first time they are needed, so the file stays small.
            TMP_FontAsset fontAsset = TMP_FontAsset.CreateFontAsset(font, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024,
                                                                    AtlasPopulationMode.Dynamic, true);
            fontAsset.name = name + " SDF";
            AssetDatabase.CreateAsset(fontAsset, assetPath);

            // The atlas textures and the material must be saved inside the asset or they are lost on reload.
            foreach (Texture2D atlas in fontAsset.atlasTextures)
            {
                atlas.name = name + " Atlas";
                AssetDatabase.AddObjectToAsset(atlas, fontAsset);
            }
            fontAsset.material.name = name + " Material";
            AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
            fontAsset.material.mainTexture = fontAsset.atlasTexture;

            fontAsset.isMultiAtlasTexturesEnabled = true;
            EditorUtility.SetDirty(fontAsset);
            EditorUtility.SetDirty(fontAsset.material);
            return fontAsset;
        }
    }
}
