using System.Collections.Generic;
using Tindahan.Data;
using Tindahan.Register;

namespace Tindahan.Customers
{
    /// <summary>How a customer visit ended (CUSTOMER_VISIT.decision).</summary>
    public enum Decision { Served, Refused, TimedOut }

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

        // Creatures whose bestiary page is unlocked (first refusal, rule 8).
        private readonly HashSet<CreatureSO> unlocked = new HashSet<CreatureSO>();
        public bool IsUnlocked(CreatureSO creature) => unlocked.Contains(creature);

        public void Reset(int lives, int reputation)
        {
            Lives = lives; Reputation = reputation; CashCentavos = 0;
            AnomaliesCaught = AnomaliesServed = HumansRefused = 0;
            unlocked.Clear();
        }

        /// <summary>Rule 4: serving an anomaly costs a life.</summary>
        public void ServedMonster()
        {
            Lives--;
            AnomaliesServed++;
        }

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
        /// The store keeps what the customer paid minus the change it handed back, so wrong change
        /// costs money when the player gives too much.
        /// </summary>
        public void AddSale(SaleResult sale) =>
            CashCentavos += sale.Tendered.TotalCentavos - sale.ChangeGiven;
    }
}
