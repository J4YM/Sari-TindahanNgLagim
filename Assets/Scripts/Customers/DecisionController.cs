using System;
using System.Collections.Generic;
using Tindahan.Data;
using Tindahan.Game;
using Tindahan.Register;
using UnityEngine;

namespace Tindahan.Customers
{
    /// <summary>
    /// The two decisions: Serve, or refuse ("Wala po"). It applies the outcome rules in NightState:
    ///   serve anyone      -> the cash register sale starts. When it ends: a human pays (cash changes);
    ///                        a monster costs a life and attacks after the close-up
    ///   refuse a human    -> reputation - 1
    ///   refuse a monster  -> correct. Nights 1-2 the first refusal unlocks its bestiary entry.
    ///                        Night 3+: naming it right (Kilalanin) unlocks it and pays a bonus;
    ///                        a wrong or skipped name sends it away angry.
    ///   id_required night, creature has a counter: refusing is not enough. It stays until the
    ///                        player uses the counter. If they have none left, it attacks (CounterController).
    ///   human times out   -> reputation - 1
    /// </summary>
    public class DecisionController : MonoBehaviour
    {
        [SerializeField] private CustomerSpawner spawner;
        [SerializeField] private CashRegister register;
        [SerializeField, Tooltip("Optional. Opens when the player refuses on a night where naming is available.")]
        private IdentifyPanel identifyPanel;
        [SerializeField, Min(1)] private int startingLives = 3;
        [SerializeField] private int startingReputation = 5;

        /// <summary>Shared with the GameManager so lives, reputation and cash carry over between nights.</summary>
        public NightState State { get; private set; }

        /// <summary>A customer visit is over. SaveService will listen to this.</summary>
        public event Action<VisitRecord> VisitFinished;
        public event Action<CreatureSO> MonsterAttacked;
        public event Action<CreatureSO> BestiaryUnlocked;
        /// <summary>The player named the creature correctly (creature, bonus centavos).</summary>
        public event Action<CreatureSO, int> Identified;
        public event Action<CreatureSO> CreatureLeftAngry;
        /// <summary>The creature was refused but is still there: it needs its counter.</summary>
        public event Action<CreatureSO> CreatureStays;
        public event Action GameOver;

        // The human currently being served at the register.
        private Customer atRegister;

        /// <summary>True on nights where the player may name the creature (Night 3 onwards).</summary>
        public bool IdentifyAvailable => spawner.Night != null && IdentificationRules.IsAvailable(spawner.Night);

        private void Awake()
        {
            GameManager gm = GameManager.Instance;
            if (gm != null)
            {
                State = gm.State;
            }
            else
            {
                // The scene was opened without a GameManager (a test scene): use a fresh state.
                State = new NightState();
                State.Reset(startingLives, startingReputation);
            }
        }

        private void OnEnable()
        {
            spawner.CustomerArrived += OnCustomerArrived;
            register.SaleCompleted += OnSaleCompleted;
        }

        private void OnDisable()
        {
            spawner.CustomerArrived -= OnCustomerArrived;
            register.SaleCompleted -= OnSaleCompleted;
        }

        private void OnCustomerArrived(Customer customer)
        {
            customer.TimedOut += OnTimedOut;
            customer.Fled += OnFled;
        }

        // ---- button hooks ----

        /// <summary>"Ibenta" button.</summary>
        public void Serve()
        {
            if (Tindahan.Game.Tutorial.Intercept("serve", Serve)) return;   // first time on Night 1: explain first
            Customer c = spawner.Current;
            if (!CanDecide(c)) return;

            // Human or monster, the sale goes through the cash register the same way, so serving a monster
            // gives nothing away. Whether it was a monster is only revealed after the sale (OnSaleCompleted).
            c.State = CustomerState.AtRegister;
            atRegister = c;
            register.BeginSale(c.Order, c.Tendered);
        }

        /// <summary>"Wala po" button. Opens the naming panel when it is available, otherwise refuses at once.</summary>
        public void RequestRefuse()
        {
            if (Tindahan.Game.Tutorial.Intercept("refuse", RequestRefuse)) return;
            Customer c = spawner.Current;
            if (!CanRefuse(c)) return;

            if (identifyPanel != null && IdentifyAvailable) identifyPanel.Open();
            else RefuseWithGuess(null);
        }

        /// <summary>Refuse without naming anyone.</summary>
        public void Refuse() => RefuseWithGuess(null);

        /// <summary>Refuse and record which creature the player named (null = skipped).</summary>
        public void RefuseWithGuess(CreatureSO guess)
        {
            Customer c = spawner.Current;
            if (!CanRefuse(c)) return;

            c.IdentifiedCreature = guess;
            c.IdCorrect = IdentificationRules.Evaluate(c.Template, guess);

            Reveal(c, () => ApplyRefusal(c));
        }

        private void ApplyRefusal(Customer c)
        {
            RefusalOutcome outcome = RefusalRules.Resolve(c.Night, c.Template, c.CounterApplied, c.IdCorrect);
            switch (outcome)
            {
                case RefusalOutcome.HumanRefused:
                    State.RefusedHuman();
                    Finish(c, Decision.Refused, null);
                    break;

                case RefusalOutcome.MonsterStays:
                    c.RefusalPending = true;
                    CreatureStays?.Invoke(c.Template.creature);
                    break;

                default:
                    MonsterLeaves(c, outcome);
                    break;
            }
        }

        /// <summary>CounterController calls this when the right counter was used.</summary>
        public void OnCounterApplied(Customer c)
        {
            // The creature was already refused and was waiting for this: now it can leave.
            if (c.RefusalPending && c.State == CustomerState.Waiting)
            {
                c.RefusalPending = false;
                RefusalOutcome outcome = RefusalRules.Resolve(c.Night, c.Template, true, c.IdCorrect);
                MonsterLeaves(c, outcome);
            }
        }

        // ---- events ----

        private void OnSaleCompleted(SaleResult sale)
        {
            if (atRegister == null) return;
            Customer c = atRegister;
            atRegister = null;

            // The close-up starts once the register screen is closed. Then a human walks away, and a monster
            // walks away and attacks (the jumpscare).
            if (c.IsMonster)
            {
                // A monster's money is cursed: the store keeps none of it. The math is still recorded.
                Reveal(c, () =>
                {
                    State.ServedMonster();
                    MonsterAttacked?.Invoke(c.Template.creature);
                    Finish(c, Decision.Served, sale, true);
                    if (State.IsGameOver) EndGame(c);   // the game-over screen waits for the jumpscare to finish
                    else Tindahan.Game.Tutorial.ShowWhenQuiet("lifelost");   // first time only: explain the lost heart
                }, 0.35f);   // about one in three: no close-up first, straight to the jumpscare
                return;
            }

            State.AddSale(sale);
            Reveal(c, () => Finish(c, Decision.Served, sale));
        }

        // Plays the suspense close-up, then the outcome. While it plays the customer is "Revealing":
        // patience stops and no button can act on them. In edit-mode tests the outcome happens at once.
        // skipZoomChance: the chance (0 to 1) that the slow close-up is skipped and the outcome happens at once.
        private void Reveal(Customer c, Action outcome, float skipZoomChance = 0f)
        {
            if (!Application.isPlaying) { outcome(); return; }

            CustomerState before = c.State;
            c.State = CustomerState.Revealing;
            StartCoroutine(RevealRoutine(c, before, outcome, skipZoomChance));
        }

        private System.Collections.IEnumerator RevealRoutine(Customer c, CustomerState before, Action outcome, float skipZoomChance = 0f)
        {
            var registerUi = FindAnyObjectByType<CashRegisterUI>();
            while (registerUi != null && registerUi.IsOpen) yield return null;

            // Sometimes there is no slow build-up at all: the monster just jumps out (for variety).
            if (skipZoomChance > 0f && UnityEngine.Random.value < skipZoomChance)
            {
                if (c == null) yield break;
                c.State = before;
                outcome();
                yield break;
            }

            yield return SuspenseZoom.Play(c, () =>
            {
                if (c == null) return;   // the night was stopped
                c.State = before;
                outcome();
            });
        }

        // The scared child ran off. No sale, no life lost, no reputation lost.
        private void OnFled(Customer c) => Finish(c, Decision.Fled, null);

        private void OnTimedOut(Customer c)
        {
            // A creature that was refused without its counter attacks when patience runs out.
            if (c.IsMonster && c.RefusalPending)
            {
                CreatureAttacks(c);
                return;
            }

            if (!c.IsMonster) State.TimedOutHuman();
            Finish(c, Decision.TimedOut, null);
        }

        /// <summary>A refused creature that was not driven away attacks: the player loses a life.</summary>
        public void CreatureAttacks(Customer c)
        {
            if (c == null || !c.RefusalPending) return;
            c.RefusalPending = false;
            State.MonsterAttack();
            MonsterAttacked?.Invoke(c.Template.creature);
            Finish(c, Decision.TimedOut, null, true);
            if (State.IsGameOver) EndGame(c);
        }

        // ---- helpers ----

        // A scared child cannot be served or refused: it runs off by itself.
        private static bool CanDecide(Customer c) => c != null && c.State == CustomerState.Waiting;

        // A creature that is already refused and waiting for its counter cannot be refused again.
        private static bool CanRefuse(Customer c) => CanDecide(c) && !c.RefusalPending;

        // A monster leaves after a correct refusal (and its counter, where one is needed).
        private void MonsterLeaves(Customer c, RefusalOutcome outcome)
        {
            CreatureSO creature = c.Template.creature;

            // Rule 8: on nights 1-2 the first refusal unlocks the entry; later only a correct name does.
            bool unlocks = c.Night.nightNo <= IdentificationRules.AutoUnlockUntilNight || c.IdCorrect == true;
            if (unlocks)
            {
                if (State.RefusedMonster(creature)) BestiaryUnlocked?.Invoke(creature);
            }
            else
            {
                State.RefusedMonsterNoUnlock();
            }

            if (c.IdCorrect == true)
            {
                State.AwardIdentification(IdentificationRules.BonusCentavos, IdentificationRules.BonusReputation);
                Identified?.Invoke(creature, IdentificationRules.BonusCentavos);
            }
            else if (outcome == RefusalOutcome.MonsterLeftAngry)
            {
                State.MarkAngry(creature);
                CreatureLeftAngry?.Invoke(creature);
            }

            Finish(c, Decision.Refused, null);
        }

        private void Finish(Customer c, Decision decision, SaleResult sale, bool lostLife = false)
        {
            c.TimedOut -= OnTimedOut;
            c.Fled -= OnFled;

            var toolNames = new List<string>();
            foreach (DetectTool t in c.ToolsUsed) toolNames.Add(t.ToString());

            VisitFinished?.Invoke(new VisitRecord
            {
                Template = c.Template,
                ArrivedAtSec = c.ArrivedAtSec,
                Decision = decision,
                WasAnomaly = c.IsMonster,
                ToolsUsed = string.Join(",", toolNames),
                HintsUsed = c.HintsUsed,
                Sale = sale,
                IdentifiedCreature = c.IdentifiedCreature,
                IdCorrect = c.IdCorrect
            });

            if (decision == Decision.Fled) c.RunAway(); else c.Leave(lostLife);
            spawner.NotifyCustomerGone();
        }

        // Ends the run. If a monster is still doing its jumpscare, wait until that and the screen shake are over,
        // so the "game over" screen never covers the scare.
        private void EndGame(Customer scaring = null)
        {
            if (!Application.isPlaying || scaring == null) { FinishEndGame(); return; }
            StartCoroutine(EndGameAfterScare(scaring));
        }

        private System.Collections.IEnumerator EndGameAfterScare(Customer scaring)
        {
            while (scaring != null) yield return null;            // the monster is destroyed when its jumpscare ends
            while (ScareEffects.IsPlaying) yield return null;     // and the red flash and shaking
            yield return new WaitForSeconds(0.7f);                // a breath before the screen
            FinishEndGame();
        }

        private void FinishEndGame()
        {
            spawner.StopNight();
            GameOver?.Invoke();
        }
    }
}
