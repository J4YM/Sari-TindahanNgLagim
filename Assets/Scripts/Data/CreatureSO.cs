using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tindahan.Data
{
    /// <summary>CREATURE_TELL junction row, stored inside the creature.</summary>
    [Serializable]
    public class CreatureTell
    {
        public TellSO tell;
        [Tooltip("Primary tells are the strongest clue for this creature.")]
        public bool isPrimary;
    }

    /// <summary>CREATURE: a folklore monster.</summary>
    [CreateAssetMenu(menuName = "Tindahan/Creature", fileName = "Creature_")]
    public class CreatureSO : ContentSO
    {
        public string creatureName;
        public string regionOrigin;
        [TextArea(3, 8)] public string loreSummary;
        [Range(1, 5)] public int threatLevel = 1;
        public CounterTool counterTool;

        public List<CreatureTell> tells = new List<CreatureTell>();

        [Header("Art (optional until assets exist)")]
        public AnimationClip attackAnim;
        public Sprite bestiaryArt;

        /// <summary>True if at least one tell can be confirmed by a tool (fairness rule 1).</summary>
        public bool HasConfirmableTell()
        {
            foreach (CreatureTell ct in tells)
                if (ct.tell != null && ct.tell.detectTool != DetectTool.None) return true;
            return false;
        }
    }
}
