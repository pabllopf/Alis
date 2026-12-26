using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Alis.Core.Aspect.Data.Localization;
using Alis.Core.Aspect.Logging.Abstractions;

namespace Alis.Core.Engine2D
{
    /// <summary>Typed user preferences independent from save games.</summary>
    public sealed class ScenePreferences
    {
        /// <summary>Gets or sets the preferences schema version.</summary>
        public int SchemaVersion { get; set; } = 1;

        /// <summary>Gets or sets the preferred language code.</summary>
        public string LanguageCode { get; set; } = "en";

        /// <summary>Gets or sets the master volume in 0..1.</summary>
        public float MasterVolume { get; set; } = 1f;

        /// <summary>Gets or sets the music volume in 0..1.</summary>
        public float MusicVolume { get; set; } = 0.8f;

        /// <summary>Gets or sets the sound-effect volume in 0..1.</summary>
        public float SfxVolume { get; set; } = 0.9f;

        /// <summary>Gets or sets whether fullscreen is requested.</summary>
        public bool Fullscreen { get; set; }

        /// <summary>Gets or sets whether VSync is requested.</summary>
        public bool VSync { get; set; } = true;

        /// <summary>Gets or sets whether the editor grid is shown.</summary>
        public bool ShowGrid { get; set; } = true;

        /// <summary>Gets or sets the UI scale in 0.5..2.</summary>
        public float UiScale { get; set; } = 1f;

        /// <summary>Gets or sets persisted input binding overrides JSON.</summary>
        public string InputOverridesJson { get; set; } = string.Empty;

        /// <summary>Gets or sets the minimum trace level name (Off/Critical/Error/Warning/Info/Debug/Trace).</summary>
        public string TraceLevel { get; set; } = "Info";

        /// <summary>Gets or sets whether debug-only validations run in Debug builds.</summary>
        public bool EnableDebugValidation { get; set; } = true;

        /// <summary>Gets or sets whether Debug builds fail fast on Error severity validation.</summary>
        public bool StrictValidation { get; set; } = true;

        /// <summary>Gets or sets whether logs are written to console.</summary>
        public bool WriteLogsToConsole { get; set; } = true;

        /// <summary>Gets or sets whether logs are appended to a file.</summary>
        public bool WriteLogsToFile { get; set; }

        /// <summary>Gets or sets the optional log file path.</summary>
        public string LogFilePath { get; set; } = string.Empty;

        /// <summary>Normalizes ranges and language code, returning true when values changed.</summary>
        public bool Normalize()
        {
            bool changed = false;
            if (SchemaVersion <= 0)
            {
                SchemaVersion = 1;
                changed = true;
            }

            string language = Loc.NormalizeLanguage(LanguageCode);
            if (!IsKnownLanguage(language))
            {
                language = "en";
            }

            if (!string.Equals(LanguageCode, language, StringComparison.Ordinal))
            {
                LanguageCode = language;
                changed = true;
            }

            float master = Clamp01(MasterVolume);
            float music = Clamp01(MusicVolume);
            float sfx = Clamp01(SfxVolume);
            float ui = EngineMath.Clamp(float.IsNaN(UiScale) ? 1f : UiScale, 0.5f, 2f);
            if (master != MasterVolume)
            {
                MasterVolume = master;
                changed = true;
            }

            if (music != MusicVolume)
            {
                MusicVolume = music;
                changed = true;
            }

            if (sfx != SfxVolume)
            {
                SfxVolume = sfx;
                changed = true;
            }

            if (ui != UiScale)
            {
                UiScale = ui;
                changed = true;
            }

            if (InputOverridesJson == null)
            {
                InputOverridesJson = string.Empty;
                changed = true;
            }

            LogLevel traceLevel;
            if (!EngineDiagnostics.TryParseLevel(TraceLevel, out traceLevel))
            {
                TraceLevel = "Info";
                changed = true;
            }
            else
            {
                string canonical = EngineDiagnostics.LevelName(traceLevel);
                if (!string.Equals(TraceLevel, canonical, StringComparison.Ordinal))
                {
                    TraceLevel = canonical;
                    changed = true;
                }
            }

            if (LogFilePath == null)
            {
                LogFilePath = string.Empty;
                changed = true;
            }

            return changed;
        }

        /// <summary>Resets audio preferences to defaults.</summary>
        public void ResetAudio()
        {
            MasterVolume = 1f;
            MusicVolume = 0.8f;
            SfxVolume = 0.9f;
        }

        /// <summary>Resets video/display preferences to defaults.</summary>
        public void ResetVideo()
        {
            Fullscreen = false;
            VSync = true;
            UiScale = 1f;
        }

        /// <summary>Resets editor and input preferences to defaults.</summary>
        public void ResetInput()
        {
            ShowGrid = true;
            InputOverridesJson = string.Empty;
        }

        /// <summary>Resets diagnostics and trace preferences to defaults.</summary>
        public void ResetDiagnostics()
        {
            TraceLevel = "Info";
            EnableDebugValidation = true;
            StrictValidation = true;
            WriteLogsToConsole = true;
            WriteLogsToFile = false;
            LogFilePath = string.Empty;
        }

        /// <summary>Resets every preference to defaults.</summary>
        public void ResetAll()
        {
            SchemaVersion = 1;
            LanguageCode = "en";
            ResetAudio();
            ResetVideo();
            ResetInput();
            ResetDiagnostics();
        }

        /// <summary>Creates a copy of the preferences.</summary>
        public ScenePreferences Clone() => new ScenePreferences
        {
            SchemaVersion = SchemaVersion,
            LanguageCode = LanguageCode,
            MasterVolume = MasterVolume,
            MusicVolume = MusicVolume,
            SfxVolume = SfxVolume,
            Fullscreen = Fullscreen,
            VSync = VSync,
            ShowGrid = ShowGrid,
            UiScale = UiScale,
            InputOverridesJson = InputOverridesJson,
            TraceLevel = TraceLevel,
            EnableDebugValidation = EnableDebugValidation,
            StrictValidation = StrictValidation,
            WriteLogsToConsole = WriteLogsToConsole,
            WriteLogsToFile = WriteLogsToFile,
            LogFilePath = LogFilePath
        };

        /// <summary>Applies the language to the runtime localization service when available.</summary>
        public bool ApplyLocale()
        {
            Normalize();
            if (!IsKnownLanguage(LanguageCode))
            {
                return false;
            }

            return Loc.SetLanguage(LanguageCode);
        }

        /// <summary>Gets whether a language code is currently registered.</summary>
        public static bool IsKnownLanguage(string code)
        {
            string normalized = Loc.NormalizeLanguage(code);
            if (normalized == "en" || normalized == "es" || normalized == "fr" || normalized == "de" ||
                normalized == "pt" || normalized == "it")
            {
                return true;
            }

            IReadOnlyList<LanguageInfo> languages = Loc.Languages;
            for (int i = 0; i < languages.Count; i++)
            {
                if (string.Equals(languages[i].Code, normalized, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private static float Clamp01(float value) =>
            float.IsNaN(value) ? 0f : value < 0f ? 0f : value > 1f ? 1f : value;
    }

    /// <summary>Deterministic text codec for user preferences with validation.</summary>
    public static class ScenePreferencesCodec
    {
        /// <summary>Serializes preferences to stable JSON.</summary>
        public static string Serialize(ScenePreferences preferences)
        {
            if (preferences == null)
            {
                throw new ArgumentNullException(nameof(preferences));
            }

            preferences.Normalize();
            StringBuilder builder = new StringBuilder(256);
            builder.Append('{');
            bool first = true;
            AppendInt(builder, ref first, "SchemaVersion", preferences.SchemaVersion);
            AppendString(builder, ref first, "LanguageCode", preferences.LanguageCode);
            AppendFloat(builder, ref first, "MasterVolume", preferences.MasterVolume);
            AppendFloat(builder, ref first, "MusicVolume", preferences.MusicVolume);
            AppendFloat(builder, ref first, "SfxVolume", preferences.SfxVolume);
            AppendBool(builder, ref first, "Fullscreen", preferences.Fullscreen);
            AppendBool(builder, ref first, "VSync", preferences.VSync);
            AppendBool(builder, ref first, "ShowGrid", preferences.ShowGrid);
            AppendFloat(builder, ref first, "UiScale", preferences.UiScale);
            AppendString(builder, ref first, "InputOverridesJson", preferences.InputOverridesJson);
            AppendString(builder, ref first, "TraceLevel", preferences.TraceLevel);
            AppendBool(builder, ref first, "EnableDebugValidation", preferences.EnableDebugValidation);
            AppendBool(builder, ref first, "StrictValidation", preferences.StrictValidation);
            AppendBool(builder, ref first, "WriteLogsToConsole", preferences.WriteLogsToConsole);
            AppendBool(builder, ref first, "WriteLogsToFile", preferences.WriteLogsToFile);
            AppendString(builder, ref first, "LogFilePath", preferences.LogFilePath);
            builder.Append('}');
            return builder.ToString();
        }

        /// <summary>Deserializes and validates preferences JSON.</summary>
        public static bool TryDeserialize(string json, out ScenePreferences preferences, out string error)
        {
            preferences = null;
            error = string.Empty;
            if (string.IsNullOrWhiteSpace(json))
            {
                error = "Preferences JSON is empty.";
                return false;
            }

            try
            {
                Dictionary<string, string> root = JsonSimple.ParseObject(json);
                string[] floatFields = { "MasterVolume", "MusicVolume", "SfxVolume", "UiScale" };
                for (int i = 0; i < floatFields.Length; i++)
                {
                    if (root.TryGetValue(floatFields[i], out string rawFloat) &&
                        !float.TryParse(rawFloat, NumberStyles.Float, CultureInfo.InvariantCulture, out _))
                    {
                        error = "Invalid numeric value for " + floatFields[i] + ".";
                        return false;
                    }
                }

                if (root.TryGetValue("SchemaVersion", out string rawVersion) &&
                    !int.TryParse(rawVersion, NumberStyles.Integer, CultureInfo.InvariantCulture, out _))
                {
                    error = "Invalid numeric value for SchemaVersion.";
                    return false;
                }

                ScenePreferences result = new ScenePreferences
                {
                    SchemaVersion = GetInt(root, "SchemaVersion", 1),
                    LanguageCode = GetString(root, "LanguageCode", "en"),
                    MasterVolume = GetFloat(root, "MasterVolume", 1f),
                    MusicVolume = GetFloat(root, "MusicVolume", 0.8f),
                    SfxVolume = GetFloat(root, "SfxVolume", 0.9f),
                    Fullscreen = GetBool(root, "Fullscreen", false),
                    VSync = GetBool(root, "VSync", true),
                    ShowGrid = GetBool(root, "ShowGrid", true),
                    UiScale = GetFloat(root, "UiScale", 1f),
                    InputOverridesJson = GetString(root, "InputOverridesJson", string.Empty),
                    TraceLevel = GetString(root, "TraceLevel", "Info"),
                    EnableDebugValidation = GetBool(root, "EnableDebugValidation", true),
                    StrictValidation = GetBool(root, "StrictValidation", true),
                    WriteLogsToConsole = GetBool(root, "WriteLogsToConsole", true),
                    WriteLogsToFile = GetBool(root, "WriteLogsToFile", false),
                    LogFilePath = GetString(root, "LogFilePath", string.Empty)
                };
                if (result.SchemaVersion > 1)
                {
                    error = "Preferences schema version " + result.SchemaVersion + " is newer than supported 1.";
                    return false;
                }

                if (float.IsNaN(result.MasterVolume) || float.IsNaN(result.MusicVolume) ||
                    float.IsNaN(result.SfxVolume) || float.IsNaN(result.UiScale))
                {
                    error = "Preferences contain non-finite numeric values.";
                    return false;
                }

                result.Normalize();
                preferences = result;
                return true;
            }
            catch (Exception exception)
            {
                error = "Could not parse preferences: " + exception.Message;
                return false;
            }
        }

        private static string GetString(Dictionary<string, string> data, string key, string fallback) =>
            data.TryGetValue(key, out string value) ? value : fallback;

        private static int GetInt(Dictionary<string, string> data, string key, int fallback) =>
            data.TryGetValue(key, out string value) &&
            int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed)
                ? parsed
                : fallback;

        private static float GetFloat(Dictionary<string, string> data, string key, float fallback) =>
            data.TryGetValue(key, out string value) &&
            float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float parsed)
                ? parsed
                : fallback;

        private static bool GetBool(Dictionary<string, string> data, string key, bool fallback) =>
            data.TryGetValue(key, out string value) && bool.TryParse(value, out bool parsed) ? parsed : fallback;

        private static void AppendName(StringBuilder builder, ref bool first, string name)
        {
            if (!first)
            {
                builder.Append(',');
            }

            first = false;
            builder.Append('"').Append(name).Append("\":");
        }

        private static void AppendString(StringBuilder builder, ref bool first, string name, string value)
        {
            AppendName(builder, ref first, name);
            builder.Append('"');
            string safe = value ?? string.Empty;
            for (int i = 0; i < safe.Length; i++)
            {
                char c = safe[i];
                if (c == '"' || c == '\\')
                {
                    builder.Append('\\');
                }

                if (c == '\n')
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

            builder.Append('"');
        }

        private static void AppendInt(StringBuilder builder, ref bool first, string name, int value)
        {
            AppendName(builder, ref first, name);
            builder.Append(value.ToString(CultureInfo.InvariantCulture));
        }

        private static void AppendFloat(StringBuilder builder, ref bool first, string name, float value)
        {
            AppendName(builder, ref first, name);
            builder.Append(value.ToString("R", CultureInfo.InvariantCulture));
        }

        private static void AppendBool(StringBuilder builder, ref bool first, string name, bool value)
        {
            AppendName(builder, ref first, name);
            builder.Append(value ? "true" : "false");
        }
    }

    /// <summary>Preferences storage service separate from save slots.</summary>
    public sealed class ScenePreferencesStore
    {
        /// <summary>Storage key used by the preferences document.</summary>
        public const string Key = "preferences.json";

        private readonly ISaveStorageBackend _backend;

        /// <summary>Initializes a preferences store with the default platform backend.</summary>
        public ScenePreferencesStore() : this(CreateDefaultBackend())
        {
        }

        /// <summary>Initializes a preferences store with an explicit backend.</summary>
        public ScenePreferencesStore(ISaveStorageBackend backend)
        {
            _backend = backend ?? throw new ArgumentNullException(nameof(backend));
        }

        /// <summary>Creates the default preferences backend.</summary>
        public static ISaveStorageBackend CreateDefaultBackend()
        {
            if (Engine2DPlatform.IsBrowser())
            {
                return new BrowserSaveStorageBackend();
            }

            string baseDir = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (string.IsNullOrWhiteSpace(baseDir))
            {
                baseDir = Path.GetTempPath();
            }

            return new FileSaveStorageBackend(Path.Combine(baseDir, "Alis", "Preferences"));
        }

        /// <summary>Saves preferences, writing defaults and validating before commit.</summary>
        public bool Save(ScenePreferences preferences, out string error)
        {
            error = string.Empty;
            if (preferences == null)
            {
                error = "Preferences are null.";
                return false;
            }

            string json = ScenePreferencesCodec.Serialize(preferences);
            if (!ScenePreferencesCodec.TryDeserialize(json, out _, out error))
            {
                return false;
            }

            return _backend.TryWrite(Key, json, out error);
        }

        /// <summary>Loads preferences or returns normalized defaults when missing/corrupt.</summary>
        public bool TryLoad(out ScenePreferences preferences, out string error)
        {
            error = string.Empty;
            if (!_backend.TryRead(Key, out string json, out string readError))
            {
                preferences = new ScenePreferences();
                error = readError;
                return false;
            }

            if (!ScenePreferencesCodec.TryDeserialize(json, out preferences, out error))
            {
                preferences = new ScenePreferences();
                return false;
            }

            return true;
        }

        /// <summary>Loads preferences or returns defaults if unavailable/corrupt, recording the diagnostic in error.</summary>
        public ScenePreferences LoadOrDefault(out string diagnostic)
        {
            if (TryLoad(out ScenePreferences preferences, out diagnostic))
            {
                diagnostic = string.Empty;
                return preferences;
            }

            return new ScenePreferences();
        }

        /// <summary>Resets the stored preferences to defaults.</summary>
        public bool Reset(out string error)
        {
            ScenePreferences defaults = new ScenePreferences();
            return Save(defaults, out error);
        }
    }
}
