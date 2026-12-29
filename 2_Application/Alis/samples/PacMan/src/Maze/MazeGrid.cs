// --------------------------------------------------------------------------
//  File:MazeGrid.cs
//  Alis: PAC-MAN THE MAZE MASTER - grid cell model, movement connections, tunnels and collectibles
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.PacMan
{
    public enum CellType { Wall = 0, Empty = 1, Pellet = 2, PowerPellet = 3, Spawn = 4, GhostHouse = 5, GhostDoor = 6, Tunnel = 7, Special = 8 }

    /// <summary>A single maze tile with data-driven type, movement connections, pellet state and occupancy state.</summary>
    public sealed class MazeCell
    {
        public int X;
        public int Y;
        public CellType Type;
        public byte PacConnections;
        public byte GhostConnections;
        public bool PelletCollected;
        public bool Occupied;
        public bool IsWalkableForPac => Type != CellType.Wall && Type != CellType.GhostHouse && Type != CellType.GhostDoor;
        public bool IsWalkableForGhost => Type != CellType.Wall;
        public bool IsHouseCell => Type == CellType.GhostHouse || Type == CellType.GhostDoor;
        public bool HasActivePellet => (Type == CellType.Pellet || Type == CellType.PowerPellet) && !PelletCollected;
    }

    /// <summary>Maze rules and state independent of rendering. X coordinates wrap through the tunnel row.</summary>
    public sealed class MazeGrid
    {
        public const int Width = MazeCatalog.Width;
        public const int Height = MazeCatalog.Height;
        public const int CellCount = Width * Height;

        private readonly MazeCell[] _cells;
        public MazeVariant Variant { get; private set; }
        public MazeCell[] Cells => _cells;
        public int PelletsRemaining { get; private set; }
        public int PowerPelletsRemaining { get; private set; }
        public int DotsEaten { get; private set; }
        public int TotalPellets { get; private set; }
        public int PowerPelletTotal { get; private set; }
        public TilePoint PacStart { get; private set; }
        public TilePoint FruitSpawn { get; private set; }
        public TilePoint GhostExit { get; private set; }
        public TilePoint GhostHome { get; private set; }
        public readonly TilePoint[] GhostStarts = new TilePoint[4];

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

        public static int WrapX(int x) => ((x % Width) + Width) % Width;
        public static int Index(int x, int y) => y * Width + WrapX(x);
        public static bool InBoundsY(int y) => y >= 0 && y < Height;

        public MazeCell CellAt(int x, int y)
        {
            if (y < 0 || y >= Height) return null;
            return _cells[y * Width + WrapX(x)];
        }

        public CellType TypeAt(int x, int y)
        {
            MazeCell cell = CellAt(x, y);
            return cell == null ? CellType.Wall : cell.Type;
        }

        public bool IsTunnel(int x, int y)
        {
            MazeCell cell = CellAt(x, y);
            return cell != null && cell.Type == CellType.Tunnel;
        }

        public bool IsPacWalkable(int x, int y)
        {
            MazeCell cell = CellAt(x, y);
            return cell != null && cell.IsWalkableForPac;
        }

        public bool IsGhostWalkable(int x, int y, bool allowHouse)
        {
            MazeCell cell = CellAt(x, y);
            if (cell == null || !cell.IsWalkableForGhost) return false;
            return allowHouse || !cell.IsHouseCell;
        }

        public bool CanMovePac(int x, int y, Direction dir)
        {
            if (dir == Direction.None) return false;
            MazeCell cell = CellAt(x, y);
            return cell != null && cell.IsWalkableForPac && (cell.PacConnections & (1 << (int)dir)) != 0;
        }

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

        public void ClearOccupancy()
        {
            for (int i = 0; i < _cells.Length; i++) _cells[i].Occupied = false;
        }

        public void MarkOccupied(int x, int y)
        {
            MazeCell cell = CellAt(x, y);
            if (cell != null) cell.Occupied = true;
        }

        public bool IsOccupied(int x, int y)
        {
            MazeCell cell = CellAt(x, y);
            return cell != null && cell.Occupied;
        }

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
