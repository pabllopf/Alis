using System;
using System.Collections.Generic;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Backends;
using Alis.Core.Graphic.Platforms;
using Moq;
using Xunit;

namespace Alis.Core.Graphic.Test
{
    /// <summary>
    ///     Covers option descriptions, post-processing detection, presets, configuration eventing
    ///     and display-settings application branches.
    /// </summary>
    public class GraphicsRenderSettingsRemainingCoverageTests
    {
        /// <summary>
        ///     Verifies descriptions reflect boolean toggles and post-processing detection checks
        ///     each grading component independently.
        /// </summary>
        [Fact]
        public void RenderOptions_DescribeAndHasPostProcessing_CoverAllToggles()
        {
            GraphicsRenderOptions options = new GraphicsRenderOptions
            {
                Quality = GraphicsQualityPreset.Low,
                RenderScale = 0.75f,
                AntiAliasing = GraphicsAntiAliasing.Ssaa2x,
                TargetFps = 30,
                VSync = false,
                WindowMode = GraphicsWindowMode.ExclusiveFullscreen,
                ResolutionWidth = 1024,
                ResolutionHeight = 768,
                TextureFilter = GraphicsTextureFilter.Nearest,
                FrustumCulling = false,
                BatchDrawCalls = false,
                PixelPerfect = true,
                Brightness = 1.5f
            };
            string disabled = options.Describe();
            Assert.Contains("Low", disabled);
            Assert.Contains("vsync=off", disabled);
            Assert.Contains("cull=off", disabled);
            Assert.Contains("batch=off", disabled);
            Assert.Contains("pixelPerfect=on", disabled);
            Assert.Contains("post=on", disabled);
            Assert.Contains("res=1024x768", disabled);

            GraphicsRenderOptions defaults = new GraphicsRenderOptions();
            string enabled = defaults.Describe();
            Assert.Contains("High", enabled);
            Assert.Contains("vsync=on", enabled);
            Assert.Contains("cull=on", enabled);
            Assert.Contains("batch=on", enabled);
            Assert.Contains("pixelPerfect=off", enabled);
            Assert.Contains("post=off", enabled);

            Assert.False(new GraphicsRenderOptions().HasPostProcessing);
            Assert.True(new GraphicsRenderOptions { Brightness = 1.5f }.HasPostProcessing);
            Assert.True(new GraphicsRenderOptions { Contrast = 1.5f }.HasPostProcessing);
            Assert.True(new GraphicsRenderOptions { Saturation = 1.5f }.HasPostProcessing);
            Assert.True(new GraphicsRenderOptions { Gamma = 1.5f }.HasPostProcessing);
            Assert.True(new GraphicsRenderOptions { Vignette = 0.2f }.HasPostProcessing);
        }

        /// <summary>
        ///     Verifies preset factories create normalized quality profiles and sanitize invalid values.
        /// </summary>
        [Fact]
        public void RenderOptions_FromPreset_CreatesExpectedProfiles()
        {
            GraphicsRenderOptions low = GraphicsRenderOptions.FromPreset(GraphicsQualityPreset.Low);
            Assert.Equal(GraphicsQualityPreset.Low, low.Quality);
            Assert.Equal(0.75f, low.RenderScale, 4);
            Assert.Equal(GraphicsTextureFilter.Nearest, low.TextureFilter);
            Assert.False(low.HasPostProcessing);

            GraphicsRenderOptions custom = GraphicsRenderOptions.FromPreset(GraphicsQualityPreset.Custom);
            Assert.Equal(GraphicsQualityPreset.Custom, custom.Quality);
            Assert.Equal(64, custom.CullMarginPixels);

            GraphicsRenderOptions invalid = GraphicsRenderOptions.FromPreset((GraphicsQualityPreset) 99);
            Assert.Equal(GraphicsQualityPreset.High, invalid.Quality);
            Assert.Equal(GraphicsAntiAliasing.None, invalid.AntiAliasing);
        }

        /// <summary>
        ///     Verifies static configuration snapshots, copy, normalization, event notifications,
        ///     reset and texture filter propagation restore safely after the test.
        /// </summary>
        [Fact]
        public void RenderConfiguration_ApplyCopyResetAndChanged_UpdateActiveSnapshot()
        {
            GraphicsRenderOptions previous = GraphicsRenderConfiguration.Current;
            GraphicsTextureFilter previousFilter = TextureLibrary.FilterMode;
            List<GraphicsRenderOptions> notifications = new List<GraphicsRenderOptions>();
            Action<GraphicsRenderOptions> handler = snapshot => notifications.Add(snapshot);
            GraphicsRenderConfiguration.Changed += handler;
            try
            {
                GraphicsRenderConfiguration.Apply(new GraphicsRenderOptions
                {
                    TextureFilter = GraphicsTextureFilter.Nearest,
                    RenderScale = 3f
                });

                Assert.Single(notifications);
                Assert.Equal(2f, notifications[0].RenderScale, 4);
                Assert.Equal(GraphicsTextureFilter.Nearest, notifications[0].TextureFilter);
                Assert.Equal(GraphicsTextureFilter.Nearest, TextureLibrary.FilterMode);
                Assert.Equal(GraphicsTextureFilter.Nearest, GraphicsRenderConfiguration.Current.TextureFilter);
                Assert.Equal(2f, GraphicsRenderConfiguration.Current.RenderScale, 4);
                Assert.NotSame(GraphicsRenderConfiguration.Current, GraphicsRenderConfiguration.Current);

                GraphicsRenderOptions destination = new GraphicsRenderOptions();
                GraphicsRenderConfiguration.CopyCurrentTo(destination);
                Assert.Equal(GraphicsTextureFilter.Nearest, destination.TextureFilter);
                Assert.Equal(2f, destination.RenderScale, 4);
                Assert.Null(Record.Exception(() => GraphicsRenderConfiguration.CopyCurrentTo(null)));

                GraphicsRenderConfiguration.Apply(null);
                Assert.Equal(2, notifications.Count);
                Assert.Equal(GraphicsQualityPreset.High, GraphicsRenderConfiguration.Current.Quality);
                Assert.Equal(GraphicsTextureFilter.Linear, TextureLibrary.FilterMode);

                GraphicsRenderConfiguration.Changed -= handler;
                GraphicsRenderConfiguration.Reset();
                Assert.Equal(GraphicsQualityPreset.High, GraphicsRenderConfiguration.Current.Quality);
                Assert.Equal(60, GraphicsRenderConfiguration.Current.TargetFps);
            }
            finally
            {
                GraphicsRenderConfiguration.Changed -= handler;
                GraphicsRenderConfiguration.Apply(previous);
                TextureLibrary.SetFilter(previousFilter);
            }
        }

        /// <summary>
        ///     Verifies display settings apply optional platform interfaces, window sizing,
        ///     fallback messages and exception reporting.
        /// </summary>
        [Fact]
        public void DisplaySettings_Apply_HandlesOptionalInterfacesSizingAndFailures()
        {
            GraphicsRenderOptions windowed = new GraphicsRenderOptions
            {
                VSync = true,
                WindowMode = GraphicsWindowMode.Windowed,
                ResolutionWidth = 800,
                ResolutionHeight = 600
            };

            Assert.False(GraphicsDisplaySettings.Apply(null, null, true, out string nullMessage));
            Assert.Equal("No active native platform.", nullMessage);
            Assert.False(GraphicsDisplaySettings.Apply(null, windowed, false, out string nullPlatformMessage));
            Assert.Equal("No active native platform.", nullPlatformMessage);

            Mock<INativePlatform> plain = new Mock<INativePlatform>();
            Assert.True(GraphicsDisplaySettings.Apply(plain.Object, windowed, true, out string plainMessage));
            Assert.Equal("size=800x600", plainMessage);
            plain.Verify(p => p.SetSize(800, 600), Times.Once);

            Assert.True(GraphicsDisplaySettings.Apply(plain.Object, windowed, false, out string plainNoSize));
            Assert.Equal("Platform did not expose optional display controls.", plainNoSize);
            plain.Verify(p => p.SetSize(800, 600), Times.Once);

            Mock<INativePlatform> swapOnly = new Mock<INativePlatform>();
            Mock<ISwapIntervalPlatform> swap = swapOnly.As<ISwapIntervalPlatform>();
            Assert.True(GraphicsDisplaySettings.Apply(swapOnly.Object, null, false, out string swapOnMessage));
            Assert.Equal("vsync=on", swapOnMessage);
            swap.Verify(s => s.SetSwapInterval(1), Times.Once);
            GraphicsRenderOptions noVsync = new GraphicsRenderOptions
            {
                VSync = false,
                ResolutionWidth = 800,
                ResolutionHeight = 600
            };
            Assert.True(GraphicsDisplaySettings.Apply(swapOnly.Object, noVsync, false, out string swapOffMessage));
            Assert.Equal("vsync=off", swapOffMessage);
            swap.Verify(s => s.SetSwapInterval(0), Times.Once);

            Mock<INativePlatform> windowOnly = new Mock<INativePlatform>();
            Mock<IWindowModePlatform> mode = windowOnly.As<IWindowModePlatform>();
            Assert.True(GraphicsDisplaySettings.Apply(windowOnly.Object, windowed, false, out string windowMessage));
            Assert.Contains("window=Windowed", windowMessage);
            mode.Verify(w => w.SetFullscreen(false), Times.Once);

            Mock<INativePlatform> both = new Mock<INativePlatform>();
            Mock<ISwapIntervalPlatform> bothSwap = both.As<ISwapIntervalPlatform>();
            Mock<IWindowModePlatform> bothMode = both.As<IWindowModePlatform>();
            Assert.True(GraphicsDisplaySettings.Apply(both.Object, windowed, true, out string combinedMessage));
            Assert.Contains("vsync=on", combinedMessage);
            Assert.Contains("window=Windowed", combinedMessage);
            Assert.Contains("size=800x600", combinedMessage);
            both.Verify(p => p.SetSize(800, 600), Times.Once);
            bothSwap.Verify(s => s.SetSwapInterval(1), Times.Once);
            bothMode.Verify(w => w.SetFullscreen(false), Times.Once);

            GraphicsRenderOptions fullscreen = new GraphicsRenderOptions
            {
                WindowMode = GraphicsWindowMode.ExclusiveFullscreen
            };
            Assert.True(GraphicsDisplaySettings.Apply(both.Object, fullscreen, true, out string fullscreenMessage));
            Assert.Contains("window=ExclusiveFullscreen", fullscreenMessage);
            Assert.DoesNotContain("size=", fullscreenMessage);
            bothMode.Verify(w => w.SetFullscreen(true), Times.Once);
            both.Verify(p => p.SetSize(It.IsAny<int>(), It.IsAny<int>()), Times.Once);

            Mock<INativePlatform> failing = new Mock<INativePlatform>();
            failing.Setup(p => p.SetSize(It.IsAny<int>(), It.IsAny<int>()))
                .Throws(new InvalidOperationException("size failed"));
            Assert.False(GraphicsDisplaySettings.Apply(failing.Object, windowed, true, out string failureMessage));
            Assert.Contains("size failed", failureMessage);
            Assert.StartsWith("Display settings could not be applied:", failureMessage);
        }
    }
}
