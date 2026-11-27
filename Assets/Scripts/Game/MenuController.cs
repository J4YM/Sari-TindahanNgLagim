using TMPro;
using Tindahan.Loc;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Tindahan.Game
{
    /// <summary>
    /// The main menu: Continue, New Game, language, Quit.
    /// Continue is only enabled when a run is in progress. New Game asks first if that would
    /// throw a run away. Labels show Filipino and English together.
    /// </summary>
    public class MenuController : MonoBehaviour
    {
        [SerializeField] private Button continueButton;
        [SerializeField] private TMP_Text continueLabel;
        [SerializeField] private TMP_Text languageLabel;
        [SerializeField] private TMP_Text infoText;
        [SerializeField] private GameObject confirmPanel;
        [SerializeField, Tooltip("The options panel: language and the bestiary.")]
        private GameObject optionsPanel;
        [SerializeField, Tooltip("Appears once the story has been finished: the Endless Night teaser (not playable yet).")]
        private GameObject endlessEntry;

        // Which kind of run the confirm panel is about to start (a story run or Endless Night).
        private string pendingMode = EndlessRules.ModeStory;

        private void Start()
        {
            confirmPanel.SetActive(false);
            optionsPanel.SetActive(false);
            Refresh();
        }

        private void Refresh()
        {
            GameManager gm = GameManager.Instance;
            bool hasRun = gm != null && gm.HasActiveRun;

            // With nothing to continue, the button is hidden and the menu shows only New game, Options, Quit.
            continueButton.gameObject.SetActive(hasRun);
            continueButton.interactable = hasRun;

            // After the story is finished, a teaser for Endless Night appears.
            if (endlessEntry != null) endlessEntry.SetActive(gm != null && gm.HasFinishedStory);
            continueLabel.text = hasRun
                ? UiText.Get(K.MenuContinueNight, gm.Run.current_night)
                : UiText.Get(K.MenuContinue);

            if (gm != null)
                languageLabel.text = UiText.Get(K.MenuLanguage,
                    UiText.Get(gm.Language == UiText.English ? K.LangEnglish : K.LangFilipino));

            infoText.text = hasRun
                ? UiText.Get(K.MenuRunInfo, gm.Run.lives, gm.Run.reputation, Tindahan.Data.Money.Format(gm.Run.cash_centavos))
                : "";
        }

        public void OnContinuePressed() => SceneManager.LoadScene(SceneNames.Game);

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

        public void OnOptionsPressed() => optionsPanel.SetActive(true);
        public void OnOptionsBack() => optionsPanel.SetActive(false);

        public void OnConfirmNewGame() => StartNewGame();
        public void OnCancelNewGame() => confirmPanel.SetActive(false);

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

        private void StartNewGame()
        {
            GameManager.Instance.StartNewRun(pendingMode);
            SceneManager.LoadScene(SceneNames.Game);
        }
    }
}
