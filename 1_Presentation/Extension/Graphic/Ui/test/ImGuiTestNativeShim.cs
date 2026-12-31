using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;

namespace Alis.Extension.Graphic.Ui.Test
{
    /// <summary>
    ///     Temporarily redirects cimgui P/Invoke calls for the current async flow to the
    ///     test-only native shim so managed wrapper paths can execute without relying on
    ///     native ABI compatibility.
    /// </summary>
    internal static class ImGuiTestNativeShim
    {
        private const string CImguiLibrary = "cimgui";
        private static readonly AsyncLocal<IntPtr> RedirectedHandle = new AsyncLocal<IntPtr>();
        private static readonly object RegistrationGate = new object();
        private static bool _registered;

        /// <summary>
        ///     Redirects cimgui calls to the test-only shim until the returned scope is disposed.
        /// </summary>
        /// <returns>The redirection scope, or <c>null</c> when the shim is unavailable.</returns>
        public static IDisposable RedirectToShim()
        {
            string shimPath = GetShimPath();
            if (!File.Exists(shimPath))
            {
                return null;
            }

            EnsureRegistered();
            IntPtr handle = NativeLibrary.Load(shimPath);
            IntPtr previous = RedirectedHandle.Value;
            RedirectedHandle.Value = handle;
            return new Scope(previous);
        }

        private static void EnsureRegistered()
        {
            lock (RegistrationGate)
            {
                if (_registered)
                {
                    return;
                }

                NativeLibrary.SetDllImportResolver(typeof(ImGui).Assembly, Resolve);
                NativeLibrary.SetDllImportResolver(typeof(ImGuiTestNativeShim).Assembly, Resolve);
                _registered = true;
            }
        }

        private static IntPtr Resolve(string libraryName, Assembly assembly, DllImportSearchPath? searchPath)
        {
            if (string.Equals(libraryName, CImguiLibrary, StringComparison.Ordinal) &&
                RedirectedHandle.Value != IntPtr.Zero)
            {
                return RedirectedHandle.Value;
            }

            return IntPtr.Zero;
        }

        private static string GetShimPath()
        {
            string directory = Path.GetDirectoryName(typeof(ImGuiTestNativeShim).Assembly.Location) ??
                               string.Empty;
            if (OperatingSystem.IsMacOS())
            {
                return Path.Combine(directory, "libalis_imgui_p5_shim.dylib");
            }

            if (OperatingSystem.IsLinux())
            {
                return Path.Combine(directory, "libalis_imgui_p5_shim.so");
            }

            return Path.Combine(directory, "alis_imgui_p5_shim.dll");
        }

        private sealed class Scope : IDisposable
        {
            private readonly IntPtr _previous;
            private bool _disposed;

            public Scope(IntPtr previous)
            {
                _previous = previous;
            }

            public void Dispose()
            {
                if (_disposed)
                {
                    return;
                }

                RedirectedHandle.Value = _previous;
                _disposed = true;
            }
        }
    }
}
