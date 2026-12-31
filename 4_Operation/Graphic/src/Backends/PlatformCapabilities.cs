using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

namespace Alis.Core.Graphic.Backends
{
    /// <summary>Graphics execution tier supported by the current host and backend.</summary>
    public enum GraphicsProfileTier
    {
        /// <summary>
        /// The headless graphics profile tier
        /// </summary>
        Headless,
        /// <summary>
        /// The software graphics profile tier
        /// </summary>
        Software2D,
        /// <summary>
        /// The accelerated graphics profile tier
        /// </summary>
        Accelerated2D
    }

    /// <summary>Explicit unsupported-capability diagnostic with the supported fallback.</summary>
    public sealed class CapabilityFailure
    {
        /// <summary>Initializes a capability failure.</summary>
        public CapabilityFailure(string featureId, string reason, string supportedFallback)
        {
            FeatureId = featureId ?? string.Empty;
            Reason = reason ?? string.Empty;
            SupportedFallback = supportedFallback ?? string.Empty;
        }

        /// <summary>Gets the requested feature identifier.</summary>
        public string FeatureId { get; }

        /// <summary>Gets the human-readable reason the feature is unavailable.</summary>
        public string Reason { get; }

        /// <summary>Gets the fallback that remains available on this host.</summary>
        public string SupportedFallback { get; }
    }

    /// <summary>
    ///     Immutable snapshot of host, graphics, storage, audio and input capabilities.
    ///     Unknown or unverified values are always false and are never assumed to be available.
    /// </summary>
    public sealed class PlatformCapabilities
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="PlatformCapabilities"/> class
        /// </summary>
        private PlatformCapabilities()
        {
        }

        /// <summary>Gets the runtime identifier used when detecting capabilities.</summary>
        public string Rid { get; private set; } = string.Empty;

        /// <summary>Gets the target framework moniker.</summary>
        public string TargetFramework { get; private set; } = string.Empty;

        /// <summary>Gets the runtime/framework description reported by the host.</summary>
        public string Runtime { get; private set; } = string.Empty;

        /// <summary>Gets the operating system description.</summary>
        public string OperatingSystem { get; private set; } = string.Empty;

        /// <summary>Gets the process architecture.</summary>
        public string Architecture { get; private set; } = string.Empty;

        /// <summary>Gets the pointer size in bytes.</summary>
        public int PointerSize { get; private set; }

        /// <summary>Gets the selected graphics backend identifier, or empty when headless.</summary>
        public string GraphicsBackend { get; private set; } = string.Empty;

        /// <summary>Gets whether a real window/display surface is available.</summary>
        public bool WindowAvailable { get; private set; }

        /// <summary>Gets whether software offscreen rendering is available.</summary>
        public bool OffscreenAvailable { get; private set; }

        /// <summary>Gets whether a GPU accelerated backend is available.</summary>
        public bool GpuAvailable { get; private set; }

        /// <summary>Gets the graphics API version string, when known.</summary>
        public string GraphicsApiVersion { get; private set; } = string.Empty;

        /// <summary>Gets the maximum supported texture size in pixels, or zero when unknown.</summary>
        public int MaxTextureSize { get; private set; }

        /// <summary>Gets whether offscreen render targets are available.</summary>
        public bool RenderTargets { get; private set; }

        /// <summary>Gets whether stencil buffers are available.</summary>
        public bool Stencil { get; private set; }

        /// <summary>Gets whether alpha blending is available.</summary>
        public bool BlendModes { get; private set; }

        /// <summary>Gets whether GPU timestamps are available.</summary>
        public bool GpuTimestamps { get; private set; }

        /// <summary>Gets whether compute capabilities are available.</summary>
        public bool Compute { get; private set; }

        /// <summary>Gets whether threads/tasks are supported by the host.</summary>
        public bool ThreadingAvailable { get; private set; }

        /// <summary>Gets whether asynchronous storage is available.</summary>
        public bool AsyncStorage { get; private set; }

        /// <summary>Gets whether persistent storage is available.</summary>
        public bool PersistentStorage { get; private set; }

        /// <summary>Gets whether a filesystem is available.</summary>
        public bool FileSystem { get; private set; }

        /// <summary>Gets whether audio output is available.</summary>
        public bool AudioOutput { get; private set; }

        /// <summary>Gets whether keyboard input is available.</summary>
        public bool Keyboard { get; private set; }

        /// <summary>Gets whether mouse/pointer input is available.</summary>
        public bool Mouse { get; private set; }

        /// <summary>Gets whether gamepad input is available.</summary>
        public bool Gamepad { get; private set; }

        /// <summary>Gets whether touch input is available.</summary>
        public bool Touch { get; private set; }

        /// <summary>Gets whether dynamic code generation is supported at runtime.</summary>
        public bool DynamicCode { get; private set; }

        /// <summary>Gets whether the process is running as ahead-of-time compiled code.</summary>
        public bool Aot { get; private set; }

        /// <summary>Gets whether trimming was verified for this build.</summary>
        public bool Trimmed { get; private set; }

        /// <summary>Gets the highest graphics tier justified by the verified capabilities.</summary>
        public GraphicsProfileTier GraphicsTier
        {
            get
            {
                if (GpuAvailable && WindowAvailable)
                {
                    return GraphicsProfileTier.Accelerated2D;
                }

                return OffscreenAvailable ? GraphicsProfileTier.Software2D : GraphicsProfileTier.Headless;
            }
        }

        /// <summary>Gets whether any 2D rendering tier (software or accelerated) is available.</summary>
        public bool CanRender2D => OffscreenAvailable || GpuAvailable;

        /// <summary>Creates a conservative headless, software-only capability snapshot for the current host.</summary>
        public static PlatformCapabilities DetectHeadless()
        {
            PlatformCapabilities capabilities = DetectPlatformBasics();
            capabilities.GraphicsBackend = "software";
            capabilities.OffscreenAvailable = true;
            capabilities.BlendModes = true;
            capabilities.MaxTextureSize = 2048;
            capabilities.FileSystem = !IsBrowser();
            capabilities.PersistentStorage = true;
            capabilities.AsyncStorage = true;
            capabilities.ThreadingAvailable = !IsBrowser();
            capabilities.AudioOutput = false;
            capabilities.Keyboard = false;
            capabilities.Mouse = false;
            return capabilities;
        }

        /// <summary>Creates a capability snapshot from explicitly verified host/backend facts.</summary>
        [SuppressMessage("SonarAnalyzer.CSharp", "S107", Justification = "The factory mirrors the complete verified host and backend fact set")]
        public static PlatformCapabilities Create(
            string rid,
            string targetFramework,
            string graphicsBackend,
            bool windowAvailable,
            bool offscreenAvailable,
            bool gpuAvailable,
            string graphicsApiVersion = "",
            int maxTextureSize = 0,
            bool renderTargets = false,
            bool stencil = false,
            bool blendModes = true,
            bool gpuTimestamps = false,
            bool compute = false,
            bool threadingAvailable = false,
            bool asyncStorage = false,
            bool persistentStorage = false,
            bool fileSystem = false,
            bool audioOutput = false,
            bool keyboard = false,
            bool mouse = false,
            bool gamepad = false,
            bool touch = false,
            bool dynamicCode = false,
            bool aot = false,
            bool trimmed = false)
        {
            PlatformCapabilities basics = DetectPlatformBasics();
            return new PlatformCapabilities
            {
                Rid = rid ?? basics.Rid,
                TargetFramework = targetFramework ?? basics.TargetFramework,
                Runtime = basics.Runtime,
                OperatingSystem = basics.OperatingSystem,
                Architecture = basics.Architecture,
                PointerSize = basics.PointerSize,
                GraphicsBackend = graphicsBackend ?? string.Empty,
                WindowAvailable = windowAvailable,
                OffscreenAvailable = offscreenAvailable,
                GpuAvailable = gpuAvailable,
                GraphicsApiVersion = graphicsApiVersion ?? string.Empty,
                MaxTextureSize = Math.Max(0, maxTextureSize),
                RenderTargets = renderTargets,
                Stencil = stencil,
                BlendModes = blendModes,
                GpuTimestamps = gpuTimestamps,
                Compute = compute,
                ThreadingAvailable = threadingAvailable,
                AsyncStorage = asyncStorage,
                PersistentStorage = persistentStorage,
                FileSystem = fileSystem,
                AudioOutput = audioOutput,
                Keyboard = keyboard,
                Mouse = mouse,
                Gamepad = gamepad,
                Touch = touch,
                DynamicCode = dynamicCode,
                Aot = aot,
                Trimmed = trimmed
            };
        }

        /// <summary>Checks a host capability id and returns an actionable failure with fallback when missing.</summary>
        public bool TryRequire(string featureId, out CapabilityFailure failure)
        {
            string id = featureId ?? string.Empty;
            if (IsAvailable(id))
            {
                failure = null;
                return true;
            }

            string reason;
            string fallback;
            switch (id)
            {
                case "graphics.window":
                    reason = "Window surface is not available on this host.";
                    fallback = OffscreenAvailable ? "software2d" : "headless";
                    break;
                case "graphics.accelerated":
                    reason = "GPU acceleration is not available or not verified for this backend.";
                    fallback = OffscreenAvailable ? "software2d" : "headless";
                    break;
                case "graphics.software":
                    reason = "Software framebuffer support is unavailable.";
                    fallback = "diagnostic-only";
                    break;
                case "render.targets":
                    reason = "Offscreen render targets are not supported by the active backend.";
                    fallback = "default-framebuffer";
                    break;
                case "stencil":
                    reason = "Stencil buffer is not supported.";
                    fallback = "no-stencil";
                    break;
                case "gpu.timestamps":
                    reason = "GPU timestamp queries are not supported.";
                    fallback = "cpu-profiler";
                    break;
                case "compute":
                    reason = "Compute capabilities are not supported.";
                    fallback = "cpu-simulation";
                    break;
                case "threading":
                    reason = "Threads are not supported on this host.";
                    fallback = "sequential";
                    break;
                case "storage.async":
                    reason = "Asynchronous storage is unavailable.";
                    fallback = PersistentStorage ? "sync-storage" : "memory-storage";
                    break;
                case "storage.persistent":
                    reason = "Persistent storage is unavailable or denied.";
                    fallback = "memory-storage";
                    break;
                case "filesystem":
                    reason = "Filesystem access is unavailable in this host.";
                    fallback = "embedded-resources";
                    break;
                case "audio.output":
                    reason = "Audio output device/gesture is unavailable.";
                    fallback = "null-audio";
                    break;
                case "input.keyboard":
                    reason = "Keyboard input is unavailable.";
                    fallback = "simulated-input";
                    break;
                case "input.mouse":
                    reason = "Pointer input is unavailable.";
                    fallback = "simulated-input";
                    break;
                case "input.gamepad":
                    reason = "Gamepad input is unavailable.";
                    fallback = "keyboard-or-simulated-input";
                    break;
                case "input.touch":
                    reason = "Touch input is unavailable.";
                    fallback = "pointer-input";
                    break;
                case "dynamic.code":
                    reason = "Dynamic code generation is unsupported (AOT/trimmed).";
                    fallback = "static-registration";
                    break;
                case "aot":
                    reason = "Process is not verified as ahead-of-time compiled.";
                    fallback = "jit";
                    break;
                case "trimmed":
                    reason = "Trimming compatibility has not been verified.";
                    fallback = "untrimmed";
                    break;
                default:
                    reason = "Capability is not reported as available: " + id;
                    fallback = OffscreenAvailable ? "software2d" : "headless";
                    break;
            }

            failure = new CapabilityFailure(id, reason, fallback);
            return false;
        }

        /// <summary>
        /// Ises the available using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The bool</returns>
        private bool IsAvailable(string id)
        {
            switch (id)
            {
                case "graphics.window": return WindowAvailable;
                case "graphics.accelerated": return GpuAvailable;
                case "graphics.software": return OffscreenAvailable;
                case "render.targets": return RenderTargets;
                case "stencil": return Stencil;
                case "gpu.timestamps": return GpuTimestamps;
                case "compute": return Compute;
                case "threading": return ThreadingAvailable;
                case "storage.async": return AsyncStorage;
                case "storage.persistent": return PersistentStorage;
                case "filesystem": return FileSystem;
                case "audio.output": return AudioOutput;
                case "input.keyboard": return Keyboard;
                case "input.mouse": return Mouse;
                case "input.gamepad": return Gamepad;
                case "input.touch": return Touch;
                case "dynamic.code": return DynamicCode;
                case "aot": return Aot;
                case "trimmed": return Trimmed;
                default: return false;
            }
        }

        /// <summary>
        /// Detects the platform basics
        /// </summary>
        /// <returns>The platform capabilities</returns>
        private static PlatformCapabilities DetectPlatformBasics()
        {
            bool browser = IsBrowser();
            bool dynamicCode = IsDynamicCodeSupported();
            return new PlatformCapabilities
            {
                Rid = GetRid(browser),
                TargetFramework = GetTargetFramework(),
                Runtime = RuntimeInformation.FrameworkDescription,
                OperatingSystem = RuntimeInformation.OSDescription,
                Architecture = RuntimeInformation.ProcessArchitecture.ToString(),
                PointerSize = IntPtr.Size,
                DynamicCode = dynamicCode,
                Aot = !dynamicCode,
                Trimmed = false
            };
        }

        /// <summary>
        /// Ises the browser
        /// </summary>
        /// <returns>The bool</returns>
        private static bool IsBrowser()
        {
#if NET5_0_OR_GREATER
            return System.OperatingSystem.IsBrowser();
#else
            return false;
#endif
        }

        /// <summary>
        /// Ises the dynamic code supported
        /// </summary>
        /// <returns>The bool</returns>
        private static bool IsDynamicCodeSupported()
        {
#if NET5_0_OR_GREATER
            return System.Runtime.CompilerServices.RuntimeFeature.IsDynamicCodeSupported;
#else
            return true;
#endif
        }

        /// <summary>
        /// Gets the rid using the specified browser
        /// </summary>
        /// <param name="browser">The browser</param>
        /// <returns>The string</returns>
        private static string GetRid(bool browser)
        {
            if (browser)
            {
                return "browser-wasm";
            }

            string architecture = RuntimeInformation.ProcessArchitecture.ToString().ToLowerInvariant();
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                return "win-" + architecture;
            }

            if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
            {
                return "osx-" + architecture;
            }

#if NET5_0_OR_GREATER
            if (System.OperatingSystem.IsAndroid())
            {
                return "android-" + architecture;
            }

            if (System.OperatingSystem.IsIOS())
            {
                return "ios-" + architecture;
            }
#endif
            return "linux-" + architecture;
        }

        /// <summary>
        /// Gets the target framework
        /// </summary>
        /// <returns>The string</returns>
        private static string GetTargetFramework()
        {
#if NET8_0
            return "net8.0";
#elif NET10_0
            return "net10.0";
#elif NETSTANDARD2_0
            return "netstandard2.0";
#elif NETSTANDARD2_1
            return "netstandard2.1";
#elif NETFRAMEWORK
            return "netframework";
#else
            return "unknown";
#endif
        }
    }
}
