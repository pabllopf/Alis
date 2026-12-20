// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:MediaFrame.cs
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

namespace Alis.Extension.Media.FFmpeg.BaseClasses
{
    /// <summary>
    ///     Base class for media frames backed by a fixed size raw buffer.
    /// </summary>
    public abstract class MediaFrame : IDisposable, IMediaFrame
    {
        /// <summary>
        ///     The expected frame size in bytes.
        /// </summary>
        internal readonly int size;

        /// <summary>
        ///     The frame buffer.
        /// </summary>
        private byte[] frameBuffer;

        /// <summary>
        ///     Initializes a new instance of the <see cref="MediaFrame" /> class.
        /// </summary>
        /// <param name="size">The frame size in bytes.</param>
        protected MediaFrame(int size)
        {
            this.size = size;
            frameBuffer = new byte[size];
            RawData = frameBuffer;
        }

        /// <summary>
        ///     Raw frame data.
        /// </summary>
        public byte[] RawData { get; private set; }

        /// <summary>
        ///     Gets a read-only span over the raw frame data.
        /// </summary>
        [EditorBrowsable(EditorBrowsableState.Advanced)]
        public ReadOnlySpan<byte> RawDataSpan => RawData;

        /// <summary>
        ///     Clears the frame buffer.
        /// </summary>
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        /// <summary>
        ///     Releases managed and unmanaged resources.
        /// </summary>
        /// <param name="disposing">Whether to release managed resources.</param>
        protected virtual void Dispose(bool disposing)
        {
            if (disposing)
            {
                frameBuffer = null;
            }
        }

        /// <summary>
        ///     Loads raw frame data from a stream.
        /// </summary>
        /// <param name="stream">Stream containing raw frame data.</param>
        /// <returns>True when data was loaded.</returns>
        public virtual bool Load(Stream stream) => LoadRawData(stream) >= 0;

        /// <summary>
        ///     Reads raw data into the frame buffer and returns the number of bytes read, or -1 when the stream was empty.
        /// </summary>
        /// <param name="stream">Stream containing raw frame data.</param>
        /// <returns>The number of bytes read, or -1 when nothing could be read.</returns>
        protected int LoadRawData(Stream stream)
        {
            int totalRead = 0;

            while (totalRead < size)
            {
                int r = stream.Read(frameBuffer, totalRead, size - totalRead);
                if (r <= 0)
                {
                    if (totalRead == 0)
                    {
                        return -1;
                    }

                    break;
                }

                totalRead += r;
            }

            if (RawData.Length != totalRead)
            {
                byte[] newRawData = new byte[totalRead];
                Array.Copy(frameBuffer, 0, newRawData, 0, totalRead);
                RawData = newRawData;
            }

            return totalRead;
        }
    }
}
