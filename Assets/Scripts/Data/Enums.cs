// Shared enums for the static game content (see the ERD plan).
// Keep the order stable: Unity saves enums as numbers in .asset files.
namespace Tindahan.Data
{
    /// <summary>What kind of clue a tell is.</summary>
    public enum TellType { Visual, Audio, Smell, Behavior, Dialogue, Order, Payment }

    /// <summary>Which player tool can confirm a tell.</summary>
    public enum DetectTool { None, Mirror, Flashlight, Shadow, Garlic, Salt, MoneyCheck }

    /// <summary>What the player must use to make a creature leave (Nights 4-5).</summary>
    public enum CounterTool { None, Salt, Garlic, InsideOutShirt }

    public enum DenominationKind { Coin, Bill }

    /// <summary>Which kind of math a night focuses on.</summary>
    public enum MathMode { Add, Multiply, Tingi, Mixed }

    /// <summary>When a customer says a line.</summary>
    public enum DialogueContext { Greet, Order, Haggle, Pay, Refused, Served, Reveal }

    public enum AgeGroup { Child, Teen, Adult, Elder }
}
