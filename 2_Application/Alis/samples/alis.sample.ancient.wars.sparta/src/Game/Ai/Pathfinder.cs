//  --------------------------------------------------------------------------
//  File:Pathfinder.cs
//  Alis Sample RTS - budgeted grid A* with 8 directions and no corner cutting
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Numerics;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Ai
{
    /// <summary>
    ///     A* pathfinder over the mission grid. Path requests are queued and processed with a
    ///     per-tick request budget so hundreds of units never stall a simulation tick.
    ///     Each path is a list of cell keys (row * Width + column) from the first step after the
    ///     start cell to the destination cell. An empty list means the start is already the goal.
    /// </summary>
    public sealed class Pathfinder
    {
        /// <summary>
        /// The map
        /// </summary>
        private readonly MapGrid _map;
        /// <summary>
        /// The width
        /// </summary>
        private readonly int _width;
        /// <summary>
        /// The height
        /// </summary>
        private readonly int _height;

        /// <summary>
        /// The stamp
        /// </summary>
        private readonly int[] _stamp;
        /// <summary>
        /// The closed stamp
        /// </summary>
        private readonly int[] _closedStamp;
        /// <summary>
        /// The came from
        /// </summary>
        private readonly int[] _cameFrom;
        /// <summary>
        /// The score
        /// </summary>
        private readonly float[] _gScore;
        /// <summary>
        /// The score
        /// </summary>
        private readonly float[] _fScore;
        /// <summary>
        /// The list
        /// </summary>
        private readonly List<int> _heap = new List<int>();
        /// <summary>
        /// The current stamp
        /// </summary>
        private int _currentStamp;

        /// <summary>Optional owner-aware passability predicate: (col, row, ownerId, naval, crossWalls).</summary>
        private Func<int, int, int, bool, bool, bool> _passability;

        /// <summary>
        /// The path request
        /// </summary>
        private readonly Queue<PathRequest> _requests = new Queue<PathRequest>();
        /// <summary>
        /// The hash set
        /// </summary>
        private readonly HashSet<int> _pendingEntities = new HashSet<int>();

        /// <summary>Creates a pathfinder for the given map.</summary>
        /// <param name="map">The map grid used for walkability checks.</param>
        public Pathfinder(MapGrid map)
        {
            _map = map;
            _width = map.Width;
            _height = map.Height;
            int size = Math.Max(1, _width * _height);
            _stamp = new int[size];
            _closedStamp = new int[size];
            _cameFrom = new int[size];
            _gScore = new float[size];
            _fScore = new float[size];
        }

        /// <summary>Installs an owner-aware terrain/building passability predicate.</summary>
        /// <param name="passability">(col, row, ownerId, naval, crossWalls) => true when passable.</param>
        public void SetPassability(Func<int, int, int, bool, bool, bool> passability)
        {
            _passability = passability;
        }

        /// <summary>Gets how many requests are still waiting in the budgeted queue.</summary>
        public int PendingRequestCount => _requests.Count;

        /// <summary>Gets the total number of A* node expansions performed since the last reset.</summary>
        public long TotalExpansions { get; private set; }

        /// <summary>Gets the number of paths computed since the last reset.</summary>
        public int TotalPathsComputed { get; private set; }

        /// <summary>Captures every queued path request for save games.</summary>
        /// <returns>List of pending request snapshots.</returns>
        public List<PathRequestSnapshot> CaptureRequests()
        {
            List<PathRequestSnapshot> result = new List<PathRequestSnapshot>();
            foreach (PathRequest request in _requests)
            {
                result.Add(new PathRequestSnapshot
                {
                    EntityId = request.EntityId,
                    FromX = request.From.X,
                    FromY = request.From.Y,
                    ToX = request.To.X,
                    ToY = request.To.Y,
                    OwnerId = request.OwnerId,
                    Naval = request.Naval,
                    CrossWalls = request.CrossWalls
                });
            }

            return result;
        }

        /// <summary>Replaces the queued path requests with saved snapshots.</summary>
        /// <param name="requests">Pending requests from a save.</param>
        public void RestoreRequests(IEnumerable<PathRequestSnapshot> requests)
        {
            _requests.Clear();
            _pendingEntities.Clear();
            if (requests == null)
            {
                return;
            }

            foreach (PathRequestSnapshot snapshot in requests)
            {
                if (snapshot == null)
                {
                    continue;
                }

                if (_pendingEntities.Add(snapshot.EntityId))
                {
                    _requests.Enqueue(new PathRequest(snapshot.EntityId, new Vector2(snapshot.FromX, snapshot.FromY),
                        new Vector2(snapshot.ToX, snapshot.ToY), snapshot.OwnerId, snapshot.Naval, snapshot.CrossWalls));
                }
            }
        }

        /// <summary>Requests a path for an entity. Entities only have one pending request at a time.</summary>
        /// <param name="entityId">Unit id used to match the callback.</param>
        /// <param name="from">Start position in simulation coordinates.</param>
        /// <param name="to">Target position in simulation coordinates.</param>
        /// <returns>True when the request was queued; false when one was already pending for the entity.</returns>
        public bool Enqueue(int entityId, Vector2 from, Vector2 to)
        {
            return Enqueue(entityId, from, to, -1, false, false);
        }

        /// <summary>Requests a path with owner-aware terrain mode (land, water or wall-crossing).</summary>
        /// <param name="entityId">Unit id used to match the callback.</param>
        /// <param name="from">Start position.</param>
        /// <param name="to">Target position.</param>
        /// <param name="ownerId">Owner id used for gate passability (-1 for any).</param>
        /// <param name="naval">True for ships that travel on water cells.</param>
        /// <param name="crossWalls">True for siege towers and ladders that ignore walls.</param>
        /// <returns>True when the request was queued.</returns>
        public bool Enqueue(int entityId, Vector2 from, Vector2 to, int ownerId, bool naval, bool crossWalls)
        {
            if (_pendingEntities.Contains(entityId))
            {
                return false;
            }

            _pendingEntities.Add(entityId);
            _requests.Enqueue(new PathRequest(entityId, from, to, ownerId, naval, crossWalls));
            return true;
        }

        /// <summary>Removes any pending request for an entity (for example when it receives a new order).</summary>
        /// <param name="entityId">Unit id to cancel.</param>
        public void Cancel(int entityId)
        {
            if (_pendingEntities.Remove(entityId))
            {
                // Rebuild the queue without the cancelled request.
                int count = _requests.Count;
                for (int i = 0; i < count; i++)
                {
                    PathRequest request = _requests.Dequeue();
                    if (request.EntityId != entityId)
                    {
                        _requests.Enqueue(request);
                    }
                }
            }
        }

        /// <summary>Clears the pending queue and counters.</summary>
        public void Reset()
        {
            _requests.Clear();
            _pendingEntities.Clear();
            TotalExpansions = 0;
            TotalPathsComputed = 0;
        }

        /// <summary>
        ///     Processes up to <paramref name="maxRequests" /> queued requests. For each processed
        ///     request the callback receives the unit id and the resulting path (null when no path exists).
        /// </summary>
        /// <param name="maxRequests">Maximum number of requests to solve this tick.</param>
        /// <param name="onPathReady">Callback invoked per solved request.</param>
        /// <returns>The number of requests processed.</returns>
        public int ProcessQueue(int maxRequests, Action<int, List<int>> onPathReady)
        {
            int processed = 0;
            while (processed < maxRequests && _requests.Count > 0)
            {
                PathRequest request = _requests.Dequeue();
                _pendingEntities.Remove(request.EntityId);
                List<int> path = FindPath(request.From, request.To, 3000, request.OwnerId, request.Naval, request.CrossWalls);
                processed++;
                onPathReady?.Invoke(request.EntityId, path);
            }

            return processed;
        }

        /// <summary>
        ///     Computes a path between two positions using A*. When the requested destination is
        ///     blocked, the nearest walkable cell within a small radius is used instead.
        /// </summary>
        /// <param name="from">Start position.</param>
        /// <param name="to">Destination position.</param>
        /// <param name="maxExpansions">Maximum number of cells to expand before giving up.</param>
        /// <returns>The list of cell keys to follow or null when no path exists.</returns>
        public List<int> FindPath(Vector2 from, Vector2 to, int maxExpansions = 3000)
        {
            return FindPath(from, to, maxExpansions, -1, false, false);
        }

        /// <summary>Computes a terrain-aware path between two positions.</summary>
        /// <param name="from">Start position.</param>
        /// <param name="to">Destination position.</param>
        /// <param name="maxExpansions">Maximum A* expansions.</param>
        /// <param name="ownerId">Owner id for gate passability (-1 for any).</param>
        /// <param name="naval">True for water navigation.</param>
        /// <param name="crossWalls">True to pass through walls.</param>
        /// <returns>List of cell keys or null.</returns>
        public List<int> FindPath(Vector2 from, Vector2 to, int maxExpansions, int ownerId, bool naval, bool crossWalls)
        {
            TotalPathsComputed++;

            bool Passable(int col, int row)
            {
                if (col < 0 || row < 0 || col >= _width || row >= _height)
                {
                    return false;
                }

                if (_passability != null)
                {
                    return _passability(col, row, ownerId, naval, crossWalls);
                }

                return naval ? _map.IsWaterCell(col, row) : _map.IsWalkable(col, row);
            }

            _map.ToCell(from, out int startCol, out int startRow);
            _map.ToCell(to, out int goalCol, out int goalRow);
            startCol = SimMath.Clamp(startCol, 0, _width - 1);
            startRow = SimMath.Clamp(startRow, 0, _height - 1);
            goalCol = SimMath.Clamp(goalCol, 0, _width - 1);
            goalRow = SimMath.Clamp(goalRow, 0, _height - 1);

            if (!Passable(startCol, startRow))
            {
                if (!TryFindNearest(Passable, startCol, startRow, 4, out startCol, out startRow))
                {
                    return null;
                }
            }

            if (!Passable(goalCol, goalRow))
            {
                if (!TryFindNearest(Passable, goalCol, goalRow, 10, out goalCol, out goalRow))
                {
                    return null;
                }
            }

            int start = startRow * _width + startCol;
            int goal = goalRow * _width + goalCol;
            if (start == goal)
            {
                return new List<int>();
            }

            _currentStamp++;
            _heap.Clear();
            int stamp = _currentStamp;

            float startH = Heuristic(startCol, startRow, goalCol, goalRow);
            _stamp[start] = stamp;
            _gScore[start] = 0f;
            _fScore[start] = startH;
            _cameFrom[start] = -1;
            HeapPush(start, stamp);

            int expansions = 0;
            bool found = false;
            while (_heap.Count > 0 && expansions < maxExpansions)
            {
                int current = HeapPop(stamp);
                if (_closedStamp[current] == stamp)
                {
                    continue;
                }

                _closedStamp[current] = stamp;
                if (current == goal)
                {
                    found = true;
                    break;
                }

                expansions++;
                int col = current % _width;
                int row = current / _width;
                for (int dy = -1; dy <= 1; dy++)
                {
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dy == 0)
                        {
                            continue;
                        }

                        int nc = col + dx;
                        int nr = row + dy;
                        if (!Passable(nc, nr))
                        {
                            continue;
                        }

                        // Prevent cutting corners between two blocked cells.
                        if (dx != 0 && dy != 0)
                        {
                            if (!Passable(col + dx, row) || !Passable(col, row + dy))
                            {
                                continue;
                            }
                        }

                        int neighbor = nr * _width + nc;
                        if (_closedStamp[neighbor] == stamp)
                        {
                            continue;
                        }

                        float step = dx != 0 && dy != 0 ? 1.41421356f : 1f;
                        float tentative = _gScore[current] + step;
                        if (_stamp[neighbor] == stamp && tentative >= _gScore[neighbor])
                        {
                            continue;
                        }

                        _stamp[neighbor] = stamp;
                        _gScore[neighbor] = tentative;
                        _cameFrom[neighbor] = current;
                        _fScore[neighbor] = tentative + Heuristic(nc, nr, goalCol, goalRow) * 1.001f;
                        HeapPush(neighbor, stamp);
                    }
                }
            }

            TotalExpansions += expansions;
            if (!found)
            {
                return null;
            }

            List<int> path = new List<int>();
            int node = goal;
            while (node != start && node != -1)
            {
                path.Add(node);
                node = _cameFrom[node];
            }

            path.Reverse();
            return path;
        }

        /// <summary>Finds the closest passable cell to a source cell using a spiral scan.</summary>
        private bool TryFindNearest(Func<int, int, bool> passable, int col, int row, int maxRadius, out int resultCol, out int resultRow)
        {
            resultCol = -1;
            resultRow = -1;
            float best = float.MaxValue;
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

                        int nc = col + dx;
                        int nr = row + dy;
                        if (!passable(nc, nr))
                        {
                            continue;
                        }

                        float distance = dx * dx + dy * dy;
                        if (distance < best)
                        {
                            best = distance;
                            resultCol = nc;
                            resultRow = nr;
                        }
                    }
                }

                if (resultCol >= 0)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Converts a cell key back to its centre position.</summary>
        /// <param name="key">Cell key (row * Width + column).</param>
        /// <returns>Cell centre in simulation coordinates.</returns>
        public Vector2 CellCenter(int key)
        {
            int col = key % _width;
            int row = key / _width;
            return new Vector2(col + 0.5f, row + 0.5f);
        }

        /// <summary>Octile distance heuristic.</summary>
        private static float Heuristic(int col, int row, int goalCol, int goalRow)
        {
            int dx = Math.Abs(col - goalCol);
            int dy = Math.Abs(row - goalRow);
            int min = Math.Min(dx, dy);
            int max = Math.Max(dx, dy);
            return max + 0.41421356f * min;
        }

        /// <summary>
        /// Heaps the push using the specified cell
        /// </summary>
        /// <param name="cell">The cell</param>
        /// <param name="stamp">The stamp</param>
        private void HeapPush(int cell, int stamp)
        {
            _heap.Add(cell);
            int index = _heap.Count - 1;
            while (index > 0)
            {
                int parent = (index - 1) / 2;
                if (_fScore[_heap[parent]] <= _fScore[cell])
                {
                    break;
                }

                _heap[index] = _heap[parent];
                index = parent;
            }

            _heap[index] = cell;
        }

        /// <summary>
        /// Heaps the pop using the specified stamp
        /// </summary>
        /// <param name="stamp">The stamp</param>
        /// <returns>The top</returns>
        private int HeapPop(int stamp)
        {
            int top = _heap[0];
            int lastIndex = _heap.Count - 1;
            int last = _heap[lastIndex];
            _heap.RemoveAt(lastIndex);
            if (_heap.Count == 0)
            {
                return top;
            }

            int index = 0;
            int count = _heap.Count;
            while (true)
            {
                int left = index * 2 + 1;
                int right = left + 1;
                if (left >= count)
                {
                    break;
                }

                int smallest = left;
                if (right < count && _fScore[_heap[right]] < _fScore[_heap[left]])
                {
                    smallest = right;
                }

                if (_fScore[_heap[smallest]] >= _fScore[last])
                {
                    break;
                }

                _heap[index] = _heap[smallest];
                index = smallest;
            }

            _heap[index] = last;
            return top;
        }

        /// <summary>Queued path request.</summary>
        private readonly struct PathRequest
        {
            /// <summary>
            /// The entity id
            /// </summary>
            public readonly int EntityId;
            /// <summary>
            /// The from
            /// </summary>
            public readonly Vector2 From;
            /// <summary>
            /// The to
            /// </summary>
            public readonly Vector2 To;
            /// <summary>Owner id for gate passability.</summary>
            public readonly int OwnerId;
            /// <summary>True for water navigation.</summary>
            public readonly bool Naval;
            /// <summary>True to ignore walls.</summary>
            public readonly bool CrossWalls;

            /// <summary>
            /// Initializes a new instance of the <see cref="PathRequest"/> class
            /// </summary>
            /// <param name="entityId">The entity id</param>
            /// <param name="from">The from</param>
            /// <param name="to">The to</param>
            /// <param name="ownerId">Owner id for gate passability</param>
            /// <param name="naval">True for water navigation</param>
            /// <param name="crossWalls">True to ignore walls</param>
            public PathRequest(int entityId, Vector2 from, Vector2 to, int ownerId = -1, bool naval = false, bool crossWalls = false)
            {
                EntityId = entityId;
                From = from;
                To = to;
                OwnerId = ownerId;
                Naval = naval;
                CrossWalls = crossWalls;
            }
        }
    }

    /// <summary>Serializable snapshot of a queued path request.</summary>
    public sealed class PathRequestSnapshot
    {
        /// <summary>Unit id waiting for a path.</summary>
        public int EntityId { get; set; }
        /// <summary>Start X coordinate.</summary>
        public float FromX { get; set; }
        /// <summary>Start Y coordinate.</summary>
        public float FromY { get; set; }
        /// <summary>Target X coordinate.</summary>
        public float ToX { get; set; }
        /// <summary>Target Y coordinate.</summary>
        public float ToY { get; set; }
        /// <summary>Owner id for gate passability.</summary>
        public int OwnerId { get; set; }
        /// <summary>True for naval pathing.</summary>
        public bool Naval { get; set; }
        /// <summary>True to cross walls.</summary>
        public bool CrossWalls { get; set; }
    }
}
