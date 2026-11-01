using Tindahan.Data;

namespace Tindahan.Customers
{
    /// <summary>
    /// One tell on one customer. Each tell is its own small component so tells can be
    /// mixed per creature without a giant if/else.
    /// </summary>
    public interface ITellEffect
    {
        /// <summary>The TellSO this effect plays.</summary>
        TellSO Tell { get; }

        /// <summary>Called once by CustomerFactory right after the component is added.</summary>
        void Setup(TellSO tell, Customer customer);

        /// <summary>Always-on part of the tell. subtlety: 1 = obvious, 5 = barely there.</summary>
        void ApplyPassive(int subtlety);

        /// <summary>The player used a tool on the customer. Returns true if this tell was revealed.</summary>
        bool OnInspected(DetectTool tool);
    }
}
