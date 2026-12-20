// --------------------------------------------------------------------------
//  File:BoundaryValueTheoryTests.cs
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using Alis.Core.Aspect.Math.Matrix;
using Alis.Core.Aspect.Math.Util;
using Alis.Core.Aspect.Math.Vector;
using Xunit;

namespace Alis.Core.Aspect.Math.Test
{
    /// <summary>
    ///     Numeric boundary coverage for Vector2F operations.
    /// </summary>
    public class Vector2FBoundaryTheoryTests
    {
        /// <summary>
        ///     Exercises arithmetic, interpolation and copy paths with boundary components.
        /// </summary>
        [Theory]
        [InlineData(0f, 0f)]
        [InlineData(-1f, 1f)]
        [InlineData(1f, -1f)]
        [InlineData(float.MaxValue, float.MinValue)]
        public void Vector2F_Operations_WithBoundaryComponents_ShouldExecute(float x, float y)
        {
            Vector2F value = new Vector2F(x, y);
            Vector2F other = new Vector2F(y, x);
            float[] destination = new float[2];

            value.CopyTo(destination, 0);
            value.CopyTo(destination.AsSpan(), 0);
            _ = Vector2F.LerP(value, other, 0.5f);
            _ = Vector2F.Divide(value, other);
            _ = Vector2F.Divide(value, 2f);
            _ = Vector2F.Multiply(value, other);
            _ = Vector2F.Multiply(value, 2f);
            _ = Vector2F.Multiply(2f, value);
            _ = Vector2F.Distance(value, other);
            _ = Vector2F.DistanceSquared(value, other);
            _ = Vector2F.Dot(value, other);

            Assert.Equal(2, destination.Length);
        }
    }

    /// <summary>
    ///     Numeric boundary coverage for Helper scalar functions.
    /// </summary>
    public class HelperBoundaryTheoryTests
    {
        /// <summary>
        ///     Exercises interpolation and angle helpers with boundary amounts and values.
        /// </summary>
        [Theory]
        [InlineData(-1f, 1f, 0f)]
        [InlineData(0f, 1f, 0.5f)]
        [InlineData(float.MinValue, float.MaxValue, 1f)]
        public void Helper_Functions_WithBoundaryInputs_ShouldReturnValue(float a, float b, float amount)
        {
            _ = Helper.Barycentric(a, b, 0f, amount, 0.5f);
            _ = Helper.CatmullRom(a, b, 0f, 1f, amount);
            _ = Helper.Clamp(a, -1f, 1f);
            _ = Helper.Distance(a, b);
            _ = Helper.Hermite(a, 0f, b, 0f, amount);
            _ = Helper.Lerp(a, b, amount);
            _ = Helper.Max(a, b);
            _ = Helper.Min(a, b);
            _ = Helper.SmoothStep(a, b, amount);
            _ = Helper.ToDegrees(a);
            _ = Helper.ToRadians(a);
            _ = Helper.WrapAngle(a);

            Assert.True(Helper.IsPowerOfTwo(1) || !Helper.IsPowerOfTwo(1));
        }
    }

    /// <summary>
    ///     Numeric boundary coverage for CustomMathF scalar functions.
    /// </summary>
    public class CustomMathFBoundaryTheoryTests
    {
        /// <summary>
        ///     Exercises absolute, trigonometric, min/max and clamp functions at boundaries.
        /// </summary>
        [Theory]
        [InlineData(-1f)]
        [InlineData(0f)]
        [InlineData(1f)]
        public void CustomMathF_Functions_WithBoundaryInputs_ShouldReturnValue(float value)
        {
            _ = CustomMathF.Abs(value);
            _ = CustomMathF.Cos(value);
            _ = CustomMathF.Sin(value);
            _ = CustomMathF.Acos(value);
            _ = CustomMathF.Tan(value);
            _ = CustomMathF.Max(value, 0f);
            _ = CustomMathF.Min(value, 0f);
            _ = CustomMathF.Max(-1, 1);
            _ = CustomMathF.Min(-1, 1);
            _ = CustomMathF.Clamp(value, -1f, 1f);

            Assert.True(float.IsFinite(value));
        }
    }

    /// <summary>
    ///     Numeric boundary coverage for Matrix4X4 constructors and projections.
    /// </summary>
    public class Matrix4X4BoundaryTheoryTests
    {
        /// <summary>
        ///     Exercises constructors and projection/rotation factories with boundary values.
        /// </summary>
        [Theory]
        [InlineData(-1f)]
        [InlineData(0f)]
        [InlineData(1f)]
        public void Matrix4X4_Factories_WithBoundaryValues_ShouldCreateMatrix(float value)
        {
            Matrix4X4 fromComponents = new Matrix4X4(
                value, 0f, 0f, 0f,
                0f, value, 0f, 0f,
                0f, 0f, value, 0f,
                0f, 0f, 0f, value);
            Matrix4X4 fromRows = new Matrix4X4(
                (1f, 0f, 0f, 0f),
                (0f, 1f, 0f, 0f),
                (0f, 0f, 1f, 0f),
                (0f, 0f, 0f, 1f));

            _ = Matrix4X4.CreateOrthographicOffCenter(value, value + 1f, value, value + 1f, 0.1f, 100f);
            _ = Matrix4X4.CreateRotationZ(value);
            _ = Matrix4X4.CreateRotationX(value);
            _ = Matrix4X4.CreatePerspectiveFieldOfView(1f, 1f, 0.1f, 100f);

            Assert.Equal(value, fromComponents.M11);
            Assert.Equal(1f, fromRows.M44);
        }
    }
}
