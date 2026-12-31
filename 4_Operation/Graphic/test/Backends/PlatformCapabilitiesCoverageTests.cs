using System;
using Alis.Core.Graphic.Backends;
using Xunit;

namespace Alis.Core.Graphic.Test.Backends
{
    /// <summary>
    ///     Covers capability detection, every TryRequire feature and fallback branch, factory
    ///     defaults and failure metadata.
    /// </summary>
    public class PlatformCapabilitiesCoverageTests
    {
        /// <summary>
        ///     Verifies every known capability reports its actionable failure when unavailable.
        /// </summary>
        [Fact]
        public void TryRequire_AllFeaturesUnavailable_ReportReasonAndFallback()
        {
            PlatformCapabilities caps = PlatformCapabilities.Create("rid", "tfm", "backend",
                windowAvailable: false, offscreenAvailable: false, gpuAvailable: false);

            (string Id, string Fallback)[] cases =
            {
                ("graphics.window", "headless"),
                ("graphics.accelerated", "headless"),
                ("graphics.software", "diagnostic-only"),
                ("render.targets", "default-framebuffer"),
                ("stencil", "no-stencil"),
                ("gpu.timestamps", "cpu-profiler"),
                ("compute", "cpu-simulation"),
                ("threading", "sequential"),
                ("storage.async", "memory-storage"),
                ("storage.persistent", "memory-storage"),
                ("filesystem", "embedded-resources"),
                ("audio.output", "null-audio"),
                ("input.keyboard", "simulated-input"),
                ("input.mouse", "simulated-input"),
                ("input.gamepad", "keyboard-or-simulated-input"),
                ("input.touch", "pointer-input"),
                ("dynamic.code", "static-registration"),
                ("aot", "jit"),
                ("trimmed", "untrimmed"),
                ("unknown.feature", "headless")
            };

            foreach ((string id, string fallback) in cases)
            {
                Assert.False(caps.TryRequire(id, out CapabilityFailure failure));
                Assert.NotNull(failure);
                Assert.Equal(id, failure.FeatureId);
                Assert.Equal(fallback, failure.SupportedFallback);
                Assert.False(string.IsNullOrWhiteSpace(failure.Reason));
            }

            Assert.False(caps.TryRequire(null, out CapabilityFailure nullFailure));
            Assert.Equal(string.Empty, nullFailure.FeatureId);
            Assert.Equal("headless", nullFailure.SupportedFallback);
            Assert.Contains("Capability is not reported as available", nullFailure.Reason);
        }

        /// <summary>
        ///     Verifies fallback selection reflects offscreen availability and persistent storage.
        /// </summary>
        [Fact]
        public void TryRequire_WithOffscreenAndPersistentStorage_SelectsSoftwareAndSyncFallbacks()
        {
            PlatformCapabilities caps = PlatformCapabilities.Create("rid", "tfm", "software",
                windowAvailable: false, offscreenAvailable: true, gpuAvailable: false,
                persistentStorage: true);

            Assert.False(caps.TryRequire("graphics.window", out CapabilityFailure window));
            Assert.Equal("software2d", window.SupportedFallback);
            Assert.False(caps.TryRequire("graphics.accelerated", out CapabilityFailure accelerated));
            Assert.Equal("software2d", accelerated.SupportedFallback);
            Assert.False(caps.TryRequire("storage.async", out CapabilityFailure asyncStorage));
            Assert.Equal("sync-storage", asyncStorage.SupportedFallback);
            Assert.False(caps.TryRequire("unknown", out CapabilityFailure unknown));
            Assert.Equal("software2d", unknown.SupportedFallback);
            Assert.Equal(GraphicsProfileTier.Software2D, caps.GraphicsTier);
            Assert.True(caps.CanRender2D);
        }

        /// <summary>
        ///     Verifies every capability succeeds when all verified flags are enabled and metadata
        ///     defaults are normalized.
        /// </summary>
        [Fact]
        public void TryRequire_AllFeaturesAvailable_SucceedWithCompleteMetadata()
        {
            PlatformCapabilities caps = PlatformCapabilities.Create("custom-rid", "net8.0", "backend",
                windowAvailable: true, offscreenAvailable: true, gpuAvailable: true,
                graphicsApiVersion: "4.1", maxTextureSize: -5, renderTargets: true, stencil: true,
                blendModes: true, gpuTimestamps: true, compute: true, threadingAvailable: true,
                asyncStorage: true, persistentStorage: true, fileSystem: true, audioOutput: true,
                keyboard: true, mouse: true, gamepad: true, touch: true, dynamicCode: true, aot: true,
                trimmed: true);

            Assert.Equal("custom-rid", caps.Rid);
            Assert.Equal("net8.0", caps.TargetFramework);
            Assert.False(string.IsNullOrWhiteSpace(caps.Runtime));
            Assert.False(string.IsNullOrWhiteSpace(caps.OperatingSystem));
            Assert.False(string.IsNullOrWhiteSpace(caps.Architecture));
            Assert.Equal(IntPtr.Size, caps.PointerSize);
            Assert.Equal("backend", caps.GraphicsBackend);
            Assert.Equal("4.1", caps.GraphicsApiVersion);
            Assert.Equal(0, caps.MaxTextureSize);
            Assert.Equal(GraphicsProfileTier.Accelerated2D, caps.GraphicsTier);

            string[] ids =
            {
                "graphics.window", "graphics.accelerated", "graphics.software", "render.targets",
                "stencil", "gpu.timestamps", "compute", "threading", "storage.async", "storage.persistent",
                "filesystem", "audio.output", "input.keyboard", "input.mouse", "input.gamepad", "input.touch",
                "dynamic.code", "aot", "trimmed"
            };
            foreach (string id in ids)
            {
                Assert.True(caps.TryRequire(id, out CapabilityFailure failure));
                Assert.Null(failure);
            }

            PlatformCapabilities defaults = PlatformCapabilities.Create(null, null, null,
                windowAvailable: false, offscreenAvailable: false, gpuAvailable: false, graphicsApiVersion: null);
            Assert.False(string.IsNullOrWhiteSpace(defaults.Rid));
            Assert.False(string.IsNullOrWhiteSpace(defaults.TargetFramework));
            Assert.Equal(string.Empty, defaults.GraphicsBackend);
            Assert.Equal(string.Empty, defaults.GraphicsApiVersion);
            Assert.Equal(GraphicsProfileTier.Headless, defaults.GraphicsTier);
            Assert.False(defaults.CanRender2D);
        }

        /// <summary>
        ///     Verifies headless detection and capability failure null normalization.
        /// </summary>
        [Fact]
        public void DetectHeadlessAndCapabilityFailure_AreConservativeAndNullSafe()
        {
            CapabilityFailure failure = new CapabilityFailure(null, null, null);
            Assert.Equal(string.Empty, failure.FeatureId);
            Assert.Equal(string.Empty, failure.Reason);
            Assert.Equal(string.Empty, failure.SupportedFallback);

            PlatformCapabilities headless = PlatformCapabilities.DetectHeadless();
            Assert.Equal("software", headless.GraphicsBackend);
            Assert.True(headless.OffscreenAvailable);
            Assert.True(headless.BlendModes);
            Assert.Equal(2048, headless.MaxTextureSize);
            Assert.True(headless.PersistentStorage);
            Assert.True(headless.AsyncStorage);
            Assert.False(headless.AudioOutput);
            Assert.False(headless.Keyboard);
            Assert.False(headless.Mouse);
            Assert.Equal(GraphicsProfileTier.Software2D, headless.GraphicsTier);
            Assert.True(headless.CanRender2D);
            Assert.Equal(IntPtr.Size, headless.PointerSize);
            Assert.False(string.IsNullOrWhiteSpace(headless.Rid));
        }
    }
}
