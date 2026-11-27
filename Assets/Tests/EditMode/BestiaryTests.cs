using System.Collections.Generic;
using NUnit.Framework;
using Tindahan.Bestiary;
using Tindahan.Data;
using Tindahan.Loc;
using Tindahan.Save;
using UnityEngine;

namespace Tindahan.Tests
{
    /// <summary>Tests for what the bestiary shows: locked entries hide everything, unlocked ones show the page.</summary>
    public class BestiaryTests
    {
        private readonly List<Object> created = new List<Object>();

        private System.IDisposable language;

        // The page text is checked in English; the language is restored after each test.
        [SetUp]
        public void SetUp() => language = UiText.UseLanguage("en");

        [TearDown]
        public void Cleanup()
        {
            language?.Dispose();
            foreach (Object o in created) if (o != null) Object.DestroyImmediate(o);
            created.Clear();
        }

        private TellSO Tell(string description, DetectTool tool)
        {
            var t = ScriptableObject.CreateInstance<TellSO>();
            t.description = description; t.detectTool = tool;
            created.Add(t);
            return t;
        }

        private CreatureSO Creature(string name, params TellSO[] tells)
        {
            var c = ScriptableObject.CreateInstance<CreatureSO>();
            c.EnsureGuid();
            c.creatureName = name; c.regionOrigin = "Visayas"; c.threatLevel = 4;
            c.loreSummary = "Lore of " + name + ".";
            foreach (TellSO t in tells) c.tells.Add(new CreatureTell { tell = t });
            created.Add(c);
            return c;
        }

        private static BestiaryUnlockRow Unlock(CreatureSO c, int times) =>
            new BestiaryUnlockRow { creature_guid = c.Guid, times_caught = times };

        // ---- entries ----

        [Test]
        public void Entries_AreUnlockedOnlyForCreaturesInTheSave()
        {
            language?.Dispose();
            CreatureSO aswang = Creature("Aswang");
            CreatureSO kapre = Creature("Kapre");

            var entries = BestiaryBuilder.Build(new[] { kapre, aswang }, new[] { Unlock(kapre, 3) });

            Assert.AreEqual(2, entries.Count);
            Assert.AreEqual("Aswang", entries[0].Creature.creatureName);   // sorted by name
            Assert.IsFalse(entries[0].Unlocked);
            Assert.IsTrue(entries[1].Unlocked);
            Assert.AreEqual(3, entries[1].TimesCaught);
            Assert.AreEqual(1, BestiaryBuilder.CountUnlocked(entries));
        }

        [Test]
        public void Entries_IgnoreUnlockRowsForUnknownCreatures()
        {
            language?.Dispose();
            CreatureSO aswang = Creature("Aswang");
            var entries = BestiaryBuilder.Build(new[] { aswang }, new[] { new BestiaryUnlockRow { creature_guid = "gone", times_caught = 9 } });
            Assert.IsFalse(entries[0].Unlocked);
        }

        // ---- text ----

        [Test]
        public void LockedEntry_ShowsQuestionMarks_AndRevealsNothing()
        {
            language?.Dispose();
            TellSO secret = Tell("Reflection is upside-down in its eyes", DetectTool.Flashlight);
            CreatureSO aswang = Creature("Aswang", secret);
            var entry = new BestiaryEntry(aswang, unlocked: false, timesCaught: 0);

            Assert.AreEqual("???", BestiaryText.ListLabel(entry));
            string page = BestiaryText.Describe(entry);
            StringAssert.DoesNotContain("Aswang", page);
            StringAssert.DoesNotContain("Lore of", page);
            StringAssert.DoesNotContain("upside-down", page);
            StringAssert.DoesNotContain("Visayas", page);
        }

        [Test]
        public void UnlockedEntry_ShowsLore_Tells_ToolAndCounter()
        {
            TellSO seam = Tell("A visible seam at the waist", DetectTool.None);
            TellSO flinch = Tell("Flinches at salt", DetectTool.Salt);
            CreatureSO manananggal = Creature("Manananggal", seam, flinch);
            manananggal.counterTool = CounterTool.Salt;
            var entry = new BestiaryEntry(manananggal, unlocked: true, timesCaught: 2);

            Assert.AreEqual("Manananggal", BestiaryText.ListLabel(entry));
            string page = BestiaryText.Describe(entry);
            StringAssert.Contains("Lore of Manananggal.", page);
            StringAssert.Contains("Visayas", page);
            StringAssert.Contains("4/5", page);                          // threat level
            StringAssert.Contains("Times caught: 2", page);
            StringAssert.Contains("A visible seam at the waist", page);
            StringAssert.Contains("Flinches at salt  [Salt]", page);
            StringAssert.Contains("no tool, just notice it", page);       // the seam has no tool
            StringAssert.Contains("Counter:</b> Salt", page);
        }

        [Test]
        public void Counter_ShowsNoneWhenTheCreatureHasNo()
        {
            language?.Dispose();
            var entry = new BestiaryEntry(Creature("Kapre"), unlocked: true, timesCaught: 1);
            StringAssert.Contains("none", BestiaryText.Describe(entry));
        }

        // ---- the save query the screen uses ----

        [Test]
        public void SaveService_ReturnsTheBestiaryRowsForThePlayer()
        {
            using (var service = new SaveService(":memory:"))
            {
                PlayerRow player = service.GetOrCreatePlayer("pc", "fil");
                service.UnlockBestiary(player.player_id, "aswang");
                service.UnlockBestiary(player.player_id, "kapre");
                service.CountCatch(player.player_id, "kapre");

                var rows = service.GetBestiaryUnlocks(player.player_id);
                Assert.AreEqual(2, rows.Count);
                Assert.AreEqual(2, rows.Find(r => r.creature_guid == "kapre").times_caught);
            }
        }
    }
}
