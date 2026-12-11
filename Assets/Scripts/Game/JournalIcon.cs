using UnityEngine;
using UnityEngine.UI;

namespace Tindahan.Game
{
    /// <summary>
    /// The picture on the journal button: Lola Sari's old red book, drawn in code (no art file needed).
    /// The button also breathes gently, so the player keeps noticing it.
    /// </summary>
    [RequireComponent(typeof(Image))]
    public class JournalIcon : MonoBehaviour
    {
        [SerializeField, Tooltip("What grows and shrinks (usually the whole button).")] private Transform pulse;
        private static Sprite book;

        private void Awake()
        {
            var image = GetComponent<Image>();
            image.sprite = book != null ? book : book = Draw();
            image.preserveAspect = true;
            image.raycastTarget = false;
        }

        private void Update()
        {
            if (pulse != null) pulse.localScale = Vector3.one * (1f + 0.045f * Mathf.Sin(Time.unscaledTime * 3f));
        }

        private static Sprite Draw()
        {
            const int w = 48, h = 60;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            Color cover = new Color(0.55f, 0.13f, 0.1f), spine = new Color(0.34f, 0.07f, 0.06f);
            Color pages = new Color(0.93f, 0.87f, 0.7f), gold = new Color(0.95f, 0.78f, 0.3f);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    Color c = Color.clear;
                    if (x >= 4 && x < 44 && y >= 4 && y < 56) c = x < 12 ? spine : cover;
                    if (x >= 12 && x < 44 && y >= 4 && y < 11) c = pages;                       // the pages' edge
                    int dx = Mathf.Abs(x - 28), dy = Mathf.Abs(y - 34);
                    if (dx + dy <= 11 && dx + dy >= 7) c = gold;                                // a charm on the cover
                    if (dx + dy <= 2) c = gold;
                    if (x >= 33 && x < 38 && y < 14 && y >= 1) c = gold;                        // bookmark ribbon
                    tex.SetPixel(x, y, c);
                }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
        }
    }
}
