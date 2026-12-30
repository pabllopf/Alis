using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;
using Alis.App.Engine.Engine2D;

namespace Alis.App.Engine.Editor
{
    /// <summary>Persisted ordering, section membership and visibility of sidebar tool windows.</summary>
    public sealed class EditorToolWindowLayoutState
    {
        /// <summary>Gets or sets whether sidebar buttons display tool window names.</summary>
        public bool ShowToolWindowNames { get; set; }

        /// <summary>Gets or sets left-sidebar top section identifiers in order.</summary>
        public List<string> LeftTop { get; set; } = new List<string>();

        /// <summary>Gets or sets left-sidebar bottom section identifiers in order.</summary>
        public List<string> LeftBottom { get; set; } = new List<string>();

        /// <summary>Gets or sets right-sidebar top section identifiers in order.</summary>
        public List<string> RightTop { get; set; } = new List<string>();

        /// <summary>Gets or sets right-sidebar bottom section identifiers in order.</summary>
        public List<string> RightBottom { get; set; } = new List<string>();

        /// <summary>Gets or sets identifiers of hidden tool windows.</summary>
        public List<string> Hidden { get; set; } = new List<string>();

        /// <summary>Gets or sets identifiers whose sidebar buttons were explicitly removed.</summary>
        public List<string> SidebarHidden { get; set; } = new List<string>();

        /// <summary>Creates a deep copy.</summary>
        public EditorToolWindowLayoutState Clone() => new EditorToolWindowLayoutState
        {
            ShowToolWindowNames = ShowToolWindowNames,
            LeftTop = new List<string>(LeftTop ?? new List<string>()),
            LeftBottom = new List<string>(LeftBottom ?? new List<string>()),
            RightTop = new List<string>(RightTop ?? new List<string>()),
            RightBottom = new List<string>(RightBottom ?? new List<string>()),
            Hidden = new List<string>(Hidden ?? new List<string>()),
            SidebarHidden = new List<string>(SidebarHidden ?? new List<string>())
        };
    }

    /// <summary>Project-scoped editor layout: selected preset, ImGui docking ini and sidebar state.</summary>
    public sealed class ProjectLayoutSettings
    {
        /// <summary>Gets or sets the settings schema version.</summary>
        public int SchemaVersion { get; set; } = 1;

        /// <summary>Gets or sets the selected named layout.</summary>
        public string ActiveLayout { get; set; } = nameof(EditorWorkspaceLayout.Default);

        /// <summary>Gets or sets the serialized ImGui docking/window ini settings.</summary>
        public string ImGuiSettings { get; set; } = string.Empty;

        /// <summary>Gets or sets the persisted sidebar/tool-window state.</summary>
        public EditorToolWindowLayoutState ToolWindows { get; set; } = new EditorToolWindowLayoutState();

        /// <summary>Creates default project layout settings.</summary>
        public static ProjectLayoutSettings CreateDefault() => new ProjectLayoutSettings();

        /// <summary>Creates a deep copy.</summary>
        public ProjectLayoutSettings Clone() => new ProjectLayoutSettings
        {
            SchemaVersion = SchemaVersion,
            ActiveLayout = ActiveLayout,
            ImGuiSettings = ImGuiSettings,
            ToolWindows = (ToolWindows ?? new EditorToolWindowLayoutState()).Clone()
        };
    }

    /// <summary>Deterministic JSON codec for project-scoped editor layout settings.</summary>
    public static class ProjectLayoutCodec
    {
        /// <summary>Serializes layout settings to readable JSON.</summary>
        public static string Serialize(ProjectLayoutSettings settings)
        {
            ProjectLayoutSettings value = (settings ?? ProjectLayoutSettings.CreateDefault()).Clone();
            StringBuilder builder = new StringBuilder(2048);
            builder.Append("{\n");
            builder.Append("  \"schemaVersion\": ").Append(value.SchemaVersion).Append(",\n");
            builder.Append("  \"activeLayout\": \"").Append(Escape(value.ActiveLayout)).Append("\",\n");
            builder.Append("  \"imguiSettings\": \"").Append(Escape(value.ImGuiSettings)).Append("\",\n");
            builder.Append("  \"toolWindows\": {\n");
            builder.Append("    \"showToolWindowNames\": ").Append(value.ToolWindows.ShowToolWindowNames ? "true" : "false").Append(",\n");
            AppendArray(builder, "leftTop", value.ToolWindows.LeftTop, true);
            AppendArray(builder, "leftBottom", value.ToolWindows.LeftBottom, true);
            AppendArray(builder, "rightTop", value.ToolWindows.RightTop, true);
            AppendArray(builder, "rightBottom", value.ToolWindows.RightBottom, true);
            AppendArray(builder, "hidden", value.ToolWindows.Hidden, true);
            AppendArray(builder, "sidebarHidden", value.ToolWindows.SidebarHidden, false);
            builder.Append("  }\n}\n");
            return builder.ToString();
        }

        /// <summary>Parses and normalizes project layout JSON.</summary>
        public static bool TryDeserialize(string json, out ProjectLayoutSettings settings, out string error)
        {
            settings = null;
            error = string.Empty;
            if (string.IsNullOrWhiteSpace(json))
            {
                error = "Layout settings JSON is empty.";
                return false;
            }

            try
            {
                using JsonDocument document = JsonDocument.Parse(json);
                JsonElement root = document.RootElement;
                if (root.ValueKind != JsonValueKind.Object)
                {
                    error = "Layout settings root must be an object.";
                    return false;
                }

                int schemaVersion = 1;
                if (root.TryGetProperty("schemaVersion", out JsonElement versionElement) &&
                    versionElement.ValueKind == JsonValueKind.Number &&
                    versionElement.TryGetInt32(out int parsedVersion))
                {
                    schemaVersion = parsedVersion;
                }

                if (schemaVersion > 1)
                {
                    error = "Layout settings schema version " + schemaVersion + " is newer than supported 1.";
                    return false;
                }

                ProjectLayoutSettings result = new ProjectLayoutSettings
                {
                    SchemaVersion = Math.Max(1, schemaVersion)
                };
                if (root.TryGetProperty("activeLayout", out JsonElement activeElement) &&
                    activeElement.ValueKind == JsonValueKind.String)
                {
                    result.ActiveLayout = activeElement.GetString() ?? nameof(EditorWorkspaceLayout.Default);
                }

                if (root.TryGetProperty("imguiSettings", out JsonElement imguiElement) &&
                    imguiElement.ValueKind == JsonValueKind.String)
                {
                    result.ImGuiSettings = imguiElement.GetString() ?? string.Empty;
                }

                if (root.TryGetProperty("toolWindows", out JsonElement toolsElement) &&
                    toolsElement.ValueKind == JsonValueKind.Object)
                {
                    EditorToolWindowLayoutState tools = result.ToolWindows;
                    if (toolsElement.TryGetProperty("showToolWindowNames", out JsonElement showElement))
                    {
                        tools.ShowToolWindowNames = showElement.ValueKind == JsonValueKind.True;
                    }

                    ReadStringArray(toolsElement, "leftTop", tools.LeftTop);
                    ReadStringArray(toolsElement, "leftBottom", tools.LeftBottom);
                    ReadStringArray(toolsElement, "rightTop", tools.RightTop);
                    ReadStringArray(toolsElement, "rightBottom", tools.RightBottom);
                    ReadStringArray(toolsElement, "hidden", tools.Hidden);
                    ReadStringArray(toolsElement, "sidebarHidden", tools.SidebarHidden);
                }

                if (!EditorWorkspaceLayouts.TryParse(result.ActiveLayout, out EditorWorkspaceLayout parsedLayout))
                {
                    result.ActiveLayout = nameof(EditorWorkspaceLayout.Default);
                }
                else
                {
                    result.ActiveLayout = parsedLayout.ToString();
                }

                settings = result;
                return true;
            }
            catch (Exception exception)
            {
                error = "Could not parse layout settings: " + exception.Message;
                return false;
            }
        }

        /// <summary>
        /// Appends the array using the specified builder
        /// </summary>
        /// <param name="builder">The builder</param>
        /// <param name="name">The name</param>
        /// <param name="values">The values</param>
        /// <param name="comma">The comma</param>
        private static void AppendArray(StringBuilder builder, string name, List<string> values, bool comma)
        {
            builder.Append("    \"").Append(name).Append("\": [");
            List<string> items = values ?? new List<string>();
            for (int i = 0; i < items.Count; i++)
            {
                if (i > 0)
                {
                    builder.Append(", ");
                }

                builder.Append('"').Append(Escape(items[i])).Append('"');
            }

            builder.Append("]").Append(comma ? ",\n" : "\n");
        }

        /// <summary>
        /// Reads the string array using the specified parent
        /// </summary>
        /// <param name="parent">The parent</param>
        /// <param name="name">The name</param>
        /// <param name="target">The target</param>
        private static void ReadStringArray(JsonElement parent, string name, List<string> target)
        {
            target.Clear();
            if (!parent.TryGetProperty(name, out JsonElement element) || element.ValueKind != JsonValueKind.Array)
            {
                return;
            }

            foreach (JsonElement item in element.EnumerateArray())
            {
                if (item.ValueKind == JsonValueKind.String)
                {
                    string value = item.GetString();
                    if (!string.IsNullOrEmpty(value))
                    {
                        target.Add(value);
                    }
                }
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
            StringBuilder builder = new StringBuilder(source.Length + 16);
            for (int i = 0; i < source.Length; i++)
            {
                char c = source[i];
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

            return builder.ToString();
        }
    }

    /// <summary>
    ///     Reads and writes <c>Settings/editor-layout.json</c> in the active project. Browser
    ///     hosts persist the same document through the Engine2D storage bridge.
    /// </summary>
    public static class ProjectLayoutStore
    {
        /// <summary>Project-relative layout file name inside the Settings folder.</summary>
        public const string FileName = "editor-layout.json";

        /// <summary>
        /// The settings folder
        /// </summary>
        private const string SettingsFolder = "Settings";
        /// <summary>
        /// The browser prefix
        /// </summary>
        private const string BrowserPrefix = "project.layout.";
        /// <summary>
        /// The utf encoding
        /// </summary>
        private static readonly UTF8Encoding Utf8NoBom = new UTF8Encoding(false);

        /// <summary>Resolves the layout file path for a project root.</summary>
        public static string GetSettingsPath(string projectRoot)
        {
            return System.IO.Path.Combine(ResolveProjectRoot(projectRoot), SettingsFolder, FileName);
        }

        /// <summary>Loads layout settings or returns defaults when missing/invalid.</summary>
        public static ProjectLayoutSettings Load(string projectRoot)
        {
            return TryLoad(projectRoot, out ProjectLayoutSettings settings, out _) ? settings : ProjectLayoutSettings.CreateDefault();
        }

        /// <summary>Loads project layout settings from disk or browser storage.</summary>
        public static bool TryLoad(string projectRoot, out ProjectLayoutSettings settings, out string error)
        {
            settings = ProjectLayoutSettings.CreateDefault();
            error = string.Empty;
            string json;
            if (Engine2DPlatform.IsBrowser())
            {
                json = Engine2DPlatform.StorageGet(GetBrowserKey(projectRoot));
                if (json == null)
                {
                    error = "Project layout settings not found in browser storage.";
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
                        error = "Project layout settings not found: " + path;
                        return false;
                    }

                    json = System.IO.File.ReadAllText(path, Encoding.UTF8);
                }
                catch (Exception exception)
                {
                    error = "Could not read project layout settings: " + exception.Message;
                    return false;
                }
            }

            if (!ProjectLayoutCodec.TryDeserialize(json, out ProjectLayoutSettings parsed, out error))
            {
                return false;
            }

            settings = parsed;
            return true;
        }

        /// <summary>Persists project layout settings to disk or browser storage.</summary>
        public static bool Save(string projectRoot, ProjectLayoutSettings settings, out string error)
        {
            error = string.Empty;
            if (settings == null)
            {
                error = "Project layout settings are null.";
                return false;
            }

            string json = ProjectLayoutCodec.Serialize(settings);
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
                error = "Could not save project layout settings: " + exception.Message;
                return false;
            }
        }

        /// <summary>Resolves browser storage keys without collisions across projects.</summary>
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
