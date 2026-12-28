using System;
using Alis.Core.Graphic.Platforms.Web;

namespace Alis.App.Engine.Engine2D
{
    // Compatibility helpers keep the generic 2D module source-compatible with the legacy TFM matrix
    // (netstandard2.0/netcoreapp2.x/.NET Framework) where MathF/global::System.Math.Clamp/HashCode/OperatingSystem helpers
    // are missing, while forwarding to the native implementations on modern TFMs.
    /// <summary>
    /// The engine platform class
    /// </summary>
    internal static class Engine2DPlatform
    {
        /// <summary>
        /// The browser override
        /// </summary>
        private static Func<bool> _browserOverride;
        /// <summary>
        /// The local app data override
        /// </summary>
        private static Func<string> _localAppDataOverride;
        /// <summary>
        /// The storage get
        /// </summary>
        private static Func<string, string> _storageGet = EmscriptenWeb.StorageGet;
        /// <summary>
        /// The storage set
        /// </summary>
        private static Func<string, string, bool> _storageSet = EmscriptenWeb.StorageSet;
        /// <summary>
        /// The storage remove
        /// </summary>
        private static Action<string> _storageRemove = EmscriptenWeb.StorageRemove;
        /// <summary>
        /// The storage keys
        /// </summary>
        private static Func<string, string[]> _storageKeys = EmscriptenWeb.StorageKeys;

        /// <summary>
        /// Ises the browser
        /// </summary>
        /// <returns>The bool</returns>
        public static bool IsBrowser()
        {
            if (_browserOverride != null)
            {
                return _browserOverride();
            }

#if NET5_0_OR_GREATER
            return OperatingSystem.IsBrowser();
#else
            return false;
#endif
        }

        /// <summary>
        /// Storages the get using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        /// <returns>The string</returns>
        public static string StorageGet(string key) => _storageGet(key);

        /// <summary>
        /// Storages the set using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        /// <param name="value">The value</param>
        /// <returns>The bool</returns>
        public static bool StorageSet(string key, string value) => _storageSet(key, value);

        /// <summary>
        /// Storages the remove using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        public static void StorageRemove(string key) => _storageRemove(key);

        /// <summary>
        /// Storages the keys using the specified prefix
        /// </summary>
        /// <param name="prefix">The prefix</param>
        /// <returns>The string array</returns>
        public static string[] StorageKeys(string prefix) => _storageKeys(prefix);

        /// <summary>
        /// Gets the local application data
        /// </summary>
        /// <returns>The string</returns>
        public static string GetLocalApplicationData() =>
            (_localAppDataOverride ?? (() => Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)))();

        /// <summary>Overrides browser detection and storage for cross-platform unit tests.</summary>
        internal static void SetBrowserOverride(
            Func<bool> isBrowser,
            Func<string, string> storageGet = null,
            Func<string, string, bool> storageSet = null,
            Action<string> storageRemove = null,
            Func<string, string[]> storageKeys = null,
            Func<string> localAppData = null)
        {
            _browserOverride = isBrowser;
            _localAppDataOverride = localAppData;
            _storageGet = storageGet;
            _storageSet = storageSet;
            _storageRemove = storageRemove;
            _storageKeys = storageKeys;
        }

        /// <summary>Restores real platform detection and browser storage bridges.</summary>
        internal static void ResetOverrides()
        {
            _browserOverride = null;
            _localAppDataOverride = null;
            _storageGet = EmscriptenWeb.StorageGet;
            _storageSet = EmscriptenWeb.StorageSet;
            _storageRemove = EmscriptenWeb.StorageRemove;
            _storageKeys = EmscriptenWeb.StorageKeys;
        }
    }

    /// <summary>
    /// The engine math class
    /// </summary>
    internal static class EngineMathF
    {
        /// <summary>
        /// The pi
        /// </summary>
        public const float PI = 3.14159265358979323846f;

        /// <summary>
        /// Abses the value
        /// </summary>
        /// <param name="value">The value</param>
        /// <returns>The float</returns>
        public static float Abs(float value) => (float)global::System.Math.Abs(value);
        /// <summary>
        /// Mins the a
        /// </summary>
        /// <param name="a">The </param>
        /// <param name="b">The </param>
        /// <returns>The float</returns>
        public static float Min(float a, float b) => a < b ? a : b;
        /// <summary>
        /// Maxes the a
        /// </summary>
        /// <param name="a">The </param>
        /// <param name="b">The </param>
        /// <returns>The float</returns>
        public static float Max(float a, float b) => a > b ? a : b;
        /// <summary>
        /// Sqrts the value
        /// </summary>
        /// <param name="value">The value</param>
        /// <returns>The float</returns>
        public static float Sqrt(float value) => (float)global::System.Math.Sqrt(value);
        /// <summary>
        /// Floors the value
        /// </summary>
        /// <param name="value">The value</param>
        /// <returns>The float</returns>
        public static float Floor(float value) => (float)global::System.Math.Floor(value);
        /// <summary>
        /// Ceilings the value
        /// </summary>
        /// <param name="value">The value</param>
        /// <returns>The float</returns>
        public static float Ceiling(float value) => (float)global::System.Math.Ceiling(value);
        /// <summary>
        /// Rounds the value
        /// </summary>
        /// <param name="value">The value</param>
        /// <returns>The float</returns>
        public static float Round(float value) => (float)global::System.Math.Round(value);
        /// <summary>
        /// Sins the value
        /// </summary>
        /// <param name="value">The value</param>
        /// <returns>The float</returns>
        public static float Sin(float value) => (float)global::System.Math.Sin(value);
        /// <summary>
        /// Coses the value
        /// </summary>
        /// <param name="value">The value</param>
        /// <returns>The float</returns>
        public static float Cos(float value) => (float)global::System.Math.Cos(value);
        /// <summary>
        /// Atans the 2 using the specified y
        /// </summary>
        /// <param name="y">The </param>
        /// <param name="x">The </param>
        /// <returns>The float</returns>
        public static float Atan2(float y, float x) => (float)global::System.Math.Atan2(y, x);
        /// <summary>
        /// Acoses the value
        /// </summary>
        /// <param name="value">The value</param>
        /// <returns>The float</returns>
        public static float Acos(float value) => (float)global::System.Math.Acos(value);
        /// <summary>
        /// Exps the value
        /// </summary>
        /// <param name="value">The value</param>
        /// <returns>The float</returns>
        public static float Exp(float value) => (float)global::System.Math.Exp(value);
        /// <summary>
        /// Signs the value
        /// </summary>
        /// <param name="value">The value</param>
        /// <returns>The float</returns>
        public static float Sign(float value) => value < 0f ? -1f : value > 0f ? 1f : 0f;
    }

    /// <summary>
    /// The engine math class
    /// </summary>
    internal static class EngineMath
    {
        /// <summary>
        /// The pi
        /// </summary>
        public const double PI = global::System.Math.PI;

        /// <summary>
        /// Maxes the a
        /// </summary>
        /// <param name="a">The </param>
        /// <param name="b">The </param>
        /// <returns>The int</returns>
        public static int Max(int a, int b) => a > b ? a : b;
        /// <summary>
        /// Maxes the a
        /// </summary>
        /// <param name="a">The </param>
        /// <param name="b">The </param>
        /// <returns>The float</returns>
        public static float Max(float a, float b) => a > b ? a : b;
        /// <summary>
        /// Maxes the a
        /// </summary>
        /// <param name="a">The </param>
        /// <param name="b">The </param>
        /// <returns>The double</returns>
        public static double Max(double a, double b) => a > b ? a : b;
        /// <summary>
        /// Mins the a
        /// </summary>
        /// <param name="a">The </param>
        /// <param name="b">The </param>
        /// <returns>The int</returns>
        public static int Min(int a, int b) => a < b ? a : b;
        /// <summary>
        /// Mins the a
        /// </summary>
        /// <param name="a">The </param>
        /// <param name="b">The </param>
        /// <returns>The float</returns>
        public static float Min(float a, float b) => a < b ? a : b;
        /// <summary>
        /// Mins the a
        /// </summary>
        /// <param name="a">The </param>
        /// <param name="b">The </param>
        /// <returns>The double</returns>
        public static double Min(double a, double b) => a < b ? a : b;
        /// <summary>
        /// Abses the value
        /// </summary>
        /// <param name="value">The value</param>
        /// <returns>The int</returns>
        public static int Abs(int value) => global::System.Math.Abs(value);
        /// <summary>
        /// Abses the value
        /// </summary>
        /// <param name="value">The value</param>
        /// <returns>The float</returns>
        public static float Abs(float value) => (float)global::System.Math.Abs(value);
        /// <summary>
        /// Abses the value
        /// </summary>
        /// <param name="value">The value</param>
        /// <returns>The double</returns>
        public static double Abs(double value) => global::System.Math.Abs(value);
        /// <summary>
        /// Clamps the value
        /// </summary>
        /// <param name="value">The value</param>
        /// <param name="min">The min</param>
        /// <param name="max">The max</param>
        /// <returns>The int</returns>
        public static int Clamp(int value, int min, int max) => value < min ? min : value > max ? max : value;
        /// <summary>
        /// Clamps the value
        /// </summary>
        /// <param name="value">The value</param>
        /// <param name="min">The min</param>
        /// <param name="max">The max</param>
        /// <returns>The float</returns>
        public static float Clamp(float value, float min, float max) => value < min ? min : value > max ? max : value;
        /// <summary>
        /// Clamps the value
        /// </summary>
        /// <param name="value">The value</param>
        /// <param name="min">The min</param>
        /// <param name="max">The max</param>
        /// <returns>The double</returns>
        public static double Clamp(double value, double min, double max) => value < min ? min : value > max ? max : value;
        /// <summary>
        /// Rounds the value
        /// </summary>
        /// <param name="value">The value</param>
        /// <returns>The float</returns>
        public static float Round(float value) => (float)global::System.Math.Round(value);
        /// <summary>
        /// Rounds the value
        /// </summary>
        /// <param name="value">The value</param>
        /// <returns>The double</returns>
        public static double Round(double value) => global::System.Math.Round(value);
        /// <summary>
        /// Ceilings the value
        /// </summary>
        /// <param name="value">The value</param>
        /// <returns>The float</returns>
        public static float Ceiling(float value) => (float)global::System.Math.Ceiling(value);
        /// <summary>
        /// Ceilings the value
        /// </summary>
        /// <param name="value">The value</param>
        /// <returns>The double</returns>
        public static double Ceiling(double value) => global::System.Math.Ceiling(value);
    }

    /// <summary>
    /// The hash code class
    /// </summary>
    internal static class HashCode
    {
        /// <summary>
        /// Combines the a
        /// </summary>
        /// <typeparam name="T1">The </typeparam>
        /// <param name="a">The </param>
        /// <returns>The int</returns>
        public static int Combine<T1>(T1 a) => a == null ? 0 : a.GetHashCode();

        /// <summary>
        /// Combines the a
        /// </summary>
        /// <typeparam name="T1">The </typeparam>
        /// <typeparam name="T2">The </typeparam>
        /// <param name="a">The </param>
        /// <param name="b">The </param>
        /// <returns>The int</returns>
        public static int Combine<T1, T2>(T1 a, T2 b) => unchecked(Combine(a) * 397 ^ (b == null ? 0 : b.GetHashCode()));

        /// <summary>
        /// Combines the a
        /// </summary>
        /// <typeparam name="T1">The </typeparam>
        /// <typeparam name="T2">The </typeparam>
        /// <typeparam name="T3">The </typeparam>
        /// <param name="a">The </param>
        /// <param name="b">The </param>
        /// <param name="c">The </param>
        /// <returns>The int</returns>
        public static int Combine<T1, T2, T3>(T1 a, T2 b, T3 c) =>
            unchecked(Combine(a, b) * 397 ^ (c == null ? 0 : c.GetHashCode()));

        /// <summary>
        /// Combines the a
        /// </summary>
        /// <typeparam name="T1">The </typeparam>
        /// <typeparam name="T2">The </typeparam>
        /// <typeparam name="T3">The </typeparam>
        /// <typeparam name="T4">The </typeparam>
        /// <param name="a">The </param>
        /// <param name="b">The </param>
        /// <param name="c">The </param>
        /// <param name="d">The </param>
        /// <returns>The int</returns>
        public static int Combine<T1, T2, T3, T4>(T1 a, T2 b, T3 c, T4 d) =>
            unchecked(Combine(a, b, c) * 397 ^ (d == null ? 0 : d.GetHashCode()));
    }
}
