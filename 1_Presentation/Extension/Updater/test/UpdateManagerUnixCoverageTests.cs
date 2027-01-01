// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:UpdateManagerUnixCoverageTests.cs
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
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using Alis.Extension.Updater.Services.Api;
using Alis.Extension.Updater.Services.Files;
using Moq;
using Xunit;

namespace Alis.Extension.Updater.Test
{
    /// <summary>
    ///     The update manager unix coverage tests class
    /// </summary>
    public class UpdateManagerUnixCoverageTests
    {
        /// <summary>
        ///     Creates a manager with injected side-effect seams.
        /// </summary>
        /// <param name="programFolder">The program folder</param>
        /// <param name="commands">The captured shell commands</param>
        /// <returns>The manager</returns>
        private static UpdateManager CreateManager(string programFolder, List<string> commands)
        {
            UpdateManager manager = new UpdateManager(
                Mock.Of<IGitHubApiService>(),
                "latest",
                Mock.Of<IFileService>(),
                programFolder,
                () => new System.Net.Http.HttpClient(),
                commands.Add);
            manager.ContinueDelayMilliseconds = 0;
            return manager;
        }

        /// <summary>
        ///     Tests that dmg extraction runs the mount, copy and unmount steps through the injectable executor.
        /// </summary>
        [Fact]
        public void ExtractDmg_WithInjectedExecutor_RunsAllSteps()
        {
            string root = Path.Combine(Path.GetTempPath(), "alis-updater-dmg", Guid.NewGuid().ToString("N"));
            string programFolder = Path.Combine(root, "program");
            string dmgPath = Path.Combine(root, "package.dmg");
            Directory.CreateDirectory(root);
            File.WriteAllText(dmgPath, "dummy");
            List<string> commands = new List<string>();
            try
            {
                UpdateManager sut = CreateManager(programFolder, commands);

                sut.ExtractDmg(dmgPath);

                Assert.True(Directory.Exists(programFolder));
                Assert.Equal(3, commands.Count);
                Assert.StartsWith("hdiutil attach", commands[0]);
                Assert.StartsWith("cp -R", commands[1]);
                Assert.StartsWith("hdiutil detach", commands[2]);
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, true);
                }
            }
        }

        /// <summary>
        ///     Tests that the dmg mount path uses the volume name without extension.
        /// </summary>
        [Fact]
        public void GetDmgMountPath_ReturnsVolumePath()
        {
            Assert.Equal(Path.Combine("/Volumes", "package"), UpdateManager.GetDmgMountPath("/tmp/package.dmg"));
        }

        /// <summary>
        ///     Tests that shell command execution completes without throwing on Unix hosts.
        /// </summary>
        [Fact]
        public void ExecuteShellCommand_OnUnixHost_Completes()
        {
            if (OperatingSystem.IsWindows())
            {
                return;
            }

            Exception exception = Record.Exception(() => UpdateManager.ExecuteShellCommand("true"));

            Assert.Null(exception);
        }

        /// <summary>
        ///     Tests that a zero-length zip file entry extracts with a neutral compression ratio.
        /// </summary>
        [Fact]
        public void ExtractZip_WithEmptyFileEntry_ExtractsEmptyFile()
        {
            string root = Path.Combine(Path.GetTempPath(), "alis-updater-empty", Guid.NewGuid().ToString("N"));
            string programFolder = Path.Combine(root, "program");
            string zipPath = Path.Combine(root, "empty.zip");
            Directory.CreateDirectory(root);
            try
            {
                using (ZipArchive zip = ZipFile.Open(zipPath, ZipArchiveMode.Create))
                {
                    zip.CreateEntry("empty.txt");
                }

                UpdateManager sut = CreateManager(programFolder, new List<string>());
                sut.ExtractZip(zipPath);

                string extracted = Path.Combine(programFolder, "empty.txt");
                Assert.True(File.Exists(extracted));
                Assert.Equal(0, new FileInfo(extracted).Length);
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, true);
                }
            }
        }
    }
}
