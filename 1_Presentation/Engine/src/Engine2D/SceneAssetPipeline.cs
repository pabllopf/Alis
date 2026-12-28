using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using Alis.Core.Graphic;

namespace Alis.App.Engine.Engine2D
{
    /// <summary>Severity of an asset pipeline or catalog diagnostic.</summary>
    public enum AssetDiagnosticSeverity
    {
        /// <summary>
        /// The info asset diagnostic severity
        /// </summary>
        Info,
        /// <summary>
        /// The warning asset diagnostic severity
        /// </summary>
        Warning,
        /// <summary>
        /// The error asset diagnostic severity
        /// </summary>
        Error
    }

    /// <summary>A structured asset pipeline diagnostic with path and stable code.</summary>
    public sealed class AssetDiagnostic
    {
        /// <summary>Gets or sets the diagnostic severity.</summary>
        public AssetDiagnosticSeverity Severity { get; set; } = AssetDiagnosticSeverity.Warning;

        /// <summary>Gets or sets the stable machine-readable diagnostic code.</summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>Gets or sets the human-readable message.</summary>
        public string Message { get; set; } = string.Empty;

        /// <summary>Gets or sets the affected project-relative path, when applicable.</summary>
        public string Path { get; set; } = string.Empty;

        /// <summary>Gets or sets the affected asset identifier, when applicable.</summary>
        public string AssetId { get; set; } = string.Empty;

        /// <summary>Creates a diagnostic.</summary>
        public static AssetDiagnostic Create(AssetDiagnosticSeverity severity, string code, string message,
            string path = "", string assetId = "") =>
            new AssetDiagnostic
            {
                Severity = severity,
                Code = code ?? string.Empty,
                Message = message ?? string.Empty,
                Path = path ?? string.Empty,
                AssetId = assetId ?? string.Empty
            };
    }

    /// <summary>Type of an importer setting consumed by tools or metadata UI.</summary>
    public enum AssetImportSettingKind
    {
        /// <summary>
        /// The string asset import setting kind
        /// </summary>
        String,
        /// <summary>
        /// The int asset import setting kind
        /// </summary>
        Int,
        /// <summary>
        /// The float asset import setting kind
        /// </summary>
        Float,
        /// <summary>
        /// The bool asset import setting kind
        /// </summary>
        Bool
    }

    /// <summary>Declares one importer setting, its type and default value.</summary>
    public sealed class AssetImportSettingDefinition
    {
        /// <summary>Gets or sets the setting key.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the typed kind.</summary>
        public AssetImportSettingKind Kind { get; set; } = AssetImportSettingKind.String;

        /// <summary>Gets or sets the default canonical string value.</summary>
        public string DefaultValue { get; set; } = string.Empty;
    }

    /// <summary>Normalized importer settings with deterministic canonical JSON encoding.</summary>
    public sealed class AssetImportSettings
    {
        /// <summary>Gets the normalized setting values keyed by lower-case setting name.</summary>
        public Dictionary<string, string> Values { get; } = new Dictionary<string, string>(StringComparer.Ordinal);

        /// <summary>Sets a setting value; null removes the entry.</summary>
        public void SetValue(string key, string value)
        {
            string normalized = (key ?? string.Empty).Trim().ToLowerInvariant();
            if (normalized.Length == 0)
            {
                throw new ArgumentException("Setting key is required.", nameof(key));
            }

            if (value == null)
            {
                Values.Remove(normalized);
            }
            else
            {
                Values[normalized] = value.Trim();
            }
        }

        /// <summary>Sets an integer setting.</summary>
        public void SetInt(string key, int value) =>
            SetValue(key, value.ToString(CultureInfo.InvariantCulture));

        /// <summary>Sets a float setting.</summary>
        public void SetFloat(string key, float value) =>
            SetValue(key, value.ToString("R", CultureInfo.InvariantCulture));

        /// <summary>Sets a boolean setting.</summary>
        public void SetBool(string key, bool value) => SetValue(key, value ? "true" : "false");

        /// <summary>Reads a canonical string value.</summary>
        public string GetValue(string key, string fallback = "")
        {
            string normalized = (key ?? string.Empty).Trim().ToLowerInvariant();
            return Values.TryGetValue(normalized, out string value) ? value : fallback;
        }

        /// <summary>Reads an integer setting.</summary>
        public int GetInt(string key, int fallback = 0) =>
            int.TryParse(GetValue(key, string.Empty), NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed)
                ? parsed
                : fallback;

        /// <summary>Reads a float setting.</summary>
        public float GetFloat(string key, float fallback = 0f) =>
            float.TryParse(GetValue(key, string.Empty), NumberStyles.Float, CultureInfo.InvariantCulture, out float parsed)
                ? parsed
                : fallback;

        /// <summary>Reads a boolean setting.</summary>
        public bool GetBool(string key, bool fallback = false)
        {
            string value = GetValue(key, string.Empty);
            if (bool.TryParse(value, out bool parsed))
            {
                return parsed;
            }

            return value == "1" ? true : value == "0" ? false : fallback;
        }

        /// <summary>Returns a sorted-key JSON encoding used in import keys.</summary>
        public string GetCanonicalJson()
        {
            List<string> keys = new List<string>(Values.Keys);
            keys.Sort(StringComparer.Ordinal);
            StringBuilder builder = new StringBuilder();
            builder.Append('{');
            bool first = true;
            for (int i = 0; i < keys.Count; i++)
            {
                AssetJsonUtil.AppendString(builder, ref first, keys[i], Values[keys[i]]);
            }

            builder.Append('}');
            return builder.ToString();
        }

        /// <summary>Parses canonical settings JSON.</summary>
        public static bool TryDeserialize(string json, out AssetImportSettings settings, out string error)
        {
            settings = new AssetImportSettings();
            error = string.Empty;
            if (string.IsNullOrWhiteSpace(json))
            {
                return true;
            }

            try
            {
                Dictionary<string, string> values = AssetJsonUtil.ParseObject(json);
                foreach (KeyValuePair<string, string> pair in values)
                {
                    settings.SetValue(pair.Key, pair.Value);
                }

                return true;
            }
            catch (Exception exception)
            {
                settings = null;
                error = "Invalid import settings JSON: " + exception.Message;
                return false;
            }
        }

        /// <summary>Creates a deep copy.</summary>
        public AssetImportSettings Clone()
        {
            AssetImportSettings copy = new AssetImportSettings();
            foreach (KeyValuePair<string, string> pair in Values)
            {
                copy.Values[pair.Key] = pair.Value;
            }

            return copy;
        }
    }

    /// <summary>A stable sub-resource produced by an importer (for example a sprite frame).</summary>
    public sealed class AssetSubAsset
    {
        /// <summary>Gets or sets the stable GUID of the sub-asset.</summary>
        public string Id { get; set; } = string.Empty;

        /// <summary>Gets or sets the stable name within the parent asset.</summary>
        public string Name { get; set; } = "main";

        /// <summary>Gets or sets the sub-resource kind.</summary>
        public string Kind { get; set; } = "main";

        /// <summary>Gets or sets the source rectangle X in pixels.</summary>
        public int SourceX { get; set; }

        /// <summary>Gets or sets the source rectangle Y in pixels.</summary>
        public int SourceY { get; set; }

        /// <summary>Gets or sets the source rectangle width in pixels.</summary>
        public int SourceWidth { get; set; }

        /// <summary>Gets or sets the source rectangle height in pixels.</summary>
        public int SourceHeight { get; set; }

        /// <summary>Creates a deep copy.</summary>
        public AssetSubAsset Clone() => new AssetSubAsset
        {
            Id = Id,
            Name = Name,
            Kind = Kind,
            SourceX = SourceX,
            SourceY = SourceY,
            SourceWidth = SourceWidth,
            SourceHeight = SourceHeight
        };
    }

    /// <summary>A derived artifact and its content hash recorded in metadata for cache validation.</summary>
    public sealed class AssetArtifactRecord
    {
        /// <summary>Gets or sets the project-relative artifact path.</summary>
        public string Path { get; set; } = string.Empty;

        /// <summary>Gets or sets the SHA-256 content hash.</summary>
        public string Hash { get; set; } = string.Empty;

        /// <summary>Creates a deep copy.</summary>
        public AssetArtifactRecord Clone() => new AssetArtifactRecord { Path = Path, Hash = Hash };
    }

    /// <summary>Stable import metadata stored in a <c>.meta</c> sidecar next to each source asset.</summary>
    public sealed class AssetMetadata
    {
        /// <summary>Current metadata schema version.</summary>
        public const int CurrentSchemaVersion = 1;

        /// <summary>Gets or sets the schema version.</summary>
        public int SchemaVersion { get; set; } = CurrentSchemaVersion;

        /// <summary>Gets or sets the persistent GUID of the source asset.</summary>
        public string AssetId { get; set; } = string.Empty;

        /// <summary>Gets or sets the importer identifier that produced the metadata.</summary>
        public string ImporterId { get; set; } = string.Empty;

        /// <summary>Gets or sets the importer version recorded on the last import.</summary>
        public int ImporterVersion { get; set; }

        /// <summary>Gets or sets the target profile used for artifacts.</summary>
        public string Target { get; set; } = "default";

        /// <summary>Gets or sets the SHA-256 hash of source bytes.</summary>
        public string SourceHash { get; set; } = string.Empty;

        /// <summary>Gets or sets the deterministic import key.</summary>
        public string ImportKey { get; set; } = string.Empty;

        /// <summary>Gets or sets the canonical normalized settings JSON.</summary>
        public string SettingsJson { get; set; } = "{}";

        /// <summary>Gets the project-relative dependency paths.</summary>
        public List<string> Dependencies { get; set; } = new List<string>();

        /// <summary>Gets the stable sub-assets produced from the source.</summary>
        public List<AssetSubAsset> SubAssets { get; set; } = new List<AssetSubAsset>();

        /// <summary>Gets the derived artifact paths and hashes.</summary>
        public List<AssetArtifactRecord> Artifacts { get; set; } = new List<AssetArtifactRecord>();

        /// <summary>Gets the user labels (tooling metadata).</summary>
        public List<string> Labels { get; set; } = new List<string>();

        /// <summary>Gets the user collections (tooling metadata).</summary>
        public List<string> Collections { get; set; } = new List<string>();

        /// <summary>Gets or sets the optional author attribution.</summary>
        public string Author { get; set; } = string.Empty;

        /// <summary>Gets or sets the optional license attribution.</summary>
        public string License { get; set; } = string.Empty;

        /// <summary>Gets or sets optional provenance/origin text.</summary>
        public string Provenance { get; set; } = string.Empty;

        /// <summary>Creates a deep copy of the metadata.</summary>
        public AssetMetadata Clone()
        {
            AssetMetadata copy = new AssetMetadata
            {
                SchemaVersion = SchemaVersion,
                AssetId = AssetId,
                ImporterId = ImporterId,
                ImporterVersion = ImporterVersion,
                Target = Target,
                SourceHash = SourceHash,
                ImportKey = ImportKey,
                SettingsJson = SettingsJson,
                Author = Author,
                License = License,
                Provenance = Provenance,
                Dependencies = new List<string>(Dependencies ?? new List<string>()),
                SubAssets = new List<AssetSubAsset>(),
                Artifacts = new List<AssetArtifactRecord>(),
                Labels = new List<string>(Labels ?? new List<string>()),
                Collections = new List<string>(Collections ?? new List<string>())
            };
            if (SubAssets != null)
            {
                for (int i = 0; i < SubAssets.Count; i++)
                {
                    copy.SubAssets.Add(SubAssets[i].Clone());
                }
            }

            if (Artifacts != null)
            {
                for (int i = 0; i < Artifacts.Count; i++)
                {
                    copy.Artifacts.Add(Artifacts[i].Clone());
                }
            }

            return copy;
        }

        /// <summary>Validates schema, GUIDs and collection fields.</summary>
        public bool Validate(out string error)
        {
            error = string.Empty;
            if (SchemaVersion <= 0 || SchemaVersion > CurrentSchemaVersion)
            {
                error = "Unsupported asset metadata schema version: " + SchemaVersion;
                return false;
            }

            if (!Guid.TryParse(AssetId, out _))
            {
                error = "Asset metadata requires a valid AssetId GUID.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(ImporterId))
            {
                error = "Asset metadata requires an ImporterId.";
                return false;
            }

            HashSet<string> subNames = new HashSet<string>(StringComparer.Ordinal);
            HashSet<string> subIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < SubAssets.Count; i++)
            {
                AssetSubAsset sub = SubAssets[i];
                if (sub == null || string.IsNullOrWhiteSpace(sub.Name) || !Guid.TryParse(sub.Id, out _))
                {
                    error = "Asset sub-asset at index " + i + " requires a name and valid GUID.";
                    return false;
                }

                if (!subNames.Add(sub.Name) || !subIds.Add(sub.Id))
                {
                    error = "Duplicate sub-asset name or id in metadata: " + sub.Name;
                    return false;
                }
            }

            for (int i = 0; i < Dependencies.Count; i++)
            {
                if (string.IsNullOrWhiteSpace(Dependencies[i]) || Dependencies[i].StartsWith("/", StringComparison.Ordinal) ||
                    Dependencies[i].Contains(".."))
                {
                    error = "Invalid dependency path in asset metadata: " + (Dependencies[i] ?? string.Empty);
                    return false;
                }
            }

            return true;
        }
    }

    /// <summary>Deterministic JSON codec for <see cref="AssetMetadata" />.</summary>
    public static class AssetMetadataCodec
    {
        /// <summary>Serializes metadata in a stable field order.</summary>
        public static string Serialize(AssetMetadata metadata)
        {
            if (metadata == null)
            {
                throw new ArgumentNullException(nameof(metadata));
            }

            StringBuilder builder = new StringBuilder(512);
            builder.Append('{');
            bool first = true;
            AssetJsonUtil.AppendInt(builder, ref first, "SchemaVersion", metadata.SchemaVersion);
            AssetJsonUtil.AppendString(builder, ref first, "AssetId", metadata.AssetId);
            AssetJsonUtil.AppendString(builder, ref first, "ImporterId", metadata.ImporterId);
            AssetJsonUtil.AppendInt(builder, ref first, "ImporterVersion", metadata.ImporterVersion);
            AssetJsonUtil.AppendString(builder, ref first, "Target", metadata.Target);
            AssetJsonUtil.AppendString(builder, ref first, "SourceHash", metadata.SourceHash);
            AssetJsonUtil.AppendString(builder, ref first, "ImportKey", metadata.ImportKey);
            AssetJsonUtil.AppendString(builder, ref first, "SettingsJson", metadata.SettingsJson);
            AssetJsonUtil.AppendName(builder, ref first, "Dependencies");
            builder.Append('[');
            for (int i = 0; i < metadata.Dependencies.Count; i++)
            {
                if (i > 0)
                {
                    builder.Append(',');
                }

                AssetJsonUtil.AppendQuoted(builder, metadata.Dependencies[i]);
            }

            builder.Append(']');
            AssetJsonUtil.AppendName(builder, ref first, "SubAssets");
            builder.Append('[');
            for (int i = 0; i < metadata.SubAssets.Count; i++)
            {
                if (i > 0)
                {
                    builder.Append(',');
                }

                AssetSubAsset sub = metadata.SubAssets[i];
                builder.Append('{');
                bool sf = true;
                AssetJsonUtil.AppendString(builder, ref sf, "Id", sub.Id);
                AssetJsonUtil.AppendString(builder, ref sf, "Name", sub.Name);
                AssetJsonUtil.AppendString(builder, ref sf, "Kind", sub.Kind);
                AssetJsonUtil.AppendInt(builder, ref sf, "SourceX", sub.SourceX);
                AssetJsonUtil.AppendInt(builder, ref sf, "SourceY", sub.SourceY);
                AssetJsonUtil.AppendInt(builder, ref sf, "SourceWidth", sub.SourceWidth);
                AssetJsonUtil.AppendInt(builder, ref sf, "SourceHeight", sub.SourceHeight);
                builder.Append('}');
            }

            builder.Append(']');
            AssetJsonUtil.AppendName(builder, ref first, "Artifacts");
            builder.Append('[');
            for (int i = 0; i < metadata.Artifacts.Count; i++)
            {
                if (i > 0)
                {
                    builder.Append(',');
                }

                AssetArtifactRecord artifact = metadata.Artifacts[i];
                builder.Append('{');
                bool af = true;
                AssetJsonUtil.AppendString(builder, ref af, "Path", artifact.Path);
                AssetJsonUtil.AppendString(builder, ref af, "Hash", artifact.Hash);
                builder.Append('}');
            }

            builder.Append(']');
            AppendStringArray(builder, ref first, "Labels", metadata.Labels);
            AppendStringArray(builder, ref first, "Collections", metadata.Collections);
            AssetJsonUtil.AppendString(builder, ref first, "Author", metadata.Author);
            AssetJsonUtil.AppendString(builder, ref first, "License", metadata.License);
            AssetJsonUtil.AppendString(builder, ref first, "Provenance", metadata.Provenance);
            builder.Append('}');
            return builder.ToString();
        }

        /// <summary>Parses and validates metadata JSON.</summary>
        public static bool TryDeserialize(string json, out AssetMetadata metadata, out string error)
        {
            metadata = null;
            error = string.Empty;
            if (string.IsNullOrWhiteSpace(json))
            {
                error = "Asset metadata is empty.";
                return false;
            }

            try
            {
                Dictionary<string, string> root = AssetJsonUtil.ParseObject(json);
                AssetMetadata result = new AssetMetadata
                {
                    SchemaVersion = AssetJsonUtil.GetInt(root, "SchemaVersion", 0),
                    AssetId = AssetJsonUtil.GetString(root, "AssetId"),
                    ImporterId = AssetJsonUtil.GetString(root, "ImporterId"),
                    ImporterVersion = AssetJsonUtil.GetInt(root, "ImporterVersion"),
                    Target = AssetJsonUtil.GetString(root, "Target", "default"),
                    SourceHash = AssetJsonUtil.GetString(root, "SourceHash"),
                    ImportKey = AssetJsonUtil.GetString(root, "ImportKey"),
                    SettingsJson = AssetJsonUtil.GetString(root, "SettingsJson", "{}"),
                    Author = AssetJsonUtil.GetString(root, "Author"),
                    License = AssetJsonUtil.GetString(root, "License"),
                    Provenance = AssetJsonUtil.GetString(root, "Provenance")
                };
                List<string> dependencies = AssetJsonUtil.SplitArray(AssetJsonUtil.GetString(root, "Dependencies", "[]"));
                for (int i = 0; i < dependencies.Count; i++)
                {
                    result.Dependencies.Add(Unquote(dependencies[i]));
                }

                List<string> subAssets = AssetJsonUtil.SplitArray(AssetJsonUtil.GetString(root, "SubAssets", "[]"));
                for (int i = 0; i < subAssets.Count; i++)
                {
                    Dictionary<string, string> data = AssetJsonUtil.ParseObject(subAssets[i]);
                    result.SubAssets.Add(new AssetSubAsset
                    {
                        Id = AssetJsonUtil.GetString(data, "Id"),
                        Name = AssetJsonUtil.GetString(data, "Name"),
                        Kind = AssetJsonUtil.GetString(data, "Kind", "main"),
                        SourceX = AssetJsonUtil.GetInt(data, "SourceX"),
                        SourceY = AssetJsonUtil.GetInt(data, "SourceY"),
                        SourceWidth = AssetJsonUtil.GetInt(data, "SourceWidth"),
                        SourceHeight = AssetJsonUtil.GetInt(data, "SourceHeight")
                    });
                }

                List<string> artifacts = AssetJsonUtil.SplitArray(AssetJsonUtil.GetString(root, "Artifacts", "[]"));
                for (int i = 0; i < artifacts.Count; i++)
                {
                    Dictionary<string, string> data = AssetJsonUtil.ParseObject(artifacts[i]);
                    result.Artifacts.Add(new AssetArtifactRecord
                    {
                        Path = AssetJsonUtil.GetString(data, "Path"),
                        Hash = AssetJsonUtil.GetString(data, "Hash")
                    });
                }

                List<string> labels = AssetJsonUtil.SplitArray(AssetJsonUtil.GetString(root, "Labels", "[]"));
                for (int i = 0; i < labels.Count; i++)
                {
                    result.Labels.Add(Unquote(labels[i]));
                }

                List<string> collections = AssetJsonUtil.SplitArray(AssetJsonUtil.GetString(root, "Collections", "[]"));
                for (int i = 0; i < collections.Count; i++)
                {
                    result.Collections.Add(Unquote(collections[i]));
                }

                result.Dependencies.Sort(StringComparer.Ordinal);
                if (!result.Validate(out error))
                {
                    return false;
                }

                metadata = result;
                return true;
            }
            catch (Exception exception)
            {
                error = "Failed to parse asset metadata: " + exception.Message;
                return false;
            }
        }

        /// <summary>
        /// Appends the string array using the specified builder
        /// </summary>
        /// <param name="builder">The builder</param>
        /// <param name="first">The first</param>
        /// <param name="name">The name</param>
        /// <param name="values">The values</param>
        private static void AppendStringArray(StringBuilder builder, ref bool first, string name, List<string> values)
        {
            AssetJsonUtil.AppendName(builder, ref first, name);
            builder.Append('[');
            for (int i = 0; i < values.Count; i++)
            {
                if (i > 0)
                {
                    builder.Append(',');
                }

                AssetJsonUtil.AppendQuoted(builder, values[i]);
            }

            builder.Append(']');
        }

        /// <summary>
        /// Unquotes the raw
        /// </summary>
        /// <param name="raw">The raw</param>
        /// <returns>The string</returns>
        private static string Unquote(string raw)
        {
            string text = (raw ?? string.Empty).Trim();
            if (text.Length >= 2 && text[0] == '"' && text[text.Length - 1] == '"')
            {
                text = text.Substring(1, text.Length - 2);
            }

            return text.Replace("\\\"", "\"").Replace("\\\\", "\\").Replace("\\n", "\n")
                .Replace("\\r", "\r").Replace("\\t", "\t");
        }
    }

    /// <summary>Atomic sidecar store for project asset metadata.</summary>
    public static class AssetMetadataStore
    {
        /// <summary>Gets the metadata sidecar path for a project-relative asset path.</summary>
        public static string GetMetaPath(string projectRoot, string relativePath)
        {
            string root = Path.GetFullPath(string.IsNullOrWhiteSpace(projectRoot)
                ? Path.Combine(Path.GetTempPath(), "AlisEngine", "Project")
                : projectRoot);
            string relative = NormalizeRelativePath(relativePath);
            if (relative == null)
            {
                return string.Empty;
            }

            return Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar) + ".meta");
        }

        /// <summary>Loads metadata from a sidecar path.</summary>
        public static bool TryLoadFromMetaPath(string metaPath, out AssetMetadata metadata, out string error)
        {
            metadata = null;
            error = string.Empty;
            try
            {
                if (!File.Exists(metaPath))
                {
                    error = "Metadata file not found: " + metaPath;
                    return false;
                }

                return AssetMetadataCodec.TryDeserialize(File.ReadAllText(metaPath, Encoding.UTF8), out metadata, out error);
            }
            catch (Exception exception)
            {
                error = "Could not read asset metadata: " + exception.Message;
                return false;
            }
        }

        /// <summary>Atomically writes metadata to a sidecar path.</summary>
        public static bool SaveToMetaPath(string metaPath, AssetMetadata metadata, out string error)
        {
            error = string.Empty;
            if (metadata == null || !metadata.Validate(out error))
            {
                return false;
            }

            string directory = Path.GetDirectoryName(metaPath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            string temp = metaPath + ".tmp." + Guid.NewGuid().ToString("N");
            try
            {
                File.WriteAllText(temp, AssetMetadataCodec.Serialize(metadata), new UTF8Encoding(false));
                if (File.Exists(metaPath))
                {
                    File.Replace(temp, metaPath, null);
                }
                else
                {
                    File.Move(temp, metaPath);
                }

                return true;
            }
            catch (Exception exception)
            {
                error = "Could not save asset metadata: " + exception.Message;
                TryDelete(temp);
                return false;
            }
        }

        /// <summary>Loads metadata for a project-relative asset path.</summary>
        public static bool TryLoad(string projectRoot, string relativePath, out AssetMetadata metadata, out string error)
        {
            string metaPath = GetMetaPath(projectRoot, relativePath);
            if (metaPath.Length == 0)
            {
                metadata = null;
                error = "Invalid asset path.";
                return false;
            }

            return TryLoadFromMetaPath(metaPath, out metadata, out error);
        }

        /// <summary>Saves metadata for a project-relative asset path.</summary>
        public static bool Save(string projectRoot, string relativePath, AssetMetadata metadata, out string error)
        {
            string metaPath = GetMetaPath(projectRoot, relativePath);
            if (metaPath.Length == 0)
            {
                error = "Invalid asset path.";
                return false;
            }

            return SaveToMetaPath(metaPath, metadata, out error);
        }

        /// <summary>
        /// Tries the delete using the specified path
        /// </summary>
        /// <param name="path">The path</param>
        internal static void TryDelete(string path)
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
        /// Normalizes the relative path using the specified relative path
        /// </summary>
        /// <param name="relativePath">The relative path</param>
        /// <returns>The string</returns>
        internal static string NormalizeRelativePath(string relativePath)
        {
            if (string.IsNullOrWhiteSpace(relativePath))
            {
                return null;
            }

            string candidate = relativePath.Trim().Replace('\\', '/');
            if (candidate.StartsWith("/", StringComparison.Ordinal) || Path.IsPathRooted(candidate) ||
                candidate.IndexOf(':') >= 0)
            {
                return null;
            }

            string[] parts = candidate.Split(new[] {'/'}, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0)
            {
                return null;
            }

            List<string> clean = new List<string>();
            for (int i = 0; i < parts.Length; i++)
            {
                if (parts[i] == "." || parts[i] == "..")
                {
                    return null;
                }

                clean.Add(parts[i]);
            }

            return string.Join("/", clean);
        }
    }

    /// <summary>Result of inspecting a source before importing (dependency list and diagnostics).</summary>
    public sealed class AssetImportInspection
    {
        /// <summary>Gets or sets whether inspection succeeded.</summary>
        public bool Success { get; set; } = true;

        /// <summary>Gets or sets the failure reason when inspection fails.</summary>
        public string Error { get; set; } = string.Empty;

        /// <summary>Gets the project-relative dependency paths.</summary>
        public List<string> Dependencies { get; } = new List<string>();

        /// <summary>Gets optional diagnostics reported by the importer.</summary>
        public List<AssetDiagnostic> Diagnostics { get; } = new List<AssetDiagnostic>();
    }

    /// <summary>A derived file returned by an importer and committed atomically by the pipeline.</summary>
    public sealed class AssetDerivedArtifact
    {
        /// <summary>Gets or sets the project-relative artifact path under Assets/.</summary>
        public string RelativePath { get; set; } = string.Empty;

        /// <summary>Gets or sets the artifact bytes.</summary>
        public byte[] Bytes { get; set; } = Array.Empty<byte>();
    }

    /// <summary>Input passed to an importer.</summary>
    public sealed class AssetImportContext
    {
        /// <summary>Gets or sets the resolved project root.</summary>
        public string ProjectRoot { get; set; } = string.Empty;

        /// <summary>Gets or sets the stable source asset GUID.</summary>
        public string AssetId { get; set; } = string.Empty;

        /// <summary>Gets or sets the project-relative source path.</summary>
        public string SourceRelativePath { get; set; } = string.Empty;

        /// <summary>Gets or sets the normalized importer settings.</summary>
        public AssetImportSettings Settings { get; set; } = new AssetImportSettings();

        /// <summary>Gets or sets the target profile.</summary>
        public string Target { get; set; } = "default";

        /// <summary>Gets or sets the source file bytes.</summary>
        public byte[] SourceBytes { get; set; } = Array.Empty<byte>();

        /// <summary>Gets the computed dependency hashes keyed by project-relative path.</summary>
        public Dictionary<string, string> DependencyHashes { get; } = new Dictionary<string, string>(StringComparer.Ordinal);
    }

    /// <summary>Result returned by an importer.</summary>
    public sealed class AssetImportResult
    {
        /// <summary>Gets or sets whether the import produced valid outputs.</summary>
        public bool Success { get; set; }

        /// <summary>Gets or sets the failure reason when import fails.</summary>
        public string Error { get; set; } = string.Empty;

        /// <summary>Gets the derived artifacts to commit.</summary>
        public List<AssetDerivedArtifact> Artifacts { get; } = new List<AssetDerivedArtifact>();

        /// <summary>Gets the sub-assets discovered in the source.</summary>
        public List<AssetSubAsset> SubAssets { get; } = new List<AssetSubAsset>();

        /// <summary>Gets optional diagnostics reported by the importer.</summary>
        public List<AssetDiagnostic> Diagnostics { get; } = new List<AssetDiagnostic>();

        /// <summary>Creates a successful result.</summary>
        public static AssetImportResult Ok() => new AssetImportResult {Success = true};

        /// <summary>Creates a failed result.</summary>
        public static AssetImportResult Fail(string error) => new AssetImportResult {Success = false, Error = error ?? "Import failed."};
    }

    /// <summary>Explicit C# asset importer contract registered by tools/hosts.</summary>
    public interface IAssetImporter
    {
        /// <summary>Gets the stable importer identifier.</summary>
        string Id { get; }

        /// <summary>Gets the importer version; changing it invalidates import keys.</summary>
        int Version { get; }

        /// <summary>Gets the declared settings schema.</summary>
        IReadOnlyList<AssetImportSettingDefinition> SettingsSchema { get; }

        /// <summary>Returns whether the importer accepts the supplied source.</summary>
        bool CanImport(string relativePath, byte[] sourceBytes, out string error);

        /// <summary>Lists dependencies and optional diagnostics before importing.</summary>
        AssetImportInspection Inspect(AssetImportContext context);

        /// <summary>Produces artifacts and sub-assets from the source.</summary>
        AssetImportResult Import(AssetImportContext context);
    }

    /// <summary>Built-in texture importer for PNG, BMP and JPEG sources.</summary>
    public sealed class TextureAssetImporter : IAssetImporter
    {
        /// <summary>Gets the importer identifier.</summary>
        public string Id => "alis.importer.texture";

        /// <summary>Gets or sets the importer version.</summary>
        public int Version { get; set; } = 1;

        /// <summary>Gets the declared settings schema.</summary>
        public IReadOnlyList<AssetImportSettingDefinition> SettingsSchema { get; } = new[]
        {
            new AssetImportSettingDefinition {Name = "framewidth", Kind = AssetImportSettingKind.Int, DefaultValue = "0"},
            new AssetImportSettingDefinition {Name = "frameheight", Kind = AssetImportSettingKind.Int, DefaultValue = "0"}
        };

        /// <inheritdoc />
        public bool CanImport(string relativePath, byte[] sourceBytes, out string error)
        {
            error = string.Empty;
            string extension = (Path.GetExtension(relativePath) ?? string.Empty).ToLowerInvariant();
            if (extension != ".png" && extension != ".bmp" && extension != ".jpg" && extension != ".jpeg")
            {
                error = "Texture importer only accepts PNG, BMP and JPEG files.";
                return false;
            }

            if (sourceBytes == null || sourceBytes.Length < 4)
            {
                error = "Texture source is empty or truncated.";
                return false;
            }

            return IsPng(sourceBytes) || IsJpeg(sourceBytes) || IsBmp(sourceBytes);
        }

        /// <inheritdoc />
        public AssetImportInspection Inspect(AssetImportContext context)
        {
            AssetImportInspection inspection = new AssetImportInspection();
            try
            {
                Image image = TextureImageLoader.LoadBytes(context.SourceBytes);
                if (image.Width <= 0 || image.Height <= 0)
                {
                    inspection.Success = false;
                    inspection.Error = "Texture dimensions are invalid.";
                    return inspection;
                }

                int frameWidth = context.Settings.GetInt("framewidth", 0);
                int frameHeight = context.Settings.GetInt("frameheight", 0);
                if ((frameWidth > 0) ^ (frameHeight > 0))
                {
                    inspection.Success = false;
                    inspection.Error = "Both framewidth and frameheight are required for sprite slicing.";
                    return inspection;
                }

                if (frameWidth > 0 && (frameWidth > image.Width || frameHeight > image.Height))
                {
                    inspection.Success = false;
                    inspection.Error = "Sprite frame size exceeds the texture dimensions.";
                }

                return inspection;
            }
            catch (Exception exception)
            {
                inspection.Success = false;
                inspection.Error = "Texture could not be decoded: " + exception.Message;
                return inspection;
            }
        }

        /// <inheritdoc />
        public AssetImportResult Import(AssetImportContext context)
        {
            try
            {
                Image image = TextureImageLoader.LoadBytes(context.SourceBytes);
                int frameWidth = context.Settings.GetInt("framewidth", 0);
                int frameHeight = context.Settings.GetInt("frameheight", 0);
                AssetImportResult result = AssetImportResult.Ok();
                if (frameWidth > 0 && frameHeight > 0)
                {
                    int columns = image.Width / frameWidth;
                    int rows = image.Height / frameHeight;
                    for (int row = 0; row < rows; row++)
                    {
                        for (int col = 0; col < columns; col++)
                        {
                            result.SubAssets.Add(new AssetSubAsset
                            {
                                Name = "sprite_" + row.ToString(CultureInfo.InvariantCulture) + "_" +
                                       col.ToString(CultureInfo.InvariantCulture),
                                Kind = "sprite",
                                SourceX = col * frameWidth,
                                SourceY = row * frameHeight,
                                SourceWidth = frameWidth,
                                SourceHeight = frameHeight
                            });
                        }
                    }
                }
                else
                {
                    result.SubAssets.Add(new AssetSubAsset
                    {
                        Name = "main",
                        Kind = "texture",
                        SourceX = 0,
                        SourceY = 0,
                        SourceWidth = image.Width,
                        SourceHeight = image.Height
                    });
                }

                string format = IsPng(context.SourceBytes) ? "png" : IsJpeg(context.SourceBytes) ? "jpeg" : "bmp";
                StringBuilder payload = new StringBuilder(256);
                payload.Append('{');
                bool first = true;
                AssetJsonUtil.AppendString(payload, ref first, "assetId", context.AssetId);
                AssetJsonUtil.AppendString(payload, ref first, "format", format);
                AssetJsonUtil.AppendInt(payload, ref first, "width", image.Width);
                AssetJsonUtil.AppendInt(payload, ref first, "height", image.Height);
                AssetJsonUtil.AppendRaw(payload, ref first, "settings", context.Settings.GetCanonicalJson());
                AssetJsonUtil.AppendName(payload, ref first, "subAssets");
                payload.Append('[');
                for (int i = 0; i < result.SubAssets.Count; i++)
                {
                    if (i > 0)
                    {
                        payload.Append(',');
                    }

                    AssetSubAsset sub = result.SubAssets[i];
                    payload.Append('{');
                    bool sf = true;
                    AssetJsonUtil.AppendString(payload, ref sf, "name", sub.Name);
                    AssetJsonUtil.AppendString(payload, ref sf, "kind", sub.Kind);
                    AssetJsonUtil.AppendInt(payload, ref sf, "x", sub.SourceX);
                    AssetJsonUtil.AppendInt(payload, ref sf, "y", sub.SourceY);
                    AssetJsonUtil.AppendInt(payload, ref sf, "width", sub.SourceWidth);
                    AssetJsonUtil.AppendInt(payload, ref sf, "height", sub.SourceHeight);
                    payload.Append('}');
                }

                payload.Append("]}");
                result.Artifacts.Add(new AssetDerivedArtifact
                {
                    RelativePath = "Assets/Generated/Textures/" + context.AssetId + ".json",
                    Bytes = new UTF8Encoding(false).GetBytes(payload.ToString())
                });
                return result;
            }
            catch (Exception exception)
            {
                return AssetImportResult.Fail("Texture import failed: " + exception.Message);
            }
        }

        /// <summary>
        /// Ises the png using the specified bytes
        /// </summary>
        /// <param name="bytes">The bytes</param>
        /// <returns>The bool</returns>
        private static bool IsPng(byte[] bytes) =>
            bytes.Length >= 8 && bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47;

        /// <summary>
        /// Ises the jpeg using the specified bytes
        /// </summary>
        /// <param name="bytes">The bytes</param>
        /// <returns>The bool</returns>
        private static bool IsJpeg(byte[] bytes) => bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xD8;

        /// <summary>
        /// Ises the bmp using the specified bytes
        /// </summary>
        /// <param name="bytes">The bytes</param>
        /// <returns>The bool</returns>
        private static bool IsBmp(byte[] bytes) => bytes.Length >= 2 && bytes[0] == (byte) 'B' && bytes[1] == (byte) 'M';
    }

    /// <summary>Built-in importer for UTF-8 text/data sources.</summary>
    public sealed class DataAssetImporter : IAssetImporter
    {
        /// <summary>
        /// The extensions
        /// </summary>
        private static readonly string[] Extensions = {".json", ".txt", ".csv", ".xml", ".yaml", ".yml"};

        /// <summary>Gets the importer identifier.</summary>
        public string Id => "alis.importer.data";

        /// <summary>Gets or sets the importer version.</summary>
        public int Version { get; set; } = 1;

        /// <summary>Gets the declared settings schema (empty).</summary>
        public IReadOnlyList<AssetImportSettingDefinition> SettingsSchema { get; } = Array.Empty<AssetImportSettingDefinition>();

        /// <inheritdoc />
        public bool CanImport(string relativePath, byte[] sourceBytes, out string error)
        {
            string extension = (Path.GetExtension(relativePath) ?? string.Empty).ToLowerInvariant();
            if (Array.IndexOf(Extensions, extension) < 0)
            {
                error = "Data importer does not support extension " + extension;
                return false;
            }

            error = string.Empty;
            return true;
        }

        /// <inheritdoc />
        public AssetImportInspection Inspect(AssetImportContext context)
        {
            AssetImportInspection inspection = new AssetImportInspection();
            try
            {
                new UTF8Encoding(false, true).GetString(context.SourceBytes ?? Array.Empty<byte>());
                return inspection;
            }
            catch (Exception exception)
            {
                inspection.Success = false;
                inspection.Error = "Data source is not valid UTF-8: " + exception.Message;
                return inspection;
            }
        }

        /// <inheritdoc />
        public AssetImportResult Import(AssetImportContext context)
        {
            AssetImportResult result = AssetImportResult.Ok();
            result.SubAssets.Add(new AssetSubAsset
            {
                Name = "main",
                Kind = "data",
                SourceWidth = context.SourceBytes != null ? context.SourceBytes.Length : 0,
                SourceHeight = 1
            });
            return result;
        }
    }

    /// <summary>Built-in importer for WAV and OGG audio sources.</summary>
    public sealed class AudioAssetImporter : IAssetImporter
    {
        /// <summary>Gets the importer identifier.</summary>
        public string Id => "alis.importer.audio";

        /// <summary>Gets or sets the importer version.</summary>
        public int Version { get; set; } = 1;

        /// <summary>Gets the declared settings schema (empty).</summary>
        public IReadOnlyList<AssetImportSettingDefinition> SettingsSchema { get; } = Array.Empty<AssetImportSettingDefinition>();

        /// <inheritdoc />
        public bool CanImport(string relativePath, byte[] sourceBytes, out string error)
        {
            error = string.Empty;
            string extension = (Path.GetExtension(relativePath) ?? string.Empty).ToLowerInvariant();
            if (extension != ".wav" && extension != ".ogg")
            {
                error = "Audio importer only accepts WAV and OGG files.";
                return false;
            }

            if (sourceBytes == null || sourceBytes.Length < 12)
            {
                error = "Audio source is truncated.";
                return false;
            }

            bool wav = sourceBytes[0] == 'R' && sourceBytes[1] == 'I' && sourceBytes[2] == 'F' && sourceBytes[3] == 'F' &&
                       sourceBytes[8] == 'W' && sourceBytes[9] == 'A' && sourceBytes[10] == 'V' && sourceBytes[11] == 'E';
            bool ogg = sourceBytes[0] == 'O' && sourceBytes[1] == 'g' && sourceBytes[2] == 'g' && sourceBytes[3] == 'S';
            if (!wav && !ogg)
            {
                error = "Audio source signature is not WAV or OGG.";
                return false;
            }

            return true;
        }

        /// <inheritdoc />
        public AssetImportInspection Inspect(AssetImportContext context) => new AssetImportInspection();

        /// <inheritdoc />
        public AssetImportResult Import(AssetImportContext context)
        {
            AssetImportResult result = AssetImportResult.Ok();
            result.SubAssets.Add(new AssetSubAsset
            {
                Name = "main",
                Kind = "audio",
                SourceWidth = context.SourceBytes != null ? context.SourceBytes.Length : 0,
                SourceHeight = 1
            });
            return result;
        }
    }

    /// <summary>Status of one asset import operation.</summary>
    public enum AssetImportStatus
    {
        /// <summary>
        /// The imported asset import status
        /// </summary>
        Imported,
        /// <summary>
        /// The up to date asset import status
        /// </summary>
        UpToDate,
        /// <summary>
        /// The failed asset import status
        /// </summary>
        Failed,
        /// <summary>
        /// The unsupported asset import status
        /// </summary>
        Unsupported
    }

    /// <summary>Request descriptor for one import operation.</summary>
    public sealed class AssetImportRequest
    {
        /// <summary>Gets or sets the project-relative source path.</summary>
        public string SourcePath { get; set; } = string.Empty;

        /// <summary>Gets or sets the normalized importer settings.</summary>
        public AssetImportSettings Settings { get; set; } = new AssetImportSettings();

        /// <summary>Gets or sets the target profile used in the import key.</summary>
        public string Target { get; set; } = "default";
    }

    /// <summary>Result of one import operation.</summary>
    public sealed class AssetImportRecord
    {
        /// <summary>Gets or sets the import status.</summary>
        public AssetImportStatus Status { get; set; }

        /// <summary>Gets or sets the error message when not successful.</summary>
        public string Error { get; set; } = string.Empty;

        /// <summary>Gets or sets the project-relative source path.</summary>
        public string SourcePath { get; set; } = string.Empty;

        /// <summary>Gets or sets the target profile.</summary>
        public string Target { get; set; } = "default";

        /// <summary>Gets or sets the committed or up-to-date metadata.</summary>
        public AssetMetadata Metadata { get; set; }

        /// <summary>Gets or sets whether the importer actually ran and changed the cache.</summary>
        public bool Reimported { get; set; }

        /// <summary>Gets the diagnostics produced while importing.</summary>
        public List<AssetDiagnostic> Diagnostics { get; } = new List<AssetDiagnostic>();

        /// <summary>Gets whether the operation succeeded (imported or up to date).</summary>
        public bool Success => Status == AssetImportStatus.Imported || Status == AssetImportStatus.UpToDate;
    }

    /// <summary>Progress callback payload for batch imports.</summary>
    public sealed class AssetImportProgress
    {
        /// <summary>Gets or sets the zero-based request index.</summary>
        public int Index { get; set; }

        /// <summary>Gets or sets the total request count.</summary>
        public int Total { get; set; }

        /// <summary>Gets or sets the project-relative source path.</summary>
        public string SourcePath { get; set; } = string.Empty;

        /// <summary>Gets or sets the status of the processed item.</summary>
        public AssetImportStatus Status { get; set; }
    }

    /// <summary>Result of a batch import; corrupt items do not abort valid ones.</summary>
    public sealed class AssetBatchResult
    {
        /// <summary>Gets the per-request records in input order.</summary>
        public List<AssetImportRecord> Records { get; } = new List<AssetImportRecord>();

        /// <summary>Gets whether processing stopped early because of cancellation.</summary>
        public bool Cancelled { get; set; }

        /// <summary>Gets the number of newly imported items.</summary>
        public int ImportedCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < Records.Count; i++)
                {
                    if (Records[i].Status == AssetImportStatus.Imported)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        /// <summary>Gets the number of up-to-date cache hits.</summary>
        public int UpToDateCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < Records.Count; i++)
                {
                    if (Records[i].Status == AssetImportStatus.UpToDate)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        /// <summary>Gets the number of failed or unsupported items.</summary>
        public int FailedCount => Records.Count - ImportedCount - UpToDateCount;
    }

    /// <summary>
    ///     Deterministic C# asset import pipeline with stable GUID metadata sidecars, declarative
    ///     settings, import keys, dependency hashes, reimport cache, transactional derived commits,
    ///     sidecar-preserving moves and catalog diagnostics.
    /// </summary>
    public sealed class AssetImportPipeline
    {
        /// <summary>
        /// The max artifacts per import
        /// </summary>
        private const int MaxArtifactsPerImport = 128;
        /// <summary>
        /// The asset importer
        /// </summary>
        private readonly List<IAssetImporter> _importers = new List<IAssetImporter>();
        /// <summary>
        /// The asset id factory
        /// </summary>
        private readonly Func<string> _assetIdFactory;

        /// <summary>Initializes a pipeline for a project root.</summary>
        public AssetImportPipeline(string projectRoot, Func<string> assetIdFactory = null, long maxSourceBytes = 64L * 1024 * 1024)
        {
            ProjectRoot = Path.GetFullPath(string.IsNullOrWhiteSpace(projectRoot)
                ? Path.Combine(Path.GetTempPath(), "AlisEngine", "Project")
                : projectRoot);
            _assetIdFactory = assetIdFactory;
            MaxSourceBytes = maxSourceBytes > 0 ? maxSourceBytes : 64L * 1024 * 1024;
            RegisterImporter(new TextureAssetImporter(), out _);
            RegisterImporter(new DataAssetImporter(), out _);
            RegisterImporter(new AudioAssetImporter(), out _);
        }

        /// <summary>Gets the resolved project root.</summary>
        public string ProjectRoot { get; }

        /// <summary>Gets the maximum accepted source file size in bytes.</summary>
        public long MaxSourceBytes { get; }

        /// <summary>Gets the registered importers in deterministic registration order.</summary>
        public IReadOnlyList<IAssetImporter> Importers => _importers;

        /// <summary>Registers an explicit C# importer; duplicate identifiers are rejected.</summary>
        public bool RegisterImporter(IAssetImporter importer, out string error)
        {
            error = string.Empty;
            if (importer == null)
            {
                error = "Importer is null.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(importer.Id))
            {
                error = "Importer id is required.";
                return false;
            }

            if (importer.Version <= 0)
            {
                error = "Importer version must be positive.";
                return false;
            }

            for (int i = 0; i < _importers.Count; i++)
            {
                if (string.Equals(_importers[i].Id, importer.Id, StringComparison.Ordinal))
                {
                    error = "An importer with id '" + importer.Id + "' is already registered.";
                    return false;
                }
            }

            _importers.Add(importer);
            return true;
        }

        /// <summary>Finds an importer by identifier.</summary>
        public bool TryGetImporter(string id, out IAssetImporter importer)
        {
            importer = null;
            for (int i = 0; i < _importers.Count; i++)
            {
                if (string.Equals(_importers[i].Id, id, StringComparison.Ordinal))
                {
                    importer = _importers[i];
                    return true;
                }
            }

            return false;
        }

        /// <summary>Imports or validates one project-relative source asset.</summary>
        public AssetImportRecord ImportFile(string relativePath, AssetImportSettings settings = null,
            string target = "default")
        {
            return ImportFile(new AssetImportRequest
            {
                SourcePath = relativePath,
                Settings = settings ?? new AssetImportSettings(),
                Target = target
            });
        }

        /// <summary>Imports or validates one request with cache, dependency and transactional semantics.</summary>
        public AssetImportRecord ImportFile(AssetImportRequest request)
        {
            AssetImportRecord record = new AssetImportRecord
            {
                SourcePath = request != null ? request.SourcePath ?? string.Empty : string.Empty,
                Target = request != null && !string.IsNullOrWhiteSpace(request.Target) ? request.Target.Trim().ToLowerInvariant() : "default"
            };
            if (Engine2DPlatform.IsBrowser())
            {
                return Fail(record, "Asset import pipeline requires a desktop project folder.");
            }

            if (request == null)
            {
                return Fail(record, "Import request is null.");
            }

            string relative = AssetMetadataStore.NormalizeRelativePath(request.SourcePath);
            if (relative == null)
            {
                return Fail(record, "Source path must be project-relative and must not contain '..'.");
            }

            record.SourcePath = relative;
            string fullPath = ResolveFullPath(relative, out string pathError);
            if (fullPath == null)
            {
                return Fail(record, pathError);
            }

            if (!File.Exists(fullPath))
            {
                return Fail(record, "Source file not found: " + relative);
            }

            byte[] sourceBytes;
            try
            {
                FileInfo info = new FileInfo(fullPath);
                if (info.Length > MaxSourceBytes)
                {
                    return Fail(record, "Source file exceeds the maximum import size (" + MaxSourceBytes + " bytes).");
                }

                sourceBytes = File.ReadAllBytes(fullPath);
            }
            catch (Exception exception)
            {
                return Fail(record, "Could not read source file: " + exception.Message);
            }

            string sourceHash = ComputeHash(sourceBytes);
            AssetImportSettings normalizedSettings = (request.Settings ?? new AssetImportSettings()).Clone();
            string settingsJson = normalizedSettings.GetCanonicalJson();
            AssetMetadata existing = null;
            string metaPath = AssetMetadataStore.GetMetaPath(ProjectRoot, relative);
            if (File.Exists(metaPath))
            {
                if (!AssetMetadataStore.TryLoadFromMetaPath(metaPath, out existing, out string loadError))
                {
                    return Fail(record, loadError);
                }
            }

            IAssetImporter importer = null;
            string importerErrors = string.Empty;
            for (int i = 0; i < _importers.Count; i++)
            {
                if (_importers[i].CanImport(relative, sourceBytes, out string canError))
                {
                    importer = _importers[i];
                    break;
                }

                if (!string.IsNullOrEmpty(canError))
                {
                    importerErrors += (importerErrors.Length > 0 ? "; " : string.Empty) + _importers[i].Id + ": " + canError;
                }
            }

            if (importer == null)
            {
                record.Status = AssetImportStatus.Unsupported;
                record.Error = string.IsNullOrEmpty(importerErrors)
                    ? "No importer is registered for: " + relative
                    : "No importer accepted the source (" + importerErrors + ").";
                return record;
            }

            if (existing != null && string.Equals(existing.ImporterId, importer.Id, StringComparison.Ordinal) &&
                existing.ImporterVersion == importer.Version && existing.Target == record.Target &&
                string.Equals(existing.SourceHash, sourceHash, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(existing.SettingsJson, settingsJson, StringComparison.Ordinal) &&
                ArtifactsAreValid(existing, out _))
            {
                Dictionary<string, string> cachedDependencyHashes = HashDependencies(existing.Dependencies, record.Diagnostics);
                string cachedKey = ComputeImportKey(sourceHash, settingsJson, importer.Id, importer.Version,
                    record.Target, cachedDependencyHashes);
                if (string.Equals(cachedKey, existing.ImportKey, StringComparison.OrdinalIgnoreCase))
                {
                    record.Status = AssetImportStatus.UpToDate;
                    record.Metadata = existing.Clone();
                    record.Reimported = false;
                    return record;
                }
            }

            string assetId = existing != null && Guid.TryParse(existing.AssetId, out _)
                ? existing.AssetId
                : CreateUniqueAssetId();
            AssetImportContext context = new AssetImportContext
            {
                ProjectRoot = ProjectRoot,
                AssetId = assetId,
                SourceRelativePath = relative,
                Settings = normalizedSettings,
                Target = record.Target,
                SourceBytes = sourceBytes
            };

            AssetImportInspection inspection = importer.Inspect(context);
            if (inspection == null)
            {
                return Fail(record, "Importer returned no inspection result.");
            }

            record.Diagnostics.AddRange(inspection.Diagnostics);
            if (!inspection.Success)
            {
                return Fail(record, string.IsNullOrWhiteSpace(inspection.Error) ? "Importer inspection failed." : inspection.Error);
            }

            List<string> dependencies = NormalizeDependencies(inspection.Dependencies, record, relative);
            if (dependencies == null)
            {
                return Fail(record, "Importer returned an invalid dependency path.");
            }

            Dictionary<string, string> dependencyHashes = HashDependencies(dependencies, record.Diagnostics);
            foreach (KeyValuePair<string, string> pair in dependencyHashes)
            {
                context.DependencyHashes[pair.Key] = pair.Value;
            }

            string importKey = ComputeImportKey(sourceHash, settingsJson, importer.Id, importer.Version,
                record.Target, dependencyHashes);
            if (existing != null &&
                string.Equals(existing.ImportKey, importKey, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(existing.SourceHash, sourceHash, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(existing.ImporterId, importer.Id, StringComparison.Ordinal) &&
                existing.ImporterVersion == importer.Version &&
                existing.Target == record.Target &&
                string.Equals(existing.SettingsJson, settingsJson, StringComparison.Ordinal) &&
                ArtifactsAreValid(existing, out _))
            {
                record.Status = AssetImportStatus.UpToDate;
                record.Metadata = existing.Clone();
                record.Reimported = false;
                return record;
            }

            AssetImportResult importResult = importer.Import(context);
            if (importResult == null)
            {
                return Fail(record, "Importer returned no result.");
            }

            record.Diagnostics.AddRange(importResult.Diagnostics);
            if (!importResult.Success)
            {
                return Fail(record, string.IsNullOrWhiteSpace(importResult.Error) ? "Asset import failed." : importResult.Error);
            }

            List<AssetArtifactRecord> artifactRecords = ValidateArtifacts(importResult.Artifacts, relative, out string artifactError);
            if (artifactRecords == null)
            {
                return Fail(record, artifactError);
            }

            List<AssetSubAsset> subAssets = ResolveSubAssets(importResult.SubAssets, existing, assetId, out string subError);
            if (subAssets == null)
            {
                return Fail(record, subError);
            }

            AssetMetadata metadata = existing != null ? existing.Clone() : new AssetMetadata();
            metadata.SchemaVersion = AssetMetadata.CurrentSchemaVersion;
            metadata.AssetId = assetId;
            metadata.ImporterId = importer.Id;
            metadata.ImporterVersion = importer.Version;
            metadata.Target = record.Target;
            metadata.SourceHash = sourceHash;
            metadata.ImportKey = importKey;
            metadata.SettingsJson = settingsJson;
            metadata.Dependencies = dependencies;
            metadata.SubAssets = subAssets;
            metadata.Artifacts = artifactRecords;
            if (!metadata.Validate(out string validationError))
            {
                return Fail(record, validationError);
            }

            if (!CommitImport(metadata, importResult.Artifacts, metaPath, out string commitError))
            {
                return Fail(record, commitError);
            }

            record.Status = AssetImportStatus.Imported;
            record.Metadata = metadata.Clone();
            record.Reimported = true;
            return record;
        }

        /// <summary>Imports a batch sequentially, isolating corrupt items and honoring cancellation.</summary>
        public AssetBatchResult ImportBatch(IReadOnlyList<AssetImportRequest> requests,
            Action<AssetImportProgress> progress = null, CancellationToken cancellationToken = default)
        {
            AssetBatchResult result = new AssetBatchResult();
            if (requests == null)
            {
                return result;
            }

            for (int i = 0; i < requests.Count; i++)
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    result.Cancelled = true;
                    break;
                }

                AssetImportRecord record = ImportFile(requests[i]);
                result.Records.Add(record);
                progress?.Invoke(new AssetImportProgress
                {
                    Index = i,
                    Total = requests.Count,
                    SourcePath = record.SourcePath,
                    Status = record.Status
                });
            }

            return result;
        }

        /// <summary>Moves or renames an asset while preserving its metadata sidecar and GUID.</summary>
        public bool MoveAsset(string sourceRelativePath, string destinationRelativePath, out string error)
        {
            error = string.Empty;
            if (Engine2DPlatform.IsBrowser())
            {
                error = "Asset move requires a desktop project folder.";
                return false;
            }

            string sourceRelative = AssetMetadataStore.NormalizeRelativePath(sourceRelativePath);
            string destinationRelative = AssetMetadataStore.NormalizeRelativePath(destinationRelativePath);
            if (sourceRelative == null || destinationRelative == null)
            {
                error = "Source and destination must be project-relative paths without '..'.";
                return false;
            }

            if (string.Equals(sourceRelative, destinationRelative, StringComparison.OrdinalIgnoreCase))
            {
                error = "Source and destination are the same path.";
                return false;
            }

            string sourceFull = ResolveFullPath(sourceRelative, out error);
            if (sourceFull == null)
            {
                return false;
            }

            string destinationFull = ResolveFullPath(destinationRelative, out error);
            if (destinationFull == null)
            {
                return false;
            }

            if (!File.Exists(sourceFull))
            {
                error = "Source file not found: " + sourceRelative;
                return false;
            }

            if (File.Exists(destinationFull))
            {
                error = "Destination already exists: " + destinationRelative;
                return false;
            }

            string sourceMeta = sourceFull + ".meta";
            string destinationMeta = destinationFull + ".meta";
            if (File.Exists(destinationMeta))
            {
                error = "Destination metadata already exists: " + destinationRelative + ".meta";
                return false;
            }

            string destinationDirectory = Path.GetDirectoryName(destinationFull);
            if (!string.IsNullOrEmpty(destinationDirectory))
            {
                Directory.CreateDirectory(destinationDirectory);
            }

            File.Move(sourceFull, destinationFull);
            if (File.Exists(sourceMeta))
            {
                try
                {
                    File.Move(sourceMeta, destinationMeta);
                }
                catch (Exception exception)
                {
                    // Roll back the source move so no state is lost.
                    try
                    {
                        if (File.Exists(destinationFull) && !File.Exists(sourceFull))
                        {
                            File.Move(destinationFull, sourceFull);
                        }
                    }
                    catch
                    {
                        // Best-effort rollback.
                    }

                    error = "Could not move metadata sidecar: " + exception.Message;
                    return false;
                }
            }

            return true;
        }

        /// <summary>Scans the project Assets folder and builds an immutable catalog with diagnostics.</summary>
        public AssetCatalog ScanCatalog()
        {
            AssetCatalog catalog = new AssetCatalog();
            if (Engine2DPlatform.IsBrowser())
            {
                catalog.Diagnostics.Add(AssetDiagnostic.Create(AssetDiagnosticSeverity.Error, "ALIS_ASSET_BROWSER_UNSUPPORTED",
                    "Asset catalog scanning requires a desktop project folder."));
                return catalog;
            }

            string assetsRoot = Path.Combine(ProjectRoot, "Assets");
            if (!Directory.Exists(assetsRoot))
            {
                return catalog;
            }

            string[] metaFiles;
            try
            {
                metaFiles = Directory.GetFiles(assetsRoot, "*.meta", SearchOption.AllDirectories);
            }
            catch (Exception exception)
            {
                catalog.Diagnostics.Add(AssetDiagnostic.Create(AssetDiagnosticSeverity.Error, "ALIS_ASSET_SCAN_FAILED",
                    "Could not scan Assets folder: " + exception.Message));
                return catalog;
            }

            Array.Sort(metaFiles, StringComparer.OrdinalIgnoreCase);
            Dictionary<string, AssetCatalogEntry> byId = new Dictionary<string, AssetCatalogEntry>(StringComparer.OrdinalIgnoreCase);
            Dictionary<string, List<AssetCatalogEntry>> byPath = new Dictionary<string, List<AssetCatalogEntry>>(StringComparer.OrdinalIgnoreCase);
            HashSet<string> metaSourcePaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < metaFiles.Length; i++)
            {
                string metaPath = metaFiles[i];
                string sourcePath = metaPath.Substring(0, metaPath.Length - ".meta".Length);
                string relative = MakeProjectRelative(sourcePath);
                if (relative == null)
                {
                    continue;
                }

                metaSourcePaths.Add(relative);
                if (!AssetMetadataStore.TryLoadFromMetaPath(metaPath, out AssetMetadata metadata, out string loadError))
                {
                    catalog.Diagnostics.Add(AssetDiagnostic.Create(AssetDiagnosticSeverity.Error, "ALIS_ASSET_META_CORRUPT",
                        loadError, relative));
                    continue;
                }

                bool hasSource = File.Exists(sourcePath);
                if (!hasSource)
                {
                    catalog.Diagnostics.Add(AssetDiagnostic.Create(AssetDiagnosticSeverity.Warning, "ALIS_ASSET_ORPHAN_META",
                        "Metadata sidecar has no matching source file.", relative, metadata.AssetId));
                }

                AssetCatalogEntry entry = new AssetCatalogEntry
                {
                    SourcePath = relative,
                    FullPath = sourcePath,
                    Metadata = metadata,
                    HasSource = hasSource
                };
                catalog.Entries.Add(entry);
                if (byId.TryGetValue(metadata.AssetId, out AssetCatalogEntry duplicate))
                {
                    catalog.Diagnostics.Add(AssetDiagnostic.Create(AssetDiagnosticSeverity.Error, "ALIS_ASSET_DUPLICATE_GUID",
                        "Duplicate asset GUID shared with " + duplicate.SourcePath + ".", relative, metadata.AssetId));
                    catalog.DuplicateAssetIds.Add(metadata.AssetId);
                }
                else
                {
                    byId[metadata.AssetId] = entry;
                }

                if (!byPath.TryGetValue(relative, out List<AssetCatalogEntry> pathList))
                {
                    pathList = new List<AssetCatalogEntry>();
                    byPath[relative] = pathList;
                }

                pathList.Add(entry);
            }

            string[] files;
            try
            {
                files = Directory.GetFiles(assetsRoot, "*", SearchOption.AllDirectories);
            }
            catch
            {
                files = Array.Empty<string>();
            }

            Array.Sort(files, StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < files.Length; i++)
            {
                string relative = MakeProjectRelative(files[i]);
                if (relative == null || relative.EndsWith(".meta", StringComparison.OrdinalIgnoreCase) ||
                    relative.StartsWith("Assets/Generated/", StringComparison.OrdinalIgnoreCase) ||
                    relative.EndsWith(".scene.json", StringComparison.OrdinalIgnoreCase) ||
                    !metaSourcePaths.Add(relative))
                {
                    continue;
                }

                catalog.Diagnostics.Add(AssetDiagnostic.Create(AssetDiagnosticSeverity.Info, "ALIS_ASSET_UNIMPORTED",
                    "Source asset has no metadata sidecar yet.", relative));
            }

            catalog.AssetIds = byId;
            catalog.Paths = byPath;
            return catalog;
        }

        /// <summary>Computes the SHA-256 hex hash of bytes.</summary>
        public static string ComputeHash(byte[] bytes)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(bytes ?? Array.Empty<byte>());
                StringBuilder builder = new StringBuilder(hash.Length * 2);
                for (int i = 0; i < hash.Length; i++)
                {
                    builder.Append(hash[i].ToString("X2", CultureInfo.InvariantCulture));
                }

                return builder.ToString();
            }
        }

        /// <summary>
        /// Fails the record
        /// </summary>
        /// <param name="record">The record</param>
        /// <param name="message">The message</param>
        /// <returns>The record</returns>
        private static AssetImportRecord Fail(AssetImportRecord record, string message)
        {
            record.Status = AssetImportStatus.Failed;
            record.Error = message ?? "Asset import failed.";
            record.Reimported = false;
            record.Diagnostics.Add(AssetDiagnostic.Create(AssetDiagnosticSeverity.Error, "ALIS_ASSET_IMPORT_FAILED",
                record.Error, record.SourcePath));
            return record;
        }

        /// <summary>
        /// Resolves the full path using the specified relative
        /// </summary>
        /// <param name="relative">The relative</param>
        /// <param name="error">The error</param>
        /// <returns>The full</returns>
        private string ResolveFullPath(string relative, out string error)
        {
            error = string.Empty;
            string normalized = AssetMetadataStore.NormalizeRelativePath(relative);
            if (normalized == null)
            {
                error = "Path must be project-relative and must not contain '..'.";
                return null;
            }

            string full = Path.GetFullPath(Path.Combine(ProjectRoot, normalized.Replace('/', Path.DirectorySeparatorChar)));
            string prefix = ProjectRoot.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) +
                            Path.DirectorySeparatorChar;
            if (!full.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                error = "Path escapes the project root: " + relative;
                return null;
            }

            return full;
        }

        /// <summary>
        /// Makes the project relative using the specified full path
        /// </summary>
        /// <param name="fullPath">The full path</param>
        /// <returns>The string</returns>
        private string MakeProjectRelative(string fullPath)
        {
            try
            {
                string full = Path.GetFullPath(fullPath);
                string prefix = ProjectRoot.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) +
                                Path.DirectorySeparatorChar;
                if (!full.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    return null;
                }

                return full.Substring(prefix.Length).Replace('\\', '/');
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Creates the unique asset id
        /// </summary>
        /// <returns>The string</returns>
        private string CreateUniqueAssetId()
        {
            for (int attempt = 0; attempt < 8; attempt++)
            {
                string candidate = _assetIdFactory != null ? _assetIdFactory() : Guid.NewGuid().ToString("N");
                if (Guid.TryParse(candidate, out Guid parsed))
                {
                    candidate = parsed.ToString("N");
                }
                else
                {
                    candidate = Guid.NewGuid().ToString("N");
                }

                if (!AssetIdExistsInProject(candidate))
                {
                    return candidate;
                }
            }

            return Guid.NewGuid().ToString("N");
        }

        /// <summary>
        /// Assets the id exists in project using the specified asset id
        /// </summary>
        /// <param name="assetId">The asset id</param>
        /// <returns>The bool</returns>
        private bool AssetIdExistsInProject(string assetId)
        {
            string assetsRoot = Path.Combine(ProjectRoot, "Assets");
            if (!Directory.Exists(assetsRoot))
            {
                return false;
            }

            try
            {
                string[] metas = Directory.GetFiles(assetsRoot, "*.meta", SearchOption.AllDirectories);
                for (int i = 0; i < metas.Length; i++)
                {
                    if (AssetMetadataStore.TryLoadFromMetaPath(metas[i], out AssetMetadata existing, out _) &&
                        string.Equals(existing.AssetId, assetId, StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                }
            }
            catch
            {
                // Best-effort duplicate check.
            }

            return false;
        }

        /// <summary>
        /// Normalizes the dependencies using the specified dependencies
        /// </summary>
        /// <param name="dependencies">The dependencies</param>
        /// <param name="record">The record</param>
        /// <param name="sourcePath">The source path</param>
        /// <returns>The result</returns>
        private static List<string> NormalizeDependencies(List<string> dependencies, AssetImportRecord record,
            string sourcePath)
        {
            List<string> result = new List<string>();
            if (dependencies == null)
            {
                return result;
            }

            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < dependencies.Count; i++)
            {
                string normalized = AssetMetadataStore.NormalizeRelativePath(dependencies[i]);
                if (normalized == null)
                {
                    return null;
                }

                if (string.Equals(normalized, sourcePath, StringComparison.OrdinalIgnoreCase))
                {
                    record.Diagnostics.Add(AssetDiagnostic.Create(AssetDiagnosticSeverity.Error, "ALIS_ASSET_SELF_DEPENDENCY",
                        "Asset cannot depend on itself.", sourcePath));
                    return null;
                }

                if (seen.Add(normalized))
                {
                    result.Add(normalized);
                }
            }

            result.Sort(StringComparer.Ordinal);
            return result;
        }

        /// <summary>
        /// Hashes the dependencies using the specified dependencies
        /// </summary>
        /// <param name="dependencies">The dependencies</param>
        /// <param name="diagnostics">The diagnostics</param>
        /// <returns>The hashes</returns>
        private Dictionary<string, string> HashDependencies(List<string> dependencies, List<AssetDiagnostic> diagnostics)
        {
            Dictionary<string, string> hashes = new Dictionary<string, string>(StringComparer.Ordinal);
            List<string> sorted = new List<string>(dependencies ?? new List<string>());
            sorted.Sort(StringComparer.Ordinal);
            for (int i = 0; i < sorted.Count; i++)
            {
                string dependency = sorted[i];
                string full = ResolveFullPath(dependency, out string pathError);
                if (full == null)
                {
                    hashes[dependency] = "invalid";
                    diagnostics?.Add(AssetDiagnostic.Create(AssetDiagnosticSeverity.Warning, "ALIS_ASSET_DEPENDENCY_INVALID",
                        pathError, dependency));
                    continue;
                }

                if (!File.Exists(full))
                {
                    hashes[dependency] = "missing";
                    diagnostics?.Add(AssetDiagnostic.Create(AssetDiagnosticSeverity.Warning, "ALIS_ASSET_DEPENDENCY_MISSING",
                        "Dependency file is missing: " + dependency, dependency));
                    continue;
                }

                try
                {
                    hashes[dependency] = ComputeHash(File.ReadAllBytes(full));
                }
                catch (Exception exception)
                {
                    hashes[dependency] = "unreadable";
                    diagnostics?.Add(AssetDiagnostic.Create(AssetDiagnosticSeverity.Warning, "ALIS_ASSET_DEPENDENCY_UNREADABLE",
                        "Dependency file could not be read: " + exception.Message, dependency));
                }
            }

            return hashes;
        }

        /// <summary>
        /// Computes the import key using the specified source hash
        /// </summary>
        /// <param name="sourceHash">The source hash</param>
        /// <param name="settingsJson">The settings json</param>
        /// <param name="importerId">The importer id</param>
        /// <param name="importerVersion">The importer version</param>
        /// <param name="target">The target</param>
        /// <param name="dependencyHashes">The dependency hashes</param>
        /// <returns>The string</returns>
        private static string ComputeImportKey(string sourceHash, string settingsJson, string importerId,
            int importerVersion, string target, Dictionary<string, string> dependencyHashes)
        {
            StringBuilder canonical = new StringBuilder();
            canonical.Append(sourceHash).Append('|').Append(settingsJson).Append('|').Append(importerId).Append('|')
                .Append(importerVersion.ToString(CultureInfo.InvariantCulture)).Append('|').Append(target).Append('|');
            List<string> keys = new List<string>(dependencyHashes.Keys);
            keys.Sort(StringComparer.Ordinal);
            for (int i = 0; i < keys.Count; i++)
            {
                canonical.Append(keys[i]).Append('=').Append(dependencyHashes[keys[i]]).Append(';');
            }

            return ComputeHash(Encoding.UTF8.GetBytes(canonical.ToString()));
        }

        /// <summary>
        /// Artifactses the are valid using the specified metadata
        /// </summary>
        /// <param name="metadata">The metadata</param>
        /// <param name="error">The error</param>
        /// <returns>The bool</returns>
        private bool ArtifactsAreValid(AssetMetadata metadata, out string error)
        {
            error = string.Empty;
            for (int i = 0; i < metadata.Artifacts.Count; i++)
            {
                AssetArtifactRecord artifact = metadata.Artifacts[i];
                string full = ResolveFullPath(artifact.Path, out error);
                if (full == null)
                {
                    return false;
                }

                if (!File.Exists(full))
                {
                    error = "Derived artifact is missing: " + artifact.Path;
                    return false;
                }

                try
                {
                    string hash = ComputeHash(File.ReadAllBytes(full));
                    if (!string.Equals(hash, artifact.Hash, StringComparison.OrdinalIgnoreCase))
                    {
                        error = "Derived artifact changed outside the pipeline: " + artifact.Path;
                        return false;
                    }
                }
                catch (Exception exception)
                {
                    error = "Derived artifact could not be read: " + exception.Message;
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Validates the artifacts using the specified artifacts
        /// </summary>
        /// <param name="artifacts">The artifacts</param>
        /// <param name="sourceRelativePath">The source relative path</param>
        /// <param name="error">The error</param>
        /// <returns>The result</returns>
        private List<AssetArtifactRecord> ValidateArtifacts(List<AssetDerivedArtifact> artifacts,
            string sourceRelativePath, out string error)
        {
            error = string.Empty;
            List<AssetArtifactRecord> result = new List<AssetArtifactRecord>();
            if (artifacts == null)
            {
                return result;
            }

            if (artifacts.Count > MaxArtifactsPerImport)
            {
                error = "Importer produced too many artifacts (limit " + MaxArtifactsPerImport + ").";
                return null;
            }

            HashSet<string> paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < artifacts.Count; i++)
            {
                AssetDerivedArtifact artifact = artifacts[i];
                if (artifact == null || artifact.Bytes == null)
                {
                    error = "Importer returned a null artifact.";
                    return null;
                }

                string relative = AssetMetadataStore.NormalizeRelativePath(artifact.RelativePath);
                if (relative == null || !relative.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase))
                {
                    error = "Derived artifacts must stay under Assets/ with a relative path.";
                    return null;
                }

                if (relative.EndsWith(".meta", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(relative, sourceRelativePath, StringComparison.OrdinalIgnoreCase))
                {
                    error = "Derived artifact path conflicts with source or metadata: " + relative;
                    return null;
                }

                if (!paths.Add(relative))
                {
                    error = "Importer returned duplicate artifact path: " + relative;
                    return null;
                }

                result.Add(new AssetArtifactRecord
                {
                    Path = relative,
                    Hash = ComputeHash(artifact.Bytes)
                });
            }

            return result;
        }

        /// <summary>
        /// Resolves the sub assets using the specified sub assets
        /// </summary>
        /// <param name="subAssets">The sub assets</param>
        /// <param name="existing">The existing</param>
        /// <param name="assetId">The asset id</param>
        /// <param name="error">The error</param>
        /// <returns>The result</returns>
        private List<AssetSubAsset> ResolveSubAssets(List<AssetSubAsset> subAssets, AssetMetadata existing,
            string assetId, out string error)
        {
            error = string.Empty;
            List<AssetSubAsset> result = new List<AssetSubAsset>();
            if (subAssets == null || subAssets.Count == 0)
            {
                subAssets = new List<AssetSubAsset>
                {
                    new AssetSubAsset {Name = "main", Kind = "main"}
                };
            }

            Dictionary<string, string> oldIds = new Dictionary<string, string>(StringComparer.Ordinal);
            if (existing != null)
            {
                for (int i = 0; i < existing.SubAssets.Count; i++)
                {
                    oldIds[existing.SubAssets[i].Name] = existing.SubAssets[i].Id;
                }
            }

            HashSet<string> names = new HashSet<string>(StringComparer.Ordinal);
            HashSet<string> ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < subAssets.Count; i++)
            {
                AssetSubAsset source = subAssets[i];
                if (source == null || string.IsNullOrWhiteSpace(source.Name))
                {
                    error = "Importer returned a sub-asset without a name.";
                    return null;
                }

                string name = source.Name.Trim();
                if (!names.Add(name))
                {
                    error = "Importer returned duplicate sub-asset name: " + name;
                    return null;
                }

                string id = source.Id;
                if (string.IsNullOrWhiteSpace(id))
                {
                    if (!oldIds.TryGetValue(name, out id))
                    {
                        id = ComputeDeterministicGuid(assetId + "|" + name);
                    }
                }
                else if (!Guid.TryParse(id, out _))
                {
                    error = "Importer returned an invalid sub-asset GUID: " + id;
                    return null;
                }

                if (!ids.Add(id))
                {
                    error = "Importer returned duplicate sub-asset id: " + id;
                    return null;
                }

                result.Add(new AssetSubAsset
                {
                    Id = id,
                    Name = name,
                    Kind = string.IsNullOrWhiteSpace(source.Kind) ? "main" : source.Kind.Trim(),
                    SourceX = source.SourceX,
                    SourceY = source.SourceY,
                    SourceWidth = source.SourceWidth,
                    SourceHeight = source.SourceHeight
                });
            }

            return result;
        }

        /// <summary>
        /// Commits the import using the specified metadata
        /// </summary>
        /// <param name="metadata">The metadata</param>
        /// <param name="artifacts">The artifacts</param>
        /// <param name="metaPath">The meta path</param>
        /// <param name="error">The error</param>
        /// <returns>The bool</returns>
        private bool CommitImport(AssetMetadata metadata, List<AssetDerivedArtifact> artifacts, string metaPath,
            out string error)
        {
            error = string.Empty;
            List<string> staged = new List<string>();
            List<string> stagedFinal = new List<string>();
            List<string> backups = new List<string>();
            List<string> committedFinal = new List<string>();
            string stagedMeta = null;
            try
            {
                for (int i = 0; i < artifacts.Count; i++)
                {
                    string relative = AssetMetadataStore.NormalizeRelativePath(artifacts[i].RelativePath);
                    string full = ResolveFullPath(relative, out error);
                    if (full == null)
                    {
                        return false;
                    }

                    string directory = Path.GetDirectoryName(full);
                    if (!string.IsNullOrEmpty(directory))
                    {
                        Directory.CreateDirectory(directory);
                    }

                    string temp = full + ".tmp." + Guid.NewGuid().ToString("N");
                    File.WriteAllBytes(temp, artifacts[i].Bytes);
                    staged.Add(temp);
                    stagedFinal.Add(full);
                }

                string metaDirectory = Path.GetDirectoryName(metaPath);
                if (!string.IsNullOrEmpty(metaDirectory))
                {
                    Directory.CreateDirectory(metaDirectory);
                }

                stagedMeta = metaPath + ".tmp." + Guid.NewGuid().ToString("N");
                File.WriteAllText(stagedMeta, AssetMetadataCodec.Serialize(metadata), new UTF8Encoding(false));

                for (int i = 0; i < stagedFinal.Count; i++)
                {
                    string final = stagedFinal[i];
                    if (File.Exists(final))
                    {
                        string backup = final + ".bak." + Guid.NewGuid().ToString("N");
                        File.Move(final, backup);
                        backups.Add(backup);
                    }
                    else
                    {
                        backups.Add(string.Empty);
                    }

                    File.Move(staged[i], final);
                    staged[i] = string.Empty;
                    committedFinal.Add(final);
                }

                if (File.Exists(metaPath))
                {
                    File.Replace(stagedMeta, metaPath, null);
                }
                else
                {
                    File.Move(stagedMeta, metaPath);
                }

                stagedMeta = null;
                for (int i = 0; i < backups.Count; i++)
                {
                    if (!string.IsNullOrEmpty(backups[i]))
                    {
                        AssetMetadataStore.TryDelete(backups[i]);
                    }
                }

                return true;
            }
            catch (Exception exception)
            {
                error = "Could not commit imported assets: " + exception.Message;
                for (int i = 0; i < committedFinal.Count; i++)
                {
                    AssetMetadataStore.TryDelete(committedFinal[i]);
                }

                for (int i = 0; i < stagedFinal.Count && i < backups.Count; i++)
                {
                    if (!string.IsNullOrEmpty(backups[i]) && File.Exists(backups[i]))
                    {
                        try
                        {
                            File.Move(backups[i], stagedFinal[i]);
                        }
                        catch
                        {
                            // Best-effort restore.
                        }
                    }
                }

                for (int i = 0; i < staged.Count; i++)
                {
                    if (!string.IsNullOrEmpty(staged[i]))
                    {
                        AssetMetadataStore.TryDelete(staged[i]);
                    }
                }

                if (!string.IsNullOrEmpty(stagedMeta))
                {
                    AssetMetadataStore.TryDelete(stagedMeta);
                }

                return false;
            }
        }

        /// <summary>
        /// Computes the deterministic guid using the specified seed
        /// </summary>
        /// <param name="seed">The seed</param>
        /// <returns>The string</returns>
        private static string ComputeDeterministicGuid(string seed)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(seed ?? string.Empty));
                byte[] guidBytes = new byte[16];
                Array.Copy(hash, guidBytes, 16);
                return new Guid(guidBytes).ToString("N");
            }
        }
    }

    /// <summary>One catalog entry with metadata and source availability.</summary>
    public sealed class AssetCatalogEntry
    {
        /// <summary>Gets or sets the project-relative source path.</summary>
        public string SourcePath { get; set; } = string.Empty;

        /// <summary>Gets or sets the full source path on disk.</summary>
        public string FullPath { get; set; } = string.Empty;

        /// <summary>Gets or sets the loaded metadata.</summary>
        public AssetMetadata Metadata { get; set; }

        /// <summary>Gets or sets whether the source file currently exists.</summary>
        public bool HasSource { get; set; }
    }

    /// <summary>Resolved asset reference result used to diagnose missing or ambiguous GUIDs.</summary>
    public enum AssetResolutionStatus
    {
        /// <summary>
        /// The found asset resolution status
        /// </summary>
        Found,
        /// <summary>
        /// The missing asset resolution status
        /// </summary>
        Missing,
        /// <summary>
        /// The ambiguous asset resolution status
        /// </summary>
        Ambiguous
    }

    /// <summary>One relink suggestion for a broken or duplicated asset reference.</summary>
    public sealed class AssetRelinkSuggestion
    {
        /// <summary>Gets or sets the missing/ambiguous reference.</summary>
        public string Reference { get; set; } = string.Empty;

        /// <summary>Gets or sets the candidate catalog entry.</summary>
        public AssetCatalogEntry Candidate { get; set; }

        /// <summary>Gets or sets the reason for the suggestion.</summary>
        public string Reason { get; set; } = string.Empty;
    }

    /// <summary>In-memory read-only catalog built from project metadata sidecars.</summary>
    public sealed class AssetCatalog
    {
        /// <summary>Gets the catalog entries in deterministic path order.</summary>
        public List<AssetCatalogEntry> Entries { get; } = new List<AssetCatalogEntry>();

        /// <summary>Gets the catalog diagnostics.</summary>
        public List<AssetDiagnostic> Diagnostics { get; } = new List<AssetDiagnostic>();

        /// <summary>Gets asset identifiers that appear more than once.</summary>
        public List<string> DuplicateAssetIds { get; } = new List<string>();

        /// <summary>
        /// Gets or sets the value of the asset ids
        /// </summary>
        internal Dictionary<string, AssetCatalogEntry> AssetIds { get; set; } =
            new Dictionary<string, AssetCatalogEntry>(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Gets or sets the value of the paths
        /// </summary>
        internal Dictionary<string, List<AssetCatalogEntry>> Paths { get; set; } =
            new Dictionary<string, List<AssetCatalogEntry>>(StringComparer.OrdinalIgnoreCase);

        /// <summary>Finds an entry by project-relative source path.</summary>
        public AssetCatalogEntry FindByPath(string sourcePath)
        {
            string normalized = AssetMetadataStore.NormalizeRelativePath(sourcePath);
            if (normalized != null && Paths.TryGetValue(normalized, out List<AssetCatalogEntry> entries) &&
                entries.Count == 1)
            {
                return entries[0];
            }

            return null;
        }

        /// <summary>Finds an entry by asset GUID.</summary>
        public AssetCatalogEntry FindById(string assetId)
        {
            if (string.IsNullOrWhiteSpace(assetId) || DuplicateAssetIds.Contains(assetId))
            {
                return null;
            }

            return AssetIds.TryGetValue(assetId, out AssetCatalogEntry entry) ? entry : null;
        }

        /// <summary>Resolves a GUID and optional sub-asset id with explicit diagnostics.</summary>
        public AssetResolutionStatus Resolve(string assetId, string subAssetId, out AssetCatalogEntry entry,
            out AssetSubAsset subAsset, out string error)
        {
            entry = null;
            subAsset = null;
            error = string.Empty;
            if (string.IsNullOrWhiteSpace(assetId))
            {
                error = "Asset id is required.";
                return AssetResolutionStatus.Missing;
            }

            if (DuplicateAssetIds.Contains(assetId))
            {
                error = "Asset id is ambiguous because multiple .meta files share it: " + assetId;
                return AssetResolutionStatus.Ambiguous;
            }

            if (!AssetIds.TryGetValue(assetId, out entry))
            {
                error = "Asset id was not found: " + assetId;
                return AssetResolutionStatus.Missing;
            }

            if (!entry.HasSource)
            {
                error = "Asset source file is missing: " + entry.SourcePath;
                return AssetResolutionStatus.Missing;
            }

            if (!string.IsNullOrWhiteSpace(subAssetId))
            {
                for (int i = 0; i < entry.Metadata.SubAssets.Count; i++)
                {
                    if (string.Equals(entry.Metadata.SubAssets[i].Id, subAssetId, StringComparison.OrdinalIgnoreCase))
                    {
                        subAsset = entry.Metadata.SubAssets[i];
                        return AssetResolutionStatus.Found;
                    }
                }

                error = "Sub-asset id was not found in " + entry.SourcePath + ": " + subAssetId;
                return AssetResolutionStatus.Missing;
            }

            return AssetResolutionStatus.Found;
        }

        /// <summary>Returns entries that declare a dependency on the supplied asset path or guid.</summary>
        public List<AssetCatalogEntry> FindDependents(string assetPathOrId)
        {
            List<AssetCatalogEntry> result = new List<AssetCatalogEntry>();
            if (string.IsNullOrWhiteSpace(assetPathOrId))
            {
                return result;
            }

            string normalizedPath = AssetMetadataStore.NormalizeRelativePath(assetPathOrId) ?? assetPathOrId.Trim();
            string id = assetPathOrId.Trim();
            for (int i = 0; i < Entries.Count; i++)
            {
                AssetCatalogEntry entry = Entries[i];
                for (int d = 0; d < entry.Metadata.Dependencies.Count; d++)
                {
                    string dependency = entry.Metadata.Dependencies[d];
                    if (string.Equals(dependency, normalizedPath, StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(dependency, id, StringComparison.OrdinalIgnoreCase))
                    {
                        result.Add(entry);
                        break;
                    }
                }
            }

            return result;
        }

        /// <summary>Returns groups of entries whose source hashes are identical.</summary>
        public List<List<AssetCatalogEntry>> FindDuplicateContent()
        {
            Dictionary<string, List<AssetCatalogEntry>> byHash =
                new Dictionary<string, List<AssetCatalogEntry>>(StringComparer.OrdinalIgnoreCase);
            List<string> order = new List<string>();
            for (int i = 0; i < Entries.Count; i++)
            {
                AssetCatalogEntry entry = Entries[i];
                string hash = entry.Metadata.SourceHash ?? string.Empty;
                if (hash.Length == 0)
                {
                    continue;
                }

                if (!byHash.TryGetValue(hash, out List<AssetCatalogEntry> group))
                {
                    group = new List<AssetCatalogEntry>();
                    byHash[hash] = group;
                    order.Add(hash);
                }

                group.Add(entry);
            }

            List<List<AssetCatalogEntry>> result = new List<List<AssetCatalogEntry>>();
            for (int i = 0; i < order.Count; i++)
            {
                if (byHash[order[i]].Count > 1)
                {
                    result.Add(byHash[order[i]]);
                }
            }

            return result;
        }

        /// <summary>Returns relink suggestions without modifying project references.</summary>
        public List<AssetRelinkSuggestion> SuggestRelinks(string missingPathOrId)
        {
            List<AssetRelinkSuggestion> suggestions = new List<AssetRelinkSuggestion>();
            if (string.IsNullOrWhiteSpace(missingPathOrId))
            {
                return suggestions;
            }

            string reference = missingPathOrId.Trim();
            string fileName = Path.GetFileName(reference.Replace('\\', '/'));
            for (int i = 0; i < Entries.Count; i++)
            {
                AssetCatalogEntry entry = Entries[i];
                if (!entry.HasSource)
                {
                    continue;
                }

                string entryFileName = Path.GetFileName(entry.SourcePath.Replace('\\', '/'));
                if (string.Equals(entry.SourcePath, reference, StringComparison.OrdinalIgnoreCase))
                {
                    suggestions.Add(new AssetRelinkSuggestion
                    {
                        Reference = reference,
                        Candidate = entry,
                        Reason = "Path matches an existing catalog entry."
                    });
                }
                else if (fileName.Length > 0 && string.Equals(entryFileName, fileName, StringComparison.OrdinalIgnoreCase))
                {
                    suggestions.Add(new AssetRelinkSuggestion
                    {
                        Reference = reference,
                        Candidate = entry,
                        Reason = "Filename matches an existing catalog asset."
                    });
                }
                else if (string.Equals(entry.Metadata.AssetId, reference, StringComparison.OrdinalIgnoreCase))
                {
                    suggestions.Add(new AssetRelinkSuggestion
                    {
                        Reference = reference,
                        Candidate = entry,
                        Reason = "Asset GUID matches."
                    });
                }
            }

            return suggestions;
        }

        /// <summary>Returns a topological dependency order or diagnostics when cycles exist.</summary>
        public List<AssetCatalogEntry> GetDependencyOrder(out List<AssetDiagnostic> diagnostics)
        {
            diagnostics = new List<AssetDiagnostic>();
            Dictionary<string, AssetCatalogEntry> byPath =
                new Dictionary<string, AssetCatalogEntry>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < Entries.Count; i++)
            {
                byPath[Entries[i].SourcePath] = Entries[i];
            }

            Dictionary<string, int> state = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            List<AssetCatalogEntry> ordered = new List<AssetCatalogEntry>();
            List<string> stack = new List<string>();
            for (int i = 0; i < Entries.Count; i++)
            {
                VisitDependencies(Entries[i], byPath, state, ordered, stack, diagnostics);
            }

            return ordered;
        }

        /// <summary>
        /// Visits the dependencies using the specified entry
        /// </summary>
        /// <param name="entry">The entry</param>
        /// <param name="byPath">The by path</param>
        /// <param name="state">The state</param>
        /// <param name="ordered">The ordered</param>
        /// <param name="stack">The stack</param>
        /// <param name="diagnostics">The diagnostics</param>
        private static void VisitDependencies(AssetCatalogEntry entry, Dictionary<string, AssetCatalogEntry> byPath,
            Dictionary<string, int> state, List<AssetCatalogEntry> ordered, List<string> stack,
            List<AssetDiagnostic> diagnostics)
        {
            if (entry == null || entry.SourcePath.Length == 0)
            {
                return;
            }

            if (state.TryGetValue(entry.SourcePath, out int currentState))
            {
                if (currentState == 1)
                {
                    diagnostics.Add(AssetDiagnostic.Create(AssetDiagnosticSeverity.Error, "ALIS_ASSET_DEPENDENCY_CYCLE",
                        "Dependency cycle detected at " + entry.SourcePath, entry.SourcePath, entry.Metadata.AssetId));
                }

                return;
            }

            state[entry.SourcePath] = 1;
            stack.Add(entry.SourcePath);
            for (int i = 0; i < entry.Metadata.Dependencies.Count; i++)
            {
                string dependency = entry.Metadata.Dependencies[i];
                if (byPath.TryGetValue(dependency, out AssetCatalogEntry target))
                {
                    VisitDependencies(target, byPath, state, ordered, stack, diagnostics);
                }
            }

            stack.RemoveAt(stack.Count - 1);
            state[entry.SourcePath] = 2;
            ordered.Add(entry);
        }

        /// <summary>Filters entries by label, collection or pending provenance.</summary>
        public List<AssetCatalogEntry> Filter(string label = null, string collection = null,
            bool missingProvenance = false, string kind = null)
        {
            List<AssetCatalogEntry> result = new List<AssetCatalogEntry>();
            for (int i = 0; i < Entries.Count; i++)
            {
                AssetCatalogEntry entry = Entries[i];
                if (!string.IsNullOrWhiteSpace(label) &&
                    !entry.Metadata.Labels.Contains(label.Trim()))
                {
                    continue;
                }

                if (!string.IsNullOrWhiteSpace(collection) &&
                    !entry.Metadata.Collections.Contains(collection.Trim()))
                {
                    continue;
                }

                if (missingProvenance && !string.IsNullOrWhiteSpace(entry.Metadata.License) &&
                    !string.IsNullOrWhiteSpace(entry.Metadata.Author))
                {
                    continue;
                }

                if (!string.IsNullOrWhiteSpace(kind))
                {
                    bool hasKind = false;
                    for (int s = 0; s < entry.Metadata.SubAssets.Count; s++)
                    {
                        if (string.Equals(entry.Metadata.SubAssets[s].Kind, kind.Trim(),
                                StringComparison.OrdinalIgnoreCase))
                        {
                            hasKind = true;
                            break;
                        }
                    }

                    if (!hasKind)
                    {
                        continue;
                    }
                }

                result.Add(entry);
            }

            return result;
        }

        /// <summary>Exports a deterministic inventory of provenance records.</summary>
        public string ExportInventoryJson()
        {
            StringBuilder builder = new StringBuilder();
            builder.Append('{');
            bool first = true;
            AssetJsonUtil.AppendInt(builder, ref first, "SchemaVersion", 1);
            AssetJsonUtil.AppendName(builder, ref first, "Assets");
            builder.Append('[');
            for (int i = 0; i < Entries.Count; i++)
            {
                if (i > 0)
                {
                    builder.Append(',');
                }

                AssetCatalogEntry entry = Entries[i];
                builder.Append('{');
                bool ef = true;
                AssetJsonUtil.AppendString(builder, ref ef, "assetId", entry.Metadata.AssetId);
                AssetJsonUtil.AppendString(builder, ref ef, "path", entry.SourcePath);
                AssetJsonUtil.AppendString(builder, ref ef, "importer", entry.Metadata.ImporterId);
                AssetJsonUtil.AppendString(builder, ref ef, "author", entry.Metadata.Author);
                AssetJsonUtil.AppendString(builder, ref ef, "license", entry.Metadata.License);
                AssetJsonUtil.AppendString(builder, ref ef, "provenance", entry.Metadata.Provenance);
                builder.Append('}');
            }

            builder.Append("]}");
            return builder.ToString();
        }
    }
}
