// --------------------------------------------------------------------------
//  File:TowerGridMap.cs
//  Alis: Tower Defense - Last Bastion - grid cells, terrain, layout and occupancy
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.Sample.TowerDefense
{
    /// <summary>Single cell of the strategy grid with terrain, occupancy and navigation flags.</summary>
    public sealed class GridCell
    {
        /// <summary>Gets or sets cell X in grid coordinates.</summary>
        public int X { get; set; }

        /// <summary>Gets or sets cell Y in grid coordinates.</summary>
        public int Y { get; set; }

        /// <summary>Gets or sets left world coordinate.</summary>
        public float WorldX { get; set; }

        /// <summary>Gets or sets top world coordinate.</summary>
        public float WorldY { get; set; }

        /// <summary>Gets or sets terrain type.</summary>
        public TileTerrain Terrain { get; set; }

        /// <summary>Gets or sets whether the cell is blocked for navigation by terrain.</summary>
        public bool NavigationBlocked { get; set; }

        /// <summary>Gets or sets whether the cell is occupied by a tower.</summary>
        public bool Occupied { get; set; }

        /// <summary>Gets or sets the occupying tower id, or -1.</summary>
        public int TowerId { get; set; } = -1;

        /// <summary>Gets or sets whether this path cell is a wooden bridge over water.</summary>
        public bool IsBridge { get; set; }

        /// <summary>Gets or sets whether a bridge runs north-south (true) or east-west (false).</summary>
        public bool BridgeVertical { get; set; }

        /// <summary>Gets or sets whether this path cell is an enemy spawn point.</summary>
        public bool IsSpawn { get; set; }

        /// <summary>Gets whether the terrain type can host a tower.</summary>
        public bool IsBuildable => Terrain == TileTerrain.Buildable;

        /// <summary>Gets whether ground enemies may walk through the cell right now.</summary>
        public bool IsWalkable => !NavigationBlocked && !Occupied &&
                                  (Terrain == TileTerrain.Path || Terrain == TileTerrain.Buildable);
    }

    /// <summary>
    ///     Main strategy map. Owns the 32x13 grid, fixed terrain layout, buildable plots, spawn
    ///     points, bridge flags, Last Bastion footprint, map decorations and tower occupancy.
    ///     Navigation queries delegate to <see cref="TowerPathfinder" />.
    /// </summary>
    public sealed class TowerGridMap
    {
        /// <summary>Canonical map rows. '#' blocked, 'G' grass, 'P' path, 'W' water, 'R' rock,
        /// 'B' buildable, 'H' base footprint, 'S' spawn path.</summary>
        internal static readonly string[] Layout =
        {
            "#################S##############",
            "#GBGGBGGGGGGGG###P##GGGGGGGGGGG#",
            "#BBBBBGGGGGGGG##PP##GGGGGGGRRGG#",
            "SPPPPPBGGGGGGG##BB##GBGGGGGGGRG#",
            "#BBBBPBGBGGBGG##PP##BBBBGGGGGGG#",
            "#BGGBPBBBWWWBBBPPPPPPPPBGHHHHGG#",
            "#GGBBPPPPPPPPBBPBBBBBBPBBHHHHGG#",
            "#GGGGBBBBWWWPBBPBBGBPPPPPHHHHGG#",
            "#GRRGGGBGWWWPPPPBGGBPBBBBHHHHGG#",
            "#GRGGGGGGWWWPWWBBBBBPBGGBGGGGGG#",
            "#GGGGGGGGGGBPPPPPPPPPBGGGGRRGGG#",
            "#GGGRRGGGGGGBBBBBBBBBGGGGGGGGGG#",
            "################################"
        };

        /// <summary>
        /// The map decoration
        /// </summary>
        private readonly List<MapDecoration> _decorations = new List<MapDecoration>();

        /// <summary>Initializes the map with configurable cell size and origin.</summary>
        /// <param name="tileSize">Cell size in pixels.</param>
        /// <param name="originX">Map left coordinate.</param>
        /// <param name="originY">Map top coordinate.</param>
        public TowerGridMap(float tileSize = TowerConfig.GridTileSize, float originX = TowerConfig.MapOriginX,
            float originY = TowerConfig.MapOriginY)
        {
            if (tileSize <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(tileSize), "Tile size must be positive.");
            }

            TileSize = tileSize;
            OriginX = originX;
            OriginY = originY;
            Columns = TowerConfig.GridColumns;
            Rows = TowerConfig.GridRows;
            Cells = new GridCell[Columns, Rows];
            SpawnPoints = new List<GridPoint>();
            BaseCells = new List<GridPoint>();
            BaseEntrances = new List<GridPoint>();
            BuildLayout();
        }

        /// <summary>Gets grid width in cells.</summary>
        public int Columns { get; }

        /// <summary>Gets grid height in cells.</summary>
        public int Rows { get; }

        /// <summary>Gets cell size in pixels.</summary>
        public float TileSize { get; }

        /// <summary>Gets map left origin.</summary>
        public float OriginX { get; }

        /// <summary>Gets map top origin.</summary>
        public float OriginY { get; }

        /// <summary>Gets map width in pixels.</summary>
        public float Width => Columns * TileSize;

        /// <summary>Gets map height in pixels.</summary>
        public float Height => Rows * TileSize;

        /// <summary>Gets all grid cells indexed by [x, y].</summary>
        public GridCell[,] Cells { get; }

        /// <summary>Gets enemy spawn points in stable order (0 = west gate, 1 = north pass).</summary>
        public List<GridPoint> SpawnPoints { get; }

        /// <summary>Gets all fortress footprint cells.</summary>
        public List<GridPoint> BaseCells { get; }

        /// <summary>Gets valid attack entrance cells adjacent to the fortress.</summary>
        public List<GridPoint> BaseEntrances { get; }

        /// <summary>Gets the primary ground enemy destination cell beside the fortress gate.</summary>
        public GridPoint BaseEntrance { get; private set; }

        /// <summary>Gets fortress footprint left world coordinate.</summary>
        public float BaseLeft { get; private set; }

        /// <summary>Gets fortress footprint top world coordinate.</summary>
        public float BaseTop { get; private set; }

        /// <summary>Gets fortress footprint width in pixels.</summary>
        public float BaseWidth { get; private set; }

        /// <summary>Gets fortress footprint height in pixels.</summary>
        public float BaseHeight { get; private set; }

        /// <summary>Gets fortress center world X.</summary>
        public float BaseCenterX => BaseLeft + BaseWidth * 0.5f;

        /// <summary>Gets fortress center world Y.</summary>
        public float BaseCenterY => BaseTop + BaseHeight * 0.5f;

        /// <summary>Gets non-blocking map decorations sorted by Y.</summary>
        public IReadOnlyList<MapDecoration> Decorations => _decorations;

        /// <summary>Gets a counter incremented whenever tower occupancy changes.</summary>
        public int NavigationVersion { get; private set; }

        /// <summary>Gets whether grid coordinates are inside the map.</summary>
        /// <param name="x">Cell X.</param>
        /// <param name="y">Cell Y.</param>
        /// <returns>True when inside.</returns>
        public bool IsInside(int x, int y)
        {
            return x >= 0 && y >= 0 && x < Columns && y < Rows;
        }

        /// <summary>Gets a cell by grid coordinates, or null when out of bounds.</summary>
        /// <param name="x">Cell X.</param>
        /// <param name="y">Cell Y.</param>
        /// <returns>Cell or null.</returns>
        public GridCell GetCell(int x, int y)
        {
            return IsInside(x, y) ? Cells[x, y] : null;
        }

        /// <summary>Converts a world position to grid coordinates.</summary>
        /// <param name="worldX">World X.</param>
        /// <param name="worldY">World Y.</param>
        /// <param name="x">Cell X.</param>
        /// <param name="y">Cell Y.</param>
        /// <returns>True when the position is inside the map bounds.</returns>
        public bool WorldToCell(float worldX, float worldY, out int x, out int y)
        {
            x = (int) Math.Floor((worldX - OriginX) / TileSize);
            y = (int) Math.Floor((worldY - OriginY) / TileSize);
            return IsInside(x, y);
        }

        /// <summary>Gets the cell containing a world position, or null.</summary>
        /// <param name="worldX">World X.</param>
        /// <param name="worldY">World Y.</param>
        /// <returns>Cell or null.</returns>
        public GridCell GetCellAtWorld(float worldX, float worldY)
        {
            return WorldToCell(worldX, worldY, out int x, out int y) ? Cells[x, y] : null;
        }

        /// <summary>Gets the center world X of a cell.</summary>
        /// <param name="x">Cell X.</param>
        /// <returns>World X.</returns>
        public float CellCenterX(int x)
        {
            return OriginX + (x + 0.5f) * TileSize;
        }

        /// <summary>Gets the center world Y of a cell.</summary>
        /// <param name="y">Cell Y.</param>
        /// <returns>World Y.</returns>
        public float CellCenterY(int y)
        {
            return OriginY + (y + 0.5f) * TileSize;
        }

        /// <summary>Gets the center world position of a cell.</summary>
        /// <param name="x">Cell X.</param>
        /// <param name="y">Cell Y.</param>
        /// <returns>Center point.</returns>
        public Vector2F CellCenter(int x, int y)
        {
            return new Vector2F(CellCenterX(x), CellCenterY(y));
        }

        /// <summary>Gets center world X of a spawn point.</summary>
        /// <param name="spawnIndex">Spawn index.</param>
        /// <returns>World X.</returns>
        public float SpawnWorldX(int spawnIndex)
        {
            GridPoint spawn = GetSpawn(spawnIndex);
            return CellCenterX(spawn.X);
        }

        /// <summary>Gets center world Y of a spawn point.</summary>
        /// <param name="spawnIndex">Spawn index.</param>
        /// <returns>World Y.</returns>
        public float SpawnWorldY(int spawnIndex)
        {
            GridPoint spawn = GetSpawn(spawnIndex);
            return CellCenterY(spawn.Y);
        }

        /// <summary>Gets a spawn point by index with clamping.</summary>
        /// <param name="spawnIndex">Requested spawn index.</param>
        /// <returns>Spawn grid point.</returns>
        public GridPoint GetSpawn(int spawnIndex)
        {
            if (SpawnPoints.Count == 0)
            {
                return new GridPoint(0, 0);
            }

            int index = spawnIndex < 0 ? 0 : spawnIndex >= SpawnPoints.Count ? SpawnPoints.Count - 1 : spawnIndex;
            return SpawnPoints[index];
        }

        /// <summary>Gets the movement cost of a cell for A* pathfinding, or -1 when unwalkable.</summary>
        /// <param name="x">Cell X.</param>
        /// <param name="y">Cell Y.</param>
        /// <param name="extraBlockedX">Optional simulated tower cell X.</param>
        /// <param name="extraBlockedY">Optional simulated tower cell Y.</param>
        /// <returns>Positive cost or -1.</returns>
        public float GetTraversalCost(int x, int y, int extraBlockedX = -1, int extraBlockedY = -1)
        {
            if (!IsInside(x, y))
            {
                return -1f;
            }

            if (x == extraBlockedX && y == extraBlockedY)
            {
                return -1f;
            }

            GridCell cell = Cells[x, y];
            if (!cell.IsWalkable)
            {
                return -1f;
            }

            return cell.Terrain == TileTerrain.Path ? 1f : 4f;
        }

        /// <summary>Returns true when ground navigation can pass through the cell right now.</summary>
        /// <param name="worldX">World X.</param>
        /// <param name="worldY">World Y.</param>
        /// <returns>True when walkable.</returns>
        public bool IsWalkableWorld(float worldX, float worldY)
        {
            GridCell cell = GetCellAtWorld(worldX, worldY);
            return cell != null && cell.IsWalkable;
        }

        /// <summary>Gets path connection bitmask for visual road autotiling: N=1, E=2, S=4, W=8.</summary>
        /// <param name="x">Cell X.</param>
        /// <param name="y">Cell Y.</param>
        /// <returns>Connection bitmask.</returns>
        public int GetPathMask(int x, int y)
        {
            int mask = 0;
            if (IsPathConnected(x, y - 1))
            {
                mask |= 1;
            }

            if (IsPathConnected(x + 1, y))
            {
                mask |= 2;
            }

            if (IsPathConnected(x, y + 1))
            {
                mask |= 4;
            }

            if (IsPathConnected(x - 1, y))
            {
                mask |= 8;
            }

            return mask;
        }

        /// <summary>
        /// Ises the path connected using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <returns>The bool</returns>
        private bool IsPathConnected(int x, int y)
        {
            if (!IsInside(x, y))
            {
                return false;
            }

            TileTerrain t = Cells[x, y].Terrain;
            return t == TileTerrain.Path || t == TileTerrain.Base;
        }

        /// <summary>Checks terrain, occupancy and optional simulated tower route blocking.</summary>
        /// <param name="x">Cell X.</param>
        /// <param name="y">Cell Y.</param>
        /// <param name="checkRoute">Whether to verify every spawn still reaches the base.</param>
        /// <returns>Blocking reason or None.</returns>
        public BuildBlockReason GetPlacementBlockReason(int x, int y, bool checkRoute = true)
        {
            if (!IsInside(x, y))
            {
                return BuildBlockReason.OutOfBounds;
            }

            GridCell cell = Cells[x, y];
            if (cell.Terrain != TileTerrain.Buildable)
            {
                return BuildBlockReason.InvalidTerrain;
            }

            if (cell.Occupied)
            {
                return BuildBlockReason.Occupied;
            }

            if (checkRoute && !CanAllSpawnsReachBase(x, y))
            {
                return BuildBlockReason.WouldBlockPath;
            }

            return BuildBlockReason.None;
        }

        /// <summary>Returns true when every spawn point still reaches the fortress with an optional
        /// simulated tower occupying one cell.</summary>
        /// <param name="extraBlockedX">Simulated tower cell X, or -1.</param>
        /// <param name="extraBlockedY">Simulated tower cell Y, or -1.</param>
        /// <returns>True when all spawns keep a valid route.</returns>
        public bool CanAllSpawnsReachBase(int extraBlockedX = -1, int extraBlockedY = -1)
        {
            for (int i = 0; i < SpawnPoints.Count; i++)
            {
                GridPoint spawn = SpawnPoints[i];
                List<GridPoint> path = TowerPathfinder.FindPath(this, spawn.X, spawn.Y, BaseEntrance.X,
                    BaseEntrance.Y, extraBlockedX, extraBlockedY);
                if (path.Count == 0)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Occupies a buildable cell with a tower and bumps the navigation version.</summary>
        /// <param name="x">Cell X.</param>
        /// <param name="y">Cell Y.</param>
        /// <param name="towerId">Tower runtime id.</param>
        /// <returns>True when occupied.</returns>
        public bool PlaceTower(int x, int y, int towerId)
        {
            GridCell cell = GetCell(x, y);
            if (cell == null || cell.Terrain != TileTerrain.Buildable || cell.Occupied)
            {
                return false;
            }

            cell.Occupied = true;
            cell.TowerId = towerId;
            NavigationVersion++;
            return true;
        }

        /// <summary>Frees a cell when its tower is sold.</summary>
        /// <param name="x">Cell X.</param>
        /// <param name="y">Cell Y.</param>
        /// <param name="towerId">Expected tower id, or -1 to clear any.</param>
        /// <returns>True when a cell was freed.</returns>
        public bool RemoveTower(int x, int y, int towerId = -1)
        {
            GridCell cell = GetCell(x, y);
            if (cell == null || !cell.Occupied || (towerId >= 0 && cell.TowerId != towerId))
            {
                return false;
            }

            cell.Occupied = false;
            cell.TowerId = -1;
            NavigationVersion++;
            return true;
        }

        /// <summary>Finds a grid path from start to goal.</summary>
        /// <param name="startX">Start cell X.</param>
        /// <param name="startY">Start cell Y.</param>
        /// <param name="goalX">Goal cell X.</param>
        /// <param name="goalY">Goal cell Y.</param>
        /// <param name="extraBlockedX">Optional simulated blocked cell X.</param>
        /// <param name="extraBlockedY">Optional simulated blocked cell Y.</param>
        /// <returns>Grid path including endpoints, or empty when unreachable.</returns>
        public List<GridPoint> FindPathCells(int startX, int startY, int goalX, int goalY, int extraBlockedX = -1,
            int extraBlockedY = -1)
        {
            return TowerPathfinder.FindPath(this, startX, startY, goalX, goalY, extraBlockedX, extraBlockedY);
        }

        /// <summary>Finds a world-space waypoint path from a start cell to the fortress entrance.</summary>
        /// <param name="startX">Start cell X.</param>
        /// <param name="startY">Start cell Y.</param>
        /// <returns>Waypoint list (may be empty when unreachable).</returns>
        public List<Vector2F> FindPathToBaseWorld(int startX, int startY)
        {
            List<GridPoint> cells = FindPathCells(startX, startY, BaseEntrance.X, BaseEntrance.Y);
            return ToWorldWaypoints(cells);
        }

        /// <summary>Finds a world-space path from a start cell to the base entrance with a simulated blocked cell.</summary>
        /// <param name="startX">Start cell X.</param>
        /// <param name="startY">Start cell Y.</param>
        /// <param name="extraBlockedX">Simulated blocked X.</param>
        /// <param name="extraBlockedY">Simulated blocked Y.</param>
        /// <returns>Waypoint list.</returns>
        public List<Vector2F> FindPathToBaseWorld(int startX, int startY, int extraBlockedX, int extraBlockedY)
        {
            List<GridPoint> cells = FindPathCells(startX, startY, BaseEntrance.X, BaseEntrance.Y, extraBlockedX,
                extraBlockedY);
            return ToWorldWaypoints(cells);
        }

        /// <summary>
        /// Returns the world waypoints using the specified cells
        /// </summary>
        /// <param name="cells">The cells</param>
        /// <returns>The points</returns>
        private List<Vector2F> ToWorldWaypoints(List<GridPoint> cells)
        {
            List<Vector2F> points = new List<Vector2F>();
            if (cells.Count == 0)
            {
                return points;
            }

            for (int i = 0; i < cells.Count; i++)
            {
                // Collapse straight runs: keep a waypoint only at corners and the endpoint.
                if (i > 0 && i < cells.Count - 1)
                {
                    GridPoint prev = cells[i - 1];
                    GridPoint cur = cells[i];
                    GridPoint next = cells[i + 1];
                    bool sameColumn = prev.X == cur.X && cur.X == next.X;
                    bool sameRow = prev.Y == cur.Y && cur.Y == next.Y;
                    if (sameColumn || sameRow)
                    {
                        continue;
                    }
                }

                points.Add(new Vector2F(CellCenterX(cells[i].X), CellCenterY(cells[i].Y)));
            }

            return points;
        }

        /// <summary>
        /// Builds the layout
        /// </summary>
        /// <exception cref="InvalidOperationException"></exception>
        /// <exception cref="InvalidOperationException">Base entrance cell is not a path cell.</exception>
        /// <exception cref="InvalidOperationException">Tower Defense map layout height mismatch.</exception>
        private void BuildLayout()
        {
            if (Layout.Length != Rows)
            {
                throw new InvalidOperationException("Tower Defense map layout height mismatch.");
            }

            for (int y = 0; y < Rows; y++)
            {
                string row = Layout[y];
                if (row.Length != Columns)
                {
                    throw new InvalidOperationException("Tower Defense map layout width mismatch at row " + y);
                }

                for (int x = 0; x < Columns; x++)
                {
                    char ch = row[x];
                    TileTerrain terrain;
                    switch (ch)
                    {
                        case 'P':
                        case 'S':
                            terrain = TileTerrain.Path;
                            break;
                        case 'W':
                            terrain = TileTerrain.Water;
                            break;
                        case 'R':
                            terrain = TileTerrain.Rock;
                            break;
                        case 'B':
                            terrain = TileTerrain.Buildable;
                            break;
                        case 'H':
                            terrain = TileTerrain.Base;
                            break;
                        case '#':
                            terrain = TileTerrain.Blocked;
                            break;
                        default:
                            terrain = TileTerrain.Grass;
                            break;
                    }

                    bool blocked = terrain == TileTerrain.Grass || terrain == TileTerrain.Water ||
                                   terrain == TileTerrain.Rock || terrain == TileTerrain.Blocked ||
                                   terrain == TileTerrain.Base;
                    GridCell cell = new GridCell
                    {
                        X = x,
                        Y = y,
                        WorldX = OriginX + x * TileSize,
                        WorldY = OriginY + y * TileSize,
                        Terrain = terrain,
                        NavigationBlocked = blocked,
                        IsSpawn = ch == 'S',
                        TowerId = -1
                    };
                    Cells[x, y] = cell;
                    if (ch == 'H')
                    {
                        BaseCells.Add(new GridPoint(x, y));
                    }

                    if (ch == 'S')
                    {
                        SpawnPoints.Add(new GridPoint(x, y));
                    }
                }
            }

            // Stable spawn order: west gate first, north pass second.
            SpawnPoints.Sort((a, b) => a.X == b.X ? a.Y.CompareTo(b.Y) : a.X.CompareTo(b.X));
            for (int i = 0; i < SpawnPoints.Count; i++)
            {
                GridCell cell = Cells[SpawnPoints[i].X, SpawnPoints[i].Y];
                cell.IsSpawn = true;
            }

            // Mark bridge path cells where water lies on both sides of the road.
            for (int y = 0; y < Rows; y++)
            {
                for (int x = 0; x < Columns; x++)
                {
                    GridCell cell = Cells[x, y];
                    if (cell.Terrain != TileTerrain.Path)
                    {
                        continue;
                    }

                    bool waterNorthSouth = IsWater(x, y - 1) && IsWater(x, y + 1);
                    bool waterEastWest = IsWater(x - 1, y) && IsWater(x + 1, y);
                    if (waterNorthSouth || waterEastWest)
                    {
                        cell.IsBridge = true;
                        cell.BridgeVertical = waterEastWest;
                    }
                }
            }

            ComputeBaseBounds();
            BaseEntrance = new GridPoint(24, 7);
            BaseEntrances.Add(BaseEntrance);
            if (!IsInside(BaseEntrance.X, BaseEntrance.Y) ||
                Cells[BaseEntrance.X, BaseEntrance.Y].Terrain != TileTerrain.Path)
            {
                throw new InvalidOperationException("Base entrance cell is not a path cell.");
            }

            BuildDecorations();
        }

        /// <summary>
        /// Ises the water using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <returns>The bool</returns>
        private bool IsWater(int x, int y)
        {
            GridCell neighbor = GetCell(x, y);
            return neighbor != null && neighbor.Terrain == TileTerrain.Water;
        }

        /// <summary>
        /// Computes the base bounds
        /// </summary>
        private void ComputeBaseBounds()
        {
            if (BaseCells.Count == 0)
            {
                return;
            }

            int minX = int.MaxValue;
            int minY = int.MaxValue;
            int maxX = int.MinValue;
            int maxY = int.MinValue;
            for (int i = 0; i < BaseCells.Count; i++)
            {
                GridPoint p = BaseCells[i];
                if (p.X < minX)
                {
                    minX = p.X;
                }

                if (p.Y < minY)
                {
                    minY = p.Y;
                }

                if (p.X > maxX)
                {
                    maxX = p.X;
                }

                if (p.Y > maxY)
                {
                    maxY = p.Y;
                }
            }

            BaseLeft = OriginX + minX * TileSize;
            BaseTop = OriginY + minY * TileSize;
            BaseWidth = (maxX - minX + 1) * TileSize;
            BaseHeight = (maxY - minY + 1) * TileSize;
        }

        /// <summary>
        /// Builds the decorations
        /// </summary>
        private void BuildDecorations()
        {
            uint seed = 0x7A57BA57u;
            for (int y = 0; y < Rows; y++)
            {
                for (int x = 0; x < Columns; x++)
                {
                    GridCell cell = Cells[x, y];
                    uint hash = HashCell(x, y, seed);
                    float cx = CellCenterX(x);
                    float cy = CellCenterY(y);
                    switch (cell.Terrain)
                    {
                        case TileTerrain.Blocked:
                        {
                            bool border = x == 0 || y == 0 || x == Columns - 1 || y == Rows - 1;
                            if (border && hash % 100u < 62u && !cell.IsSpawn)
                            {
                                bool alt = (hash >> 8) % 2u == 0u;
                                _decorations.Add(new MapDecoration
                                {
                                    Resource = alt ? "Decor/tree_1.bmp" : "Decor/tree_2.bmp",
                                    X = cx + ((hash >> 12) % 5u) - 2f,
                                    Y = cy - 5f,
                                    Width = alt ? 24f : 21f,
                                    Height = alt ? 32f : 28f,
                                    Phase = ((hash >> 4) % 628u) / 100f,
                                    Sway = true,
                                    Tag = "tree"
                                });
                            }
                            else if (!border && hash % 100u < 28u && !cell.IsSpawn)
                            {
                                _decorations.Add(new MapDecoration
                                {
                                    Resource = "Decor/rock_2.bmp",
                                    X = cx,
                                    Y = cy + 3f,
                                    Width = 13f,
                                    Height = 11f,
                                    Phase = ((hash >> 4) % 628u) / 100f,
                                    Tag = "rock"
                                });
                            }

                            break;
                        }
                        case TileTerrain.Grass:
                        {
                            int roll = (int) (hash % 100u);
                            if (roll < 16)
                            {
                                bool alt = (hash >> 9) % 2u == 0u;
                                _decorations.Add(new MapDecoration
                                {
                                    Resource = alt ? "Decor/tree_1.bmp" : "Decor/tree_2.bmp",
                                    X = cx + ((hash >> 12) % 5u) - 2f,
                                    Y = cy - 4f,
                                    Width = alt ? 24f : 21f,
                                    Height = alt ? 32f : 28f,
                                    Phase = ((hash >> 4) % 628u) / 100f,
                                    Sway = true,
                                    Tag = "tree"
                                });
                            }
                            else if (roll < 32)
                            {
                                _decorations.Add(new MapDecoration
                                {
                                    Resource = "Decor/bush.bmp",
                                    X = cx,
                                    Y = cy + 2f,
                                    Width = 15f,
                                    Height = 11f,
                                    Phase = ((hash >> 4) % 628u) / 100f,
                                    Tag = "bush"
                                });
                            }
                            else if (roll < 42)
                            {
                                _decorations.Add(new MapDecoration
                                {
                                    Resource = "Decor/stump.bmp",
                                    X = cx,
                                    Y = cy + 2f,
                                    Width = 13f,
                                    Height = 11f,
                                    Phase = ((hash >> 4) % 628u) / 100f,
                                    Tag = "stump"
                                });
                            }
                            else if (roll < 62)
                            {
                                int flower = (int) ((hash >> 10) % 3u) + 1;
                                _decorations.Add(new MapDecoration
                                {
                                    Resource = "Decor/flower_" + flower + ".bmp",
                                    X = cx + ((hash >> 14) % 7u) - 3f,
                                    Y = cy + ((hash >> 17) % 7u) - 3f,
                                    Width = 9f,
                                    Height = 9f,
                                    Phase = ((hash >> 4) % 628u) / 100f,
                                    Tag = "flower"
                                });
                            }

                            break;
                        }
                        case TileTerrain.Rock:
                        {
                            bool alt = (hash >> 5) % 2u == 0u;
                            _decorations.Add(new MapDecoration
                            {
                                Resource = alt ? "Decor/rock_1.bmp" : "Decor/rock_2.bmp",
                                X = cx,
                                Y = cy + 1f,
                                Width = alt ? 18f : 14f,
                                Height = alt ? 14f : 12f,
                                Phase = 0f,
                                Tag = "rock"
                            });
                            break;
                        }
                        case TileTerrain.Water:
                        {
                            int roll = (int) (hash % 100u);
                            if (roll < 18)
                            {
                                _decorations.Add(new MapDecoration
                                {
                                    Resource = "Decor/lilypad.bmp",
                                    X = cx + ((hash >> 8) % 5u) - 2f,
                                    Y = cy + ((hash >> 12) % 5u) - 2f,
                                    Width = 11f,
                                    Height = 7f,
                                    Phase = ((hash >> 4) % 628u) / 100f,
                                    Tag = "lilypad"
                                });
                            }
                            else if (roll < 32)
                            {
                                _decorations.Add(new MapDecoration
                                {
                                    Resource = "Decor/reeds.bmp",
                                    X = cx,
                                    Y = cy + 2f,
                                    Width = 9f,
                                    Height = 15f,
                                    Phase = ((hash >> 4) % 628u) / 100f,
                                    Sway = true,
                                    Tag = "reeds"
                                });
                            }

                            break;
                        }
                    }
                }
            }

            // Stable depth order for decoration rendering.
            _decorations.Sort((a, b) => a.Y == b.Y ? a.X.CompareTo(b.X) : a.Y.CompareTo(b.Y));
        }

        /// <summary>
        /// Hashes the cell using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="seed">The seed</param>
        /// <returns>The value</returns>
        private static uint HashCell(int x, int y, uint seed)
        {
            uint value = seed ^ ((uint) x * 0x9E3779B1u) ^ ((uint) y * 0x85EBCA77u);
            value ^= value >> 15;
            value *= 0xC2B2AE3Du;
            value ^= value >> 13;
            value *= 0x27D4EB2Fu;
            value ^= value >> 16;
            return value;
        }
    }
}
