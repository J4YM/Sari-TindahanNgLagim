using System.Collections;
using System.Text;
using TMPro;
using Tindahan.Customers;
using Tindahan.Data;
using Tindahan.Loc;
using Tindahan.Save;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Tindahan.Game
{
    /// <summary>
    /// Runs the order of the game inside the Game scene.
    ///   Story:   opening scene (a new run) -> Lola Sari's note -> night -> results -> ... -> after Night 5 the
    ///            last scene, then the ending screen.
    ///   Endless: (after the story) nights keep repeating until 50 monsters are banished in total, then the
    ///            scene where Berto becomes human again.
    ///   Losing every life shows Game Over. Escape (or the Android back button) pauses.
    /// The game rules live elsewhere; this only moves between screens and nights.
    /// </summary>
    public class GameFlowController : MonoBehaviour
    {
        [SerializeField] private CustomerSpawner spawner;
        [SerializeField] private InspectionTools tools;
        [SerializeField] private SaveCoordinator save;
        [SerializeField] private DecisionController decisions;
        [SerializeField, Tooltip("Optional: the bestiary opened from the pause screen.")]
        private Tindahan.Bestiary.BestiaryScreen bestiary;

        [Header("Panels")]
        [SerializeField] private GameObject resultsPanel;
        [SerializeField] private GameObject endingPanel;
        [SerializeField] private GameObject gameOverPanel;
        [SerializeField] private GameObject pausePanel;
        [SerializeField, Tooltip("Lola Sari's note, shown before each night.")] private GameObject notePanel;
        [SerializeField, Tooltip("Plays the story scenes (opening, last scene, human again).")] private FinalSceneController finalScene;
        [SerializeField, Tooltip("The twist film after the final night (Berto becomes the Bakunawa), then the credits.")]
        private EndingCinematic endingCinematic;
        [SerializeField, Tooltip("The walkthrough before the first customer of Night 1.")]
        private NightGuide nightGuide;

        [Header("Texts")]
        [SerializeField] private TMP_Text resultsText;
        [SerializeField] private TMP_Text nextButtonLabel;
        [SerializeField] private TMP_Text endingText;
        [SerializeField] private TMP_Text gameOverText;
        [SerializeField] private TMP_Text noteText;
        [SerializeField, Tooltip("Endless Night only: how many monsters have been banished out of the goal.")]
        private TMP_Text endlessText;

        [Header("Voice (optional until the recordings exist)")]
        [SerializeField, Tooltip("Lola Sari's voice, one clip per line of the opening scene.")]
        private AudioClip[] openingVoice;

        private GameManager gm;
        private ScreenFader fader;          // fade out / fade in between nights
        private GameObject noteBackdrop;    // the blurred store behind Lola Sari's note
        private RenderTexture blurred;
        private bool paused;
        private int pendingNight;       // the night waiting behind the note card
        private int endlessBanished;    // monsters banished so far in this Endless run
        private bool endlessWon;

        private void OnEnable()
        {
            save.NightClosed += OnNightClosed;
            decisions.VisitFinished += OnVisitFinished;
        }

        private void OnDisable()
        {
            save.NightClosed -= OnNightClosed;
            decisions.VisitFinished -= OnVisitFinished;
            Time.timeScale = 1f;   // never leave the game frozen when this scene unloads
        }

        private void Start()
        {
            gm = GameManager.Instance;
            if (gm == null)
            {
                Debug.LogError("GameFlowController needs a GameManager in the scene.");
                return;
            }
            gm.EnsureRun();
            AddSettingsToPause();
            fader = ScreenFader.Create();
            if (endlessText != null) endlessText.gameObject.SetActive(gm.IsEndless);

            // A new story run starts with Lola Sari's voice over a black screen.
            if (ShouldPlayOpening() && finalScene != null)
            {
                int night = gm.Run.current_night;
                finalScene.Play(StoryScript.OpeningScene, () => BeginNight(night), openingVoice, redden: false, showStore: true);
                return;
            }
            BeginNight(gm.Run.current_night);
        }

        // Only a brand-new story run: Night 1, and no night has been played yet.
        private bool ShouldPlayOpening() =>
            !gm.IsEndless && gm.Run.current_night == 1 && gm.Service.GetNightResults(gm.Run.run_id).Count == 0;

        private void Update()
        {
            // Escape on PC. Android's back button also arrives as the Escape key.
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) TogglePause();
        }

        // ---------------------------------------------------------------- nights

        private void BeginNight(int nightNo)
        {
            HideAllPanels();
            // Lola Sari's cupboard: nobody starts a night with nothing, and busy nights get more flashes.
            // Endless Night repeats the last night, so it counts that night's customers.
            int playedNight = gm.IsEndless ? gm.NightCount : nightNo;
            NightSO night = gm.Database.nights.Find(n => n != null && n.nightNo == playedNight);
            SupplyRules.TopUp(gm.Supplies, gm.Database.supplies, night != null ? night.customerCount : 0);

            if (!SupplyRules.ShopOpensBefore(nightNo, gm.IsEndless))
            {
                StartAfterShop(nightNo);
                return;
            }
            Time.timeScale = 0f;   // nothing happens while shopping (this also stops taps on the tool tray)
            SupplyShopScreen.Open(gm, () =>
            {
                Time.timeScale = 1f;
                StartAfterShop(nightNo);
            });
        }

        // The night itself: Lola Sari's note (story) and then the customers.
        private void StartAfterShop(int nightNo)
        {
            if (gm.IsEndless)
            {
                // Endless Night has no notes. It repeats the hardest night, and the run counts the nights itself.
                endlessBanished = BanishedSoFar();
                RefreshEndlessText();
                spawner.StartNight(gm.Database.nights.Find(n => n != null && n.nightNo == gm.NightCount));
                return;
            }

            // Each story night starts with Lola Sari's note. The night begins when the player closes it.
            string note = FindNote(nightNo);
            if (note == null || notePanel == null)
            {
                BeginCustomers(nightNo);
                return;
            }

            pendingNight = nightNo;
            noteText.text = UiText.Get(K.NoteTitle, nightNo) + "\n\n" + UiText.Get(K.NoteFrom) + "\n" + note;
            ShowNoteBackdrop();
            notePanel.SetActive(true);
            Typewriter.Type(noteText, skipOnPress: true);
            Time.timeScale = 0f;   // nothing happens behind the note
        }

        /// <summary>Note card button: close it and start the night.</summary>
        public void OnNoteStartPressed()
        {
            notePanel.SetActive(false);
            HideNoteBackdrop();
            Time.timeScale = 1f;

            BeginCustomers(pendingNight);
        }

        // Night 1, first time: Berto is walked through the store before anyone arrives.
        private void BeginCustomers(int nightNo)
        {
            if (nightGuide != null && !gm.IsEndless && nightNo == 1 && !NightGuide.AlreadyDone)
                nightGuide.Run(() => spawner.StartNight(nightNo));
            else spawner.StartNight(nightNo);
        }

        // A full-screen blurred, darkened picture of the store, drawn just under the note.
        private void ShowNoteBackdrop()
        {
            HideNoteBackdrop();
            if (Camera.main == null) return;

            blurred = ScreenFader.Blur(Camera.main);
            noteBackdrop = new GameObject("NoteBackdrop", typeof(RectTransform), typeof(UnityEngine.UI.RawImage));
            var rect = (RectTransform)noteBackdrop.transform;
            var canvas = (RectTransform)notePanel.GetComponentInParent<Canvas>().rootCanvas.transform;
            rect.SetParent(notePanel.transform.parent, false);
            rect.SetSiblingIndex(notePanel.transform.GetSiblingIndex());
            rect.sizeDelta = canvas.rect.size;
            var image = noteBackdrop.GetComponent<UnityEngine.UI.RawImage>();
            image.texture = blurred;
            image.color = new Color(0.55f, 0.55f, 0.6f);   // darker, so the note stands out
        }

        private void HideNoteBackdrop()
        {
            if (noteBackdrop != null) Destroy(noteBackdrop);
            if (blurred != null) { blurred.Release(); Destroy(blurred); }
        }

        // The night's rule notes (written as Lola Sari's notes), in the current language. Null if the night has none.
        private string FindNote(int nightNo)
        {
            NightSO night = gm.Database.nights.Find(n => n != null && n.nightNo == nightNo);
            if (night == null || night.rules.Count == 0) return null;

            var lines = new System.Collections.Generic.List<string>();
            foreach (NightRule rule in night.rules)
            {
                string text = rule.GetText(UiText.CurrentLanguage);
                if (!string.IsNullOrEmpty(text)) lines.Add(text);
            }
            return lines.Count == 0 ? null : string.Join("\n", lines);
        }

        private void OnNightClosed(NightResultRow night, RunRow run, bool completed)
        {
            if (endlessWon) ShowEndlessWin();
            else if (completed) ShowResults(night, run);
            else ShowGameOver(night);
        }

        private void ShowResults(NightResultRow night, RunRow run)
        {
            NightState s = gm.State;
            var sb = new StringBuilder();
            // After a finished night the run's counter already points at the NEXT night, so this one is one less.
            sb.AppendLine(UiText.Get(K.FlowNightComplete, run.current_night - 1));
            sb.AppendLine();
            sb.AppendLine(UiText.Get(K.FlowEarned, Money.Format(night.earnings_centavos)));
            sb.AppendLine(UiText.Get(K.FlowAccuracy, night.accuracy_pct.ToString("F0")));
            sb.AppendLine(UiText.Get(K.FlowCaught, night.anomalies_caught));
            sb.AppendLine(UiText.Get(K.FlowServedMonsters, night.anomalies_served));
            sb.AppendLine(UiText.Get(K.FlowRefusedHumans, night.humans_refused));
            if (night.humans_refused == 0) sb.AppendLine(UiText.Get(K.FlowCleanNight, SukiRules.CleanNightReputation));
            if (s.SukiCentavos > 0) sb.AppendLine(UiText.Get(K.FlowSukiBonus, Money.Format(s.SukiCentavos)));
            else if (s.SukiCentavos < 0) sb.AppendLine(UiText.Get(K.FlowSukiPenalty, Money.Format(-s.SukiCentavos)));
            sb.AppendLine();
            sb.Append(UiText.Get(K.FlowStatus, s.Lives, s.Reputation, Money.Format(s.CashCentavos)));
            resultsText.text = sb.ToString();

            // Endless Night never reaches "the last night": it stops when the goal is reached.
            bool lastNight = !gm.IsEndless && run.current_night > gm.NightCount;
            nextButtonLabel.text = UiText.Get(lastNight ? K.FlowFinish : K.FlowNextNight);
            resultsPanel.SetActive(true);
        }

        private void ShowGameOver(NightResultRow night)
        {
            // The run's counter is the night that was being played (it only moves on when a night is completed).
            gameOverText.text = UiText.Get(K.FlowGameOver, gm.Run.current_night);
            gameOverPanel.SetActive(true);
        }

        private void ShowEnding()
        {
            EndingSO ending = gm.FinishRun();
            NightState s = gm.State;

            var sb = new StringBuilder();
            sb.AppendLine(UiText.Get(K.FlowTheEnd));
            sb.AppendLine();
            if (ending != null)
            {
                // The ending's name and description are content stored on the EndingSO asset.
                sb.AppendLine(ending.endingName);
                sb.AppendLine(ending.conditionDesc);
                sb.AppendLine();
            }
            sb.AppendLine(UiText.Get(K.FlowStatus, s.Lives, s.Reputation, Money.Format(s.CashCentavos)));
            sb.Append(UiText.Get(K.FlowAccuracy, gm.Service.GetRunAccuracy(gm.Run.run_id).ToString("F0")));
            endingText.text = sb.ToString();
            endingPanel.SetActive(true);
        }

        // ---------------------------------------------------------------- Endless Night

        // Monsters banished in the nights already finished in this run.
        private int BanishedSoFar()
        {
            int total = 0;
            foreach (NightResultRow night in gm.Service.GetNightResults(gm.Run.run_id)) total += night.anomalies_caught;
            return total;
        }

        private void RefreshEndlessText()
        {
            if (endlessText != null)
                endlessText.text = UiText.Get(K.EndlessProgress, endlessBanished, EndlessRules.BanishGoal);
        }

        private void OnVisitFinished(VisitRecord visit)
        {
            if (!gm.IsEndless || endlessWon) return;

            // A banished monster is one that was refused and left (the visit only finishes then).
            if (!visit.WasAnomaly || visit.Decision != Decision.Refused) return;

            endlessBanished++;
            RefreshEndlessText();
            if (EndlessRules.IsGoalReached(endlessBanished)) StartCoroutine(WinEndlessNextFrame());
        }

        // Wait one frame so every other listener (the save) has finished with this visit first.
        private IEnumerator WinEndlessNextFrame()
        {
            yield return null;
            endlessWon = true;
            spawner.StopNight();
            save.FinishNightWithWin();   // saves the night and marks the run won; NightClosed then shows the scene
        }

        private void ShowEndlessWin()
        {
            if (finalScene != null) finalScene.Play(StoryScript.EndlessWinScene, ShowEndlessEnding, null, redden: false);
            else ShowEndlessEnding();
        }

        private void ShowEndlessEnding()
        {
            NightState s = gm.State;
            var sb = new StringBuilder();
            sb.AppendLine(UiText.Get(K.EndlessEnding));
            sb.AppendLine();
            sb.AppendLine(UiText.Get(K.EndlessProgress, endlessBanished, EndlessRules.BanishGoal));
            sb.Append(UiText.Get(K.FlowStatus, s.Lives, s.Reputation, Money.Format(s.CashCentavos)));
            endingText.text = sb.ToString();
            endingPanel.SetActive(true);
        }

        // ---------------------------------------------------------------- buttons

        /// <summary>Results panel button: next night, or (story) the last scene after the final night.</summary>
        public void OnNextPressed()
        {
            if (!gm.IsEndless && gm.Run.current_night > gm.NightCount)
            {
                resultsPanel.SetActive(false);
                if (endingCinematic != null)
                {
                    // After the last night: an ending film, the credits, and back to the menu with Endless Night
                    // unlocked. Only a player with every heart left gets the secret ending.
                    gm.FinishRun();   // saves the run as won first, so quitting during the film still unlocks it
                    endingCinematic.Play(EndlessRules.EarnsSecretEnding(gm.State.Lives));
                }
                // Scene not rebuilt yet: the older version (the mother calls, then the ending screen).
                else if (finalScene != null) finalScene.Play(StoryScript.FinalScene, ShowEnding, reveal: true);
                else ShowEnding();
            }
            // Fade to black, set up the next night in the dark, fade back in.
            else fader.FadeThrough(() => BeginNight(gm.Run.current_night));
        }

        /// <summary>Game Over button: start a brand-new run of the same kind (story or Endless).</summary>
        public void OnRetryPressed()
        {
            Time.timeScale = 1f;
            gm.StartNewRun(gm.IsEndless ? EndlessRules.ModeEndless : EndlessRules.ModeStory);
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        public void OnMenuPressed()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneNames.MainMenu);
        }

        public void OnResumePressed() => SetPaused(false);

        /// <summary>The small on-screen pause button (phones have no Escape key).</summary>
        public void OnPausePressed() => TogglePause();

        // A Settings button on the pause screen, so the sound can be turned down without leaving the night.
        private void AddSettingsToPause()
        {
            Transform text = pausePanel.transform.Find("Text");
            if (text != null) ((RectTransform)text).anchorMin = new Vector2(0.05f, 0.42f);   // make room below the title

            bool fil = Tindahan.Loc.UiText.CurrentLanguage == Tindahan.Loc.UiText.Filipino;
            var go = new GameObject("Settings", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(pausePanel.transform, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(0.355f, 0.23f); rt.anchorMax = new Vector2(0.645f, 0.38f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;

            // Looks like the other pause buttons.
            Button model = pausePanel.GetComponentInChildren<Button>(true);
            var image = go.GetComponent<Image>();
            var modelImage = model.GetComponent<Image>();
            image.sprite = modelImage.sprite; image.type = modelImage.type; image.color = modelImage.color;
            var button = go.GetComponent<Button>();
            button.colors = model.colors;
            TMP_Text label = Instantiate(model.GetComponentInChildren<TMP_Text>(true), go.transform);
            var translator = label.GetComponent<UnityEngine.Localization.Components.LocalizeStringEvent>();
            if (translator != null) translator.enabled = false;
            label.text = fil ? "Mga Setting" : "Settings";
            button.onClick.AddListener(() => SettingsScreen.Open(null, canChangeLanguage: false));
        }

        private void TogglePause()
        {
            // Escape closes the settings page first (it handles the key itself).
            if (OverlayScreen.BlocksInput) return;

            // No pausing on the result screens.
            if (resultsPanel.activeSelf || endingPanel.activeSelf || gameOverPanel.activeSelf) return;
            if (NightGuide.IsOpen) return;
            if (SecretCashbox.IsBusy) return;   // Escape closes the cashbox instead
            if ((notePanel != null && notePanel.activeSelf) || (finalScene != null && finalScene.IsPlaying)
                || (endingCinematic != null && endingCinematic.IsPlaying)) return;

            // Escape closes the bestiary first, and only then the pause screen.
            if (bestiary != null && bestiary.IsOpen) { bestiary.Close(); return; }
            SetPaused(!paused);
        }

        private void SetPaused(bool value)
        {
            paused = value;
            pausePanel.SetActive(value);
            if (!value && bestiary != null) bestiary.Close();
            Time.timeScale = value ? 0f : 1f;   // customers' patience stops too
        }

        private void HideAllPanels()
        {
            resultsPanel.SetActive(false);
            endingPanel.SetActive(false);
            gameOverPanel.SetActive(false);
            if (notePanel != null) notePanel.SetActive(false);
            pausePanel.SetActive(false);
            paused = false;
            Time.timeScale = 1f;
        }
    }
}
