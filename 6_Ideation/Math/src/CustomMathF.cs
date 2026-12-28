// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:CustomMathF.cs
// 
//  Author:Pablo Perdomo Falcón
//  Web:https://www.pabllopf.dev/
// 
//  Copyright (c) 2021 GNU General Public License v3.0
// 
//  This program is free software:you can redistribute it and/or modify
//  it under the terms of the GNU General Public License as published by
//  the Free Software Foundation, either version 3 of the License, or
//  (at your option) any later version.
// 
//  This program is distributed in the hope that it will be useful,
//  but WITHOUT ANY WARRANTY without even the implied warranty of
//  MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.See the
//  GNU General Public License for more details.
// 
//  You should have received a copy of the GNU General Public License
//  along with this program.If not, see <http://www.gnu.org/licenses/>.
// 
//  --------------------------------------------------------------------------

namespace Alis.Core.Aspect.Math
{
    /// <summary>
    ///     Provides custom single-precision floating-point mathematical operations including square root,
    ///     trigonometric functions (sin, cos, tan, acos), absolute value, min/max, and clamping.
    ///     Uses Taylor series approximations where applicable with a fixed iteration count.
    /// </summary>
    public static class CustomMathF
    {
        /// <summary>Represents the natural logarithmic base (2.7182817f), also known as Euler's number, specified by the constant <see langword="e" />.</summary>
        public const float E = 2.7182817f;

        /// <summary>Represents the ratio of the circumference of a circle to its diameter (3.1415927f), specified by the constant π (pi).</summary>
        public const float Pi = 3.1415927f;

        /// <summary>Represents the number of radians in one full turn (6.2831855f), equivalent to 2π, specified by the constant τ (tau).</summary>
        public const float Tau = 6.2831855f;

        /// <summary>
        ///     The max iterations
        /// </summary>
        private const int MaxIterations = 10;

        /// <summary>
        ///     Computes the square root of a single-precision floating-point number using Newton's method.
        /// </summary>
        /// <param name="x">The non-negative value whose square root is to be computed.</param>
        /// <returns>
        ///     The positive square root of <paramref name="x" />. Returns <see cref="float.NaN" /> if <paramref name="x" /> is negative.
        /// </returns>
        public static float Sqrt(float x)
        {
            if (x < 0f)
            {
                return float.NaN;
            }

            if ((Abs(x) < float.Epsilon) && (Abs(x) > -float.Epsilon))
            {
                return 0f;
            }

            float current = x;
            float previous;

            do
            {
                previous = current;
                current = (previous + x / previous) * 0.5f;
            } while (Abs(current - previous) > 0.0001f);

            return current;
        }

        /// <summary>
        ///     Returns the absolute value of a single-precision floating-point number.
        /// </summary>
        /// <param name="value">The value to compute the absolute value of.</param>
        /// <returns>The absolute value of <paramref name="value" />.</returns>
        public static float Abs(float value) => value < 0f ? -value : value;

        /// <summary>
        ///     Computes the cosine of a single-precision floating-point angle using a Taylor series approximation.
        /// </summary>
        /// <param name="x">The angle in radians.</param>
        /// <returns>
        ///     The cosine of <paramref name="x" />. Returns <see cref="float.NaN" /> if <paramref name="x" /> is
        ///     <see cref="float.NaN" /> or <see cref="float.PositiveInfinity" /> or <see cref="float.NegativeInfinity" />.
        /// </returns>
        public static float Cos(float x)
        {
            if (float.IsNaN(x) || float.IsInfinity(x))
            {
                return float.NaN;
            }

            x %= 2 * Pi;

            float result = 1.0f;
            float term = 1.0f;

            for (int i = 1; i <= MaxIterations; i++)
            {
                term *= -x * x / (2 * i * (2 * i - 1));
                result += term;
            }

            return result;
        }

        /// <summary>
        ///     Computes the sine of a single-precision floating-point angle using a Taylor series approximation.
        /// </summary>
        /// <param name="x">The angle in radians.</param>
        /// <returns>
        ///     The sine of <paramref name="x" />. Returns <see cref="float.NaN" /> if <paramref name="x" /> is
        ///     <see cref="float.NaN" /> or <see cref="float.PositiveInfinity" /> or <see cref="float.NegativeInfinity" />.
        /// </returns>
        
        public static float Sin(float x)
        {
            if (float.IsNaN(x) || float.IsInfinity(x))
            {
                return float.NaN;
            }

            x %= 2 * Pi;

            if (x > Pi / 2)
            {
                x = Pi - x;
            }
            else if (x < -Pi / 2)
            {
                x = -Pi - x;
            }

            float result = x;
            float term = x;

            for (int i = 1; i <= MaxIterations; i++)
            {
                term *= -x * x / (2 * i * (2 * i + 1));
                result += term;
            }

            return result;
        }

        /// <summary>
        ///     Computes the arccosine (inverse cosine) of a single-precision floating-point number.
        /// </summary>
        /// <param name="x">A value between -1 and 1 representing the cosine of an angle.</param>
        /// <returns>
        ///     The arccosine of <paramref name="x" /> in radians. Returns <see cref="float.NaN" /> if <paramref name="x" />
        ///     is outside the interval [-1, 1] or is <see cref="float.NaN" />.
        /// </returns>
        
        public static float Acos(float x)
        {
            if (x < -1f || x > 1f || float.IsNaN(x))
            {
                return float.NaN;
            }

            // Exact values at boundaries — Taylor series converges too slowly near ±1
            if (x <= -1f) return Pi;
            if (x >= 1f) return 0f;

            float angle = Pi / 2;
            float term = x;
            float squared = x * x;

            for (int i = 1; i <= MaxIterations; i++)
            {
                angle -= term;

                if (Abs(term) < float.Epsilon)
                {
                    break;
                }

                term *= squared * (2 * i - 1) * (2 * i - 1) / (2 * i * (2 * i + 1));
            }

            return angle;
        }

        /// <summary>
        ///     Returns the larger of two 32-bit signed integers.
        /// </summary>
        /// <param name="val1">The first value to compare.</param>
        /// <param name="val2">The second value to compare.</param>
        /// <returns>The larger of <paramref name="val1" /> and <paramref name="val2" />.</returns>
        public static int Max(int val1, int val2) => val1 >= val2 ? val1 : val2;

        /// <summary>
        ///     Returns the smaller of two 32-bit signed integers.
        /// </summary>
        /// <param name="y3">The first value to compare.</param>
        /// <param name="y4">The second value to compare.</param>
        /// <returns>The smaller of <paramref name="y3" /> and <paramref name="y4" />.</returns>
        public static int Min(int y3, int y4) => y3 <= y4 ? y3 : y4;

        /// <summary>
        ///     Returns the larger of two single-precision floating-point numbers.
        /// </summary>
        /// <param name="val1">The first value to compare.</param>
        /// <param name="val2">The second value to compare.</param>
        /// <returns>The larger of <paramref name="val1" /> and <paramref name="val2" />.</returns>
        public static float Max(float val1, float val2) => val1 >= val2 ? val1 : val2;

        /// <summary>
        ///     Returns the smaller of two single-precision floating-point numbers.
        /// </summary>
        /// <param name="y3">The first value to compare.</param>
        /// <param name="y4">The second value to compare.</param>
        /// <returns>The smaller of <paramref name="y3" /> and <paramref name="y4" />.</returns>
        public static float Min(float y3, float y4) => y3 <= y4 ? y3 : y4;

        /// <summary>
        ///     Restricts a single-precision floating-point value to be within a specified range.
        /// </summary>
        /// <param name="value">The value to clamp.</param>
        /// <param name="min">The minimum boundary. If <paramref name="value" /> is less than this, <paramref name="min" /> is returned.</param>
        /// <param name="max">The maximum boundary. If <paramref name="value" /> is greater than this, <paramref name="max" /> is returned.</param>
        /// <returns>The clamped value within the inclusive range [<paramref name="min" />, <paramref name="max" />].</returns>
        public static float Clamp(float value, float min, float max)
        {
            if (value < min)
            {
                return min;
            }

            if (value > max)
            {
                return max;
            }

            return value;
        }

        /// <summary>
        ///     Computes the tangent of a single-precision floating-point angle.
        /// </summary>
        /// <param name="pi">The angle in radians.</param>
        /// <returns>
        ///     The tangent of <paramref name="pi" />. Returns <see cref="float.NaN" /> if the input is
        ///     <see cref="float.NaN" /> or <see cref="float.PositiveInfinity" /> or <see cref="float.NegativeInfinity" />.
        ///     Returns <see cref="float.PositiveInfinity" /> if the angle is near ±π/2.
        /// </returns>
        public static float Tan(float pi)
        {
            if (float.IsNaN(pi) || float.IsInfinity(pi))
            {
                return float.NaN;
            }

            pi %= Pi;

            if (System.Math.Abs(pi - Pi / 2) < 0.01f || System.Math.Abs(pi - -Pi / 2) < 0.01f)
            {
                return float.PositiveInfinity; // or float.NaN, depending on your preference
            }

            return Sin(pi) / Cos(pi);
        }

        /// <summary>
        ///     Rounds a single-precision floating-point value to the nearest integer.
        /// </summary>
        /// <param name="fromR">The value to round.</param>
        /// <returns>The rounded integer.</returns>
        public static int Round(float fromR)
        {
            return (int)(fromR + 0.5f);
        }
        
        /// <summary>
        /// Exps the from r
        /// </summary>
        /// <param name="fromR">The from</param>
        /// <returns>The float</returns>
        public static float Exp(float fromR)
        {
            return (float)System.Math.Exp(fromR);
        }
    }
}