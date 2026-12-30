// --------------------------------------------------------------------------
//  File:GridNavigation.cs
//  Alis: PROJECT Z - A* grid pathfinding, line of sight, walkability and spatial helpers
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.ProjectZ
{
    /// <summary>
    /// The grid navigation class
    /// </summary>
    public static class GridNavigation
    {
        /// <summary>
        /// The max expansions
        /// </summary>
        public const int MaxExpansions = 4500;
        /// <summary>
        /// The dx
        /// </summary>
        private static readonly int[] Dx = { 0, -1, 0, 1 };
        /// <summary>
        /// The dy
        /// </summary>
        private static readonly int[] Dy = { -1, 0, 1, 0 };

        /// <summary>
        /// Ins the bounds using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <returns>The bool</returns>
        public static bool InBounds(WorldState world, int x, int y)
        {
            return world != null && x >= 0 && y >= 0 && x < world.Width && y < world.Height;
        }

        /// <summary>
        /// Ises the passable for player using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="ignoreVehicles">The ignore vehicles</param>
        /// <returns>The bool</returns>
        public static bool IsPassableForPlayer(WorldState world, int x, int y, bool ignoreVehicles = false)
        {
            if (!InBounds(world, x, y)) return false;
            Tile tile = world.TileAt(x, y);
            if (tile == null || tile.IsSolidForPlayer()) return false;
            if (!ignoreVehicles && IsVehicleBlockingTile(world, x, y)) return false;
            return true;
        }

        /// <summary>
        /// Ises the vehicle blocking tile using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="tileX">The tile</param>
        /// <param name="tileY">The tile</param>
        /// <returns>The bool</returns>
        public static bool IsVehicleBlockingTile(WorldState world, int tileX, int tileY)
        {
            if (world == null || world.Vehicles == null) return false;
            for (int i = 0; i < world.Vehicles.Count; i++)
            {
                Vehicle v = world.Vehicles[i];
                float half = Math.Max(v.LengthTiles, v.WidthTiles) * 0.34f;
                float dx = v.X / ProjectZConstants.TileSize + 0.5f - (tileX + 0.5f);
                float dy = v.Y / ProjectZConstants.TileSize + 0.5f - (tileY + 0.5f);
                if (dx * dx + dy * dy <= half * half) return true;
            }
            return false;
        }

        /// <summary>Returns extra cost for zombies to traverse a tile, or -1 when impassable. Breakable barriers cost extra so paths prefer open routes first.</summary>
        public static float ZombieTileCost(WorldState world, int x, int y, bool allowBreakables)
        {
            if (!InBounds(world, x, y)) return -1f;
            Tile tile = world.TileAt(x, y);
            if (tile == null) return -1f;
            if (IsVehicleBlockingTile(world, x, y)) return -1f;
            switch (tile.Kind)
            {
                case TileKind.Grass:
                case TileKind.Dirt:
                case TileKind.Road:
                case TileKind.Sidewalk:
                case TileKind.Floor:
                case TileKind.Rubble:
                case TileKind.Farmland:
                case TileKind.Concrete:
                    return 1f;
                case TileKind.Door:
                    if (tile.Open) return 1f;
                    return allowBreakables ? 11f + (tile.HasBarricade ? tile.BarricadeHp * 0.03f : 0f) : -1f;
                case TileKind.Window:
                    if (tile.Broken && !tile.HasBarricade) return 5f;
                    return allowBreakables ? 13f : -1f;
                case TileKind.Fence:
                    return allowBreakables ? 16f : -1f;
                case TileKind.Furniture:
                    if (tile.Prop == PropKind.Trap) return 3f;
                    return -1f;
                case TileKind.Wall:
                    return allowBreakables && tile.PlayerBuilt && tile.MaxStructureHp > 0f ? 24f : -1f;
                default:
                    return -1f;
            }
        }

        /// <summary>
        /// Ises the passable for zombie using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="allowBreakables">The allow breakables</param>
        /// <returns>The bool</returns>
        public static bool IsPassableForZombie(WorldState world, int x, int y, bool allowBreakables = true)
        {
            return ZombieTileCost(world, x, y, allowBreakables) >= 0f;
        }

        /// <summary>
        /// Distances the tiles using the specified x 0
        /// </summary>
        /// <param name="x0">The </param>
        /// <param name="y0">The </param>
        /// <param name="x1">The </param>
        /// <param name="y1">The </param>
        /// <returns>The float</returns>
        public static float DistanceTiles(float x0, float y0, float x1, float y1)
        {
            float dx = x1 - x0, dy = y1 - y0;
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }

        /// <summary>
        /// Distances the tiles using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="x0">The </param>
        /// <param name="y0">The </param>
        /// <param name="x1">The </param>
        /// <param name="y1">The </param>
        /// <returns>The float</returns>
        public static float DistanceTiles(WorldState world, int x0, int y0, int x1, int y1)
        {
            float dx = x1 - x0, dy = y1 - y0;
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }

        /// <summary>A* over visible tiles. Returns a path from the next tile after start through target, excluding start. Empty when already there or unreachable.</summary>
        public static List<TilePoint> FindPath(WorldState world, int startX, int startY, int targetX, int targetY, bool allowBreakables = true, int maxExpansions = MaxExpansions, bool avoidVehicles = true)
        {
            List<TilePoint> path = new List<TilePoint>();
            if (world == null || !InBounds(world, startX, startY)) return path;
            targetX = Math.Max(0, Math.Min(world.Width - 1, targetX));
            targetY = Math.Max(0, Math.Min(world.Height - 1, targetY));
            if (startX == targetX && startY == targetY) return path;
            int width = world.Width, height = world.Height, total = width * height;
            int start = startY * width + startX;

            // If the requested target is blocked, walk to the closest passable neighbour instead.
            int goal = targetY * width + targetX;
            if (ZombieTileCost(world, targetX, targetY, allowBreakables) < 0f || (avoidVehicles && IsVehicleBlockingTile(world, targetX, targetY)))
            {
                float best = float.MaxValue; int bestNode = -1;
                for (int d = 0; d < 4; d++)
                {
                    int nx = targetX + Dx[d], ny = targetY + Dy[d];
                    if (!InBounds(world, nx, ny)) continue;
                    if (ZombieTileCost(world, nx, ny, allowBreakables) < 0f) continue;
                    if (avoidVehicles && IsVehicleBlockingTile(world, nx, ny)) continue;
                    float dist = DistanceTiles(world, nx, ny, targetX, targetY);
                    if (dist < best) { best = dist; bestNode = ny * width + nx; }
                }
                if (bestNode < 0) return path;
                goal = bestNode;
            }
            if (goal == start) return path;

            float[] gScore = new float[total];
            int[] cameFrom = new int[total];
            bool[] closed = new bool[total];
            for (int i = 0; i < total; i++) { gScore[i] = float.MaxValue; cameFrom[i] = -1; }
            PriorityQueue<int, float> open = new PriorityQueue<int, float>();
            gScore[start] = 0f;
            open.Enqueue(start, Heuristic(start % width, start / width, goal % width, goal / width));
            int expansions = 0;
            while (open.Count > 0 && expansions < maxExpansions)
            {
                int current = open.Dequeue();
                if (closed[current]) continue;
                closed[current] = true;
                expansions++;
                if (current == goal)
                {
                    List<TilePoint> reversed = new List<TilePoint>();
                    int node = goal;
                    while (node != -1 && node != start)
                    {
                        reversed.Add(new TilePoint(node % width, node / width));
                        node = cameFrom[node];
                    }
                    reversed.Reverse();
                    return reversed;
                }
                int cx = current % width, cy = current / width;
                for (int d = 0; d < 4; d++)
                {
                    int nx = cx + Dx[d], ny = cy + Dy[d];
                    if (!InBounds(world, nx, ny)) continue;
                    int neighbor = ny * width + nx;
                    if (closed[neighbor]) continue;
                    float cost = ZombieTileCost(world, nx, ny, allowBreakables);
                    if (cost < 0f) continue;
                    if (avoidVehicles && IsVehicleBlockingTile(world, nx, ny)) continue;
                    float tentative = gScore[current] + cost;
                    if (tentative >= gScore[neighbor]) continue;
                    gScore[neighbor] = tentative;
                    cameFrom[neighbor] = current;
                    float priority = tentative + Heuristic(nx, ny, goal % width, goal / width) * 1.08f;
                    open.Enqueue(neighbor, priority);
                }
            }
            return path;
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

        /// <summary>
        /// Hases the line of sight using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="px0">The px</param>
        /// <param name="py0">The py</param>
        /// <param name="px1">The px</param>
        /// <param name="py1">The py</param>
        /// <returns>The bool</returns>
        public static bool HasLineOfSight(WorldState world, float px0, float py0, float px1, float py1)
        {
            if (world == null) return false;
            float ts = ProjectZConstants.TileSize;
            float x0 = px0 / ts, y0 = py0 / ts, x1 = px1 / ts, y1 = py1 / ts;
            float dx = x1 - x0, dy = y1 - y0;
            float dist = (float)Math.Sqrt(dx * dx + dy * dy);
            if (dist < 0.001f) return true;
            int steps = Math.Max(1, (int)Math.Ceiling(dist * 3f));
            int lastX = (int)Math.Floor(x0), lastY = (int)Math.Floor(y0);
            int targetX = (int)Math.Floor(x1), targetY = (int)Math.Floor(y1);
            for (int i = 1; i < steps; i++)
            {
                float t = i / (float)steps;
                int tx = (int)Math.Floor(x0 + dx * t), ty = (int)Math.Floor(y0 + dy * t);
                if (tx == lastX && ty == lastY) continue;
                lastX = tx; lastY = ty;
                if (tx == targetX && ty == targetY) continue;
                Tile tile = world.TileAt(tx, ty);
                if (tile == null) return false;
                if (tile.Kind == TileKind.Tree) return false;
                if (tile.BlocksSight()) return false;
            }
            return true;
        }

        /// <summary>
        /// Finds the nearest walkable using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="maxRadius">The max radius</param>
        /// <param name="forPlayer">The for player</param>
        /// <returns>The tile point</returns>
        public static TilePoint FindNearestWalkable(WorldState world, int x, int y, int maxRadius, bool forPlayer = false)
        {
            if (world == null) return new TilePoint(x, y);
            if (forPlayer ? IsPassableForPlayer(world, x, y) : IsPassableForZombie(world, x, y, false)) return new TilePoint(x, y);
            for (int r = 1; r <= maxRadius; r++)
            {
                for (int oy = -r; oy <= r; oy++)
                    for (int ox = -r; ox <= r; ox++)
                    {
                        if (Math.Abs(ox) != r && Math.Abs(oy) != r) continue;
                        int nx = x + ox, ny = y + oy;
                        if (!InBounds(world, nx, ny)) continue;
                        if (forPlayer ? IsPassableForPlayer(world, nx, ny, true) : IsPassableForZombie(world, nx, ny, false)) return new TilePoint(nx, ny);
                    }
            }
            return new TilePoint(x, y);
        }

        /// <summary>Continuous collision test for a character circle against solid tiles, barricades and optionally vehicles.</summary>
        public static bool CanOccupyForCharacter(WorldState world, float px, float py, float radiusTiles, bool ignoreVehicles = false)
        {
            if (world == null) return false;
            float ts = ProjectZConstants.TileSize;
            int tx = (int)Math.Floor(px / ts), ty = (int)Math.Floor(py / ts);
            Tile center = world.TileAt(tx, ty);
            if (center == null || center.IsSolidForPlayer()) return false;
            if (!ignoreVehicles && IsVehicleBlockingTile(world, tx, ty)) return false;
            float r = radiusTiles * ts * 0.72f;
            float[] ox = { r, -r, 0f, 0f };
            float[] oy = { 0f, 0f, r, -r };
            for (int i = 0; i < 4; i++)
            {
                int sx = (int)Math.Floor((px + ox[i]) / ts), sy = (int)Math.Floor((py + oy[i]) / ts);
                Tile t = world.TileAt(sx, sy);
                if (t == null || t.IsSolidForPlayer()) return false;
                if (!ignoreVehicles && (sx != tx || sy != ty) && IsVehicleBlockingTile(world, sx, sy)) return false;
            }
            return true;
        }

        /// <summary>Moves a character circle with axis-separated sliding. Returns true when at least one axis moved.</summary>
        public static bool MoveCharacter(WorldState world, CharacterState c, float dx, float dy, float radiusTiles = 0.30f, bool ignoreVehicles = false)
        {
            if (world == null || c == null || (dx == 0f && dy == 0f)) return false;
            bool moved = false;
            float nx = c.X + dx, ny = c.Y + dy;
            if (CanOccupyForCharacter(world, nx, ny, radiusTiles, ignoreVehicles))
            {
                c.X = nx; c.Y = ny; return true;
            }
            if (dx != 0f && CanOccupyForCharacter(world, nx, c.Y, radiusTiles, ignoreVehicles)) { c.X = nx; moved = true; }
            if (dy != 0f && CanOccupyForCharacter(world, c.X, ny, radiusTiles, ignoreVehicles)) { c.Y = ny; moved = true; }
            return moved;
        }

    }
}
