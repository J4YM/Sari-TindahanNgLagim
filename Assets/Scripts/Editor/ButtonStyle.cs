using System.IO;
using TMPro;
using Tindahan.Game;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Tindahan.EditorTools
{
    public enum ButtonKind { Wood, Serve, Refuse }

    /// <summary>
    /// Gives the in-game buttons the look of hand-painted signs nailed to a plank: weathered wood grain, chipped
    /// paint, a dark edge, a lit top edge and four nails. Serve is green paint, Refuse is red paint, everything else bare wood.
    /// The pictures are drawn by code once and saved to Assets/Resources/UI (Button_Wood, Button_Serve,
    /// Button_Refuse). Replace a file with your own art (keep the name and it stays sliceable) to restyle that button.
    /// </summary>
    public static class ButtonStyle
    {
        private const string Folder = "Assets/Resources/UI/";

        public static Sprite Plank(ButtonKind kind)
        {
            string path = Folder + "Button_" + kind + ".png";
            if (!File.Exists(path))
            {
                Directory.CreateDirectory(Folder);
                File.WriteAllBytes(path, Draw(kind).EncodeToPNG());
                AssetDatabase.ImportAsset(path);
            }
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer != null && (importer.textureType != TextureImporterType.Sprite
                                     || importer.spriteImportMode != SpriteImportMode.Single || importer.spriteBorder.x < 1f))
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;   // without this Unity makes no sprite at all
                importer.spriteBorder = new Vector4(16f, 16f, 16f, 16f);   // the edges and nails do not stretch
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Bilinear;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        /// <summary>Styles a button: plank picture, press / hover shading, cream lettering with a shadow.</summary>
        public static void Apply(Button b, ButtonKind kind = ButtonKind.Wood)
        {
            Image image = b.GetComponent<Image>();
            image.sprite = Plank(kind);
            image.type = Image.Type.Sliced;
            image.color = Color.white;

            ColorBlock colors = b.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.15f, 1.15f, 1.1f, 1f);
            colors.pressedColor = new Color(0.72f, 0.72f, 0.72f, 1f);
            colors.selectedColor = Color.white;
            b.colors = colors;

            TMP_Text label = b.GetComponentInChildren<TMP_Text>();
            label.color = new Color(1f, 0.94f, 0.78f);   // painted cream lettering
            label.fontStyle = FontStyles.Bold;
            if (label.GetComponent<TextShadow>() == null) label.gameObject.AddComponent<TextShadow>();
        }

        // ------------------------------------------------------------------ drawing

        private static Texture2D Draw(ButtonKind kind)
        {
            const int w = 192, h = 72;
            var rng = new System.Random(10 + (int)kind);
            Color paint = kind == ButtonKind.Serve ? new Color(0.20f, 0.46f, 0.22f)
                        : kind == ButtonKind.Refuse ? new Color(0.62f, 0.13f, 0.10f)
                        : new Color(0.46f, 0.31f, 0.18f);
            Color bare = new Color(0.36f, 0.24f, 0.14f);   // wood showing through chipped paint
            bool painted = kind != ButtonKind.Wood;

            // Blobby chip pattern: random values on a coarse grid, so chips are patches and not single dots.
            var chips = new float[(w / 4 + 2) * (h / 4 + 2)];
            for (int i = 0; i < chips.Length; i++) chips[i] = (float)rng.NextDouble();
            int cw = w / 4 + 2;

            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int edge = Mathf.Min(Mathf.Min(x, w - 1 - x), Mathf.Min(y, h - 1 - y));
                    float grain = Mathf.Sin(y * 0.85f + Mathf.Sin(x * 0.05f) * 2.5f) * 0.05f + ((float)rng.NextDouble() - 0.5f) * 0.06f;
                    Color c = (painted ? paint : bare + (paint - bare) * 1f) * (0.95f + grain);

                    // Paint wears away near the edges.
                    if (painted && edge < 11 && chips[(y / 4) * cw + x / 4] < (11 - edge) / 11f * 0.75f)
                        c = bare * (0.9f + grain);

                    // Dark outline, then a small bevel: lit top and left, shaded bottom and right.
                    if (edge < 3) c = new Color(0.07f, 0.04f, 0.025f);
                    else if (edge < 6)
                    {
                        bool lit = (y >= h - 6) || (x < 6);
                        bool shaded = (y < 6) || (x >= w - 6);
                        if (lit && !shaded) c = Color.Lerp(c, Color.white, 0.22f);
                        else if (shaded) c = Color.Lerp(c, Color.black, 0.28f);
                    }
                    c.a = 1f;
                    tex.SetPixel(x, y, c);
                }

            // Four nails.
            foreach (int nx in new[] { 11, w - 12 })
                foreach (int ny in new[] { 11, h - 12 })
                    for (int dy = -3; dy <= 3; dy++)
                        for (int dx = -3; dx <= 3; dx++)
                        {
                            int d2 = dx * dx + dy * dy;
                            if (d2 > 10) continue;
                            Color nail = d2 > 6 ? new Color(0.12f, 0.1f, 0.08f) : new Color(0.62f, 0.62f, 0.64f);
                            if (dx == -1 && dy == 1) nail = new Color(0.9f, 0.9f, 0.92f);   // a tiny shine
                            tex.SetPixel(nx + dx, ny + dy, nail);
                        }
            tex.Apply();
            return tex;
        }
    }
}
