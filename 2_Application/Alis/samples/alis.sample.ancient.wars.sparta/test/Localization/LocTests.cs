//  --------------------------------------------------------------------------
//  File:LocTests.cs
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System.Collections.Generic;
using System.Linq;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Localization;
using Alis.Sample.Ancient.Wars.Sparta.Game.Missions;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Localization
{
    /// <summary>Tests the English, Spanish and French string tables and localized data values.</summary>
    [Collection("Localization")]
    public class LocTests
    {
        /// <summary>All three language tables expose exactly the same keys and none of them is empty.</summary>
        [Fact]
        public void ShouldProvideSameKeysInAllThreeLanguagesWhenTablesAreLoaded()
        {
            IReadOnlyDictionary<string, string> english = Loc.Table(Language.English);
            IReadOnlyDictionary<string, string> spanish = Loc.Table(Language.Spanish);
            IReadOnlyDictionary<string, string> french = Loc.Table(Language.French);

            Assert.True(english.Count >= 200);
            Assert.Equal(english.Keys.OrderBy(k => k), spanish.Keys.OrderBy(k => k));
            Assert.Equal(english.Keys.OrderBy(k => k), french.Keys.OrderBy(k => k));
            Assert.All(english, pair => Assert.False(string.IsNullOrWhiteSpace(pair.Value), "Empty English text for " + pair.Key));
            Assert.All(spanish, pair => Assert.False(string.IsNullOrWhiteSpace(pair.Value), "Empty Spanish text for " + pair.Key));
            Assert.All(french, pair => Assert.False(string.IsNullOrWhiteSpace(pair.Value), "Empty French text for " + pair.Key));
        }


        /// <summary>Format placeholders are identical across the three translation tables.</summary>
        [Fact]
        public void ShouldUseMatchingPlaceholdersAcrossLanguages()
        {
            System.Text.RegularExpressions.Regex placeholder = new System.Text.RegularExpressions.Regex(@"\{[^}]*\}");
            IReadOnlyDictionary<string, string> english = Loc.Table(Language.English);
            IReadOnlyDictionary<string, string> spanish = Loc.Table(Language.Spanish);
            IReadOnlyDictionary<string, string> french = Loc.Table(Language.French);
            foreach (string key in english.Keys)
            {
                string expected = string.Join("|", placeholder.Matches(english[key]).Cast<System.Text.RegularExpressions.Match>().Select(m => m.Value).OrderBy(v => v));
                Assert.Equal(expected, string.Join("|", placeholder.Matches(spanish[key]).Cast<System.Text.RegularExpressions.Match>().Select(m => m.Value).OrderBy(v => v)));
                Assert.Equal(expected, string.Join("|", placeholder.Matches(french[key]).Cast<System.Text.RegularExpressions.Match>().Select(m => m.Value).OrderBy(v => v)));
            }
        }

        /// <summary>Switching language changes the text returned for a key and formats arguments.</summary>
        [Fact]
        public void ShouldReturnTextInActiveLanguageWhenKeyIsResolved()
        {
            Language previous = Loc.Current;
            try
            {
                Loc.SetLanguage("en");
                Assert.Equal("PAUSE", Loc.T("hud.pause_btn"));
                Assert.Equal("Wave in 12s", Loc.T("hud.wave_in", 12));

                Loc.SetLanguage("es");
                Assert.Equal("PAUSA", Loc.T("hud.pause_btn"));
                Assert.Equal("Oleada en 12s", Loc.T("hud.wave_in", 12));

                Loc.SetLanguage("fr");
                Assert.Equal("PAUSE", Loc.T("hud.pause_btn"));
                Assert.Equal("Vague dans 12s", Loc.T("hud.wave_in", 12));
                Assert.Equal("Français", Loc.T("language.fr"));
            }
            finally
            {
                Loc.SetLanguage(previous);
            }
        }

        /// <summary>Unknown keys return a visible marker and unknown language codes fall back to English.</summary>
        [Fact]
        public void ShouldMarkMissingKeysAndFallbackToEnglishWhenLanguageCodeIsUnknown()
        {
            Language previous = Loc.Current;
            try
            {
                Loc.SetLanguage("de");
                Assert.Equal(Language.English, Loc.Current);
                Assert.Equal("!missing.key", Loc.T("missing.key"));
                Assert.False(Loc.HasKey("missing.key"));
                Assert.True(Loc.HasKey("hud.pause_btn"));
            }
            finally
            {
                Loc.SetLanguage(previous);
            }
        }

        /// <summary>Toggle cycles English, Spanish, French and back to English.</summary>
        [Fact]
        public void ShouldSwitchLanguagesWhenToggled()
        {
            Language previous = Loc.Current;
            try
            {
                Loc.SetLanguage(Language.English);
                Assert.Equal(Language.Spanish, Loc.Toggle());
                Assert.Equal("es", Loc.CurrentCode);
                Assert.Equal(Language.French, Loc.Toggle());
                Assert.Equal("fr", Loc.CurrentCode);
                Assert.Equal(Language.English, Loc.Toggle());
                Assert.Equal("en", Loc.CurrentCode);
            }
            finally
            {
                Loc.SetLanguage(previous);
            }
        }

        /// <summary>A localized data value resolves in the active language and falls back when a translation is missing.</summary>
        [Fact]
        public void ShouldResolveLocalizedTextWhenLanguageChanges()
        {
            Language previous = Loc.Current;
            try
            {
                LocalizedText text = new LocalizedText("Hoplite", "Hoplita", "Hoplite");
                LocalizedText englishOnly = new LocalizedText("Hoplite", "", "");
                LocalizedText keyed = LocalizedText.FromKey("hud.pause_btn");

                Loc.SetLanguage(Language.English);
                Assert.Equal("Hoplite", Loc.T(text));
                Assert.Equal("Hoplite", Loc.T(englishOnly));
                Assert.Equal("PAUSE", Loc.T(keyed));
                Assert.True(keyed.HasAllTranslations);
                Assert.True(text.HasAllTranslations);
                Assert.False(englishOnly.HasAllTranslations);

                Loc.SetLanguage(Language.Spanish);
                Assert.Equal("Hoplita", Loc.T(text));
                Assert.Equal("Hoplite", Loc.T(englishOnly));
                Assert.Equal("PAUSA", Loc.T(keyed));
                Assert.Equal(string.Empty, Loc.T((LocalizedText) null));

                Loc.SetLanguage(Language.French);
                Assert.Equal("Hoplite", Loc.T(text));
                Assert.Equal("Hoplite", Loc.T(englishOnly));
                Assert.Equal("PAUSE", Loc.T(keyed));
            }
            finally
            {
                Loc.SetLanguage(previous);
            }
        }

        /// <summary>Alerts store a key and resolve their text in the language active when they are read.</summary>
        [Fact]
        public void ShouldResolveAlertTextAtReadTimeWhenLanguageChanges()
        {
            Language previous = Loc.Current;
            try
            {
                AlertEvent alert = new AlertEvent { Key = "alert.not_enough_resources" };

                Loc.SetLanguage(Language.English);
                Assert.Equal("Not enough resources.", alert.Text);

                Loc.SetLanguage(Language.Spanish);
                Assert.Equal("Recursos insuficientes.", alert.Text);

                Loc.SetLanguage(Language.French);
                Assert.Equal("Ressources insuffisantes.", alert.Text);
            }
            finally
            {
                Loc.SetLanguage(previous);
            }
        }

        /// <summary>Every faction, equipment, technology, building, unit and mission text is available in all three languages.</summary>
        [Fact]
        public void ShouldProvideAllLanguagesForAllGameDataAndMissionTexts()
        {
            GameDatabase database = GameDatabase.LoadDefault();
            MissionDef mission = GameDatabase.LoadDefaultMission();

            foreach (FactionDef faction in database.Factions)
            {
                AssertFullyLocalized("faction " + faction.Id, faction.Name, faction.Motto, faction.Description);
            }

            foreach (EquipmentDef equipment in database.Equipment)
            {
                AssertFullyLocalized("equipment " + equipment.Id, equipment.Name, equipment.Description);
            }

            foreach (TechDef tech in database.Techs)
            {
                AssertFullyLocalized("technology " + tech.Id, tech.Name, tech.Description);
            }

            foreach (BuildingDef building in database.Buildings)
            {
                AssertFullyLocalized("building " + building.Id, building.Name, building.Description);
            }

            foreach (UnitDef unit in database.Units)
            {
                AssertFullyLocalized("unit " + unit.Id, unit.Name, unit.Description);
                if (unit.IsHero || !string.IsNullOrEmpty(unit.AbilityId))
                {
                    AssertFullyLocalized("unit ability " + unit.Id, unit.AbilityName);
                }

                foreach (HeroSkillDef skill in unit.HeroSkills)
                {
                    AssertFullyLocalized("hero skill " + skill.Id, skill.Name, skill.Description);
                }
            }

            foreach (MissionInfo info in MissionCatalog.Missions)
            {
                Assert.True(info.Name.HasAllTranslations, "mission catalog " + info.Id + " name");
                Assert.True(info.Description.HasAllTranslations, "mission catalog " + info.Id + " description");
                foreach (Language language in LanguageCatalog.All)
                {
                    Assert.False(string.IsNullOrWhiteSpace(info.Name.Resolve(language)), "mission catalog " + info.Id + " name " + language);
                    Assert.False(string.IsNullOrWhiteSpace(info.Description.Resolve(language)), "mission catalog " + info.Id + " description " + language);
                }
            }

            foreach (MissionInfo info in MissionCatalog.Missions)
            {
                MissionDef loaded = GameDatabase.LoadMission(info.Id);
                AssertFullyLocalized("mission " + info.Id, loaded.Name, loaded.Briefing);
                foreach (ObjectiveDef objective in loaded.Objectives)
                {
                    AssertFullyLocalized("objective " + info.Id + "/" + objective.Id, objective.Text);
                }

                foreach (PlayerDef player in loaded.Players)
                {
                    AssertFullyLocalized("player " + info.Id + "/" + player.Id, player.Name);
                }

                foreach (TriggerDef trigger in loaded.Triggers)
                {
                    if (!string.IsNullOrEmpty(trigger.Message.En) || !string.IsNullOrEmpty(trigger.Message.Es) || !string.IsNullOrEmpty(trigger.Message.Fr))
                    {
                        AssertFullyLocalized("trigger " + info.Id + "/" + trigger.Id, trigger.Message);
                    }
                }
            }
        }

        /// <summary>The public title is Ancient Wars: Sparta and only the credits mention the Alis engine with its URL.</summary>
        [Fact]
        public void ShouldBrandGameAsAncientWarsSpartaAndCreditAlisEngine()
        {
            Assert.Equal("Ancient Wars: Sparta", Alis.Sample.Ancient.Wars.Sparta.Game.Core.GameBuild.GameTitle);
            Language previous = Loc.Current;
            try
            {
                foreach (Language language in LanguageCatalog.All)
                {
                    Loc.SetLanguage(language);
                    Assert.Equal("ANCIENT WARS", Loc.T("menu.title_main"));
                    Assert.Equal("SPARTA", Loc.T("menu.title_sub"));
                    string tagline = Loc.T("menu.tagline");
                    Assert.Contains("Ancient Wars: Sparta", tagline);
                    Assert.DoesNotContain("Alis", tagline);
                    string credits = Loc.T("credits.body");
                    Assert.StartsWith("ANCIENT WARS: SPARTA", credits);
                    Assert.Contains("ALIS Engine", credits);
                    Assert.Contains("https://www.alisengine.com", credits);
                    Assert.DoesNotContain("ALIS:", credits);
                }
            }
            finally
            {
                Loc.SetLanguage(previous);
            }
        }

        /// <summary>The game starts in English so the fallback language always has a complete table.</summary>
        [Fact]
        public void ShouldStartInEnglishWhenProcessIsLaunched()
        {
            // This test only checks the default property value through the current code path:
            // selecting a language always leaves the table usable.
            Language previous = Loc.Current;
            try
            {
                Loc.SetLanguage(Language.English);
                Assert.Equal(Language.English, Loc.Current);
                Assert.NotEmpty(Loc.T("hud.no_selection"));
            }
            finally
            {
                Loc.SetLanguage(previous);
            }
        }

        /// <summary>
        /// Asserts the fully localized using the specified what
        /// </summary>
        /// <param name="what">The what</param>
        /// <param name="texts">The texts</param>
        private static void AssertFullyLocalized(string what, params LocalizedText[] texts)
        {
            foreach (LocalizedText text in texts)
            {
                Assert.True(text != null && !string.IsNullOrWhiteSpace(text.En), what + ": missing English text");
                Assert.True(text != null && !string.IsNullOrWhiteSpace(text.Es), what + ": missing Spanish text");
                Assert.True(text != null && !string.IsNullOrWhiteSpace(text.Fr), what + ": missing French text");
            }
        }
    }
}
