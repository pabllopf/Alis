// --------------------------------------------------------------------------
//  File:MazeGrid.cs
//  Alis: PAC-MAN THE MAZE MASTER - grid cell model, movement connections, tunnels and collectibles
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.PacMan
{
    /// <summary>
    /// The cell type enum
    /// </summary>
    public enum CellType { /// <summary>
/// The wall cell type
/// </summary>
Wall = 0, /// <summary>
/// The empty cell type
/// </summary>
Empty = 1, /// <summary>
/// The pellet cell type
/// </summary>
Pellet = 2, /// <summary>
/// The power pellet cell type
/// </summary>
PowerPellet = 3, /// <summary>
/// The spawn cell type
/// </summary>
Spawn = 4, /// <summary>
/// The ghost house cell type
/// </summary>
GhostHouse = 5, /// <summary>
/// The ghost door cell type
/// </summary>
GhostDoor = 6, /// <summary>
/// The tunnel cell type
/// </summary>
Tunnel = 7, /// <summary>
/// The special cell type
/// </summary>
Special = 8 }

    /// <summary>A single maze tile with data-driven type, movement connections, pellet state and occupancy state.</summary>
    public sealed class MazeCell
    {
        /// <summary>
        /// The 
        /// </summary>
        public int X;
        /// <summary>
        /// The 
        /// </summary>
        public int Y;
        /// <summary>
        /// The type
        /// </summary>
        public CellType Type;
        /// <summary>
        /// The pac connections
        /// </summary>
        public byte PacConnections;
        /// <summary>
        /// The ghost connections
        /// </summary>
        public byte GhostConnections;
        /// <summary>
        /// The pellet collected
        /// </summary>
        public bool PelletCollected;
        /// <summary>
        /// The occupied
        /// </summary>
        public bool Occupied;
        /// <summary>
        /// Gets the value of the is walkable for pac
        /// </summary>
        public bool IsWalkableForPac => Type != CellType.Wall && Type != CellType.GhostHouse && Type != CellType.GhostDoor;
        /// <summary>
        /// Gets the value of the is walkable for ghost
        /// </summary>
        public bool IsWalkableForGhost => Type != CellType.Wall;
        /// <summary>
        /// Gets the value of the is house cell
        /// </summary>
        public bool IsHouseCell => Type == CellType.GhostHouse || Type == CellType.GhostDoor;
        /// <summary>
        /// Gets the value of the has active pellet
        /// </summary>
        public bool HasActivePellet => (Type == CellType.Pellet || Type == CellType.PowerPellet) && !PelletCollected;
    }

    /// <summary>Maze rules and state independent of rendering. X coordinates wrap through the tunnel row.</summary>
    public sealed class MazeGrid
    {
        /// <summary>
        /// The width
        /// </summary>
        public const int Width = MazeCatalog.Width;
        /// <summary>
        /// The height
        /// </summary>
        public const int Height = MazeCatalog.Height;
        /// <summary>
        /// The height
        /// </summary>
        public const int CellCount = Width * Height;

        /// <summary>
        /// The cells
        /// </summary>
        private readonly MazeCell[] _cells;
        /// <summary>
        /// Gets or sets the value of the variant
        /// </summary>
        public MazeVariant Variant { get; private set; }
        /// <summary>
        /// Gets the value of the cells
        /// </summary>
        public MazeCell[] Cells => _cells;
        /// <summary>
        /// Gets or sets the value of the pellets remaining
        /// </summary>
        public int PelletsRemaining { get; private set; }
        /// <summary>
        /// Gets or sets the value of the power pellets remaining
        /// </summary>
        public int PowerPelletsRemaining { get; private set; }
        /// <summary>
        /// Gets or sets the value of the dots eaten
        /// </summary>
        public int DotsEaten { get; private set; }
        /// <summary>
        /// Gets or sets the value of the total pellets
        /// </summary>
        public int TotalPellets { get; private set; }
        /// <summary>
        /// Gets or sets the value of the power pellet total
        /// </summary>
        public int PowerPelletTotal { get; private set; }
        /// <summary>
        /// Gets or sets the value of the pac start
        /// </summary>
        public TilePoint PacStart { get; private set; }
        /// <summary>
        /// Gets or sets the value of the fruit spawn
        /// </summary>
        public TilePoint FruitSpawn { get; private set; }
        /// <summary>
        /// Gets or sets the value of the ghost exit
        /// </summary>
        public TilePoint GhostExit { get; private set; }
        /// <summary>
        /// Gets or sets the value of the ghost home
        /// </summary>
        public TilePoint GhostHome { get; private set; }
        /// <summary>
        /// The tile point
        /// </summary>
        public readonly TilePoint[] GhostStarts = new TilePoint[4];

        /// <summary>
        /// Initializes a new instance of the <see cref="MazeGrid"/> class
        /// </summary>
        /// <param name="variant">The variant</param>
        /// <exception cref="InvalidOperationException"></exception>
        /// <exception cref="InvalidOperationException">Ghost exit tile is a wall.</exception>
        /// <exception cref="InvalidOperationException">Ghost home tile is not inside the ghost house.</exception>
        /// <exception cref="InvalidOperationException">Maze has no Pac-Man spawn cell.</exception>
        /// <exception cref="InvalidOperationException">Maze layout height mismatch.</exception>
        public MazeGrid(MazeVariant variant)
        {
            Variant = variant;
            _cells = new MazeCell[CellCount];
            string[] rows = MazeCatalog.LayoutRows(variant);
            if (rows.Length != Height) throw new InvalidOperationException("Maze layout height mismatch.");
            int spawnIndex = -1;
            for (int y = 0; y < Height; y++)
            {
                string row = rows[y];
                if (row.Length != Width) throw new InvalidOperationException("Maze row " + y + " has width " + row.Length + " instead of " + Width + ".");
                for (int x = 0; x < Width; x++)
                {
                    MazeCell cell = new MazeCell { X = x, Y = y, Type = ParseType(row[x]) };
                    _cells[y * Width + x] = cell;
                    if (cell.Type == CellType.Pellet || cell.Type == CellType.PowerPellet) { TotalPellets++; if (cell.Type == CellType.PowerPellet) PowerPelletTotal++; }
                    if (cell.Type == CellType.Spawn) spawnIndex = y * Width + x;
                    else if (cell.Type == CellType.Special) FruitSpawn = new TilePoint(x, y);
                }
            }
            if (spawnIndex < 0) throw new InvalidOperationException("Maze has no Pac-Man spawn cell.");
            PacStart = new TilePoint(spawnIndex % Width, spawnIndex / Width);
            GhostExit = new TilePoint(13, 11);
            GhostHome = new TilePoint(13, 14);
            GhostStarts[0] = GhostExit;
            GhostStarts[1] = new TilePoint(13, 14);
            GhostStarts[2] = new TilePoint(11, 14);
            GhostStarts[3] = new TilePoint(16, 14);
            if (CellAt(GhostExit.X, GhostExit.Y).Type == CellType.Wall) throw new InvalidOperationException("Ghost exit tile is a wall.");
            if (CellAt(GhostHome.X, GhostHome.Y).Type != CellType.GhostHouse) throw new InvalidOperationException("Ghost home tile is not inside the ghost house.");
            PelletsRemaining = TotalPellets;
            PowerPelletsRemaining = PowerPelletTotal;
            BuildConnections();
        }

        /// <summary>
        /// Parses the type using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <returns>The cell type</returns>
        private static CellType ParseType(char c)
        {
            switch (c)
            {
                case '#': return CellType.Wall;
                case '.': return CellType.Pellet;
                case 'o': return CellType.PowerPellet;
                case 'S': return CellType.Spawn;
                case 'H': return CellType.GhostHouse;
                case '-': return CellType.GhostDoor;
                case 'T': return CellType.Tunnel;
                case '*': return CellType.Special;
                default: return CellType.Empty;
            }
        }

        /// <summary>
        /// Builds the connections
        /// </summary>
        private void BuildConnections()
        {
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    MazeCell cell = CellAt(x, y);
                    if (!cell.IsWalkableForPac && !cell.IsWalkableForGhost) continue;
                    byte pac = 0, ghost = 0;
                    for (int d = 0; d < 4; d++)
                    {
                        Direction dir = (Direction)d;
                        int nx = WrapX(x + DirectionUtil.DXOf(dir));
                        int ny = y + DirectionUtil.DYOf(dir);
                        if (ny < 0 || ny >= Height) continue;
                        MazeCell neighbor = CellAt(nx, ny);
                        if (cell.IsWalkableForPac && neighbor.IsWalkableForPac) pac |= (byte)(1 << d);
                        if (cell.IsWalkableForGhost && neighbor.IsWalkableForGhost) ghost |= (byte)(1 << d);
                    }
                    cell.PacConnections = pac;
                    cell.GhostConnections = ghost;
                }
            }
        }

        /// <summary>
        /// Wraps the x using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <returns>The int</returns>
        public static int WrapX(int x) => ((x % Width) + Width) % Width;
        /// <summary>
        /// Indexes the x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <returns>The int</returns>
        public static int Index(int x, int y) => y * Width + WrapX(x);
        /// <summary>
        /// Ins the bounds y using the specified y
        /// </summary>
        /// <param name="y">The </param>
        /// <returns>The bool</returns>
        public static bool InBoundsY(int y) => y >= 0 && y < Height;

        /// <summary>
        /// Cells the at using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <returns>The maze cell</returns>
        public MazeCell CellAt(int x, int y)
        {
            if (y < 0 || y >= Height) return null;
            return _cells[y * Width + WrapX(x)];
        }

        /// <summary>
        /// Types the at using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <returns>The cell type</returns>
        public CellType TypeAt(int x, int y)
        {
            MazeCell cell = CellAt(x, y);
            return cell == null ? CellType.Wall : cell.Type;
        }

        /// <summary>
        /// Ises the tunnel using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <returns>The bool</returns>
        public bool IsTunnel(int x, int y)
        {
            MazeCell cell = CellAt(x, y);
            return cell != null && cell.Type == CellType.Tunnel;
        }

        /// <summary>
        /// Ises the pac walkable using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <returns>The bool</returns>
        public bool IsPacWalkable(int x, int y)
        {
            MazeCell cell = CellAt(x, y);
            return cell != null && cell.IsWalkableForPac;
        }

        /// <summary>
        /// Ises the ghost walkable using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="allowHouse">The allow house</param>
        /// <returns>The bool</returns>
        public bool IsGhostWalkable(int x, int y, bool allowHouse)
        {
            MazeCell cell = CellAt(x, y);
            if (cell == null || !cell.IsWalkableForGhost) return false;
            return allowHouse || !cell.IsHouseCell;
        }

        /// <summary>
        /// Cans the move pac using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="dir">The dir</param>
        /// <returns>The bool</returns>
        public bool CanMovePac(int x, int y, Direction dir)
        {
            if (dir == Direction.None) return false;
            MazeCell cell = CellAt(x, y);
            return cell != null && cell.IsWalkableForPac && (cell.PacConnections & (1 << (int)dir)) != 0;
        }

        /// <summary>
        /// Cans the move ghost using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="dir">The dir</param>
        /// <param name="allowHouse">The allow house</param>
        /// <returns>The bool</returns>
        public bool CanMoveGhost(int x, int y, Direction dir, bool allowHouse)
        {
            if (dir == Direction.None) return false;
            MazeCell cell = CellAt(x, y);
            if (cell == null || !cell.IsWalkableForGhost || (cell.GhostConnections & (1 << (int)dir)) == 0) return false;
            int nx = WrapX(x + DirectionUtil.DXOf(dir));
            int ny = y + DirectionUtil.DYOf(dir);
            MazeCell neighbor = CellAt(nx, ny);
            if (neighbor == null || !neighbor.IsWalkableForGhost) return false;
            if (!allowHouse && neighbor.IsHouseCell) return false;
            return true;
        }

        /// <summary>Attempts to collect an active pellet at a tile; returns true exactly once per pellet.</summary>
        public bool TryCollectPellet(int x, int y, out CellType collected)
        {
            collected = CellType.Empty;
            MazeCell cell = CellAt(x, y);
            if (cell == null || !cell.HasActivePellet) return false;
            collected = cell.Type;
            cell.PelletCollected = true;
            PelletsRemaining--;
            if (cell.Type == CellType.PowerPellet) PowerPelletsRemaining--;
            DotsEaten++;
            return true;
        }

        /// <summary>Clears every collected pellet state without rebuilding geometry.</summary>
        public void ResetPellets()
        {
            PelletsRemaining = 0;
            PowerPelletsRemaining = 0;
            DotsEaten = 0;
            for (int i = 0; i < _cells.Length; i++)
            {
                MazeCell cell = _cells[i];
                cell.PelletCollected = false;
                cell.Occupied = false;
                if (cell.Type == CellType.Pellet || cell.Type == CellType.PowerPellet) { PelletsRemaining++; if (cell.Type == CellType.PowerPellet) PowerPelletsRemaining++; }
            }
        }

        /// <summary>
        /// Clears the occupancy
        /// </summary>
        public void ClearOccupancy()
        {
            for (int i = 0; i < _cells.Length; i++) _cells[i].Occupied = false;
        }

        /// <summary>
        /// Marks the occupied using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        public void MarkOccupied(int x, int y)
        {
            MazeCell cell = CellAt(x, y);
            if (cell != null) cell.Occupied = true;
        }

        /// <summary>
        /// Ises the occupied using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <returns>The bool</returns>
        public bool IsOccupied(int x, int y)
        {
            MazeCell cell = CellAt(x, y);
            return cell != null && cell.Occupied;
        }

        /// <summary>
        /// Clones this instance
        /// </summary>
        /// <returns>The copy</returns>
        public MazeGrid Clone()
        {
            MazeGrid copy = new MazeGrid(Variant);
            for (int i = 0; i < _cells.Length; i++)
            {
                copy._cells[i].PelletCollected = _cells[i].PelletCollected;
                copy._cells[i].Occupied = _cells[i].Occupied;
            }
            copy.PelletsRemaining = PelletsRemaining;
            copy.PowerPelletsRemaining = PowerPelletsRemaining;
            copy.DotsEaten = DotsEaten;
            return copy;
        }
    }
}
