using System.Collections.Generic;
using NUnit.Framework;
using Tindahan.Customers;
using Tindahan.Data;
using UnityEngine;

namespace Tindahan.Tests
{
    /// <summary>Tests for buying more of a supply that ran out in the middle of a night.</summary>
    public class RestockTests
    {
        private readonly List<Object> created = new List<Object>();
        private SupplySO battery;
        private SupplyStock stock;
        private NightState state;

        [SetUp]
        public void SetUp()
        {
            battery = ScriptableObject.CreateInstance<SupplySO>();
            battery.tool = DetectTool.Flashlight; battery.priceCentavos = 1500; battery.usesPerPurchase = 2;
            created.Add(battery);
            stock = new SupplyStock();
            state = new NightState();
            state.Restore(3, 5, 10000);
        }

        [TearDown]
        public void Cleanup()
        {
            foreach (Object o in created) if (o != null) Object.DestroyImmediate(o);
            created.Clear();
        }

        [Test]
        public void RunOut_CanBuyThreeTimesANight_ThenNoMore()
        {
            for (int i = 0; i < 3; i++)
            {
                Assert.IsTrue(state.Restock.TryBuy(state, stock, battery), "purchase " + (i + 1));
                Assert.AreEqual(2, stock.Uses(DetectTool.Flashlight));
                stock.Set(DetectTool.Flashlight, 0);   // used up again
            }
            Assert.IsFalse(state.Restock.TryBuy(state, stock, battery));
            Assert.AreEqual(10000 - 3 * 1500, state.CashCentavos);
            Assert.AreEqual(4500, state.Restock.SpentCentavos);
        }

        [Test]
        public void StillHaveSome_CannotBuy()
        {
            stock.Set(DetectTool.Flashlight, 1);
            Assert.IsFalse(state.Restock.TryBuy(state, stock, battery));
            Assert.AreEqual(10000, state.CashCentavos);
        }

        [Test]
        public void NotEnoughCash_ChangesNothing_AndUsesNoPurchase()
        {
            state.Restore(3, 5, 1000);
            Assert.IsFalse(state.Restock.TryBuy(state, stock, battery));
            Assert.AreEqual(1000, state.CashCentavos);
            Assert.AreEqual(3, state.Restock.Left(DetectTool.Flashlight));
        }

        [Test]
        public void ANewNight_OrALoadedRun_GivesThreeAgain()
        {
            state.Restock.TryBuy(state, stock, battery);
            state.Restock.Reset();
            Assert.AreEqual(3, state.Restock.Left(DetectTool.Flashlight));
            Assert.AreEqual(0, state.Restock.SpentCentavos);

            stock.Set(DetectTool.Flashlight, 0);
            state.Restock.TryBuy(state, stock, battery);
            state.Restore(3, 5, 10000);
            Assert.AreEqual(3, state.Restock.Left(DetectTool.Flashlight));
        }

        [Test]
        public void EachItem_HasItsOwnThree()
        {
            state.Restock.TryBuy(state, stock, battery);
            Assert.AreEqual(2, state.Restock.Left(DetectTool.Flashlight));
            Assert.AreEqual(3, state.Restock.Left(DetectTool.Salt));
        }
    }
}
