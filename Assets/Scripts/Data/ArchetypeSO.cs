using UnityEngine;

namespace Tindahan.Data
{
    /// <summary>CUSTOMER_ARCHETYPE: a human "look" (Aling Nena, tambay, student...).</summary>
    [CreateAssetMenu(menuName = "Tindahan/Archetype", fileName = "Archetype_")]
    public class ArchetypeSO : ContentSO
    {
        public string archetypeName;
        public AgeGroup ageGroup = AgeGroup.Adult;
        [Tooltip("Regular customer (suki) with a name.")]
        public bool isSuki;

        [Header("Art / audio (optional until assets exist)")]
        public GameObject model;
        public AudioClip voice;
    }
}
