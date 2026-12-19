// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:UpdateManagerZipGuardCoverageTest.cs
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
using System.IO.Compression;
using Alis.Extension.Updater.Services.Api;
using Alis.Extension.Updater.Services.Files;
using Moq;
using Xunit;

namespace Alis.Extension.Updater.Test
{
    /// <summary>
    ///     Covers reachable zip defensive guards in <see cref="UpdateManager" />.
    /// </summary>
    public class UpdateManagerZipGuardCoverageTest
    {
        /// <summary>
        ///     Tests that extracting a zip with traversal entry is rejected.
        /// </summary>
        [Fact]
        public void ExtractZip_WithPathTraversalEntry_Throws()
        {
            string tempRoot = Path.Combine(Path.GetTempPath(), "alis-updater-zip-guard", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempRoot);
            string programFolder = Path.Combine(tempRoot, "program");
            string zipPath = Path.Combine(tempRoot, "traversal.zip");
            try
            {
                using (ZipArchive zip = ZipFile.Open(zipPath, ZipArchiveMode.Create))
                {
                    ZipArchiveEntry entry = zip.CreateEntry("../evil.txt");
                    using (StreamWriter writer = new StreamWriter(entry.Open()))
                    {
                        writer.Write("x");
                    }
                }

                UpdateManager sut = new UpdateManager(
                    Mock.Of<IGitHubApiService>(),
                    "latest",
                    Mock.Of<IFileService>(),
                    programFolder);
                sut.ContinueDelayMilliseconds = 0;

                InvalidOperationException ex = Assert.Throws<InvalidOperationException>(() => sut.ExtractZip(zipPath));

                Assert.Contains("path traversal", ex.Message, StringComparison.OrdinalIgnoreCase);
            }
            finally
            {
                if (Directory.Exists(tempRoot))
                {
                    Directory.Delete(tempRoot, true);
                }
            }
        }
    }
}
