using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Tindahan.EditorTools;
using Tindahan.Loc;

namespace Tindahan.Tests
{
    /// <summary>
    /// Keeps the text tables honest: every key the code uses exists, has a text in both languages,
    /// and uses the same placeholders in both. Run "Tindahan > Setup Localization" if these fail.
    /// </summary>
    public class LocalizationTests
    {
        // Every constant in the K class, i.e. every key the code can ask for.
        private static List<string> AllKeys()
        {
            var keys = new List<string>();
            foreach (FieldInfo f in typeof(K).GetFields(BindingFlags.Public | BindingFlags.Static))
                if (f.IsLiteral && f.Name != nameof(K.TableName)) keys.Add((string)f.GetRawConstantValue());
            return keys;
        }

        [Test]
        public void EveryKeyInTheCode_HasATextInTheSourceList()
        {
            var inList = new HashSet<string>();
            foreach (UiStrings.Entry e in UiStrings.All) inList.Add(e.Key);

            foreach (string key in AllKeys())
                Assert.IsTrue(inList.Contains(key), "K has the key but UiStrings does not: " + key);
        }

        [Test]
        public void EveryTextInTheSourceList_IsUsedByAKey_AndHasBothLanguages()
        {
            var known = new HashSet<string>(AllKeys());
            var seen = new HashSet<string>();

            foreach (UiStrings.Entry e in UiStrings.All)
            {
                Assert.IsTrue(known.Contains(e.Key), "UiStrings has a key that K does not: " + e.Key);
                Assert.IsTrue(seen.Add(e.Key), "Duplicate key in UiStrings: " + e.Key);
                Assert.IsNotEmpty(e.Fil, "Missing Filipino text for " + e.Key);
                Assert.IsNotEmpty(e.En, "Missing English text for " + e.Key);
                Assert.IsNotEmpty(e.Context, "Add a context note for " + e.Key);
            }
        }

        [Test]
        public void BothLanguages_UseTheSamePlaceholders()
        {
            foreach (UiStrings.Entry e in UiStrings.All)
                CollectionAssert.AreEquivalent(Placeholders(e.Fil), Placeholders(e.En),
                    "Placeholders differ between Filipino and English for " + e.Key);
        }

        private static List<string> Placeholders(string text)
        {
            var found = new List<string>();
            foreach (Match m in Regex.Matches(text, @"\{\d+\}")) found.Add(m.Value);
            return found;
        }

        [Test]
        public void TheTableInTheProject_HasNoGaps()
        {
            StringAssert.StartsWith("COMPLETE", LocalizationSetup.FindGaps());
        }

        [Test]
        public void EveryKey_ResolvesToRealText_InBothLanguages()
        {
            UiText.Initialize();
            foreach (string language in new[] { UiText.Filipino, UiText.English })
            {
                foreach (string key in AllKeys())
                {
                    // Extra arguments are harmless; they let texts with {0}..{4} fill in.
                    string text = UiText.GetIn(language, key, "A", "B", "C", "D", "E");
                    Assert.IsNotEmpty(text, language + " / " + key);
                    StringAssert.DoesNotContain("No translation found", text, language + " / " + key);
                    StringAssert.DoesNotContain("{0}", text, "A placeholder was not filled: " + language + " / " + key);
                }
            }
        }

        [Test]
        public void ChangingTheLanguage_ChangesTheText()
        {
            string fil, en;
            using (UiText.UseLanguage("fil")) fil = UiText.Get(K.MenuNewGame);
            using (UiText.UseLanguage("en")) en = UiText.Get(K.MenuNewGame);

            Assert.AreEqual("Bagong laro", fil);
            Assert.AreEqual("New game", en);
        }

        [Test]
        public void Placeholders_AreFilledIn()
        {
            using (UiText.UseLanguage("en"))
                Assert.AreEqual("Continue (Night 3)", UiText.Get(K.MenuContinueNight, 3));
            using (UiText.UseLanguage("fil"))
                Assert.AreEqual("Magpatuloy (Gabi 3)", UiText.Get(K.MenuContinueNight, 3));
        }

        [Test]
        public void UseLanguage_RestoresThePreviousLanguage()
        {
            UiText.Initialize();
            string before = UiText.CurrentLanguage;
            using (UiText.UseLanguage(before == "en" ? "fil" : "en")) { }
            Assert.AreEqual(before, UiText.CurrentLanguage);
        }
    }
}
