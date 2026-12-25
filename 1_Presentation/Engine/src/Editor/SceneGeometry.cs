using System;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.App.Engine.Editor
{
    /// <summary>
    ///     Geometry helpers for 2D scene objects.
    /// </summary>
    public static class SceneGeometry
    {
        /// <summary>
        ///     Rotation helpers are expressed in degrees.
        /// </summary>
        public const float DegreesToRadians = MathF.PI / 180f;

        /// <summary>
        ///     Rotates a vector by the given angle in degrees.
        /// </summary>
        public static Vector2F RotateVector(Vector2F value, float degrees)
        {
            float radians = degrees * DegreesToRadians;
            float cos = MathF.Cos(radians);
            float sin = MathF.Sin(radians);
            return new Vector2F(value.X * cos - value.Y * sin, value.X * sin + value.Y * cos);
        }

        /// <summary>
        ///     Transforms a local point (already sized in world units) to world space.
        /// </summary>
        public static Vector2F LocalToWorld(SceneObject sceneObject, Vector2F local)
        {
            Vector2F scaled = new Vector2F(local.X * sceneObject.Scale.X, local.Y * sceneObject.Scale.Y);
            Vector2F rotated = RotateVector(scaled, sceneObject.Rotation);
            return new Vector2F(sceneObject.Position.X + rotated.X, sceneObject.Position.Y + rotated.Y);
        }

        /// <summary>
        ///     Transforms a world point into the object's unscaled local space.
        /// </summary>
        public static Vector2F WorldToLocal(SceneObject sceneObject, Vector2F world)
        {
            Vector2F delta = new Vector2F(world.X - sceneObject.Position.X, world.Y - sceneObject.Position.Y);
            Vector2F unrotated = RotateVector(delta, -sceneObject.Rotation);
            float scaleX = MathF.Abs(sceneObject.Scale.X) < 0.0001f ? 0.0001f : sceneObject.Scale.X;
            float scaleY = MathF.Abs(sceneObject.Scale.Y) < 0.0001f ? 0.0001f : sceneObject.Scale.Y;
            return new Vector2F(unrotated.X / scaleX, unrotated.Y / scaleY);
        }

        /// <summary>
        ///     Returns the object's polygon in local, unscaled coordinates.
        /// </summary>
        public static Vector2F[] GetLocalPolygon(SceneObject sceneObject)
        {
            float width = MathF.Max(0.001f, sceneObject.Size.X);
            float height = MathF.Max(0.001f, sceneObject.Size.Y);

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
                case SceneShapeKind.Rectangle:
                case SceneShapeKind.Empty:
                default:
                    return BuildRoundedRectanglePolygon(width, height, sceneObject.CornerRadius, 4);
            }
        }

        /// <summary>
        ///     Returns the object's polygon in world coordinates.
        /// </summary>
        public static Vector2F[] GetWorldPolygon(SceneObject sceneObject)
        {
            Vector2F[] local = GetLocalPolygon(sceneObject);
            Vector2F[] world = new Vector2F[local.Length];
            for (int i = 0; i < local.Length; i++)
            {
                world[i] = LocalToWorld(sceneObject, local[i]);
            }

            return world;
        }

        /// <summary>
        ///     Computes the axis-aligned world bounds of an object.
        /// </summary>
        public static Bounds2D GetBounds(SceneObject sceneObject)
        {
            Vector2F[] points = GetWorldPolygon(sceneObject);
            if (points.Length == 0)
            {
                return new Bounds2D(sceneObject.Position, sceneObject.Position);
            }

            float minX = points[0].X;
            float minY = points[0].Y;
            float maxX = points[0].X;
            float maxY = points[0].Y;

            for (int i = 1; i < points.Length; i++)
            {
                minX = MathF.Min(minX, points[i].X);
                minY = MathF.Min(minY, points[i].Y);
                maxX = MathF.Max(maxX, points[i].X);
                maxY = MathF.Max(maxY, points[i].Y);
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
                if (!sceneObject.Active || !sceneObject.Visible)
                {
                    continue;
                }

                result = result.Merge(GetBounds(sceneObject));
            }

            return result;
        }

        /// <summary>
        ///     Tests whether a world point hits the object.
        /// </summary>
        public static bool HitTest(SceneObject sceneObject, Vector2F worldPoint)
        {
            Vector2F local = WorldToLocal(sceneObject, worldPoint);
            float halfWidth = MathF.Max(0.001f, sceneObject.Size.X) * 0.5f;
            float halfHeight = MathF.Max(0.001f, sceneObject.Size.Y) * 0.5f;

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
                default:
                    return MathF.Abs(local.X) <= halfWidth && MathF.Abs(local.Y) <= halfHeight;
            }
        }

        /// <summary>
        ///     Returns the world-space top-center point of the object.
        /// </summary>
        public static Vector2F GetTopCenter(SceneObject sceneObject) =>
            LocalToWorld(sceneObject, new Vector2F(0f, -MathF.Max(0.001f, sceneObject.Size.Y) * 0.5f));

        /// <summary>
        ///     Returns the four world-space corners in top-left, top-right, bottom-right, bottom-left order.
        /// </summary>
        public static Vector2F[] GetWorldCorners(SceneObject sceneObject)
        {
            float halfWidth = MathF.Max(0.001f, sceneObject.Size.X) * 0.5f;
            float halfHeight = MathF.Max(0.001f, sceneObject.Size.Y) * 0.5f;
            return new[]
            {
                LocalToWorld(sceneObject, new Vector2F(-halfWidth, -halfHeight)),
                LocalToWorld(sceneObject, new Vector2F(halfWidth, -halfHeight)),
                LocalToWorld(sceneObject, new Vector2F(halfWidth, halfHeight)),
                LocalToWorld(sceneObject, new Vector2F(-halfWidth, halfHeight))
            };
        }

        private static Vector2F[] BuildCirclePolygon(float radiusX, float radiusY, int segments)
        {
            Vector2F[] points = new Vector2F[segments];
            for (int i = 0; i < segments; i++)
            {
                float angle = MathF.PI * 2f * i / segments;
                points[i] = new Vector2F(MathF.Cos(angle) * radiusX, MathF.Sin(angle) * radiusY);
            }

            return points;
        }

        private static Vector2F[] BuildCapsulePolygon(float width, float height, int arcSegments)
        {
            if (width >= height)
            {
                float radius = height * 0.5f;
                float half = MathF.Max(0f, width * 0.5f - radius);
                return BuildHorizontalCapsule(half, radius, arcSegments);
            }
            else
            {
                float radius = width * 0.5f;
                float half = MathF.Max(0f, height * 0.5f - radius);
                return BuildVerticalCapsule(half, radius, arcSegments);
            }
        }

        private static Vector2F[] BuildHorizontalCapsule(float half, float radius, int arcSegments)
        {
            Vector2F[] points = new Vector2F[(arcSegments + 1) * 2];
            int index = 0;

            for (int i = 0; i <= arcSegments; i++)
            {
                float angle = -MathF.PI * 0.5f + MathF.PI * i / arcSegments;
                points[index++] = new Vector2F(half + MathF.Cos(angle) * radius, MathF.Sin(angle) * radius);
            }

            for (int i = 0; i <= arcSegments; i++)
            {
                float angle = MathF.PI * 0.5f + MathF.PI * i / arcSegments;
                points[index++] = new Vector2F(-half + MathF.Cos(angle) * radius, MathF.Sin(angle) * radius);
            }

            return points;
        }

        private static Vector2F[] BuildVerticalCapsule(float half, float radius, int arcSegments)
        {
            Vector2F[] points = new Vector2F[(arcSegments + 1) * 2];
            int index = 0;

            for (int i = 0; i <= arcSegments; i++)
            {
                float angle = MathF.PI * i / arcSegments;
                points[index++] = new Vector2F(MathF.Cos(angle) * radius, half + MathF.Sin(angle) * radius);
            }

            for (int i = 0; i <= arcSegments; i++)
            {
                float angle = MathF.PI + MathF.PI * i / arcSegments;
                points[index++] = new Vector2F(MathF.Cos(angle) * radius, -half + MathF.Sin(angle) * radius);
            }

            return points;
        }

        private static Vector2F[] BuildRoundedRectanglePolygon(float width, float height, float radius, int cornerSegments)
        {
            float halfWidth = width * 0.5f;
            float halfHeight = height * 0.5f;
            float clamped = MathF.Min(MathF.Max(0f, radius), MathF.Min(halfWidth, halfHeight));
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
            AddArc(points, ref index, -halfWidth + clamped, -halfHeight + clamped, clamped, MathF.PI, MathF.PI * 1.5f, cornerSegments);
            // top-right corner
            AddArc(points, ref index, halfWidth - clamped, -halfHeight + clamped, clamped, -MathF.PI * 0.5f, 0f, cornerSegments);
            // bottom-right corner
            AddArc(points, ref index, halfWidth - clamped, halfHeight - clamped, clamped, 0f, MathF.PI * 0.5f, cornerSegments);
            // bottom-left corner
            AddArc(points, ref index, -halfWidth + clamped, halfHeight - clamped, clamped, MathF.PI * 0.5f, MathF.PI, cornerSegments);
            return points;
        }

        private static void AddArc(Vector2F[] points, ref int index, float centerX, float centerY, float radius, float start, float end, int segments)
        {
            for (int i = 0; i <= segments; i++)
            {
                float angle = start + (end - start) * i / segments;
                points[index++] = new Vector2F(centerX + MathF.Cos(angle) * radius, centerY + MathF.Sin(angle) * radius);
            }
        }

        private static bool PointInTriangle(Vector2F p, Vector2F a, Vector2F b, Vector2F c)
        {
            float d1 = Sign(p, a, b);
            float d2 = Sign(p, b, c);
            float d3 = Sign(p, c, a);
            bool hasNegative = d1 < 0f || d2 < 0f || d3 < 0f;
            bool hasPositive = d1 > 0f || d2 > 0f || d3 > 0f;
            return !(hasNegative && hasPositive);
        }

        private static float Sign(Vector2F p1, Vector2F p2, Vector2F p3) =>
            (p1.X - p3.X) * (p2.Y - p3.Y) - (p2.X - p3.X) * (p1.Y - p3.Y);
    }
}
