using System.Collections.Generic;
using Tindahan.Data;

namespace Tindahan.Customers
{
    /// <summary>What happened when the player used one tool on the customer.</summary>
    public class InspectionResult
    {
        public DetectTool Tool { get; }
        /// <summary>False if the tool could not be used (out of battery or stock).</summary>
        public bool WasUsed { get; }
        public IReadOnlyList<TellSO> Revealed { get; }
        public bool FoundSomething => Revealed.Count > 0;

        public InspectionResult(DetectTool tool, bool wasUsed, IReadOnlyList<TellSO> revealed)
        {
            Tool = tool;
            WasUsed = wasUsed;
            Revealed = revealed;
        }
    }
}
