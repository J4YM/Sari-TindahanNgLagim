using System.Collections.Generic;
using Tindahan.Data;
using Tindahan.Register;

namespace Tindahan.Customers
{
    /// <summary>
    /// Builds a random order for a customer and the money they pay with.
    /// Pure C# (no scene needed). Pass a seeded System.Random to get repeatable results in tests.
    /// </summary>
    public static class OrderGenerator
    {
        /// <summary>
        /// Order size follows NightSO.maxItemsPerOrder. Quantities follow NightSO.mathMode:
        ///   Add      = 1 of each item (practice adding)
        ///   Multiply = 2-5 of an item (practice multiplying)
        ///   Tingi    = per-piece items, 1-5 of each
        ///   Mixed    = a bit of everything
        /// Returns null if no product is available that night.
        /// </summary>
        public static Order Generate(NightSO night, CustomerTemplateSO template,
                                     IList<ProductSO> products, System.Random rng)
        {
            var pool = new List<ProductSO>();
            foreach (ProductSO p in products)
                if (p != null && p.IsAvailableOnNight(night.nightNo)) pool.Add(p);
            if (pool.Count == 0) return null;

            // Tingi nights use per-piece products when there are any.
            if (night.mathMode == MathMode.Tingi)
            {
                var tingi = pool.FindAll(p => p.isTingi);
                if (tingi.Count > 0) pool = tingi;
            }

            var order = new Order();
            int lineCount = rng.Next(1, night.maxItemsPerOrder + 1);
            lineCount = System.Math.Min(lineCount, pool.Count); // no duplicate lines

            for (int i = 0; i < lineCount; i++)
            {
                ProductSO product = PickProduct(pool, template, rng);
                pool.Remove(product);

                int qty = PickQuantity(night.mathMode, product, rng);
                bool takeOut = product.depositCentavos > 0 && rng.NextDouble() < 0.5;
                order.Add(product, qty, takeOut);
            }
            return order;
        }

        // The first pick prefers the customer's favourite category (e.g. Mangkukulam wants candles).
        private static ProductSO PickProduct(List<ProductSO> pool, CustomerTemplateSO template, System.Random rng)
        {
            if (template != null && template.preferredCategory != null)
            {
                var preferred = pool.FindAll(p => p.category == template.preferredCategory);
                if (preferred.Count > 0) return preferred[rng.Next(preferred.Count)];
            }
            return pool[rng.Next(pool.Count)];
        }

        private static int PickQuantity(MathMode mode, ProductSO product, System.Random rng)
        {
            switch (mode)
            {
                case MathMode.Add: return 1;
                case MathMode.Multiply: return product.isTingi ? rng.Next(2, 6) : rng.Next(2, 4);
                case MathMode.Tingi: return rng.Next(1, 6);
                default: return product.isTingi ? rng.Next(1, 6) : rng.Next(1, 3); // Mixed
            }
        }

        /// <summary>
        /// The money the customer hands over. Humans pay with the smallest legal bill that covers the
        /// total. A monster with a Payment tell (Duwende's old centavo, leaf money...) hands over one
        /// illegal piece first, then legal bills for whatever is left.
        /// </summary>
        public static MoneyTray BuildPayment(int totalDue, CustomerTemplateSO template,
                                             IList<DenominationSO> denominations, System.Random rng)
        {
            var legalBills = new List<DenominationSO>();
            var illegal = new List<DenominationSO>();
            foreach (DenominationSO d in denominations)
            {
                if (d == null) continue;
                if (!d.isLegal) illegal.Add(d);
                else if (d.kind == DenominationKind.Bill) legalBills.Add(d);
            }
            legalBills.Sort((a, b) => a.valueCentavos.CompareTo(b.valueCentavos));

            var tray = new MoneyTray();

            if (HasPaymentTell(template) && illegal.Count > 0)
                tray.Add(illegal[rng.Next(illegal.Count)]);

            int remaining = totalDue - tray.TotalCentavos;
            if (remaining > 0 && legalBills.Count > 0)
            {
                DenominationSO pick = null;
                foreach (DenominationSO bill in legalBills)
                    if (bill.valueCentavos >= remaining) { pick = bill; break; }

                if (pick != null) tray.Add(pick);
                else
                {
                    // Bigger than every bill: stack the biggest one.
                    DenominationSO biggest = legalBills[legalBills.Count - 1];
                    while (tray.TotalCentavos < totalDue) tray.Add(biggest);
                }
            }
            return tray;
        }

        private static bool HasPaymentTell(CustomerTemplateSO template)
        {
            if (template == null || template.creature == null) return false;
            foreach (CreatureTell ct in template.creature.tells)
                if (ct.tell != null && ct.tell.tellType == TellType.Payment) return true;
            return false;
        }
    }
}
