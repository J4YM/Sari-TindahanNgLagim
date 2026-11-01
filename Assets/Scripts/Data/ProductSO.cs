using UnityEngine;

namespace Tindahan.Data
{
    /// <summary>PRODUCT: anything the player can sell.</summary>
    [CreateAssetMenu(menuName = "Tindahan/Product", fileName = "Product_")]
    public class ProductSO : ContentSO
    {
        public CategorySO category;
        public string productName;
        [Tooltip("Local / Filipino name, e.g. itlog.")]
        public string localName;

        [Header("Money (centavos)")]
        [Min(0)] public int priceCentavos;
        [Tooltip("Bottle deposit, added when the bottle leaves the store. 0 = none.")]
        [Min(0)] public int depositCentavos;

        [Header("Selling")]
        [Tooltip("True if it can be bought per piece (tingi).")]
        public bool isTingi;
        [Tooltip("Shown next to the price, e.g. 'per piece', 'pack'.")]
        public string unitLabel;
        [Tooltip("Hidden until this night number. 1 = available from the start.")]
        [Min(1)] public int unlockNight = 1;

        [Header("Art (optional until assets exist)")]
        public GameObject prefab;
        public Sprite icon;

        /// <summary>Price as text, e.g. "₱15.00".</summary>
        public string PriceText => Money.Format(priceCentavos);

        /// <summary>Total for qty items (deposit counted once per bottle).</summary>
        public int LineTotal(int qty, bool includeDeposit) =>
            qty * (priceCentavos + (includeDeposit ? depositCentavos : 0));

        public bool IsAvailableOnNight(int nightNo) => nightNo >= unlockNight;
    }
}
