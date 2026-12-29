using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using Alis.App.Engine.Engine2D;

namespace Alis.App.Engine.Editor
{
    /// <summary>Aggregate result of importing the active project's Assets folder.</summary>
    public sealed class EditorAssetImportResult
    {
        /// <summary>Gets or sets whether the project root supports desktop asset importing.</summary>
        public bool Available { get; set; }

        /// <summary>Gets or sets an optional top-level error/diagnostic message.</summary>
        public string Message { get; set; } = string.Empty;

        /// <summary>Gets every per-file record produced during the scan.</summary>
        public List<AssetImportRecord> Records { get; } = new List<AssetImportRecord>();

        /// <summary>Gets the number of assets imported or reimported.</summary>
        public int ImportedCount { get; set; }

        /// <summary>Gets the number of assets whose metadata was already up to date.</summary>
        public int UpToDateCount { get; set; }

        /// <summary>Gets the number of assets whose import failed.</summary>
        public int FailedCount { get; set; }

        /// <summary>Gets the number of files skipped because no built-in importer supports them.</summary>
        public int UnsupportedCount { get; set; }

        /// <summary>Gets whether the scan completed without a top-level failure.</summary>
        public bool Success => Available && string.IsNullOrEmpty(Message);

        /// <summary>Gets whether any asset was imported or reimported.</summary>
        public bool HasChanges => ImportedCount > 0;
    }

    /// <summary>
    ///     Connects the editor Assets browser to the Engine2D asset import pipeline: scans
    ///     <c>Assets/</c> deterministically, preserves existing per-asset import settings/targets,
    ///     skips generated outputs and reports per-file import records.
    /// </summary>
    public sealed class EditorAssetImportService
    {
        /// <summary>Generated derived-artifact directory excluded from source imports.</summary>
        public const string GeneratedFolder = "Assets/Generated";

        /// <summary>Built-in source extensions handled without touching unrelated files.</summary>
        private static readonly HashSet<string> SupportedExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".png", ".bmp", ".jpg", ".jpeg", ".json", ".txt", ".csv", ".xml", ".yaml", ".yml", ".wav", ".ogg"
        };

        /// <summary>The project root this service imports.</summary>
        public string ProjectRoot { get; }

        /// <summary>Initializes the importer service for a project root.</summary>
        public EditorAssetImportService(string projectRoot)
        {
            ProjectRoot = string.IsNullOrWhiteSpace(projectRoot) ? string.Empty : projectRoot;
        }

        /// <summary>Imports all supported source assets under the project's Assets folder.</summary>
        public EditorAssetImportResult ImportAll(CancellationToken cancellationToken = default)
        {
            EditorAssetImportResult result = new EditorAssetImportResult();
            if (OperatingSystem.IsBrowser() || Engine2DPlatform.IsBrowser() ||
                string.IsNullOrWhiteSpace(ProjectRoot) || ProjectRoot.StartsWith("/alis/", StringComparison.Ordinal))
            {
                result.Available = false;
                result.Message = "Asset importing requires a desktop project folder.";
                return result;
            }

            string assetsRoot = Path.Combine(ProjectRoot, "Assets");
            if (!Directory.Exists(assetsRoot))
            {
                result.Available = true;
                return result;
            }

            result.Available = true;
            try
            {
                AssetImportPipeline pipeline = new AssetImportPipeline(ProjectRoot);
                List<string> files = CollectSourceFiles(assetsRoot, result);
                files.Sort(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < files.Count; i++)
                {
                    if (cancellationToken.IsCancellationRequested)
                    {
                        result.Message = "Asset import cancelled.";
                        break;
                    }

                    string relative = MakeProjectRelative(files[i]);
                    if (relative == null || relative.StartsWith(GeneratedFolder + "/", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    string extension = Path.GetExtension(relative);
                    if (!SupportedExtensions.Contains(extension))
                    {
                        result.UnsupportedCount++;
                        continue;
                    }

                    AssetImportSettings settings = new AssetImportSettings();
                    string target = "default";
                    string metaPath = AssetMetadataStore.GetMetaPath(ProjectRoot, relative);
                    if (File.Exists(metaPath) &&
                        AssetMetadataStore.TryLoadFromMetaPath(metaPath, out AssetMetadata existing, out _))
                    {
                        if (!string.IsNullOrWhiteSpace(existing.Target))
                        {
                            target = existing.Target;
                        }

                        if (!string.IsNullOrWhiteSpace(existing.SettingsJson) &&
                            AssetImportSettings.TryDeserialize(existing.SettingsJson, out AssetImportSettings stored, out _))
                        {
                            settings = stored;
                        }
                    }

                    AssetImportRecord record = pipeline.ImportFile(relative, settings, target);
                    result.Records.Add(record);
                    switch (record.Status)
                    {
                        case AssetImportStatus.Imported:
                            result.ImportedCount++;
                            break;
                        case AssetImportStatus.UpToDate:
                            result.UpToDateCount++;
                            break;
                        case AssetImportStatus.Unsupported:
                            result.UnsupportedCount++;
                            break;
                        default:
                            result.FailedCount++;
                            break;
                    }
                }
            }
            catch (Exception exception)
            {
                result.Message = "Asset import failed: " + exception.Message;
            }

            return result;
        }

        /// <summary>Loads metadata for a path relative to Assets/ when present.</summary>
        public static bool TryReadMetadata(string projectRoot, string relativeToAssets, out AssetMetadata metadata)
        {
            metadata = null;
            if (string.IsNullOrWhiteSpace(projectRoot) || string.IsNullOrWhiteSpace(relativeToAssets) ||
                OperatingSystem.IsBrowser() || projectRoot.StartsWith("/alis/", StringComparison.Ordinal))
            {
                return false;
            }

            string normalized = relativeToAssets.Replace('\\', '/').TrimStart('/');
            if (normalized.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase))
            {
                normalized = normalized.Substring("Assets/".Length);
            }

            string relative = AssetMetadataStore.NormalizeRelativePath("Assets/" + normalized);
            return relative != null && AssetMetadataStore.TryLoad(projectRoot, relative, out metadata, out _);
        }

        /// <summary>Collects source files under Assets, skipping metadata, temp and symlinked directories.</summary>
        private static List<string> CollectSourceFiles(string assetsRoot, EditorAssetImportResult result)
        {
            List<string> files = new List<string>();
            Stack<string> pending = new Stack<string>();
            pending.Push(assetsRoot);
            while (pending.Count > 0)
            {
                string directory = pending.Pop();
                string[] childDirectories;
                string[] childFiles;
                try
                {
                    childDirectories = Directory.GetDirectories(directory);
                    childFiles = Directory.GetFiles(directory);
                }
                catch (Exception exception)
                {
                    result.Message = "Could not scan Assets folder: " + exception.Message;
                    continue;
                }

                for (int i = 0; i < childDirectories.Length; i++)
                {
                    string child = childDirectories[i];
                    string name = Path.GetFileName(child);
                    if (name.StartsWith(".", StringComparison.Ordinal) ||
                        string.Equals(name, "Generated", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    try
                    {
                        if ((File.GetAttributes(child) & FileAttributes.ReparsePoint) != 0)
                        {
                            continue;
                        }
                    }
                    catch
                    {
                        continue;
                    }

                    pending.Push(child);
                }

                for (int i = 0; i < childFiles.Length; i++)
                {
                    string file = childFiles[i];
                    string name = Path.GetFileName(file);
                    if (name.StartsWith(".", StringComparison.Ordinal) ||
                        name.EndsWith(".meta", StringComparison.OrdinalIgnoreCase) ||
                        name.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    files.Add(file);
                }
            }

            return files;
        }

        /// <summary>Converts an absolute path under ProjectRoot into a normalized project-relative path.</summary>
        private string MakeProjectRelative(string fullPath)
        {
            try
            {
                string root = Path.GetFullPath(ProjectRoot).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) +
                              Path.DirectorySeparatorChar;
                string full = Path.GetFullPath(fullPath);
                StringComparison comparison = OperatingSystem.IsWindows() || OperatingSystem.IsMacOS()
                    ? StringComparison.OrdinalIgnoreCase
                    : StringComparison.Ordinal;
                if (!full.StartsWith(root, comparison))
                {
                    return null;
                }

                return AssetMetadataStore.NormalizeRelativePath(full.Substring(root.Length).Replace('\\', '/'));
            }
            catch
            {
                return null;
            }
        }
    }
}
