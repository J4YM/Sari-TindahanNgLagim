using NUnit.Framework;
using Tindahan.Customers;

namespace Tindahan.Tests
{
    /// <summary>Tests for the end-of-night suki bonus and penalty.</summary>
    public class SukiTests
    {
        [Test]
        public void TheStartingReputation_ChangesNothing()
        {
            Assert.AreEqual(0, SukiRules.Adjustment(5, 10000));
        }

        [Test]
        public void EachPoint_IsFivePesos_UpToThirty()
        {
            Assert.AreEqual(1000, SukiRules.Adjustment(7, 10000));
            Assert.AreEqual(-1000, SukiRules.Adjustment(3, 10000));
            Assert.AreEqual(3000, SukiRules.Adjustment(40, 10000));
            Assert.AreEqual(-3000, SukiRules.Adjustment(-40, 10000));
        }

        [Test]
        public void APenalty_NeverCreatesADebt()
        {
            Assert.AreEqual(-300, SukiRules.Adjustment(3, 300));
            Assert.AreEqual(0, SukiRules.Adjustment(3, 0));
            Assert.AreEqual(0, SukiRules.Adjustment(3, -200));   // already short from wrong change
        }

        [Test]
        public void TheNightState_AppliesItToTheCash()
        {
            var state = new NightState();
            state.Restore(3, 7, 2000);
            Assert.AreEqual(1000, state.ApplySuki(humansRefusedTonight: 1));
            Assert.AreEqual(3000, state.CashCentavos);
            Assert.AreEqual(1000, state.SukiCentavos);
        }

        [Test]
        public void ANightWithNoHumanTurnedAway_EarnsAPoint_BeforeThePayout()
        {
            var state = new NightState();
            state.Restore(3, 5, 0);
            Assert.AreEqual(500, state.ApplySuki(humansRefusedTonight: 0));
            Assert.AreEqual(6, state.Reputation);
            Assert.AreEqual(500, state.CashCentavos);
        }
    }
}
