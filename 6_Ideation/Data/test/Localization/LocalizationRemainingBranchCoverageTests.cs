using System;
using System.Globalization;
using System.Reflection;
using Alis.Core.Aspect.Data.Localization;
using Xunit;

namespace Alis.Core.Aspect.Data.Test.Localization
{
    /// <summary>
    ///     Covers remaining localization branches for startup fallback, missing catalogs,
    ///     uncached cultures and invalid culture identifiers.
    /// </summary>
    [Collection("LocalizationState")]
    public class LocalizationRemainingBranchCoverageTests
    {
        private static readonly FieldInfo CultureField = typeof(Loc).GetField("_culture", BindingFlags.NonPublic | BindingFlags.Static);
        private static readonly MethodInfo ApplyLanguageMethod = typeof(Loc).GetMethod("ApplyLanguage", BindingFlags.NonPublic | BindingFlags.Static);

        /// <summary>
        ///     Verifies initialization creates a missing fallback catalog and falls back to the fallback
        ///     language when the current UI culture is not installed.
        /// </summary>
        [Fact]
        public void Initialize_WithoutInstalledCulture_CreatesFallbackCatalogAndUsesFallback()
        {
            string previousLanguage = Environment.GetEnvironmentVariable("ALIS_LANGUAGE");
            CultureInfo previousCulture = CultureInfo.CurrentUICulture;
            Loc.Reset();
            Environment.SetEnvironmentVariable("ALIS_LANGUAGE", null);
            try
            {
                CultureInfo.CurrentUICulture = new CultureInfo("fr-FR");

                Loc.Initialize("en");

                Assert.Equal("en", Loc.FallbackLanguage);
                Assert.Equal("en", Loc.CurrentLanguage);
                Assert.False(Loc.HasTranslation("Missing", "zz"));
                Assert.False(Loc.HasTranslation("Missing"));
            }
            finally
            {
                Loc.Reset();
                Environment.SetEnvironmentVariable("ALIS_LANGUAGE", previousLanguage);
                CultureInfo.CurrentUICulture = previousCulture;
            }
        }

        /// <summary>
        ///     Verifies formatting uses the invariant culture when the cached culture is absent and
        ///     that applying an uncached language falls back to the fallback language.
        /// </summary>
        [Fact]
        public void ApplyLanguage_WithoutCatalog_FallsBackAndFormatUsesInvariantCulture()
        {
            Loc.Reset();
            try
            {
                CultureField.SetValue(null, null);
                Assert.Equal("Value 3.5", Loc.F("Value {0}", 3.5));

                ApplyLanguageMethod.Invoke(null, new object[] { "not-installed", false });

                Assert.Equal("en", Loc.CurrentLanguage);
            }
            finally
            {
                Loc.Reset();
            }
        }

        /// <summary>
        ///     Verifies an installed catalog whose code is not a valid culture falls back to the
        ///     invariant culture instead of throwing during culture resolution.
        /// </summary>
        [Fact]
        public void SetLanguage_WithInvalidCultureCode_UsesInvariantCulture()
        {
            Loc.Reset();
            try
            {
                Loc.RegisterLanguage("x", "Invalid", "Invalid", "{}");
                Assert.True(Loc.SetLanguage("x"));
                Assert.Equal("x", Loc.CurrentLanguage);
                Assert.Equal("Value 3.5", Loc.F("Value {0}", 3.5));
            }
            finally
            {
                Loc.Reset();
            }
        }
    }
}
