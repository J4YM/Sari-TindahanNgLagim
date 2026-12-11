using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Tindahan.EditorTools
{
    /// <summary>
    /// The ground outside the store: a concrete apron under the grille, an asphalt road with a dashed
    /// line, soil all around, and a dark treeline far away so the world does not end in empty space.
    /// The textures are drawn by code the first time (saved to Assets/Art/Textures, then reused), so
    /// you can replace any of them with your own picture of the same file name.
    /// Called by StoreBuilder.
    /// </summary>
    public static class StoreGround
    {
        private const string TexFolder = "Assets/Art/Textures/";

        public static void Build(Transform store, Material apronMat)
        {
            Texture2D soilTex = Generate("Ground_Soil.png", 256, 256, DrawSoil);
            Texture2D roadTex = Generate("Ground_Road.png", 256, 128, DrawRoad);
            Texture2D treeTex = Generate("Backdrop_Treeline.png", 1024, 256, DrawTreeline);

            var ground = new GameObject("Ground").transform;
            ground.SetParent(store, false);

            // Soil everywhere (a big flat slab, just under the road). One tile = 3 meters.
            Material soil = Tiled("Ground_Soil", new Color(0.55f, 0.5f, 0.45f), soilTex, new Vector2(60f, 60f));
            Slab(ground, "Soil", new Vector3(0f, -0.08f, 10f), new Vector3(180f, 0.1f, 180f), soil);

            // Concrete apron right outside the grille, where customers stand (z 0.6 to 2.6).
            Slab(ground, "Apron", new Vector3(0f, -0.06f, 1.65f), new Vector3(14f, 0.1f, 2.1f), apronMat);

            // Asphalt road (z 2.6 to 6.0). The texture holds one road width and one dash; it repeats every 4 meters.
            Material road = Tiled("Ground_Road", Color.white, roadTex, new Vector2(30f, 1f));
            Slab(ground, "Road", new Vector3(0f, -0.065f, 4.3f), new Vector3(120f, 0.1f, 3.4f), road);

            // The dark treeline: a big open cylinder with a jagged outline, far away.
            Material trees = ArtImport.MakeMaterial("Backdrop_Trees", new Color(0.04f, 0.05f, 0.07f), treeTex,
                                                    cutout: true, twoSided: true, cutoff: 0.5f);
            trees.SetTextureScale("_BaseMap", new Vector2(3f, 1f));
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            wall.name = "Treeline";
            Object.DestroyImmediate(wall.GetComponent<Collider>());
            wall.transform.SetParent(ground, false);
            wall.transform.position = new Vector3(0f, 3f, 5f);
            wall.transform.localScale = new Vector3(120f, 6f, 120f);   // 60 m radius, 12 m tall
            var r = wall.GetComponent<Renderer>();
            r.sharedMaterial = trees;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        private static void Slab(Transform parent, string name, Vector3 center, Vector3 size, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            go.transform.localScale = size;
            go.isStatic = true;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
        }

        private static Material Tiled(string name, Color tint, Texture2D tex, Vector2 tiling)
        {
            Material m = ArtImport.MakeMaterial(name, tint, tex);
            m.SetTextureScale("_BaseMap", tiling);
            EditorUtility.SetDirty(m);
            return m;
        }

        // ---------------------------------------------------------------- drawing

        private delegate void Painter(Color32[] px, int w, int h);

        private static Texture2D Generate(string file, int w, int h, Painter paint)
        {
            string path = TexFolder + file;
            if (!File.Exists(path))
            {
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                var px = new Color32[w * h];
                paint(px, w, h);
                tex.SetPixels32(px);
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path);
            }
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer != null && importer.wrapMode != TextureWrapMode.Repeat)
            {
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // Brown dirt with darker clumps and light pebbles.
        private static void DrawSoil(Color32[] px, int w, int h)
        {
            var rng = new System.Random(11);
            for (int i = 0; i < px.Length; i++)
            {
                float n = (float)rng.NextDouble();
                float v = 0.30f + n * 0.14f;
                px[i] = new Color32((byte)(v * 255f * 1.05f), (byte)(v * 255f * 0.82f), (byte)(v * 255f * 0.62f), 255);
            }
            for (int k = 0; k < 60; k++)   // pebbles
            {
                int cx = rng.Next(w), cy = rng.Next(h), size = rng.Next(1, 3);
                byte g = (byte)rng.Next(110, 160);
                for (int y = -size; y <= size; y++)
                    for (int x = -size; x <= size; x++)
                        px[((cy + y + h) % h) * w + (cx + x + w) % w] = new Color32(g, g, (byte)(g - 10), 255);
            }
        }

        // Grey asphalt, a few cracks and a dashed line down the middle of the road's width.
        private static void DrawRoad(Color32[] px, int w, int h)
        {
            var rng = new System.Random(21);
            for (int i = 0; i < px.Length; i++)
            {
                byte g = (byte)(38 + rng.Next(0, 22));
                px[i] = new Color32(g, g, (byte)(g + 2), 255);
            }
            for (int k = 0; k < 4; k++)   // cracks
            {
                int x = rng.Next(w), y = rng.Next(h);
                for (int s = 0; s < 40; s++)
                {
                    px[((y + h) % h) * w + (x + w) % w] = new Color32(18, 18, 20, 255);
                    x += rng.Next(-1, 3); y += rng.Next(-1, 2);
                }
            }
            for (int y = h / 2 - 3; y <= h / 2 + 3; y++)   // the dash: half of each 4 m tile
                for (int x = 0; x < w / 2; x++)
                    px[y * w + x] = new Color32(185, 170, 110, 255);
        }

        // Black-blue tree silhouettes along the bottom; transparent above (the sky shows through).
        private static void DrawTreeline(Color32[] px, int w, int h)
        {
            var rng = new System.Random(31);
            var top = new int[w];
            for (int x = 0; x < w; x++) top[x] = (int)(h * 0.32f);   // low undergrowth
            for (int t = 0; t < 70; t++)
            {
                int cx = rng.Next(w), half = rng.Next(8, 26), peak = (int)(h * (0.42f + 0.32f * (float)rng.NextDouble()));
                for (int dx = -half; dx <= half; dx++)
                {
                    int x = (cx + dx + w) % w;
                    int height = peak - (int)((peak - h * 0.32f) * Mathf.Abs(dx) / half);   // pointy top
                    if (height > top[x]) top[x] = height;
                }
            }
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    px[y * w + x] = y <= top[x] ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 0);
        }
    }
}
