// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:VideoFormat.cs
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
using Alis.Core.Aspect.Data.Json;
using Alis.Extension.Media.FFmpeg.BaseClasses;

namespace Alis.Extension.Media.FFmpeg.Video.Models
{
    /// <summary>
    ///     The video format class
    /// </summary>
    [Serializable]
    public partial class VideoFormat : MediaFormat
    {
        /// <summary>
        ///     Initializes a new instance of the <see cref="VideoFormat" /> class
        /// </summary>
        public VideoFormat() : this(string.Empty, 0, 0, string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, 0, new VideoFormatTags())
        {
        }

        /// <summary>
        ///     Initializes a new instance of the <see cref="VideoFormat" /> class
        /// </summary>
        /// <param name="filename">The filename</param>
        /// <param name="nbStreams">The nb streams</param>
        /// <param name="nbPrograms">The nb programs</param>
        /// <param name="formatName">The format name</param>
        /// <param name="formatLongName">The format long name</param>
        /// <param name="startTime">The start time</param>
        /// <param name="duration">The duration</param>
        /// <param name="size">The size</param>
        /// <param name="bitRate">The bit rate</param>
        /// <param name="probeScore">The probe score</param>
        /// <param name="tags">The tags</param>
        public VideoFormat(string filename, long nbStreams, long nbPrograms, string formatName, string formatLongName, string startTime, string duration, string size, string bitRate, long probeScore, VideoFormatTags tags)
        {
            Filename = filename;
            NbStreams = nbStreams;
            NbPrograms = nbPrograms;
            FormatName = formatName;
            FormatLongName = formatLongName;
            StartTime = startTime;
            Duration = duration;
            Size = size;
            BitRate = bitRate;
            ProbeScore = probeScore;
            Tags = tags;
        }











        /// <summary>
        ///     Gets or sets the value of the tags
        /// </summary>
        [JsonNativePropertyName("tags")]
        public VideoFormatTags Tags { get; set; }
    }
}