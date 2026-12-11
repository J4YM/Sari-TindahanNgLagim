using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Tindahan.Game
{
    /// <summary>A titled page of text that scrolls with a finger, the mouse wheel or by dragging.</summary>
    public class ReadingScreen : OverlayScreen
    {
        public static void ShowHowToPlay(TMP_FontAsset font) =>
            Create<ReadingScreen>(font).Build(Filipino ? "Paano Maglaro" : "How to Play",
                                              GameText.HowToPlayPage(Filipino), TextAlignmentOptions.TopLeft);

        public static void ShowCredits(TMP_FontAsset font) =>
            Create<ReadingScreen>(font).Build(Filipino ? "Mga Kredito" : "Credits",
                                              GameText.Credits(Filipino), TextAlignmentOptions.Top);

        private void Build(string title, string body, TextAlignmentOptions align)
        {
            Label(page, title, 0.05f, 0.87f, 0.95f, 0.98f, 70f);

            // The window the text scrolls inside; anything outside it is cut off.
            Image window = Box("Window", page, 0.06f, 0.16f, 0.94f, 0.85f, new Color(1f, 1f, 1f, 0f));
            window.gameObject.AddComponent<RectMask2D>();

            // The text grows downwards as tall as it needs to be.
            var go = new GameObject("Body", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(ContentSizeFitter));
            RectTransform content = Place(go, window.transform, 0f, 1f, 1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            go.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var text = go.GetComponent<TextMeshProUGUI>();
            text.text = body;
            text.fontSize = 36f;
            text.alignment = align;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.color = new Color(0.93f, 0.9f, 0.82f);

            var scroll = window.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = window.rectTransform;
            scroll.horizontal = false;
            scroll.scrollSensitivity = 40f;
            scroll.movementType = ScrollRect.MovementType.Clamped;

            // Always open at the first line, once the text has been measured.
            Canvas.ForceUpdateCanvases();
            scroll.verticalNormalizedPosition = 1f;

            WoodButton(page, Filipino ? "Bumalik" : "Back", 0.38f, 0.03f, 0.62f, 0.13f, Close);
        }
    }
}
