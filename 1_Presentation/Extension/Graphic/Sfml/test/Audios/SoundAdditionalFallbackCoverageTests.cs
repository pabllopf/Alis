using System;
using Alis.Extension.Graphic.Sfml.Audios;
using Xunit;

namespace Alis.Extension.Graphic.Sfml.Test.Audios
{
    /// <summary>
    ///     Adds fallback coverage for assigning a non-null sound buffer when the native audio
    ///     library is unavailable.
    /// </summary>
    public class SoundAdditionalFallbackCoverageTests
    {
        /// <summary>
        ///     Verifies a non-null buffer assignment updates the managed field before surfacing
        ///     the missing native audio library.
        /// </summary>
        [Fact]
        public void SoundBuffer_WithNonNullBuffer_AssignsFieldAndSurfacesMissingNative()
        {
            Sound sound = NativeUnavailableScope.CreateWithoutConstructor<Sound>();
            SoundBuffer buffer = NativeUnavailableScope.CreateWithoutConstructor<SoundBuffer>();

            using (NativeUnavailableScope.Block("csfml-audio"))
            {
                Assert.Throws<DllNotFoundException>(() => sound.SoundBuffer = buffer);
            }

            Assert.Same(buffer, sound.SoundBuffer);
        }
    }
}
