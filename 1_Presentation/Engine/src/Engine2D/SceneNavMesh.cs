using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.App.Engine.Engine2D
{
    /// <summary>One convex walkable polygon in a <see cref="SceneNavMesh" />.</summary>
    public sealed class SceneNavPolygon
    {
        /// <summary>Initializes a convex polygon with its vertices in perimeter order.</summary>
        public SceneNavPolygon(int id, IReadOnlyList<Vector2F> vertices, float cost = 1f)
        {
            Id = id;
            Vertices = new List<Vector2F>();
            if (vertices != null)
            {
                for (int i = 0; i < vertices.Count; i++)
                {
                    Vertices.Add(vertices[i]);
                }
            }

            Cost = cost > 0f && !float.IsNaN(cost) ? cost : 1f;
            Bounds = ComputeBounds(Vertices);
            Centroid = ComputeCentroid(Vertices);
        }

        /// <summary>Gets the polygon identifier.</summary>
        public int Id { get; }

        /// <summary>Gets the polygon vertices in perimeter order.</summary>
        public List<Vector2F> Vertices { get; }

        /// <summary>Gets the traversal cost multiplier of this polygon.</summary>
        public float Cost { get; }

        /// <summary>Gets the axis-aligned polygon bounds.</summary>
        public Bounds2D Bounds { get; }

        /// <summary>Gets the polygon centroid.</summary>
        public Vector2F Centroid { get; }

        /// <summary>Returns whether a point lies inside or on the polygon boundary.</summary>
        public bool Contains(Vector2F point)
        {
            if (Vertices.Count < 3)
            {
                return false;
            }

            if (!Bounds.Expand(0.001f).Contains(point))
            {
                return false;
            }

            bool hasPositive = false;
            bool hasNegative = false;
            for (int i = 0; i < Vertices.Count; i++)
            {
                Vector2F a = Vertices[i];
                Vector2F b = Vertices[(i + 1) % Vertices.Count];
                float cross = Cross(a, b, point);
                if (cross > 0.0001f)
                {
                    hasPositive = true;
                }
                else if (cross < -0.0001f)
                {
                    hasNegative = true;
                }

                if (hasPositive && hasNegative)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Returns the closest point on this polygon (inside points return themselves).</summary>
        public Vector2F ClosestPoint(Vector2F point)
        {
            if (Contains(point))
            {
                return point;
            }

            Vector2F best = Vertices.Count > 0 ? Vertices[0] : point;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < Vertices.Count; i++)
            {
                Vector2F a = Vertices[i];
                Vector2F b = Vertices[(i + 1) % Vertices.Count];
                Vector2F candidate = ClosestOnSegment(point, a, b);
                float dx = candidate.X - point.X;
                float dy = candidate.Y - point.Y;
                float distance = dx * dx + dy * dy;
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = candidate;
                }
            }

            return best;
        }

        /// <summary>
        /// Closests the on segment using the specified point
        /// </summary>
        /// <param name="point">The point</param>
        /// <param name="a">The </param>
        /// <param name="b">The </param>
        /// <returns>The vector</returns>
        internal static Vector2F ClosestOnSegment(Vector2F point, Vector2F a, Vector2F b)
        {
            float abx = b.X - a.X;
            float aby = b.Y - a.Y;
            float lengthSquared = abx * abx + aby * aby;
            if (lengthSquared <= 0.0000001f)
            {
                return a;
            }

            float t = ((point.X - a.X) * abx + (point.Y - a.Y) * aby) / lengthSquared;
            t = EngineMath.Clamp(t, 0f, 1f);
            return new Vector2F(a.X + abx * t, a.Y + aby * t);
        }

        /// <summary>
        /// Computes the bounds using the specified vertices
        /// </summary>
        /// <param name="vertices">The vertices</param>
        /// <returns>The bounds</returns>
        private static Bounds2D ComputeBounds(List<Vector2F> vertices)
        {
            if (vertices.Count == 0)
            {
                return new Bounds2D(default, default);
            }

            float minX = vertices[0].X;
            float minY = vertices[0].Y;
            float maxX = minX;
            float maxY = minY;
            for (int i = 1; i < vertices.Count; i++)
            {
                minX = EngineMathF.Min(minX, vertices[i].X);
                minY = EngineMathF.Min(minY, vertices[i].Y);
                maxX = EngineMathF.Max(maxX, vertices[i].X);
                maxY = EngineMathF.Max(maxY, vertices[i].Y);
            }

            return new Bounds2D(new Vector2F(minX, minY), new Vector2F(maxX, maxY));
        }

        /// <summary>
        /// Computes the centroid using the specified vertices
        /// </summary>
        /// <param name="vertices">The vertices</param>
        /// <returns>The vector</returns>
        private static Vector2F ComputeCentroid(List<Vector2F> vertices)
        {
            if (vertices.Count == 0)
            {
                return default;
            }

            float x = 0f;
            float y = 0f;
            for (int i = 0; i < vertices.Count; i++)
            {
                x += vertices[i].X;
                y += vertices[i].Y;
            }

            return new Vector2F(x / vertices.Count, y / vertices.Count);
        }

        /// <summary>
        /// Crosses the a
        /// </summary>
        /// <param name="a">The </param>
        /// <param name="b">The </param>
        /// <param name="c">The </param>
        /// <returns>The float</returns>
        internal static float Cross(Vector2F a, Vector2F b, Vector2F c) =>
            (b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X);
    }

    /// <summary>Result of a polygon navmesh path query.</summary>
    public sealed class SceneNavMeshPath
    {
        /// <summary>Gets or sets whether a complete path was found.</summary>
        public bool Success { get; set; }

        /// <summary>Gets or sets whether the start or goal was snapped to the closest navmesh point.</summary>
        public bool SnappedStart { get; set; }

        /// <summary>Gets or sets whether the goal was snapped to the closest navmesh point.</summary>
        public bool SnappedGoal { get; set; }

        /// <summary>Gets the smoothed world-space waypoints from start to goal.</summary>
        public List<Vector2F> Points { get; } = new List<Vector2F>();

        /// <summary>Gets the polygon identifiers traversed by the path.</summary>
        public List<int> PolygonIds { get; } = new List<int>();

        /// <summary>Gets the straight-line length of <see cref="Points" />.</summary>
        public float Length { get; set; }

        /// <summary>Gets the number of expanded polygon nodes.</summary>
        public int ExpandedNodes { get; set; }

        /// <summary>Gets the mesh version this path was computed against.</summary>
        public int Version { get; set; }

        /// <summary>Gets the failure reason, empty on success.</summary>
        public string Error { get; set; } = string.Empty;
    }

    /// <summary>
    ///     Convex-polygon 2D navigation mesh with shared-edge portals, A* polygon search, funnel
    ///     string-pulling, closest-point queries and optional tilemap baking.
    /// </summary>
    public sealed class SceneNavMesh
    {
        /// <summary>
        /// The epsilon
        /// </summary>
        private const float Epsilon = 0.001f;
        /// <summary>
        /// The scene nav polygon
        /// </summary>
        private readonly List<SceneNavPolygon> _polygons = new List<SceneNavPolygon>();

        /// <summary>Gets the navigation mesh polygons.</summary>
        public IReadOnlyList<SceneNavPolygon> Polygons => _polygons;

        /// <summary>Gets the number of polygons.</summary>
        public int PolygonCount => _polygons.Count;

        /// <summary>Gets the content revision incremented when polygons are added or cleared.</summary>
        public int Version { get; private set; }

        /// <summary>Removes all polygons and increments the version.</summary>
        public void Clear()
        {
            if (_polygons.Count > 0)
            {
                _polygons.Clear();
                Version++;
            }
        }

        /// <summary>Adds a convex polygon described by its vertices.</summary>
        public bool TryAddPolygon(IReadOnlyList<Vector2F> vertices, out SceneNavPolygon polygon, float cost = 1f)
        {
            polygon = null;
            List<Vector2F> cleaned = CleanVertices(vertices);
            if (cleaned.Count < 3 || !IsConvex(cleaned))
            {
                return false;
            }

            polygon = new SceneNavPolygon(_polygons.Count == 0 ? 1 : _polygons[_polygons.Count - 1].Id + 1, cleaned, cost);
            _polygons.Add(polygon);
            Version++;
            return true;
        }

        /// <summary>Adds a convex polygon and returns it, or null when invalid.</summary>
        public SceneNavPolygon AddPolygon(params Vector2F[] vertices)
        {
            return TryAddPolygon(vertices, out SceneNavPolygon polygon) ? polygon : null;
        }

        /// <summary>Adds an axis-aligned rectangular walkable polygon.</summary>
        public SceneNavPolygon AddRectangle(Bounds2D bounds, float cost = 1f)
        {
            Vector2F min = bounds.Min;
            Vector2F max = bounds.Max;
            Vector2F[] vertices =
            {
                min,
                new Vector2F(max.X, min.Y),
                max,
                new Vector2F(min.X, max.Y)
            };
            TryAddPolygon(vertices, out SceneNavPolygon polygon, cost);
            return polygon;
        }

        /// <summary>Adds an axis-aligned rectangular walkable polygon by position and size.</summary>
        public SceneNavPolygon AddRectangle(float x, float y, float width, float height, float cost = 1f)
        {
            return AddRectangle(new Bounds2D(new Vector2F(x, y), new Vector2F(x + width, y + height)), cost);
        }

        /// <summary>Finds the polygon containing a point or zero.</summary>
        public int FindPolygon(Vector2F point)
        {
            for (int i = 0; i < _polygons.Count; i++)
            {
                if (_polygons[i].Contains(point))
                {
                    return _polygons[i].Id;
                }
            }

            return 0;
        }

        /// <summary>Finds the closest navmesh point to an arbitrary world point.</summary>
        public bool TryGetClosestPoint(Vector2F point, out Vector2F closest, out int polygonId)
        {
            closest = default;
            polygonId = 0;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < _polygons.Count; i++)
            {
                Vector2F candidate = _polygons[i].ClosestPoint(point);
                float dx = candidate.X - point.X;
                float dy = candidate.Y - point.Y;
                float distance = dx * dx + dy * dy;
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    closest = candidate;
                    polygonId = _polygons[i].Id;
                }
            }

            return polygonId != 0;
        }

        /// <summary>Finds a smoothed path between two world points on the mesh.</summary>
        public bool TryFindPath(Vector2F start, Vector2F goal, out SceneNavMeshPath path, out string error)
        {
            return TryFindPath(start, goal, null, out path, out error);
        }

        /// <summary>Finds a smoothed path using the supplied search options.</summary>
        public bool TryFindPath(Vector2F start, Vector2F goal, SceneNavPathOptions options,
            out SceneNavMeshPath path, out string error)
        {
            options ??= new SceneNavPathOptions();
            path = new SceneNavMeshPath { Version = Version };
            error = string.Empty;
            if (_polygons.Count == 0)
            {
                error = "Navigation mesh has no polygons.";
                path.Error = error;
                return false;
            }

            if (options.MaxExpansions <= 0)
            {
                error = "MaxExpansions must be positive.";
                path.Error = error;
                return false;
            }

            if (float.IsNaN(start.X) || float.IsNaN(start.Y) || float.IsNaN(goal.X) || float.IsNaN(goal.Y) ||
                float.IsInfinity(start.X) || float.IsInfinity(start.Y) || float.IsInfinity(goal.X) || float.IsInfinity(goal.Y))
            {
                error = "Start or goal is not finite.";
                path.Error = error;
                return false;
            }

            SceneNavPolygon startPolygon = FindPolygonObject(start);
            if (startPolygon == null)
            {
                if (!TryGetClosestPoint(start, out Vector2F closestStart, out int startId))
                {
                    error = "Start is outside the navigation mesh.";
                    path.Error = error;
                    return false;
                }

                start = closestStart;
                startPolygon = FindPolygonById(startId);
                path.SnappedStart = true;
            }

            SceneNavPolygon goalPolygon = FindPolygonObject(goal);
            if (goalPolygon == null)
            {
                if (!TryGetClosestPoint(goal, out Vector2F closestGoal, out int goalId))
                {
                    error = "Goal is outside the navigation mesh.";
                    path.Error = error;
                    return false;
                }

                goal = closestGoal;
                goalPolygon = FindPolygonById(goalId);
                path.SnappedGoal = true;
            }

            if (startPolygon.Id == goalPolygon.Id)
            {
                path.Success = true;
                path.Points.Add(start);
                if (DistanceSquared(start, goal) > 0.0000001f)
                {
                    path.Points.Add(goal);
                }

                path.PolygonIds.Add(startPolygon.Id);
                path.Length = PathLength(path.Points);
                return true;
            }

            List<int> chain = FindPolygonPath(startPolygon, goalPolygon, options, out int expanded, out error);
            path.ExpandedNodes = expanded;
            if (chain == null)
            {
                path.Error = error;
                return false;
            }

            path.PolygonIds.AddRange(chain);
            List<Portal> portals = new List<Portal>();
            portals.Add(new Portal(start, start));
            for (int i = 0; i < chain.Count - 1; i++)
            {
                SceneNavPolygon from = FindPolygonById(chain[i]);
                SceneNavPolygon to = FindPolygonById(chain[i + 1]);
                TryGetSharedEdge(from, to, out Vector2F a, out Vector2F b);
                float side = SceneNavPolygon.Cross(from.Centroid, to.Centroid, a);
                Vector2F left = side >= 0f ? b : a;
                Vector2F right = side >= 0f ? a : b;
                portals.Add(new Portal(left, right));
            }

            portals.Add(new Portal(goal, goal));
            StringPull(portals, path.Points);
            path.Length = PathLength(path.Points);
            path.Success = true;
            return true;
        }

        /// <summary>Builds a cell-based polygon navmesh from a tilemap layer using the grid baker.</summary>
        public static bool TryBuildFromTileMap(TileMap map, int layerIndex, out SceneNavMesh mesh, out string error,
            int agentRadiusCells = 0)
        {
            mesh = new SceneNavMesh();
            if (!SceneNavGrid.TryBuildFromTileMap(map, layerIndex, out SceneNavGrid grid, out error, agentRadiusCells))
            {
                return false;
            }

            float cellWidth = map.TileSet.TileWidth > 0f ? map.TileSet.TileWidth : grid.CellSize;
            float cellHeight = map.TileSet.TileHeight > 0f ? map.TileSet.TileHeight : grid.CellSize;
            int added = 0;
            for (int y = 0; y < grid.Height; y++)
            {
                for (int x = 0; x < grid.Width; x++)
                {
                    if (grid.IsBlocked(x, y))
                    {
                        continue;
                    }

                    Vector2F center = grid.CellToWorldCenter(x, y);
                    float cost = grid.GetCost(x, y);
                    mesh.AddRectangle(center.X - cellWidth * 0.5f, center.Y - cellHeight * 0.5f, cellWidth, cellHeight, cost);
                    added++;
                }
            }

            if (added == 0)
            {
                error = "Tilemap layer has no walkable cells.";
                mesh = null;
                return false;
            }

            return true;
        }

        /// <summary>
        /// Finds the polygon object using the specified point
        /// </summary>
        /// <param name="point">The point</param>
        /// <returns>The scene nav polygon</returns>
        private SceneNavPolygon FindPolygonObject(Vector2F point)
        {
            for (int i = 0; i < _polygons.Count; i++)
            {
                if (_polygons[i].Contains(point))
                {
                    return _polygons[i];
                }
            }

            return null;
        }

        /// <summary>
        /// Finds the polygon by id using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The scene nav polygon</returns>
        private SceneNavPolygon FindPolygonById(int id)
        {
            for (int i = 0; i < _polygons.Count; i++)
            {
                if (_polygons[i].Id == id)
                {
                    return _polygons[i];
                }
            }

            return null;
        }

        /// <summary>
        /// Finds the polygon path using the specified start
        /// </summary>
        /// <param name="start">The start</param>
        /// <param name="goal">The goal</param>
        /// <param name="options">The options</param>
        /// <param name="expanded">The expanded</param>
        /// <param name="error">The error</param>
        /// <returns>The chain</returns>
        private List<int> FindPolygonPath(SceneNavPolygon start, SceneNavPolygon goal, SceneNavPathOptions options,
            out int expanded, out string error)
        {
            error = string.Empty;
            expanded = 0;
            int count = _polygons.Count;
            float[] gScore = new float[count];
            float[] fScore = new float[count];
            int[] cameFrom = new int[count];
            bool[] closed = new bool[count];
            int startIndex = IndexOf(start);
            int goalIndex = IndexOf(goal);
            for (int i = 0; i < count; i++)
            {
                gScore[i] = float.PositiveInfinity;
                fScore[i] = float.PositiveInfinity;
                cameFrom[i] = -1;
            }

            gScore[startIndex] = 0f;
            fScore[startIndex] = DistanceSquared(_polygons[startIndex].Centroid, _polygons[goalIndex].Centroid);
            bool found = false;
            for (int iteration = 0; iteration < count; iteration++)
            {
                int current = -1;
                float best = float.PositiveInfinity;
                for (int i = 0; i < count; i++)
                {
                    if (!closed[i] && fScore[i] < best - 0.00001f)
                    {
                        best = fScore[i];
                        current = i;
                    }
                }

                if (current < 0)
                {
                    break;
                }

                if (current == goalIndex)
                {
                    found = true;
                    break;
                }

                if (expanded >= options.MaxExpansions)
                {
                    error = "A* expansion budget exceeded (" + options.MaxExpansions + ").";
                    break;
                }

                closed[current] = true;
                expanded++;
                SceneNavPolygon currentPolygon = _polygons[current];
                for (int neighbor = 0; neighbor < count; neighbor++)
                {
                    if (neighbor == current || closed[neighbor])
                    {
                        continue;
                    }

                    SceneNavPolygon candidate = _polygons[neighbor];
                    if (!TryGetSharedEdge(currentPolygon, candidate, out _, out _))
                    {
                        continue;
                    }

                    float stepCost = Distance(currentPolygon.Centroid, candidate.Centroid) * candidate.Cost;
                    float tentative = gScore[current] + stepCost;
                    if (tentative < gScore[neighbor] - 0.00001f)
                    {
                        gScore[neighbor] = tentative;
                        fScore[neighbor] = tentative + EngineMathF.Sqrt(
                            DistanceSquared(candidate.Centroid, _polygons[goalIndex].Centroid));
                        cameFrom[neighbor] = current;
                    }
                }
            }

            if (!found)
            {
                if (string.IsNullOrEmpty(error))
                {
                    error = "Goal polygon is unreachable.";
                }

                return null;
            }

            List<int> chain = new List<int>();
            int cursor = goalIndex;
            while (cursor != -1)
            {
                chain.Add(_polygons[cursor].Id);
                if (cursor == startIndex)
                {
                    break;
                }

                cursor = cameFrom[cursor];
            }

            chain.Reverse();
            return chain;
        }

        /// <summary>
        /// Indexes the of using the specified polygon
        /// </summary>
        /// <param name="polygon">The polygon</param>
        /// <returns>The int</returns>
        private int IndexOf(SceneNavPolygon polygon)
        {
            for (int i = 0; i < _polygons.Count; i++)
            {
                if (_polygons[i].Id == polygon.Id)
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>
        /// Tries the get shared edge using the specified a
        /// </summary>
        /// <param name="a">The </param>
        /// <param name="b">The </param>
        /// <param name="first">The first</param>
        /// <param name="second">The second</param>
        /// <returns>The bool</returns>
        private static bool TryGetSharedEdge(SceneNavPolygon a, SceneNavPolygon b, out Vector2F first, out Vector2F second)
        {
            first = default;
            second = default;
            if (a == null || b == null || a.Vertices.Count < 3 || b.Vertices.Count < 3)
            {
                return false;
            }

            for (int i = 0; i < a.Vertices.Count; i++)
            {
                Vector2F a0 = a.Vertices[i];
                Vector2F a1 = a.Vertices[(i + 1) % a.Vertices.Count];
                float ax = a1.X - a0.X;
                float ay = a1.Y - a0.Y;
                float aLengthSquared = ax * ax + ay * ay;
                if (aLengthSquared <= 0.0000001f)
                {
                    continue;
                }

                for (int j = 0; j < b.Vertices.Count; j++)
                {
                    Vector2F b0 = b.Vertices[j];
                    Vector2F b1 = b.Vertices[(j + 1) % b.Vertices.Count];
                    float bx = b1.X - b0.X;
                    float by = b1.Y - b0.Y;
                    if (Math.Abs(ax * by - ay * bx) > 0.001f)
                    {
                        continue;
                    }

                    if (Math.Abs((b0.X - a0.X) * ay - (b0.Y - a0.Y) * ax) > 0.001f ||
                        Math.Abs((b1.X - a0.X) * ay - (b1.Y - a0.Y) * ax) > 0.001f)
                    {
                        continue;
                    }

                    float t0 = ((b0.X - a0.X) * ax + (b0.Y - a0.Y) * ay) / aLengthSquared;
                    float t1 = ((b1.X - a0.X) * ax + (b1.Y - a0.Y) * ay) / aLengthSquared;
                    float min = EngineMathF.Max(0f, EngineMathF.Min(t0, t1));
                    float max = EngineMathF.Min(1f, EngineMathF.Max(t0, t1));
                    if (max - min <= 0.0001f)
                    {
                        continue;
                    }

                    first = new Vector2F(a0.X + ax * min, a0.Y + ay * min);
                    second = new Vector2F(a0.X + ax * max, a0.Y + ay * max);
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// The portal
        /// </summary>
        private readonly struct Portal
        {
            /// <summary>
            /// Initializes a new instance of the <see cref="Portal"/> class
            /// </summary>
            /// <param name="left">The left</param>
            /// <param name="right">The right</param>
            public Portal(Vector2F left, Vector2F right)
            {
                Left = left;
                Right = right;
            }

            /// <summary>
            /// Gets the value of the left
            /// </summary>
            public Vector2F Left { get; }
            /// <summary>
            /// Gets the value of the right
            /// </summary>
            public Vector2F Right { get; }
        }

        /// <summary>
        /// Strings the pull using the specified portals
        /// </summary>
        /// <param name="portals">The portals</param>
        /// <param name="path">The path</param>
        private static void StringPull(List<Portal> portals, List<Vector2F> path)
        {
            path.Clear();
            Vector2F apex = portals[0].Left;
            Vector2F left = portals[0].Left;
            Vector2F right = portals[0].Right;
            int apexIndex = 0;
            int leftIndex = 0;
            int rightIndex = 0;
            path.Add(apex);
            for (int i = 1; i < portals.Count; i++)
            {
                Vector2F newLeft = portals[i].Left;
                Vector2F newRight = portals[i].Right;
                if (SceneNavPolygon.Cross(apex, right, newRight) <= 0f)
                {
                    if (Near(apex, right) || SceneNavPolygon.Cross(apex, left, newRight) > 0f)
                    {
                        right = newRight;
                        rightIndex = i;
                    }
                    else
                    {
                        path.Add(left);
                        apex = left;
                        apexIndex = leftIndex;
                        left = apex;
                        right = apex;
                        leftIndex = apexIndex;
                        rightIndex = apexIndex;
                        i = apexIndex;
                        continue;
                    }
                }

                if (SceneNavPolygon.Cross(apex, left, newLeft) >= 0f)
                {
                    if (Near(apex, left) || SceneNavPolygon.Cross(apex, right, newLeft) < 0f)
                    {
                        left = newLeft;
                        leftIndex = i;
                    }
                    else
                    {
                        path.Add(right);
                        apex = right;
                        apexIndex = rightIndex;
                        left = apex;
                        right = apex;
                        leftIndex = apexIndex;
                        rightIndex = apexIndex;
                        i = apexIndex;
                    }
                }
            }

            Vector2F end = portals[portals.Count - 1].Left;
            if (!Near(path[path.Count - 1], end))
            {
                path.Add(end);
            }
        }

        /// <summary>
        /// Cleans the vertices using the specified vertices
        /// </summary>
        /// <param name="vertices">The vertices</param>
        /// <returns>The cleaned</returns>
        private static List<Vector2F> CleanVertices(IReadOnlyList<Vector2F> vertices)
        {
            List<Vector2F> cleaned = new List<Vector2F>();
            if (vertices == null)
            {
                return cleaned;
            }

            for (int i = 0; i < vertices.Count; i++)
            {
                Vector2F current = vertices[i];
                if (float.IsNaN(current.X) || float.IsNaN(current.Y) || float.IsInfinity(current.X) || float.IsInfinity(current.Y))
                {
                    return new List<Vector2F>();
                }

                if (cleaned.Count == 0 || !Near(cleaned[cleaned.Count - 1], current))
                {
                    cleaned.Add(current);
                }
            }

            if (cleaned.Count > 1 && Near(cleaned[0], cleaned[cleaned.Count - 1]))
            {
                cleaned.RemoveAt(cleaned.Count - 1);
            }

            return cleaned;
        }

        /// <summary>
        /// Ises the convex using the specified vertices
        /// </summary>
        /// <param name="vertices">The vertices</param>
        /// <returns>The bool</returns>
        private static bool IsConvex(List<Vector2F> vertices)
        {
            bool positive = false;
            bool negative = false;
            for (int i = 0; i < vertices.Count; i++)
            {
                Vector2F a = vertices[i];
                Vector2F b = vertices[(i + 1) % vertices.Count];
                Vector2F c = vertices[(i + 2) % vertices.Count];
                float cross = SceneNavPolygon.Cross(a, b, c);
                if (cross > 0.0001f)
                {
                    positive = true;
                }
                else if (cross < -0.0001f)
                {
                    negative = true;
                }

                if (positive && negative)
                {
                    return false;
                }
            }

            return positive || negative;
        }

        /// <summary>
        /// Nears the a
        /// </summary>
        /// <param name="a">The </param>
        /// <param name="b">The </param>
        /// <returns>The bool</returns>
        private static bool Near(Vector2F a, Vector2F b) =>
            Math.Abs(a.X - b.X) <= Epsilon && Math.Abs(a.Y - b.Y) <= Epsilon;

        /// <summary>
        /// Distances the squared using the specified a
        /// </summary>
        /// <param name="a">The </param>
        /// <param name="b">The </param>
        /// <returns>The float</returns>
        private static float DistanceSquared(Vector2F a, Vector2F b)
        {
            float dx = a.X - b.X;
            float dy = a.Y - b.Y;
            return dx * dx + dy * dy;
        }

        /// <summary>
        /// Distances the a
        /// </summary>
        /// <param name="a">The </param>
        /// <param name="b">The </param>
        /// <returns>The float</returns>
        private static float Distance(Vector2F a, Vector2F b) => EngineMathF.Sqrt(DistanceSquared(a, b));

        /// <summary>
        /// Paths the length using the specified points
        /// </summary>
        /// <param name="points">The points</param>
        /// <returns>The length</returns>
        private static float PathLength(List<Vector2F> points)
        {
            float length = 0f;
            for (int i = 1; i < points.Count; i++)
            {
                length += Distance(points[i - 1], points[i]);
            }

            return length;
        }
    }
}
