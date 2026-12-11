using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Tindahan.Customers
{
    /// <summary>
    /// The lives, shown as red hearts in the top-left corner. When Berto loses a life, a heart swells, shakes and
    /// fades away. The heart picture is drawn by code (no art file needed): a glossy red heart with a dark outline.
    /// The HUD calls SetLives(n) every refresh; the first call decides how many hearts there can be.
    /// </summary>
    public class HeartsView : MonoBehaviour
    {
        [SerializeField, Tooltip("Heart size in UI pixels.")] private float size = 54f;
        [SerializeField] private float gap = 8f;

        private static Sprite heartSprite;

        private readonly List<Image> hearts = new List<Image>();   // index 0 is the leftmost; lost hearts become null
        private int shown = -1;

        public void SetLives(int lives)
        {
            if (shown < 0) Build(lives);            // first call: make the row
            else if (lives < shown) Lose(shown - lives);
            else if (lives > shown) Build(lives);   // lives came back (a new run): rebuild
            shown = lives;

            // With one life left, the last heart beats nervously.
            for (int i = 0; i < hearts.Count; i++)
            {
                if (hearts[i] == null) continue;
                float beat = lives == 1 ? 1f + Mathf.Max(0f, Mathf.Sin(Time.unscaledTime * 6f)) * 0.12f : 1f;
                hearts[i].rectTransform.localScale = Vector3.one * beat;
            }
        }

        private void Build(int count)
        {
            foreach (Image h in hearts) if (h != null) Destroy(h.gameObject);
            hearts.Clear();
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("Heart" + (i + 1), typeof(RectTransform), typeof(Image));
                go.transform.SetParent(transform, false);
                var rt = (RectTransform)go.transform;
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
                rt.pivot = new Vector2(0f, 0.5f);
                rt.sizeDelta = new Vector2(size, size);
                rt.anchoredPosition = new Vector2(i * (size + gap), 0f);
                var img = go.GetComponent<Image>();
                img.sprite = HeartSprite();
                img.raycastTarget = false;
                hearts.Add(img);
            }
        }

        // The rightmost living hearts go first.
        private void Lose(int howMany)
        {
            for (int i = hearts.Count - 1; i >= 0 && howMany > 0; i--)
            {
                if (hearts[i] == null) continue;
                StartCoroutine(PopAway(hearts[i]));
                hearts[i] = null;
                howMany--;
            }
        }

        private IEnumerator PopAway(Image heart)
        {
            RectTransform rt = heart.rectTransform;
            const float time = 0.8f;
            for (float t = 0f; t < time; t += Time.unscaledDeltaTime)
            {
                float k = t / time;
                float grow = 1f + Mathf.Sin(k * Mathf.PI * 0.5f) * 0.6f;          // swells
                rt.localScale = Vector3.one * grow;
                rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 50f) * 14f * (1f - k));   // shakes
                heart.color = k < 0.3f ? Color.Lerp(Color.white, new Color(1f, 0.4f, 0.4f), k / 0.3f)   // flushes, then fades
                                       : new Color(1f, 0.4f, 0.4f, 1f - (k - 0.3f) / 0.7f);
                yield return null;
            }
            Destroy(heart.gameObject);
        }

        // ------------------------------------------------------------ the heart picture

        private static Sprite HeartSprite()
        {
            if (heartSprite != null) return heartSprite;

            const int n = 96;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var inside = new bool[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    // The classic heart curve: (x^2 + y^2 - 1)^3 - x^2 y^3 <= 0.
                    float fx = (x / (n - 1f) - 0.5f) * 2.7f;
                    float fy = (y / (n - 1f) - 0.45f) * 2.7f;
                    float a = fx * fx + fy * fy - 1f;
                    inside[y * n + x] = a * a * a - fx * fx * fy * fy * fy <= 0f;
                }

            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    if (!inside[y * n + x]) { tex.SetPixel(x, y, Color.clear); continue; }

                    bool edge = false;   // next to empty space: the dark outline
                    for (int dy = -3; dy <= 3 && !edge; dy++)
                        for (int dx = -3; dx <= 3; dx++)
                        {
                            int xx = x + dx, yy = y + dy;
                            if (xx < 0 || yy < 0 || xx >= n || yy >= n || !inside[yy * n + xx]) { edge = true; break; }
                        }

                    Color c;
                    if (edge) c = new Color(0.25f, 0.02f, 0.05f);
                    else
                    {
                        float k = y / (n - 1f);   // brighter at the top, deeper red at the tip
                        c = Color.Lerp(new Color(0.55f, 0.03f, 0.08f), new Color(0.95f, 0.15f, 0.2f), k);
                        float hx = (x - n * 0.30f) / (n * 0.10f), hy = (y - n * 0.68f) / (n * 0.07f);
                        if (hx * hx + hy * hy < 1f) c = Color.Lerp(c, Color.white, 0.55f);   // the shine
                    }
                    tex.SetPixel(x, y, c);
                }
            tex.Apply();
            heartSprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
            return heartSprite;
        }
    }
}
