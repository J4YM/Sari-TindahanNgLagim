using System;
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
        [SerializeField] private Color startColor = new Color(0.01f, 0.01f, 0.02f, 1f);
        [SerializeField] private Color endColor = new Color(0.30f, 0.02f, 0.03f, 1f);

        public bool IsPlaying => panel.activeSelf;

        private StoryLine[] lines;
        private AudioClip[] voiceClips;
        private bool redden;
        private int index;
        private Action onFinished;

        /// <summary>
        /// Starts a scene. onFinished runs after the last line.
        /// voiceClips: optional, one clip per line (null entries are fine).
        /// redden: true = the background slowly goes from black to deep red; false = it stays black.
        /// </summary>
        public void Play(StoryLine[] sceneLines, Action finished, AudioClip[] clips = null, bool redden = true)
        {
            lines = sceneLines;
            onFinished = finished;
            voiceClips = clips;
            this.redden = redden;
            index = 0;
            panel.SetActive(true);
            ShowLine();
        }

        /// <summary>Next line (the panel's button, Space and Enter all call this).</summary>
        public void Advance()
        {
            if (!IsPlaying) return;

            index++;
            if (index >= lines.Length)
            {
                if (voiceSource != null) voiceSource.Stop();
                panel.SetActive(false);
                onFinished?.Invoke();
                return;
            }
            ShowLine();
        }

        private void Update()
        {
            if (!IsPlaying) return;
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame))
                Advance();
        }

        private void ShowLine()
        {
            StoryLine line = lines[index];
            speakerText.text = line.Speaker == null ? "" : UiText.Get(line.Speaker);
            lineText.text = UiText.Get(line.Text);

            // The room darkens and reddens a little with every line (only in scenes that ask for it).
            float progress = redden && lines.Length > 1 ? (float)index / (lines.Length - 1) : 0f;
            background.color = Color.Lerp(startColor, endColor, progress);

            if (voiceSource != null && voiceClips != null && index < voiceClips.Length && voiceClips[index] != null)
            {
                voiceSource.Stop();
                voiceSource.PlayOneShot(voiceClips[index]);
            }
        }
    }
}
