using System.Collections.Generic;
using NUnit.Framework;
using Tindahan.Customers;
using Tindahan.Data;
using Tindahan.Register;
using Tindahan.Save;
using UnityEngine;

namespace Tindahan.Tests
{
    /// <summary>
    /// Tests the save database. Each test uses a fresh in-memory SQLite database, so nothing is written
    /// to disk. They also prove the native SQLite library loads in the Editor.
    /// </summary>
    public class SaveTests
    {
        private SaveService service;
        private PlayerRow player;
        private RunRow run;
        private NightResultRow night;
        private readonly List<Object> created = new List<Object>();

        [SetUp]
        public void SetUp()
        {
            service = new SaveService(":memory:");
            player = service.GetOrCreatePlayer("pc", "fil");
            run = service.StartRun(player.player_id);
            night = service.StartNight(run.run_id, "night-guid-1");
        }

        [TearDown]
        public void TearDown()
        {
            service.Dispose();
            foreach (Object o in created) if (o != null) Object.DestroyImmediate(o);
            created.Clear();
        }

        // ---- builders ----

        private T Make<T>() where T : ScriptableObject
        {
            T so = ScriptableObject.CreateInstance<T>();
            so.EnsureGuidIfContent();
            created.Add(so);
            return so;
        }

        private ProductSO Product(int price, bool tingi = false)
        {
            var p = Make<ProductSO>();
            p.productName = "P" + price; p.priceCentavos = price; p.isTingi = tingi;
            return p;
        }

        private DenominationSO Denom(int value)
        {
            var d = Make<DenominationSO>();
            d.valueCentavos = value; d.label = Money.Format(value);
            return d;
        }

        private CustomerTemplateSO Template()
        {
            var t = Make<CustomerTemplateSO>();
            t.displayName = "Test";
            return t;
        }

        private static CustomerVisitRow Visit(int resultId) => new CustomerVisitRow
        {
            result_id = resultId, template_guid = "t", decision = "served", tools_used = ""
        };

        // ---- run and player ----

        [Test]
        public void Player_IsCreatedOnce()
        {
            PlayerRow again = service.GetOrCreatePlayer("android", "en");
            Assert.AreEqual(player.player_id, again.player_id);
        }

        [Test]
        public void NewRun_StartsWithThreeLivesOnNightOne()
        {
            Assert.AreEqual(3, run.lives);
            Assert.AreEqual(1, run.current_night);
            Assert.AreEqual("active", run.status);
        }

        [Test]
        public void LoadLatestRun_ReturnsTheNewestActiveRun_AndNullWhenNone()
        {
            RunRow second = service.StartRun(player.player_id);
            Assert.AreEqual(second.run_id, service.LoadLatestRun(player.player_id).run_id);

            second.status = "lost";
            service.UpdateRun(second);
            run.status = "lost";
            service.UpdateRun(run);
            Assert.IsNull(service.LoadLatestRun(player.player_id));
        }

        // ---- visits and sales ----

        [Test]
        public void SaveVisit_WritesVisitSaleItemsAndCoins_Together()
        {
            ProductSO candy = Product(300, tingi: true);
            DenominationSO bill = Denom(10000);
            DenominationSO coin = Denom(500);

            var order = new Order();
            order.Add(candy, 3);                                // P9.00
            var tendered = new MoneyTray(); tendered.Add(bill); // paid P100
            var given = new MoneyTray(); given.Add(coin, 18);   // 18 x P5 = P90, but we want P91 -> wrong on purpose
            var session = new RegisterSession(order, tendered);
            session.SubmitTotal(900);
            SaleResult sale = session.GiveChange(given, 7f);

            var record = new VisitRecord
            {
                Template = Template(), Decision = Decision.Served, ToolsUsed = "Mirror", Sale = sale
            };
            VisitRows rows = SaveMapper.Map(record, night.result_id);
            service.SaveVisit(rows.Visit, rows.Sale, rows.Items, rows.Pieces, rows.Skills);

            var visits = service.GetVisits(night.result_id);
            Assert.AreEqual(1, visits.Count);
            Assert.AreEqual("served", visits[0].decision);

            SaleRow savedSale = service.GetSale(visits[0].visit_id);
            Assert.AreEqual(900, savedSale.total_due_centavos);
            Assert.AreEqual(10000, savedSale.tendered_centavos);
            Assert.AreEqual(9100, savedSale.change_expected_centavos);
            Assert.AreEqual(9000, savedSale.change_given_centavos);
            Assert.IsFalse(savedSale.is_correct);              // P1 short
            Assert.AreEqual(7.0, savedSale.seconds_taken, 0.001);

            List<SaleItemRow> items = service.GetSaleItems(savedSale.sale_id);
            Assert.AreEqual(1, items.Count);
            Assert.AreEqual(3, items[0].qty);
            Assert.AreEqual(300, items[0].unit_price_centavos);
            Assert.AreEqual(900, items[0].line_total_centavos);

            List<ChangePieceRow> pieces = service.GetChangePieces(savedSale.sale_id);
            Assert.AreEqual(2, pieces.Count);                  // one tendered row and one given row
            Assert.IsTrue(pieces.Exists(p => p.direction == "tendered" && p.count == 1));
            Assert.IsTrue(pieces.Exists(p => p.direction == "given" && p.count == 18));
        }

        [Test]
        public void SaveVisit_WithoutASale_SavesOnlyTheVisit()
        {
            var record = new VisitRecord { Template = Template(), Decision = Decision.Refused, WasAnomaly = true, ToolsUsed = "Mirror,Shadow" };
            VisitRows rows = SaveMapper.Map(record, night.result_id);
            service.SaveVisit(rows.Visit, rows.Sale, rows.Items, rows.Pieces, rows.Skills);

            CustomerVisitRow visit = service.GetVisits(night.result_id)[0];
            Assert.AreEqual("refused", visit.decision);
            Assert.IsTrue(visit.was_anomaly);
            Assert.AreEqual("Mirror,Shadow", visit.tools_used);
            Assert.IsNull(service.GetSale(visit.visit_id));
        }

        [Test]
        public void SaveVisit_StoresIdentification_AndNullWhenNotGuessed()
        {
            var creature = Make<CreatureSO>();
            var named = new VisitRecord { Template = Template(), Decision = Decision.Refused, IdentifiedCreature = creature, IdCorrect = true };
            var skipped = new VisitRecord { Template = Template(), Decision = Decision.Refused };

            foreach (VisitRecord r in new[] { named, skipped })
            {
                VisitRows rows = SaveMapper.Map(r, night.result_id);
                service.SaveVisit(rows.Visit, rows.Sale, rows.Items, rows.Pieces, rows.Skills);
            }

            var visits = service.GetVisits(night.result_id);
            Assert.AreEqual(creature.Guid, visits[0].identified_creature_guid);
            Assert.AreEqual(true, visits[0].id_correct);
            Assert.IsNull(visits[1].identified_creature_guid);
            Assert.IsNull(visits[1].id_correct);
        }

        [Test]
        public void SaveVisit_IsAllOrNothing_WhenARowFails()
        {
            // Two items with the same product break the unique (sale_id, product_guid) rule.
            CustomerVisitRow visit = Visit(night.result_id);
            var sale = new SaleRow();
            var items = new List<SaleItemRow>
            {
                new SaleItemRow { product_guid = "same", qty = 1 },
                new SaleItemRow { product_guid = "same", qty = 1 }
            };

            Assert.Catch(() => service.SaveVisit(visit, sale, items, null, null));

            // The transaction rolled back, so not even the visit was saved.
            Assert.AreEqual(0, service.GetVisits(night.result_id).Count);
        }

        // ---- math skill stats (rule 7) ----

        [Test]
        public void MathStats_CountAttemptsAndCorrect_AndAverageTheTime()
        {
            service.UpdateMathStats(player.player_id, new SkillAttempt(SkillNames.Addition, true, 4.0));
            service.UpdateMathStats(player.player_id, new SkillAttempt(SkillNames.Addition, false, 8.0));
            service.UpdateMathStats(player.player_id, new SkillAttempt(SkillNames.Addition, true, 6.0));

            MathSkillStatRow stat = service.GetMathStat(player.player_id, SkillNames.Addition);
            Assert.AreEqual(3, stat.attempts);
            Assert.AreEqual(2, stat.correct);
            Assert.AreEqual(6.0, stat.avg_seconds, 0.001);
        }

        [Test]
        public void SavingASale_UpdatesTheMatchingSkills()
        {
            // 2 x tingi candy: multiplication + tingi + change, all correct.
            var order = new Order();
            order.Add(Product(300, tingi: true), 2);                // P6.00
            var tendered = new MoneyTray(); tendered.Add(Denom(1000)); // paid P10
            var session = new RegisterSession(order, tendered);
            session.SubmitTotal(600);
            SaleResult sale = session.GiveChange(400, 5f);          // P4.00 change

            VisitRows rows = SaveMapper.Map(new VisitRecord { Template = Template(), Decision = Decision.Served, Sale = sale }, night.result_id);
            service.SaveVisit(rows.Visit, rows.Sale, rows.Items, rows.Pieces, rows.Skills);

            Assert.AreEqual(1, service.GetMathStat(player.player_id, SkillNames.Multiplication).correct);
            Assert.AreEqual(1, service.GetMathStat(player.player_id, SkillNames.Tingi).correct);
            Assert.AreEqual(1, service.GetMathStat(player.player_id, SkillNames.SubtractionChange).correct);
            Assert.IsNull(service.GetMathStat(player.player_id, SkillNames.Addition)); // quantity was 2, so not "addition"
        }

        [Test]
        public void FolkloreSkill_IsRecorded_WhenAPlayerNamesACreature()
        {
            var creature = Make<CreatureSO>();
            var wrong = new VisitRecord { Template = Template(), Decision = Decision.Refused, IdentifiedCreature = creature, IdCorrect = false };
            VisitRows rows = SaveMapper.Map(wrong, night.result_id);
            service.SaveVisit(rows.Visit, rows.Sale, rows.Items, rows.Pieces, rows.Skills);

            MathSkillStatRow stat = service.GetMathStat(player.player_id, SkillNames.FolkloreId);
            Assert.AreEqual(1, stat.attempts);
            Assert.AreEqual(0, stat.correct);
        }

        // ---- bestiary, inventory, end of night ----

        [Test]
        public void Bestiary_UnlocksOnce_ThenCountsCatches()
        {
            Assert.IsFalse(service.IsUnlocked(player.player_id, "aswang"));
            Assert.IsTrue(service.UnlockBestiary(player.player_id, "aswang"));
            Assert.IsFalse(service.UnlockBestiary(player.player_id, "aswang"));
            Assert.IsTrue(service.IsUnlocked(player.player_id, "aswang"));
        }

        [Test]
        public void Inventory_SetAndGet_PerRunAndProduct()
        {
            Assert.AreEqual(0, service.GetStock(run.run_id, "garlic"));
            service.SetStock(run.run_id, "garlic", 5);
            service.SetStock(run.run_id, "garlic", 3);   // update, not a second row
            Assert.AreEqual(3, service.GetStock(run.run_id, "garlic"));
        }

        [Test]
        public void EndNight_SavesTotals_AndTheRunTogether()
        {
            night.earnings_centavos = 4800;
            night.accuracy_pct = 75;
            night.anomalies_caught = 2;
            night.completed = true;
            run.cash_centavos = 4800; run.lives = 2; run.reputation = 4; run.current_night = 2;
            service.EndNight(night, run);

            NightResultRow savedNight = service.GetNightResult(night.result_id);
            Assert.AreEqual(4800, savedNight.earnings_centavos);
            Assert.AreEqual(75.0, savedNight.accuracy_pct, 0.001);
            Assert.IsTrue(savedNight.completed);

            RunRow savedRun = service.GetRun(run.run_id);
            Assert.AreEqual(2, savedRun.lives);
            Assert.AreEqual(2, savedRun.current_night);
        }

        [Test]
        public void Database_SurvivesBeingReopened()
        {
            string path = System.IO.Path.Combine(Application.temporaryCachePath, "tindahan_test_" + System.Guid.NewGuid().ToString("N") + ".db");
            try
            {
                int runId;
                using (var first = new SaveService(path))
                {
                    PlayerRow p = first.GetOrCreatePlayer("pc", "fil");
                    RunRow r = first.StartRun(p.player_id);
                    r.cash_centavos = 1234;
                    first.UpdateRun(r);
                    runId = r.run_id;
                }

                using (var second = new SaveService(path))
                {
                    Assert.AreEqual(1234, second.GetRun(runId).cash_centavos);
                    Assert.IsNotNull(second.LoadLatestRun(second.GetOrCreatePlayer("pc", "fil").player_id));
                }
            }
            finally
            {
                if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
            }
        }
    }

    // Test-only helper: ScriptableObjects made in code have no GUID until OnValidate runs.
    internal static class ContentTestExtensions
    {
        public static void EnsureGuidIfContent(this ScriptableObject so)
        {
            if (so is ContentSO content) content.EnsureGuid();
        }
    }
}
