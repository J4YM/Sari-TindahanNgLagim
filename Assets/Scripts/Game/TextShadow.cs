using TMPro;
using UnityEngine;

namespace Tindahan.Game
{
    /// <summary>
    /// Puts a soft dark shadow behind a TextMeshPro label so cream letters stay readable on any button color.
    /// Add it next to a TMP_Text; it makes a second, darker copy of the text just behind it and keeps the
    /// copy in step (text, size, language changes).
    /// </summary>
    public class TextShadow : MonoBehaviour
    {
        [SerializeField] private Vector2 offset = new Vector2(3f, -3f);

        private TMP_Text source, shadow;

        private void Start()
        {
            source = GetComponent<TMP_Text>();
            if (source == null) return;

            var go = new GameObject("Shadow", typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(transform.parent, false);
            go.transform.SetSiblingIndex(transform.GetSiblingIndex());   // directly behind the real text

            var from = (RectTransform)transform;
            var rt = (RectTransform)go.transform;
            rt.anchorMin = from.anchorMin; rt.anchorMax = from.anchorMax; rt.pivot = from.pivot;
            rt.offsetMin = from.offsetMin + offset; rt.offsetMax = from.offsetMax + offset;

            shadow = go.GetComponent<TextMeshProUGUI>();
            shadow.raycastTarget = false;
            shadow.color = new Color(0f, 0f, 0f, 0.75f);
            Sync();
        }

        private void LateUpdate() { if (shadow != null) Sync(); }

        private void Sync()
        {
            shadow.font = source.font;
            shadow.fontSize = source.fontSize;
            shadow.fontStyle = source.fontStyle;
            shadow.alignment = source.alignment;
            shadow.textWrappingMode = source.textWrappingMode;
            if (shadow.text != source.text) shadow.text = source.text;
            shadow.enabled = source.enabled && source.gameObject.activeInHierarchy;
        }
    }
}
