using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.App.Engine.Engine2D
{
    /// <summary>Options controlling deterministic grid A* queries.</summary>
    public sealed class SceneNavPathOptions
    {
        /// <summary>Gets or sets whether diagonal moves are allowed.</summary>
        public bool AllowDiagonal { get; set; } = true;

        /// <summary>Gets or sets whether a diagonal move may cut past a blocked cardinal cell.</summary>
        public bool PreventCornerCutting { get; set; } = true;

        /// <summary>Gets or sets the heuristic weight in (0, 1]; values above 1 are rejected as inadmissible.</summary>
        public float HeuristicWeight { get; set; } = 1f;

        /// <summary>Gets or sets the maximum expanded node budget.</summary>
        public int MaxExpansions { get; set; } = 20000;

        /// <summary>Gets or sets whether a partial path to the closest reached node is allowed.</summary>
        public bool AllowPartial { get; set; }
    }

    /// <summary>Result of a grid path query including cost, version and partial/failure diagnostics.</summary>
    public sealed class SceneNavPath
    {
        /// <summary>Gets or sets whether a full path was found.</summary>
        public bool Success { get; set; }

        /// <summary>Gets or sets whether a partial path was returned instead of failing.</summary>
        public bool Partial { get; set; }

        /// <summary>Gets the world-space waypoints from start to goal (or partial end).</summary>
        public List<Vector2F> Points { get; } = new List<Vector2F>();

        /// <summary>Gets the grid cells matching <see cref="Points" />.</summary>
        public List<(int X, int Y)> Cells { get; } = new List<(int X, int Y)>();

        /// <summary>Gets the accumulated path cost.</summary>
        public float Cost { get; set; }

        /// <summary>Gets the grid version this path was computed against.</summary>
        public int Version { get; set; }

        /// <summary>Gets the number of expanded nodes.</summary>
        public int ExpandedNodes { get; set; }

        /// <summary>Gets the failure reason, empty on success.</summary>
        public string Error { get; set; } = string.Empty;
    }

    /// <summary>
    ///     Deterministic grid navigation map with per-cell costs, optional tilemap builder, obstacle updates,
    ///     versioning and bounded A* path queries.
    /// </summary>
    public sealed class SceneNavGrid
    {
        /// <summary>
        /// The blocked
        /// </summary>
        private readonly bool[] _blocked;
        /// <summary>
        /// The cost
        /// </summary>
        private readonly float[] _cost;
        /// <summary>Maximum cell count accepted for a grid to avoid overflow and runaway memory.</summary>
        private const int MaxGridCells = 16 * 1024 * 1024;
        /// <summary>Reusable A* score buffers for this grid.</summary>
        private float[] _gScore;
        /// <summary>Reusable A* heuristic buffers for this grid.</summary>
        private float[] _hScore;
        /// <summary>Reusable A* parent index buffers for this grid.</summary>
        private int[] _cameFrom;
        /// <summary>Reusable A* closed-set buffers for this grid.</summary>
        private bool[] _closed;
        /// <summary>Reusable open heap for A* queries.</summary>
        private MinHeap _heap;
        /// <summary>Reusable path reconstruction scratch list.</summary>
        private readonly List<int> _indicesScratch = new List<int>();
        /// <summary>Lowest cell traversal cost currently present in the grid.</summary>
        private float _minCost = 1f;

        /// <summary>Initializes an open rectangular grid.</summary>
        public SceneNavGrid(int width, int height, float cellSize = 1f, float originX = 0f, float originY = 0f)
        {
            if (width <= 0 || height <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(width), "Grid dimensions must be positive.");
            }

            long totalCells = (long)width * height;
            if (totalCells > MaxGridCells)
            {
                throw new ArgumentOutOfRangeException(nameof(width), "Grid dimensions exceed the supported cell limit.");
            }

            Width = width;
            Height = height;
            CellSize = cellSize > 0.0001f ? cellSize : 1f;
            OriginX = originX;
            OriginY = originY;
            int count = (int)totalCells;
            _blocked = new bool[count];
            _cost = new float[count];
            for (int i = 0; i < _cost.Length; i++)
            {
                _cost[i] = 1f;
            }
        }

        /// <summary>Gets the grid width in cells.</summary>
        public int Width { get; }

        /// <summary>Gets the grid height in cells.</summary>
        public int Height { get; }

        /// <summary>Gets the world-space cell size.</summary>
        public float CellSize { get; }

        /// <summary>Gets the world-space X origin of the grid.</summary>
        public float OriginX { get; }

        /// <summary>Gets the world-space Y origin of the grid.</summary>
        public float OriginY { get; }

        /// <summary>Gets the content revision incremented by obstacle or cost updates.</summary>
        public int Version { get; private set; }

        /// <summary>Gets the source tilemap for tilemap-derived grids, or null.</summary>
        public TileMap SourceMap { get; private set; }

        /// <summary>Gets the source map cell X origin for tilemap-derived grids.</summary>
        public int MapOriginX { get; private set; }

        /// <summary>Gets the source map cell Y origin for tilemap-derived grids.</summary>
        public int MapOriginY { get; private set; }

        /// <summary>Gets whether coordinates are inside the grid.</summary>
        public bool InBounds(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;

        /// <summary>Gets whether a cell is blocked; out-of-bounds cells are blocked.</summary>
        public bool IsBlocked(int x, int y) => !InBounds(x, y) || _blocked[y * Width + x];

        /// <summary>Gets the traversal cost multiplier for a cell.</summary>
        public float GetCost(int x, int y) => InBounds(x, y) ? EngineMathF.Max(0.0001f, _cost[y * Width + x]) : float.PositiveInfinity;

        /// <summary>Marks a cell blocked or open and increments the version on change.</summary>
        public bool SetBlocked(int x, int y, bool blocked)
        {
            if (!InBounds(x, y))
            {
                return false;
            }

            int index = y * Width + x;
            if (_blocked[index] == blocked)
            {
                return false;
            }

            _blocked[index] = blocked;
            Version++;
            return true;
        }

        /// <summary>Sets a positive traversal cost multiplier and increments the version on change.</summary>
        public bool SetCost(int x, int y, float cost)
        {
            if (!InBounds(x, y))
            {
                return false;
            }

            float safe = float.IsNaN(cost) || cost <= 0f ? 1f : cost;
            int index = y * Width + x;
            if (EngineMathF.Abs(_cost[index] - safe) < 0.00001f)
            {
                return false;
            }

            float previous = _cost[index];
            _cost[index] = safe;
            if (safe < _minCost)
            {
                _minCost = safe;
            }
            else if (previous <= _minCost + 0.00001f && safe > previous)
            {
                RecomputeMinCost();
            }

            Version++;
            return true;
        }

        /// <summary>Recomputes the lowest traversal cost after raising the previous minimum cell.</summary>
        private void RecomputeMinCost()
        {
            float min = float.PositiveInfinity;
            for (int i = 0; i < _cost.Length; i++)
            {
                if (_cost[i] < min)
                {
                    min = _cost[i];
                }
            }

            _minCost = float.IsInfinity(min) || min <= 0f ? 1f : min;
        }

        /// <summary>Returns the world-space center of a cell.</summary>        /// <summary>Returns the world-space center of a cell.</summary>
        public Vector2F CellToWorldCenter(int x, int y)
        {
            if (SourceMap != null)
            {
                return SourceMap.CellToWorldCenter(MapOriginX + x, MapOriginY + y);
            }

            return new Vector2F(OriginX + (x + 0.5f) * CellSize, OriginY + (y + 0.5f) * CellSize);
        }

        /// <summary>Converts a world position to a grid cell.</summary>
        public (int X, int Y) WorldToCell(Vector2F world)
        {
            if (SourceMap != null)
            {
                SourceMap.WorldToCell(world, out int mapX, out int mapY);
                return (mapX - MapOriginX, mapY - MapOriginY);
            }

            return ((int)EngineMathF.Floor((world.X - OriginX) / CellSize),
                (int)EngineMathF.Floor((world.Y - OriginY) / CellSize));
        }

        /// <summary>Builds a navigation grid from a tilemap layer, blocking solids/one-way tiles and optional agent radius.</summary>
        public static bool TryBuildFromTileMap(TileMap map, int layerIndex, out SceneNavGrid grid, out string error,
            int agentRadiusCells = 0)
        {
            grid = null;
            error = string.Empty;
            if (map == null || map.TileSet == null)
            {
                error = "Tilemap is null or has no tileset.";
                return false;
            }

            TileLayer layer = map.GetLayer(layerIndex);
            if (layer == null)
            {
                error = "Tilemap layer not found: " + layerIndex;
                return false;
            }

            if (layer.ChunkCount == 0)
            {
                error = "Tilemap layer has no tiles to navigate.";
                return false;
            }

            long minX = int.MaxValue;
            long minY = int.MaxValue;
            long maxX = int.MinValue;
            long maxY = int.MinValue;
            int chunkSize = map.EffectiveChunkSize;
            foreach (TileChunk chunk in layer.LoadedChunks)
            {
                long chunkMinX = (long)chunk.X * chunkSize;
                long chunkMinY = (long)chunk.Y * chunkSize;
                if (chunkMinX < minX)
                {
                    minX = chunkMinX;
                }

                if (chunkMinY < minY)
                {
                    minY = chunkMinY;
                }

                if (chunkMinX + chunkSize - 1 > maxX)
                {
                    maxX = chunkMinX + chunkSize - 1;
                }

                if (chunkMinY + chunkSize - 1 > maxY)
                {
                    maxY = chunkMinY + chunkSize - 1;
                }
            }

            long widthLong = maxX - minX + 1;
            long heightLong = maxY - minY + 1;
            if (widthLong <= 0 || heightLong <= 0 || widthLong > MaxGridCells || heightLong > MaxGridCells ||
                widthLong * heightLong > MaxGridCells ||
                minX < int.MinValue || minY < int.MinValue || maxX > int.MaxValue || maxY > int.MaxValue)
            {
                error = "Tilemap bounds exceed the supported navigation grid size.";
                return false;
            }

            int width = (int)widthLong;
            int height = (int)heightLong;
            int mapMinX = (int)minX;
            int mapMinY = (int)minY;
            SceneNavGrid result = new SceneNavGrid(width, height, map.TileSet.TileWidth > 0 ? map.TileSet.TileWidth : 1f)
            {
                SourceMap = map,
                MapOriginX = mapMinX,
                MapOriginY = mapMinY
            };
            bool[] rawBlocked = new bool[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    TileCell cell = map.GetTile(layerIndex, mapMinX + x, mapMinY + y);
                    if (cell.IsEmpty)
                    {
                        continue;
                    }

                    TileDefinition definition = map.TileSet.GetDefinition(cell.TileId);
                    if (definition != null && (definition.Solid || definition.OneWay))
                    {
                        rawBlocked[y * width + x] = true;
                    }

                    if (definition != null && definition.Data != null && definition.Data.Cost > 1)
                    {
                        result._cost[y * width + x] = definition.Data.Cost;
                    }
                }
            }

            int radius = EngineMath.Max(0, agentRadiusCells);
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    bool blocked = false;
                    for (int dy = -radius; dy <= radius && !blocked; dy++)
                    {
                        for (int dx = -radius; dx <= radius; dx++)
                        {
                            int sx = x + dx;
                            int sy = y + dy;
                            if (sx < 0 || sy < 0 || sx >= width || sy >= height)
                            {
                                blocked = radius > 0;
                                break;
                            }

                            if (rawBlocked[sy * width + sx])
                            {
                                blocked = true;
                                break;
                            }
                        }
                    }

                    result._blocked[y * width + x] = blocked;
                }
            }

            grid = result;
            return true;
        }

        /// <summary>Runs deterministic 4/8-connected A* with cost, corner-cutting policy, budget and versioning.</summary>
        public bool TryFindPath(int startX, int startY, int goalX, int goalY, SceneNavPathOptions options,
            out SceneNavPath path, out string error)
        {
            options ??= new SceneNavPathOptions();
            path = new SceneNavPath { Version = Version };
            error = string.Empty;
            if (options.MaxExpansions <= 0)
            {
                error = "MaxExpansions must be positive.";
                path.Error = error;
                return false;
            }

            if (float.IsNaN(options.HeuristicWeight) || options.HeuristicWeight <= 0f ||
                options.HeuristicWeight > 1.000001f)
            {
                error = "HeuristicWeight must be in (0, 1] to keep the heuristic admissible.";
                path.Error = error;
                return false;
            }

            if (!ValidateCell(startX, startY, "start", path, ref error) ||
                !InBounds(goalX, goalY) || IsBlocked(goalX, goalY))
            {
                if (options.AllowPartial && InBounds(startX, startY) && !IsBlocked(startX, startY))
                {
                    return BuildPathResult(this, startX, startY, startX, startY, options, path, out error);
                }

                if (string.IsNullOrEmpty(error))
                {
                    error = !InBounds(goalX, goalY) ? "Goal cell is outside the grid." : "Goal cell is blocked.";
                }

                path.Error = error;
                return false;
            }

            int count = Width * Height;
            EnsureSearchBuffers(count);
            float[] gScore = _gScore;
            float[] hScore = _hScore;
            int[] cameFrom = _cameFrom;
            bool[] closed = _closed;
            for (int i = 0; i < count; i++)
            {
                gScore[i] = float.PositiveInfinity;
                hScore[i] = float.PositiveInfinity;
                cameFrom[i] = -1;
                closed[i] = false;
            }

            int startIndex = startY * Width + startX;
            int goalIndex = goalY * Width + goalX;
            gScore[startIndex] = 0f;
            hScore[startIndex] = Heuristic(startX, startY, goalX, goalY, options);
            MinHeap heap = _heap;
            heap.Reset();
            heap.Push(startIndex, gScore[startIndex] + hScore[startIndex], hScore[startIndex], startY, startX);
            int expanded = 0;
            int bestIndex = startIndex;
            float bestHeuristic = hScore[startIndex];
            bool found = false;

            while (heap.Count > 0)
            {
                HeapNode node = heap.Pop();
                int currentIndex = node.Index;
                if (closed[currentIndex])
                {
                    continue;
                }

                if (currentIndex == goalIndex)
                {
                    found = true;
                    break;
                }

                if (expanded >= options.MaxExpansions)
                {
                    error = "A* expansion budget exceeded (" + options.MaxExpansions + ").";
                    break;
                }

                closed[currentIndex] = true;
                expanded++;
                int cx = currentIndex % Width;
                int cy = currentIndex / Width;
                if (hScore[currentIndex] < bestHeuristic - 0.00001f)
                {
                    bestHeuristic = hScore[currentIndex];
                    bestIndex = currentIndex;
                }

                for (int direction = 0; direction < 8; direction++)
                {
                    int dx = DirectionX(direction);
                    int dy = DirectionY(direction);
                    bool diagonal = dx != 0 && dy != 0;
                    if (diagonal && !options.AllowDiagonal)
                    {
                        continue;
                    }

                    int nx = cx + dx;
                    int ny = cy + dy;
                    if (!InBounds(nx, ny) || _blocked[ny * Width + nx])
                    {
                        continue;
                    }

                    if (diagonal && options.PreventCornerCutting &&
                        (_blocked[cy * Width + nx] || _blocked[ny * Width + cx]))
                    {
                        continue;
                    }

                    int neighborIndex = ny * Width + nx;
                    if (closed[neighborIndex])
                    {
                        continue;
                    }

                    float stepCost = (diagonal ? 1.41421356f : 1f) * EngineMathF.Max(0.0001f, _cost[neighborIndex]);
                    float tentative = gScore[currentIndex] + stepCost;
                    if (tentative < gScore[neighborIndex] - 0.000001f)
                    {
                        gScore[neighborIndex] = tentative;
                        cameFrom[neighborIndex] = currentIndex;
                        hScore[neighborIndex] = Heuristic(nx, ny, goalX, goalY, options);
                        heap.Push(neighborIndex, tentative + hScore[neighborIndex], hScore[neighborIndex], ny, nx);
                    }
                }
            }

            path.ExpandedNodes = expanded;
            if (!found)
            {
                if (options.AllowPartial && bestIndex != startIndex)
                {
                    error = string.IsNullOrEmpty(error) ? "Goal is unreachable within the budget." : error;
                    return BuildPathResult(this, startIndex, bestIndex, goalX, goalY, options, path, out error);
                }

                if (string.IsNullOrEmpty(error))
                {
                    error = "Goal is unreachable.";
                }

                path.Error = error;
                return false;
            }

            List<int> indices = _indicesScratch;
            indices.Clear();
            int cursor = goalIndex;
            while (cursor != -1)
            {
                indices.Add(cursor);
                if (cursor == startIndex)
                {
                    break;
                }

                cursor = cameFrom[cursor];
            }

            indices.Reverse();
            FillPoints(this, indices, path);
            path.Success = true;
            path.Partial = false;
            path.Cost = gScore[goalIndex];
            return true;
        }

        /// <summary>Converts world positions to cells and runs A*.</summary>
        public bool TryFindPathWorld(Vector2F startWorld, Vector2F goalWorld, SceneNavPathOptions options,
            out SceneNavPath path, out string error)
        {
            (int sx, int sy) = WorldToCell(startWorld);
            (int gx, int gy) = WorldToCell(goalWorld);
            return TryFindPath(sx, sy, gx, gy, options, out path, out error);
        }

        /// <summary>
        /// Validates the cell using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="label">The label</param>
        /// <param name="path">The path</param>
        /// <param name="error">The error</param>
        /// <returns>The bool</returns>
        private bool ValidateCell(int x, int y, string label, SceneNavPath path, ref string error)
        {
            if (!InBounds(x, y))
            {
                error = char.ToUpperInvariant(label[0]) + label.Substring(1) + " cell is outside the grid.";
                path.Error = error;
                return false;
            }

            if (IsBlocked(x, y))
            {
                error = char.ToUpperInvariant(label[0]) + label.Substring(1) + " cell is blocked.";
                path.Error = error;
                return false;
            }

            return true;
        }

        /// <summary>
        /// Builds the path result using the specified grid
        /// </summary>
        /// <param name="grid">The grid</param>
        /// <param name="startIndex">The start index</param>
        /// <param name="endIndex">The end index</param>
        /// <param name="goalX">The goal</param>
        /// <param name="goalY">The goal</param>
        /// <param name="options">The options</param>
        /// <param name="path">The path</param>
        /// <param name="error">The error</param>
        /// <returns>The bool</returns>
        private static bool BuildPathResult(SceneNavGrid grid, int startIndex, int endIndex, int goalX, int goalY,
            SceneNavPathOptions options, SceneNavPath path, out string error)
        {
            error = string.Empty;
            // Re-run standard A* toward partial endpoint. The caller only invokes this for valid open endpoints.
            int sx = startIndex % grid.Width;
            int sy = startIndex / grid.Width;
            int ex = endIndex % grid.Width;
            int ey = endIndex / grid.Width;
            SceneNavPathOptions fullOptions = new SceneNavPathOptions
            {
                AllowDiagonal = options.AllowDiagonal,
                PreventCornerCutting = options.PreventCornerCutting,
                HeuristicWeight = options.HeuristicWeight,
                MaxExpansions = options.MaxExpansions,
                AllowPartial = false
            };
            if (!grid.TryFindPath(sx, sy, ex, ey, fullOptions, out SceneNavPath partial, out error))
            {
                path.Error = error;
                return false;
            }

            path.Points.AddRange(partial.Points);
            path.Cells.AddRange(partial.Cells);
            path.Cost = partial.Cost;
            path.ExpandedNodes = partial.ExpandedNodes;
            path.Version = grid.Version;
            path.Success = false;
            path.Partial = true;
            path.Error = "Partial path returned; goal not reached.";
            return false;
        }

        /// <summary>
        /// Fills the points using the specified grid
        /// </summary>
        /// <param name="grid">The grid</param>
        /// <param name="indices">The indices</param>
        /// <param name="path">The path</param>
        private static void FillPoints(SceneNavGrid grid, List<int> indices, SceneNavPath path)
        {
            for (int i = 0; i < indices.Count; i++)
            {
                int index = indices[i];
                int x = index % grid.Width;
                int y = index / grid.Width;
                path.Cells.Add((x, y));
                path.Points.Add(grid.CellToWorldCenter(x, y));
            }
        }

        /// <summary>
        /// Heuristics the x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="goalX">The goal</param>
        /// <param name="goalY">The goal</param>
        /// <param name="options">The options</param>
        /// <returns>The float</returns>
        private float Heuristic(int x, int y, int goalX, int goalY, SceneNavPathOptions options)
        {
            int dx = EngineMath.Abs(goalX - x);
            int dy = EngineMath.Abs(goalY - y);
            float value;
            if (options.AllowDiagonal)
            {
                int diagonal = EngineMath.Min(dx, dy);
                int straight = EngineMath.Max(dx, dy) - diagonal;
                value = diagonal * 1.41421356f + straight;
            }
            else
            {
                value = dx + dy;
            }

            // Scale the geometric distance by the cheapest cell cost so the heuristic stays
            // admissible even when cells with costs below 1 are authored.
            return value * options.HeuristicWeight * _minCost;
        }

        /// <summary>Allocates or reuses the per-grid A* search buffers.</summary>
        private void EnsureSearchBuffers(int count)
        {
            if (_gScore == null || _gScore.Length < count)
            {
                _gScore = new float[count];
                _hScore = new float[count];
                _cameFrom = new int[count];
                _closed = new bool[count];
                _heap = new MinHeap(EngineMath.Min(count, 64));
            }
        }

        /// <summary>
        /// The direction xs
        /// </summary>
        private static readonly int[] DirectionXs = { 1, 1, 0, -1, -1, -1, 0, 1 };
        /// <summary>
        /// The direction ys
        /// </summary>
        private static readonly int[] DirectionYs = { 0, 1, 1, 1, 0, -1, -1, -1 };

        /// <summary>
        /// Directions the x using the specified direction
        /// </summary>
        /// <param name="direction">The direction</param>
        /// <returns>The int</returns>
        private static int DirectionX(int direction) => DirectionXs[direction];

        /// <summary>
        /// Directions the y using the specified direction
        /// </summary>
        /// <param name="direction">The direction</param>
        /// <returns>The int</returns>
        private static int DirectionY(int direction) => DirectionYs[direction];

        /// <summary>
        /// The heap node
        /// </summary>
        private readonly struct HeapNode
        {
            /// <summary>
            /// Initializes a new instance of the <see cref="HeapNode"/> class
            /// </summary>
            /// <param name="index">The index</param>
            /// <param name="f">The </param>
            /// <param name="h">The </param>
            /// <param name="y">The </param>
            /// <param name="x">The </param>
            public HeapNode(int index, float f, float h, int y, int x)
            {
                Index = index;
                F = f;
                H = h;
                Y = y;
                X = x;
            }

            /// <summary>
            /// Gets the value of the index
            /// </summary>
            public int Index { get; }
            /// <summary>
            /// Gets the value of the f
            /// </summary>
            public float F { get; }
            /// <summary>
            /// Gets the value of the h
            /// </summary>
            public float H { get; }
            /// <summary>
            /// Gets the value of the y
            /// </summary>
            public int Y { get; }
            /// <summary>
            /// Gets the value of the x
            /// </summary>
            public int X { get; }
        }

        /// <summary>
        /// The min heap class
        /// </summary>
        private sealed class MinHeap
        {
            /// <summary>
            /// The items
            /// </summary>
            private HeapNode[] _items;

            /// <summary>
            /// Initializes a new instance of the <see cref="MinHeap"/> class
            /// </summary>
            /// <param name="capacity">The capacity</param>
            public MinHeap(int capacity)
            {
                _items = new HeapNode[EngineMath.Max(4, capacity)];
            }

            /// <summary>
            /// Gets or sets the value of the count
            /// </summary>
            public int Count { get; private set; }

            /// <summary>Clears the heap while retaining its allocated storage for the next query.</summary>
            public void Reset()
            {
                Count = 0;
            }

            /// <summary>
            /// Pushes the index
            /// </summary>
            /// <param name="index">The index</param>
            /// <param name="f">The </param>
            /// <param name="h">The </param>
            /// <param name="y">The </param>
            /// <param name="x">The </param>
            public void Push(int index, float f, float h, int y, int x)
            {
                if (Count == _items.Length)
                {
                    Array.Resize(ref _items, _items.Length * 2);
                }

                _items[Count] = new HeapNode(index, f, h, y, x);
                int child = Count++;
                while (child > 0)
                {
                    int parent = (child - 1) / 2;
                    if (Less(_items[child], _items[parent]))
                    {
                        HeapNode temp = _items[parent];
                        _items[parent] = _items[child];
                        _items[child] = temp;
                        child = parent;
                    }
                    else
                    {
                        break;
                    }
                }
            }

            /// <summary>
            /// Pops this instance
            /// </summary>
            /// <returns>The result</returns>
            public HeapNode Pop()
            {
                HeapNode result = _items[0];
                Count--;
                _items[0] = _items[Count];
                int parent = 0;
                while (true)
                {
                    int left = parent * 2 + 1;
                    int right = left + 1;
                    int smallest = parent;
                    if (left < Count && Less(_items[left], _items[smallest]))
                    {
                        smallest = left;
                    }

                    if (right < Count && Less(_items[right], _items[smallest]))
                    {
                        smallest = right;
                    }

                    if (smallest == parent)
                    {
                        break;
                    }

                    HeapNode temp = _items[parent];
                    _items[parent] = _items[smallest];
                    _items[smallest] = temp;
                    parent = smallest;
                }

                return result;
            }

            /// <summary>
            /// Lesses the a
            /// </summary>
            /// <param name="a">The </param>
            /// <param name="b">The </param>
            /// <returns>The bool</returns>
            private static bool Less(HeapNode a, HeapNode b)
            {
                if (a.F < b.F - 0.00001f)
                {
                    return true;
                }

                if (a.F > b.F + 0.00001f)
                {
                    return false;
                }

                if (a.H < b.H - 0.00001f)
                {
                    return true;
                }

                if (a.H > b.H + 0.00001f)
                {
                    return false;
                }

                if (a.Y != b.Y)
                {
                    return a.Y < b.Y;
                }

                return a.X < b.X;
            }
        }
    }

    /// <summary>Optional adapter keeping a navigation grid synchronized with a tilemap layer revision.</summary>
    public sealed class SceneTileNavAdapter
    {
        /// <summary>
        /// The last revision
        /// </summary>
        private int _lastRevision = -1;
        /// <summary>
        /// The min value
        /// </summary>
        private int _lastLayerIndex = int.MinValue;
        /// <summary>
        /// The min value
        /// </summary>
        private int _lastRadius = int.MinValue;

        /// <summary>Gets the latest synchronized grid, or null before <see cref="Sync" />.</summary>
        public SceneNavGrid Grid { get; private set; }

        /// <summary>Gets the number of rebuilds performed.</summary>
        public int RebuildCount { get; private set; }

        /// <summary>Rebuilds the grid only when the tilemap revision changed; returns false with a diagnostic on failure.</summary>
        public bool Sync(TileMap map, int layerIndex, out int version, out string error, int agentRadiusCells = 0)
        {
            version = 0;
            error = string.Empty;
            if (map == null)
            {
                error = "Tilemap is null.";
                return false;
            }

            if (Grid == null || _lastRevision != map.Revision || _lastLayerIndex != layerIndex ||
                _lastRadius != agentRadiusCells)
            {
                if (!SceneNavGrid.TryBuildFromTileMap(map, layerIndex, out SceneNavGrid built, out error,
                        agentRadiusCells))
                {
                    return false;
                }

                Grid = built;
                _lastRevision = map.Revision;
                _lastLayerIndex = layerIndex;
                _lastRadius = agentRadiusCells;
                RebuildCount++;
            }

            version = Grid.Version;
            return true;
        }
    }

    /// <summary>Navigation agent state that emits desired velocity and events without modifying scene bodies.</summary>
    public sealed class SceneNavAgent
    {
        /// <summary>Gets or sets the agent position in world space (owned by this agent for query/path following).</summary>
        public Vector2F Position { get; set; }

        /// <summary>Gets or sets the maximum movement speed.</summary>
        public float MaxSpeed { get; set; } = 120f;

        /// <summary>Gets or sets the acceleration in units per second squared.</summary>
        public float Acceleration { get; set; } = 600f;

        /// <summary>Gets or sets the arrival tolerance in world units.</summary>
        public float ArrivalRadius { get; set; } = 4f;

        /// <summary>Gets or sets the slowdown radius used by arrival steering.</summary>
        public float SlowdownRadius { get; set; } = 32f;

        /// <summary>Gets the current path.</summary>
        public SceneNavPath Path { get; private set; }

        /// <summary>Gets the current waypoint index along the path.</summary>
        public int WaypointIndex { get; private set; }

        /// <summary>Gets whether the destination was reached.</summary>
        public bool Reached { get; private set; }

        /// <summary>Gets whether the last query failed.</summary>
        public bool Failed { get; private set; }

        /// <summary>Gets the destination world position.</summary>
        public Vector2F Destination { get; private set; }

        /// <summary>Gets the current desired velocity emitted to the movement owner.</summary>
        public Vector2F DesiredVelocity { get; private set; }

        /// <summary>Gets the minimum seconds between automatic replans after invalidation.</summary>
        public float ReplanCooldown { get; set; } = 0.25f;

        /// <summary>Gets the time remaining before another automatic replan is allowed.</summary>
        public float ReplanTimer { get; private set; }

        /// <summary>
        /// The velocity
        /// </summary>
        private float _velocityX;
        /// <summary>
        /// The velocity
        /// </summary>
        private float _velocityY;
        /// <summary>
        /// The options
        /// </summary>
        private SceneNavPathOptions _options;

        /// <summary>Sets a destination and computes a fresh path.</summary>
        public bool SetDestination(SceneNavGrid grid, Vector2F destination, SceneNavPathOptions options, out string error)
        {
            if (grid == null)
            {
                error = "Navigation grid is null.";
                Failed = true;
                return false;
            }

            Destination = destination;
            _options = options ?? new SceneNavPathOptions();
            Reached = false;
            Failed = false;
            _velocityX = 0f;
            _velocityY = 0f;
            ReplanTimer = 0f;
            bool ok = grid.TryFindPathWorld(Position, destination, _options, out SceneNavPath path, out error);
            if (!ok && !path.Partial)
            {
                Path = path;
                Failed = true;
                return false;
            }

            Path = path;
            WaypointIndex = path.Points.Count > 1 ? 1 : 0;
            Failed = !ok && !path.Partial;
            return ok;
        }

        /// <summary>Advances the agent one step using grid version checks and emits desired velocity, never touching scene objects.</summary>
        public void Advance(float deltaTime, SceneNavGrid grid)
        {
            if (grid == null || float.IsNaN(deltaTime) || deltaTime <= 0f)
            {
                DesiredVelocity = default;
                return;
            }

            if (Path != null && Path.Version != grid.Version && !Reached)
            {
                ReplanTimer -= deltaTime;
                if (ReplanTimer <= 0f)
                {
                    ReplanTimer = EngineMathF.Max(0f, ReplanCooldown);
                    bool ok = grid.TryFindPathWorld(Position, Destination, _options ?? new SceneNavPathOptions(),
                        out SceneNavPath replanned, out string error);
                    if (ok || replanned.Partial)
                    {
                        Path = replanned;
                        WaypointIndex = Path.Points.Count > 1 ? 1 : 0;
                        Failed = !ok;
                    }
                    else
                    {
                        Path = replanned;
                        Failed = true;
                        DesiredVelocity = default;
                        return;
                    }
                }
            }

            if (Path == null || Path.Points.Count == 0 || Reached)
            {
                DesiredVelocity = default;
                return;
            }

            if (WaypointIndex >= Path.Points.Count)
            {
                WaypointIndex = Path.Points.Count - 1;
            }

            Vector2F target = Path.Points[WaypointIndex];
            float dx = target.X - Position.X;
            float dy = target.Y - Position.Y;
            float distance = EngineMathF.Sqrt(dx * dx + dy * dy);
            bool finalWaypoint = WaypointIndex == Path.Points.Count - 1;
            float tolerance = finalWaypoint ? EngineMathF.Max(0.01f, ArrivalRadius) : 0.5f;
            if (distance <= tolerance)
            {
                if (finalWaypoint)
                {
                    Reached = true;
                    DesiredVelocity = default;
                    _velocityX = 0f;
                    _velocityY = 0f;
                    return;
                }

                WaypointIndex++;
                target = Path.Points[WaypointIndex];
                dx = target.X - Position.X;
                dy = target.Y - Position.Y;
                distance = EngineMathF.Sqrt(dx * dx + dy * dy);
            }

            float desiredSpeed = MaxSpeed;
            if (finalWaypoint && SlowdownRadius > 0.001f && distance < SlowdownRadius)
            {
                desiredSpeed = MaxSpeed * EngineMath.Clamp(distance / SlowdownRadius, 0f, 1f);
            }

            float inv = distance > 0.0001f ? 1f / distance : 0f;
            float wantVx = dx * inv * desiredSpeed;
            float wantVy = dy * inv * desiredSpeed;
            float maxDelta = EngineMathF.Max(0f, Acceleration) * deltaTime;
            _velocityX = MoveTowards(_velocityX, wantVx, maxDelta);
            _velocityY = MoveTowards(_velocityY, wantVy, maxDelta);
            DesiredVelocity = new Vector2F(_velocityX, _velocityY);
            Position = new Vector2F(Position.X + _velocityX * deltaTime, Position.Y + _velocityY * deltaTime);
            float remainingX = target.X - Position.X;
            float remainingY = target.Y - Position.Y;
            float remaining = EngineMathF.Sqrt(remainingX * remainingX + remainingY * remainingY);
            if (finalWaypoint && remaining <= EngineMathF.Max(0.01f, ArrivalRadius))
            {
                Position = new Vector2F(target.X, target.Y);
                Reached = true;
                DesiredVelocity = default;
                _velocityX = 0f;
                _velocityY = 0f;
            }
        }

        /// <summary>
        /// Moves the towards using the specified current
        /// </summary>
        /// <param name="current">The current</param>
        /// <param name="target">The target</param>
        /// <param name="maxDelta">The max delta</param>
        /// <returns>The float</returns>
        private static float MoveTowards(float current, float target, float maxDelta)
        {
            if (EngineMathF.Abs(target - current) <= maxDelta)
            {
                return target;
            }

            return current + EngineMathF.Sign(target - current) * maxDelta;
        }
    }

    /// <summary>Deterministic navigation queries: line-of-sight, radius search and nearest open cell.</summary>
    public static class SceneNavQueries
    {
        /// <summary>Returns whether a straight grid line from start to goal does not cross blocked cells.</summary>
        public static bool HasLineOfSight(SceneNavGrid grid, Vector2F from, Vector2F to)
        {
            if (grid == null)
            {
                return false;
            }

            (int x0, int y0) = grid.WorldToCell(from);
            (int x1, int y1) = grid.WorldToCell(to);
            if (grid.IsBlocked(x0, y0) || grid.IsBlocked(x1, y1))
            {
                return false;
            }

            int dx = EngineMath.Abs(x1 - x0);
            int dy = EngineMath.Abs(y1 - y0);
            int sx = x0 < x1 ? 1 : -1;
            int sy = y0 < y1 ? 1 : -1;
            int err = dx - dy;
            while (true)
            {
                if (grid.IsBlocked(x0, y0))
                {
                    return false;
                }

                if (x0 == x1 && y0 == y1)
                {
                    return true;
                }

                int e2 = err * 2;
                if (e2 > -dy)
                {
                    err -= dy;
                    x0 += sx;
                }

                if (e2 < dx)
                {
                    err += dx;
                    y0 += sy;
                }
            }
        }

        /// <summary>Returns open cells within a radius of a world center, sorted by distance then coordinates.</summary>
        public static List<(int X, int Y)> QueryRadius(SceneNavGrid grid, Vector2F center, float radius,
            int maxResults = 256)
        {
            List<(int X, int Y)> result = new List<(int X, int Y)>();
            if (grid == null || radius < 0f || maxResults <= 0)
            {
                return result;
            }

            (int cx, int cy) = grid.WorldToCell(center);
            int cellRadius = (int)EngineMathF.Ceiling(radius / EngineMathF.Max(0.0001f, grid.CellSize)) + 1;
            List<(int X, int Y, float Distance)> candidates = new List<(int, int, float)>();
            for (int y = cy - cellRadius; y <= cy + cellRadius; y++)
            {
                for (int x = cx - cellRadius; x <= cx + cellRadius; x++)
                {
                    if (grid.IsBlocked(x, y))
                    {
                        continue;
                    }

                    Vector2F world = grid.CellToWorldCenter(x, y);
                    float dx = world.X - center.X;
                    float dy = world.Y - center.Y;
                    float distance = EngineMathF.Sqrt(dx * dx + dy * dy);
                    if (distance <= radius + 0.0001f)
                    {
                        candidates.Add((x, y, distance));
                    }
                }
            }

            candidates.Sort((a, b) =>
            {
                int distance = a.Distance.CompareTo(b.Distance);
                if (distance != 0)
                {
                    return distance;
                }

                return a.Y != b.Y ? a.Y.CompareTo(b.Y) : a.X.CompareTo(b.X);
            });
            for (int i = 0; i < candidates.Count && result.Count < maxResults; i++)
            {
                result.Add((candidates[i].X, candidates[i].Y));
            }

            return result;
        }

        /// <summary>Finds the nearest open cell to a world position, or false if none exists.</summary>
        public static bool TryNearestOpen(SceneNavGrid grid, Vector2F world, int maxRadiusCells, out int cellX,
            out int cellY)
        {
            cellX = 0;
            cellY = 0;
            if (grid == null)
            {
                return false;
            }

            (int cx, int cy) = grid.WorldToCell(world);
            int bestDistance = int.MaxValue;
            for (int radius = 0; radius <= EngineMath.Max(0, maxRadiusCells); radius++)
            {
                for (int y = cy - radius; y <= cy + radius; y++)
                {
                    for (int x = cx - radius; x <= cx + radius; x++)
                    {
                        if (EngineMath.Max(EngineMath.Abs(x - cx), EngineMath.Abs(y - cy)) != radius || grid.IsBlocked(x, y))
                        {
                            continue;
                        }

                        int distance = EngineMath.Abs(x - cx) + EngineMath.Abs(y - cy);
                        if (distance < bestDistance)
                        {
                            bestDistance = distance;
                            cellX = x;
                            cellY = y;
                        }
                    }
                }

                if (bestDistance != int.MaxValue)
                {
                    return true;
                }
            }

            return false;
        }
    }

    /// <summary>Simple steering primitives emitting desired acceleration/velocity without moving scene bodies.</summary>
    public static class SceneNavSteering
    {
        /// <summary>Returns a seek acceleration toward a target.</summary>
        public static Vector2F Seek(Vector2F position, Vector2F target, Vector2F velocity, float maxSpeed,
            float maxAcceleration)
        {
            Vector2F desired = NormalizeOrZero(new Vector2F(target.X - position.X, target.Y - position.Y)) * maxSpeed;
            return Limit(new Vector2F(desired.X - velocity.X, desired.Y - velocity.Y), maxAcceleration);
        }

        /// <summary>Returns arrival steering that slows inside the slowdown radius.</summary>
        public static Vector2F Arrival(Vector2F position, Vector2F target, Vector2F velocity, float maxSpeed,
            float slowdownRadius, float maxAcceleration)
        {
            Vector2F delta = new Vector2F(target.X - position.X, target.Y - position.Y);
            float distance = EngineMathF.Sqrt(delta.X * delta.X + delta.Y * delta.Y);
            float speed = slowdownRadius <= 0.0001f ? maxSpeed :
                maxSpeed * EngineMath.Clamp(distance / slowdownRadius, 0f, 1f);
            Vector2F desired = NormalizeOrZero(delta) * speed;
            return Limit(new Vector2F(desired.X - velocity.X, desired.Y - velocity.Y), maxAcceleration);
        }

        /// <summary>Returns separation acceleration away from neighbors within radius.</summary>
        public static Vector2F Separation(Vector2F position, IReadOnlyList<Vector2F> neighbors, float radius,
            float maxAcceleration)
        {
            Vector2F sum = default;
            int count = 0;
            if (neighbors != null)
            {
                for (int i = 0; i < neighbors.Count; i++)
                {
                    Vector2F delta = new Vector2F(position.X - neighbors[i].X, position.Y - neighbors[i].Y);
                    float distance = EngineMathF.Sqrt(delta.X * delta.X + delta.Y * delta.Y);
                    if (distance > 0.0001f && distance < radius)
                    {
                        Vector2F away = NormalizeOrZero(delta) * (1f - distance / radius);
                        sum = new Vector2F(sum.X + away.X, sum.Y + away.Y);
                        count++;
                    }
                }
            }

            if (count == 0)
            {
                return default;
            }

            return Limit(NormalizeOrZero(sum) * maxAcceleration, maxAcceleration);
        }

        /// <summary>
        /// Normalizes the or zero using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        /// <returns>The vector</returns>
        private static Vector2F NormalizeOrZero(Vector2F value)
        {
            float length = EngineMathF.Sqrt(value.X * value.X + value.Y * value.Y);
            return length <= 0.00001f ? default : new Vector2F(value.X / length, value.Y / length);
        }

        /// <summary>
        /// Limits the value
        /// </summary>
        /// <param name="value">The value</param>
        /// <param name="max">The max</param>
        /// <returns>The vector</returns>
        private static Vector2F Limit(Vector2F value, float max)
        {
            float length = EngineMathF.Sqrt(value.X * value.X + value.Y * value.Y);
            if (length <= max || length <= 0.00001f)
            {
                return value;
            }

            return new Vector2F(value.X / length * max, value.Y / length * max);
        }
    }
}
