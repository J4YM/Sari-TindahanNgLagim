using UnityEngine;
using UnityEngine.UI;

namespace Tindahan.Game
{
    /// <summary>
    /// An old, worn-tape look over the whole game, always on (it cannot be switched off).
    /// It creates itself when the game starts (no scene setup) and survives scene changes.
    ///   constant:   fine scanlines, film grain, a cold teal tint and a dark vignette that slowly "breathes"
    ///   now & then: a short burst of heavier static with a torn horizontal strip, a thin vertical scratch,
    ///               and a quick brightness dip, like an unsteady old picture.
    /// All flat images and four small generated textures, so it is cheap on phones.
    /// Tweak the numbers at the top of this file.
    /// </summary>
    public class VhsOverlay : MonoBehaviour
    {
        // ---- constant look (0 = invisible, 1 = full) ----
        private const float ScanlineStrength = 0.07f;
        private const float GrainStrength = 0.022f;
        private const float VignetteBase = 0.55f;
        private const float VignetteBreath = 0.06f;   // how much the vignette swells and shrinks
        private const float TintStrength = 0.06f;

        // ---- glitches: seconds between them ----
        private static readonly Vector2 GlitchEvery = new Vector2(12f, 30f);

        private static VhsOverlay instance;
        private CanvasGroup group;
        private Canvas overlayCanvas;

        /// <summary>1 = the full old-tape look, 0 = none at all. The ending film fades it out as the camera pulls back.</summary>
        public static float Strength
        {
            set { if (instance != null && instance.group != null) instance.group.alpha = Mathf.Clamp01(value); }
        }

        private RawImage grain, scan, vignette, tear;
        private Image scratch, dip;
        private Texture2D[] grainFrames;
        private float grainTimer, glitchTimer, glitchLife, time;
        private int lastHeight;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            if (instance != null) return;
            var go = new GameObject("VhsOverlay");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<VhsOverlay>();
        }

        private void Awake()
        {
            Build();
            glitchTimer = Random.Range(GlitchEvery.x, GlitchEvery.y);
        }

        private void Update()
        {
            overlayCanvas.enabled = GameSettings.VhsFilter;   // the player can turn the old-tape look off
            if (!overlayCanvas.enabled) return;

            float dt = Time.unscaledDeltaTime;
            time += dt;

            // Scanlines are 4 pixels tall whatever the screen size.
            if (Screen.height != lastHeight)
            {
                lastHeight = Screen.height;
                scan.uvRect = new Rect(0f, 0f, 1f, lastHeight / 4f);
            }

            // Fresh grain about 18 times a second.
            grainTimer -= dt;
            if (grainTimer <= 0f)
            {
                grainTimer = 1f / 18f;
                grain.texture = grainFrames[Random.Range(0, grainFrames.Length)];
                // Soft, fine grain (about 2 screen pixels per grain).
                grain.uvRect = new Rect(Random.value, Random.value, Screen.width / 256f, Screen.height / 256f);
            }

            // The vignette slowly breathes, like the picture is closing in and relaxing.
            vignette.color = new Color(1f, 1f, 1f, VignetteBase + Mathf.Sin(time * 0.7f) * VignetteBreath);

            // A glitch every few seconds: heavy grain, a torn strip, a scratch and a brightness dip, for a split second.
            glitchTimer -= dt;
            if (glitchTimer <= 0f && glitchLife <= 0f)
            {
                glitchLife = Random.Range(0.10f, 0.22f);
                glitchTimer = Random.Range(GlitchEvery.x, GlitchEvery.y);

                float y = Random.Range(0.05f, 0.95f);
                var tr = (RectTransform)tear.transform;
                tr.anchorMin = new Vector2(0f, y); tr.anchorMax = new Vector2(1f, y + Random.Range(0.012f, 0.04f));
                tear.uvRect = new Rect(Random.value, Random.value, 3f, 0.2f);

                float x = Random.value;
                var sr = (RectTransform)scratch.transform;
                sr.anchorMin = new Vector2(x, 0f); sr.anchorMax = new Vector2(x + 0.0015f, 1f);
            }
            bool glitching = glitchLife > 0f;
            if (glitching) glitchLife -= dt;
            tear.enabled = glitching;
            scratch.enabled = glitching && Random.value < 0.7f;
            grain.color = new Color(1f, 1f, 1f, glitching ? GrainStrength * 1.8f : GrainStrength);
            dip.color = new Color(0f, 0f, 0f, glitching && Random.value < 0.5f ? 0.10f : 0f);
        }

        // ------------------------------------------------------------ building the overlay

        private void Build()
        {
            var root = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
            group = root.GetComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            root.transform.SetParent(transform, false);
            var canvas = overlayCanvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;   // above every other screen, including the jumpscare flash
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            // Cold, sickly blue-green tint.
            Image tint = Fill("Tint", root.transform);
            tint.color = new Color(0.05f, 0.18f, 0.16f, TintStrength);

            grainFrames = new Texture2D[4];
            for (int i = 0; i < grainFrames.Length; i++) grainFrames[i] = MakeNoise(128, 7 + i);
            grain = FillRaw("Grain", root.transform, grainFrames[0]);
            grain.color = new Color(1f, 1f, 1f, GrainStrength);

            scan = FillRaw("Scanlines", root.transform, MakeScanlines());
            vignette = FillRaw("Vignette", root.transform, MakeVignette(64));

            tear = FillRaw("TornStrip", root.transform, grainFrames[1]);
            tear.color = new Color(1f, 1f, 1f, 0.18f);
            tear.enabled = false;

            scratch = Fill("Scratch", root.transform);
            scratch.color = new Color(1f, 1f, 1f, 0.12f);
            scratch.enabled = false;

            dip = Fill("Dip", root.transform);
            dip.color = new Color(0f, 0f, 0f, 0f);
        }

        private static Image Fill(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            var img = go.GetComponent<Image>();
            img.raycastTarget = false;   // never block a click
            return img;
        }

        private static RawImage FillRaw(string name, Transform parent, Texture tex)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(RawImage));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            var raw = go.GetComponent<RawImage>();
            raw.texture = tex;
            raw.raycastTarget = false;
            return raw;
        }

        // ------------------------------------------------------------ generated textures

        // Soft grain: random values blurred a little and drawn with smooth (bilinear) filtering,
        // so it looks like a gentle film shimmer instead of rough digital static.
        private static Texture2D MakeNoise(int size, int seed)
        {
            var rng = new System.Random(seed);
            var raw = new float[size * size];
            for (int i = 0; i < raw.Length; i++) raw[i] = (float)rng.NextDouble();

            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float sum = 0f;   // average with the 8 neighbours (wrapping at the edges)
                    for (int dy = -1; dy <= 1; dy++)
                        for (int dx = -1; dx <= 1; dx++)
                            sum += raw[((y + dy + size) % size) * size + (x + dx + size) % size];
                    float v = Mathf.Clamp01(0.5f + (sum / 9f - 0.5f) * 3f);   // blurring flattens it, so stretch the contrast back
                    byte g = (byte)(v * 255f);
                    px[y * size + x] = new Color32(g, g, g, 255);
                }
            tex.SetPixels32(px); tex.Apply();
            return tex;
        }

        // Rows: two clear, two dark. Repeated down the screen.
        private static Texture2D MakeScanlines()
        {
            var tex = new Texture2D(1, 4, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Point };
            tex.SetPixels(new[]
            {
                new Color(0, 0, 0, 0), new Color(0, 0, 0, 0),
                new Color(0, 0, 0, ScanlineStrength), new Color(0, 0, 0, ScanlineStrength * 0.6f)
            });
            tex.Apply();
            return tex;
        }

        // Clear in the middle, black at the corners.
        private static Texture2D MakeVignette(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = (x / (size - 1f) - 0.5f) * 2f, dy = (y / (size - 1f) - 0.5f) * 2f;
                    float d = Mathf.Clamp01((Mathf.Sqrt(dx * dx + dy * dy) - 0.5f) / 0.85f);
                    tex.SetPixel(x, y, new Color(0, 0, 0, d * d));
                }
            tex.Apply();
            return tex;
        }
    }
}
