using System;
using System.Collections.Generic;
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Engine2D;
using Alis.App.Engine.Extensions;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Graphic.Backends;
using Alis.Extension.Graphic.Ui;
using Alis.Extension.Graphic.Ui.Fonts;

using Alis.App.Engine.Localization;
using Alis.Core.Aspect.Data.Localization;
using Alis.Core.Aspect.Logging.Abstractions;

namespace Alis.App.Engine.Windows.Settings
{
    /// <summary>
    ///     The editor settings window.
    /// </summary>
    public class SettingsWindow : IWindow
    {
        /// <summary>
        /// The quality values
        /// </summary>
        private static readonly string[] QualityValues = {"Low", "Medium", "High", "Ultra", "Custom"};
        /// <summary>
        /// The anti aliasing values
        /// </summary>
        private static readonly string[] AntiAliasingValues = {"None", "Ssaa2x", "Ssaa4x"};
        /// <summary>
        /// The anti aliasing labels
        /// </summary>
        private static readonly string[] AntiAliasingLabels = {"None", "SSAA 2x", "SSAA 4x"};
        /// <summary>
        /// The window mode values
        /// </summary>
        private static readonly string[] WindowModeValues = {"Windowed", "BorderlessFullscreen", "ExclusiveFullscreen"};
        /// <summary>
        /// The window mode labels
        /// </summary>
        private static readonly string[] WindowModeLabels = {"Windowed", "Borderless fullscreen", "Exclusive fullscreen"};
        /// <summary>
        /// The texture filter values
        /// </summary>
        private static readonly string[] TextureFilterValues = {"Nearest", "Linear"};

        /// <summary>
        /// The preferences
        /// </summary>
        private ScenePreferences _preferences;
        /// <summary>
        /// The preference store
        /// </summary>
        private ScenePreferencesStore _preferenceStore;
        /// <summary>
        /// The empty
        /// </summary>
        private string _preferenceError = string.Empty;

        /// <summary>
        ///     The window name.
        /// </summary>
        public static string WindowName => $"{FontAwesome5.Wrench} {Loc.T("Settings")}###SettingsWindow";

        /// <summary>
        ///     Initializes a new instance of the <see cref="SettingsWindow" /> class.
        /// </summary>
        public SettingsWindow(SpaceWork spaceWork) => SpaceWork = spaceWork;

        /// <summary>
        ///     Gets the space work.
        /// </summary>
        public SpaceWork SpaceWork { get; }

        /// <summary>
        ///     Initializes this instance.
        /// </summary>
        public void Initialize()
        {
        }

        /// <summary>
        ///     Starts this instance.
        /// </summary>
        public void Start()
        {
        }

        /// <summary>
        ///     Renders the settings window.
        /// </summary>
        public void Render()
        {
            bool open = ImGui.Begin(WindowName, ImGuiWindowFlags.NoCollapse);
            if (!open)
            {
                ImGui.End();
                return;
            }

            EditorState editor = SpaceWork?.Editor;
            if (editor == null)
            {
                ImGui.End();
                return;
            }

            EditorUi.Section(Loc.T("Language"));
            LanguageInfo currentLanguage = null;
            IReadOnlyList<LanguageInfo> languages = Loc.Languages;
            for (int i = 0; i < languages.Count; i++)
            {
                if (languages[i].Code == Loc.CurrentLanguage)
                {
                    currentLanguage = languages[i];
                    break;
                }
            }

            ImGui.SetNextItemWidth(240f);
            if (ImGui.BeginCombo("##EditorLanguage", currentLanguage != null ? currentLanguage.NativeName : Loc.CurrentLanguage))
            {
                for (int i = 0; i < languages.Count; i++)
                {
                    LanguageInfo info = languages[i];
                    if (ImGui.Selectable(info.NativeName, info.Code == Loc.CurrentLanguage))
                    {
                        EngineLocalization.SetLanguage(info.Code);
                    }
                }

                ImGui.EndCombo();
            }

            ImGui.TextDisabled(Loc.T("Choose the interface language. Changes apply immediately."));
            if (!OperatingSystem.IsBrowser() && ImGui.SmallButton(Loc.T("Reload external translations") + "##reloadLocales"))
            {
                EngineLocalization.ReloadExternalCatalogs();
            }

            EditorUi.Section(Loc.T("2D Scene View"));
            bool showGrid = editor.ShowGrid;
            if (ImGui.Checkbox(Loc.T("Show Grid"), ref showGrid))
            {
                editor.ShowGrid = showGrid;
            }

            bool snap = editor.SnapEnabled;
            if (ImGui.Checkbox(Loc.T("Snap to Grid"), ref snap))
            {
                editor.SnapEnabled = snap;
            }

            float gridSize = editor.GridSize;
            if (ImGui.DragFloat(Loc.T("Grid Size"), ref gridSize, 0.5f, 4f, 512f))
            {
                editor.GridSize = gridSize;
            }

            float snapSize = editor.SnapSize;
            if (ImGui.DragFloat(Loc.T("Snap Step"), ref snapSize, 0.5f, 1f, 256f))
            {
                editor.SnapSize = snapSize;
            }

            EditorUi.Section(Loc.T("Scene"));
            float gravity = editor.Scene.Gravity;
            if (ImGui.DragFloat(Loc.T("Gravity"), ref gravity, 1f, -10000f, 10000f))
            {
                editor.Scene.Gravity = gravity;
            }

            ImGui.TextDisabled(Loc.F("Frames: {0}", ImGui.GetFrameCount()));

            EditorUi.Section(Loc.T("View"));
            if (ImGui.Button(Loc.T("Reset View")))
            {
                editor.ResetView();
            }

            ImGui.SameLine();
            if (ImGui.Button(Loc.T("Frame Scene")))
            {
                editor.FrameScene();
            }

            GraphicsBackendSettings.RegisterBackends();
            EditorUi.Section(Loc.T("Graphics API"));
            IGraphicsBackend activeBackend = GraphicsRuntime.Backend;
            ImGui.TextWrapped(Loc.F("Active: {0}", activeBackend != null ? activeBackend.DisplayName + " (" + activeBackend.Id + ")" : Loc.T("None")));
            ImGui.TextDisabled(Loc.T("The active API is selected at startup; the preference is applied on the next launch."));
            string preferredId = GraphicsBackendSettings.GetPreferredBackendId();
            IReadOnlyList<IGraphicsBackend> backends = GraphicsBackendRegistry.GetBackends();
            for (int i = 0; i < backends.Count; i++)
            {
                IGraphicsBackend backend = backends[i];
                bool selected = string.Equals(preferredId, backend.Id, StringComparison.OrdinalIgnoreCase);
                string label = (selected ? "[x] " : "[ ] ") + backend.DisplayName + "##graphicsBackend" + backend.Id;
                if (ImGui.SmallButton(label))
                {
                    GraphicsBackendSettings.SetPreferredBackendId(backend.Id);
                }

                ImGui.PushStyleColor(ImGuiCol.Text, EditorTheme.TextMuted);
                ImGui.TextWrapped((backend.IsAvailable ? Loc.T("Available: ") : Loc.T("Unavailable: ")) + backend.StatusMessage);
                ImGui.PopStyleColor();
            }

            if (ImGui.SmallButton(Loc.T("Use automatic backend") + "##graphicsBackendAuto"))
            {
                GraphicsBackendSettings.SetPreferredBackendId(string.Empty);
            }

            EditorUi.Section(Loc.T("Tool Windows"));
            ImGui.TextWrapped(Loc.T("Use the sidebar buttons to open and focus tool windows. Shift+click hides a tool window. Clicking diagnostics in the status bar opens the console filtered by severity."));
            if (ImGui.Button(Loc.T("Reset Tool Window Layout")))
            {
                SpaceWork?.ToolWindows?.RequestResetLayout();
            }

            EditorUi.Section(Loc.T("Extensions"));
            int enabledExtensions = SpaceWork?.ExtensionsWindow != null
                ? SpaceWork.ExtensionsWindow.GetEnabledCount()
                : ProjectExtensionStore.CountEnabled(SpaceWork?.Project.Path ?? string.Empty);
            ImGui.TextWrapped(Loc.F("Enabled {0} of {1} extensions for this project.",
                enabledExtensions, EngineExtensionCatalog.All.Count));
            if (ImGui.Button(Loc.T("Manage extensions...") + "##settingsManageExtensions"))
            {
                SpaceWork?.ToolWindows?.ShowAndFocus(EditorToolWindowId.Extensions);
            }

            if (SpaceWork?.IsAiAgentExtensionEnabled == true)
            {
                EditorUi.Section(Loc.T("Agents"));
                ImGui.TextWrapped("Configure the embedded MCP server and OpenCode local-model integration for the active project.");
                if (ImGui.Button(Loc.T("Manage agents...") + "##settingsManageAgents"))
                {
                    SpaceWork?.ToolWindows?.ShowAndFocus(EditorToolWindowId.Agents);
                }
            }

            EditorUi.Section(Loc.T("Diagnostics and traces"));
            EnsureDiagnosticsPreferences();
            if (EngineBuildInfo.IsDebugBuild)
            {
                ImGui.PushStyleColor(ImGuiCol.Text, EditorTheme.Error);
                ImGui.TextWrapped(Loc.T("Debug build: do not distribute"));
                ImGui.PopStyleColor();
            }
            else
            {
                ImGui.TextDisabled(Loc.T("Release build"));
            }

            LogLevel currentLevel = EngineDiagnostics.Options.TraceLevel;
            ImGui.SetNextItemWidth(180f);
            if (ImGui.BeginCombo("##engineTraceLevel", Loc.T(EngineDiagnostics.LevelName(currentLevel))))
            {
                LogLevel[] levels =
                {
                    LogLevel.None, LogLevel.Critical, LogLevel.Error, LogLevel.Warning, LogLevel.Info,
                    LogLevel.Debug, LogLevel.Trace
                };
                for (int i = 0; i < levels.Length; i++)
                {
                    LogLevel level = levels[i];
                    bool selected = level == currentLevel;
                    if (ImGui.Selectable(Loc.T(EngineDiagnostics.LevelName(level)) + "##traceLevel" + i, selected))
                    {
                        _preferences.TraceLevel = EngineDiagnostics.LevelName(level);
                        ApplyAndSaveDiagnostics();
                    }
                }

                ImGui.EndCombo();
            }

            ImGui.TextDisabled(Loc.T("Trace: most detailed. Info: normal. Warning/Error/Critical: only problems. Off: disables logs."));

            bool debugValidation = _preferences.EnableDebugValidation;
            if (ImGui.Checkbox(Loc.T("Enable debug validations"), ref debugValidation))
            {
                _preferences.EnableDebugValidation = debugValidation;
                ApplyAndSaveDiagnostics();
            }

            bool strictValidation = _preferences.StrictValidation;
            if (ImGui.Checkbox(Loc.T("Strict validation (Debug)"), ref strictValidation))
            {
                _preferences.StrictValidation = strictValidation;
                ApplyAndSaveDiagnostics();
            }

            bool consoleLogs = _preferences.WriteLogsToConsole;
            if (ImGui.Checkbox(Loc.T("Write logs to console"), ref consoleLogs))
            {
                _preferences.WriteLogsToConsole = consoleLogs;
                ApplyAndSaveDiagnostics();
            }

            bool fileLogs = _preferences.WriteLogsToFile;
            if (ImGui.Checkbox(Loc.T("Write logs to file"), ref fileLogs))
            {
                _preferences.WriteLogsToFile = fileLogs;
                ApplyAndSaveDiagnostics();
            }

            RenderGraphicsPreferences();
            RenderAudioPreferences();

            if (!string.IsNullOrEmpty(_preferenceError))
            {
                ImGui.PushStyleColor(ImGuiCol.Text, EditorTheme.Error);
                ImGui.TextWrapped(_preferenceError);
                ImGui.PopStyleColor();
            }

            EngineDiagnosticsStatistics stats = EngineDiagnostics.GetStatistics();
            ImGui.TextDisabled(Loc.F("Logs: {0} · warnings {1} · errors {2} · dropped {3}",
                stats.TotalLogged, stats.Warnings, stats.Errors, stats.Dropped));

            ImGui.End();
        }

        /// <summary>
        /// Renders the graphics preferences
        /// </summary>
        private void RenderGraphicsPreferences()
        {
            EditorUi.Section(Loc.T("Graphics"));
            ImGui.TextDisabled(Loc.T("Display & performance"));

            if (DrawChoice("graphicsQuality", "Quality preset", QualityValues, QualityValues,
                    _preferences.GraphicsQuality, out string quality))
            {
                GraphicsQualityPreset preset;
                if (quality == "Custom" || !Enum.TryParse(quality, true, out preset) ||
                    preset == GraphicsQualityPreset.Custom)
                {
                    _preferences.GraphicsQuality = "Custom";
                }
                else
                {
                    EngineRuntimeSettings.ApplyGraphicsPreset(_preferences, preset);
                }

                ApplyAndSaveDiagnostics(false);
            }

            float renderScale = _preferences.RenderScale;
            if (ImGui.DragFloat(Loc.T("Render scale") + "##renderScale", ref renderScale, 0.01f, 0.25f, 2f, "%.2f"))
            {
                _preferences.RenderScale = renderScale;
                MarkGraphicsCustom();
                ApplyAndSaveDiagnostics(false);
            }

            if (DrawChoice("antiAliasing", "Anti-aliasing", AntiAliasingValues, AntiAliasingLabels,
                    _preferences.AntiAliasing, out string antiAliasing))
            {
                _preferences.AntiAliasing = antiAliasing;
                MarkGraphicsCustom();
                ApplyAndSaveDiagnostics(false);
            }

            int targetFps = _preferences.TargetFps;
            if (ImGui.DragInt(Loc.T("Target FPS") + "##targetFps", ref targetFps, 1f, 0, 480, "%d"))
            {
                _preferences.TargetFps = targetFps;
                ApplyAndSaveDiagnostics(false);
            }

            bool vsync = _preferences.VSync;
            if (ImGui.Checkbox(Loc.T("VSync") + "##vsync", ref vsync))
            {
                _preferences.VSync = vsync;
                ApplyAndSaveDiagnostics(true);
            }

            if (DrawChoice("windowMode", "Window mode", WindowModeValues, WindowModeLabels,
                    _preferences.WindowMode, out string windowMode))
            {
                _preferences.WindowMode = windowMode;
                _preferences.Fullscreen = !string.Equals(windowMode, "Windowed", StringComparison.Ordinal);
                ApplyAndSaveDiagnostics(true);
            }

            int resolutionWidth = _preferences.ResolutionWidth;
            if (ImGui.DragInt(Loc.T("Resolution width") + "##resolutionWidth", ref resolutionWidth, 8f, 320, 7680, "%d"))
            {
                _preferences.ResolutionWidth = resolutionWidth;
                ApplyAndSaveDiagnostics(true);
            }

            int resolutionHeight = _preferences.ResolutionHeight;
            if (ImGui.DragInt(Loc.T("Resolution height") + "##resolutionHeight", ref resolutionHeight, 8f, 240, 4320, "%d"))
            {
                _preferences.ResolutionHeight = resolutionHeight;
                ApplyAndSaveDiagnostics(true);
            }

            ImGui.TextDisabled(Loc.T("Resolution and fullscreen are applied immediately on desktop; restart if unsupported."));

            if (DrawChoice("textureFilter", "Texture filtering", TextureFilterValues, TextureFilterValues,
                    _preferences.TextureFilter, out string textureFilter))
            {
                _preferences.TextureFilter = textureFilter;
                MarkGraphicsCustom();
                ApplyAndSaveDiagnostics(false);
            }

            bool frustumCulling = _preferences.FrustumCulling;
            if (ImGui.Checkbox(Loc.T("Frustum culling") + "##frustumCulling", ref frustumCulling))
            {
                _preferences.FrustumCulling = frustumCulling;
                MarkGraphicsCustom();
                ApplyAndSaveDiagnostics(false);
            }

            int cullMargin = _preferences.CullMargin;
            if (ImGui.DragInt(Loc.T("Cull margin (px)") + "##cullMargin", ref cullMargin, 1f, 0, 512, "%d"))
            {
                _preferences.CullMargin = cullMargin;
                MarkGraphicsCustom();
                ApplyAndSaveDiagnostics(false);
            }

            bool batchDrawCalls = _preferences.BatchDrawCalls;
            if (ImGui.Checkbox(Loc.T("Batch draw calls") + "##batchDrawCalls", ref batchDrawCalls))
            {
                _preferences.BatchDrawCalls = batchDrawCalls;
                MarkGraphicsCustom();
                ApplyAndSaveDiagnostics(false);
            }

            bool pixelPerfect = _preferences.PixelPerfect;
            if (ImGui.Checkbox(Loc.T("Pixel perfect") + "##pixelPerfect", ref pixelPerfect))
            {
                _preferences.PixelPerfect = pixelPerfect;
                MarkGraphicsCustom();
                ApplyAndSaveDiagnostics(false);
            }

            ImGui.TextDisabled(Loc.T("Color and post-processing"));
            bool colorChanged = false;
            float brightness = _preferences.Brightness;
            if (ImGui.DragFloat(Loc.T("Brightness") + "##brightness", ref brightness, 0.01f, 0.25f, 2f, "%.2f"))
            {
                _preferences.Brightness = brightness;
                colorChanged = true;
            }

            float contrast = _preferences.Contrast;
            if (ImGui.DragFloat(Loc.T("Contrast") + "##contrast", ref contrast, 0.01f, 0.25f, 2f, "%.2f"))
            {
                _preferences.Contrast = contrast;
                colorChanged = true;
            }

            float saturation = _preferences.Saturation;
            if (ImGui.DragFloat(Loc.T("Saturation") + "##saturation", ref saturation, 0.01f, 0f, 2f, "%.2f"))
            {
                _preferences.Saturation = saturation;
                colorChanged = true;
            }

            float gamma = _preferences.Gamma;
            if (ImGui.DragFloat(Loc.T("Gamma") + "##gamma", ref gamma, 0.01f, 0.25f, 2.5f, "%.2f"))
            {
                _preferences.Gamma = gamma;
                colorChanged = true;
            }

            float vignette = _preferences.Vignette;
            if (ImGui.DragFloat(Loc.T("Vignette") + "##vignette", ref vignette, 0.01f, 0f, 1f, "%.2f"))
            {
                _preferences.Vignette = vignette;
                colorChanged = true;
            }

            if (colorChanged)
            {
                MarkGraphicsCustom();
                ApplyAndSaveDiagnostics(false);
            }

            if (ImGui.Button(Loc.T("Reset graphics") + "##resetGraphics"))
            {
                float uiScale = _preferences.UiScale;
                _preferences.ResetVideo();
                _preferences.UiScale = uiScale;
                ApplyAndSaveDiagnostics(true);
            }
        }

        /// <summary>
        /// Renders the audio preferences
        /// </summary>
        private void RenderAudioPreferences()
        {
            EditorUi.Section(Loc.T("Audio"));
            ImGui.TextDisabled(Loc.T("Audio mixer"));
            bool changed = false;

            if (DrawMixerBus("master", "Master volume", "Mute master", _preferences.MasterVolume,
                    _preferences.MasterMuted, out float masterVolume, out bool masterMuted))
            {
                _preferences.MasterVolume = masterVolume;
                _preferences.MasterMuted = masterMuted;
                changed = true;
            }

            if (DrawMixerBus("music", "Music volume", "Mute music", _preferences.MusicVolume,
                    _preferences.MusicMuted, out float musicVolume, out bool musicMuted))
            {
                _preferences.MusicVolume = musicVolume;
                _preferences.MusicMuted = musicMuted;
                changed = true;
            }

            if (DrawMixerBus("ambience", "Ambience volume", "Mute ambience", _preferences.AmbienceVolume,
                    _preferences.AmbienceMuted, out float ambienceVolume, out bool ambienceMuted))
            {
                _preferences.AmbienceVolume = ambienceVolume;
                _preferences.AmbienceMuted = ambienceMuted;
                changed = true;
            }

            if (DrawMixerBus("effects", "Effects volume", "Mute effects", _preferences.SfxVolume,
                    _preferences.EffectsMuted, out float effectsVolume, out bool effectsMuted))
            {
                _preferences.SfxVolume = effectsVolume;
                _preferences.EffectsMuted = effectsMuted;
                changed = true;
            }

            if (DrawMixerBus("voices", "Voices volume", "Mute voices", _preferences.VoicesVolume,
                    _preferences.VoicesMuted, out float voicesVolume, out bool voicesMuted))
            {
                _preferences.VoicesVolume = voicesVolume;
                _preferences.VoicesMuted = voicesMuted;
                changed = true;
            }

            if (changed)
            {
                ApplyAndSaveDiagnostics(false);
            }

            int maxVoices = _preferences.MaxAudioVoices;
            if (ImGui.DragInt(Loc.T("Max voices") + "##maxVoices", ref maxVoices, 1f, 1, 256, "%d"))
            {
                _preferences.MaxAudioVoices = maxVoices;
                ApplyAndSaveDiagnostics(false);
            }

            bool spatialAudio = _preferences.SpatialAudioEnabled;
            if (ImGui.Checkbox(Loc.T("Spatial audio") + "##spatialAudio", ref spatialAudio))
            {
                _preferences.SpatialAudioEnabled = spatialAudio;
                ApplyAndSaveDiagnostics(false);
            }

            if (ImGui.Button(Loc.T("Reset audio") + "##resetAudio"))
            {
                _preferences.ResetAudio();
                ApplyAndSaveDiagnostics(false);
            }
        }

        /// <summary>
        /// Marks the graphics custom
        /// </summary>
        private void MarkGraphicsCustom()
        {
            _preferences.GraphicsQuality = "Custom";
        }

        /// <summary>
        /// Draws the choice using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <param name="labelKey">The label key</param>
        /// <param name="values">The values</param>
        /// <param name="displayKeys">The display keys</param>
        /// <param name="current">The current</param>
        /// <param name="selected">The selected</param>
        /// <returns>The changed</returns>
        private static bool DrawChoice(string id, string labelKey, string[] values, string[] displayKeys,
            string current, out string selected)
        {
            selected = current;
            string previewKey = current;
            for (int i = 0; i < values.Length; i++)
            {
                if (string.Equals(values[i], current, StringComparison.OrdinalIgnoreCase))
                {
                    previewKey = displayKeys[i];
                    break;
                }
            }

            ImGui.SetNextItemWidth(220f);
            bool changed = false;
            if (ImGui.BeginCombo(Loc.T(labelKey) + "##" + id, Loc.T(previewKey)))
            {
                for (int i = 0; i < values.Length; i++)
                {
                    bool isSelected = string.Equals(values[i], current, StringComparison.OrdinalIgnoreCase);
                    if (ImGui.Selectable(Loc.T(displayKeys[i]) + "##" + id + i, isSelected))
                    {
                        selected = values[i];
                        changed = true;
                    }
                }

                ImGui.EndCombo();
            }

            return changed;
        }

        /// <summary>
        /// Draws the mixer bus using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <param name="volumeKey">The volume key</param>
        /// <param name="muteKey">The mute key</param>
        /// <param name="currentVolume">The current volume</param>
        /// <param name="currentMuted">The current muted</param>
        /// <param name="newVolume">The new volume</param>
        /// <param name="newMuted">The new muted</param>
        /// <returns>The bool</returns>
        private static bool DrawMixerBus(string id, string volumeKey, string muteKey, float currentVolume,
            bool currentMuted, out float newVolume, out bool newMuted)
        {
            float volume = currentVolume;
            bool muted = currentMuted;
            ImGui.SetNextItemWidth(160f);
            bool volumeChanged = ImGui.DragFloat(Loc.T(volumeKey) + "##vol" + id, ref volume, 0.01f, 0f, 1f, "%.2f");
            ImGui.SameLine();
            bool muteChanged = ImGui.Checkbox(Loc.T(muteKey) + "##mute" + id, ref muted);
            newVolume = volumeChanged ? volume : currentVolume;
            newMuted = muteChanged ? muted : currentMuted;
            return volumeChanged || muteChanged;
        }

        /// <summary>
        /// Ensures the diagnostics preferences
        /// </summary>
        private void EnsureDiagnosticsPreferences()
        {
            if (_preferences != null)
            {
                return;
            }

            try
            {
                _preferenceStore = new ScenePreferencesStore();
                _preferences = _preferenceStore.LoadOrDefault(out string diagnostic);
                if (!string.IsNullOrEmpty(diagnostic) &&
                    diagnostic.IndexOf("not found", StringComparison.OrdinalIgnoreCase) < 0)
                {
                    EngineDiagnostics.Warning("Settings", "PREFERENCES_LOAD_FALLBACK", diagnostic);
                }

            }
            catch (Exception exception)
            {
                _preferences = SpaceWork?.Aspect?.CreateDefaultPreferences() ??
                               new EnginePreferencesBuilder().Build();
                _preferenceError = exception.Message;
                EngineDiagnostics.Error("Settings", "PREFERENCES_LOAD_FAILED", exception.Message, exception);
            }
        }

        /// <summary>
        /// Applies the and save diagnostics using the specified apply display
        /// </summary>
        /// <param name="applyDisplay">The apply display</param>
        private void ApplyAndSaveDiagnostics(bool applyDisplay = false)
        {
            if (_preferences == null)
            {
                _preferences = SpaceWork?.Aspect?.CreateDefaultPreferences() ??
                               new EnginePreferencesBuilder().Build();
            }

            _preferences.Normalize();
            EngineRuntimeSettings.Apply(_preferences);
            if (applyDisplay && GraphicsRuntime.Platform != null)
            {
                if (EngineRuntimeSettings.ApplyDisplay(out string displayMessage))
                {
                    EngineDiagnostics.Info("Settings", "DISPLAY_OPTIONS_APPLIED", displayMessage);
                }
                else
                {
                    EngineDiagnostics.Warning("Settings", "DISPLAY_OPTIONS_FAILED", displayMessage);
                }
            }

            SceneAudioSystem runtimeAudio = SpaceWork?.Editor?.RuntimeAudio;
            if (runtimeAudio != null)
            {
                runtimeAudio.ApplySettings(EngineRuntimeSettings.Audio);
            }

            try
            {
                _preferenceStore = _preferenceStore ?? new ScenePreferencesStore();
                if (_preferenceStore.Save(_preferences, out string error))
                {
                    _preferenceError = string.Empty;
                }
                else
                {
                    _preferenceError = error;
                    EngineDiagnostics.Error("Settings", "PREFERENCES_SAVE_FAILED", error);
                }
            }
            catch (Exception exception)
            {
                _preferenceError = exception.Message;
                EngineDiagnostics.Error("Settings", "PREFERENCES_SAVE_FAILED", exception.Message, exception);
            }
        }
    }
}
