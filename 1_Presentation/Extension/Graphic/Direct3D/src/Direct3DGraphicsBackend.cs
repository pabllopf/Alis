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

        private static readonly Direct3DGraphicsBackend Instance = new Direct3DGraphicsBackend();

        /// <summary>Registers this backend module. Safe to call multiple times.</summary>
        public static Direct3DGraphicsBackend EnsureRegistered()
        {
            GraphicsBackendRegistry.Register(Instance);
            return Instance;
        }

        [ModuleInitializer]
        internal static void AutoRegister()
        {
            EnsureRegistered();
        }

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
                    return "Direct3D solo está disponible en Windows.";
                }

                bool runtimeFound = ProbeRuntime();
                return runtimeFound
                    ? "Runtime Direct3D detectado, pero el renderer Direct3D aún no está incluido en este módulo."
                    : "No se encontró d3d11.dll / d3d12.dll.";
            }
        }

        /// <inheritdoc />
        public int Priority => 30;

        /// <inheritdoc />
        public IGraphicsSession CreateSession()
        {
            throw new NotSupportedException(StatusMessage);
        }

        private static bool ProbeRuntime()
        {
            return NativeLibrary.TryLoad("d3d11.dll", out IntPtr _) ||
                   NativeLibrary.TryLoad("d3d12.dll", out IntPtr _);
        }
    }
}
