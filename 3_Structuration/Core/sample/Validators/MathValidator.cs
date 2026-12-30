using System;
using Alis.Core.Aspect.Math;
using Alis.Core.Aspect.Math.Collections;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Aspect.Math.Matrix;
using Alis.Core.Aspect.Math.Shapes;
using Alis.Core.Aspect.Math.Shapes.Circle;
using Alis.Core.Aspect.Math.Shapes.Line;
using Alis.Core.Aspect.Math.Shapes.Point;
using Alis.Core.Aspect.Math.Shapes.Rectangle;
using Alis.Core.Aspect.Math.Shapes.Square;
using Alis.Core.Aspect.Math.Util;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Sample.Validation;

namespace Alis.Core.Sample.Validators
{
    /// <summary>
    ///     Validates vectors, matrices, shapes, interpolation helpers, randomness and immutable arrays.
    /// </summary>
    internal static class MathValidator
    {
        /// <summary>Creates the Math validation module.</summary>
        internal static ValidationModule Create()
        {
            return new ValidationModule(
                "math",
                "Alis.Core.Aspect.Math",
                "Vectors, matrices, shapes, colors, helpers, quaternions, randomness and FastImmutableArray",
                new ValidationCheck(
                    "math.vectors",
                    "Vector2F/3F/4F arithmetic, normalization, transforms and copy helpers work.",
                    ValidateVectors),
                new ValidationCheck(
                    "math.matrices",
                    "Matrix2X2, Matrix3X2, Matrix3X3 and Matrix4X4 transforms and solves work.",
                    ValidateMatrices),
                new ValidationCheck(
                    "math.shapes-colors",
                    "Shape structs implement IShape, rectangle containment works and Color/Depth are usable.",
                    ValidateShapesAndColors),
                new ValidationCheck(
                    "math.helpers-random",
                    "CustomMathF, Helper, Quaternion and RandomUtils provide deterministic math utilities.",
                    ValidateHelpersAndRandom),
                new ValidationCheck(
                    "math.collections",
                    "FastImmutableArray builder operations and Alis HashCode helpers work.",
                    ValidateCollections));
        }

        /// <summary>
        /// Validates the vectors
        /// </summary>
        private static void ValidateVectors()
        {
            Vector2F a = new Vector2F(3f, 4f);
            Vector2F b = new Vector2F(1f, 2f);
            AssertEx.Near(5f, a.Length(), 0.001f, "Vector2F length mismatch.");
            AssertEx.Near(25f, a.LengthSquared(), 0.001f, "Vector2F length squared mismatch.");
            AssertEx.True(a + b == new Vector2F(4f, 6f), "Vector2F addition mismatch.");
            AssertEx.True(a - b == new Vector2F(2f, 2f), "Vector2F subtraction mismatch.");
            AssertEx.True(a * 2f == new Vector2F(6f, 8f), "Vector2F scalar multiply mismatch.");
            AssertEx.True(a / 2f == new Vector2F(1.5f, 2f), "Vector2F scalar divide mismatch.");
            AssertEx.True(-b == new Vector2F(-1f, -2f), "Vector2F negation mismatch.");
            AssertEx.Near(11f, Vector2F.Dot(a, b), 0.001f, "Vector2F dot mismatch.");
            AssertEx.Near(5f, Vector2F.Distance(Vector2F.Zero, a), 0.001f, "Vector2F distance mismatch.");
            AssertEx.Near(25f, Vector2F.DistanceSquared(Vector2F.Zero, a), 0.001f, "Vector2F distance squared mismatch.");
            AssertEx.Near(1f, Vector2F.Normalize(new Vector2F(3f, 4f)).Length(), 0.001f, "Vector2F normalize mismatch.");
            AssertEx.True(Vector2F.LerP(new Vector2F(0f, 0f), new Vector2F(10f, 20f), 0.25f) == new Vector2F(2.5f, 5f),
                "Vector2F LerP mismatch.");
            AssertEx.True(Vector2F.Clamp(new Vector2F(5f, -5f), Vector2F.Zero, Vector2F.One) == new Vector2F(1f, 0f),
                "Vector2F Clamp mismatch.");
            AssertEx.True(Vector2F.Min(a, b) == b, "Vector2F Min mismatch.");
            AssertEx.True(Vector2F.Max(a, b) == a, "Vector2F Max mismatch.");
            AssertEx.True(Vector2F.Reflect(new Vector2F(1f, -1f), Vector2F.UnitY) == new Vector2F(1f, 1f),
                "Vector2F Reflect mismatch.");

            Vector2F moved = Vector2F.Transform(new Vector2F(1f, 2f), new Matrix3X2(1f, 0f, 0f, 1f, 10f, 20f));
            AssertEx.True(moved == new Vector2F(11f, 22f), "Vector2F Matrix3X2 transform mismatch.");
            Vector2F moved4 = Vector2F.Transform(new Vector2F(1f, 2f), Matrix4X4.CreateTranslation(new Vector3F(10f, 20f, 0f)));
            AssertEx.True(moved4 == new Vector2F(11f, 22f), "Vector2F Matrix4X4 transform mismatch.");
            Vector2F normal = Vector2F.TransformNormal(new Vector2F(1f, 0f), new Matrix3X2(2f, 0f, 0f, 2f, 10f, 20f));
            AssertEx.True(normal == new Vector2F(2f, 0f), "Vector2F TransformNormal mismatch.");

            Vector3F u = new Vector3F(1f, 0f, 0f);
            Vector3F v = new Vector3F(0f, 1f, 0f);
            AssertEx.True(Vector3F.Cross(u, v) == Vector3F.UnitZ, "Vector3F cross mismatch.");
            AssertEx.Near(0f, Vector3F.Dot(u, v), 0.001f, "Vector3F dot mismatch.");
            AssertEx.Near(1f, Vector3F.Normalize(new Vector3F(2f, 0f, 0f)).Length(), 0.001f, "Vector3F normalize mismatch.");
            AssertEx.Near(3f, Vector4F.Get(new Vector4F(1f, 2f, 3f, 4f), 2), 0.001f, "Vector4F.Get mismatch.");
            AssertEx.Near(0f, Vector4F.Get(new Vector4F(1f, 2f, 3f, 4f), 9), 0.001f, "Vector4F.Get out-of-range mismatch.");

            float[] data = new float[2];
            new Vector2F(7f, 9f).CopyTo(data);
            AssertEx.Near(7f, data[0], 0.001f, "Vector2F.CopyTo[0] mismatch.");
            AssertEx.Near(9f, data[1], 0.001f, "Vector2F.CopyTo[1] mismatch.");
            AssertEx.True(a == new Vector2F(3f, 4f), "Vector2F equality mismatch.");
            AssertEx.True(a.GetHashCode() == new Vector2F(3f, 4f).GetHashCode(), "Vector2F hash mismatch.");
            AssertEx.NotEqual(a, b, "Vector2F inequality mismatch.");
        }

        /// <summary>
        /// Validates the matrices
        /// </summary>
        private static void ValidateMatrices()
        {
            Matrix2X2 rotation = new Matrix2X2((float) (Math.PI / 2.0));
            AssertEx.Near((float) (-Math.PI / 2.0), rotation.GetAngle(), 0.01f, "Matrix2X2 angle mismatch.");
            Matrix2X2 identity2 = new Matrix2X2(1f, 0f, 0f, 1f);
            Vector2F solved = identity2.Solve(new Vector2F(3f, 4f));
            AssertEx.Near(3f, solved.X, 0.01f, "Matrix2X2 solve X mismatch.");
            AssertEx.Near(4f, solved.Y, 0.01f, "Matrix2X2 solve Y mismatch.");
            Matrix2X2 inverse = rotation.GetInverse();
            Vector2F roundTrip = inverse.Solve(rotation.Solve(new Vector2F(0f, 1f)));
            AssertEx.Near(0f, roundTrip.X, 0.01f, "Matrix2X2 inverse X mismatch.");
            AssertEx.Near(1f, roundTrip.Y, 0.01f, "Matrix2X2 inverse Y mismatch.");

            Matrix3X2 translate = new Matrix3X2(1f, 0f, 0f, 1f, 5f, 6f);
            Matrix3X2 scale = Matrix3X2.CreateScale(2f, 3f);
            AssertEx.True(scale.Translation == Vector2F.Zero, "Matrix3X2 scale translation mismatch.");
            AssertEx.Near(6f, scale.GetDeterminant(), 0.001f, "Matrix3X2 determinant mismatch.");
            Matrix3X2 combined = translate * scale;
            AssertEx.Near(10f, combined.M31, 0.001f, "Matrix3X2 multiply translation X mismatch.");
            AssertEx.Near(18f, combined.M32, 0.001f, "Matrix3X2 multiply translation Y mismatch.");
            Matrix3X2 sum = translate + new Matrix3X2(1f, 0f, 0f, 1f, 2f, 3f);
            AssertEx.True(sum.Translation == new Vector2F(7f, 9f), "Matrix3X2 add mismatch.");
            AssertEx.True(Matrix3X2.CreateScale(2f, 2f) == new Matrix3X2(2f, 0f, 0f, 2f, 0f, 0f), "Matrix3X2 scale equality mismatch.");

            Matrix3X3 identity = new Matrix3X3(
                1f, 0f, 0f,
                0f, 1f, 0f,
                0f, 0f, 1f);
            Vector3F solution = identity.Solve33(new Vector3F(2f, 3f, 4f));
            AssertEx.True(solution == new Vector3F(2f, 3f, 4f), "Matrix3X3 Solve33 mismatch.");
            Vector2F solution2 = identity.Solve22(new Vector2F(5f, 6f));
            AssertEx.True(solution2 == new Vector2F(5f, 6f), "Matrix3X3 Solve22 mismatch.");

            Matrix4X4 translation = Matrix4X4.CreateTranslation(new Vector3F(1f, 2f, 3f));
            AssertEx.Near(1f, translation.M41, 0.001f, "Matrix4X4 translation X mismatch.");
            AssertEx.Near(2f, translation.M42, 0.001f, "Matrix4X4 translation Y mismatch.");
            Matrix4X4 zRotation = Matrix4X4.CreateRotationZ((float) (Math.PI / 2.0));
            AssertEx.Near(0f, zRotation.M11, 0.001f, "Matrix4X4 rotation Z M11 mismatch.");
            AssertEx.Near(1f, zRotation.M12, 0.001f, "Matrix4X4 rotation Z M12 mismatch.");
            Matrix4X4 xRotation = Matrix4X4.CreateRotationX((float) (Math.PI / 2.0));
            AssertEx.Near(0f, xRotation.M22, 0.001f, "Matrix4X4 rotation X M22 mismatch.");
            AssertEx.Near(1f, xRotation.M23, 0.001f, "Matrix4X4 rotation X M23 mismatch.");
            Matrix4X4 projection = Matrix4X4.CreatePerspectiveFieldOfView(1f, 1.5f, 0.1f, 100f);
            AssertEx.Near(-1f, projection.M43, 0.001f, "Matrix4X4 projection M43 mismatch.");
            Matrix4X4 product = Matrix4X4.Multiply(Matrix4X4.Identity, translation);
            AssertEx.True(product == translation, "Matrix4X4 multiply identity mismatch.");
            Matrix4X4 ortho = Matrix4X4.CreateOrthographicOffCenter(-10f, 10f, -5f, 5f, 0.1f, 100f);
            AssertEx.True(ortho != Matrix4X4.Identity, "Matrix4X4 orthographic matrix must differ from identity.");
            AssertEx.Contains(translation.ToString(), "M41", "Matrix4X4 ToString must describe components.");
        }

        /// <summary>
        /// Validates the shapes and colors
        /// </summary>
        private static void ValidateShapesAndColors()
        {
            IShape point = new PointF(1f, 2f);
            IShape pointI = new PointI { X = 1, Y = 2 };
            IShape circle = new CircleF { X = 3f, Y = 4f, R = 5f };
            IShape circleI = new CircleI { X = 3, Y = 4, R = 5 };
            IShape line = new LineF { X1 = 0f, Y1 = 0f, X2 = 5f, Y2 = 5f };
            IShape lineI = new LineI { X1 = 0, Y1 = 0, X2 = 5, Y2 = 5 };
            IShape square = new SquareF { X = 1f, Y = 1f, W = 4f };
            IShape squareI = new SquareI { X = 1, Y = 1, W = 4 };
            IShape rectangle = new RectangleF(0f, 0f, 10f, 5f);
            IShape rectangleI = new RectangleI(0, 0, 10, 5);
            AssertEx.NotNull(point, "PointF shape missing.");
            AssertEx.NotNull(pointI, "PointI shape missing.");
            AssertEx.NotNull(circle, "CircleF shape missing.");
            AssertEx.NotNull(circleI, "CircleI shape missing.");
            AssertEx.NotNull(line, "LineF shape missing.");
            AssertEx.NotNull(lineI, "LineI shape missing.");
            AssertEx.NotNull(square, "SquareF shape missing.");
            AssertEx.NotNull(squareI, "SquareI shape missing.");
            AssertEx.NotNull(rectangle, "RectangleF shape missing.");
            AssertEx.NotNull(rectangleI, "RectangleI shape missing.");

            RectangleF rect = new RectangleF(0f, 0f, 10f, 5f);
            AssertEx.True(rect.Contains(new Vector2F(5f, 2.5f)), "RectangleF must contain an interior point.");
            AssertEx.False(rect.Contains(new Vector2F(11f, 2.5f)), "RectangleF must reject an exterior point.");
            PointF copied = new PointF(new PointF(4f, 6f));
            AssertEx.Near(4f, copied.X, 0.001f, "PointF copy constructor X mismatch.");
            AssertEx.Near(6f, copied.Y, 0.001f, "PointF copy constructor Y mismatch.");

            Color color = new Color(10, 20, 30, 40);
            AssertEx.Equal((byte) 10, color.R, "Color red channel mismatch.");
            AssertEx.Equal((byte) 20, color.G, "Color green channel mismatch.");
            AssertEx.Equal((byte) 30, color.B, "Color blue channel mismatch.");
            AssertEx.Equal((byte) 40, color.A, "Color alpha channel mismatch.");
            AssertEx.Equal((byte) 255, Color.White.A, "Color.White alpha mismatch.");
            AssertEx.Equal((byte) 0, Color.Transparent.A, "Color.Transparent alpha mismatch.");
            Depth depth = new Depth(7);
            AssertEx.Equal(7, depth.Value, "Depth value mismatch.");
        }

        /// <summary>
        /// Validates the helpers and random
        /// </summary>
        private static void ValidateHelpersAndRandom()
        {
            AssertEx.Near(3f, CustomMathF.Sqrt(9f), 0.001f, "CustomMathF.Sqrt mismatch.");
            AssertEx.Near(5f, CustomMathF.Abs(-5f), 0.001f, "CustomMathF.Abs mismatch.");
            AssertEx.Near(1f, CustomMathF.Cos(0f), 0.01f, "CustomMathF.Cos mismatch.");
            AssertEx.Near(0f, CustomMathF.Sin(0f), 0.01f, "CustomMathF.Sin mismatch.");
            AssertEx.Near(0f, CustomMathF.Acos(1f), 0.001f, "CustomMathF.Acos mismatch.");
            AssertEx.Equal(5, CustomMathF.Max(5, 3), "CustomMathF.Max int mismatch.");
            AssertEx.Equal(3, CustomMathF.Min(5, 3), "CustomMathF.Min int mismatch.");
            AssertEx.Near(5f, CustomMathF.Max(5f, 3f), 0.001f, "CustomMathF.Max float mismatch.");
            AssertEx.Near(3f, CustomMathF.Min(5f, 3f), 0.001f, "CustomMathF.Min float mismatch.");
            AssertEx.Near(2f, CustomMathF.Clamp(5f, 0f, 2f), 0.001f, "CustomMathF.Clamp mismatch.");
            AssertEx.Near(2f, CustomMathF.Round(1.6f), 0.001f, "CustomMathF.Round mismatch.");
            AssertEx.Near((float) Math.E, CustomMathF.Exp(1f), 0.01f, "CustomMathF.Exp mismatch.");

            AssertEx.Near(5f, Helper.Lerp(0f, 10f, 0.5f), 0.001f, "Helper.Lerp mismatch.");
            AssertEx.Near(1f, Helper.Clamp(2f, 0f, 1f), 0.001f, "Helper.Clamp mismatch.");
            AssertEx.Near(0.5f, Helper.SmoothStep(0f, 1f, 0.5f), 0.01f, "Helper.SmoothStep mismatch.");
            AssertEx.Near(180f, Helper.ToDegrees((float) Math.PI), 0.01f, "Helper.ToDegrees mismatch.");
            AssertEx.Near((float) Math.PI, Helper.ToRadians(180f), 0.01f, "Helper.ToRadians mismatch.");
            AssertEx.Near(4f, Helper.Distance(2f, -2f), 0.001f, "Helper.Distance mismatch.");
            AssertEx.Near(3f, Helper.Barycentric(0f, 2f, 4f, 0.5f, 0.5f), 0.001f, "Helper.Barycentric mismatch.");
            AssertEx.Near(5f, Helper.CatmullRom(0f, 5f, 5f, 5f, 0f), 0.001f, "Helper.CatmullRom mismatch.");
            AssertEx.True(Helper.IsPowerOfTwo(16), "Helper.IsPowerOfTwo must accept powers of two.");
            AssertEx.False(Helper.IsPowerOfTwo(18), "Helper.IsPowerOfTwo must reject non-powers of two.");
            AssertEx.Near(0f, Helper.WrapAngle((float) (2.0 * Math.PI)), 0.01f, "Helper.WrapAngle mismatch.");

            Quaternion q = new Quaternion(0f, 0f, 0f, 1f);
            Quaternion sum = q + new Quaternion(1f, 2f, 3f, 4f);
            AssertEx.Near(1f, sum.X, 0.01f, "Quaternion add X mismatch.");
            AssertEx.Near(5f, sum.W, 0.01f, "Quaternion add W mismatch.");
            Quaternion scaled = q * 2f;
            AssertEx.Near(2f, scaled.W, 0.01f, "Quaternion scale mismatch.");
            Quaternion difference = sum - q;
            AssertEx.True(difference == new Quaternion(1f, 2f, 3f, 4f), "Quaternion subtraction mismatch.");
            AssertEx.True(q != sum, "Quaternion inequality mismatch.");
            AssertEx.NotNullOrEmpty(q.ToString(), "Quaternion ToString must not be empty.");

            for (int i = 0; i < 20; i++)
            {
                int value = RandomUtils.GetInt32(1, 3);
                AssertEx.InRange(value, 1, 3, "RandomUtils.GetInt32 range mismatch.");
                int value2 = RandomUtils.GetInt32(2);
                AssertEx.InRange(value2, 0, 2, "RandomUtils.GetInt32 upper range mismatch.");
            }

            AssertEx.Throws<ArgumentException>(() => RandomUtils.GetInt32(5, 1), "Invalid RandomUtils range must throw.");
            AssertEx.Throws<ArgumentException>(() => RandomUtils.GetInt32(-1), "Negative RandomUtils bound must throw.");
        }

        /// <summary>
        /// Validates the collections
        /// </summary>
        private static void ValidateCollections()
        {
            FastImmutableArray<int>.Builder builder = FastImmutableArray<int>.CreateBuilder<int>(4);
            builder.Add(3);
            builder.Add(1);
            builder.Add(2);
            builder.Insert(1, 9);
            AssertEx.Equal(4, builder.Count, "Builder count mismatch.");
            AssertEx.True(builder.Contains(9), "Builder must find inserted item.");
            AssertEx.Equal(1, builder.IndexOf(9), "Builder index lookup mismatch.");
            builder.Remove(9);
            AssertEx.Equal(3, builder.Count, "Builder remove mismatch.");
            builder.Sort();
            AssertEx.Equal(1, builder[0], "Builder sort mismatch.");
            builder.Reverse();
            AssertEx.Equal(3, builder[0], "Builder reverse mismatch.");
            FastImmutableArray<int> immutable = builder.ToImmutable();
            AssertEx.Equal(3, immutable.Length, "Immutable array length mismatch.");
            AssertEx.Equal(3, immutable[0], "Immutable array index mismatch.");
            int total = 0;
            foreach (int value in immutable)
            {
                total += value;
            }

            AssertEx.Equal(6, total, "Immutable array enumeration mismatch.");
            int[] destination = new int[3];
            immutable.CopyTo(destination);
            AssertEx.Equal(1, destination[2], "Immutable array copy mismatch.");
            AssertEx.True(immutable.AsSpan().Length == 3, "Immutable array AsSpan length mismatch.");
            AssertEx.Equal(3, immutable.ItemRef(0), "Immutable array ItemRef mismatch.");
            FastImmutableArray<int> empty = FastImmutableArray<int>.Empty;
            AssertEx.True(empty.IsEmpty, "Empty FastImmutableArray must report IsEmpty.");
            FastImmutableArray<int> alias = immutable;
            AssertEx.True(immutable == alias, "FastImmutableArray reference equality mismatch.");
            AssertEx.True(immutable != builder.ToImmutable(), "Distinct backing arrays must not compare equal.");
            AssertEx.True(immutable != empty, "FastImmutableArray inequality mismatch.");

            Alis.Core.Aspect.Math.HashCode hash = new Alis.Core.Aspect.Math.HashCode();
            hash.Add(42);
            hash.Add("Alis");
            AssertEx.NotEqual(0, hash.ToHashCode(), "Alis HashCode must combine values.");
            AssertEx.NotEqual(0, Alis.Core.Aspect.Math.HashCode.Combine(1, "two", 3.0f), "Static HashCode.Combine mismatch.");
        }
    }
}
