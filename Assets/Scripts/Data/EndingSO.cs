using UnityEngine;

namespace Tindahan.Data
{
    /// <summary>ENDING: good, bad and secret endings.</summary>
    [CreateAssetMenu(menuName = "Tindahan/Ending", fileName = "Ending_")]
    public class EndingSO : ContentSO
    {
        public string endingName;
        [TextArea] public string conditionDesc;
        [Min(0)] public int minLives;
        [Range(0f, 100f)] public float minAccuracy;
    }
}
