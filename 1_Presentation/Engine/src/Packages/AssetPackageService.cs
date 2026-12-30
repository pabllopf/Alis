using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using Alis.App.Engine.Engine2D;

namespace Alis.App.Engine.Packages
{
    /// <summary>Policy used when an imported package asset already exists in the project.</summary>
    public enum AssetPackageImportConflictPolicy
    {
        /// <summary>Keep the existing project file and skip the packaged asset.</summary>
        SkipExisting,

        /// <summary>Replace the existing source file with the packaged version.</summary>
        Overwrite,

        /// <summary>Import the packaged asset under a unique numbered file name.</summary>
        KeepBoth
    }

    /// <summary>One source asset and optional metadata sidecar stored in an Alis asset package.</summary>
    public sealed class AssetPackageAssetInfo
    {
        /// <summary>Gets or sets the project-relative asset path using forward slashes.</summary>
        public string Path { get; set; } = string.Empty;

        /// <summary>Gets or sets the uncompressed source file size in bytes.</summary>
        public long Size { get; set; }

        /// <summary>Gets or sets the uppercase SHA-256 hash of the source file.</summary>
        public string Sha256 { get; set; } = string.Empty;

        /// <summary>Gets or sets whether a <c>.meta</c> sidecar is included.</summary>
        public bool HasMetadata { get; set; }

        /// <summary>Gets or sets the uncompressed metadata sidecar size in bytes.</summary>
        public long MetadataSize { get; set; }

        /// <summary>Gets or sets the uppercase SHA-256 hash of the metadata sidecar.</summary>
        public string MetadataSha256 { get; set; } = string.Empty;
    }

    /// <summary>Manifest stored at the root of every <c>.alispkg</c> archive.</summary>
    public sealed class AssetPackageManifest
    {
        /// <summary>Stable package format identifier.</summary>
        public const string FormatName = "alis.asset-package";

        /// <summary>Current supported package format version.</summary>
        public const int CurrentFormatVersion = 1;

        /// <summary>Gets or sets the package format identifier.</summary>
        public string Format { get; set; } = FormatName;

        /// <summary>Gets or sets the package format version.</summary>
        public int FormatVersion { get; set; } = CurrentFormatVersion;

        /// <summary>Gets or sets the display name of the package.</summary>
        public string Name { get; set; } = "Asset Package";

        /// <summary>Gets or sets the package version string.</summary>
        public string Version { get; set; } = "1.0.0";

        /// <summary>Gets or sets the optional package author.</summary>
        public string Author { get; set; } = string.Empty;

        /// <summary>Gets or sets the optional package description.</summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>Gets or sets the UTC creation timestamp.</summary>
        public string CreatedUtc { get; set; } = string.Empty;

        /// <summary>Gets or sets the engine version that created the package.</summary>
        public string EditorVersion { get; set; } = string.Empty;

        /// <summary>Gets the packaged assets in deterministic path order.</summary>
        public List<AssetPackageAssetInfo> Assets { get; } = new List<AssetPackageAssetInfo>();

        /// <summary>Gets the combined uncompressed source size of all packaged assets.</summary>
        public long TotalBytes
        {
            get
            {
                long total = 0;
                for (int i = 0; i < Assets.Count; i++)
                {
                    total += Math.Max(0, Assets[i].Size);
                }

                return total;
            }
        }
    }

    /// <summary>Mutable options used when creating an asset package.</summary>
    public sealed class AssetPackageExportOptions
    {
        /// <summary>Gets or sets the package display name.</summary>
        public string PackageName { get; set; } = string.Empty;

        /// <summary>Gets or sets the package version string.</summary>
        public string Version { get; set; } = "1.0.0";

        /// <summary>Gets or sets the optional author.</summary>
        public string Author { get; set; } = string.Empty;

        /// <summary>Gets or sets the optional description.</summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>Gets or sets an optional deterministic creation timestamp.</summary>
        public string CreatedUtc { get; set; } = string.Empty;

        /// <summary>Gets or sets the project-relative asset paths to package.</summary>
        public List<string> AssetPaths { get; set; } = new List<string>();
    }

    /// <summary>Result returned after a package export succeeds.</summary>
    public sealed class AssetPackageExportResult
    {
        /// <summary>Gets or sets the absolute output package path.</summary>
        public string PackagePath { get; set; } = string.Empty;

        /// <summary>Gets or sets the exported manifest.</summary>
        public AssetPackageManifest Manifest { get; set; }

        /// <summary>Gets or sets the number of packaged source assets.</summary>
        public int AssetCount => Manifest?.Assets.Count ?? 0;

        /// <summary>Gets or sets the combined uncompressed source bytes.</summary>
        public long TotalBytes { get; set; }
    }

    /// <summary>Describes an imported asset that was renamed to keep both copies.</summary>
    public sealed class AssetPackageRenamedAsset
    {
        /// <summary>Gets or sets the original package asset path.</summary>
        public string OriginalPath { get; set; } = string.Empty;

        /// <summary>Gets or sets the final project-relative asset path.</summary>
        public string ImportedPath { get; set; } = string.Empty;
    }

    /// <summary>Result returned after importing an Alis asset package.</summary>
    public sealed class AssetPackageImportResult
    {
        /// <summary>Gets or sets the imported package path.</summary>
        public string PackagePath { get; set; } = string.Empty;

        /// <summary>Gets or sets the validated package manifest.</summary>
        public AssetPackageManifest Manifest { get; set; }

        /// <summary>Gets the project-relative paths written to the project.</summary>
        public List<string> ImportedAssets { get; } = new List<string>();

        /// <summary>Gets the project-relative paths skipped because they already existed.</summary>
        public List<string> SkippedAssets { get; } = new List<string>();

        /// <summary>Gets the assets renamed under the KeepBoth conflict policy.</summary>
        public List<AssetPackageRenamedAsset> RenamedAssets { get; } = new List<AssetPackageRenamedAsset>();

        /// <summary>Gets or sets the combined uncompressed source bytes written.</summary>
        public long ImportedBytes { get; set; }
    }

    /// <summary>
    ///     Creates and imports portable Alis asset packages (<c>.alispkg</c>). Packages are ZIP
    ///     archives with a deterministic JSON manifest, SHA-256 verified payload files and
    ///     optional <c>.meta</c> sidecars for unchanged asset identities.
    /// </summary>
    public static class AssetPackageService
    {
        /// <summary>File extension used by Alis asset packages.</summary>
        public const string PackageExtension = ".alispkg";

        /// <summary>Archive entry containing the package manifest.</summary>
        public const string ManifestEntryName = "alis-package.json";

        /// <summary>Archive prefix containing project-relative payload files.</summary>
        public const string PayloadPrefix = "payload/";

        /// <summary>Maximum number of assets accepted in one package.</summary>
        public const int MaxAssets = 4096;

        /// <summary>Maximum uncompressed size accepted for one source file.</summary>
        public const long MaxSourceFileBytes = 256L * 1024L * 1024L;

        /// <summary>Maximum combined uncompressed payload size accepted in one package.</summary>
        public const long MaxPackageBytes = 2L * 1024L * 1024L * 1024L;

        /// <summary>Maximum manifest size in bytes.</summary>
        public const int MaxManifestBytes = 4 * 1024 * 1024;

        /// <summary>
        /// The max name length
        /// </summary>
        private const int MaxNameLength = 128;
        /// <summary>
        /// The max version length
        /// </summary>
        private const int MaxVersionLength = 64;
        /// <summary>
        /// The max author length
        /// </summary>
        private const int MaxAuthorLength = 128;
        /// <summary>
        /// The max description length
        /// </summary>
        private const int MaxDescriptionLength = 4096;
        /// <summary>
        /// The max editor version length
        /// </summary>
        private const int MaxEditorVersionLength = 64;
        /// <summary>
        /// The max timestamp length
        /// </summary>
        private const int MaxTimestampLength = 64;

        /// <summary>
        ///     Lists project source assets under <c>Assets/</c> excluding sidecars, temporary
        ///     files and generated artifacts. Paths use forward slashes and are sorted.
        /// </summary>
        public static List<string> ListProjectAssets(string projectRoot)
        {
            List<string> assets = new List<string>();
            if (string.IsNullOrWhiteSpace(projectRoot))
            {
                return assets;
            }

            string assetsRoot;
            try
            {
                assetsRoot = Path.GetFullPath(Path.Combine(projectRoot, "Assets"));
                if (!Directory.Exists(assetsRoot))
                {
                    return assets;
                }
            }
            catch
            {
                return assets;
            }

            string[] files;
            try
            {
                files = Directory.GetFiles(assetsRoot, "*", SearchOption.AllDirectories);
            }
            catch
            {
                return assets;
            }

            string prefix = assetsRoot.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) +
                            Path.DirectorySeparatorChar;
            for (int i = 0; i < files.Length; i++)
            {
                string full = Path.GetFullPath(files[i]);
                if (!full.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                string relative = "Assets/" + full.Substring(prefix.Length).Replace('\\', '/');
                if (IsExcludedAssetFile(relative))
                {
                    continue;
                }

                assets.Add(relative);
            }

            assets.Sort(StringComparer.OrdinalIgnoreCase);
            return assets;
        }

        /// <summary>Creates a portable package containing the requested project assets.</summary>
        public static bool Export(string projectRoot, string outputPath, AssetPackageExportOptions options,
            out AssetPackageExportResult result, out string error)
        {
            result = null;
            error = string.Empty;

            if (string.IsNullOrWhiteSpace(projectRoot) || !Directory.Exists(projectRoot))
            {
                error = "Project folder was not found.";
                return false;
            }

            if (options == null)
            {
                error = "Export options are required.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(outputPath))
            {
                error = "Output package path is required.";
                return false;
            }

            string packageName = NormalizeLabel(options.PackageName, MaxNameLength);
            if (packageName.Length == 0)
            {
                error = "Package name is required.";
                return false;
            }

            string version = NormalizeLabel(options.Version, MaxVersionLength);
            if (version.Length == 0)
            {
                version = "1.0.0";
            }

            string author = NormalizeMultiline(options.Author, MaxAuthorLength, false);
            if (author.Length > MaxAuthorLength)
            {
                error = "Package author is too long.";
                return false;
            }

            string description = NormalizeMultiline(options.Description, MaxDescriptionLength, true);
            if (description.Length > MaxDescriptionLength)
            {
                error = "Package description is too long.";
                return false;
            }

            string createdUtc = NormalizeLabel(options.CreatedUtc, MaxTimestampLength);
            if (createdUtc.Length == 0)
            {
                createdUtc = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);
            }

            List<string> requestedPaths = options.AssetPaths ?? new List<string>();
            if (requestedPaths.Count == 0)
            {
                error = "Select at least one asset to export.";
                return false;
            }

            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            List<AssetPackageAssetInfo> entries = new List<AssetPackageAssetInfo>();
            Dictionary<string, string> sourceFiles = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            Dictionary<string, string> metaFiles = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < requestedPaths.Count; i++)
            {
                if (!TryNormalizeAssetPath(requestedPaths[i], out string relative))
                {
                    error = "Asset path must stay inside Assets/: " + (requestedPaths[i] ?? string.Empty);
                    return false;
                }

                if (relative.EndsWith(".meta", StringComparison.OrdinalIgnoreCase))
                {
                    error = "Export source assets instead of .meta sidecars: " + relative;
                    return false;
                }

                if (!seen.Add(relative))
                {
                    continue;
                }

                if (entries.Count >= MaxAssets)
                {
                    error = "A package can contain at most " + MaxAssets + " assets.";
                    return false;
                }

                string fullPath = ResolveAssetPath(projectRoot, relative, out string pathError);
                if (fullPath == null)
                {
                    error = pathError;
                    return false;
                }

                if (!File.Exists(fullPath))
                {
                    error = "Asset was not found: " + relative;
                    return false;
                }

                try
                {
                    FileInfo info = new FileInfo(fullPath);
                    if (info.Length > MaxSourceFileBytes)
                    {
                        error = "Asset exceeds the maximum package file size: " + relative;
                        return false;
                    }
                }
                catch (Exception exception)
                {
                    error = "Could not read asset metadata: " + exception.Message;
                    return false;
                }

                if (!TryComputeHash(fullPath, out long size, out string sha256, out string hashError))
                {
                    error = hashError;
                    return false;
                }

                AssetPackageAssetInfo entry = new AssetPackageAssetInfo
                {
                    Path = relative,
                    Size = size,
                    Sha256 = sha256
                };
                string metaPath = fullPath + ".meta";
                if (File.Exists(metaPath))
                {
                    if (!TryComputeHash(metaPath, out long metaSize, out string metaSha, out string metaError))
                    {
                        error = metaError;
                        return false;
                    }

                    if (metaSize > MaxSourceFileBytes)
                    {
                        error = "Asset metadata exceeds the maximum package file size: " + relative + ".meta";
                        return false;
                    }

                    entry.HasMetadata = true;
                    entry.MetadataSize = metaSize;
                    entry.MetadataSha256 = metaSha;
                    metaFiles[relative] = metaPath;
                }

                entries.Add(entry);
                sourceFiles[relative] = fullPath;
            }

            if (entries.Count == 0)
            {
                error = "Select at least one asset to export.";
                return false;
            }

            long combinedBytes = 0;
            for (int i = 0; i < entries.Count; i++)
            {
                combinedBytes += entries[i].Size + entries[i].MetadataSize;
                if (combinedBytes > MaxPackageBytes)
                {
                    error = "Selected assets exceed the maximum package size.";
                    return false;
                }
            }

            entries.Sort((left, right) => string.Compare(left.Path, right.Path, StringComparison.OrdinalIgnoreCase));
            AssetPackageManifest manifest = new AssetPackageManifest
            {
                Format = AssetPackageManifest.FormatName,
                FormatVersion = AssetPackageManifest.CurrentFormatVersion,
                Name = packageName,
                Version = version,
                Author = author,
                Description = description,
                CreatedUtc = createdUtc,
                EditorVersion = EngineCli.Version
            };
            for (int i = 0; i < entries.Count; i++)
            {
                manifest.Assets.Add(entries[i]);
            }

            string outputFull;
            try
            {
                outputFull = Path.GetFullPath(outputPath);
                if (!outputFull.EndsWith(PackageExtension, StringComparison.OrdinalIgnoreCase))
                {
                    outputFull += PackageExtension;
                }

                string directory = Path.GetDirectoryName(outputFull);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                if (Directory.Exists(outputFull))
                {
                    error = "The package output path is a directory: " + outputFull;
                    return false;
                }

                foreach (string sourcePath in sourceFiles.Values)
                {
                    if (string.Equals(Path.GetFullPath(sourcePath), outputFull,
                            StringComparison.OrdinalIgnoreCase))
                    {
                        error = "The package output path cannot overwrite a selected asset.";
                        return false;
                    }
                }

                foreach (string metaPath in metaFiles.Values)
                {
                    if (string.Equals(Path.GetFullPath(metaPath), outputFull,
                            StringComparison.OrdinalIgnoreCase))
                    {
                        error = "The package output path cannot overwrite a selected asset sidecar.";
                        return false;
                    }
                }
            }
            catch (Exception exception)
            {
                error = "Invalid package output path: " + exception.Message;
                return false;
            }

            string tempPath = outputFull + ".tmp-" + Guid.NewGuid().ToString("N");
            try
            {
                string manifestJson = SerializeManifest(manifest);
                using (FileStream stream = new FileStream(tempPath, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None))
                using (ZipArchive archive = new ZipArchive(stream, ZipArchiveMode.Create))
                {
                    WriteTextEntry(archive, ManifestEntryName, manifestJson);
                    for (int i = 0; i < entries.Count; i++)
                    {
                        AssetPackageAssetInfo entry = entries[i];
                        WriteFileEntry(archive, PayloadPrefix + entry.Path, sourceFiles[entry.Path]);
                        if (entry.HasMetadata)
                        {
                            WriteFileEntry(archive, PayloadPrefix + entry.Path + ".meta", metaFiles[entry.Path]);
                        }
                    }
                }

                File.Move(tempPath, outputFull, true);
                result = new AssetPackageExportResult
                {
                    PackagePath = outputFull,
                    Manifest = manifest,
                    TotalBytes = manifest.TotalBytes
                };
                return true;
            }
            catch (Exception exception)
            {
                TryDeleteFile(tempPath);
                error = "Could not write package: " + exception.Message;
                return false;
            }
        }

        /// <summary>Reads and validates a package manifest and its payload entry lengths.</summary>
        public static bool TryInspect(string packagePath, out AssetPackageManifest manifest, out string error)
        {
            manifest = null;
            error = string.Empty;
            if (string.IsNullOrWhiteSpace(packagePath) || !File.Exists(packagePath))
            {
                error = "Package file was not found.";
                return false;
            }

            try
            {
                using FileStream stream = new FileStream(packagePath, FileMode.Open, FileAccess.Read, FileShare.Read);
                using ZipArchive archive = new ZipArchive(stream, ZipArchiveMode.Read);
                if (!TryReadArchiveManifest(archive, out manifest, out Dictionary<string, ZipArchiveEntry> entries,
                        out error))
                {
                    return false;
                }

                if (!ValidatePayloadEntries(manifest, entries, out error))
                {
                    manifest = null;
                    return false;
                }

                return true;
            }
            catch (Exception exception)
            {
                manifest = null;
                error = "Could not read package: " + exception.Message;
                return false;
            }
        }

        /// <summary>Imports all verified assets from a package into the project Assets folder.</summary>
        public static bool Import(string projectRoot, string packagePath,
            AssetPackageImportConflictPolicy conflictPolicy, out AssetPackageImportResult result, out string error)
        {
            result = null;
            error = string.Empty;
            if (string.IsNullOrWhiteSpace(projectRoot) || !Directory.Exists(projectRoot))
            {
                error = "Project folder was not found.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(packagePath) || !File.Exists(packagePath))
            {
                error = "Package file was not found.";
                return false;
            }

            if (!Enum.IsDefined(conflictPolicy))
            {
                error = "Unknown import conflict policy.";
                return false;
            }

            string packageFull;
            string stagingRoot;
            try
            {
                packageFull = Path.GetFullPath(packagePath);
                stagingRoot = Path.Combine(Path.GetTempPath(), "AlisPackages", Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(stagingRoot);
            }
            catch (Exception exception)
            {
                error = "Could not prepare package import: " + exception.Message;
                return false;
            }

            List<StagedImport> stagedAssets = new List<StagedImport>();
            try
            {
                AssetPackageManifest manifest;
                using (FileStream stream = new FileStream(packageFull, FileMode.Open, FileAccess.Read, FileShare.Read))
                using (ZipArchive archive = new ZipArchive(stream, ZipArchiveMode.Read))
                {
                    if (!TryReadArchiveManifest(archive, out manifest, out Dictionary<string, ZipArchiveEntry> entries,
                            out error))
                    {
                        return false;
                    }

                    long totalBytes = 0;
                    for (int i = 0; i < manifest.Assets.Count; i++)
                    {
                        AssetPackageAssetInfo asset = manifest.Assets[i];
                        if (!entries.TryGetValue(PayloadPrefix + asset.Path, out ZipArchiveEntry sourceEntry))
                        {
                            error = "Package payload is missing asset: " + asset.Path;
                            return false;
                        }

                        string stagedSource = Path.Combine(stagingRoot, "asset_" + i.ToString(CultureInfo.InvariantCulture));
                        if (!ExtractVerifiedEntry(sourceEntry, stagedSource, asset.Size, asset.Sha256, ref totalBytes,
                                out error))
                        {
                            return false;
                        }

                        string stagedMeta = string.Empty;
                        if (asset.HasMetadata)
                        {
                            if (!entries.TryGetValue(PayloadPrefix + asset.Path + ".meta",
                                    out ZipArchiveEntry metaEntry))
                            {
                                error = "Package payload is missing asset metadata: " + asset.Path + ".meta";
                                return false;
                            }

                            stagedMeta = stagedSource + ".meta";
                            if (!ExtractVerifiedEntry(metaEntry, stagedMeta, asset.MetadataSize, asset.MetadataSha256,
                                    ref totalBytes, out error))
                            {
                                return false;
                            }
                        }

                        stagedAssets.Add(new StagedImport
                        {
                            Asset = asset,
                            SourceStagePath = stagedSource,
                            MetadataStagePath = stagedMeta
                        });
                    }
                }

                string assetsRoot = Path.GetFullPath(Path.Combine(projectRoot, "Assets"));
                Directory.CreateDirectory(assetsRoot);
                HashSet<string> existingAssetIds = CollectExistingAssetIds(assetsRoot);

                AssetPackageImportResult importResult = new AssetPackageImportResult
                {
                    PackagePath = packageFull,
                    Manifest = manifest
                };
                List<FileBackup> backups = new List<FileBackup>();
                List<string> createdFiles = new List<string>();
                string backupRoot = Path.Combine(stagingRoot, "backups");
                int backupIndex = 0;
                try
                {
                    for (int i = 0; i < stagedAssets.Count; i++)
                    {
                        StagedImport staged = stagedAssets[i];
                        string targetRelative = staged.Asset.Path;
                        string targetFull = ResolveAssetPath(projectRoot, targetRelative, out string pathError);
                        if (targetFull == null)
                        {
                            error = pathError;
                            RollbackFiles(backups, createdFiles);
                            return false;
                        }

                        bool conflict = File.Exists(targetFull) || Directory.Exists(targetFull) ||
                                        File.Exists(targetFull + ".meta");
                        bool renamed = false;
                        bool preserveExistingMeta = false;
                        if (conflict)
                        {
                            if (conflictPolicy == AssetPackageImportConflictPolicy.SkipExisting)
                            {
                                importResult.SkippedAssets.Add(targetRelative);
                                continue;
                            }

                            if (conflictPolicy == AssetPackageImportConflictPolicy.KeepBoth)
                            {
                                string uniqueRelative = FindUniqueAssetPath(projectRoot, targetRelative);
                                targetFull = ResolveAssetPath(projectRoot, uniqueRelative, out pathError);
                                if (targetFull == null)
                                {
                                    error = pathError;
                                    RollbackFiles(backups, createdFiles);
                                    return false;
                                }

                                importResult.RenamedAssets.Add(new AssetPackageRenamedAsset
                                {
                                    OriginalPath = targetRelative,
                                    ImportedPath = uniqueRelative
                                });
                                targetRelative = uniqueRelative;
                                conflict = false;
                                renamed = true;
                            }
                            else
                            {
                                preserveExistingMeta = File.Exists(targetFull + ".meta");
                            }
                        }

                        string metadataOutput = staged.MetadataStagePath;
                        if (staged.Asset.HasMetadata && !string.IsNullOrEmpty(staged.MetadataStagePath))
                        {
                            if (preserveExistingMeta)
                            {
                                metadataOutput = string.Empty;
                            }
                            else
                            {
                                if (!TryPrepareMetadata(staged.MetadataStagePath, stagedRootForMeta: stagingRoot,
                                        existingAssetIds, renamed, staged.Asset.Sha256, out metadataOutput,
                                        out error))
                                {
                                    RollbackFiles(backups, createdFiles);
                                    return false;
                                }
                            }
                        }

                        if (!CommitFile(staged.SourceStagePath, targetFull, backupRoot, ref backupIndex, backups,
                                createdFiles, out error))
                        {
                            RollbackFiles(backups, createdFiles);
                            return false;
                        }

                        if (staged.Asset.HasMetadata && !string.IsNullOrEmpty(metadataOutput))
                        {
                            if (!CommitFile(metadataOutput, targetFull + ".meta", backupRoot, ref backupIndex, backups,
                                    createdFiles, out error))
                            {
                                RollbackFiles(backups, createdFiles);
                                return false;
                            }
                        }

                        importResult.ImportedAssets.Add(targetRelative);
                        importResult.ImportedBytes += Math.Max(0, staged.Asset.Size);
                    }

                    result = importResult;
                    return true;
                }
                catch (Exception exception)
                {
                    RollbackFiles(backups, createdFiles);
                    error = "Could not import package: " + exception.Message;
                    return false;
                }
            }
            catch (Exception exception)
            {
                error = "Could not read package: " + exception.Message;
                return false;
            }
            finally
            {
                try
                {
                    if (Directory.Exists(stagingRoot))
                    {
                        Directory.Delete(stagingRoot, true);
                    }
                }
                catch
                {
                    // Best-effort cleanup of temporary staging files.
                }
            }
        }

        /// <summary>Serializes a package manifest to deterministic JSON.</summary>
        public static string SerializeManifest(AssetPackageManifest manifest)
        {
            if (manifest == null)
            {
                throw new ArgumentNullException(nameof(manifest));
            }

            StringBuilder builder = new StringBuilder(512);
            builder.Append('{');
            bool first = true;
            AssetJsonUtil.AppendString(builder, ref first, "Format", AssetPackageManifest.FormatName);
            AssetJsonUtil.AppendInt(builder, ref first, "FormatVersion", manifest.FormatVersion);
            AssetJsonUtil.AppendString(builder, ref first, "Name", manifest.Name);
            AssetJsonUtil.AppendString(builder, ref first, "Version", manifest.Version);
            AssetJsonUtil.AppendString(builder, ref first, "Author", manifest.Author);
            AssetJsonUtil.AppendString(builder, ref first, "Description", manifest.Description);
            AssetJsonUtil.AppendString(builder, ref first, "CreatedUtc", manifest.CreatedUtc);
            AssetJsonUtil.AppendString(builder, ref first, "EditorVersion", manifest.EditorVersion);
            AssetJsonUtil.AppendName(builder, ref first, "Assets");
            builder.Append('[');
            for (int i = 0; i < manifest.Assets.Count; i++)
            {
                if (i > 0)
                {
                    builder.Append(',');
                }

                AssetPackageAssetInfo asset = manifest.Assets[i];
                builder.Append('{');
                bool assetFirst = true;
                AssetJsonUtil.AppendString(builder, ref assetFirst, "Path", asset.Path);
                AppendLong(builder, ref assetFirst, "Size", asset.Size);
                AssetJsonUtil.AppendString(builder, ref assetFirst, "Sha256", asset.Sha256);
                AssetJsonUtil.AppendBool(builder, ref assetFirst, "HasMeta", asset.HasMetadata);
                if (asset.HasMetadata)
                {
                    AppendLong(builder, ref assetFirst, "MetaSize", asset.MetadataSize);
                    AssetJsonUtil.AppendString(builder, ref assetFirst, "MetaSha256", asset.MetadataSha256);
                }

                builder.Append('}');
            }

            builder.Append("]}");
            return builder.ToString();
        }

        /// <summary>Parses and validates a package manifest JSON document.</summary>
        public static bool TryDeserializeManifest(string json, out AssetPackageManifest manifest, out string error)
        {
            manifest = null;
            error = string.Empty;
            if (string.IsNullOrWhiteSpace(json))
            {
                error = "Package manifest is empty.";
                return false;
            }

            try
            {
                Dictionary<string, string> root = AssetJsonUtil.ParseObject(json);
                string format = AssetJsonUtil.GetString(root, "Format");
                if (!string.Equals(format, AssetPackageManifest.FormatName, StringComparison.Ordinal))
                {
                    error = "Unsupported package format: " + format;
                    return false;
                }

                int formatVersion = AssetJsonUtil.GetInt(root, "FormatVersion", 0);
                if (formatVersion <= 0 || formatVersion > AssetPackageManifest.CurrentFormatVersion)
                {
                    error = "Unsupported package format version: " + formatVersion.ToString(CultureInfo.InvariantCulture);
                    return false;
                }

                string name = NormalizeLabel(AssetJsonUtil.GetString(root, "Name"), MaxNameLength);
                if (name.Length == 0)
                {
                    error = "Package manifest requires a name.";
                    return false;
                }

                string version = NormalizeLabel(AssetJsonUtil.GetString(root, "Version"), MaxVersionLength);
                if (version.Length == 0)
                {
                    version = "1.0.0";
                }

                string author = NormalizeMultiline(AssetJsonUtil.GetString(root, "Author"), MaxAuthorLength, false);
                string description = NormalizeMultiline(AssetJsonUtil.GetString(root, "Description"),
                    MaxDescriptionLength, true);
                string createdUtc = NormalizeLabel(AssetJsonUtil.GetString(root, "CreatedUtc"), MaxTimestampLength);
                string editorVersion = NormalizeLabel(AssetJsonUtil.GetString(root, "EditorVersion"),
                    MaxEditorVersionLength);
                if (author.Length > MaxAuthorLength || description.Length > MaxDescriptionLength)
                {
                    error = "Package manifest metadata is too long.";
                    return false;
                }

                string rawAssets = AssetJsonUtil.GetString(root, "Assets");
                List<string> assetItems = AssetJsonUtil.SplitArray(rawAssets);
                if (assetItems.Count == 0)
                {
                    error = "Package contains no assets.";
                    return false;
                }

                if (assetItems.Count > MaxAssets)
                {
                    error = "Package contains too many assets (maximum " + MaxAssets + ").";
                    return false;
                }

                AssetPackageManifest result = new AssetPackageManifest
                {
                    Format = AssetPackageManifest.FormatName,
                    FormatVersion = formatVersion,
                    Name = name,
                    Version = version,
                    Author = author,
                    Description = description,
                    CreatedUtc = createdUtc,
                    EditorVersion = editorVersion
                };
                HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < assetItems.Count; i++)
                {
                    Dictionary<string, string> data = AssetJsonUtil.ParseObject(assetItems[i]);
                    if (!TryNormalizeAssetPath(AssetJsonUtil.GetString(data, "Path"), out string relative))
                    {
                        error = "Package manifest contains an invalid asset path.";
                        return false;
                    }

                    if (relative.EndsWith(".meta", StringComparison.OrdinalIgnoreCase))
                    {
                        error = "Package manifest lists a .meta sidecar as an asset: " + relative;
                        return false;
                    }

                    if (!seen.Add(relative))
                    {
                        error = "Package manifest lists duplicate asset paths: " + relative;
                        return false;
                    }

                    long size;
                    if (!long.TryParse(AssetJsonUtil.GetString(data, "Size"), NumberStyles.Integer,
                            CultureInfo.InvariantCulture, out size) || size < 0 || size > MaxSourceFileBytes)
                    {
                        error = "Package manifest contains an invalid asset size for " + relative + ".";
                        return false;
                    }

                    string sha = NormalizeHash(AssetJsonUtil.GetString(data, "Sha256"));
                    if (sha.Length != 64)
                    {
                        error = "Package manifest contains an invalid SHA-256 hash for " + relative + ".";
                        return false;
                    }

                    AssetPackageAssetInfo asset = new AssetPackageAssetInfo
                    {
                        Path = relative,
                        Size = size,
                        Sha256 = sha,
                        HasMetadata = AssetJsonUtil.GetBool(data, "HasMeta", false)
                    };
                    if (asset.HasMetadata)
                    {
                        long metaSize;
                        if (!long.TryParse(AssetJsonUtil.GetString(data, "MetaSize"), NumberStyles.Integer,
                                CultureInfo.InvariantCulture, out metaSize) || metaSize < 0 ||
                            metaSize > MaxSourceFileBytes)
                        {
                            error = "Package manifest contains an invalid metadata size for " + relative + ".";
                            return false;
                        }

                        string metaSha = NormalizeHash(AssetJsonUtil.GetString(data, "MetaSha256"));
                        if (metaSha.Length != 64)
                        {
                            error = "Package manifest contains an invalid metadata hash for " + relative + ".";
                            return false;
                        }

                        asset.MetadataSize = metaSize;
                        asset.MetadataSha256 = metaSha;
                    }

                    result.Assets.Add(asset);
                }

                result.Assets.Sort((left, right) =>
                    string.Compare(left.Path, right.Path, StringComparison.OrdinalIgnoreCase));
                manifest = result;
                return true;
            }
            catch (Exception exception)
            {
                error = "Invalid package manifest: " + exception.Message;
                return false;
            }
        }

        /// <summary>Normalizes a project-relative path and requires it to stay under Assets/.</summary>
        public static bool TryNormalizeAssetPath(string value, out string normalized)
        {
            normalized = string.Empty;
            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            string candidate = value.Trim().Replace('\\', '/');
            if (candidate.IndexOf('\0') >= 0 || candidate.StartsWith("/", StringComparison.Ordinal) ||
                candidate.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase) == false)
            {
                return false;
            }

            string tail = candidate.Substring("Assets/".Length);
            if (tail.Length == 0 || tail.EndsWith("/", StringComparison.Ordinal))
            {
                return false;
            }

            string[] segments = tail.Split('/');
            for (int i = 0; i < segments.Length; i++)
            {
                string segment = segments[i];
                if (segment.Length == 0 || segment == "." || segment == "..")
                {
                    return false;
                }

                for (int c = 0; c < segment.Length; c++)
                {
                    char character = segment[c];
                    if (character < 0x20 || character == ':' || character == '\u007f')
                    {
                        return false;
                    }
                }
            }

            normalized = "Assets/" + tail;
            return true;
        }

        /// <summary>Builds a safe default package file name from a display name and version.</summary>
        public static string SuggestPackageFileName(string packageName, string version)
        {
            string name = SanitizeFileName(packageName, "AssetPackage", MaxNameLength);
            string safeVersion = SanitizeFileName(version, "1.0.0", MaxVersionLength);
            return safeVersion.Length > 0 ? name + "-" + safeVersion + PackageExtension : name + PackageExtension;
        }

        /// <summary>
        /// Ises the excluded asset file using the specified relative path
        /// </summary>
        /// <param name="relativePath">The relative path</param>
        /// <returns>The bool</returns>
        private static bool IsExcludedAssetFile(string relativePath)
        {
            string normalized = relativePath ?? string.Empty;
            if (normalized.StartsWith("Assets/Generated/", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            string fileName = Path.GetFileName(normalized);
            if (fileName.StartsWith(".", StringComparison.Ordinal))
            {
                return true;
            }

            return fileName.EndsWith(".meta", StringComparison.OrdinalIgnoreCase) ||
                   fileName.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase) ||
                   fileName.EndsWith(".alispkg", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Resolves the asset path using the specified project root
        /// </summary>
        /// <param name="projectRoot">The project root</param>
        /// <param name="relativePath">The relative path</param>
        /// <param name="error">The error</param>
        /// <returns>The string</returns>
        private static string ResolveAssetPath(string projectRoot, string relativePath, out string error)
        {
            error = string.Empty;
            if (!TryNormalizeAssetPath(relativePath, out string normalized))
            {
                error = "Asset path must stay inside Assets/: " + (relativePath ?? string.Empty);
                return null;
            }

            try
            {
                string assetsRoot = Path.GetFullPath(Path.Combine(projectRoot, "Assets"));
                string fullPath = Path.GetFullPath(Path.Combine(projectRoot,
                    normalized.Replace('/', Path.DirectorySeparatorChar)));
                string prefix = assetsRoot.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) +
                                Path.DirectorySeparatorChar;
                if (!fullPath.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    error = "Asset path escapes the project Assets folder: " + normalized;
                    return null;
                }

                return fullPath;
            }
            catch (Exception exception)
            {
                error = "Invalid asset path: " + exception.Message;
                return null;
            }
        }

        /// <summary>
        /// Tries the read archive manifest using the specified archive
        /// </summary>
        /// <param name="archive">The archive</param>
        /// <param name="manifest">The manifest</param>
        /// <param name="entries">The entries</param>
        /// <param name="error">The error</param>
        /// <returns>The bool</returns>
        private static bool TryReadArchiveManifest(ZipArchive archive, out AssetPackageManifest manifest,
            out Dictionary<string, ZipArchiveEntry> entries, out string error)
        {
            manifest = null;
            entries = new Dictionary<string, ZipArchiveEntry>(StringComparer.OrdinalIgnoreCase);
            error = string.Empty;
            foreach (ZipArchiveEntry entry in archive.Entries)
            {
                string name = (entry.FullName ?? string.Empty).Replace('\\', '/');
                if (name.EndsWith("/", StringComparison.Ordinal))
                {
                    continue;
                }

                if (name.StartsWith("/", StringComparison.Ordinal) || HasParentSegment(name))
                {
                    error = "Package archive contains an unsafe path: " + name;
                    return false;
                }

                if (!entries.TryAdd(name, entry))
                {
                    error = "Package archive contains duplicate entry: " + name;
                    return false;
                }
            }

            if (!entries.TryGetValue(ManifestEntryName, out ZipArchiveEntry manifestEntry))
            {
                error = "Package manifest is missing.";
                return false;
            }

            if (!TryReadBoundedText(manifestEntry, MaxManifestBytes, out string json, out error))
            {
                return false;
            }

            if (!TryDeserializeManifest(json, out manifest, out error))
            {
                return false;
            }

            return true;
        }

        /// <summary>
        /// Validates the payload entries using the specified manifest
        /// </summary>
        /// <param name="manifest">The manifest</param>
        /// <param name="entries">The entries</param>
        /// <param name="error">The error</param>
        /// <returns>The bool</returns>
        private static bool ValidatePayloadEntries(AssetPackageManifest manifest,
            Dictionary<string, ZipArchiveEntry> entries, out string error)
        {
            error = string.Empty;
            long combinedBytes = 0;
            for (int i = 0; i < manifest.Assets.Count; i++)
            {
                AssetPackageAssetInfo asset = manifest.Assets[i];
                if (asset == null)
                {
                    error = "Package manifest contains a null asset entry.";
                    return false;
                }

                if (asset.Size < 0 || asset.MetadataSize < 0 || asset.Size > MaxSourceFileBytes ||
                    asset.MetadataSize > MaxSourceFileBytes)
                {
                    error = "Package asset size is out of range: " + asset.Path;
                    return false;
                }

                combinedBytes += asset.Size + asset.MetadataSize;
                if (combinedBytes > MaxPackageBytes)
                {
                    error = "Package payload exceeds the maximum package size.";
                    return false;
                }
                if (!entries.TryGetValue(PayloadPrefix + asset.Path, out ZipArchiveEntry entry))
                {
                    error = "Package payload is missing asset: " + asset.Path;
                    return false;
                }

                if (entry.Length != asset.Size)
                {
                    error = "Package asset size does not match its manifest entry: " + asset.Path;
                    return false;
                }

                if (asset.HasMetadata)
                {
                    if (!entries.TryGetValue(PayloadPrefix + asset.Path + ".meta", out ZipArchiveEntry metaEntry))
                    {
                        error = "Package payload is missing asset metadata: " + asset.Path + ".meta";
                        return false;
                    }

                    if (metaEntry.Length != asset.MetadataSize)
                    {
                        error = "Package metadata size does not match its manifest entry: " + asset.Path + ".meta";
                        return false;
                    }
                }
            }

            return true;
        }

        /// <summary>
        /// Extracts the verified entry using the specified entry
        /// </summary>
        /// <param name="entry">The entry</param>
        /// <param name="destinationPath">The destination path</param>
        /// <param name="expectedSize">The expected size</param>
        /// <param name="expectedSha256">The expected sha 256</param>
        /// <param name="totalBytes">The total bytes</param>
        /// <param name="error">The error</param>
        /// <returns>The bool</returns>
        private static bool ExtractVerifiedEntry(ZipArchiveEntry entry, string destinationPath, long expectedSize,
            string expectedSha256, ref long totalBytes, out string error)
        {
            error = string.Empty;
            if (expectedSize < 0 || expectedSize > MaxSourceFileBytes)
            {
                error = "Package entry exceeds the maximum file size.";
                return false;
            }

            try
            {
                if (entry.Length != expectedSize)
                {
                    error = "Package entry size does not match its manifest value.";
                    return false;
                }

                string directory = Path.GetDirectoryName(destinationPath);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                using Stream input = entry.Open();
                using FileStream output = new FileStream(destinationPath, FileMode.CreateNew, FileAccess.Write,
                    FileShare.None);
                using SHA256 sha = SHA256.Create();
                byte[] buffer = new byte[81920];
                long written = 0;
                int read;
                while ((read = input.Read(buffer, 0, buffer.Length)) > 0)
                {
                    written += read;
                    totalBytes += read;
                    if (written > expectedSize || written > MaxSourceFileBytes || totalBytes > MaxPackageBytes)
                    {
                        error = "Package payload exceeds its declared or allowed size.";
                        return false;
                    }

                    output.Write(buffer, 0, read);
                    sha.TransformBlock(buffer, 0, read, null, 0);
                }

                sha.TransformFinalBlock(Array.Empty<byte>(), 0, 0);
                if (written != expectedSize)
                {
                    error = "Package entry is truncated.";
                    return false;
                }

                string actualHash = ToHex(sha.Hash);
                if (!string.Equals(actualHash, NormalizeHash(expectedSha256), StringComparison.OrdinalIgnoreCase))
                {
                    error = "Package entry failed SHA-256 verification.";
                    return false;
                }

                return true;
            }
            catch (Exception exception)
            {
                error = "Could not extract package entry: " + exception.Message;
                return false;
            }
        }

        /// <summary>
        /// Tries the read bounded text using the specified entry
        /// </summary>
        /// <param name="entry">The entry</param>
        /// <param name="maxBytes">The max bytes</param>
        /// <param name="text">The text</param>
        /// <param name="error">The error</param>
        /// <returns>The bool</returns>
        private static bool TryReadBoundedText(ZipArchiveEntry entry, int maxBytes, out string text, out string error)
        {
            text = string.Empty;
            error = string.Empty;
            try
            {
                if (entry.Length > maxBytes)
                {
                    error = "Package manifest is too large.";
                    return false;
                }

                using Stream stream = entry.Open();
                using MemoryStream memory = new MemoryStream();
                byte[] buffer = new byte[4096];
                int read;
                while ((read = stream.Read(buffer, 0, buffer.Length)) > 0)
                {
                    if (memory.Length + read > maxBytes)
                    {
                        error = "Package manifest is too large.";
                        return false;
                    }

                    memory.Write(buffer, 0, read);
                }

                text = Encoding.UTF8.GetString(memory.ToArray());
                return true;
            }
            catch (Exception exception)
            {
                error = "Could not read package manifest: " + exception.Message;
                return false;
            }
        }

        /// <summary>
        /// Writes the text entry using the specified archive
        /// </summary>
        /// <param name="archive">The archive</param>
        /// <param name="name">The name</param>
        /// <param name="text">The text</param>
        private static void WriteTextEntry(ZipArchive archive, string name, string text)
        {
            ZipArchiveEntry entry = archive.CreateEntry(name, CompressionLevel.Optimal);
            entry.LastWriteTime = new DateTimeOffset(2000, 1, 1, 0, 0, 0, TimeSpan.Zero);
            using Stream stream = entry.Open();
            byte[] bytes = Encoding.UTF8.GetBytes(text ?? string.Empty);
            stream.Write(bytes, 0, bytes.Length);
        }

        /// <summary>
        /// Writes the file entry using the specified archive
        /// </summary>
        /// <param name="archive">The archive</param>
        /// <param name="name">The name</param>
        /// <param name="fullPath">The full path</param>
        private static void WriteFileEntry(ZipArchive archive, string name, string fullPath)
        {
            ZipArchiveEntry entry = archive.CreateEntry(name, CompressionLevel.Optimal);
            entry.LastWriteTime = new DateTimeOffset(2000, 1, 1, 0, 0, 0, TimeSpan.Zero);
            using Stream output = entry.Open();
            using FileStream input = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read);
            byte[] buffer = new byte[81920];
            int read;
            while ((read = input.Read(buffer, 0, buffer.Length)) > 0)
            {
                output.Write(buffer, 0, read);
            }
        }

        /// <summary>
        /// Tries the compute hash using the specified path
        /// </summary>
        /// <param name="path">The path</param>
        /// <param name="size">The size</param>
        /// <param name="sha256">The sha 256</param>
        /// <param name="error">The error</param>
        /// <returns>The bool</returns>
        private static bool TryComputeHash(string path, out long size, out string sha256, out string error)
        {
            size = 0;
            sha256 = string.Empty;
            error = string.Empty;
            try
            {
                using FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
                size = stream.Length;
                using SHA256 sha = SHA256.Create();
                byte[] hash = sha.ComputeHash(stream);
                sha256 = ToHex(hash);
                return true;
            }
            catch (Exception exception)
            {
                error = "Could not hash file: " + exception.Message;
                return false;
            }
        }

        /// <summary>
        /// Returns the hex using the specified bytes
        /// </summary>
        /// <param name="bytes">The bytes</param>
        /// <returns>The string</returns>
        private static string ToHex(byte[] bytes)
        {
            StringBuilder builder = new StringBuilder((bytes?.Length ?? 0) * 2);
            if (bytes != null)
            {
                for (int i = 0; i < bytes.Length; i++)
                {
                    builder.Append(bytes[i].ToString("X2", CultureInfo.InvariantCulture));
                }
            }

            return builder.ToString();
        }

        /// <summary>
        /// Normalizes the hash using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        /// <returns>The string</returns>
        private static string NormalizeHash(string value)
        {
            string trimmed = (value ?? string.Empty).Trim();
            if (trimmed.Length != 64)
            {
                return string.Empty;
            }

            for (int i = 0; i < trimmed.Length; i++)
            {
                char c = trimmed[i];
                bool hex = (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F');
                if (!hex)
                {
                    return string.Empty;
                }
            }

            return trimmed.ToUpperInvariant();
        }

        /// <summary>
        /// Normalizes the label using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        /// <param name="maxLength">The max length</param>
        /// <returns>The string</returns>
        private static string NormalizeLabel(string value, int maxLength)
        {
            string trimmed = (value ?? string.Empty).Trim();
            if (trimmed.Length > maxLength)
            {
                trimmed = trimmed.Substring(0, maxLength);
            }

            return trimmed.Replace('\r', ' ').Replace('\n', ' ').Replace('\t', ' ');
        }

        /// <summary>
        /// Normalizes the multiline using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        /// <param name="maxLength">The max length</param>
        /// <param name="allowNewlines">The allow newlines</param>
        /// <returns>The text</returns>
        private static string NormalizeMultiline(string value, int maxLength, bool allowNewlines)
        {
            string text = (value ?? string.Empty).Trim();
            if (text.Length > maxLength)
            {
                text = text.Substring(0, maxLength);
            }

            if (!allowNewlines)
            {
                text = text.Replace('\r', ' ').Replace('\n', ' ').Replace('\t', ' ');
            }

            return text;
        }

        /// <summary>
        /// Sanitizes the file name using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        /// <param name="fallback">The fallback</param>
        /// <param name="maxLength">The max length</param>
        /// <returns>The string</returns>
        private static string SanitizeFileName(string value, string fallback, int maxLength)
        {
            string source = (value ?? string.Empty).Trim();
            StringBuilder builder = new StringBuilder();
            char[] invalid = Path.GetInvalidFileNameChars();
            for (int i = 0; i < source.Length && builder.Length < maxLength; i++)
            {
                char c = source[i];
                bool disallowed = c < 0x20 || c == ':' || c == '/' || c == '\\' || c == '*' || c == '?' ||
                                  c == '"' || c == '<' || c == '>' || c == '|';
                if (!disallowed)
                {
                    for (int j = 0; j < invalid.Length; j++)
                    {
                        if (invalid[j] == c)
                        {
                            disallowed = true;
                            break;
                        }
                    }
                }

                builder.Append(disallowed ? '-' : c);
            }

            string result = builder.ToString().Trim(' ', '.', '-');
            return result.Length > 0 ? result : fallback;
        }

        /// <summary>
        /// Hases the parent segment using the specified name
        /// </summary>
        /// <param name="name">The name</param>
        /// <returns>The bool</returns>
        private static bool HasParentSegment(string name)
        {
            string[] segments = name.Split('/');
            for (int i = 0; i < segments.Length; i++)
            {
                if (segments[i] == "..")
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Appends the long using the specified builder
        /// </summary>
        /// <param name="builder">The builder</param>
        /// <param name="first">The first</param>
        /// <param name="name">The name</param>
        /// <param name="value">The value</param>
        private static void AppendLong(StringBuilder builder, ref bool first, string name, long value)
        {
            if (!first)
            {
                builder.Append(',');
            }

            first = false;
            AssetJsonUtil.AppendQuoted(builder, name);
            builder.Append(':');
            builder.Append(value.ToString(CultureInfo.InvariantCulture));
        }

        /// <summary>
        /// Collects the existing asset ids using the specified assets root
        /// </summary>
        /// <param name="assetsRoot">The assets root</param>
        /// <returns>The ids</returns>
        private static HashSet<string> CollectExistingAssetIds(string assetsRoot)
        {
            HashSet<string> ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                if (!Directory.Exists(assetsRoot))
                {
                    return ids;
                }

                string[] metas = Directory.GetFiles(assetsRoot, "*.meta", SearchOption.AllDirectories);
                for (int i = 0; i < metas.Length; i++)
                {
                    try
                    {
                        string text = File.ReadAllText(metas[i], Encoding.UTF8);
                        if (AssetMetadataCodec.TryDeserialize(text, out AssetMetadata metadata, out _) &&
                            !string.IsNullOrWhiteSpace(metadata.AssetId))
                        {
                            ids.Add(metadata.AssetId);
                        }
                    }
                    catch
                    {
                        // Ignore unreadable metadata sidecars; they do not block import.
                    }
                }
            }
            catch
            {
                // Best-effort scan; GUID conflicts are still resolved for parsed metadata.
            }

            return ids;
        }

        /// <summary>
        /// Tries the prepare metadata using the specified staged meta path
        /// </summary>
        /// <param name="stagedMetaPath">The staged meta path</param>
        /// <param name="stagedRootForMeta">The staged root for meta</param>
        /// <param name="existingAssetIds">The existing asset ids</param>
        /// <param name="forceNewId">The force new id</param>
        /// <param name="sourceHash">The source hash</param>
        /// <param name="outputPath">The output path</param>
        /// <param name="error">The error</param>
        /// <returns>The bool</returns>
        private static bool TryPrepareMetadata(string stagedMetaPath, string stagedRootForMeta,
            HashSet<string> existingAssetIds, bool forceNewId, string sourceHash, out string outputPath,
            out string error)
        {
            outputPath = stagedMetaPath;
            error = string.Empty;
            string text;
            try
            {
                text = File.ReadAllText(stagedMetaPath, Encoding.UTF8);
            }
            catch (Exception exception)
            {
                error = "Could not read packaged asset metadata: " + exception.Message;
                return false;
            }

            if (!AssetMetadataCodec.TryDeserialize(text, out AssetMetadata metadata, out _))
            {
                return true;
            }

            bool needsNewId = forceNewId || string.IsNullOrWhiteSpace(metadata.AssetId) ||
                              existingAssetIds.Contains(metadata.AssetId);
            if (!needsNewId)
            {
                existingAssetIds.Add(metadata.AssetId);
                return true;
            }

            metadata.AssetId = Guid.NewGuid().ToString("N");
            metadata.SourceHash = sourceHash ?? metadata.SourceHash;
            metadata.ImportKey = string.Empty;
            metadata.Artifacts.Clear();
            for (int i = 0; i < metadata.SubAssets.Count; i++)
            {
                metadata.SubAssets[i].Id = Guid.NewGuid().ToString("N");
            }

            if (!metadata.Validate(out string validationError))
            {
                error = "Packaged asset metadata could not be remapped: " + validationError;
                return false;
            }

            string modifiedPath = Path.Combine(stagedRootForMeta,
                "meta_" + Guid.NewGuid().ToString("N") + ".json");
            try
            {
                File.WriteAllText(modifiedPath, AssetMetadataCodec.Serialize(metadata), new UTF8Encoding(false));
            }
            catch (Exception exception)
            {
                error = "Could not prepare asset metadata: " + exception.Message;
                return false;
            }

            existingAssetIds.Add(metadata.AssetId);
            outputPath = modifiedPath;
            return true;
        }

        /// <summary>
        /// Finds the unique asset path using the specified project root
        /// </summary>
        /// <param name="projectRoot">The project root</param>
        /// <param name="relativePath">The relative path</param>
        /// <returns>The normalized</returns>
        private static string FindUniqueAssetPath(string projectRoot, string relativePath)
        {
            if (!TryNormalizeAssetPath(relativePath, out string normalized))
            {
                return relativePath;
            }

            int slash = normalized.LastIndexOf('/');
            string directory = slash >= 0 ? normalized.Substring(0, slash + 1) : "Assets/";
            string fileName = slash >= 0 ? normalized.Substring(slash + 1) : normalized;
            string stem;
            string extension;
            if (fileName.EndsWith(".scene.json", StringComparison.OrdinalIgnoreCase))
            {
                stem = fileName.Substring(0, fileName.Length - ".scene.json".Length);
                extension = ".scene.json";
            }
            else
            {
                extension = Path.GetExtension(fileName);
                stem = fileName.Substring(0, fileName.Length - extension.Length);
            }

            for (int index = 1; index < 100000; index++)
            {
                string candidate = directory + stem + " (" + index.ToString(CultureInfo.InvariantCulture) + ")" +
                                   extension;
                if (TryNormalizeAssetPath(candidate, out string candidateNormalized))
                {
                    string full = ResolveAssetPath(projectRoot, candidateNormalized, out _);
                    if (full != null && !File.Exists(full) && !Directory.Exists(full) &&
                        !File.Exists(full + ".meta"))
                    {
                        return candidateNormalized;
                    }
                }
            }

            return normalized;
        }

        /// <summary>
        /// Commits the file using the specified source path
        /// </summary>
        /// <param name="sourcePath">The source path</param>
        /// <param name="destinationPath">The destination path</param>
        /// <param name="backupRoot">The backup root</param>
        /// <param name="backupIndex">The backup index</param>
        /// <param name="backups">The backups</param>
        /// <param name="createdFiles">The created files</param>
        /// <param name="error">The error</param>
        /// <returns>The bool</returns>
        private static bool CommitFile(string sourcePath, string destinationPath, string backupRoot, ref int backupIndex,
            List<FileBackup> backups, List<string> createdFiles, out string error)
        {
            error = string.Empty;
            string tempPath = destinationPath + ".tmp-" + Guid.NewGuid().ToString("N");
            try
            {
                string directory = Path.GetDirectoryName(destinationPath);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                bool existed = File.Exists(destinationPath);
                if (existed)
                {
                    Directory.CreateDirectory(backupRoot);
                    string backupPath = Path.Combine(backupRoot,
                        (backupIndex++).ToString(CultureInfo.InvariantCulture) + ".bak");
                    File.Copy(destinationPath, backupPath, true);
                    backups.Add(new FileBackup {OriginalPath = destinationPath, BackupPath = backupPath});
                }

                File.Copy(sourcePath, tempPath, false);
                File.Move(tempPath, destinationPath, true);
                if (!existed)
                {
                    createdFiles.Add(destinationPath);
                }

                return true;
            }
            catch (Exception exception)
            {
                TryDeleteFile(tempPath);
                error = "Could not write imported file: " + exception.Message;
                return false;
            }
        }

        /// <summary>
        /// Rollbacks the files using the specified backups
        /// </summary>
        /// <param name="backups">The backups</param>
        /// <param name="createdFiles">The created files</param>
        private static void RollbackFiles(List<FileBackup> backups, List<string> createdFiles)
        {
            for (int i = createdFiles.Count - 1; i >= 0; i--)
            {
                TryDeleteFile(createdFiles[i]);
            }

            for (int i = backups.Count - 1; i >= 0; i--)
            {
                try
                {
                    if (File.Exists(backups[i].BackupPath))
                    {
                        File.Copy(backups[i].BackupPath, backups[i].OriginalPath, true);
                    }
                }
                catch
                {
                    // Best-effort rollback.
                }
            }
        }

        /// <summary>
        /// Tries the delete file using the specified path
        /// </summary>
        /// <param name="path">The path</param>
        private static void TryDeleteFile(string path)
        {
            try
            {
                if (!string.IsNullOrEmpty(path) && File.Exists(path))
                {
                    File.Delete(path);
                }
            }
            catch
            {
                // Best-effort cleanup.
            }
        }

        /// <summary>
        /// The staged import class
        /// </summary>
        private sealed class StagedImport
        {
            /// <summary>
            /// The asset
            /// </summary>
            public AssetPackageAssetInfo Asset;
            /// <summary>
            /// The empty
            /// </summary>
            public string SourceStagePath = string.Empty;
            /// <summary>
            /// The empty
            /// </summary>
            public string MetadataStagePath = string.Empty;
        }

        /// <summary>
        /// The file backup class
        /// </summary>
        private sealed class FileBackup
        {
            /// <summary>
            /// The empty
            /// </summary>
            public string OriginalPath = string.Empty;
            /// <summary>
            /// The empty
            /// </summary>
            public string BackupPath = string.Empty;
        }
    }
}
