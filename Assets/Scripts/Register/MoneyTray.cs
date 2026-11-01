using System;
using System.Collections.Generic;
using Tindahan.Data;

namespace Tindahan.Register
{
    /// <summary>
    /// A pile of coins and bills: how many of each denomination.
    /// Used for the money the customer hands over (tendered) and for the sukli the player gives.
    /// </summary>
    public class MoneyTray
    {
        private readonly Dictionary<DenominationSO, int> counts = new Dictionary<DenominationSO, int>();

        /// <summary>Each denomination in the tray and how many of it.</summary>
        public IReadOnlyDictionary<DenominationSO, int> Counts => counts;

        /// <summary>Total value in centavos.</summary>
        public int TotalCentavos { get; private set; }

        public bool IsEmpty => counts.Count == 0;

        /// <summary>True if any piece has is_legal = false (old coin, leaf money...). ERD rule 3.</summary>
        public bool HasIllegalMoney
        {
            get
            {
                foreach (DenominationSO d in counts.Keys)
                    if (!d.isLegal) return true;
                return false;
            }
        }

        public void Add(DenominationSO denomination, int count = 1)
        {
            if (denomination == null) throw new ArgumentNullException(nameof(denomination));
            if (count <= 0) throw new ArgumentOutOfRangeException(nameof(count));
            counts.TryGetValue(denomination, out int current);
            counts[denomination] = current + count;
            TotalCentavos += denomination.valueCentavos * count;
        }

        /// <summary>Take one piece out. Returns false if there was none.</summary>
        public bool RemoveOne(DenominationSO denomination)
        {
            if (denomination == null || !counts.TryGetValue(denomination, out int current)) return false;
            if (current == 1) counts.Remove(denomination);
            else counts[denomination] = current - 1;
            TotalCentavos -= denomination.valueCentavos;
            return true;
        }

        public void Clear()
        {
            counts.Clear();
            TotalCentavos = 0;
        }
    }
}
