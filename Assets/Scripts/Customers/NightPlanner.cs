using System;
using System.Collections.Generic;
using Tindahan.Data;
using UnityEngine;

namespace Tindahan.Customers
{
    /// <summary>
    /// Decides which customers come on a night, in order.
    /// If the NightSO has its own spawn list, that list is used exactly as written.
    /// Otherwise the planner builds one from customerCount and anomalyRatio, using only
    /// templates that pass the fairness rules for that night.
    /// </summary>
    public static class NightPlanner
    {
        /// <summary>The first night on which a scared child appears.</summary>
        public const int ScaredKidFirstNight = 2;

        /// <summary>Every tell taught by the rule notes of nights 1..nightNo.</summary>
        public static HashSet<TellSO> TaughtTells(ContentDatabase db, int nightNo)
        {
            var taught = new HashSet<TellSO>();
            foreach (NightSO n in db.nights)
            {
                if (n == null || n.nightNo > nightNo) continue;
                foreach (NightRule rule in n.rules)
                    if (rule.taughtTell != null) taught.Add(rule.taughtTell);
            }
            return taught;
        }

        /// <summary>
        /// The clues the player can learn at all: those the notes taught so far, plus every clue in Lola Sari's
        /// journal (which shows all creatures from the start). Used by the game, so that every monster can appear.
        /// </summary>
        public static HashSet<TellSO> KnowableTells(ContentDatabase db, int nightNo)
        {
            HashSet<TellSO> known = TaughtTells(db, nightNo);
            foreach (CustomerTemplateSO t in db.customerTemplates)
            {
                if (t == null || t.creature == null) continue;
                foreach (CreatureTell ct in t.creature.tells)
                    if (ct.tell != null) known.Add(ct.tell);
            }
            return known;
        }

        /// <param name="alreadySeen">Optional memory of which monsters have come lately: ones not in it are picked first,
        /// so every kind shows up before any repeats.</param>
        public static List<CustomerTemplateSO> Plan(NightSO night, ContentDatabase db,
                                                    ICollection<TellSO> taught, System.Random rng,
                                                    ICollection<CustomerTemplateSO> alreadySeen = null)
        {
            var plan = new List<CustomerTemplateSO>();

            // 1) Hand-written nights win.
            if (night.spawns.Count > 0)
            {
                foreach (NightSpawn spawn in night.spawns)
                {
                    if (spawn.template == null) continue;
                    if (!FairnessRules.IsTemplateFair(spawn.template, taught, out string why))
                        Debug.LogWarning($"Night {night.nightNo}: unfair spawn kept as authored. {why}");
                    plan.Add(spawn.template);
                }
                return plan;
            }

            // 2) Otherwise build the night from the fair templates.
            var humans = new List<CustomerTemplateSO>();
            var monsters = new List<CustomerTemplateSO>();
            var scaredKids = new List<CustomerTemplateSO>();
            foreach (CustomerTemplateSO t in db.customerTemplates)
            {
                if (t == null || !FairnessRules.IsTemplateFair(t, taught, out _)) continue;
                if (t.runsAwayScared) { scaredKids.Add(t); continue; }   // never a normal customer
                (t.IsMonster ? monsters : humans).Add(t);
            }

            int monsterCount = Mathf.RoundToInt(night.customerCount * night.anomalyRatio);
            if (monsters.Count == 0) monsterCount = 0;
            if (humans.Count == 0) monsterCount = night.customerCount;
            if (humans.Count == 0 && monsters.Count == 0) monsterCount = 0;   // nobody to pick from: an empty night
            int humanCount = humans.Count == 0 ? 0 : night.customerCount - monsterCount;

            // Monsters are drawn like cards from a bag: no repeats until every kind has had its turn.
            var bag = new List<CustomerTemplateSO>();
            for (int i = 0; i < monsterCount; i++)
            {
                if (bag.Count == 0) bag.AddRange(monsters);
                List<CustomerTemplateSO> fresh = alreadySeen == null ? bag : bag.FindAll(t => !alreadySeen.Contains(t));
                if (fresh.Count == 0)
                {
                    foreach (CustomerTemplateSO m in bag) alreadySeen.Remove(m);   // everyone has had a turn: start over
                    fresh = bag;
                }
                CustomerTemplateSO pick = fresh[rng.Next(fresh.Count)];
                bag.Remove(pick);
                if (alreadySeen != null) alreadySeen.Add(pick);
                plan.Add(pick);
            }
            for (int i = 0; i < humanCount; i++) plan.Add(humans[rng.Next(humans.Count)]);

            Shuffle(plan, rng);

            // From Night 2 a child comes in, looks at the player, and runs away scared. It is not one of the
            // customers to serve (it is added on top of customerCount) and it never costs the player anything.
            if (night.nightNo >= ScaredKidFirstNight && scaredKids.Count > 0)
                plan.Insert(rng.Next(plan.Count + 1), scaredKids[rng.Next(scaredKids.Count)]);
            return plan;
        }

        // Fisher-Yates shuffle.
        private static void Shuffle<T>(IList<T> list, System.Random rng)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
