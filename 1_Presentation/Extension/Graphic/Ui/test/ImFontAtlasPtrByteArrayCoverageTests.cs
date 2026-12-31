using System;
using Alis.Extension.Graphic.Ui.Test.Attributes;
using Xunit;

namespace Alis.Extension.Graphic.Ui.Test
{
    /// <summary>
    ///     Covers the byte-array texture data overloads through the test-only native shim and
    ///     the empty custom-rectangle fallback with a live atlas.
    /// </summary>
    public class ImFontAtlasPtrByteArrayCoverageTests
    {
        /// <summary>
        ///     Verifies all byte-array texture data overloads execute and expose the shim's
        ///     neutral outputs.
        /// </summary>
        [Fact]
        public void GetTexDataAsByteArrayOverloads_ExecuteThroughShim()
        {
            using IDisposable shimScope = ImGuiTestNativeShim.RedirectToShim();
            if (shimScope == null)
            {
                return;
            }

            ImFontAtlasPtr atlas = new ImFontAtlasPtr(new IntPtr(123));

            atlas.GetTexDataAsAlpha8(out byte[] alpha, out int alphaWidth, out int alphaHeight);
            Assert.Null(alpha);
            Assert.Equal(0, alphaWidth);
            Assert.Equal(0, alphaHeight);

            atlas.GetTexDataAsAlpha8(out byte[] alphaWithBpp, out int alphaWidthWithBpp,
                out int alphaHeightWithBpp, out int alphaBytesPerPixel);
            Assert.Null(alphaWithBpp);
            Assert.Equal(0, alphaWidthWithBpp);
            Assert.Equal(0, alphaHeightWithBpp);
            Assert.Equal(0, alphaBytesPerPixel);

            atlas.GetTexDataAsRgba32(out byte[] rgba, out int rgbaWidth, out int rgbaHeight,
                out int rgbaBytesPerPixel);
            Assert.Null(rgba);
            Assert.Equal(0, rgbaWidth);
            Assert.Equal(0, rgbaHeight);
            Assert.Equal(0, rgbaBytesPerPixel);
        }

        /// <summary>
        ///     Verifies a valid added custom rectangle retains its dimensions when looked up.
        /// </summary>
        [RequireCImguiSystemFact]
        public void GetCustomRectByIndex_WithValidIndex_ReturnsAddedRectangle()
        {
            IntPtr context = ImGuiNative.igCreateContext(IntPtr.Zero);
            ImGuiNative.igSetCurrentContext(context);
            try
            {
                ImFontAtlasPtr atlas = new ImGuiIoPtr(ImGuiNative.igGetIO()).Fonts;

                int index = atlas.AddCustomRectRegular(12, 7);
                Assert.True(index >= 0);
                ImFontAtlasCustomRect added = atlas.GetCustomRectByIndex(index);
                Assert.Equal((ushort) 12, added.Width);
                Assert.Equal((ushort) 7, added.Height);
            }
            finally
            {
                ImGuiNative.igDestroyContext(context);
            }
        }
    }
}
