using Alis.Core.Graphic.Backends;
using Xunit;

namespace Alis.Core.Graphic.Test.Backends
{
    /// <summary>
    ///     Covers dimension clamping and null copy boundaries in <see cref="GraphicsRenderOptions" />.
    /// </summary>
    public class GraphicsRenderSettingsBoundaryCoverageTests
    {
        /// <summary>
        ///     Verifies non-positive and oversized output sizes resolve into the safe render target range.
        /// </summary>
        [Fact]
        public void ResolveRenderSize_NonPositiveAndHugeDimensions_ClampToSafeRange()
        {
            GraphicsRenderOptions options = new GraphicsRenderOptions
            {
                RenderScale = 1f,
                AntiAliasing = GraphicsAntiAliasing.None
            };

            options.ResolveRenderSize(0, -100, out int tinyWidth, out int tinyHeight);
            options.ResolveRenderSize(10000, 9000, out int hugeWidth, out int hugeHeight);

            Assert.Equal(1, tinyWidth);
            Assert.Equal(1, tinyHeight);
            Assert.Equal(4096, hugeWidth);
            Assert.Equal(4096, hugeHeight);
        }

        /// <summary>
        ///     Verifies copying from a null source leaves the destination options unchanged.
        /// </summary>
        [Fact]
        public void CopyFrom_NullSource_LeavesDestinationUnchanged()
        {
            GraphicsRenderOptions destination = new GraphicsRenderOptions
            {
                Quality = GraphicsQualityPreset.Low,
                RenderScale = 0.5f,
                TargetFps = 30,
                Brightness = 0.75f
            };

            destination.CopyFrom(null);

            Assert.Equal(GraphicsQualityPreset.Low, destination.Quality);
            Assert.Equal(0.5f, destination.RenderScale);
            Assert.Equal(30, destination.TargetFps);
            Assert.Equal(0.75f, destination.Brightness);
        }
    }
}
