using System;
using System.Collections;
using Tindahan.Data;
using Tindahan.Loc;
using UnityEngine;

namespace Tindahan.Customers
{
    /// <summary>
    /// Nights 4-5: some creatures only leave once the player uses their counter
    /// (salt for Manananggal, garlic for Mangkukulam, an inside-out shirt for Tikbalang).
    /// Salt and garlic are the same items as the detection tools, so using them through
    /// InspectionTools also counts here. The shirt has its own button.
    /// If the player refuses such a creature but has no salt / garlic left, it attacks after a short wait.
    /// </summary>
    public class CounterController : MonoBehaviour
    {
        [SerializeField] private CustomerSpawner spawner;
        [SerializeField] private InspectionTools tools;
        [SerializeField] private DecisionController decisions;
        [SerializeField, Tooltip("Seconds of patience it takes to turn your shirt inside out.")]
        private float shirtCost = 2f;
        [SerializeField, Tooltip("Seconds before the warning that you have nothing left to drive it away.")]
        private float warningDelay = 2f;
        [SerializeField, Tooltip("Seconds between that warning and the attack.")]
        private float attackDelay = 3f;
        [SerializeField, Tooltip("Seconds to buy more before the attack, when buying is still possible.")]
        private float buyDelay = 8f;

        /// <summary>The right counter was used on a creature.</summary>
        public event Action<CreatureSO> CounterApplied;

        private void OnEnable()
        {
            tools.ToolUsed += OnToolUsed;
            decisions.CreatureStays += OnCreatureStays;
        }

        private void OnDisable()
        {
            tools.ToolUsed -= OnToolUsed;
            decisions.CreatureStays -= OnCreatureStays;
        }

        // It was refused and is waiting for its counter. Without that item the player could never finish
        // the visit (customers have no time limit), so the creature ends it by attacking.
        private void OnCreatureStays(CreatureSO creature)
        {
            if (HasSupplyFor(creature.counterTool)) return;
            StartCoroutine(AttackWhenHelpless(spawner.Current));
        }

        // The inside-out shirt never runs out; salt and garlic do.
        private bool HasSupplyFor(CounterTool tool)
        {
            if (tool == CounterTool.Salt) return tools.CanUse(DetectTool.Salt);
            if (tool == CounterTool.Garlic) return tools.CanUse(DetectTool.Garlic);
            return true;
        }

        // True if the item has run out but the player can still buy more tonight, and can pay for it.
        private bool CanStillBuy(CounterTool tool)
        {
            Tindahan.Game.GameManager gm = Tindahan.Game.GameManager.Instance;
            if (gm == null) return false;

            DetectTool item = tool == CounterTool.Salt ? DetectTool.Salt : DetectTool.Garlic;
            SupplySO supply = gm.Database.supplies.Find(s => s != null && s.tool == item);
            return supply != null && gm.State.CashCentavos >= supply.priceCentavos
                   && gm.State.Restock.CanOffer(gm.Supplies, item);
        }

        private IEnumerator AttackWhenHelpless(Customer c)
        {
            // A short wait first, so the "it will not leave" message can be read.
            yield return new WaitForSeconds(warningDelay);
            if (!IsStillWaiting(c)) yield break;

            CounterTool counter = c.Template.creature.counterTool;
            bool canBuy = CanStillBuy(counter);
            if (canBuy)
                Tindahan.Game.Narrator.Say(UiText.Get(K.RestockHurry,
                    UiText.Get(counter == CounterTool.Salt ? K.CounterSalt : K.CounterGarlic)));
            else
                Tindahan.Game.Narrator.Say(UiText.CurrentLanguage == UiText.Filipino
                    ? "Wala ka nang panlaban..."
                    : "You have nothing left to drive it away...");

            // Longer if there is something to buy. (The wait stops while the "buy more?" box is open.)
            yield return new WaitForSeconds(canBuy ? buyDelay : attackDelay);
            if (IsStillWaiting(c) && !HasSupplyFor(counter)) decisions.CreatureAttacks(c);
        }

        // False if the visit ended some other way (for example the player served it) or the night stopped.
        private bool IsStillWaiting(Customer c) =>
            c != null && c == spawner.Current && c.State == CustomerState.Waiting && c.RefusalPending;

        private void OnToolUsed(InspectionResult result)
        {
            if (!result.WasUsed) return;
            if (result.Tool == DetectTool.Salt) TryApply(CounterTool.Salt);
            else if (result.Tool == DetectTool.Garlic) TryApply(CounterTool.Garlic);
        }

        /// <summary>"Baliktad na damit" button.</summary>
        public void UseInsideOutShirt()
        {
            if (Tindahan.Game.Tutorial.Intercept("shirt", UseInsideOutShirt)) return;
            Customer c = spawner.Current;
            if (c == null || c.State != CustomerState.Waiting) return;

            c.DrainPatience(shirtCost);   // it takes a moment
            TryApply(CounterTool.InsideOutShirt);
        }

        /// <summary>Returns true if this was the right counter for the customer at the grille.</summary>
        public bool TryApply(CounterTool tool)
        {
            Customer c = spawner.Current;
            if (c == null || c.State != CustomerState.Waiting || !c.IsMonster) return false;

            CreatureSO creature = c.Template.creature;
            if (tool == CounterTool.None || creature.counterTool != tool) return false;

            c.CounterApplied = true;
            CounterApplied?.Invoke(creature);
            decisions.OnCounterApplied(c);
            return true;
        }
    }
}
