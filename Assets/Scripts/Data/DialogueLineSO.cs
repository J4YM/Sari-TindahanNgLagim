using UnityEngine;

namespace Tindahan.Data
{
    /// <summary>DIALOGUE_LINE: one Taglish voice line. Keep text under 12 words for mobile subtitles.</summary>
    [CreateAssetMenu(menuName = "Tindahan/Dialogue Line", fileName = "Line_")]
    public class DialogueLineSO : ContentSO
    {
        public DialogueContext context;
        [TextArea] public string textFil;
        [TextArea] public string textEn;
        public AudioClip audio;

        /// <summary>Pick text by language code ("fil" or "en").</summary>
        public string GetText(string languageCode) =>
            languageCode == "en" ? textEn : textFil;
    }
}
