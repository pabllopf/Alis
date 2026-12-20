// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:BrowserPlayer.cs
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
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using Alis.Core.Aspect.Memory;
using Alis.Core.Audio.Interfaces;

namespace Alis.Core.Audio.Players
{
    /// <summary>
    ///     The browser player class
    /// </summary>
    /// <seealso cref="IPlayer" />
    internal class BrowserPlayer : IPlayer
    {
        /// <summary>
        ///     The buffer
        /// </summary>
        internal readonly uint _buffer;

        /// <summary>
        ///     The source
        /// </summary>
        internal readonly uint _source;

        /// <summary>
        ///     The paused
        /// </summary>
        private bool _paused;

        /// <summary>
        ///     The playing
        /// </summary>
        private bool _playing;

        /// <summary>
        ///     Initializes a new instance of the <see cref="BrowserPlayer" /> class
        /// </summary>
        /// <exception cref="InvalidOperationException">No se pudo abrir el dispositivo OpenAL</exception>
        /// <exception cref="InvalidOperationException">No se pudo activar el contexto OpenAL</exception>
        /// <exception cref="InvalidOperationException">No se pudo crear el contexto OpenAL</exception>
        [ExcludeFromCodeCoverage]
        public BrowserPlayer()
        {
            Console.WriteLine("[BrowserPlayer] Inicializando OpenAL...");
            IntPtr device = OpenAl.alcOpenDevice(null);
            Console.WriteLine($"[BrowserPlayer] Dispositivo OpenAL: {device}");
            if (device == IntPtr.Zero)
            {
                throw new InvalidOperationException("No se pudo abrir el dispositivo OpenAL");
            }

            IntPtr context = OpenAl.alcCreateContext(device, IntPtr.Zero);
            Console.WriteLine($"[BrowserPlayer] Contexto OpenAL: {context}");
            if (context == IntPtr.Zero)
            {
                throw new InvalidOperationException("No se pudo crear el contexto OpenAL");
            }

            if (!OpenAl.alcMakeContextCurrent(context))
            {
                throw new InvalidOperationException("No se pudo activar el contexto OpenAL");
            }

            OpenAl.alGenSources(1, out _source);
            Console.WriteLine($"[BrowserPlayer] Source generado: {_source}");
            OpenAl.alGenBuffers(1, out _buffer);
            Console.WriteLine($"[BrowserPlayer] Buffer generado: {_buffer}");
        }

        /// <summary>
        ///     Gets the value of the playing
        /// </summary>
        public bool Playing => _playing;

        /// <summary>
        ///     Gets the value of the paused
        /// </summary>
        public bool Paused => _paused;

        /// <summary>
        ///     Occurs when playback is finished
        /// </summary>
        public event EventHandler PlaybackFinished;

        /// <summary>
        ///     Plays the file name
        /// </summary>
        /// <param name="fileName">The file name</param>
        /// <exception cref="FileNotFoundException">Thrown when the specified audio file cannot be found.</exception>
        /// <exception cref="Exception">Formato WAV no soportado</exception>
        public async Task Play(string fileName)
        {
            Console.WriteLine($"[BrowserPlayer] Play: {fileName}");
            byte[] wavData;
            using (MemoryStream stream = AssetRegistry.GetResourceMemoryStreamByName(fileName))
            {
                wavData = new byte[stream.Length];
                int totalBytesRead = 0;
                while (totalBytesRead < wavData.Length)
                {
                    int bytesRead = await stream.ReadAsync(wavData, totalBytesRead, wavData.Length - totalBytesRead);
                    totalBytesRead += bytesRead;
                }

                Console.WriteLine($"[BrowserPlayer] Tamaño del recurso: {wavData.Length}");
            }

            int dataOffset, dataSize, freq, format;
            if (!TryParseWav(wavData.AsSpan(), out dataOffset, out dataSize, out freq, out format))
            {
                Console.WriteLine("[BrowserPlayer] Formato WAV no soportado");
                throw new InvalidOperationException("Formato WAV no soportado");
            }

            Console.WriteLine($"[BrowserPlayer] WAV: offset={dataOffset}, size={dataSize}, freq={freq}, format={format}");
            GCHandle handle = GCHandle.Alloc(wavData, GCHandleType.Pinned);
            try
            {
                IntPtr dataPtr = IntPtr.Add(handle.AddrOfPinnedObject(), dataOffset);
                OpenAl.alBufferData(_buffer, format, dataPtr, dataSize, freq);
                Console.WriteLine("[BrowserPlayer] alBufferData ejecutado");
                OpenAl.alSourcei(_source, 0x1009 /* AL_BUFFER */, (int) _buffer);
                Console.WriteLine("[BrowserPlayer] alSourcei ejecutado");
                OpenAl.alSourcePlay(_source);
                Console.WriteLine("[BrowserPlayer] alSourcePlay ejecutado");
                _playing = true;
                _paused = false;
            }
            finally
            {
                handle.Free();
                PlaybackFinished?.Invoke(this, EventArgs.Empty);
            }
        }

        /// <summary>
        ///     Plays the loop using the specified file name
        /// </summary>
        /// <param name="fileName">The file name</param>
        /// <param name="loop">The loop</param>
        public Task PlayLoop(string fileName, bool loop) =>
            Play(fileName);

        /// <summary>
        ///     Pauses this instance
        /// </summary>
        public Task Pause()
        {
            OpenAl.alSourceStop(_source);
            _paused = true;
            _playing = false;
            return Task.CompletedTask;
        }

        /// <summary>
        ///     Resumes this instance
        /// </summary>
        public Task Resume()
        {
            OpenAl.alSourcePlay(_source);
            _paused = false;
            _playing = true;
            return Task.CompletedTask;
        }

        /// <summary>
        ///     Stops this instance
        /// </summary>
        public Task Stop()
        {
            OpenAl.alSourceStop(_source);
            _playing = false;
            _paused = false;
            return Task.CompletedTask;
        }

        /// <summary>
        ///     Sets the volume using the specified percent
        /// </summary>
        /// <param name="percent">The percent</param>
        public Task SetVolume(byte percent) =>
            Task.CompletedTask;

        /// <summary>
        ///     Tries the parse wav using the specified wav
        /// </summary>
        /// <param name="wav">The wav</param>
        /// <param name="dataOffset">The data offset</param>
        /// <param name="dataSize">The data size</param>
        /// <param name="freq">The freq</param>
        /// <param name="format">The format</param>
        /// <returns>The bool</returns>
        internal static bool TryParseWav(byte[] wav, out int dataOffset, out int dataSize, out int freq, out int format)
        {
            if (wav is null)
            {
                throw new ArgumentNullException(nameof(wav));
            }

            return TryParseWav(wav.AsSpan(), out dataOffset, out dataSize, out freq, out format);
        }

        /// <summary>
        ///     Tries the parse wav using the specified wav span.
        /// </summary>
        /// <param name="wav">The wav data.</param>
        /// <param name="dataOffset">The data offset.</param>
        /// <param name="dataSize">The data size.</param>
        /// <param name="freq">The frequency.</param>
        /// <param name="format">The OpenAL format.</param>
        /// <returns>True when the span is a supported PCM WAV, otherwise false.</returns>
        [EditorBrowsable(EditorBrowsableState.Advanced)]
        internal static bool TryParseWav(ReadOnlySpan<byte> wav, out int dataOffset, out int dataSize, out int freq, out int format)
        {
            dataOffset = 0;
            dataSize = 0;
            freq = 0;
            format = 0;
            if (wav.Length < 44)
            {
                Console.WriteLine($"[WAV] Archivo demasiado pequeño: {wav.Length} bytes");
                return false;
            }

            if (wav[0] != 'R' || wav[1] != 'I' || wav[2] != 'F' || wav[3] != 'F')
            {
                Console.WriteLine("[WAV] No es un archivo RIFF");
                return false;
            }

            if (wav[8] != 'W' || wav[9] != 'A' || wav[10] != 'V' || wav[11] != 'E')
            {
                Console.WriteLine("[WAV] No es un archivo WAVE");
                return false;
            }

            int fmtPos = 12;
            int fmtSize = FindFmtChunk(wav, ref fmtPos);
            if (fmtSize == 0)
            {
                Console.WriteLine("[WAV] No se encontró chunk 'fmt '");
                return false;
            }

            int audioFormat = ReadInt16LittleEndian(wav, fmtPos + 8);
            int channels = ReadInt16LittleEndian(wav, fmtPos + 10);
            freq = ReadInt32LittleEndian(wav, fmtPos + 12);
            int byteRate = ReadInt32LittleEndian(wav, fmtPos + 16);
            int blockAlign = ReadInt16LittleEndian(wav, fmtPos + 20);
            int bits = ReadInt16LittleEndian(wav, fmtPos + 22);
            int extraSize = fmtSize > 16 ? ReadInt16LittleEndian(wav, fmtPos + 24) : 0;
            Console.WriteLine($"[WAV] audioFormat: {audioFormat}, Canales: {channels}, Frecuencia: {freq}, Bits: {bits}, ByteRate: {byteRate}, BlockAlign: {blockAlign}, ExtraSize: {extraSize}");
            if (audioFormat != 1)
            {
                Console.WriteLine($"[WAV] Formato comprimido no soportado: {audioFormat} (solo PCM=1)");
                Console.WriteLine("[WAV] SUGERENCIA: Convierte el archivo WAV a PCM 16 bits usando Audacity, ffmpeg o sox.");
                return false;
            }

            int pos = fmtPos + 8 + fmtSize;
            FindDataChunk(wav, ref pos, out dataOffset, out dataSize);
            if (dataOffset == 0 || dataSize == 0)
            {
                Console.WriteLine("[WAV] No se encontró chunk 'data'");
                return false;
            }

            if (!TryGetFormat(bits, channels, out format))
            {
                return false;
            }

            Console.WriteLine($"[WAV] dataOffset={dataOffset}, dataSize={dataSize}, format={format}");
            return true;
        }

        /// <summary>
        ///     Determines the OpenAL format based on bits per sample and channel count.
        /// </summary>
        internal static int FindFmtChunk(byte[] wav, ref int fmtPos)
        {
            if (wav is null)
            {
                throw new ArgumentNullException(nameof(wav));
            }

            return FindFmtChunk(wav.AsSpan(), ref fmtPos);
        }

        /// <summary>
        ///     Finds the fmt chunk using the specified wav span.
        /// </summary>
        /// <param name="wav">The wav data.</param>
        /// <param name="fmtPos">The current scan position.</param>
        /// <returns>The fmt chunk size, or zero when not found.</returns>
        [EditorBrowsable(EditorBrowsableState.Advanced)]
        internal static int FindFmtChunk(ReadOnlySpan<byte> wav, ref int fmtPos)
        {
            while (fmtPos < wav.Length - 8)
            {
                int chunkSize = ReadInt32LittleEndian(wav, fmtPos + 4);
                if (ChunkEquals(wav, fmtPos, (byte) 'f', (byte) 'm', (byte) 't', (byte) ' '))
                {
                    return chunkSize;
                }

                fmtPos += 8 + chunkSize;
            }

            return 0;
        }

        /// <summary>
        /// Finds the data chunk using the specified wav
        /// </summary>
        /// <param name="wav">The wav</param>
        /// <param name="pos">The pos</param>
        /// <param name="dataOffset">The data offset</param>
        /// <param name="dataSize">The data size</param>
        internal static void FindDataChunk(byte[] wav, ref int pos, out int dataOffset, out int dataSize)
        {
            if (wav is null)
            {
                throw new ArgumentNullException(nameof(wav));
            }

            FindDataChunk(wav.AsSpan(), ref pos, out dataOffset, out dataSize);
        }

        /// <summary>
        ///     Finds the data chunk using the specified wav span.
        /// </summary>
        /// <param name="wav">The wav data.</param>
        /// <param name="pos">The current scan position.</param>
        /// <param name="dataOffset">The data offset.</param>
        /// <param name="dataSize">The data size.</param>
        [EditorBrowsable(EditorBrowsableState.Advanced)]
        internal static void FindDataChunk(ReadOnlySpan<byte> wav, ref int pos, out int dataOffset, out int dataSize)
        {
            dataOffset = 0;
            dataSize = 0;
            while (pos < wav.Length - 8)
            {
                int chunkSize = ReadInt32LittleEndian(wav, pos + 4);
                if (ChunkEquals(wav, pos, (byte) 'd', (byte) 'a', (byte) 't', (byte) 'a'))
                {
                    dataOffset = pos + 8;
                    dataSize = chunkSize;
                    break;
                }

                pos += 8 + chunkSize;
            }
        }

        /// <summary>
        ///     Compares four ASCII bytes at the specified offset with the expected chunk identifier.
        /// </summary>
        /// <param name="wav">The wav data.</param>
        /// <param name="offset">The chunk offset.</param>
        /// <param name="b0">The first expected byte.</param>
        /// <param name="b1">The second expected byte.</param>
        /// <param name="b2">The third expected byte.</param>
        /// <param name="b3">The fourth expected byte.</param>
        /// <returns>True when the chunk identifier matches.</returns>
        private static bool ChunkEquals(ReadOnlySpan<byte> wav, int offset, byte b0, byte b1, byte b2, byte b3)
            => wav[offset] == b0 && wav[offset + 1] == b1 && wav[offset + 2] == b2 && wav[offset + 3] == b3;

        /// <summary>
        ///     Reads a little-endian 16-bit signed integer from the supplied span.
        /// </summary>
        /// <param name="data">The source data.</param>
        /// <param name="offset">The byte offset.</param>
        /// <returns>The decoded value.</returns>
        private static short ReadInt16LittleEndian(ReadOnlySpan<byte> data, int offset)
            => (short) (data[offset] | (data[offset + 1] << 8));

        /// <summary>
        ///     Reads a little-endian 32-bit signed integer from the supplied span.
        /// </summary>
        /// <param name="data">The source data.</param>
        /// <param name="offset">The byte offset.</param>
        /// <returns>The decoded value.</returns>
        private static int ReadInt32LittleEndian(ReadOnlySpan<byte> data, int offset)
            => data[offset] | (data[offset + 1] << 8) | (data[offset + 2] << 16) | (data[offset + 3] << 24);

        /// <summary>
        /// Tries the get format using the specified bits
        /// </summary>
        /// <param name="bits">The bits</param>
        /// <param name="channels">The channels</param>
        /// <param name="format">The format</param>
        /// <returns>The bool</returns>
        internal static bool TryGetFormat(int bits, int channels, out int format)
        {
            format = 0;
            if (bits == 16)
            {
                if (channels == 1)
                {
                    format = 0x1101; // AL_FORMAT_MONO16
                    return true;
                }

                if (channels == 2)
                {
                    format = 0x1103; // AL_FORMAT_STEREO16
                    return true;
                }

                Console.WriteLine($"[WAV] Canales no soportados: {channels}");
                return false;
            }

            if (bits == 8)
            {
                if (channels == 1)
                {
                    format = 0x1100; // AL_FORMAT_MONO8
                    return true;
                }

                if (channels == 2)
                {
                    format = 0x1102; // AL_FORMAT_STEREO8
                    return true;
                }

                Console.WriteLine($"[WAV] Canales no soportados: {channels}");
                return false;
            }

            Console.WriteLine($"[WAV] Bits no soportados: {bits}");
            Console.WriteLine("[WAV] SUGERENCIA: Convierte el archivo WAV a PCM 16 bits usando Audacity, ffmpeg o sox.");
            return false;
        }
    }
}