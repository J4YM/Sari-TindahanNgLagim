using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Tindahan.Game
{
    /// <summary>
    /// The content warning shown once each time the game is started. It shows both languages, because the
    /// player may not have chosen one yet.
    /// </summary>
    public class WarningScreen : OverlayScreen
    {
        private static bool shown;

        // The player has to press the button: a warning must not be skipped by accident.
        protected override bool ClosesWithEscape => false;

        public static void ShowOnce()
        {
            if (shown) return;
            shown = true;
            Create<WarningScreen>(null).Build();
        }

        private void Build()
        {
            Label(page, "BABALA / WARNING", 0.05f, 0.82f, 0.95f, 0.96f, 76f).color = new Color(1f, 0.35f, 0.3f);
            Label(page, GameText.WarningFil, 0.08f, 0.51f, 0.92f, 0.8f, 40f);
            Label(page, GameText.WarningEn, 0.08f, 0.2f, 0.92f, 0.48f, 40f).color = new Color(0.75f, 0.75f, 0.72f);
            Button go = WoodButton(page, "Magpatuloy / Continue", 0.32f, 0.04f, 0.68f, 0.16f, Close);
            StartCoroutine(EnableAfter(go, 1.5f));
        }

        // A short wait so a double click at startup does not skip the warning.
        private static IEnumerator EnableAfter(Button button, float seconds)
        {
            button.interactable = false;
            yield return new WaitForSecondsRealtime(seconds);
            button.interactable = true;
        }
    }
}
