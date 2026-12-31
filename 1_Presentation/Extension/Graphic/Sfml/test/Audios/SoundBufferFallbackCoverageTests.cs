using System;
using System.IO;
using Alis.Extension.Graphic.Sfml.Audios;
using Xunit;

namespace Alis.Extension.Graphic.Sfml.Test.Audios
{
    /// <summary>
    ///     Covers sound buffer constructor, property, save and lifecycle wrappers when the
    ///     native audio library is unavailable.
    /// </summary>
    public class SoundBufferFallbackCoverageTests
    {
        /// <summary>
        ///     Verifies every constructor surfaces the missing native audio library.
        /// </summary>
        [Fact]
        public void Constructors_WhenNativeAudioUnavailable_SurfaceLoaderFailure()
        {
            using (NativeUnavailableScope.Block("csfml-audio"))
            {
                Assert.Throws<DllNotFoundException>(() => new SoundBuffer("/missing/sound.wav"));
                using MemoryStream stream = new MemoryStream(new byte[] { 1, 2, 3 });
                Assert.Throws<DllNotFoundException>(() => new SoundBuffer(stream));
                Assert.Throws<DllNotFoundException>(() => new SoundBuffer(new byte[] { 1, 2, 3, 4 }));
                Assert.Throws<DllNotFoundException>(() => new SoundBuffer(new short[] { 1, 2, 3, 4 }, 2, 44100));
                SoundBuffer source = NativeUnavailableScope.CreateWithoutConstructor<SoundBuffer>();
                Assert.Throws<DllNotFoundException>(() => new SoundBuffer(source));
            }
        }

        /// <summary>
        ///     Verifies property, save, description and destruction wrappers surface the missing
        ///     native audio library.
        /// </summary>
        [Fact]
        public void PropertiesSaveAndLifecycle_WhenNativeAudioUnavailable_SurfaceLoaderFailure()
        {
            SoundBuffer buffer = NativeUnavailableScope.CreateWithoutConstructor<SoundBuffer>();
            using (NativeUnavailableScope.Block("csfml-audio"))
            {
                Assert.Throws<DllNotFoundException>(() => _ = buffer.SampleRate);
                Assert.Throws<DllNotFoundException>(() => _ = buffer.ChannelCount);
                Assert.Throws<DllNotFoundException>(() => _ = buffer.Duration);
                Assert.Throws<DllNotFoundException>(() => _ = buffer.Samples);
                Assert.Throws<DllNotFoundException>(() => buffer.SaveToFile("/tmp/out.wav"));
                Assert.Throws<DllNotFoundException>(() => _ = buffer.ToString());
                Assert.Throws<DllNotFoundException>(() => buffer.Destroy(true));
                Assert.Throws<DllNotFoundException>(() => buffer.Destroy(false));
            }
        }
    }
}
