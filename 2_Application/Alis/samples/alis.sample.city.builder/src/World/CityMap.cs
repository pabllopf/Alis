// --------------------------------------------------------------------------
//  File: CityMap.cs
//  Alis: METROPOLIS - CITY ARCHITECT - isometric city grid, cells and rules
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.Sample.CityBuilder
{
    /// <summary>Configurable urban grid storing terrain, zoning, occupation, roads and infrastructure flags per cell.</summary>
    public sealed class CityMap
    {
        /// <summary>
        /// The city cell
        /// </summary>
        private CityCell[,] _cells = new CityCell[0, 0];

        /// <summary>Initializes an empty map with default dimensions.</summary>
        public CityMap()
        {
            Width = CityConfig.DefaultMapWidth;
            Height = CityConfig.DefaultMapHeight;
            Generate(CityConfig.DefaultSeed, CityConfig.DefaultMapWidth, CityConfig.DefaultMapHeight);
        }

        /// <summary>Gets map width in cells.</summary>
        public int Width { get; private set; }

        /// <summary>Gets map height in cells.</summary>
        public int Height { get; private set; }

        /// <summary>Gets terrain generation seed.</summary>
        public int Seed { get; private set; }

        /// <summary>Gets total cell count.</summary>
        public int CellCount => Width * Height;

        /// <summary>Gets all cells in row-major order.</summary>
        public IEnumerable<CityCell> AllCells
        {
            get
            {
                for (int y = 0; y < Height; y++)
                {
                    for (int x = 0; x < Width; x++)
                    {
                        yield return _cells[x, y];
                    }
                }
            }
        }

        /// <summary>Allocates an empty grid without terrain generation for save restores.</summary>
        public void PrepareEmpty(int seed, int width, int height)
        {
            Seed = seed;
            Width = CityConfig.ClampInt(width, CityConfig.MinMapSize, CityConfig.MaxMapSize);
            Height = CityConfig.ClampInt(height, CityConfig.MinMapSize, CityConfig.MaxMapSize);
            _cells = new CityCell[Width, Height];
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    _cells[x, y] = new CityCell(x, y);
                }
            }
        }

        /// <summary>Generates a deterministic terrain map of configurable size.</summary>
        public void Generate(int seed, int width, int height)
        {
            Seed = seed;
            Width = CityConfig.ClampInt(width, CityConfig.MinMapSize, CityConfig.MaxMapSize);
            Height = CityConfig.ClampInt(height, CityConfig.MinMapSize, CityConfig.MaxMapSize);
            _cells = new CityCell[Width, Height];
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    _cells[x, y] = new CityCell(x, y);
                }
            }

            TerrainManager.Generate(this, seed);
        }

        /// <summary>Returns whether grid coordinates are inside the map.</summary>
        public bool InBounds(int x, int y)
        {
            return x >= 0 && y >= 0 && x < Width && y < Height;
        }

        /// <summary>Gets a cell or null when out of bounds.</summary>
        public CityCell GetCellOrNull(int x, int y)
        {
            return InBounds(x, y) ? _cells[x, y] : null;
        }

        /// <summary>Gets a cell, throwing when out of bounds.</summary>
        public CityCell GetCell(int x, int y)
        {
            if (!InBounds(x, y))
            {
                throw new ArgumentOutOfRangeException("Cell " + x + "," + y + " is outside the map.");
            }

            return _cells[x, y];
        }

        /// <summary>Replaces terrain (also updating base terrain) for tools and tests.</summary>
        public bool SetTerrain(int x, int y, TerrainType terrain)
        {
            CityCell cell = GetCellOrNull(x, y);
            if (cell == null)
            {
                return false;
            }

            cell.Terrain = terrain;
            cell.BaseTerrain = terrain;
            return true;
        }

        /// <summary>Returns whether a footprint is in bounds and entirely land.</summary>
        public bool IsFootprintLand(int originX, int originY, int width, int height)
        {
            if (width <= 0 || height <= 0)
            {
                return false;
            }

            for (int y = originY; y < originY + height; y++)
            {
                for (int x = originX; x < originX + width; x++)
                {
                    CityCell cell = GetCellOrNull(x, y);
                    if (cell == null || !cell.IsLand)
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        /// <summary>Returns whether every cell of a footprint is free for construction.</summary>
        public bool IsFootprintFree(int originX, int originY, int width, int height)
        {
            for (int y = originY; y < originY + height; y++)
            {
                for (int x = originX; x < originX + width; x++)
                {
                    CityCell cell = GetCellOrNull(x, y);
                    if (cell == null || !cell.IsFreeForBuilding)
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        /// <summary>Counts cells by terrain type for statistics/tests.</summary>
        public int CountTerrain(TerrainType terrain)
        {
            int count = 0;
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    if (_cells[x, y].Terrain == terrain)
                    {
                        count++;
                    }
                }
            }

            return count;
        }

        /// <summary>Counts occupied building cells.</summary>
        public int CountOccupiedCells()
        {
            int count = 0;
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    if (_cells[x, y].Occupied)
                    {
                        count++;
                    }
                }
            }

            return count;
        }

        /// <summary>Finds nearest cell matching a predicate within a Chebyshev radius around a footprint.</summary>
        public GridPos FindNearest(int originX, int originY, int width, int height, int radius,
            Func<CityCell, bool> predicate)
        {
            GridPos best = GridPos.None;
            int bestDistance = int.MaxValue;
            for (int y = originY - radius; y < originY + height + radius; y++)
            {
                for (int x = originX - radius; x < originX + width + radius; x++)
                {
                    CityCell cell = GetCellOrNull(x, y);
                    if (cell == null || !predicate(cell))
                    {
                        continue;
                    }

                    int gap = IsoMath.FootprintGap(originX, originY, width, height, x, y, 1, 1);
                    if (gap <= radius)
                    {
                        int centerDistance = Math.Abs(x - originX) + Math.Abs(y - originY);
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

        /// <summary>Counts road cells in the map.</summary>
        public int CountRoadCells()
        {
            int count = 0;
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    if (_cells[x, y].Road != RoadType.None)
                    {
                        count++;
                    }
                }
            }

            return count;
        }
    }
}
