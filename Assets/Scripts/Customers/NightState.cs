using System.Collections.Generic;
using Tindahan.Data;
using Tindahan.Register;

namespace Tindahan.Customers
{
    /// <summary>How a customer visit ended (CUSTOMER_VISIT.decision).</summary>
    public enum Decision { Served, Refused, TimedOut, Fled }

    /// <summary>
    /// Lives, reputation and cash for the run, plus the outcome rules from the ERD plan (rule 4, 8).
    /// Plain C# so the rules can be unit tested. DecisionController calls these.
    /// </summary>
    public class NightState
    {
        public int Lives { get; private set; } = 3;
        public int Reputation { get; private set; } = 5;
        public int CashCentavos { get; private set; }

        public int AnomaliesCaught { get; private set; }
        public int AnomaliesServed { get; private set; }
        public int HumansRefused { get; private set; }

        public bool IsGameOver => Lives <= 0;

        /// <summary>The suki bonus (+) or penalty (-) paid at the end of the last completed night.</summary>
        public int SukiCentavos { get; private set; }

        public int IdentifiedCount { get; private set; }

        /// <summary>Buying more of a supply that ran out during tonight.</summary>
        public NightRestock Restock { get; } = new NightRestock();

        // Creatures that left angry because the player refused them without naming them.
        private readonly HashSet<CreatureSO> angry = new HashSet<CreatureSO>();
        public bool IsAngry(CreatureSO creature) => angry.Contains(creature);

        // Creatures whose bestiary page is unlocked (first refusal, rule 8).
        private readonly HashSet<CreatureSO> unlocked = new HashSet<CreatureSO>();
        public bool IsUnlocked(CreatureSO creature) => unlocked.Contains(creature);

        /// <summary>Puts a saved run back (Continue). Per-night counters start from zero.</summary>
        public void Restore(int lives, int reputation, int cashCentavos)
        {
            Reset(lives, reputation);
            CashCentavos = cashCentavos;
        }

        /// <summary>Marks creatures the player already has in the bestiary (loaded from the save).</summary>
        public void RestoreUnlocked(IEnumerable<CreatureSO> creatures)
        {
            foreach (CreatureSO c in creatures) if (c != null) unlocked.Add(c);
        }

        public void Reset(int lives, int reputation)
        {
            Lives = lives; Reputation = reputation; CashCentavos = 0; SukiCentavos = 0;
            AnomaliesCaught = AnomaliesServed = HumansRefused = IdentifiedCount = 0;
            angry.Clear();
            unlocked.Clear();
            Restock.Reset();
        }

        /// <summary>Rule 4: serving an anomaly costs a life.</summary>
        public void ServedMonster()
        {
            MonsterAttack();
            AnomaliesServed++;
        }

        /// <summary>A creature attacks without being sold to (it stayed and patience ran out). Costs a life.</summary>
        public void MonsterAttack() => Lives--;

        /// <summary>Sets the lives directly (Endless Night gives a life back after each night).</summary>
        public void SetLives(int lives) => Lives = lives;

        /// <summary>Refused a monster but no bestiary unlock (naming is available and the player did not name it).</summary>
        public void RefusedMonsterNoUnlock() => AnomaliesCaught++;

        /// <summary>Correct identification: bonus cash and reputation.</summary>
        public void AwardIdentification(int bonusCentavos, int reputation)
        {
            CashCentavos += bonusCentavos;
            Reputation += reputation;
            IdentifiedCount++;
        }

        /// <summary>
        /// Pays for something in the shop. False (and nothing changes) if the cash is short.
        /// Buying nothing always works, even when wrong change has left the cash below zero.
        /// </summary>
        public bool TrySpend(int centavos)
        {
            if (centavos > 0 && CashCentavos < centavos) return false;
            CashCentavos -= centavos;
            return true;
        }

        /// <summary>The creature left angry and may come back on a later night.</summary>
        public void MarkAngry(CreatureSO creature) { if (creature != null) angry.Add(creature); }

        /// <summary>Refusing a monster is correct. Returns true if this unlocked a new bestiary entry.</summary>
        public bool RefusedMonster(CreatureSO creature)
        {
            AnomaliesCaught++;
            return creature != null && unlocked.Add(creature);
        }

        /// <summary>Rule 4: refusing a real human costs reputation.</summary>
        public void RefusedHuman()
        {
            Reputation--;
            HumansRefused++;
        }

        /// <summary>A human who waited too long also leaves unhappy.</summary>
        public void TimedOutHuman() => Reputation--;

        /// <summary>
        /// End of a night: a night with no human turned away earns 1 reputation, then the regular
        /// customers reward or punish the store's reputation with money.
        /// </summary>
        public int ApplySuki(int humansRefusedTonight)
        {
            if (humansRefusedTonight == 0) Reputation += SukiRules.CleanNightReputation;
            SukiCentavos = SukiRules.Adjustment(Reputation, CashCentavos);
            CashCentavos += SukiCentavos;
            return SukiCentavos;
        }

        /// <summary>
        /// The store keeps what the customer paid minus the change it handed back, so wrong change
        /// costs money when the player gives too much.
        /// </summary>
        public void AddSale(SaleResult sale) =>
            CashCentavos += sale.Tendered.TotalCentavos - sale.ChangeGiven;
    }
}
