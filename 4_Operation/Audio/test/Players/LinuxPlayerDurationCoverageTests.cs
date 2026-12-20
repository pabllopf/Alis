// --------------------------------------------------------------------------
//
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
//
//  --------------------------------------------------------------------------
//  File:LinuxPlayerDurationCoverageTests.cs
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
using System.IO;
using Alis.Core.Audio.Players;
using Xunit;

namespace Alis.Core.Audio.Test.Players
{
    /// <summary>
    ///     Covers the ffprobe duration reader of <see cref="LinuxPlayer"/> with a stub executable,
    ///     so the tests do not depend on ffmpeg being installed on the host.
    /// </summary>
    public class LinuxPlayerDurationCoverageTests : IDisposable
    {
        /// <summary>
        /// The ffprobe executable
        /// </summary>
        private readonly string _originalFfprobeExecutable = LinuxPlayer.FfprobeExecutable;
        /// <summary>
        /// The stub directory
        /// </summary>
        private readonly string _stubDirectory;

        /// <summary>
        ///     Initializes a new instance of the <see cref="LinuxPlayerDurationCoverageTests"/> class
        /// </summary>
        public LinuxPlayerDurationCoverageTests()
        {
            _stubDirectory = Path.Combine(Path.GetTempPath(), "alis-ffprobe-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_stubDirectory);
        }

        /// <summary>
        ///     Restores the ffprobe seam and removes the stub executable
        /// </summary>
        public void Dispose()
        {
            LinuxPlayer.FfprobeExecutable = _originalFfprobeExecutable;
            if (Directory.Exists(_stubDirectory))
            {
                Directory.Delete(_stubDirectory, true);
            }
        }

        /// <summary>
        ///     Tests that a missing file is rejected before the ffprobe process is started
        /// </summary>
        [Fact]
        public void GetAudioDuration_WithMissingFile_ThrowsFileNotFoundException()
        {
            LinuxPlayer player = new LinuxPlayer();
            string missingFile = Path.Combine(_stubDirectory, "missing.wav");

            FileNotFoundException exception = Assert.Throws<FileNotFoundException>(() => player.GetAudioDuration(missingFile));

            Assert.Contains(missingFile, exception.Message);
            Assert.Equal(_originalFfprobeExecutable, LinuxPlayer.FfprobeExecutable);
        }

        /// <summary>
        ///     Tests that a numeric ffprobe output is parsed as the audio duration
        /// </summary>
        [Fact]
        public void GetAudioDuration_WithParsableOutput_ReturnsParsedSeconds()
        {
            if (OperatingSystem.IsWindows())
            {
                return;
            }

            LinuxPlayer player = new LinuxPlayer();
            string audioFile = CreateExistingFile("sample.wav");
            UseFfprobeStub("2.75");

            double duration = player.GetAudioDuration(audioFile);

            Assert.Equal(2.75, duration, 5);
        }

        /// <summary>
        ///     Tests that an unparsable ffprobe output falls back to one second
        /// </summary>
        [Fact]
        public void GetAudioDuration_WithUnparsableOutput_ReturnsOneSecond()
        {
            if (OperatingSystem.IsWindows())
            {
                return;
            }

            LinuxPlayer player = new LinuxPlayer();
            string audioFile = CreateExistingFile("sample.wav");
            UseFfprobeStub("not-a-duration");

            double duration = player.GetAudioDuration(audioFile);

            Assert.Equal(1.0, duration, 5);
        }

        /// <summary>
        ///     Tests that quotes in the file name are escaped before the ffprobe call
        /// </summary>
        [Fact]
        public void GetAudioDuration_WithQuotesInFileName_EscapesTheFileName()
        {
            if (OperatingSystem.IsWindows())
            {
                return;
            }

            LinuxPlayer player = new LinuxPlayer();
            string audioFile = CreateExistingFile("sample\"quoted.wav");
            UseFfprobeStub("3.5");

            double duration = player.GetAudioDuration(audioFile);

            Assert.Equal(3.5, duration, 5);
        }

        /// <summary>
        ///     Creates a file that exists so the ffprobe process is started
        /// </summary>
        /// <param name="fileName">The file name</param>
        /// <returns>The full path</returns>
        private string CreateExistingFile(string fileName)
        {
            string path = Path.Combine(_stubDirectory, fileName);
            File.WriteAllText(path, "audio placeholder");
            return path;
        }

        /// <summary>
        ///     Installs a stub that prints the requested output regardless of its arguments
        /// </summary>
        /// <param name="output">The output printed by the stub</param>
        private void UseFfprobeStub(string output)
        {
            if (OperatingSystem.IsWindows())
            {
                return;
            }

            string stubPath = Path.Combine(_stubDirectory, "ffprobe-stub");
            File.WriteAllText(stubPath, "#!/bin/sh\nprintf '%s\\n' '" + output.Replace("'", "'\\''") + "'\n");
            File.SetUnixFileMode(stubPath, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute |
                                          UnixFileMode.GroupRead | UnixFileMode.GroupExecute |
                                          UnixFileMode.OtherRead | UnixFileMode.OtherExecute);
            LinuxPlayer.FfprobeExecutable = stubPath;
        }
    }
}
