using System;
using System.Collections.Generic;
using System.IO;
using Alis.App.Engine.Core;
using Alis.App.Engine.Localization;
using Alis.App.Engine.Menus;
using Alis.Core.Aspect.Data.Localization;
using Alis.Core.Graphic.Platforms;
using Alis.Extension.Graphic.Ui;
using Xunit;

namespace Alis.App.Engine.Test
{
    /// <summary>
    ///     Tests for the AOT-safe localization service and the embedded Engine locales.
    /// </summary>
    [Collection("Localization")]
    public class LocalizationTests
    {
        /// <summary>
        /// Tests that loc normalizes formats and falls back to source text
        /// </summary>
        [Fact]
        public void Loc_NormalizesFormatsAndFallsBackToSourceText()
        {
            Assert.Equal("es", Loc.NormalizeLanguage("es-ES"));
            Assert.Equal("fr", Loc.NormalizeLanguage("FR_ca"));
            Assert.Equal(string.Empty, Loc.NormalizeLanguage(null));
        }

        /// <summary>
        /// Tests that engine locales register all languages with complete catalogs
        /// </summary>
        [Fact]
        public void EngineLocales_RegisterAllLanguagesWithCompleteCatalogs()
        {
            EngineLocalization.Initialize();
            try
            {
                IReadOnlyList<LanguageInfo> languages = Loc.Languages;
                Assert.True(languages.Count >= 6);
                Assert.Contains(languages, info => info.Code == "en" && info.NativeName == "English");
                Assert.Contains(languages, info => info.Code == "es" && info.NativeName == "Español");
                Assert.Contains(languages, info => info.Code == "fr" && info.NativeName == "Français");
                Assert.Contains(languages, info => info.Code == "de");
                Assert.Contains(languages, info => info.Code == "pt");
                Assert.Contains(languages, info => info.Code == "it");

                foreach (LanguageInfo language in languages)
                {
                    Assert.Empty(Loc.GetMissingKeys(language.Code));
                }

                Assert.True(Loc.SetLanguage("es"));
                Assert.Equal("Archivo", Loc.T("File"));
                Assert.Equal("Guardar", Loc.T("Save"));
                Assert.Equal("Objetos: 5", Loc.F("Objects: {0}", 5));
                Assert.Equal("unknown.key", Loc.T("unknown.key"));

                Assert.True(Loc.SetLanguage("fr"));
                Assert.Equal("Fichier", Loc.T("File"));
                Assert.Equal("Enregistrer", Loc.T("Save"));
                Assert.Contains("5", Loc.F("Objects: {0}", 5));

                Assert.True(Loc.SetLanguage("de"));
                Assert.Equal("Datei", Loc.T("File"));
                Assert.True(Loc.SetLanguage("pt"));
                Assert.Equal("Arquivo", Loc.T("File"));
                Assert.True(Loc.SetLanguage("it"));
                Assert.Equal("File", Loc.T("File"));
                Assert.False(Loc.SetLanguage("xx-unknown"));
                List<AppMenuGroup> groups = EditorMenuCatalog.BuildGroups();
                Assert.DoesNotContain(groups, group => group.Items.Exists(item => item.ActionId.StartsWith("language:", StringComparison.OrdinalIgnoreCase)));
            }
            finally
            {
                Loc.SetLanguage("en");
                try
                {
                    string preference = Path.Combine(Path.GetTempPath(), "alis_engine_language.txt");
                    if (File.Exists(preference))
                    {
                        File.Delete(preference);
                    }
                }
                catch
                {
                    // Best-effort cleanup.
                }
            }
        }

        /// <summary>
        /// Tests that loc register entries overrides individual translations
        /// </summary>
        [Fact]
        public void Loc_RegisterEntriesOverridesIndividualTranslations()
        {
            EngineLocalization.Initialize();
            try
            {
                Loc.RegisterEntries("es", "{\"Save\":\"Guardar copia\"}");
                Assert.True(Loc.SetLanguage("es"));
                Assert.Equal("Guardar copia", Loc.T("Save"));
            }
            finally
            {
                Loc.SetLanguage("en");
                EngineLocalization.Reload();
            }
        }

        /// <summary>
        /// Settingses the window renders in spanish without errors
        /// </summary>
        [NativeImGuiFact]
        public void SettingsWindow_RendersInSpanishWithoutErrors()
        {
            EngineLocalization.Initialize();
            try
            {
                Loc.SetLanguage("es");
                using NativeImGuiSession session = NativeImGuiSession.Create();
                SpaceWork spaceWork = session.CreateSpaceWorkWithFonts();
                Alis.App.Engine.Windows.Settings.SettingsWindow window =
                    new Alis.App.Engine.Windows.Settings.SettingsWindow(spaceWork);
                ImDrawData drawData = session.RenderWindow(window.Render);
                Assert.True(drawData.Valid != 0);
                Assert.True(drawData.TotalVtxCount > 0);
            }
            finally
            {
                Loc.SetLanguage("en");
            }
        }
    }
}
