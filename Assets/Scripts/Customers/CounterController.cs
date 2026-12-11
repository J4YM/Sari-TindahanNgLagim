using System;
using Tindahan.Data;
using UnityEngine;

namespace Tindahan.Customers
{
    /// <summary>
    /// Nights 4-5: some creatures only leave once the player uses their counter
    /// (salt for Manananggal, garlic for Mangkukulam, an inside-out shirt for Tikbalang).
    /// Salt and garlic are the same items as the detection tools, so using them through
    /// InspectionTools also counts here. The shirt has its own button.
    /// </summary>
    public class CounterController : MonoBehaviour
    {
        [SerializeField] private CustomerSpawner spawner;
        [SerializeField] private InspectionTools tools;
        [SerializeField] private DecisionController decisions;
        [SerializeField, Tooltip("Seconds of patience it takes to turn your shirt inside out.")]
        private float shirtCost = 2f;

        /// <summary>The right counter was used on a creature.</summary>
        public event Action<CreatureSO> CounterApplied;

        private void OnEnable() => tools.ToolUsed += OnToolUsed;
        private void OnDisable() => tools.ToolUsed -= OnToolUsed;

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
