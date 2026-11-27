using Tindahan.Data;
using Tindahan.Register;

namespace Tindahan.Customers
{
    /// <summary>
    /// One finished customer visit: everything SaveService needs for a CUSTOMER_VISIT row
    /// (and for the SALE rows when Sale is not null).
    /// </summary>
    public class VisitRecord
    {
        public CustomerTemplateSO Template;
        public float ArrivedAtSec;
        public Decision Decision;
        public bool WasAnomaly;
        public string ToolsUsed;   // e.g. "Mirror,Flashlight"
        public int HintsUsed;
        public SaleResult Sale;    // only when the player served a human
        public CreatureSO IdentifiedCreature; // the creature the player named, or null
        public bool? IdCorrect;    // null when the player did not guess
    }
}
