//  --------------------------------------------------------------------------
//  File:MapGridAndVisibilityTests.cs
//  Alis Sample RTS - direct tests for grid, fog-of-war and spatial hash helpers
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Numerics;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Sim
{
    /// <summary>Tests map queries, placement validation, fog state storage and spatial buckets.</summary>
    public class MapGridAndVisibilityTests
    {
        /// <summary>
        /// Grids the rows
        /// </summary>
        /// <param name="rows">The rows</param>
        /// <returns>The grid</returns>
        private static MapGrid Grid(params string[] rows)
        {
            MapGrid grid = new MapGrid();
            grid.Load(rows[0].Length, rows.Length, rows);
            return grid;
        }

        /// <summary>Loading malformed maps reports the offending dimensions.</summary>
        [Fact]
        public void MapGrid_LoadShouldRejectMalformedRows()
        {
            MapGrid grid = new MapGrid();
            Assert.Throws<ArgumentException>(() => grid.Load(3, 2, new List<string> { "..." }));
            Assert.Throws<ArgumentException>(() => grid.Load(3, 2, new List<string> { "...", ".." }));
            Assert.Throws<ArgumentException>(() => grid.Load(3, 1, null));
        }

        /// <summary>Terrain and occupancy queries respect bounds, water, nodes and building footprints.</summary>
        [Fact]
        public void MapGrid_ShouldAnswerTerrainAndOccupancyQueries()
        {
            MapGrid grid = Grid(".#~", ".,f");
            Assert.Equal(3, grid.Width);
            Assert.Equal(2, grid.Height);
            Assert.Equal('#', grid.TerrainAt(-1, 0));
            Assert.Equal('#', grid.TerrainAt(0, 9));
            Assert.Equal('.', grid.TerrainAt(0, 0));
            Assert.True(grid.IsTerrainWalkable(0, 0));
            Assert.False(grid.IsTerrainWalkable(1, 0));
            Assert.False(grid.IsTerrainWalkable(2, 0));
            Assert.True(grid.IsWaterCell(2, 0));
            Assert.False(grid.IsWaterCell(0, 0));
            Assert.False(grid.IsWaterCell(-1, 0));
            Assert.False(grid.IsTerrainWalkable(-1, 0));

            grid.SetNode(1, 1, 42);
            Assert.True(grid.HasNode(1, 1));
            Assert.Equal(42, grid.NodeAt(1, 1));
            Assert.Equal(-1, grid.NodeAt(0, 0));
            Assert.False(grid.IsWalkable(1, 1));
            Assert.True(grid.IsWalkable(0, 0));
            grid.ClearNode(1, 1);
            Assert.False(grid.HasNode(1, 1));

            grid.RegisterBuilding(7, 0, 1, 2, 1);
            Assert.True(grid.HasBuilding(0, 1));
            Assert.Equal(7, grid.BuildingAt(1, 1));
            Assert.Equal(-1, grid.BuildingAt(0, 0));
            Assert.False(grid.IsWalkable(1, 1));
            grid.UnregisterBuilding(0, 1, 2, 1);
            Assert.False(grid.HasBuilding(0, 1));
            Assert.True(grid.IsWalkable(0, 1));
        }

        /// <summary>Cell helpers convert between world and grid coordinates consistently.</summary>
        [Fact]
        public void MapGrid_ShouldConvertCellsAndCenters()
        {
            MapGrid grid = Grid("...", "...");
            grid.ToCell(new Vector2(2.9f, 1.1f), out int col, out int row);
            Assert.Equal(2, col);
            Assert.Equal(1, row);
            Assert.Equal(new Vector2(2.5f, 1.5f), MapGrid.CellCenter(2, 1));
            Assert.Equal(new Vector2(2.5f, 1.5f), grid.CellCenterOf(new Vector2(2.99f, 1.01f)));
            Assert.Equal(1 * 3 + 2, grid.CellKey(2, 1));
            Assert.True(grid.InBounds(2, 1));
            Assert.False(grid.InBounds(3, 1));
            Assert.False(grid.InBounds(-1, 0));
        }

        /// <summary>Nearest walkable and free searches find candidates around blocked cells.</summary>
        [Fact]
        public void MapGrid_ShouldFindNearestWalkableAndFreeCells()
        {
            MapGrid grid = Grid("###", "#.#", "###");
            Assert.True(grid.TryFindNearestWalkable(new Vector2(1.5f, 1.5f), 2, out Vector2 center));
            Assert.Equal(new Vector2(1.5f, 1.5f), center);
            Assert.True(grid.TryFindNearestWalkable(new Vector2(0.5f, 0.5f), 2, out Vector2 near));
            Assert.Equal(new Vector2(1.5f, 1.5f), near);
            Assert.False(grid.TryFindNearestWalkable(new Vector2(0.5f, 0.5f), 0, out _));
            MapGrid blocked = Grid("###", "###");
            Assert.False(blocked.TryFindNearestWalkable(new Vector2(1.5f, 0.5f), 3, out _));

            MapGrid open = Grid("...", "...");
            HashSet<Vector2> blockedCells = new HashSet<Vector2> { new Vector2(1.5f, 0.5f) };
            Assert.True(open.TryFindNearestFree(new Vector2(1.5f, 0.5f), 3, p => !blockedCells.Contains(p), out Vector2 free));
            Assert.NotEqual(new Vector2(1.5f, 0.5f), free);
            Assert.True(open.TryFindNearestFree(new Vector2(0.5f, 0.5f), 2, null, out Vector2 unfiltered));
            Assert.Equal(new Vector2(0.5f, 0.5f), unfiltered);
            Assert.False(open.TryFindNearestFree(new Vector2(0.5f, 0.5f), 2, _ => false, out _));

            MapGrid wall = Grid(".#.", "...");
            Assert.True(wall.IsLineWalkable(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1.5f)));
            Assert.False(wall.IsLineWalkable(new Vector2(0.5f, 0.5f), new Vector2(2.5f, 0.5f)));

            Building building = new Building { Col = 1, Row = 0, Def = new Alis.Sample.Ancient.Wars.Sparta.Game.Data.BuildingDef { Width = 2, Height = 1 } };
            Assert.True(open.IsInsideFootprint(new Vector2(1.5f, 0.5f), building));
            Assert.False(open.IsInsideFootprint(new Vector2(0.5f, 0.5f), building));
        }

        /// <summary>Building placement reports the exact failure reason and allows a 1x1 mine on a gold node cell.</summary>
        [Fact]
        public void MapGrid_ShouldValidateBuildingPlacement()
        {
            MapGrid grid = Grid("..~", ".#.", "...");
            Assert.True(grid.IsAreaFreeForBuilding(0, 0, 1, 1, false, out PlacementError ok));
            Assert.Equal(PlacementError.None, ok);
            Assert.False(grid.IsAreaFreeForBuilding(-1, 0, 1, 1, false, out PlacementError oob));
            Assert.Equal(PlacementError.OutOfBounds, oob);
            Assert.False(grid.IsAreaFreeForBuilding(2, 0, 1, 1, false, out PlacementError terrain));
            Assert.Equal(PlacementError.BlockedTerrain, terrain);
            Assert.False(grid.IsAreaFreeForBuilding(1, 1, 1, 1, false, out terrain));
            Assert.Equal(PlacementError.BlockedTerrain, terrain);

            grid.SetNode(0, 0, 5);
            Assert.False(grid.IsAreaFreeForBuilding(0, 0, 1, 1, false, out PlacementError resource));
            Assert.Equal(PlacementError.ResourcesOnTerrain, resource);
            Assert.True(grid.IsAreaFreeForBuilding(0, 0, 1, 1, true, out _));
            Assert.False(grid.IsAreaFreeForBuilding(0, 0, 2, 1, true, out _));

            grid.RegisterBuilding(1, 0, 2, 1, 1);
            Assert.False(grid.IsAreaFreeForBuilding(0, 2, 1, 1, false, out PlacementError occupied));
            Assert.Equal(PlacementError.Occupied, occupied);

            Assert.Equal("place.out_of_bounds", MapGrid.PlacementErrorKey(PlacementError.OutOfBounds));
            Assert.Equal("place.blocked_terrain", MapGrid.PlacementErrorKey(PlacementError.BlockedTerrain));
            Assert.Equal("place.occupied", MapGrid.PlacementErrorKey(PlacementError.Occupied));
            Assert.Equal("place.resources_on_terrain", MapGrid.PlacementErrorKey(PlacementError.ResourcesOnTerrain));
            Assert.Equal("place.unknown_building", MapGrid.PlacementErrorKey((PlacementError) 99));
        }

        /// <summary>Visibility grid rejects invalid sizes and handles reveal/clear/restore semantics.</summary>
        [Fact]
        public void VisibilityGrid_ShouldRevealClearAndRestoreStates()
        {
            Assert.Throws<ArgumentException>(() => new VisibilityGrid(0, 4));
            Assert.Throws<ArgumentException>(() => new VisibilityGrid(4, -1));

            VisibilityGrid grid = new VisibilityGrid(5, 4);
            Assert.Equal(VisibilityState.Unknown, grid.StateAt(2, 2));
            grid.Reveal(new Vector2(2.5f, 2.5f), 1.1f);
            Assert.True(grid.IsVisible(2, 2));
            Assert.True(grid.IsVisible(1, 2));
            Assert.False(grid.IsVisible(0, 0));
            Assert.True(grid.IsPositionVisible(new Vector2(2.2f, 2.1f)));
            Assert.True(grid.IsPositionExplored(new Vector2(2.2f, 2.1f)));
            Assert.False(grid.IsPositionVisible(new Vector2(-1f, 0f)));
            Assert.Equal(VisibilityState.Unknown, grid.StateAt(5, 0));
            Assert.Equal(VisibilityState.Unknown, grid.StateAt(-1, 0));
            Assert.False(grid.InBounds(5, 0));

            grid.Reveal(new Vector2(2.5f, 2.5f), 0f);
            grid.ClearVisible();
            Assert.Equal(VisibilityState.Explored, grid.StateAt(2, 2));
            Assert.True(grid.IsExplored(2, 2));
            Assert.False(grid.IsVisible(2, 2));
            Assert.Equal(VisibilityState.Unknown, grid.StateAt(0, 0));

            byte[] snapshot = grid.CaptureStates();
            Assert.Equal(5 * 4, snapshot.Length);
            VisibilityGrid restored = new VisibilityGrid(5, 4);
            restored.RestoreStates(snapshot);
            Assert.Equal(VisibilityState.Explored, restored.StateAt(2, 2));
            byte[] original = restored.CaptureStates();
            restored.RestoreStates(new byte[2]);
            restored.RestoreStates(null);
            Assert.Equal(original, restored.CaptureStates());
        }

        /// <summary>Alis.Core.Physic unit bodies query, clear results and follow externally moved positions.</summary>
        [Fact]
        public void SimPhysics_ShouldQueryBodiesClearResultsAndSyncExternalPositions()
        {
            SimWorld world = TestWorld.Create(TestWorld.FlatMission(20, 14));
            Unit near = TestWorld.AddUnit(world, "hoplite", 0, 5.5f, 7.5f);
            Unit other = TestWorld.AddUnit(world, "psiloi", 0, 8.5f, 7.5f);
            world.Step();

            Alis.Core.Physic.Dynamics.Body body = world.Physics.GetUnitBody(near.Id);
            Assert.NotNull(body);
            Assert.Equal(Alis.Core.Physic.Dynamics.BodyType.Dynamic, body.GetBodyType);
            Assert.True(body.FixedRotation);

            List<int> results = new List<int> { 99 };
            world.Physics.QueryUnits(new Vector2(5.5f, 7.5f), 1f, results);
            Assert.Contains(near.Id, results);
            Assert.DoesNotContain(other.Id, results);
            Assert.DoesNotContain(99, results);

            world.Physics.QueryUnits(new Vector2(5.5f, 7.5f), 1f, results);
            Assert.Single(results);
            world.Physics.QueryUnits(new Vector2(100f, 100f), 0.5f, results);
            Assert.Empty(results);

            near.Pos = new Vector2(15.5f, 8.5f);
            world.Step();
            Assert.True(Vector2.Distance(near.Pos, new Vector2(15.5f, 8.5f)) < 0.01f);
            world.Physics.QueryUnits(new Vector2(15.5f, 8.5f), 1f, results);
            Assert.Contains(near.Id, results);
            Assert.DoesNotContain(other.Id, results);
        }
    }
}
