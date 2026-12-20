// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:MediaWriter.cs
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
using Alis.Extension.Media.FFmpeg.Encoding;

namespace Alis.Extension.Media.FFmpeg.BaseClasses
{
    /// <summary>
    ///     The media writer class
    /// </summary>
    public abstract class MediaWriter<TFrame> where TFrame : IMediaFrame
    {
        /// <summary>
        /// The fmpeg executable name
        /// </summary>
        private const string FFmpegExecutableName = "ffmpeg";

        /// <summary>
        ///     Output filename
        /// </summary>
        public virtual string Filename { get; protected set; }

        /// <summary>
        ///     Input data stream
        /// </summary>
        public virtual Stream InputDataStream { get; protected set; }

        /// <summary>
        ///     Is data stream opened for writing
        /// </summary>
        public virtual bool OpenedForWriting { get; protected set; }

        /// <summary>
        ///     Output data stream used when writing to a stream.
        /// </summary>
        public Stream OutputDataStream { get; protected set; }

        /// <summary>
        ///     Whether output is written to a filename instead of a stream.
        /// </summary>
        public bool UseFilename { get; protected set; }

        /// <summary>
        ///     Destination stream used when writing to a stream.
        /// </summary>
        public Stream DestinationStream { get; protected set; }

        /// <summary>
        ///     Starts the writer process and wires its streams into this writer.
        /// </summary>
        /// <param name="command">The FFmpeg command arguments.</param>
        /// <param name="ffmpegExecutable">Name or path to the ffmpeg executable.</param>
        /// <param name="showFFmpegOutput">Whether to show FFmpeg output.</param>
        /// <param name="process">The started process.</param>
        /// <param name="cancellation">The cancellation source for stream copying.</param>
        protected void OpenWriterProcess(string command, string ffmpegExecutable, bool showFFmpegOutput,
            ref Process process, ref CancellationTokenSource cancellation)
        {
            (Stream inputStream, Stream outputStream, Process startedProcess, CancellationTokenSource cancelSource) =
                MediaProcessOperations.OpenWrite(OpenedForWriting, UseFilename, Filename, command, ffmpegExecutable,
                    showFFmpegOutput, DestinationStream);
            InputDataStream = inputStream;
            OutputDataStream = outputStream;
            process = startedProcess;
            cancellation = cancelSource;
            OpenedForWriting = true;
        }

        /// <summary>
        ///     Closes the writer process and resets the opened state.
        /// </summary>
        /// <param name="process">The running process.</param>
        /// <param name="cancellation">The cancellation source for stream copying.</param>
        protected void CloseWriterProcess(Process process, CancellationTokenSource cancellation)
        {
            if (!OpenedForWriting)
            {
                throw new InvalidOperationException("File is not opened for writing!");
            }

            try
            {
                MediaProcessOperations.CloseWrite(InputDataStream, process, cancellation, UseFilename, OutputDataStream);
            }
            finally
            {
                OpenedForWriting = false;
            }
        }

        /// <summary>
        ///     Closes a player opened for writing and resets the opened state.
        /// </summary>
        /// <param name="process">The running player process.</param>
        /// <param name="notOpenedMessage">The message used when the player is not opened for writing.</param>
        protected void ClosePlayerForWriting(Process process, string notOpenedMessage)
        {
            if (!OpenedForWriting)
            {
                throw new InvalidOperationException(notOpenedMessage);
            }

            try
            {
                MediaProcessOperations.ClosePlayer(process, InputDataStream);
            }
            finally
            {
                OpenedForWriting = false;
            }
        }

        /// <summary>
        ///     Gets a stream for writing media and playing it in a custom format.
        /// </summary>
        /// <param name="format">Custom media format.</param>
        /// <param name="arguments">Custom FFmpeg arguments for the format.</param>
        /// <param name="ffplayProcess">The started ffplay process.</param>
        /// <param name="showFFplayOutput">Whether to show ffplay output.</param>
        /// <param name="ffplayExecutable">Name or path to the ffplay executable.</param>
        /// <returns>The input stream.</returns>
        public static Stream GetStreamForWriting(string format, string arguments, out Process ffplayProcess,
            bool showFFplayOutput = false, string ffplayExecutable = "ffplay")
        {
            return FfMpegWrapper.OpenInput(ffplayExecutable, $"-f {format} {arguments} -i -",
                out ffplayProcess, showFFplayOutput);
        }

        /// <summary>
        ///     Writes frame to output. Make sure to call OpenWrite() before calling this.
        /// </summary>
        /// <param name="frame">Frame containing media data</param>
        public virtual void WriteFrame(TFrame frame)
        {
            if (!OpenedForWriting)
            {
                throw new InvalidOperationException("Media needs to be prepared for writing first!");
            }

            byte[] data = frame.RawData;
            InputDataStream.Write(data, 0, data.Length);
        }

        /// <summary>
        ///     Converts given input file to output file.
        /// </summary>
        /// <param name="inputFilename">Input video file name/path</param>
        /// <param name="outputFilename">Input video file name/path</param>
        /// <param name="options">Output options</param>
        /// <param name="process">FFmpeg process</param>
        /// <param name="inputArguments">Input arguments (such as -f, -v:c, -video_size, -ac, -ar...)</param>
        /// <param name="showOutput">Show output to terminal. Error stream will not be redirected if this is set to true.</param>
        /// <param name="ffmpegExecutable">Name or path to the ffmpeg executable</param>
        public static void FileToFile(string inputFilename, string outputFilename, EncoderOptions options, out Process process,
            string inputArguments = "", bool showOutput = false, string ffmpegExecutable = FFmpegExecutableName)
        {
            Process output = FfMpegWrapper.ExecuteCommand(ffmpegExecutable, $"{inputArguments} -i \"{inputFilename}\" " +
                                                                            $"-c:v {options.EncoderName} {options.EncoderArguments} -f {options.Format} \"{outputFilename}\"", showOutput);

            process = output;
        }

        /// <summary>
        ///     Opens output file for writing and returns the input stream.
        /// </summary>
        /// <param name="outputFilename">Output video file name/path</param>
        /// <param name="options">Output options</param>
        /// <param name="process">FFmpeg process</param>
        /// <param name="inputArguments">Input arguments (such as -f, -v:c, -video_size, -ac, -ar...)</param>
        /// <param name="showOutput">Show output to terminal. Error stream will not be redirected if this is set to true.</param>
        /// <param name="ffmpegExecutable">Name or path to the ffmpeg executable</param>
        public static Stream StreamToFile(string outputFilename, EncoderOptions options, out Process process,
            string inputArguments = "", bool showOutput = false, string ffmpegExecutable = FFmpegExecutableName)
        {
            Stream input = FfMpegWrapper.OpenInput(ffmpegExecutable, $"{inputArguments} -i - " +
                                                                     $"-c:v {options.EncoderName} {options.EncoderArguments} -f {options.Format} \"{outputFilename}\"", out process, showOutput);

            return input;
        }

        /// <summary>
        ///     Uses input file and returns the output stream. Make sure to use a streaming format (like flv).
        /// </summary>
        /// <param name="inputFilename">Input video file name/path</param>
        /// <param name="options">Output options</param>
        /// <param name="process">FFmpeg process</param>
        /// <param name="inputArguments">Input arguments (such as -f, -v:c, -video_size, -ac, -ar...)</param>
        /// <param name="showOutput">Show output to terminal. Error stream will not be redirected if this is set to true.</param>
        /// <param name="ffmpegExecutable">Name or path to the ffmpeg executable</param>
        public static Stream FileToStream(string inputFilename, EncoderOptions options, out Process process,
            string inputArguments = "", bool showOutput = false, string ffmpegExecutable = FFmpegExecutableName)
        {
            Stream output = FfMpegWrapper.OpenOutput(ffmpegExecutable, $"{inputArguments} -i \"{inputFilename}\" " +
                                                                       $"-c:v {options.EncoderName} {options.EncoderArguments} -f {options.Format} -", out process, showOutput);

            return output;
        }

        /// <summary>
        ///     Opens output stream for writing and returns both the input and output streams. Make sure to use a streaming format
        ///     (like flv).
        /// </summary>
        /// <param name="options">Output options</param>
        /// <param name="process">FFmpeg process</param>
        /// <param name="inputArguments">Input arguments (such as -f, -v:c, -video_size, -ac, -ar...)</param>
        /// <param name="showOutput">Show output to terminal. Error stream will not be redirected if this is set to true.</param>
        /// <param name="ffmpegExecutable">Name or path to the ffmpeg executable</param>
        public static (Stream Input, Stream Output) StreamToStream(EncoderOptions options, out Process process,
            string inputArguments = "", bool showOutput = false, string ffmpegExecutable = FFmpegExecutableName)
        {
            (Stream input, Stream output) = FfMpegWrapper.Open(ffmpegExecutable, $"{inputArguments} -i - " +
                                                                                 $"-c:v {options.EncoderName} {options.EncoderArguments} -f {options.Format} -", out process, showOutput);

            return (input, output);
        }
    }
}