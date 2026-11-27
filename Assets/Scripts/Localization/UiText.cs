using System;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

namespace Tindahan.Loc
{
    /// <summary>
    /// The one place game code asks for text. It wraps Unity's StringDatabase so the rest of the code
    /// never touches the Localization package directly. The language itself is Unity's
    /// LocalizationSettings.SelectedLocale: set it with SetLanguage and everything follows.
    /// Texts are "smart strings", so {0}, {1}... are filled from the arguments.
    /// </summary>
    public static class UiText
    {
        public const string Filipino = "fil";
        public const string English = "en";

        /// <summary>Waits for the Localization system to be ready. Call once at startup (GameManager does).</summary>
        public static void Initialize() =>
            LocalizationSettings.InitializationOperation.WaitForCompletion();

        /// <summary>The text for a key in the current language. Example: UiText.Get(K.RegPaid, "₱20.00").</summary>
        public static string Get(string key, params object[] args) =>
            LocalizationSettings.StringDatabase.GetLocalizedString(
                K.TableName, key, LocalizationSettings.SelectedLocale,
                FallbackBehavior.UseProjectSettings, args);

        /// <summary>The text for a key in a specific language ("fil" or "en"), whatever the current one is.</summary>
        public static string GetIn(string languageCode, string key, params object[] args) =>
            LocalizationSettings.StringDatabase.GetLocalizedString(
                K.TableName, key, FindLocale(languageCode),
                FallbackBehavior.UseProjectSettings, args);

        /// <summary>"fil" or "en". The UI follows automatically.</summary>
        public static void SetLanguage(string languageCode)
        {
            Locale locale = FindLocale(languageCode);
            if (locale != null) LocalizationSettings.SelectedLocale = locale;
        }

        public static string CurrentLanguage =>
            LocalizationSettings.SelectedLocale != null
                ? LocalizationSettings.SelectedLocale.Identifier.Code
                : Filipino;

        /// <summary>
        /// Switches language until disposed, then switches back. For tests:
        /// using (UiText.UseLanguage("en")) { ... }
        /// </summary>
        public static IDisposable UseLanguage(string languageCode) => new LanguageScope(languageCode);

        private static Locale FindLocale(string languageCode) =>
            LocalizationSettings.AvailableLocales.GetLocale(languageCode);

        private sealed class LanguageScope : IDisposable
        {
            private readonly Locale previous;

            public LanguageScope(string languageCode)
            {
                Initialize();
                previous = LocalizationSettings.SelectedLocale;
                SetLanguage(languageCode);
            }

            public void Dispose()
            {
                if (previous != null) LocalizationSettings.SelectedLocale = previous;
            }
        }
    }
}
