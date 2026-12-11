using System;

namespace Tindahan.Game
{
    /// <summary>
    /// The rules of Endless Night, which unlocks after the story. Berto tries to become human again by
    /// banishing a total of 50 monsters. The nights keep coming (they use the hardest night's settings)
    /// until he gets there or loses all his lives.
    /// </summary>
    public static class EndlessRules
    {
        /// <summary>Monsters to banish in total to become human again (the author's number).</summary>
        public const int BanishGoal = 50;

        /// <summary>Lives given back after each night survived in Endless Night, up to the starting lives.</summary>
        public const int LivesRestoredPerNight = 1;
        public const int MaxLives = 3;

        public const string ModeStory = "story";
        public const string ModeEndless = "endless";

        public static bool IsGoalReached(int banished) => banished >= BanishGoal;

        /// <summary>
        /// A night survived in Endless Night gives back a life (never above the starting number).
        /// Without this, three mistakes across many nights would end every run.
        /// </summary>
        public static int LivesAfterNight(int lives) => Math.Min(MaxLives, lives + LivesRestoredPerNight);

        /// <summary>The story's secret ending is only for a player who finishes with every heart.</summary>
        public static bool EarnsSecretEnding(int lives) => lives >= MaxLives;

        /// <summary>A run saved before the mode existed has no mode, and counts as a story run.</summary>
        public static bool IsEndless(string mode) => mode == ModeEndless;
    }
}
