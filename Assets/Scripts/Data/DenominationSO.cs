using UnityEngine;

namespace Tindahan.Data
{
    /// <summary>DENOMINATION: a peso coin or bill, including fake "anomaly money".</summary>
    [CreateAssetMenu(menuName = "Tindahan/Denomination", fileName = "Denom_")]
    public class DenominationSO : ContentSO
    {
        [Min(0)] public int valueCentavos;
        public DenominationKind kind;
        public string label;
        public Sprite sprite;
        [Tooltip("False for old coins / leaf money that monsters pay with.")]
        public bool isLegal = true;

        public string ValueText => Money.Format(valueCentavos);
    }
}
