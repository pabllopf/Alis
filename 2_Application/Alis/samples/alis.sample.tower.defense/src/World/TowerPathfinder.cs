// --------------------------------------------------------------------------
//  File:TowerPathfinder.cs
//  Alis: Tower Defense - Last Bastion - deterministic A* grid pathfinding
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System.Collections.Generic;

namespace Alis.Sample.TowerDefense
{
    /// <summary>
    ///     Four-neighbour A* pathfinding over the strategy grid. Path cells cost 1, empty
    ///     buildable plots cost 4 so enemies follow the winding road unless forced through a
    ///     plot, and occupied/blocked cells are impassable. An optional extra blocked cell lets
    ///     the build manager simulate a tower placement and verify that every spawn keeps a route.
    /// </summary>
    public static class TowerPathfinder
    {
        /// <summary>
        /// The dx
        /// </summary>
        private static readonly int[] Dx = { 1, -1, 0, 0 };
        /// <summary>
        /// The dy
        /// </summary>
        private static readonly int[] Dy = { 0, 0, 1, -1 };

        /// <summary>Finds the lowest-cost path from start to goal inclusive.</summary>
        /// <param name="map">Grid map.</param>
        /// <param name="startX">Start cell X.</param>
        /// <param name="startY">Start cell Y.</param>
        /// <param name="goalX">Goal cell X.</param>
        /// <param name="goalY">Goal cell Y.</param>
        /// <param name="extraBlockedX">Simulated blocked cell X, or -1.</param>
        /// <param name="extraBlockedY">Simulated blocked cell Y, or -1.</param>
        /// <returns>Cell path including endpoints, or an empty list when blocked/out of bounds.</returns>
        public static List<GridPoint> FindPath(TowerGridMap map, int startX, int startY, int goalX, int goalY,
            int extraBlockedX = -1, int extraBlockedY = -1)
        {
            List<GridPoint> result = new List<GridPoint>();
            if (map == null || !map.IsInside(startX, startY) || !map.IsInside(goalX, goalY))
            {
                return result;
            }

            if (map.GetTraversalCost(startX, startY, extraBlockedX, extraBlockedY) < 0f ||
                map.GetTraversalCost(goalX, goalY, extraBlockedX, extraBlockedY) < 0f)
            {
                return result;
            }

            if (startX == goalX && startY == goalY)
            {
                result.Add(new GridPoint(startX, startY));
                return result;
            }

            int columns = map.Columns;
            int rows = map.Rows;
            int total = columns * rows;
            int start = startY * columns + startX;
            int goal = goalY * columns + goalX;
            float[] gScore = new float[total];
            int[] cameFrom = new int[total];
            bool[] closed = new bool[total];
            for (int i = 0; i < total; i++)
            {
                gScore[i] = float.PositiveInfinity;
                cameFrom[i] = -1;
            }

            PriorityQueue<int, float> open = new PriorityQueue<int, float>();
            gScore[start] = 0f;
            open.Enqueue(start, Heuristic(startX, startY, goalX, goalY));
            bool found = false;
            while (open.Count > 0)
            {
                int current = open.Dequeue();
                if (closed[current])
                {
                    continue;
                }

                closed[current] = true;
                if (current == goal)
                {
                    found = true;
                    break;
                }

                int cx = current % columns;
                int cy = current / columns;
                float baseCost = gScore[current];
                for (int d = 0; d < 4; d++)
                {
                    int nx = cx + Dx[d];
                    int ny = cy + Dy[d];
                    float step = map.GetTraversalCost(nx, ny, extraBlockedX, extraBlockedY);
                    if (step < 0f)
                    {
                        continue;
                    }

                    int neighbor = ny * columns + nx;
                    if (closed[neighbor])
                    {
                        continue;
                    }

                    float tentative = baseCost + step;
                    if (tentative + 0.00001f >= gScore[neighbor])
                    {
                        continue;
                    }

                    gScore[neighbor] = tentative;
                    cameFrom[neighbor] = current;
                    // Tiny deterministic tie-breaker keeps equal-cost routes stable.
                    float priority = tentative + Heuristic(nx, ny, goalX, goalY) + neighbor * 0.000001f;
                    open.Enqueue(neighbor, priority);
                }
            }

            if (!found)
            {
                return result;
            }

            int trace = goal;
            while (trace >= 0)
            {
                int x = trace % columns;
                int y = trace / columns;
                result.Add(new GridPoint(x, y));
                if (trace == start)
                {
                    break;
                }

                trace = cameFrom[trace];
            }

            result.Reverse();
            return result;
        }

        /// <summary>Returns true when a path exists between two cells.</summary>
        /// <param name="map">Grid map.</param>
        /// <param name="startX">Start cell X.</param>
        /// <param name="startY">Start cell Y.</param>
        /// <param name="goalX">Goal cell X.</param>
        /// <param name="goalY">Goal cell Y.</param>
        /// <param name="extraBlockedX">Simulated blocked cell X.</param>
        /// <param name="extraBlockedY">Simulated blocked cell Y.</param>
        /// <returns>True when reachable.</returns>
        public static bool HasPath(TowerGridMap map, int startX, int startY, int goalX, int goalY,
            int extraBlockedX = -1, int extraBlockedY = -1)
        {
            return FindPath(map, startX, startY, goalX, goalY, extraBlockedX, extraBlockedY).Count > 0;
        }

        /// <summary>Returns the total traversal cost of a grid path.</summary>
        /// <param name="map">Grid map.</param>
        /// <param name="path">Path returned by <see cref="FindPath" />.</param>
        /// <returns>Accumulated step cost.</returns>
        public static float PathCost(TowerGridMap map, IReadOnlyList<GridPoint> path)
        {
            if (map == null || path == null || path.Count < 2)
            {
                return 0f;
            }

            float cost = 0f;
            for (int i = 1; i < path.Count; i++)
            {
                GridPoint p = path[i];
                GridCell cell = map.GetCell(p.X, p.Y);
                if (cell != null)
                {
                    cost += cell.Terrain == TileTerrain.Path ? 1f : 4f;
                }
            }

            return cost;
        }

        /// <summary>
        /// Heuristics the x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="goalX">The goal</param>
        /// <param name="goalY">The goal</param>
        /// <returns>The float</returns>
        private static float Heuristic(int x, int y, int goalX, int goalY)
        {
            return System.Math.Abs(x - goalX) + System.Math.Abs(y - goalY);
        }
    }
}
