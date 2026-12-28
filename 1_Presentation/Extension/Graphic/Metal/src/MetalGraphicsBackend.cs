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

        /// <summary>
        /// The metal graphics backend
        /// </summary>
        private static readonly MetalGraphicsBackend Instance = new MetalGraphicsBackend();

        /// <summary>Registers this backend module. Safe to call multiple times.</summary>
        public static MetalGraphicsBackend EnsureRegistered()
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
                    return "Metal is only available on macOS.";
                }

                bool frameworkFound = ProbeFramework();
                return frameworkFound
                    ? "Metal framework detected, but the Metal renderer is not included in this module yet."
                    : "Metal.framework was not found.";
            }
        }

        /// <inheritdoc />
        public int Priority => 50;

        /// <inheritdoc />
        public IGraphicsSession CreateSession()
        {
            throw new NotSupportedException(StatusMessage);
        }

        /// <summary>
        /// Probes the framework
        /// </summary>
        /// <returns>The bool</returns>
        private static bool ProbeFramework()
        {
            return NativeLibrary.TryLoad("/System/Library/Frameworks/Metal.framework/Metal", out IntPtr _);
        }
    }
}
