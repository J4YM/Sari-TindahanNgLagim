namespace Tindahan.Customers
{
    /// <summary>
    /// No reflection (White Lady). The customer is marked as having no reflection from the start;
    /// the mirror camera will read Customer.ReflectionVisible when it is built.
    /// </summary>
    public class MirrorTell : TellEffect
    {
        public override void ApplyPassive(int subtlety)
        {
            Customer.ReflectionVisible = false;
        }
    }
}
