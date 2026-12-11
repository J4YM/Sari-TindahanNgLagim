using System;

namespace Tindahan.Customers
{
    /// <summary>
    /// What reputation is worth. At the end of every completed night, the neighbours who buy often (suki)
    /// bring extra money to a store they like, and a store with a bad name loses some.
    /// Plain C# so the rule can be unit tested.
    /// </summary>
    public static class SukiRules
    {
        public const int NeutralReputation = 5;   // what a new run starts with: no bonus, no penalty
        public const int CentavosPerPoint = 500;  // ₱5 for every point above or below neutral
        public const int MaxCentavos = 3000;      // never more than ₱30 either way
        public const int CleanNightReputation = 1;   // for a night with no human turned away

        /// <summary>Positive = bonus, negative = penalty.</summary>
        /// <param name="cashCentavos">A penalty only takes money the store has: it never creates a debt.</param>
        public static int Adjustment(int reputation, int cashCentavos)
        {
            int amount = (reputation - NeutralReputation) * CentavosPerPoint;
            amount = Math.Max(-MaxCentavos, Math.Min(MaxCentavos, amount));
            return Math.Max(amount, -Math.Max(0, cashCentavos));
        }
    }
}
