using System.Text;
using Tindahan.Data;
using Tindahan.Loc;

namespace Tindahan.Bestiary
{
    /// <summary>
    /// The words shown for a bestiary entry, in the current language. A locked entry reveals nothing,
    /// not even its tells. The creature's lore and the tell descriptions are content stored on the
    /// CreatureSO and TellSO assets (English for now); everything around them comes from the string table.
    /// </summary>
    public static class BestiaryText
    {
        public static string ListLabel(BestiaryEntry entry) =>
            entry.Unlocked ? entry.Creature.creatureName : "???";

        public static string Describe(BestiaryEntry entry) =>
            entry.Unlocked ? DescribeUnlocked(entry) : UiText.Get(K.BestiaryLocked);

        private static string DescribeUnlocked(BestiaryEntry entry)
        {
            CreatureSO c = entry.Creature;
            var sb = new StringBuilder();

            sb.AppendLine(UiText.Get(K.BestiaryHeader, c.creatureName, c.regionOrigin));
            sb.AppendLine(UiText.Get(K.BestiaryStats, c.threatLevel, entry.TimesCaught));
            sb.AppendLine();
            sb.AppendLine(c.loreSummary);
            sb.AppendLine();

            sb.AppendLine(UiText.Get(K.BestiaryTellsHeading));
            foreach (CreatureTell ct in c.tells)
            {
                if (ct.tell == null) continue;
                sb.AppendLine(UiText.Get(K.BestiaryTellLine, ct.tell.description, ToolLabel(ct.tell.detectTool)));
            }

            sb.AppendLine();
            sb.Append(UiText.Get(K.BestiaryCounter, CounterLabel(c.counterTool)));
            return sb.ToString();
        }

        public static string ToolLabel(DetectTool tool)
        {
            switch (tool)
            {
                case DetectTool.Mirror: return UiText.Get(K.ToolMirror);
                case DetectTool.Flashlight: return UiText.Get(K.ToolFlashlight);
                case DetectTool.Shadow: return UiText.Get(K.ToolShadow);
                case DetectTool.Garlic: return UiText.Get(K.ToolGarlic);
                case DetectTool.Salt: return UiText.Get(K.ToolSalt);
                case DetectTool.MoneyCheck: return UiText.Get(K.ToolMoney);
                default: return UiText.Get(K.ToolNone);
            }
        }

        public static string CounterLabel(CounterTool counter)
        {
            switch (counter)
            {
                case CounterTool.Salt: return UiText.Get(K.CounterSalt);
                case CounterTool.Garlic: return UiText.Get(K.CounterGarlic);
                case CounterTool.InsideOutShirt: return UiText.Get(K.CounterShirt);
                default: return UiText.Get(K.CounterNone);
            }
        }
    }
}
