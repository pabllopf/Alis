using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Alis.App.Engine.Editor;
using Alis.Core.Aspect.Data.Localization;
using Alis.Core.Aspect.Logging.Abstractions;
using Alis.Core.Graphic.Backends;

namespace Alis.App.Engine.Engine2D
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
        public float SfxVolume { get; set; } = 0.8f;

        /// <summary>Gets or sets whether fullscreen is requested.</summary>
        public bool Fullscreen { get; set; }

        /// <summary>Gets or sets whether VSync is requested.</summary>
        public bool VSync { get; set; } = true;

        /// <summary>Gets or sets whether the editor grid is shown.</summary>
        public bool ShowGrid { get; set; } = true;

        /// <summary>Gets or sets the UI scale in 0.5..2.</summary>
        public float UiScale { get; set; } = 1f;

        /// <summary>Gets or sets the ambience bus volume in 0..1.</summary>
        public float AmbienceVolume { get; set; } = 0.8f;

        /// <summary>Gets or sets the voices bus volume in 0..1.</summary>
        public float VoicesVolume { get; set; } = 0.8f;

        /// <summary>Gets or sets whether the master audio bus is muted.</summary>
        public bool MasterMuted { get; set; }

        /// <summary>Gets or sets whether the music bus is muted.</summary>
        public bool MusicMuted { get; set; }

        /// <summary>Gets or sets whether the ambience bus is muted.</summary>
        public bool AmbienceMuted { get; set; }

        /// <summary>Gets or sets whether the effects bus is muted.</summary>
        public bool EffectsMuted { get; set; }

        /// <summary>Gets or sets whether the voices bus is muted.</summary>
        public bool VoicesMuted { get; set; }

        /// <summary>Gets or sets the maximum simultaneous audio voices.</summary>
        public int MaxAudioVoices { get; set; } = 24;

        /// <summary>Gets or sets whether spatial audio attenuation is applied.</summary>
        public bool SpatialAudioEnabled { get; set; } = true;

        /// <summary>Gets or sets the graphics quality preset name or Custom.</summary>
        public string GraphicsQuality { get; set; } = "High";

        /// <summary>Gets or sets the internal render resolution scale (0.25..2).</summary>
        public float RenderScale { get; set; } = 1f;

        /// <summary>Gets or sets the anti-aliasing mode (None/Ssaa2x/Ssaa4x).</summary>
        public string AntiAliasing { get; set; } = "None";

        /// <summary>Gets or sets the frame rate cap (0 = uncapped).</summary>
        public int TargetFps { get; set; } = 60;

        /// <summary>Gets or sets the window mode (Windowed/BorderlessFullscreen/ExclusiveFullscreen).</summary>
        public string WindowMode { get; set; } = "Windowed";

        /// <summary>Gets or sets the requested window width in logical pixels.</summary>
        public int ResolutionWidth { get; set; } = 1920;

        /// <summary>Gets or sets the requested window height in logical pixels.</summary>
        public int ResolutionHeight { get; set; } = 1080;

        /// <summary>Gets or sets the texture filtering mode (Nearest/Linear).</summary>
        public string TextureFilter { get; set; } = "Linear";

        /// <summary>Gets or sets whether offscreen objects are culled.</summary>
        public bool FrustumCulling { get; set; } = true;

        /// <summary>Gets or sets the extra culling margin in pixels.</summary>
        public int CullMargin { get; set; } = 64;

        /// <summary>Gets or sets whether consecutive draw calls are batched.</summary>
        public bool BatchDrawCalls { get; set; } = true;

        /// <summary>Gets or sets whether sprite/vector positions snap to whole pixels.</summary>
        public bool PixelPerfect { get; set; }

        /// <summary>Gets or sets the brightness multiplier (0.25..2).</summary>
        public float Brightness { get; set; } = 1f;

        /// <summary>Gets or sets the contrast multiplier (0.25..2).</summary>
        public float Contrast { get; set; } = 1f;

        /// <summary>Gets or sets the saturation multiplier (0..2).</summary>
        public float Saturation { get; set; } = 1f;

        /// <summary>Gets or sets the gamma correction (0.25..2.5).</summary>
        public float Gamma { get; set; } = 1f;

        /// <summary>Gets or sets the vignette strength (0..1).</summary>
        public float Vignette { get; set; }

        /// <summary>Gets or sets persisted input binding overrides JSON.</summary>
        public string InputOverridesJson { get; set; } = string.Empty;

        /// <summary>Gets or sets persisted editor shortcut overrides JSON.</summary>
        public string ShortcutOverridesJson { get; set; } = string.Empty;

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

        /// <summary>Gets or sets the diagnostic ring-buffer capacity.</summary>
        public int LogBufferCapacity { get; set; } = 1024;

        /// <summary>Gets or sets the editor theme preset (Dark, Midnight, Nord, Light, HighContrast, Custom).</summary>
        public string ThemePreset { get; set; } = "Dark";

        /// <summary>Gets or sets the accent color as #RRGGBB.</summary>
        public string AccentColor { get; set; } = "#3574F0";

        /// <summary>Gets or sets the editor chrome background color as #RRGGBB.</summary>
        public string BackgroundColor { get; set; } = "#1E1F22";

        /// <summary>Gets or sets the panel color as #RRGGBB.</summary>
        public string PanelColor { get; set; } = "#2B2D30";

        /// <summary>Gets or sets the raised panel color as #RRGGBB.</summary>
        public string PanelAltColor { get; set; } = "#313338";

        /// <summary>Gets or sets the scene canvas color as #RRGGBB.</summary>
        public string CanvasColor { get; set; } = "#191A1C";

        /// <summary>Gets or sets the primary text color as #RRGGBB.</summary>
        public string TextColor { get; set; } = "#DFE1E5";

        /// <summary>Gets or sets the selection highlight color as #RRGGBB.</summary>
        public string SelectionColor { get; set; } = "#2E436E";

        /// <summary>Gets or sets the success state color as #RRGGBB.</summary>
        public string SuccessColor { get; set; } = "#57965C";

        /// <summary>Gets or sets the warning state color as #RRGGBB.</summary>
        public string WarningColor { get; set; } = "#E5A13A";

        /// <summary>Gets or sets the error state color as #RRGGBB.</summary>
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

        /// <summary>Gets the configured corner radius in pixels (0..12).</summary>
        public int CornerRadius { get; set; } = 4;

        /// <summary>Gets or sets whether compact UI spacing is enabled.</summary>
        public bool CompactDensity { get; set; }

        /// <summary>Gets or sets the active saved custom style name, or empty for built-ins.</summary>
        public string ActiveStyleName { get; set; } = string.Empty;

        /// <summary>Gets or sets the serialized full ImGui style overrides snapshot.</summary>
        public string ImGuiStyleOverridesJson { get; set; } = string.Empty;

        /// <summary>Gets or sets whether grid snapping is enabled in the scene view.</summary>
        public bool SnapToGrid { get; set; } = true;

        /// <summary>Gets or sets the scene grid spacing.</summary>
        public float GridSize { get; set; } = 32f;

        /// <summary>Gets or sets the scene snap increment.</summary>
        public float SnapStep { get; set; } = 16f;

        /// <summary>Gets or sets whether selection outlines and transform gizmos are shown.</summary>
        public bool ShowSelectionGizmos { get; set; } = true;

        /// <summary>Gets or sets whether the mouse wheel zooms the scene view.</summary>
        public bool MouseWheelZoom { get; set; } = true;

        /// <summary>Gets or sets whether mouse wheel zoom direction is inverted.</summary>
        public bool InvertZoomDirection { get; set; }

        /// <summary>Gets or sets the multiplicative scene zoom step.</summary>
        public float ZoomStep { get; set; } = 1.12f;

        /// <summary>Gets or sets the scene pan speed multiplier.</summary>
        public float PanSpeed { get; set; } = 1f;

        /// <summary>Gets or sets whether the code editor shows line numbers.</summary>
        public bool ShowLineNumbers { get; set; } = true;

        /// <summary>Gets or sets whether the code editor applies semantic syntax colors.</summary>
        public bool SyntaxHighlighting { get; set; } = true;

        /// <summary>Gets or sets whether the code editor auto-closes brackets and quotes.</summary>
        public bool AutoClosingPairs { get; set; } = true;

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

            float ambience = Clamp01(AmbienceVolume);
            float voices = Clamp01(VoicesVolume);
            if (ambience != AmbienceVolume)
            {
                AmbienceVolume = ambience;
                changed = true;
            }

            if (voices != VoicesVolume)
            {
                VoicesVolume = voices;
                changed = true;
            }

            int maxVoices = ClampInt(MaxAudioVoices, 1, 256);
            if (maxVoices != MaxAudioVoices)
            {
                MaxAudioVoices = maxVoices;
                changed = true;
            }

            string quality = CanonicalEnum(GraphicsQuality, GraphicsQualityPreset.High).ToString();
            if (!string.Equals(GraphicsQuality, quality, StringComparison.Ordinal))
            {
                GraphicsQuality = quality;
                changed = true;
            }

            float renderScale = ClampFloat(RenderScale, 0.25f, 2f, 1f);
            if (renderScale != RenderScale || float.IsNaN(RenderScale) || float.IsInfinity(RenderScale))
            {
                RenderScale = renderScale;
                changed = true;
            }

            string antiAliasing = CanonicalEnum(AntiAliasing, GraphicsAntiAliasing.None).ToString();
            if (!string.Equals(AntiAliasing, antiAliasing, StringComparison.Ordinal))
            {
                AntiAliasing = antiAliasing;
                changed = true;
            }

            int targetFps = ClampInt(TargetFps, 0, 1000);
            if (targetFps != TargetFps)
            {
                TargetFps = targetFps;
                changed = true;
            }

            GraphicsWindowMode windowMode;
            if (!TryParseEnum(WindowMode, out windowMode))
            {
                windowMode = Fullscreen ? GraphicsWindowMode.BorderlessFullscreen : GraphicsWindowMode.Windowed;
                changed = true;
            }

            if (Fullscreen && windowMode == GraphicsWindowMode.Windowed)
            {
                windowMode = GraphicsWindowMode.BorderlessFullscreen;
                changed = true;
            }
            else if (!Fullscreen && windowMode != GraphicsWindowMode.Windowed)
            {
                windowMode = GraphicsWindowMode.Windowed;
                changed = true;
            }

            string windowModeName = windowMode.ToString();
            if (!string.Equals(WindowMode, windowModeName, StringComparison.Ordinal))
            {
                WindowMode = windowModeName;
                changed = true;
            }

            int width = ClampInt(ResolutionWidth, 320, 7680);
            if (width != ResolutionWidth)
            {
                ResolutionWidth = width;
                changed = true;
            }

            int height = ClampInt(ResolutionHeight, 240, 4320);
            if (height != ResolutionHeight)
            {
                ResolutionHeight = height;
                changed = true;
            }

            string filter = CanonicalEnum(TextureFilter, GraphicsTextureFilter.Linear).ToString();
            if (!string.Equals(TextureFilter, filter, StringComparison.Ordinal))
            {
                TextureFilter = filter;
                changed = true;
            }

            int cullMargin = ClampInt(CullMargin, 0, 512);
            if (cullMargin != CullMargin)
            {
                CullMargin = cullMargin;
                changed = true;
            }

            float brightness = ClampFloat(Brightness, 0.25f, 2f, 1f);
            if (brightness != Brightness || float.IsNaN(Brightness) || float.IsInfinity(Brightness))
            {
                Brightness = brightness;
                changed = true;
            }

            float contrast = ClampFloat(Contrast, 0.25f, 2f, 1f);
            if (contrast != Contrast || float.IsNaN(Contrast) || float.IsInfinity(Contrast))
            {
                Contrast = contrast;
                changed = true;
            }

            float saturation = ClampFloat(Saturation, 0f, 2f, 1f);
            if (saturation != Saturation || float.IsNaN(Saturation) || float.IsInfinity(Saturation))
            {
                Saturation = saturation;
                changed = true;
            }

            float gamma = ClampFloat(Gamma, 0.25f, 2.5f, 1f);
            if (gamma != Gamma || float.IsNaN(Gamma) || float.IsInfinity(Gamma))
            {
                Gamma = gamma;
                changed = true;
            }

            float vignette = ClampFloat(Vignette, 0f, 1f, 0f);
            if (vignette != Vignette || float.IsNaN(Vignette) || float.IsInfinity(Vignette))
            {
                Vignette = vignette;
                changed = true;
            }

            if (InputOverridesJson == null)
            {
                InputOverridesJson = string.Empty;
                changed = true;
            }

            if (ShortcutOverridesJson == null)
            {
                ShortcutOverridesJson = string.Empty;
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

            int bufferCapacity = ClampInt(LogBufferCapacity, 64, 65536);
            if (bufferCapacity != LogBufferCapacity)
            {
                LogBufferCapacity = bufferCapacity;
                changed = true;
            }

            NormalizeAppearance(ref changed);
            NormalizeEditorView(ref changed);
            return changed;
        }

        /// <summary>Normalizes appearance, color and code-editor settings.</summary>
        private bool NormalizeAppearance(ref bool changed)
        {
            string preset = (ThemePreset ?? string.Empty).Trim();
            if (!IsKnownThemePreset(preset))
            {
                preset = "Dark";
            }

            if (!string.Equals(ThemePreset, preset, StringComparison.Ordinal))
            {
                ThemePreset = preset;
                changed = true;
            }

            changed |= NormalizeColor(AccentColor, "#3574F0", value => AccentColor = value);
            changed |= NormalizeColor(BackgroundColor, "#1E1F22", value => BackgroundColor = value);
            changed |= NormalizeColor(PanelColor, "#2B2D30", value => PanelColor = value);
            changed |= NormalizeColor(PanelAltColor, "#313338", value => PanelAltColor = value);
            changed |= NormalizeColor(CanvasColor, "#191A1C", value => CanvasColor = value);
            changed |= NormalizeColor(TextColor, "#DFE1E5", value => TextColor = value);
            changed |= NormalizeColor(SelectionColor, "#2E436E", value => SelectionColor = value);
            changed |= NormalizeColor(SuccessColor, "#57965C", value => SuccessColor = value);
            changed |= NormalizeColor(WarningColor, "#E5A13A", value => WarningColor = value);
            changed |= NormalizeColor(ErrorColor, "#F75464", value => ErrorColor = value);
            changed |= NormalizeColor(SyntaxKeywordColor, "#CF8E6D", value => SyntaxKeywordColor = value);
            changed |= NormalizeColor(SyntaxTypeColor, "#B5BCF0", value => SyntaxTypeColor = value);
            changed |= NormalizeColor(SyntaxMethodColor, "#56A8F5", value => SyntaxMethodColor = value);
            changed |= NormalizeColor(SyntaxStringColor, "#6AAB73", value => SyntaxStringColor = value);
            changed |= NormalizeColor(SyntaxNumberColor, "#2AACB8", value => SyntaxNumberColor = value);
            changed |= NormalizeColor(SyntaxCommentColor, "#7A7E85", value => SyntaxCommentColor = value);
            changed |= NormalizeColor(SyntaxPreprocessorColor, "#B3AE60", value => SyntaxPreprocessorColor = value);

            int rounding = ClampInt(CornerRadius, 0, 12);
            if (rounding != CornerRadius)
            {
                CornerRadius = rounding;
                changed = true;
            }

            string activeStyle = (ActiveStyleName ?? string.Empty).Trim();
            if (activeStyle.Length > 64)
            {
                activeStyle = activeStyle.Substring(0, 64);
            }

            if (!string.Equals(ActiveStyleName, activeStyle, StringComparison.Ordinal))
            {
                ActiveStyleName = activeStyle;
                changed = true;
            }

            if (ImGuiStyleOverridesJson == null)
            {
                ImGuiStyleOverridesJson = string.Empty;
                changed = true;
            }
            else if (ImGuiStyleOverridesJson.Length > 0)
            {
                if (EditorStyleProfile.TryParse(ImGuiStyleOverridesJson, out EditorStyleProfile profile, out _))
                {
                    string canonical = profile.ToJson();
                    if (!string.Equals(ImGuiStyleOverridesJson, canonical, StringComparison.Ordinal))
                    {
                        ImGuiStyleOverridesJson = canonical;
                        changed = true;
                    }
                }
                else
                {
                    ImGuiStyleOverridesJson = string.Empty;
                    changed = true;
                }
            }

            return false;
        }

        /// <summary>Normalizes scene and code editor interaction settings.</summary>
        private bool NormalizeEditorView(ref bool changed)
        {
            float grid = ClampFloat(GridSize, 4f, 512f, 32f);
            if (grid != GridSize || float.IsNaN(GridSize) || float.IsInfinity(GridSize))
            {
                GridSize = grid;
                changed = true;
            }

            float snap = ClampFloat(SnapStep, 1f, 256f, 16f);
            if (snap != SnapStep || float.IsNaN(SnapStep) || float.IsInfinity(SnapStep))
            {
                SnapStep = snap;
                changed = true;
            }

            float zoom = ClampFloat(ZoomStep, 1.01f, 2f, 1.12f);
            if (zoom != ZoomStep || float.IsNaN(ZoomStep) || float.IsInfinity(ZoomStep))
            {
                ZoomStep = zoom;
                changed = true;
            }

            float pan = ClampFloat(PanSpeed, 0.1f, 5f, 1f);
            if (pan != PanSpeed || float.IsNaN(PanSpeed) || float.IsInfinity(PanSpeed))
            {
                PanSpeed = pan;
                changed = true;
            }

            return false;
        }

        /// <summary>Returns whether the supplied theme preset name is supported.</summary>
        public static bool IsKnownThemePreset(string preset)
        {
            return string.Equals(preset, "Dark", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(preset, "Midnight", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(preset, "Nord", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(preset, "Light", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(preset, "HighContrast", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(preset, "Dracula", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(preset, "Monokai", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(preset, "SolarizedDark", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(preset, "SolarizedLight", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(preset, "Gruvbox", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(preset, "OneDark", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(preset, "Classic", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(preset, "Custom", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Normalizes a #RRGGBB color string in place.</summary>
        private static bool NormalizeColor(string current, string fallback, Action<string> assign)
        {
            string normalized = NormalizeHexColor(current, fallback);
            if (string.Equals(current, normalized, StringComparison.Ordinal))
            {
                return false;
            }

            assign(normalized);
            return true;
        }

        /// <summary>Normalizes a #RRGGBB color string or returns the fallback.</summary>
        public static string NormalizeHexColor(string value, string fallback = "#FFFFFF")
        {
            string candidate = (value ?? string.Empty).Trim();
            if (candidate.Length == 0)
            {
                return fallback;
            }

            if (!candidate.StartsWith("#", StringComparison.Ordinal))
            {
                candidate = "#" + candidate;
            }

            if (candidate.Length != 7)
            {
                return fallback;
            }

            for (int i = 1; i < candidate.Length; i++)
            {
                char c = candidate[i];
                bool hex = (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F');
                if (!hex)
                {
                    return fallback;
                }
            }

            return candidate.ToUpperInvariant();
        }

        /// <summary>Resets audio preferences to defaults.</summary>
        public void ResetAudio()
        {
            MasterVolume = 1f;
            MusicVolume = 0.8f;
            AmbienceVolume = 0.8f;
            SfxVolume = 0.8f;
            VoicesVolume = 0.8f;
            MasterMuted = false;
            MusicMuted = false;
            AmbienceMuted = false;
            EffectsMuted = false;
            VoicesMuted = false;
            MaxAudioVoices = 24;
            SpatialAudioEnabled = true;
        }

        /// <summary>Resets video/display preferences to defaults.</summary>
        public void ResetVideo()
        {
            Fullscreen = false;
            WindowMode = "Windowed";
            VSync = true;
            UiScale = 1f;
            GraphicsQuality = "High";
            RenderScale = 1f;
            AntiAliasing = "None";
            TargetFps = 60;
            ResolutionWidth = 1920;
            ResolutionHeight = 1080;
            TextureFilter = "Linear";
            FrustumCulling = true;
            CullMargin = 64;
            BatchDrawCalls = true;
            PixelPerfect = false;
            Brightness = 1f;
            Contrast = 1f;
            Saturation = 1f;
            Gamma = 1f;
            Vignette = 0f;
        }

        /// <summary>Resets appearance, theme colors and editor styling preferences to defaults.</summary>
        public void ResetAppearance()
        {
            ThemePreset = "Dark";
            AccentColor = "#3574F0";
            BackgroundColor = "#1E1F22";
            PanelColor = "#2B2D30";
            PanelAltColor = "#313338";
            CanvasColor = "#191A1C";
            TextColor = "#DFE1E5";
            SelectionColor = "#2E436E";
            SuccessColor = "#57965C";
            WarningColor = "#E5A13A";
            ErrorColor = "#F75464";
            SyntaxKeywordColor = "#CF8E6D";
            SyntaxTypeColor = "#B5BCF0";
            SyntaxMethodColor = "#56A8F5";
            SyntaxStringColor = "#6AAB73";
            SyntaxNumberColor = "#2AACB8";
            SyntaxCommentColor = "#7A7E85";
            SyntaxPreprocessorColor = "#B3AE60";
            CornerRadius = 4;
            CompactDensity = false;
            ActiveStyleName = string.Empty;
            ImGuiStyleOverridesJson = string.Empty;
        }

        /// <summary>Resets editor and input preferences to defaults.</summary>
        public void ResetInput()
        {
            ShowGrid = true;
            SnapToGrid = true;
            GridSize = 32f;
            SnapStep = 16f;
            ShowSelectionGizmos = true;
            MouseWheelZoom = true;
            InvertZoomDirection = false;
            ZoomStep = 1.12f;
            PanSpeed = 1f;
            ShowLineNumbers = true;
            SyntaxHighlighting = true;
            AutoClosingPairs = true;
            InputOverridesJson = string.Empty;
            ShortcutOverridesJson = string.Empty;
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
            LogBufferCapacity = 1024;
        }

        /// <summary>Resets every preference to defaults.</summary>
        public void ResetAll()
        {
            SchemaVersion = 1;
            LanguageCode = "en";
            ResetAudio();
            ResetVideo();
            ResetAppearance();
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
            AmbienceVolume = AmbienceVolume,
            VoicesVolume = VoicesVolume,
            MasterMuted = MasterMuted,
            MusicMuted = MusicMuted,
            AmbienceMuted = AmbienceMuted,
            EffectsMuted = EffectsMuted,
            VoicesMuted = VoicesMuted,
            MaxAudioVoices = MaxAudioVoices,
            SpatialAudioEnabled = SpatialAudioEnabled,
            GraphicsQuality = GraphicsQuality,
            RenderScale = RenderScale,
            AntiAliasing = AntiAliasing,
            TargetFps = TargetFps,
            WindowMode = WindowMode,
            ResolutionWidth = ResolutionWidth,
            ResolutionHeight = ResolutionHeight,
            TextureFilter = TextureFilter,
            FrustumCulling = FrustumCulling,
            CullMargin = CullMargin,
            BatchDrawCalls = BatchDrawCalls,
            PixelPerfect = PixelPerfect,
            Brightness = Brightness,
            Contrast = Contrast,
            Saturation = Saturation,
            Gamma = Gamma,
            Vignette = Vignette,
            InputOverridesJson = InputOverridesJson,
            ShortcutOverridesJson = ShortcutOverridesJson,
            TraceLevel = TraceLevel,
            EnableDebugValidation = EnableDebugValidation,
            StrictValidation = StrictValidation,
            WriteLogsToConsole = WriteLogsToConsole,
            WriteLogsToFile = WriteLogsToFile,
            LogFilePath = LogFilePath,
            LogBufferCapacity = LogBufferCapacity,
            ThemePreset = ThemePreset,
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
            ActiveStyleName = ActiveStyleName,
            ImGuiStyleOverridesJson = ImGuiStyleOverridesJson,
            SnapToGrid = SnapToGrid,
            GridSize = GridSize,
            SnapStep = SnapStep,
            ShowSelectionGizmos = ShowSelectionGizmos,
            MouseWheelZoom = MouseWheelZoom,
            InvertZoomDirection = InvertZoomDirection,
            ZoomStep = ZoomStep,
            PanSpeed = PanSpeed,
            ShowLineNumbers = ShowLineNumbers,
            SyntaxHighlighting = SyntaxHighlighting,
            AutoClosingPairs = AutoClosingPairs
        };

        /// <summary>Applies the language to the runtime localization service when available.</summary>
        public bool ApplyLocale()
        {
            Normalize();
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

        /// <summary>
        /// Clamps the 01 using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        /// <returns>The float</returns>
        private static float Clamp01(float value) =>
            float.IsNaN(value) ? 0f : value < 0f ? 0f : value > 1f ? 1f : value;

        /// <summary>
        /// Clamps the float using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        /// <param name="min">The min</param>
        /// <param name="max">The max</param>
        /// <param name="fallback">The fallback</param>
        /// <returns>The float</returns>
        private static float ClampFloat(float value, float min, float max, float fallback)
        {
            if (float.IsNaN(value) || float.IsInfinity(value))
            {
                return fallback;
            }

            return value < min ? min : value > max ? max : value;
        }

        /// <summary>
        /// Clamps the int using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        /// <param name="min">The min</param>
        /// <param name="max">The max</param>
        /// <returns>The int</returns>
        private static int ClampInt(int value, int min, int max) =>
            value < min ? min : value > max ? max : value;

        /// <summary>
        /// Tries the parse enum using the specified value
        /// </summary>
        /// <typeparam name="T">The </typeparam>
        /// <param name="value">The value</param>
        /// <param name="result">The result</param>
        /// <returns>The bool</returns>
        private static bool TryParseEnum<T>(string value, out T result) where T : struct, Enum
        {
            result = default(T);
            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            if (!Enum.TryParse(value.Trim(), true, out result))
            {
                return false;
            }

            return Enum.IsDefined(result);
        }

        /// <summary>
        /// Canonicals the enum using the specified value
        /// </summary>
        /// <typeparam name="T">The </typeparam>
        /// <param name="value">The value</param>
        /// <param name="fallback">The fallback</param>
        /// <returns>The</returns>
        private static T CanonicalEnum<T>(string value, T fallback) where T : struct, Enum =>
            TryParseEnum(value, out T parsed) ? parsed : fallback;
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
            AppendFloat(builder, ref first, "AmbienceVolume", preferences.AmbienceVolume);
            AppendFloat(builder, ref first, "VoicesVolume", preferences.VoicesVolume);
            AppendBool(builder, ref first, "MasterMuted", preferences.MasterMuted);
            AppendBool(builder, ref first, "MusicMuted", preferences.MusicMuted);
            AppendBool(builder, ref first, "AmbienceMuted", preferences.AmbienceMuted);
            AppendBool(builder, ref first, "EffectsMuted", preferences.EffectsMuted);
            AppendBool(builder, ref first, "VoicesMuted", preferences.VoicesMuted);
            AppendInt(builder, ref first, "MaxAudioVoices", preferences.MaxAudioVoices);
            AppendBool(builder, ref first, "SpatialAudioEnabled", preferences.SpatialAudioEnabled);
            AppendBool(builder, ref first, "Fullscreen", preferences.Fullscreen);
            AppendBool(builder, ref first, "VSync", preferences.VSync);
            AppendString(builder, ref first, "WindowMode", preferences.WindowMode);
            AppendString(builder, ref first, "GraphicsQuality", preferences.GraphicsQuality);
            AppendFloat(builder, ref first, "RenderScale", preferences.RenderScale);
            AppendString(builder, ref first, "AntiAliasing", preferences.AntiAliasing);
            AppendInt(builder, ref first, "TargetFps", preferences.TargetFps);
            AppendInt(builder, ref first, "ResolutionWidth", preferences.ResolutionWidth);
            AppendInt(builder, ref first, "ResolutionHeight", preferences.ResolutionHeight);
            AppendString(builder, ref first, "TextureFilter", preferences.TextureFilter);
            AppendBool(builder, ref first, "FrustumCulling", preferences.FrustumCulling);
            AppendInt(builder, ref first, "CullMargin", preferences.CullMargin);
            AppendBool(builder, ref first, "BatchDrawCalls", preferences.BatchDrawCalls);
            AppendBool(builder, ref first, "PixelPerfect", preferences.PixelPerfect);
            AppendFloat(builder, ref first, "Brightness", preferences.Brightness);
            AppendFloat(builder, ref first, "Contrast", preferences.Contrast);
            AppendFloat(builder, ref first, "Saturation", preferences.Saturation);
            AppendFloat(builder, ref first, "Gamma", preferences.Gamma);
            AppendFloat(builder, ref first, "Vignette", preferences.Vignette);
            AppendBool(builder, ref first, "ShowGrid", preferences.ShowGrid);
            AppendFloat(builder, ref first, "UiScale", preferences.UiScale);
            AppendString(builder, ref first, "InputOverridesJson", preferences.InputOverridesJson);
            AppendString(builder, ref first, "ShortcutOverridesJson", preferences.ShortcutOverridesJson);
            AppendString(builder, ref first, "TraceLevel", preferences.TraceLevel);
            AppendBool(builder, ref first, "EnableDebugValidation", preferences.EnableDebugValidation);
            AppendBool(builder, ref first, "StrictValidation", preferences.StrictValidation);
            AppendBool(builder, ref first, "WriteLogsToConsole", preferences.WriteLogsToConsole);
            AppendBool(builder, ref first, "WriteLogsToFile", preferences.WriteLogsToFile);
            AppendString(builder, ref first, "LogFilePath", preferences.LogFilePath);
            AppendInt(builder, ref first, "LogBufferCapacity", preferences.LogBufferCapacity);
            AppendString(builder, ref first, "ThemePreset", preferences.ThemePreset);
            AppendString(builder, ref first, "AccentColor", preferences.AccentColor);
            AppendString(builder, ref first, "BackgroundColor", preferences.BackgroundColor);
            AppendString(builder, ref first, "PanelColor", preferences.PanelColor);
            AppendString(builder, ref first, "PanelAltColor", preferences.PanelAltColor);
            AppendString(builder, ref first, "CanvasColor", preferences.CanvasColor);
            AppendString(builder, ref first, "TextColor", preferences.TextColor);
            AppendString(builder, ref first, "SelectionColor", preferences.SelectionColor);
            AppendString(builder, ref first, "SuccessColor", preferences.SuccessColor);
            AppendString(builder, ref first, "WarningColor", preferences.WarningColor);
            AppendString(builder, ref first, "ErrorColor", preferences.ErrorColor);
            AppendString(builder, ref first, "SyntaxKeywordColor", preferences.SyntaxKeywordColor);
            AppendString(builder, ref first, "SyntaxTypeColor", preferences.SyntaxTypeColor);
            AppendString(builder, ref first, "SyntaxMethodColor", preferences.SyntaxMethodColor);
            AppendString(builder, ref first, "SyntaxStringColor", preferences.SyntaxStringColor);
            AppendString(builder, ref first, "SyntaxNumberColor", preferences.SyntaxNumberColor);
            AppendString(builder, ref first, "SyntaxCommentColor", preferences.SyntaxCommentColor);
            AppendString(builder, ref first, "SyntaxPreprocessorColor", preferences.SyntaxPreprocessorColor);
            AppendInt(builder, ref first, "CornerRadius", preferences.CornerRadius);
            AppendBool(builder, ref first, "CompactDensity", preferences.CompactDensity);
            AppendString(builder, ref first, "ActiveStyleName", preferences.ActiveStyleName);
            AppendString(builder, ref first, "ImGuiStyleOverridesJson", preferences.ImGuiStyleOverridesJson);
            AppendBool(builder, ref first, "SnapToGrid", preferences.SnapToGrid);
            AppendFloat(builder, ref first, "GridSize", preferences.GridSize);
            AppendFloat(builder, ref first, "SnapStep", preferences.SnapStep);
            AppendBool(builder, ref first, "ShowSelectionGizmos", preferences.ShowSelectionGizmos);
            AppendBool(builder, ref first, "MouseWheelZoom", preferences.MouseWheelZoom);
            AppendBool(builder, ref first, "InvertZoomDirection", preferences.InvertZoomDirection);
            AppendFloat(builder, ref first, "ZoomStep", preferences.ZoomStep);
            AppendFloat(builder, ref first, "PanSpeed", preferences.PanSpeed);
            AppendBool(builder, ref first, "ShowLineNumbers", preferences.ShowLineNumbers);
            AppendBool(builder, ref first, "SyntaxHighlighting", preferences.SyntaxHighlighting);
            AppendBool(builder, ref first, "AutoClosingPairs", preferences.AutoClosingPairs);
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
                string[] floatFields =
                {
                    "MasterVolume", "MusicVolume", "SfxVolume", "AmbienceVolume", "VoicesVolume", "UiScale",
                    "RenderScale", "Brightness", "Contrast", "Saturation", "Gamma", "Vignette",
                    "GridSize", "SnapStep", "ZoomStep", "PanSpeed"
                };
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
                    SfxVolume = GetFloat(root, "SfxVolume", 0.8f),
                    AmbienceVolume = GetFloat(root, "AmbienceVolume", 0.8f),
                    VoicesVolume = GetFloat(root, "VoicesVolume", 0.8f),
                    MasterMuted = GetBool(root, "MasterMuted", false),
                    MusicMuted = GetBool(root, "MusicMuted", false),
                    AmbienceMuted = GetBool(root, "AmbienceMuted", false),
                    EffectsMuted = GetBool(root, "EffectsMuted", false),
                    VoicesMuted = GetBool(root, "VoicesMuted", false),
                    MaxAudioVoices = GetInt(root, "MaxAudioVoices", 24),
                    SpatialAudioEnabled = GetBool(root, "SpatialAudioEnabled", true),
                    Fullscreen = GetBool(root, "Fullscreen", false),
                    VSync = GetBool(root, "VSync", true),
                    ShowGrid = GetBool(root, "ShowGrid", true),
                    UiScale = GetFloat(root, "UiScale", 1f),
                    GraphicsQuality = GetString(root, "GraphicsQuality", "High"),
                    RenderScale = GetFloat(root, "RenderScale", 1f),
                    AntiAliasing = GetString(root, "AntiAliasing", "None"),
                    TargetFps = GetInt(root, "TargetFps", 60),
                    WindowMode = GetString(root, "WindowMode",
                        GetBool(root, "Fullscreen", false) ? "BorderlessFullscreen" : "Windowed"),
                    ResolutionWidth = GetInt(root, "ResolutionWidth", 1920),
                    ResolutionHeight = GetInt(root, "ResolutionHeight", 1080),
                    TextureFilter = GetString(root, "TextureFilter", "Linear"),
                    FrustumCulling = GetBool(root, "FrustumCulling", true),
                    CullMargin = GetInt(root, "CullMargin", 64),
                    BatchDrawCalls = GetBool(root, "BatchDrawCalls", true),
                    PixelPerfect = GetBool(root, "PixelPerfect", false),
                    Brightness = GetFloat(root, "Brightness", 1f),
                    Contrast = GetFloat(root, "Contrast", 1f),
                    Saturation = GetFloat(root, "Saturation", 1f),
                    Gamma = GetFloat(root, "Gamma", 1f),
                    Vignette = GetFloat(root, "Vignette", 0f),
                    InputOverridesJson = GetString(root, "InputOverridesJson", string.Empty),
                    ShortcutOverridesJson = GetString(root, "ShortcutOverridesJson", string.Empty),
                    TraceLevel = GetString(root, "TraceLevel", "Info"),
                    EnableDebugValidation = GetBool(root, "EnableDebugValidation", true),
                    StrictValidation = GetBool(root, "StrictValidation", true),
                    WriteLogsToConsole = GetBool(root, "WriteLogsToConsole", true),
                    WriteLogsToFile = GetBool(root, "WriteLogsToFile", false),
                    LogFilePath = GetString(root, "LogFilePath", string.Empty),
                    LogBufferCapacity = GetInt(root, "LogBufferCapacity", 1024),
                    ThemePreset = GetString(root, "ThemePreset", "Dark"),
                    AccentColor = GetString(root, "AccentColor", "#3574F0"),
                    BackgroundColor = GetString(root, "BackgroundColor", "#1E1F22"),
                    PanelColor = GetString(root, "PanelColor", "#2B2D30"),
                    PanelAltColor = GetString(root, "PanelAltColor", "#313338"),
                    CanvasColor = GetString(root, "CanvasColor", "#191A1C"),
                    TextColor = GetString(root, "TextColor", "#DFE1E5"),
                    SelectionColor = GetString(root, "SelectionColor", "#2E436E"),
                    SuccessColor = GetString(root, "SuccessColor", "#57965C"),
                    WarningColor = GetString(root, "WarningColor", "#E5A13A"),
                    ErrorColor = GetString(root, "ErrorColor", "#F75464"),
                    SyntaxKeywordColor = GetString(root, "SyntaxKeywordColor", "#CF8E6D"),
                    SyntaxTypeColor = GetString(root, "SyntaxTypeColor", "#B5BCF0"),
                    SyntaxMethodColor = GetString(root, "SyntaxMethodColor", "#56A8F5"),
                    SyntaxStringColor = GetString(root, "SyntaxStringColor", "#6AAB73"),
                    SyntaxNumberColor = GetString(root, "SyntaxNumberColor", "#2AACB8"),
                    SyntaxCommentColor = GetString(root, "SyntaxCommentColor", "#7A7E85"),
                    SyntaxPreprocessorColor = GetString(root, "SyntaxPreprocessorColor", "#B3AE60"),
                    CornerRadius = GetInt(root, "CornerRadius", 4),
                    CompactDensity = GetBool(root, "CompactDensity", false),
                    ActiveStyleName = GetString(root, "ActiveStyleName", string.Empty),
                    ImGuiStyleOverridesJson = GetString(root, "ImGuiStyleOverridesJson", string.Empty),
                    SnapToGrid = GetBool(root, "SnapToGrid", true),
                    GridSize = GetFloat(root, "GridSize", 32f),
                    SnapStep = GetFloat(root, "SnapStep", 16f),
                    ShowSelectionGizmos = GetBool(root, "ShowSelectionGizmos", true),
                    MouseWheelZoom = GetBool(root, "MouseWheelZoom", true),
                    InvertZoomDirection = GetBool(root, "InvertZoomDirection", false),
                    ZoomStep = GetFloat(root, "ZoomStep", 1.12f),
                    PanSpeed = GetFloat(root, "PanSpeed", 1f),
                    ShowLineNumbers = GetBool(root, "ShowLineNumbers", true),
                    SyntaxHighlighting = GetBool(root, "SyntaxHighlighting", true),
                    AutoClosingPairs = GetBool(root, "AutoClosingPairs", true)
                };
                if (!root.ContainsKey("Fullscreen") && root.ContainsKey("WindowMode"))
                {
                    result.Fullscreen = !string.Equals(result.WindowMode, "Windowed", StringComparison.OrdinalIgnoreCase);
                }

                if (result.SchemaVersion > 1)
                {
                    error = "Preferences schema version " + result.SchemaVersion + " is newer than supported 1.";
                    return false;
                }

                if (float.IsNaN(result.MasterVolume) || float.IsNaN(result.MusicVolume) ||
                    float.IsNaN(result.SfxVolume) || float.IsNaN(result.UiScale) ||
                    float.IsNaN(result.AmbienceVolume) || float.IsNaN(result.VoicesVolume) ||
                    float.IsNaN(result.RenderScale) || float.IsNaN(result.Brightness) ||
                    float.IsNaN(result.Contrast) || float.IsNaN(result.Saturation) ||
                    float.IsNaN(result.Gamma) || float.IsNaN(result.Vignette) ||
                    float.IsNaN(result.GridSize) || float.IsNaN(result.SnapStep) ||
                    float.IsNaN(result.ZoomStep) || float.IsNaN(result.PanSpeed))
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
        /// Gets the bool using the specified data
        /// </summary>
        /// <param name="data">The data</param>
        /// <param name="key">The key</param>
        /// <param name="fallback">The fallback</param>
        /// <returns>The bool</returns>
        private static bool GetBool(Dictionary<string, string> data, string key, bool fallback) =>
            data.TryGetValue(key, out string value) && bool.TryParse(value, out bool parsed) ? parsed : fallback;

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
            builder.Append('"').Append(name).Append("\":");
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
            builder.Append('"');
            string safe = value;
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
    }

    /// <summary>Preferences storage service separate from save slots.</summary>
    public sealed class ScenePreferencesStore
    {
        /// <summary>Storage key used by the preferences document.</summary>
        public const string Key = "preferences.json";

        /// <summary>
        /// The backend
        /// </summary>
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

            string baseDir = Engine2DPlatform.GetLocalApplicationData();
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
