using System.Collections.Generic;
using UnityEngine;

namespace Tindahan.Data
{
    /// <summary>
    /// CUSTOMER_TEMPLATE: a spawnable customer.
    /// creature == null means a human; otherwise a monster disguised as the archetype.
    /// </summary>
    [CreateAssetMenu(menuName = "Tindahan/Customer Template", fileName = "Customer_")]
    public class CustomerTemplateSO : ContentSO
    {
        public ArchetypeSO archetype;
        [Tooltip("Leave EMPTY for a human customer.")]
        public CreatureSO creature;
        public string displayName;
        [Min(1)] public int patienceSec = 30;
        public CategorySO preferredCategory;
        [Tooltip("Humans only: one harmless oddity that no tool confirms.")]
        public TellSO redHerringTell;

        [Tooltip("A child who looks at the player and runs away scared a moment after arriving. No sale, no penalty. Not counted as a customer to serve.")]
        public bool runsAwayScared;

        public List<DialogueLineSO> dialogue = new List<DialogueLineSO>();

        /// <summary>Same rule as the ERD: was_anomaly = creature is set.</summary>
        public bool IsMonster => creature != null;

        /// <summary>First line for a situation, or null if none was written.</summary>
        public DialogueLineSO GetLine(DialogueContext context)
        {
            foreach (DialogueLineSO line in dialogue)
                if (line != null && line.context == context) return line;
            return null;
        }
    }
}
