using System.Collections.Generic;
using Tindahan.Data;
using Tindahan.Save;

namespace Tindahan.Bestiary
{
    /// <summary>One creature as the bestiary screen shows it.</summary>
    public class BestiaryEntry
    {
        public CreatureSO Creature { get; }
        /// <summary>False until the player refuses it (Nights 1-2) or names it correctly (Night 3+).</summary>
        public bool Unlocked { get; }
        public int TimesCaught { get; }

        public BestiaryEntry(CreatureSO creature, bool unlocked, int timesCaught)
        {
            Creature = creature;
            Unlocked = unlocked;
            TimesCaught = timesCaught;
        }
    }

    public static class BestiaryBuilder
    {
        /// <summary>One entry per creature (sorted by name), unlocked ones filled in from the save rows.</summary>
        public static List<BestiaryEntry> Build(IEnumerable<CreatureSO> creatures, IEnumerable<BestiaryUnlockRow> unlocks)
        {
            var caughtByGuid = new Dictionary<string, int>();
            foreach (BestiaryUnlockRow row in unlocks) caughtByGuid[row.creature_guid] = row.times_caught;

            var entries = new List<BestiaryEntry>();
            foreach (CreatureSO creature in creatures)
            {
                if (creature == null) continue;
                bool unlocked = caughtByGuid.TryGetValue(creature.Guid, out int times);
                entries.Add(new BestiaryEntry(creature, unlocked, unlocked ? times : 0));
            }

            entries.Sort((a, b) => string.CompareOrdinal(a.Creature.creatureName, b.Creature.creatureName));
            return entries;
        }

        public static int CountUnlocked(IEnumerable<BestiaryEntry> entries)
        {
            int count = 0;
            foreach (BestiaryEntry e in entries) if (e.Unlocked) count++;
            return count;
        }
    }
}
