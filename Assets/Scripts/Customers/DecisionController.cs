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
    ///   serve a monster   -> lose a life and the creature attacks
    ///   serve a human     -> the cash register sale starts; cash changes when it ends
    ///   refuse a human    -> reputation - 1
    ///   refuse a monster  -> correct. Nights 1-2 the first refusal unlocks its bestiary entry.
    ///                        Night 3+: naming it right (Kilalanin) unlocks it and pays a bonus;
    ///                        a wrong or skipped name sends it away angry.
    ///   id_required night, creature has a counter: refusing is not enough. It stays until the
    ///                        player uses the counter, and attacks if patience runs out first.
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
            Customer c = spawner.Current;
            if (!CanDecide(c)) return;

            if (c.IsMonster)
            {
                // Selling to a monster: it attacks right away, so there is no sale to make.
                State.ServedMonster();
                MonsterAttacked?.Invoke(c.Template.creature);
                Finish(c, Decision.Served, null, true);
                if (State.IsGameOver) EndGame();
                return;
            }

            // A human: hand the order to the cash register.
            c.State = CustomerState.AtRegister;
            atRegister = c;
            register.BeginSale(c.Order, c.Tendered);
        }

        /// <summary>"Wala po" button. Opens the naming panel when it is available, otherwise refuses at once.</summary>
        public void RequestRefuse()
        {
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

            State.AddSale(sale);
            Finish(c, Decision.Served, sale);
        }

        // The scared child ran off. No sale, no life lost, no reputation lost.
        private void OnFled(Customer c) => Finish(c, Decision.Fled, null);

        private void OnTimedOut(Customer c)
        {
            // A creature that was refused without its counter attacks when patience runs out.
            if (c.IsMonster && c.RefusalPending)
            {
                State.MonsterAttack();
                MonsterAttacked?.Invoke(c.Template.creature);
                Finish(c, Decision.TimedOut, null, true);
                if (State.IsGameOver) EndGame();
                return;
            }

            if (!c.IsMonster) State.TimedOutHuman();
            Finish(c, Decision.TimedOut, null);
        }

        // ---- helpers ----

        // A scared child cannot be served or refused: it runs off by itself.
        private static bool CanDecide(Customer c) => c != null && c.State == CustomerState.Waiting && !c.IsScared;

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

        private void EndGame()
        {
            spawner.StopNight();
            GameOver?.Invoke();
        }
    }
}
