using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Alis.Core.Graphic.Backends;

namespace Alis.Extension.Graphic.Vulkan
{
    /// <summary>
    ///     Optional Vulkan backend module. It registers the API descriptor and probes the native
    ///     Vulkan loader so hosts can report availability without taking a hard dependency on Vulkan.
    /// </summary>
    public sealed class VulkanGraphicsBackend : IGraphicsBackend
    {
        /// <summary>Stable backend identifier.</summary>
        public const string BackendId = "vulkan";

        /// <summary>
        /// The vulkan graphics backend
        /// </summary>
        private static readonly VulkanGraphicsBackend Instance = new VulkanGraphicsBackend();

        /// <summary>Registers this backend module. Safe to call multiple times.</summary>
        public static VulkanGraphicsBackend EnsureRegistered()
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
        public string DisplayName => "Vulkan";

        /// <inheritdoc />
        public GraphicsBackendKind Kind => GraphicsBackendKind.Vulkan;

        /// <inheritdoc />
        public string Description => "Optional Vulkan backend module (native loader probe).";

        /// <inheritdoc />
        public bool IsAvailable => false;

        /// <inheritdoc />
        public string StatusMessage
        {
            get
            {
                if (OperatingSystem.IsBrowser())
                {
                    return "Vulkan is not available in the browser (WebGL2/WebGPU).";
                }

                bool loaderFound = ProbeLoader();
                return loaderFound
                    ? "Vulkan loader detected, but the Vulkan renderer is not included in this module yet."
                    : "The Vulkan loader (vulkan-1 / libvulkan) was not found.";
            }
        }

        /// <inheritdoc />
        public int Priority => 40;

        /// <inheritdoc />
        public IGraphicsSession CreateSession()
        {
            throw new NotSupportedException(StatusMessage);
        }

        /// <summary>
        /// Probes the loader
        /// </summary>
        /// <returns>The bool</returns>
        private static bool ProbeLoader()
        {
            string[] candidates =
            {
                "vulkan-1.dll",
                "vulkan-1",
                "libvulkan.so.1",
                "libvulkan.so",
                "libvulkan.1.dylib",
                "libvulkan.dylib",
                "libMoltenVK.dylib"
            };
            for (int i = 0; i < candidates.Length; i++)
            {
                if (NativeLibrary.TryLoad(candidates[i], out IntPtr _))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
