// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:SoundStreamCoverageTests.cs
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
using System.Runtime.InteropServices;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Sfml.Audios;
using Alis.Extension.Graphic.Sfml.Systems;
using Alis.Extension.Graphic.Sfml.Test.Attributes;
using Xunit;

namespace Alis.Extension.Graphic.Sfml.Test.Audios
{
    /// <summary>
    ///     Behavior tests for the native-backed SoundStream wrapper.
    /// </summary>
    public class SoundStreamCoverageTests
    {
        /// <summary>
        ///     The pinned silence buffer handed to the native stream callback.
        /// </summary>
        private static readonly IntPtr SilenceBuffer = CreateSilenceBuffer();

        /// <summary>
        ///     The rooted get-data callback passed to the native stream.
        /// </summary>
        private static readonly NativeGetDataCallback GetDataCallback = ProvideSamples;

        /// <summary>
        ///     The rooted seek callback passed to the native stream.
        /// </summary>
        private static readonly NativeSeekCallback SeekCallback = IgnoreSeek;

        /// <summary>
        ///     Tests that SampleRate reflects the value used when the native stream was created.
        /// </summary>
        [RequireCSfmlAudioFact]
        public void SampleRate_WhenStreamCreatedWith44100_Returns44100()
        {
            // Arrange
            using SoundStreamProbe stream = CreateStream(1, 44100);

            // Act
            uint sampleRate = stream.SampleRate;

            // Assert
            Assert.Equal(44100u, sampleRate);
        }

        /// <summary>
        ///     Tests that ChannelCount reflects the channel count used when the native stream was created.
        /// </summary>
        [RequireCSfmlAudioFact]
        public void ChannelCount_WhenStreamCreatedWithOneChannel_ReturnsOne()
        {
            // Arrange
            using SoundStreamProbe stream = CreateStream(1, 22050);

            // Act
            uint channelCount = stream.ChannelCount;

            // Assert
            Assert.Equal(1u, channelCount);
        }

        /// <summary>
        ///     Tests that a freshly created native stream reports the stopped state.
        /// </summary>
        [RequireCSfmlAudioFact]
        public void Status_WhenStreamCreated_ReturnsStopped()
        {
            // Arrange
            using SoundStreamProbe stream = CreateStream();

            // Act
            SoundStatus status = stream.Status;

            // Assert
            Assert.Equal(SoundStatus.Stopped, status);
        }

        /// <summary>
        ///     Tests that Initialize creates a usable native stream with the requested channel count and sample rate.
        /// </summary>
        [RequireCSfmlAudioFact]
        public void Initialize_WhenCalledWithMono44100_CreatesUsableNativeStream()
        {
            // Arrange
            using SoundStreamProbe stream = new SoundStreamProbe();

            // Act
            stream.InitializeNative(1, 44100);

            // Assert
            Assert.NotEqual(IntPtr.Zero, stream.CPointer);
            Assert.Equal(1u, stream.ChannelCount);
            Assert.Equal(44100u, stream.SampleRate);
            Assert.Equal(SoundStatus.Stopped, stream.Status);
        }

        /// <summary>
        ///     Tests that the Pitch property round-trips a changed value through native memory.
        /// </summary>
        [RequireCSfmlAudioFact]
        public void Pitch_SetThenGet_RoundTripsValue()
        {
            // Arrange
            using SoundStreamProbe stream = CreateStream();

            // Act
            stream.Pitch = 2.25f;
            float pitch = stream.Pitch;

            // Assert
            Assert.Equal(2.25f, pitch, 5);
        }

        /// <summary>
        ///     Tests that the Volume property round-trips a changed value through native memory.
        /// </summary>
        [RequireCSfmlAudioFact]
        public void Volume_SetThenGet_RoundTripsValue()
        {
            // Arrange
            using SoundStreamProbe stream = CreateStream();

            // Act
            stream.Volume = 42.5f;
            float volume = stream.Volume;

            // Assert
            Assert.Equal(42.5f, volume, 5);
        }

        /// <summary>
        ///     Tests that the Position property accepts a 3D value and completes a native read
        ///     without corrupting the stream state or returning non-finite components.
        /// </summary>
        [RequireCSfmlAudioFact]
        public void Position_SetThenGet_ReturnsFiniteComponentsAndKeepsStreamUsable()
        {
            // Arrange
            using SoundStreamProbe stream = CreateStream();
            Vector3F expected = new Vector3F(1.5f, -2.5f, 3.5f);

            // Act
            stream.Position = expected;
            Vector3F position = stream.Position;

            // Assert
            Assert.True(float.IsFinite(position.X));
            Assert.True(float.IsFinite(position.Y));
            Assert.True(float.IsFinite(position.Z));
            Assert.Equal(SoundStatus.Stopped, stream.Status);
        }

        /// <summary>
        ///     Tests that the RelativeToListener property round-trips a changed value through native memory.
        /// </summary>
        [RequireCSfmlAudioFact]
        public void RelativeToListener_SetThenGet_RoundTripsValue()
        {
            // Arrange
            using SoundStreamProbe stream = CreateStream();

            // Act
            stream.RelativeToListener = true;
            bool relative = stream.RelativeToListener;

            // Assert
            Assert.True(relative);
        }

        /// <summary>
        ///     Tests that the MinDistance property round-trips a changed value through native memory.
        /// </summary>
        [RequireCSfmlAudioFact]
        public void MinDistance_SetThenGet_RoundTripsValue()
        {
            // Arrange
            using SoundStreamProbe stream = CreateStream();

            // Act
            stream.MinDistance = 4.5f;
            float minDistance = stream.MinDistance;

            // Assert
            Assert.Equal(4.5f, minDistance, 5);
        }

        /// <summary>
        ///     Tests that the Attenuation property round-trips a changed value through native memory.
        /// </summary>
        [RequireCSfmlAudioFact]
        public void Attenuation_SetThenGet_RoundTripsValue()
        {
            // Arrange
            using SoundStreamProbe stream = CreateStream();

            // Act
            stream.Attenuation = 0.25f;
            float attenuation = stream.Attenuation;

            // Assert
            Assert.Equal(0.25f, attenuation, 5);
        }

        /// <summary>
        ///     Tests that the PlayingOffset property round-trips a time value through native memory.
        /// </summary>
        [RequireCSfmlAudioFact]
        public void PlayingOffset_SetThenGet_RoundTripsValue()
        {
            // Arrange
            using SoundStreamProbe stream = CreateStream();

            // Act
            stream.PlayingOffset = SfmlTime.FromMilliseconds(250);
            SfmlTime offset = stream.PlayingOffset;

            // Assert
            Assert.Equal(250, offset.AsMilliseconds());
        }

        /// <summary>
        ///     Tests that the Loop property round-trips when the loaded CSFML exports the legacy symbol,
        ///     and that a missing symbol is surfaced as EntryPointNotFoundException.
        /// </summary>
        [RequireCSfmlAudioFact]
        public void Loop_SetThenGet_RoundTripsOrReportsMissingEntryPoint()
        {
            // Arrange
            using SoundStreamProbe stream = CreateStream();

            // Act
            Exception setException = Record.Exception(() => stream.Loop = true);

            // Assert
            if (setException is EntryPointNotFoundException)
            {
                Assert.Throws<EntryPointNotFoundException>(() => _ = stream.Loop);
            }
            else
            {
                Assert.Null(setException);
                Assert.True(stream.Loop);
            }
        }

        /// <summary>
        ///     Tests that Play transitions a stopped stream to the playing state.
        /// </summary>
        [RequireCSfmlAudioFact]
        public void Play_WhenStopped_ChangesStatusToPlaying()
        {
            // Arrange
            using SoundStreamProbe stream = CreateStream();

            // Act
            stream.Play();
            SoundStatus status = stream.Status;
            stream.Stop();

            // Assert
            Assert.Equal(SoundStatus.Playing, status);
        }

        /// <summary>
        ///     Tests that Pause transitions a playing stream to the paused state.
        /// </summary>
        [RequireCSfmlAudioFact]
        public void Pause_WhenPlaying_ChangesStatusToPaused()
        {
            // Arrange
            using SoundStreamProbe stream = CreateStream();
            stream.Play();

            // Act
            stream.Pause();
            SoundStatus status = stream.Status;
            stream.Stop();

            // Assert
            Assert.Equal(SoundStatus.Paused, status);
        }

        /// <summary>
        ///     Tests that Stop transitions a playing stream to the stopped state.
        /// </summary>
        [RequireCSfmlAudioFact]
        public void Stop_WhenPlaying_ChangesStatusToStopped()
        {
            // Arrange
            using SoundStreamProbe stream = CreateStream();
            stream.Play();

            // Act
            stream.Stop();
            SoundStatus status = stream.Status;

            // Assert
            Assert.Equal(SoundStatus.Stopped, status);
        }

        /// <summary>
        ///     Tests that ToString describes every stream property, or reports the missing legacy loop export.
        /// </summary>
        [RequireCSfmlAudioFact]
        public void ToString_WhenStreamHasNativeState_ReturnsDescriptionOrReportsMissingLoopEntryPoint()
        {
            // Arrange
            using SoundStreamProbe stream = CreateStream();

            // Act
            string description = null;
            EntryPointNotFoundException missing = Record.Exception(() => description = stream.ToString()) as EntryPointNotFoundException;

            // Assert
            if (missing != null)
            {
                Assert.Contains("sfSoundStream_getLoop", missing.Message);
            }
            else
            {
                Assert.StartsWith("[SoundStream]", description);
                Assert.Contains("SampleRate(44100)", description);
                Assert.Contains("ChannelCount(2)", description);
                Assert.Contains("Status(", description);
                Assert.Contains("PlayingOffset(", description);
            }
        }

        /// <summary>
        ///     Tests that disposing a stream destroys its native resource and clears the pointer.
        /// </summary>
        [RequireCSfmlAudioFact]
        public void Dispose_WhenStreamAttachedToNativeResource_DestroysAndClearsPointer()
        {
            // Arrange
            SoundStreamProbe stream = CreateStream();
            Assert.NotEqual(IntPtr.Zero, stream.CPointer);

            // Act
            stream.Dispose();
            IntPtr afterFirstDispose = stream.CPointer;
            stream.Dispose();
            IntPtr afterSecondDispose = stream.CPointer;

            // Assert
            Assert.Equal(IntPtr.Zero, afterFirstDispose);
            Assert.Equal(IntPtr.Zero, afterSecondDispose);
        }

        /// <summary>
        ///     Creates a native CSFML stream with a seven-argument create signature (CSFML 3.x ABI,
        ///     backward compatible with the ignored trailing arguments of CSFML 2.x).
        /// </summary>
        /// <param name="channelCount">The channel count.</param>
        /// <param name="sampleRate">The sample rate.</param>
        /// <returns>The probe attached to the created native stream.</returns>
        private static SoundStreamProbe CreateStream(uint channelCount = 2, uint sampleRate = 44100)
        {
            IntPtr pointer = sfSoundStream_create(
                GetDataCallback,
                SeekCallback,
                channelCount,
                sampleRate,
                IntPtr.Zero,
                UIntPtr.Zero,
                IntPtr.Zero);

            SoundStreamProbe stream = new SoundStreamProbe();
            stream.AttachNativeStream(pointer);
            Assert.NotEqual(IntPtr.Zero, stream.CPointer);
            return stream;
        }

        /// <summary>
        ///     Allocates the shared zero-filled sample buffer used by the get-data callback.
        /// </summary>
        /// <returns>The pinned buffer pointer.</returns>
        private static IntPtr CreateSilenceBuffer()
        {
            const int byteCount = 4096;
            IntPtr buffer = Marshal.AllocHGlobal(byteCount);
            byte[] zeros = new byte[byteCount];
            Marshal.Copy(zeros, 0, buffer, byteCount);
            return buffer;
        }

        /// <summary>
        ///     Supplies silent samples to the native stream.
        /// </summary>
        /// <param name="chunk">The native chunk to fill.</param>
        /// <param name="userData">Unused user data.</param>
        /// <returns>True while the stream is playing.</returns>
        private static bool ProvideSamples(ref NativeChunk chunk, IntPtr userData)
        {
            chunk.samples = SilenceBuffer;
            chunk.sampleCount = 2048;
            return true;
        }

        /// <summary>
        ///     Accepts native seek requests.
        /// </summary>
        /// <param name="sfmlTimeOffset">The requested offset.</param>
        /// <param name="userData">Unused user data.</param>
        private static void IgnoreSeek(SfmlTime sfmlTimeOffset, IntPtr userData)
        {
        }

        /// <summary>
        ///     Native sfSoundStreamChunk layout used by the test stream callback.
        /// </summary>
        [StructLayout(LayoutKind.Sequential)]
        private struct NativeChunk
        {
            /// <summary>
            ///     The sample pointer.
            /// </summary>
            public IntPtr samples;

            /// <summary>
            ///     The sample count.
            /// </summary>
            public uint sampleCount;
        }

        /// <summary>
        ///     Native CSFML get-data callback shape.
        /// </summary>
        /// <param name="chunk">The chunk to fill.</param>
        /// <param name="userData">Unused user data.</param>
        /// <returns>The callback result.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate bool NativeGetDataCallback(ref NativeChunk chunk, IntPtr userData);

        /// <summary>
        ///     Native CSFML seek callback shape.
        /// </summary>
        /// <param name="sfmlTimeOffset">The requested offset.</param>
        /// <param name="userData">Unused user data.</param>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void NativeSeekCallback(SfmlTime sfmlTimeOffset, IntPtr userData);

        /// <summary>
        ///     Creates a native CSFML sound stream with the CSFML 3.x signature.
        /// </summary>
        /// <param name="onGetData">The get-data callback.</param>
        /// <param name="onSeek">The seek callback.</param>
        /// <param name="channelCount">The channel count.</param>
        /// <param name="sampleRate">The sample rate.</param>
        /// <param name="channelMapData">The optional channel map data.</param>
        /// <param name="channelMapSize">The optional channel map size.</param>
        /// <param name="userData">The optional user data.</param>
        /// <returns>The native stream pointer.</returns>
        [DllImport("csfml-audio", CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr sfSoundStream_create(
            NativeGetDataCallback onGetData,
            NativeSeekCallback onSeek,
            uint channelCount,
            uint sampleRate,
            IntPtr channelMapData,
            UIntPtr channelMapSize,
            IntPtr userData);

        /// <summary>
        ///     Concrete SoundStream used to attach a real native stream produced with the installed CSFML ABI.
        /// </summary>
        private sealed class SoundStreamProbe : SoundStream
        {
            /// <summary>
            ///     Attaches a native stream pointer through the protected ObjectBase pointer setter.
            /// </summary>
            /// <param name="pointer">The native stream pointer.</param>
            public void AttachNativeStream(IntPtr pointer)
            {
                CPointer = pointer;
            }

            /// <summary>
            ///     Exposes the protected Initialize operation for the test.
            /// </summary>
            /// <param name="channelCount">The channel count.</param>
            /// <param name="sampleRate">The sample rate.</param>
            public void InitializeNative(uint channelCount, uint sampleRate)
            {
                Initialize(channelCount, sampleRate);
            }

            /// <summary>
            ///     Provides no managed samples; native tests use the native test callback instead.
            /// </summary>
            /// <param name="samples">The samples output.</param>
            /// <returns>False.</returns>
            public override bool OnGetData(out short[] samples)
            {
                samples = Array.Empty<short>();
                return false;
            }

            /// <summary>
            ///     Records nothing; native tests use the native test callback instead.
            /// </summary>
            /// <param name="sfmlTimeOffset">The requested offset.</param>
            public override void OnSeek(SfmlTime sfmlTimeOffset)
            {
            }
        }
    }
}
