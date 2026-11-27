using System.Collections.Generic;
using NUnit.Framework;
using Tindahan.Customers;
using Tindahan.Data;
using Tindahan.Loc;
using UnityEngine;

namespace Tindahan.Tests
{
    /// <summary>Tests for naming creatures (Kilalanin), the Nights 4-5 counters and the kutob hints.</summary>
    public class IdentificationTests
    {
        private readonly List<Object> created = new List<Object>();

        [TearDown]
        public void Cleanup()
        {
            foreach (Object o in created) if (o != null) Object.DestroyImmediate(o);
            created.Clear();
        }

        private T Make<T>() where T : ScriptableObject
        {
            T so = ScriptableObject.CreateInstance<T>();
            created.Add(so);
            return so;
        }

        private TellSO Tell(string name, DetectTool tool)
        {
            var t = Make<TellSO>();
            t.name = name; t.detectTool = tool;
            return t;
        }

        private CreatureSO Creature(string name, CounterTool counter, params TellSO[] tells)
        {
            var c = Make<CreatureSO>();
            c.creatureName = name; c.counterTool = counter;
            foreach (TellSO t in tells) c.tells.Add(new CreatureTell { tell = t });
            return c;
        }

        private CustomerTemplateSO Template(CreatureSO creature = null)
        {
            var t = Make<CustomerTemplateSO>();
            t.displayName = "Test"; t.creature = creature; t.patienceSec = 30;
            return t;
        }

        private NightSO Night(int no, bool idRequired = false)
        {
            var n = Make<NightSO>();
            n.nightNo = no; n.idRequired = idRequired;
            return n;
        }

        // ---- id_correct (plan rule 9) ----

        [Test]
        public void IdCorrect_IsNull_WhenThePlayerDidNotGuess()
        {
            CustomerTemplateSO aswang = Template(Creature("Aswang", CounterTool.None));
            Assert.IsNull(IdentificationRules.Evaluate(aswang, null));
        }

        [Test]
        public void IdCorrect_IsTrue_ForTheRightCreature_AndFalseForTheWrongOne()
        {
            CreatureSO aswang = Creature("Aswang", CounterTool.None);
            CreatureSO kapre = Creature("Kapre", CounterTool.None);
            CustomerTemplateSO template = Template(aswang);

            Assert.AreEqual(true, IdentificationRules.Evaluate(template, aswang));
            Assert.AreEqual(false, IdentificationRules.Evaluate(template, kapre));
        }

        [Test]
        public void IdCorrect_IsFalse_WhenNamingACreatureForAHuman()
        {
            Assert.AreEqual(false, IdentificationRules.Evaluate(Template(), Creature("Aswang", CounterTool.None)));
        }

        [Test]
        public void Naming_IsOnlyAvailableFromNight3()
        {
            Assert.IsFalse(IdentificationRules.IsAvailable(Night(1)));
            Assert.IsFalse(IdentificationRules.IsAvailable(Night(2)));
            Assert.IsTrue(IdentificationRules.IsAvailable(Night(3)));
            Assert.IsTrue(IdentificationRules.IsAvailable(Night(5)));
        }

        // ---- refusal outcomes (plan rules 5 and 10) ----

        [Test]
        public void Refusing_AHuman_IsHumanRefused()
        {
            Assert.AreEqual(RefusalOutcome.HumanRefused,
                RefusalRules.Resolve(Night(4, true), Template(), false, null));
        }

        [Test]
        public void Nights1And2_RefusingAMonster_LeavesQuietly()
        {
            CustomerTemplateSO lady = Template(Creature("White Lady", CounterTool.None));
            Assert.AreEqual(RefusalOutcome.MonsterLeftQuietly, RefusalRules.Resolve(Night(1), lady, false, null));
        }

        [Test]
        public void Night3_SkippedOrWrongName_LeavesAngry()
        {
            CustomerTemplateSO kapre = Template(Creature("Kapre", CounterTool.None));
            Assert.AreEqual(RefusalOutcome.MonsterLeftAngry, RefusalRules.Resolve(Night(3), kapre, false, null));
            Assert.AreEqual(RefusalOutcome.MonsterLeftAngry, RefusalRules.Resolve(Night(3), kapre, false, false));
        }

        [Test]
        public void Night3_CorrectName_LeavesQuietly()
        {
            CustomerTemplateSO kapre = Template(Creature("Kapre", CounterTool.None));
            Assert.AreEqual(RefusalOutcome.MonsterLeftQuietly, RefusalRules.Resolve(Night(3), kapre, false, true));
        }

        [Test]
        public void IdRequiredNight_CreatureWithCounter_StaysUntilCountered()
        {
            CustomerTemplateSO manananggal = Template(Creature("Manananggal", CounterTool.Salt));
            NightSO night4 = Night(4, idRequired: true);

            Assert.AreEqual(RefusalOutcome.MonsterStays, RefusalRules.Resolve(night4, manananggal, false, true));
            Assert.AreEqual(RefusalOutcome.MonsterLeftQuietly, RefusalRules.Resolve(night4, manananggal, true, true));
            Assert.AreEqual(RefusalOutcome.MonsterLeftAngry, RefusalRules.Resolve(night4, manananggal, true, null));
        }

        [Test]
        public void IdRequiredNight_CreatureWithoutCounter_DoesNotStay()
        {
            CustomerTemplateSO kapre = Template(Creature("Kapre", CounterTool.None));
            Assert.AreEqual(RefusalOutcome.MonsterLeftQuietly,
                RefusalRules.Resolve(Night(4, true), kapre, false, true));
        }

        [Test]
        public void CounterNeverRequired_OnNightsWithoutIdRequired()
        {
            CustomerTemplateSO manananggal = Template(Creature("Manananggal", CounterTool.Salt));
            Assert.AreNotEqual(RefusalOutcome.MonsterStays, RefusalRules.Resolve(Night(3), manananggal, false, true));
        }

        // ---- NightState: bonus, attack, angry ----

        [Test]
        public void CorrectIdentification_PaysBonusAndReputation()
        {
            var state = new NightState();
            state.Reset(3, 5);
            state.AwardIdentification(IdentificationRules.BonusCentavos, IdentificationRules.BonusReputation);
            Assert.AreEqual(IdentificationRules.BonusCentavos, state.CashCentavos);
            Assert.AreEqual(6, state.Reputation);
            Assert.AreEqual(1, state.IdentifiedCount);
        }

        [Test]
        public void MonsterAttack_CostsALife_WithoutCountingAsServed()
        {
            var state = new NightState();
            state.Reset(3, 5);
            state.MonsterAttack();
            Assert.AreEqual(2, state.Lives);
            Assert.AreEqual(0, state.AnomaliesServed);
        }

        [Test]
        public void AngryCreature_IsRemembered()
        {
            var state = new NightState();
            state.Reset(3, 5);
            CreatureSO sigbin = Creature("Sigbin", CounterTool.None);
            state.MarkAngry(sigbin);
            Assert.IsTrue(state.IsAngry(sigbin));
        }

        [Test]
        public void RefusingWithoutUnlock_StillCountsAsCaught()
        {
            var state = new NightState();
            state.Reset(3, 5);
            CreatureSO kapre = Creature("Kapre", CounterTool.None);
            state.RefusedMonsterNoUnlock();
            Assert.AreEqual(1, state.AnomaliesCaught);
            Assert.IsFalse(state.IsUnlocked(kapre));
        }

        // ---- kutob hints ----

        // Builds a live Customer for a template without going through the factory.
        private Customer MakeCustomer(CustomerTemplateSO template)
        {
            var go = new GameObject("TestCustomer");
            var customer = go.AddComponent<Customer>();
            customer.Init(template, Night(1), new Tindahan.Register.Order(), new Tindahan.Register.MoneyTray());
            return customer;
        }

        [Test]
        public void Hint_ForAMonster_PointsAtATaughtConfirmableTool()
        {
            TellSO noReflection = Tell("NoReflection", DetectTool.Mirror);
            TellSO noShadow = Tell("NoShadow", DetectTool.Shadow);
            TellSO babyCry = Tell("BabyCry", DetectTool.None);
            CreatureSO tiyanak = Creature("Tiyanak", CounterTool.None, babyCry, noShadow);
            Customer customer = MakeCustomer(Template(tiyanak));
            try
            {
                // Only the shadow tell was taught, so the hint can only name the bulb.
                var taught = new HashSet<TellSO> { noShadow, noReflection };
                for (int seed = 0; seed < 20; seed++)
                    Assert.AreEqual(DetectTool.Shadow, KutobHints.Pick(customer, taught, new System.Random(seed)));
            }
            finally { Object.DestroyImmediate(customer.gameObject); }
        }

        [Test]
        public void Hint_ForAMonster_PrefersATellNotYetRevealed()
        {
            TellSO eyeReflection = Tell("EyeReflection", DetectTool.Flashlight);
            TellSO noShadow = Tell("NoShadow", DetectTool.Shadow);
            CreatureSO creature = Creature("Mixed", CounterTool.None, eyeReflection, noShadow);
            Customer customer = MakeCustomer(Template(creature));
            try
            {
                customer.RevealedTells.Add(eyeReflection);
                var taught = new HashSet<TellSO> { eyeReflection, noShadow };
                Assert.AreEqual(DetectTool.Shadow, KutobHints.Pick(customer, taught, new System.Random(1)));
            }
            finally { Object.DestroyImmediate(customer.gameObject); }
        }

        [Test]
        public void Hint_ForAHuman_OnlyNamesTaughtTools()
        {
            TellSO noReflection = Tell("NoReflection", DetectTool.Mirror);
            Customer customer = MakeCustomer(Template());
            try
            {
                var taught = new HashSet<TellSO> { noReflection };
                for (int seed = 0; seed < 10; seed++)
                    Assert.AreEqual(DetectTool.Mirror, KutobHints.Pick(customer, taught, new System.Random(seed)));
            }
            finally { Object.DestroyImmediate(customer.gameObject); }
        }

        [Test]
        public void Hint_WithNothingTaught_IsNone()
        {
            Customer customer = MakeCustomer(Template());
            try
            {
                Assert.AreEqual(DetectTool.None, KutobHints.Pick(customer, new HashSet<TellSO>(), new System.Random(1)));
            }
            finally { Object.DestroyImmediate(customer.gameObject); }
        }

        [Test]
        public void HintText_NamesATool_ButNeverSaysMonster()
        {
            foreach (string language in new[] { "fil", "en" })
            {
                using (UiText.UseLanguage(language))
                {
                    foreach (DetectTool tool in System.Enum.GetValues(typeof(DetectTool)))
                    {
                        string text = KutobHints.Text(tool);
                        Assert.IsNotEmpty(text);
                        StringAssert.DoesNotContain("monster", text.ToLower());
                        StringAssert.DoesNotContain("halimaw", text.ToLower());
                        StringAssert.DoesNotContain("No translation found", text);   // a missing key shows this
                    }
                }
            }
        }
    }
}
