// --------------------------------------------------------------------------
//  File: CityMath.cs
//  Alis: METROPOLIS - CITY ARCHITECT - safe vector math and deterministic RNG
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.Sample.CityBuilder
{
    /// <summary>NaN-safe vector helpers shared by simulation and rendering.</summary>
    public static class Vec
    {
        /// <summary>
        /// Gets the value of the zero
        /// </summary>
        public static Vector2F Zero => new Vector2F(0f, 0f);
        /// <summary>
        /// Gets the value of the unit x
        /// </summary>
        public static Vector2F UnitX => new Vector2F(1f, 0f);
        /// <summary>
        /// Gets the value of the unit y
        /// </summary>
        public static Vector2F UnitY => new Vector2F(0f, 1f);
        /// <summary>
        /// Adds the a
        /// </summary>
        /// <param name="a">The </param>
        /// <param name="b">The </param>
        /// <returns>The vector</returns>
        public static Vector2F Add(Vector2F a, Vector2F b) => new Vector2F(a.X + b.X, a.Y + b.Y);
        /// <summary>
        /// Subs the a
        /// </summary>
        /// <param name="a">The </param>
        /// <param name="b">The </param>
        /// <returns>The vector</returns>
        public static Vector2F Sub(Vector2F a, Vector2F b) => new Vector2F(a.X - b.X, a.Y - b.Y);
        /// <summary>
        /// Muls the a
        /// </summary>
        /// <param name="a">The </param>
        /// <param name="s">The </param>
        /// <returns>The vector</returns>
        public static Vector2F Mul(Vector2F a, float s) => new Vector2F(a.X * s, a.Y * s);
        /// <summary>
        /// Divs the a
        /// </summary>
        /// <param name="a">The </param>
        /// <param name="s">The </param>
        /// <returns>The vector</returns>
        public static Vector2F Div(Vector2F a, float s) => Math.Abs(s) < 1e-8f ? Zero : new Vector2F(a.X / s, a.Y / s);
        /// <summary>
        /// Dots the a
        /// </summary>
        /// <param name="a">The </param>
        /// <param name="b">The </param>
        /// <returns>The float</returns>
        public static float Dot(Vector2F a, Vector2F b) => a.X * b.X + a.Y * b.Y;
        /// <summary>
        /// Lengths the squared using the specified a
        /// </summary>
        /// <param name="a">The </param>
        /// <returns>The float</returns>
        public static float LengthSquared(Vector2F a) => a.X * a.X + a.Y * a.Y;
        /// <summary>
        /// Lengths the a
        /// </summary>
        /// <param name="a">The </param>
        /// <returns>The float</returns>
        public static float Length(Vector2F a) => (float) Math.Sqrt(a.X * a.X + a.Y * a.Y);
        /// <summary>
        /// Distances the a
        /// </summary>
        /// <param name="a">The </param>
        /// <param name="b">The </param>
        /// <returns>The float</returns>
        public static float Distance(Vector2F a, Vector2F b) => Length(Sub(a, b));

        /// <summary>
        /// Normalizes the a
        /// </summary>
        /// <param name="a">The </param>
        /// <returns>The vector</returns>
        public static Vector2F Normalize(Vector2F a)
        {
            float len = Length(a);
            return len > 1e-7f ? new Vector2F(a.X / len, a.Y / len) : Zero;
        }

        /// <summary>
        /// Lerps the a
        /// </summary>
        /// <param name="a">The </param>
        /// <param name="b">The </param>
        /// <param name="t">The </param>
        /// <returns>The vector</returns>
        public static Vector2F Lerp(Vector2F a, Vector2F b, float t)
        {
            t = CityConfig.Clamp(t, 0f, 1f);
            return new Vector2F(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t);
        }

        /// <summary>
        /// Clamps the length using the specified v
        /// </summary>
        /// <param name="v">The </param>
        /// <param name="maxLength">The max length</param>
        /// <returns>The vector</returns>
        public static Vector2F ClampLength(Vector2F v, float maxLength)
        {
            float lenSq = LengthSquared(v);
            if (lenSq <= maxLength * maxLength || lenSq <= 1e-9f)
            {
                return v;
            }

            float scale = maxLength / (float) Math.Sqrt(lenSq);
            return new Vector2F(v.X * scale, v.Y * scale);
        }

        /// <summary>
        /// Ises the finite using the specified v
        /// </summary>
        /// <param name="v">The </param>
        /// <returns>The bool</returns>
        public static bool IsFinite(Vector2F v)
        {
            return !float.IsNaN(v.X) && !float.IsInfinity(v.X) && !float.IsNaN(v.Y) && !float.IsInfinity(v.Y);
        }
    }

    /// <summary>Deterministic 32-bit xorshift RNG used by terrain, traffic and events.</summary>
    public sealed class CityRandom
    {
        /// <summary>
        /// The state
        /// </summary>
        private uint _state;

        /// <summary>Initializes the RNG with a seed.</summary>
        public CityRandom(int seed)
        {
            _state = (uint) seed;
            if (_state == 0)
            {
                _state = 0x6D2B79F5u;
            }
        }

        /// <summary>Gets or sets current RNG state.</summary>
        public uint State
        {
            get => _state;
            set => _state = value == 0 ? 0x6D2B79F5u : value;
        }

        /// <summary>Returns next unsigned integer.</summary>
        public uint NextUInt()
        {
            uint x = _state;
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            _state = x == 0 ? 0x6D2B79F5u : x;
            return _state;
        }

        /// <summary>Returns next float in [0, 1).</summary>
        public float NextFloat()
        {
            return (NextUInt() & 0x00FFFFFFu) / 16777216f;
        }

        /// <summary>Returns integer in [min, maxExclusive).</summary>
        public int Range(int min, int maxExclusive)
        {
            if (maxExclusive <= min)
            {
                return min;
            }

            return min + (int) (NextUInt() % (uint) (maxExclusive - min));
        }

        /// <summary>Returns float in [min, max).</summary>
        public float Range(float min, float max)
        {
            return min + NextFloat() * (max - min);
        }

        /// <summary>Returns whether a probability roll succeeds.</summary>
        public bool Chance(float probability)
        {
            return NextFloat() < probability;
        }
    }
}
