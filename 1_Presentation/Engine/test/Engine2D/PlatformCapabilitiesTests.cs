using Xunit;

namespace Alis.App.Engine.Test.Engine2D
{
    /// <summary>Tests for immutable capability reporting, honest fallbacks and host detection.</summary>
    public class PlatformCapabilitiesTests
    {
        /// <summary>
        /// Tests that headless capabilities are software only and never assume unknown extras
        /// </summary>
        [Fact]
        public void HeadlessCapabilities_AreSoftwareOnlyAndNeverAssumeUnknownExtras()
        {
            PlatformCapabilities caps = PlatformCapabilities.DetectHeadless();
            Assert.True(caps.OffscreenAvailable);
            Assert.False(caps.GpuAvailable);
            Assert.False(caps.WindowAvailable);
            Assert.False(caps.RenderTargets);
            Assert.False(caps.Stencil);
            Assert.False(caps.GpuTimestamps);
            Assert.False(caps.Compute);
            Assert.False(caps.AudioOutput);
            Assert.Equal(GraphicsProfileTier.Software2D, caps.GraphicsTier);
            Assert.True(caps.CanRender2D);
            Assert.Equal(typeof(PlatformCapabilities), caps.GetType());
            Assert.Equal(System.IntPtr.Size, caps.PointerSize);
            Assert.False(string.IsNullOrWhiteSpace(caps.OperatingSystem));
            Assert.False(string.IsNullOrWhiteSpace(caps.TargetFramework));
            Assert.False(string.IsNullOrWhiteSpace(caps.Rid));
        }

        /// <summary>
        /// Tests that acceleration tier requires both window and gpu and failure reports fallback
        /// </summary>
        [Fact]
        public void AccelerationTier_RequiresBothWindowAndGpu_AndFailureReportsFallback()
        {
            PlatformCapabilities gpuWindow = PlatformCapabilities.Create("osx-arm64", "net8.0", "opengl",
                windowAvailable: true, offscreenAvailable: true, gpuAvailable: true, graphicsApiVersion: "4.1",
                maxTextureSize: 16384, renderTargets: true, stencil: true);
            Assert.Equal(GraphicsProfileTier.Accelerated2D, gpuWindow.GraphicsTier);
            Assert.Equal(16384, gpuWindow.MaxTextureSize);
            Assert.True(gpuWindow.TryRequire("graphics.accelerated", out CapabilityFailure none));
            Assert.Null(none);

            PlatformCapabilities gpuOnly = PlatformCapabilities.Create("linux-x64", "net8.0", "vulkan",
                windowAvailable: false, offscreenAvailable: true, gpuAvailable: true);
            Assert.Equal(GraphicsProfileTier.Software2D, gpuOnly.GraphicsTier);
            Assert.False(gpuOnly.TryRequire("graphics.window", out CapabilityFailure failure));
            Assert.Equal("graphics.window", failure.FeatureId);
            Assert.Contains("Window", failure.Reason);
            Assert.Equal("software2d", failure.SupportedFallback);

            PlatformCapabilities headless = PlatformCapabilities.Create("win-x64", "net8.0", "",
                windowAvailable: false, offscreenAvailable: false, gpuAvailable: false);
            Assert.Equal(GraphicsProfileTier.Headless, headless.GraphicsTier);
            Assert.False(headless.CanRender2D);
            Assert.False(headless.TryRequire("graphics.accelerated", out failure));
            Assert.Equal("headless", failure.SupportedFallback);
            Assert.False(headless.TryRequire("unknown.feature", out failure));
            Assert.Contains("Capability is not reported as available", failure.Reason);
            Assert.Contains("unknown.feature", failure.Reason);
            Assert.False(headless.TryRequire("gpu.timestamps", out failure));
            Assert.Equal("cpu-profiler", failure.SupportedFallback);
        }

        /// <summary>
        /// Tests that aot and storage failures report actionable fallbacks
        /// </summary>
        [Fact]
        public void AotAndStorageFailures_ReportActionableFallbacks()
        {
            PlatformCapabilities browser = PlatformCapabilities.Create("browser-wasm", "net8.0", "opengles",
                windowAvailable: true, offscreenAvailable: true, gpuAvailable: false, threadingAvailable: false,
                asyncStorage: false, persistentStorage: true, fileSystem: false, dynamicCode: false, aot: false,
                trimmed: true);
            Assert.False(browser.TryRequire("threading", out CapabilityFailure failure));
            Assert.Equal("sequential", failure.SupportedFallback);
            Assert.False(browser.TryRequire("storage.async", out failure));
            Assert.Equal("sync-storage", failure.SupportedFallback);
            Assert.False(browser.TryRequire("filesystem", out failure));
            Assert.Equal("embedded-resources", failure.SupportedFallback);
            Assert.False(browser.TryRequire("dynamic.code", out failure));
            Assert.Equal("static-registration", failure.SupportedFallback);
            Assert.True(browser.TryRequire("trimmed", out _));
            Assert.True(browser.TryRequire("storage.persistent", out _));

            PlatformCapabilities aot = PlatformCapabilities.Create("osx-arm64", "net8.0", "opengl",
                true, true, true, dynamicCode: false, aot: true, trimmed: true);
            Assert.True(aot.TryRequire("aot", out _));
            Assert.False(aot.TryRequire("dynamic.code", out failure));
            Assert.False(aot.TryRequire("input.keyboard", out failure));
            Assert.Equal("simulated-input", failure.SupportedFallback);
        }
    }
}
