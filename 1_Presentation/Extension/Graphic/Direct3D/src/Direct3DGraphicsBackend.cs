using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Alis.Core.Graphic.Backends;

namespace Alis.Extension.Graphic.Direct3D
{
    /// <summary>
    ///     Optional Direct3D backend module for Windows. Registers Direct3D 11/12 descriptors and
    ///     probes the system runtime libraries without affecting builds on other platforms.
    /// </summary>
    public sealed class Direct3DGraphicsBackend : IGraphicsBackend
    {
        /// <summary>Stable backend identifier.</summary>
        public const string BackendId = "direct3d11";

        /// <summary>
        /// The direct graphics backend
        /// </summary>
        private static readonly Direct3DGraphicsBackend Instance = new Direct3DGraphicsBackend();

        /// <summary>Registers this backend module. Safe to call multiple times.</summary>
        public static Direct3DGraphicsBackend EnsureRegistered()
        {
            GraphicsBackendRegistry.Register(Instance);
            return Instance;
        }

#pragma warning disable CA2255 // Graphics backend modules intentionally auto-register when their assembly is loaded.
        /// <summary>
        /// Autoes the register
        /// </summary>
        [ModuleInitializer]
        internal static void AutoRegister()
        {
            EnsureRegistered();
        }
#pragma warning restore CA2255

        /// <inheritdoc />
        public string Id => BackendId;

        /// <inheritdoc />
        public string DisplayName => "Direct3D 11";

        /// <inheritdoc />
        public GraphicsBackendKind Kind => GraphicsBackendKind.Direct3D11;

        /// <inheritdoc />
        public string Description => "Optional Direct3D 11 backend module (Windows native runtime probe).";

        /// <inheritdoc />
        public bool IsAvailable => false;

        /// <inheritdoc />
        public string StatusMessage
        {
            get
            {
                if (!OperatingSystem.IsWindows())
                {
                    return "Direct3D is only available on Windows.";
                }

                bool runtimeFound = ProbeRuntime();
                return runtimeFound
                    ? "Direct3D runtime detected, but the Direct3D renderer is not included in this module yet."
                    : "d3d11.dll / d3d12.dll was not found.";
            }
        }

        /// <inheritdoc />
        public int Priority => 30;

        /// <inheritdoc />
        public IGraphicsSession CreateSession()
        {
            throw new NotSupportedException(StatusMessage);
        }

        /// <summary>
        /// Probes the runtime
        /// </summary>
        /// <returns>The bool</returns>
        private static bool ProbeRuntime()
        {
            return NativeLibrary.TryLoad("d3d11.dll", out IntPtr _) ||
                   NativeLibrary.TryLoad("d3d12.dll", out IntPtr _);
        }
    }
}
