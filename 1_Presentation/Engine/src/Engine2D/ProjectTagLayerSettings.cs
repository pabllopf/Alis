using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.Json;

namespace Alis.App.Engine.Engine2D
{
    /// <summary>A project-defined logical layer name mapped to a layer index.</summary>
    public sealed class ProjectLayerEntry
    {
        /// <summary>Gets or sets the layer index (0-31).</summary>
        public int Index { get; set; }

        /// <summary>Gets or sets the user-defined layer name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Creates a copy of the layer entry.</summary>
        public ProjectLayerEntry Clone() => new ProjectLayerEntry { Index = Index, Name = Name };
    }

    /// <summary>
    ///     Project-wide tag and logical layer definitions used by the Inspector tag/layer pickers.
    ///     Built-in Unity-style tags and layer slots are always available; custom entries are
    ///     persisted in <c>project.tags-layers.json</c> by <see cref="ProjectTagLayerStore" />.
    /// </summary>
    public sealed class ProjectTagLayerSettings
    {
        /// <summary>Maximum supported tag/layer name length.</summary>
        public const int MaxNameLength = 32;

        /// <summary>Number of logical layer slots (0-31).</summary>
        public const int LayerCount = 32;

        /// <summary>First index offered when adding a new custom layer.</summary>
        public const int FirstCustomLayerIndex = 6;

        /// <summary>Gets or sets the settings schema version.</summary>
        public int SchemaVersion { get; set; } = 1;

        /// <summary>Gets or sets custom project tags, excluding built-ins.</summary>
        public List<string> Tags { get; set; } = new List<string>();

        /// <summary>Gets or sets custom project layers.</summary>
        public List<ProjectLayerEntry> Layers { get; set; } = new List<ProjectLayerEntry>();

        /// <summary>Built-in tags always available in the Inspector.</summary>
        private static readonly string[] BuiltInTags =
        {
            "Untagged", "Respawn", "Finish", "EditorOnly", "MainCamera", "Player", "GameController"
        };

        /// <summary>Returns a fresh normalized settings instance with built-in defaults only.</summary>
        public static ProjectTagLayerSettings CreateDefault()
        {
            ProjectTagLayerSettings settings = new ProjectTagLayerSettings();
            settings.Normalize();
            return settings;
        }

        /// <summary>Gets the built-in tag options in display order.</summary>
        public static IReadOnlyList<string> GetBuiltInTags() => BuiltInTags;

        /// <summary>Returns whether the supplied layer index is a reserved built-in slot.</summary>
        public static bool IsBuiltInLayer(int index)
        {
            return index == 0 || index == 1 || index == 2 || index == 4 || index == 5;
        }

        /// <summary>Returns the default display name for a logical layer index.</summary>
        public static string GetDefaultLayerName(int index)
        {
            switch (index)
            {
                case 0:
                    return "Default";
                case 1:
                    return "TransparentFX";
                case 2:
                    return "Ignore Raycast";
                case 4:
                    return "Water";
                case 5:
                    return "UI";
                default:
                    return "Layer " + index.ToString(CultureInfo.InvariantCulture);
            }
        }

        /// <summary>Returns all built-in tags followed by custom tags.</summary>
        public List<string> GetAllTags()
        {
            List<string> result = new List<string>(BuiltInTags.Length + (Tags != null ? Tags.Count : 0));
            for (int i = 0; i < BuiltInTags.Length; i++)
            {
                result.Add(BuiltInTags[i]);
            }

            if (Tags != null)
            {
                for (int i = 0; i < Tags.Count; i++)
                {
                    string tag = Tags[i];
                    if (!string.IsNullOrEmpty(tag) && !ContainsIgnoreCase(result, tag))
                    {
                        result.Add(tag);
                    }
                }
            }

            return result;
        }

        /// <summary>Returns the custom layer name stored at an index, or empty when not custom.</summary>
        public string GetCustomLayerName(int index)
        {
            if (Layers != null)
            {
                for (int i = 0; i < Layers.Count; i++)
                {
                    ProjectLayerEntry entry = Layers[i];
                    if (entry != null && entry.Index == index && !string.IsNullOrWhiteSpace(entry.Name))
                    {
                        return entry.Name.Trim();
                    }
                }
            }

            return string.Empty;
        }

        /// <summary>Returns the display name for a layer index, using custom or built-in names.</summary>
        public string GetLayerName(int index)
        {
            string custom = GetCustomLayerName(index);
            return !string.IsNullOrEmpty(custom) ? custom : GetDefaultLayerName(index);
        }

        /// <summary>Adds a custom tag or selects the existing matching built-in/custom tag.</summary>
        public bool TryAddTag(string rawName, out string tag, out string error)
        {
            error = string.Empty;
            tag = (rawName ?? string.Empty).Trim();
            if (tag.Length == 0)
            {
                error = "Tag name is required.";
                return false;
            }

            if (tag.Length > MaxNameLength)
            {
                error = "Tag name is too long.";
                return false;
            }

            List<string> all = GetAllTags();
            for (int i = 0; i < all.Count; i++)
            {
                if (string.Equals(all[i], tag, StringComparison.OrdinalIgnoreCase))
                {
                    tag = all[i];
                    return true;
                }
            }

            if (Tags == null)
            {
                Tags = new List<string>();
            }

            Tags.Add(tag);
            return true;
        }

        /// <summary>Adds a custom layer or selects an existing layer with the same name.</summary>
        public bool TryAddLayer(string rawName, out int index, out string error)
        {
            error = string.Empty;
            index = 0;
            string name = (rawName ?? string.Empty).Trim();
            if (name.Length == 0)
            {
                error = "Layer name is required.";
                return false;
            }

            if (name.Length > MaxNameLength)
            {
                error = "Layer name is too long.";
                return false;
            }

            for (int i = 0; i < LayerCount; i++)
            {
                if (string.Equals(GetLayerName(i), name, StringComparison.OrdinalIgnoreCase))
                {
                    index = i;
                    return true;
                }
            }

            int freeIndex = -1;
            for (int i = FirstCustomLayerIndex; i < LayerCount; i++)
            {
                if (IsBuiltInLayer(i) || !string.IsNullOrEmpty(GetCustomLayerName(i)))
                {
                    continue;
                }

                freeIndex = i;
                break;
            }

            if (freeIndex < 0 && !IsBuiltInLayer(3) && string.IsNullOrEmpty(GetCustomLayerName(3)))
            {
                freeIndex = 3;
            }

            if (freeIndex < 0)
            {
                error = "All 32 layers are already defined.";
                return false;
            }

            if (Layers == null)
            {
                Layers = new List<ProjectLayerEntry>();
            }

            Layers.Add(new ProjectLayerEntry { Index = freeIndex, Name = name });
            Layers.Sort((left, right) => left.Index.CompareTo(right.Index));
            index = freeIndex;
            return true;
        }

        /// <summary>Normalizes custom entries, removes duplicates and keeps supported bounds.</summary>
        public void Normalize()
        {
            if (SchemaVersion <= 0)
            {
                SchemaVersion = 1;
            }

            List<string> tags = new List<string>();
            for (int i = 0; i < BuiltInTags.Length; i++)
            {
                tags.Add(BuiltInTags[i]);
            }

            List<string> sourceTags = Tags ?? new List<string>();
            List<string> normalizedTags = new List<string>();
            for (int i = 0; i < sourceTags.Count; i++)
            {
                string tag = (sourceTags[i] ?? string.Empty).Trim();
                if (tag.Length == 0)
                {
                    continue;
                }

                if (tag.Length > MaxNameLength)
                {
                    tag = tag.Substring(0, MaxNameLength);
                }

                if (!ContainsIgnoreCase(tags, tag))
                {
                    tags.Add(tag);
                    normalizedTags.Add(tag);
                }
            }

            Tags = normalizedTags;

            List<ProjectLayerEntry> normalizedLayers = new List<ProjectLayerEntry>();
            HashSet<int> usedIndices = new HashSet<int>();
            HashSet<string> usedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < LayerCount; i++)
            {
                usedNames.Add(GetDefaultLayerName(i));
            }

            List<ProjectLayerEntry> sourceLayers = Layers ?? new List<ProjectLayerEntry>();
            for (int i = 0; i < sourceLayers.Count; i++)
            {
                ProjectLayerEntry entry = sourceLayers[i];
                if (entry == null || entry.Index < 0 || entry.Index >= LayerCount || IsBuiltInLayer(entry.Index))
                {
                    continue;
                }

                string name = (entry.Name ?? string.Empty).Trim();
                if (name.Length == 0 || usedIndices.Contains(entry.Index))
                {
                    continue;
                }

                if (name.Length > MaxNameLength)
                {
                    name = name.Substring(0, MaxNameLength);
                }

                if (usedNames.Contains(name))
                {
                    continue;
                }

                usedIndices.Add(entry.Index);
                usedNames.Add(name);
                normalizedLayers.Add(new ProjectLayerEntry { Index = entry.Index, Name = name });
            }

            normalizedLayers.Sort((left, right) => left.Index.CompareTo(right.Index));
            Layers = normalizedLayers;
        }

        /// <summary>Creates a normalized deep copy.</summary>
        public ProjectTagLayerSettings Clone()
        {
            ProjectTagLayerSettings clone = new ProjectTagLayerSettings
            {
                SchemaVersion = SchemaVersion,
                Tags = new List<string>(Tags ?? new List<string>()),
                Layers = new List<ProjectLayerEntry>()
            };
            if (Layers != null)
            {
                for (int i = 0; i < Layers.Count; i++)
                {
                    if (Layers[i] != null)
                    {
                        clone.Layers.Add(Layers[i].Clone());
                    }
                }
            }

            clone.Normalize();
            return clone;
        }

        /// <summary>
        /// Containses the ignore case using the specified values
        /// </summary>
        /// <param name="values">The values</param>
        /// <param name="candidate">The candidate</param>
        /// <returns>The bool</returns>
        private static bool ContainsIgnoreCase(List<string> values, string candidate)
        {
            for (int i = 0; i < values.Count; i++)
            {
                if (string.Equals(values[i], candidate, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }
    }

    /// <summary>AOT-safe deterministic JSON codec for <see cref="ProjectTagLayerSettings" />.</summary>
    public static class ProjectTagLayerCodec
    {
        /// <summary>Serializes project tags and layers to deterministic JSON.</summary>
        public static string Serialize(ProjectTagLayerSettings settings)
        {
            ProjectTagLayerSettings normalized = settings != null ? settings.Clone() : ProjectTagLayerSettings.CreateDefault();
            StringBuilder builder = new StringBuilder(256);
            builder.Append("{\n");
            builder.Append("  \"schemaVersion\": ").Append(normalized.SchemaVersion.ToString(CultureInfo.InvariantCulture)).Append(",\n");
            builder.Append("  \"tags\": [");
            for (int i = 0; i < normalized.Tags.Count; i++)
            {
                if (i > 0)
                {
                    builder.Append(", ");
                }

                builder.Append('"').Append(Escape(normalized.Tags[i])).Append('"');
            }

            builder.Append("],\n  \"layers\": [");
            for (int i = 0; i < normalized.Layers.Count; i++)
            {
                if (i > 0)
                {
                    builder.Append(',');
                }

                ProjectLayerEntry entry = normalized.Layers[i];
                builder.Append("\n    { \"index\": ").Append(entry.Index.ToString(CultureInfo.InvariantCulture))
                    .Append(", \"name\": \"").Append(Escape(entry.Name)).Append("\" }");
            }

            if (normalized.Layers.Count > 0)
            {
                builder.Append("\n  ");
            }

            builder.Append("]\n}\n");
            return builder.ToString();
        }

        /// <summary>Parses and normalizes project tag/layer JSON.</summary>
        public static bool TryDeserialize(string json, out ProjectTagLayerSettings settings, out string error)
        {
            settings = null;
            error = string.Empty;
            if (string.IsNullOrWhiteSpace(json))
            {
                error = "Tag and layer settings JSON is empty.";
                return false;
            }

            try
            {
                using JsonDocument document = JsonDocument.Parse(json);
                if (document.RootElement.ValueKind != JsonValueKind.Object)
                {
                    error = "Tag and layer settings root must be an object.";
                    return false;
                }

                int schemaVersion = 1;
                if (document.RootElement.TryGetProperty("schemaVersion", out JsonElement schemaElement) &&
                    schemaElement.ValueKind == JsonValueKind.Number && schemaElement.TryGetInt32(out int parsedVersion))
                {
                    schemaVersion = parsedVersion;
                }

                if (schemaVersion > 1)
                {
                    error = "Tag and layer settings schema version " + schemaVersion.ToString(CultureInfo.InvariantCulture) +
                            " is newer than supported 1.";
                    return false;
                }

                ProjectTagLayerSettings result = new ProjectTagLayerSettings { SchemaVersion = Math.Max(1, schemaVersion) };
                if (document.RootElement.TryGetProperty("tags", out JsonElement tagsElement) &&
                    tagsElement.ValueKind == JsonValueKind.Array)
                {
                    foreach (JsonElement tagElement in tagsElement.EnumerateArray())
                    {
                        if (tagElement.ValueKind == JsonValueKind.String)
                        {
                            result.Tags.Add(tagElement.GetString() ?? string.Empty);
                        }
                    }
                }

                if (document.RootElement.TryGetProperty("layers", out JsonElement layersElement) &&
                    layersElement.ValueKind == JsonValueKind.Array)
                {
                    foreach (JsonElement layerElement in layersElement.EnumerateArray())
                    {
                        if (layerElement.ValueKind != JsonValueKind.Object)
                        {
                            continue;
                        }

                        if (layerElement.TryGetProperty("index", out JsonElement indexElement) &&
                            indexElement.ValueKind == JsonValueKind.Number &&
                            indexElement.TryGetInt32(out int index) &&
                            layerElement.TryGetProperty("name", out JsonElement nameElement) &&
                            nameElement.ValueKind == JsonValueKind.String)
                        {
                            result.Layers.Add(new ProjectLayerEntry
                            {
                                Index = index,
                                Name = nameElement.GetString() ?? string.Empty
                            });
                        }
                    }
                }

                result.Normalize();
                settings = result;
                return true;
            }
            catch (Exception exception)
            {
                error = "Could not parse tag and layer settings: " + exception.Message;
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
                else if (c == '\n')
                {
                    builder.Append("\\n");
                }
                else if (c == '\r')
                {
                    builder.Append("\\r");
                }
                else if (c == '\t')
                {
                    builder.Append("\\t");
                }
                else
                {
                    builder.Append(c);
                }
            }

            return builder.ToString();
        }
    }

    /// <summary>
    ///     Reads and writes <c>project.tags-layers.json</c> in the active project folder. Browser
    ///     hosts persist the same document through the Engine2D storage bridge.
    /// </summary>
    public static class ProjectTagLayerStore
    {
        /// <summary>Project-relative settings file name.</summary>
        public const string FileName = "project.tags-layers.json";

        /// <summary>
        /// The browser prefix
        /// </summary>
        private const string BrowserPrefix = "project.tags-layers.";
        /// <summary>
        /// The utf encoding
        /// </summary>
        private static readonly UTF8Encoding Utf8NoBom = new UTF8Encoding(false);

        /// <summary>Resolves the settings file path on disk.</summary>
        public static string GetSettingsPath(string projectRoot)
        {
            return System.IO.Path.Combine(ResolveProjectRoot(projectRoot), FileName);
        }

        /// <summary>Loads settings or returns normalized defaults when missing or invalid.</summary>
        public static ProjectTagLayerSettings Load(string projectRoot)
        {
            return TryLoad(projectRoot, out ProjectTagLayerSettings settings, out _)
                ? settings
                : ProjectTagLayerSettings.CreateDefault();
        }

        /// <summary>Loads project tag/layer settings from disk or browser storage.</summary>
        public static bool TryLoad(string projectRoot, out ProjectTagLayerSettings settings, out string error)
        {
            settings = ProjectTagLayerSettings.CreateDefault();
            error = string.Empty;
            string json;
            if (Engine2DPlatform.IsBrowser())
            {
                json = Engine2DPlatform.StorageGet(GetBrowserKey(projectRoot));
                if (json == null)
                {
                    error = "Project tag/layer settings not found in browser storage.";
                    return false;
                }
            }
            else
            {
                try
                {
                    string path = GetSettingsPath(projectRoot);
                    if (!System.IO.File.Exists(path))
                    {
                        error = "Project tag/layer settings not found: " + path;
                        return false;
                    }

                    json = System.IO.File.ReadAllText(path, Encoding.UTF8);
                }
                catch (Exception exception)
                {
                    error = "Could not read project tag/layer settings: " + exception.Message;
                    return false;
                }
            }

            if (!ProjectTagLayerCodec.TryDeserialize(json, out ProjectTagLayerSettings parsed, out error))
            {
                return false;
            }

            settings = parsed;
            return true;
        }

        /// <summary>Persists project tag/layer settings to disk or browser storage.</summary>
        public static bool Save(string projectRoot, ProjectTagLayerSettings settings, out string error)
        {
            error = string.Empty;
            if (settings == null)
            {
                error = "Project tag/layer settings are null.";
                return false;
            }

            string json = ProjectTagLayerCodec.Serialize(settings);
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
                string directory = System.IO.Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(directory))
                {
                    System.IO.Directory.CreateDirectory(directory);
                }

                Alis.App.Engine.Core.AtomicFile.WriteAllText(path, json, Utf8NoBom);
                return true;
            }
            catch (Exception exception)
            {
                error = "Could not save project tag/layer settings: " + exception.Message;
                return false;
            }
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
                return System.IO.Path.Combine(System.IO.Path.GetTempPath(), "AlisEngine", "Project");
            }

            return projectRoot;
        }
    }
}
