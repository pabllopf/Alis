// --------------------------------------------------------------------------
//  File: WorldAndIsoTests.cs
//  Alis: METROPOLIS - CITY ARCHITECT - isometric transforms, grid, terrain, roads, camera tests
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Linq;
using Alis.Core.Aspect.Math.Vector;
using Xunit;

namespace Alis.Sample.CityBuilder.Test
{
    /// <summary>Map, isometric coordinates, cell picking, roads and camera tests.</summary>
    public class WorldAndIsoTests
    {
        /// <summary>
        /// Tests that iso math should round trip cells and pick diamond cells
        /// </summary>
        [Fact]
        public void IsoMath_ShouldRoundTripCellsAndPickDiamondCells()
        {
            for (int y = 0; y < 8; y++)
            {
                for (int x = 0; x < 8; x++)
                {
                    Vector2F world = IsoMath.GridToWorld(x, y);
                    GridPos back = IsoMath.WorldToGrid(world);
                    Assert.Equal(x, back.X);
                    Assert.Equal(y, back.Y);
                    Vector2F center = new Vector2F(world.X, world.Y);
                    Assert.True(IsoMath.PointInTile(center, world));
                    Assert.Equal(0, IsoMath.DepthKey(x, y) - (x + y));
                }
            }

            // Fractional conversions are linear and reversible.
            Vector2F frac = new Vector2F(3.25f, 5.75f);
            Vector2F fw = IsoMath.GridToWorld(frac.X, frac.Y);
            Vector2F backFrac = IsoMath.WorldToGridFractional(fw);
            Assert.Equal(frac.X, backFrac.X, 3);
            Assert.Equal(frac.Y, backFrac.Y, 3);
            // Points on tile corners must pick one of the four adjacent cells, not a distant cell.
            Vector2F corner = IsoMath.GridToWorld(4, 4) + new Vector2F(CityConfig.TileWidth * 0.5f, 0f);
            GridPos pick = IsoMath.WorldToGrid(corner);
            Assert.InRange(pick.X, 4, 5);
            Assert.InRange(pick.Y, 2, 4);
            Assert.Equal(0, IsoMath.Chebyshev(2, 3, 2, 5) - 2);
            Assert.Equal(4, IsoMath.Manhattan(0, 0, 2, 2));
            Assert.Equal(5f, IsoMath.Distance(3, 4, 6, 8), 3);
            Assert.Equal(3, IsoMath.FootprintGap(0, 0, 2, 2, 4, 1, 2, 2));
        }

        /// <summary>
        /// Tests that camera should convert coordinates pan zoom and clamp
        /// </summary>
        [Fact]
        public void Camera_ShouldConvertCoordinatesPanZoomAndClamp()
        {
            CityCamera camera = new CityCamera();
            Assert.Equal(CityConfig.DesignWidth, camera.ViewWidth, 2);
            Assert.Equal(CityConfig.DesignHeight, camera.ViewHeight, 2);
            CityMap map = new CityMap();
            camera.Configure(map);
            camera.Zoom = 1f;
            Assert.True(camera.Bounds.Width > camera.VisibleWidth);
            Assert.True(camera.Bounds.Height > camera.VisibleHeight);

            Vector2F world = new Vector2F(123.5f, 234.25f);
            Vector2F screen = camera.WorldToScreen(world);
            Vector2F back = camera.ScreenToWorld(screen);
            Assert.Equal(world.X, back.X, 3);
            Assert.Equal(world.Y, back.Y, 3);
            GridPos original = new GridPos(12, 7);
            camera.SnapTo(IsoMath.GridToWorld(12, 7));
            GridPos picked = IsoMath.ScreenToGrid(camera.WorldToScreen(IsoMath.GridToWorld(12, 7)), camera);
            Assert.Equal(original, picked);
            Assert.True(camera.IsPointVisible(IsoMath.GridToWorld(12, 7)));

            // Zoom limits and visible dimensions.
            camera.Zoom = 99f;
            Assert.Equal(CityConfig.MaxCameraZoom, camera.Zoom, 3);
            camera.Zoom = 0.01f;
            Assert.Equal(CityConfig.MinCameraZoom, camera.Zoom, 3);
            camera.Zoom = 1.25f;
            Assert.Equal(CityConfig.DesignWidth / 1.25f, camera.VisibleWidth, 2);
            camera.ZoomBy(1f);
            Assert.True(camera.Zoom > 1.25f);

            // Clamping at each corner keeps the viewport in map bounds.
            camera.Zoom = 1f;
            camera.SnapTo(new Vector2F(-99999f, -99999f));
            Assert.True(camera.Position.X >= camera.Bounds.MinX + camera.VisibleWidth * 0.5f - 0.01f);
            Assert.True(camera.Position.Y >= camera.Bounds.MinY + camera.VisibleHeight * 0.5f - 0.01f);
            camera.SnapTo(new Vector2F(99999f, 99999f));
            Assert.True(camera.Position.X <= camera.Bounds.MaxX - camera.VisibleWidth * 0.5f + 0.01f);
            Assert.True(camera.Position.Y <= camera.Bounds.MaxY - camera.VisibleHeight * 0.5f + 0.01f);

            // Smooth pan update moves toward target and clamps.
            camera.FocusCell(10, 10);
            Vector2F start = camera.Position;
            camera.Update(0.1f, 1f, 0f);
            Assert.True(camera.Position.X > start.X);
            for (int i = 0; i < 120; i++) camera.Update(1f / 60f, 1f, -1f);
            Assert.True(camera.Position.X <= camera.Bounds.MaxX - camera.VisibleWidth * 0.5f + 0.01f);
            camera.Update(0f, 1f, 1f);
            camera.Update(-1f, 1f, 1f);
        }

        /// <summary>
        /// Tests that map should generate deterministic terrain and store cell state
        /// </summary>
        [Fact]
        public void Map_ShouldGenerateDeterministicTerrainAndStoreCellState()
        {
            CityMap a = new CityMap();
            CityMap b = new CityMap();
            a.Generate(1234, 32, 24);
            b.Generate(1234, 32, 24);
            Assert.Equal(32, a.Width);
            Assert.Equal(24, a.Height);
            Assert.Equal(768, a.CellCount);
            Assert.Equal(a.CountTerrain(TerrainType.Water), b.CountTerrain(TerrainType.Water));
            Assert.Equal(a.CountTerrain(TerrainType.Forest), b.CountTerrain(TerrainType.Forest));
            Assert.True(a.CountTerrain(TerrainType.Water) > 0);
            Assert.True(a.CountTerrain(TerrainType.Grass) > 100);
            Assert.True(a.CountTerrain(TerrainType.Sidewalk) > 0);
            Assert.True(a.CountTerrain(TerrainType.Dirt) > 0);
            for (int y = 0; y < a.Height; y++)
            {
                for (int x = 0; x < a.Width; x++)
                {
                    Assert.Equal(a.GetCell(x, y).Terrain, b.GetCell(x, y).Terrain);
                }
            }

            // Every terrain type is defined and can be stored, with per-cell fields available.
            CityCell cell = a.GetCell(5, 5);
            cell.Zone = ZoneType.Residential;
            cell.BuildCost = 123f;
            cell.Occupied = true;
            cell.BuildingId = 44;
            cell.PowerState = PowerState.Powered;
            cell.WaterState = WaterState.Connected;
            Assert.Equal(ZoneType.Residential, a.GetCell(5, 5).Zone);
            Assert.Equal(123f, a.GetCell(5, 5).BuildCost, 2);
            Assert.True(a.GetCell(5, 5).Occupied);
            Assert.Equal(44, a.GetCell(5, 5).BuildingId);
            Assert.Equal(PowerState.Powered, a.GetCell(5, 5).PowerState);
            Assert.Equal(WaterState.Connected, a.GetCell(5, 5).WaterState);
            Assert.False(a.InBounds(-1, 0));
            Assert.False(a.InBounds(32, 0));
            Assert.False(a.InBounds(0, 24));
            Assert.Null(a.GetCellOrNull(99, 99));
            Assert.Throws<ArgumentOutOfRangeException>(() => a.GetCell(99, 99));
            Assert.True(TerrainManager.IsBuildable(TerrainType.Grass));
            Assert.False(TerrainManager.IsBuildable(TerrainType.Water));
            Assert.False(TerrainManager.AllowsRoad(TerrainType.Water));
            Assert.True(TerrainManager.AllowsPipe(TerrainType.Sand));
            Assert.False(TerrainManager.AllowsPipe(TerrainType.Road));
            Assert.True(a.IsFootprintLand(1, 1, 2, 2));
            Assert.False(a.IsFootprintLand(-1, 1, 2, 2));
            Assert.Equal(768, a.AllCells.Count());
            a.SetTerrain(3, 3, TerrainType.Water);
            Assert.Equal(TerrainType.Water, a.GetCell(3, 3).Terrain);
            Assert.True(a.CountOccupiedCells() >= 1);
            a.Generate(1, 8, 8); // clamps to minimum map size
            Assert.Equal(CityConfig.MinMapSize, a.Width);
            CityMap single = new CityMap();
            single.Generate(5, 18, 18);
            Assert.Equal(324, single.CellCount);
        }

        /// <summary>
        /// Tests that roads should connect detect variants and path
        /// </summary>
        [Fact]
        public void Roads_ShouldConnectDetectVariantsAndPath()
        {
            CityGame game = CityTestSupport.NewGame();
            CityTestSupport.ClearLand(game, 2, 2, 16, 16);
            Assert.True(game.TryBuildRoad(RoadType.SmallRoad, 4, 4).Success);
            Assert.Equal(RoadType.SmallRoad, game.Map.GetCell(4, 4).Road);
            Assert.Equal(TerrainType.Road, game.Map.GetCell(4, 4).Terrain);
            Assert.Equal(30f, game.Map.GetCell(4, 4).BuildCost, 1);
            // Adjacent sidewalk automatically appears.
            Assert.Equal(TerrainType.Sidewalk, game.Map.GetCell(5, 4).Terrain);
            // Same road cannot be placed twice; building on road blocked.
            Assert.False(game.TryBuildRoad(RoadType.SmallRoad, 4, 4).Success);
            ZoneCellsForTest(game, 5, 4);
            Assert.False(game.TryPlaceBuildingAt("SMALL_HOUSE", 4, 4).Success);

            // Extend a straight road and inspect connection masks/variants.
            Assert.True(game.TryBuildRoad(RoadType.SmallRoad, 5, 4).Success);
            Assert.True(game.TryBuildRoad(RoadType.SmallRoad, 6, 4).Success);
            int middleMask = game.Roads.GetConnectionMask(5, 4);
            Assert.True((middleMask & 2) != 0 && (middleMask & 8) != 0);
            Assert.Equal(RoadVariant.Straight, RoadSystem.GetVariant(middleMask));
            Assert.Equal(RoadVariant.DeadEnd, RoadSystem.GetVariant(1));
            Assert.Equal(RoadVariant.Curve, RoadSystem.GetVariant(1 | 2));
            Assert.Equal(RoadVariant.Intersection, RoadSystem.GetVariant(1 | 2 | 4));
            Assert.Equal(RoadVariant.Cross, RoadSystem.GetVariant(15));
            Assert.Equal(RoadVariant.Isolated, RoadSystem.GetVariant(0));
            Assert.Contains("road_smallroad_", game.Roads.GetRoadSprite(5, 4));

            // Cross intersection and pathfinding over connected roads.
            Assert.True(game.TryBuildRoad(RoadType.MainRoad, 5, 3).Success);
            Assert.True(game.TryBuildRoad(RoadType.MainRoad, 5, 5).Success);
            Assert.Equal(RoadVariant.Cross, RoadSystem.GetVariant(game.Roads.GetConnectionMask(5, 4)));
            Assert.True(game.TryBuildRoad(RoadType.Highway, 5, 2).Success);
            Assert.True(game.Roads.HasRoadAccess(4, 2, 2, 2));
            GridPos nearest = game.Roads.FindNearestRoadCell(7, 3, 2, 2, 4);
            Assert.True(nearest.IsValid);
            Assert.True(game.Roads.IsRoad(nearest.X, nearest.Y));
            var path = game.Roads.FindRoadPath(4, 4, 6, 4);
            Assert.Equal(3, path.Count);
            Assert.Equal(new GridPos(4, 4), path[0]);
            Assert.Equal(new GridPos(6, 4), path[2]);
            for (int i = 0; i + 1 < path.Count; i++)
            {
                Assert.Equal(1, IsoMath.Manhattan(path[i].X, path[i].Y, path[i + 1].X, path[i + 1].Y));
                Assert.True(game.Roads.IsRoad(path[i].X, path[i].Y));
            }

            Assert.Empty(game.Roads.FindRoadPath(4, 4, 12, 12));
            // Road on water rejected.
            game.Map.SetTerrain(3, 8, TerrainType.Water);
            Assert.False(game.TryBuildRoad(RoadType.SmallRoad, 3, 8).Success);
            int roadsBefore = game.Roads.RoadCellCount;
            Assert.True(game.TryBuildRoad(RoadType.DirtRoad, 10, 4).Success);
            Assert.Equal(roadsBefore + 1, game.Roads.RoadCellCount);
            // Road removal restores underlying terrain and refunds part of cost.
            float moneyBefore = game.Economy.Money;
            PlacementResult removed = game.DemolishAt(10, 4);
            Assert.True(removed.Success);
            Assert.True(removed.Refund > 0);
            Assert.Equal(moneyBefore + removed.Refund, game.Economy.Money, 2);
            Assert.Equal(TerrainType.Grass, game.Map.GetCell(10, 4).Terrain);
            Assert.Equal(RoadType.None, game.Map.GetCell(10, 4).Road);
            Assert.True(game.Roads.GetMaintenanceCost() > 0f);
            Assert.Equal(4, RoadCatalog.All.Count);
            Assert.NotNull(RoadCatalog.Get(RoadType.Highway));
            Assert.NotNull(RoadCatalog.GetById("MainRoad"));
            Assert.Null(RoadCatalog.GetById("missing"));
            Assert.Equal("Roads/road_mainroad_5.bmp", RoadCatalog.Get(RoadType.MainRoad).SpriteForMask(5));
        }

        /// <summary>
        /// Zones the cells for test using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        private static void ZoneCellsForTest(CityGame game, int x, int y)
        {
            game.Zoning.PaintZone(ZoneType.Residential, x, y);
        }
    }
}
