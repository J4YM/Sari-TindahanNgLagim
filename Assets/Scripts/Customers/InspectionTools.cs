using System;
using System.Collections.Generic;
using Tindahan.Data;
using UnityEngine;

namespace Tindahan.Customers
{
    /// <summary>
    /// The player's six tools: mirror, flashlight, bulb shadow, garlic, salt and money check.
    /// Each use costs something, so the player cannot check everyone with everything:
    ///   - patience (the customer waits while you look),
    ///   - flashlight uses (one battery = 2),
    ///   - garlic / salt uses.
    /// The supplies carry over between nights and are bought in the shop before a night (SupplyShopScreen).
    /// Wire each button to UseMirror, UseFlashlight, ... or call Use(tool).
    /// </summary>
    public class InspectionTools : MonoBehaviour
    {
        [SerializeField] private CustomerSpawner spawner;

        [Header("Patience cost (seconds of the customer's patience)")]
        [SerializeField] private float mirrorCost = 3f;
        [SerializeField] private float flashlightCost = 1f;
        [SerializeField] private float shadowCost = 2f;
        [SerializeField] private float garlicCost = 1f;
        [SerializeField] private float saltCost = 1f;
        [SerializeField] private float moneyCheckCost = 3f;

        private SupplyStock stock;

        /// <summary>The uses left. The GameManager's, so they carry over between nights.</summary>
        public SupplyStock Stock => stock ??= FindStock();

        private SupplyStock FindStock()
        {
            if (Tindahan.Game.GameManager.Instance != null) return Tindahan.Game.GameManager.Instance.Supplies;

            // A test scene without a GameManager: start with what a new run starts with.
            var fresh = new SupplyStock();
            if (spawner != null && spawner.Database != null) SupplyRules.GiveStarting(fresh, spawner.Database.supplies);
            return fresh;
        }

        /// <summary>Raised after every use, with what was revealed.</summary>
        public event Action<InspectionResult> ToolUsed;

        // Button hooks (UnityEvents cannot pass an enum from the Inspector reliably).
        public void UseMirror() => Use(DetectTool.Mirror);
        public void UseFlashlight() => Use(DetectTool.Flashlight);
        public void UseShadow() => Use(DetectTool.Shadow);
        public void UseGarlic() => Use(DetectTool.Garlic);
        public void UseSalt() => Use(DetectTool.Salt);
        public void UseMoneyCheck() => Use(DetectTool.MoneyCheck);

        public bool CanUse(DetectTool tool) => Stock.Has(tool);

        /// <summary>
        /// Uses a tool on the customer at the grille. Returns null if nobody is there to inspect.
        /// Returns a result with WasUsed = false if you ran out of supplies.
        /// </summary>
        public InspectionResult Use(DetectTool tool)
        {
            Customer customer = spawner.Current;
            if (customer == null || customer.State != CustomerState.Waiting || tool == DetectTool.None)
                return null;

            if (!CanUse(tool))
            {
                var empty = new InspectionResult(tool, false, new List<TellSO>());
                ToolUsed?.Invoke(empty);
                return empty;
            }

            Stock.Consume(tool);
            customer.DrainPatience(PatienceCost(tool));

            InspectionResult result = customer.Inspect(tool);
            ToolUsed?.Invoke(result);
            return result;
        }

        private float PatienceCost(DetectTool tool)
        {
            switch (tool)
            {
                case DetectTool.Mirror: return mirrorCost;
                case DetectTool.Flashlight: return flashlightCost;
                case DetectTool.Shadow: return shadowCost;
                case DetectTool.Garlic: return garlicCost;
                case DetectTool.Salt: return saltCost;
                case DetectTool.MoneyCheck: return moneyCheckCost;
                default: return 0f;
            }
        }
    }
}
