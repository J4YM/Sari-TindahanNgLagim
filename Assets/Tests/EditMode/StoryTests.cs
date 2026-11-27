using System.Collections.Generic;
using NUnit.Framework;
using Tindahan.Data;
using Tindahan.Loc;
using Tindahan.Save;

namespace Tindahan.Tests
{
    /// <summary>Tests for the story pieces: Lola Sari's notes, the last scene, and the Endless Night teaser unlock.</summary>
    public class StoryTests
    {
        // ---- Lola Sari's notes (the night rules) ----

        [Test]
        public void Note_UsesTheRequestedLanguage()
        {
            var rule = new NightRule { textFil = "Tingnan ang salamin.", textEn = "Check the mirror." };
            Assert.AreEqual("Tingnan ang salamin.", rule.GetText("fil"));
            Assert.AreEqual("Check the mirror.", rule.GetText("en"));
        }

        [Test]
        public void Note_FallsBackToTheOtherLanguage_WhenOneIsMissing()
        {
            var onlyEnglish = new NightRule { textEn = "Trust no one." };
            var onlyFilipino = new NightRule { textFil = "Huwag magtiwala sa kahit sino." };
            Assert.AreEqual("Trust no one.", onlyEnglish.GetText("fil"));
            Assert.AreEqual("Huwag magtiwala sa kahit sino.", onlyFilipino.GetText("en"));
        }

        // ---- the last scene ----

        [Test]
        public void FinalScene_HasLines_AndOnlyKnownSpeakers()
        {
            Assert.GreaterOrEqual(StoryScript.FinalScene.Length, 5);
            foreach (StoryLine line in StoryScript.FinalScene)
            {
                Assert.IsNotNull(line.Text);
                // null = narration; otherwise Berto's mother or Berto.
                Assert.IsTrue(line.Speaker == null || line.Speaker == K.SpeakerMother || line.Speaker == K.SpeakerBerto);
            }
        }

        [Test]
        public void FinalScene_EveryLineHasRealTextInBothLanguages()
        {
            UiText.Initialize();
            foreach (string language in new[] { UiText.Filipino, UiText.English })
            {
                foreach (StoryLine line in StoryScript.FinalScene)
                {
                    string text = UiText.GetIn(language, line.Text);
                    Assert.IsNotEmpty(text, language + " / " + line.Text);
                    StringAssert.DoesNotContain("No translation found", text);
                    if (line.Speaker != null)
                        StringAssert.DoesNotContain("No translation found", UiText.GetIn(language, line.Speaker));
                }
            }
        }

        [Test]
        public void FinalScene_ShowsTheMotherCalling_AndEndsOnTheTeaserForEndlessMode()
        {
            StoryLine first = StoryScript.FinalScene[0];
            Assert.AreEqual(K.SpeakerMother, first.Speaker);   // the scene opens with his mother calling

            StoryLine last = StoryScript.FinalScene[StoryScript.FinalScene.Length - 1];
            Assert.IsNull(last.Speaker);                       // and closes in narration
            Assert.AreEqual(K.StoryFinal11, last.Text);
        }

        [Test]
        public void TheTwist_IsNotSpoiledOutsideTheLastScene()
        {
            // The words "Bakunawa" must not appear in anything the player sees before the final scene.
            var finalKeys = new HashSet<string>();
            foreach (StoryLine line in StoryScript.FinalScene) finalKeys.Add(line.Text);
            foreach (StoryLine line in StoryScript.EndlessWinScene) finalKeys.Add(line.Text);   // after the reveal

            foreach (Tindahan.EditorTools.UiStrings.Entry e in Tindahan.EditorTools.UiStrings.All)
            {
                if (finalKeys.Contains(e.Key)) continue;
                StringAssert.DoesNotContain("bakunawa", (e.Fil + e.En).ToLower(), "Spoiler outside the last scene: " + e.Key);
            }
        }

        // ---- the Endless Night teaser ----

        [Test]
        public void StoryIsFinished_OnlyAfterARunIsWon()
        {
            using (var service = new SaveService(":memory:"))
            {
                PlayerRow player = service.GetOrCreatePlayer("pc", "fil");
                Assert.IsFalse(service.HasFinishedStory(player.player_id));

                RunRow lost = service.StartRun(player.player_id);
                lost.status = "lost";
                service.UpdateRun(lost);
                Assert.IsFalse(service.HasFinishedStory(player.player_id));    // losing does not unlock it

                RunRow won = service.StartRun(player.player_id);
                won.status = "won";
                service.UpdateRun(won);
                Assert.IsTrue(service.HasFinishedStory(player.player_id));
            }
        }
    }
}
