using UnityEngine;

namespace Tindahan.Data
{
    /// <summary>PRODUCT_CATEGORY: Chichirya, Inumin, Kendi, De-lata, Panlaban...</summary>
    [CreateAssetMenu(menuName = "Tindahan/Category", fileName = "Category_")]
    public class CategorySO : ContentSO
    {
        public string nameFil;
        public string nameEn;
        [Tooltip("Which shelf area the products sit in.")]
        public string shelfZone;
    }
}
