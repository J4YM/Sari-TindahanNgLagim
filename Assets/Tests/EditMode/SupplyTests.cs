using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Tindahan.Customers;
using Tindahan.Data;
using Tindahan.Save;
using UnityEditor;
using UnityEngine;

namespace Tindahan.Tests
{
    /// <summary>Tests for the supply shop: the supply assets, buying, using up and saving.</summary>
    public class SupplyTests
    {
        private readonly List<Object> created = new List<Object>();
        private SupplySO battery, salt;
        private SupplyStock stock;
        private NightState state;

        [SetUp]
        public void SetUp()
        {
            battery = Supply(DetectTool.Flashlight, price: 1500, uses: 2, minimum: 2, starting: 2);
            salt = Supply(DetectTool.Salt, price: 1000, uses: 2, minimum: 1, starting: 2);
            stock = new SupplyStock();
            state = new NightState();
        }

        [TearDown]
        public void Cleanup()
        {
            foreach (Object o in created) if (o != null) Object.DestroyImmediate(o);
            created.Clear();
        }

        private SupplySO Supply(DetectTool tool, int price, int uses, int minimum, int starting)
        {
            var s = ScriptableObject.CreateInstance<SupplySO>();
            s.tool = tool; s.priceCentavos = price; s.usesPerPurchase = uses;
            s.freeMinimumUses = minimum; s.startingUses = starting;
            s.EnsureGuid();
            created.Add(s);
            return s;
        }

        private static Dictionary<SupplySO, int> Basket(SupplySO a, int countA, SupplySO b = null, int countB = 0)
        {
            var basket = new Dictionary<SupplySO, int> { { a, countA } };
            if (b != null) basket.Add(b, countB);
            return basket;
        }

        // ---- saving (an in-memory database) ----

        [Test]
        public void SavePurchase_StoresCashAndUsesTogether()
        {
            using (var service = new SaveService(":memory:"))
            {
                RunRow run = service.StartRun(service.GetOrCreatePlayer("pc", "fil").player_id);
                run.cash_centavos = 6000;
                service.SavePurchase(run, new Dictionary<string, int> { { battery.Guid, 4 } });

                Assert.AreEqual(6000, service.GetRun(run.run_id).cash_centavos);
                Assert.AreEqual(4, service.GetStock(run.run_id, battery.Guid));
            }
        }

        [Test]
        public void EndNight_SavesUsesLeft_AndTheyReload()
        {
            using (var service = new SaveService(":memory:"))
            {
                RunRow run = service.StartRun(service.GetOrCreatePlayer("pc", "fil").player_id);
                NightResultRow night = service.StartNight(run.run_id, "night");
                stock.Set(DetectTool.Flashlight, 3);
                service.EndNight(night, run, SupplyRules.ToSave(stock, new[] { battery }));

                var loaded = new SupplyStock();
                SupplyRules.Load(loaded, new[] { battery }, guid => service.GetStock(run.run_id, guid));
                Assert.AreEqual(3, loaded.Uses(DetectTool.Flashlight));
            }
        }

        // ---- the assets in the project ----

        [TestCase(DetectTool.Flashlight, 1500, 2, 2, 2)]
        [TestCase(DetectTool.Garlic, 500, 1, 1, 2)]
        [TestCase(DetectTool.Salt, 1000, 2, 1, 2)]
        public void ProjectDatabase_HasTheSupply(DetectTool tool, int price, int uses, int minimum, int starting)
        {
            var db = AssetDatabase.LoadAssetAtPath<ContentDatabase>("Assets/Data/ContentDatabase.asset");
            SupplySO s = db.supplies.Find(x => x != null && x.tool == tool);
            Assert.IsNotNull(s, "Run Tindahan > Generate Seed Data");
            Assert.AreEqual(price, s.priceCentavos);
            Assert.AreEqual(uses, s.usesPerPurchase);
            Assert.AreEqual(minimum, s.freeMinimumUses);
            Assert.AreEqual(starting, s.startingUses);
            Assert.IsNotEmpty(s.Guid);
        }

        // ---- using up ----

        [Test]
        public void Consume_AtZero_ReturnsFalseAndStaysZero()
        {
            Assert.IsFalse(stock.Consume(DetectTool.Flashlight));
            Assert.AreEqual(0, stock.Uses(DetectTool.Flashlight));
            Assert.IsTrue(stock.Consume(DetectTool.Mirror));   // free tools never run out
        }

        [Test]
        public void TopUp_RaisesToTheMinimum_AndNeverAddsOnTop()
        {
            stock.Set(DetectTool.Salt, 5);
            SupplyRules.TopUp(stock, new[] { battery, salt });   // empty battery = an old save
            Assert.AreEqual(2, stock.Uses(DetectTool.Flashlight));
            Assert.AreEqual(5, stock.Uses(DetectTool.Salt));
        }

        [TestCase(4, 2)]    // Night 1
        [TestCase(6, 3)]
        [TestCase(8, 4)]
        [TestCase(10, 5)]
        [TestCase(12, 6)]   // Night 5 and Endless
        [TestCase(7, 4)]    // an odd count rounds up
        [TestCase(0, 2)]    // never below the fixed minimum
        public void TopUp_FreeFlashesGrowWithTheCustomers(int customers, int expected)
        {
            battery.freeShareOfCustomers = 0.5f;
            SupplyRules.TopUp(stock, new[] { battery, salt }, customers);
            Assert.AreEqual(expected, stock.Uses(DetectTool.Flashlight));
            Assert.AreEqual(1, stock.Uses(DetectTool.Salt));   // no share: stays at its fixed minimum
        }

        [Test]
        public void ProjectDatabase_OnlyTheBatteryGrowsWithTheCustomers()
        {
            var db = AssetDatabase.LoadAssetAtPath<ContentDatabase>("Assets/Data/ContentDatabase.asset");
            foreach (SupplySO s in db.supplies)
                Assert.AreEqual(s.tool == DetectTool.Flashlight ? 0.5f : 0f, s.freeShareOfCustomers, s.name);
        }

        [Test]
        public void GiveStarting_ReplacesWhateverWasThere()
        {
            stock.Set(DetectTool.Salt, 9);
            SupplyRules.GiveStarting(stock, new[] { battery, salt });
            Assert.AreEqual(2, stock.Uses(DetectTool.Flashlight));
            Assert.AreEqual(2, stock.Uses(DetectTool.Salt));
        }

        // ---- the tools ----

        [Test]
        public void Flashlight_WithNoCharge_IsNotUsed_ThenWorksTwiceWithOneBattery()
        {
            var go = new GameObject("test");
            created.Add(go);
            var spawner = go.AddComponent<CustomerSpawner>();
            var tools = go.AddComponent<InspectionTools>();
            var customer = go.AddComponent<Customer>();
            customer.State = CustomerState.Waiting;

            // These are private: the scene sets one and the spawner itself sets the other.
            typeof(InspectionTools).GetField("spawner", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(tools, spawner);
            typeof(CustomerSpawner).GetProperty("Current").SetValue(spawner, customer);

            tools.Stock.Set(DetectTool.Flashlight, 0);
            Assert.IsFalse(tools.Use(DetectTool.Flashlight).WasUsed);
            tools.Stock.Set(DetectTool.Flashlight, 2);
            Assert.IsTrue(tools.Use(DetectTool.Flashlight).WasUsed);
            Assert.IsTrue(tools.Use(DetectTool.Flashlight).WasUsed);
            Assert.IsFalse(tools.Use(DetectTool.Flashlight).WasUsed);
        }

        // ---- buying ----

        [Test]
        public void TryBuy_TakesCashAndAddsUses()
        {
            state.Restore(3, 5, 10000);
            Assert.IsTrue(SupplyRules.TryBuy(state, stock, Basket(battery, 2, salt, 1)));
            Assert.AreEqual(6000, state.CashCentavos);
            Assert.AreEqual(4, stock.Uses(DetectTool.Flashlight));
            Assert.AreEqual(2, stock.Uses(DetectTool.Salt));
        }

        [TestCase(1499)]
        [TestCase(0)]
        [TestCase(-500)]
        public void TryBuy_WithoutEnoughCash_ChangesNothing(int cash)
        {
            state.Restore(3, 5, cash);
            Assert.IsFalse(SupplyRules.TryBuy(state, stock, Basket(battery, 1)));
            Assert.AreEqual(cash, state.CashCentavos);
            Assert.AreEqual(0, stock.Uses(DetectTool.Flashlight));
            Assert.IsTrue(SupplyRules.TryBuy(state, stock, new Dictionary<SupplySO, int>()));   // buying nothing is fine
        }

        [Test]
        public void NegativeQuantities_CountAsZero()
        {
            state.Restore(3, 5, 10000);
            Assert.AreEqual(0, SupplyRules.BasketTotal(Basket(battery, -3)));
            Assert.IsTrue(SupplyRules.TryBuy(state, stock, Basket(battery, -3)));
            Assert.AreEqual(10000, state.CashCentavos);
            Assert.AreEqual(0, stock.Uses(DetectTool.Flashlight));
        }

        [TestCase(1, false, false)]
        [TestCase(2, false, true)]
        [TestCase(1, true, true)]
        public void ShopOpensBefore(int night, bool endless, bool expected) =>
            Assert.AreEqual(expected, SupplyRules.ShopOpensBefore(night, endless));
    }
}
