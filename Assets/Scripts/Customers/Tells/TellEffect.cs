using Tindahan.Data;
using UnityEngine;

namespace Tindahan.Customers
{
    /// <summary>
    /// Base class for tell components. The default rule: the tell is revealed when the player uses
    /// the tool named in TellSO.detectTool. Tells with detectTool = None are never revealed by a tool
    /// (red herrings, and passive tells the player must notice alone).
    /// Child classes override only what is different.
    /// </summary>
    public abstract class TellEffect : MonoBehaviour, ITellEffect
    {
        public TellSO Tell { get; private set; }
        protected Customer Customer { get; private set; }
        public bool Revealed { get; private set; }

        public void Setup(TellSO tell, Customer customer)
        {
            Tell = tell;
            Customer = customer;
        }

        public virtual void ApplyPassive(int subtlety) { }

        public bool OnInspected(DetectTool tool)
        {
            if (Tell == null || Tell.detectTool == DetectTool.None || tool != Tell.detectTool) return false;
            if (!CanReveal()) return false;

            Revealed = true;
            OnRevealed();
            return true;
        }

        /// <summary>Extra condition on top of "the right tool was used".</summary>
        protected virtual bool CanReveal() => true;

        /// <summary>What the player sees or hears when the tell is revealed.</summary>
        protected virtual void OnRevealed() { }
    }
}
