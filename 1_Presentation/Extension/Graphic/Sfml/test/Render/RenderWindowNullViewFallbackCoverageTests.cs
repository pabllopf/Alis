using System;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Sfml.Render;
using Xunit;

namespace Alis.Extension.Graphic.Sfml.Test.Render
{
    /// <summary>
    ///     Covers the null-view coordinate conversion branches of <see cref="RenderWindow" />
    ///     when the native graphics library is unavailable.
    /// </summary>
    public class RenderWindowNullViewFallbackCoverageTests
    {
        /// <summary>
        ///     Verifies coordinate conversion wrappers accept a null view and surface the missing
        ///     native graphics library.
        /// </summary>
        [Fact]
        public void MapCoordinateWrappers_WithNullView_UseNullPointerAndSurfaceMissingNative()
        {
            RenderWindow window = NativeUnavailableScope.CreateWithoutConstructor<RenderWindow>();
            using (NativeUnavailableScope.Block("csfml-graphics"))
            {
                Assert.Throws<DllNotFoundException>(() => window.MapPixelToCoords(new Vector2F(1f, 2f), null));
                Assert.Throws<DllNotFoundException>(() => window.MapCoordsToPixel(new Vector2F(3f, 4f), null));
            }
        }
    }
}
