using System;
using System.Collections.Generic;
using Tindahan.Data;
using Tindahan.Register;
using UnityEngine;

namespace Tindahan.Customers
{
    /// <summary>
    /// The two decisions: Serve, or refuse ("Wala po"). It applies the outcome rules in NightState:
    ///   serve a monster   -> lose a life and the creature attacks
    ///   serve a human     -> the cash register sale starts; cash changes when it ends
    ///   refuse a human    -> reputation - 1
    ///   refuse a monster  -> correct; the first time unlocks its bestiary entry
    ///   human times out   -> reputation - 1
    /// </summary>
    public class DecisionController : MonoBehaviour
    {
        [SerializeField] private CustomerSpawner spawner;
        [SerializeField] private CashRegister register;
        [SerializeField, Min(1)] private int startingLives = 3;
        [SerializeField] private int startingReputation = 5;

        public NightState State { get; } = new NightState();

        /// <summary>A customer visit is over. SaveService will listen to this.</summary>
        public event Action<VisitRecord> VisitFinished;
        public event Action<CreatureSO> MonsterAttacked;
        public event Action<CreatureSO> BestiaryUnlocked;
        public event Action GameOver;

        // The human currently being served at the register.
        private Customer atRegister;

        private void Awake() => State.Reset(startingLives, startingReputation);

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

        private void OnCustomerArrived(Customer customer) => customer.TimedOut += OnTimedOut;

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
                Finish(c, Decision.Served, null);
                if (State.IsGameOver) EndGame();
                return;
            }

            // A human: hand the order to the cash register.
            c.State = CustomerState.AtRegister;
            atRegister = c;
            register.BeginSale(c.Order, c.Tendered);
        }

        /// <summary>"Wala po" button.</summary>
        public void Refuse()
        {
            Customer c = spawner.Current;
            if (!CanDecide(c)) return;

            if (c.IsMonster)
            {
                if (State.RefusedMonster(c.Template.creature))
                    BestiaryUnlocked?.Invoke(c.Template.creature);
            }
            else
            {
                State.RefusedHuman();
            }
            Finish(c, Decision.Refused, null);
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

        private void OnTimedOut(Customer c)
        {
            if (!c.IsMonster) State.TimedOutHuman();
            Finish(c, Decision.TimedOut, null);
        }

        // ---- helpers ----

        private static bool CanDecide(Customer c) => c != null && c.State == CustomerState.Waiting;

        private void Finish(Customer c, Decision decision, SaleResult sale)
        {
            c.TimedOut -= OnTimedOut;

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
                Sale = sale
            });

            c.Leave();
            spawner.NotifyCustomerGone();
        }

        private void EndGame()
        {
            spawner.StopNight();
            GameOver?.Invoke();
        }
    }
}
