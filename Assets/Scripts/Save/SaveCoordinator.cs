using System;
using Tindahan.Customers;
using Tindahan.Data;
using Tindahan.Game;
using UnityEngine;

namespace Tindahan.Save
{
    /// <summary>
    /// Connects a running night to the save database:
    ///   night starts   -> a night_result row is opened
    ///   visit finishes -> the visit, sale, items, coins and skill stats are saved (one transaction)
    ///   creature unlocked -> bestiary_unlock row (and times_caught for later catches)
    ///   night ends / game over -> night totals and the run's cash, lives and reputation are saved
    /// It uses the GameManager's connection, player and run. It only listens to events; the game
    /// rules stay in DecisionController.
    /// </summary>
    public class SaveCoordinator : MonoBehaviour
    {
        [SerializeField] private CustomerSpawner spawner;
        [SerializeField] private DecisionController decisions;

        public SaveService Service { get; private set; }
        public PlayerRow Player { get; private set; }
        public RunRow Run { get; private set; }

        /// <summary>
        /// The night is saved and over. Arguments: the night's result row, the run row, and
        /// completed (false = the player lost all lives).
        /// </summary>
        public event Action<NightResultRow, RunRow, bool> NightClosed;

        private NightResultRow result;
        private bool ownsService;

        // Numbers at the start of the night, so the night's totals are the difference.
        private int cashAtStart, caughtAtStart, servedAtStart, refusedAtStart;
        private int salesTotal, salesCorrect;

        // Remembers a creature unlocked in this very visit, so that catch is not counted twice.
        private string justUnlockedGuid;

        private void Awake()
        {
            GameManager gm = GameManager.Instance;
            if (gm != null)
            {
                gm.EnsureRun();
                Service = gm.Service;
                Player = gm.Player;
                Run = gm.Run;
            }
            else
            {
                // The scene was opened without a GameManager: use a throw-away in-memory database.
                Service = new SaveService(":memory:");
                ownsService = true;
                Player = Service.GetOrCreatePlayer("pc", "fil");
                Run = Service.StartRun(Player.player_id);
            }
        }

        private void OnEnable()
        {
            spawner.NightStarted += OnNightStarted;
            spawner.NightFinished += OnNightFinished;
            decisions.VisitFinished += OnVisitFinished;
            decisions.BestiaryUnlocked += OnBestiaryUnlocked;
            decisions.GameOver += OnGameOver;
        }

        private void OnDisable()
        {
            spawner.NightStarted -= OnNightStarted;
            spawner.NightFinished -= OnNightFinished;
            decisions.VisitFinished -= OnVisitFinished;
            decisions.BestiaryUnlocked -= OnBestiaryUnlocked;
            decisions.GameOver -= OnGameOver;
        }

        private void OnDestroy()
        {
            if (ownsService) Service?.Dispose();
        }

        private void OnNightStarted()
        {
            NightState s = decisions.State;
            cashAtStart = s.CashCentavos;
            caughtAtStart = s.AnomaliesCaught;
            servedAtStart = s.AnomaliesServed;
            refusedAtStart = s.HumansRefused;
            salesTotal = salesCorrect = 0;
            s.Restock.Reset();   // every night allows the mid-night purchases again

            // The story numbers its nights by their assets. Endless Night repeats one night, so the run counts them itself.
            if (!IsEndless) Run.current_night = spawner.Night.nightNo;
            result = Service.StartNight(Run.run_id, spawner.Night.Guid);
        }

        private void OnVisitFinished(VisitRecord record)
        {
            if (result == null) return;

            VisitRows rows = SaveMapper.Map(record, result.result_id);
            Service.SaveVisit(rows.Visit, rows.Sale, rows.Items, rows.Pieces, rows.Skills);

            if (record.Sale != null)
            {
                salesTotal++;
                if (record.Sale.TotalCorrect && record.Sale.ChangeCorrect) salesCorrect++;
            }

            // A refused monster that was already in the bestiary counts as another catch.
            if (record.WasAnomaly && record.Decision == Decision.Refused)
            {
                string guid = record.Template.creature.Guid;
                if (justUnlockedGuid == guid) justUnlockedGuid = null;   // first catch was counted by the unlock
                else Service.CountCatch(Player.player_id, guid);
            }
        }

        private void OnBestiaryUnlocked(CreatureSO creature)
        {
            Service.UnlockBestiary(Player.player_id, creature.Guid);
            justUnlockedGuid = creature.Guid;
        }

        private bool IsEndless => GameManager.Instance != null && GameManager.Instance.IsEndless;

        private void OnNightFinished() => CloseNight(completed: true, runStatus: "active");

        /// <summary>Endless Night: the goal was reached in the middle of a night. Saves the night and marks the run won.</summary>
        public void FinishNightWithWin() => CloseNight(completed: true, runStatus: "won");
        private void OnGameOver() => CloseNight(completed: false, runStatus: "lost");

        // Writes the night's totals once. Whichever of "night finished" or "game over" comes first wins.
        private void CloseNight(bool completed, string runStatus)
        {
            if (result == null) return;
            NightState s = decisions.State;

            // What the store took in: supplies bought during the night are not counted against it.
            result.earnings_centavos = s.CashCentavos - cashAtStart + s.Restock.SpentCentavos;
            // Math accuracy: sales where both the total and the change were right.
            result.accuracy_pct = salesTotal == 0 ? 100.0 : 100.0 * salesCorrect / salesTotal;
            result.anomalies_caught = s.AnomaliesCaught - caughtAtStart;
            result.anomalies_served = s.AnomaliesServed - servedAtStart;
            result.humans_refused = s.HumansRefused - refusedAtStart;
            result.completed = completed;

            // After a finished night, reputation turns into money (not counted in the night's sales above).
            if (completed) s.ApplySuki(result.humans_refused);

            Run.cash_centavos = s.CashCentavos;
            Run.lives = s.Lives;
            Run.reputation = s.Reputation;
            Run.status = runStatus;
            if (completed && runStatus == "active")
            {
                // The next night to play. Both modes give one life back for each night survived (up to 3),
                // except after the story's last night: the hearts left then decide which ending plays.
                Run.current_night = IsEndless ? Run.current_night + 1 : spawner.Night.nightNo + 1;
                bool storyOver = !IsEndless && GameManager.Instance != null && Run.current_night > GameManager.Instance.NightCount;
                if (!storyOver) s.SetLives(EndlessRules.LivesAfterNight(s.Lives));
                Run.lives = s.Lives;
            }

            GameManager gm = GameManager.Instance;   // null in a test scene: no supplies to save
            Service.EndNight(result, Run, gm != null ? SupplyRules.ToSave(gm.Supplies, gm.Database.supplies) : null);

            NightResultRow closed = result;
            result = null;
            NightClosed?.Invoke(closed, Run, completed);
        }
    }
}
