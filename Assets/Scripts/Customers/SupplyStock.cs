using System.Collections.Generic;
using Tindahan.Data;

namespace Tindahan.Customers
{
    /// <summary>
    /// How many uses of each supply the player has left (flashlight, garlic, salt). One battery is two
    /// flashlight uses, so everything is counted in uses. Plain C# so it can be unit tested.
    /// The other tools (mirror, bulb shadow, money check) are free and never run out.
    /// </summary>
    public class SupplyStock
    {
        private readonly Dictionary<DetectTool, int> uses = new Dictionary<DetectTool, int>();

        public static bool IsSupply(DetectTool tool) =>
            tool == DetectTool.Flashlight || tool == DetectTool.Garlic || tool == DetectTool.Salt;

        public int Uses(DetectTool tool) => uses.TryGetValue(tool, out int left) ? left : 0;

        public bool Has(DetectTool tool) => !IsSupply(tool) || Uses(tool) > 0;

        public void Set(DetectTool tool, int count) => uses[tool] = count < 0 ? 0 : count;

        public void Add(DetectTool tool, int count) => Set(tool, Uses(tool) + count);

        /// <summary>Takes one use. False if there was none left.</summary>
        public bool Consume(DetectTool tool)
        {
            if (!IsSupply(tool)) return true;
            if (Uses(tool) <= 0) return false;
            Set(tool, Uses(tool) - 1);
            return true;
        }
    }
}
