// --------------------------------------------------------------------------
//  File:SurvivalNavigation.cs
//  Alis: WILDERNESS - The Last Survivor - line of sight and bounded local A* navigation
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.Sample.Survival
{
    /// <summary>
    ///     Lightweight navigation helpers for creature AI: ray-sampled line of sight and a
    ///     bounded four-neighbour A* over the island tile grid with dynamic solid obstacles
    ///     (structures and resource nodes) supplied by the game.
    /// </summary>
    public static class SurvivalNavigation
    {
        /// <summary>Checks whether a straight line between two world points is unobstructed.</summary>
        /// <param name="map">World map.</param>
        /// <param name="x1">Start X.</param>
        /// <param name="y1">Start Y.</param>
        /// <param name="x2">End X.</param>
        /// <param name="y2">End Y.</param>
        /// <param name="solidAt">Optional dynamic solid-point test.</param>
        /// <returns>True when line of sight is clear.</returns>
        public static bool HasLineOfSight(SurvivalWorldMap map, float x1, float y1, float x2, float y2,
            Func<float, float, bool> solidAt = null)
        {
            if (map == null)
            {
                return true;
            }

            float dx = x2 - x1;
            float dy = y2 - y1;
            float dist = (float) Math.Sqrt(dx * dx + dy * dy);
            if (dist <= 0.01f)
            {
                return true;
            }

            int samples = Math.Max(1, (int) Math.Ceiling(dist / 6f));
            for (int i = 1; i < samples; i++)
            {
                float t = i / (float) samples;
                float px = x1 + dx * t;
                float py = y1 + dy * t;
                if (!map.IsWalkableWorld(px, py))
                {
                    return false;
                }

                if (solidAt != null && solidAt(px, py))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Finds a local tile path around obstacles between two world positions.</summary>
        /// <param name="map">World map.</param>
        /// <param name="startX">Start world X.</param>
        /// <param name="startY">Start world Y.</param>
        /// <param name="goalX">Goal world X.</param>
        /// <param name="goalY">Goal world Y.</param>
        /// <param name="extraBlocked">Optional dynamic solid tile test (tile coordinates).</param>
        /// <param name="maxTiles">Maximum local window size in tiles.</param>
        /// <returns>World waypoint path, or empty when no local path exists.</returns>
        public static List<Vector2F> FindPath(SurvivalWorldMap map, float startX, float startY, float goalX,
            float goalY, Func<int, int, bool> extraBlocked = null, int maxTiles = 18)
        {
            List<Vector2F> result = new List<Vector2F>();
            if (map == null)
            {
                return result;
            }

            map.WorldToTile(startX, startY, out int sx, out int sy);
            map.WorldToTile(goalX, goalY, out int gx, out int gy);
            if (!map.IsInside(sx, sy))
            {
                return result;
            }

            gx = Math.Max(0, Math.Min(map.WidthTiles - 1, gx));
            gy = Math.Max(0, Math.Min(map.HeightTiles - 1, gy));
            if (!IsWalkable(map, gx, gy, extraBlocked))
            {
                if (!FindNearestWalkable(map, gx, gy, extraBlocked, out gx, out gy))
                {
                    return result;
                }
            }

            int minX = Math.Max(0, Math.Min(sx, gx) - maxTiles);
            int maxX = Math.Min(map.WidthTiles - 1, Math.Max(sx, gx) + maxTiles);
            int minY = Math.Max(0, Math.Min(sy, gy) - maxTiles);
            int maxY = Math.Min(map.HeightTiles - 1, Math.Max(sy, gy) + maxTiles);
            int width = maxX - minX + 1;
            int height = maxY - minY + 1;
            int total = width * height;
            float[] gScore = new float[total];
            int[] cameFrom = new int[total];
            bool[] closed = new bool[total];
            for (int i = 0; i < total; i++)
            {
                gScore[i] = float.PositiveInfinity;
                cameFrom[i] = -1;
            }

            int startIdx = (sy - minY) * width + (sx - minX);
            int goalIdx = (gy - minY) * width + (gx - minX);
            PriorityQueue<int, float> open = new PriorityQueue<int, float>();
            gScore[startIdx] = 0f;
            open.Enqueue(startIdx, Heuristic(sx, sy, gx, gy));
            bool found = false;
            int[] dx = { 1, -1, 0, 0 };
            int[] dy = { 0, 0, 1, -1 };
            while (open.Count > 0)
            {
                int current = open.Dequeue();
                if (closed[current])
                {
                    continue;
                }

                closed[current] = true;
                if (current == goalIdx)
                {
                    found = true;
                    break;
                }

                int cx = minX + current % width;
                int cy = minY + current / width;
                float baseG = gScore[current];
                for (int d = 0; d < 4; d++)
                {
                    int nx = cx + dx[d];
                    int ny = cy + dy[d];
                    if (nx < minX || nx > maxX || ny < minY || ny > maxY || !IsWalkable(map, nx, ny, extraBlocked))
                    {
                        continue;
                    }

                    int ni = (ny - minY) * width + (nx - minX);
                    if (closed[ni])
                    {
                        continue;
                    }

                    float tentative = baseG + 1f;
                    if (tentative + 0.0001f >= gScore[ni])
                    {
                        continue;
                    }

                    gScore[ni] = tentative;
                    cameFrom[ni] = current;
                    open.Enqueue(ni, tentative + Heuristic(nx, ny, gx, gy) + ni * 0.0001f);
                }
            }

            if (!found)
            {
                return result;
            }

            List<int> cells = new List<int>();
            int trace = goalIdx;
            while (trace >= 0)
            {
                cells.Add(trace);
                if (trace == startIdx)
                {
                    break;
                }

                trace = cameFrom[trace];
            }

            cells.Reverse();
            for (int i = 0; i < cells.Count; i++)
            {
                int cx = minX + cells[i] % width;
                int cy = minY + cells[i] / width;
                result.Add(new Vector2F(map.TileCenterX(cx), map.TileCenterY(cy)));
            }

            // Append exact goal position when the target tile is walkable.
            if (result.Count > 0)
            {
                result[result.Count - 1] = new Vector2F(goalX, goalY);
            }

            return result;
        }

        /// <summary>
        /// Ises the walkable using the specified map
        /// </summary>
        /// <param name="map">The map</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="extraBlocked">The extra blocked</param>
        /// <returns>The bool</returns>
        private static bool IsWalkable(SurvivalWorldMap map, int x, int y, Func<int, int, bool> extraBlocked)
        {
            if (!map.IsInside(x, y))
            {
                return false;
            }

            TileType tile = map.GetTile(x, y);
            if (!SurvivalWorldMap.IsWalkableTile(tile))
            {
                return false;
            }

            return extraBlocked == null || !extraBlocked(x, y);
        }

        /// <summary>
        /// Finds the nearest walkable using the specified map
        /// </summary>
        /// <param name="map">The map</param>
        /// <param name="cx">The cx</param>
        /// <param name="cy">The cy</param>
        /// <param name="extraBlocked">The extra blocked</param>
        /// <param name="bestX">The best</param>
        /// <param name="bestY">The best</param>
        /// <returns>The bool</returns>
        private static bool FindNearestWalkable(SurvivalWorldMap map, int cx, int cy,
            Func<int, int, bool> extraBlocked, out int bestX, out int bestY)
        {
            bestX = cx;
            bestY = cy;
            for (int radius = 1; radius <= 4; radius++)
            {
                for (int oy = -radius; oy <= radius; oy++)
                {
                    for (int ox = -radius; ox <= radius; ox++)
                    {
                        int x = cx + ox;
                        int y = cy + oy;
                        if (IsWalkable(map, x, y, extraBlocked))
                        {
                            bestX = x;
                            bestY = y;
                            return true;
                        }
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// Heuristics the x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="gx">The gx</param>
        /// <param name="gy">The gy</param>
        /// <returns>The float</returns>
        private static float Heuristic(int x, int y, int gx, int gy)
        {
            return Math.Abs(x - gx) + Math.Abs(y - gy);
        }
    }
}
