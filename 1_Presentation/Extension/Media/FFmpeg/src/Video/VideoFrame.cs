// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:VideoFrame.cs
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
using Alis.Core.Aspect.Logging;
using Alis.Extension.Media.FFmpeg.BaseClasses;

namespace Alis.Extension.Media.FFmpeg.Video
{
    /// <summary>
    ///     Video frame containing pixel data in RGB24 format.
    /// </summary>
    public class VideoFrame : MediaFrame
    {
        /// <summary>
        ///     Creates an empty video frame with given dimensions using the RGB24 pixel format.
        /// </summary>
        /// <param name="w">Width in pixels</param>
        /// <param name="h">Height in pixels</param>
        public VideoFrame(int w, int h) : base(GetFrameSize(w, h))
        {
            Width = w;
            Height = h;
        }

        /// <summary>
        ///     Computes and validates the video frame size in bytes.
        /// </summary>
        private static int GetFrameSize(int w, int h)
        {
            if (w <= 0 || h <= 0)
            {
                throw new InvalidDataException("Video frame dimensions have to be bigger than 0 pixels!");
            }

            return w * h * 3;
        }

        /// <summary>
        ///     Video width in pixels
        /// </summary>
        public int Width { get; }

        /// <summary>
        ///     Video height in pixels
        /// </summary>
        public int Height { get; }

        /// <summary>
        ///     Saves the output
        /// </summary>
        /// <param name="output">The output</param>
        /// <param name="encoder">The encoder</param>
        /// <param name="extraParameters">The extra parameters</param>
        /// <param name="ffmpegExecutable">The ffmpeg executable</param>
        public void Save(string output, string encoder = "png", string extraParameters = "",
            string ffmpegExecutable = "ffmpeg")
        {
            if (File.Exists(output))
            {
                File.Delete(output);
            }

            using (Stream inp = FfMpegWrapper.OpenInput(ffmpegExecutable,
                       $"-f rawvideo -video_size {Width}:{Height} -pixel_format rgb24 -i - " +
                       $"-c:v {encoder} {extraParameters} -f image2pipe \"{output}\"",
                       out _))
            {
                Logger.Info("Saving frame...");
                byte[] data = RawData;
                Logger.Info($"Writing Length {data.Length} bytes to ffmpeg...");
                inp.Write(data, 0, data.Length);
            }
        }

        /// <summary>
        ///     Gets the pixels using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="length">The length</param>
        /// <returns>The pixels</returns>
        public byte[] GetPixels(int x, int y, int length = 1)
        {
            ReadOnlySpan<byte> source = GetPixelsSpan(x, y, length);
            byte[] pixels = new byte[source.Length];
            source.CopyTo(pixels);
            return pixels;
        }

        /// <summary>
        ///     Gets a read-only span over the requested pixel range.
        /// </summary>
        /// <param name="x">The starting x coordinate.</param>
        /// <param name="y">The starting y coordinate.</param>
        /// <param name="length">The pixel count.</param>
        /// <returns>A read-only span over the raw RGB pixel bytes.</returns>
        [EditorBrowsable(EditorBrowsableState.Advanced)]
        public ReadOnlySpan<byte> GetPixelsSpan(int x, int y, int length = 1)
        {
            int index = (x + y * Width) * 3;
            if (index < 0 || length < 0 || index > RawData.Length || length * 3 > RawData.Length - index)
            {
                throw new ArgumentException("Source array was not long enough.", nameof(length));
            }

            return new ReadOnlySpan<byte>(RawData, index, length * 3);
        }

        /// <summary>
        ///     Copies the requested pixel range into the supplied destination span.
        /// </summary>
        /// <param name="x">The starting x coordinate.</param>
        /// <param name="y">The starting y coordinate.</param>
        /// <param name="length">The pixel count.</param>
        /// <param name="destination">The destination span for raw RGB pixel bytes.</param>
        [EditorBrowsable(EditorBrowsableState.Advanced)]
        public void GetPixels(int x, int y, int length, Span<byte> destination)
        {
            GetPixelsSpan(x, y, length).CopyTo(destination);
        }
    }
}