using System.Collections.Generic;
using Tindahan.Data;
using Tindahan.Loc;

namespace Tindahan.Customers
{
    /// <summary>
    /// Picks and words a "kutob" (gut feeling) hint. A hint names a TOOL to try but never says "monster".
    /// For a monster it points at a tool that really confirms one of its taught tells.
    /// For a human it points at a random taught tool, so a hint alone never proves anything.
    /// </summary>
    public static class KutobHints
    {
        public static DetectTool Pick(Customer customer, ICollection<TellSO> taught, System.Random rng)
        {
            var tools = new List<DetectTool>();

            if (customer.IsMonster)
            {
                // Prefer a taught tell the player has not revealed yet.
                foreach (CreatureTell ct in customer.Template.creature.tells)
                {
                    if (!IsUsable(ct.tell, taught)) continue;
                    if (!customer.RevealedTells.Contains(ct.tell)) tools.Add(ct.tell.detectTool);
                }
                if (tools.Count == 0)
                    foreach (CreatureTell ct in customer.Template.creature.tells)
                        if (IsUsable(ct.tell, taught)) tools.Add(ct.tell.detectTool);
            }
            else
            {
                // Humans get a believable hint toward any tool the player already knows about.
                foreach (TellSO t in taught)
                    if (IsUsable(t, taught) && !tools.Contains(t.detectTool)) tools.Add(t.detectTool);
            }

            return tools.Count == 0 ? DetectTool.None : tools[rng.Next(tools.Count)];
        }

        private static bool IsUsable(TellSO tell, ICollection<TellSO> taught) =>
            tell != null && tell.detectTool != DetectTool.None && taught.Contains(tell);

        /// <summary>The hint in the current language. Each wording is a key in the "UI" table.</summary>
        public static string Text(DetectTool tool)
        {
            switch (tool)
            {
                case DetectTool.Mirror: return UiText.Get(K.HintMirror);
                case DetectTool.Flashlight: return UiText.Get(K.HintFlashlight);
                case DetectTool.Shadow: return UiText.Get(K.HintShadow);
                case DetectTool.Garlic: return UiText.Get(K.HintGarlic);
                case DetectTool.Salt: return UiText.Get(K.HintSalt);
                case DetectTool.MoneyCheck: return UiText.Get(K.HintMoney);
                default: return UiText.Get(K.HintNone);
            }
        }
    }
}
