// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:AudioReader.cs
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
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Alis.Core.Aspect.Data.Json;
using Alis.Extension.Media.FFmpeg.Audio.Models;
using Alis.Extension.Media.FFmpeg.BaseClasses;

namespace Alis.Extension.Media.FFmpeg.Audio
{
    /// <summary>
    ///     The audio reader class
    /// </summary>
    /// <seealso cref="MediaReader{Frame,Writer}" />
    /// <seealso cref="IDisposable" />
    public class AudioReader : MediaReader<AudioFrame, AudioWriter>, IDisposable
    {
        /// <summary>
        ///     The ffprobe
        /// </summary>
        internal readonly string ffmpeg;

        /// <summary>
        ///     The ffprobe
        /// </summary>
        internal readonly string ffprobe;

        /// <summary>
        ///     The loaded bit depth
        /// </summary>
        internal int loadedBitDepth = 16;

        /// <summary>
        ///     Used for reading metadata and frames from audio files.
        /// </summary>
        /// <param name="filename">Audio file path</param>
        /// <param name="ffmpegExecutable">Name or path to the ffmpeg executable</param>
        /// <param name="ffprobeExecutable">Name or path to the ffprobe executable</param>
        public AudioReader(string filename, string ffmpegExecutable = "ffmpeg", string ffprobeExecutable = "ffprobe")
        {
            if (!File.Exists(filename))
            {
                throw new FileNotFoundException($"File '{filename}' not found!");
            }

            Filename = filename;
            ffmpeg = ffmpegExecutable;
            ffprobe = ffprobeExecutable;
        }

        /// <summary>
        ///     Current sample position within the loaded audio file
        /// </summary>
        public long CurrentSampleOffset { get; private set; }

        /// <summary>
        ///     True if metadata loaded successfully
        /// </summary>
        public bool MetadataLoaded { get; private set; }

        /// <summary>
        ///     Audio metadata
        /// </summary>
        public AudioMetadata Metadata { get; private set; }

        /// <summary>
        ///     Diposes the DataStream
        /// </summary>
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        /// <summary>
        ///     Releases managed and unmanaged resources
        /// </summary>
        /// <param name="disposing">Whether to release managed resources</param>
        protected virtual void Dispose(bool disposing)
        {
            if (disposing)
            {
                DataStream?.Dispose();
            }
        }

        /// <summary>
        ///     Resolves the bit depth from the sample format if not already set.
        /// </summary>
        /// <param name="metadata">The audio metadata to update.</param>
        internal static void ResolveBitDepth(AudioMetadata metadata)
        {
            if (metadata.BitDepth != 0)
            {
                return;
            }

            if (string.IsNullOrEmpty(metadata.SampleFormat))
            {
                return;
            }

            if (metadata.SampleFormat.Contains("64"))
            {
                metadata.BitDepth = 64;
            }
            else if (metadata.SampleFormat.Contains("32"))
            {
                metadata.BitDepth = 32;
            }
            else if (metadata.SampleFormat.Contains("24"))
            {
                metadata.BitDepth = 24;
            }
            else if (metadata.SampleFormat.Contains("16"))
            {
                metadata.BitDepth = 16;
            }
            else if (metadata.SampleFormat.Contains("8"))
            {
                metadata.BitDepth = 8;
            }
        }

        /// <summary>
        ///     Load audio metadata into memory.
        /// </summary>
        public void LoadMetadata(bool ignoreStreamErrors = false) => LoadMetadataAsync(ignoreStreamErrors).Wait();

        /// <summary>
        ///     Load audio metadata into memory.
        /// </summary>
        public async Task LoadMetadataAsync(bool ignoreStreamErrors = false)
        {
            if (MetadataLoaded)
            {
                throw new InvalidOperationException("Video metadata is already loaded!");
            }

            Stream output;
            try
            {
                output = FfMpegWrapper.OpenOutput(ffprobe, $"-i \"{Filename}\" -v quiet -print_format json=c=1 -show_format -show_streams");
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException("Failed to interpret ffprobe audio metadata output! " + ex.Message, ex);
            }

            using StreamReader r = new StreamReader(output);
            string json = await r.ReadToEndAsync();
            ApplyAudioMetadataJson(json, ignoreStreamErrors);
        }

        /// <summary>
        ///     Applies a serialized ffprobe payload to the reader metadata
        /// </summary>
        /// <param name="json">The ffprobe JSON payload</param>
        /// <param name="ignoreStreamErrors">Whether stream mapping errors should be ignored</param>
        internal void ApplyAudioMetadataJson(string json, bool ignoreStreamErrors)
        {
            try
            {
                ApplyAudioMetadata(JsonNativeAot.Deserialize<AudioMetadata>(json), ignoreStreamErrors);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException("Failed to interpret ffprobe audio metadata output! " + ex.Message);
            }
        }

        /// <summary>
        ///     Applies already deserialized ffprobe metadata to the reader
        /// </summary>
        /// <param name="metadata">The deserialized metadata</param>
        /// <param name="ignoreStreamErrors">Whether stream mapping errors should be ignored</param>
        internal void ApplyAudioMetadata(AudioMetadata metadata, bool ignoreStreamErrors)
        {
            try
            {
                MediaStream audioStream = metadata.Streams.FirstOrDefault(x => x.CodecType.ToLower().Trim() == "audio");
                if (audioStream != null)
                {
                    metadata.Channels = audioStream.Channels;
                    metadata.Codec = audioStream.CodecName;
                    metadata.CodecLongName = audioStream.CodecLongName;
                    metadata.SampleFormat = audioStream.SampleFmt;

                    metadata.SampleRate = audioStream.SampleRateNumber;

                    metadata.Duration = audioStream.Duration == null ? double.Parse(metadata.Format.Duration ?? "-1", CultureInfo.InvariantCulture) : double.Parse(audioStream.Duration, CultureInfo.InvariantCulture);

                    metadata.BitRate = audioStream.BitRate == null ? -1 : int.Parse(audioStream.BitRate);

                    metadata.BitDepth = audioStream.BitsPerSample;
                    metadata.PredictedSampleCount = (int) Math.Round(metadata.Duration * metadata.SampleRate);

                    ResolveBitDepth(metadata);
                }
            }
            catch (Exception ex)
            {
                if (!ignoreStreamErrors)
                {
                    throw new InvalidDataException("Failed to parse audio stream data! " + ex.Message);
                }
            }

            MetadataLoaded = true;
            Metadata = metadata;
        }

        /// <summary>
        ///     Load the audio and prepare it for reading frames.
        /// </summary>
        /// <param name="bitDepth">frame bit rate in which the audio will be processed (16, 24, 32)</param>
        public void Load(int bitDepth = 16)
        {
            if ((bitDepth != 16) && (bitDepth != 24) && (bitDepth != 32))
            {
                throw new InvalidOperationException("Acceptable bit depths are 16, 24 and 32");
            }

            if (OpenedForReading)
            {
                throw new InvalidOperationException("Audio is already loaded!");
            }

            if (!MetadataLoaded)
            {
                throw new InvalidOperationException("Please load the audio metadata first!");
            }

            DataStream = FfMpegWrapper.OpenOutput(ffmpeg, $"-i \"{Filename}\" -f s{bitDepth}le -");
            loadedBitDepth = bitDepth;
            OpenedForReading = true;
        }

        /// <summary>
        ///     Loads the next audio frame into memory and returns it. This allocates a new frame.
        ///     Returns 'null' when there is no next frame.
        /// </summary>
        /// <returns></returns>
        public override AudioFrame NextFrame() => NextFrame(1024);

        /// <summary>
        ///     Loads the next audio frame into memory and returns it. This allocates a new frame.
        ///     Returns 'null' when there is no next frame.
        /// </summary>
        /// <param name="samples">Number of samples to read in a frame</param>
        public AudioFrame NextFrame(int samples)
        {
            AudioFrame frame = new AudioFrame(Metadata.Channels, samples, loadedBitDepth);
            return NextFrame(frame);
        }

        /// <summary>
        ///     Loads the next audio frame into memory and returns it. This allocates a new frame.
        ///     Returns 'null' when there is no next frame.
        /// </summary>
        /// <param name="frame">Existing frame to be overwritten with new frame data.</param>
        public override AudioFrame NextFrame(AudioFrame frame)
        {
            if (!OpenedForReading)
            {
                throw new InvalidOperationException("Please load the audio first!");
            }

            bool success = frame.Load(DataStream);
            if (success)
            {
                CurrentSampleOffset += frame.LoadedSamples;
            }

            return success ? frame : null;
        }
    }
}