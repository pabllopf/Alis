using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Alis.Core.Graphic.Backends;

namespace Alis.Extension.Graphic.Metal
{
    /// <summary>
    ///     Optional Metal backend module for Apple platforms. Registers the Metal API descriptor
    ///     and probes the framework without introducing native compile-time dependencies.
    /// </summary>
    public sealed class MetalGraphicsBackend : IGraphicsBackend
    {
        /// <summary>Stable backend identifier.</summary>
        public const string BackendId = "metal";

        private static readonly MetalGraphicsBackend Instance = new MetalGraphicsBackend();

        /// <summary>Registers this backend module. Safe to call multiple times.</summary>
        public static MetalGraphicsBackend EnsureRegistered()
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
        public string DisplayName => "Metal";

        /// <inheritdoc />
        public GraphicsBackendKind Kind => GraphicsBackendKind.Metal;

        /// <inheritdoc />
        public string Description => "Optional Metal backend module (Apple framework probe).";

        /// <inheritdoc />
        public bool IsAvailable => false;

        /// <inheritdoc />
        public string StatusMessage
        {
            get
            {
                if (!OperatingSystem.IsMacOS())
                {
                    return "Metal solo está disponible en macOS.";
                }

                bool frameworkFound = ProbeFramework();
                return frameworkFound
                    ? "Metal framework detectado, pero el renderer Metal aún no está incluido en este módulo."
                    : "No se encontró Metal.framework.";
            }
        }

        /// <inheritdoc />
        public int Priority => 50;

        /// <inheritdoc />
        public IGraphicsSession CreateSession()
        {
            throw new NotSupportedException(StatusMessage);
        }

        private static bool ProbeFramework()
        {
            return NativeLibrary.TryLoad("/System/Library/Frameworks/Metal.framework/Metal", out IntPtr _);
        }
    }
}
