using System.Collections.Generic;
using TMPro;
using Tindahan.Data;
using UnityEngine;
using UnityEngine.UI;

namespace Tindahan.Register
{
    /// <summary>
    /// Shows a pile of money as pictures of the real coins and bills (DenominationSO.sprite), spread in a row
    /// and slightly overlapping, each tilted a little as if dropped on the counter. Bills first, biggest first.
    /// If a denomination has no picture yet, a plain colored tag with its label is shown instead.
    /// </summary>
    public class MoneyRowView : MonoBehaviour
    {
        [SerializeField, Tooltip("Height of a bill in UI pixels. A coin is a bit smaller.")]
        private float billHeight = 100f;
        [SerializeField, Tooltip("The most pieces drawn (a big pile would not fit).")]
        private int maxPieces = 12;

        private readonly List<GameObject> pieces = new List<GameObject>();

        public void Clear()
        {
            foreach (GameObject p in pieces) if (p != null) Destroy(p);
            pieces.Clear();
        }

        public void Show(MoneyTray tray)
        {
            Clear();
            if (tray == null || tray.IsEmpty) return;

            // Expand "2 x 20 peso" into two separate pieces, bills before coins, biggest first.
            var list = new List<DenominationSO>();
            foreach (var pair in tray.Counts) for (int i = 0; i < pair.Value; i++) list.Add(pair.Key);
            list.Sort((a, b) =>
            {
                int kind = a.kind.CompareTo(b.kind);   // DenominationKind: Coin = 0, Bill = 1
                return kind != 0 ? -kind : b.valueCentavos.CompareTo(a.valueCentavos);
            });
            if (list.Count > maxPieces) list.RemoveRange(maxPieces, list.Count - maxPieces);

            var widths = new float[list.Count];
            float total = 0f;
            for (int i = 0; i < list.Count; i++) { widths[i] = PieceSize(list[i]).x; total += widths[i]; }

            float available = ((RectTransform)transform).rect.width;
            if (available <= 10f) available = 1000f;
            // Each piece gets its width, but they overlap when the row would be too long.
            float overlap = total > available && list.Count > 1 ? (total - available) / (list.Count - 1) : 0f;
            overlap = Mathf.Min(overlap, 0f + widths[0] * 0.6f);

            float x = 0f;
            var rng = new System.Random(list.Count * 31 + (int)tray.TotalCentavos);
            for (int i = 0; i < list.Count; i++)
            {
                Vector2 size = PieceSize(list[i]);
                pieces.Add(MakePiece(list[i], size, new Vector2(x + size.x * 0.5f, 0f), (float)(rng.NextDouble() * 14.0 - 7.0)));
                x += size.x - overlap + 6f;
            }
        }

        private Vector2 PieceSize(DenominationSO d)
        {
            bool bill = d.kind == DenominationKind.Bill;
            float h = bill ? billHeight : billHeight * 0.78f;
            if (d.sprite == null) return new Vector2(bill ? h * 2f : h, h);
            Rect r = d.sprite.rect;
            return new Vector2(h * r.width / Mathf.Max(1f, r.height), h);
        }

        private GameObject MakePiece(DenominationSO d, Vector2 size, Vector2 pos, float tilt)
        {
            var go = new GameObject("Money_" + d.label, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(transform, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;
            rt.localRotation = Quaternion.Euler(0f, 0f, tilt);

            var img = go.GetComponent<Image>();
            img.raycastTarget = false;
            img.preserveAspect = true;
            if (d.sprite != null)
            {
                img.sprite = d.sprite;
            }
            else   // no picture yet: a simple tag
            {
                img.color = d.kind == DenominationKind.Bill ? new Color(0.35f, 0.55f, 0.35f) : new Color(0.75f, 0.6f, 0.2f);
                var t = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
                t.transform.SetParent(go.transform, false);
                var trt = (RectTransform)t.transform;
                trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.offsetMin = trt.offsetMax = Vector2.zero;
                var text = t.GetComponent<TextMeshProUGUI>();
                text.text = d.label; text.fontSize = 28; text.alignment = TextAlignmentOptions.Center; text.raycastTarget = false;
            }
            return go;
        }
    }
}
