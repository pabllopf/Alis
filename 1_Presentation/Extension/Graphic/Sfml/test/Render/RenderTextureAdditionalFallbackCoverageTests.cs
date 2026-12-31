using System;
using Alis.Extension.Graphic.Sfml.Render;
using Alis.Extension.Graphic.Sfml.Windows;
using Xunit;

namespace Alis.Extension.Graphic.Sfml.Test.Render
{
    /// <summary>
    ///     Adds fallback coverage for the context-settings constructor and static anti-aliasing
    ///     query of <see cref="RenderTexture" />.
    /// </summary>
    public class RenderTextureAdditionalFallbackCoverageTests
    {
        /// <summary>
        ///     Verifies the context-settings constructor surfaces the missing native graphics library.
        /// </summary>
        [Fact]
        public void ContextSettingsConstructor_WhenNativeGraphicsUnavailable_Throws()
        {
            using (NativeUnavailableScope.Block("csfml-graphics"))
            {
                Assert.Throws<DllNotFoundException>(() => new RenderTexture(32, 32, new ContextSettings(24, 8)));
            }
        }

        /// <summary>
        ///     Verifies the static anti-aliasing query surfaces the missing native graphics library.
        /// </summary>
        [Fact]
        public void MaximumAntialiasingLevel_WhenNativeGraphicsUnavailable_Throws()
        {
            using (NativeUnavailableScope.Block("csfml-graphics"))
            {
                Assert.Throws<DllNotFoundException>(() => _ = RenderTexture.MaximumAntialiasingLevel);
            }
        }
    }
}
