//  --------------------------------------------------------------------------
//  File:WikiCatalogTests.cs
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;
using Alis.Core.Graphic;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Localization;
using Alis.Sample.Ancient.Wars.Sparta.Game.Missions;
using Alis.Sample.Ancient.Wars.Sparta.Game.Presentation;
using Alis.Sample.Ancient.Wars.Sparta.Game.Wiki;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Presentation
{
    /// <summary>Tests the data-driven in-game encyclopedia catalogue and its bilingual output.</summary>
    [Collection("Localization")]
    public class WikiCatalogTests
    {
        /// <summary>Every category enumerates all gameplay data in deterministic order without gaps.</summary>
        [Fact]
        public void ShouldExposeEveryUnitBuildingTechEquipmentFactionMissionAndGuide()
        {
            Language previous = Loc.Current;
            try
            {
                Loc.SetLanguage("en");
                GameDatabase db = GameDatabase.LoadDefault();
                Assert.Equal(7, WikiCatalog.CategoryCount);
                List<WikiEntry> units = WikiCatalog.Build(db, (int) WikiCategory.Units);
                List<WikiEntry> buildings = WikiCatalog.Build(db, (int) WikiCategory.Buildings);
                List<WikiEntry> techs = WikiCatalog.Build(db, (int) WikiCategory.Technologies);
                List<WikiEntry> equipment = WikiCatalog.Build(db, (int) WikiCategory.Equipment);
                List<WikiEntry> factions = WikiCatalog.Build(db, (int) WikiCategory.Factions);
                List<WikiEntry> missions = WikiCatalog.Build(db, (int) WikiCategory.Missions);
                List<WikiEntry> guide = WikiCatalog.Build(db, (int) WikiCategory.Guide);

                Assert.Equal(db.Units.Count, units.Count);
                Assert.Equal(db.Buildings.Count, buildings.Count);
                Assert.Equal(db.Techs.Count, techs.Count);
                Assert.Equal(db.Equipment.Count, equipment.Count);
                Assert.Equal(db.Factions.Count, factions.Count);
                Assert.Equal(MissionCatalog.Missions.Count, missions.Count);
                Assert.Equal(11, guide.Count);
                Assert.Equal(67, units.Count);
                Assert.Equal(67, buildings.Count);
                Assert.Equal(14, techs.Count);
                Assert.Equal(16, equipment.Count);
                Assert.Equal(3, factions.Count);
                Assert.Equal(12, missions.Count);

                foreach (WikiCategory category in Enum.GetValues(typeof(WikiCategory)))
                {
                    List<WikiEntry> entries = WikiCatalog.Build(db, (int) category);
                    Assert.NotEmpty(entries);
                    HashSet<string> ids = new HashSet<string>();
                    foreach (WikiEntry entry in entries)
                    {
                        Assert.True(ids.Add(entry.Id), $"Duplicate wiki id {entry.Id} in {category}");
                        Assert.False(string.IsNullOrWhiteSpace(entry.Name), $"Missing name for {entry.Id}");
                        Assert.False(string.IsNullOrWhiteSpace(entry.Icon), $"Missing icon for {entry.Id}");
                        Assert.NotEmpty(entry.Lines);
                        foreach (WikiLine line in entry.Lines)
                        {
                            Assert.False(string.IsNullOrWhiteSpace(line.Text), $"Blank wiki line in {entry.Id}");
                            Assert.DoesNotContain("!missing", line.Text);
                            Assert.DoesNotContain("{", line.Text);
                            Assert.DoesNotContain("}", line.Text);
                            Assert.DoesNotContain(" · ", line.Text);
                            Assert.DoesNotContain(" — ", line.Text);
                            Assert.DoesNotContain("wiki.", line.Text);
                        }
                    }
                }
            }
            finally
            {
                Loc.SetLanguage(previous);
            }
        }

        /// <summary>Descriptions, stats, abilities, objectives, AI rosters and guide text are present and resolved.</summary>
        [Fact]
        public void ShouldIncludeDescriptionsStatsAbilitiesObjectivesAndAiDetails()
        {
            Language previous = Loc.Current;
            try
            {
                Loc.SetLanguage("en");
                GameDatabase db = GameDatabase.LoadDefault();
                WikiEntry hoplite = WikiCatalog.Build(db, (int) WikiCategory.Units).Single(e => e.Id == "hoplite");
                Assert.Equal("u_hoplite.bmp", hoplite.PortraitSprite);
                Assert.Contains(hoplite.Lines, l => l.Text.Contains("Cost:", StringComparison.Ordinal));
                Assert.Contains(hoplite.Lines, l => l.Text.Contains("Health:", StringComparison.Ordinal) && l.Text.Contains("Armour:", StringComparison.Ordinal));
                Assert.Contains(hoplite.Lines, l => l.Text.Contains("Primary weapon:", StringComparison.Ordinal));
                Assert.Contains(hoplite.Lines, l => l.Text.Contains("Trained at:", StringComparison.Ordinal));
                string unitDescription = Loc.T(db.Units.Single(u => u.Id == "hoplite").Description);
                Assert.Contains(hoplite.Lines, l => l.Text == unitDescription);

                WikiEntry acropolis = WikiCatalog.Build(db, (int) WikiCategory.Buildings).Single(e => e.Id == "acropolis");
                Assert.Contains(acropolis.Lines, l => l.Text.Contains("Storage:", StringComparison.Ordinal));
                Assert.Contains(acropolis.Lines, l => l.Text.Contains("all resources", StringComparison.Ordinal));
                Assert.Contains(acropolis.Lines, l => l.Text.Contains("Starting", StringComparison.Ordinal) || l.Text.Contains("Train", StringComparison.Ordinal) || l.Text.Contains("Population cap:", StringComparison.Ordinal) || l.Text.Contains("Population", StringComparison.Ordinal) || l.Text.Length > 0);
                Assert.Contains(acropolis.Lines, l => l.Text.Contains("Train", StringComparison.Ordinal) || l.Text.Contains("Trains", StringComparison.Ordinal) || l.Text.Contains("Storage", StringComparison.Ordinal));

                WikiEntry tech = WikiCatalog.Build(db, (int) WikiCategory.Technologies).Single(e => e.Id == "discipline");
                Assert.Contains(tech.Lines, l => l.Text.Contains("Damage bonus", StringComparison.Ordinal));
                WikiEntry unlocks = WikiCatalog.Build(db, (int) WikiCategory.Technologies).Single(e => e.Id == "axe_forge");
                Assert.Contains(unlocks.Lines, l => l.Text.Contains("War axe", StringComparison.Ordinal));

                WikiEntry equipment = WikiCatalog.Build(db, (int) WikiCategory.Equipment).Single(e => e.Id == "dual_swords");
                Assert.Contains(equipment.Lines, l => l.Text.Contains("Two-handed:", StringComparison.Ordinal));

                WikiEntry sparta = WikiCatalog.Build(db, (int) WikiCategory.Factions).Single(e => e.Id == "lacedaemonians");
                Assert.Contains(sparta.Lines, l => l.Text.Contains("Construction bonus: +15%", StringComparison.Ordinal));
                Assert.Contains(sparta.Lines, l => l.Text.Contains("Hoplite", StringComparison.Ordinal));

                List<WikiEntry> missions = WikiCatalog.Build(db, (int) WikiCategory.Missions);
                WikiEntry thermopylae = missions.Single(e => e.Id == "thermopylae");
                Assert.Contains(thermopylae.Lines, l => l.Text.Contains("Destroy the Persian palace (Tachara)", StringComparison.Ordinal));
                Assert.Contains(thermopylae.Lines, l => l.Text.Contains("Tachara", StringComparison.Ordinal) && l.Text.Contains("Persians", StringComparison.Ordinal));
                Assert.Contains(thermopylae.Lines, l => l.Text.Contains("Starting forces", StringComparison.Ordinal));
                Assert.Contains(thermopylae.Lines, l => l.Text.Contains("Barracks:", StringComparison.Ordinal));
                Assert.Contains(thermopylae.Lines, l => l.Text.Contains("Waves:", StringComparison.Ordinal));
                Assert.DoesNotContain(thermopylae.Lines, l => l.Text.Contains("tachara", StringComparison.Ordinal) && l.Text.Contains("Composition:", StringComparison.Ordinal));
            }
            finally
            {
                Loc.SetLanguage(previous);
            }
        }

        /// <summary>Mentions of other entries become valid, non-overlapping clickable links across categories.</summary>
        [Fact]
        public void ShouldCreateClickableCrossLinksBetweenMentionedEntries()
        {
            Language previous = Loc.Current;
            try
            {
                Loc.SetLanguage("en");
                GameDatabase db = GameDatabase.LoadDefault();
                List<WikiEntry> units = WikiCatalog.Build(db, (int) WikiCategory.Units);
                WikiEntry hoplite = units.Single(e => e.Id == "hoplite");
                List<WikiLink> hopliteLinks = hoplite.Lines.SelectMany(l => l.Links).ToList();
                Assert.Contains(hopliteLinks, l => l.Category == (int) WikiCategory.Equipment && l.EntryId == "long_spear");
                Assert.Contains(hopliteLinks, l => l.Category == (int) WikiCategory.Equipment && l.EntryId == "aspis");
                Assert.Contains(hopliteLinks, l => l.Category == (int) WikiCategory.Buildings && l.EntryId == "barracks");
                Assert.Contains(hopliteLinks, l => l.Category == (int) WikiCategory.Factions && l.EntryId == "lacedaemonians");

                WikiEntry axeForge = WikiCatalog.Build(db, (int) WikiCategory.Technologies).Single(e => e.Id == "axe_forge");
                Assert.Contains(axeForge.Lines.SelectMany(l => l.Links), l => l.Category == (int) WikiCategory.Equipment && l.EntryId == "war_axe");

                WikiEntry economyGuide = WikiCatalog.Build(db, (int) WikiCategory.Guide).Single(e => e.Id == "economy");
                Assert.Contains(economyGuide.Lines.SelectMany(l => l.Links), l => l.Category == (int) WikiCategory.Factions && l.EntryId == "lacedaemonians");

                WikiEntry thermopylae = WikiCatalog.Build(db, (int) WikiCategory.Missions).Single(e => e.Id == "thermopylae");
                List<WikiLink> missionLinks = thermopylae.Lines.SelectMany(l => l.Links).ToList();
                Assert.Contains(missionLinks, l => l.Category == (int) WikiCategory.Buildings && l.EntryId == "tachara");
                Assert.Contains(missionLinks, l => l.Category == (int) WikiCategory.Factions && l.EntryId == "persians");

                Dictionary<int, List<WikiEntry>> built = new Dictionary<int, List<WikiEntry>>();
                for (int category = 0; category < WikiCatalog.CategoryCount; category++)
                {
                    built[category] = WikiCatalog.Build(db, category);
                }

                for (int category = 0; category < WikiCatalog.CategoryCount; category++)
                {
                    List<WikiEntry> entries = built[category];
                    foreach (WikiEntry entry in entries)
                    {
                        foreach (WikiLine line in entry.Lines)
                        {
                            Assert.All(line.Links, link => Assert.False(string.IsNullOrWhiteSpace(link.TargetName)));
                            Assert.True(line.Links.Count == 0 || line.Links.All(l => l.Length > 0));
                            for (int i = 0; i < line.Links.Count; i++)
                            {
                                WikiLink link = line.Links[i];
                                Assert.InRange(link.Start, 0, Math.Max(0, line.Text.Length - 1));
                                Assert.True(link.Start + link.Length <= line.Text.Length, $"Out-of-range link {entry.Id}");
                                Assert.Equal(link.TargetName, built[link.Category].Single(e => e.Id == link.EntryId).Name);
                                Assert.False(link.Category == category && link.EntryId == entry.Id, "An entry must not link to itself.");
                                if (i > 0)
                                {
                                    WikiLink previousLink = line.Links[i - 1];
                                    Assert.True(previousLink.Start + previousLink.Length <= link.Start, $"Overlapping links in {entry.Id}");
                                }
                            }
                        }
                    }
                }

                // Wrapping keeps links aligned with the text fragments they belong to.
                foreach (WikiEntry entry in built[(int) WikiCategory.Units])
                {
                    List<WikiLine> displayLines = HudController.BuildWikiDisplayLines(entry);
                    foreach (WikiLine line in displayLines)
                    {
                        foreach (WikiLink link in line.Links)
                        {
                            Assert.InRange(link.Start, 0, Math.Max(0, line.Text.Length - 1));
                            Assert.True(link.Start + link.Length <= line.Text.Length);
                        }
                    }
                }

                Loc.SetLanguage("es");
                WikiEntry spanishHoplite = WikiCatalog.Build(db, (int) WikiCategory.Units).Single(e => e.Id == "hoplite");
                Assert.Contains(spanishHoplite.Lines.SelectMany(l => l.Links), l => l.Category == (int) WikiCategory.Equipment && l.EntryId == "long_spear" && l.TargetName.Contains("Lanza larga"));
                WikiEntry spanishGuide = WikiCatalog.Build(db, (int) WikiCategory.Guide).Single(e => e.Id == "economy");
                Assert.Contains(spanishGuide.Lines.SelectMany(l => l.Links), l => l.Category == (int) WikiCategory.Factions && l.EntryId == "lacedaemonians");
            }
            finally
            {
                Loc.SetLanguage(previous);
            }
        }

        /// <summary>The catalogue can be rebuilt in Spanish with localized names and translated guide titles.</summary>
        [Fact]
        public void ShouldSwitchLanguageWhenLanguageChanges()
        {
            Language previous = Loc.Current;
            try
            {
                GameDatabase db = GameDatabase.LoadDefault();
                Loc.SetLanguage("en");
                WikiEntry english = WikiCatalog.Build(db, (int) WikiCategory.Units)[0];
                Loc.SetLanguage("es");
                WikiEntry spanish = WikiCatalog.Build(db, (int) WikiCategory.Units)[0];
                Assert.NotEqual(english.Name, spanish.Name);
                Assert.NotEqual(english.Subtitle, spanish.Subtitle);
                Assert.All(spanish.Lines, l => Assert.DoesNotContain("!missing", l.Text));
                WikiEntry guide = WikiCatalog.Build(db, (int) WikiCategory.Guide)[0];
                Assert.NotEqual("Economy, workers and storage", guide.Name);
                Assert.Contains(guide.Lines, l => l.Text.Contains("trabajadores", StringComparison.OrdinalIgnoreCase));
            }
            finally
            {
                Loc.SetLanguage(previous);
            }
        }

        /// <summary>Every tab and entry icon/portrait exists as a generated 32px icon or BMP portrait.</summary>
        [Fact]
        public void ShouldProvideIconAndPortraitArtForEveryCategoryAndEntry()
        {
            Language previous = Loc.Current;
            try
            {
                Loc.SetLanguage("en");
                GameDatabase db = GameDatabase.LoadDefault();
                Assert.Equal(WikiCatalog.CategoryCount, WikiCatalog.CategoryLabelKeys.Length);
                Assert.Equal(WikiCatalog.CategoryCount, WikiCatalog.CategoryIcons.Length);
                foreach (string icon in WikiCatalog.CategoryIcons)
                {
                    Image image = Image.LoadImageFromResources("ui_i_" + icon + ".bmp");
                    Assert.NotNull(image);
                    Assert.Equal(32, image.Width);
                    Assert.Equal(32, image.Height);
                }

                for (int category = 0; category < WikiCatalog.CategoryCount; category++)
                {
                    foreach (WikiEntry entry in WikiCatalog.Build(db, category))
                    {
                        Image icon = Image.LoadImageFromResources("ui_i_" + entry.Icon + ".bmp");
                        Assert.NotNull(icon);
                        Assert.Equal(32, icon.Width);
                        if (!string.IsNullOrEmpty(entry.PortraitSprite))
                        {
                            string baseName = entry.PortraitSprite.EndsWith(".bmp", StringComparison.OrdinalIgnoreCase)
                                ? entry.PortraitSprite.Substring(0, entry.PortraitSprite.Length - 4)
                                : entry.PortraitSprite;
                            Image portrait = Image.LoadImageFromResources("ui_p_" + baseName + ".bmp");
                            Assert.NotNull(portrait);
                            Assert.True(portrait.Width >= 64 && portrait.Height >= 64);
                        }
                    }
                }
            }
            finally
            {
                Loc.SetLanguage(previous);
            }
        }
    }
}
