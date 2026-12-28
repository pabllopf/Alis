using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace Alis.App.Engine.Engine2D
{
    /// <summary>Kinds of typed values stored in save participant state.</summary>
    public enum SceneSaveValueKind
    {
        /// <summary>
        /// The string scene save value kind
        /// </summary>
        String,
        /// <summary>
        /// The int scene save value kind
        /// </summary>
        Int,
        /// <summary>
        /// The float scene save value kind
        /// </summary>
        Float,
        /// <summary>
        /// The bool scene save value kind
        /// </summary>
        Bool
    }

    /// <summary>A typed serializable value used by save participants and preferences.</summary>
    public readonly struct SceneSaveValue
    {
        /// <summary>Initializes a typed value.</summary>
        public SceneSaveValue(SceneSaveValueKind kind, string text)
        {
            Kind = kind;
            Text = text ?? string.Empty;
        }

        /// <summary>Gets the value kind.</summary>
        public SceneSaveValueKind Kind { get; }

        /// <summary>Gets the invariant text representation.</summary>
        public string Text { get; }

        /// <summary>Creates a string value.</summary>
        public static SceneSaveValue String(string value) => new SceneSaveValue(SceneSaveValueKind.String, value);

        /// <summary>Creates an integer value.</summary>
        public static SceneSaveValue Int(int value) =>
            new SceneSaveValue(SceneSaveValueKind.Int, value.ToString(CultureInfo.InvariantCulture));

        /// <summary>Creates a float value.</summary>
        public static SceneSaveValue Float(float value) =>
            new SceneSaveValue(SceneSaveValueKind.Float, value.ToString("R", CultureInfo.InvariantCulture));

        /// <summary>Creates a boolean value.</summary>
        public static SceneSaveValue Bool(bool value) =>
            new SceneSaveValue(SceneSaveValueKind.Bool, value ? "true" : "false");

        /// <summary>Reads the value as a string or default.</summary>
        public string AsString(string fallback = "") => Kind == SceneSaveValueKind.String ? Text : fallback;

        /// <summary>Reads the value as an integer or fallback.</summary>
        public int AsInt(int fallback = 0) =>
            Kind == SceneSaveValueKind.Int &&
            int.TryParse(Text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value)
                ? value
                : fallback;

        /// <summary>Reads the value as a float or fallback.</summary>
        public float AsFloat(float fallback = 0f) =>
            Kind == SceneSaveValueKind.Float &&
            float.TryParse(Text, NumberStyles.Float, CultureInfo.InvariantCulture, out float value)
                ? value
                : fallback;

        /// <summary>Reads the value as a boolean or fallback.</summary>
        public bool AsBool(bool fallback = false) =>
            Kind == SceneSaveValueKind.Bool && bool.TryParse(Text, out bool value) ? value : fallback;
    }

    /// <summary>Typed state exported by a save participant.</summary>
    public sealed class SceneSaveParticipantRecord
    {
        /// <summary>Gets or sets the stable participant type identifier.</summary>
        public string TypeId { get; set; } = string.Empty;

        /// <summary>Gets or sets the participant schema version.</summary>
        public int Version { get; set; }

        /// <summary>Gets or sets the typed fields.</summary>
        public Dictionary<string, SceneSaveValue> Fields { get; set; } =
            new Dictionary<string, SceneSaveValue>(StringComparer.Ordinal);
    }

    /// <summary>A complete, versioned save game document with integrity checksum.</summary>
    public sealed class SceneSaveDocument
    {
        /// <summary>The current save schema version produced by this build.</summary>
        public const int CurrentSchemaVersion = 1;

        /// <summary>Gets or sets the save schema version.</summary>
        public int SchemaVersion { get; set; } = CurrentSchemaVersion;

        /// <summary>Gets or sets the logical slot identifier.</summary>
        public string Slot { get; set; } = string.Empty;

        /// <summary>Gets or sets the UTC save timestamp in round-trip format.</summary>
        public string SavedAtUtc { get; set; } = string.Empty;

        /// <summary>Gets or sets the accumulated playtime in seconds.</summary>
        public float PlaytimeSeconds { get; set; }

        /// <summary>Gets or sets the scene display name.</summary>
        public string SceneName { get; set; } = "Untitled Scene";

        /// <summary>Gets or sets the serialized runtime scene snapshot.</summary>
        public string SceneJson { get; set; } = string.Empty;

        /// <summary>Gets or sets participant state records.</summary>
        public List<SceneSaveParticipantRecord> Participants { get; set; } =
            new List<SceneSaveParticipantRecord>();

        /// <summary>Gets or sets the integrity checksum (only present after codec serialization/validation).</summary>
        public string Checksum { get; set; } = string.Empty;
    }

    /// <summary>Deterministic AOT-safe codec for <see cref="SceneSaveDocument" />.</summary>
    public static class SceneSaveCodec
    {
        /// <summary>Serializes a document with a SHA-256 checksum over its canonical payload.</summary>
        public static string Serialize(SceneSaveDocument document)
        {
            if (document == null)
            {
                throw new ArgumentNullException(nameof(document));
            }

            string payload = SerializePayload(document);
            string checksum = ComputeChecksum(payload);
            document.Checksum = checksum;
            StringBuilder builder = new StringBuilder(payload.Length + 128);
            builder.Append("{\"Checksum\":");
            AppendQuoted(builder, checksum);
            builder.Append(",\"Payload\":");
            AppendQuoted(builder, payload);
            builder.Append('}');
            return builder.ToString();
        }

        /// <summary>Deserializes a document and verifies its checksum and required fields.</summary>
        public static bool TryDeserialize(string json, out SceneSaveDocument document, out string error)
        {
            document = null;
            error = string.Empty;
            if (string.IsNullOrWhiteSpace(json))
            {
                error = "Save document is empty.";
                return false;
            }

            try
            {
                Dictionary<string, string> wrapper = JsonSimple.ParseObject(json);
                if (!wrapper.TryGetValue("Payload", out string payload) ||
                    !wrapper.TryGetValue("Checksum", out string checksum))
                {
                    error = "Save document wrapper is missing Payload or Checksum.";
                    return false;
                }

                string computed = ComputeChecksum(payload);
                if (!string.Equals(computed, checksum, StringComparison.OrdinalIgnoreCase))
                {
                    error = "Save checksum mismatch: save data is corrupted or was modified.";
                    return false;
                }

                Dictionary<string, string> root = JsonSimple.ParseObject(payload);
                SceneSaveDocument result = new SceneSaveDocument
                {
                    Checksum = checksum,
                    SchemaVersion = GetInt(root, "SchemaVersion", -1),
                    Slot = GetString(root, "Slot", string.Empty),
                    SavedAtUtc = GetString(root, "SavedAtUtc", string.Empty),
                    PlaytimeSeconds = GetFloat(root, "PlaytimeSeconds", 0f),
                    SceneName = GetString(root, "SceneName", "Untitled Scene"),
                    SceneJson = GetString(root, "SceneJson", string.Empty),
                    Participants = new List<SceneSaveParticipantRecord>()
                };
                if (result.SchemaVersion < 0)
                {
                    error = "Save document has an invalid schema version.";
                    return false;
                }

                if (root.TryGetValue("Participants", out string participantsRaw))
                {
                    List<string> records = SplitArray(participantsRaw);
                    for (int i = 0; i < records.Count; i++)
                    {
                        Dictionary<string, string> recordData = JsonSimple.ParseObject(records[i]);
                        SceneSaveParticipantRecord record = new SceneSaveParticipantRecord
                        {
                            TypeId = GetString(recordData, "TypeId", string.Empty),
                            Version = GetInt(recordData, "Version", 1)
                        };
                        if (string.IsNullOrWhiteSpace(record.TypeId))
                        {
                            error = "Save participant record is missing TypeId.";
                            return false;
                        }

                        if (recordData.TryGetValue("Fields", out string fieldsRaw))
                        {
                            List<string> fields = SplitArray(fieldsRaw);
                            for (int f = 0; f < fields.Count; f++)
                            {
                                Dictionary<string, string> fieldData = JsonSimple.ParseObject(fields[f]);
                                string key = GetString(fieldData, "Key", string.Empty);
                                string kindText = GetString(fieldData, "Kind", string.Empty);
                                if (string.IsNullOrWhiteSpace(key) ||
                                    !Enum.TryParse(kindText, true, out SceneSaveValueKind kind))
                                {
                                    error = "Save participant field is invalid in " + record.TypeId + ".";
                                    return false;
                                }

                                record.Fields[key] = new SceneSaveValue(kind, GetString(fieldData, "Value", string.Empty));
                            }
                        }

                        result.Participants.Add(record);
                    }
                }

                document = result;
                return true;
            }
            catch (Exception exception)
            {
                error = "Failed to parse save document: " + exception.Message;
                return false;
            }
        }

        /// <summary>Serializes only the canonical payload (without wrapper checksum).</summary>
        public static string SerializePayload(SceneSaveDocument document)
        {
            StringBuilder builder = new StringBuilder(512);
            builder.Append('{');
            bool first = true;
            AppendInt(builder, ref first, "SchemaVersion", document.SchemaVersion);
            AppendString(builder, ref first, "Slot", document.Slot);
            AppendString(builder, ref first, "SavedAtUtc", document.SavedAtUtc);
            AppendFloat(builder, ref first, "PlaytimeSeconds", document.PlaytimeSeconds);
            AppendString(builder, ref first, "SceneName", document.SceneName);
            AppendString(builder, ref first, "SceneJson", document.SceneJson);
            AppendName(builder, ref first, "Participants");
            builder.Append('[');
            List<SceneSaveParticipantRecord> records = new List<SceneSaveParticipantRecord>(document.Participants);
            records.Sort((a, b) => string.CompareOrdinal(a.TypeId, b.TypeId));
            for (int i = 0; i < records.Count; i++)
            {
                if (i > 0)
                {
                    builder.Append(',');
                }

                SceneSaveParticipantRecord record = records[i];
                builder.Append('{');
                bool recordFirst = true;
                AppendString(builder, ref recordFirst, "TypeId", record.TypeId);
                AppendInt(builder, ref recordFirst, "Version", record.Version);
                AppendName(builder, ref recordFirst, "Fields");
                builder.Append('[');
                List<KeyValuePair<string, SceneSaveValue>> fields =
                    new List<KeyValuePair<string, SceneSaveValue>>(record.Fields);
                fields.Sort((a, b) => string.CompareOrdinal(a.Key, b.Key));
                for (int f = 0; f < fields.Count; f++)
                {
                    if (f > 0)
                    {
                        builder.Append(',');
                    }

                    builder.Append('{');
                    bool fieldFirst = true;
                    AppendString(builder, ref fieldFirst, "Key", fields[f].Key);
                    AppendString(builder, ref fieldFirst, "Kind", fields[f].Value.Kind.ToString());
                    AppendString(builder, ref fieldFirst, "Value", fields[f].Value.Text);
                    builder.Append('}');
                }

                builder.Append("]}");
            }

            builder.Append("]}");
            return builder.ToString();
        }

        /// <summary>Computes the canonical SHA-256 checksum hex string of a payload.</summary>
        public static string ComputeChecksum(string payload)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(payload ?? string.Empty));
                System.Text.StringBuilder hex = new System.Text.StringBuilder(hash.Length * 2);
                for (int i = 0; i < hash.Length; i++)
                {
                    hex.Append(hash[i].ToString("X2", CultureInfo.InvariantCulture));
                }

                return hex.ToString();
            }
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
        /// Appends the int using the specified builder
        /// </summary>
        /// <param name="builder">The builder</param>
        /// <param name="first">The first</param>
        /// <param name="name">The name</param>
        /// <param name="value">The value</param>
        private static void AppendInt(StringBuilder builder, ref bool first, string name, int value)
        {
            AppendName(builder, ref first, name);
            builder.Append(value.ToString(CultureInfo.InvariantCulture));
        }

        /// <summary>
        /// Appends the float using the specified builder
        /// </summary>
        /// <param name="builder">The builder</param>
        /// <param name="first">The first</param>
        /// <param name="name">The name</param>
        /// <param name="value">The value</param>
        private static void AppendFloat(StringBuilder builder, ref bool first, string name, float value)
        {
            AppendName(builder, ref first, name);
            builder.Append(value.ToString("R", CultureInfo.InvariantCulture));
        }

        /// <summary>
        /// Appends the quoted using the specified builder
        /// </summary>
        /// <param name="builder">The builder</param>
        /// <param name="value">The value</param>
        private static void AppendQuoted(StringBuilder builder, string value)
        {
            builder.Append('"');
            string safe = value ?? string.Empty;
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
                        builder.Append(c);
                        break;
                }
            }

            builder.Append('"');
        }

        /// <summary>
        /// Gets the string using the specified data
        /// </summary>
        /// <param name="data">The data</param>
        /// <param name="key">The key</param>
        /// <param name="fallback">The fallback</param>
        /// <returns>The string</returns>
        private static string GetString(Dictionary<string, string> data, string key, string fallback) =>
            data.TryGetValue(key, out string value) ? value : fallback;

        /// <summary>
        /// Gets the int using the specified data
        /// </summary>
        /// <param name="data">The data</param>
        /// <param name="key">The key</param>
        /// <param name="fallback">The fallback</param>
        /// <returns>The int</returns>
        private static int GetInt(Dictionary<string, string> data, string key, int fallback) =>
            data.TryGetValue(key, out string value) &&
            int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed)
                ? parsed
                : fallback;

        /// <summary>
        /// Gets the float using the specified data
        /// </summary>
        /// <param name="data">The data</param>
        /// <param name="key">The key</param>
        /// <param name="fallback">The fallback</param>
        /// <returns>The float</returns>
        private static float GetFloat(Dictionary<string, string> data, string key, float fallback) =>
            data.TryGetValue(key, out string value) &&
            float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float parsed)
                ? parsed
                : fallback;

        /// <summary>
        /// Splits the array using the specified raw
        /// </summary>
        /// <param name="raw">The raw</param>
        /// <returns>The items</returns>
        private static List<string> SplitArray(string raw)
        {
            List<string> items = new List<string>();
            string text = (raw ?? string.Empty).Trim();
            if (text.Length < 2 || text[0] != '[' || text[text.Length - 1] != ']')
            {
                return items;
            }

            int depth = 0;
            bool inString = false;
            int start = 1;
            for (int i = 1; i < text.Length - 1; i++)
            {
                char c = text[i];
                if (c == '"' && text[i - 1] != '\\')
                {
                    inString = !inString;
                }

                if (inString)
                {
                    continue;
                }

                if (c == '{' || c == '[')
                {
                    depth++;
                }
                else if (c == '}' || c == ']')
                {
                    depth--;
                }
                else if (c == ',' && depth == 0)
                {
                    items.Add(text.Substring(start, i - start).Trim());
                    start = i + 1;
                }
            }

            string last = text.Substring(start, text.Length - 1 - start).Trim();
            if (last.Length > 0)
            {
                items.Add(last);
            }

            return items;
        }
    }

    /// <summary>Storage backend contract used by atomic save slots.</summary>
    public interface ISaveStorageBackend
    {
        /// <summary>Reads a stored key into text.</summary>
        bool TryRead(string key, out string value, out string error);

        /// <summary>Atomically writes a stored key.</summary>
        bool TryWrite(string key, string value, out string error);

        /// <summary>Deletes a stored key if present.</summary>
        bool TryDelete(string key, out string error);
    }

    /// <summary>Atomic file backend using a temporary file in the target directory.</summary>
    public sealed class FileSaveStorageBackend : ISaveStorageBackend
    {
        /// <summary>Initializes the backend inside the supplied directory.</summary>
        public FileSaveStorageBackend(string directory)
        {
            Directory = string.IsNullOrWhiteSpace(directory)
                ? Path.Combine(Path.GetTempPath(), "AlisEngine", "Saves")
                : directory;
        }

        /// <summary>Gets the root directory.</summary>
        public string Directory { get; }

        /// <inheritdoc />
        public bool TryRead(string key, out string value, out string error)
        {
            value = null;
            error = string.Empty;
            try
            {
                string path = Path.Combine(Directory, key);
                if (!File.Exists(path))
                {
                    error = "Save file not found: " + path;
                    return false;
                }

                value = File.ReadAllText(path, Encoding.UTF8);
                return true;
            }
            catch (Exception exception)
            {
                error = exception.Message;
                return false;
            }
        }

        /// <inheritdoc />
        public bool TryWrite(string key, string value, out string error)
        {
            error = string.Empty;
            string temp = null;
            try
            {
                System.IO.Directory.CreateDirectory(Directory);
                string path = Path.Combine(Directory, key);
                temp = path + ".tmp." + Guid.NewGuid().ToString("N");
                File.WriteAllText(temp, value ?? string.Empty, Encoding.UTF8);
                // Verify the temp file is readable before replacing the committed file.
                string verification = File.ReadAllText(temp, Encoding.UTF8);
                if (!string.Equals(verification, value, StringComparison.Ordinal))
                {
                    error = "Temporary save validation failed.";
                    File.Delete(temp);
                    return false;
                }

                if (File.Exists(path))
                {
                    File.Replace(temp, path, null);
                }
                else
                {
                    File.Move(temp, path);
                }
                return true;
            }
            catch (Exception exception)
            {
                error = exception.Message;
                if (!string.IsNullOrEmpty(temp))
                {
                    DeleteFileQuietly(temp);
                }

                return false;
            }
        }

        /// <summary>
        /// Deletes the file quietly using the specified path
        /// </summary>
        /// <param name="path">The path</param>
        private static void DeleteFileQuietly(string path)
        {
            try
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
            catch
            {
                // Ignore cleanup failures; the previous committed file is still intact.
            }
        }

        /// <inheritdoc />
        public bool TryDelete(string key, out string error)
        {
            error = string.Empty;
            try
            {
                string path = Path.Combine(Directory, key);
                if (File.Exists(path))
                {
                    File.Delete(path);
                }

                return true;
            }
            catch (Exception exception)
            {
                error = exception.Message;
                return false;
            }
        }
    }

    /// <summary>Browser localStorage backend with explicit quota diagnostics.</summary>
    public sealed class BrowserSaveStorageBackend : ISaveStorageBackend
    {
        /// <inheritdoc />
        public bool TryRead(string key, out string value, out string error)
        {
            value = Engine2DPlatform.StorageGet(key);
            error = value == null ? "Browser storage key not found: " + key : string.Empty;
            return value != null;
        }

        /// <inheritdoc />
        public bool TryWrite(string key, string value, out string error)
        {
            bool saved = Engine2DPlatform.StorageSet(key, value);
            error = saved ? string.Empty : "Browser storage unavailable or quota exceeded for key: " + key;
            return saved;
        }

        /// <inheritdoc />
        public bool TryDelete(string key, out string error)
        {
            Engine2DPlatform.StorageRemove(key);
            error = string.Empty;
            return true;
        }
    }

    /// <summary>In-memory backend for tests and headless profiles; supports injected write failures.</summary>
    public sealed class MemorySaveStorageBackend : ISaveStorageBackend
    {
        /// <summary>
        /// The ordinal
        /// </summary>
        private readonly Dictionary<string, string> _values = new Dictionary<string, string>(StringComparer.Ordinal);

        /// <summary>Gets or sets an optional predicate returning true to fail a write for a key.</summary>
        public Func<string, bool> FailWriteWhen { get; set; }

        /// <summary>Gets a copy of the stored entries.</summary>
        public Dictionary<string, string> Snapshot() => new Dictionary<string, string>(_values, StringComparer.Ordinal);

        /// <inheritdoc />
        public bool TryRead(string key, out string value, out string error)
        {
            if (_values.TryGetValue(key, out value))
            {
                error = string.Empty;
                return true;
            }

            value = null;
            error = "In-memory save key not found: " + key;
            return false;
        }

        /// <inheritdoc />
        public bool TryWrite(string key, string value, out string error)
        {
            if (FailWriteWhen != null && FailWriteWhen(key))
            {
                error = "Simulated write failure for " + key;
                return false;
            }

            _values[key] = value ?? string.Empty;
            error = string.Empty;
            return true;
        }

        /// <inheritdoc />
        public bool TryDelete(string key, out string error)
        {
            _values.Remove(key);
            error = string.Empty;
            return true;
        }
    }

    /// <summary>Result metadata for a save or load operation.</summary>
    public sealed class SceneSaveStoreResult
    {
        /// <summary>Gets or sets whether the operation succeeded.</summary>
        public bool Succeeded { get; set; }

        /// <summary>Gets or sets the diagnostic message.</summary>
        public string Message { get; set; } = string.Empty;

        /// <summary>Gets or sets whether loading recovered a valid backup after primary corruption.</summary>
        public bool RecoveredFromBackup { get; set; }

        /// <summary>Gets or sets whether a schema migration was applied while loading.</summary>
        public bool Migrated { get; set; }

        /// <summary>Gets or sets the schema version migrated from, or zero if no migration ran.</summary>
        public int MigratedFromVersion { get; set; }
    }

    /// <summary>Versioned migrator used when loading older save schema versions.</summary>
    public delegate bool SceneSaveMigration(SceneSaveDocument source, out SceneSaveDocument migrated, out string error);

    /// <summary>Slot store with backups, checksum validation and save schema migrations.</summary>
    public sealed class SceneSaveStore
    {
        /// <summary>
        /// The backend
        /// </summary>
        private readonly ISaveStorageBackend _backend;
        /// <summary>
        /// The scene save migration
        /// </summary>
        private readonly Dictionary<int, SceneSaveMigration> _migrations = new Dictionary<int, SceneSaveMigration>();

        /// <summary>Initializes a store using the platform default backend.</summary>
        public SceneSaveStore() : this(CreateDefaultBackend())
        {
        }

        /// <summary>Initializes a store with an explicit backend.</summary>
        public SceneSaveStore(ISaveStorageBackend backend)
        {
            _backend = backend ?? throw new ArgumentNullException(nameof(backend));
        }

        /// <summary>Creates the platform-appropriate default backend.</summary>
        public static ISaveStorageBackend CreateDefaultBackend()
        {
            if (Engine2DPlatform.IsBrowser())
            {
                return new BrowserSaveStorageBackend();
            }

            string baseDir = Engine2DPlatform.GetLocalApplicationData();
            if (string.IsNullOrWhiteSpace(baseDir))
            {
                baseDir = Path.GetTempPath();
            }

            return new FileSaveStorageBackend(Path.Combine(baseDir, "Alis", "Saves"));
        }

        /// <summary>Gets the deterministic storage key for a slot's primary document.</summary>
        public static string PrimaryKey(string slot) => SanitizeSlot(slot) + ".save.json";

        /// <summary>Gets the deterministic storage key for a slot's backup document.</summary>
        public static string BackupKey(string slot) => SanitizeSlot(slot) + ".save.bak.json";

        /// <summary>Registers a migration from the given schema version to version + 1.</summary>
        public void RegisterMigration(int fromVersion, SceneSaveMigration migration)
        {
            if (migration == null)
            {
                throw new ArgumentNullException(nameof(migration));
            }

            _migrations[fromVersion] = migration;
        }

        /// <summary>Serializes, verifies, backs up any existing slot and atomically commits a new save.</summary>
        public bool Save(string slot, SceneSaveDocument document, out SceneSaveStoreResult result)
        {
            result = new SceneSaveStoreResult();
            if (string.IsNullOrWhiteSpace(slot) || document == null)
            {
                result.Message = "Slot name and save document are required.";
                return false;
            }

            document.Slot = SanitizeSlot(slot);
            string serialized = SceneSaveCodec.Serialize(document);
            if (!SceneSaveCodec.TryDeserialize(serialized, out _, out string validationError))
            {
                result.Message = "Generated save document failed validation: " + validationError;
                return false;
            }

            if (_backend.TryRead(PrimaryKey(slot), out string existing, out _) &&
                SceneSaveCodec.TryDeserialize(existing, out _, out _))
            {
                if (!_backend.TryWrite(BackupKey(slot), existing, out string backupError))
                {
                    result.Message = "Could not write save backup: " + backupError;
                    return false;
                }
            }

            if (!_backend.TryWrite(PrimaryKey(slot), serialized, out string writeError))
            {
                result.Message = "Could not commit save: " + writeError;
                EngineDiagnostics.Error("Save", "SAVE_COMMIT_FAILED", result.Message, null, "slot=" + SanitizeSlot(slot));
                return false;
            }

            result.Succeeded = true;
            result.Message = "Saved slot " + SanitizeSlot(slot) + ".";
            EngineDiagnostics.Info("Save", "SAVE_COMMITTED", result.Message, "slot=" + SanitizeSlot(slot));
            return true;
        }

        /// <summary>Loads a slot, validates integrity, migrates schema and falls back to a backup when needed.</summary>
        public bool TryLoad(string slot, out SceneSaveDocument document, out SceneSaveStoreResult result)
        {
            document = null;
            result = new SceneSaveStoreResult();
            if (string.IsNullOrWhiteSpace(slot))
            {
                result.Message = "Slot name is required.";
                return false;
            }

            string primaryError = string.Empty;
            if (_backend.TryRead(PrimaryKey(slot), out string primaryText, out string readError))
            {
                if (TryValidateAndMigrate(primaryText, out document, out primaryError, out result))
                {
                    result.Succeeded = true;
                    result.Message = "Loaded slot " + slot + ".";
                    return true;
                }
            }
            else
            {
                primaryError = readError;
            }

            string backupError = string.Empty;
            if (_backend.TryRead(BackupKey(slot), out string backupText, out string backupReadError))
            {
                if (TryValidateAndMigrate(backupText, out document, out backupError, out SceneSaveStoreResult backupResult))
                {
                    result = backupResult;
                    result.Succeeded = true;
                    result.RecoveredFromBackup = true;
                    result.Message = "Primary save unavailable (" + primaryError + "); recovered backup for slot " + slot + ".";
                    EngineDiagnostics.Warning("Save", "SAVE_BACKUP_RECOVERED", result.Message, "slot=" + SanitizeSlot(slot));
                    return true;
                }
            }
            else
            {
                backupError = backupReadError;
            }

            result.Message = "Could not load slot " + slot + ": " + primaryError +
                             (string.IsNullOrEmpty(backupError) ? string.Empty : "; backup: " + backupError);
            EngineDiagnostics.Error("Save", "SAVE_LOAD_FAILED", result.Message, null, "slot=" + SanitizeSlot(slot));
            return false;
        }

        /// <summary>
        /// Tries the validate and migrate using the specified text
        /// </summary>
        /// <param name="text">The text</param>
        /// <param name="document">The document</param>
        /// <param name="error">The error</param>
        /// <param name="result">The result</param>
        /// <returns>The bool</returns>
        private bool TryValidateAndMigrate(string text, out SceneSaveDocument document, out string error,
            out SceneSaveStoreResult result)
        {
            document = null;
            result = new SceneSaveStoreResult();
            if (!SceneSaveCodec.TryDeserialize(text, out SceneSaveDocument parsed, out error))
            {
                return false;
            }

            if (parsed.SchemaVersion > SceneSaveDocument.CurrentSchemaVersion)
            {
                error = "Save schema version " + parsed.SchemaVersion + " is newer than supported version " +
                        SceneSaveDocument.CurrentSchemaVersion + ".";
                return false;
            }

            int originalVersion = parsed.SchemaVersion;
            while (parsed.SchemaVersion < SceneSaveDocument.CurrentSchemaVersion)
            {
                int version = parsed.SchemaVersion;
                if (!_migrations.TryGetValue(version, out SceneSaveMigration migration))
                {
                    error = "No migration registered from save schema version " + version + ".";
                    return false;
                }

                if (!migration(parsed, out SceneSaveDocument migrated, out string migrationError) ||
                    migrated == null || migrated.SchemaVersion <= version)
                {
                    error = "Save migration from version " + version + " failed: " +
                            (string.IsNullOrEmpty(migrationError) ? "no migrated document" : migrationError);
                    return false;
                }

                // Migrated documents are revalidated before being exposed.
                string payload = SceneSaveCodec.SerializePayload(migrated);
                if (!SceneSaveCodec.TryDeserialize(SerializeWithChecksum(payload), out migrated, out error))
                {
                    return false;
                }

                parsed = migrated;
            }

            document = parsed;
            result.Migrated = originalVersion != parsed.SchemaVersion;
            result.MigratedFromVersion = result.Migrated ? originalVersion : 0;
            error = string.Empty;
            return true;
        }

        /// <summary>
        /// Serializes the with checksum using the specified payload
        /// </summary>
        /// <param name="payload">The payload</param>
        /// <returns>The string</returns>
        private static string SerializeWithChecksum(string payload)
        {
            string checksum = SceneSaveCodec.ComputeChecksum(payload);
            StringBuilder builder = new StringBuilder(payload.Length + 128);
            builder.Append("{\"Checksum\":\"");
            builder.Append(checksum);
            builder.Append("\",\"Payload\":\"");
            string safe = payload.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n")
                .Replace("\r", "\\r").Replace("\t", "\\t");
            builder.Append(safe);
            builder.Append("\"}");
            return builder.ToString();
        }

        /// <summary>Sanitizes a slot name so it cannot escape the storage directory.</summary>
        public static string SanitizeSlot(string slot)
        {
            if (string.IsNullOrWhiteSpace(slot))
            {
                return "slot";
            }

            char[] invalid = Path.GetInvalidFileNameChars();
            StringBuilder builder = new StringBuilder(slot.Length);
            for (int i = 0; i < slot.Length; i++)
            {
                char c = slot[i];
                bool bad = c == '/' || c == '\\' || c == ':' || c == '.' && (i == 0 || i == slot.Length - 1);
                for (int j = 0; j < invalid.Length && !bad; j++)
                {
                    if (c == invalid[j])
                    {
                        bad = true;
                    }
                }

                builder.Append(bad ? '_' : c);
            }

            return builder.ToString().Trim();
        }
    }

    /// <summary>Capture/restore context passed to save participants with typed field accessors.</summary>
    public sealed class SceneSaveContext
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="SceneSaveContext"/> class
        /// </summary>
        /// <param name="scene">The scene</param>
        /// <param name="runtime">The runtime</param>
        /// <param name="fields">The fields</param>
        internal SceneSaveContext(SceneDocument scene, SceneRuntime runtime, Dictionary<string, SceneSaveValue> fields)
        {
            Scene = scene;
            Runtime = runtime;
            Fields = fields;
        }

        /// <summary>Gets the scene snapshot.</summary>
        public SceneDocument Scene { get; }

        /// <summary>Gets the runtime associated with the scene, when restoring or capturing play state.</summary>
        public SceneRuntime Runtime { get; }

        /// <summary>Gets the backing field dictionary.</summary>
        public Dictionary<string, SceneSaveValue> Fields { get; }

        /// <summary>Stores a string field.</summary>
        public void SetString(string key, string value) => Fields[key] = SceneSaveValue.String(value);

        /// <summary>Stores an integer field.</summary>
        public void SetInt(string key, int value) => Fields[key] = SceneSaveValue.Int(value);

        /// <summary>Stores a float field.</summary>
        public void SetFloat(string key, float value) => Fields[key] = SceneSaveValue.Float(value);

        /// <summary>Stores a boolean field.</summary>
        public void SetBool(string key, bool value) => Fields[key] = SceneSaveValue.Bool(value);

        /// <summary>Returns whether the field exists.</summary>
        public bool Has(string key) => Fields.ContainsKey(key);

        /// <summary>Reads a string field or fallback.</summary>
        public string GetString(string key, string fallback = "") =>
            Fields.TryGetValue(key, out SceneSaveValue value) ? value.AsString(fallback) : fallback;

        /// <summary>Reads an integer field or fallback.</summary>
        public int GetInt(string key, int fallback = 0) =>
            Fields.TryGetValue(key, out SceneSaveValue value) ? value.AsInt(fallback) : fallback;

        /// <summary>Reads a float field or fallback.</summary>
        public float GetFloat(string key, float fallback = 0f) =>
            Fields.TryGetValue(key, out SceneSaveValue value) ? value.AsFloat(fallback) : fallback;

        /// <summary>Reads a boolean field or fallback.</summary>
        public bool GetBool(string key, bool fallback = false) =>
            Fields.TryGetValue(key, out SceneSaveValue value) ? value.AsBool(fallback) : fallback;
    }

    /// <summary>Opt-in runtime participant that persists selected typed fields.</summary>
    public interface ISceneSaveParticipant
    {
        /// <summary>Gets the stable participant type identifier.</summary>
        string TypeId { get; }

        /// <summary>Gets the participant data version.</summary>
        int Version { get; }

        /// <summary>Captures selected state into the context.</summary>
        void Capture(SceneSaveContext context);

        /// <summary>Restores selected state from the context.</summary>
        void Restore(SceneSaveContext context);
    }

    /// <summary>Outcome of restoring a save document into a fresh scene runtime.</summary>
    public sealed class SceneRestoreResult
    {
        /// <summary>Gets or sets whether restoration succeeded.</summary>
        public bool Succeeded { get; set; }

        /// <summary>Gets or sets the diagnostic message.</summary>
        public string Message { get; set; } = string.Empty;

        /// <summary>Gets the restored scene or null.</summary>
        public SceneDocument Scene { get; set; }

        /// <summary>Gets the restored runtime or null; dispose when done.</summary>
        public SceneRuntime Runtime { get; set; }

        /// <summary>Gets diagnostics emitted while resolving participants.</summary>
        public List<string> Diagnostics { get; } = new List<string>();
    }

    /// <summary>Captures and restores complete runtime snapshots with opt-in typed participants.</summary>
    public sealed class SceneSaveSystem
    {
        /// <summary>
        /// The ordinal
        /// </summary>
        private readonly Dictionary<string, ISceneSaveParticipant> _participants =
            new Dictionary<string, ISceneSaveParticipant>(StringComparer.Ordinal);

        /// <summary>Registers or replaces a participant by its stable type id.</summary>
        public void Register(ISceneSaveParticipant participant)
        {
            if (participant == null || string.IsNullOrWhiteSpace(participant.TypeId))
            {
                throw new ArgumentException("Participant requires a non-empty TypeId.", nameof(participant));
            }

            _participants[participant.TypeId] = participant;
        }

        /// <summary>Removes a participant registration.</summary>
        public bool Unregister(string typeId) => !string.IsNullOrEmpty(typeId) && _participants.Remove(typeId);

        /// <summary>Captures a complete save document from a live runtime and registered participants.</summary>
        public SceneSaveDocument Capture(string slot, SceneRuntime runtime, float playtimeSeconds,
            string savedAtUtc = null)
        {
            if (runtime == null)
            {
                throw new ArgumentNullException(nameof(runtime));
            }

            SceneSaveDocument document = new SceneSaveDocument
            {
                Slot = string.IsNullOrWhiteSpace(slot) ? "slot" : slot,
                SavedAtUtc = string.IsNullOrEmpty(savedAtUtc)
                    ? DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture)
                    : savedAtUtc,
                PlaytimeSeconds = EngineMathF.Max(0f, playtimeSeconds),
                SceneName = runtime.Scene.Name,
                SceneJson = SceneDocumentCodec.Serialize(runtime.Scene)
            };

            foreach (ISceneSaveParticipant participant in _participants.Values)
            {
                SceneSaveParticipantRecord record = new SceneSaveParticipantRecord
                {
                    TypeId = participant.TypeId,
                    Version = participant.Version
                };
                SceneSaveContext context = new SceneSaveContext(runtime.Scene, runtime, record.Fields);
                participant.Capture(context);
                document.Participants.Add(record);
            }

            document.Participants.Sort((a, b) => string.CompareOrdinal(a.TypeId, b.TypeId));
            return document;
        }

        /// <summary>Validates and restores a save document into a fresh scene and runtime.</summary>
        public SceneRestoreResult Restore(SceneSaveDocument document)
        {
            SceneRestoreResult result = new SceneRestoreResult();
            if (document == null)
            {
                result.Message = "Save document is null.";
                return result;
            }

            if (document.SchemaVersion > SceneSaveDocument.CurrentSchemaVersion)
            {
                result.Message = "Save schema version is newer than supported.";
                return result;
            }

            if (!SceneDocumentCodec.TryDeserialize(document.SceneJson, out SceneDocument scene))
            {
                result.Message = "Saved scene snapshot is invalid or corrupted.";
                return result;
            }

            SceneRuntime runtime = null;
            try
            {
                runtime = new SceneRuntime(scene);
                for (int i = 0; i < document.Participants.Count; i++)
                {
                    SceneSaveParticipantRecord record = document.Participants[i];
                    if (!_participants.TryGetValue(record.TypeId, out ISceneSaveParticipant participant))
                    {
                        result.Diagnostics.Add("Participant not registered; state ignored: " + record.TypeId);
                        continue;
                    }

                    if (record.Version != participant.Version)
                    {
                        result.Diagnostics.Add("Participant version mismatch for " + record.TypeId + ": save=" +
                                               record.Version + " runtime=" + participant.Version);
                    }

                    SceneSaveContext context = new SceneSaveContext(scene, runtime, record.Fields);
                    participant.Restore(context);
                }
            }
            catch (Exception exception)
            {
                runtime?.Dispose();
                result.Message = "Failed to restore save state: " + exception.Message;
                return result;
            }

            result.Succeeded = true;
            result.Scene = scene;
            result.Runtime = runtime;
            result.Message = "Restored slot " + document.Slot + ".";
            return result;
        }
    }
}
