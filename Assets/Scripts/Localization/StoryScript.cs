namespace Tindahan.Loc
{
    /// <summary>One line of a story scene: who says it and what they say. Both are text keys. Speaker null = narration.</summary>
    public readonly struct StoryLine
    {
        public readonly string Speaker;
        public readonly string Text;

        public StoryLine(string speaker, string text) { Speaker = speaker; Text = text; }
    }

    /// <summary>
    /// The order of the story scenes. The words themselves are in the string table (UiStrings).
    /// The final scene is the reveal: Berto's mother calls him while he slowly turns into the Bakunawa.
    /// It is a DRAFT written by the programmer from the author's outline, for the author to rewrite
    /// (see docs/STORY.md).
    /// </summary>
    public static class StoryScript
    {
        public static readonly StoryLine[] FinalScene =
        {
            new StoryLine(K.SpeakerMother, K.StoryFinal01),
            new StoryLine(K.SpeakerBerto,  K.StoryFinal02),
            new StoryLine(K.SpeakerMother, K.StoryFinal03),
            new StoryLine(null,            K.StoryFinal04),
            new StoryLine(K.SpeakerMother, K.StoryFinal05),
            new StoryLine(K.SpeakerBerto,  K.StoryFinal06),
            new StoryLine(null,            K.StoryFinal07),
            new StoryLine(K.SpeakerMother, K.StoryFinal08),
            new StoryLine(null,            K.StoryFinal09),
            new StoryLine(null,            K.StoryFinal10),
            new StoryLine(null,            K.StoryFinal11),
        };

        /// <summary>
        /// The start of the game: Lola Sari's voice over a black screen. All dialogue.
        /// Also a DRAFT for the author to rewrite. It must not reveal the twist.
        /// </summary>
        public static readonly StoryLine[] OpeningScene =
        {
            new StoryLine(K.SpeakerLola, K.StoryOpening01),
            new StoryLine(K.SpeakerLola, K.StoryOpening02),
            new StoryLine(K.SpeakerLola, K.StoryOpening03),
            new StoryLine(K.SpeakerLola, K.StoryOpening04),
            new StoryLine(K.SpeakerLola, K.StoryOpening05),
        };

        /// <summary>Endless Night: after the 50th banished monster, Berto becomes human again. A DRAFT.</summary>
        public static readonly StoryLine[] EndlessWinScene =
        {
            new StoryLine(null,            K.EndlessWin01),
            new StoryLine(null,            K.EndlessWin02),
            new StoryLine(null,            K.EndlessWin03),
            new StoryLine(K.SpeakerMother, K.EndlessWin04),
            new StoryLine(K.SpeakerBerto,  K.EndlessWin05),
            new StoryLine(null,            K.EndlessWin06),
        };
    }
}
