// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:OpenAL.cs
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
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

namespace Alis.Core.Audio.Players
{
    /// <summary>
    ///     The open al class
    /// </summary>
    internal static class OpenAl
    {
        /// <summary>
        ///     Alcs the open device using the specified devicename
        /// </summary>
        /// <param name="devicename">The name of the device to open, or null for the default device.</param>
        /// <returns>A handle to the opened device, or IntPtr.Zero if the device could not be opened.</returns>
        [ExcludeFromCodeCoverage]
        [DllImport("openal32", EntryPoint = "alcOpenDevice")]
        public static extern IntPtr alcOpenDevice(string devicename);

        /// <summary>
        ///     Alcs the create context using the specified device
        /// </summary>
        /// <param name="device">The handle to the OpenAL device.</param>
        /// <param name="attrlist">A pointer to the attribute list, or IntPtr.Zero for default attributes.</param>
        /// <returns>A handle to the created context, or IntPtr.Zero if the context could not be created.</returns>
        [ExcludeFromCodeCoverage]
        [DllImport("openal32", EntryPoint = "alcCreateContext")]
        public static extern IntPtr alcCreateContext(IntPtr device, IntPtr attrlist);

        /// <summary>
        ///     Alcs the make context current using the specified context
        /// </summary>
        /// <param name="context">The handle to the context to make current.</param>
        /// <returns>True if the context was successfully made current; otherwise false.</returns>
        [ExcludeFromCodeCoverage]
        [DllImport("openal32", EntryPoint = "alcMakeContextCurrent")]
        public static extern bool alcMakeContextCurrent(IntPtr context);

        /// <summary>
        ///     Alcs the close device using the specified device
        /// </summary>
        /// <param name="device">The handle to the device to close.</param>
        /// <returns>True if the device was successfully closed; otherwise false.</returns>
        [ExcludeFromCodeCoverage]
        [DllImport("openal32", EntryPoint = "alcCloseDevice")]
        public static extern bool alcCloseDevice(IntPtr device);

        /// <summary>
        ///     Als the gen sources using the specified n
        /// </summary>
        /// <param name="n">The number of sources to generate.</param>
        /// <param name="sources">The generated source handles.</param>
        [ExcludeFromCodeCoverage]
        [DllImport("openal32", EntryPoint = "alGenSources")]
        public static extern void alGenSources(int n, out uint sources);

        /// <summary>
        ///     Als the delete sources using the specified n
        /// </summary>
        /// <param name="n">The number of sources to delete.</param>
        /// <param name="sources">A reference to the source handles to delete.</param>
        [ExcludeFromCodeCoverage]
        [DllImport("openal32", EntryPoint = "alDeleteSources")]
        public static extern void alDeleteSources(int n, ref uint sources);

        /// <summary>
        ///     Als the source play using the specified source
        /// </summary>
        /// <param name="source">The handle of the source to play.</param>
        [ExcludeFromCodeCoverage]
        [DllImport("openal32", EntryPoint = "alSourcePlay")]
        public static extern void alSourcePlay(uint source);

        /// <summary>
        ///     Als the source stop using the specified source
        /// </summary>
        /// <param name="source">The handle of the source to stop.</param>
        [ExcludeFromCodeCoverage]
        [DllImport("openal32", EntryPoint = "alSourceStop")]
        public static extern void alSourceStop(uint source);

        /// <summary>
        ///     Als the gen buffers using the specified n
        /// </summary>
        /// <param name="n">The number of buffers to generate.</param>
        /// <param name="buffers">The generated buffer handles.</param>
        [ExcludeFromCodeCoverage]
        [DllImport("openal32", EntryPoint = "alGenBuffers")]
        public static extern void alGenBuffers(int n, out uint buffers);

        /// <summary>
        ///     Als the delete buffers using the specified n
        /// </summary>
        /// <param name="n">The number of buffers to delete.</param>
        /// <param name="buffers">A reference to the buffer handles to delete.</param>
        [ExcludeFromCodeCoverage]
        [DllImport("openal32", EntryPoint = "alDeleteBuffers")]
        public static extern void alDeleteBuffers(int n, ref uint buffers);

        /// <summary>
        ///     Als the buffer data using the specified buffer
        /// </summary>
        /// <param name="buffer">The handle of the buffer to fill.</param>
        /// <param name="format">The OpenAL format (e.g. AL_FORMAT_MONO16).</param>
        /// <param name="data">A pointer to the audio data.</param>
        /// <param name="size">The size of the audio data in bytes.</param>
        /// <param name="freq">The frequency (sample rate) of the audio data.</param>
        [ExcludeFromCodeCoverage]
        [DllImport("openal32", EntryPoint = "alBufferData")]
        public static extern void alBufferData(uint buffer, int format, IntPtr data, int size, int freq);

        /// <summary>
        ///     Als the sourcei using the specified source
        /// </summary>
        /// <param name="source">The handle of the source to configure.</param>
        /// <param name="param">The parameter identifier to set.</param>
        /// <param name="value">The integer value to assign to the parameter.</param>
        [ExcludeFromCodeCoverage]
        [DllImport("openal32", EntryPoint = "alSourcei")]
        public static extern void alSourcei(uint source, int param, int value);

        /// <summary>
        ///     Als the source queue buffers using the specified source
        /// </summary>
        /// <param name="source">The handle of the source to queue buffers on.</param>
        /// <param name="nb">The number of buffers to queue.</param>
        /// <param name="buffers">A reference to the buffer handles to queue.</param>
        [ExcludeFromCodeCoverage]
        [DllImport("openal32", EntryPoint = "alSourceQueueBuffers")]
        public static extern void alSourceQueueBuffers(uint source, int nb, ref uint buffers);

        /// <summary>
        ///     Sets a floating-point source parameter such as gain.
        /// </summary>
        /// <param name="source">Source handle.</param>
        /// <param name="param">OpenAL parameter identifier.</param>
        /// <param name="value">Value to assign.</param>
        [ExcludeFromCodeCoverage]
        [DllImport("openal32", EntryPoint = "alSourcef")]
        public static extern void alSourcef(uint source, int param, float value);

        /// <summary>
        ///     Sets a source gain from a 0..100 percent value. Implemented by the web
        ///     bridge as an integer-signature P/Invoke to stay compatible with the
        ///     interpreter-to-native trampoline table.
        /// </summary>
        /// <param name="source">Source handle.</param>
        /// <param name="percent">Gain percentage (clamped to 0..100).</param>
        [ExcludeFromCodeCoverage]
        [DllImport("openal32", EntryPoint = "alisSetSourceGain")]
        public static extern void alisSetSourceGain(uint source, int percent);

        /// <summary>
        ///     Pauses a source without resetting its playback offset.
        /// </summary>
        /// <param name="source">Source handle.</param>
        [ExcludeFromCodeCoverage]
        [DllImport("openal32", EntryPoint = "alSourcePause")]
        public static extern void alSourcePause(uint source);

        /// <summary>
        ///     Reads an integer source parameter such as the playback state.
        /// </summary>
        /// <param name="source">Source handle.</param>
        /// <param name="param">OpenAL parameter identifier.</param>
        /// <param name="value">Receives the parameter value.</param>
        [ExcludeFromCodeCoverage]
        [DllImport("openal32", EntryPoint = "alGetSourcei")]
        public static extern void alGetSourcei(uint source, int param, out int value);
    }
}