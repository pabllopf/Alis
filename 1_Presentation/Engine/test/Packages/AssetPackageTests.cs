using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using Alis.App.Engine.Core;
using Alis.App.Engine.Engine2D;
using Alis.App.Engine.Entity;
using Alis.App.Engine.Menus;
using Alis.App.Engine.Packages;
using Alis.App.Engine.Windows;
using Alis.Extension.Graphic.Ui;
using Xunit;

namespace Alis.App.Engine.Test.Packages
{
    /// <summary>
    ///     Covers portable Alis asset package export, inspection, import, conflict handling,
    ///     corruption rejection and dialog/menu integration.
    /// </summary>
    public class AssetPackageTests
    {
        /// <summary>Export creates a shareable package with manifest, hashes and metadata sidecars.</summary>
        [Fact]
        public void Export_CreatesVerifiedPackageAndExcludesGeneratedFiles()
        {
            string root = CreateTempRoot();
            try
            {
                string project = Path.Combine(root, "ProjectA");
                byte[] image = {1, 2, 3, 4, 5, 6, 7, 8};
                byte[] script = Encoding.UTF8.GetBytes("public class Player {}\n");
                string imagePath = "Assets/Textures/Hero.png";
                string scriptPath = "Assets/Scripts/Player.cs";
                WriteAsset(project, imagePath, image);
                WriteAsset(project, scriptPath, script);
                string assetId = Guid.NewGuid().ToString("N");
                WriteText(project, imagePath + ".meta", CreateMetadata(assetId, image));
                WriteText(project, "Assets/Generated/Textures/derived.json", "{}");
                WriteText(project, "Assets/Generated/ignored.txt", "generated");
                WriteText(project, "Assets/ignored.tmp", "temp");
                WriteText(project, "Assets/.DS_Store", "hidden");
                WriteText(project, "Assets/Orphan.meta", "{}");

                List<string> listed = AssetPackageService.ListProjectAssets(project);
                Assert.Equal(new[] {scriptPath, imagePath}, listed);

                string output = Path.Combine(root, "Exports", "HeroPack");
                AssetPackageExportOptions options = new AssetPackageExportOptions
                {
                    PackageName = "Hero Pack",
                    Version = "1.2.3",
                    Author = "Alis Tester",
                    Description = "Reusable hero assets.",
                    CreatedUtc = "2026-01-02T03:04:05Z",
                    AssetPaths = new List<string> {scriptPath, imagePath, imagePath}
                };
                Assert.True(AssetPackageService.Export(project, output, options, out AssetPackageExportResult result,
                    out string error), error);
                Assert.Equal(output + ".alispkg", result.PackagePath);
                Assert.True(File.Exists(result.PackagePath));
                Assert.Equal(2, result.AssetCount);
                Assert.Equal(image.Length + script.Length, result.TotalBytes);

                Assert.True(AssetPackageService.TryInspect(result.PackagePath, out AssetPackageManifest inspected,
                    out error), error);
                Assert.Equal(AssetPackageManifest.FormatName, inspected.Format);
                Assert.Equal(1, inspected.FormatVersion);
                Assert.Equal("Hero Pack", inspected.Name);
                Assert.Equal("1.2.3", inspected.Version);
                Assert.Equal("Alis Tester", inspected.Author);
                Assert.Equal("Reusable hero assets.", inspected.Description);
                Assert.Equal("2026-01-02T03:04:05Z", inspected.CreatedUtc);
                Assert.Equal(EngineCli.Version, inspected.EditorVersion);
                Assert.Equal(2, inspected.Assets.Count);
                AssetPackageAssetInfo scriptInfo = inspected.Assets[0];
                Assert.Equal(scriptPath, scriptInfo.Path);
                Assert.Equal(script.Length, scriptInfo.Size);
                Assert.False(scriptInfo.HasMetadata);
                AssetPackageAssetInfo hero = inspected.Assets[1];
                Assert.Equal(imagePath, hero.Path);
                Assert.Equal(image.Length, hero.Size);
                Assert.True(hero.HasMetadata);
                Assert.Equal(64, hero.Sha256.Length);
                Assert.Equal(64, hero.MetadataSha256.Length);

                string manifestJson = AssetPackageService.SerializeManifest(inspected);
                Assert.True(AssetPackageService.TryDeserializeManifest(manifestJson, out AssetPackageManifest roundTrip,
                    out error), error);
                Assert.Equal(inspected.Name, roundTrip.Name);
                Assert.Equal(inspected.Assets.Count, roundTrip.Assets.Count);
                Assert.Equal(scriptInfo.Sha256, roundTrip.Assets[0].Sha256);

                Assert.False(AssetPackageService.Export(project, output,
                    new AssetPackageExportOptions { PackageName = "Test" },
                    out _, out string emptyError));
                Assert.Contains("asset", emptyError, StringComparison.OrdinalIgnoreCase);
                Assert.False(AssetPackageService.Export(project, output,
                    new AssetPackageExportOptions { PackageName = "Test", AssetPaths = { "Assets/../Outside.png" } },
                    out _, out string invalidError));
                Assert.Contains("inside", invalidError, StringComparison.OrdinalIgnoreCase);
                Assert.False(AssetPackageService.Export(project, output,
                    new AssetPackageExportOptions { PackageName = "Test", AssetPaths = {"Assets/Missing.png"} },
                    out _, out string missingError));
                Assert.Contains("not found", missingError, StringComparison.OrdinalIgnoreCase);
                Assert.False(AssetPackageService.Export(project, output,
                    new AssetPackageExportOptions { PackageName = "Test", AssetPaths = { imagePath + ".meta" } },
                    out _, out string metaError));
                Assert.Contains("sidecar", metaError, StringComparison.OrdinalIgnoreCase);
                Assert.Equal("Hero Pack-1.2.3.alispkg",
                    AssetPackageService.SuggestPackageFileName("Hero Pack", "1.2.3"));
            }
            finally
            {
                DeleteDirectory(root);
            }
        }

        /// <summary>Import verifies checksums, preserves metadata and supports skip/overwrite/keep-both policies.</summary>
        [Fact]
        public void Import_RoundTripsAndResolvesConflicts()
        {
            string root = CreateTempRoot();
            try
            {
                string sourceProject = Path.Combine(root, "Source");
                string targetProject = Path.Combine(root, "Target");
                byte[] hero = {9, 8, 7, 6, 5};
                byte[] script = Encoding.UTF8.GetBytes("public class SharedScript {}\n");
                string heroPath = "Assets/Sprites/Hero.png";
                string scriptPath = "Assets/Scripts/SharedScript.cs";
                WriteAsset(sourceProject, heroPath, hero);
                WriteAsset(sourceProject, scriptPath, script);
                string originalMeta = CreateMetadata(Guid.NewGuid().ToString("N"), hero);
                WriteText(sourceProject, heroPath + ".meta", originalMeta);
                string package = Path.Combine(root, "Hero.alispkg");
                Assert.True(AssetPackageService.Export(sourceProject, package,
                    new AssetPackageExportOptions
                    {
                        PackageName = "Hero",
                        Version = "1.0.0",
                        AssetPaths = new List<string> {heroPath, scriptPath}
                    }, out _, out string error), error);

                Directory.CreateDirectory(Path.Combine(targetProject, "Assets"));
                Assert.True(AssetPackageService.Import(targetProject, package,
                    AssetPackageImportConflictPolicy.SkipExisting, out AssetPackageImportResult imported,
                    out error), error);
                Assert.Equal(2, imported.ImportedAssets.Count);
                Assert.Empty(imported.SkippedAssets);
                Assert.Empty(imported.RenamedAssets);
                Assert.Equal(ReadAll(targetProject, heroPath), hero);
                Assert.Equal(ReadAll(targetProject, scriptPath), script);
                Assert.Equal(originalMeta, File.ReadAllText(Path.Combine(targetProject, heroPath + ".meta")));

                Assert.True(AssetPackageService.Import(targetProject, package,
                    AssetPackageImportConflictPolicy.SkipExisting, out AssetPackageImportResult skipped,
                    out error), error);
                Assert.Empty(skipped.ImportedAssets);
                Assert.Equal(2, skipped.SkippedAssets.Count);

                WriteAsset(targetProject, heroPath, new byte[] {1, 1, 1});
                string existingMeta = CreateMetadata(Guid.NewGuid().ToString("N"), new byte[] {1, 1, 1});
                WriteText(targetProject, heroPath + ".meta", existingMeta);
                WriteText(targetProject, scriptPath, "old");
                Assert.True(AssetPackageService.Import(targetProject, package,
                    AssetPackageImportConflictPolicy.Overwrite, out AssetPackageImportResult overwritten,
                    out error), error);
                Assert.Equal(2, overwritten.ImportedAssets.Count);
                Assert.Equal(hero, ReadAll(targetProject, heroPath));
                Assert.Equal(script, ReadAll(targetProject, scriptPath));
                Assert.Equal(existingMeta, File.ReadAllText(Path.Combine(targetProject, heroPath + ".meta")));

                Assert.True(AssetPackageService.Import(targetProject, package,
                    AssetPackageImportConflictPolicy.KeepBoth, out AssetPackageImportResult kept,
                    out error), error);
                Assert.Equal(2, kept.ImportedAssets.Count);
                Assert.Equal(2, kept.RenamedAssets.Count);
                Assert.Contains(kept.RenamedAssets, item => item.OriginalPath == heroPath &&
                                                             item.ImportedPath == "Assets/Sprites/Hero (1).png");
                Assert.Contains(kept.RenamedAssets, item => item.OriginalPath == scriptPath &&
                                                             item.ImportedPath ==
                                                             "Assets/Scripts/SharedScript (1).cs");
                Assert.Equal(hero, ReadAll(targetProject, "Assets/Sprites/Hero (1).png"));
                Assert.Equal(script, ReadAll(targetProject, "Assets/Scripts/SharedScript (1).cs"));
                Assert.False(File.Exists(Path.Combine(targetProject, heroPath + ".meta.1")));

                AssetMetadata oldMeta = ReadMetadata(targetProject, heroPath);
                AssetMetadata keptMeta = ReadMetadata(targetProject, "Assets/Sprites/Hero (1).png");
                Assert.NotEqual(oldMeta.AssetId, keptMeta.AssetId);
                Assert.NotEqual(originalMeta, File.ReadAllText(Path.Combine(targetProject,
                    "Assets/Sprites/Hero (1).png.meta")));
                Assert.True(kept.ImportedBytes > 0);
            }
            finally
            {
                DeleteDirectory(root);
            }
        }

        /// <summary>Unsafe, malformed, missing or tampered packages are rejected before writing project assets.</summary>
        [Fact]
        public void Import_RejectsMalformedAndUnsafePackages()
        {
            string root = CreateTempRoot();
            try
            {
                string project = Path.Combine(root, "Project");
                Directory.CreateDirectory(Path.Combine(project, "Assets"));
                byte[] payload = Encoding.UTF8.GetBytes("hello");
                string sha = Sha256(payload);

                string missingManifest = Path.Combine(root, "missing.alispkg");
                CreateZip(missingManifest, new Dictionary<string, byte[]>
                {
                    {"payload/Assets/a.txt", payload}
                });
                Assert.False(AssetPackageService.TryInspect(missingManifest, out _, out string error));
                Assert.False(string.IsNullOrEmpty(error));

                string wrongFormat = Path.Combine(root, "format.alispkg");
                CreateZip(wrongFormat, new Dictionary<string, byte[]>
                {
                    {"alis-package.json", Encoding.UTF8.GetBytes("{\"Format\":\"other\",\"FormatVersion\":1}")}
                });
                Assert.False(AssetPackageService.TryInspect(wrongFormat, out _, out error));
                Assert.Contains("format", error, StringComparison.OrdinalIgnoreCase);

                string traversal = Path.Combine(root, "traversal.alispkg");
                CreateZip(traversal, new Dictionary<string, byte[]>
                {
                    {"alis-package.json", Encoding.UTF8.GetBytes(BuildManifest("Assets/../outside.txt", payload.Length, sha))},
                    {"payload/Assets/../outside.txt", payload}
                });
                Assert.False(AssetPackageService.Import(project, traversal,
                    AssetPackageImportConflictPolicy.SkipExisting, out _, out error));
                Assert.False(File.Exists(Path.Combine(project, "outside.txt")));

                string invalidPrefix = Path.Combine(root, "prefix.alispkg");
                CreateZip(invalidPrefix, new Dictionary<string, byte[]>
                {
                    {"alis-package.json", Encoding.UTF8.GetBytes(BuildManifest("Outside/a.txt", payload.Length, sha))},
                    {"payload/Outside/a.txt", payload}
                });
                Assert.False(AssetPackageService.Import(project, invalidPrefix,
                    AssetPackageImportConflictPolicy.SkipExisting, out _, out error));

                string tampered = Path.Combine(root, "tampered.alispkg");
                CreateZip(tampered, new Dictionary<string, byte[]>
                {
                    {"alis-package.json", Encoding.UTF8.GetBytes(BuildManifest("Assets/a.txt", payload.Length, sha))},
                    {"payload/Assets/a.txt", Encoding.UTF8.GetBytes("HELLO")}
                });
                Assert.False(AssetPackageService.Import(project, tampered,
                    AssetPackageImportConflictPolicy.SkipExisting, out _, out error));
                Assert.Contains("SHA-256", error, StringComparison.OrdinalIgnoreCase);
                Assert.False(File.Exists(Path.Combine(project, "Assets", "a.txt")));

                string missingPayload = Path.Combine(root, "missing-payload.alispkg");
                CreateZip(missingPayload, new Dictionary<string, byte[]>
                {
                    {"alis-package.json", Encoding.UTF8.GetBytes(BuildManifest("Assets/a.txt", payload.Length, sha))}
                });
                Assert.False(AssetPackageService.Import(project, missingPayload,
                    AssetPackageImportConflictPolicy.SkipExisting, out _, out error));
                Assert.Contains("missing", error, StringComparison.OrdinalIgnoreCase);

                AssetPackageManifest duplicate = new AssetPackageManifest
                {
                    Name = "Duplicate",
                    Assets =
                    {
                        new AssetPackageAssetInfo {Path = "Assets/a.txt", Size = payload.Length, Sha256 = sha},
                        new AssetPackageAssetInfo {Path = "Assets/a.txt", Size = payload.Length, Sha256 = sha}
                    }
                };
                string duplicatePackage = Path.Combine(root, "duplicate.alispkg");
                CreateZip(duplicatePackage, new Dictionary<string, byte[]>
                {
                    {"alis-package.json", Encoding.UTF8.GetBytes(AssetPackageService.SerializeManifest(duplicate))},
                    {"payload/Assets/a.txt", payload}
                });
                Assert.False(AssetPackageService.TryInspect(duplicatePackage, out _, out error));
                Assert.Contains("duplicate", error, StringComparison.OrdinalIgnoreCase);

                Assert.False(AssetPackageService.TryInspect(Path.Combine(root, "nope.alispkg"), out _, out error));
                Assert.Empty(AssetPackageService.ListProjectAssets(project));
            }
            finally
            {
                DeleteDirectory(root);
            }
        }

        /// <summary>Menu actions open dialogs initialized from the active project and current assets selection.</summary>
        [Fact]
        public void DialogActions_OpenAndInspectPackagesForActiveProject()
        {
            string root = CreateTempRoot();
            SpaceWork previous = null;
            try
            {
                AssetPackageDialogs.ResetForTests();
                string project = Path.Combine(root, "Project");
                WriteAsset(project, "Assets/Data/Level.csv", Encoding.UTF8.GetBytes("a,b\n1,2\n"));
                WriteAsset(project, "Assets/Scenes/Main.scene.json", Encoding.UTF8.GetBytes("{}"));
                string package = Path.Combine(root, "Levels.alispkg");
                Assert.True(AssetPackageService.Export(project, package,
                    new AssetPackageExportOptions
                    {
                        PackageName = "Levels",
                        Version = "2.0.0",
                        AssetPaths = new List<string> {"Assets/Data/Level.csv"}
                    }, out _, out string error), error);

                SpaceWork spaceWork = new SpaceWork();
                spaceWork.Project = new Project("Package Project", project, "Local", "now", EngineCli.Version);
                TopMenuAction.SetSpaceWork(spaceWork);

                TopMenuAction.ExecuteMenuAction("Export Package...");
                Assert.True(AssetPackageDialogs.IsExportDialogOpen);
                Assert.Equal(2, AssetPackageDialogs.SelectedExportAssets.Count);
                Assert.EndsWith(".alispkg", AssetPackageDialogs.ExportTargetPath, StringComparison.OrdinalIgnoreCase);
                Assert.StartsWith(Path.Combine(project, "Builds", "Packages"), AssetPackageDialogs.ExportTargetPath);
                AssetPackageDialogs.ResetForTests();

                TopMenuAction.ExecuteMenuAction("Import Package...");
                Assert.True(AssetPackageDialogs.IsImportDialogOpen);
                Assert.Null(AssetPackageDialogs.ImportManifest);
                Assert.True(AssetPackageDialogs.LoadImportPackage(package, out error), error);
                Assert.NotNull(AssetPackageDialogs.ImportManifest);
                Assert.Equal("Levels", AssetPackageDialogs.ImportManifest.Name);
                Assert.Equal(1, AssetPackageDialogs.ImportManifest.Assets.Count);
                Assert.False(AssetPackageDialogs.LoadImportPackage(Path.Combine(root, "missing.alispkg"),
                    out string missingError));
                Assert.False(string.IsNullOrEmpty(missingError));
                Assert.Null(AssetPackageDialogs.ImportManifest);

                AssetPackageDialogs.ResetForTests();
                AssetPackageDialogs.OpenExport(spaceWork);
                Assert.True(AssetPackageDialogs.ExecuteExport(spaceWork));
                string exportedPackage = AssetPackageDialogs.ExportTargetPath;
                Assert.True(File.Exists(exportedPackage));

                string levelPath = Path.Combine(project, "Assets", "Data", "Level.csv");
                File.Delete(levelPath);
                AssetPackageDialogs.ResetForTests();
                AssetPackageDialogs.OpenImport(spaceWork);
                Assert.True(AssetPackageDialogs.LoadImportPackage(exportedPackage, out error), error);
                Assert.True(AssetPackageDialogs.ExecuteImport(spaceWork));
                Assert.True(File.Exists(levelPath));
                Assert.Equal("a,b\n1,2\n", File.ReadAllText(levelPath));
            }
            finally
            {
                TopMenuAction.SetSpaceWork(previous);
                AssetPackageDialogs.ResetForTests();
                DeleteDirectory(root);
            }
        }

        /// <summary>Both package dialogs render without errors inside a real ImGui frame.</summary>
        [NativeImGuiFact]
        public void PackageDialogs_RenderInNativeImGuiFrame()
        {
            string root = CreateTempRoot();
            try
            {
                AssetPackageDialogs.ResetForTests();
                string project = Path.Combine(root, "Project");
                WriteAsset(project, "Assets/Data/Level.csv", Encoding.UTF8.GetBytes("a,b\n1,2\n"));
                string package = Path.Combine(root, "Levels.alispkg");
                Assert.True(AssetPackageService.Export(project, package,
                    new AssetPackageExportOptions
                    {
                        PackageName = "Levels",
                        AssetPaths = new List<string> {"Assets/Data/Level.csv"}
                    }, out _, out string error), error);

                using NativeImGuiSession session = NativeImGuiSession.Create();
                SpaceWork spaceWork = session.CreateSpaceWorkWithFonts();
                spaceWork.Project = new Project("Package Project", project, "Local", "now", EngineCli.Version);

                AssetPackageDialogs.OpenExport(spaceWork);
                session.RenderWindow(() => AssetPackageDialogs.Render(spaceWork));
                ImDrawData exportDrawData = session.RenderWindow(() => AssetPackageDialogs.Render(spaceWork));
                Assert.True(exportDrawData.Valid != 0);
                Assert.True(exportDrawData.TotalVtxCount > 0);
                AssetPackageDialogs.ResetForTests();

                AssetPackageDialogs.OpenImport(spaceWork);
                session.RenderWindow(() => AssetPackageDialogs.Render(spaceWork));
                Assert.True(AssetPackageDialogs.LoadImportPackage(package, out error), error);
                ImDrawData importDrawData = session.RenderWindow(() => AssetPackageDialogs.Render(spaceWork));
                Assert.True(importDrawData.Valid != 0);
                Assert.True(importDrawData.TotalVtxCount > 0);
            }
            finally
            {
                AssetPackageDialogs.ResetForTests();
                DeleteDirectory(root);
            }
        }

        /// <summary>
        /// Creates the temp root
        /// </summary>
        /// <returns>The root</returns>
        private static string CreateTempRoot()
        {
            string root = Path.Combine(Path.GetTempPath(), "AlisPackageTests", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            return root;
        }

        /// <summary>
        /// Deletes the directory using the specified path
        /// </summary>
        /// <param name="path">The path</param>
        private static void DeleteDirectory(string path)
        {
            try
            {
                if (!string.IsNullOrEmpty(path) && Directory.Exists(path))
                {
                    Directory.Delete(path, true);
                }
            }
            catch
            {
                // Best-effort test cleanup.
            }
        }

        /// <summary>
        /// Writes the asset using the specified project root
        /// </summary>
        /// <param name="projectRoot">The project root</param>
        /// <param name="relativePath">The relative path</param>
        /// <param name="bytes">The bytes</param>
        private static void WriteAsset(string projectRoot, string relativePath, byte[] bytes)
        {
            string full = Path.Combine(projectRoot, relativePath.Replace('/', Path.DirectorySeparatorChar));
            string directory = Path.GetDirectoryName(full);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllBytes(full, bytes);
        }

        /// <summary>
        /// Writes the text using the specified project root
        /// </summary>
        /// <param name="projectRoot">The project root</param>
        /// <param name="relativePath">The relative path</param>
        /// <param name="text">The text</param>
        private static void WriteText(string projectRoot, string relativePath, string text)
        {
            WriteAsset(projectRoot, relativePath, Encoding.UTF8.GetBytes(text));
        }

        /// <summary>
        /// Reads the all using the specified project root
        /// </summary>
        /// <param name="projectRoot">The project root</param>
        /// <param name="relativePath">The relative path</param>
        /// <returns>The byte array</returns>
        private static byte[] ReadAll(string projectRoot, string relativePath)
        {
            return File.ReadAllBytes(Path.Combine(projectRoot, relativePath.Replace('/', Path.DirectorySeparatorChar)));
        }

        /// <summary>
        /// Creates the metadata using the specified asset id
        /// </summary>
        /// <param name="assetId">The asset id</param>
        /// <param name="source">The source</param>
        /// <returns>The string</returns>
        private static string CreateMetadata(string assetId, byte[] source)
        {
            AssetMetadata metadata = new AssetMetadata
            {
                AssetId = assetId,
                ImporterId = "test.importer",
                ImporterVersion = 1,
                SourceHash = Sha256(source)
            };
            return AssetMetadataCodec.Serialize(metadata);
        }

        /// <summary>
        /// Reads the metadata using the specified project root
        /// </summary>
        /// <param name="projectRoot">The project root</param>
        /// <param name="relativePath">The relative path</param>
        /// <returns>The metadata</returns>
        private static AssetMetadata ReadMetadata(string projectRoot, string relativePath)
        {
            string json = File.ReadAllText(Path.Combine(projectRoot,
                (relativePath + ".meta").Replace('/', Path.DirectorySeparatorChar)));
            Assert.True(AssetMetadataCodec.TryDeserialize(json, out AssetMetadata metadata, out string error), error);
            return metadata;
        }

        /// <summary>
        /// Builds the manifest using the specified path
        /// </summary>
        /// <param name="path">The path</param>
        /// <param name="size">The size</param>
        /// <param name="sha">The sha</param>
        /// <returns>The string</returns>
        private static string BuildManifest(string path, long size, string sha)
        {
            AssetPackageManifest manifest = new AssetPackageManifest
            {
                Name = "Test",
                Version = "1.0.0",
                Assets =
                {
                    new AssetPackageAssetInfo {Path = path, Size = size, Sha256 = sha}
                }
            };
            return AssetPackageService.SerializeManifest(manifest);
        }

        /// <summary>
        /// Shas the 256 using the specified bytes
        /// </summary>
        /// <param name="bytes">The bytes</param>
        /// <returns>The string</returns>
        private static string Sha256(byte[] bytes)
        {
            using SHA256 sha = SHA256.Create();
            byte[] hash = sha.ComputeHash(bytes);
            StringBuilder builder = new StringBuilder(hash.Length * 2);
            for (int i = 0; i < hash.Length; i++)
            {
                builder.Append(hash[i].ToString("X2", System.Globalization.CultureInfo.InvariantCulture));
            }

            return builder.ToString();
        }

        /// <summary>
        /// Creates the zip using the specified path
        /// </summary>
        /// <param name="path">The path</param>
        /// <param name="entries">The entries</param>
        private static void CreateZip(string path, Dictionary<string, byte[]> entries)
        {
            string directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            using FileStream stream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None);
            using ZipArchive archive = new ZipArchive(stream, ZipArchiveMode.Create);
            foreach (KeyValuePair<string, byte[]> entry in entries)
            {
                ZipArchiveEntry archiveEntry = archive.CreateEntry(entry.Key, CompressionLevel.Optimal);
                using Stream output = archiveEntry.Open();
                output.Write(entry.Value, 0, entry.Value.Length);
            }
        }
    }
}
