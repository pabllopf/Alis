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
using System.Threading;
using System.Threading.Tasks;

namespace Alis.App.Installer
{
    /// <summary>
    ///     Minimal installer: downloads the deterministic Alis_{rid} release asset from GitHub
    ///     and installs it atomically into Editor/v&lt;version&gt;.
    /// </summary>
    public static class Installer
    {
        private const string ReleasesBaseUrl = "https://github.com/pabllopf/Alis/releases";
        private const string LatestVersion = "latest";
        private const string MissingVersionError = "Missing -versionToInstall <version>.";

        internal sealed class Options
        {
            public string Version { get; set; }
            public string InstallDirectory { get; set; }
            public string Source { get; set; }
            public bool Help { get; set; }
        }

        /// <summary>Process entry point.</summary>
        public static int Main(string[] args) => RunAsync(args).GetAwaiter().GetResult();

        internal static async Task<int> RunAsync(string[] args)
        {
            if (!TryParseArgs(args, out Options options, out string parseError))
            {
                if (!string.IsNullOrEmpty(parseError))
                    Console.Error.WriteLine(parseError);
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
                string version = NormalizeVersion(options.Version);
                string targetDirectory = Path.Combine(installRoot, version);
                string package = options.Source;
                if (string.IsNullOrWhiteSpace(package))
                {
                    Console.WriteLine($"Downloading {version}...");
                    package = downloadedFile = await DownloadPackageAsync(options.Version);
                }

                if (!File.Exists(package) && !Directory.Exists(package))
                    throw new FileNotFoundException("Package not found: " + package);
                Console.WriteLine($"Installing {version} into {targetDirectory}");
                InstallPackage(package, targetDirectory);
                Console.WriteLine($"Installed {version}.");
                return 0;
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine("Install failed: " + exception.Message);
                return 1;
            }
            finally
            {
                DeleteTempFile(downloadedFile);
            }
        }

        internal static bool TryParseArgs(string[] args, out Options options, out string error)
        {
            options = new Options();
            error = null;
            for (int i = 0; args != null && i < args.Length; i++)
            {
                string argument = args[i] ?? string.Empty;
                switch (argument.ToLowerInvariant())
                {
                    case "-h":
                    case "--help":
                    case "/?":
                        options.Help = true;
                        break;
                    case "-versiontoinstall":
                    case "--version":
                        if (!TryReadValue(args, ref i, out string version))
                            return Fail("Missing value for " + argument + ".", out error);
                        options.Version = version;
                        break;
                    case "-installdir":
                    case "--install-dir":
                        if (!TryReadValue(args, ref i, out string directory))
                            return Fail("Missing value for " + argument + ".", out error);
                        options.InstallDirectory = directory;
                        break;
                    case "-from":
                    case "--from":
                        if (!TryReadValue(args, ref i, out string source))
                            return Fail("Missing value for " + argument + ".", out error);
                        options.Source = source;
                        break;
                    default:
                        return Fail("Unknown argument: " + argument, out error);
                }
            }

            if (!options.Help && string.IsNullOrWhiteSpace(options.Version))
                return Fail(MissingVersionError, out error);
            return true;
        }

        private static bool TryReadValue(string[] args, ref int index, out string value)
        {
            value = index + 1 < args.Length ? args[index + 1] : null;
            if (string.IsNullOrWhiteSpace(value))
                return false;
            index++;
            return true;
        }

        private static bool Fail(string message, out string error)
        {
            error = message;
            return false;
        }

        internal static string NormalizeVersion(string version)
        {
            if (string.IsNullOrWhiteSpace(version))
                throw new ArgumentException("Version cannot be empty.", nameof(version));
            string normalized = "v" + version.Trim().TrimStart('v', 'V');
            if (normalized.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
                normalized.Contains("..", StringComparison.Ordinal) ||
                normalized.Contains('/') ||
                normalized.Contains('\\'))
            {
                throw new ArgumentException("Invalid version name: " + version, nameof(version));
            }

            return normalized;
        }

        internal static string GetRuntimeIdentifier() =>
            GetPlatformToken() + "-" + GetArchitectureToken(RuntimeInformation.OSArchitecture);

        internal static string GetDownloadUrl(string version, string runtimeIdentifier)
        {
            string release = string.Equals(version, LatestVersion, StringComparison.OrdinalIgnoreCase)
                ? "latest/download"
                : "download/" + NormalizeVersion(version);
            string extension = runtimeIdentifier.StartsWith("osx-", StringComparison.OrdinalIgnoreCase)
                ? ".dmg"
                : ".zip";
            return $"{ReleasesBaseUrl}/{release}/Alis_{runtimeIdentifier}{extension}";
        }

        private static string GetPlatformToken() =>
            OperatingSystem.IsWindows() ? "win" :
            OperatingSystem.IsMacOS() ? "osx" :
            OperatingSystem.IsLinux() ? "linux" :
            throw new PlatformNotSupportedException("Platform not supported.");

        private static string GetArchitectureToken(Architecture architecture) => architecture switch
        {
            Architecture.X64 => "x64",
            Architecture.X86 => "x86",
            Architecture.Arm64 => "arm64",
            Architecture.Arm => "arm",
            _ => architecture.ToString().ToLowerInvariant()
        };

        private static async Task<string> DownloadPackageAsync(string requestedVersion)
        {
            string url = GetDownloadUrl(requestedVersion, GetRuntimeIdentifier());
            string destination = Path.Combine(
                Path.GetTempPath(),
                $"alis-installer-{Guid.NewGuid():N}{Path.GetExtension(url)}");
            try
            {
                using HttpClient client = new HttpClient { Timeout = TimeSpan.FromMinutes(10) };
                client.DefaultRequestHeaders.UserAgent.ParseAdd("Alis-Installer");
                using CancellationTokenSource timeout = new CancellationTokenSource(TimeSpan.FromMinutes(10));
                using HttpResponseMessage response = await client.GetAsync(
                    url,
                    HttpCompletionOption.ResponseHeadersRead,
                    timeout.Token);
                if (!response.IsSuccessStatusCode)
                {
                    throw new InvalidOperationException(
                        $"Download failed ({(int)response.StatusCode}) for {requestedVersion}: {url}");
                }

                await using Stream stream = await response.Content.ReadAsStreamAsync(timeout.Token);
                await using FileStream file = File.Create(destination);
                await stream.CopyToAsync(file, timeout.Token);
                return destination;
            }
            catch
            {
                DeleteTempFile(destination);
                throw;
            }
        }

        internal static void InstallPackage(string packagePath, string targetDirectory)
        {
            string fullTarget = Path.GetFullPath(targetDirectory);
            string parent = Path.GetDirectoryName(fullTarget);
            if (string.IsNullOrEmpty(parent))
                throw new InvalidOperationException("Invalid target directory: " + targetDirectory);
            Directory.CreateDirectory(parent);
            string staging = Path.Combine(parent, ".staging-" + Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(staging);
                if (Directory.Exists(packagePath))
                    CopyDirectory(packagePath, staging);
                else if (packagePath.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                    ZipFile.ExtractToDirectory(packagePath, staging, true);
                else if (packagePath.EndsWith(".dmg", StringComparison.OrdinalIgnoreCase))
                    ExtractDmg(packagePath, staging);
                else
                    throw new NotSupportedException(
                        "Unsupported package (expected .zip, .dmg or directory): " + packagePath);
                if (Directory.Exists(fullTarget))
                    Directory.Delete(fullTarget, true);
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
                throw new PlatformNotSupportedException("DMG packages can only be installed on macOS.");
            string mountPoint = Path.Combine(Path.GetTempPath(), "alis-installer-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(mountPoint);
            try
            {
                RunProcess(
                    "hdiutil",
                    "attach",
                    Path.GetFullPath(packagePath),
                    "-nobrowse",
                    "-readonly",
                    "-mountpoint",
                    mountPoint);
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
                    // Best-effort detach; mount-point cleanup still runs.
                }

                TryDeleteDirectory(mountPoint);
            }
        }

        private static void RunProcess(string fileName, params string[] arguments)
        {
            ProcessStartInfo startInfo = new ProcessStartInfo { FileName = fileName, UseShellExecute = false };
            foreach (string argument in arguments)
                startInfo.ArgumentList.Add(argument);
            using Process process = Process.Start(startInfo)
                ?? throw new InvalidOperationException("Could not start " + fileName + ".");
            process.WaitForExit();
            if (process.ExitCode != 0)
                throw new InvalidOperationException($"{fileName} failed with exit code {process.ExitCode}.");
        }

        private static void CopyDirectory(string sourceDirectory, string destinationDirectory)
        {
            Directory.CreateDirectory(destinationDirectory);
            foreach (string file in Directory.EnumerateFiles(sourceDirectory, "*", SearchOption.AllDirectories))
            {
                string destination = Path.Combine(destinationDirectory, Path.GetRelativePath(sourceDirectory, file));
                Directory.CreateDirectory(Path.GetDirectoryName(destination));
                File.Copy(file, destination, true);
            }
        }

        private static void DeleteTempFile(string path)
        {
            try
            {
                if (!string.IsNullOrEmpty(path) && File.Exists(path))
                    File.Delete(path);
            }
            catch
            {
                // Best-effort cleanup of the temporary download.
            }
        }

        private static void TryDeleteDirectory(string path)
        {
            try
            {
                if (Directory.Exists(path))
                    Directory.Delete(path, true);
            }
            catch
            {
                // Best-effort cleanup.
            }
        }

        private static void PrintUsage()
        {
            Console.WriteLine("Alis Installer");
            Console.WriteLine(
                "Usage: Alis.App.Installer -versionToInstall <version|latest> [-installDir <directory>] [-from <zip|dmg|directory>]");
        }
    }
}
