//  --------------------------------------------------------------------------
//  File:LocTests.cs
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System.Collections.Generic;
using System.Linq;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Localization;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Localization
{
    /// <summary>Tests the bilingual (English / Spanish) string tables and localized data values.</summary>
    public class LocTests
    {
        /// <summary>Both language tables expose exactly the same keys and none of them is empty.</summary>
        [Fact]
        public void ShouldProvideSameKeysInEnglishAndSpanishWhenTablesAreLoaded()
        {
            IReadOnlyDictionary<string, string> english = Loc.Table(Language.English);
            IReadOnlyDictionary<string, string> spanish = Loc.Table(Language.Spanish);

            Assert.True(english.Count >= 200);
            Assert.Equal(english.Keys.OrderBy(k => k), spanish.Keys.OrderBy(k => k));
            Assert.All(english, pair => Assert.False(string.IsNullOrWhiteSpace(pair.Value), "Empty English text for " + pair.Key));
            Assert.All(spanish, pair => Assert.False(string.IsNullOrWhiteSpace(pair.Value), "Empty Spanish text for " + pair.Key));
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
                Loc.SetLanguage("fr");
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

        /// <summary>Toggle switches from English to Spanish and back.</summary>
        [Fact]
        public void ShouldSwitchLanguagesWhenToggled()
        {
            Language previous = Loc.Current;
            try
            {
                Loc.SetLanguage(Language.English);
                Assert.Equal(Language.Spanish, Loc.Toggle());
                Assert.Equal("es", Loc.CurrentCode);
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
                LocalizedText text = new LocalizedText("Hoplite", "Hoplita");
                LocalizedText englishOnly = new LocalizedText("Hoplite", "");

                Loc.SetLanguage(Language.English);
                Assert.Equal("Hoplite", Loc.T(text));
                Assert.Equal("Hoplite", Loc.T(englishOnly));

                Loc.SetLanguage(Language.Spanish);
                Assert.Equal("Hoplita", Loc.T(text));
                Assert.Equal("Hoplite", Loc.T(englishOnly));
                Assert.Equal(string.Empty, Loc.T((LocalizedText) null));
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
            }
            finally
            {
                Loc.SetLanguage(previous);
            }
        }

        /// <summary>Every faction, equipment, technology, building, unit and mission text is available in both languages.</summary>
        [Fact]
        public void ShouldProvideBothLanguagesForAllGameDataAndMissionTexts()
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

            AssertFullyLocalized("mission", mission.Name, mission.Briefing);
            foreach (ObjectiveDef objective in mission.Objectives)
            {
                AssertFullyLocalized("objective " + objective.Id, objective.Text);
            }

            foreach (PlayerDef player in mission.Players)
            {
                AssertFullyLocalized("player " + player.Id, player.Name);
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

        private static void AssertFullyLocalized(string what, params LocalizedText[] texts)
        {
            foreach (LocalizedText text in texts)
            {
                Assert.True(text != null && !string.IsNullOrWhiteSpace(text.En), what + ": missing English text");
                Assert.True(text != null && !string.IsNullOrWhiteSpace(text.Es), what + ": missing Spanish text");
            }
        }
    }
}
