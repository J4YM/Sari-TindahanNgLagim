using System.Collections.Generic;
using Tindahan.Data;

namespace Tindahan.Customers
{
    /// <summary>
    /// The fairness rules from the plan, as plain functions so they can be unit tested:
    ///   1. A monster always has at least one tell that a tool can confirm.
    ///   2. A human has at most one red herring, and no tool confirms it.
    ///   3. A monster's confirmable tell must already have been taught (rule note or bestiary).
    /// </summary>
    public static class FairnessRules
    {
        /// <summary>Rules 1 and 3 for a monster.</summary>
        public static bool IsMonsterFair(CreatureSO creature, ICollection<TellSO> taught, out string reason)
        {
            if (creature == null) { reason = "No creature."; return false; }

            if (!creature.HasConfirmableTell())
            {
                reason = creature.creatureName + " has no tell that a tool can confirm (rule 1).";
                return false;
            }

            foreach (CreatureTell ct in creature.tells)
            {
                bool confirmable = ct.tell != null && ct.tell.detectTool != DetectTool.None;
                if (confirmable && taught != null && taught.Contains(ct.tell))
                {
                    reason = "";
                    return true;
                }
            }

            reason = creature.creatureName + " has no confirmable tell the player has been taught yet (rule 3).";
            return false;
        }

        /// <summary>Rule 2 for a human. The template only has one red herring slot, so "at most one" is built in.</summary>
        public static bool IsHumanFair(CustomerTemplateSO template, out string reason)
        {
            if (template.redHerringTell != null && template.redHerringTell.detectTool != DetectTool.None)
            {
                reason = template.name + ": a red herring must not be confirmable by any tool (rule 2).";
                return false;
            }
            reason = "";
            return true;
        }

        /// <summary>Checks the right rules for a human or a monster template.</summary>
        public static bool IsTemplateFair(CustomerTemplateSO template, ICollection<TellSO> taught, out string reason)
        {
            if (template == null) { reason = "No template."; return false; }
            return template.IsMonster
                ? IsMonsterFair(template.creature, taught, out reason)
                : IsHumanFair(template, out reason);
        }
    }
}
