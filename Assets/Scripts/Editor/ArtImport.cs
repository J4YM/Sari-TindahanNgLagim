using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Tindahan.EditorTools
{
    /// <summary>
    /// Small helpers for the art the team drops into Assets/Art:
    /// texture import settings (phone-friendly sizes) and the URP materials the store uses.
    /// </summary>
    public static class ArtImport
    {
        public const string MaterialFolder = "Assets/Art/Materials";

        /// <summary>Imports a PNG as a UI sprite (money, product icons). Max 512 px keeps phone memory low.</summary>
        public static void MakeSprite(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return;
            bool changed = importer.textureType != TextureImporterType.Sprite || importer.maxTextureSize != 512;
            if (!changed) return;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.maxTextureSize = 512;
            importer.SaveAndReimport();
        }

        /// <summary>Imports a PNG as a texture for a 3D quad (grille, hanging products).</summary>
        public static Texture2D MakeQuadTexture(string path, int maxSize, float coverageCutoff = 0f)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) { Debug.LogWarning("Texture not found: " + path); return null; }
            if (importer.textureType != TextureImporterType.Default || importer.maxTextureSize != maxSize
                || importer.wrapMode != TextureWrapMode.Clamp
                || importer.mipMapsPreserveCoverage != (coverageCutoff > 0f))
            {
                importer.textureType = TextureImporterType.Default;
                importer.alphaIsTransparency = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.mipmapEnabled = true;
                importer.maxTextureSize = maxSize;
                // Thin see-through details (the grille wires) fade away in small mip levels unless coverage is kept.
                importer.mipMapsPreserveCoverage = coverageCutoff > 0f;
                if (coverageCutoff > 0f) importer.alphaTestReferenceValue = coverageCutoff;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>
        /// Creates (or updates) a URP Simple Lit material asset. Simple Lit is the cheap lit shader,
        /// good for mid-range Android.
        ///   cutout: pixels under half alpha are thrown away (products: crisp edges, cheap).
        ///   transparent: soft alpha blending (the wire grille, whose thin wires are half see-through).
        ///   twoSided: visible from both sides (the grille is seen from inside and outside).
        /// </summary>
        public static Material MakeMaterial(string name, Color color, Texture2D texture = null,
                                            bool cutout = false, bool transparent = false, bool twoSided = false,
                                            float cutoff = 0.5f)
        {
            if (!AssetDatabase.IsValidFolder(MaterialFolder))
                AssetDatabase.CreateFolder("Assets/Art", "Materials");

            string path = MaterialFolder + "/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find("Universal Render Pipeline/Simple Lit");
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = shader;
            }

            mat.SetColor("_BaseColor", color);
            if (texture != null) mat.SetTexture("_BaseMap", texture);
            mat.SetFloat("_Cull", twoSided ? (float)CullMode.Off : (float)CullMode.Back);

            // Reset to opaque, then switch on what is needed.
            mat.SetFloat("_AlphaClip", 0f);
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.SetFloat("_Surface", 0f);
            mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetOverrideTag("RenderType", "Opaque");
            mat.SetFloat("_SrcBlend", (float)BlendMode.One);
            mat.SetFloat("_DstBlend", (float)BlendMode.Zero);
            mat.SetFloat("_ZWrite", 1f);
            mat.renderQueue = (int)RenderQueue.Geometry;

            if (cutout)
            {
                mat.SetFloat("_AlphaClip", 1f);
                mat.SetFloat("_Cutoff", cutoff);
                mat.EnableKeyword("_ALPHATEST_ON");
                mat.SetOverrideTag("RenderType", "TransparentCutout");
                mat.renderQueue = (int)RenderQueue.AlphaTest;
            }
            if (transparent)
            {
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 0f);   // alpha blend
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.SetOverrideTag("RenderType", "Transparent");
                mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                mat.SetFloat("_ZWrite", 0f);
                mat.renderQueue = (int)RenderQueue.Transparent;
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
