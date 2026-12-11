using NUnit.Framework;
using Tindahan.Game;
using UnityEngine;

namespace Tindahan.Tests
{
    /// <summary>The player's sound and graphics settings (kept in PlayerPrefs).</summary>
    public class SettingsTests
    {
        // The tests change real PlayerPrefs, so the developer's own settings are put back afterwards.
        private static readonly string[] Keys =
        {
            "set_master", "set_vol_Music", "set_vol_Ambience", "set_vol_Effects", "set_vol_Jumpscare",
            "set_quality", "set_fps", "set_vhs", "set_brightness"
        };

        private readonly System.Collections.Generic.Dictionary<string, float> floats = new System.Collections.Generic.Dictionary<string, float>();
        private readonly System.Collections.Generic.Dictionary<string, int> ints = new System.Collections.Generic.Dictionary<string, int>();

        [SetUp]
        public void BackUp()
        {
            floats.Clear(); ints.Clear();
            foreach (string key in Keys)
            {
                if (!PlayerPrefs.HasKey(key)) continue;
                if (key == "set_quality" || key == "set_fps" || key == "set_vhs") ints[key] = PlayerPrefs.GetInt(key);
                else floats[key] = PlayerPrefs.GetFloat(key);
                PlayerPrefs.DeleteKey(key);
            }
        }

        [TearDown]
        public void Restore()
        {
            foreach (string key in Keys) PlayerPrefs.DeleteKey(key);
            foreach (var pair in floats) PlayerPrefs.SetFloat(pair.Key, pair.Value);
            foreach (var pair in ints) PlayerPrefs.SetInt(pair.Key, pair.Value);
        }

        [Test]
        public void Defaults_FullSound_MediumQuality_OldTapeOn()
        {
            Assert.AreEqual(1f, GameSettings.MasterVolume);
            foreach (SoundGroup group in System.Enum.GetValues(typeof(SoundGroup)))
                Assert.AreEqual(1f, GameSettings.GetVolume(group), group.ToString());
            Assert.AreEqual(GameSettings.QualityMedium, GameSettings.Quality);
            Assert.IsTrue(GameSettings.VhsFilter);
            Assert.AreEqual(1f, GameSettings.Brightness);
        }

        [Test]
        public void Volumes_AreKeptSeparately_AndStayBetweenZeroAndOne()
        {
            GameSettings.SetVolume(SoundGroup.Music, 0.25f);
            GameSettings.SetVolume(SoundGroup.Jumpscare, 5f);
            GameSettings.MasterVolume = -1f;

            Assert.AreEqual(0.25f, GameSettings.GetVolume(SoundGroup.Music));
            Assert.AreEqual(1f, GameSettings.GetVolume(SoundGroup.Jumpscare));
            Assert.AreEqual(1f, GameSettings.GetVolume(SoundGroup.Effects));
            Assert.AreEqual(0f, GameSettings.MasterVolume);
        }

        [Test]
        public void Graphics_BadValuesAreRefused()
        {
            GameSettings.Quality = 9;
            GameSettings.FrameRate = 47;
            GameSettings.Brightness = 10f;

            Assert.AreEqual(GameSettings.QualityHigh, GameSettings.Quality);
            Assert.AreEqual(60, GameSettings.FrameRate);
            Assert.AreEqual(GameSettings.MaxBrightness, GameSettings.Brightness);

            GameSettings.FrameRate = 30;
            Assert.AreEqual(30, GameSettings.FrameRate);
        }

        [Test]
        public void RenderScale_LowIsCheaper_MediumKeepsThePlatformValue_HighIsFull()
        {
            Assert.AreEqual(0.6f, GameSettings.RenderScaleFor(GameSettings.QualityLow, 0.8f), 0.001f);
            Assert.AreEqual(0.8f, GameSettings.RenderScaleFor(GameSettings.QualityMedium, 0.8f), 0.001f);
            Assert.AreEqual(1f, GameSettings.RenderScaleFor(GameSettings.QualityHigh, 0.8f), 0.001f);
        }

        [Test]
        public void SoundChannel_ScalesTheSourceByItsGroup()
        {
            var go = new GameObject("test", typeof(AudioSource));
            try
            {
                var source = go.GetComponent<AudioSource>();
                source.volume = 0.8f;
                GameSettings.SetVolume(SoundGroup.Ambience, 0.5f);

                SoundChannel channel = SoundChannel.Attach(source, SoundGroup.Ambience);
                Assert.AreEqual(0.8f, channel.BaseVolume, 0.001f);
                Assert.AreEqual(0.4f, source.volume, 0.001f);

                channel.BaseVolume = 0.2f;   // a fade changes the base, the player's setting still applies
                Assert.AreEqual(0.1f, source.volume, 0.001f);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void HelpAndWarningText_ExistsInBothLanguages()
        {
            Assert.IsNotEmpty(GameText.HowToPlay);
            foreach (GameText.Section section in GameText.HowToPlay)
            {
                Assert.IsNotEmpty(section.TitleFil); Assert.IsNotEmpty(section.TitleEn);
                Assert.IsNotEmpty(section.TextFil); Assert.IsNotEmpty(section.TextEn);
            }
            Assert.IsNotEmpty(GameText.WarningFil);
            Assert.IsNotEmpty(GameText.WarningEn);
            StringAssert.Contains("Ruben Bañaga", GameText.Credits(false));
            StringAssert.Contains("Salamat", GameText.Credits(true));
        }
    }
}
