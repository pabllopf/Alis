//  --------------------------------------------------------------------------
//  File:ArtScaleTests.cs
//  Alis Sample RTS - scale and sheet consistency checks for the refined pixel art
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System.Collections.Generic;
using Alis.Core.Graphic;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Presentation.Animation;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Presentation
{
    /// <summary>
    ///     Guards the gameplay sprite scale introduced by the art pass: detailed 48+ px units,
    ///     buildings that fill their tile footprint, and animation sheets whose cells match
    ///     the base sprite dimensions.
    /// </summary>
    public class ArtScaleTests
    {
        /// <summary>Every unit has a detailed base sprite and a 6x6 sheet with matching cells.</summary>
        [Fact]
        public void UnitsShouldUseDetailedSpritesAndMatchingSheets()
        {
            GameDatabase database = GameDatabase.LoadDefault();
            Assert.Equal(67, database.Units.Count);
            foreach (UnitDef unit in database.Units)
            {
                Image baseSprite = Image.LoadImageFromResources(unit.Sprite);
                Assert.NotNull(baseSprite);
                Assert.True(baseSprite.Width >= 48, unit.Id + " base width");
                Assert.True(baseSprite.Height >= 48, unit.Id + " base height");

                string sheetName = AnimationLibrary.UnitSheet(unit.Sprite);
                Image sheet = Image.LoadImageFromResources(sheetName);
                Assert.NotNull(sheet);
                Assert.Equal(0, sheet.Width % AnimationLibrary.UnitColumns);
                Assert.Equal(0, sheet.Height % AnimationLibrary.UnitRows);
                Assert.Equal(baseSprite.Width, sheet.Width / AnimationLibrary.UnitColumns);
                Assert.Equal(baseSprite.Height, sheet.Height / AnimationLibrary.UnitRows);
                Assert.Equal(30, sheet.Height / (baseSprite.Height == 0 ? 1 : baseSprite.Height));
            }

            // Relative scale: large animals, heavy ships and heroes read bigger than line infantry.
            Image hoplite = Image.LoadImageFromResources("u_hoplite.bmp");
            Image elephant = Image.LoadImageFromResources("u_war_elephant.bmp");
            Image horse = Image.LoadImageFromResources("u_horse.bmp");
            Image trireme = Image.LoadImageFromResources("u_trireme.bmp");
            Image bireme = Image.LoadImageFromResources("u_bireme.bmp");
            Assert.NotNull(hoplite);
            Assert.NotNull(elephant);
            Assert.NotNull(horse);
            Assert.NotNull(trireme);
            Assert.NotNull(bireme);
            Assert.Equal(48, hoplite.Width);
            Assert.True(elephant.Width > hoplite.Width);
            Assert.True(trireme.Width > bireme.Width);
            Assert.True(horse.Height >= 48);
            Image chariot = Image.LoadImageFromResources("u_battle_chariot.bmp");
            Image ram = Image.LoadImageFromResources("u_battering_ram.bmp");
            Image camel = Image.LoadImageFromResources("u_camel.bmp");
            Assert.NotNull(chariot);
            Assert.NotNull(ram);
            Assert.NotNull(camel);
            Assert.True(chariot.Width > hoplite.Width, "Chariots with crew and horses must read wider than infantry.");
            Assert.True(chariot.Height > 48, "Chariot canvas should leave room for full-size horses and crew.");
            Assert.True(ram.Width >= 64, "The battering ram needs a clear canvas for wheels, roof and bronze head.");
            Assert.True(camel.Width >= 48 && camel.Height >= 48);
        }

        /// <summary>Every building sprite and sheet cell spans exactly its simulated footprint.</summary>
        [Fact]
        public void BuildingsShouldFillTheirTileFootprintWithMatchingSheets()
        {
            GameDatabase database = GameDatabase.LoadDefault();
            Assert.Equal(70, database.Buildings.Count);
            foreach (BuildingDef building in database.Buildings)
            {
                Image baseSprite = Image.LoadImageFromResources("b_" + building.Id + ".bmp");
                Assert.NotNull(baseSprite);
                Assert.Equal(building.Width * 32, baseSprite.Width);
                Assert.Equal(building.Height * 32, baseSprite.Height);

                string sheetName = AnimationLibrary.BuildingSheet(building.Id);
                Image sheet = Image.LoadImageFromResources(sheetName);
                Assert.NotNull(sheet);
                int columns = AnimationLibrary.UsesFortificationSheet(building.Id)
                    ? AnimationLibrary.FortificationColumns
                    : AnimationLibrary.BuildingColumns;
                int rows = AnimationLibrary.UsesFortificationSheet(building.Id)
                    ? AnimationLibrary.FortificationRows
                    : AnimationLibrary.BuildingRows;
                Assert.Equal(baseSprite.Width, sheet.Width / columns);
                Assert.Equal(baseSprite.Height, sheet.Height / rows);
                Assert.Equal(0, sheet.Width % columns);
                Assert.Equal(0, sheet.Height % rows);
            }

            Assert.Equal(128, Image.LoadImageFromResources("b_acropolis.bmp").Width);
            Assert.Equal(128, Image.LoadImageFromResources("b_tachara.bmp").Width);
            Assert.Equal(128, Image.LoadImageFromResources("b_pharaohs_house.bmp").Width);
            Assert.Equal(96, Image.LoadImageFromResources("b_shipyard.bmp").Width);
            Assert.Equal(64, Image.LoadImageFromResources("b_oasis.bmp").Width);
        }

        /// <summary>Props and ambient sheets keep explicit detailed sizes and matching cells.</summary>
        [Fact]
        public void PropsShouldHaveRefinedSizesAndConsistentAmbientSheets()
        {
            Image tree = Image.LoadImageFromResources("p_tree.bmp");
            Image gold = Image.LoadImageFromResources("p_gold.bmp");
            Image hunt = Image.LoadImageFromResources("p_hunt.bmp");
            Image arrow = Image.LoadImageFromResources("p_arrow.bmp");
            Image construction = Image.LoadImageFromResources("p_construction.bmp");
            Assert.NotNull(tree);
            Assert.NotNull(gold);
            Assert.NotNull(hunt);
            Assert.NotNull(arrow);
            Assert.NotNull(construction);
            Assert.Equal(48, tree.Width);
            Assert.Equal(56, tree.Height);
            Assert.Equal(48, gold.Width);
            Assert.Equal(40, gold.Height);
            Assert.Equal(48, hunt.Width);
            Assert.Equal(40, hunt.Height);
            Assert.Equal(16, arrow.Width);
            Assert.Equal(6, arrow.Height);
            Assert.Equal(64, construction.Width);
            Assert.Equal(64, construction.Height);

            foreach ((string baseName, string sheetName, int cols) in new[]
                     {
                         ("p_tree.bmp", "p_tree_sheet.bmp", 4),
                         ("p_gold.bmp", "p_gold_sheet.bmp", 4),
                         ("p_hunt.bmp", "p_hunt_sheet.bmp", 4),
                         ("p_arrow.bmp", "p_arrow_sheet.bmp", 4),
                         ("p_construction.bmp", "p_construction_sheet.bmp", 4),
                     })
            {
                Image baseSprite = Image.LoadImageFromResources(baseName);
                Image sheet = Image.LoadImageFromResources(sheetName);
                Assert.NotNull(sheet);
                Assert.Equal(baseSprite.Width, sheet.Width / cols);
                Assert.Equal(baseSprite.Height, sheet.Height);
            }
        }

        /// <summary>Directional rows and 2.5D facades contain visibly distinct pixel artwork.</summary>
        [Fact]
        public void DirectionalSheetsShouldContainDistinctFacingArtwork()
        {
            Image unitSheet = Image.LoadImageFromResources("u_hoplite_sheet.bmp");
            Assert.NotNull(unitSheet);
            int cellW = unitSheet.Width / AnimationLibrary.UnitColumns;
            int cellH = unitSheet.Height / AnimationLibrary.UnitRows;
            int first = HashCell(unitSheet, 0, 0, cellW, cellH);
            HashSet<int> unitHashes = new HashSet<int> { first };
            for (int direction = 0; direction < AnimationLibrary.UnitCanonicalDirections; direction++)
            {
                unitHashes.Add(HashCell(unitSheet, 0, direction * AnimationLibrary.UnitClipRows * cellH, cellW, cellH));
            }

            Assert.True(unitHashes.Count >= 4, "All canonical unit facings should differ visually.");

            Image buildingSheet = Image.LoadImageFromResources("b_acropolis_sheet.bmp");
            Assert.NotNull(buildingSheet);
            int bw = buildingSheet.Width / AnimationLibrary.BuildingColumns;
            int bh = buildingSheet.Height / AnimationLibrary.BuildingRows;
            HashSet<int> facadeHashes = new HashSet<int>();
            for (int facade = 0; facade < AnimationLibrary.BuildingDirections; facade++)
            {
                facadeHashes.Add(HashCell(buildingSheet, 0, facade * AnimationLibrary.BuildingClipRows * bh, bw, bh));
            }

            Assert.True(facadeHashes.Count >= 3, "The 2.5D building facades should differ visually.");

            Image wallSheet = Image.LoadImageFromResources("b_stone_wall_sheet.bmp");
            Assert.NotNull(wallSheet);
            int ww = wallSheet.Width / AnimationLibrary.FortificationColumns;
            int wh = wallSheet.Height / AnimationLibrary.FortificationRows;
            HashSet<int> maskHashes = new HashSet<int>();
            for (int mask = 0; mask < AnimationLibrary.FortificationMasks; mask++)
            {
                maskHashes.Add(HashCell(wallSheet, 0, mask * wh, ww, wh));
            }

            Assert.True(maskHashes.Count >= 8, "Wall connection masks should produce distinct corners and junctions.");

            Image gateSheet = Image.LoadImageFromResources("b_gate_sheet.bmp");
            Assert.NotNull(gateSheet);
            int closedHash = HashCell(gateSheet, 0, 10 * wh, ww, wh);
            int openHash = HashCell(gateSheet, 0, (AnimationLibrary.FortificationMasks + 10) * wh, ww, wh);
            Assert.NotEqual(closedHash, openHash);
        }

        /// <summary>
        /// Hashes the cell using the specified sheet
        /// </summary>
        /// <param name="sheet">The sheet</param>
        /// <param name="x0">The </param>
        /// <param name="y0">The </param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <returns>The int</returns>
        private static int HashCell(Image sheet, int x0, int y0, int w, int h)
        {
            unchecked
            {
                int hash = 17;
                for (int y = y0; y < y0 + h && y < sheet.Height; y++)
                {
                    for (int x = x0; x < x0 + w && x < sheet.Width; x++)
                    {
                        int index = (y * sheet.Width + x) * 4;
                        hash = hash * 31 + sheet.Data[index];
                        hash = hash * 31 + sheet.Data[index + 1];
                        hash = hash * 31 + sheet.Data[index + 2];
                        hash = hash * 31 + sheet.Data[index + 3];
                    }
                }

                return hash;
            }
        }
    }
}
