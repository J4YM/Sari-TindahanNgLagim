using System.Collections;
using TMPro;
using Tindahan.Customers;
using UnityEngine;
using UnityEngine.UI;

namespace Tindahan.Game
{
    /// <summary>
    /// Describes what just happened in a few typed words at the bottom of the screen, with a soft typing sound.
    /// Use it whenever something happens that has no animation of its own (a reflection in the eyes, a flinch,
    /// an old coin...), so the player always knows what they saw:   Narrator.Say("Its eyes shine back at you.");
    /// A new line replaces the old one. The box fades out by itself.
    /// </summary>
    public static class Narrator
    {
        private static NarrationBox box;

        public static void Say(string text)
        {
            if (!Application.isPlaying || string.IsNullOrEmpty(text)) return;
            if (box == null) box = NarrationBox.Create();
            box.Show(text);
        }
    }

    /// <summary>The box itself, built in code on first use.</summary>
    public class NarrationBox : MonoBehaviour
    {
        private const float LettersPerSecond = 34f;

        private CanvasGroup group;
        private TMP_Text label;
        private AudioSource ticks;
        private Coroutine routine;

        public static NarrationBox Create()
        {
            var go = new GameObject("NarrationBox");
            var box = go.AddComponent<NarrationBox>();
            box.Build();
            return box;
        }

        public void Show(string text)
        {
            if (routine != null) StopCoroutine(routine);
            routine = StartCoroutine(Run(text));
        }

        private IEnumerator Run(string text)
        {
            label.text = text;
            label.maxVisibleCharacters = 0;
            group.alpha = 1f;
            label.ForceMeshUpdate();
            int total = label.textInfo.characterCount;

            int lastTick = -1;
            for (float shown = 0f; shown < total; shown += Time.unscaledDeltaTime * LettersPerSecond)
            {
                int n = (int)shown;
                label.maxVisibleCharacters = n;
                if (n != lastTick && n % 2 == 0 && n < total && ticks.clip != null)
                {
                    ticks.pitch = Random.Range(0.9f, 1.15f);
                    ticks.PlayOneShot(ticks.clip, 0.35f);   // the typing sound
                }
                lastTick = n;
                yield return null;
            }
            label.maxVisibleCharacters = int.MaxValue;

            yield return new WaitForSecondsRealtime(3f + total * 0.025f);   // time to read it
            for (float t = 0f; t < 0.5f; t += Time.unscaledDeltaTime)
            {
                group.alpha = 1f - t / 0.5f;
                yield return null;
            }
            group.alpha = 0f;
            routine = null;
        }

        private void Build()
        {
            var root = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
            root.transform.SetParent(transform, false);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 800;   // above the game screens, below pop-ups and the old-tape filter
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            group = root.GetComponent<CanvasGroup>();
            group.alpha = 0f; group.blocksRaycasts = false; group.interactable = false;

            // A dark wooden strip above the Serve / Refuse buttons.
            Sprite wood = Resources.Load<Sprite>("UI/Button_Wood");
            var panel = new GameObject("Panel", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(root.transform, false);
            var prt = (RectTransform)panel.transform;
            prt.anchorMin = new Vector2(0.03f, 0.145f); prt.anchorMax = new Vector2(0.80f, 0.275f);
            prt.offsetMin = prt.offsetMax = Vector2.zero;
            var img = panel.GetComponent<Image>();
            img.sprite = wood; img.type = Image.Type.Sliced; img.raycastTarget = false;
            img.color = wood != null ? new Color(0.30f, 0.26f, 0.24f, 0.96f) : new Color(0.1f, 0.06f, 0.03f, 0.92f);

            var textGO = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            textGO.transform.SetParent(panel.transform, false);
            var trt = (RectTransform)textGO.transform;
            trt.anchorMin = new Vector2(0.03f, 0.08f); trt.anchorMax = new Vector2(0.97f, 0.92f);
            trt.offsetMin = trt.offsetMax = Vector2.zero;
            label = textGO.GetComponent<TextMeshProUGUI>();
            label.fontSize = 38; label.fontStyle = FontStyles.Italic;
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.color = new Color(1f, 0.94f, 0.78f);
            label.raycastTarget = false;

            ticks = gameObject.AddComponent<AudioSource>();
            ticks.playOnAwake = false; ticks.spatialBlend = 0f;
            ticks.clip = ProceduralSounds.TypeTick();
            SoundChannel.Attach(ticks, SoundGroup.Effects);
        }
    }
}
