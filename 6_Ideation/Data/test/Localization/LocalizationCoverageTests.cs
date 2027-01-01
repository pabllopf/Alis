using System;
using System.Collections.Generic;
using System.Globalization;
using Alis.Core.Aspect.Data.Localization;
using Xunit;

namespace Alis.Core.Aspect.Data.Test.Localization
{
    /// <summary>
    ///     Covers localization language registration, preference initialization, translation
    ///     fallback, formatting and preference persistence behavior.
    /// </summary>
    [Collection("LocalizationState")]
    public class LocalizationCoverageTests
    {
        private static void RunFresh(Action action)
        {
            string previousLanguage = Environment.GetEnvironmentVariable("ALIS_LANGUAGE");
            CultureInfo previousCulture = CultureInfo.CurrentUICulture;
            Loc.Reset();
            Environment.SetEnvironmentVariable("ALIS_LANGUAGE", null);
            try
            {
                action();
            }
            finally
            {
                Loc.Reset();
                Environment.SetEnvironmentVariable("ALIS_LANGUAGE", previousLanguage);
                CultureInfo.CurrentUICulture = previousCulture;
            }
        }

        /// <summary>
        ///     Verifies registration normalization, metadata update rules and dictionary catalogs.
        /// </summary>
        [Fact]
        public void RegisterLanguage_NormalizesMetadataAndCatalogEntries()
        {
            RunFresh(() =>
            {
                Loc.RegisterLanguage("es-ES", "Español", "Spanish", "{\"Hello\":\"Hola\"}");
                Assert.Single(Loc.Languages);
                Assert.Equal("es", Loc.Languages[0].Code);
                Assert.Equal("Español", Loc.Languages[0].NativeName);
                Assert.Equal("Spanish", Loc.Languages[0].EnglishName);
                Assert.True(Loc.HasTranslation("Hello", "es"));

                Loc.RegisterLanguage("es", null, "   ", "{\"Hello\":\"Hola!\"}");
                Assert.Single(Loc.Languages);
                Assert.Equal("Español", Loc.Languages[0].NativeName);
                Assert.Equal("Spanish", Loc.Languages[0].EnglishName);
                Assert.True(Loc.SetLanguage("es"));
                Assert.Equal("Hola!", Loc.T("Hello"));

                Loc.RegisterLanguage("es", "Castellano", "Updated", string.Empty);
                Assert.Equal("Castellano", Loc.Languages[0].NativeName);
                Assert.Equal("Updated", Loc.Languages[0].EnglishName);
                Assert.False(Loc.HasTranslation("Hello", "es"));

                Loc.RegisterLanguage("fr", null, null, (IReadOnlyDictionary<string, string>) null);
                Assert.Equal(2, Loc.Languages.Count);
                Assert.Equal("fr", Loc.Languages[1].NativeName);
                Assert.Equal("fr", Loc.Languages[1].EnglishName);

                Dictionary<string, string> entries = new Dictionary<string, string>
                {
                    { "Key", null }
                };
                Loc.RegisterLanguage("de", "Deutsch", "German", entries);
                Assert.True(Loc.HasTranslation("Key", "de"));
                Assert.True(Loc.SetLanguage("de"));
                Assert.Equal("Key", Loc.T("Key"));
                Loc.RegisterLanguage(" ", "Ignored", "Ignored", "{}");
                Assert.Equal(3, Loc.Languages.Count);
            });
        }

        /// <summary>
        ///     Verifies catalog merging and ignored invalid entries.
        /// </summary>
        [Fact]
        public void RegisterEntries_MergesIntoExistingOrNewCatalog()
        {
            RunFresh(() =>
            {
                Loc.RegisterLanguage("en", "English", "English", "{\"A\":\"1\"}");
                Loc.RegisterEntries("en", "{\"B\":\"2\",\"A\":\"3\"}");
                Loc.RegisterEntries(string.Empty, "{\"Ignored\":\"x\"}");
                Loc.RegisterEntries("en", "   ");
                Loc.RegisterEntries("de-DE", "{\"X\":\"Y\"}");

                Assert.Equal("3", Loc.T("A"));
                Assert.Equal("2", Loc.T("B"));
                Assert.True(Loc.HasTranslation("X", "de"));
                Assert.False(Loc.HasTranslation("", "en"));
                Assert.False(Loc.HasTranslation("Missing", "en"));
            });
        }

        /// <summary>
        ///     Verifies startup language resolution and preference loader behavior and failures.
        /// </summary>
        [Fact]
        public void Initialize_ResolvesEnvironmentPreferenceAndSystemCulture()
        {
            RunFresh(() =>
            {
                Loc.RegisterLanguage("en", "English", "English", "{\"Hello\":\"Hello\"}");
                Loc.RegisterLanguage("es", "Español", "Spanish", "{\"Hello\":\"Hola\"}");

                Environment.SetEnvironmentVariable("ALIS_LANGUAGE", "es-ES");
                bool loaderCalled = false;
                Loc.PreferenceLoader = () =>
                {
                    loaderCalled = true;
                    return "en";
                };
                Loc.Initialize(" ");
                Assert.Equal("es", Loc.CurrentLanguage);
                Assert.Equal("en", Loc.FallbackLanguage);
                Assert.False(loaderCalled);

                Environment.SetEnvironmentVariable("ALIS_LANGUAGE", "not-installed");
                Loc.PreferenceLoader = () => "es_ES";
                Loc.Initialize();
                Assert.Equal("es", Loc.CurrentLanguage);

                Loc.PreferenceLoader = () => throw new InvalidOperationException("preference unavailable");
                CultureInfo.CurrentUICulture = new CultureInfo("es-ES");
                Loc.Initialize();
                Assert.Equal("es", Loc.CurrentLanguage);

                CultureInfo.CurrentUICulture = new CultureInfo("en-US");
                Loc.PreferenceLoader = () => "fr-FR";
                Loc.RegisterLanguage("es", "Español", "Spanish", "{\"Hello\":\"Hola\"}");
                Environment.SetEnvironmentVariable("ALIS_LANGUAGE", null);
                Loc.Initialize("es");
                Assert.Equal("es", Loc.FallbackLanguage);
                Assert.Equal("en", Loc.CurrentLanguage);
            });
        }

        /// <summary>
        ///     Verifies language switching, translation fallback and missing-key queries.
        /// </summary>
        [Fact]
        public void SetLanguageAndTranslations_UseFallbackAndTrackMissingKeys()
        {
            RunFresh(() =>
            {
                Assert.Empty(Loc.GetMissingKeys("es"));
                Loc.RegisterLanguage("en", "English", "English",
                    "{\"Hello\":\"Hello\",\"Empty\":\"\",\"OnlyEn\":\"English Only\"}");
                Loc.RegisterLanguage("es", "Español", "Spanish", "{\"Hello\":\"Hola\",\"Empty\":\"\"}");

                Assert.False(Loc.SetLanguage("unknown"));
                Assert.True(Loc.SetLanguage("es-ES"));
                Assert.Equal("es", Loc.CurrentLanguage);
                Assert.Equal("Hola", Loc.T("Hello"));
                Assert.Equal("Empty", Loc.T("Empty"));
                Assert.Equal("English Only", Loc.T("OnlyEn"));
                Assert.Equal("Missing", Loc.T("Missing"));
                Assert.Equal(string.Empty, Loc.T(null));
                Assert.Equal(string.Empty, Loc.T(string.Empty));
                Assert.True(Loc.HasTranslation("Hello"));
                Assert.False(Loc.HasTranslation("Missing", "es"));
                Assert.Equal(new[] { "OnlyEn" }, Loc.GetMissingKeys("es"));
                Assert.Equal(3, Loc.GetMissingKeys("de").Count);

                Assert.True(Loc.SetLanguage("en"));
                Assert.Equal("Hello", Loc.T("Hello"));
                Assert.True(Loc.HasTranslation("Hello", "ES"));
            });
        }

        /// <summary>
        ///     Verifies composite formatting and malformed format fallback.
        /// </summary>
        [Fact]
        public void Format_TranslatesFormatsAndFallsBackOnMalformedTemplates()
        {
            RunFresh(() =>
            {
                Loc.RegisterLanguage("en", "English", "English",
                    "{\"Greeting\":\"Hello {0} {1}\",\"Broken\":\"Hello {0\"}");
                Loc.SetLanguage("en");

                Assert.Equal("Hello Alice 3", Loc.F("Greeting", "Alice", 3));
                Assert.Equal("Hello {0} {1}", Loc.F("Greeting"));
                Assert.Equal("Hello {0} {1}", Loc.F("Greeting", null));
                Assert.Equal("Missing", Loc.F("Missing", 1));
                Assert.Equal("Hello {0", Loc.F("Broken", "x"));
                Assert.Equal(string.Empty, Loc.F(null, "x"));
                Assert.Equal(string.Empty, Loc.F(string.Empty, "x"));
            });
        }

        /// <summary>
        ///     Verifies language change events and persistence callback success and failure.
        /// </summary>
        [Fact]
        public void SetLanguage_PersistsAndRaisesEventWhileIgnoringSaverFailures()
        {
            RunFresh(() =>
            {
                Loc.RegisterLanguage("en", "English", "English", "{}");
                Loc.RegisterLanguage("es", "Español", "Spanish", "{}");
                List<string> changed = new List<string>();
                Loc.LanguageChanged += changed.Add;
                try
                {
                    string saved = null;
                    Loc.PreferenceSaver = code => saved = code;
                    Assert.True(Loc.SetLanguage("es-ES"));
                    Assert.Equal("es", saved);
                    Assert.Single(changed);
                    Assert.Equal("es", changed[0]);

                    Assert.False(Loc.SetLanguage("fr"));
                    Assert.Single(changed);

                    Loc.PreferenceSaver = _ => throw new InvalidOperationException("read-only preference");
                    Assert.True(Loc.SetLanguage("en"));
                    Assert.Equal(2, changed.Count);
                    Assert.Equal("en", changed[1]);

                    Loc.PreferenceSaver = null;
                    Loc.PreferenceLoader = null;
                    CultureInfo.CurrentUICulture = new CultureInfo("en-US");
                    Loc.Initialize();
                    Assert.Equal("en", Loc.CurrentLanguage);
                }
                finally
                {
                    Loc.LanguageChanged -= changed.Add;
                }
            });
        }
    }
}
