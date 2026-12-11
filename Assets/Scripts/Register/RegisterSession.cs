using System;

namespace Tindahan.Register
{
    public enum RegisterPhase { EnteringTotal, MakingChange, Done }

    /// <summary>
    /// The rules of one sale, with no Unity UI in it so it can be unit tested.
    ///
    /// Flow:  1) SubmitTotal(player's total)
    ///        2) customer hands over money (already in the Tendered tray)
    ///        3) GiveChange(player's sukli tray)  -> SaleResult
    ///
    /// The customer always pays knowing the real price, so ChangeExpected uses the
    /// real TotalDue even if the player typed a wrong total.
    /// </summary>
    public class RegisterSession
    {
        public Order Order { get; }
        public MoneyTray Tendered { get; }
        public RegisterPhase Phase { get; private set; } = RegisterPhase.EnteringTotal;

        public int TotalDue => Order.TotalDue;

        /// <summary>ERD rule 2: change_expected = tendered - total_due.</summary>
        public int ChangeExpected => Tendered.TotalCentavos - TotalDue;

        /// <summary>The total the player typed (centavos), right or wrong. 0 until step 1 is done.</summary>
        public int TotalEntered { get; private set; }

        public RegisterSession(Order order, MoneyTray tendered)
        {
            if (order == null) throw new ArgumentNullException(nameof(order));
            if (tendered == null) throw new ArgumentNullException(nameof(tendered));
            if (order.Lines.Count == 0)
                throw new ArgumentException("An order needs at least one item.", nameof(order));
            if (tendered.TotalCentavos < order.TotalDue)
                throw new ArgumentException("The customer must pay at least the total due.", nameof(tendered));

            Order = order;
            Tendered = tendered;
        }

        /// <summary>Step 1: the player's typed total (centavos). Not judged until the sale ends.</summary>
        public void SubmitTotal(int centavos)
        {
            if (Phase != RegisterPhase.EnteringTotal)
                throw new InvalidOperationException("The total was already entered.");
            TotalEntered = centavos;
            Phase = RegisterPhase.MakingChange;
        }

        /// <summary>Step 3: the player gives change. Ends the sale and returns the full result.</summary>
        public SaleResult GiveChange(MoneyTray given, float secondsTaken)
        {
            if (Phase != RegisterPhase.MakingChange)
                throw new InvalidOperationException("Enter the total before giving change.");
            if (given == null) throw new ArgumentNullException(nameof(given));

            Phase = RegisterPhase.Done;
            return new SaleResult(Order, Tendered, given, TotalEntered, secondsTaken);
        }

        /// <summary>Step 3 with a typed amount (keypad) instead of coins and bills.</summary>
        public SaleResult GiveChange(int changeCentavos, float secondsTaken)
        {
            if (Phase != RegisterPhase.MakingChange)
                throw new InvalidOperationException("Enter the total before giving change.");

            Phase = RegisterPhase.Done;
            return new SaleResult(Order, Tendered, changeCentavos, TotalEntered, secondsTaken);
        }
    }
}
