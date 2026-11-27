using System.Collections.Generic;
using NUnit.Framework;
using Tindahan.Customers;
using Tindahan.Data;
using Tindahan.Register;
using Tindahan.Save;
using UnityEngine;

namespace Tindahan.Tests
{
    /// <summary>The scared children: the story's only hint before the end. No sale, no penalty, never a normal customer.</summary>
    public class ScaredKidTests
    {
        private readonly List<Object> created = new List<Object>();

        [TearDown]
        public void Cleanup()
        {
            foreach (Object o in created) if (o != null) Object.DestroyImmediate(o);
            created.Clear();
        }

        private CustomerTemplateSO Template(string name, bool scared)
        {
            var t = ScriptableObject.CreateInstance<CustomerTemplateSO>();
            t.displayName = name; t.runsAwayScared = scared; t.patienceSec = 30;
            created.Add(t);
            return t;
        }

        private NightSO Night(int no, int customers)
        {
            var n = ScriptableObject.CreateInstance<NightSO>();
            n.nightNo = no; n.customerCount = customers; n.anomalyRatio = 0f; n.maxItemsPerOrder = 2;
            created.Add(n);
            return n;
        }

        private ContentDatabase Database(params CustomerTemplateSO[] templates)
        {
            var db = ScriptableObject.CreateInstance<ContentDatabase>();
            db.customerTemplates.AddRange(templates);
            created.Add(db);
            return db;
        }

        [Test]
        public void Night1_HasNoScaredKid()
        {
            CustomerTemplateSO human = Template("Human", false);
            CustomerTemplateSO kid = Template("Kid", true);
            List<CustomerTemplateSO> plan = NightPlanner.Plan(Night(1, 6), Database(human, kid), new HashSet<TellSO>(), new System.Random(1));

            Assert.AreEqual(6, plan.Count);
            Assert.IsFalse(plan.Contains(kid));
        }

        [Test]
        public void FromNight2_ExactlyOneScaredKidIsAdded_OnTopOfTheCustomerCount()
        {
            CustomerTemplateSO human = Template("Human", false);
            CustomerTemplateSO kid = Template("Kid", true);

            for (int seed = 0; seed < 20; seed++)
            {
                List<CustomerTemplateSO> plan = NightPlanner.Plan(Night(3, 6), Database(human, kid), new HashSet<TellSO>(), new System.Random(seed));
                Assert.AreEqual(7, plan.Count);                          // 6 customers + the kid
                Assert.AreEqual(1, plan.FindAll(t => t == kid).Count);
            }
        }

        [Test]
        public void TheScaredKid_NeverCountsAsARegularHuman()
        {
            // If only the scared kid exists, there are no regular humans to fill the night with.
            CustomerTemplateSO kid = Template("Kid", true);
            List<CustomerTemplateSO> plan = NightPlanner.Plan(Night(2, 4), Database(kid), new HashSet<TellSO>(), new System.Random(1));

            Assert.AreEqual(1, plan.FindAll(t => t == kid).Count);       // appears once, not four times
        }

        [Test]
        public void Night2Onwards_NoScaredKidTemplate_PlansNormally()
        {
            CustomerTemplateSO human = Template("Human", false);
            List<CustomerTemplateSO> plan = NightPlanner.Plan(Night(4, 5), Database(human), new HashSet<TellSO>(), new System.Random(1));
            Assert.AreEqual(5, plan.Count);
        }

        [Test]
        public void ACustomerFromAScaredTemplate_KnowsItIsScared()
        {
            var go = new GameObject("Kid");
            try
            {
                var customer = go.AddComponent<Customer>();
                customer.Init(Template("Kid", true), Night(2, 5), new Order(), new MoneyTray());
                Assert.IsTrue(customer.IsScared);

                var normal = new GameObject("Normal").AddComponent<Customer>();
                normal.Init(Template("Human", false), Night(2, 5), new Order(), new MoneyTray());
                Assert.IsFalse(normal.IsScared);
                Object.DestroyImmediate(normal.gameObject);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void AFledVisit_IsSavedAsFled_WithNoSale()
        {
            using (var service = new SaveService(":memory:"))
            {
                PlayerRow player = service.GetOrCreatePlayer("pc", "fil");
                RunRow run = service.StartRun(player.player_id);
                NightResultRow night = service.StartNight(run.run_id, "n");

                var record = new VisitRecord { Template = Template("Kid", true), Decision = Decision.Fled };
                VisitRows rows = SaveMapper.Map(record, night.result_id);
                service.SaveVisit(rows.Visit, rows.Sale, rows.Items, rows.Pieces, rows.Skills);

                CustomerVisitRow visit = service.GetVisits(night.result_id)[0];
                Assert.AreEqual("fled", visit.decision);
                Assert.IsFalse(visit.was_anomaly);
                Assert.IsNull(service.GetSale(visit.visit_id));
            }
        }
    }
}
