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
        public static void PlayLifeLost()
        {
            Camera cam = Camera.main;
            if (cam == null) return;
            if (instance == null)
            {
                instance = new GameObject("ScareEffects").AddComponent<ScareEffects>();
            }
            if (!instance.playing) instance.StartCoroutine(instance.Run(cam));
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
            const float shakeTime = 0.5f;
            for (float time = 0f; time < shakeTime; time += Time.deltaTime)
            {
                float k = 1f - time / shakeTime;
                image.color = new Color(0.8f, 0f, 0f, 0.7f * k);
                t.localPosition = startPos + Random.insideUnitSphere * 0.08f * k;
                t.localRotation = startRot * Quaternion.Euler(Random.Range(-3f, 3f) * k, Random.Range(-3f, 3f) * k, Random.Range(-6f, 6f) * k);
                yield return null;
            }

            // 2) Berto drops to the floor: camera sinks and tilts down and sideways.
            image.color = new Color(0.3f, 0f, 0f, 0.35f);
            Vector3 floorPos = startPos + Vector3.down * 1.1f;
            Quaternion floorRot = startRot * Quaternion.Euler(35f, 0f, 25f);
            const float fallTime = 0.6f;
            for (float time = 0f; time < fallTime; time += Time.deltaTime)
            {
                float k = time / fallTime;
                k = k * k;   // accelerate, like falling
                t.localPosition = Vector3.Lerp(startPos, floorPos, k);
                t.localRotation = Quaternion.Slerp(startRot, floorRot, k);
                yield return null;
            }

            yield return new WaitForSeconds(0.6f);   // lies there for a moment

            // 3) Gets back up.
            const float riseTime = 0.9f;
            for (float time = 0f; time < riseTime; time += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, time / riseTime);
                t.localPosition = Vector3.Lerp(floorPos, startPos, k);
                t.localRotation = Quaternion.Slerp(floorRot, startRot, k);
                image.color = new Color(0.3f, 0f, 0f, 0.35f * (1f - k));
                yield return null;
            }

            t.localPosition = startPos;
            t.localRotation = startRot;
            Destroy(canvasGO);
            playing = false;
        }
    }
}
