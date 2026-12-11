using System;
using System.Collections.Generic;
using Tindahan.Data;

namespace Tindahan.Customers
{
    /// <summary>
    /// The rules of the supply shop: what a new run starts with, Lola Sari's free minimum, what a basket
    /// costs, buying it, and turning the stock into save rows and back. Prices and amounts come from the
    /// SupplySO assets.
    /// </summary>
    public static class SupplyRules
    {
        /// <summary>Cash from Lola Sari's tin that a new run starts with (₱100).</summary>
        public const int StartingCapitalCentavos = 10000;

        /// <summary>Story Night 1 has no shop (the player is still learning). Endless Night always has one.</summary>
        public static bool ShopOpensBefore(int nightNo, bool endless) => endless || nightNo >= 2;

        public static void GiveStarting(SupplyStock stock, IEnumerable<SupplySO> supplies)
        {
            foreach (SupplySO s in supplies)
                if (s != null) stock.Set(s.tool, s.startingUses);
        }

        /// <summary>The free uses for a night with this many customers: the fixed minimum, or more on a busy night.</summary>
        public static int FreeUses(SupplySO supply, int customerCount) =>
            Math.Max(supply.freeMinimumUses, (int)Math.Ceiling(customerCount * supply.freeShareOfCustomers));

        /// <summary>Raises anything below tonight's free uses up to them. Never adds on top of more.</summary>
        public static void TopUp(SupplyStock stock, IEnumerable<SupplySO> supplies, int customerCount = 0)
        {
            foreach (SupplySO s in supplies)
            {
                if (s == null) continue;
                int free = FreeUses(s, customerCount);
                if (stock.Uses(s.tool) < free) stock.Set(s.tool, free);
            }
        }

        public static int BasketTotal(IReadOnlyDictionary<SupplySO, int> basket)
        {
            int total = 0;
            foreach (var line in basket) total += line.Key.priceCentavos * Math.Max(0, line.Value);
            return total;
        }

        /// <summary>Pays for the basket and adds the uses. If the cash is short, nothing changes.</summary>
        public static bool TryBuy(NightState state, SupplyStock stock, IReadOnlyDictionary<SupplySO, int> basket)
        {
            if (!state.TrySpend(BasketTotal(basket))) return false;
            foreach (var line in basket)
                stock.Add(line.Key.tool, line.Key.usesPerPurchase * Math.Max(0, line.Value));
            return true;
        }

        /// <summary>The stock as save rows: supply GUID and uses left.</summary>
        public static Dictionary<string, int> ToSave(SupplyStock stock, IEnumerable<SupplySO> supplies)
        {
            var rows = new Dictionary<string, int>();
            foreach (SupplySO s in supplies)
                if (s != null) rows[s.Guid] = stock.Uses(s.tool);
            return rows;
        }

        /// <summary>Puts saved uses back. A supply that was never saved reads as 0.</summary>
        public static void Load(SupplyStock stock, IEnumerable<SupplySO> supplies, Func<string, int> usesByGuid)
        {
            foreach (SupplySO s in supplies)
                if (s != null) stock.Set(s.tool, usesByGuid(s.Guid));
        }
    }
}
