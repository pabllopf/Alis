using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Alis.App.Engine.Hub.Entities;

namespace Alis.App.Engine.Hub
{
    /// <summary>Metadata for one published editor release.</summary>
    public sealed class HubReleaseInfo
    {
        /// <summary>Gets or sets the release tag (for example v1.5.6).</summary>
        public string Tag { get; set; } = string.Empty;

        /// <summary>Gets or sets the release display name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the publication timestamp as returned by the API.</summary>
        public string PublishedAt { get; set; } = string.Empty;

        /// <summary>Gets or sets the release HTML URL.</summary>
        public string HtmlUrl { get; set; } = string.Empty;

        /// <summary>Gets or sets a short release description.</summary>
        public string Summary { get; set; } = string.Empty;

        /// <summary>Gets or sets whether the release is a prerelease.</summary>
        public bool Prerelease { get; set; }

        /// <summary>Gets or sets whether the release is a draft.</summary>
        public bool Draft { get; set; }
    }

    /// <summary>Result of a non-blocking release metadata request.</summary>
    public sealed class HubReleaseFetchResult
    {
        /// <summary>Gets or sets whether the request succeeded.</summary>
        public bool Success { get; set; }

        /// <summary>Gets or sets the failure reason.</summary>
        public string Error { get; set; } = string.Empty;

        /// <summary>Gets the parsed releases in descending version order.</summary>
        public List<HubReleaseInfo> Releases { get; } = new List<HubReleaseInfo>();

        /// <summary>Gets or sets the HTTP status code when available.</summary>
        public int StatusCode { get; set; }

        /// <summary>Gets or sets whether the response was rejected for exceeding the size limit.</summary>
        public bool Truncated { get; set; }
    }

    /// <summary>Async release metadata client for the Hub editor installation section.</summary>
    public sealed class HubReleaseService : IDisposable
    {
        /// <summary>Default GitHub releases endpoint.</summary>
        public const string DefaultEndpoint = "https://api.github.com/repos/pabllopf/Alis/releases";

        /// <summary>
        /// The max response characters
        /// </summary>
        private const int MaxResponseCharacters = 4 * 1024 * 1024;
        /// <summary>
        /// The endpoint
        /// </summary>
        private readonly string _endpoint;
        /// <summary>
        /// The client
        /// </summary>
        private readonly HttpClient _client;
        /// <summary>
        /// The owns client
        /// </summary>
        private readonly bool _ownsClient;

        /// <summary>Initializes the release service with an optional endpoint and HTTP handler.</summary>
        public HubReleaseService(string endpoint = null, HttpMessageHandler handler = null)
        {
            string configured = Environment.GetEnvironmentVariable("GITHUB_RELEASES_API_URL");
            _endpoint = !string.IsNullOrWhiteSpace(endpoint)
                ? endpoint.Trim()
                : (!string.IsNullOrWhiteSpace(configured) ? configured.Trim() : DefaultEndpoint);
            _ownsClient = true;
            _client = handler != null ? new HttpClient(handler, false) : new HttpClient();
            _client.Timeout = TimeSpan.FromSeconds(8);
            _client.DefaultRequestHeaders.UserAgent.ParseAdd("Alis-Hub");
        }

        /// <summary>Gets the configured endpoint URL.</summary>
        public string Endpoint => _endpoint;

        /// <summary>Fetches releases without throwing; cancellation and failures become structured results.</summary>
        public async Task<HubReleaseFetchResult> FetchReleasesAsync(CancellationToken cancellationToken = default)
        {
            HubReleaseFetchResult result = new HubReleaseFetchResult();
            try
            {
                using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, _endpoint);
                request.Headers.Accept.ParseAdd("application/vnd.github+json");
                using HttpResponseMessage response = await _client.SendAsync(request, cancellationToken)
                    .ConfigureAwait(false);
                result.StatusCode = (int) response.StatusCode;
                string body = response.Content != null
                    ? await response.Content.ReadAsStringAsync().ConfigureAwait(false)
                    : string.Empty;
                if (!response.IsSuccessStatusCode)
                {
                    result.Error = "Release request failed (" + result.StatusCode.ToString(CultureInfo.InvariantCulture) +
                                   "): " + Excerpt(body);
                    return result;
                }

                if (body.Length > MaxResponseCharacters)
                {
                    result.Truncated = true;
                    result.Error = "Release response exceeded the maximum allowed size.";
                    return result;
                }

                if (!TryParseReleases(body, out List<HubReleaseInfo> releases, out string parseError))
                {
                    result.Error = parseError;
                    return result;
                }

                result.Releases.AddRange(releases);
                result.Success = true;
                return result;
            }
            catch (OperationCanceledException)
            {
                result.Error = cancellationToken.IsCancellationRequested
                    ? "Release request cancelled."
                    : "Release request timed out.";
                return result;
            }
            catch (Exception exception)
            {
                result.Error = "Release request failed: " + exception.Message;
                return result;
            }
        }

        /// <summary>Parses GitHub-style release JSON, skipping malformed entries and sorting by version.</summary>
        public static bool TryParseReleases(string json, out List<HubReleaseInfo> releases, out string error)
        {
            releases = new List<HubReleaseInfo>();
            error = string.Empty;
            if (string.IsNullOrWhiteSpace(json))
            {
                error = "Release response is empty.";
                return false;
            }

            try
            {
                using JsonDocument document = JsonDocument.Parse(json);
                if (document.RootElement.ValueKind != JsonValueKind.Array)
                {
                    error = "Release response must be a JSON array.";
                    return false;
                }

                foreach (JsonElement item in document.RootElement.EnumerateArray())
                {
                    if (item.ValueKind != JsonValueKind.Object)
                    {
                        continue;
                    }

                    string tag = ReadString(item, "tag_name");
                    if (string.IsNullOrWhiteSpace(tag))
                    {
                        continue;
                    }

                    HubReleaseInfo release = new HubReleaseInfo
                    {
                        Tag = tag.Trim(),
                        Name = ReadString(item, "name"),
                        PublishedAt = ReadString(item, "published_at"),
                        HtmlUrl = ReadString(item, "html_url"),
                        Summary = Excerpt(ReadString(item, "body")),
                        Prerelease = ReadBool(item, "prerelease"),
                        Draft = ReadBool(item, "draft")
                    };
                    if (string.IsNullOrWhiteSpace(release.Name))
                    {
                        release.Name = release.Tag;
                    }

                    if (release.HtmlUrl.Length == 0)
                    {
                        release.HtmlUrl = HubContentCatalog.ReleasesUrl;
                    }

                    releases.Add(release);
                    if (releases.Count >= 200)
                    {
                        break;
                    }
                }

                releases.Sort((a, b) => CompareVersionTags(b.Tag, a.Tag));
                return true;
            }
            catch (Exception exception)
            {
                releases.Clear();
                error = "Failed to parse releases: " + exception.Message;
                return false;
            }
        }

        /// <summary>Compares two version tags numerically where possible, falling back to ordinal comparison.</summary>
        public static int CompareVersionTags(string left, string right)
        {
            int[] leftParts = ParseVersionParts(left);
            int[] rightParts = ParseVersionParts(right);
            int count = Math.Max(leftParts.Length, rightParts.Length);
            for (int i = 0; i < count; i++)
            {
                int a = i < leftParts.Length ? leftParts[i] : 0;
                int b = i < rightParts.Length ? rightParts[i] : 0;
                if (a != b)
                {
                    return a.CompareTo(b);
                }
            }

            return string.Compare(left ?? string.Empty, right ?? string.Empty, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Parses the version parts using the specified text
        /// </summary>
        /// <param name="text">The text</param>
        /// <returns>The int array</returns>
        private static int[] ParseVersionParts(string text)
        {
            string value = (text ?? string.Empty).Trim().TrimStart('v', 'V');
            string[] segments = value.Split('.', '-', '+');
            List<int> numbers = new List<int>();
            for (int i = 0; i < segments.Length; i++)
            {
                if (int.TryParse(segments[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out int number))
                {
                    numbers.Add(number);
                }
                else
                {
                    break;
                }
            }

            return numbers.ToArray();
        }

        /// <summary>
        /// Reads the string using the specified item
        /// </summary>
        /// <param name="item">The item</param>
        /// <param name="name">The name</param>
        /// <returns>The string</returns>
        private static string ReadString(JsonElement item, string name)
        {
            return item.TryGetProperty(name, out JsonElement value) && value.ValueKind == JsonValueKind.String
                ? value.GetString() ?? string.Empty
                : string.Empty;
        }

        /// <summary>
        /// Reads the bool using the specified item
        /// </summary>
        /// <param name="item">The item</param>
        /// <param name="name">The name</param>
        /// <returns>The bool</returns>
        private static bool ReadBool(JsonElement item, string name)
        {
            return item.TryGetProperty(name, out JsonElement value) && value.ValueKind == JsonValueKind.True;
        }

        /// <summary>
        /// Excerpts the text
        /// </summary>
        /// <param name="text">The text</param>
        /// <returns>The string</returns>
        private static string Excerpt(string text)
        {
            string value = (text ?? string.Empty).Trim();
            if (value.Length == 0)
            {
                return string.Empty;
            }

            const int limit = 260;
            return value.Length <= limit ? value : value.Substring(0, limit) + "...";
        }

        /// <inheritdoc />
        public void Dispose()
        {
            if (_ownsClient)
            {
                _client.Dispose();
            }
        }
    }

    /// <summary>Scans, validates, launches and deletes installed editor builds under the Hub editor root.</summary>
    public sealed class HubEditorInstallationManager
    {
        /// <summary>Initializes a manager for an explicit editor installation root.</summary>
        public HubEditorInstallationManager(string installRoot)
        {
            InstallRoot = string.IsNullOrWhiteSpace(installRoot)
                ? Path.Combine(AppContext.BaseDirectory, "Editor")
                : installRoot.Trim();
        }

        /// <summary>Initializes a manager at the default engine Editor folder.</summary>
        public HubEditorInstallationManager() : this(Path.Combine(AppContext.BaseDirectory, "Editor"))
        {
        }

        /// <summary>Gets the configured installation root.</summary>
        public string InstallRoot { get; }

        /// <summary>Gets the last operation error, or an empty string.</summary>
        public string LastError { get; private set; } = string.Empty;

        /// <summary>Scans installed editor version folders without throwing.</summary>
        public List<InstalledVersion> ScanInstalled()
        {
            LastError = string.Empty;
            List<InstalledVersion> result = new List<InstalledVersion>();
            if (OperatingSystem.IsBrowser())
            {
                LastError = "Installed editor folders are unavailable in the browser host.";
                return result;
            }

            try
            {
                if (!Directory.Exists(InstallRoot))
                {
                    return result;
                }

                string[] directories = Directory.GetDirectories(InstallRoot, "v*", SearchOption.TopDirectoryOnly);
                Array.Sort(directories, (a, b) =>
                    HubReleaseService.CompareVersionTags(Path.GetFileName(b), Path.GetFileName(a)));
                for (int i = 0; i < directories.Length; i++)
                {
                    string directory = directories[i];
                    try
                    {
                        string version = Path.GetFileName(directory);
                        string releaseDate = Directory.GetCreationTimeUtc(directory)
                            .ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                        result.Add(new InstalledVersion(version, releaseDate, directory));
                    }
                    catch
                    {
                        // Skip unreadable folders; continue scanning the rest.
                    }
                }
            }
            catch (Exception exception)
            {
                LastError = "Could not scan installed editors: " + exception.Message;
            }

            return result;
        }

        /// <summary>Deletes an installed editor folder only when it is strictly inside the install root.</summary>
        public bool TryDelete(string installationPath, out string error)
        {
            error = string.Empty;
            LastError = string.Empty;
            if (OperatingSystem.IsBrowser())
            {
                error = "Deleting installed editors is unavailable in the browser host.";
                return false;
            }

            if (!TryValidateChildPath(installationPath, out string fullPath, out error))
            {
                return false;
            }

            try
            {
                if (!Directory.Exists(fullPath))
                {
                    error = "Installation folder does not exist: " + fullPath;
                    return false;
                }

                Directory.Delete(fullPath, true);
                return true;
            }
            catch (Exception exception)
            {
                error = LastError = "Could not delete installation: " + exception.Message;
                return false;
            }
        }

        /// <summary>Finds the bundled installer executable under a base directory.</summary>
        public static string FindInstallerPath(string baseDirectory)
        {
            if (OperatingSystem.IsBrowser())
            {
                return null;
            }

            string root = string.IsNullOrWhiteSpace(baseDirectory) ? AppContext.BaseDirectory : baseDirectory;
            string installerFolder = Path.Combine(root, "Installer");
            if (!Directory.Exists(installerFolder))
            {
                return null;
            }

            string pattern = OperatingSystem.IsWindows() ? "Alis.App.Installer.exe" : "Alis.App.Installer";
            try
            {
                string[] files = Directory.GetFiles(installerFolder, pattern, SearchOption.AllDirectories);
                return files.Length == 0 ? null : files[0];
            }
            catch
            {
                return null;
            }
        }

        /// <summary>Builds the argument list used to launch the installer for a version.</summary>
        public static bool TryBuildInstallerStartInfo(string installerPath, string version, string installRoot,
            out ProcessStartInfo startInfo, out string error)
        {
            startInfo = null;
            error = string.Empty;
            string cleanInstaller = (installerPath ?? string.Empty).Trim();
            string cleanVersion = (version ?? string.Empty).Trim();
            string cleanRoot = (installRoot ?? string.Empty).Trim();
            if (cleanInstaller.Length == 0 || !File.Exists(cleanInstaller))
            {
                error = "Installer executable was not found.";
                return false;
            }

            if (!IsSafeVersionToken(cleanVersion))
            {
                error = "Version name contains invalid characters.";
                return false;
            }

            if (cleanRoot.Length == 0 || cleanRoot.IndexOf('\0') >= 0 || cleanRoot.IndexOf('\n') >= 0 ||
                cleanRoot.IndexOf('\r') >= 0)
            {
                error = "Installation folder is invalid.";
                return false;
            }

            startInfo = new ProcessStartInfo
            {
                FileName = cleanInstaller,
                UseShellExecute = false
            };
            startInfo.ArgumentList.Add("-versionToInstall");
            startInfo.ArgumentList.Add(cleanVersion);
            startInfo.ArgumentList.Add("-installDir");
            startInfo.ArgumentList.Add(cleanRoot);
            return true;
        }

        /// <summary>Starts the bundled installer for a version and returns the spawned process.</summary>
        public bool TryStartInstallation(string version, out string error)
        {
            error = string.Empty;
            LastError = string.Empty;
            if (OperatingSystem.IsBrowser())
            {
                error = "Installing editors is unavailable in the browser host.";
                return false;
            }

            string installer = FindInstallerPath(AppContext.BaseDirectory);
            if (string.IsNullOrEmpty(installer))
            {
                error = "Installer was not found next to the editor. Download a release build to install other versions.";
                LastError = error;
                return false;
            }

            if (!TryBuildInstallerStartInfo(installer, version, InstallRoot, out ProcessStartInfo info, out error))
            {
                LastError = error;
                return false;
            }

            try
            {
                Process.Start(info);
                return true;
            }
            catch (Exception exception)
            {
                error = LastError = "Could not start installer: " + exception.Message;
                return false;
            }
        }

        /// <summary>Returns whether this installation is the newest installed version.</summary>
        public bool IsLatestInstalled(string version, IReadOnlyList<InstalledVersion> installed)
        {
            if (installed == null || installed.Count == 0 || string.IsNullOrWhiteSpace(version))
            {
                return false;
            }

            string newest = installed[0] != null ? installed[0].Version ?? string.Empty : string.Empty;
            for (int i = 1; i < installed.Count; i++)
            {
                if (installed[i] != null &&
                    HubReleaseService.CompareVersionTags(installed[i].Version ?? string.Empty, newest) > 0)
                {
                    newest = installed[i].Version ?? string.Empty;
                }
            }

            return string.Equals(version, newest, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Tries the validate child path using the specified path
        /// </summary>
        /// <param name="path">The path</param>
        /// <param name="fullPath">The full path</param>
        /// <param name="error">The error</param>
        /// <returns>The bool</returns>
        private bool TryValidateChildPath(string path, out string fullPath, out string error)
        {
            fullPath = string.Empty;
            error = string.Empty;
            if (string.IsNullOrWhiteSpace(path))
            {
                error = "Installation path is empty.";
                return false;
            }

            try
            {
                string root = Path.GetFullPath(InstallRoot).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                fullPath = Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                string prefix = root + Path.DirectorySeparatorChar;
                if (!fullPath.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    error = "Refusing to delete an installation outside the editor root.";
                    fullPath = string.Empty;
                    return false;
                }

                return true;
            }
            catch (Exception exception)
            {
                error = "Invalid installation path: " + exception.Message;
                return false;
            }
        }

        /// <summary>
        /// Ises the safe version token using the specified version
        /// </summary>
        /// <param name="version">The version</param>
        /// <returns>The bool</returns>
        private static bool IsSafeVersionToken(string version)
        {
            if (string.IsNullOrWhiteSpace(version) || version.Length > 64)
            {
                return false;
            }

            for (int i = 0; i < version.Length; i++)
            {
                char c = version[i];
                if (!(char.IsLetterOrDigit(c) || c == '.' || c == '-' || c == '_' || c == '+'))
                {
                    return false;
                }
            }

            return true;
        }
    }
}
