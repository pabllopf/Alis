using System.Collections.Generic;
using Alis.App.Engine.Engine2D;
using Alis.Core.Aspect.Math.Vector;
using Xunit;

namespace Alis.App.Engine.Test.Engine2D
{
    /// <summary>Tests for tilesets, sparse chunked tilemaps, brushes, autotile, data, animation, collisions and serialization.</summary>
    public class SceneTilemapsTests
    {
        /// <summary>
        /// Creates the tile set
        /// </summary>
        /// <returns>The set</returns>
        private static TileSet CreateTileSet()
        {
            TileSet set = new TileSet
            {
                Id = "dungeon",
                TexturePath = "assets/dungeon.png",
                TileWidth = 32,
                TileHeight = 32,
                Columns = 8,
                Rows = 8,
                Margin = 1,
                Spacing = 2
            };
            Assert.True(set.RegisterTile(new TileDefinition
            {
                Id = 1, Name = "Floor", Column = 1, Row = 0, Data = new TileData { Cost = 1, Surface = "stone" }
            }, out string error), error);
            Assert.True(set.RegisterTile(new TileDefinition
            {
                Id = 2, Name = "Wall", Column = 2, Row = 0, Solid = true, TerrainId = 1,
                Data = new TileData { Cost = 4, Damage = 2f, Surface = "wall", SpawnId = "spawn-wall", Tags = { "solid" } },
                Tags = { "wall" }
            }, out error), error);
            Assert.True(set.RegisterTile(new TileDefinition { Id = 3, Name = "Water", Column = 3, Row = 0, Solid = true, TerrainId = 2 }, out error), error);
            Assert.True(set.RegisterTile(new TileDefinition { Id = 4, Name = "OneWay", Column = 4, Row = 0, OneWay = true }, out error), error);
            Assert.True(set.RegisterTile(new TileDefinition { Id = 5, Name = "WallTop", Column = 5, Row = 0, TerrainId = 1 }, out error), error);
            Assert.True(set.RegisterTile(new TileDefinition
            {
                Id = 10, Name = "WaterA", Column = 0, Row = 1,
                AnimationFrames = { new TileFrame { TileId = 10, Duration = 0.25f }, new TileFrame { TileId = 11, Duration = 0.25f } }
            }, out error), error);
            Assert.True(set.RegisterTile(new TileDefinition { Id = 11, Name = "WaterB", Column = 1, Row = 1 }, out error), error);
            Assert.True(set.RegisterTile(new TileDefinition
            {
                Id = 20, Name = "GrassVariant", Column = 0, Row = 2,
                Variants = { new TileVariant { TileId = 1, Weight = 1f }, new TileVariant { TileId = 5, Weight = 1f } }
            }, out error), error);
            return set;
        }

        /// <summary>
        /// Tests that tile set source rects and atlas replacement preserve ids
        /// </summary>
        [Fact]
        public void TileSet_SourceRectsAndAtlasReplacementPreserveIds()
        {
            TileSet set = CreateTileSet();
            Assert.True(set.TryGetSourceRect(1, out TileSourceRect rect));
            Assert.Equal(35, rect.X);
            Assert.Equal(1, rect.Y);
            Assert.Equal(32, rect.Width);
            Assert.Equal(32, rect.Height);

            set.ReplaceAtlas("assets/dungeon_v2.png", 8, 8);
            Assert.Equal("assets/dungeon_v2.png", set.TexturePath);
            Assert.NotNull(set.Find(2));
            Assert.Equal("Wall", set.Find(2).Name);
            Assert.False(set.RegisterTile(new TileDefinition { Id = 99, Column = 9, Row = 0 }, out string error));
            Assert.False(string.IsNullOrEmpty(error));
            // Invalid registration kept the previous valid tile shard cleanly.
            Assert.Null(set.Find(99));
        }

        /// <summary>
        /// Tests that sparse chunks handle negative cells and serialize round trip
        /// </summary>
        [Fact]
        public void SparseChunks_HandleNegativeCellsAndSerializeRoundTrip()
        {
            TileMap map = new TileMap { TileSet = CreateTileSet(), ChunkSize = 4, Seed = 7, Orientation = TileMapOrientation.Orthogonal };
            int ground = map.AddLayer("Ground", 0);
            int props = map.AddLayer("Props", 1);

            Assert.Equal(-1, TileMap.FloorDiv(-1, 4));
            Assert.Equal(3, TileMap.PositiveMod(-1, 4));
            Assert.True(map.SetTile(ground, -1, -1, 2));
            Assert.True(map.SetTile(ground, 5, 5, 1));
            Assert.True(map.SetTile(props, -1, -1, 4, flipX: true, rotation: 90));
            Assert.Equal(2, map.GetTile(ground, -1, -1).TileId);
            Assert.Contains(new TileChunkPosition(ground, -1, -1), map.DirtyChunks);
            Assert.Contains(new TileChunkPosition(ground, 0, -1), map.DirtyChunks);
            Assert.Contains(new TileChunkPosition(ground, -1, 0), map.DirtyChunks);
            Assert.Contains(new TileChunkPosition(ground, 1, 1), map.DirtyChunks);
            Assert.Equal(2, map.GetLoadedChunkCount(ground));

            string json = map.Serialize();
            map.ConsumeDirtyChunks(null);
            Assert.True(TileMap.TryDeserialize(json, CreateTileSet(), out TileMap loaded, out string error), error);
            Assert.Equal(2, loaded.GetTile(ground, -1, -1).TileId);
            Assert.Equal(90, loaded.GetTile(props, -1, -1).Rotation);
            Assert.True(loaded.GetTile(props, -1, -1).FlipX);
            Assert.Equal(1, loaded.GetTile(ground, 5, 5).TileId);
            Assert.Equal(0, loaded.DirtyChunkCount);

            Assert.True(map.EraseTile(ground, -1, -1));
            Assert.Equal(0, map.GetTile(ground, -1, -1).TileId);
            Assert.False(TileMap.TryDeserialize("{", CreateTileSet(), out _, out error));
            Assert.False(string.IsNullOrEmpty(error));
        }

        /// <summary>
        /// Tests that editor tools paint line rect copy paste flood and undo redo
        /// </summary>
        [Fact]
        public void EditorTools_PaintLineRectCopyPasteFloodAndUndoRedo()
        {
            TileMap map = new TileMap { TileSet = CreateTileSet(), ChunkSize = 4 };
            map.AddLayer("Ground");
            SceneTilemapEditor editor = new SceneTilemapEditor(map)
            {
                Brush = TileCell.Create(1)
            };

            Assert.True(editor.PaintRectangle(0, 0, 2, 2));
            Assert.Equal(9, new List<TileCellView>(map.GetCellsInBounds(0,
                new Bounds2D(new Vector2F(-100f, -100f), new Vector2F(1000f, 1000f)))).Count);
            Assert.True(editor.Erase(1, 1));
            Assert.False(editor.Erase(1, 1));

            editor.Brush = TileCell.Create(2);
            Assert.True(editor.PaintLine(4, 0, 7, 0));
            Assert.Equal(2, map.GetTile(0, 4, 0).TileId);
            Assert.Equal(2, map.GetTile(0, 7, 0).TileId);
            Assert.True(editor.CanUndo);

            TileClipboard clipboard = editor.CopyRegion(0, 0, 2, 2);
            editor.Brush = TileCell.Create(1);
            Assert.True(editor.Paste(clipboard, 10, 10, rotationSteps: 1));
            Assert.Equal(1, map.GetTile(0, 10, 10).TileId);
            Assert.True(editor.Undo());
            Assert.Equal(0, map.GetTile(0, 10, 10).TileId);
            Assert.True(editor.Redo());
            Assert.Equal(1, map.GetTile(0, 10, 10).TileId);

            // Flood fill bounded: trying to fill infinite empty space with a small cap fails without partial writes.
            int before = CountCells(map, 0);
            Assert.False(editor.TryFloodFill(-5, -5, TileCell.Create(1), 8, out string floodError));
            Assert.Contains("limit", floodError, System.StringComparison.OrdinalIgnoreCase);
            Assert.Equal(before, CountCells(map, 0));
            Assert.True(editor.TryFloodFill(1, 1, TileCell.Create(2), 1, out floodError), floodError);
            Assert.Equal(2, map.GetTile(0, 1, 1).TileId);
            Assert.True(editor.TryFloodFill(1, 1, TileCell.Create(1), 1, out floodError), floodError);
            Assert.Equal(1, map.GetTile(0, 1, 1).TileId);

            Assert.True(editor.Undo());
            Assert.True(editor.Undo());
            Assert.Equal(0, map.GetTile(0, 1, 1).TileId);
            Assert.True(editor.Redo());
            Assert.Equal(2, map.GetTile(0, 1, 1).TileId);
        }

        /// <summary>
        /// Counts the cells using the specified map
        /// </summary>
        /// <param name="map">The map</param>
        /// <param name="layer">The layer</param>
        /// <returns>The int</returns>
        private static int CountCells(TileMap map, int layer)
        {
            return map.GetCellsInBounds(layer, new Bounds2D(new Vector2F(-100000f, -100000f), new Vector2F(100000f, 100000f))).Count;
        }

        /// <summary>
        /// Tests that autotile updates neighbours across chunk boundary
        /// </summary>
        [Fact]
        public void Autotile_UpdatesNeighboursAcrossChunkBoundary()
        {
            TileSet set = CreateTileSet();
            TileAutotileRule rule = new TileAutotileRule { TerrainId = 1 };
            for (int mask = 0; mask < 16; mask++)
            {
                rule.SetMask(mask, mask == 0 ? 2 : 5);
            }

            set.RegisterTerrainRule(rule);
            TileMap map = new TileMap { TileSet = set, ChunkSize = 2 };
            map.AddLayer("Walls");
            Assert.True(map.SetTile(0, 0, 0, 2));
            Assert.Equal(2, map.GetTile(0, 0, 0).TileId); // isolated tile uses mask 0
            Assert.True(map.SetTile(0, 1, 0, 2));
            Assert.Equal(5, map.GetTile(0, 0, 0).TileId);
            Assert.Equal(5, map.GetTile(0, 1, 0).TileId);
            Assert.Contains(new TileChunkPosition(0, 0, 0), map.DirtyChunks);
            // Remove the neighbour across the chunk boundary; both cells recalc.
            Assert.True(map.EraseTile(0, 1, 0));
            Assert.Equal(0, map.GetTile(0, 1, 0).TileId);
            Assert.Equal(2, map.GetTile(0, 0, 0).TileId);
        }

        /// <summary>
        /// Tests that tile data queries do not depend on texture
        /// </summary>
        [Fact]
        public void TileDataQueries_DoNotDependOnTexture()
        {
            TileMap map = new TileMap { TileSet = CreateTileSet() };
            map.AddLayer("Ground");
            map.SetTile(0, -2, 3, 2);
            TileData data = map.GetTileData(0, -2, 3);
            Assert.NotNull(data);
            Assert.Equal(4, data.Cost);
            Assert.Equal(2f, data.Damage);
            Assert.Equal("wall", data.Surface);
            Assert.Equal("spawn-wall", data.SpawnId);
            Assert.Contains("solid", data.Tags);
            List<TileCellView> walls = map.FindTilesByTag(-1, "wall");
            Assert.Single(walls);
            Assert.Equal((-2, 3), (walls[0].X, walls[0].Y));
            Assert.Null(map.GetTileData(0, 100, 100));
        }

        /// <summary>
        /// Tests that animated and random tiles are deterministic and collider stable
        /// </summary>
        [Fact]
        public void AnimatedAndRandomTiles_AreDeterministicAndColliderStable()
        {
            TileSet set = CreateTileSet();
            TileMap map = new TileMap { TileSet = set, Seed = 42 };
            map.AddLayer("Ground");
            map.SetTile(0, 0, 0, 10, applyAutotile: false);
            map.SetTile(0, 5, 0, 20, applyAutotile: false);
            TileCell a0 = map.GetResolvedVisualTile(0, 0, 0, 0f);
            TileCell a1 = map.GetResolvedVisualTile(0, 0, 0, 0.3f);
            Assert.Equal(10, a0.TileId);
            Assert.Equal(11, a1.TileId);
            Assert.Equal(10, map.GetResolvedVisualTile(0, 0, 0, 0.5f).TileId);
            Assert.Equal(10, map.GetTile(0, 0, 0).TileId); // base collider id stays stable

            TileCell v0 = map.GetResolvedVisualTile(0, 5, 0, 0f);
            TileCell v1 = map.GetResolvedVisualTile(0, 5, 0, 0f);
            Assert.Equal(v0, v1);
            Assert.Contains(v0.TileId, new[] { 1, 5 });

            TileMap other = new TileMap { TileSet = set, Seed = 42 };
            other.AddLayer("Ground");
            other.SetTile(0, 5, 0, 20, applyAutotile: false);
            Assert.Equal(v0, other.GetResolvedVisualTile(0, 5, 0, 0f));
        }

        /// <summary>
        /// Tests that orientation conversions round trip cell centres
        /// </summary>
        [Fact]
        public void OrientationConversions_RoundTripCellCentres()
        {
            foreach (TileMapOrientation orientation in new[]
                     {
                         TileMapOrientation.Orthogonal, TileMapOrientation.Isometric, TileMapOrientation.Hex
                     })
            {
                TileMap map = new TileMap
                {
                    TileSet = new TileSet { TileWidth = 64, TileHeight = 32 },
                    Orientation = orientation,
                    Origin = new Vector2F(10f, 20f)
                };
                int[,] cells = { { 0, 0 }, { 3, 2 }, { -2, 5 }, { -4, -3 }, { 7, -1 } };
                for (int i = 0; i < cells.GetLength(0); i++)
                {
                    int x = cells[i, 0];
                    int y = cells[i, 1];
                    Vector2F center = map.CellToWorldCenter(x, y);
                    map.WorldToCell(center, out int rx, out int ry);
                    Assert.Equal((x, y, orientation), (rx, ry, orientation));
                }
            }
        }

        /// <summary>
        /// Tests that collision adapter syncs chunks incrementally and queries solids
        /// </summary>
        [Fact]
        public void CollisionAdapter_SyncsChunksIncrementallyAndQueriesSolids()
        {
            TileMap map = new TileMap { TileSet = CreateTileSet(), ChunkSize = 4 };
            map.AddLayer("Ground");
            map.SetTile(0, 0, 0, 2);
            map.SetTile(0, 1, 0, 2);
            map.SetTile(0, 2, 0, 1); // non solid breaks run
            map.SetTile(0, 3, 0, 2);
            map.SetTile(0, 0, 1, 4); // one-way
            SceneDocument scene = new SceneDocument();
            TileCollisionAdapter adapter = new TileCollisionAdapter();
            int created = adapter.SyncChunk(scene, map, 0, 0, 0);
            Assert.Equal(3, created); // merged 2-cell wall, single wall, one-way
            Assert.Equal(3, adapter.ColliderCount)
                ;
            SceneObject merged = scene.FindObject(scene.Objects[0].Id);
            Assert.Equal(new Vector2F(32f, 16f), merged.Position);
            Assert.Equal(new Vector2F(64f, 32f), merged.Size);
            Assert.True(merged.PhysicsEnabled);
            Assert.True(merged.Static);

            Assert.True(TileCollisionAdapter.IsSolidAtWorld(map, 0, new Vector2F(48f, 16f)));
            Assert.False(TileCollisionAdapter.IsSolidAtWorld(map, 0, new Vector2F(80f, 16f)));
            Assert.True(TileCollisionAdapter.IsSolidAtWorld(map, 0, new Vector2F(16f, 48f)));
            Assert.False(TileCollisionAdapter.IsSolidAtWorld(map, 0, new Vector2F(16f, 48f), includeOneWay: false));

            map.EraseTile(0, 1, 0);
            Assert.Equal(3, adapter.SyncChunk(scene, map, 0, 0, 0));
            Assert.Equal(3, adapter.ColliderCount);
            Assert.Equal(3, scene.Objects.Count);
            adapter.Clear(scene);
            Assert.Empty(scene.Objects);
            Assert.Equal(0, adapter.ColliderCount);
        }
    }
}
