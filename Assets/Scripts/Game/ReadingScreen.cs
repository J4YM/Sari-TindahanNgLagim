using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Tindahan.Game
{
    /// <summary>
    /// The Extras page: How to Play and Credits as two tabs over one text window that scrolls with a
    /// finger, the mouse wheel or by dragging.
    /// </summary>
    public class ReadingScreen : OverlayScreen
    {
        private TextMeshProUGUI body;
        private ScrollRect scroll;
        private Button howToTab, creditsTab;

        public static void ShowExtras(TMP_FontAsset font) => Create<ReadingScreen>(font).Build();

        private void Build()
        {
            Label(page, Filipino ? "Iba Pa" : "Extras", 0.05f, 0.88f, 0.95f, 0.99f, 70f);

            howToTab = WoodButton(page, Filipino ? "Paano Maglaro" : "How to Play",
                                  0.18f, 0.775f, 0.49f, 0.87f, ShowHowToPlay);
            creditsTab = WoodButton(page, Filipino ? "Mga Kredito" : "Credits",
                                    0.51f, 0.775f, 0.82f, 0.87f, ShowCredits);

            // The window the text scrolls inside; anything outside it is cut off.
            Image window = Box("Window", page, 0.06f, 0.16f, 0.94f, 0.75f, new Color(1f, 1f, 1f, 0f));
            window.gameObject.AddComponent<RectMask2D>();

            // The text grows downwards as tall as it needs to be.
            var go = new GameObject("Body", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(ContentSizeFitter));
            RectTransform content = Place(go, window.transform, 0f, 1f, 1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            go.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            body = go.GetComponent<TextMeshProUGUI>();
            body.fontSize = 36f;
            body.textWrappingMode = TextWrappingModes.Normal;
            body.color = new Color(0.93f, 0.9f, 0.82f);

            scroll = window.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = window.rectTransform;
            scroll.horizontal = false;
            scroll.scrollSensitivity = 40f;
            scroll.movementType = ScrollRect.MovementType.Clamped;

            WoodButton(page, Filipino ? "Bumalik" : "Back", 0.38f, 0.03f, 0.62f, 0.13f, Close);

            ShowHowToPlay();
        }

        private void ShowHowToPlay() =>
            ShowTab(howToTab, GameText.HowToPlayPage(Filipino), TextAlignmentOptions.TopLeft);

        private void ShowCredits() =>
            ShowTab(creditsTab, GameText.Credits(Filipino), TextAlignmentOptions.Top);

        // Puts the tab's text in the window and darkens the other tab.
        private void ShowTab(Button tab, string text, TextAlignmentOptions align)
        {
            var dimmed = new Color(0.45f, 0.45f, 0.45f);
            howToTab.image.color = tab == howToTab ? Color.white : dimmed;
            creditsTab.image.color = tab == creditsTab ? Color.white : dimmed;

            body.text = text;
            body.alignment = align;

            // Always open at the first line, once the text has been measured.
            scroll.StopMovement();
            Canvas.ForceUpdateCanvases();
            scroll.verticalNormalizedPosition = 1f;
        }
    }
}
