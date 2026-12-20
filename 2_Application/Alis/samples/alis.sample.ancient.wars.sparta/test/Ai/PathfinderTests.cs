//  --------------------------------------------------------------------------
//  File:PathfinderTests.cs
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System.Collections.Generic;
using System.Numerics;
using Alis.Sample.Ancient.Wars.Sparta.Game.Ai;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Ai
{
    /// <summary>Tests grid pathfinding, snapping, corner rules and the request budget.</summary>
    public class PathfinderTests
    {
        /// <summary>
        /// Maps the rows
        /// </summary>
        /// <param name="rows">The rows</param>
        /// <returns>The map</returns>
        private static MapGrid Map(params string[] rows)
        {
            MapGrid map = new MapGrid();
            map.Load(rows[0].Length, rows.Length, rows);
            return map;
        }

        /// <summary>
        /// Decodes the map
        /// </summary>
        /// <param name="map">The map</param>
        /// <param name="key">The key</param>
        /// <returns>The int col int row</returns>
        private static (int Col, int Row) Decode(MapGrid map, int key) => (key % map.Width, key / map.Width);

        /// <summary>Open terrain produces a straight path whose last cell is the goal.</summary>
        [Fact]
        public void ShouldReturnStraightPathWhenNoObstaclesExist()
        {
            MapGrid map = Map(".......", ".......", ".......");
            Pathfinder pathfinder = new Pathfinder(map);

            List<int> path = pathfinder.FindPath(new Vector2(0.5f, 0.5f), new Vector2(5.5f, 0.5f));

            Assert.NotNull(path);
            Assert.Equal(5, path.Count);
            Assert.Equal((5, 0), Decode(map, path[path.Count - 1]));
            Assert.All(path, key => Assert.Equal(0, key / map.Width));
        }

        /// <summary>A path around a wall never steps on a blocked cell and never cuts corners.</summary>
        [Fact]
        public void ShouldAvoidObstaclesWithoutCuttingCornersWhenWallBlocksTheWay()
        {
            MapGrid map = Map(
                ".....",
                "..#..",
                "..#..",
                "..#..",
                ".....");
            Pathfinder pathfinder = new Pathfinder(map);

            List<int> path = pathfinder.FindPath(new Vector2(0.5f, 2.5f), new Vector2(4.5f, 2.5f));

            Assert.NotNull(path);
            Assert.NotEmpty(path);
            int previousCol = 0;
            int previousRow = 2;
            foreach (int key in path)
            {
                (int col, int row) = Decode(map, key);
                Assert.True(map.IsWalkable(col, row), $"The path steps on a blocked cell ({col},{row}).");
                int dx = col - previousCol;
                int dy = row - previousRow;
                Assert.True(System.Math.Abs(dx) <= 1 && System.Math.Abs(dy) <= 1);
                if (dx != 0 && dy != 0)
                {
                    Assert.True(map.IsWalkable(previousCol + dx, previousRow), "The path cuts a corner.");
                    Assert.True(map.IsWalkable(previousCol, previousRow + dy), "The path cuts a corner.");
                }

                previousCol = col;
                previousRow = row;
            }

            Assert.Equal((4, 2), Decode(map, path[path.Count - 1]));
        }

        /// <summary>An enclosed goal is unreachable and produces a null path.</summary>
        [Fact]
        public void ShouldReturnNullWhenGoalIsUnreachable()
        {
            MapGrid map = Map(
                "..#..",
                "..#..",
                "..#..",
                "..#..",
                "..#..");
            Pathfinder pathfinder = new Pathfinder(map);
            MapGrid enclosed = Map(
                ".....",
                ".###.",
                ".#.#.",
                ".###.",
                ".....");

            Assert.Null(pathfinder.FindPath(new Vector2(0.5f, 2.5f), new Vector2(4.5f, 2.5f)));
            Assert.Null(new Pathfinder(enclosed).FindPath(new Vector2(2.5f, 2.5f), new Vector2(0.5f, 0.5f)));
        }

        /// <summary>A blocked destination snaps to the nearest walkable cell.</summary>
        [Fact]
        public void ShouldSnapBlockedGoalWhenDestinationCellIsNotWalkable()
        {
            MapGrid map = Map(
                ".....",
                "..#..",
                ".....");
            Pathfinder pathfinder = new Pathfinder(map);

            List<int> path = pathfinder.FindPath(new Vector2(0.5f, 1.5f), new Vector2(2.5f, 1.5f));

            Assert.NotNull(path);
            Assert.NotEmpty(path);
            (int col, int row) = Decode(map, path[path.Count - 1]);
            Assert.True(map.IsWalkable(col, row));
            Assert.True(System.Math.Abs(col - 2) + System.Math.Abs(row - 1) == 1);
        }

        /// <summary>When start and goal are in the same cell the path is empty (not null).</summary>
        [Fact]
        public void ShouldReturnEmptyPathWhenStartAndGoalShareCell()
        {
            MapGrid map = Map("...", "...", "...");
            Pathfinder pathfinder = new Pathfinder(map);

            List<int> path = pathfinder.FindPath(new Vector2(1.2f, 1.3f), new Vector2(1.7f, 1.6f));

            Assert.NotNull(path);
            Assert.Empty(path);
        }

        /// <summary>Two diagonally touching blocked cells must not let a unit squeeze between them.</summary>
        [Fact]
        public void ShouldNotCutBetweenTwoBlockedCellsWhenOnlyDiagonalExists()
        {
            MapGrid map = Map(
                ".#.",
                "#..",
                "...");
            Pathfinder pathfinder = new Pathfinder(map);

            List<int> path = pathfinder.FindPath(new Vector2(0.5f, 0.5f), new Vector2(2.5f, 2.5f));

            Assert.Null(path);
        }

        /// <summary>Invalid start positions snap to the closest walkable cell before searching.</summary>
        [Fact]
        public void ShouldSnapBlockedStartWhenUnitStandsOnBlockedCell()
        {
            MapGrid map = Map(
                ".....",
                "..#..",
                ".....");
            Pathfinder pathfinder = new Pathfinder(map);

            List<int> path = pathfinder.FindPath(new Vector2(2.5f, 1.5f), new Vector2(4.5f, 1.5f));

            Assert.NotNull(path);
            Assert.Equal((4, 1), Decode(map, path[path.Count - 1]));
        }

        /// <summary>The budgeted queue processes at most the requested number of requests per call.</summary>
        [Fact]
        public void ShouldProcessOnlyBudgetedRequestsWhenQueueIsLong()
        {
            MapGrid map = Map(".........", ".........", ".........");
            Pathfinder pathfinder = new Pathfinder(map);
            for (int id = 1; id <= 5; id++)
            {
                Assert.True(pathfinder.Enqueue(id, new Vector2(0.5f, 0.5f), new Vector2(id, 0.5f)));
            }

            List<int> processedIds = new List<int>();
            int processed = pathfinder.ProcessQueue(2, (id, path) => processedIds.Add(id));

            Assert.Equal(2, processed);
            Assert.Equal(new[] { 1, 2 }, processedIds);
            Assert.Equal(3, pathfinder.PendingRequestCount);
            Assert.Equal(2, pathfinder.TotalPathsComputed);

            int rest = pathfinder.ProcessQueue(10, (id, path) => processedIds.Add(id));
            Assert.Equal(3, rest);
            Assert.Equal(0, pathfinder.PendingRequestCount);
            Assert.Equal(5, processedIds.Count);
        }

        /// <summary>Entities can only have one pending request at a time, and Cancel removes it.</summary>
        [Fact]
        public void ShouldRejectDuplicateRequestsAndCancelPendingOnes()
        {
            MapGrid map = Map(".....", ".....", ".....");
            Pathfinder pathfinder = new Pathfinder(map);

            Assert.True(pathfinder.Enqueue(7, new Vector2(0.5f, 0.5f), new Vector2(3.5f, 0.5f)));
            Assert.False(pathfinder.Enqueue(7, new Vector2(0.5f, 0.5f), new Vector2(1.5f, 0.5f)));
            pathfinder.Cancel(7);

            Assert.Equal(0, pathfinder.PendingRequestCount);
            Assert.Equal(0, pathfinder.ProcessQueue(4, (id, path) => Assert.Fail("No request should have been processed.")));
            Assert.True(pathfinder.Enqueue(7, new Vector2(0.5f, 0.5f), new Vector2(3.5f, 0.5f)));
        }

        /// <summary>Reset clears pending requests and counters.</summary>
        [Fact]
        public void ShouldClearQueueAndCountersWhenReset()
        {
            MapGrid map = Map(".....", ".....", ".....");
            Pathfinder pathfinder = new Pathfinder(map);
            pathfinder.Enqueue(1, new Vector2(0.5f, 0.5f), new Vector2(3.5f, 0.5f));
            pathfinder.ProcessQueue(1, (id, path) => { });
            pathfinder.Enqueue(2, new Vector2(0.5f, 0.5f), new Vector2(3.5f, 0.5f));

            pathfinder.Reset();

            Assert.Equal(0, pathfinder.PendingRequestCount);
            Assert.Equal(0, pathfinder.TotalPathsComputed);
            Assert.Equal(0, pathfinder.TotalExpansions);
            Assert.True(pathfinder.Enqueue(2, new Vector2(1.5f, 1.5f), new Vector2(2.5f, 1.5f)));
        }
    }
}
