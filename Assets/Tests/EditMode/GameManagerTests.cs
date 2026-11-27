using System.Collections.Generic;
using NUnit.Framework;
using Tindahan.Customers;
using Tindahan.Data;
using Tindahan.Game;
using Tindahan.Save;
using UnityEngine;

namespace Tindahan.Tests
{
    /// <summary>Tests for ending selection, restoring a saved run, and the run queries the menu and manager use.</summary>
    public class GameManagerTests
    {
        private readonly List<Object> created = new List<Object>();
        private SaveService service;

        [SetUp]
        public void SetUp() => service = new SaveService(":memory:");

        [TearDown]
        public void TearDown()
        {
            service.Dispose();
            foreach (Object o in created) if (o != null) Object.DestroyImmediate(o);
            created.Clear();
        }

        private EndingSO Ending(string name, int minLives, float minAccuracy)
        {
            var e = ScriptableObject.CreateInstance<EndingSO>();
            e.endingName = name; e.minLives = minLives; e.minAccuracy = minAccuracy;
            created.Add(e);
            return e;
        }

        // The seed endings: Good (2 lives, 80%), Bad (1 life, 0%), Secret (3 lives, 95%).
        private List<EndingSO> SeedEndings() => new List<EndingSO>
        {
            Ending("Good", 2, 80f), Ending("Bad", 1, 0f), Ending("Secret", 3, 95f)
        };

        // ---- ending selection ----

        [Test]
        public void Ending_PerfectRun_IsTheSecretEnding()
        {
            Assert.AreEqual("Secret", EndingSelector.Choose(SeedEndings(), 3, 98).endingName);
        }

        [Test]
        public void Ending_GoodLivesAndAccuracy_IsTheGoodEnding()
        {
            Assert.AreEqual("Good", EndingSelector.Choose(SeedEndings(), 2, 85).endingName);
            Assert.AreEqual("Good", EndingSelector.Choose(SeedEndings(), 3, 90).endingName); // 3 lives but not 95%
        }

        [Test]
        public void Ending_BarelySurvived_IsTheBadEnding()
        {
            Assert.AreEqual("Bad", EndingSelector.Choose(SeedEndings(), 1, 100).endingName); // 1 life
            Assert.AreEqual("Bad", EndingSelector.Choose(SeedEndings(), 3, 40).endingName);  // sloppy math
        }

        [Test]
        public void Ending_IsNull_WhenNothingMatches()
        {
            Assert.IsNull(EndingSelector.Choose(SeedEndings(), 0, 100));
            Assert.IsNull(EndingSelector.Choose(new List<EndingSO>(), 3, 100));
        }

        [Test]
        public void Ending_OrderInTheListDoesNotMatter()
        {
            var reversed = SeedEndings();
            reversed.Reverse();
            Assert.AreEqual("Secret", EndingSelector.Choose(reversed, 3, 98).endingName);
        }

        // ---- NightState restore ----

        [Test]
        public void Restore_PutsBackLivesReputationAndCash_WithZeroCounters()
        {
            var state = new NightState();
            state.Reset(3, 5);
            state.ServedMonster();                  // counters are non-zero before restoring
            state.Restore(2, 4, 7750);

            Assert.AreEqual(2, state.Lives);
            Assert.AreEqual(4, state.Reputation);
            Assert.AreEqual(7750, state.CashCentavos);
            Assert.AreEqual(0, state.AnomaliesServed);
        }

        [Test]
        public void RestoreUnlocked_MeansLaterRefusalsDoNotUnlockAgain()
        {
            var creature = ScriptableObject.CreateInstance<CreatureSO>();
            created.Add(creature);

            var state = new NightState();
            state.Reset(3, 5);
            state.RestoreUnlocked(new[] { creature });

            Assert.IsTrue(state.IsUnlocked(creature));
            Assert.IsFalse(state.RefusedMonster(creature));   // already in the bestiary
        }

        // ---- run queries ----

        [Test]
        public void NewGame_AbandonsTheRunInProgress()
        {
            PlayerRow player = service.GetOrCreatePlayer("pc", "fil");
            RunRow first = service.StartRun(player.player_id);

            service.AbandonActiveRuns(player.player_id);
            Assert.IsNull(service.LoadLatestRun(player.player_id));   // Continue would be disabled
            Assert.AreEqual("abandoned", service.GetRun(first.run_id).status);

            RunRow second = service.StartRun(player.player_id);
            Assert.AreEqual(second.run_id, service.LoadLatestRun(player.player_id).run_id);
        }

        [Test]
        public void RunAccuracy_AveragesOnlyFinishedNights()
        {
            PlayerRow player = service.GetOrCreatePlayer("pc", "fil");
            RunRow run = service.StartRun(player.player_id);

            Assert.AreEqual(100.0, service.GetRunAccuracy(run.run_id), 0.001);   // nothing played yet

            AddNight(run, accuracy: 100, completed: true);
            AddNight(run, accuracy: 60, completed: true);
            AddNight(run, accuracy: 0, completed: false);                          // the lost night does not count

            Assert.AreEqual(80.0, service.GetRunAccuracy(run.run_id), 0.001);
            Assert.AreEqual(3, service.GetNightResults(run.run_id).Count);
        }

        private void AddNight(RunRow run, double accuracy, bool completed)
        {
            NightResultRow night = service.StartNight(run.run_id, "n");
            night.accuracy_pct = accuracy;
            night.completed = completed;
            service.EndNight(night, run);
        }

        [Test]
        public void Bestiary_ReturnsUnlockedGuids_AndCountsLaterCatches()
        {
            PlayerRow player = service.GetOrCreatePlayer("pc", "fil");
            service.UnlockBestiary(player.player_id, "aswang");

            service.CountCatch(player.player_id, "aswang");
            service.CountCatch(player.player_id, "kapre");   // locked: ignored, not added

            CollectionAssert.AreEqual(new[] { "aswang" }, service.GetUnlockedCreatureGuids(player.player_id));
            Assert.IsFalse(service.IsUnlocked(player.player_id, "kapre"));
        }

        [Test]
        public void Language_IsSavedWithThePlayer()
        {
            PlayerRow player = service.GetOrCreatePlayer("pc", "fil");
            player.language = "en";
            service.UpdatePlayer(player);

            Assert.AreEqual("en", service.GetOrCreatePlayer("pc", "fil").language);
        }
    }
}
