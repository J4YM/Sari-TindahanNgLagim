using System.Collections.Generic;
using NUnit.Framework;
using Tindahan.Customers;
using Tindahan.Data;
using Tindahan.Register;
using UnityEngine;

namespace Tindahan.Tests
{
    /// <summary>
    /// Tests for the fairness rules, night planning, order generation and outcome rules.
    /// Everything is built in memory, so no seed assets are needed.
    /// </summary>
    public class CustomerTests
    {
        private readonly List<Object> created = new List<Object>();

        [TearDown]
        public void Cleanup()
        {
            foreach (Object o in created) if (o != null) Object.DestroyImmediate(o);
            created.Clear();
        }

        // ---- builders ----

        private T Make<T>() where T : ScriptableObject
        {
            T so = ScriptableObject.CreateInstance<T>();
            created.Add(so);
            return so;
        }

        private TellSO Tell(string name, DetectTool tool, TellType type = TellType.Visual)
        {
            var t = Make<TellSO>();
            t.name = name; t.detectTool = tool; t.tellType = type;
            return t;
        }

        private CreatureSO Creature(string name, params TellSO[] tells)
        {
            var c = Make<CreatureSO>();
            c.creatureName = name;
            foreach (TellSO t in tells) c.tells.Add(new CreatureTell { tell = t });
            return c;
        }

        private CustomerTemplateSO Template(string name, CreatureSO creature = null, TellSO redHerring = null)
        {
            var t = Make<CustomerTemplateSO>();
            t.displayName = name; t.creature = creature; t.redHerringTell = redHerring; t.patienceSec = 30;
            return t;
        }

        private ProductSO Product(int price, bool tingi = false, int deposit = 0, int unlock = 1)
        {
            var p = Make<ProductSO>();
            p.productName = "P" + price; p.priceCentavos = price; p.isTingi = tingi;
            p.depositCentavos = deposit; p.unlockNight = unlock;
            return p;
        }

        private DenominationSO Denom(int value, DenominationKind kind, bool legal = true)
        {
            var d = Make<DenominationSO>();
            d.valueCentavos = value; d.kind = kind; d.isLegal = legal; d.label = Money.Format(value);
            return d;
        }

        private NightSO Night(int no, int customers, float ratio, int maxItems, MathMode mode)
        {
            var n = Make<NightSO>();
            n.nightNo = no; n.customerCount = customers; n.anomalyRatio = ratio;
            n.maxItemsPerOrder = maxItems; n.mathMode = mode;
            return n;
        }

        // ---- fairness rule 1 and 3: monsters ----

        [Test]
        public void Monster_WithNoConfirmableTell_IsUnfair()
        {
            CreatureSO ghost = Creature("Ghost", Tell("Quiet", DetectTool.None));
            Assert.IsFalse(FairnessRules.IsMonsterFair(ghost, new HashSet<TellSO>(), out string why));
            StringAssert.Contains("rule 1", why);
        }

        [Test]
        public void Monster_WithConfirmableTellNotTaught_IsUnfair()
        {
            TellSO noReflection = Tell("NoReflection", DetectTool.Mirror);
            CreatureSO lady = Creature("White Lady", noReflection);
            Assert.IsFalse(FairnessRules.IsMonsterFair(lady, new HashSet<TellSO>(), out string why));
            StringAssert.Contains("rule 3", why);
        }

        [Test]
        public void Monster_WithConfirmableTellTaught_IsFair()
        {
            TellSO noReflection = Tell("NoReflection", DetectTool.Mirror);
            CreatureSO lady = Creature("White Lady", noReflection);
            Assert.IsTrue(FairnessRules.IsMonsterFair(lady, new HashSet<TellSO> { noReflection }, out _));
        }

        [Test]
        public void Monster_TaughtOnlyAnUnconfirmableTell_IsUnfair()
        {
            // The player was taught the hoof sound, but no tool confirms it, and the shadow tell was not taught.
            TellSO hoof = Tell("HoofSteps", DetectTool.None, TellType.Audio);
            TellSO shadow = Tell("HoofShadow", DetectTool.Shadow);
            CreatureSO tikbalang = Creature("Tikbalang", hoof, shadow);
            Assert.IsFalse(FairnessRules.IsMonsterFair(tikbalang, new HashSet<TellSO> { hoof }, out _));
        }

        // ---- fairness rule 2: humans ----

        [Test]
        public void Human_RedHerringWithoutTool_IsFair()
        {
            CustomerTemplateSO tambay = Template("Tambay", redHerring: Tell("Bloodshot", DetectTool.None));
            Assert.IsTrue(FairnessRules.IsHumanFair(tambay, out _));
        }

        [Test]
        public void Human_RedHerringConfirmedByATool_IsUnfair()
        {
            CustomerTemplateSO tambay = Template("Tambay", redHerring: Tell("NoShadow", DetectTool.Shadow));
            Assert.IsFalse(FairnessRules.IsHumanFair(tambay, out string why));
            StringAssert.Contains("rule 2", why);
        }

        // ---- night planning ----

        private ContentDatabase DatabaseWith(params CustomerTemplateSO[] templates)
        {
            var db = Make<ContentDatabase>();
            db.customerTemplates.AddRange(templates);
            return db;
        }

        [Test]
        public void Plan_HasRightCount_AndOnlyFairMonsters()
        {
            TellSO noReflection = Tell("NoReflection", DetectTool.Mirror);
            TellSO hoofShadow = Tell("HoofShadow", DetectTool.Shadow);
            CustomerTemplateSO human = Template("Aling Nena");
            CustomerTemplateSO lady = Template("Lady", Creature("White Lady", noReflection));
            CustomerTemplateSO tikbalang = Template("Tall man", Creature("Tikbalang", hoofShadow));
            ContentDatabase db = DatabaseWith(human, lady, tikbalang);

            NightSO night = Night(1, 10, 0.3f, 2, MathMode.Add);
            var taught = new HashSet<TellSO> { noReflection }; // Tikbalang's tell was not taught

            List<CustomerTemplateSO> plan = NightPlanner.Plan(night, db, taught, new System.Random(1));

            Assert.AreEqual(10, plan.Count);
            Assert.AreEqual(3, plan.FindAll(t => t.IsMonster).Count);       // 30% of 10
            Assert.IsFalse(plan.Contains(tikbalang));                       // not taught yet, so never planned
        }

        [Test]
        public void Plan_UsesAuthoredSpawns_WhenTheNightHasThem()
        {
            CustomerTemplateSO a = Template("A");
            CustomerTemplateSO b = Template("B");
            NightSO night = Night(1, 10, 0.3f, 2, MathMode.Add);
            night.spawns.Add(new NightSpawn { template = b });
            night.spawns.Add(new NightSpawn { template = a });

            List<CustomerTemplateSO> plan = NightPlanner.Plan(night, DatabaseWith(a, b), new HashSet<TellSO>(), new System.Random(1));

            CollectionAssert.AreEqual(new[] { b, a }, plan);
        }

        [Test]
        public void Plan_WithNoFairMonsters_UsesOnlyHumans()
        {
            CustomerTemplateSO human = Template("Aling Nena");
            NightSO night = Night(1, 6, 0.5f, 2, MathMode.Add);
            List<CustomerTemplateSO> plan = NightPlanner.Plan(night, DatabaseWith(human), new HashSet<TellSO>(), new System.Random(1));
            Assert.AreEqual(6, plan.Count);
            Assert.IsTrue(plan.TrueForAll(t => !t.IsMonster));
        }

        [Test]
        public void TaughtTells_CollectsRulesUpToTheNight()
        {
            TellSO one = Tell("One", DetectTool.Mirror);
            TellSO two = Tell("Two", DetectTool.Shadow);
            NightSO n1 = Night(1, 5, 0.2f, 2, MathMode.Add);
            NightSO n2 = Night(2, 5, 0.2f, 2, MathMode.Add);
            n1.rules.Add(new NightRule { taughtTell = one });
            n2.rules.Add(new NightRule { taughtTell = two });
            var db = Make<ContentDatabase>();
            db.nights.Add(n1); db.nights.Add(n2);

            HashSet<TellSO> night1 = NightPlanner.TaughtTells(db, 1);
            HashSet<TellSO> night2 = NightPlanner.TaughtTells(db, 2);

            Assert.IsTrue(night1.Contains(one) && !night1.Contains(two));
            Assert.IsTrue(night2.Contains(one) && night2.Contains(two));
        }

        // ---- orders and payment ----

        [Test]
        public void Order_RespectsMaxItems_AndSkipsLockedProducts()
        {
            var products = new List<ProductSO> { Product(500), Product(700), Product(900), Product(1100, unlock: 3) };
            NightSO night = Night(1, 5, 0, 2, MathMode.Add);

            for (int seed = 0; seed < 30; seed++)
            {
                Order order = OrderGenerator.Generate(night, null, products, new System.Random(seed));
                Assert.LessOrEqual(order.Lines.Count, 2);
                foreach (OrderLine line in order.Lines)
                {
                    Assert.AreEqual(1, line.Qty);               // Add mode: one of each
                    Assert.AreNotEqual(1100, line.UnitPrice);   // unlocks on night 3
                }
            }
        }

        [Test]
        public void Order_MultiplyMode_UsesQuantitiesOfTwoOrMore()
        {
            var products = new List<ProductSO> { Product(300, tingi: true) };
            NightSO night = Night(2, 5, 0, 1, MathMode.Multiply);
            for (int seed = 0; seed < 20; seed++)
            {
                Order order = OrderGenerator.Generate(night, null, products, new System.Random(seed));
                Assert.GreaterOrEqual(order.Lines[0].Qty, 2);
            }
        }

        [Test]
        public void Order_IsNull_WhenNothingIsUnlocked()
        {
            var products = new List<ProductSO> { Product(500, unlock: 4) };
            Assert.IsNull(OrderGenerator.Generate(Night(1, 5, 0, 2, MathMode.Add), null, products, new System.Random(1)));
        }

        [Test]
        public void Payment_Human_UsesSmallestLegalBillThatCovers()
        {
            var denoms = new List<DenominationSO>
            {
                Denom(2000, DenominationKind.Bill), Denom(5000, DenominationKind.Bill), Denom(10000, DenominationKind.Bill)
            };
            MoneyTray tray = OrderGenerator.BuildPayment(3750, Template("Human"), denoms, new System.Random(1));
            Assert.AreEqual(5000, tray.TotalCentavos);
            Assert.IsFalse(tray.HasIllegalMoney);
        }

        [Test]
        public void Payment_BiggerThanEveryBill_StacksBills()
        {
            var denoms = new List<DenominationSO> { Denom(10000, DenominationKind.Bill) };
            MoneyTray tray = OrderGenerator.BuildPayment(25000, Template("Human"), denoms, new System.Random(1));
            Assert.GreaterOrEqual(tray.TotalCentavos, 25000);
        }

        [Test]
        public void Payment_MonsterWithPaymentTell_HandsOverIllegalMoney()
        {
            TellSO oldCoin = Tell("OldCentavo", DetectTool.MoneyCheck, TellType.Payment);
            CustomerTemplateSO duwende = Template("Duwende", Creature("Duwende", oldCoin));
            var denoms = new List<DenominationSO>
            {
                Denom(5000, DenominationKind.Bill), Denom(100, DenominationKind.Coin, legal: false)
            };
            MoneyTray tray = OrderGenerator.BuildPayment(800, duwende, denoms, new System.Random(1));
            Assert.IsTrue(tray.HasIllegalMoney);
            Assert.GreaterOrEqual(tray.TotalCentavos, 800);
        }

        // ---- outcome rules (plan rules 4 and 8) ----

        [Test]
        public void ServingAMonster_CostsALife()
        {
            var state = new NightState();
            state.Reset(3, 5);
            state.ServedMonster();
            Assert.AreEqual(2, state.Lives);
            Assert.AreEqual(1, state.AnomaliesServed);
            Assert.IsFalse(state.IsGameOver);
        }

        [Test]
        public void LosingAllLives_IsGameOver()
        {
            var state = new NightState();
            state.Reset(1, 5);
            state.ServedMonster();
            Assert.IsTrue(state.IsGameOver);
        }

        [Test]
        public void RefusingAHuman_CostsReputation_NotLives()
        {
            var state = new NightState();
            state.Reset(3, 5);
            state.RefusedHuman();
            Assert.AreEqual(4, state.Reputation);
            Assert.AreEqual(3, state.Lives);
        }

        [Test]
        public void RefusingAMonster_UnlocksBestiaryOnlyTheFirstTime()
        {
            var state = new NightState();
            state.Reset(3, 5);
            CreatureSO aswang = Creature("Aswang");

            Assert.IsTrue(state.RefusedMonster(aswang));   // first refusal unlocks
            Assert.IsFalse(state.RefusedMonster(aswang));  // second does not
            Assert.IsTrue(state.IsUnlocked(aswang));
            Assert.AreEqual(2, state.AnomaliesCaught);
        }

        [Test]
        public void Sale_AddsWhatWasPaidMinusChangeGiven()
        {
            var state = new NightState();
            state.Reset(3, 5);

            var order = new Order();
            order.Add(Product(750), 5);                                   // P37.50
            MoneyTray tendered = new MoneyTray();
            tendered.Add(Denom(10000, DenominationKind.Bill));            // paid P100
            var session = new RegisterSession(order, tendered);
            session.SubmitTotal(3750);
            SaleResult sale = session.GiveChange(6250, 5f);               // exact change

            state.AddSale(sale);
            Assert.AreEqual(3750, state.CashCentavos);

            // Giving P1 too much change costs the store P1.
            var order2 = new Order();
            order2.Add(Product(750), 5);
            var session2 = new RegisterSession(order2, tendered);
            session2.SubmitTotal(3750);
            state.AddSale(session2.GiveChange(6350, 5f));
            Assert.AreEqual(3750 + 3650, state.CashCentavos);
        }

        // ---- the factory and tells ----

        [Test]
        public void Factory_BuildsMonsterWithTells_AndMirrorRevealsIt()
        {
            TellSO noReflection = Tell("NoReflection", DetectTool.Mirror);
            CustomerTemplateSO lady = Template("Lady", Creature("White Lady", noReflection));
            lady.archetype = Make<ArchetypeSO>();

            var db = Make<ContentDatabase>();
            db.products.Add(Product(500));
            db.denominations.Add(Denom(10000, DenominationKind.Bill));
            NightSO night = Night(1, 5, 0.2f, 2, MathMode.Add);

            Customer customer = CustomerFactory.Create(lady, night, db,
                new HashSet<TellSO> { noReflection }, new System.Random(1), Vector3.zero);
            try
            {
                Assert.IsNotNull(customer);
                Assert.IsTrue(customer.IsMonster);
                Assert.IsFalse(customer.ReflectionVisible);              // MirrorTell set it

                InspectionResult wrongTool = customer.Inspect(DetectTool.Garlic);
                Assert.IsFalse(wrongTool.FoundSomething);                // only the matching tool reveals

                InspectionResult mirror = customer.Inspect(DetectTool.Mirror);
                Assert.IsTrue(mirror.FoundSomething);
                CollectionAssert.Contains(customer.ToolsUsed, DetectTool.Mirror);
            }
            finally
            {
                if (customer != null) Object.DestroyImmediate(customer.gameObject);
            }
        }

        [Test]
        public void Factory_RefusesAnUntaughtMonster()
        {
            TellSO noReflection = Tell("NoReflection", DetectTool.Mirror);
            CustomerTemplateSO lady = Template("Lady", Creature("White Lady", noReflection));
            var db = Make<ContentDatabase>();
            db.products.Add(Product(500));
            db.denominations.Add(Denom(10000, DenominationKind.Bill));

            UnityEngine.TestTools.LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("unfair"));
            Customer customer = CustomerFactory.Create(lady, Night(1, 5, 0.2f, 2, MathMode.Add), db,
                new HashSet<TellSO>(), new System.Random(1), Vector3.zero);
            Assert.IsNull(customer);
        }

        [Test]
        public void MoneyCheck_OnlyRevealsRealIllegalMoney()
        {
            TellSO oldCoin = Tell("OldCentavo", DetectTool.MoneyCheck, TellType.Payment);
            CustomerTemplateSO duwende = Template("Duwende", Creature("Duwende", oldCoin));
            duwende.archetype = Make<ArchetypeSO>();

            var db = Make<ContentDatabase>();
            db.products.Add(Product(500));
            db.denominations.Add(Denom(10000, DenominationKind.Bill));
            db.denominations.Add(Denom(100, DenominationKind.Coin, legal: false));

            Customer customer = CustomerFactory.Create(duwende, Night(1, 5, 0.2f, 2, MathMode.Add), db,
                new HashSet<TellSO> { oldCoin }, new System.Random(1), Vector3.zero);
            try
            {
                Assert.IsTrue(customer.Tendered.HasIllegalMoney);
                Assert.IsTrue(customer.Inspect(DetectTool.MoneyCheck).FoundSomething);
            }
            finally
            {
                if (customer != null) Object.DestroyImmediate(customer.gameObject);
            }
        }
    }
}
