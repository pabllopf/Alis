using System;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.App.Engine.Engine2D
{
    /// <summary>
    ///     Geometry helpers for 2D scene objects.
    /// </summary>
    public static class SceneGeometry
    {
        /// <summary>
        ///     Rotation helpers are expressed in degrees.
        /// </summary>
        public const float DegreesToRadians = (float)EngineMath.PI / 180f;

        /// <summary>
        ///     Rotates a vector by the given angle in degrees.
        /// </summary>
        public static Vector2F RotateVector(Vector2F value, float degrees)
        {
            float radians = degrees * DegreesToRadians;
            float cos = EngineMathF.Cos(radians);
            float sin = EngineMathF.Sin(radians);
            return new Vector2F(value.X * cos - value.Y * sin, value.X * sin + value.Y * cos);
        }

        /// <summary>
        ///     Transforms a local point (already sized in world units) to world space using the
        ///     scene hierarchy when supplied, or the root/local transform otherwise.
        /// </summary>
        public static Vector2F LocalToWorld(SceneObject sceneObject, Vector2F local)
        {
            return LocalToWorld(null, sceneObject, local);
        }

        /// <summary>
        ///     Transforms a local point to world space through the supplied scene hierarchy.
        /// </summary>
        public static Vector2F LocalToWorld(SceneDocument scene, SceneObject sceneObject, Vector2F local)
        {
            if (sceneObject == null)
            {
                return local;
            }

            return SceneHierarchy.Resolve(scene, sceneObject).TransformPoint(local);
        }

        /// <summary>
        ///     Transforms a world point into the object's unscaled local space using the scene hierarchy.
        /// </summary>
        public static Vector2F WorldToLocal(SceneObject sceneObject, Vector2F world)
        {
            return WorldToLocal(null, sceneObject, world);
        }

        /// <summary>
        ///     Transforms a world point into the object's unscaled local space through the supplied scene hierarchy.
        /// </summary>
        public static Vector2F WorldToLocal(SceneDocument scene, SceneObject sceneObject, Vector2F world)
        {
            if (sceneObject == null)
            {
                return world;
            }

            return SceneHierarchy.Resolve(scene, sceneObject).InverseTransformPoint(world);
        }

        /// <summary>
        ///     Returns the object's polygon in local, unscaled coordinates.
        /// </summary>
        public static Vector2F[] GetLocalPolygon(SceneObject sceneObject)
        {
            float width = EngineMathF.Max(0.001f, sceneObject.Size.X);
            float height = EngineMathF.Max(0.001f, sceneObject.Size.Y);

            switch (sceneObject.Shape)
            {
                case SceneShapeKind.Circle:
                    return BuildCirclePolygon(width * 0.5f, height * 0.5f, 32);
                case SceneShapeKind.Triangle:
                    return new[]
                    {
                        new Vector2F(0f, -height * 0.5f),
                        new Vector2F(width * 0.5f, height * 0.5f),
                        new Vector2F(-width * 0.5f, height * 0.5f)
                    };
                case SceneShapeKind.Capsule:
                    return BuildCapsulePolygon(width, height, 10);
                case SceneShapeKind.Polygon:
                    return BuildRegularPolygon(width * 0.5f, height * 0.5f, EngineMath.Clamp(sceneObject.PolygonSides, 3, 64));
                case SceneShapeKind.Line:
                {
                    float thickness = EngineMathF.Max(0.001f, EngineMathF.Max(sceneObject.LineThickness, sceneObject.Size.Y));
                    return new[]
                    {
                        new Vector2F(-width * 0.5f, -thickness * 0.5f),
                        new Vector2F(width * 0.5f, -thickness * 0.5f),
                        new Vector2F(width * 0.5f, thickness * 0.5f),
                        new Vector2F(-width * 0.5f, thickness * 0.5f)
                    };
                }
                case SceneShapeKind.Text:
                case SceneShapeKind.Rectangle:
                case SceneShapeKind.Empty:
                default:
                    return BuildRoundedRectanglePolygon(width, height, sceneObject.CornerRadius, 4);
            }
        }

        /// <summary>
        ///     Returns the object's polygon in world coordinates.
        /// </summary>
        public static Vector2F[] GetWorldPolygon(SceneObject sceneObject, SceneDocument scene = null)
        {
            return GetWorldPolygon(sceneObject, SceneHierarchy.Resolve(scene, sceneObject));
        }

        /// <summary>Returns the object's polygon in world coordinates using a pre-resolved transform.</summary>
        public static Vector2F[] GetWorldPolygon(SceneObject sceneObject, SceneWorldTransform transform)
        {
            Vector2F[] local = GetLocalPolygon(sceneObject);
            Vector2F[] world = new Vector2F[local.Length];
            for (int i = 0; i < local.Length; i++)
            {
                world[i] = transform.TransformPoint(local[i]);
            }

            return world;
        }

        /// <summary>
        ///     Computes the axis-aligned world bounds of an object.
        /// </summary>
        public static Bounds2D GetBounds(SceneObject sceneObject, SceneDocument scene = null)
        {
            return GetBounds(sceneObject, SceneHierarchy.Resolve(scene, sceneObject));
        }

        /// <summary>Computes the axis-aligned world bounds of an object using a pre-resolved transform.</summary>
        public static Bounds2D GetBounds(SceneObject sceneObject, SceneWorldTransform transform)
        {
            // Fast allocation-free AABB for shapes whose local extents are exactly half-width/half-height.
            // Polygons and lines fall back to their actual vertices because their extents can differ.
            switch (sceneObject.Shape)
            {
                case SceneShapeKind.Rectangle:
                case SceneShapeKind.Circle:
                case SceneShapeKind.Triangle:
                case SceneShapeKind.Capsule:
                case SceneShapeKind.Text:
                case SceneShapeKind.Empty:
                {
                    float halfWidth = EngineMathF.Max(0.001f, sceneObject.Size.X) * 0.5f *
                                      EngineMathF.Abs(transform.Scale.X);
                    float halfHeight = EngineMathF.Max(0.001f, sceneObject.Size.Y) * 0.5f *
                                       EngineMathF.Abs(transform.Scale.Y);
                    float radians = transform.Rotation * DegreesToRadians;
                    float cos = EngineMathF.Abs(EngineMathF.Cos(radians));
                    float sin = EngineMathF.Abs(EngineMathF.Sin(radians));
                    float extentX = cos * halfWidth + sin * halfHeight;
                    float extentY = sin * halfWidth + cos * halfHeight;
                    return new Bounds2D(
                        new Vector2F(transform.Position.X - extentX, transform.Position.Y - extentY),
                        new Vector2F(transform.Position.X + extentX, transform.Position.Y + extentY));
                }
            }

            Vector2F[] points = GetWorldPolygon(sceneObject, transform);
            float minX = points[0].X;
            float minY = points[0].Y;
            float maxX = points[0].X;
            float maxY = points[0].Y;

            for (int i = 1; i < points.Length; i++)
            {
                minX = EngineMathF.Min(minX, points[i].X);
                minY = EngineMathF.Min(minY, points[i].Y);
                maxX = EngineMathF.Max(maxX, points[i].X);
                maxY = EngineMathF.Max(maxY, points[i].Y);
            }

            return new Bounds2D(new Vector2F(minX, minY), new Vector2F(maxX, maxY));
        }

        /// <summary>
        ///     Computes the world bounds of all active objects, or the world bounds when empty.
        /// </summary>
        public static Bounds2D GetSceneBounds(SceneDocument scene)
        {
            Bounds2D result = new Bounds2D(new Vector2F(0f, 0f), scene.WorldSize);

            for (int i = 0; i < scene.Objects.Count; i++)
            {
                SceneObject sceneObject = scene.Objects[i];
                if (!SceneHierarchy.IsActiveInHierarchy(scene, sceneObject) ||
                    !SceneHierarchy.IsVisibleInHierarchy(scene, sceneObject))
                {
                    continue;
                }

                result = result.Merge(GetBounds(sceneObject, scene));
            }

            return result;
        }

        /// <summary>
        ///     Tests whether a world point hits the object.
        /// </summary>
        public static bool HitTest(SceneObject sceneObject, Vector2F worldPoint, SceneDocument scene = null)
        {
            SceneWorldTransform transform = SceneHierarchy.Resolve(scene, sceneObject);
            Vector2F local = transform.InverseTransformPoint(worldPoint);
            float halfWidth = EngineMathF.Max(0.001f, sceneObject.Size.X) * 0.5f;
            float halfHeight = EngineMathF.Max(0.001f, sceneObject.Size.Y) * 0.5f;

            switch (sceneObject.Shape)
            {
                case SceneShapeKind.Circle:
                {
                    float nx = local.X / halfWidth;
                    float ny = local.Y / halfHeight;
                    return nx * nx + ny * ny <= 1f;
                }
                case SceneShapeKind.Triangle:
                {
                    Vector2F a = new Vector2F(0f, -halfHeight);
                    Vector2F b = new Vector2F(halfWidth, halfHeight);
                    Vector2F c = new Vector2F(-halfWidth, halfHeight);
                    return PointInTriangle(local, a, b, c);
                }
                case SceneShapeKind.Polygon:
                {
                    Vector2F[] polygon = BuildRegularPolygon(halfWidth, halfHeight, EngineMath.Clamp(sceneObject.PolygonSides, 3, 64));
                    return PointInPolygon(local, polygon);
                }
                case SceneShapeKind.Line:
                {
                    Vector2F a = transform.TransformPoint(new Vector2F(-halfWidth, 0f));
                    Vector2F b = transform.TransformPoint(new Vector2F(halfWidth, 0f));
                    float scaleX = EngineMathF.Abs(transform.Scale.X) < 0.0001f ? 1f : EngineMathF.Abs(transform.Scale.X);
                    float scaleY = EngineMathF.Abs(transform.Scale.Y) < 0.0001f ? 1f : EngineMathF.Abs(transform.Scale.Y);
                    float thickness = EngineMathF.Max(sceneObject.LineThickness * EngineMathF.Max(scaleX, scaleY), 1f);
                    return DistanceToSegment(worldPoint, a, b) <= thickness * 0.5f + 3f;
                }
                default:
                    return EngineMathF.Abs(local.X) <= halfWidth && EngineMathF.Abs(local.Y) <= halfHeight;
            }
        }

        /// <summary>
        ///     Returns the world-space top-center point of the object.
        /// </summary>
        public static Vector2F GetTopCenter(SceneObject sceneObject, SceneDocument scene = null) =>
            LocalToWorld(scene, sceneObject, new Vector2F(0f, -EngineMathF.Max(0.001f, sceneObject.Size.Y) * 0.5f));

        /// <summary>
        ///     Returns the world-space endpoints of a line object.
        /// </summary>
        public static void GetLineEndpoints(SceneObject sceneObject, out Vector2F start, out Vector2F end, SceneDocument scene = null)
        {
            GetLineEndpoints(sceneObject, SceneHierarchy.Resolve(scene, sceneObject), out start, out end);
        }

        /// <summary>Returns world-space line endpoints using a pre-resolved transform.</summary>
        public static void GetLineEndpoints(SceneObject sceneObject, SceneWorldTransform transform, out Vector2F start,
            out Vector2F end)
        {
            float halfWidth = EngineMathF.Max(0.001f, sceneObject.Size.X) * 0.5f;
            start = transform.TransformPoint(new Vector2F(-halfWidth, 0f));
            end = transform.TransformPoint(new Vector2F(halfWidth, 0f));
        }

        /// <summary>
        ///     Returns the four world-space corners in top-left, top-right, bottom-right, bottom-left order.
        /// </summary>
        public static Vector2F[] GetWorldCorners(SceneObject sceneObject, SceneDocument scene = null)
        {
            Vector2F[] corners = new Vector2F[4];
            FillWorldCorners(sceneObject, corners, scene);
            return corners;
        }

        /// <summary>
        ///     Fills a caller-owned buffer of at least four points with the world-space corners
        ///     in top-left, top-right, bottom-right, bottom-left order to avoid per-frame allocations.
        /// </summary>
        public static void FillWorldCorners(SceneObject sceneObject, Vector2F[] destination, SceneDocument scene = null)
        {
            FillWorldCorners(sceneObject, destination, SceneHierarchy.Resolve(scene, sceneObject));
        }

        /// <summary>Fills world-space corners using a pre-resolved transform.</summary>
        public static void FillWorldCorners(SceneObject sceneObject, Vector2F[] destination, SceneWorldTransform transform)
        {
            if (destination == null)
            {
                throw new ArgumentNullException(nameof(destination));
            }

            if (destination.Length < 4)
            {
                throw new ArgumentException("Corner buffer must have at least four entries.", nameof(destination));
            }

            float halfWidth = EngineMathF.Max(0.001f, sceneObject.Size.X) * 0.5f;
            float halfHeight = EngineMathF.Max(0.001f, sceneObject.Size.Y) * 0.5f;
            destination[0] = transform.TransformPoint(new Vector2F(-halfWidth, -halfHeight));
            destination[1] = transform.TransformPoint(new Vector2F(halfWidth, -halfHeight));
            destination[2] = transform.TransformPoint(new Vector2F(halfWidth, halfHeight));
            destination[3] = transform.TransformPoint(new Vector2F(-halfWidth, halfHeight));
        }

        /// <summary>
        /// Builds the regular polygon using the specified radius x
        /// </summary>
        /// <param name="radiusX">The radius</param>
        /// <param name="radiusY">The radius</param>
        /// <param name="sides">The sides</param>
        /// <returns>The points</returns>
        private static Vector2F[] BuildRegularPolygon(float radiusX, float radiusY, int sides)
        {
            Vector2F[] points = new Vector2F[sides];
            float offset = -EngineMathF.PI * 0.5f;
            for (int i = 0; i < sides; i++)
            {
                float angle = offset + EngineMathF.PI * 2f * i / sides;
                points[i] = new Vector2F(EngineMathF.Cos(angle) * radiusX, EngineMathF.Sin(angle) * radiusY);
            }

            return points;
        }

        /// <summary>
        /// Points the in polygon using the specified point
        /// </summary>
        /// <param name="point">The point</param>
        /// <param name="polygon">The polygon</param>
        /// <returns>The inside</returns>
        private static bool PointInPolygon(Vector2F point, Vector2F[] polygon)
        {
            bool inside = false;
            int count = polygon.Length;
            for (int i = 0, j = count - 1; i < count; j = i++)
            {
                Vector2F pi = polygon[i];
                Vector2F pj = polygon[j];
                bool intersects = ((pi.Y > point.Y) != (pj.Y > point.Y)) &&
                                  (point.X < (pj.X - pi.X) * (point.Y - pi.Y) / (pj.Y - pi.Y + 0.000001f) + pi.X);
                if (intersects)
                {
                    inside = !inside;
                }
            }

            return inside;
        }

        /// <summary>
        /// Distances the to segment using the specified point
        /// </summary>
        /// <param name="point">The point</param>
        /// <param name="a">The </param>
        /// <param name="b">The </param>
        /// <returns>The float</returns>
        private static float DistanceToSegment(Vector2F point, Vector2F a, Vector2F b)
        {
            float dx = b.X - a.X;
            float dy = b.Y - a.Y;
            float lengthSquared = dx * dx + dy * dy;
            if (lengthSquared < 0.0001f)
            {
                return EngineMathF.Sqrt((point.X - a.X) * (point.X - a.X) + (point.Y - a.Y) * (point.Y - a.Y));
            }

            float t = ((point.X - a.X) * dx + (point.Y - a.Y) * dy) / lengthSquared;
            t = EngineMath.Clamp(t, 0f, 1f);
            float projX = a.X + dx * t;
            float projY = a.Y + dy * t;
            float ex = point.X - projX;
            float ey = point.Y - projY;
            return EngineMathF.Sqrt(ex * ex + ey * ey);
        }

        /// <summary>
        /// Builds the circle polygon using the specified radius x
        /// </summary>
        /// <param name="radiusX">The radius</param>
        /// <param name="radiusY">The radius</param>
        /// <param name="segments">The segments</param>
        /// <returns>The points</returns>
        private static Vector2F[] BuildCirclePolygon(float radiusX, float radiusY, int segments)
        {
            Vector2F[] points = new Vector2F[segments];
            for (int i = 0; i < segments; i++)
            {
                float angle = EngineMathF.PI * 2f * i / segments;
                points[i] = new Vector2F(EngineMathF.Cos(angle) * radiusX, EngineMathF.Sin(angle) * radiusY);
            }

            return points;
        }

        /// <summary>
        /// Builds the capsule polygon using the specified width
        /// </summary>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="arcSegments">The arc segments</param>
        /// <returns>The vector array</returns>
        private static Vector2F[] BuildCapsulePolygon(float width, float height, int arcSegments)
        {
            if (width >= height)
            {
                float radius = height * 0.5f;
                float half = EngineMathF.Max(0f, width * 0.5f - radius);
                return BuildHorizontalCapsule(half, radius, arcSegments);
            }
            else
            {
                float radius = width * 0.5f;
                float half = EngineMathF.Max(0f, height * 0.5f - radius);
                return BuildVerticalCapsule(half, radius, arcSegments);
            }
        }

        /// <summary>
        /// Builds the horizontal capsule using the specified half
        /// </summary>
        /// <param name="half">The half</param>
        /// <param name="radius">The radius</param>
        /// <param name="arcSegments">The arc segments</param>
        /// <returns>The points</returns>
        private static Vector2F[] BuildHorizontalCapsule(float half, float radius, int arcSegments)
        {
            Vector2F[] points = new Vector2F[(arcSegments + 1) * 2];
            int index = 0;

            for (int i = 0; i <= arcSegments; i++)
            {
                float angle = -EngineMathF.PI * 0.5f + EngineMathF.PI * i / arcSegments;
                points[index++] = new Vector2F(half + EngineMathF.Cos(angle) * radius, EngineMathF.Sin(angle) * radius);
            }

            for (int i = 0; i <= arcSegments; i++)
            {
                float angle = EngineMathF.PI * 0.5f + EngineMathF.PI * i / arcSegments;
                points[index++] = new Vector2F(-half + EngineMathF.Cos(angle) * radius, EngineMathF.Sin(angle) * radius);
            }

            return points;
        }

        /// <summary>
        /// Builds the vertical capsule using the specified half
        /// </summary>
        /// <param name="half">The half</param>
        /// <param name="radius">The radius</param>
        /// <param name="arcSegments">The arc segments</param>
        /// <returns>The points</returns>
        private static Vector2F[] BuildVerticalCapsule(float half, float radius, int arcSegments)
        {
            Vector2F[] points = new Vector2F[(arcSegments + 1) * 2];
            int index = 0;

            for (int i = 0; i <= arcSegments; i++)
            {
                float angle = EngineMathF.PI * i / arcSegments;
                points[index++] = new Vector2F(EngineMathF.Cos(angle) * radius, half + EngineMathF.Sin(angle) * radius);
            }

            for (int i = 0; i <= arcSegments; i++)
            {
                float angle = EngineMathF.PI + EngineMathF.PI * i / arcSegments;
                points[index++] = new Vector2F(EngineMathF.Cos(angle) * radius, -half + EngineMathF.Sin(angle) * radius);
            }

            return points;
        }

        /// <summary>
        /// Builds the rounded rectangle polygon using the specified width
        /// </summary>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="radius">The radius</param>
        /// <param name="cornerSegments">The corner segments</param>
        /// <returns>The points</returns>
        private static Vector2F[] BuildRoundedRectanglePolygon(float width, float height, float radius, int cornerSegments)
        {
            float halfWidth = width * 0.5f;
            float halfHeight = height * 0.5f;
            float clamped = EngineMathF.Min(EngineMathF.Max(0f, radius), EngineMathF.Min(halfWidth, halfHeight));
            if (clamped <= 0.001f)
            {
                return new[]
                {
                    new Vector2F(-halfWidth, -halfHeight),
                    new Vector2F(halfWidth, -halfHeight),
                    new Vector2F(halfWidth, halfHeight),
                    new Vector2F(-halfWidth, halfHeight)
                };
            }

            Vector2F[] points = new Vector2F[(cornerSegments + 1) * 4];
            int index = 0;
            // top-left corner
            AddArc(points, ref index, -halfWidth + clamped, -halfHeight + clamped, clamped, EngineMathF.PI, EngineMathF.PI * 1.5f, cornerSegments);
            // top-right corner
            AddArc(points, ref index, halfWidth - clamped, -halfHeight + clamped, clamped, -EngineMathF.PI * 0.5f, 0f, cornerSegments);
            // bottom-right corner
            AddArc(points, ref index, halfWidth - clamped, halfHeight - clamped, clamped, 0f, EngineMathF.PI * 0.5f, cornerSegments);
            // bottom-left corner
            AddArc(points, ref index, -halfWidth + clamped, halfHeight - clamped, clamped, EngineMathF.PI * 0.5f, EngineMathF.PI, cornerSegments);
            return points;
        }

        /// <summary>
        /// Adds the arc using the specified points
        /// </summary>
        /// <param name="points">The points</param>
        /// <param name="index">The index</param>
        /// <param name="centerX">The center</param>
        /// <param name="centerY">The center</param>
        /// <param name="radius">The radius</param>
        /// <param name="start">The start</param>
        /// <param name="end">The end</param>
        /// <param name="segments">The segments</param>
        private static void AddArc(Vector2F[] points, ref int index, float centerX, float centerY, float radius, float start, float end, int segments)
        {
            for (int i = 0; i <= segments; i++)
            {
                float angle = start + (end - start) * i / segments;
                points[index++] = new Vector2F(centerX + EngineMathF.Cos(angle) * radius, centerY + EngineMathF.Sin(angle) * radius);
            }
        }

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
            float d1 = Sign(p, a, b);
            float d2 = Sign(p, b, c);
            float d3 = Sign(p, c, a);
            bool hasNegative = d1 < 0f || d2 < 0f || d3 < 0f;
            bool hasPositive = d1 > 0f || d2 > 0f || d3 > 0f;
            return !(hasNegative && hasPositive);
        }

        /// <summary>
        /// Signs the p 1
        /// </summary>
        /// <param name="p1">The </param>
        /// <param name="p2">The </param>
        /// <param name="p3">The </param>
        /// <returns>The float</returns>
        private static float Sign(Vector2F p1, Vector2F p2, Vector2F p3) =>
            (p1.X - p3.X) * (p2.Y - p3.Y) - (p2.X - p3.X) * (p1.Y - p3.Y);
    }
}
