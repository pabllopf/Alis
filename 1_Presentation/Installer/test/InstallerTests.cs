// --------------------------------------------------------------------------
//  File:InstallerTests.cs
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.IO;
using System.IO.Compression;
using System.Threading.Tasks;
using Xunit;

namespace Alis.App.Installer.Test
{
    /// <summary>
    ///     Focused tests for the minimal installer CLI and package pipeline.
    /// </summary>
    public class InstallerTests
    {
        [Fact]
        public void ParseArgs_ReadsHubCommandLine()
        {
            bool parsed = Installer.TryParseArgs(
                new[] {"-versionToInstall", "1.5.6", "-installDir", "/tmp/editors", "-from", "/tmp/pkg.zip"},
                out Installer.Options options,
                out string error);

            Assert.True(parsed);
            Assert.Null(error);
            Assert.Equal("1.5.6", options.Version);
            Assert.Equal("/tmp/editors", options.InstallDirectory);
            Assert.Equal("/tmp/pkg.zip", options.Source);
        }

        [Fact]
        public void ParseArgs_SupportsHelpAndRejectsMissingVersion()
        {
            Assert.True(Installer.TryParseArgs(new[] {"--help"}, out Installer.Options help, out _));
            Assert.True(help.Help);

            Assert.False(Installer.TryParseArgs(Array.Empty<string>(), out _, out string error));
            Assert.Contains("versionToInstall", error, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public void ParseArgs_RejectsUnknownOrIncompleteOptions()
        {
            Assert.False(Installer.TryParseArgs(new[] {"-wat"}, out _, out _));
            Assert.False(Installer.TryParseArgs(new[] {"-versionToInstall"}, out _, out string error));
            Assert.Contains("Missing value", error, StringComparison.OrdinalIgnoreCase);
            Assert.False(Installer.TryParseArgs(new[] {"-versionToInstall", "1.0.0", "extra"}, out _, out _));
        }

        [Fact]
        public void NormalizeVersion_PrefixesVAndRejectsTraversal()
        {
            Assert.Equal("v1.5.6", Installer.NormalizeVersion("1.5.6"));
            Assert.Equal("v1.5.6", Installer.NormalizeVersion("V1.5.6"));
            Assert.Throws<ArgumentException>(() => Installer.NormalizeVersion("../1.5.6"));
            Assert.Throws<ArgumentException>(() => Installer.NormalizeVersion("1/5"));
            Assert.Throws<ArgumentException>(() => Installer.NormalizeVersion(" "));
        }

        [Fact]
        public void GetDownloadUrl_UsesDeterministicReleaseAssets()
        {
            Assert.Equal(
                "https://github.com/pabllopf/Alis/releases/download/v1.5.6/Alis_win-x64.zip",
                Installer.GetDownloadUrl("1.5.6", "win-x64"));
            Assert.Equal(
                "https://github.com/pabllopf/Alis/releases/download/v1.5.6/Alis_linux-arm64.zip",
                Installer.GetDownloadUrl("v1.5.6", "linux-arm64"));
            Assert.Equal(
                "https://github.com/pabllopf/Alis/releases/download/v1.5.6/Alis_osx-arm64.dmg",
                Installer.GetDownloadUrl("1.5.6", "osx-arm64"));
            Assert.Equal(
                "https://github.com/pabllopf/Alis/releases/latest/download/Alis_osx-arm64.dmg",
                Installer.GetDownloadUrl("LATEST", "osx-arm64"));
            Assert.Throws<ArgumentException>(() => Installer.GetDownloadUrl("../1.5.6", "win-x64"));
        }

        [Fact]
        public void InstallPackage_FromDirectory_CopiesAndReplacesTarget()
        {
            using TempFolder temp = new TempFolder();
            string source = Path.Combine(temp.Path, "source");
            Directory.CreateDirectory(Path.Combine(source, "bin"));
            File.WriteAllText(Path.Combine(source, "bin", "Alis.App.Engine"), "engine");
            string target = Path.Combine(temp.Path, "editors", "v1.5.6");
            Directory.CreateDirectory(target);
            File.WriteAllText(Path.Combine(target, "stale.txt"), "old");

            Installer.InstallPackage(source, target);

            Assert.True(File.Exists(Path.Combine(target, "bin", "Alis.App.Engine")));
            Assert.False(File.Exists(Path.Combine(target, "stale.txt")));
        }

        [Fact]
        public void InstallPackage_FromZip_ExtractsToTarget()
        {
            using TempFolder temp = new TempFolder();
            string package = Path.Combine(temp.Path, "package.zip");
            using (ZipArchive archive = ZipFile.Open(package, ZipArchiveMode.Create))
            {
                ZipArchiveEntry entry = archive.CreateEntry("Editor/readme.txt");
                using StreamWriter writer = new StreamWriter(entry.Open());
                writer.Write("installed");
            }

            string target = Path.Combine(temp.Path, "editors", "v1.5.6");
            Installer.InstallPackage(package, target);

            Assert.Equal("installed", File.ReadAllText(Path.Combine(target, "Editor", "readme.txt")));
        }

        [Fact]
        public void InstallPackage_UnsupportedFile_Throws()
        {
            using TempFolder temp = new TempFolder();
            string file = Path.Combine(temp.Path, "package.tar");
            File.WriteAllText(file, "data");

            Assert.Throws<NotSupportedException>(() =>
                Installer.InstallPackage(file, Path.Combine(temp.Path, "editors", "v1")));
        }

        [Fact]
        public async Task RunAsync_WithLocalDirectory_InstallsRequestedVersion()
        {
            using TempFolder temp = new TempFolder();
            string source = Path.Combine(temp.Path, "source");
            Directory.CreateDirectory(source);
            File.WriteAllText(Path.Combine(source, "Alis.App.Engine"), "engine");
            string installRoot = Path.Combine(temp.Path, "editors");

            int exitCode = await Installer.RunAsync(new[]
            {
                "-versionToInstall", "1.5.6",
                "-installDir", installRoot,
                "-from", source
            });

            Assert.Equal(0, exitCode);
            Assert.True(File.Exists(Path.Combine(installRoot, "v1.5.6", "Alis.App.Engine")));
        }

        [Fact]
        public void Main_WithoutArguments_ReturnsUsageError()
        {
            Assert.Equal(2, Installer.Main(Array.Empty<string>()));
        }

        private sealed class TempFolder : IDisposable
        {
            public TempFolder()
            {
                Path = System.IO.Path.Combine(
                    System.IO.Path.GetTempPath(),
                    "alis-installer-test-" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(Path);
            }

            public string Path { get; }

            public void Dispose()
            {
                if (Directory.Exists(Path))
                {
                    Directory.Delete(Path, true);
                }
            }
        }
    }
}
