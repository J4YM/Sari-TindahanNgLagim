using UnityEngine;

namespace Tindahan.Data
{
    /// <summary>ANOMALY_TELL: one clue that a customer is not human.</summary>
    [CreateAssetMenu(menuName = "Tindahan/Tell", fileName = "Tell_")]
    public class TellSO : ContentSO
    {
        public TellType tellType;
        [TextArea] public string description;
        [Range(1, 5), Tooltip("1 = obvious, 5 = barely there.")]
        public int subtlety = 1;
        [Tooltip("The tool that confirms this tell. None = no tool confirms it (red herring).")]
        public DetectTool detectTool;

        [Header("Art / audio (optional until assets exist)")]
        [Tooltip("Audio tells only: the looping sound (tik-tik, hoof steps, baby cry...).")]
        public AudioClip audioClip;
    }
}
