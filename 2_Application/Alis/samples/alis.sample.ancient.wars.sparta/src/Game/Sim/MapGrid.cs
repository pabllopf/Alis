//  --------------------------------------------------------------------------
//  File:MapGrid.cs
//  Alis Sample RTS - terrain, occupancy and spatial queries over the tile grid
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Numerics;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>
    ///     Grid representation of the mission map. Tiles use symbols:
    ///     '.' grass, ',' dirt/sand, 'f' forest floor (all walkable), '#' rock and '~' water (blocked).
    ///     The grid also tracks which cells are blocked by resource nodes or building footprints.
    /// </summary>
    public sealed class MapGrid
    {
        /// <summary>
        /// The terrain
        /// </summary>
        private char[,] _terrain;
        /// <summary>
        /// The dictionary
        /// </summary>
        private readonly Dictionary<int, int> _nodeAt = new Dictionary<int, int>();
        /// <summary>
        /// The dictionary
        /// </summary>
        private readonly Dictionary<int, int> _buildingAt = new Dictionary<int, int>();

        /// <summary>Map width in cells.</summary>
        public int Width { get; private set; }

        /// <summary>Map height in cells.</summary>
        public int Height { get; private set; }

        /// <summary>Builds the grid from a mission map definition.</summary>
        /// <param name="width">Map width in cells.</param>
        /// <param name="height">Map height in cells.</param>
        /// <param name="rows">Rows of terrain characters (row 0 is the top row).</param>
        public void Load(int width, int height, IReadOnlyList<string> rows)
        {
            if (rows == null || rows.Count != height)
            {
                throw new ArgumentException($"The map must have {height} rows.", nameof(rows));
            }

            Width = width;
            Height = height;
            _terrain = new char[height, width];
            _nodeAt.Clear();
            _buildingAt.Clear();
            for (int row = 0; row < height; row++)
            {
                string line = rows[row] ?? string.Empty;
                if (line.Length != width)
                {
                    throw new ArgumentException($"Map row {row} must have {width} columns.", nameof(rows));
                }

                for (int col = 0; col < width; col++)
                {
                    _terrain[row, col] = line[col];
                }
            }
        }

        /// <summary>True when the cell is inside the map bounds.</summary>
        public bool InBounds(int col, int row) => col >= 0 && row >= 0 && col < Width && row < Height;

        /// <summary>Returns the terrain symbol of a cell ('#' when out of bounds).</summary>
        public char TerrainAt(int col, int row) => InBounds(col, row) ? _terrain[row, col] : '#';

        /// <summary>True when the terrain itself is passable (water and rock are not).</summary>
        public bool IsTerrainWalkable(int col, int row)
        {
            if (!InBounds(col, row))
            {
                return false;
            }

            char c = _terrain[row, col];
            return c != '~' && c != '#';
        }

        /// <summary>True when the cell is water terrain ('~').</summary>
        public bool IsWaterCell(int col, int row) => InBounds(col, row) && _terrain[row, col] == '~';

        /// <summary>True when a resource node occupies the cell.</summary>
        public bool HasNode(int col, int row) => _nodeAt.ContainsKey(CellKey(col, row));

        /// <summary>True when a unit can stand in the cell (terrain, no footprint and no blocking node).</summary>
        public bool IsWalkable(int col, int row) => IsTerrainWalkable(col, row) && !_buildingAt.ContainsKey(CellKey(col, row)) && !_nodeAt.ContainsKey(CellKey(col, row));

        /// <summary>True when a building footprint blocks the cell.</summary>
        public bool HasBuilding(int col, int row) => _buildingAt.ContainsKey(CellKey(col, row));

        /// <summary>Returns the building id occupying the cell, or -1.</summary>
        public int BuildingAt(int col, int row) => _buildingAt.TryGetValue(CellKey(col, row), out int id) ? id : -1;

        /// <summary>Returns the resource node id occupying the cell, or -1.</summary>
        public int NodeAt(int col, int row) => _nodeAt.TryGetValue(CellKey(col, row), out int id) ? id : -1;

        /// <summary>Marks a cell as occupied by a resource node.</summary>
        public void SetNode(int col, int row, int nodeId)
        {
            if (InBounds(col, row))
            {
                _nodeAt[CellKey(col, row)] = nodeId;
            }
        }

        /// <summary>Removes the resource node occupancy from a cell.</summary>
        public void ClearNode(int col, int row) => _nodeAt.Remove(CellKey(col, row));

        /// <summary>Marks every cell of a footprint as occupied by a building.</summary>
        public void RegisterBuilding(int buildingId, int col, int row, int width, int height)
        {
            for (int y = row; y < row + height; y++)
            {
                for (int x = col; x < col + width; x++)
                {
                    if (InBounds(x, y))
                    {
                        _buildingAt[CellKey(x, y)] = buildingId;
                    }
                }
            }
        }

        /// <summary>Frees every cell of a building footprint.</summary>
        public void UnregisterBuilding(int col, int row, int width, int height)
        {
            for (int y = row; y < row + height; y++)
            {
                for (int x = col; x < col + width; x++)
                {
                    _buildingAt.Remove(CellKey(x, y));
                }
            }
        }

        /// <summary>Converts simulation coordinates to a cell column and row.</summary>
        public void ToCell(Vector2 world, out int col, out int row)
        {
            col = (int) MathF.Floor(world.X);
            row = (int) MathF.Floor(world.Y);
        }

        /// <summary>Centre of a cell in simulation coordinates.</summary>
        public static Vector2 CellCenter(int col, int row) => new Vector2(col + 0.5f, row + 0.5f);

        /// <summary>Centre of a cell as a floating point vector.</summary>
        public Vector2 CellCenterOf(Vector2 world)
        {
            ToCell(world, out int col, out int row);
            return CellCenter(col, row);
        }

        /// <summary>Finds the closest walkable cell centre to a target position using a spiral search.</summary>
        /// <param name="target">Desired simulation position.</param>
        /// <param name="maxRadius">Maximum search radius in cells.</param>
        /// <param name="result">Receives the closest walkable cell centre.</param>
        /// <returns>True when a walkable cell was found.</returns>
        public bool TryFindNearestWalkable(Vector2 target, int maxRadius, out Vector2 result)
        {
            ToCell(target, out int col, out int row);
            col = SimMath.Clamp(col, 0, Width - 1);
            row = SimMath.Clamp(row, 0, Height - 1);
            if (IsWalkable(col, row))
            {
                result = CellCenter(col, row);
                return true;
            }

            float bestDistance = float.MaxValue;
            Vector2 best = default;
            bool found = false;
            for (int radius = 1; radius <= maxRadius; radius++)
            {
                for (int dy = -radius; dy <= radius; dy++)
                {
                    for (int dx = -radius; dx <= radius; dx++)
                    {
                        if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != radius)
                        {
                            continue;
                        }

                        int nx = col + dx;
                        int ny = row + dy;
                        if (!IsWalkable(nx, ny))
                        {
                            continue;
                        }

                        Vector2 center = CellCenter(nx, ny);
                        float distance = Vector2.DistanceSquared(center, target);
                        if (distance < bestDistance)
                        {
                            bestDistance = distance;
                            best = center;
                            found = true;
                        }
                    }
                }

                if (found)
                {
                    result = best;
                    return true;
                }
            }

            result = default;
            return false;
        }

        /// <summary>
        ///     Finds the closest walkable cell centre to a target position that is not occupied by any of the
        ///     provided excluded unit positions. Used to spawn or unblock units.
        /// </summary>
        /// <param name="target">Desired position.</param>
        /// <param name="maxRadius">Maximum search radius in cells.</param>
        /// <param name="isFree">Predicate that returns true when a candidate centre is free.</param>
        /// <param name="result">Receives the position.</param>
        public bool TryFindNearestFree(Vector2 target, int maxRadius, Func<Vector2, bool> isFree, out Vector2 result)
        {
            ToCell(target, out int col, out int row);
            col = SimMath.Clamp(col, 0, Width - 1);
            row = SimMath.Clamp(row, 0, Height - 1);
            float bestDistance = float.MaxValue;
            Vector2 best = default;
            bool found = false;
            for (int radius = 0; radius <= maxRadius; radius++)
            {
                for (int dy = -radius; dy <= radius; dy++)
                {
                    for (int dx = -radius; dx <= radius; dx++)
                    {
                        if (radius > 0 && Math.Max(Math.Abs(dx), Math.Abs(dy)) != radius)
                        {
                            continue;
                        }

                        int nx = col + dx;
                        int ny = row + dy;
                        if (!IsWalkable(nx, ny))
                        {
                            continue;
                        }

                        Vector2 center = CellCenter(nx, ny);
                        if (isFree != null && !isFree(center))
                        {
                            continue;
                        }

                        float distance = Vector2.DistanceSquared(center, target);
                        if (distance < bestDistance)
                        {
                            bestDistance = distance;
                            best = center;
                            found = true;
                        }
                    }
                }

                if (found)
                {
                    result = best;
                    return true;
                }
            }

            result = default;
            return false;
        }

        /// <summary>True when a position lies inside the building footprint cells.</summary>
        public bool IsInsideFootprint(Vector2 position, Building building)
        {
            ToCell(position, out int col, out int row);
            return building.ContainsCell(col, row);
        }

        /// <summary>
        ///     Checks whether a straight segment stays over walkable cells. Used to skip path requests
        ///     for short, unobstructed moves.
        /// </summary>
        /// <param name="from">Start position.</param>
        /// <param name="to">End position.</param>
        /// <returns>True when every sampled cell on the segment is walkable.</returns>
        public bool IsLineWalkable(Vector2 from, Vector2 to)
        {
            float distance = Vector2.Distance(from, to);
            int steps = Math.Max(1, (int) MathF.Ceiling(distance / 0.2f));
            for (int i = 0; i <= steps; i++)
            {
                Vector2 point = Vector2.Lerp(from, to, i / (float) steps);
                ToCell(point, out int col, out int row);
                if (!IsWalkable(col, row))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>True when every cell of the rectangle is walkable terrain without buildings or blocking nodes.</summary>
        /// <param name="col">Top-left column of the footprint.</param>
        /// <param name="row">Top-left row of the footprint.</param>
        /// <param name="width">Footprint width in cells.</param>
        /// <param name="height">Footprint height in cells.</param>
        /// <param name="allowGoldNodeCell">True for a 1x1 building that may sit on a gold deposit.</param>
        /// <param name="error">Receives the reason when placement is rejected.</param>
        public bool IsAreaFreeForBuilding(int col, int row, int width, int height, bool allowGoldNodeCell, out PlacementError error)
        {
            error = PlacementError.None;
            if (col < 0 || row < 0 || col + width > Width || row + height > Height)
            {
                error = PlacementError.OutOfBounds;
                return false;
            }

            for (int y = row; y < row + height; y++)
            {
                for (int x = col; x < col + width; x++)
                {
                    if (!IsTerrainWalkable(x, y))
                    {
                        error = PlacementError.BlockedTerrain;
                        return false;
                    }

                    if (_buildingAt.ContainsKey(CellKey(x, y)))
                    {
                        error = PlacementError.Occupied;
                        return false;
                    }

                    int nodeId = NodeAt(x, y);
                    if (nodeId >= 0)
                    {
                        bool goldAllowed = allowGoldNodeCell && width == 1 && height == 1;
                        if (!goldAllowed)
                        {
                            error = PlacementError.ResourcesOnTerrain;
                            return false;
                        }
                    }
                }
            }

            return true;
        }

        /// <summary>Maps a placement error to its localization key.</summary>
        /// <param name="error">Placement error code.</param>
        /// <returns>The string table key for the error.</returns>
        public static string PlacementErrorKey(PlacementError error)
        {
            switch (error)
            {
                case PlacementError.OutOfBounds: return "place.out_of_bounds";
                case PlacementError.BlockedTerrain: return "place.blocked_terrain";
                case PlacementError.Occupied: return "place.occupied";
                case PlacementError.ResourcesOnTerrain: return "place.resources_on_terrain";
                default: return "place.unknown_building";
            }
        }

        /// <summary>Packs a cell coordinate into a single dictionary key.</summary>
        public int CellKey(int col, int row) => row * Width + col;
    }
}
