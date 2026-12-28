// --------------------------------------------------------------------------
//  File:PhysicsMath.cs
//  Alis: ROPEBOUND - Physics Adventure - safe 2D vector and math helpers
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.Sample.RopePhysics
{
    /// <summary>Small, NaN-safe vector operations used by the sample-local physics engine.</summary>
    public static class Vec
    {
        /// <summary>Gets zero vector.</summary>
        public static Vector2F Zero => new Vector2F(0f, 0f);

        /// <summary>Gets unit vector on X.</summary>
        public static Vector2F UnitX => new Vector2F(1f, 0f);

        /// <summary>Gets unit vector on Y.</summary>
        public static Vector2F UnitY => new Vector2F(0f, 1f);

        /// <summary>Adds two vectors.</summary>
        public static Vector2F Add(Vector2F a, Vector2F b) => new Vector2F(a.X + b.X, a.Y + b.Y);

        /// <summary>Subtracts two vectors.</summary>
        public static Vector2F Sub(Vector2F a, Vector2F b) => new Vector2F(a.X - b.X, a.Y - b.Y);

        /// <summary>Scales a vector.</summary>
        public static Vector2F Mul(Vector2F a, float s) => new Vector2F(a.X * s, a.Y * s);

        /// <summary>Divides a vector by scalar safely.</summary>
        public static Vector2F Div(Vector2F a, float s) => Math.Abs(s) < 1e-8f ? Zero : new Vector2F(a.X / s, a.Y / s);

        /// <summary>Dot product.</summary>
        public static float Dot(Vector2F a, Vector2F b) => a.X * b.X + a.Y * b.Y;

        /// <summary>2D cross product magnitude.</summary>
        public static float Cross(Vector2F a, Vector2F b) => a.X * b.Y - a.Y * b.X;

        /// <summary>Length squared.</summary>
        public static float LengthSquared(Vector2F a) => a.X * a.X + a.Y * a.Y;

        /// <summary>Length.</summary>
        public static float Length(Vector2F a) => (float) Math.Sqrt(a.X * a.X + a.Y * a.Y);

        /// <summary>Distance.</summary>
        public static float Distance(Vector2F a, Vector2F b) => Length(Sub(a, b));

        /// <summary>Distance squared.</summary>
        public static float DistanceSquared(Vector2F a, Vector2F b) => LengthSquared(Sub(a, b));

        /// <summary>Safe normalization; returns zero vector for zero input.</summary>
        public static Vector2F Normalize(Vector2F a)
        {
            float len = Length(a);
            return len > 1e-7f ? new Vector2F(a.X / len, a.Y / len) : Zero;
        }

        /// <summary>Rotates a vector by radians (clockwise in y-down coordinates).</summary>
        public static Vector2F Rotate(Vector2F v, float radians)
        {
            float c = (float) Math.Cos(radians);
            float s = (float) Math.Sin(radians);
            return new Vector2F(v.X * c - v.Y * s, v.X * s + v.Y * c);
        }

        /// <summary>Perpendicular vector rotated +90 degrees.</summary>
        public static Vector2F Perp(Vector2F v) => new Vector2F(-v.Y, v.X);

        /// <summary>Creates a vector from angle and length.</summary>
        public static Vector2F FromAngle(float radians, float length = 1f)
        {
            return new Vector2F((float) Math.Cos(radians) * length, (float) Math.Sin(radians) * length);
        }

        /// <summary>Linear interpolation.</summary>
        public static Vector2F Lerp(Vector2F a, Vector2F b, float t)
        {
            return new Vector2F(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t);
        }

        /// <summary>Clamps vector magnitude to maxLength.</summary>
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

        /// <summary>Clamps a scalar.</summary>
        public static float Clamp(float v, float min, float max)
        {
            if (float.IsNaN(v))
            {
                return min;
            }

            return v < min ? min : v > max ? max : v;
        }

        /// <summary>Clamps integer to range.</summary>
        public static int ClampInt(int v, int min, int max)
        {
            return v < min ? min : v > max ? max : v;
        }

        /// <summary>Returns whether both components are finite.</summary>
        public static bool IsFinite(Vector2F v)
        {
            return !float.IsNaN(v.X) && !float.IsInfinity(v.X) && !float.IsNaN(v.Y) && !float.IsInfinity(v.Y);
        }

        /// <summary>Safe finite vector or fallback.</summary>
        public static Vector2F Safe(Vector2F v, Vector2F fallback)
        {
            return IsFinite(v) ? v : fallback;
        }

        /// <summary>Computes deterministic hash-like fractional noise [0, 1) for visuals.</summary>
        public static float Hash01(int value, int salt = 0)
        {
            uint x = (uint) (value * 374761393 + salt * 668265263);
            x = (x ^ (x >> 13)) * 1274126177u;
            x ^= x >> 16;
            return (x & 0xffffff) / 16777216f;
        }
    }
}
