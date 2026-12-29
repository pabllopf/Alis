using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Alis.App.Engine.Engine2D;

namespace Alis.App.Engine.Extensions
{
    /// <summary>
    ///     Persisted selection of optional extensions for one project. The project file stores the
    ///     complete effective set of enabled extension identifiers.
    /// </summary>
    public sealed class ProjectExtensionSettings
    {
        /// <summary>Gets or sets the settings schema version.</summary>
        public int SchemaVersion { get; set; } = 1;

        /// <summary>Gets or sets the enabled extension identifiers.</summary>
        public List<string> EnabledIds { get; set; } = new List<string>();

        /// <summary>Creates settings containing the catalog defaults for a new project.</summary>
        public static ProjectExtensionSettings CreateDefault()
        {
            ProjectExtensionSettings settings = new ProjectExtensionSettings();
            settings.ResetToDefaults();
            return settings;
        }

        /// <summary>Returns whether an extension is enabled; required extensions are always enabled.</summary>
        public bool IsEnabled(string extensionId)
        {
            EngineExtensionDefinition definition = EngineExtensionCatalog.Find(extensionId);
            if (definition == null)
            {
                return false;
            }

            if (definition.Required)
            {
                return true;
            }

            for (int i = 0; i < EnabledIds.Count; i++)
            {
                if (string.Equals(EnabledIds[i], definition.Id, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Enables or disables one optional extension. Required extensions stay enabled.</summary>
        public bool SetEnabled(string extensionId, bool enabled)
        {
            EngineExtensionDefinition definition = EngineExtensionCatalog.Find(extensionId);
            if (definition == null)
            {
                return false;
            }

            if (definition.Required)
            {
                EnsureId(definition.Id);
                Normalize();
                return true;
            }

            EnabledIds.RemoveAll(id => string.Equals(id, definition.Id, StringComparison.OrdinalIgnoreCase));
            if (enabled)
            {
                EnabledIds.Add(definition.Id);
            }

            Normalize();
            return true;
        }

        /// <summary>Enables every known extension, including optional modules.</summary>
        public void EnableAll()
        {
            EnabledIds.Clear();
            IReadOnlyList<EngineExtensionDefinition> all = EngineExtensionCatalog.All;
            for (int i = 0; i < all.Count; i++)
            {
                EnabledIds.Add(all[i].Id);
            }

            Normalize();
        }

        /// <summary>Restores the catalog default selection for a new project.</summary>
        public void ResetToDefaults()
        {
            EnabledIds.Clear();
            HashSet<string> defaults = EngineExtensionCatalog.GetDefaultEnabledIds();
            foreach (string id in defaults)
            {
                EnabledIds.Add(id);
            }

            Normalize();
        }

        /// <summary>Keeps only the mandatory extensions and disables every optional module.</summary>
        public void DisableOptional()
        {
            EnabledIds.Clear();
            IReadOnlyList<EngineExtensionDefinition> all = EngineExtensionCatalog.All;
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i].Required)
                {
                    EnabledIds.Add(all[i].Id);
                }
            }

            Normalize();
        }

        /// <summary>Removes unknown identifiers, forces required extensions and sorts the selection.</summary>
        public void Normalize()
        {
            if (SchemaVersion <= 0)
            {
                SchemaVersion = 1;
            }

            EnabledIds = EngineExtensionCatalog.GetEnabledIdList(EnabledIds ?? new List<string>());
        }

        /// <summary>Creates a normalized deep copy.</summary>
        public ProjectExtensionSettings Clone()
        {
            ProjectExtensionSettings clone = new ProjectExtensionSettings
            {
                SchemaVersion = SchemaVersion,
                EnabledIds = new List<string>(EnabledIds ?? new List<string>())
            };
            clone.Normalize();
            return clone;
        }

        /// <summary>
        /// Ensures the id using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        private void EnsureId(string id)
        {
            for (int i = 0; i < EnabledIds.Count; i++)
            {
                if (string.Equals(EnabledIds[i], id, StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }
            }

            EnabledIds.Add(id);
        }
    }

    /// <summary>Deterministic JSON codec for project extension settings.</summary>
    public static class ProjectExtensionCodec
    {
        /// <summary>Serializes project extension settings to deterministic JSON.</summary>
        public static string Serialize(ProjectExtensionSettings settings)
        {
            ProjectExtensionSettings normalized = (settings ?? ProjectExtensionSettings.CreateDefault()).Clone();
            StringBuilder builder = new StringBuilder(256);
            builder.Append("{\n");
            builder.Append("  \"schemaVersion\": ").Append(normalized.SchemaVersion.ToString(CultureInfo.InvariantCulture)).Append(",\n");
            builder.Append("  \"enabled\": [");
            for (int i = 0; i < normalized.EnabledIds.Count; i++)
            {
                if (i > 0)
                {
                    builder.Append(", ");
                }

                builder.Append('"').Append(Escape(normalized.EnabledIds[i])).Append('"');
            }

            builder.Append("]\n}\n");
            return builder.ToString();
        }

        /// <summary>Parses and normalizes project extension settings JSON.</summary>
        public static bool TryDeserialize(string json, out ProjectExtensionSettings settings, out string error)
        {
            settings = null;
            error = string.Empty;
            if (string.IsNullOrWhiteSpace(json))
            {
                error = "Extension settings JSON is empty.";
                return false;
            }

            try
            {
                int index = 0;
                SkipWhitespace(json, ref index);
                Expect(json, '{', ref index);
                int schemaVersion = 1;
                bool hasEnabled = false;
                List<string> enabled = new List<string>();
                SkipWhitespace(json, ref index);
                if (index < json.Length && json[index] == '}')
                {
                    index++;
                }
                else
                {
                    while (index < json.Length)
                    {
                        string key = ReadString(json, ref index);
                        SkipWhitespace(json, ref index);
                        Expect(json, ':', ref index);
                        SkipWhitespace(json, ref index);
                        if (string.Equals(key, "schemaVersion", StringComparison.OrdinalIgnoreCase))
                        {
                            string value = ReadPrimitive(json, ref index);
                            if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out schemaVersion) ||
                                schemaVersion <= 0)
                            {
                                error = "Invalid schemaVersion value.";
                                return false;
                            }
                        }
                        else if (string.Equals(key, "enabled", StringComparison.OrdinalIgnoreCase))
                        {
                            enabled = ReadStringArray(json, ref index);
                            hasEnabled = true;
                        }
                        else
                        {
                            SkipValue(json, ref index);
                        }

                        SkipWhitespace(json, ref index);
                        if (index < json.Length && json[index] == ',')
                        {
                            index++;
                            SkipWhitespace(json, ref index);
                            continue;
                        }

                        Expect(json, '}', ref index);
                        break;
                    }
                }

                SkipWhitespace(json, ref index);
                if (index != json.Length)
                {
                    error = "Unexpected trailing content in extension settings JSON.";
                    return false;
                }

                if (schemaVersion > 1)
                {
                    error = "Extension settings schema version " + schemaVersion.ToString(CultureInfo.InvariantCulture) +
                            " is newer than supported 1.";
                    return false;
                }

                ProjectExtensionSettings result = new ProjectExtensionSettings
                {
                    SchemaVersion = schemaVersion,
                    EnabledIds = hasEnabled ? enabled : new List<string>()
                };
                if (!hasEnabled)
                {
                    result.ResetToDefaults();
                }
                else
                {
                    result.Normalize();
                }

                settings = result;
                return true;
            }
            catch (Exception exception)
            {
                error = "Could not parse extension settings: " + exception.Message;
                return false;
            }
        }

        /// <summary>
        /// Escapes the value
        /// </summary>
        /// <param name="value">The value</param>
        /// <returns>The string</returns>
        private static string Escape(string value)
        {
            string source = value ?? string.Empty;
            StringBuilder builder = new StringBuilder(source.Length);
            for (int i = 0; i < source.Length; i++)
            {
                char c = source[i];
                if (c == '"' || c == '\\')
                {
                    builder.Append('\\').Append(c);
                }
                else
                {
                    builder.Append(c);
                }
            }

            return builder.ToString();
        }

        /// <summary>
        /// Reads the string array using the specified json
        /// </summary>
        /// <param name="json">The json</param>
        /// <param name="index">The index</param>
        /// <exception cref="FormatException">Unterminated enabled array.</exception>
        /// <returns>A list of string</returns>
        private static List<string> ReadStringArray(string json, ref int index)
        {
            List<string> values = new List<string>();
            Expect(json, '[', ref index);
            SkipWhitespace(json, ref index);
            if (index < json.Length && json[index] == ']')
            {
                index++;
                return values;
            }

            while (index < json.Length)
            {
                SkipWhitespace(json, ref index);
                values.Add(ReadString(json, ref index));
                SkipWhitespace(json, ref index);
                if (index < json.Length && json[index] == ',')
                {
                    index++;
                    continue;
                }

                Expect(json, ']', ref index);
                return values;
            }

            throw new FormatException("Unterminated enabled array.");
        }

        /// <summary>
        /// Reads the string using the specified json
        /// </summary>
        /// <param name="json">The json</param>
        /// <param name="index">The index</param>
        /// <exception cref="FormatException">Unterminated JSON string.</exception>
        /// <returns>The string</returns>
        private static string ReadString(string json, ref int index)
        {
            Expect(json, '"', ref index);
            StringBuilder builder = new StringBuilder();
            while (index < json.Length)
            {
                char c = json[index++];
                if (c == '"')
                {
                    return builder.ToString();
                }

                if (c == '\\' && index < json.Length)
                {
                    char escaped = json[index++];
                    builder.Append(escaped switch
                    {
                        'n' => '\n',
                        'r' => '\r',
                        't' => '\t',
                        _ => escaped
                    });
                }
                else
                {
                    builder.Append(c);
                }
            }

            throw new FormatException("Unterminated JSON string.");
        }

        /// <summary>
        /// Reads the primitive using the specified json
        /// </summary>
        /// <param name="json">The json</param>
        /// <param name="index">The index</param>
        /// <exception cref="FormatException">Expected a JSON value.</exception>
        /// <returns>The string</returns>
        private static string ReadPrimitive(string json, ref int index)
        {
            int start = index;
            while (index < json.Length && json[index] != ',' && json[index] != '}' && !char.IsWhiteSpace(json[index]))
            {
                index++;
            }

            if (index == start)
            {
                throw new FormatException("Expected a JSON value.");
            }

            return json.Substring(start, index - start);
        }

        /// <summary>
        /// Skips the value using the specified json
        /// </summary>
        /// <param name="json">The json</param>
        /// <param name="index">The index</param>
        /// <exception cref="FormatException">Unexpected end of JSON.</exception>
        /// <exception cref="FormatException">Unterminated JSON value.</exception>
        private static void SkipValue(string json, ref int index)
        {
            SkipWhitespace(json, ref index);
            if (index >= json.Length)
            {
                throw new FormatException("Unexpected end of JSON.");
            }

            if (json[index] == '"')
            {
                ReadString(json, ref index);
                return;
            }

            if (json[index] == '[' || json[index] == '{')
            {
                int depth = 0;
                bool inString = false;
                while (index < json.Length)
                {
                    char c = json[index++];
                    if (c == '"' && (index < 2 || json[index - 2] != '\\'))
                    {
                        inString = !inString;
                    }

                    if (inString)
                    {
                        continue;
                    }

                    if (c == '[' || c == '{')
                    {
                        depth++;
                    }
                    else if (c == ']' || c == '}')
                    {
                        depth--;
                        if (depth == 0)
                        {
                            return;
                        }
                    }
                }

                throw new FormatException("Unterminated JSON value.");
            }

            ReadPrimitive(json, ref index);
        }

        /// <summary>
        /// Skips the whitespace using the specified json
        /// </summary>
        /// <param name="json">The json</param>
        /// <param name="index">The index</param>
        private static void SkipWhitespace(string json, ref int index)
        {
            while (index < json.Length && char.IsWhiteSpace(json[index]))
            {
                index++;
            }
        }

        /// <summary>
        /// Expects the json
        /// </summary>
        /// <param name="json">The json</param>
        /// <param name="expected">The expected</param>
        /// <param name="index">The index</param>
        /// <exception cref="FormatException"></exception>
        private static void Expect(string json, char expected, ref int index)
        {
            if (index >= json.Length || json[index] != expected)
            {
                throw new FormatException("Expected '" + expected + "' at position " + index.ToString(CultureInfo.InvariantCulture) + ".");
            }

            index++;
        }
    }

    /// <summary>
    ///     Reads and writes <c>project.extensions.json</c> in the active project folder. Browser
    ///     hosts persist the same document through the Engine2D storage bridge.
    /// </summary>
    public static class ProjectExtensionStore
    {
        /// <summary>Project-relative settings file name.</summary>
        public const string FileName = "project.extensions.json";

        /// <summary>
        /// The browser prefix
        /// </summary>
        private const string BrowserPrefix = "project.extensions.";
        /// <summary>
        /// The utf encoding
        /// </summary>
        private static readonly UTF8Encoding Utf8NoBom = new UTF8Encoding(false);

        /// <summary>Resolves the project settings file path on disk.</summary>
        public static string GetSettingsPath(string projectRoot)
        {
            return Path.Combine(ResolveProjectRoot(projectRoot), FileName);
        }

        /// <summary>Loads settings or returns normalized catalog defaults when no file exists.</summary>
        public static ProjectExtensionSettings Load(string projectRoot)
        {
            if (TryLoad(projectRoot, out ProjectExtensionSettings settings, out _))
            {
                return settings;
            }

            return ProjectExtensionSettings.CreateDefault();
        }

        /// <summary>Loads project extension settings from disk or browser storage.</summary>
        public static bool TryLoad(string projectRoot, out ProjectExtensionSettings settings, out string error)
        {
            settings = ProjectExtensionSettings.CreateDefault();
            error = string.Empty;
            string json;
            if (Engine2DPlatform.IsBrowser())
            {
                json = Engine2DPlatform.StorageGet(GetBrowserKey(projectRoot));
                if (json == null)
                {
                    error = "Project extension settings not found in browser storage.";
                    return false;
                }
            }
            else
            {
                try
                {
                    string path = GetSettingsPath(projectRoot);
                    if (!File.Exists(path))
                    {
                        error = "Project extension settings not found: " + path;
                        return false;
                    }

                    json = File.ReadAllText(path, Encoding.UTF8);
                }
                catch (Exception exception)
                {
                    error = "Could not read project extension settings: " + exception.Message;
                    return false;
                }
            }

            if (!ProjectExtensionCodec.TryDeserialize(json, out ProjectExtensionSettings parsed, out error))
            {
                settings = ProjectExtensionSettings.CreateDefault();
                return false;
            }

            settings = parsed;
            return true;
        }

        /// <summary>Persists project extension settings to disk or browser storage.</summary>
        public static bool Save(string projectRoot, ProjectExtensionSettings settings, out string error)
        {
            error = string.Empty;
            if (settings == null)
            {
                error = "Project extension settings are null.";
                return false;
            }

            string json = ProjectExtensionCodec.Serialize(settings);
            if (Engine2DPlatform.IsBrowser())
            {
                if (!Engine2DPlatform.StorageSet(GetBrowserKey(projectRoot), json))
                {
                    error = "Browser storage is unavailable.";
                    return false;
                }

                return true;
            }

            try
            {
                string path = GetSettingsPath(projectRoot);
                string directory = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                Alis.App.Engine.Core.AtomicFile.WriteAllText(path, json, Utf8NoBom);
                return true;
            }
            catch (Exception exception)
            {
                error = "Could not save project extension settings: " + exception.Message;
                return false;
            }
        }

        /// <summary>Enables or disables one extension in the supplied project settings file.</summary>
        public static bool SetEnabled(string projectRoot, string extensionId, bool enabled, out string error)
        {
            error = string.Empty;
            EngineExtensionDefinition definition = EngineExtensionCatalog.Find(extensionId);
            if (definition == null)
            {
                error = "Unknown extension: " + extensionId;
                return false;
            }

            if (definition.Required && !enabled)
            {
                error = definition.DisplayName + " is required by the engine.";
                return false;
            }

            ProjectExtensionSettings settings = Load(projectRoot);
            settings.SetEnabled(definition.Id, enabled);
            return Save(projectRoot, settings, out error);
        }

        /// <summary>Enables every extension for the supplied project.</summary>
        public static bool EnableAll(string projectRoot, out string error)
        {
            ProjectExtensionSettings settings = Load(projectRoot);
            settings.EnableAll();
            return Save(projectRoot, settings, out error);
        }

        /// <summary>Restores default extension selection for the supplied project.</summary>
        public static bool ResetToDefaults(string projectRoot, out string error)
        {
            ProjectExtensionSettings settings = ProjectExtensionSettings.CreateDefault();
            return Save(projectRoot, settings, out error);
        }

        /// <summary>Disables every optional extension, keeping only mandatory engine modules.</summary>
        public static bool DisableOptional(string projectRoot, out string error)
        {
            ProjectExtensionSettings settings = Load(projectRoot);
            settings.DisableOptional();
            return Save(projectRoot, settings, out error);
        }

        /// <summary>Returns the number of extensions enabled for the supplied project.</summary>
        public static int CountEnabled(string projectRoot)
        {
            return Load(projectRoot).EnabledIds.Count;
        }

        /// <summary>Resolves browser storage keys without colliding between projects.</summary>
        public static string GetBrowserKey(string projectRoot)
        {
            string scope = string.IsNullOrWhiteSpace(projectRoot)
                ? "default"
                : projectRoot.Trim().Trim('/').Replace('\\', '/').Replace('/', '_');
            if (scope.Length > 120)
            {
                scope = scope.Substring(scope.Length - 120);
            }

            return BrowserPrefix + scope;
        }

        /// <summary>
        /// Resolves the project root using the specified project root
        /// </summary>
        /// <param name="projectRoot">The project root</param>
        /// <returns>The project root</returns>
        private static string ResolveProjectRoot(string projectRoot)
        {
            if (string.IsNullOrWhiteSpace(projectRoot) ||
                projectRoot.StartsWith("/alis/", StringComparison.Ordinal))
            {
                return Path.Combine(Path.GetTempPath(), "AlisEngine", "Project");
            }

            return projectRoot;
        }
    }
}
