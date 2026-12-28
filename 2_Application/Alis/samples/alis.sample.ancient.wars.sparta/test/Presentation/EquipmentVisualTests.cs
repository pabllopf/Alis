//  --------------------------------------------------------------------------
//  File:EquipmentVisualTests.cs
//  Alis Sample RTS - per-equipment icons and animated overlay sheets
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System.Collections.Generic;
using System.Linq;
using Alis.Core.Graphic;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Presentation;
using Alis.Sample.Ancient.Wars.Sparta.Game.Presentation.Animation;
using Alis.Sample.Ancient.Wars.Sparta.Game.Wiki;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Presentation
{
    /// <summary>Verifies every equipment piece has a unique representative icon and animation sheet.</summary>
    [Collection("Localization")]
    public class EquipmentVisualTests
    {
        /// <summary>Each equipment piece owns a distinct 32x32 icon used by the wiki and gameplay helpers.</summary>
        [Fact]
        public void EveryEquipmentShouldHaveAUniqueRepresentativeIcon()
        {
            GameDatabase db = GameDatabase.LoadDefault();
            HashSet<int> hashes = new HashSet<int>();
            foreach (EquipmentDef equipment in db.Equipment)
            {
                Image icon = Image.LoadImageFromResources("ui_i_equip_" + equipment.Id + ".bmp");
                Assert.NotNull(icon);
                Assert.Equal(32, icon.Width);
                Assert.Equal(32, icon.Height);
                Assert.True(hashes.Add(HashImage(icon)), equipment.Id + " icon must be distinct");
                Assert.Equal("equip_" + equipment.Id, UiAssets.EquipmentIconName(equipment.Id));
            }

            List<WikiEntry> entries = WikiCatalog.Build(db, (int) WikiCategory.Equipment);
            Assert.Equal(db.Equipment.Count, entries.Count);
            foreach (WikiEntry entry in entries)
            {
                Assert.Equal("equip_" + entry.Id, entry.Icon);
            }
        }

        /// <summary>Every faction technology owns a distinct representative icon used by research and wiki.</summary>
        [Fact]
        public void EveryTechnologyShouldHaveAUniqueRepresentativeIconAndWikiIcon()
        {
            GameDatabase db = GameDatabase.LoadDefault();
            HashSet<int> hashes = new HashSet<int>();
            foreach (TechDef tech in db.Techs)
            {
                Image icon = Image.LoadImageFromResources("ui_i_tech_" + tech.Id + ".bmp");
                Assert.NotNull(icon);
                Assert.Equal(32, icon.Width);
                Assert.Equal(32, icon.Height);
                Assert.True(hashes.Add(HashImage(icon)), tech.Id + " technology icon must be distinct");
                Assert.Equal("tech_" + tech.Id, UiAssets.TechIconName(tech.Id));
                Assert.NotNull(UiAssets.TechIcon(tech.Id));
            }

            List<WikiEntry> entries = WikiCatalog.Build(db, (int) WikiCategory.Technologies);
            Assert.Equal(db.Techs.Count, entries.Count);
            foreach (WikiEntry entry in entries)
            {
                Assert.Equal("tech_" + entry.Id, entry.Icon);
            }
        }

        /// <summary>Every unit owns a distinct training preview icon and loadout portrait with its weapon icons.</summary>
        [Fact]
        public void EveryUnitShouldHaveAUniqueTrainingPreviewIconAndLoadoutPortrait()
        {
            GameDatabase db = GameDatabase.LoadDefault();
            HashSet<int> iconHashes = new HashSet<int>();
            HashSet<int> portraitHashes = new HashSet<int>();
            foreach (UnitDef unit in db.Units)
            {
                Image icon = Image.LoadImageFromResources("ui_i_unit_" + unit.Id + ".bmp");
                Assert.NotNull(icon);
                Assert.Equal(32, icon.Width);
                Assert.Equal(32, icon.Height);
                Assert.True(iconHashes.Add(HashImage(icon)), unit.Id + " training preview icon must be distinct");
                Image preview = Image.LoadImageFromResources("ui_p_unit_" + unit.Id + ".bmp");
                Assert.NotNull(preview);
                Assert.Equal(96, preview.Width);
                Assert.Equal(96, preview.Height);
                Assert.True(portraitHashes.Add(HashImage(preview)), unit.Id + " loadout portrait must be distinct");
                Assert.Equal("unit_" + unit.Id, UiAssets.UnitPreviewIconName(unit.Id));
                Assert.NotNull(UiAssets.UnitPreviewIcon(unit.Id));
                Assert.NotNull(UiAssets.UnitPreviewPortrait(unit.Id));
            }

            List<WikiEntry> entries = WikiCatalog.Build(db, (int) WikiCategory.Units);
            Assert.Equal(db.Units.Count, entries.Count);
            foreach (WikiEntry entry in entries)
            {
                Assert.Equal("unit_" + entry.Id, entry.Icon);
                Assert.NotNull(UiAssets.UnitPreviewPortrait(entry.Id));
            }
        }

        /// <summary>Every weapon and shield has its own directional 6x30 animation sheet.</summary>
        [Fact]
        public void EveryEquipmentShouldHaveItsOwnAnimationSheet()
        {
            GameDatabase db = GameDatabase.LoadDefault();
            HashSet<int> hashes = new HashSet<int>();
            foreach (EquipmentDef equipment in db.Equipment)
            {
                string sheetName = AnimationLibrary.EquipmentSheet(equipment.Id);
                Assert.Equal("e_" + equipment.Id + "_sheet.bmp", sheetName);
                Image sheet = Image.LoadImageFromResources(sheetName);
                Assert.NotNull(sheet);
                Assert.Equal(48 * AnimationLibrary.UnitColumns, sheet.Width);
                Assert.Equal(48 * AnimationLibrary.UnitRows, sheet.Height);
                Assert.True(CountOpaque(sheet) > 0, equipment.Id + " sheet must contain visible art");
                Assert.True(hashes.Add(HashImage(sheet)), equipment.Id + " animation must be distinct");
                for (int direction = 0; direction < AnimationLibrary.UnitDirections; direction++)
                {
                    foreach (string clipName in AnimationLibrary.UnitClipNames)
                    {
                        SpriteAnimationClip clip = AnimationLibrary.EquipmentClip(sheetName, clipName, direction);
                        Assert.Equal(sheetName, clip.Resource);
                        Assert.True(clip.StartFrame >= 0 && clip.StartFrame + clip.FrameCount <= clip.Columns * clip.Rows);
                    }
                }
            }
        }

        /// <summary>Live-loadout humanoid military units compose equipment overlays; workers keep baked tools.</summary>
        [Fact]
        public void MilitaryHumanoidsShouldUseEquipmentOverlays()
        {
            GameDatabase db = GameDatabase.LoadDefault();
            int overlayUnits = 0;
            foreach (UnitDef unit in db.Units)
            {
                if (!AnimationLibrary.UsesEquipmentOverlay(unit.Id))
                {
                    continue;
                }

                overlayUnits++;
                Assert.False(unit.IsWorker);
                Assert.True(unit.CanEquipWeapons || unit.IsMilitary, unit.Id);
                Image body = Image.LoadImageFromResources(AnimationLibrary.UnitSheet(unit.Sprite));
                Assert.NotNull(body);
                Image weapon = Image.LoadImageFromResources(AnimationLibrary.EquipmentSheet(unit.DefaultPrimaryWeapon));
                Assert.NotNull(weapon);
            }

            Assert.Equal(14, overlayUnits);
            Assert.False(AnimationLibrary.UsesEquipmentOverlay("helot"));
            Assert.False(AnimationLibrary.UsesEquipmentOverlay("healer"));
            Assert.False(AnimationLibrary.UsesEquipmentOverlay(null));
        }

        /// <summary>
        /// Hashes the image using the specified image
        /// </summary>
        /// <param name="image">The image</param>
        /// <returns>The hash</returns>
        private static int HashImage(Image image)
        {
            int hash = 17;
            byte[] data = image.Data;
            for (int i = 0; i < data.Length; i++)
            {
                hash = unchecked(hash * 31 + data[i]);
            }

            return hash;
        }

        /// <summary>
        /// Counts the opaque using the specified image
        /// </summary>
        /// <param name="image">The image</param>
        /// <returns>The count</returns>
        private static int CountOpaque(Image image)
        {
            int count = 0;
            byte[] data = image.Data;
            for (int i = 3; i < data.Length; i += 4)
            {
                if (data[i] > 0)
                {
                    count++;
                }
            }

            return count;
        }
    }
}
