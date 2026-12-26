using System;

namespace Alis.Core.Engine2D
{
    // Compatibility helpers keep the generic 2D module source-compatible with the legacy TFM matrix
    // (netstandard2.0/netcoreapp2.x/.NET Framework) where MathF/global::System.Math.Clamp/HashCode/OperatingSystem helpers
    // are missing, while forwarding to the native implementations on modern TFMs.
    internal static class Engine2DPlatform
    {
        public static bool IsBrowser()
        {
#if NET5_0_OR_GREATER
            return OperatingSystem.IsBrowser();
#else
            return false;
#endif
        }
    }

    internal static class EngineMathF
    {
        public const float PI = 3.14159265358979323846f;

        public static float Abs(float value) => (float)global::System.Math.Abs(value);
        public static float Min(float a, float b) => a < b ? a : b;
        public static float Max(float a, float b) => a > b ? a : b;
        public static float Sqrt(float value) => (float)global::System.Math.Sqrt(value);
        public static float Floor(float value) => (float)global::System.Math.Floor(value);
        public static float Ceiling(float value) => (float)global::System.Math.Ceiling(value);
        public static float Round(float value) => (float)global::System.Math.Round(value);
        public static float Sin(float value) => (float)global::System.Math.Sin(value);
        public static float Cos(float value) => (float)global::System.Math.Cos(value);
        public static float Atan2(float y, float x) => (float)global::System.Math.Atan2(y, x);
        public static float Acos(float value) => (float)global::System.Math.Acos(value);
        public static float Exp(float value) => (float)global::System.Math.Exp(value);
        public static float Sign(float value) => value < 0f ? -1f : value > 0f ? 1f : 0f;
    }

    internal static class EngineMath
    {
        public const double PI = global::System.Math.PI;

        public static int Max(int a, int b) => a > b ? a : b;
        public static float Max(float a, float b) => a > b ? a : b;
        public static double Max(double a, double b) => a > b ? a : b;
        public static int Min(int a, int b) => a < b ? a : b;
        public static float Min(float a, float b) => a < b ? a : b;
        public static double Min(double a, double b) => a < b ? a : b;
        public static int Abs(int value) => global::System.Math.Abs(value);
        public static float Abs(float value) => (float)global::System.Math.Abs(value);
        public static double Abs(double value) => global::System.Math.Abs(value);
        public static int Clamp(int value, int min, int max) => value < min ? min : value > max ? max : value;
        public static float Clamp(float value, float min, float max) => value < min ? min : value > max ? max : value;
        public static double Clamp(double value, double min, double max) => value < min ? min : value > max ? max : value;
        public static float Round(float value) => (float)global::System.Math.Round(value);
        public static double Round(double value) => global::System.Math.Round(value);
        public static float Ceiling(float value) => (float)global::System.Math.Ceiling(value);
        public static double Ceiling(double value) => global::System.Math.Ceiling(value);
    }

    internal static class HashCode
    {
        public static int Combine<T1>(T1 a) => a == null ? 0 : a.GetHashCode();

        public static int Combine<T1, T2>(T1 a, T2 b) => unchecked(Combine(a) * 397 ^ (b == null ? 0 : b.GetHashCode()));

        public static int Combine<T1, T2, T3>(T1 a, T2 b, T3 c) =>
            unchecked(Combine(a, b) * 397 ^ (c == null ? 0 : c.GetHashCode()));

        public static int Combine<T1, T2, T3, T4>(T1 a, T2 b, T3 c, T4 d) =>
            unchecked(Combine(a, b, c) * 397 ^ (d == null ? 0 : d.GetHashCode()));
    }
}
