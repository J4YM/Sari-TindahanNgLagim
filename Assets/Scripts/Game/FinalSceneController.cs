using System;
using System.Collections;
using TMPro;
using Tindahan.Loc;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Tindahan.Game
{
    /// <summary>
    /// Plays a story scene line by line on a full-screen panel (the player taps, or presses Space or Enter, to go on).
    /// It plays all of the game's scenes:
    ///   the opening     Lola Sari's voice over a black screen (the screen stays black),
    ///   the last scene  Berto's mother calls him as he changes (the screen goes from black to deep red),
    ///   the happy ending when Berto becomes human again in Endless Night.
    /// The lines come from StoryScript, the words from the string table. A scene can also carry voice clips,
    /// one per line, played as each line appears (a missing clip just plays nothing).
    /// </summary>
    public class FinalSceneController : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private Image background;
        [SerializeField] private TMP_Text speakerText;
        [SerializeField] private TMP_Text lineText;
        [SerializeField, Tooltip("Plays the voice clips. Optional.")] private AudioSource voiceSource;
        [Header("The Bakunawa (last scene only)")]
        [SerializeField, Tooltip("Berto's true form, rising out of the dark line by line.")] private GameObject revealModel;
        [SerializeField, Tooltip("Right half of the screen, where the model is drawn.")] private RawImage revealImage;
        [SerializeField, Tooltip("The model starts to show from this part of the scene (0 to 1).")]
        [Range(0f, 1f)] private float revealFrom = 0.35f;
        [SerializeField] private Color startColor = new Color(0.01f, 0.01f, 0.02f, 1f);
        [SerializeField] private Color endColor = new Color(0.30f, 0.02f, 0.03f, 1f);

        public bool IsPlaying => panel.activeSelf;

        private StoryLine[] lines;
        private AudioClip[] voiceClips;
        private bool redden;
        private int index;
        private Action onFinished;
        private Typewriter typing;
        private RevealStage stage;          // only while the Bakunawa scene plays
        private float revealShown;          // eases toward the target, so it rises smoothly
        private OpeningMontage montage;     // moving pictures of the store behind the opening
        private bool fadingIn;              // the screen is still coming up from black

        private const float BlackSeconds = 0.8f;    // the opening starts on a black screen...
        private const float FadeInSeconds = 3f;     // ...which slowly clears before anyone speaks

        /// <summary>
        /// Starts a scene. onFinished runs after the last line.
        /// voiceClips: optional, one clip per line (null entries are fine).
        /// redden: true = the background slowly goes from black to deep red; false = it stays black.
        /// </summary>
        /// <param name="reveal">true = the Bakunawa slowly appears on the right as the lines go by.</param>
        public void Play(StoryLine[] sceneLines, Action finished, AudioClip[] clips = null, bool redden = true,
                         bool reveal = false, bool showStore = false)
        {
            if (reveal && revealModel != null && revealImage != null)
            {
                stage = new RevealStage(revealModel, revealImage);
                revealShown = 0f;
                SetTextWidth(0.55f);   // keep the words on the left, the Bakunawa on the right
            }
            lines = sceneLines;
            onFinished = finished;
            voiceClips = clips;
            this.redden = redden;
            index = 0;
            panel.SetActive(true);
            if (showStore)
            {
                montage = OpeningMontage.Play(background);
                StartCoroutine(FadeInThenSpeak());
            }
            else ShowLine();
        }

        // A black sheet over everything that slowly clears; the first line appears when it is gone.
        private IEnumerator FadeInThenSpeak()
        {
            fadingIn = true;
            speakerText.text = lineText.text = "";
            typing = null;

            var sheet = new GameObject("FadeFromBlack", typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)sheet.transform;
            rect.SetParent(panel.transform, false);
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var black = sheet.GetComponent<Image>();

            for (float t = 0f; t < BlackSeconds + FadeInSeconds; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))   // a loading hitch must not skip the fade
            {
                float k = Mathf.Clamp01((t - BlackSeconds) / FadeInSeconds);
                black.color = new Color(0f, 0f, 0f, 1f - Mathf.SmoothStep(0f, 1f, k));
                yield return null;
            }
            Destroy(sheet);
            fadingIn = false;
            ShowLine();
        }

        /// <summary>Next line (the panel's button, Space and Enter all call this).</summary>
        public void Advance()
        {
            if (!IsPlaying || fadingIn) return;

            // The first tap while a line is still typing just shows the whole line.
            if (typing != null && typing.IsTyping) { typing.Finish(); return; }

            index++;
            if (index >= lines.Length)
            {
                if (voiceSource != null) voiceSource.Stop();
                if (stage != null) { stage.Destroy(); stage = null; SetTextWidth(0.88f); }
                if (montage != null) { Destroy(montage.gameObject); montage = null; }
                panel.SetActive(false);
                onFinished?.Invoke();
                return;
            }
            ShowLine();
        }

        private void Awake()
        {
            if (voiceSource != null) SoundChannel.Attach(voiceSource, SoundGroup.Effects);
        }

        private void Update()
        {
            if (!IsPlaying) return;
            UpdateReveal();
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame))
                Advance();
        }

        private void ShowLine()
        {
            StoryLine line = lines[index];
            speakerText.text = line.Speaker == null ? "" : UiText.Get(line.Speaker);
            lineText.text = UiText.Get(line.Text);
            typing = Typewriter.Type(lineText);

            // The room darkens and reddens a little with every line (only in scenes that ask for it).
            float progress = redden && lines.Length > 1 ? (float)index / (lines.Length - 1) : 0f;
            background.color = Color.Lerp(startColor, endColor, progress);

            if (voiceSource != null && voiceClips != null && index < voiceClips.Length && voiceClips[index] != null)
            {
                voiceSource.Stop();
                voiceSource.PlayOneShot(voiceClips[index]);
            }
        }

        // How much of the Bakunawa shows: nothing for the first lines, then more with every line.
        private void UpdateReveal()
        {
            if (stage == null) return;
            float progress = lines.Length > 1 ? (float)index / (lines.Length - 1) : 1f;
            float target = Mathf.Clamp01((progress - revealFrom) / (1f - revealFrom));
            revealShown = Mathf.MoveTowards(revealShown, target, Time.unscaledDeltaTime * 0.5f);
            stage.SetVisibility(revealShown, background.color);
            stage.Turn(Time.unscaledDeltaTime);
        }

        // Right edge of the speaker and line texts, as a part of the screen width.
        private void SetTextWidth(float right)
        {
            foreach (TMP_Text t in new[] { speakerText, lineText })
                t.rectTransform.anchorMax = new Vector2(right, t.rectTransform.anchorMax.y);
        }
    }
}