using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;
using Alis.App.Engine.Engine2D;
using Alis.Extension.Graphic.Ui;

namespace Alis.App.Engine.Editor
{
    /// <summary>
    ///     Named user style preset containing the editor palette, syntax colors, geometry and the
    ///     complete ImGui style snapshot. Saved presets live in the user style library and are
    ///     available from every project.
    /// </summary>
    public sealed class EditorStylePreset
    {
        /// <summary>Maximum supported preset name length.</summary>
        public const int MaxNameLength = 64;

        /// <summary>Gets or sets the preset name.</summary>
        public string Name { get; set; } = "Custom";

        /// <summary>Gets or sets the base theme preset name.</summary>
        public string BasePreset { get; set; } = "Custom";

        /// <summary>Gets or sets the accent color as #RRGGBB.</summary>
        public string AccentColor { get; set; } = "#3574F0";

        /// <summary>Gets or sets the background color as #RRGGBB.</summary>
        public string BackgroundColor { get; set; } = "#1E1F22";

        /// <summary>Gets or sets the panel color as #RRGGBB.</summary>
        public string PanelColor { get; set; } = "#2B2D30";

        /// <summary>Gets or sets the raised panel color as #RRGGBB.</summary>
        public string PanelAltColor { get; set; } = "#313338";

        /// <summary>Gets or sets the canvas color as #RRGGBB.</summary>
        public string CanvasColor { get; set; } = "#191A1C";

        /// <summary>Gets or sets the primary text color as #RRGGBB.</summary>
        public string TextColor { get; set; } = "#DFE1E5";

        /// <summary>Gets or sets the selection color as #RRGGBB.</summary>
        public string SelectionColor { get; set; } = "#2E436E";

        /// <summary>Gets or sets the success color as #RRGGBB.</summary>
        public string SuccessColor { get; set; } = "#57965C";

        /// <summary>Gets or sets the warning color as #RRGGBB.</summary>
        public string WarningColor { get; set; } = "#E5A13A";

        /// <summary>Gets or sets the error color as #RRGGBB.</summary>
        public string ErrorColor { get; set; } = "#F75464";

        /// <summary>Gets or sets the syntax keyword color as #RRGGBB.</summary>
        public string SyntaxKeywordColor { get; set; } = "#CF8E6D";

        /// <summary>Gets or sets the syntax type color as #RRGGBB.</summary>
        public string SyntaxTypeColor { get; set; } = "#B5BCF0";

        /// <summary>Gets or sets the syntax method color as #RRGGBB.</summary>
        public string SyntaxMethodColor { get; set; } = "#56A8F5";

        /// <summary>Gets or sets the syntax string color as #RRGGBB.</summary>
        public string SyntaxStringColor { get; set; } = "#6AAB73";

        /// <summary>Gets or sets the syntax number color as #RRGGBB.</summary>
        public string SyntaxNumberColor { get; set; } = "#2AACB8";

        /// <summary>Gets or sets the syntax comment color as #RRGGBB.</summary>
        public string SyntaxCommentColor { get; set; } = "#7A7E85";

        /// <summary>Gets or sets the syntax preprocessor color as #RRGGBB.</summary>
        public string SyntaxPreprocessorColor { get; set; } = "#B3AE60";

        /// <summary>Gets or sets the corner radius in pixels (0..12).</summary>
        public int CornerRadius { get; set; } = 4;

        /// <summary>Gets or sets whether compact density is enabled.</summary>
        public bool CompactDensity { get; set; }

        /// <summary>Gets or sets the complete ImGui style snapshot.</summary>
        public EditorStyleProfile Style { get; set; } = new EditorStyleProfile();

        /// <summary>Captures the current editor preferences and effective ImGui style into a named preset.</summary>
        public static EditorStylePreset Capture(string name, ScenePreferences preferences)
        {
            if (preferences == null)
            {
                throw new ArgumentNullException(nameof(preferences));
            }

            string normalizedName = NormalizeName(name);
            EditorTheme.ApplyPreferences(preferences);
            ImGuiStyle style = default;
            EditorTheme.Apply(ref style);
            EditorStyleProfile profile = EditorStyleProfile.FromStyle(normalizedName, style);
            profile.BasePreset = preferences.ThemePreset ?? "Custom";
            return new EditorStylePreset
            {
                Name = normalizedName,
                BasePreset = profile.BasePreset,
                AccentColor = ScenePreferences.NormalizeHexColor(preferences.AccentColor, "#3574F0"),
                BackgroundColor = ScenePreferences.NormalizeHexColor(preferences.BackgroundColor, "#1E1F22"),
                PanelColor = ScenePreferences.NormalizeHexColor(preferences.PanelColor, "#2B2D30"),
                PanelAltColor = ScenePreferences.NormalizeHexColor(preferences.PanelAltColor, "#313338"),
                CanvasColor = ScenePreferences.NormalizeHexColor(preferences.CanvasColor, "#191A1C"),
                TextColor = ScenePreferences.NormalizeHexColor(preferences.TextColor, "#DFE1E5"),
                SelectionColor = ScenePreferences.NormalizeHexColor(preferences.SelectionColor, "#2E436E"),
                SuccessColor = ScenePreferences.NormalizeHexColor(preferences.SuccessColor, "#57965C"),
                WarningColor = ScenePreferences.NormalizeHexColor(preferences.WarningColor, "#E5A13A"),
                ErrorColor = ScenePreferences.NormalizeHexColor(preferences.ErrorColor, "#F75464"),
                SyntaxKeywordColor = ScenePreferences.NormalizeHexColor(preferences.SyntaxKeywordColor, "#CF8E6D"),
                SyntaxTypeColor = ScenePreferences.NormalizeHexColor(preferences.SyntaxTypeColor, "#B5BCF0"),
                SyntaxMethodColor = ScenePreferences.NormalizeHexColor(preferences.SyntaxMethodColor, "#56A8F5"),
                SyntaxStringColor = ScenePreferences.NormalizeHexColor(preferences.SyntaxStringColor, "#6AAB73"),
                SyntaxNumberColor = ScenePreferences.NormalizeHexColor(preferences.SyntaxNumberColor, "#2AACB8"),
                SyntaxCommentColor = ScenePreferences.NormalizeHexColor(preferences.SyntaxCommentColor, "#7A7E85"),
                SyntaxPreprocessorColor = ScenePreferences.NormalizeHexColor(preferences.SyntaxPreprocessorColor, "#B3AE60"),
                CornerRadius = Math.Clamp(preferences.CornerRadius, 0, 12),
                CompactDensity = preferences.CompactDensity,
                Style = profile
            };
        }

        /// <summary>Applies this preset to preferences and marks it as the active custom style.</summary>
        public void ApplyTo(ScenePreferences preferences)
        {
            if (preferences == null)
            {
                throw new ArgumentNullException(nameof(preferences));
            }

            EditorStylePreset normalized = Clone().Normalize();
            preferences.ThemePreset = "Custom";
            preferences.ActiveStyleName = normalized.Name;
            preferences.AccentColor = normalized.AccentColor;
            preferences.BackgroundColor = normalized.BackgroundColor;
            preferences.PanelColor = normalized.PanelColor;
            preferences.PanelAltColor = normalized.PanelAltColor;
            preferences.CanvasColor = normalized.CanvasColor;
            preferences.TextColor = normalized.TextColor;
            preferences.SelectionColor = normalized.SelectionColor;
            preferences.SuccessColor = normalized.SuccessColor;
            preferences.WarningColor = normalized.WarningColor;
            preferences.ErrorColor = normalized.ErrorColor;
            preferences.SyntaxKeywordColor = normalized.SyntaxKeywordColor;
            preferences.SyntaxTypeColor = normalized.SyntaxTypeColor;
            preferences.SyntaxMethodColor = normalized.SyntaxMethodColor;
            preferences.SyntaxStringColor = normalized.SyntaxStringColor;
            preferences.SyntaxNumberColor = normalized.SyntaxNumberColor;
            preferences.SyntaxCommentColor = normalized.SyntaxCommentColor;
            preferences.SyntaxPreprocessorColor = normalized.SyntaxPreprocessorColor;
            preferences.CornerRadius = normalized.CornerRadius;
            preferences.CompactDensity = normalized.CompactDensity;
            normalized.Style.Name = normalized.Name;
            preferences.ImGuiStyleOverridesJson = normalized.Style.ToJson();
        }

        /// <summary>Creates a deep copy of the preset.</summary>
        public EditorStylePreset Clone()
        {
            return new EditorStylePreset
            {
                Name = Name,
                BasePreset = BasePreset,
                AccentColor = AccentColor,
                BackgroundColor = BackgroundColor,
                PanelColor = PanelColor,
                PanelAltColor = PanelAltColor,
                CanvasColor = CanvasColor,
                TextColor = TextColor,
                SelectionColor = SelectionColor,
                SuccessColor = SuccessColor,
                WarningColor = WarningColor,
                ErrorColor = ErrorColor,
                SyntaxKeywordColor = SyntaxKeywordColor,
                SyntaxTypeColor = SyntaxTypeColor,
                SyntaxMethodColor = SyntaxMethodColor,
                SyntaxStringColor = SyntaxStringColor,
                SyntaxNumberColor = SyntaxNumberColor,
                SyntaxCommentColor = SyntaxCommentColor,
                SyntaxPreprocessorColor = SyntaxPreprocessorColor,
                CornerRadius = CornerRadius,
                CompactDensity = CompactDensity,
                Style = (Style ?? new EditorStyleProfile()).Clone()
            };
        }

        /// <summary>Normalizes names, colors, geometry and the nested ImGui style.</summary>
        public EditorStylePreset Normalize()
        {
            Name = NormalizeName(Name);
            BasePreset = string.IsNullOrWhiteSpace(BasePreset) ? "Custom" : BasePreset.Trim();
            AccentColor = ScenePreferences.NormalizeHexColor(AccentColor, "#3574F0");
            BackgroundColor = ScenePreferences.NormalizeHexColor(BackgroundColor, "#1E1F22");
            PanelColor = ScenePreferences.NormalizeHexColor(PanelColor, "#2B2D30");
            PanelAltColor = ScenePreferences.NormalizeHexColor(PanelAltColor, "#313338");
            CanvasColor = ScenePreferences.NormalizeHexColor(CanvasColor, "#191A1C");
            TextColor = ScenePreferences.NormalizeHexColor(TextColor, "#DFE1E5");
            SelectionColor = ScenePreferences.NormalizeHexColor(SelectionColor, "#2E436E");
            SuccessColor = ScenePreferences.NormalizeHexColor(SuccessColor, "#57965C");
            WarningColor = ScenePreferences.NormalizeHexColor(WarningColor, "#E5A13A");
            ErrorColor = ScenePreferences.NormalizeHexColor(ErrorColor, "#F75464");
            SyntaxKeywordColor = ScenePreferences.NormalizeHexColor(SyntaxKeywordColor, "#CF8E6D");
            SyntaxTypeColor = ScenePreferences.NormalizeHexColor(SyntaxTypeColor, "#B5BCF0");
            SyntaxMethodColor = ScenePreferences.NormalizeHexColor(SyntaxMethodColor, "#56A8F5");
            SyntaxStringColor = ScenePreferences.NormalizeHexColor(SyntaxStringColor, "#6AAB73");
            SyntaxNumberColor = ScenePreferences.NormalizeHexColor(SyntaxNumberColor, "#2AACB8");
            SyntaxCommentColor = ScenePreferences.NormalizeHexColor(SyntaxCommentColor, "#7A7E85");
            SyntaxPreprocessorColor = ScenePreferences.NormalizeHexColor(SyntaxPreprocessorColor, "#B3AE60");
            CornerRadius = Math.Clamp(CornerRadius, 0, 12);
            Style ??= new EditorStyleProfile();
            Style.Name = Name;
            Style.Normalize();
            return this;
        }

        /// <summary>Returns whether a preset name is valid after trimming.</summary>
        public static bool IsValidName(string name)
        {
            string candidate = (name ?? string.Empty).Trim();
            return candidate.Length > 0 && candidate.Length <= MaxNameLength;
        }

        /// <summary>Trims and bounds a preset name.</summary>
        public static string NormalizeName(string name)
        {
            string candidate = (name ?? string.Empty).Trim();
            if (candidate.Length == 0)
            {
                candidate = "Custom";
            }

            return candidate.Length > MaxNameLength ? candidate.Substring(0, MaxNameLength) : candidate;
        }

        /// <summary>Serializes the preset as a standalone JSON document.</summary>
        public string ToJson()
        {
            using MemoryStream stream = new MemoryStream();
            using (Utf8JsonWriter writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true }))
            {
                WriteJson(writer);
            }

            return Encoding.UTF8.GetString(stream.ToArray());
        }

        /// <summary>Writes the preset JSON object to an existing writer.</summary>
        public void WriteJson(Utf8JsonWriter writer)
        {
            EditorStylePreset normalized = Clone().Normalize();
            writer.WriteStartObject();
            writer.WriteNumber("schemaVersion", 1);
            writer.WriteString("name", normalized.Name);
            writer.WriteString("basePreset", normalized.BasePreset);
            writer.WriteString("accentColor", normalized.AccentColor);
            writer.WriteString("backgroundColor", normalized.BackgroundColor);
            writer.WriteString("panelColor", normalized.PanelColor);
            writer.WriteString("panelAltColor", normalized.PanelAltColor);
            writer.WriteString("canvasColor", normalized.CanvasColor);
            writer.WriteString("textColor", normalized.TextColor);
            writer.WriteString("selectionColor", normalized.SelectionColor);
            writer.WriteString("successColor", normalized.SuccessColor);
            writer.WriteString("warningColor", normalized.WarningColor);
            writer.WriteString("errorColor", normalized.ErrorColor);
            writer.WriteString("syntaxKeywordColor", normalized.SyntaxKeywordColor);
            writer.WriteString("syntaxTypeColor", normalized.SyntaxTypeColor);
            writer.WriteString("syntaxMethodColor", normalized.SyntaxMethodColor);
            writer.WriteString("syntaxStringColor", normalized.SyntaxStringColor);
            writer.WriteString("syntaxNumberColor", normalized.SyntaxNumberColor);
            writer.WriteString("syntaxCommentColor", normalized.SyntaxCommentColor);
            writer.WriteString("syntaxPreprocessorColor", normalized.SyntaxPreprocessorColor);
            writer.WriteNumber("cornerRadius", normalized.CornerRadius);
            writer.WriteBoolean("compactDensity", normalized.CompactDensity);
            writer.WritePropertyName("imguiStyle");
            normalized.Style.WriteJson(writer);
            writer.WriteEndObject();
        }

        /// <summary>Reads a preset from a parsed JSON element.</summary>
        public static bool TryReadJson(JsonElement root, out EditorStylePreset preset, out string error)
        {
            preset = null;
            error = string.Empty;
            try
            {
                if (root.ValueKind != JsonValueKind.Object)
                {
                    error = "Style preset root must be an object.";
                    return false;
                }

                if (root.TryGetProperty("schemaVersion", out JsonElement versionElement) &&
                    versionElement.ValueKind == JsonValueKind.Number &&
                    versionElement.TryGetInt32(out int version) && version > 1)
                {
                    error = "Style preset schema version " + version + " is newer than supported 1.";
                    return false;
                }

                EditorStylePreset result = new EditorStylePreset
                {
                    Name = ReadString(root, "name", "Custom"),
                    BasePreset = ReadString(root, "basePreset", "Custom"),
                    AccentColor = ReadString(root, "accentColor", "#3574F0"),
                    BackgroundColor = ReadString(root, "backgroundColor", "#1E1F22"),
                    PanelColor = ReadString(root, "panelColor", "#2B2D30"),
                    PanelAltColor = ReadString(root, "panelAltColor", "#313338"),
                    CanvasColor = ReadString(root, "canvasColor", "#191A1C"),
                    TextColor = ReadString(root, "textColor", "#DFE1E5"),
                    SelectionColor = ReadString(root, "selectionColor", "#2E436E"),
                    SuccessColor = ReadString(root, "successColor", "#57965C"),
                    WarningColor = ReadString(root, "warningColor", "#E5A13A"),
                    ErrorColor = ReadString(root, "errorColor", "#F75464"),
                    SyntaxKeywordColor = ReadString(root, "syntaxKeywordColor", "#CF8E6D"),
                    SyntaxTypeColor = ReadString(root, "syntaxTypeColor", "#B5BCF0"),
                    SyntaxMethodColor = ReadString(root, "syntaxMethodColor", "#56A8F5"),
                    SyntaxStringColor = ReadString(root, "syntaxStringColor", "#6AAB73"),
                    SyntaxNumberColor = ReadString(root, "syntaxNumberColor", "#2AACB8"),
                    SyntaxCommentColor = ReadString(root, "syntaxCommentColor", "#7A7E85"),
                    SyntaxPreprocessorColor = ReadString(root, "syntaxPreprocessorColor", "#B3AE60"),
                    CornerRadius = ReadInt(root, "cornerRadius", 4),
                    CompactDensity = root.TryGetProperty("compactDensity", out JsonElement compactElement) &&
                                      compactElement.ValueKind == JsonValueKind.True
                };
                if (root.TryGetProperty("imguiStyle", out JsonElement styleElement) &&
                    styleElement.ValueKind == JsonValueKind.Object)
                {
                    if (!EditorStyleProfile.TryReadJson(styleElement, null, out EditorStyleProfile style, out error))
                    {
                        return false;
                    }

                    result.Style = style;
                }
                else
                {
                    result.Style = new EditorStyleProfile();
                }

                result.Normalize();
                if (!IsValidName(result.Name))
                {
                    error = "Style preset name is invalid.";
                    return false;
                }

                preset = result;
                return true;
            }
            catch (Exception exception)
            {
                error = "Could not parse style preset: " + exception.Message;
                return false;
            }
        }

        /// <summary>Parses a standalone style preset JSON document.</summary>
        public static bool TryParse(string json, out EditorStylePreset preset, out string error)
        {
            preset = null;
            error = string.Empty;
            if (string.IsNullOrWhiteSpace(json))
            {
                error = "Style preset JSON is empty.";
                return false;
            }

            try
            {
                using JsonDocument document = JsonDocument.Parse(json);
                return TryReadJson(document.RootElement, out preset, out error);
            }
            catch (Exception exception)
            {
                error = "Could not parse style preset: " + exception.Message;
                return false;
            }
        }

        /// <summary>
        /// Reads the string using the specified parent
        /// </summary>
        /// <param name="parent">The parent</param>
        /// <param name="name">The name</param>
        /// <param name="fallback">The fallback</param>
        /// <returns>The fallback</returns>
        private static string ReadString(JsonElement parent, string name, string fallback)
        {
            if (parent.TryGetProperty(name, out JsonElement element) && element.ValueKind == JsonValueKind.String)
            {
                return element.GetString() ?? fallback;
            }

            return fallback;
        }

        /// <summary>
        /// Reads the int using the specified parent
        /// </summary>
        /// <param name="parent">The parent</param>
        /// <param name="name">The name</param>
        /// <param name="fallback">The fallback</param>
        /// <returns>The fallback</returns>
        private static int ReadInt(JsonElement parent, string name, int fallback)
        {
            if (parent.TryGetProperty(name, out JsonElement element) && element.ValueKind == JsonValueKind.Number &&
                element.TryGetInt32(out int value))
            {
                return value;
            }

            return fallback;
        }
    }

    /// <summary>User-level collection of named custom editor styles shared by all projects.</summary>
    public sealed class EditorStyleLibrary
    {
        /// <summary>Gets or sets the library schema version.</summary>
        public int SchemaVersion { get; set; } = 1;

        /// <summary>Gets or sets the saved custom style presets.</summary>
        public List<EditorStylePreset> Styles { get; set; } = new List<EditorStylePreset>();

        /// <summary>Finds a saved style by name using case-insensitive matching.</summary>
        public EditorStylePreset Find(string name)
        {
            if (Styles == null || string.IsNullOrWhiteSpace(name))
            {
                return null;
            }

            string trimmed = name.Trim();
            for (int i = 0; i < Styles.Count; i++)
            {
                if (Styles[i] != null &&
                    string.Equals(Styles[i].Name, trimmed, StringComparison.OrdinalIgnoreCase))
                {
                    return Styles[i];
                }
            }

            return null;
        }

        /// <summary>Adds or replaces a saved style with the same name.</summary>
        public void Upsert(EditorStylePreset preset)
        {
            if (preset == null)
            {
                throw new ArgumentNullException(nameof(preset));
            }

            Styles ??= new List<EditorStylePreset>();
            EditorStylePreset normalized = preset.Clone().Normalize();
            for (int i = 0; i < Styles.Count; i++)
            {
                if (Styles[i] != null &&
                    string.Equals(Styles[i].Name, normalized.Name, StringComparison.OrdinalIgnoreCase))
                {
                    Styles[i] = normalized;
                    return;
                }
            }

            Styles.Add(normalized);
        }

        /// <summary>Removes a saved style by name.</summary>
        public bool Remove(string name)
        {
            if (Styles == null || string.IsNullOrWhiteSpace(name))
            {
                return false;
            }

            string trimmed = name.Trim();
            for (int i = 0; i < Styles.Count; i++)
            {
                if (Styles[i] != null &&
                    string.Equals(Styles[i].Name, trimmed, StringComparison.OrdinalIgnoreCase))
                {
                    Styles.RemoveAt(i);
                    return true;
                }
            }

            return false;
        }
    }

    /// <summary>Deterministic JSON codec for the user style library.</summary>
    public static class EditorStyleLibraryCodec
    {
        /// <summary>Serializes the style library to deterministic readable JSON.</summary>
        public static string Serialize(EditorStyleLibrary library)
        {
            EditorStyleLibrary value = library ?? new EditorStyleLibrary();
            using MemoryStream stream = new MemoryStream();
            using (Utf8JsonWriter writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true }))
            {
                writer.WriteStartObject();
                writer.WriteNumber("schemaVersion", value.SchemaVersion);
                writer.WriteStartArray("styles");
                if (value.Styles != null)
                {
                    for (int i = 0; i < value.Styles.Count; i++)
                    {
                        if (value.Styles[i] != null)
                        {
                            value.Styles[i].WriteJson(writer);
                        }
                    }
                }

                writer.WriteEndArray();
                writer.WriteEndObject();
            }

            return Encoding.UTF8.GetString(stream.ToArray());
        }

        /// <summary>Parses style library JSON.</summary>
        public static bool TryDeserialize(string json, out EditorStyleLibrary library, out string error)
        {
            library = new EditorStyleLibrary();
            error = string.Empty;
            if (string.IsNullOrWhiteSpace(json))
            {
                error = "Style library JSON is empty.";
                return false;
            }

            try
            {
                using JsonDocument document = JsonDocument.Parse(json);
                JsonElement root = document.RootElement;
                if (root.ValueKind != JsonValueKind.Object)
                {
                    error = "Style library root must be an object.";
                    return false;
                }

                if (root.TryGetProperty("schemaVersion", out JsonElement versionElement) &&
                    versionElement.ValueKind == JsonValueKind.Number &&
                    versionElement.TryGetInt32(out int version) && version > 1)
                {
                    error = "Style library schema version " + version + " is newer than supported 1.";
                    return false;
                }

                if (root.TryGetProperty("styles", out JsonElement stylesElement) &&
                    stylesElement.ValueKind == JsonValueKind.Array)
                {
                    foreach (JsonElement item in stylesElement.EnumerateArray())
                    {
                        if (TryReadPreset(item, out EditorStylePreset preset))
                        {
                            library.Upsert(preset);
                        }
                    }
                }

                return true;
            }
            catch (Exception exception)
            {
                error = "Could not parse style library: " + exception.Message;
                return false;
            }
        }

        /// <summary>
        /// Tries the read preset using the specified element
        /// </summary>
        /// <param name="element">The element</param>
        /// <param name="preset">The preset</param>
        /// <returns>The bool</returns>
        private static bool TryReadPreset(JsonElement element, out EditorStylePreset preset)
        {
            return EditorStylePreset.TryReadJson(element, out preset, out _);
        }
    }

    /// <summary>Persists the user style library outside projects so styles work across projects.</summary>
    public sealed class EditorStyleLibraryStore
    {
        /// <summary>Storage key used by the style library document.</summary>
        public const string Key = "styles.json";

        /// <summary>
        /// The backend
        /// </summary>
        private readonly ISaveStorageBackend _backend;

        /// <summary>Initializes a style library store using the platform user-data backend.</summary>
        public EditorStyleLibraryStore() : this(CreateDefaultBackend())
        {
        }

        /// <summary>Initializes a style library store with an explicit backend.</summary>
        public EditorStyleLibraryStore(ISaveStorageBackend backend)
        {
            _backend = backend ?? throw new ArgumentNullException(nameof(backend));
        }

        /// <summary>Creates the default user-level style library backend.</summary>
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

            return new FileSaveStorageBackend(Path.Combine(baseDir, "Alis", "Styles"));
        }

        /// <summary>Loads the user style library or returns an empty library when missing/corrupt.</summary>
        public EditorStyleLibrary LoadOrDefault(out string diagnostic)
        {
            if (TryLoad(out EditorStyleLibrary library, out diagnostic))
            {
                return library;
            }

            return new EditorStyleLibrary();
        }

        /// <summary>Loads the style library from storage.</summary>
        public bool TryLoad(out EditorStyleLibrary library, out string error)
        {
            library = new EditorStyleLibrary();
            error = string.Empty;
            if (!_backend.TryRead(Key, out string json, out error))
            {
                return false;
            }

            if (!EditorStyleLibraryCodec.TryDeserialize(json, out library, out error))
            {
                library = new EditorStyleLibrary();
                return false;
            }

            return true;
        }

        /// <summary>Saves the style library to storage.</summary>
        public bool Save(EditorStyleLibrary library, out string error)
        {
            error = string.Empty;
            if (library == null)
            {
                error = "Style library is null.";
                return false;
            }

            return _backend.TryWrite(Key, EditorStyleLibraryCodec.Serialize(library), out error);
        }
    }
}
