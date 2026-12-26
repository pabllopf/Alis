// --------------------------------------------------------------------------
//  File:InstallerTests.cs
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.IO;
using System.IO.Compression;
using System.Text.Json;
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
        public void NormalizeVersion_PrefixesVAndRejectsTraversal()
        {
            Assert.Equal("v1.5.6", Installer.NormalizeVersion("1.5.6"));
            Assert.Equal("v1.5.6", Installer.NormalizeVersion("V1.5.6"));
            Assert.Throws<ArgumentException>(() => Installer.NormalizeVersion("../1.5.6"));
            Assert.Throws<ArgumentException>(() => Installer.NormalizeVersion("1/5"));
            Assert.Throws<ArgumentException>(() => Installer.NormalizeVersion(" "));
        }

        [Fact]
        public void SelectReleaseAndAsset_MatchesRequestedTagAndRid()
        {
            string json = """
                          [
                            {
                              "tag_name": "v1.4.0",
                              "assets": [
                                { "name": "Alis_osx-arm64.dmg", "browser_download_url": "https://example.test/old.dmg" }
                              ]
                            },
                            {
                              "tag_name": "v1.5.6",
                              "assets": [
                                { "name": "Alis_win-x64.zip", "browser_download_url": "https://example.test/win.zip" },
                                { "name": "Alis_linux-arm64.zip", "browser_download_url": "https://example.test/linux.zip" },
                                { "name": "Alis_osx-arm64.dmg", "browser_download_url": "https://example.test/osx.dmg" }
                              ]
                            }
                          ]
                          """;
            using JsonDocument document = JsonDocument.Parse(json);
            Assert.True(Installer.TrySelectRelease(document.RootElement, "1.5.6", out JsonElement release));
            Assert.Equal("https://example.test/win.zip", Installer.SelectAssetUrl(release, "win", "x64", false));
            Assert.Equal("https://example.test/linux.zip", Installer.SelectAssetUrl(release, "linux", "arm64", false));
            Assert.Equal("https://example.test/osx.dmg", Installer.SelectAssetUrl(release, "osx", "arm64", true));
            Assert.Null(Installer.SelectAssetUrl(release, "osx", "x64", true));
            Assert.False(Installer.TrySelectRelease(document.RootElement, "9.9.9", out _));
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
        public void Program_MainWithoutArguments_ReturnsUsageError()
        {
            Assert.Equal(2, Program.Main(Array.Empty<string>()));
        }

        private sealed class TempFolder : IDisposable
        {
            public TempFolder()
            {
                Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "alis-installer-test-" + Guid.NewGuid().ToString("N"));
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
