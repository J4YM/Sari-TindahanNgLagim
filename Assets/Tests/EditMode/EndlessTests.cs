using NUnit.Framework;
using Tindahan.Game;
using Tindahan.Loc;
using Tindahan.Save;

namespace Tindahan.Tests
{
    /// <summary>Endless Night (banish 50 monsters to become human again) and the opening scene.</summary>
    public class EndlessTests
    {
        // ---- the goal ----

        [Test]
        public void TheGoal_IsFiftyBanishedMonsters()
        {
            Assert.AreEqual(50, EndlessRules.BanishGoal);
            Assert.IsFalse(EndlessRules.IsGoalReached(0));
            Assert.IsFalse(EndlessRules.IsGoalReached(49));
            Assert.IsTrue(EndlessRules.IsGoalReached(50));
            Assert.IsTrue(EndlessRules.IsGoalReached(51));
        }

        [Test]
        public void SurvivingANight_GivesALifeBack_ButNeverAboveTheStartingLives()
        {
            Assert.AreEqual(2, EndlessRules.LivesAfterNight(1));
            Assert.AreEqual(3, EndlessRules.LivesAfterNight(2));
            Assert.AreEqual(3, EndlessRules.LivesAfterNight(3));   // already full
        }

        [Test]
        public void TheSecretEnding_NeedsEveryHeart()
        {
            Assert.IsTrue(EndlessRules.EarnsSecretEnding(3));
            Assert.IsFalse(EndlessRules.EarnsSecretEnding(2));
            Assert.IsFalse(EndlessRules.EarnsSecretEnding(1));
        }

        [Test]
        public void OldSavesWithNoMode_CountAsStoryRuns()
        {
            Assert.IsFalse(EndlessRules.IsEndless(null));
            Assert.IsFalse(EndlessRules.IsEndless(""));
            Assert.IsFalse(EndlessRules.IsEndless(EndlessRules.ModeStory));
            Assert.IsTrue(EndlessRules.IsEndless(EndlessRules.ModeEndless));
        }

        // ---- the run mode in the save ----

        [Test]
        public void ARun_RemembersItsMode()
        {
            using (var service = new SaveService(":memory:"))
            {
                PlayerRow player = service.GetOrCreatePlayer("pc", "fil");

                RunRow story = service.StartRun(player.player_id);
                Assert.AreEqual("story", service.GetRun(story.run_id).mode);

                RunRow endless = service.StartRun(player.player_id, EndlessRules.ModeEndless);
                Assert.AreEqual("endless", service.GetRun(endless.run_id).mode);
                Assert.AreEqual("endless", service.LoadLatestRun(player.player_id).mode);   // Continue picks it up
            }
        }

        [Test]
        public void BanishedMonsters_AddUpAcrossTheNightsOfARun()
        {
            using (var service = new SaveService(":memory:"))
            {
                PlayerRow player = service.GetOrCreatePlayer("pc", "fil");
                RunRow run = service.StartRun(player.player_id, EndlessRules.ModeEndless);

                int total = 0;
                foreach (int caught in new[] { 12, 9, 14 })
                {
                    NightResultRow night = service.StartNight(run.run_id, "n");
                    night.anomalies_caught = caught;
                    night.completed = true;
                    service.EndNight(night, run);
                }
                foreach (NightResultRow n in service.GetNightResults(run.run_id)) total += n.anomalies_caught;

                Assert.AreEqual(35, total);
                Assert.IsFalse(EndlessRules.IsGoalReached(total));
                Assert.IsTrue(EndlessRules.IsGoalReached(total + 15));
            }
        }

        // ---- the scenes ----

        [Test]
        public void TheOpening_IsLolaSarisVoiceAlone()
        {
            Assert.GreaterOrEqual(StoryScript.OpeningScene.Length, 3);
            foreach (StoryLine line in StoryScript.OpeningScene)
                Assert.AreEqual(K.SpeakerLola, line.Speaker, "The opening is all her dialogue, over a black screen.");
        }

        [Test]
        public void EveryLineOfTheOpeningAndTheHumanAgainScene_HasTextInBothLanguages()
        {
            UiText.Initialize();
            foreach (StoryLine[] scene in new[] { StoryScript.OpeningScene, StoryScript.EndlessWinScene })
            {
                foreach (string language in new[] { UiText.Filipino, UiText.English })
                {
                    foreach (StoryLine line in scene)
                    {
                        string text = UiText.GetIn(language, line.Text);
                        Assert.IsNotEmpty(text, language + " / " + line.Text);
                        StringAssert.DoesNotContain("No translation found", text, language + " / " + line.Text);
                        if (line.Speaker != null)
                            StringAssert.DoesNotContain("No translation found", UiText.GetIn(language, line.Speaker));
                    }
                }
            }
        }
    }
}
