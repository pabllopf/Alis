using System.Collections.Generic;
using Alis.App.Engine.Engine2D;
using Alis.Core.Aspect.Math.Vector;
using Xunit;

namespace Alis.App.Engine.Test.Engine2D
{
    /// <summary>Tests for deterministic grid A*, dynamic obstacles, agents, sensors, tilemap adapters and steering.</summary>
    public class SceneNavigationTests
    {
        /// <summary>
        /// Creates the grid
        /// </summary>
        /// <returns>The grid</returns>
        private static SceneNavGrid CreateGrid()
        {
            // 7x5 grid: wall column x=3 with a gap at y=1.
            SceneNavGrid grid = new SceneNavGrid(7, 5, 10f);
            for (int y = 0; y < 5; y++)
            {
                if (y != 1)
                {
                    grid.SetBlocked(3, y, true);
                }
            }

            grid.SetBlocked(3, 1, false);
            return grid;
        }

        /// <summary>
        /// Tests that a star finds path around wall cost and tie break deterministic
        /// </summary>
        [Fact]
        public void AStar_FindsPathAroundWall_CostAndTieBreakDeterministic()
        {
            SceneNavGrid grid = CreateGrid();
            SceneNavPathOptions options = new SceneNavPathOptions { AllowDiagonal = true, PreventCornerCutting = true };
            Assert.True(grid.TryFindPath(1, 3, 5, 3, options, out SceneNavPath path, out string error), error);
            Assert.True(path.Success);
            Assert.Equal(grid.Version, path.Version);
            Assert.False(path.Partial);
            Assert.True(path.Points.Count > 2);
            Assert.DoesNotContain(path.Cells, c => grid.IsBlocked(c.X, c.Y));
            Assert.Contains((3, 1), path.Cells);
            Assert.Equal(new Vector2F(15f, 35f), path.Points[0]);
            Assert.Equal(new Vector2F(55f, 35f), path.Points[path.Points.Count - 1]);
            Assert.True(path.Cost > 0f);
            Assert.True(path.ExpandedNodes > 0);

            Assert.True(grid.TryFindPath(1, 3, 5, 3, options, out SceneNavPath second, out error), error);
            Assert.Equal(path.Points, second.Points);
            Assert.Equal(path.Cost, second.Cost, 4);
            Assert.Equal(path.ExpandedNodes, second.ExpandedNodes);

            // Diagonal moves forbidden gives Manhattan-only path with higher cost.
            SceneNavPathOptions cardinal = new SceneNavPathOptions { AllowDiagonal = false };
            Assert.True(grid.TryFindPath(0, 0, 2, 2, cardinal, out SceneNavPath cPath, out error), error);
            Assert.Equal(4, cPath.Points.Count - 1);
            Assert.Equal(4f, cPath.Cost, 3);

            // Corner cutting policy blocks diagonals through blocked corners.
            SceneNavGrid corner = new SceneNavGrid(2, 2);
            corner.SetBlocked(1, 0, true);
            corner.SetBlocked(0, 1, true);
            SceneNavPathOptions diagonal = new SceneNavPathOptions { AllowDiagonal = true, PreventCornerCutting = true };
            Assert.False(corner.TryFindPath(0, 0, 1, 1, diagonal, out _, out error));
            Assert.Contains("unreachable", error, System.StringComparison.OrdinalIgnoreCase);
            SceneNavPathOptions cutting = new SceneNavPathOptions { AllowDiagonal = true, PreventCornerCutting = false };
            Assert.True(corner.TryFindPath(0, 0, 1, 1, cutting, out SceneNavPath cutPath, out error), error);
            Assert.Equal(2, cutPath.Points.Count);
        }

        /// <summary>
        /// Tests that a star uses cell costs budget partial and validation
        /// </summary>
        [Fact]
        public void AStar_UsesCellCostsBudgetPartialAndValidation()
        {
            SceneNavGrid grid = new SceneNavGrid(5, 3);
            for (int x = 0; x < 5; x++)
            {
                grid.SetBlocked(x, 1, true);
            }

            grid.SetBlocked(2, 1, false);
            grid.SetCost(2, 1, 10f);
            Assert.True(grid.TryFindPath(0, 0, 4, 2, new SceneNavPathOptions(), out SceneNavPath path, out string error), error);
            Assert.Contains((2, 1), path.Cells);
            Assert.Equal(15f, path.Cost, 2);

            SceneNavGrid cheap = new SceneNavGrid(3, 3);
            cheap.SetCost(1, 0, 10f);
            Assert.True(cheap.TryFindPath(0, 0, 2, 0, new SceneNavPathOptions { AllowDiagonal = false }, out SceneNavPath detour, out error), error);
            Assert.DoesNotContain((1, 0), detour.Cells);
            Assert.Equal(4f, detour.Cost, 3);

            Assert.False(grid.TryFindPath(1, 1, 4, 2, new SceneNavPathOptions(), out _, out error));
            Assert.Contains("Start", error);
            Assert.False(grid.TryFindPath(0, 0, 8, 8, new SceneNavPathOptions(), out _, out error));
            Assert.Contains("outside", error);
            Assert.False(grid.TryFindPath(0, 0, 1, 1, new SceneNavPathOptions(), out _, out error));
            Assert.False(grid.TryFindPath(0, 0, 4, 2, new SceneNavPathOptions { HeuristicWeight = 1.5f }, out _, out error));
            Assert.Contains("admissible", error);
            Assert.False(grid.TryFindPath(0, 0, 4, 2, new SceneNavPathOptions { MaxExpansions = 0 }, out _, out error));
            Assert.False(grid.TryFindPath(0, 0, 4, 2, new SceneNavPathOptions { MaxExpansions = 2 }, out SceneNavPath budget, out error));
            Assert.Contains("budget", error);
            Assert.Equal(2, budget.ExpandedNodes);

            // Partial path returns a path to the closest reached cell when allowed.
            bool partialResult = grid.TryFindPath(0, 0, 4, 2, new SceneNavPathOptions { MaxExpansions = 2, AllowPartial = true },
                out SceneNavPath partial, out error);
            Assert.False(partialResult);
            Assert.True(partial.Partial);
            Assert.NotEmpty(partial.Points);
            Assert.False(partial.Success);
        }

        /// <summary>
        /// Tests that tile map adapter rebuilds on revision and blocked door changes route
        /// </summary>
        [Fact]
        public void TileMapAdapter_RebuildsOnRevision_AndBlockedDoorChangesRoute()
        {
            TileSet set = new TileSet { TileWidth = 32, TileHeight = 32 };
            Assert.True(set.RegisterTile(new TileDefinition { Id = 1, Name = "Floor", Column = 0, Row = 0 }, out _), "floor");
            Assert.True(set.RegisterTile(new TileDefinition { Id = 2, Name = "Wall", Column = 1, Row = 0, Solid = true }, out _), "wall");
            TileMap map = new TileMap { TileSet = set, ChunkSize = 4 };
            map.AddLayer("Ground");
            for (int x = 0; x < 4; x++)
            {
                map.SetTile(0, x, 0, 1);
                map.SetTile(0, x, 2, 1);
                if (x < 3)
                {
                    map.SetTile(0, x, 1, 2);
                }
            }

            SceneTileNavAdapter adapter = new SceneTileNavAdapter();
            Assert.True(adapter.Sync(map, 0, out int version, out string error), error);
            Assert.Equal(1, adapter.RebuildCount);
            SceneNavGrid grid = adapter.Grid;
            Vector2F start = grid.CellToWorldCenter(0, 0);
            Vector2F goal = grid.CellToWorldCenter(3, 1);
            Assert.True(grid.TryFindPathWorld(start, goal, new SceneNavPathOptions { AllowDiagonal = false }, out SceneNavPath path, out error), error);
            Assert.Contains((3, 1), path.Cells);
            int pathVersion = path.Version;

            // No rebuild when unchanged.
            Assert.True(adapter.Sync(map, 0, out version, out error), error);
            Assert.Equal(1, adapter.RebuildCount);

            // Close door at (3,1) and reopen (1,1): old path version is stale and a new route is required.
            map.SetTile(0, 3, 1, 2);
            map.EraseTile(0, 1, 1);
            Assert.True(adapter.Sync(map, 0, out version, out error), error);
            Assert.Equal(2, adapter.RebuildCount);
            Assert.False(adapter.Grid.TryFindPathWorld(start, goal, new SceneNavPathOptions { AllowDiagonal = false }, out SceneNavPath blockedPath, out error));
            Assert.False(blockedPath.Success);

            // With agent radius 1, the one-cell corridor becomes invalid.
            Assert.True(adapter.Sync(map, 0, out _, out error, agentRadiusCells: 1), error);
            Assert.True(adapter.Grid.IsBlocked(1, 1));
            Assert.False(adapter.Grid.TryFindPathWorld(start, goal, new SceneNavPathOptions(), out _, out _));
        }

        /// <summary>
        /// Tests that agent follows path handles door replan and never mutates scene objects
        /// </summary>
        [Fact]
        public void Agent_FollowsPathHandlesDoorReplanAndNeverMutatesSceneObjects()
        {
            SceneDocument scene = new SceneDocument();
            SceneObject body = new SceneObject { Id = 1, Position = new Vector2F(0f, 0f) };
            scene.Objects.Add(body);
            SceneNavGrid grid = CreateGrid();
            SceneNavAgent agent = new SceneNavAgent
            {
                Position = grid.CellToWorldCenter(1, 3),
                MaxSpeed = 40f,
                Acceleration = 200f,
                ArrivalRadius = 2f,
                SlowdownRadius = 25f
            };
            Vector2F destination = grid.CellToWorldCenter(5, 3);
            Assert.True(agent.SetDestination(grid, destination, new SceneNavPathOptions(), out string error), error);
            Assert.False(agent.Reached);
            for (int i = 0; i < 300 && !agent.Reached; i++)
            {
                agent.Advance(0.05f, grid);
                Assert.DoesNotContain(agent.Path.Cells, c => grid.IsBlocked(c.X, c.Y));
            }

            Assert.True(agent.Reached);
            Assert.Equal(destination, agent.Position);
            Assert.Equal(new Vector2F(0f, 0f), body.Position); // agent did not move scene body
            Assert.Equal(default, agent.DesiredVelocity);

            // Dynamic obstacle invalidates route; replan takes another open cell or fails explicitly.
            SceneNavAgent second = new SceneNavAgent { Position = grid.CellToWorldCenter(1, 3) };
            Assert.True(second.SetDestination(grid, grid.CellToWorldCenter(5, 3), new SceneNavPathOptions(), out error), error);
            int oldVersion = second.Path.Version;
            grid.SetBlocked(3, 1, true); // close the only gap
            second.Advance(0.05f, grid);
            Assert.True(second.Failed);
            Assert.Equal(grid.Version, second.Path.Version);
            Assert.NotEqual(oldVersion, second.Path.Version);

            SceneNavAgent bad = new SceneNavAgent();
            Assert.False(bad.SetDestination(null, default, null, out error));
            Assert.Contains("null", error);
            Assert.False(bad.SetDestination(grid, default, new SceneNavPathOptions { MaxExpansions = 0 }, out error));
        }

        /// <summary>
        /// Tests that queries and steering line of sight radius separation and arrival
        /// </summary>
        [Fact]
        public void QueriesAndSteering_LineOfSightRadiusSeparationAndArrival()
        {
            SceneNavGrid grid = CreateGrid();
            Assert.True(SceneNavQueries.HasLineOfSight(grid, grid.CellToWorldCenter(0, 0), grid.CellToWorldCenter(2, 0)));
            Assert.False(SceneNavQueries.HasLineOfSight(grid, grid.CellToWorldCenter(0, 3), grid.CellToWorldCenter(5, 3)));
            Assert.True(SceneNavQueries.HasLineOfSight(grid, grid.CellToWorldCenter(0, 1), grid.CellToWorldCenter(5, 1)));

            List<(int X, int Y)> near = SceneNavQueries.QueryRadius(grid, grid.CellToWorldCenter(2, 1), 25f, 8);
            Assert.NotEmpty(near);
            Assert.True(near.Count <= 8);
            Assert.DoesNotContain(near, c => grid.IsBlocked(c.X, c.Y));
            Assert.True(SceneNavQueries.TryNearestOpen(grid, new Vector2F(35f, 25f), 3, out int nx, out int ny));
            Assert.False(grid.IsBlocked(nx, ny));
            SceneNavGrid sealedGrid = new SceneNavGrid(1, 1);
            sealedGrid.SetBlocked(0, 0, true);
            Assert.False(SceneNavQueries.TryNearestOpen(sealedGrid, new Vector2F(-100f, -100f), 0, out _, out _));

            Vector2F seek = SceneNavSteering.Seek(new Vector2F(0f, 0f), new Vector2F(100f, 0f), default, 10f, 5f);
            Assert.Equal(5f, seek.X, 3);
            Assert.Equal(0f, seek.Y, 3);

            Vector2F arrivalNear = SceneNavSteering.Arrival(new Vector2F(0f, 0f), new Vector2F(10f, 0f), default, 10f, 20f, 100f);
            Vector2F arrivalFar = SceneNavSteering.Arrival(new Vector2F(0f, 0f), new Vector2F(100f, 0f), default, 10f, 20f, 100f);
            Assert.True(arrivalNear.X < arrivalFar.X);

            Vector2F separation = SceneNavSteering.Separation(new Vector2F(0f, 0f),
                new List<Vector2F> { new Vector2F(1f, 0f), new Vector2F(-2f, 0f), new Vector2F(100f, 0f) }, 5f, 10f);
            Assert.True(separation.X < 0f); // the closer +1 neighbor outweighs the -2 neighbor on the other side
            Assert.False(float.IsNaN(separation.X));
            Assert.Equal(default, SceneNavSteering.Separation(new Vector2F(0f, 0f),
                new List<Vector2F> { new Vector2F(50f, 0f) }, 5f, 10f));
        }
    }
}
