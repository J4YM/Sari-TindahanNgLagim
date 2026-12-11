using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Tindahan.Customers
{
    /// <summary>
    /// Screen effects for the "you lost a heart" jumpscare: a quick red flash, the camera shakes,
    /// then Berto collapses toward the floor and gets back up. Created on demand; no scene setup needed.
    /// </summary>
    public class ScareEffects : MonoBehaviour
    {
        private static ScareEffects instance;
        private bool playing;

        /// <summary>True while the effect owns the camera. The first-person controller waits for it.</summary>
        public static bool IsPlaying => instance != null && instance.playing;

        /// <summary>Plays the red flash, shake and collapse. Safe to call at any time; ignored if already playing.</summary>
        public static void PlayLifeLost(bool silent = false)
        {
            Camera cam = Camera.main;
            if (cam == null) return;
            if (instance == null)
            {
                instance = new GameObject("ScareEffects").AddComponent<ScareEffects>();
            }
            if (instance.playing) return;
            if (!silent) Tindahan.Game.GameSounds.Instance?.PlayScream(true);
            instance.StartCoroutine(instance.Run(cam));
        }

        /// <summary>A very short jolt (red blink and shake) for the flashlight reveal. Does not drop Berto.</summary>
        public static void PlayFlinch()
        {
            Camera cam = Camera.main;
            if (cam == null) return;
            if (instance == null) instance = new GameObject("ScareEffects").AddComponent<ScareEffects>();
            if (instance.playing) return;
            Tindahan.Game.GameSounds.Instance?.PlayScream(false);
            instance.StartCoroutine(instance.Flinch(cam));
        }

        private IEnumerator Flinch(Camera cam)
        {
            playing = true;
            Transform t = cam.transform;
            Vector3 startPos = t.localPosition;
            var canvasGO = new GameObject("FlinchFlash");
            canvasGO.transform.SetParent(transform, false);
            var canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 998;
            var image = new GameObject("Red").AddComponent<Image>();
            image.transform.SetParent(canvasGO.transform, false);
            image.raycastTarget = false;
            var rect = image.rectTransform;
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;

            const float time = 0.3f;
            for (float x = 0f; x < time; x += Time.deltaTime)
            {
                float k = 1f - x / time;
                image.color = new Color(0.5f, 0f, 0f, 0.45f * k);
                t.localPosition = startPos + Random.insideUnitSphere * 0.05f * k;
                yield return null;
            }
            t.localPosition = startPos;
            Destroy(canvasGO);
            playing = false;
        }

        private IEnumerator Run(Camera cam)
        {
            playing = true;
            Transform t = cam.transform;
            Vector3 startPos = t.localPosition;   // local: the camera rides on the player
            Quaternion startRot = t.localRotation;

            // Red overlay that covers the whole screen (on top of everything else).
            var canvasGO = new GameObject("ScareFlash");
            canvasGO.transform.SetParent(transform, false);
            var canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 999;
            var imageGO = new GameObject("Red");
            imageGO.transform.SetParent(canvasGO.transform, false);
            var image = imageGO.AddComponent<Image>();
            image.raycastTarget = false;
            var rect = image.rectTransform;
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;

            // 1) Flash + shake (0.5 s). Red starts strong and fades.
            const float shakeTime = 0.6f;
            for (float time = 0f; time < shakeTime; time += Time.deltaTime)
            {
                float k = 1f - time / shakeTime;
                image.color = new Color(1f, 1f, 1f, k > 0.8f ? 0.8f : 0f);   // one white blink on impact; no red yet, so the player is not told they were wrong
                t.localPosition = startPos + Random.insideUnitSphere * 0.14f * k;
                t.localRotation = startRot * Quaternion.Euler(Random.Range(-3f, 3f) * k, Random.Range(-3f, 3f) * k, Random.Range(-6f, 6f) * k);
                yield return null;
            }

            // 2) No falling: he stays frozen, still trembling, under a dark red wash, then it fades away.
            const float holdTime = 0.6f;
            for (float time = 0f; time < holdTime; time += Time.deltaTime)
            {
                image.color = new Color(0.35f, 0f, 0f, 0.45f);
                t.localPosition = startPos + Random.insideUnitSphere * 0.03f;
                t.localRotation = startRot * Quaternion.Euler(Random.Range(-1.5f, 1.5f), Random.Range(-1.5f, 1.5f), Random.Range(-3f, 3f));
                yield return null;
            }
            const float fadeTime = 0.5f;
            for (float time = 0f; time < fadeTime; time += Time.deltaTime)
            {
                image.color = new Color(0.35f, 0f, 0f, 0.45f * (1f - time / fadeTime));
                yield return null;
            }

            t.localPosition = startPos;
            t.localRotation = startRot;
            Destroy(canvasGO);
            playing = false;
        }
    }
}
