using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.App.Engine.Engine2D
{
    /// <summary>Vector path segment kind.</summary>
    public enum SceneVectorSegmentKind
    {
        /// <summary>
        /// The line scene vector segment kind
        /// </summary>
        Line,
        /// <summary>
        /// The quadratic scene vector segment kind
        /// </summary>
        Quadratic,
        /// <summary>
        /// The cubic scene vector segment kind
        /// </summary>
        Cubic
    }

    /// <summary>A line or Bezier segment in a vector path.</summary>
    public readonly struct SceneVectorSegment
    {
        /// <summary>Initializes a segment.</summary>
        public SceneVectorSegment(SceneVectorSegmentKind kind, Vector2F from, Vector2F control1, Vector2F control2,
            Vector2F to)
        {
            Kind = kind;
            From = from;
            Control1 = control1;
            Control2 = control2;
            To = to;
        }

        /// <summary>Gets the segment kind.</summary>
        public SceneVectorSegmentKind Kind { get; }

        /// <summary>Gets the start point.</summary>
        public Vector2F From { get; }

        /// <summary>Gets the first control point.</summary>
        public Vector2F Control1 { get; }

        /// <summary>Gets the second control point.</summary>
        public Vector2F Control2 { get; }

        /// <summary>Gets the end point.</summary>
        public Vector2F To { get; }
    }

    /// <summary>Editable open/closed vector path made of lines, quadratic and cubic Bezier segments.</summary>
    public sealed class SceneVectorPath
    {
        /// <summary>Gets the ordered segments.</summary>
        public List<SceneVectorSegment> Segments { get; } = new List<SceneVectorSegment>();

        /// <summary>Gets or sets whether the last point connects back to the start.</summary>
        public bool Closed { get; set; }

        /// <summary>Gets or sets the content revision incremented on path edits.</summary>
        public int Revision { get; private set; }

        /// <summary>Appends a line segment.</summary>
        public SceneVectorPath LineTo(Vector2F from, Vector2F to)
        {
            Segments.Add(new SceneVectorSegment(SceneVectorSegmentKind.Line, from, default, default, to));
            Revision++;
            return this;
        }

        /// <summary>Appends a quadratic Bezier segment.</summary>
        public SceneVectorPath QuadraticTo(Vector2F from, Vector2F control, Vector2F to)
        {
            Segments.Add(new SceneVectorSegment(SceneVectorSegmentKind.Quadratic, from, control, control, to));
            Revision++;
            return this;
        }

        /// <summary>Appends a cubic Bezier segment.</summary>
        public SceneVectorPath CubicTo(Vector2F from, Vector2F control1, Vector2F control2, Vector2F to)
        {
            Segments.Add(new SceneVectorSegment(SceneVectorSegmentKind.Cubic, from, control1, control2, to));
            Revision++;
            return this;
        }

        /// <summary>Adds a rectangle contour as line segments.</summary>
        public SceneVectorPath AddRectangle(Vector2F origin, Vector2F size)
        {
            Vector2F a = origin;
            Vector2F b = new Vector2F(origin.X + size.X, origin.Y);
            Vector2F c = new Vector2F(origin.X + size.X, origin.Y + size.Y);
            Vector2F d = new Vector2F(origin.X, origin.Y + size.Y);
            LineTo(a, b).LineTo(b, c).LineTo(c, d).LineTo(d, a);
            Closed = true;
            return this;
        }

        /// <summary>Adds an ellipse approximation using cubic Bezier kappa segments.</summary>
        public SceneVectorPath AddCircle(Vector2F center, float radius)
        {
            const float kappa = 0.5522848f;
            float r = EngineMathF.Max(0.0001f, radius);
            float k = r * kappa;
            Vector2F top = new Vector2F(center.X, center.Y - r);
            Vector2F right = new Vector2F(center.X + r, center.Y);
            Vector2F bottom = new Vector2F(center.X, center.Y + r);
            Vector2F left = new Vector2F(center.X - r, center.Y);
            CubicTo(top, new Vector2F(center.X + k, center.Y - r), new Vector2F(center.X + r, center.Y - k), right);
            CubicTo(right, new Vector2F(center.X + r, center.Y + k), new Vector2F(center.X + k, center.Y + r), bottom);
            CubicTo(bottom, new Vector2F(center.X - k, center.Y + r), new Vector2F(center.X - r, center.Y + k), left);
            CubicTo(left, new Vector2F(center.X - r, center.Y - k), new Vector2F(center.X - k, center.Y - r), top);
            Closed = true;
            return this;
        }

        /// <summary>Samples the path into a polyline using adaptive flatness tolerance.</summary>
        public List<Vector2F> Sample(float tolerance = 0.5f, int maxSegmentsPerCurve = 64)
        {
            List<Vector2F> points = new List<Vector2F>();
            float tol = EngineMathF.Max(0.0001f, tolerance);
            int maxDepth = EngineMath.Clamp(maxSegmentsPerCurve, 1, 256);
            if (Segments.Count == 0)
            {
                return points;
            }

            points.Add(Segments[0].From);
            for (int i = 0; i < Segments.Count; i++)
            {
                SceneVectorSegment segment = Segments[i];
                switch (segment.Kind)
                {
                    case SceneVectorSegmentKind.Line:
                        AddIfDistinct(points, segment.To);
                        break;
                    case SceneVectorSegmentKind.Quadratic:
                        SubdivideQuadratic(points, segment.From, segment.Control1, segment.To, tol, maxDepth, 0);
                        break;
                    case SceneVectorSegmentKind.Cubic:
                        SubdivideCubic(points, segment.From, segment.Control1, segment.Control2, segment.To, tol,
                            maxDepth, 0);
                        break;
                }
            }

            if (Closed && points.Count > 1 &&
                DistanceSquared(points[0], points[points.Count - 1]) > 0.000001f)
            {
                points.Add(points[0]);
            }

            return points;
        }

        /// <summary>Returns a deep copy of the path.</summary>
        public SceneVectorPath Clone()
        {
            SceneVectorPath clone = new SceneVectorPath { Closed = Closed };
            clone.Segments.AddRange(Segments);
            return clone;
        }

        /// <summary>
        /// Subdivides the quadratic using the specified points
        /// </summary>
        /// <param name="points">The points</param>
        /// <param name="p0">The </param>
        /// <param name="p1">The </param>
        /// <param name="p2">The </param>
        /// <param name="tolerance">The tolerance</param>
        /// <param name="maxDepth">The max depth</param>
        /// <param name="depth">The depth</param>
        private static void SubdivideQuadratic(List<Vector2F> points, Vector2F p0, Vector2F p1, Vector2F p2,
            float tolerance, int maxDepth, int depth)
        {
            if (depth >= maxDepth || DistancePointToLine(p1, p0, p2) <= tolerance)
            {
                AddIfDistinct(points, p2);
                return;
            }

            Vector2F a = Midpoint(p0, p1);
            Vector2F b = Midpoint(p1, p2);
            Vector2F mid = Midpoint(a, b);
            SubdivideQuadratic(points, p0, a, mid, tolerance, maxDepth, depth + 1);
            SubdivideQuadratic(points, mid, b, p2, tolerance, maxDepth, depth + 1);
        }

        /// <summary>
        /// Subdivides the cubic using the specified points
        /// </summary>
        /// <param name="points">The points</param>
        /// <param name="p0">The </param>
        /// <param name="p1">The </param>
        /// <param name="p2">The </param>
        /// <param name="p3">The </param>
        /// <param name="tolerance">The tolerance</param>
        /// <param name="maxDepth">The max depth</param>
        /// <param name="depth">The depth</param>
        private static void SubdivideCubic(List<Vector2F> points, Vector2F p0, Vector2F p1, Vector2F p2, Vector2F p3,
            float tolerance, int maxDepth, int depth)
        {
            if (depth >= maxDepth || EngineMathF.Max(DistancePointToLine(p1, p0, p3), DistancePointToLine(p2, p0, p3)) <= tolerance)
            {
                AddIfDistinct(points, p3);
                return;
            }

            Vector2F a = Midpoint(p0, p1);
            Vector2F b = Midpoint(p1, p2);
            Vector2F c = Midpoint(p2, p3);
            Vector2F d = Midpoint(a, b);
            Vector2F e = Midpoint(b, c);
            Vector2F mid = Midpoint(d, e);
            SubdivideCubic(points, p0, a, d, mid, tolerance, maxDepth, depth + 1);
            SubdivideCubic(points, mid, e, c, p3, tolerance, maxDepth, depth + 1);
        }

        /// <summary>
        /// Adds the if distinct using the specified points
        /// </summary>
        /// <param name="points">The points</param>
        /// <param name="point">The point</param>
        private static void AddIfDistinct(List<Vector2F> points, Vector2F point)
        {
            if (DistanceSquared(points[points.Count - 1], point) > 0.0000000001f)
            {
                points.Add(point);
            }
        }

        /// <summary>
        /// Midpoints the a
        /// </summary>
        /// <param name="a">The </param>
        /// <param name="b">The </param>
        /// <returns>The vector</returns>
        private static Vector2F Midpoint(Vector2F a, Vector2F b) => new Vector2F((a.X + b.X) * 0.5f, (a.Y + b.Y) * 0.5f);

        /// <summary>
        /// Distances the point to line using the specified point
        /// </summary>
        /// <param name="point">The point</param>
        /// <param name="a">The </param>
        /// <param name="b">The </param>
        /// <returns>The float</returns>
        private static float DistancePointToLine(Vector2F point, Vector2F a, Vector2F b)
        {
            float dx = b.X - a.X;
            float dy = b.Y - a.Y;
            float length = EngineMathF.Sqrt(dx * dx + dy * dy);
            if (length <= 0.00001f)
            {
                return EngineMathF.Sqrt(DistanceSquared(point, a));
            }

            return EngineMathF.Abs(dy * point.X - dx * point.Y + b.X * a.Y - b.Y * a.X) / length;
        }

        /// <summary>
        /// Distances the squared using the specified a
        /// </summary>
        /// <param name="a">The </param>
        /// <param name="b">The </param>
        /// <returns>The float</returns>
        private static float DistanceSquared(Vector2F a, Vector2F b) => DistanceSquaredStatic(a, b);

        /// <summary>
        /// Distances the squared static using the specified a
        /// </summary>
        /// <param name="a">The </param>
        /// <param name="b">The </param>
        /// <returns>The float</returns>
        private static float DistanceSquaredStatic(Vector2F a, Vector2F b)
        {
            float dx = a.X - b.X;
            float dy = a.Y - b.Y;
            return dx * dx + dy * dy;
        }
    }

    /// <summary>A triangulated vector mesh with validated indices and area helper.</summary>
    public sealed class SceneVectorMesh
    {
        /// <summary>Gets the vertices.</summary>
        public List<Vector2F> Vertices { get; } = new List<Vector2F>();

        /// <summary>Gets the triangle indices (three per triangle).</summary>
        public List<int> Indices { get; } = new List<int>();

        /// <summary>Gets the number of triangles.</summary>
        public int TriangleCount => Indices.Count / 3;

        /// <summary>Computes the unsigned mesh area.</summary>
        public float ComputeArea()
        {
            float area = 0f;
            for (int i = 0; i + 2 < Indices.Count; i += 3)
            {
                Vector2F a = Vertices[Indices[i]];
                Vector2F b = Vertices[Indices[i + 1]];
                Vector2F c = Vertices[Indices[i + 2]];
                area += EngineMathF.Abs((b.X - a.X) * (c.Y - a.Y) - (c.X - a.X) * (b.Y - a.Y)) * 0.5f;
            }

            return area;
        }

        /// <summary>Validates index bounds and finite vertex coordinates.</summary>
        public bool Validate(out string error)
        {
            error = string.Empty;
            if (Indices.Count % 3 != 0)
            {
                error = "Triangle index count must be a multiple of three.";
                return false;
            }

            for (int i = 0; i < Vertices.Count; i++)
            {
                if (float.IsNaN(Vertices[i].X) || float.IsNaN(Vertices[i].Y) || float.IsInfinity(Vertices[i].X) ||
                    float.IsInfinity(Vertices[i].Y))
                {
                    error = "Mesh contains a non-finite vertex.";
                    return false;
                }
            }

            for (int i = 0; i < Indices.Count; i++)
            {
                if (Indices[i] < 0 || Indices[i] >= Vertices.Count)
                {
                    error = "Mesh index out of range: " + Indices[i];
                    return false;
                }
            }

            return true;
        }

        /// <summary>Returns world bounds of vertices.</summary>
        public Bounds2D GetBounds()
        {
            if (Vertices.Count == 0)
            {
                return default;
            }

            float minX = Vertices[0].X;
            float minY = Vertices[0].Y;
            float maxX = minX;
            float maxY = minY;
            for (int i = 1; i < Vertices.Count; i++)
            {
                minX = EngineMathF.Min(minX, Vertices[i].X);
                minY = EngineMathF.Min(minY, Vertices[i].Y);
                maxX = EngineMathF.Max(maxX, Vertices[i].X);
                maxY = EngineMathF.Max(maxY, Vertices[i].Y);
            }

            return new Bounds2D(new Vector2F(minX, minY), new Vector2F(maxX, maxY));
        }
    }

    /// <summary>Ear-clipping tessellator for simple polygons and polygons with bridged holes.</summary>
    public static class SceneVectorTessellator
    {
        /// <summary>Triangulates a simple contour with optional holes; returns false with diagnostics on failure.</summary>
        public static bool TryTessellate(IReadOnlyList<Vector2F> contour, IReadOnlyList<IReadOnlyList<Vector2F>> holes,
            out SceneVectorMesh mesh, out string error)
        {
            mesh = null;
            error = string.Empty;
            if (contour == null || contour.Count < 3)
            {
                error = "A contour requires at least three vertices.";
                return false;
            }

            List<Vector2F> polygon = new List<Vector2F>(contour);
            RemoveDuplicateClosingPoint(polygon);
            if (polygon.Count < 3)
            {
                error = "Contour is degenerate after removing duplicate points.";
                return false;
            }

            if (SignedArea(polygon) < 0f)
            {
                polygon.Reverse();
            }

            if (HasSelfIntersection(polygon))
            {
                error = "Polygon could not be triangulated (self-intersecting contour).";
                return false;
            }

            if (holes != null)
            {
                List<List<Vector2F>> normalizedHoles = new List<List<Vector2F>>();
                for (int i = 0; i < holes.Count; i++)
                {
                    if (holes[i] == null || holes[i].Count < 3)
                    {
                        error = "Hole " + i + " requires at least three vertices.";
                        return false;
                    }

                    List<Vector2F> hole = new List<Vector2F>(holes[i]);
                    RemoveDuplicateClosingPoint(hole);
                    if (hole.Count < 3)
                    {
                        error = "Hole " + i + " is degenerate.";
                        return false;
                    }

                    if (HasSelfIntersection(hole))
                    {
                        error = "Hole " + i + " is self-intersecting.";
                        return false;
                    }

                    if (SignedArea(hole) > 0f)
                    {
                        hole.Reverse(); // holes must be clockwise.
                    }

                    normalizedHoles.Add(hole);
                }

                normalizedHoles.Sort((a, b) => MaxX(b).CompareTo(MaxX(a)));
                for (int i = 0; i < normalizedHoles.Count; i++)
                {
                    if (!BridgeHole(polygon, normalizedHoles[i], out string bridgeError))
                    {
                        error = bridgeError;
                        return false;
                    }
                }
            }

            if (polygon.Count > 256)
            {
                error = "Polygon vertex limit exceeded (256).";
                return false;
            }

            List<int> triangles = EarClip(polygon, out error);
            if (triangles == null)
            {
                return false;
            }

            SceneVectorMesh result = new SceneVectorMesh();
            result.Vertices.AddRange(polygon);
            result.Indices.AddRange(triangles);
            result.Validate(out _);

            mesh = result;
            return true;
        }

        /// <summary>Computes the signed shoelace area (positive for counter-clockwise in Y-down becomes inverted semantic; used consistently).</summary>
        public static float SignedArea(IReadOnlyList<Vector2F> points)
        {
            float sum = 0f;
            for (int i = 0; i < points.Count; i++)
            {
                Vector2F a = points[i];
                Vector2F b = points[(i + 1) % points.Count];
                sum += a.X * b.Y - b.X * a.Y;
            }

            return sum * 0.5f;
        }

        /// <summary>
        /// Removes the duplicate closing point using the specified points
        /// </summary>
        /// <param name="points">The points</param>
        private static void RemoveDuplicateClosingPoint(List<Vector2F> points)
        {
            while (points.Count > 1 && DistanceSquared(points[0], points[points.Count - 1]) < 0.00000001f)
            {
                points.RemoveAt(points.Count - 1);
            }
        }

        /// <summary>
        /// Hases the self intersection using the specified points
        /// </summary>
        /// <param name="points">The points</param>
        /// <returns>The bool</returns>
        private static bool HasSelfIntersection(List<Vector2F> points)
        {
            int count = points.Count;
            for (int i = 0; i < count; i++)
            {
                Vector2F a = points[i];
                Vector2F b = points[(i + 1) % count];
                for (int j = i + 1; j < count; j++)
                {
                    if (j == i || (j + 1) % count == i || (i + 1) % count == j)
                    {
                        continue;
                    }

                    Vector2F c = points[j];
                    Vector2F d = points[(j + 1) % count];
                    if (ProperSegmentsIntersect(a, b, c, d))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// Propers the segments intersect using the specified a
        /// </summary>
        /// <param name="a">The </param>
        /// <param name="b">The </param>
        /// <param name="c">The </param>
        /// <param name="d">The </param>
        /// <returns>The bool</returns>
        private static bool ProperSegmentsIntersect(Vector2F a, Vector2F b, Vector2F c, Vector2F d)
        {
            if (SamePoint(a, c) || SamePoint(a, d) || SamePoint(b, c) || SamePoint(b, d))
            {
                return false;
            }

            float d1 = Cross(a, b, c);
            float d2 = Cross(a, b, d);
            float d3 = Cross(c, d, a);
            float d4 = Cross(c, d, b);
            return ((d1 > 0.000001f && d2 < -0.000001f) || (d1 < -0.000001f && d2 > 0.000001f)) &&
                   ((d3 > 0.000001f && d4 < -0.000001f) || (d3 < -0.000001f && d4 > 0.000001f));
        }

        /// <summary>
        /// Maxes the x using the specified points
        /// </summary>
        /// <param name="points">The points</param>
        /// <returns>The max</returns>
        private static float MaxX(List<Vector2F> points)
        {
            float max = points[0].X;
            for (int i = 1; i < points.Count; i++)
            {
                max = EngineMathF.Max(max, points[i].X);
            }

            return max;
        }

        /// <summary>
        /// Bridges the hole using the specified outer
        /// </summary>
        /// <param name="outer">The outer</param>
        /// <param name="hole">The hole</param>
        /// <param name="error">The error</param>
        /// <returns>The bool</returns>
        private static bool BridgeHole(List<Vector2F> outer, List<Vector2F> hole, out string error)
        {
            error = string.Empty;
            int holeIndex = 0;
            for (int i = 1; i < hole.Count; i++)
            {
                if (hole[i].X > hole[holeIndex].X ||
                    EngineMathF.Abs(hole[i].X - hole[holeIndex].X) < 0.00001f && hole[i].Y < hole[holeIndex].Y)
                {
                    holeIndex = i;
                }
            }

            Vector2F holePoint = hole[holeIndex];
            // Find the closest edge intersection on the +X ray.
            int bestEdge = -1;
            float bestX = float.PositiveInfinity;
            float bestY = 0f;
            for (int i = 0; i < outer.Count; i++)
            {
                Vector2F a = outer[i];
                Vector2F b = outer[(i + 1) % outer.Count];
                float minY = EngineMathF.Min(a.Y, b.Y);
                float maxY = EngineMathF.Max(a.Y, b.Y);
                if (holePoint.Y < minY - 0.00001f || holePoint.Y > maxY + 0.00001f ||
                    EngineMathF.Abs(a.Y - b.Y) < 0.00001f)
                {
                    continue;
                }

                float t = (holePoint.Y - a.Y) / (b.Y - a.Y);
                float intersectionX = a.X + (b.X - a.X) * t;
                if (intersectionX >= holePoint.X - 0.00001f && intersectionX < bestX)
                {
                    bestX = intersectionX;
                    bestEdge = i;
                    bestY = holePoint.Y;
                }
            }

            if (bestEdge < 0)
            {
                error = "Hole cannot be bridged to the outer contour (no ray intersection).";
                return false;
            }

            int bridgeOuter = bestEdge;
            Vector2F candidateA = outer[bestEdge];
            Vector2F candidateB = outer[(bestEdge + 1) % outer.Count];
            if (DistanceSquared(candidateB, new Vector2F(bestX, bestY)) <
                DistanceSquared(candidateA, new Vector2F(bestX, bestY)))
            {
                bridgeOuter = (bestEdge + 1) % outer.Count;
            }

            List<Vector2F> merged = new List<Vector2F>(outer.Count + hole.Count + 2);
            for (int i = 0; i <= bridgeOuter; i++)
            {
                merged.Add(outer[i]);
            }

            for (int i = 0; i < hole.Count; i++)
            {
                merged.Add(hole[(holeIndex + i) % hole.Count]);
            }

            merged.Add(hole[holeIndex]);
            merged.Add(outer[bridgeOuter]);
            for (int i = bridgeOuter + 1; i < outer.Count; i++)
            {
                merged.Add(outer[i]);
            }

            outer.Clear();
            outer.AddRange(merged);
            return true;
        }

        /// <summary>
        /// Ears the clip using the specified polygon
        /// </summary>
        /// <param name="polygon">The polygon</param>
        /// <param name="error">The error</param>
        /// <returns>The triangles</returns>
        private static List<int> EarClip(List<Vector2F> polygon, out string error)
        {
            error = string.Empty;
            List<int> active = new List<int>(polygon.Count);
            for (int i = 0; i < polygon.Count; i++)
            {
                active.Add(i);
            }

            List<int> triangles = new List<int>();
            int guard = 0;
            while (active.Count > 3 && guard++ < polygon.Count * polygon.Count)
            {
                bool clipped = false;
                int count = active.Count;
                for (int i = 0; i < count; i++)
                {
                    int previous = active[(i - 1 + count) % count];
                    int current = active[i];
                    int next = active[(i + 1) % count];
                    Vector2F a = polygon[previous];
                    Vector2F b = polygon[current];
                    Vector2F c = polygon[next];
                    if (Cross(a, b, c) <= 0.000001f)
                    {
                        continue;
                    }

                    bool isEar = true;
                    for (int j = 0; j < count; j++)
                    {
                        int index = active[j];
                        if (index == previous || index == current || index == next)
                        {
                            continue;
                        }

                        Vector2F point = polygon[index];
                        if (SamePoint(point, a) || SamePoint(point, b) || SamePoint(point, c))
                        {
                            continue;
                        }

                        if (PointInTriangle(point, a, b, c))
                        {
                            isEar = false;
                            break;
                        }
                    }

                    if (!isEar)
                    {
                        continue;
                    }

                    triangles.Add(previous);
                    triangles.Add(current);
                    triangles.Add(next);
                    active.RemoveAt(i);
                    clipped = true;
                    break;
                }

                if (!clipped)
                {
                    error = "Polygon could not be triangulated (degenerate or self-intersecting).";
                    return null;
                }
            }

            if (Cross(polygon[active[0]], polygon[active[1]], polygon[active[2]]) > 0.000001f)
            {
                triangles.Add(active[0]);
                triangles.Add(active[1]);
                triangles.Add(active[2]);
            }

            if (triangles.Count == 0)
            {
                error = "Polygon could not be triangulated (degenerate or self-intersecting).";
                return null;
            }

            return triangles;
        }

        /// <summary>
        /// Crosses the a
        /// </summary>
        /// <param name="a">The </param>
        /// <param name="b">The </param>
        /// <param name="c">The </param>
        /// <returns>The float</returns>
        private static float Cross(Vector2F a, Vector2F b, Vector2F c) =>
            (b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X);

        /// <summary>
        /// Points the in triangle using the specified p
        /// </summary>
        /// <param name="p">The </param>
        /// <param name="a">The </param>
        /// <param name="b">The </param>
        /// <param name="c">The </param>
        /// <returns>The bool</returns>
        private static bool PointInTriangle(Vector2F p, Vector2F a, Vector2F b, Vector2F c)
        {
            float d1 = Cross(a, b, p);
            float d2 = Cross(b, c, p);
            float d3 = Cross(c, a, p);
            bool hasNegative = d1 < -0.000001f || d2 < -0.000001f || d3 < -0.000001f;
            bool hasPositive = d1 > 0.000001f || d2 > 0.000001f || d3 > 0.000001f;
            return !(hasNegative && hasPositive);
        }

        /// <summary>
        /// Distances the squared using the specified a
        /// </summary>
        /// <param name="a">The </param>
        /// <param name="b">The </param>
        /// <returns>The float</returns>
        private static float DistanceSquared(Vector2F a, Vector2F b) => DistanceSquaredStatic(a, b);

        /// <summary>
        /// Sames the point using the specified a
        /// </summary>
        /// <param name="a">The </param>
        /// <param name="b">The </param>
        /// <returns>The bool</returns>
        private static bool SamePoint(Vector2F a, Vector2F b) => DistanceSquaredStatic(a, b) < 0.00000001f;

        /// <summary>
        /// Distances the squared static using the specified a
        /// </summary>
        /// <param name="a">The </param>
        /// <param name="b">The </param>
        /// <returns>The float</returns>
        private static float DistanceSquaredStatic(Vector2F a, Vector2F b)
        {
            float dx = a.X - b.X;
            float dy = a.Y - b.Y;
            return dx * dx + dy * dy;
        }
    }

    /// <summary>Stroke join and cap styles.</summary>
    public enum SceneStrokeJoin
    {
        /// <summary>
        /// The miter scene stroke join
        /// </summary>
        Miter,
        /// <summary>
        /// The bevel scene stroke join
        /// </summary>
        Bevel,
        /// <summary>
        /// The round scene stroke join
        /// </summary>
        Round
    }

    /// <summary>Stroke cap style.</summary>
    public enum SceneStrokeCap
    {
        /// <summary>
        /// The butt scene stroke cap
        /// </summary>
        Butt,
        /// <summary>
        /// The square scene stroke cap
        /// </summary>
        Square,
        /// <summary>
        /// The round scene stroke cap
        /// </summary>
        Round
    }

    /// <summary>Stroke configuration including miter limit and dash pattern.</summary>
    public sealed class SceneStrokeStyle
    {
        /// <summary>Gets or sets the stroke width.</summary>
        public float Width { get; set; } = 2f;

        /// <summary>Gets or sets the join style.</summary>
        public SceneStrokeJoin Join { get; set; } = SceneStrokeJoin.Miter;

        /// <summary>Gets or sets the cap style.</summary>
        public SceneStrokeCap Cap { get; set; } = SceneStrokeCap.Butt;

        /// <summary>Gets or sets the miter limit multiplier relative to half width.</summary>
        public float MiterLimit { get; set; } = 4f;

        /// <summary>Gets the dash/gap length sequence; empty for solid strokes.</summary>
        public List<float> DashPattern { get; } = new List<float>();

        /// <summary>Gets or sets the initial dash phase in world units.</summary>
        public float DashOffset { get; set; }
    }

    /// <summary>CPU stroke builder and dash splitter with bounded miter joins.</summary>
    public static class SceneVectorStroke
    {
        /// <summary>Splits a polyline into visible dash runs preserving phase across segments.</summary>
        public static List<List<Vector2F>> BuildDashRuns(IReadOnlyList<Vector2F> points, bool closed,
            IReadOnlyList<float> pattern, float offset)
        {
            List<List<Vector2F>> runs = new List<List<Vector2F>>();
            if (points == null || points.Count < 2)
            {
                return runs;
            }

            if (pattern == null || pattern.Count == 0)
            {
                runs.Add(new List<Vector2F>(points));
                return runs;
            }

            List<float> lengths = new List<float>();
            float total = 0f;
            for (int i = 0; i < pattern.Count; i++)
            {
                float length = EngineMathF.Max(0.0001f, pattern[i]);
                lengths.Add(length);
                total += length;
            }

            float phase = offset % total;
            if (phase < 0f)
            {
                phase += total;
            }

            int patternIndex = 0;
            float patternRemaining = lengths[0];
            while (phase > 0f)
            {
                if (phase >= patternRemaining)
                {
                    phase -= patternRemaining;
                    patternIndex = (patternIndex + 1) % lengths.Count;
                    patternRemaining = lengths[patternIndex];
                }
                else
                {
                    patternRemaining -= phase;
                    phase = 0f;
                }
            }

            bool drawing = patternIndex % 2 == 0;
            List<Vector2F> currentRun = drawing ? new List<Vector2F> { points[0] } : null;
            int segmentCount = closed ? points.Count : points.Count - 1;
            for (int s = 0; s < segmentCount; s++)
            {
                Vector2F a = points[s];
                Vector2F b = points[(s + 1) % points.Count];
                float dx = b.X - a.X;
                float dy = b.Y - a.Y;
                float segmentLength = EngineMathF.Sqrt(dx * dx + dy * dy);
                if (segmentLength <= 0.00001f)
                {
                    continue;
                }

                float traversed = 0f;
                while (traversed < segmentLength - 0.00001f)
                {
                    float step = EngineMathF.Min(patternRemaining, segmentLength - traversed);
                    float t0 = traversed / segmentLength;
                    float t1 = (traversed + step) / segmentLength;
                    Vector2F p0 = new Vector2F(a.X + dx * t0, a.Y + dy * t0);
                    Vector2F p1 = new Vector2F(a.X + dx * t1, a.Y + dy * t1);
                    if (drawing)
                    {
                        currentRun.Add(p1);
                    }

                    traversed += step;
                    patternRemaining -= step;
                    if (patternRemaining <= 0.00001f)
                    {
                        if (drawing && currentRun != null)
                        {
                            runs.Add(currentRun);
                            currentRun = null;
                        }

                        patternIndex = (patternIndex + 1) % lengths.Count;
                        patternRemaining = lengths[patternIndex];
                        drawing = patternIndex % 2 == 0;
                        if (drawing)
                        {
                            currentRun = new List<Vector2F> { p1 };
                        }
                    }
                }
            }

            if (drawing && currentRun != null)
            {
                runs.Add(currentRun);
            }

            return runs;
        }

        /// <summary>Builds a CPU triangle mesh for a polyline with joins/caps and optional dashes.</summary>
        public static SceneVectorMesh BuildMesh(IReadOnlyList<Vector2F> points, bool closed, SceneStrokeStyle style)
        {
            SceneVectorMesh mesh = new SceneVectorMesh();
            if (points == null || points.Count < 2 || style == null || style.Width <= 0f)
            {
                return mesh;
            }

            float half = style.Width * 0.5f;
            if (style.DashPattern.Count > 0)
            {
                List<List<Vector2F>> runs = BuildDashRuns(points, closed, style.DashPattern, style.DashOffset);
                for (int i = 0; i < runs.Count; i++)
                {
                    AppendPolyline(mesh, runs[i], false, half, style);
                }

                return mesh;
            }

            AppendPolyline(mesh, points, closed, half, style);
            return mesh;
        }

        /// <summary>Computes the bounded miter point or bevel fallback for a join.</summary>
        public static Vector2F ComputeJoinPoint(Vector2F vertex, Vector2F previousDirection, Vector2F nextDirection,
            float halfWidth, float miterLimit, out bool usedBevel)
        {
            usedBevel = false;
            Vector2F normalA = LeftNormal(previousDirection);
            Vector2F normalB = LeftNormal(nextDirection);
            Vector2F a = new Vector2F(vertex.X + normalA.X * halfWidth, vertex.Y + normalA.Y * halfWidth);
            Vector2F b = new Vector2F(vertex.X + normalB.X * halfWidth, vertex.Y + normalB.Y * halfWidth);
            // Intersect offset lines a + t*prevDir and b + s*nextDir.
            float det = previousDirection.X * nextDirection.Y - previousDirection.Y * nextDirection.X;
            if (EngineMathF.Abs(det) < 0.00001f)
            {
                return new Vector2F((a.X + b.X) * 0.5f, (a.Y + b.Y) * 0.5f);
            }

            float t = ((b.X - a.X) * nextDirection.Y - (b.Y - a.Y) * nextDirection.X) / det;
            Vector2F miter = new Vector2F(a.X + previousDirection.X * t, a.Y + previousDirection.Y * t);
            float dx = miter.X - vertex.X;
            float dy = miter.Y - vertex.Y;
            float distance = EngineMathF.Sqrt(dx * dx + dy * dy);
            float limit = EngineMathF.Max(1f, miterLimit) * halfWidth;
            if (distance > limit)
            {
                usedBevel = true;
                float scale = limit / distance;
                return new Vector2F(vertex.X + dx * scale, vertex.Y + dy * scale);
            }

            return miter;
        }

        /// <summary>
        /// Appends the polyline using the specified mesh
        /// </summary>
        /// <param name="mesh">The mesh</param>
        /// <param name="points">The points</param>
        /// <param name="closed">The closed</param>
        /// <param name="half">The half</param>
        /// <param name="style">The style</param>
        private static void AppendPolyline(SceneVectorMesh mesh, IReadOnlyList<Vector2F> points, bool closed,
            float half, SceneStrokeStyle style)
        {
            if (points.Count < 2)
            {
                return;
            }

            int segmentCount = closed ? points.Count : points.Count - 1;
            for (int i = 0; i < segmentCount; i++)
            {
                Vector2F a = points[i];
                Vector2F b = points[(i + 1) % points.Count];
                Vector2F dir = Direction(a, b);
                if (dir.X == 0f && dir.Y == 0f)
                {
                    continue;
                }

                Vector2F normal = LeftNormal(dir);
                Vector2F a0 = new Vector2F(a.X + normal.X * half, a.Y + normal.Y * half);
                Vector2F a1 = new Vector2F(a.X - normal.X * half, a.Y - normal.Y * half);
                Vector2F b0 = new Vector2F(b.X + normal.X * half, b.Y + normal.Y * half);
                Vector2F b1 = new Vector2F(b.X - normal.X * half, b.Y - normal.Y * half);
                if (style.Cap == SceneStrokeCap.Square && !closed && i == 0)
                {
                    a0 = new Vector2F(a0.X - dir.X * half, a0.Y - dir.Y * half);
                    a1 = new Vector2F(a1.X - dir.X * half, a1.Y - dir.Y * half);
                }

                if (style.Cap == SceneStrokeCap.Square && !closed && i == segmentCount - 1)
                {
                    b0 = new Vector2F(b0.X + dir.X * half, b0.Y + dir.Y * half);
                    b1 = new Vector2F(b1.X + dir.X * half, b1.Y + dir.Y * half);
                }

                AddQuad(mesh, a0, a1, b0, b1);
                if (style.Cap == SceneStrokeCap.Round && !closed && i == 0)
                {
                    AddCircle(mesh, a, half, 10);
                }

                if (style.Cap == SceneStrokeCap.Round && !closed && i == segmentCount - 1)
                {
                    AddCircle(mesh, b, half, 10);
                }
            }

            int jointCount = closed ? points.Count : points.Count - 2;
            for (int i = 0; i < jointCount; i++)
            {
                int index = closed ? i : i + 1;
                Vector2F previous = points[(index - 1 + points.Count) % points.Count];
                Vector2F vertex = points[index];
                Vector2F next = points[(index + 1) % points.Count];
                Vector2F dirA = Direction(previous, vertex);
                Vector2F dirB = Direction(vertex, next);
                if (style.Join == SceneStrokeJoin.Round)
                {
                    AddCircle(mesh, vertex, half, 8);
                }
                else if (style.Join == SceneStrokeJoin.Bevel)
                {
                    Vector2F normalA = LeftNormal(dirA);
                    Vector2F normalB = LeftNormal(dirB);
                    Vector2F a = new Vector2F(vertex.X + normalA.X * half, vertex.Y + normalA.Y * half);
                    Vector2F b = new Vector2F(vertex.X + normalB.X * half, vertex.Y + normalB.Y * half);
                    AddTriangle(mesh, vertex, a, b);
                    Vector2F a2 = new Vector2F(vertex.X - normalA.X * half, vertex.Y - normalA.Y * half);
                    Vector2F b2 = new Vector2F(vertex.X - normalB.X * half, vertex.Y - normalB.Y * half);
                    AddTriangle(mesh, vertex, b2, a2);
                }
                else
                {
                    Vector2F miter = ComputeJoinPoint(vertex, dirA, dirB, half, style.MiterLimit,
                        out bool bevel);
                    Vector2F normalA = LeftNormal(dirA);
                    Vector2F normalB = LeftNormal(dirB);
                    Vector2F a = new Vector2F(vertex.X + normalA.X * half, vertex.Y + normalA.Y * half);
                    Vector2F b = new Vector2F(vertex.X + normalB.X * half, vertex.Y + normalB.Y * half);
                    if (bevel)
                    {
                        AddTriangle(mesh, vertex, a, miter);
                        AddTriangle(mesh, vertex, miter, b);
                    }
                    else
                    {
                        AddTriangle(mesh, vertex, a, miter);
                        AddTriangle(mesh, vertex, miter, b);
                    }

                    Vector2F a2 = new Vector2F(vertex.X - normalA.X * half, vertex.Y - normalA.Y * half);
                    Vector2F b2 = new Vector2F(vertex.X - normalB.X * half, vertex.Y - normalB.Y * half);
                    AddTriangle(mesh, vertex, b2, a2);
                }
            }
        }

        /// <summary>
        /// Directions the a
        /// </summary>
        /// <param name="a">The </param>
        /// <param name="b">The </param>
        /// <returns>The vector</returns>
        private static Vector2F Direction(Vector2F a, Vector2F b)
        {
            float dx = b.X - a.X;
            float dy = b.Y - a.Y;
            float length = EngineMathF.Sqrt(dx * dx + dy * dy);
            return length <= 0.00001f ? default : new Vector2F(dx / length, dy / length);
        }

        /// <summary>
        /// Lefts the normal using the specified direction
        /// </summary>
        /// <param name="direction">The direction</param>
        /// <returns>The vector</returns>
        private static Vector2F LeftNormal(Vector2F direction) => new Vector2F(-direction.Y, direction.X);

        /// <summary>
        /// Adds the quad using the specified mesh
        /// </summary>
        /// <param name="mesh">The mesh</param>
        /// <param name="a">The </param>
        /// <param name="b">The </param>
        /// <param name="c">The </param>
        /// <param name="d">The </param>
        private static void AddQuad(SceneVectorMesh mesh, Vector2F a, Vector2F b, Vector2F c, Vector2F d)
        {
            int start = mesh.Vertices.Count;
            mesh.Vertices.Add(a);
            mesh.Vertices.Add(b);
            mesh.Vertices.Add(c);
            mesh.Vertices.Add(d);
            mesh.Indices.Add(start);
            mesh.Indices.Add(start + 1);
            mesh.Indices.Add(start + 2);
            mesh.Indices.Add(start);
            mesh.Indices.Add(start + 2);
            mesh.Indices.Add(start + 3);
        }

        /// <summary>
        /// Adds the triangle using the specified mesh
        /// </summary>
        /// <param name="mesh">The mesh</param>
        /// <param name="a">The </param>
        /// <param name="b">The </param>
        /// <param name="c">The </param>
        private static void AddTriangle(SceneVectorMesh mesh, Vector2F a, Vector2F b, Vector2F c)
        {
            int start = mesh.Vertices.Count;
            mesh.Vertices.Add(a);
            mesh.Vertices.Add(b);
            mesh.Vertices.Add(c);
            mesh.Indices.Add(start);
            mesh.Indices.Add(start + 1);
            mesh.Indices.Add(start + 2);
        }

        /// <summary>
        /// Adds the circle using the specified mesh
        /// </summary>
        /// <param name="mesh">The mesh</param>
        /// <param name="center">The center</param>
        /// <param name="radius">The radius</param>
        /// <param name="segments">The segments</param>
        private static void AddCircle(SceneVectorMesh mesh, Vector2F center, float radius, int segments)
        {
            int start = mesh.Vertices.Count;
            mesh.Vertices.Add(center);
            for (int i = 0; i <= segments; i++)
            {
                float angle = i * (EngineMathF.PI * 2f / segments);
                mesh.Vertices.Add(new Vector2F(center.X + EngineMathF.Cos(angle) * radius,
                    center.Y + EngineMathF.Sin(angle) * radius));
            }

            for (int i = 0; i < segments; i++)
            {
                mesh.Indices.Add(start);
                mesh.Indices.Add(start + 1 + i);
                mesh.Indices.Add(start + 2 + i);
            }
        }
    }

    /// <summary>Arc-length sampler and constant-speed follower for sampled paths.</summary>
    public sealed class SceneVectorPathSampler
    {
        /// <summary>
        /// The points
        /// </summary>
        private readonly List<Vector2F> _points;
        /// <summary>
        /// The cumulative
        /// </summary>
        private readonly List<float> _cumulative;
        /// <summary>
        /// The closed
        /// </summary>
        private readonly bool _closed;

        /// <summary>Builds a sampler from a sampled polyline.</summary>
        public SceneVectorPathSampler(IReadOnlyList<Vector2F> points, bool closed)
        {
            _points = new List<Vector2F>();
            _cumulative = new List<float>();
            _closed = closed;
            if (points == null || points.Count == 0)
            {
                TotalLength = 0f;
                return;
            }

            _points.Add(points[0]);
            _cumulative.Add(0f);
            float total = 0f;
            for (int i = 1; i < points.Count; i++)
            {
                if (Distance(_points[_points.Count - 1], points[i]) <= 0.000001f)
                {
                    continue;
                }

                total += Distance(_points[_points.Count - 1], points[i]);
                _points.Add(points[i]);
                _cumulative.Add(total);
            }

            if (closed && _points.Count > 1 && Distance(_points[0], _points[_points.Count - 1]) > 0.000001f)
            {
                total += Distance(_points[_points.Count - 1], _points[0]);
                _points.Add(_points[0]);
                _cumulative.Add(total);
            }

            TotalLength = total;
        }

        /// <summary>Gets the total arc length.</summary>
        public float TotalLength { get; }

        /// <summary>Gets whether the sampler wraps at the end.</summary>
        public bool Closed => _closed;

        /// <summary>Samples position and tangent at an arc-length distance.</summary>
        public bool TrySample(float distance, out Vector2F position, out Vector2F tangent)
        {
            position = default;
            tangent = default;
            if (_points.Count < 2 || TotalLength <= 0.00001f)
            {
                return false;
            }

            float d = distance;
            if (_closed)
            {
                d %= TotalLength;
                if (d < 0f)
                {
                    d += TotalLength;
                }
            }
            else
            {
                d = EngineMath.Clamp(d, 0f, TotalLength);
            }

            int index = 0;
            while (index < _cumulative.Count - 2 && _cumulative[index + 1] < d)
            {
                index++;
            }

            float segmentStart = _cumulative[index];
            float segmentLength = _cumulative[index + 1] - segmentStart;
            float t = EngineMath.Clamp((d - segmentStart) / segmentLength, 0f, 1f);
            Vector2F a = _points[index];
            Vector2F b = _points[index + 1];
            position = new Vector2F(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t);
            tangent = Normalize(new Vector2F(b.X - a.X, b.Y - a.Y));
            return true;
        }

        /// <summary>
        /// Normalizes the value
        /// </summary>
        /// <param name="value">The value</param>
        /// <returns>The vector</returns>
        private static Vector2F Normalize(Vector2F value)
        {
            float length = EngineMathF.Sqrt(value.X * value.X + value.Y * value.Y);
            return length <= 0.00001f ? default : new Vector2F(value.X / length, value.Y / length);
        }

        /// <summary>
        /// Distances the a
        /// </summary>
        /// <param name="a">The </param>
        /// <param name="b">The </param>
        /// <returns>The float</returns>
        private static float Distance(Vector2F a, Vector2F b)
        {
            float dx = a.X - b.X;
            float dy = a.Y - b.Y;
            return EngineMathF.Sqrt(dx * dx + dy * dy);
        }
    }

    /// <summary>Constant-speed follower along a path sampler.</summary>
    public sealed class SceneVectorPathFollower
    {
        /// <summary>
        /// The sampler
        /// </summary>
        private readonly SceneVectorPathSampler _sampler;

        /// <summary>Initializes a follower for a sampler.</summary>
        public SceneVectorPathFollower(SceneVectorPathSampler sampler, float speed = 50f)
        {
            _sampler = sampler ?? throw new ArgumentNullException(nameof(sampler));
            Speed = EngineMathF.Max(0f, speed);
        }

        /// <summary>Gets or sets the linear speed in world units per second.</summary>
        public float Speed { get; set; }

        /// <summary>Gets the traveled arc length.</summary>
        public float Distance { get; private set; }

        /// <summary>Gets the current position.</summary>
        public Vector2F Position { get; private set; }

        /// <summary>Gets the current unit tangent.</summary>
        public Vector2F Tangent { get; private set; }

        /// <summary>Gets whether a non-looping path reached its end.</summary>
        public bool ReachedEnd { get; private set; }

        /// <summary>Advances by speed * deltaTime without modifying any scene object.</summary>
        public void Advance(float deltaTime)
        {
            if (float.IsNaN(deltaTime) || deltaTime <= 0f)
            {
                return;
            }

            if (_sampler.TotalLength <= 0.0001f)
            {
                ReachedEnd = true;
                return;
            }

            Distance += EngineMathF.Max(0f, Speed) * deltaTime;
            if (!_sampler.Closed && Distance >= _sampler.TotalLength)
            {
                Distance = _sampler.TotalLength;
                ReachedEnd = true;
            }
            else if (_sampler.Closed && Distance >= _sampler.TotalLength)
            {
                Distance %= _sampler.TotalLength;
            }

            if (_sampler.Closed && Distance < 0f)
            {
                Distance = Distance % _sampler.TotalLength + _sampler.TotalLength;
            }

            if (_sampler.TrySample(Distance, out Vector2F position, out Vector2F tangent))
            {
                Position = position;
                Tangent = tangent;
            }
        }
    }
}
