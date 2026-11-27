using System.Collections.Generic;
using Tindahan.Data;

namespace Tindahan.Game
{
    /// <summary>Scene names used by SceneManager.LoadScene. Both must be in Build Settings.</summary>
    public static class SceneNames
    {
        public const string MainMenu = "MainMenu";
        public const string Game = "Game";
    }

    /// <summary>
    /// Picks the ending for a finished run. Every ending lists the lives and accuracy it needs
    /// (EndingSO.minLives, minAccuracy). The hardest one the player qualifies for wins.
    /// </summary>
    public static class EndingSelector
    {
        /// <param name="accuracyPct">Average night accuracy, 0 to 100.</param>
        /// <returns>The best matching ending, or null if none matches.</returns>
        public static EndingSO Choose(IList<EndingSO> endings, int livesLeft, double accuracyPct)
        {
            EndingSO best = null;
            foreach (EndingSO ending in endings)
            {
                if (ending == null) continue;
                if (livesLeft < ending.minLives || accuracyPct < ending.minAccuracy) continue;

                // "Harder" = needs more lives, then more accuracy.
                bool harder = best == null
                    || ending.minLives > best.minLives
                    || (ending.minLives == best.minLives && ending.minAccuracy > best.minAccuracy);
                if (harder) best = ending;
            }
            return best;
        }
    }
}
