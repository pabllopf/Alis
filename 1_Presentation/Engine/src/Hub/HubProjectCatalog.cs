using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Alis.App.Engine.Browser;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Engine2D;
using Alis.App.Engine.Entity;
using Alis.App.Engine.Extensions;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.App.Engine.Hub
{
    /// <summary>Sort orders offered by the Hub recent-project list.</summary>
    public enum HubProjectSortMode
    {
        /// <summary>
        /// The recent hub project sort mode
        /// </summary>
        Recent,
        /// <summary>
        /// The name hub project sort mode
        /// </summary>
        Name,
        /// <summary>
        /// The version hub project sort mode
        /// </summary>
        Version,
        /// <summary>
        /// The path hub project sort mode
        /// </summary>
        Path
    }

    /// <summary>One persisted recent project entry in the Hub.</summary>
    public sealed class HubProjectRecord
    {
        /// <summary>Gets or sets the display project name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the absolute project path.</summary>
        public string Path { get; set; } = string.Empty;

        /// <summary>Gets or sets the last editor version used for the project.</summary>
        public string EditorVersion { get; set; } = EngineCli.Version;

        /// <summary>Gets or sets the last opened UTC timestamp in ISO 8601 format.</summary>
        public string LastOpenedUtc { get; set; } = string.Empty;

        /// <summary>Gets or sets whether the project is pinned to the top of the Hub list.</summary>
        public bool Pinned { get; set; }

        /// <summary>Gets or sets the source of the entry (local, created, imported, cloned or sample).</summary>
        public string Source { get; set; } = "local";

        /// <summary>Gets the parsed last-opened timestamp, or DateTime.MinValue.</summary>
        public DateTime LastOpenedTime
        {
            get
            {
                return DateTime.TryParse(LastOpenedUtc, CultureInfo.InvariantCulture,
                    DateTimeStyles.RoundtripKind, out DateTime parsed)
                    ? parsed
                    : DateTime.MinValue;
            }
        }

        /// <summary>Converts the record into the editor's Project value.</summary>
        public Project ToProject()
        {
            string status = Pinned ? "Pinned" : "Local";
            if (!string.IsNullOrWhiteSpace(Path) && !Directory.Exists(Path) &&
                !BrowserLocalFileSystem.TryGetProjectId(Path, out _))
            {
                status = "Missing";
            }

            string modified = LastOpenedTime == DateTime.MinValue
                ? "Never"
                : LastOpenedTime.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
            return new Project(Name, Path, status, modified, EditorVersion);
        }
    }

    /// <summary>Persistent recent-project store for the Hub with atomic writes and corrupt-file recovery.</summary>
    public sealed class HubProjectCatalog
    {
        /// <summary>Current persistent catalog schema version.</summary>
        public const int SchemaVersion = 1;

        /// <summary>Maximum number of recent projects retained.</summary>
        public const int MaxRecords = 200;

        /// <summary>
        /// The browser prefix
        /// </summary>
        private const string BrowserPrefix = "hub.projects.";
        /// <summary>
        /// The storage path
        /// </summary>
        private readonly string _storagePath;
        /// <summary>
        /// The hub project record
        /// </summary>
        private readonly List<HubProjectRecord> _records = new List<HubProjectRecord>();

        /// <summary>Initializes a desktop catalog at the default local application data path.</summary>
        public HubProjectCatalog() : this(GetDefaultStoragePath())
        {
        }

        /// <summary>Initializes a desktop catalog at an explicit path, or browser storage when browser hosted.</summary>
        public HubProjectCatalog(string storagePath)
        {
            _storagePath = string.IsNullOrWhiteSpace(storagePath) ? GetDefaultStoragePath() : storagePath;
        }

        /// <summary>Gets the storage file path (desktop) or storage key prefix (browser).</summary>
        public string StoragePath => _storagePath;

        /// <summary>Gets the last load/save error, or an empty string.</summary>
        public string LastError { get; private set; } = string.Empty;

        /// <summary>Gets whether the catalog was loaded from storage or has unsaved in-memory changes.</summary>
        public bool IsLoaded { get; private set; }

        /// <summary>Returns the default Hub catalog file path for the current host.</summary>
        public static string GetDefaultStoragePath()
        {
            string baseDir = string.Empty;
            try
            {
                baseDir = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            }
            catch
            {
                // Fall back to temp directory below.
            }

            if (string.IsNullOrWhiteSpace(baseDir))
            {
                baseDir = Path.Combine(Path.GetTempPath(), "Alis");
            }

            return Path.Combine(baseDir, "Alis", "Hub", "recent-projects.json");
        }

        /// <summary>Loads the catalog, preserving and backing up corrupt files instead of throwing.</summary>
        public bool Load()
        {
            LastError = string.Empty;
            _records.Clear();
            IsLoaded = true;
            string json;
            if (Engine2DPlatform.IsBrowser())
            {
                json = Engine2DPlatform.StorageGet(BrowserPrefix + "v1");
                if (string.IsNullOrEmpty(json))
                {
                    return true;
                }
            }
            else
            {
                try
                {
                    if (!File.Exists(_storagePath))
                    {
                        return true;
                    }

                    json = File.ReadAllText(_storagePath, Encoding.UTF8);
                }
                catch (Exception exception)
                {
                    LastError = "Could not read Hub catalog: " + exception.Message;
                    return false;
                }
            }

            if (!TryParseCatalog(json, out List<HubProjectRecord> parsed, out string parseError))
            {
                LastError = parseError;
                if (!Engine2DPlatform.IsBrowser())
                {
                    BackupCorruptFile();
                }

                return false;
            }

            _records.AddRange(parsed);
            Normalize();
            return true;
        }

        /// <summary>Persists the catalog atomically.</summary>
        public bool Save(out string error)
        {
            error = string.Empty;
            Normalize();
            string json = SerializeCatalog();
            if (Engine2DPlatform.IsBrowser())
            {
                if (!Engine2DPlatform.StorageSet(BrowserPrefix + "v1", json))
                {
                    error = "Browser storage is unavailable.";
                    LastError = error;
                    return false;
                }

                return true;
            }

            string temp = null;
            try
            {
                string directory = Path.GetDirectoryName(_storagePath);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                temp = _storagePath + ".tmp." + Guid.NewGuid().ToString("N");
                File.WriteAllText(temp, json, new UTF8Encoding(false));
                string verify = File.ReadAllText(temp, Encoding.UTF8);
                if (!string.Equals(verify, json, StringComparison.Ordinal))
                {
                    error = "Hub catalog temporary write verification failed.";
                    LastError = error;
                    return false;
                }

                if (File.Exists(_storagePath))
                {
                    File.Replace(temp, _storagePath, null);
                }
                else
                {
                    File.Move(temp, _storagePath);
                }

                return true;
            }
            catch (Exception exception)
            {
                error = "Could not save Hub catalog: " + exception.Message;
                LastError = error;
                return false;
            }
            finally
            {
                if (!string.IsNullOrEmpty(temp))
                {
                    try
                    {
                        if (File.Exists(temp))
                        {
                            File.Delete(temp);
                        }
                    }
                    catch
                    {
                        // Best-effort temp cleanup.
                    }
                }
            }
        }

        /// <summary>Adds or updates a recent project and marks it as opened now.</summary>
        public HubProjectRecord AddOrUpdate(string name, string path, string editorVersion = null,
            string source = "local")
        {
            string fullPath = NormalizePath(path);
            if (fullPath.Length == 0)
            {
                return null;
            }

            string resolvedName = string.IsNullOrWhiteSpace(name) ? Path.GetFileName(fullPath.TrimEnd('/', '\\')) : name.Trim();
            if (string.IsNullOrWhiteSpace(resolvedName))
            {
                resolvedName = "Project";
            }

            HubProjectRecord record = Find(fullPath);
            bool isNew = record == null;
            if (isNew)
            {
                record = new HubProjectRecord {Path = fullPath};
                _records.Add(record);
            }

            record.Name = resolvedName;
            record.Path = fullPath;
            record.EditorVersion = string.IsNullOrWhiteSpace(editorVersion) ? EngineCli.Version : editorVersion.Trim();
            record.Source = string.IsNullOrWhiteSpace(source) ? "local" : source.Trim();
            record.LastOpenedUtc = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture);
            Normalize();
            return record;
        }

        /// <summary>Finds a record by path.</summary>
        public HubProjectRecord Find(string path)
        {
            string fullPath = NormalizePath(path);
            if (fullPath.Length == 0)
            {
                return null;
            }

            for (int i = 0; i < _records.Count; i++)
            {
                if (string.Equals(_records[i].Path, fullPath, StringComparison.OrdinalIgnoreCase))
                {
                    return _records[i];
                }
            }

            return null;
        }

        /// <summary>Removes a project from recents; returns true when an entry was removed.</summary>
        public bool Remove(string path)
        {
            string fullPath = NormalizePath(path);
            for (int i = _records.Count - 1; i >= 0; i--)
            {
                if (string.Equals(_records[i].Path, fullPath, StringComparison.OrdinalIgnoreCase))
                {
                    _records.RemoveAt(i);
                    return true;
                }
            }

            return false;
        }

        /// <summary>Removes every recent project record without touching project files.</summary>
        public void Clear()
        {
            _records.Clear();
        }

        /// <summary>Sets or toggles the pinned state of a project.</summary>
        public bool SetPinned(string path, bool pinned)
        {
            HubProjectRecord record = Find(path);
            if (record == null)
            {
                return false;
            }

            record.Pinned = pinned;
            return true;
        }

        /// <summary>Returns a snapshot of all records.</summary>
        public List<HubProjectRecord> GetRecords()
        {
            List<HubProjectRecord> result = new List<HubProjectRecord>(_records.Count);
            for (int i = 0; i < _records.Count; i++)
            {
                result.Add(new HubProjectRecord
                {
                    Name = _records[i].Name,
                    Path = _records[i].Path,
                    EditorVersion = _records[i].EditorVersion,
                    LastOpenedUtc = _records[i].LastOpenedUtc,
                    Pinned = _records[i].Pinned,
                    Source = _records[i].Source
                });
            }

            return result;
        }

        /// <summary>Searches records by name, path, version or source with deterministic sorting.</summary>
        public List<HubProjectRecord> Search(string query, HubProjectSortMode sortMode = HubProjectSortMode.Recent)
        {
            string needle = (query ?? string.Empty).Trim();
            List<HubProjectRecord> result = new List<HubProjectRecord>();
            for (int i = 0; i < _records.Count; i++)
            {
                HubProjectRecord record = _records[i];
                if (needle.Length == 0 ||
                    (record.Name ?? string.Empty).IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    (record.Path ?? string.Empty).IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    (record.EditorVersion ?? string.Empty).IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    (record.Source ?? string.Empty).IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    result.Add(record);
                }
            }

            result.Sort((a, b) => CompareRecords(a, b, sortMode));
            return result;
        }

        /// <summary>
        /// Compares the records using the specified a
        /// </summary>
        /// <param name="a">The </param>
        /// <param name="b">The </param>
        /// <param name="sortMode">The sort mode</param>
        /// <returns>The int</returns>
        private static int CompareRecords(HubProjectRecord a, HubProjectRecord b, HubProjectSortMode sortMode)
        {
            if (a.Pinned != b.Pinned)
            {
                return a.Pinned ? -1 : 1;
            }

            int primary;
            switch (sortMode)
            {
                case HubProjectSortMode.Name:
                    primary = string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
                    break;
                case HubProjectSortMode.Version:
                    primary = string.Compare(b.EditorVersion, a.EditorVersion, StringComparison.OrdinalIgnoreCase);
                    break;
                case HubProjectSortMode.Path:
                    primary = string.Compare(a.Path, b.Path, StringComparison.OrdinalIgnoreCase);
                    break;
                default:
                    primary = b.LastOpenedTime.CompareTo(a.LastOpenedTime);
                    break;
            }

            if (primary != 0)
            {
                return primary;
            }

            int name = string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
            return name != 0 ? name : string.Compare(a.Path, b.Path, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Normalizes this instance
        /// </summary>
        private void Normalize()
        {
            Dictionary<string, HubProjectRecord> unique =
                new Dictionary<string, HubProjectRecord>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < _records.Count; i++)
            {
                HubProjectRecord record = _records[i];
                if (record == null)
                {
                    continue;
                }

                record.Path = NormalizePath(record.Path);
                if (record.Path.Length == 0)
                {
                    continue;
                }

                if (string.IsNullOrWhiteSpace(record.Name))
                {
                    record.Name = Path.GetFileName(record.Path.TrimEnd('/', '\\'));
                }

                if (string.IsNullOrWhiteSpace(record.EditorVersion))
                {
                    record.EditorVersion = EngineCli.Version;
                }

                if (string.IsNullOrWhiteSpace(record.Source))
                {
                    record.Source = "local";
                }

                if (!unique.TryGetValue(record.Path, out HubProjectRecord existing))
                {
                    unique[record.Path] = record;
                }
                else
                {
                    HubProjectRecord newer = record;
                    HubProjectRecord older = existing;
                    if (record.LastOpenedTime < existing.LastOpenedTime)
                    {
                        newer = existing;
                        older = record;
                    }

                    newer.Pinned = existing.Pinned || record.Pinned;
                    if (string.IsNullOrWhiteSpace(newer.Name))
                    {
                        newer.Name = older.Name;
                    }

                    if (string.IsNullOrWhiteSpace(newer.EditorVersion))
                    {
                        newer.EditorVersion = older.EditorVersion;
                    }

                    if (string.IsNullOrWhiteSpace(newer.Source))
                    {
                        newer.Source = older.Source;
                    }

                    unique[record.Path] = newer;
                }
            }

            _records.Clear();
            foreach (HubProjectRecord record in unique.Values)
            {
                _records.Add(record);
            }

            _records.Sort((a, b) => CompareRecords(a, b, HubProjectSortMode.Recent));
            while (_records.Count > MaxRecords)
            {
                int removeIndex = _records.Count - 1;
                for (int i = _records.Count - 1; i >= 0; i--)
                {
                    if (!_records[i].Pinned)
                    {
                        removeIndex = i;
                        break;
                    }
                }

                _records.RemoveAt(removeIndex);
            }
        }

        /// <summary>
        /// Normalizes the path using the specified path
        /// </summary>
        /// <param name="path">The path</param>
        /// <returns>The string</returns>
        private static string NormalizePath(string path)
        {
            string value = (path ?? string.Empty).Trim();
            if (value.Length == 0)
            {
                return string.Empty;
            }

            try
            {
                if (!Engine2DPlatform.IsBrowser() && !BrowserLocalFileSystem.TryGetProjectId(value, out _))
                {
                    return Path.GetFullPath(value).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                }
            }
            catch
            {
                return value;
            }

            return value.TrimEnd('/');
        }

        /// <summary>
        /// Serializes the catalog
        /// </summary>
        /// <returns>The string</returns>
        private string SerializeCatalog()
        {
            StringBuilder builder = new StringBuilder(256);
            builder.Append("{\"schemaVersion\":").Append(SchemaVersion.ToString(CultureInfo.InvariantCulture))
                .Append(",\"projects\":[");
            for (int i = 0; i < _records.Count; i++)
            {
                if (i > 0)
                {
                    builder.Append(',');
                }

                HubProjectRecord record = _records[i];
                builder.Append('{');
                bool first = true;
                AppendString(builder, ref first, "name", record.Name);
                AppendString(builder, ref first, "path", record.Path);
                AppendString(builder, ref first, "editorVersion", record.EditorVersion);
                AppendString(builder, ref first, "lastOpenedUtc", record.LastOpenedUtc);
                AppendBool(builder, ref first, "pinned", record.Pinned);
                AppendString(builder, ref first, "source", record.Source);
                builder.Append('}');
            }

            builder.Append("]}");
            return builder.ToString();
        }

        /// <summary>
        /// Tries the parse catalog using the specified json
        /// </summary>
        /// <param name="json">The json</param>
        /// <param name="records">The records</param>
        /// <param name="error">The error</param>
        /// <returns>The bool</returns>
        private static bool TryParseCatalog(string json, out List<HubProjectRecord> records, out string error)
        {
            records = new List<HubProjectRecord>();
            error = string.Empty;
            try
            {
                using JsonDocument document = JsonDocument.Parse(json);
                if (document.RootElement.ValueKind != JsonValueKind.Object)
                {
                    error = "Hub catalog root must be an object.";
                    return false;
                }

                int schema = document.RootElement.TryGetProperty("schemaVersion", out JsonElement schemaElement) &&
                             schemaElement.ValueKind == JsonValueKind.Number
                    ? schemaElement.GetInt32()
                    : 0;
                if (schema <= 0 || schema > SchemaVersion)
                {
                    error = "Unsupported Hub catalog schema version: " + schema.ToString(CultureInfo.InvariantCulture);
                    return false;
                }

                if (!document.RootElement.TryGetProperty("projects", out JsonElement projectsElement) ||
                    projectsElement.ValueKind != JsonValueKind.Array)
                {
                    error = "Hub catalog is missing projects array.";
                    return false;
                }

                foreach (JsonElement item in projectsElement.EnumerateArray())
                {
                    if (item.ValueKind != JsonValueKind.Object)
                    {
                        continue;
                    }

                    HubProjectRecord record = new HubProjectRecord
                    {
                        Name = ReadString(item, "name"),
                        Path = ReadString(item, "path"),
                        EditorVersion = ReadString(item, "editorVersion"),
                        LastOpenedUtc = ReadString(item, "lastOpenedUtc"),
                        Pinned = item.TryGetProperty("pinned", out JsonElement pinned) &&
                                 pinned.ValueKind == JsonValueKind.True,
                        Source = ReadString(item, "source")
                    };
                    if (!string.IsNullOrWhiteSpace(record.Path))
                    {
                        records.Add(record);
                    }
                }

                return true;
            }
            catch (Exception exception)
            {
                error = "Failed to parse Hub catalog: " + exception.Message;
                records.Clear();
                return false;
            }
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
        /// Appends the string using the specified builder
        /// </summary>
        /// <param name="builder">The builder</param>
        /// <param name="first">The first</param>
        /// <param name="name">The name</param>
        /// <param name="value">The value</param>
        private static void AppendString(StringBuilder builder, ref bool first, string name, string value)
        {
            AppendName(builder, ref first, name);
            AppendQuoted(builder, value);
        }

        /// <summary>
        /// Appends the bool using the specified builder
        /// </summary>
        /// <param name="builder">The builder</param>
        /// <param name="first">The first</param>
        /// <param name="name">The name</param>
        /// <param name="value">The value</param>
        private static void AppendBool(StringBuilder builder, ref bool first, string name, bool value)
        {
            AppendName(builder, ref first, name);
            builder.Append(value ? "true" : "false");
        }

        /// <summary>
        /// Appends the name using the specified builder
        /// </summary>
        /// <param name="builder">The builder</param>
        /// <param name="first">The first</param>
        /// <param name="name">The name</param>
        private static void AppendName(StringBuilder builder, ref bool first, string name)
        {
            if (!first)
            {
                builder.Append(',');
            }

            first = false;
            AppendQuoted(builder, name);
            builder.Append(':');
        }

        /// <summary>
        /// Appends the quoted using the specified builder
        /// </summary>
        /// <param name="builder">The builder</param>
        /// <param name="text">The text</param>
        private static void AppendQuoted(StringBuilder builder, string text)
        {
            builder.Append('"');
            string safe = text ?? string.Empty;
            for (int i = 0; i < safe.Length; i++)
            {
                char c = safe[i];
                switch (c)
                {
                    case '"':
                        builder.Append("\\\"");
                        break;
                    case '\\':
                        builder.Append("\\\\");
                        break;
                    case '\n':
                        builder.Append("\\n");
                        break;
                    case '\r':
                        builder.Append("\\r");
                        break;
                    case '\t':
                        builder.Append("\\t");
                        break;
                    default:
                        if (c < 0x20)
                        {
                            builder.Append("\\u").Append(((int) c).ToString("x4", CultureInfo.InvariantCulture));
                        }
                        else
                        {
                            builder.Append(c);
                        }

                        break;
                }
            }

            builder.Append('"');
        }

        /// <summary>
        /// Backups the corrupt file
        /// </summary>
        private void BackupCorruptFile()
        {
            try
            {
                if (!File.Exists(_storagePath))
                {
                    return;
                }

                string backup = _storagePath + ".corrupt";
                File.Copy(_storagePath, backup, true);
            }
            catch
            {
                // Preserve best-effort backup only.
            }
        }
    }

    /// <summary>Inspection result for a project folder used by the Hub.</summary>
    public sealed class HubProjectInspection
    {
        /// <summary>Gets or sets whether the folder is a readable project.</summary>
        public bool Valid { get; set; }

        /// <summary>Gets or sets the project name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the full project path.</summary>
        public string Path { get; set; } = string.Empty;

        /// <summary>Gets or sets the manifest editor version or the running engine version.</summary>
        public string EditorVersion { get; set; } = EngineCli.Version;

        /// <summary>Gets or sets the project start scene name.</summary>
        public string StartScene { get; set; } = "Main";

        /// <summary>Gets or sets the last modification time in UTC.</summary>
        public DateTime ModifiedUtc { get; set; }

        /// <summary>Gets or sets the number of scene documents.</summary>
        public int SceneCount { get; set; }

        /// <summary>Gets or sets the number of C# scripts.</summary>
        public int ScriptCount { get; set; }

        /// <summary>Gets or sets the number of files under Assets.</summary>
        public int AssetCount { get; set; }

        /// <summary>Gets or sets whether the folder is a Git repository.</summary>
        public bool HasGit { get; set; }

        /// <summary>Gets or sets whether project.alis.json exists.</summary>
        public bool HasManifest { get; set; }

        /// <summary>Gets or sets the fatal validation error, if any.</summary>
        public string Error { get; set; } = string.Empty;

        /// <summary>Gets the non-fatal warnings.</summary>
        public List<string> Warnings { get; } = new List<string>();
    }

    /// <summary>Result of creating a project from the Hub.</summary>
    public sealed class HubProjectCreateResult
    {
        /// <summary>Gets or sets whether project creation succeeded.</summary>
        public bool Success { get; set; }

        /// <summary>Gets or sets the failure reason.</summary>
        public string Error { get; set; } = string.Empty;

        /// <summary>Gets or sets the created project path.</summary>
        public string ProjectPath { get; set; } = string.Empty;

        /// <summary>Gets or sets the created project entry.</summary>
        public Project Project { get; set; }

        /// <summary>Gets the created project inspection.</summary>
        public HubProjectInspection Inspection { get; set; }

        /// <summary>Gets non-fatal warnings.</summary>
        public List<string> Warnings { get; } = new List<string>();
    }

    /// <summary>Result of cloning a repository into a Hub project folder.</summary>
    public sealed class HubCloneResult
    {
        /// <summary>Gets or sets whether cloning succeeded.</summary>
        public bool Success { get; set; }

        /// <summary>Gets or sets the failure reason.</summary>
        public string Error { get; set; } = string.Empty;

        /// <summary>Gets or sets the destination project path.</summary>
        public string ProjectPath { get; set; } = string.Empty;

        /// <summary>Gets or sets the cloned project inspection.</summary>
        public HubProjectInspection Inspection { get; set; }
    }

    /// <summary>Pure project lifecycle service used by the Hub: inspect, create, import and clone.</summary>
    public sealed class HubProjectService
    {
        /// <summary>Project manifest file name.</summary>
        public const string ManifestFileName = "project.alis.json";

        /// <summary>Inspects a folder without throwing.</summary>
        public bool Inspect(string path, out HubProjectInspection inspection)
        {
            inspection = new HubProjectInspection();
            if (string.IsNullOrWhiteSpace(path))
            {
                inspection.Error = "Project path is empty.";
                return false;
            }

            string fullPath;
            try
            {
                fullPath = Path.GetFullPath(path.Trim()).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            }
            catch (Exception exception)
            {
                inspection.Error = "Invalid project path: " + exception.Message;
                return false;
            }

            inspection.Path = fullPath;
            inspection.Name = Path.GetFileName(fullPath);
            if (!Directory.Exists(fullPath))
            {
                inspection.Error = "Project folder does not exist: " + fullPath;
                return false;
            }

            inspection.Valid = true;
            inspection.ModifiedUtc = Directory.GetLastWriteTimeUtc(fullPath);
            inspection.HasGit = Directory.Exists(Path.Combine(fullPath, ".git")) ||
                                File.Exists(Path.Combine(fullPath, ".git"));
            string manifestPath = Path.Combine(fullPath, ManifestFileName);
            inspection.HasManifest = File.Exists(manifestPath);
            if (inspection.HasManifest)
            {
                TryReadManifest(manifestPath, inspection);
            }
            else
            {
                inspection.Warnings.Add("Project has no project.alis.json manifest; using folder defaults.");
            }

            CountProjectFiles(fullPath, inspection);
            return true;
        }

        /// <summary>Creates a new project scaffold with manifest, folders, starter script and a valid scene.</summary>
        public HubProjectCreateResult Create(string parentDirectory, string projectName, string editorVersion = null,
            string prompt = null)
        {
            HubProjectCreateResult result = new HubProjectCreateResult();
            if (string.IsNullOrWhiteSpace(parentDirectory))
            {
                result.Error = "Choose a parent folder for the project.";
                return result;
            }

            string cleanName = (projectName ?? string.Empty).Trim();
            if (!IsValidProjectName(cleanName, out string nameError))
            {
                result.Error = nameError;
                return result;
            }

            string parentFull;
            string projectRoot;
            try
            {
                parentFull = Path.GetFullPath(parentDirectory.Trim());
                projectRoot = Path.Combine(parentFull, cleanName);
            }
            catch (Exception exception)
            {
                result.Error = "Invalid parent folder: " + exception.Message;
                return result;
            }

            if (Directory.Exists(projectRoot) || File.Exists(projectRoot))
            {
                result.Error = "A file or folder already exists at " + projectRoot;
                return result;
            }

            string version = string.IsNullOrWhiteSpace(editorVersion) ? EngineCli.Version : editorVersion.Trim();
            bool createdRoot = false;
            try
            {
                Directory.CreateDirectory(projectRoot);
                createdRoot = true;
                Directory.CreateDirectory(Path.Combine(projectRoot, "Assets", "Scenes"));
                Directory.CreateDirectory(Path.Combine(projectRoot, "Assets", "Scripts"));
                Directory.CreateDirectory(Path.Combine(projectRoot, "Assets", "Sprites"));
                Directory.CreateDirectory(Path.Combine(projectRoot, "Assets", "Audio"));
                Directory.CreateDirectory(Path.Combine(projectRoot, "Assets", "Config"));
                Directory.CreateDirectory(Path.Combine(projectRoot, "Settings"));

                File.WriteAllText(Path.Combine(projectRoot, ManifestFileName),
                    BuildManifest(cleanName, version), new UTF8Encoding(false));
                SceneDocument scene = BuildStarterScene(cleanName);
                string sceneJson = SceneDocumentCodec.Serialize(scene);
                if (!SceneStorage.Save(projectRoot, "Main", sceneJson, out string sceneLocation))
                {
                    throw new IOException("Could not save starter scene: " + sceneLocation);
                }

                string scriptPath = "Assets/Scripts/PlayerController.cs";
                if (!ScriptStorage.SaveScript(projectRoot, scriptPath,
                        ScriptStorage.CreateDefaultScriptContent("PlayerController"), out string scriptError))
                {
                    throw new IOException("Could not save starter script: " + scriptError);
                }

                ProjectExtensionSettings extensionSettings = ProjectExtensionSettings.CreateDefault();
                bool promptScaffoldRequested = !string.IsNullOrWhiteSpace(prompt);
                if (promptScaffoldRequested)
                {
                    extensionSettings.SetEnabled("ai.agent", true);
                }

                ProjectExtensionStore.Save(projectRoot, extensionSettings, out _);
                File.WriteAllText(Path.Combine(projectRoot, ".gitignore"),
                    "Builds/\n.alis/\nbin/\nobj/\n.DS_Store\n", new UTF8Encoding(false));

#if ALIS_EXTENSION_AI_AGENT
                if (extensionSettings.IsEnabled("ai.agent"))
                {
                    Alis.App.Engine.Agent.AgentProjectSettingsStore.Save(projectRoot,
                        new Alis.Extension.Ai.Agent.AgentSettings(), out _);
                    if (promptScaffoldRequested)
                    {
                        Alis.App.Engine.Agent.GameScaffoldResult scaffold =
                            Alis.App.Engine.Agent.GamePromptScaffolder.Create(projectRoot, prompt, "Main");
                        if (scaffold.Success)
                        {
                            result.Warnings.Add("Generated playable scene and starter script from prompt (" + scaffold.Genre + ").");
                        }
                        else
                        {
                            result.Warnings.Add("Prompt scaffold skipped: " + scaffold.Error);
                        }
                    }
                }
#else
                if (promptScaffoldRequested)
                {
                    result.Warnings.Add("Prompt scaffold skipped: the AI Agents & MCP extension is not compiled into this engine build.");
                }
#endif
                Inspect(projectRoot, out HubProjectInspection inspection);
                result.Success = true;
                result.ProjectPath = projectRoot;
                result.Inspection = inspection;
                result.Project = new Project(cleanName, projectRoot, "Created", "now", version);
                return result;
            }
            catch (Exception exception)
            {
                result.Error = "Could not create project: " + exception.Message;
                if (createdRoot)
                {
                    try
                    {
                        Directory.Delete(projectRoot, true);
                    }
                    catch
                    {
                        // Keep the partial folder if cleanup is impossible.
                    }
                }

                return result;
            }
        }

        /// <summary>Validates a project folder for import and returns its inspection.</summary>
        public bool Import(string folderPath, out HubProjectInspection inspection)
        {
            return Inspect(folderPath, out inspection);
        }

        /// <summary>Validates a repository URL or local clone source.</summary>
        public static bool IsSupportedCloneSource(string source, out string error)
        {
            error = string.Empty;
            string value = (source ?? string.Empty).Trim();
            if (value.Length == 0)
            {
                error = "Repository URL is required.";
                return false;
            }

            if (value.StartsWith("-", StringComparison.Ordinal) || value.IndexOf('\n') >= 0 ||
                value.IndexOf('\r') >= 0 || value.IndexOf('\0') >= 0)
            {
                error = "Invalid repository URL.";
                return false;
            }

            if (value.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
                value.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                value.StartsWith("ssh://", StringComparison.OrdinalIgnoreCase) ||
                value.StartsWith("git://", StringComparison.OrdinalIgnoreCase) ||
                value.StartsWith("file://", StringComparison.OrdinalIgnoreCase) ||
                value.StartsWith("git@", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            try
            {
                string full = Path.GetFullPath(value);
                if (Directory.Exists(full) && Directory.Exists(Path.Combine(full, ".git")))
                {
                    return true;
                }
            }
            catch
            {
                // Fall through to the error below.
            }

            error = "Repository URL must use https, http, ssh, git, file, git@ or an existing local git repository.";
            return false;
        }

        /// <summary>Clones a repository into a new folder using git without shell concatenation.</summary>
        public HubCloneResult CloneRepository(string repositoryUrl, string parentDirectory, string projectName,
            int timeoutMilliseconds = 120000)
        {
            HubCloneResult result = new HubCloneResult();
            if (!IsSupportedCloneSource(repositoryUrl, out string sourceError))
            {
                result.Error = sourceError;
                return result;
            }

            string cleanName = (projectName ?? string.Empty).Trim();
            if (!IsValidProjectName(cleanName, out string nameError))
            {
                result.Error = nameError;
                return result;
            }

            if (string.IsNullOrWhiteSpace(parentDirectory))
            {
                result.Error = "Choose a destination parent folder.";
                return result;
            }

            string destination;
            try
            {
                string parentFull = Path.GetFullPath(parentDirectory.Trim());
                Directory.CreateDirectory(parentFull);
                destination = Path.Combine(parentFull, cleanName);
            }
            catch (Exception exception)
            {
                result.Error = "Invalid destination folder: " + exception.Message;
                return result;
            }

            if (Directory.Exists(destination) || File.Exists(destination))
            {
                result.Error = "Destination already exists: " + destination;
                return result;
            }

            try
            {
                ProcessStartInfo info = new ProcessStartInfo
                {
                    FileName = "git",
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                info.ArgumentList.Add("clone");
                info.ArgumentList.Add("--depth");
                info.ArgumentList.Add("1");
                info.ArgumentList.Add("--");
                info.ArgumentList.Add(repositoryUrl.Trim());
                info.ArgumentList.Add(destination);
                info.Environment["GIT_TERMINAL_PROMPT"] = "0";
                using Process process = new Process {StartInfo = info};
                if (!process.Start())
                {
                    result.Error = "Could not start git.";
                    return result;
                }

                Task<string> stdout = process.StandardOutput.ReadToEndAsync();
                Task<string> stderr = process.StandardError.ReadToEndAsync();
                int timeout = Math.Clamp(timeoutMilliseconds, 1000, 600000);
                if (!process.WaitForExit(timeout))
                {
                    try
                    {
                        process.Kill(true);
                    }
                    catch
                    {
                        // Best-effort cancellation.
                    }

                    result.Error = "git clone timed out after " + timeout.ToString(CultureInfo.InvariantCulture) + " ms.";
                    return result;
                }

                string errorText = stderr.GetAwaiter().GetResult();
                _ = stdout.GetAwaiter().GetResult();
                if (process.ExitCode != 0)
                {
                    result.Error = string.IsNullOrWhiteSpace(errorText)
                        ? "git clone failed with exit code " + process.ExitCode.ToString(CultureInfo.InvariantCulture) + "."
                        : "git clone failed: " + errorText.Trim();
                    return result;
                }

                Inspect(destination, out HubProjectInspection inspection);
                if (inspection.Valid && !inspection.HasManifest)
                {
                    File.WriteAllText(Path.Combine(destination, ManifestFileName),
                        BuildManifest(cleanName, EngineCli.Version), new UTF8Encoding(false));
                    Inspect(destination, out inspection);
                }

                result.Success = true;
                result.ProjectPath = destination;
                result.Inspection = inspection;
                return result;
            }
            catch (Exception exception)
            {
                result.Error = "Could not run git: " + exception.Message;
                return result;
            }
        }

        /// <summary>Reads the project manifest values into an inspection without throwing.</summary>
        private static void TryReadManifest(string manifestPath, HubProjectInspection inspection)
        {
            try
            {
                using JsonDocument document = JsonDocument.Parse(File.ReadAllText(manifestPath, Encoding.UTF8));
                if (document.RootElement.ValueKind != JsonValueKind.Object)
                {
                    inspection.Warnings.Add("project.alis.json root must be an object.");
                    return;
                }

                string name = ReadString(document.RootElement, "name");
                string version = ReadString(document.RootElement, "engineVersion");
                string startScene = ReadString(document.RootElement, "startScene");
                if (!string.IsNullOrWhiteSpace(name))
                {
                    inspection.Name = name.Trim();
                }

                if (!string.IsNullOrWhiteSpace(version))
                {
                    inspection.EditorVersion = version.Trim();
                }

                if (!string.IsNullOrWhiteSpace(startScene))
                {
                    inspection.StartScene = startScene.Trim();
                }
            }
            catch (Exception exception)
            {
                inspection.Warnings.Add("project.alis.json could not be parsed: " + exception.Message);
            }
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
        /// Counts the project files using the specified root
        /// </summary>
        /// <param name="root">The root</param>
        /// <param name="inspection">The inspection</param>
        private static void CountProjectFiles(string root, HubProjectInspection inspection)
        {
            try
            {
                string scenesDir = Path.Combine(root, "Assets", "Scenes");
                if (Directory.Exists(scenesDir))
                {
                    inspection.SceneCount = Directory.GetFiles(scenesDir, "*.scene.json", SearchOption.AllDirectories).Length;
                }

                string scriptsDir = Path.Combine(root, "Assets", "Scripts");
                if (Directory.Exists(scriptsDir))
                {
                    inspection.ScriptCount = Directory.GetFiles(scriptsDir, "*.cs", SearchOption.AllDirectories).Length;
                }

                string assetsDir = Path.Combine(root, "Assets");
                if (Directory.Exists(assetsDir))
                {
                    inspection.AssetCount = Math.Min(50000,
                        Directory.GetFiles(assetsDir, "*", SearchOption.AllDirectories).Length);
                }
            }
            catch (Exception exception)
            {
                inspection.Warnings.Add("Could not inspect all project files: " + exception.Message);
            }
        }

        /// <summary>
        /// Ises the valid project name using the specified name
        /// </summary>
        /// <param name="name">The name</param>
        /// <param name="error">The error</param>
        /// <returns>The bool</returns>
        private static bool IsValidProjectName(string name, out string error)
        {
            error = string.Empty;
            if (string.IsNullOrWhiteSpace(name))
            {
                error = "Project name is required.";
                return false;
            }

            if (name == "." || name == ".." || name.Length > 120 ||
                name.IndexOfAny(new[] {'/', '\\', ':', '*', '?', '"', '<', '>', '|'}) >= 0)
            {
                error = "Project name contains invalid characters or is too long.";
                return false;
            }

            return true;
        }

        /// <summary>
        /// Builds the manifest using the specified name
        /// </summary>
        /// <param name="name">The name</param>
        /// <param name="editorVersion">The editor version</param>
        /// <returns>The string</returns>
        private static string BuildManifest(string name, string editorVersion)
        {
            StringBuilder builder = new StringBuilder(256);
            builder.Append("{\n");
            builder.Append("  \"schemaVersion\": 1,\n");
            builder.Append("  \"name\": ").Append(Quote(name)).Append(",\n");
            builder.Append("  \"engineVersion\": ").Append(Quote(editorVersion)).Append(",\n");
            builder.Append("  \"startScene\": \"Main\",\n");
            builder.Append("  \"display\": { \"logicalWidth\": 1280, \"logicalHeight\": 720, \"scaleMode\": \"fit\" },\n");
            builder.Append("  \"simulation\": { \"fixedHz\": 60 },\n");
            builder.Append("  \"enabledModules\": [\"alis.graphics2d\", \"alis.input\", \"alis.physics2d\", \"alis.audio\", \"alis.ui2d\"],\n");
            builder.Append("  \"targets\": [\"osx-arm64\", \"win-x64\", \"linux-x64\", \"browser-wasm\"]\n");
            builder.Append('}');
            return builder.ToString();
        }

        /// <summary>
        /// Quotes the text
        /// </summary>
        /// <param name="text">The text</param>
        /// <returns>The string</returns>
        private static string Quote(string text)
        {
            return "\"" + (text ?? string.Empty).Replace("\\", "\\\\").Replace("\"", "\\\"")
                       .Replace("\n", "\\n").Replace("\r", "\\r") + "\"";
        }

        /// <summary>
        /// Builds the starter scene using the specified name
        /// </summary>
        /// <param name="name">The name</param>
        /// <returns>The scene</returns>
        private static SceneDocument BuildStarterScene(string name)
        {
            SceneDocument scene = new SceneDocument
            {
                Name = "Main",
                WorldSize = new Vector2F(1280f, 720f),
                BackgroundColor = new Vector4F(0.08f, 0.10f, 0.14f, 1f),
                Gravity = 980f,
                NextId = 4,
                Camera = new SceneCamera2D
                {
                    Enabled = true,
                    Position = new Vector2F(640f, 360f),
                    Zoom = 0.8f,
                    FollowObjectId = 2,
                    Smoothing = 4f,
                    ClampToWorld = true
                }
            };
            scene.Objects.Add(new SceneObject
            {
                Id = 1,
                Name = "Ground",
                Shape = SceneShapeKind.Rectangle,
                Position = new Vector2F(640f, 680f),
                Size = new Vector2F(1220f, 60f),
                Color = new Vector4F(0.16f, 0.32f, 0.22f, 1f),
                CornerRadius = 4f,
                PhysicsEnabled = true,
                Static = true,
                Tag = "Ground"
            });
            scene.Objects.Add(new SceneObject
            {
                Id = 2,
                Name = "Player",
                Shape = SceneShapeKind.Rectangle,
                Position = new Vector2F(300f, 560f),
                Size = new Vector2F(44f, 60f),
                Color = new Vector4F(0.25f, 0.62f, 0.95f, 1f),
                CornerRadius = 6f,
                PhysicsEnabled = true,
                FixedRotation = true,
                Restitution = 0.15f,
                Friction = 0.4f,
                Tag = "Player",
                Behaviors = new List<SceneBehavior>
                {
                    new SceneBehavior
                    {
                        Name = "Player Controller",
                        Kind = SceneBehaviorKind.PlayerController,
                        Speed = 240f,
                        JumpSpeed = 480f
                    }
                }
            });
            scene.Objects.Add(new SceneObject
            {
                Id = 3,
                Name = "Title",
                Shape = SceneShapeKind.Text,
                Position = new Vector2F(640f, 70f),
                Size = new Vector2F(620f, 52f),
                Text = name ?? "New Project",
                FontSize = 32f,
                Color = new Vector4F(0.94f, 0.88f, 0.68f, 1f),
                Order = 5
            });
            for (int i = 0; i < scene.Objects.Count; i++)
            {
                scene.Objects[i].RefreshDefaultComponents();
            }

            return scene;
        }
    }

    /// <summary>Describes a process command for a shell/folder action.</summary>
    internal sealed class HubProcessCommand
    {
        /// <summary>
        /// Gets or sets the value of the file name
        /// </summary>
        public string FileName { get; set; } = string.Empty;
        /// <summary>
        /// Gets the value of the arguments
        /// </summary>
        public List<string> Arguments { get; } = new List<string>();
        /// <summary>
        /// Gets or sets the value of the working directory
        /// </summary>
        public string WorkingDirectory { get; set; } = string.Empty;
    }

    /// <summary>Safe cross-platform folder and terminal launcher using argument lists instead of shell strings.</summary>
    public static class HubShellLauncher
    {
        /// <summary>Builds the folder-open command for a target platform.</summary>
        internal static HubProcessCommand BuildOpenFolderCommand(string path, string osFamily)
        {
            HubProcessCommand command = new HubProcessCommand();
            if (osFamily == "windows")
            {
                command.FileName = "explorer.exe";
                command.Arguments.Add(path);
            }
            else if (osFamily == "macos")
            {
                command.FileName = "/usr/bin/open";
                command.Arguments.Add(path);
            }
            else
            {
                command.FileName = "xdg-open";
                command.Arguments.Add(path);
            }

            return command;
        }

        /// <summary>Builds the terminal-open command for a target platform.</summary>
        internal static HubProcessCommand BuildOpenTerminalCommand(string path, string osFamily)
        {
            HubProcessCommand command = new HubProcessCommand {WorkingDirectory = path};
            if (osFamily == "windows")
            {
                command.FileName = "cmd.exe";
                command.Arguments.Add("/K");
                command.Arguments.Add("cd /D");
                command.Arguments.Add(path);
            }
            else if (osFamily == "macos")
            {
                command.FileName = "/usr/bin/open";
                command.Arguments.Add("-a");
                command.Arguments.Add("Terminal");
                command.Arguments.Add(path);
            }
            else
            {
                command.FileName = "x-terminal-emulator";
                command.WorkingDirectory = path;
            }

            return command;
        }

        /// <summary>Opens a folder in the host file browser.</summary>
        public static bool TryOpenFolder(string path, out string error)
        {
            string validated = Validate(path, out error);
            if (validated.Length == 0)
            {
                return false;
            }

            return TryRun(BuildOpenFolderCommand(validated, CurrentOsFamily()), out error);
        }

        /// <summary>Opens a terminal at the supplied path.</summary>
        public static bool TryOpenTerminal(string path, out string error)
        {
            string validated = Validate(path, out error);
            if (validated.Length == 0)
            {
                return false;
            }

            return TryRun(BuildOpenTerminalCommand(validated, CurrentOsFamily()), out error);
        }

        /// <summary>Opens a URL with the host browser when the scheme is web-safe.</summary>
        public static bool TryOpenUrl(string url, out string error)
        {
            error = string.Empty;
            string value = (url ?? string.Empty).Trim();
            if (!value.StartsWith("https://", StringComparison.OrdinalIgnoreCase) &&
                !value.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
            {
                error = "Only http/https URLs can be opened from the Hub.";
                return false;
            }

            try
            {
                if (OperatingSystem.IsBrowser())
                {
                    Alis.Core.Graphic.Platforms.Web.EmscriptenWeb.OpenUrl(value);
                    return true;
                }

                Process.Start(new ProcessStartInfo(value) {UseShellExecute = true});
                return true;
            }
            catch (Exception exception)
            {
                error = "Could not open URL: " + exception.Message;
                return false;
            }
        }

        /// <summary>
        /// Validates the path
        /// </summary>
        /// <param name="path">The path</param>
        /// <param name="error">The error</param>
        /// <returns>The value</returns>
        private static string Validate(string path, out string error)
        {
            error = string.Empty;
            string value = (path ?? string.Empty).Trim();
            if (value.Length == 0)
            {
                error = "Path is required.";
                return string.Empty;
            }

            try
            {
                value = Path.GetFullPath(value);
            }
            catch (Exception exception)
            {
                error = "Invalid path: " + exception.Message;
                return string.Empty;
            }

            if (!Directory.Exists(value) && !File.Exists(value))
            {
                error = "Path does not exist: " + value;
                return string.Empty;
            }

            return value;
        }

        /// <summary>
        /// Tries the run using the specified command
        /// </summary>
        /// <param name="command">The command</param>
        /// <param name="error">The error</param>
        /// <returns>The bool</returns>
        private static bool TryRun(HubProcessCommand command, out string error)
        {
            error = string.Empty;
            if (command == null || string.IsNullOrWhiteSpace(command.FileName))
            {
                return false;
            }

            if (string.IsNullOrEmpty(command.WorkingDirectory) && command.Arguments.Count == 0)
            {
                return false;
            }

            try
            {
                ProcessStartInfo info = new ProcessStartInfo
                {
                    FileName = command.FileName,
                    UseShellExecute = false
                };
                for (int i = 0; i < command.Arguments.Count; i++)
                {
                    info.ArgumentList.Add(command.Arguments[i]);
                }

                if (!string.IsNullOrWhiteSpace(command.WorkingDirectory) && Directory.Exists(command.WorkingDirectory))
                {
                    info.WorkingDirectory = command.WorkingDirectory;
                }

                Process.Start(info);
                return true;
            }
            catch (Exception exception)
            {
                error = "Could not start " + command.FileName + ": " + exception.Message;
                return false;
            }
        }

        /// <summary>
        /// Currents the os family
        /// </summary>
        /// <returns>The string</returns>
        private static string CurrentOsFamily()
        {
            if (OperatingSystem.IsWindows())
            {
                return "windows";
            }

            return OperatingSystem.IsMacOS() ? "macos" : "linux";
        }
    }
}
