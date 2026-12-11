using UnityEngine;

namespace Tindahan.Data
{
    /// <summary>SUPPLY: something that runs out and can be bought before a night (battery, garlic, salt).</summary>
    [CreateAssetMenu(menuName = "Tindahan/Supply", fileName = "Supply_")]
    public class SupplySO : ContentSO
    {
        [Tooltip("The tool that uses this supply up.")]
        public DetectTool tool;
        public string nameFil;
        public string nameEn;

        [Header("Shop")]
        [Min(0)] public int priceCentavos;
        [Tooltip("Uses gained by buying one, e.g. one battery = 2 flashes.")]
        [Min(1)] public int usesPerPurchase = 1;

        [Header("Free from Lola Sari")]
        [Tooltip("Topped up to this many uses when a night starts, so nobody is stuck with nothing.")]
        [Min(0)] public int freeMinimumUses;
        [Tooltip("Busier nights top up to more: this share of the night's customers, rounded up " +
                 "(0.5 = one free use for every two customers). 0 = always just the minimum above.")]
        [Range(0f, 1f)] public float freeShareOfCustomers;
        [Tooltip("Uses a new run starts with.")]
        [Min(0)] public int startingUses;

        public string Name(bool filipino) => filipino ? nameFil : nameEn;
    }
}
