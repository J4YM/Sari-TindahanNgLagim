using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Tindahan.Game
{
    /// <summary>
    /// Screen effects between nights, made in code so no scene setup is needed:
    ///   FadeThrough  fades to black, runs an action while the screen is dark, then fades back in.
    ///   Blur         a soft, darkened picture of the store to put behind Lola Sari's note.
    /// Uses unscaled time, so it still works while the game is frozen behind a note.
    /// </summary>
    public class ScreenFader : MonoBehaviour
    {
        private const float FadeSeconds = 0.8f;

        private CanvasGroup black;
        private bool busy;

        public static ScreenFader Create()
        {
            var go = new GameObject("ScreenFader", typeof(Canvas), typeof(GraphicRaycaster), typeof(CanvasGroup));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;   // above every other screen
            go.AddComponent<Image>().color = Color.black;

            var fader = go.AddComponent<ScreenFader>();
            fader.black = go.GetComponent<CanvasGroup>();
            fader.black.alpha = 0f;
            fader.black.blocksRaycasts = false;
            return fader;
        }

        public void FadeThrough(Action whileDark)
        {
            if (!busy) StartCoroutine(Run(whileDark));
        }

        private IEnumerator Run(Action whileDark)
        {
            busy = true;
            black.blocksRaycasts = true;   // no double taps during the fade
            yield return Fade(0f, 1f);
            whileDark();
            yield return Fade(1f, 0f);
            black.blocksRaycasts = false;
            busy = false;
        }

        private IEnumerator Fade(float from, float to)
        {
            for (float t = 0f; t < FadeSeconds; t += Time.unscaledDeltaTime)
            {
                black.alpha = Mathf.Lerp(from, to, t / FadeSeconds);
                yield return null;
            }
            black.alpha = to;
        }

        /// <summary>
        /// Draws the camera into a very small picture. Stretched to full screen it looks blurred,
        /// which is far cheaper on phones than a real blur effect.
        /// </summary>
        public static RenderTexture Blur(Camera cam)
        {
            var sharp = RenderTexture.GetTemporary(192, 108, 24);
            RenderTexture before = cam.targetTexture;
            cam.targetTexture = sharp;
            cam.Render();
            cam.targetTexture = before;

            var small = RenderTexture.GetTemporary(64, 36);
            var result = new RenderTexture(128, 72, 0);
            sharp.filterMode = small.filterMode = result.filterMode = FilterMode.Bilinear;
            Graphics.Blit(sharp, small);
            Graphics.Blit(small, result);
            RenderTexture.ReleaseTemporary(sharp);
            RenderTexture.ReleaseTemporary(small);
            return result;
        }
    }
}
