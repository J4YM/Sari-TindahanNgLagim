namespace Tindahan.Customers
{
    /// <summary>
    /// Fake or old money (Duwende's old centavo, leaf money). The money check only reveals it
    /// if the customer really is paying with an illegal piece.
    /// </summary>
    public class MoneyTell : TellEffect
    {
        protected override bool CanReveal() =>
            Customer.Tendered != null && Customer.Tendered.HasIllegalMoney;
    }
}
