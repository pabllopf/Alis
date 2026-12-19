// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:MediaProcessOperations.cs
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
using System.Diagnostics;
using System.IO;
using System.Threading;

namespace Alis.Extension.Media.FFmpeg.BaseClasses
{
    /// <summary>
    ///     Shared process lifecycle operations for media writers and players.
    /// </summary>
    internal static class MediaProcessOperations
    {
        /// <summary>
        ///     Opens the FFmpeg process input/output streams for writing.
        /// </summary>
        internal static (Stream InputDataStream, Stream OutputDataStream, Process Process, CancellationTokenSource Cancellation) OpenWrite(
            bool openedForWriting,
            bool useFilename,
            string filename,
            string command,
            string ffmpegExecutable,
            bool showFFmpegOutput,
            Stream destinationStream)
        {
            if (openedForWriting)
            {
                throw new InvalidOperationException("File was already opened for writing!");
            }

            if (useFilename)
            {
                if (File.Exists(filename))
                {
                    File.Delete(filename);
                }

                Stream input = FfMpegWrapper.OpenInput(ffmpegExecutable, $"{command} \"{filename}\"", out Process process,
                    showFFmpegOutput);
                return (input, null, process, null);
            }

            CancellationTokenSource cancellation = new CancellationTokenSource();
            (Stream inputStream, Stream outputStream) =
                FfMpegWrapper.Open(ffmpegExecutable, $"{command} -", out Process ffmpegProcess, showFFmpegOutput);
            _ = outputStream.CopyToAsync(destinationStream, 81920, cancellation.Token);
            return (inputStream, outputStream, ffmpegProcess, cancellation);
        }

        /// <summary>
        ///     Closes the FFmpeg process opened for writing.
        /// </summary>
        internal static void CloseWrite(Stream inputDataStream, Process process, CancellationTokenSource cancellation,
            bool useFilename, Stream outputDataStream)
        {
            inputDataStream?.Dispose();

            if (process != null && !process.WaitForExit(5000))
            {
                if (!process.HasExited)
                {
                    process.Kill();
                }

                process.WaitForExit();
            }

            cancellation?.Cancel();

            if (!useFilename)
            {
                outputDataStream?.Dispose();
            }
        }

        /// <summary>
        ///     Disposes writer resources.
        /// </summary>
        internal static void Dispose(bool disposing, bool openedForWriting, Action closeWrite, Stream destinationStream,
            CancellationTokenSource cancellation)
        {
            if (disposing)
            {
                if (openedForWriting)
                {
                    closeWrite();
                }

                destinationStream?.Dispose();
                cancellation?.Dispose();
            }
        }

        /// <summary>
        ///     Disposes player resources.
        /// </summary>
        internal static void DisposePlayer(bool disposing, bool openedForWriting, Action closeWrite, ref Process process)
        {
            if (!disposing)
            {
                return;
            }

            if (openedForWriting)
            {
                closeWrite();
            }
            else if (process != null && !process.HasExited)
            {
                process.Kill();
            }
        }

        /// <summary>
        ///     Plays media in the background and returns the player process.
        /// </summary>
        internal static Process PlayInBackground(
            bool openedForWriting,
            string filename,
            string ffplayExecutable,
            string extraInputParameters,
            bool showWindow,
            bool runPureBackground,
            Process currentProcess,
            Action<Process> setProcess,
            string alreadyOpenedMessage)
        {
            if (!runPureBackground && openedForWriting)
            {
                throw new InvalidOperationException(alreadyOpenedMessage);
            }

            if (string.IsNullOrEmpty(filename))
            {
                throw new InvalidOperationException("No filename was specified!");
            }

            FfMpegWrapper.OpenOutput(ffplayExecutable,
                $"{extraInputParameters} -i \"{filename}\"" + (showWindow ? "" : " -nodisp"), out Process process);
            if (!runPureBackground)
            {
                setProcess(process);
                return process;
            }

            return currentProcess;
        }

        /// <summary>
        ///     Closes the ffplay process.
        /// </summary>
        internal static void ClosePlayer(Process process, Stream inputDataStream)
        {
            if (process != null && !process.HasExited)
            {
                process.Kill();
            }

            process?.WaitForExit();
            inputDataStream?.Dispose();
        }
    }
}
