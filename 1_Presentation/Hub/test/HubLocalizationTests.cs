using System.Collections.Generic;
using Alis.App.Hub.Localization;
using Alis.Core.Aspect.Data.Localization;
using Alis.Core.Graphic.Platforms;
using Xunit;

namespace Alis.App.Hub.Test
{
    /// <summary>Tests for the Hub embedded localization catalogs.</summary>
    public class HubLocalizationTests
    {
        [Fact]
        public void HubLocales_RegisterAllLanguagesWithCompleteCatalogs()
        {
            HubLocalization.Initialize();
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

        [Fact]
        public void HubMenuCatalog_LabelsFollowActiveLanguage()
        {
            HubLocalization.Initialize();
            try
            {
                Loc.SetLanguage("es");
                List<AppMenuGroup> groups = Alis.App.Hub.Menus.HubMenuCatalog.BuildGroups();
                Assert.Contains(groups, group => group.Title == "Archivo");
                Assert.Contains(groups, group => group.Title == "Idioma");
            }
            finally
            {
                Loc.SetLanguage("en");
            }
        }
    }
}
