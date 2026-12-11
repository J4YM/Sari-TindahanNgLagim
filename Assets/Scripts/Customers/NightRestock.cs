using System.Collections.Generic;
using Tindahan.Data;

namespace Tindahan.Customers
{
    /// <summary>
    /// Buying more of a supply that ran out in the middle of a night. Each item can be bought this way
    /// 3 times a night, at the shop price. Nothing is saved here: the cash and the uses are saved when the
    /// night ends, so quitting mid-night gives both back. Plain C# so it can be unit tested.
    /// </summary>
    public class NightRestock
    {
        public const int PurchasesPerItem = 3;

        private readonly Dictionary<DetectTool, int> bought = new Dictionary<DetectTool, int>();

        /// <summary>Spent this way tonight. The results screen does not count it against the earnings.</summary>
        public int SpentCentavos { get; private set; }

        /// <summary>How many more times this item can be bought tonight.</summary>
        public int Left(DetectTool tool) => PurchasesPerItem - (bought.TryGetValue(tool, out int count) ? count : 0);

        /// <summary>True when the item has run out and can still be bought tonight (the cash is checked on buying).</summary>
        public bool CanOffer(SupplyStock stock, DetectTool tool) =>
            SupplyStock.IsSupply(tool) && !stock.Has(tool) && Left(tool) > 0;

        /// <summary>Buys one (one battery, one garlic, one salt). False, and nothing changes, if it is not possible.</summary>
        public bool TryBuy(NightState state, SupplyStock stock, SupplySO supply)
        {
            if (!CanOffer(stock, supply.tool) || !state.TrySpend(supply.priceCentavos)) return false;

            stock.Add(supply.tool, supply.usesPerPurchase);
            bought[supply.tool] = PurchasesPerItem - Left(supply.tool) + 1;
            SpentCentavos += supply.priceCentavos;
            return true;
        }

        /// <summary>A new night, or a run loaded from the save.</summary>
        public void Reset()
        {
            bought.Clear();
            SpentCentavos = 0;
        }
    }
}
