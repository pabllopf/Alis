//  --------------------------------------------------------------------------
//  File:UiThemeAndHudTests.cs
//  Alis Sample RTS - UI skin, asset cache, HUD state and wiki wrapping tests
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Ui;
using Alis.Sample.Ancient.Wars.Sparta.Game;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Localization;
using Alis.Sample.Ancient.Wars.Sparta.Game.Missions;
using Alis.Sample.Ancient.Wars.Sparta.Game.Presentation;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;
using Alis.Sample.Ancient.Wars.Sparta.Game.Wiki;
using Alis.Sample.Ancient.Wars.Sparta.Test.Sim;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Presentation
{
    /// <summary>Exercises original UI skin primitives, asset lookup and testable HUD/wiki helpers.</summary>
    public class UiThemeAndHudTests
    {
        /// <summary>The image cache loads real pack icons/portraits once and safely rejects missing names.</summary>
        [Fact]
        public void UiAssets_ShouldLoadCacheAndRejectMissingArt()
        {
            Image icon = UiAssets.Load("ui_i_gold.bmp");
            Assert.NotNull(icon);
            Assert.Same(icon, UiAssets.Load("ui_i_gold.bmp"));
            Assert.Same(icon, UiAssets.Icon("gold"));
            Image portrait = UiAssets.Portrait("u_hoplite.bmp");
            Assert.NotNull(portrait);
            Assert.Same(portrait, UiAssets.Portrait("u_hoplite"));
            Assert.Null(UiAssets.Load(null));
            Assert.Null(UiAssets.Load(string.Empty));
            Assert.Null(UiAssets.Icon(null));
            Assert.Null(UiAssets.Icon("missing_icon_name"));
            Assert.Null(UiAssets.Load("missing_image.bmp"));
            Assert.Null(UiAssets.Load("missing_image.bmp"));
            Assert.Null(UiAssets.Portrait(null));
            Assert.Null(UiAssets.Portrait(string.Empty));
            Assert.Null(UiAssets.Icon("missing_icon_name"));
            foreach (string confirmationIcon in new[] { "ok", "check", "cross" })
            {
                Image glyph = UiAssets.Icon(confirmationIcon);
                Assert.NotNull(glyph);
                Assert.Equal(32, glyph.Width);
                Assert.Equal(32, glyph.Height);
            }
        }

        /// <summary>Contextual cursor keys map to the right action artwork and the custom arrow exists.</summary>
        [Fact]
        public void ContextualCursorIcons_ShouldMapActionsAndExposeArtwork()
        {
            Assert.Equal("attack", HudController.CursorIconForKey("cursor.attack"));
            Assert.Equal("repair", HudController.CursorIconForKey("cursor.repair"));
            Assert.Equal("build", HudController.CursorIconForKey("cursor.build"));
            Assert.Equal("building", HudController.CursorIconForKey("cursor.production"));
            Assert.Equal("axe", HudController.CursorIconForKey("cursor.gather"));
            Assert.Equal("hunt", HudController.CursorIconForKey("cursor.hunt"));
            Assert.Equal("build", HudController.CursorIconForKey("cursor.gold_hint"));
            Assert.Equal("move", HudController.CursorIconForKey("cursor.move"));
            Assert.Equal("worker", HudController.CursorIconForKey("cursor.crew"));
            Assert.Equal("mount", HudController.CursorIconForKey("cursor.mount"));
            Assert.Equal("embark", HudController.CursorIconForKey("cursor.embark"));
            Assert.Equal(string.Empty, HudController.CursorIconForKey(null));
            Assert.Equal(string.Empty, HudController.CursorIconForKey("cursor.unknown"));

            foreach (string icon in new[] { "axe", "hunt", "attack", "repair", "build", "move", "mount", "embark", "worker" })
            {
                Assert.NotNull(UiAssets.Icon(icon));
            }

            Assert.NotNull(UiAssets.Load("ui_cursor_arrow.bmp"));
        }

        /// <summary>Every buildable structure exposes a distinct 32x32 icon used by the helot build palette.</summary>
        [Fact]
        public void BuildingIcons_ShouldProvideUniqueArtworkForEveryBuildableStructure()
        {
            GameDatabase database = TestWorld.Database();
            List<BuildingDef> buildable = database.Buildings.Where(b => b.Buildable).ToList();
            Assert.Equal(63, buildable.Count);
            HashSet<int> hashes = new HashSet<int>();
            foreach (BuildingDef building in buildable)
            {
                Image icon = Image.LoadImageFromResources("ui_i_b_" + building.Id + ".bmp");
                Assert.NotNull(icon);
                Assert.Equal(32, icon.Width);
                Assert.Equal(32, icon.Height);
                unchecked
                {
                    int hash = 17;
                    for (int i = 0; i < icon.Data.Length; i++)
                    {
                        hash = hash * 31 + icon.Data[i];
                    }

                    Assert.True(hashes.Add(hash), "Duplicate building icon for " + building.Id);
                }
            }

            foreach (WikiEntry entry in WikiCatalog.Build(database, (int) WikiCategory.Buildings))
            {
                Assert.Equal("b_" + entry.Id, entry.Icon);
            }
        }

        /// <summary>FitText keeps labels inside fixed-width buttons and truncates long strings with an ellipsis.</summary>
        [Fact]
        public void UiTheme_FitText_ShouldTruncateToAvailableWidth()
        {
            Assert.Equal(string.Empty, UiTheme.FitText(null, 100f));
            Assert.Equal(string.Empty, UiTheme.FitText(string.Empty, 100f));
            Assert.Equal(string.Empty, UiTheme.FitText("abc", 0f));
            Assert.Equal("abcdef", UiTheme.FitText("abcdef", 36f, 1f));
            Assert.Equal("abc...", UiTheme.FitText("abcdefgh", 36f, 1f));
            Assert.Equal("abc", UiTheme.FitText("abcdef", 18f, 1f));
            Assert.Equal("ab", UiTheme.FitText("abcdef", 12f, 1f));
            Assert.Equal("abc...", UiTheme.FitText("abcdefgh", 18f, 0.5f));
            Assert.Equal("abcdefgh", UiTheme.FitText("abcdefgh", 24f, 0.5f));
            Assert.Equal("Nivel", UiTheme.FitText("Nivel", 200f, 0.8f));
        }

        /// <summary>All skin primitives queue valid rectangles/images without requiring an OpenGL context.</summary>
        [Fact]
        public void UiTheme_ShouldQueuePanelButtonsIconsBarsPortraitsAndOrnaments()
        {
            UiBatch batch = new UiBatch();
            UiTheme.DrawPanel(batch, 10f, 10f, 200f, 100f);
            int afterPanel = batch.Count;
            Assert.True(afterPanel > 10);

            UiTheme.DrawPanel(batch, 0f, 0f, 20f, 20f, true);
            UiTheme.DrawOrnament(batch, 10f, 50f, 130f);
            UiTheme.DrawOrnament(batch, 10f, 60f, 130f, UiTheme.Gold);
            UiTheme.DrawRivet(batch, 5f, 5f);
            UiTheme.DrawButton(batch, 20f, 20f, 120f, 28f, "Button", false, false, true);
            UiTheme.DrawButton(batch, 20f, 20f, 120f, 28f, "Button", true, false, true);
            UiTheme.DrawButton(batch, 20f, 20f, 120f, 28f, "Button", true, true, true, 1.1f, "gold");
            UiTheme.DrawButton(batch, 20f, 20f, 120f, 28f, "Disabled", false, false, false, 1f, "missing");
            UiTheme.DrawIconCell(batch, 0f, 0f, 32f, 32f, "missing", false, false, true);
            UiTheme.DrawIconCell(batch, 0f, 0f, 32f, 32f, "gold", true, true, true, 1.5f);
            UiTheme.DrawIconCell(batch, 0f, 0f, 32f, 32f, "gold", false, false, false, 0.25f);
            UiTheme.DrawBar(batch, 0f, 0f, 100f, 8f, -1f, UiTheme.Good);
            UiTheme.DrawBar(batch, 0f, 0f, 100f, 8f, 0.4f, UiTheme.Warning);
            UiTheme.DrawBar(batch, 0f, 0f, 100f, 8f, 1.5f, UiTheme.Danger);
            UiTheme.DrawPortrait(batch, null, 0f, 0f, 64f, 64f);
            Image image = Image.FromRgba(1, 1, new byte[] { 255, 255, 255, 255 });
            UiTheme.DrawPortrait(batch, image, 0f, 0f, 64f, 64f, 0.7f, true);
            UiTheme.DrawPortrait(batch, image, 0f, 0f, 64f, 64f, 0.2f, false);
            UiTheme.DrawDiamond(batch, 20f, 20f, 4f, UiTheme.GoldBright);

            Assert.True(batch.Count > afterPanel + 50);
            Assert.True(batch.Images.Count >= 5);
            Assert.All(batch.Rects, rect => Assert.True(rect.Width > 0f && rect.Height > 0f));
            Assert.NotEqual(UiTheme.Ink, UiTheme.InkSolid);
            Assert.Equal(255, UiTheme.Gold.A);
            Assert.Equal((byte)255, UiTheme.Ink.A);
            Assert.Equal((byte)255, UiTheme.InkSolid.A);
            Assert.Equal((byte)255, UiTheme.Panel.A);
            Assert.Equal((byte)255, UiTheme.PanelLight.A);
            Assert.Contains(batch.Rects, rect => rect.Color.Equals(UiTheme.InkSolid) && rect.Color.A == 255);
        }

        /// <summary>Experience stars count hero levels and warrior veteran ranks and draw yellow pixel stars.</summary>
        [Fact]
        public void ExperienceStars_ShouldUseHeroLevelsVeteranRanksAndDrawYellowPixelStars()
        {
            SimWorld world = TestWorld.Create();
            Unit hoplite = TestWorld.AddUnit(world, "hoplite", 0, 5.5f, 7.5f);
            Unit worker = TestWorld.AddUnit(world, "helot", 0, 7.5f, 7.5f);
            Unit hero = TestWorld.AddUnit(world, "leonidas", 0, 9.5f, 7.5f);
            Assert.Equal(1, HudController.ExperienceStarCount(hoplite));
            hoplite.VeteranLevel = 2;
            Assert.Equal(2, HudController.ExperienceStarCount(hoplite));
            hoplite.VeteranLevel = 3;
            Assert.Equal(3, HudController.ExperienceStarCount(hoplite));
            hoplite.VeteranLevel = 99;
            Assert.Equal(3, HudController.ExperienceStarCount(hoplite));
            Assert.Equal(0, HudController.ExperienceStarCount(worker));
            Assert.Equal(1, HudController.ExperienceStarCount(hero));
            hero.Level = 4;
            Assert.Equal(4, HudController.ExperienceStarCount(hero));
            hero.Level = 99;
            Assert.Equal(6, HudController.ExperienceStarCount(hero));
            hoplite.IsDead = true;
            Assert.Equal(0, HudController.ExperienceStarCount(hoplite));
            Assert.Equal(0, HudController.ExperienceStarCount(null));

            UiBatch batch = new UiBatch();
            UiTheme.DrawStarRow(batch, 100f, 50f, 0);
            Assert.Equal(0, batch.Count);
            UiTheme.DrawStarRow(batch, 100f, 50f, 3, 7f, 1.5f, UiTheme.StarYellow);
            Assert.True(batch.Rects.Count >= 150);
            Assert.All(batch.Rects, rect => Assert.True(rect.Width > 0f && rect.Height > 0f));
            Assert.Contains(batch.Rects, rect => rect.Color.R == UiTheme.StarYellow.R &&
                                                  rect.Color.G == UiTheme.StarYellow.G &&
                                                  rect.Color.B == UiTheme.StarYellow.B &&
                                                  rect.Color.A == 255);
        }

        /// <summary>HUD notification, timer, minimap and hit-test helpers stay deterministic without rendering.</summary>
        [Fact]
        public void HudController_ShouldManageStateTimersAndMinimapMapping()
        {
            string previousNoAudio = Environment.GetEnvironmentVariable("ALIS_RTS_NO_AUDIO");
            Environment.SetEnvironmentVariable("ALIS_RTS_NO_AUDIO", "1");
            try
            {
                RtsGame game = new RtsGame();
                HudController hud = new HudController(game);
                hud.AddNotification(null, AlertKind.Info);
                hud.AddNotification("   ", AlertKind.Info);
                hud.AddNotification("Ready", AlertKind.Success);
                hud.AddLocalizedNotification(string.Empty, AlertKind.Warning);
                hud.AddLocalizedNotification("alert.victory_reason", AlertKind.Success);
                hud.AddLocalizedNotification((LocalizedText) null, AlertKind.Info);
                hud.AddLocalizedNotification(new LocalizedText("Hello", "Hola", "Salut"), AlertKind.Info);
                hud.AddAlertNotification(null);
                hud.AddAlertNotification(new AlertEvent { Key = string.Empty });
                hud.AddAlertNotification(new AlertEvent { Key = "alert.warning", Kind = AlertKind.Warning, HasWorldPosition = true, WorldPosition = new System.Numerics.Vector2(2.5f, 3.5f) });
                hud.AddAlertNotification(new AlertEvent { Key = "alert.danger", Kind = AlertKind.Danger, HasWorldPosition = true, WorldPosition = new System.Numerics.Vector2(4.5f, 5.5f) });
                for (int i = 0; i < 40; i++)
                {
                    hud.AddOrderMarker(new System.Numerics.Vector2(i, i), i % 3);
                    hud.AddNotification("n" + i, AlertKind.Info);
                }

                SimWorld world = TestWorld.Create();
                hud.Update(world, 0.1f);
                hud.Update(world, 0.6f);
                hud.Update(null, 0.2f);
                Assert.True(hud.IsPointerOverHud(10f, 10f, 720));
                Assert.True(hud.IsPointerOverHud(10f, 700f, 720));
                Assert.False(hud.IsPointerOverHud(10f, 300f, 720));
                Assert.False(hud.IsPointerOverRegion(10f, 300f));

                hud.GetMinimapLayout(1280, 720, out float x, out float y, out float width, out float height);
                Assert.Equal(40f, x, 3);
                Assert.Equal(597f, y, 3);
                Assert.Equal(112f, width, 3);
                Assert.Equal(94f, height, 3);
                Assert.True(hud.TryMinimapToSim(x + width * 0.5f, y + height * 0.5f, world.Map, out float simX, out float simY));
                Assert.Equal(world.Map.Width * 0.5f, simX, 3);
                Assert.Equal(world.Map.Height * 0.5f, simY, 3);
                Assert.False(hud.TryMinimapToSim(x - 1f, y, world.Map, out _, out _));
                Assert.False(hud.TryMinimapToSim(x, y, null, out _, out _));

                hud.Reset();
                hud.Update(world, 0.6f);
                UiBatch batch = new UiBatch();
                HudFrame frame = new HudFrame();
                hud.Build(batch, frame);
                Assert.Equal(0, batch.Count);
            }
            finally
            {
                Environment.SetEnvironmentVariable("ALIS_RTS_NO_AUDIO", previousNoAudio);
            }
        }

        /// <summary>Short building names use translation keys when available and truncate fallbacks.</summary>
        [Fact]
        public void HudController_ShouldResolveShortBuildingNames()
        {
            Language previous = Loc.Current;
            try
            {
                Loc.SetLanguage("en");
                string known = HudController.ShortBuildingName("acropolis", new LocalizedText("Fallback", "Respaldo", "Secours"));
                Assert.Equal(Loc.T("short.acropolis"), known);
                string fallback = HudController.ShortBuildingName("unknown_building_id", new LocalizedText("A very long building name", "Nombre muy largo", "Nom très long"));
                Assert.Equal(13, fallback.Length);
                Assert.Equal("A very long b", fallback);
                Assert.Equal(string.Empty, HudController.ShortBuildingName("unknown2", new LocalizedText(string.Empty, string.Empty, string.Empty)));
            }
            finally
            {
                Loc.SetLanguage(previous);
            }
        }

        /// <summary>Long unbroken words are split so wrapped text and tooltips never overflow their boxes.</summary>
        [Fact]
        public void HudController_Wrap_ShouldSplitLongWords()
        {
            List<string> lines = HudController.Wrap("alpha " + new string('x', 20) + " omega", 10).ToList();
            Assert.Contains("alpha", lines);
            Assert.Contains("xxxxxxxxxx", lines);
            Assert.All(lines, line => Assert.True(line.Length <= 10, line));
            Assert.Empty(HudController.Wrap(null, 10));
            Assert.Empty(HudController.Wrap(string.Empty, 10));
            Assert.Equal(new[] { "one", "two" }, HudController.Wrap("one\ntwo", 10).ToList());
        }

        /// <summary>Wiki display wrapping preserves headings, blank separators, newlines and link offsets.</summary>
        [Fact]
        public void HudController_ShouldWrapWikiLinesAndRemapLinks()
        {
            Assert.Empty(HudController.BuildWikiDisplayLines(null));
            Assert.Empty(HudController.BuildWikiDisplayLines(new WikiEntry()));
            Assert.Equal(0, HudController.CountWikiVisualLines(null));

            WikiLine withLink = new WikiLine
            {
                Kind = WikiLineKind.Normal,
                Text = new string('a', 70) + " target " + new string('b', 70)
            };
            withLink.Links.Add(new WikiLink { Category = 0, EntryId = "target", TargetName = "Target", Start = 71, Length = 6 });
            WikiEntry entry = new WikiEntry { Id = "wrapped" };
            entry.Lines.Add(new WikiLine { Kind = WikiLineKind.Heading, Text = "first heading" });
            entry.Lines.Add(new WikiLine { Kind = WikiLineKind.Normal, Text = null });
            entry.Lines.Add(withLink);
            entry.Lines.Add(new WikiLine { Kind = WikiLineKind.Muted, Text = "line one\nline two" });
            entry.Lines.Add(new WikiLine { Kind = WikiLineKind.Heading, Text = "second heading" });

            List<WikiLine> lines = HudController.BuildWikiDisplayLines(entry);
            Assert.True(lines.Count >= 6);
            Assert.Equal("FIRST HEADING", lines[0].Text);
            Assert.Contains(lines, l => l.Text == "second heading".ToUpperInvariant());
            Assert.Contains(lines, l => l.Text == string.Empty);
            bool sawLink = false;
            foreach (WikiLine line in lines)
            {
                foreach (WikiLink link in line.Links)
                {
                    sawLink = true;
                    Assert.InRange(link.Start, 0, line.Text.Length - 1);
                    Assert.True(link.Start + link.Length <= line.Text.Length);
                    Assert.Equal("target", line.Text.Substring(link.Start, link.Length));
                }
            }

            Assert.True(sawLink);
            Assert.Equal(lines.Count, HudController.CountWikiVisualLines(entry));
            Assert.Contains(lines, l => l.Text == "line one");
            Assert.Contains(lines, l => l.Text == "line two");
            Assert.True(HudController.WikiDetailVisibleLines > 0);
            Assert.True(MissionCatalog.Missions.Count > 0);
        }
    }
}
