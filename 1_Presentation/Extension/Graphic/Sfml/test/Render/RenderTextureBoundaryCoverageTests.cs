using System;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Sfml.Render;
using Alis.Extension.Graphic.Sfml.Windows;
using Xunit;

namespace Alis.Extension.Graphic.Sfml.Test.Render
{
    /// <summary>
    ///     Covers constructor dimension boundaries and alternate setter values of <see cref="RenderTexture" />.
    /// </summary>
    public class RenderTextureBoundaryCoverageTests
    {
        private const string GraphicsLibrary = "csfml-graphics";

        /// <summary>
        ///     Verifies zero and maximum dimensions reach the missing native graphics library for every constructor.
        /// </summary>
        [Fact]
        public void ShouldForwardBoundaryDimensionsToNativeCreation()
        {
            using (NativeUnavailableScope.Block(GraphicsLibrary))
            {
                Assert.Throws<DllNotFoundException>(() => new RenderTexture(0, 0));
                Assert.Throws<DllNotFoundException>(() => new RenderTexture(0, uint.MaxValue, true));
                Assert.Throws<DllNotFoundException>(() => new RenderTexture(uint.MaxValue, uint.MaxValue, false));
                Assert.Throws<DllNotFoundException>(() => new RenderTexture(0, 0, new ContextSettings(24, 8)));
            }
        }

        /// <summary>
        ///     Verifies alternate boolean and color boundaries are forwarded to the native wrappers.
        /// </summary>
        [Fact]
        public void ShouldForwardAlternateSetterAndColorBoundaries()
        {
            RenderTexture renderTexture = NativeUnavailableScope.CreateWithoutConstructor<RenderTexture>();
            Vector2F point = new Vector2F(-1.5f, 2.5f);
            Vertex[] vertices = {new Vertex(point)};

            using (NativeUnavailableScope.Block(GraphicsLibrary))
            {
                Assert.Throws<DllNotFoundException>(() => renderTexture.Repeated = false);
                Assert.Throws<DllNotFoundException>(() => renderTexture.Smooth = false);
                Assert.Throws<DllNotFoundException>(() => renderTexture.Clear(new Color(0, 0, 0, 0)));
                Assert.Throws<DllNotFoundException>(() => renderTexture.SetActive(false));
                Assert.Throws<DllNotFoundException>(() => renderTexture.Draw(vertices, 0, 0, PrimitiveType.Lines));
                Assert.Throws<DllNotFoundException>(() => renderTexture.Draw(vertices, 0, 1, PrimitiveType.LineStrip,
                    new RenderStates(BlendMode.Multiply)));
                Assert.Throws<DllNotFoundException>(() => _ = renderTexture.GetViewport(
                    NativeUnavailableScope.CreateWithoutConstructor<View>()));
                Assert.Throws<DllNotFoundException>(() => renderTexture.SetView(
                    NativeUnavailableScope.CreateWithoutConstructor<View>()));
            }
        }
    }
}
