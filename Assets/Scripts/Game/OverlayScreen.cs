using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Tindahan.Game
{
    /// <summary>
    /// Base for the full-screen pages built in code (warning, settings, how to play, credits). It makes the
    /// canvas, dims what is behind, closes on Escape / the Android back button, and has small helpers to
    /// place panels, texts and buttons by screen fractions (0 to 1).
    /// </summary>
    public abstract class OverlayScreen : MonoBehaviour
    {
        private static OverlayScreen open;
        private static int closedOnFrame = -1;

        /// <summary>True while a page is showing, or was closed by this very key press.</summary>
        public static bool BlocksInput => open != null || closedOnFrame == Time.frameCount;

        /// <summary>The hand-lettered font of the main menu, when opened from there.</summary>
        protected TMP_FontAsset font;
        protected Transform page;   // the wooden board that holds the page's content
        private System.Action onClosed;

        protected virtual bool ClosesWithEscape => true;

        protected static T Create<T>(TMP_FontAsset font, System.Action onClosed = null) where T : OverlayScreen
        {
            if (open != null) Destroy(open.gameObject);
            var go = new GameObject(typeof(T).Name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 850;   // above the game screens, below the old-tape filter
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var screen = go.AddComponent<T>();
            screen.font = font;
            screen.onClosed = onClosed;
            open = screen;

            // Dims everything behind and catches taps so nothing underneath is pressed.
            Box("Dim", go.transform, 0f, 0f, 1f, 1f, new Color(0f, 0f, 0f, 0.85f));
            screen.page = Box("Page", go.transform, 0.1f, 0.04f, 0.9f, 0.96f, new Color(0.05f, 0.06f, 0.07f, 0.98f)).transform;

            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            return screen;
        }

        protected virtual void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (ClosesWithEscape && keyboard != null && keyboard.escapeKey.wasPressedThisFrame) Close();
        }

        public void Close()
        {
            closedOnFrame = Time.frameCount;
            if (open == this) open = null;
            gameObject.SetActive(false);
            Destroy(gameObject);
            onClosed?.Invoke();
        }

        protected static bool Filipino => Tindahan.Loc.UiText.CurrentLanguage == Tindahan.Loc.UiText.Filipino;

        // ---------------------------------------------------------------- building blocks

        protected static RectTransform Place(GameObject go, Transform parent, float x0, float y0, float x1, float y1)
        {
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(x0, y0); rt.anchorMax = new Vector2(x1, y1);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        protected static Image Box(string name, Transform parent, float x0, float y0, float x1, float y1, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            Place(go, parent, x0, y0, x1, y1);
            var image = go.GetComponent<Image>();
            image.color = color;
            return image;
        }

        protected TMP_Text Label(Transform parent, string text, float x0, float y0, float x1, float y1,
                                 float size, TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var go = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            Place(go, parent, x0, y0, x1, y1);
            var label = go.GetComponent<TextMeshProUGUI>();
            if (font != null) label.font = font;
            label.text = text;
            label.enableAutoSizing = true;   // shrinks rather than spills on small or odd-shaped screens
            label.fontSizeMin = 16f; label.fontSizeMax = size;
            label.alignment = align;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.color = new Color(0.93f, 0.9f, 0.82f);
            label.raycastTarget = false;
            return label;
        }

        protected Button WoodButton(Transform parent, string text, float x0, float y0, float x1, float y1,
                                    UnityEngine.Events.UnityAction action)
        {
            Image image = Box("Button", parent, x0, y0, x1, y1, Color.white);
            Sprite wood = Resources.Load<Sprite>("UI/Button_Wood");
            image.sprite = wood; image.type = Image.Type.Sliced;
            if (wood == null) image.color = new Color(0.25f, 0.16f, 0.09f, 1f);
            var button = image.gameObject.AddComponent<Button>();
            button.onClick.AddListener(action);
            Label(image.transform, text, 0.04f, 0.08f, 0.96f, 0.92f, 40f);
            return button;
        }
    }
}
