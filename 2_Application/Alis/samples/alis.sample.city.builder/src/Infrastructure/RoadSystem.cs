// --------------------------------------------------------------------------
//  File: RoadSystem.cs
//  Alis: METROPOLIS - CITY ARCHITECT - roads, connections and grid pathfinding
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.Sample.CityBuilder
{
    /// <summary>Road definition used for costs, capacity and maintenance.</summary>
    public sealed class RoadDefinition
    {
        /// <summary>
        /// Gets or sets the value of the type
        /// </summary>
        public RoadType Type { get; set; }
        /// <summary>
        /// Gets or sets the value of the id
        /// </summary>
        public string Id { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the name
        /// </summary>
        public string Name { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the cost
        /// </summary>
        public int Cost { get; set; }
        /// <summary>
        /// Gets or sets the value of the maintenance
        /// </summary>
        public float Maintenance { get; set; }
        /// <summary>
        /// Gets or sets the value of the capacity
        /// </summary>
        public int Capacity { get; set; }
        /// <summary>
        /// Gets or sets the value of the speed factor
        /// </summary>
        public float SpeedFactor { get; set; } = 1f;
        /// <summary>
        /// Gets or sets the value of the description
        /// </summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>Gets sprite resource for an exact neighbour mask (0..15).</summary>
        public string SpriteForMask(int mask)
        {
            return "Roads/road_" + Id.ToLowerInvariant() + "_" + CityConfig.ClampInt(mask, 0, 15) + ".bmp";
        }
    }

    /// <summary>Static road catalog with the four road classes.</summary>
    public static class RoadCatalog
    {
        /// <summary>
        /// The description
        /// </summary>
        private static readonly RoadDefinition[] Definitions =
        {
            new RoadDefinition { Type = RoadType.DirtRoad, Id = "DirtRoad", Name = "Dirt Road", Cost = 12, Maintenance = 0.2f, Capacity = 2, SpeedFactor = 0.85f, Description = "Cheap unpaved road for starter neighbourhoods." },
            new RoadDefinition { Type = RoadType.SmallRoad, Id = "SmallRoad", Name = "Small Road", Cost = 30, Maintenance = 0.5f, Capacity = 5, SpeedFactor = 1f, Description = "Two-lane local street." },
            new RoadDefinition { Type = RoadType.MainRoad, Id = "MainRoad", Name = "Main Road", Cost = 70, Maintenance = 1.1f, Capacity = 9, SpeedFactor = 1.2f, Description = "Busy arterial road with higher capacity." },
            new RoadDefinition { Type = RoadType.Highway, Id = "Highway", Name = "Highway", Cost = 140, Maintenance = 2f, Capacity = 16, SpeedFactor = 1.45f, Description = "High-capacity trunk road for heavy traffic." }
        };

        /// <summary>Gets all road definitions.</summary>
        public static IReadOnlyList<RoadDefinition> All => Definitions;

        /// <summary>Gets a road definition by type or null.</summary>
        public static RoadDefinition Get(RoadType type)
        {
            for (int i = 0; i < Definitions.Length; i++)
            {
                if (Definitions[i].Type == type)
                {
                    return Definitions[i];
                }
            }

            return null;
        }

        /// <summary>Gets a road definition by id or null.</summary>
        public static RoadDefinition GetById(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return null;
            }

            for (int i = 0; i < Definitions.Length; i++)
            {
                if (string.Equals(Definitions[i].Id, id, StringComparison.OrdinalIgnoreCase))
                {
                    return Definitions[i];
                }
            }

            return null;
        }
    }

    /// <summary>Places, removes, connects and paths through the road network.</summary>
    public sealed class RoadSystem
    {
        /// <summary>
        /// The map
        /// </summary>
        private readonly CityMap _map;
        /// <summary>
        /// The dx
        /// </summary>
        private static readonly int[] Dx = { 0, 1, 0, -1 };
        /// <summary>
        /// The dy
        /// </summary>
        private static readonly int[] Dy = { -1, 0, 1, 0 };

        /// <summary>
        /// Initializes a new instance of the <see cref="RoadSystem"/> class
        /// </summary>
        /// <param name="map">The map</param>
        /// <exception cref="ArgumentNullException"></exception>
        public RoadSystem(CityMap map)
        {
            _map = map ?? throw new ArgumentNullException(nameof(map));
        }

        /// <summary>Gets map reference.</summary>
        public CityMap Map => _map;

        /// <summary>Gets number of road cells.</summary>
        public int RoadCellCount => _map.CountRoadCells();

        /// <summary>Returns whether a cell contains a road.</summary>
        public bool IsRoad(int x, int y)
        {
            CityCell cell = _map.GetCellOrNull(x, y);
            return cell != null && cell.Road != RoadType.None;
        }

        /// <summary>Checks whether a road can be placed at a cell.</summary>
        public bool CanPlaceRoad(int x, int y, RoadType type, out string reason)
        {
            if (type == RoadType.None)
            {
                reason = "No road type selected";
                return false;
            }

            CityCell cell = _map.GetCellOrNull(x, y);
            if (cell == null)
            {
                reason = "Outside map";
                return false;
            }

            if (!cell.IsLand)
            {
                reason = "Cannot build roads on water";
                return false;
            }

            if (cell.Occupied)
            {
                reason = "Cell occupied by a building";
                return false;
            }

            if (cell.Road == type)
            {
                reason = "Road already exists";
                return false;
            }

            reason = string.Empty;
            return true;
        }

        /// <summary>Places or upgrades a road cell and refreshes connections and sidewalk borders.</summary>
        public bool PlaceRoad(int x, int y, RoadType type)
        {
            if (!CanPlaceRoad(x, y, type, out _))
            {
                return false;
            }

            RoadDefinition def = RoadCatalog.Get(type);
            if (def == null)
            {
                return false;
            }

            CityCell cell = _map.GetCell(x, y);
            cell.Road = type;
            cell.Terrain = TerrainType.Road;
            cell.Zone = ZoneType.None;
            cell.BuildCost = def.Cost;
            cell.Occupied = false;
            cell.BuildingId = 0;
            UpdateCellConnection(x, y);
            PaintSidewalkBorder(x, y);
            RefreshConnectionsAround(x, y);
            UpdateAllConnections();
            return true;
        }

        /// <summary>Removes a road cell and recalculates local connections.</summary>
        public bool RemoveRoad(int x, int y)
        {
            CityCell cell = _map.GetCellOrNull(x, y);
            if (cell == null || cell.Road == RoadType.None)
            {
                return false;
            }

            cell.Road = RoadType.None;
            cell.Terrain = cell.BaseTerrain == TerrainType.Road ? TerrainType.Grass : cell.BaseTerrain;
            cell.BuildCost = 0f;
            cell.RoadMask = 0;
            RefreshConnectionsAround(x, y);
            UpdateAllConnections();
            return true;
        }

        /// <summary>Recalculates connection masks for every road cell.</summary>
        public void UpdateAllConnections()
        {
            for (int y = 0; y < _map.Height; y++)
            {
                for (int x = 0; x < _map.Width; x++)
                {
                    UpdateCellConnection(x, y);
                }
            }
        }

        /// <summary>Gets the neighbour connection mask for a road cell (N=1, E=2, S=4, W=8).</summary>
        public int GetConnectionMask(int x, int y)
        {
            int mask = 0;
            if (IsRoad(x, y - 1)) mask |= 1;
            if (IsRoad(x + 1, y)) mask |= 2;
            if (IsRoad(x, y + 1)) mask |= 4;
            if (IsRoad(x - 1, y)) mask |= 8;
            return mask;
        }

        /// <summary>Classifies a mask into a readable road topology variant.</summary>
        public static RoadVariant GetVariant(int mask)
        {
            int count = 0;
            for (int i = 0; i < 4; i++)
            {
                if ((mask & (1 << i)) != 0)
                {
                    count++;
                }
            }

            if (count == 0) return RoadVariant.Isolated;
            if (count == 1) return RoadVariant.DeadEnd;
            if (count == 2)
            {
                bool opposite = (mask == (1 | 4)) || (mask == (2 | 8));
                return opposite ? RoadVariant.Straight : RoadVariant.Curve;
            }

            return count == 3 ? RoadVariant.Intersection : RoadVariant.Cross;
        }

        /// <summary>Gets the sprite for a road cell according to its exact mask.</summary>
        public string GetRoadSprite(int x, int y)
        {
            CityCell cell = _map.GetCellOrNull(x, y);
            if (cell == null || cell.Road == RoadType.None)
            {
                return string.Empty;
            }

            RoadDefinition def = RoadCatalog.Get(cell.Road);
            return def?.SpriteForMask(GetConnectionMask(x, y)) ?? string.Empty;
        }

        /// <summary>Returns whether a footprint has road access within one cell (Chebyshev).</summary>
        public bool HasRoadAccess(int originX, int originY, int width, int height)
        {
            for (int y = originY - 1; y <= originY + height; y++)
            {
                for (int x = originX - 1; x <= originX + width; x++)
                {
                    if (IsRoad(x, y))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>Gets total hourly road maintenance cost.</summary>
        public float GetMaintenanceCost()
        {
            float sum = 0f;
            for (int y = 0; y < _map.Height; y++)
            {
                for (int x = 0; x < _map.Width; x++)
                {
                    CityCell cell = _map.GetCell(x, y);
                    if (cell.Road != RoadType.None)
                    {
                        RoadDefinition def = RoadCatalog.Get(cell.Road);
                        if (def != null)
                        {
                            sum += def.Maintenance;
                        }
                    }
                }
            }

            return sum;
        }

        /// <summary>Finds nearest road cell to a footprint within maxRadius, or GridPos.None.</summary>
        public GridPos FindNearestRoadCell(int originX, int originY, int width, int height, int maxRadius = 5)
        {
            GridPos best = GridPos.None;
            int bestDistance = int.MaxValue;
            for (int y = originY - maxRadius; y <= originY + height - 1 + maxRadius; y++)
            {
                for (int x = originX - maxRadius; x <= originX + width - 1 + maxRadius; x++)
                {
                    if (!IsRoad(x, y))
                    {
                        continue;
                    }

                    int gap = IsoMath.FootprintGap(originX, originY, width, height, x, y, 1, 1);
                    if (gap <= maxRadius)
                    {
                        int centerDistance = Math.Abs(x - (originX + width / 2)) +
                                             Math.Abs(y - (originY + height / 2));
                        if (gap < bestDistance || (gap == bestDistance && centerDistance < bestDistance))
                        {
                            bestDistance = gap;
                            best = new GridPos(x, y);
                        }
                    }
                }
            }

            return best;
        }

        /// <summary>Breadth-first path over road cells; returns empty when unreachable.</summary>
        public List<GridPos> FindRoadPath(int startX, int startY, int targetX, int targetY)
        {
            List<GridPos> path = new List<GridPos>();
            if (!IsRoad(startX, startY) || !IsRoad(targetX, targetY))
            {
                return path;
            }

            if (startX == targetX && startY == targetY)
            {
                path.Add(new GridPos(startX, startY));
                return path;
            }

            int width = _map.Width;
            int height = _map.Height;
            bool[] visited = new bool[width * height];
            GridPos[] parent = new GridPos[width * height];
            Queue<GridPos> queue = new Queue<GridPos>();
            queue.Enqueue(new GridPos(startX, startY));
            visited[startY * width + startX] = true;
            bool found = false;
            while (queue.Count > 0 && !found)
            {
                GridPos current = queue.Dequeue();
                for (int d = 0; d < 4; d++)
                {
                    int nx = current.X + Dx[d];
                    int ny = current.Y + Dy[d];
                    if (!IsRoad(nx, ny))
                    {
                        continue;
                    }

                    int index = ny * width + nx;
                    if (visited[index])
                    {
                        continue;
                    }

                    visited[index] = true;
                    parent[index] = current;
                    if (nx == targetX && ny == targetY)
                    {
                        found = true;
                        break;
                    }

                    queue.Enqueue(new GridPos(nx, ny));
                }
            }

            if (!found)
            {
                return path;
            }

            GridPos cursor = new GridPos(targetX, targetY);
            path.Add(cursor);
            while (!(cursor.X == startX && cursor.Y == startY))
            {
                cursor = parent[cursor.Y * width + cursor.X];
                path.Add(cursor);
            }

            path.Reverse();
            return path;
        }

        /// <summary>Breadth-first path over walkable street cells (roads and sidewalks) for visual agents.</summary>
        public List<GridPos> FindWalkPath(int startX, int startY, int targetX, int targetY)
        {
            List<GridPos> path = new List<GridPos>();
            if (!IsWalkable(startX, startY) || !IsWalkable(targetX, targetY))
            {
                return path;
            }

            if (startX == targetX && startY == targetY)
            {
                path.Add(new GridPos(startX, startY));
                return path;
            }

            int width = _map.Width;
            int height = _map.Height;
            bool[] visited = new bool[width * height];
            GridPos[] parent = new GridPos[width * height];
            Queue<GridPos> queue = new Queue<GridPos>();
            queue.Enqueue(new GridPos(startX, startY));
            visited[startY * width + startX] = true;
            bool found = false;
            while (queue.Count > 0 && !found)
            {
                GridPos current = queue.Dequeue();
                for (int d = 0; d < 4; d++)
                {
                    int nx = current.X + Dx[d];
                    int ny = current.Y + Dy[d];
                    if (!IsWalkable(nx, ny))
                    {
                        continue;
                    }

                    int index = ny * width + nx;
                    if (visited[index])
                    {
                        continue;
                    }

                    visited[index] = true;
                    parent[index] = current;
                    if (nx == targetX && ny == targetY)
                    {
                        found = true;
                        break;
                    }

                    queue.Enqueue(new GridPos(nx, ny));
                }
            }

            if (!found)
            {
                return path;
            }

            GridPos cursor = new GridPos(targetX, targetY);
            path.Add(cursor);
            while (!(cursor.X == startX && cursor.Y == startY))
            {
                cursor = parent[cursor.Y * width + cursor.X];
                path.Add(cursor);
            }

            path.Reverse();
            return path;
        }

        /// <summary>Returns whether a cell is walkable by street agents (road or unoccupied sidewalk).</summary>
        public bool IsWalkable(int x, int y)
        {
            CityCell cell = _map.GetCellOrNull(x, y);
            if (cell == null)
            {
                return false;
            }

            if (cell.Road != RoadType.None)
            {
                return true;
            }

            return cell.Terrain == TerrainType.Sidewalk && !cell.Occupied;
        }

        /// <summary>Finds nearest walkable street cell around a building footprint.</summary>
        public GridPos FindNearestWalkableCell(int originX, int originY, int width, int height, int maxRadius = 6)
        {
            GridPos best = GridPos.None;
            int bestDistance = int.MaxValue;
            for (int y = originY - maxRadius; y <= originY + height - 1 + maxRadius; y++)
            {
                for (int x = originX - maxRadius; x <= originX + width - 1 + maxRadius; x++)
                {
                    if (!IsWalkable(x, y))
                    {
                        continue;
                    }

                    int gap = IsoMath.FootprintGap(originX, originY, width, height, x, y, 1, 1);
                    if (gap <= maxRadius)
                    {
                        int centerDistance = Math.Abs(x - (originX + width / 2)) +
                                             Math.Abs(y - (originY + height / 2));
                        if (gap < bestDistance || (gap == bestDistance && centerDistance < bestDistance))
                        {
                            bestDistance = gap;
                            best = new GridPos(x, y);
                        }
                    }
                }
            }

            return best;
        }

        /// <summary>
        /// Updates the cell connection using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        private void UpdateCellConnection(int x, int y)
        {
            CityCell cell = _map.GetCellOrNull(x, y);
            if (cell != null)
            {
                cell.RoadMask = cell.Road != RoadType.None ? GetConnectionMask(x, y) : 0;
            }
        }

        /// <summary>
        /// Refreshes the connections around using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        private void RefreshConnectionsAround(int x, int y)
        {
            UpdateCellConnection(x, y);
            UpdateCellConnection(x, y - 1);
            UpdateCellConnection(x + 1, y);
            UpdateCellConnection(x, y + 1);
            UpdateCellConnection(x - 1, y);
        }

        /// <summary>
        /// Paints the sidewalk border using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        private void PaintSidewalkBorder(int x, int y)
        {
            for (int d = 0; d < 4; d++)
            {
                int nx = x + Dx[d];
                int ny = y + Dy[d];
                CityCell neighbor = _map.GetCellOrNull(nx, ny);
                if (neighbor == null || neighbor.Occupied || neighbor.Road != RoadType.None ||
                    neighbor.Terrain == TerrainType.Water)
                {
                    continue;
                }

                neighbor.Terrain = TerrainType.Sidewalk;
            }
        }
    }
}
