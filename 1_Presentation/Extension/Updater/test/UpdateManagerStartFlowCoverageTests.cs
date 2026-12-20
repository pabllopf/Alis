// --------------------------------------------------------------------------
//
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
//
//  --------------------------------------------------------------------------
//  File:UpdateManagerStartFlowCoverageTests.cs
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
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Alis.Extension.Updater.Services.Api;
using Alis.Extension.Updater.Services.Files;
using Xunit;

namespace Alis.Extension.Updater.Test
{
    /// <summary>
    ///     Covers the complete <see cref="UpdateManager.Start" /> workflow through the
    ///     platform, architecture, HTTP, and shell seams.
    /// </summary>
    public class UpdateManagerStartFlowCoverageTests
    {
        /// <summary>
        ///     Tests that Start returns false and reports the missing package state when
        ///     the resolved platform and architecture have no matching release asset.
        /// </summary>
        [Fact]
        public async Task Start_WhenNoCompatibleAssetExists_ReturnsFalseAndReportsMissingPackage()
        {
            Func<string> originalPlatform = UpdateManager.PlatformResolver;
            Func<string> originalArchitecture = UpdateManager.ArchitectureResolver;
            string programFolder = Path.Combine(
                Path.GetTempPath(),
                "alis-updater-start-flow",
                Guid.NewGuid().ToString("N"),
                "program");

            try
            {
                UpdateManager.PlatformResolver = () => "win";
                UpdateManager.ArchitectureResolver = () => "arm64";
                RequestCounter counter = new RequestCounter();
                UpdateManager manager = CreateManager(programFolder, null, counter);

                bool result = await manager.Start(CancellationToken.None);

                Assert.False(result);
                Assert.Equal(0f, manager.Progress, 5);
                Assert.Equal("No compatible package found.", manager.Message);
                Assert.False(Directory.Exists(programFolder));
                Assert.Equal(0, counter.PackageRequests);
            }
            finally
            {
                UpdateManager.PlatformResolver = originalPlatform;
                UpdateManager.ArchitectureResolver = originalArchitecture;
            }
        }

        /// <summary>
        ///     Tests that Start completes the already-downloaded flow when the matching
        ///     package is present next to the application, cleaning the temporary package.
        /// </summary>
        [Fact]
        public async Task Start_WhenCompatiblePackageIsAlreadyDownloaded_ReturnsTrueAndCleansPackage()
        {
            Func<string> originalPlatform = UpdateManager.PlatformResolver;
            Func<string> originalArchitecture = UpdateManager.ArchitectureResolver;
            string downloadedPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "app-win-x64.zip");
            string programFolder = Path.Combine(
                Path.GetTempPath(),
                "alis-updater-start-flow",
                Guid.NewGuid().ToString("N"),
                "program");

            if (File.Exists(downloadedPath))
            {
                File.Delete(downloadedPath);
            }

            File.WriteAllText(downloadedPath, "already-downloaded");

            try
            {
                UpdateManager.PlatformResolver = () => "win";
                UpdateManager.ArchitectureResolver = () => "x64";
                RequestCounter counter = new RequestCounter();
                UpdateManager manager = CreateManager(programFolder, null, counter);
                List<(float Progress, string Message)> events = new List<(float, string)>();
                manager.UpdateProgressChanged += (progress, message) => events.Add((progress, message));

                bool result = await manager.Start(CancellationToken.None);

                Assert.True(result);
                Assert.False(File.Exists(downloadedPath));
                Assert.Contains(events, item =>
                    Math.Abs(item.Progress - 1f) < 0.0001f &&
                    item.Message == "The latest version is already downloaded.");
                Assert.Equal(0, counter.PackageRequests);
            }
            finally
            {
                UpdateManager.PlatformResolver = originalPlatform;
                UpdateManager.ArchitectureResolver = originalArchitecture;
                if (File.Exists(downloadedPath))
                {
                    File.Delete(downloadedPath);
                }
            }
        }

        /// <summary>
        ///     Tests that Start downloads the matching zip package, extracts it into the
        ///     program folder, and reports a successful update.
        /// </summary>
        [Fact]
        public async Task Start_WhenCompatiblePackageIsDownloaded_InstallsPackageAndReturnsTrue()
        {
            Func<string> originalPlatform = UpdateManager.PlatformResolver;
            Func<string> originalArchitecture = UpdateManager.ArchitectureResolver;
            string downloadedPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "app-win-x64.zip");
            string tempRoot = Path.Combine(
                Path.GetTempPath(),
                "alis-updater-start-flow",
                Guid.NewGuid().ToString("N"));
            string programFolder = Path.Combine(tempRoot, "program");

            if (File.Exists(downloadedPath))
            {
                File.Delete(downloadedPath);
            }

            byte[] package = CreateZipWithFile("payload.txt", "installed-content");

            try
            {
                UpdateManager.PlatformResolver = () => "win";
                UpdateManager.ArchitectureResolver = () => "x64";
                RequestCounter counter = new RequestCounter();
                UpdateManager manager = CreateManager(programFolder, package, counter);

                bool result = await manager.Start(CancellationToken.None);

                Assert.True(result);
                Assert.Equal(1f, manager.Progress, 5);
                Assert.Equal("Update completed successfully.", manager.Message);
                Assert.Equal(1, counter.PackageRequests);
                Assert.Equal(
                    "installed-content",
                    File.ReadAllText(Path.Combine(programFolder, "payload.txt")));
                Assert.False(File.Exists(downloadedPath));
            }
            finally
            {
                UpdateManager.PlatformResolver = originalPlatform;
                UpdateManager.ArchitectureResolver = originalArchitecture;
                if (File.Exists(downloadedPath))
                {
                    File.Delete(downloadedPath);
                }

                if (Directory.Exists(tempRoot))
                {
                    Directory.Delete(tempRoot, true);
                }
            }
        }

        /// <summary>
        ///     Creates a manager that uses the deterministic test resolver seams.
        /// </summary>
        private static UpdateManager CreateManager(
            string programFolder,
            byte[] package,
            RequestCounter counter)
        {
            return new UpdateManager(
                new StubGitHubApiService(new Uri("https://api.example.test/releases")),
                "latest",
                new StubFileService(),
                programFolder,
                () => new HttpClient(new UpdateFlowHttpMessageHandler(package, counter)),
                _ => { })
            {
                ContinueDelayMilliseconds = 0
            };
        }

        /// <summary>
        ///     Creates an in-memory zip package with one file entry.
        /// </summary>
        private static byte[] CreateZipWithFile(string entryName, string content)
        {
            using MemoryStream stream = new MemoryStream();
            using (ZipArchive archive = new ZipArchive(stream, ZipArchiveMode.Create, true))
            {
                ZipArchiveEntry entry = archive.CreateEntry(entryName, CompressionLevel.NoCompression);
                using StreamWriter writer = new StreamWriter(entry.Open(), Encoding.UTF8);
                writer.Write(content);
            }

            return stream.ToArray();
        }

        /// <summary>
        ///     Counts package download requests made to the fake HTTP handler.
        /// </summary>
        private sealed class RequestCounter
        {
            /// <summary>
            ///     Gets or sets the number of zip package requests.
            /// </summary>
            public int PackageRequests { get; set; }
        }

        /// <summary>
        ///     Fake GitHub API service exposing only the release URL used by the manager.
        /// </summary>
        private sealed class StubGitHubApiService : IGitHubApiService
        {
            /// <summary>
            ///     Initializes a new instance of the <see cref="StubGitHubApiService" /> class.
            /// </summary>
            public StubGitHubApiService(Uri apiUrl) => ApiUrl = apiUrl;

            /// <summary>
            ///     Gets the configured API URL.
            /// </summary>
            public Uri ApiUrl { get; }

            /// <summary>
            ///     Returns an empty release payload; the manager reads releases from its own client.
            /// </summary>
            public Task<Dictionary<string, object>> GetLatestReleaseAsync() =>
                Task.FromResult(new Dictionary<string, object>());
        }

        /// <summary>
        ///     No-op file service used because the start workflow does not delegate file work to it.
        /// </summary>
        private sealed class StubFileService : IFileService
        {
            /// <summary>
            ///     Returns an empty path.
            /// </summary>
            public Task<string> DownloadFileAsync(Uri url, string directory) => Task.FromResult(string.Empty);

            /// <summary>
            ///     Performs no operation.
            /// </summary>
            public void ExtractAndReplace(string zipPath, string directory)
            {
            }

            /// <summary>
            ///     Performs no operation.
            /// </summary>
            public void CleanTempFiles(string directory)
            {
            }

            /// <summary>
            ///     Performs no operation.
            /// </summary>
            public void Backup(string directory)
            {
            }
        }

        /// <summary>
        ///     Fake HTTP handler serving a release placeholder and optional package payload.
        /// </summary>
        private sealed class UpdateFlowHttpMessageHandler : HttpMessageHandler
        {
            /// <summary>
            /// The package
            /// </summary>
            private readonly byte[] _package;
            /// <summary>
            /// The counter
            /// </summary>
            private readonly RequestCounter _counter;

            /// <summary>
            ///     Initializes a new instance of the <see cref="UpdateFlowHttpMessageHandler" /> class.
            /// </summary>
            public UpdateFlowHttpMessageHandler(byte[] package, RequestCounter counter)
            {
                _package = package;
                _counter = counter;
            }

            /// <summary>
            ///     Serves the zip package for download URLs and a JSON object otherwise.
            /// </summary>
            protected override Task<HttpResponseMessage> SendAsync(
                HttpRequestMessage request,
                CancellationToken cancellationToken)
            {
                if (request.RequestUri != null &&
                    request.RequestUri.AbsolutePath.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                {
                    _counter.PackageRequests++;
                    return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                    {
                        Content = new ByteArrayContent(_package ?? Array.Empty<byte>())
                    });
                }

                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent("{}")
                });
            }
        }
    }
}
