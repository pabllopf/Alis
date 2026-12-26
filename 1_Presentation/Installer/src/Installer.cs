// --------------------------------------------------------------------------
//  File:Installer.cs
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Alis.App.Installer
{
    /// <summary>
    ///     Minimal, dependency-free editor installer. It resolves a release from GitHub, downloads the
    ///     matching platform asset and extracts it into Editor/v&lt;version&gt;.
    /// </summary>
    public static class Installer
    {
        private const string DefaultReleasesApiUrl = "https://api.github.com/repos/pabllopf/Alis/releases";
        private const string LatestVersion = "latest";

        internal sealed class Options
        {
            public string Version { get; set; }
            public string InstallDirectory { get; set; }
            public string Source { get; set; }
            public bool Help { get; set; }
        }

        /// <summary>
        ///     Runs the installer with the supplied command-line arguments.
        /// </summary>
        public static int Run(string[] args) => RunAsync(args).GetAwaiter().GetResult();

        internal static async Task<int> RunAsync(string[] args)
        {
            if (!TryParseArgs(args, out Options options, out string parseError))
            {
                if (!string.IsNullOrEmpty(parseError))
                {
                    Console.Error.WriteLine(parseError);
                }

                PrintUsage();
                return 2;
            }

            if (options.Help)
            {
                PrintUsage();
                return 0;
            }

            string downloadedFile = null;
            try
            {
                string installRoot = string.IsNullOrWhiteSpace(options.InstallDirectory)
                    ? Path.Combine(AppContext.BaseDirectory, "Editor")
                    : Path.GetFullPath(options.InstallDirectory);
                string normalizedVersion = NormalizeVersion(options.Version);
                string targetDirectory = Path.Combine(installRoot, normalizedVersion);
                string package = options.Source;

                if (string.IsNullOrWhiteSpace(package))
                {
                    using CancellationTokenSource timeout = new CancellationTokenSource(TimeSpan.FromMinutes(10));
                    Console.WriteLine($"Downloading {normalizedVersion}...");
                    package = await DownloadReleaseAsync(options.Version, timeout.Token);
                    downloadedFile = package;
                }

                if (!File.Exists(package) && !Directory.Exists(package))
                {
                    throw new FileNotFoundException("Package not found: " + package);
                }

                Console.WriteLine($"Installing {normalizedVersion} into {targetDirectory}");
                InstallPackage(package, targetDirectory);
                Console.WriteLine($"Installed {normalizedVersion}.");
                return 0;
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine("Install failed: " + exception.Message);
                return 1;
            }
            finally
            {
                deleteTemporaryFile(downloadedFile);
            }
        }

        private static void deleteTemporaryFile(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return;
            }

            try
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
            catch
            {
                // Best-effort cleanup of the temporary download.
            }
        }

        internal static bool TryParseArgs(string[] args, out Options options, out string error)
        {
            options = new Options();
            error = null;
            if (args == null)
            {
                error = "Missing -versionToInstall <version>.";
                return false;
            }

            for (int i = 0; i < args.Length; i++)
            {
                string argument = args[i] ?? string.Empty;
                string key = argument.ToLowerInvariant();
                if (key == "-h" || key == "--help" || key == "/?")
                {
                    options.Help = true;
                    continue;
                }

                if (key == "-versiontoinstall" || key == "--version" || key == "-version")
                {
                    if (!TryReadValue(args, ref i, argument, out string version, out error))
                    {
                        return false;
                    }

                    options.Version = version;
                    continue;
                }

                if (key == "-installdir" || key == "--install-dir")
                {
                    if (!TryReadValue(args, ref i, argument, out string directory, out error))
                    {
                        return false;
                    }

                    options.InstallDirectory = directory;
                    continue;
                }

                if (key == "-from" || key == "--from")
                {
                    if (!TryReadValue(args, ref i, argument, out string source, out error))
                    {
                        return false;
                    }

                    options.Source = source;
                    continue;
                }

                if (argument.StartsWith("-", StringComparison.Ordinal) || options.Version != null)
                {
                    error = "Unknown or duplicated argument: " + argument;
                    return false;
                }

                options.Version = argument;
            }

            if (options.Help)
            {
                return true;
            }

            if (string.IsNullOrWhiteSpace(options.Version))
            {
                error = "Missing -versionToInstall <version>.";
                return false;
            }

            return true;
        }

        private static bool TryReadValue(string[] args, ref int index, string option, out string value, out string error)
        {
            value = null;
            error = null;
            if (index + 1 >= args.Length || string.IsNullOrWhiteSpace(args[index + 1]))
            {
                error = "Missing value for " + option + ".";
                return false;
            }

            index++;
            value = args[index];
            return true;
        }

        internal static string NormalizeVersion(string version)
        {
            if (string.IsNullOrWhiteSpace(version))
            {
                throw new ArgumentException("Version cannot be empty.", nameof(version));
            }

            string trimmed = version.Trim();
            string normalized = trimmed.StartsWith("v", StringComparison.OrdinalIgnoreCase)
                ? "v" + trimmed.Substring(1)
                : "v" + trimmed;
            if (normalized.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
                normalized.Contains("..", StringComparison.Ordinal) ||
                normalized.Contains('/') ||
                normalized.Contains('\\'))
            {
                throw new ArgumentException("Invalid version name: " + version, nameof(version));
            }

            return normalized;
        }

        internal static string GetPlatformToken()
        {
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                return "win";
            }

            if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
            {
                return "osx";
            }

            if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
            {
                return "linux";
            }

            throw new PlatformNotSupportedException("Platform not supported.");
        }

        internal static string GetArchitectureToken(Architecture architecture)
        {
            return architecture switch
            {
                Architecture.X64 => "x64",
                Architecture.X86 => "x86",
                Architecture.Arm64 => "arm64",
                Architecture.Arm => "arm",
                _ => architecture.ToString().ToLowerInvariant()
            };
        }

        internal static async Task<string> DownloadReleaseAsync(string requestedVersion, CancellationToken cancellationToken)
        {
            string apiUrl = Environment.GetEnvironmentVariable("GITHUB_RELEASES_API_URL");
            if (string.IsNullOrWhiteSpace(apiUrl))
            {
                apiUrl = DefaultReleasesApiUrl;
            }

            using HttpClient client = new HttpClient { Timeout = TimeSpan.FromMinutes(10) };
            client.DefaultRequestHeaders.UserAgent.ParseAdd("Alis-Installer");
            string json = await client.GetStringAsync(apiUrl, cancellationToken);
            using JsonDocument document = JsonDocument.Parse(json);
            if (!TrySelectRelease(document.RootElement, requestedVersion, out JsonElement release))
            {
                throw new InvalidOperationException($"Release '{requestedVersion}' was not found.");
            }

            string downloadUrl = SelectAssetUrl(
                release,
                GetPlatformToken(),
                GetArchitectureToken(RuntimeInformation.OSArchitecture),
                RuntimeInformation.IsOSPlatform(OSPlatform.OSX));
            if (string.IsNullOrWhiteSpace(downloadUrl))
            {
                throw new InvalidOperationException($"No compatible asset was found for {requestedVersion}.");
            }

            string fileName = Path.GetFileName(new Uri(downloadUrl).AbsolutePath);
            if (string.IsNullOrWhiteSpace(fileName))
            {
                fileName = "package";
            }

            string destination = Path.Combine(
                Path.GetTempPath(),
                "alis-installer-" + Guid.NewGuid().ToString("N") + "-" + fileName);
            using HttpResponseMessage response = await client.GetAsync(
                downloadUrl,
                HttpCompletionOption.ResponseHeadersRead,
                cancellationToken);
            response.EnsureSuccessStatusCode();
            await using FileStream file = File.Create(destination);
            await using Stream stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            await stream.CopyToAsync(file, cancellationToken);
            return destination;
        }

        internal static bool TrySelectRelease(JsonElement root, string requestedVersion, out JsonElement release)
        {
            release = default;
            if (root.ValueKind != JsonValueKind.Array)
            {
                return false;
            }

            string wanted = requestedVersion.StartsWith("v", StringComparison.OrdinalIgnoreCase)
                ? requestedVersion
                : "v" + requestedVersion;
            bool latest = string.Equals(requestedVersion, LatestVersion, StringComparison.OrdinalIgnoreCase);
            bool foundFirst = false;
            foreach (JsonElement candidate in root.EnumerateArray())
            {
                if (candidate.ValueKind != JsonValueKind.Object)
                {
                    continue;
                }

                if (latest && !foundFirst)
                {
                    release = candidate;
                    foundFirst = true;
                    continue;
                }

                if (candidate.TryGetProperty("tag_name", out JsonElement tag) &&
                    tag.ValueKind == JsonValueKind.String)
                {
                    string tagName = tag.GetString();
                    if (string.Equals(tagName, requestedVersion, StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(tagName, wanted, StringComparison.OrdinalIgnoreCase))
                    {
                        release = candidate;
                        return true;
                    }
                }
            }

            return foundFirst;
        }

        internal static string SelectAssetUrl(JsonElement release, string platform, string architecture, bool preferDmg)
        {
            if (release.ValueKind != JsonValueKind.Object ||
                !release.TryGetProperty("assets", out JsonElement assets) ||
                assets.ValueKind != JsonValueKind.Array)
            {
                return null;
            }

            string token = platform + "-" + architecture;
            string fallback = null;
            foreach (JsonElement asset in assets.EnumerateArray())
            {
                if (asset.ValueKind != JsonValueKind.Object ||
                    !asset.TryGetProperty("name", out JsonElement nameElement) ||
                    nameElement.ValueKind != JsonValueKind.String ||
                    !asset.TryGetProperty("browser_download_url", out JsonElement urlElement) ||
                    urlElement.ValueKind != JsonValueKind.String)
                {
                    continue;
                }

                string name = nameElement.GetString() ?? string.Empty;
                string url = urlElement.GetString();
                if (string.IsNullOrWhiteSpace(url) ||
                    name.IndexOf(token, StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }

                bool isDmg = name.EndsWith(".dmg", StringComparison.OrdinalIgnoreCase);
                bool isZip = name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase);
                if ((preferDmg && isDmg) || (!preferDmg && isZip))
                {
                    return url;
                }

                if (fallback == null && (isDmg || isZip))
                {
                    fallback = url;
                }
            }

            return fallback;
        }

        internal static void InstallPackage(string packagePath, string targetDirectory)
        {
            string fullTarget = Path.GetFullPath(targetDirectory);
            string parent = Path.GetDirectoryName(fullTarget);
            if (string.IsNullOrEmpty(parent))
            {
                throw new InvalidOperationException("Invalid target directory: " + targetDirectory);
            }

            Directory.CreateDirectory(parent);
            string staging = Path.Combine(parent, ".staging-" + Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(staging);
                if (Directory.Exists(packagePath))
                {
                    CopyDirectory(packagePath, staging);
                }
                else if (packagePath.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                {
                    ZipFile.ExtractToDirectory(packagePath, staging, true);
                }
                else if (packagePath.EndsWith(".dmg", StringComparison.OrdinalIgnoreCase))
                {
                    ExtractDmg(packagePath, staging);
                }
                else
                {
                    throw new NotSupportedException("Unsupported package (expected .zip, .dmg or directory): " + packagePath);
                }

                if (Directory.Exists(fullTarget))
                {
                    Directory.Delete(fullTarget, true);
                }

                Directory.Move(staging, fullTarget);
            }
            catch
            {
                TryDeleteDirectory(staging);
                throw;
            }
        }

        private static void ExtractDmg(string packagePath, string destinationDirectory)
        {
            if (!OperatingSystem.IsMacOS())
            {
                throw new PlatformNotSupportedException("DMG packages can only be installed on macOS.");
            }

            string mountPoint = Path.Combine(Path.GetTempPath(), "alis-installer-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(mountPoint);
            try
            {
                RunProcess("hdiutil", "attach", Path.GetFullPath(packagePath), "-nobrowse", "-readonly", "-mountpoint", mountPoint);
                CopyDirectory(mountPoint, destinationDirectory);
            }
            finally
            {
                try
                {
                    RunProcess("hdiutil", "detach", mountPoint);
                }
                catch
                {
                    // Best-effort detach; the mount point cleanup below still runs.
                }

                TryDeleteDirectory(mountPoint);
            }
        }

        private static void RunProcess(string fileName, params string[] arguments)
        {
            ProcessStartInfo startInfo = new ProcessStartInfo
            {
                FileName = fileName,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            for (int i = 0; i < arguments.Length; i++)
            {
                startInfo.ArgumentList.Add(arguments[i]);
            }

            using Process process = Process.Start(startInfo);
            if (process == null)
            {
                throw new InvalidOperationException("Could not start " + fileName + ".");
            }

            Task<string> outputTask = process.StandardOutput.ReadToEndAsync();
            Task<string> errorTask = process.StandardError.ReadToEndAsync();
            process.WaitForExit();
            errorTask.GetAwaiter().GetResult();
            outputTask.GetAwaiter().GetResult();
            if (process.ExitCode != 0)
            {
                throw new InvalidOperationException($"{fileName} failed with exit code {process.ExitCode}: {errorTask.Result.Trim()}");
            }
        }

        private static void CopyDirectory(string sourceDirectory, string destinationDirectory)
        {
            Directory.CreateDirectory(destinationDirectory);
            foreach (string directory in Directory.EnumerateDirectories(sourceDirectory, "*", SearchOption.AllDirectories))
            {
                Directory.CreateDirectory(Path.Combine(destinationDirectory, Path.GetRelativePath(sourceDirectory, directory)));
            }

            foreach (string file in Directory.EnumerateFiles(sourceDirectory, "*", SearchOption.AllDirectories))
            {
                string destination = Path.Combine(destinationDirectory, Path.GetRelativePath(sourceDirectory, file));
                File.Copy(file, destination, true);
            }
        }

        private static void TryDeleteDirectory(string path)
        {
            try
            {
                if (Directory.Exists(path))
                {
                    Directory.Delete(path, true);
                }
            }
            catch
            {
                // Best-effort cleanup.
            }
        }

        private static void PrintUsage()
        {
            Console.WriteLine("Alis Installer");
            Console.WriteLine("Usage: Alis.App.Installer -versionToInstall <version> [-installDir <directory>] [-from <zip|dmg|directory>]");
        }
    }
}
