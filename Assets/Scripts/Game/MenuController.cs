using TMPro;
using Tindahan.Loc;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Tindahan.Game
{
    /// <summary>
    /// The main menu: Continue, New Game, How to Play, Journal, Settings, Credits, Quit.
    /// Continue is only enabled when a run is in progress. New Game asks first if that would
    /// throw a run away. On launch the studio intro and then the jumpscare warning show first; the
    /// warning shows again before a new game.
    /// </summary>
    public class MenuController : MonoBehaviour
    {
        [SerializeField] private Button continueButton;
        [SerializeField] private TMP_Text continueLabel;
        [SerializeField] private TMP_Text infoText;
        [SerializeField] private GameObject confirmPanel;
        [SerializeField, Tooltip("The old options panel. Only its Journal button is still used.")]
        private GameObject optionsPanel;
        [SerializeField, Tooltip("Appears once the story has been finished: the Endless Night teaser (not playable yet).")]
        private GameObject endlessEntry;

        // Which kind of run the confirm panel is about to start (a story run or Endless Night).
        private string pendingMode = EndlessRules.ModeStory;

        // The buttons added in code; their words are set by Refresh.
        private TMP_Text howToLabel, settingsLabel, creditsLabel;

        private void Start()
        {
            confirmPanel.SetActive(false);
            optionsPanel.SetActive(false);
            ArrangeButtons();
            Refresh();
            IntroScreen.PlayOnce(WarningScreen.ShowOnce);
        }

        // Adds How to Play and Credits, turns Options into Settings, and brings the Journal onto the main
        // list. Done in code so the menu scene does not need to be rebuilt.
        private void ArrangeButtons()
        {
            Transform list = continueButton.transform.parent;
            Button options = Find(list, "Button_Options");
            Button quit = Find(list, "Button_Quit");
            if (options == null || quit == null) return;

            Button howTo = CopyOf(options, "Button_HowToPlay", () => ReadingScreen.ShowHowToPlay(howToLabel.font));
            Button credits = CopyOf(options, "Button_Credits", () => ReadingScreen.ShowCredits(creditsLabel.font));
            howToLabel = howTo.GetComponentInChildren<TMP_Text>();
            creditsLabel = credits.GetComponentInChildren<TMP_Text>();
            settingsLabel = options.GetComponentInChildren<TMP_Text>();
            // The scene translates this label as "Options"; Refresh writes "Settings" instead.
            var translator = settingsLabel.GetComponentInParent<UnityEngine.Localization.Components.LocalizeStringEvent>();
            if (translator != null) translator.enabled = false;

            Transform journal = optionsPanel.transform.Find("OptionButtons/Button_Bestiary");
            if (journal != null) journal.SetParent(list, false);

            // Order from the top.
            howTo.transform.SetSiblingIndex(options.transform.GetSiblingIndex());
            if (journal != null) journal.SetSiblingIndex(options.transform.GetSiblingIndex());
            credits.transform.SetSiblingIndex(quit.transform.GetSiblingIndex());

            // More entries need a taller list and text that shrinks to fit.
            var rect = (RectTransform)list;
            rect.anchorMin = new Vector2(rect.anchorMin.x, 0.03f);
            rect.anchorMax = new Vector2(rect.anchorMax.x, 0.53f);
            list.GetComponent<VerticalLayoutGroup>().spacing = 0f;
            foreach (TMP_Text label in list.GetComponentsInChildren<TMP_Text>(true))
            {
                label.enableAutoSizing = true;
                label.fontSizeMin = 24f;
                label.fontSizeMax = 70f;
                label.textWrappingMode = TextWrappingModes.NoWrap;
            }
        }

        private static Button Find(Transform parent, string name)
        {
            Transform child = parent.Find(name);
            return child != null ? child.GetComponent<Button>() : null;
        }

        // A new menu entry that looks like the given one.
        private static Button CopyOf(Button template, string name, UnityEngine.Events.UnityAction action)
        {
            Button copy = Instantiate(template, template.transform.parent);
            copy.name = name;
            copy.onClick = new Button.ButtonClickedEvent();   // drops the copied "open Options" action
            copy.onClick.AddListener(action);
            var translator = copy.GetComponentInChildren<UnityEngine.Localization.Components.LocalizeStringEvent>();
            if (translator != null) translator.enabled = false;
            return copy;
        }

        private void Refresh()
        {
            GameManager gm = GameManager.Instance;
            // Starting up failed: say why on the screen, so a build on a phone can be diagnosed without a computer.
            if (gm != null && !gm.IsReady)
            {
                continueButton.gameObject.SetActive(false);
                infoText.text = "Startup error: " + gm.StartupError;
                infoText.rectTransform.anchorMin = new Vector2(0.03f, 0.02f);   // a bigger box so a long message fits
                infoText.rectTransform.anchorMax = new Vector2(0.97f, 0.22f);
                infoText.textWrappingMode = TextWrappingModes.Normal;
                infoText.enableAutoSizing = true;
                infoText.fontSizeMin = 12; infoText.fontSizeMax = 30;
                infoText.color = new Color(1f, 0.5f, 0.45f);
                return;
            }

            bool hasRun = gm != null && gm.HasActiveRun;

            // With nothing to continue, the button is hidden and the menu shows only New game, Options, Quit.
            continueButton.gameObject.SetActive(hasRun);
            continueButton.interactable = hasRun;

            // After the story is finished, a teaser for Endless Night appears.
            if (endlessEntry != null) endlessEntry.SetActive(gm != null && gm.HasFinishedStory);
            continueLabel.text = hasRun
                ? UiText.Get(K.MenuContinueNight, gm.Run.current_night)
                : UiText.Get(K.MenuContinue);

            bool fil = UiText.CurrentLanguage == UiText.Filipino;
            if (howToLabel != null) howToLabel.text = fil ? "Paano Maglaro" : "How to Play";
            if (settingsLabel != null) settingsLabel.text = fil ? "Mga Setting" : "Settings";
            if (creditsLabel != null) creditsLabel.text = fil ? "Mga Kredito" : "Credits";

            infoText.text = hasRun
                ? UiText.Get(K.MenuRunInfo, gm.Run.lives, gm.Run.reputation, Tindahan.Data.Money.Format(gm.Run.cash_centavos))
                : "";
        }

        public void OnContinuePressed()
        {
            GameManager.Instance.ReloadRun();
            SceneManager.LoadScene(SceneNames.Game);
        }

        public void OnNewGamePressed()
        {
            // Starting over would discard the run in progress, so ask first.
            pendingMode = EndlessRules.ModeStory;
            if (GameManager.Instance.HasActiveRun) confirmPanel.SetActive(true);
            else StartNewGame();
        }

        /// <summary>Endless Night (after the story): banish 50 monsters to become human again.</summary>
        public void OnEndlessPressed()
        {
            pendingMode = EndlessRules.ModeEndless;
            if (GameManager.Instance.HasActiveRun) confirmPanel.SetActive(true);
            else StartNewGame();
        }

        public void OnOptionsPressed() =>
            SettingsScreen.Open(settingsLabel != null ? settingsLabel.font : null, canChangeLanguage: true, onClosed: Refresh);
        public void OnOptionsBack() => optionsPanel.SetActive(false);

        public void OnConfirmNewGame() => StartNewGame();
        public void OnCancelNewGame() => confirmPanel.SetActive(false);

        // Still wired to the hidden button of the old options panel; Settings has its own language button.
        public void OnLanguagePressed()
        {
            GameManager gm = GameManager.Instance;
            gm.SetLanguage(gm.Language == UiText.English ? UiText.Filipino : UiText.English);
            Refresh();
        }

        public void OnQuitPressed()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // The warning is shown again before every new game; the run starts when the player continues.
        private void StartNewGame()
        {
            confirmPanel.SetActive(false);
            WarningScreen.Show(BeginNewRun);
        }

        private void BeginNewRun()
        {
            Tutorial.ResetAll();              // the how-to popups show again
            GameSounds.ResetOneTimeScare();   // a brand-new run gets its one surprise again
            GameManager.Instance.StartNewRun(pendingMode);
            SceneManager.LoadScene(SceneNames.Game);
        }
    }
}
