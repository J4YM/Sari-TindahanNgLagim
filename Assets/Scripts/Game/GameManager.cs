using System.Collections.Generic;
using Tindahan.Customers;
using Tindahan.Data;
using Tindahan.Loc;
using Tindahan.Save;
using UnityEngine;

namespace Tindahan.Game
{
    /// <summary>
    /// The one object that lives for the whole session (it survives scene changes). It owns:
    ///   - the save database connection, the player profile and the current run,
    ///   - the lives, reputation and cash for the run (NightState), which carry over between nights,
    ///   - the language setting.
    /// Both the MainMenu and Game scenes contain a GameManager; the second one to load destroys itself.
    /// </summary>
    [DefaultExecutionOrder(-100)] // runs before every other script so they can use Instance in Awake
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [SerializeField] private ContentDatabase database;
        [SerializeField, Tooltip("Write to a throw-away in-memory database instead of save.db (for experiments).")]
        private bool useMemoryDatabase;

        public ContentDatabase Database => database;
        public SaveService Service { get; private set; }
        public PlayerRow Player { get; private set; }

        /// <summary>The run being played, or null if the player has not started one.</summary>
        public RunRow Run { get; private set; }

        /// <summary>Lives, reputation and cash. Shared by every night of the run.</summary>
        public NightState State { get; } = new NightState();

        /// <summary>Flashlight, garlic and salt uses left. Carried over between nights.</summary>
        public SupplyStock Supplies { get; } = new SupplyStock();

        /// <summary>True only while a run is still being played. A won or lost run cannot be continued.</summary>
        public bool HasActiveRun => Run != null && Run.status == "active";

        /// <summary>True while playing Endless Night (banish 50 monsters to become human again).</summary>
        public bool IsEndless => Run != null && EndlessRules.IsEndless(Run.mode);

        /// <summary>True once the player has reached the end of the story (a won run exists).</summary>
        public bool HasFinishedStory => Service.HasFinishedStory(Player.player_id);

        /// <summary>The last night number. A run is won after this night is finished.</summary>
        public int NightCount
        {
            get
            {
                int highest = 0;
                foreach (NightSO n in database.nights) if (n != null && n.nightNo > highest) highest = n.nightNo;
                return highest;
            }
        }

        public string Language => Player.language;

        /// <summary>True when the save and the language started fine. False means StartupError says why.</summary>
        public bool IsReady => Service != null && Player != null;

        /// <summary>If starting up failed (for example the save database could not open), the reason. Shown on the menu.</summary>
        public string StartupError { get; private set; }

        private void Awake()
        {
            // Only the first GameManager survives. Scenes can each contain one so they work on their own.
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            // A failure here (on a phone, say) must not leave the menu silently dead: remember why, show it on the menu.
            try
            {
                // Wait for the Localization system before any text is requested.
                UiText.Initialize();

                Service = new SaveService(useMemoryDatabase ? ":memory:" : SaveService.DefaultPath);
                string platform = Application.platform == RuntimePlatform.Android ? "android" : "pc";
                Player = Service.GetOrCreatePlayer(platform, UiText.Filipino);
                UiText.SetLanguage(Player.language);   // the saved choice decides the language

                Run = Service.LoadLatestRun(Player.player_id);
                LoadStateFromRun();
            }
            catch (System.Exception e)
            {
                StartupError = e.GetType().Name + ": " + e.Message;
                Debug.LogError("GameManager failed to start: " + e);
            }
        }

        private void OnDestroy()
        {
            if (Instance != this) return;
            Service?.Dispose();
            Instance = null;
        }

        // ---------------------------------------------------------------- runs

        /// <summary>Menu "New Game": closes any run in progress and starts a fresh one on Night 1.</summary>
        /// <summary>Starts a fresh run: the story (default) or Endless Night (after the story is finished).</summary>
        public void StartNewRun(string mode = EndlessRules.ModeStory)
        {
            Service.AbandonActiveRuns(Player.player_id);
            Run = Service.StartRun(Player.player_id, mode);

            // A new run gets Lola Sari's starting money and supplies.
            Run.cash_centavos = SupplyRules.StartingCapitalCentavos;
            SupplyRules.GiveStarting(Supplies, database.supplies);
            Service.SavePurchase(Run, SupplyRules.ToSave(Supplies, database.supplies));

            LoadStateFromRun();
        }

        /// <summary>
        /// Menu "Continue": reads the run again, so a night that was left unfinished starts over with the
        /// cash, lives and supplies from before it (the same as closing and reopening the game).
        /// </summary>
        public void ReloadRun()
        {
            Run = Service.LoadLatestRun(Player.player_id);
            LoadStateFromRun();
        }

        /// <summary>Buys a basket in the shop and saves it. False if the cash is short.</summary>
        public bool BuySupplies(IReadOnlyDictionary<SupplySO, int> basket)
        {
            if (!SupplyRules.TryBuy(State, Supplies, basket)) return false;
            Run.cash_centavos = State.CashCentavos;
            Service.SavePurchase(Run, SupplyRules.ToSave(Supplies, database.supplies));
            return true;
        }

        /// <summary>Playing the Game scene directly (without the menu) still needs a run.</summary>
        public void EnsureRun()
        {
            if (!HasActiveRun) StartNewRun();
        }

        // Copies the saved run into NightState, and the player's bestiary into it too.
        private void LoadStateFromRun()
        {
            if (Run == null) { State.Reset(SaveService.StartingLives, SaveService.StartingReputation); return; }

            State.Restore(Run.lives, Run.reputation, Run.cash_centavos);
            SupplyRules.Load(Supplies, database.supplies, guid => Service.GetStock(Run.run_id, guid));

            var unlocked = new System.Collections.Generic.List<CreatureSO>();
            foreach (string guid in Service.GetUnlockedCreatureGuids(Player.player_id))
            {
                CreatureSO creature = database.Get<CreatureSO>(guid);
                if (creature != null) unlocked.Add(creature);
            }
            State.RestoreUnlocked(unlocked);
        }

        /// <summary>
        /// All nights are done. Picks the ending from the lives left and the run's average accuracy,
        /// marks the run as won and saves it. Returns the ending (null if none matches).
        /// </summary>
        public EndingSO FinishRun()
        {
            double accuracy = Service.GetRunAccuracy(Run.run_id);
            EndingSO ending = EndingSelector.Choose(database.endings, State.Lives, accuracy);

            Run.status = "won";
            Run.ending_guid = ending != null ? ending.Guid : null;
            Service.UpdateRun(Run);
            return ending;
        }

        // ---------------------------------------------------------------- settings

        /// <summary>"fil" or "en". Saved with the player profile.</summary>
        public void SetLanguage(string code)
        {
            Player.language = code;
            UiText.SetLanguage(code);              // every localized label updates by itself
            Service.UpdatePlayer(Player);
        }
    }
}
