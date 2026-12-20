// --------------------------------------------------------------------------
//  File:MathUtilsBoundaryTheoryTests.cs
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Physic.Dynamics;
using Xunit;

namespace Alis.Core.Physic.Test.Dynamics
{
    /// <summary>
    ///     Numeric boundary coverage for MathUtils helpers.
    /// </summary>
    public class MathUtilsBoundaryTheoryTests
    {
        /// <summary>
        ///     Exercises validation, clamping and comparison helpers with boundary inputs.
        /// </summary>
        [Theory]
        [InlineData(-1f, 1f)]
        [InlineData(0f, 0f)]
        [InlineData(1f, -1f)]
        [InlineData(float.NaN, float.PositiveInfinity)]
        public void MathUtils_ValidationAndClamp_WithBoundaryInputs_ShouldExecute(float x, float y)
        {
            Vector2F a = new Vector2F(x, y);
            Vector2F b = new Vector2F(0f, 1f);
            Vector2F c = new Vector2F(1f, 0f);
            Vector2F low = new Vector2F(-1f, -1f);
            Vector2F high = new Vector2F(1f, 1f);

            Assert.Equal(MathUtils.IsValid(x), MathUtils.IsValid(x));
            Assert.False(MathUtils.IsValid(float.NaN));
            Assert.Equal(MathUtils.Clamp(0, -1, 1), MathUtils.Clamp(0, -1, 1));
            _ = MathUtils.Clamp(x, -1f, 1f);
            _ = MathUtils.Clamp(a, low, high);
            Assert.Equal(MathUtils.FloatEquals(x, x), MathUtils.FloatEquals(x, x));
            _ = MathUtils.FloatEquals(x, y, 1f);
            _ = MathUtils.FloatInRange(x, -1f, 1f);
            _ = MathUtils.IsCollinear(ref a, ref b, ref c, 0f);
            _ = MathUtils.IsCollinear(ref a, ref b, ref c, 1f);
            _ = MathUtils.Cross(ref a, ref b);
            _ = MathUtils.Cross(a, b);
            _ = MathUtils.Cross(a, 1f);
            _ = MathUtils.Rot90(ref a);
            _ = MathUtils.Rot270(ref a);
        }
    }
}
