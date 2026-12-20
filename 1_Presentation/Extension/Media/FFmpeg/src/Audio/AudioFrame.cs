// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:AudioFrame.cs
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
using System.ComponentModel;
using System.IO;
using Alis.Extension.Media.FFmpeg.BaseClasses;

namespace Alis.Extension.Media.FFmpeg.Audio
{
    /// <summary>
    ///     Audio frame containing multiple audio samples in signed PCM format with given bit depth.
    /// </summary>
    public class AudioFrame : MediaFrame
    {
        /// <summary>
        ///     Creates an empty audio frame with fixed sample count and given bit depth using signed PCM format.
        /// </summary>
        /// <param name="channels">Number of channels</param>
        /// <param name="sampleCount">Number of samples to store within this frame</param>
        /// <param name="bitDepth">Bits per sample (16, 24 or 32)</param>
        public AudioFrame(int channels, int sampleCount = 1024, int bitDepth = 16) : base(GetFrameSize(channels, sampleCount, bitDepth))
        {
            Channels = channels;
            SampleCount = sampleCount;
            BytesPerSample = bitDepth / 8;
        }

        /// <summary>
        ///     Computes and validates the audio frame size in bytes.
        /// </summary>
        private static int GetFrameSize(int channels, int sampleCount, int bitDepth)
        {
            if ((bitDepth != 16) && (bitDepth != 24) && (bitDepth != 32))
            {
                throw new InvalidOperationException("Acceptable bit depths are 16, 24 and 32");
            }

            if (channels <= 0)
            {
                throw new InvalidDataException("Channel count has to be bigger than 0!");
            }

            if (sampleCount <= 0)
            {
                throw new InvalidDataException("Sample count has to be bigger than 0!");
            }

            return sampleCount * channels * (bitDepth / 8);
        }

        /// <summary>
        ///     Number of channels
        /// </summary>
        public int Channels { get; }

        /// <summary>
        ///     Number of audio samples this frame can contain
        /// </summary>
        public int SampleCount { get; }

        /// <summary>
        ///     Bit depth (Bytes per sample)
        /// </summary>
        public int BytesPerSample { get; }

        /// <summary>
        ///     Number of loaded audio samples when calling Load()
        /// </summary>
        public int LoadedSamples { get; private set; }

        /// <summary>
        ///     Loads audio samples from stream.
        /// </summary>
        /// <param name="str">Stream containing raw audio samples in signed PCM format</param>
        public override bool Load(Stream stream)
        {
            int totalRead = LoadRawData(stream);
            if (totalRead < 0)
            {
                return false;
            }

            LoadedSamples = totalRead / (BytesPerSample * Channels);
            return true;
        }

        /// <summary>
        ///     Returns part of array that contains the sample value
        /// </summary>
        /// <param name="index">Sample index</param>
        /// <param name="channel">Channel index</param>
        public byte[] GetSample(int index, int channel)
        {
            ReadOnlySpan<byte> source = GetSampleSpan(index, channel);
            byte[] sample = new byte[source.Length];
            source.CopyTo(sample);
            return sample;
        }

        /// <summary>
        ///     Gets a read-only span over the requested audio sample.
        /// </summary>
        /// <param name="index">The sample index.</param>
        /// <param name="channel">The channel index.</param>
        /// <returns>A read-only span over the raw sample bytes.</returns>
        [EditorBrowsable(EditorBrowsableState.Advanced)]
        public ReadOnlySpan<byte> GetSampleSpan(int index, int channel)
        {
            int i = (index * Channels + channel) * BytesPerSample;
            return new ReadOnlySpan<byte>(RawData, i, BytesPerSample);
        }

        /// <summary>
        ///     Copies the requested audio sample into the supplied destination span.
        /// </summary>
        /// <param name="index">The sample index.</param>
        /// <param name="channel">The channel index.</param>
        /// <param name="destination">The destination span for raw sample bytes.</param>
        [EditorBrowsable(EditorBrowsableState.Advanced)]
        public void GetSample(int index, int channel, Span<byte> destination)
        {
            GetSampleSpan(index, channel).CopyTo(destination);
        }
    }
}