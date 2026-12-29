using System;
using System.Collections.Generic;
using Alis.App.Engine.Core;
using Alis.App.Engine.Localization;
using Alis.App.Engine.Menus;
using Alis.Core.Aspect.Data.Localization;
using Alis.Core.Graphic.Platforms;
using Xunit;

namespace Alis.App.Engine.Test
{
    /// <summary>Tests for the Hub embedded localization catalogs.</summary>
    [Collection("Localization")]
    public class HubLocalizationTests
    {
        /// <summary>
        /// Tests that hub locales register all languages with complete catalogs
        /// </summary>
        [Fact]
        public void HubLocales_RegisterAllLanguagesWithCompleteCatalogs()
        {
            EngineLocalization.Initialize();
            try
            {
                Assert.True(Loc.Languages.Count >= 6);
                foreach (LanguageInfo language in Loc.Languages)
                {
                    Assert.Empty(Loc.GetMissingKeys(language.Code));
                }

                Assert.True(Loc.SetLanguage("es"));
                Assert.Equal("Proyectos", Loc.T("Projects"));
                Assert.Equal("Preferencias", Loc.T("Preferences"));
                Assert.True(Loc.SetLanguage("fr"));
                Assert.Equal("Projets", Loc.T("Projects"));
                Assert.True(Loc.SetLanguage("de"));
                Assert.Equal("Projekte", Loc.T("Projects"));
                Assert.True(Loc.SetLanguage("pt"));
                Assert.Equal("Projetos", Loc.T("Projects"));
                Assert.True(Loc.SetLanguage("it"));
                Assert.Equal("Progetti", Loc.T("Projects"));
            }
            finally
            {
                Loc.SetLanguage("en");
            }
        }

        /// <summary>
        /// Tests that hub menu catalog labels follow active language
        /// </summary>
        [Fact]
        public void HubMenuCatalog_LabelsFollowActiveLanguage()
        {
            EngineLocalization.Initialize();
            try
            {
                Loc.SetLanguage("es");
                List<AppMenuGroup> groups = EditorMenuCatalog.BuildGroups();
                Assert.Contains(groups, group => group.Title == "Archivo");
                Assert.DoesNotContain(groups, group => group.Title == "Idioma");
            }
            finally
            {
                Loc.SetLanguage("en");
            }
        }

        /// <summary>
        /// Tests that program resolves startup workspace flags
        /// </summary>
        [Fact]
        public void Program_ResolvesStartupWorkspaceFlags()
        {
            Assert.True(Program.TryResolveHostMode(new[] {"--hub"}, out HostMode hubMode, out bool hubOnly));
            Assert.True(hubOnly);
            Assert.Equal(HostMode.Hub, hubMode);

            Assert.True(Program.TryResolveHostMode(new[] {"--editor"}, out HostMode editorMode, out bool editorOnly));
            Assert.True(editorOnly);
            Assert.Equal(HostMode.Editor, editorMode);

            Assert.False(Program.TryResolveHostMode(new[] {"--export", "."}, out _, out _));
            Assert.False(Program.TryResolveHostMode(Array.Empty<string>(), out _, out _));
        }
    }
}
