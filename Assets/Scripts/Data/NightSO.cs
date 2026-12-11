using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tindahan.Data
{
    /// <summary>NIGHT_SPAWN: which customer appears, in list order.</summary>
    [Serializable]
    public class NightSpawn
    {
        public CustomerTemplateSO template;
        [Tooltip("Seconds after the night starts. Used when the spawn is scripted.")]
        public float spawnTimeSec;
        [Tooltip("Always appears at this position (tutorial customers).")]
        public bool isScripted;
    }

    /// <summary>NIGHT_RULE: the note taped to the counter.</summary>
    [Serializable]
    public class NightRule
    {
        [Tooltip("Optional: the tell this note teaches.")]
        public TellSO taughtTell;
        [TextArea] public string textFil;
        [TextArea] public string textEn;

        /// <summary>The note in a language ("fil" or "en"). Falls back to the other one if it is empty.</summary>
        public string GetText(string languageCode)
        {
            string text = languageCode == "en" ? textEn : textFil;
            return string.IsNullOrEmpty(text) ? (languageCode == "en" ? textFil : textEn) : text;
        }
    }

    /// <summary>NIGHT: one level and its difficulty settings.</summary>
    [CreateAssetMenu(menuName = "Tindahan/Night", fileName = "Night_")]
    public class NightSO : ContentSO
    {
        [Min(1)] public int nightNo = 1;
        [Tooltip("In-game clock, 24h, e.g. 22 for 10 PM.")]
        public float startHour = 22f;
        [Tooltip("In-game clock, 24h, e.g. 29 for 5 AM (past midnight adds 24).")]
        public float endHour = 29f;

        [Header("Difficulty")]
        [Min(1)] public int customerCount = 8;
        [Range(0f, 1f)] public float anomalyRatio = 0.3f;
        [Min(1)] public int maxItemsPerOrder = 3;
        public MathMode mathMode = MathMode.Add;
        public bool calculatorAllowed;
        public bool hasBrownout;
        [Min(0)] public int hintsAllowed = 2;
        [Tooltip("Nights 4-5: the player must identify creatures and use counters.")]
        public bool idRequired;

        [Header("Content")]
        public List<NightRule> rules = new List<NightRule>();
        public List<NightSpawn> spawns = new List<NightSpawn>();
    }
}
