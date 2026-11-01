using System;
using System.Collections.Generic;
using Tindahan.Data;

namespace Tindahan.Register
{
    /// <summary>One line of an order, e.g. "3 x Peanut chocolate bar".</summary>
    public class OrderLine
    {
        public ProductSO Product { get; }
        public int Qty { get; }
        /// <summary>True if a deposit bottle leaves the store, so the deposit is charged.</summary>
        public bool TakeOutBottle { get; }

        public OrderLine(ProductSO product, int qty, bool takeOutBottle)
        {
            if (product == null) throw new ArgumentNullException(nameof(product));
            if (qty <= 0) throw new ArgumentOutOfRangeException(nameof(qty), "Quantity must be at least 1.");
            Product = product;
            Qty = qty;
            TakeOutBottle = takeOutBottle;
        }

        /// <summary>Price copied at sale time (ERD rule 6): qty x price. Deposit is NOT included.</summary>
        public int UnitPrice => Product.priceCentavos;
        public int LineTotal => Qty * UnitPrice;

        /// <summary>Deposit for this line. Zero unless the bottle leaves the store.</summary>
        public int DepositTotal => TakeOutBottle ? Qty * Product.depositCentavos : 0;
    }

    /// <summary>
    /// What the customer wants to buy. Lives in memory only; it is written to
    /// SALE and SALE_ITEM when the customer leaves.
    /// </summary>
    public class Order
    {
        private readonly List<OrderLine> lines = new List<OrderLine>();
        public IReadOnlyList<OrderLine> Lines => lines;

        public OrderLine Add(ProductSO product, int qty, bool takeOutBottle = false)
        {
            var line = new OrderLine(product, qty, takeOutBottle);
            lines.Add(line);
            return line;
        }

        /// <summary>Sum of qty x price for every line.</summary>
        public int ProductTotal
        {
            get { int sum = 0; foreach (OrderLine l in lines) sum += l.LineTotal; return sum; }
        }

        /// <summary>Sum of bottle deposits for bottles that leave the store.</summary>
        public int DepositTotal
        {
            get { int sum = 0; foreach (OrderLine l in lines) sum += l.DepositTotal; return sum; }
        }

        /// <summary>The amount the customer owes. ERD rule 1: line totals + deposits.</summary>
        public int TotalDue => ProductTotal + DepositTotal;
    }
}
