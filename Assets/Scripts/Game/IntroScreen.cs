using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Tindahan.Game
{
    /// <summary>
    /// The studio intro shown once when the game is launched: the Raven Studios logo on black.
    /// A tap or any key skips it. The logo picture is Assets/Resources/UI/RavenLogo.png:
    /// replace that file to use another logo.
    /// </summary>
    public class IntroScreen : MonoBehaviour
    {
        private const float FadeIn = 1.4f, Hold = 2f, FadeOut = 0.8f;

        private static bool shown;

        private CanvasGroup group, logo, title;
        private System.Action onFinished;

        /// <summary>
        /// Plays the intro the first time the menu opens; later it only calls <paramref name="then"/>.
        /// `then` is called as the intro starts to fade, so what it opens is revealed by the fade.
        /// </summary>
        public static void PlayOnce(System.Action then)
        {
            if (shown) { then?.Invoke(); return; }
            shown = true;
            var intro = new GameObject("IntroScreen").AddComponent<IntroScreen>();
            intro.onFinished = then;
            intro.Build();
            intro.StartCoroutine(intro.Run());
        }

        private IEnumerator Run()
        {
            RectTransform art = (RectTransform)logo.transform;
            float time = 0f;
            const float length = FadeIn + Hold;
            while (time < length)
            {
                // A slow start-up frame must not eat the animation.
                time += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                logo.alpha = Mathf.SmoothStep(0f, 1f, time / FadeIn);
                title.alpha = Mathf.SmoothStep(0f, 1f, (time - 0.7f) / FadeIn);
                art.localScale = Vector3.one * Mathf.Lerp(1.08f, 1f, time / length);   // drifts back slowly
                if (time > 0.4f && Skipped()) break;
                yield return null;
            }

            onFinished?.Invoke();
            for (float t = 0f; t < FadeOut; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                group.alpha = 1f - t / FadeOut;   // still blocks taps, so a skip tap presses nothing underneath
                yield return null;
            }
            Destroy(gameObject);
        }

        private static bool Skipped() =>
            (Pointer.current != null && Pointer.current.press.wasPressedThisFrame)
            || (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame);

        private void Build()
        {
            var root = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
            root.transform.SetParent(transform, false);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 950;   // above the menu and the warning, below the old-tape filter
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            group = root.GetComponent<CanvasGroup>();

            var black = new GameObject("Black", typeof(RectTransform), typeof(Image));
            black.transform.SetParent(root.transform, false);
            var brt = (RectTransform)black.transform;
            brt.anchorMin = Vector2.zero; brt.anchorMax = Vector2.one;
            brt.offsetMin = brt.offsetMax = Vector2.zero;
            black.GetComponent<Image>().color = new Color(0.02f, 0.02f, 0.025f);

            var picture = new GameObject("Logo", typeof(RectTransform), typeof(RawImage), typeof(CanvasGroup));
            picture.transform.SetParent(root.transform, false);
            var prt = (RectTransform)picture.transform;
            prt.anchoredPosition = new Vector2(0f, 110f);
            prt.sizeDelta = new Vector2(720f, 720f);
            var raw = picture.GetComponent<RawImage>();
            raw.texture = Resources.Load<Texture2D>("UI/RavenLogo");
            raw.enabled = raw.texture != null;
            logo = picture.GetComponent<CanvasGroup>();
            logo.alpha = 0f;

            var name = new GameObject("Name", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(CanvasGroup));
            name.transform.SetParent(root.transform, false);
            var nrt = (RectTransform)name.transform;
            nrt.anchoredPosition = new Vector2(0f, -340f);
            nrt.sizeDelta = new Vector2(1600f, 140f);
            var text = name.GetComponent<TextMeshProUGUI>();
            text.text = "RAVEN STUDIOS";
            text.fontSize = 92f;
            text.fontStyle = FontStyles.Bold;
            text.characterSpacing = 14f;
            text.alignment = TextAlignmentOptions.Center;
            text.color = new Color(0.91f, 0.855f, 0.72f);   // the colour of the moon in the logo
            title = name.GetComponent<CanvasGroup>();
            title.alpha = 0f;
        }
    }
}
