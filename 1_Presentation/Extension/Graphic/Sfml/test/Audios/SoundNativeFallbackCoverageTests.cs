// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:SoundNativeFallbackCoverageTests.cs
// 
//  Author:Pablo Perdomo Falcón
//  Web:https://www.pabllopf.dev/
// 
//  Copyright (c) 2021 GNU General Public License v3.0
// 
//  This program is free software:you can redistribute it and/or modify
//  it under the terms of the GNU General Public License as published by
//  the Free Software Foundation, either version 3 of the License, or
//  (at your option) any later version.
// 
//  This program is distributed in the hope that it will be useful,
//  but WITHOUT ANY WARRANTY without even the implied warranty of
//  MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.See the
//  GNU General Public License for more details.
// 
//  You should have received a copy of the GNU General Public License
//  along with this program.If not, see <http://www.gnu.org/licenses/>.
// 
//  --------------------------------------------------------------------------

using System;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Sfml.Audios;
using Xunit;

namespace Alis.Extension.Graphic.Sfml.Test.Audios
{
    /// <summary>
    ///     Verifies every managed entry point of <see cref="Sound" /> when the native audio library
    ///     cannot be resolved, without invoking the mismatched native constructors of the installed
    ///     CSFML runtime. Each wrapper must surface <see cref="DllNotFoundException" /> instead of
    ///     crashing the test host.
    /// </summary>
    public class SoundNativeFallbackCoverageTests
    {
        /// <summary>
        ///     The name of the native audio library used by Sound.
        /// </summary>
        private const string AudioLibrary = "csfml-audio";

        /// <summary>
        ///     Tests that the Sound constructors surface the missing native audio library.
        /// </summary>
        [Fact]
        public void Constructors_WhenNativeAudioUnavailable_ThrowDllNotFoundException()
        {
            using (NativeUnavailableScope.Block(AudioLibrary))
            {
                Assert.Throws<DllNotFoundException>(() => new Sound());
                Assert.Throws<DllNotFoundException>(() => new Sound((SoundBuffer) null));

                Sound source = NativeUnavailableScope.CreateWithoutConstructor<Sound>();
                Assert.Throws<DllNotFoundException>(() => new Sound(source));
            }
        }

        /// <summary>
        ///     Tests that the Sound property wrappers surface the missing native audio library.
        /// </summary>
        [Fact]
        public void Properties_WhenNativeAudioUnavailable_ThrowDllNotFoundException()
        {
            Sound sound = NativeUnavailableScope.CreateWithoutConstructor<Sound>();

            using (NativeUnavailableScope.Block(AudioLibrary))
            {
                Assert.Null(sound.SoundBuffer);
                Assert.Throws<DllNotFoundException>(() => sound.SoundBuffer = null);
                Assert.Throws<DllNotFoundException>(() => _ = sound.Status);
                Assert.Throws<DllNotFoundException>(() => _ = sound.Loop);
                Assert.Throws<DllNotFoundException>(() => sound.Loop = true);
                Assert.Throws<DllNotFoundException>(() => _ = sound.Pitch);
                Assert.Throws<DllNotFoundException>(() => sound.Pitch = 2.0f);
                Assert.Throws<DllNotFoundException>(() => _ = sound.Volume);
                Assert.Throws<DllNotFoundException>(() => sound.Volume = 50.0f);
                Assert.Throws<DllNotFoundException>(() => _ = sound.PlayingOffset);
                Assert.Throws<DllNotFoundException>(() => sound.PlayingOffset = default);
                Assert.Throws<DllNotFoundException>(() => _ = sound.Position);
                Assert.Throws<DllNotFoundException>(() => sound.Position = new Vector3F(1.0f, 2.0f, 3.0f));
                Assert.Throws<DllNotFoundException>(() => _ = sound.RelativeToListener);
                Assert.Throws<DllNotFoundException>(() => sound.RelativeToListener = true);
                Assert.Throws<DllNotFoundException>(() => _ = sound.MinDistance);
                Assert.Throws<DllNotFoundException>(() => sound.MinDistance = 2.0f);
                Assert.Throws<DllNotFoundException>(() => _ = sound.Attenuation);
                Assert.Throws<DllNotFoundException>(() => sound.Attenuation = 0.5f);
            }
        }

        /// <summary>
        ///     Tests that the Sound playback, description and destruction wrappers surface the
        ///     missing native audio library.
        /// </summary>
        [Fact]
        public void PlaybackAndLifecycle_WhenNativeAudioUnavailable_ThrowDllNotFoundException()
        {
            Sound sound = NativeUnavailableScope.CreateWithoutConstructor<Sound>();

            using (NativeUnavailableScope.Block(AudioLibrary))
            {
                Assert.Throws<DllNotFoundException>(() => sound.Play());
                Assert.Throws<DllNotFoundException>(() => sound.Pause());
                Assert.Throws<DllNotFoundException>(() => sound.Stop());
                Assert.Throws<DllNotFoundException>(() => sound.Destroy(false));
                Assert.Throws<DllNotFoundException>(() => _ = sound.ToString());
            }
        }
    }
}
