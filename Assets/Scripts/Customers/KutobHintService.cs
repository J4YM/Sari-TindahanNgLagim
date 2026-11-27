using System;
using Tindahan.Data;
using UnityEngine;

namespace Tindahan.Customers
{
    /// <summary>
    /// "Kutob" hints: 2-3 per night (NightSO.hintsAllowed). A hint names a tool to try
    /// ("May kakaiba sa anino niya...") but never says "monster". See KutobHints for how it is chosen.
    /// </summary>
    public class KutobHintService : MonoBehaviour
    {
        [SerializeField] private CustomerSpawner spawner;
        [SerializeField, Tooltip("Easy mode also reveals the tell for free after the hint.")]
        private bool easyMode;

        public int Remaining { get; private set; }

        /// <summary>A hint was given: its words, and the tool it points at.</summary>
        public event Action<string, DetectTool> HintGiven;
        /// <summary>The player tried to use a hint but none were left.</summary>
        public event Action OutOfHints;

        private NightSO hintNight;
        private System.Random rng = new System.Random();

        private void OnEnable() => spawner.NightStarted += RefillForNight;
        private void OnDisable() => spawner.NightStarted -= RefillForNight;

        private void RefillForNight()
        {
            hintNight = spawner.Night;
            Remaining = hintNight != null ? hintNight.hintsAllowed : 0;
        }

        /// <summary>"Kutob" button.</summary>
        public void UseHint()
        {
            Customer c = spawner.Current;
            if (c == null || c.State != CustomerState.Waiting) return;

            // The spawner may have started before this component was enabled.
            if (hintNight != spawner.Night) RefillForNight();

            if (Remaining <= 0)
            {
                OutOfHints?.Invoke();
                return;
            }

            var taught = NightPlanner.TaughtTells(spawner.Database, spawner.Night.nightNo);
            DetectTool tool = KutobHints.Pick(c, taught, rng);

            Remaining--;
            c.HintsUsed++;
            HintGiven?.Invoke(KutobHints.Text(tool), tool);

            // Easy mode: also show the tell for free (the hint is no longer a secret).
            if (easyMode && tool != DetectTool.None) c.Inspect(tool);
        }
    }
}
