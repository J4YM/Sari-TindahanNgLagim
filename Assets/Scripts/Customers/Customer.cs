using System;
using System.Collections.Generic;
using Tindahan.Data;
using Tindahan.Register;
using UnityEngine;

namespace Tindahan.Customers
{
    public enum CustomerState { Waiting, AtRegister, Finished }

    /// <summary>
    /// A customer standing at the grille: who they are, what they want, how they pay, their patience,
    /// and the tell components that make them a monster (if they are one).
    /// Created by CustomerFactory.
    /// </summary>
    public class Customer : MonoBehaviour
    {
        public CustomerTemplateSO Template { get; private set; }
        public NightSO Night { get; private set; }
        public Order Order { get; private set; }
        public MoneyTray Tendered { get; private set; }

        public CustomerState State { get; set; } = CustomerState.Waiting;
        public float PatienceMax { get; private set; }
        public float PatienceLeft { get; private set; }

        /// <summary>Seconds since the night started when this customer arrived.</summary>
        public float ArrivedAtSec { get; set; }
        public int HintsUsed { get; set; }

        /// <summary>The mirror camera reads this. MirrorTell sets it to false.</summary>
        public bool ReflectionVisible { get; set; } = true;

        public bool IsMonster => Template.IsMonster;

        /// <summary>Tools the player used on this customer (CUSTOMER_VISIT.tools_used).</summary>
        public IReadOnlyCollection<DetectTool> ToolsUsed => toolsUsed;

        public event Action<Customer> TimedOut;

        private readonly List<ITellEffect> tells = new List<ITellEffect>();
        private readonly HashSet<DetectTool> toolsUsed = new HashSet<DetectTool>();

        public void Init(CustomerTemplateSO template, NightSO night, Order order, MoneyTray tendered)
        {
            Template = template;
            Night = night;
            Order = order;
            Tendered = tendered;
            PatienceMax = PatienceLeft = template.patienceSec;
        }

        public void AddTell(ITellEffect effect) => tells.Add(effect);

        private void Update()
        {
            // Patience only runs down while the customer is waiting at the grille, not while being served.
            if (State != CustomerState.Waiting) return;

            PatienceLeft -= Time.deltaTime;
            if (PatienceLeft <= 0f)
            {
                PatienceLeft = 0f;
                State = CustomerState.Finished;
                TimedOut?.Invoke(this);
            }
        }

        /// <summary>Using a tool takes time, so it costs patience.</summary>
        public void DrainPatience(float seconds) =>
            PatienceLeft = Mathf.Max(0f, PatienceLeft - seconds);

        /// <summary>The player used a tool. Each tell decides for itself if it was revealed.</summary>
        public InspectionResult Inspect(DetectTool tool)
        {
            toolsUsed.Add(tool);
            var revealed = new List<TellSO>();
            foreach (ITellEffect tell in tells)
                if (tell.OnInspected(tool)) revealed.Add(tell.Tell);
            return new InspectionResult(tool, true, revealed);
        }

        public void Leave()
        {
            State = CustomerState.Finished;
            Destroy(gameObject);
        }
    }
}
