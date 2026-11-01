using Tindahan.Data;

namespace Tindahan.Register
{
    /// <summary>A message in both languages. The UI shows both, so players learn either.</summary>
    public readonly struct BilingualText
    {
        public readonly string Fil;
        public readonly string En;

        public BilingualText(string fil, string en) { Fil = fil; En = en; }

        public override string ToString() => Fil + "\n" + En;
    }

    /// <summary>
    /// Everything that happened in one sale. SaveService will copy this into the
    /// SALE, SALE_ITEM and CHANGE_PIECE rows.
    /// </summary>
    public class SaleResult
    {
        public Order Order { get; }
        public MoneyTray Tendered { get; }
        public MoneyTray Given { get; }

        public int TotalDue { get; }
        public int TotalEntered { get; }
        public int ChangeExpected { get; }
        public int ChangeGiven { get; }
        public float SecondsTaken { get; }

        /// <summary>Math step 1: did the player type the right total? (skill: addition / multiplication)</summary>
        public bool TotalCorrect => TotalEntered == TotalDue;

        /// <summary>Math step 2: is the change exact? (skill: subtraction_change). ERD rule 2.</summary>
        public bool ChangeCorrect => ChangeGiven == ChangeExpected;

        /// <summary>SALE.is_correct. Rule 2 defines it as change_given == change_expected.</summary>
        public bool IsCorrect => ChangeCorrect;

        /// <summary>The customer paid with fake or old money. An anomaly tell, revealed by the money check.</summary>
        public bool PaidWithIllegalMoney => Tendered.HasIllegalMoney;

        /// <summary>Positive = player gave too much (the store loses money). Negative = gave too little.</summary>
        public int ChangeDifference => ChangeGiven - ChangeExpected;

        /// <summary>Change given as coins and bills (used by the drag-and-drop tray).</summary>
        public SaleResult(Order order, MoneyTray tendered, MoneyTray given,
                          int totalEntered, float secondsTaken)
            : this(order, tendered, given, given.TotalCentavos, totalEntered, secondsTaken)
        {
        }

        /// <summary>Change typed on the keypad. There are no coin pieces, so Given is an empty tray.</summary>
        public SaleResult(Order order, MoneyTray tendered, int changeGivenCentavos,
                          int totalEntered, float secondsTaken)
            : this(order, tendered, new MoneyTray(), changeGivenCentavos, totalEntered, secondsTaken)
        {
        }

        private SaleResult(Order order, MoneyTray tendered, MoneyTray given, int changeGiven,
                           int totalEntered, float secondsTaken)
        {
            Order = order;
            Tendered = tendered;
            Given = given;
            TotalDue = order.TotalDue;
            TotalEntered = totalEntered;
            ChangeExpected = tendered.TotalCentavos - TotalDue;
            ChangeGiven = changeGiven;
            SecondsTaken = secondsTaken;
        }

        /// <summary>Tells the player which step was wrong, in Filipino and English.</summary>
        public BilingualText GetFeedback()
        {
            if (TotalCorrect && ChangeCorrect)
                return new BilingualText("Tama! Salamat po.", "Correct! Thank you.");

            string fil = "";
            string en = "";
            if (!TotalCorrect)
            {
                fil += $"Mali ang total. Dapat {Money.Format(TotalDue)}, hindi {Money.Format(TotalEntered)}.";
                en += $"Wrong total. It should be {Money.Format(TotalDue)}, not {Money.Format(TotalEntered)}.";
            }
            if (!ChangeCorrect)
            {
                if (fil.Length > 0) { fil += "\n"; en += "\n"; }
                fil += $"Mali ang sukli. Dapat {Money.Format(ChangeExpected)}, nabigay mo ay {Money.Format(ChangeGiven)}.";
                en += $"Wrong change. It should be {Money.Format(ChangeExpected)}, you gave {Money.Format(ChangeGiven)}.";
            }
            return new BilingualText(fil, en);
        }
    }
}
