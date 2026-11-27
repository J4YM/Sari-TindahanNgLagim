using Tindahan.Data;

namespace Tindahan.Customers
{
    /// <summary>
    /// The "Kilalanin" (identify) rules from the plan:
    ///   Nights 1-2: naming a creature is not available.
    ///   Night 3+:   optional bonus. Pick a creature or skip.
    ///   id_correct = (identified creature == the template's creature), null when the player did not guess.
    /// </summary>
    public static class IdentificationRules
    {
        public const int FirstNightAvailable = 3;
        /// <summary>Up to this night, the first refusal of a creature unlocks its bestiary entry (rule 8).</summary>
        public const int AutoUnlockUntilNight = 2;

        /// <summary>Cash for naming a creature correctly (centavos).</summary>
        public const int BonusCentavos = 500;
        public const int BonusReputation = 1;

        public static bool IsAvailable(NightSO night) => night != null && night.nightNo >= FirstNightAvailable;

        /// <summary>
        /// null  = the player did not guess.
        /// true  = the guess matches the customer's creature.
        /// false = wrong guess (including naming a creature for a human).
        /// </summary>
        public static bool? Evaluate(CustomerTemplateSO template, CreatureSO guess)
        {
            if (guess == null) return null;
            return template.creature != null && template.creature == guess;
        }
    }

    public enum RefusalOutcome
    {
        HumanRefused,       // a real person was turned away: reputation - 1
        MonsterLeftQuietly, // correct, and the creature goes without a fuss
        MonsterLeftAngry,   // correct refusal, but the player did not name it: it may return
        MonsterStays        // id_required night: it needs its counter first (rule 10)
    }

    public static class RefusalRules
    {
        /// <summary>What happens when the player says "Wala po".</summary>
        public static RefusalOutcome Resolve(NightSO night, CustomerTemplateSO template,
                                             bool counterApplied, bool? idCorrect)
        {
            if (!template.IsMonster) return RefusalOutcome.HumanRefused;

            // Rule 10: on id_required nights, a creature with a counter does not leave without it.
            bool needsCounter = night.idRequired && template.creature.counterTool != CounterTool.None;
            if (needsCounter && !counterApplied) return RefusalOutcome.MonsterStays;

            // Where naming is available, anything but a correct name sends it away angry.
            if (IdentificationRules.IsAvailable(night) && idCorrect != true)
                return RefusalOutcome.MonsterLeftAngry;

            return RefusalOutcome.MonsterLeftQuietly;
        }
    }
}
