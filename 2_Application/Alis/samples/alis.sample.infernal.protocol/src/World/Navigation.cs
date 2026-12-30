// --------------------------------------------------------------------------
//  File: Navigation.cs
//  Alis: INFERNAL PROTOCOL - grid A* navigation, line of sight and collision helpers
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.InfernalProtocol
{
    /// <summary>Grid navigation and collision helpers shared by enemies, projectiles and the player.</summary>
    public static class NavigationSystem
    {
        /// <summary>
        /// The dx
        /// </summary>
        private static readonly int[] Dx = { 1, -1, 0, 0 };
        /// <summary>
        /// The dy
        /// </summary>
        private static readonly int[] Dy = { 0, 0, 1, -1 };

        /// <summary>
        /// Hases the line of sight using the specified map
        /// </summary>
        /// <param name="map">The map</param>
        /// <param name="from">The from</param>
        /// <param name="to">The to</param>
        /// <param name="maxDistance">The max distance</param>
        /// <returns>The bool</returns>
        public static bool HasLineOfSight(WorldMap map, Vec2 from, Vec2 to, float maxDistance = 64f)
        {
            Vec2 delta = to - from;
            float distance = delta.Length;
            if (distance < 0.001f) return true;
            if (distance > maxDistance) return false;
            RayTraceHit hit = map.TraceRay(from, delta / distance, distance);
            return !hit.Hit || hit.Distance >= distance - 0.02f;
        }

        /// <summary>
        /// Nearests the walkable using the specified map
        /// </summary>
        /// <param name="map">The map</param>
        /// <param name="position">The position</param>
        /// <returns>The grid pos</returns>
        public static GridPos NearestWalkable(WorldMap map, Vec2 position)
        {
            int cx = GameConfig.ClampInt((int)Math.Floor(position.X), 0, map.Width - 1);
            int cy = GameConfig.ClampInt((int)Math.Floor(position.Y), 0, map.Height - 1);
            if (map.IsWalkable(cx, cy)) return new GridPos(cx, cy);
            for (int radius = 1; radius < 12; radius++)
            {
                for (int y = cy - radius; y <= cy + radius; y++)
                {
                    for (int x = cx - radius; x <= cx + radius; x++)
                    {
                        if (map.IsWalkable(x, y)) return new GridPos(x, y);
                    }
                }
            }

            return new GridPos(cx, cy);
        }

        /// <summary>
        /// Tries the step using the specified map
        /// </summary>
        /// <param name="map">The map</param>
        /// <param name="from">The from</param>
        /// <param name="direction">The direction</param>
        /// <param name="distance">The distance</param>
        /// <param name="radius">The radius</param>
        /// <param name="result">The result</param>
        /// <returns>The bool</returns>
        public static bool TryStep(WorldMap map, Vec2 from, Vec2 direction, float distance, float radius, out Vec2 result)
        {
            Vec2 target = from + direction * distance;
            if (!map.IsPositionFree(target, radius))
            {
                result = from;
                return false;
            }

            result = target;
            return true;
        }

        /// <summary>
        /// Moves the with slide using the specified map
        /// </summary>
        /// <param name="map">The map</param>
        /// <param name="from">The from</param>
        /// <param name="delta">The delta</param>
        /// <param name="radius">The radius</param>
        /// <returns>The pos</returns>
        public static Vec2 MoveWithSlide(WorldMap map, Vec2 from, Vec2 delta, float radius)
        {
            Vec2 pos = from;
            float maxStep = Math.Max(0.05f, radius * 0.75f);
            float length = Math.Max(Math.Abs(delta.X), Math.Abs(delta.Y));
            int steps = Math.Max(1, (int)Math.Ceiling(length / maxStep));
            float sx = delta.X / steps;
            float sy = delta.Y / steps;
            for (int i = 0; i < steps; i++)
            {
                Vec2 xAttempt = new Vec2(pos.X + sx, pos.Y);
                if (map.IsPositionFree(xAttempt, radius)) pos = xAttempt;
                Vec2 yAttempt = new Vec2(pos.X, pos.Y + sy);
                if (map.IsPositionFree(yAttempt, radius)) pos = yAttempt;
            }
            return pos;
        }

        /// <summary>A* on the 4-neighbour grid. Returns tile centers including start and goal.</summary>
        public static List<GridPos> FindPath(WorldMap map, Vec2 start, Vec2 goal, int maxExpanded = 2500)
        {
            List<GridPos> path = new List<GridPos>();
            GridPos startCell = NearestWalkable(map, start);
            GridPos goalCell = NearestWalkable(map, goal);
            if (startCell == goalCell)
            {
                path.Add(startCell);
                return path;
            }

            int width = map.Width;
            int height = map.Height;
            int size = width * height;
            float[] gScore = new float[size];
            int[] parent = new int[size];
            bool[] closed = new bool[size];
            for (int i = 0; i < size; i++)
            {
                gScore[i] = float.MaxValue;
                parent[i] = -1;
            }

            int startIndex = startCell.Y * width + startCell.X;
            int goalIndex = goalCell.Y * width + goalCell.X;
            List<int> open = new List<int> { startIndex };
            gScore[startIndex] = 0f;
            int expanded = 0;
            while (open.Count > 0 && expanded < maxExpanded)
            {
                int bestPos = 0;
                float bestF = float.MaxValue;
                for (int i = 0; i < open.Count; i++)
                {
                    int idx = open[i];
                    int x = idx % width, y = idx / width;
                    float f = gScore[idx] + Math.Abs(goalCell.X - x) + Math.Abs(goalCell.Y - y);
                    if (f < bestF) { bestF = f; bestPos = i; }
                }

                int current = open[bestPos];
                open.RemoveAt(bestPos);
                if (closed[current]) continue;
                closed[current] = true;
                expanded++;
                if (current == goalIndex) break;
                int cx = current % width, cy = current / width;
                for (int d = 0; d < 4; d++)
                {
                    int nx = cx + Dx[d], ny = cy + Dy[d];
                    if (!map.InBounds(nx, ny) || !map.IsWalkable(nx, ny)) continue;
                    int ni = ny * width + nx;
                    if (closed[ni]) continue;
                    MapCell nextCell = map.GetCell(nx, ny);
                    if (nextCell.FloorHeight > 0.2f) continue;
                    float stepCost = 1f + (d >= 2 ? 0f : 0f);
                    float tentative = gScore[current] + stepCost;
                    if (tentative < gScore[ni])
                    {
                        gScore[ni] = tentative;
                        parent[ni] = current;
                        if (!open.Contains(ni)) open.Add(ni);
                    }
                }
            }

            if (parent[goalIndex] < 0 && startIndex != goalIndex) return path;
            List<GridPos> reversed = new List<GridPos>();
            int cursor = goalIndex;
            int guard = 0;
            while (cursor >= 0 && guard++ < size + 4)
            {
                reversed.Add(new GridPos(cursor % width, cursor / width));
                if (cursor == startIndex) break;
                cursor = parent[cursor];
            }

            for (int i = reversed.Count - 1; i >= 0; i--) path.Add(reversed[i]);
            return path;
        }

        /// <summary>
        /// Grids the center using the specified cell
        /// </summary>
        /// <param name="cell">The cell</param>
        /// <returns>The vec</returns>
        public static Vec2 GridCenter(GridPos cell) => new Vec2(cell.X + 0.5f, cell.Y + 0.5f);
    }
}
