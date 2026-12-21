//  --------------------------------------------------------------------------
//  File:SpatialGrid.cs
//  Reusable uniform-grid broadphase for separation, target queries and auras (F4-92)
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Numerics;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>Reusable uniform spatial hash over the map. Buckets are cleared without allocating.</summary>
    public sealed class SpatialGrid
    {
        private readonly float _cellSize;
        private readonly int _columns;
        private readonly int _rows;
        private readonly List<int>[] _buckets;
        private readonly int[] _stamp;
        private int _currentStamp;

        /// <summary>Creates a grid covering a map of the given size in tiles.</summary>
        /// <param name="mapWidth">Map width in tiles.</param>
        /// <param name="mapHeight">Map height in tiles.</param>
        /// <param name="cellSize">Cell size in tiles.</param>
        public SpatialGrid(int mapWidth, int mapHeight, float cellSize)
        {
            _cellSize = MathF.Max(0.25f, cellSize);
            _columns = Math.Max(1, (int) MathF.Ceiling(mapWidth / _cellSize));
            _rows = Math.Max(1, (int) MathF.Ceiling(mapHeight / _cellSize));
            _buckets = new List<int>[_columns * _rows];
            for (int i = 0; i < _buckets.Length; i++)
            {
                _buckets[i] = new List<int>(4);
            }

            _stamp = new int[_columns * _rows];
        }

        /// <summary>Clears every bucket before a rebuild.</summary>
        public void Clear()
        {
            for (int i = 0; i < _buckets.Length; i++)
            {
                _buckets[i].Clear();
            }
        }

        /// <summary>Inserts an entity id at a simulation position.</summary>
        /// <param name="id">Entity id.</param>
        /// <param name="position">Position in tiles.</param>
        public void Insert(int id, Vector2 position)
        {
            int col = Math.Clamp((int) MathF.Floor(position.X / _cellSize), 0, _columns - 1);
            int row = Math.Clamp((int) MathF.Floor(position.Y / _cellSize), 0, _rows - 1);
            _buckets[row * _columns + col].Add(id);
        }

        /// <summary>Collects all entity ids within a square radius of the query centre.</summary>
        /// <param name="center">Query centre.</param>
        /// <param name="radius">Search radius in tiles (cell bounds are expanded conservatively).</param>
        /// <param name="results">Receives matching ids (cleared first).</param>
        public void Query(Vector2 center, float radius, List<int> results)
        {
            results.Clear();
            int minCol = Math.Clamp((int) MathF.Floor((center.X - radius) / _cellSize), 0, _columns - 1);
            int maxCol = Math.Clamp((int) MathF.Floor((center.X + radius) / _cellSize), 0, _columns - 1);
            int minRow = Math.Clamp((int) MathF.Floor((center.Y - radius) / _cellSize), 0, _rows - 1);
            int maxRow = Math.Clamp((int) MathF.Floor((center.Y + radius) / _cellSize), 0, _rows - 1);
            _currentStamp++;
            int stamp = _currentStamp;
            for (int row = minRow; row <= maxRow; row++)
            {
                int rowOffset = row * _columns;
                for (int col = minCol; col <= maxCol; col++)
                {
                    int index = rowOffset + col;
                    if (_stamp[index] == stamp)
                    {
                        continue;
                    }

                    _stamp[index] = stamp;
                    List<int> bucket = _buckets[index];
                    for (int i = 0; i < bucket.Count; i++)
                    {
                        results.Add(bucket[i]);
                    }
                }
            }
        }

        /// <summary>Number of grid cells across the map.</summary>
        public int Columns => _columns;

        /// <summary>Number of grid rows across the map.</summary>
        public int Rows => _rows;
    }
}
