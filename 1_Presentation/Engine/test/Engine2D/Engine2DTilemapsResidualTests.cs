using System.Collections.Generic;
using System.Linq;
using Alis.App.Engine.Engine2D;
using Alis.Core.Aspect.Math.Vector;
using Xunit;

namespace Alis.App.Engine.Test.Engine2D
{
    /// <summary>Residual coverage for tile sets, chunks, serialization, autotiling and hex rounding.</summary>
    public class Engine2DTilemapsResidualTests
    {
        /// <summary>
        /// Creates the set
        /// </summary>
        /// <returns>The set</returns>
        private static TileSet CreateSet()
        {
            TileSet set = new TileSet { TileWidth = 32, TileHeight = 32 };
            for (int id = 1; id <= 3; id++)
            {
                Assert.True(set.RegisterTile(new TileDefinition
                {
                    Id = id, Name = "T" + id, Column = id, Row = 0, TerrainId = 1
                }, out string error), error);
            }

            return set;
        }

        /// <summary>
        /// Tests that tile set covers rule replacement null clone and chunk count and views
        /// </summary>
        [Fact]
        public void TileSet_CoversRuleReplacementNullCloneAndChunkCountAndViews()
        {
            TileSet set = CreateSet();
            set.RegisterTerrainRule(null);
            TileAutotileRule first = new TileAutotileRule { TerrainId = 7 };
            set.RegisterTerrainRule(first);
            TileAutotileRule second = new TileAutotileRule { TerrainId = 7 };
            second.SetMask(0, 2);
            set.RegisterTerrainRule(second);
            Assert.Equal(2, set.GetTerrainRule(7).MaskToTileIds[0]);

            set.Tiles.Add(null);
            TileSet clone = set.Clone();
            Assert.True(clone.Tiles.Count >= 3);

            TileMap map = new TileMap { TileSet = set };
            map.AddLayer("Ground");
            map.SetTile(0, 0, 0, 1);
            map.SetTile(0, 1, 0, 2);
            TileChunk chunk = map.Layers[0].LoadedChunks.First();
            Assert.Equal(2, chunk.Count);
            string json = map.Serialize();
            Assert.Contains("\"Cells\"", json);
            List<TileCellView> views = map.GetCellsInBounds(0,
                new Bounds2D(new Vector2F(-10f, -10f), new Vector2F(100f, 100f)));
            Assert.Equal(2, views.Count);
            Assert.Equal(0, views[0].LayerIndex);
        }

        /// <summary>
        /// Tests that autotile updates top bottom masks and rewrites existing cell
        /// </summary>
        [Fact]
        public void Autotile_UpdatesTopBottomMasksAndRewritesExistingCell()
        {
            TileSet set = CreateSet();
            TileAutotileRule rule = new TileAutotileRule { TerrainId = 1 };
            rule.SetMask(0, 1).SetMask(1, 2).SetMask(5, 3);
            set.RegisterTerrainRule(rule);
            TileMap map = new TileMap { TileSet = set };
            map.AddLayer("Ground");
            map.SetTile(0, 2, 1, 1);
            map.SetTile(0, 2, 2, 1);
            Assert.Equal(2, map.GetTile(0, 2, 2).TileId);
            map.SetTile(0, 2, 3, 1);
            Assert.Equal(3, map.GetTile(0, 2, 2).TileId);
        }

        /// <summary>
        /// Tests that hex world to cell covers both cube rounding corrections
        /// </summary>
        [Fact]
        public void HexWorldToCell_CoversBothCubeRoundingCorrections()
        {
            TileMap map = new TileMap
            {
                Orientation = TileMapOrientation.Hex,
                TileSet = new TileSet { TileWidth = 32, TileHeight = 32 }
            };
            map.WorldToCell(new Vector2F(22.4f, 4.8f), out int q1, out int r1);
            Assert.Equal(1, q1);
            Assert.Equal(0, r1);
            map.WorldToCell(new Vector2F(16f, 14.4f), out int q2, out int r2);
            Assert.Equal(0, q2);
            Assert.Equal(1, r2);
        }
    }
}
