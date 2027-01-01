using System;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Sfml.Audios;
using Alis.Extension.Graphic.Sfml.Systems;
using Xunit;

namespace Alis.Extension.Graphic.Sfml.Test.Audios
{
    /// <summary>
    ///     Covers alternate boolean, numeric and buffer boundary values of <see cref="Sound" /> when
    ///     native audio is unavailable.
    /// </summary>
    public class SoundBoundaryFallbackCoverageTests
    {
        private const string AudioLibrary = "csfml-audio";

        /// <summary>
        ///     Verifies false boolean and zero or negative numeric boundaries reach the missing native library.
        /// </summary>
        [Fact]
        public void ShouldForwardAlternateSetterBoundaries()
        {
            Sound sound = NativeUnavailableScope.CreateWithoutConstructor<Sound>();
            using (NativeUnavailableScope.Block(AudioLibrary))
            {
                Assert.Throws<DllNotFoundException>(() => sound.Loop = false);
                Assert.Throws<DllNotFoundException>(() => sound.RelativeToListener = false);
                Assert.Throws<DllNotFoundException>(() => sound.Pitch = 0f);
                Assert.Throws<DllNotFoundException>(() => sound.Pitch = -1f);
                Assert.Throws<DllNotFoundException>(() => sound.Volume = 0f);
                Assert.Throws<DllNotFoundException>(() => sound.Volume = 100f);
                Assert.Throws<DllNotFoundException>(() => sound.MinDistance = 0f);
                Assert.Throws<DllNotFoundException>(() => sound.MinDistance = 100f);
                Assert.Throws<DllNotFoundException>(() => sound.Attenuation = 0f);
                Assert.Throws<DllNotFoundException>(() => sound.Attenuation = 100f);
                Assert.Throws<DllNotFoundException>(() => sound.Position = new Vector3F(-1f, -2f, -3f));
                Assert.Throws<DllNotFoundException>(() => sound.PlayingOffset = default(SfmlTime));
            }
        }

        /// <summary>
        ///     Verifies a non-null sound buffer can be assigned and then cleared while native audio is unavailable.
        /// </summary>
        [Fact]
        public void ShouldKeepManagedSoundBufferFieldAcrossSetAndClear()
        {
            Sound sound = NativeUnavailableScope.CreateWithoutConstructor<Sound>();
            SoundBuffer buffer = NativeUnavailableScope.CreateWithoutConstructor<SoundBuffer>();
            using (NativeUnavailableScope.Block(AudioLibrary))
            {
                Assert.Throws<DllNotFoundException>(() => sound.SoundBuffer = buffer);
                Assert.Same(buffer, sound.SoundBuffer);
                Assert.Throws<DllNotFoundException>(() => sound.SoundBuffer = null);
            }

            Assert.Null(sound.SoundBuffer);
        }
    }
}
