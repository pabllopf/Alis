using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Alis.Extension.Updater.Services.Api;
using Alis.Extension.Updater.Services.Files;
using Xunit;

namespace Alis.Extension.Updater.Test
{
    /// <summary>
    ///     Covers the no-release branch of <see cref="UpdateManager.Start" /> and the missing
    ///     version fallback of <see cref="UpdateManager.GetLatestReleaseAsync" />.
    /// </summary>
    public class UpdateManagerNullReleaseCoverageTests
    {
        /// <summary>
        ///     Verifies that Start wraps the release lookup failure when the requested release
        ///     version does not exist in the fetched release catalog.
        /// </summary>
        [Fact]
        public async Task Start_WhenReleaseVersionDoesNotExist_ThrowsInvalidOperationException()
        {
            Func<string> originalPlatform = UpdateManager.PlatformResolver;
            Func<string> originalArchitecture = UpdateManager.ArchitectureResolver;
            string programFolder = System.IO.Path.Combine(
                System.IO.Path.GetTempPath(),
                "alis-updater-null-release",
                Guid.NewGuid().ToString("N"),
                "program");

            try
            {
                UpdateManager.PlatformResolver = () => "win";
                UpdateManager.ArchitectureResolver = () => "x64";
                UpdateManager manager = CreateManager("1.0.0", programFolder);

                InvalidOperationException exception = await Assert.ThrowsAsync<InvalidOperationException>(
                    () => manager.Start(CancellationToken.None));

                Assert.Contains("Error updating program", exception.Message);
                Assert.NotNull(exception.InnerException);
                Assert.Contains("already installed", exception.InnerException.Message);
            }
            finally
            {
                UpdateManager.PlatformResolver = originalPlatform;
                UpdateManager.ArchitectureResolver = originalArchitecture;
            }
        }

        /// <summary>
        ///     Verifies that GetLatestReleaseAsync reports a missing version through the logger
        ///     exception contract.
        /// </summary>
        [Fact]
        public async Task GetLatestReleaseAsync_WhenVersionDoesNotMatch_ThrowsInvalidOperationException()
        {
            UpdateManager manager = CreateManager("2.0.0", string.Empty);

            InvalidOperationException exception = await Assert.ThrowsAsync<InvalidOperationException>(
                () => manager.GetLatestReleaseAsync());

            Assert.Contains("already installed", exception.Message);
        }

        /// <summary>
        ///     Creates a manager backed by a fake HTTP handler returning an empty JSON object.
        /// </summary>
        private static UpdateManager CreateManager(string version, string programFolder)
        {
            return new UpdateManager(
                new StubGitHubApiService(new Uri("https://api.example.test/releases")),
                version,
                new StubFileService(),
                programFolder,
                () => new HttpClient(new EmptyJsonHttpMessageHandler()),
                _ => { })
            {
                ContinueDelayMilliseconds = 0
            };
        }

        /// <summary>
        ///     Minimal GitHub API service stub exposing only the release URL.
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
            ///     Returns an empty release payload.
            /// </summary>
            public Task<Dictionary<string, object>> GetLatestReleaseAsync() =>
                Task.FromResult(new Dictionary<string, object>());
        }

        /// <summary>
        ///     No-op file service used by the manager under test.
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
        ///     HTTP handler returning an empty JSON object for every request.
        /// </summary>
        private sealed class EmptyJsonHttpMessageHandler : HttpMessageHandler
        {
            /// <summary>
            ///     Returns a successful response with an empty JSON body.
            /// </summary>
            protected override Task<HttpResponseMessage> SendAsync(
                HttpRequestMessage request,
                CancellationToken cancellationToken)
            {
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent("{}")
                });
            }
        }
    }
}
