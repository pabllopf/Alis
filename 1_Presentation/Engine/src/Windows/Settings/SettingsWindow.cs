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

        private static readonly string[] CategoryKeys =
        {
            "General", "2D Scene View", "Graphics", "Audio", "Extensions", "Diagnostics"
        };

        private static readonly string[] CategoryIcons =
        {
            FontAwesome5.SlidersH, FontAwesome5.LayerGroup, FontAwesome5.Palette,
            FontAwesome5.VolumeUp, FontAwesome5.PuzzlePiece, FontAwesome5.ClipboardList
        };

        private static readonly string[] CategorySearchTerms =
        {
            "language translations interface tool windows workspace layout",
            "grid snapping snap gravity scene view reset view frame scene zoom",
            "graphics api renderer quality vsync fps fps limit render scale anti aliasing window mode resolution texture filter culling batching pixel perfect brightness contrast saturation gamma vignette post processing",
            "audio mixer master music ambience effects sfx voices volume mute spatial max voices",
            "extensions plugins agents mcp opencode manage",
            "diagnostics traces log logs debug validation strict console file warnings errors statistics"
        };

        private int _activeCategory;
        private string _searchQuery = string.Empty;
        private string _statusMessage = string.Empty;
        private ScenePreferences _sessionSnapshot;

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

        /// <summary>Gets the active preferences category index.</summary>
        internal int ActiveCategory => _activeCategory;

        /// <summary>Selects a preferences category for rendering or tests.</summary>
        internal void SelectCategory(int index)
        {
            _activeCategory = Math.Clamp(index, 0, CategoryKeys.Length - 1);
        }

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
        ///     Renders the settings window with a searchable category sidebar, main content pane
        ///     and persistent footer actions.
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

            EnsureDiagnosticsPreferences();
            if (_sessionSnapshot == null)
            {
                _sessionSnapshot = _preferences.Clone();
            }

            float footerHeight = 46f;
            float bodyHeight = MathF.Max(160f, ImGui.GetContentRegionAvail().Y - footerHeight);
            float sidebarWidth = PreferencesUi.SidebarWidth(ImGui.GetContentRegionAvail().X);
            RenderSidebar(sidebarWidth, bodyHeight);
            ImGui.SameLine(0f, 0f);
            RenderContent(editor, bodyHeight);
            RenderFooter();
            ImGui.End();
        }

        /// <summary>Renders the preferences category sidebar with live filtering.</summary>
        private void RenderSidebar(float width, float height)
        {
            PreferencesUi.BeginSidebar("##SettingsSidebar", new Vector2F(width, height));
            PreferencesUi.SearchBox("SettingsSearch", ref _searchQuery, Loc.T("Search") + "...");
            ImGui.Dummy(new Vector2F(0f, 6f));
            bool hasMatch = false;
            float itemWidth = MathF.Max(80f, ImGui.GetContentRegionAvail().X);
            for (int i = 0; i < CategoryKeys.Length; i++)
            {
                string title = Loc.T(CategoryKeys[i]);
                if (!PreferencesUi.Matches(_searchQuery, title, CategorySearchTerms[i]))
                {
                    continue;
                }

                hasMatch = true;
                if (PreferencesUi.CategoryItem("settings_" + i, CategoryIcons[i], title, i == _activeCategory,
                        itemWidth, 32f))
                {
                    _activeCategory = i;
                }
            }

            if (!hasMatch)
            {
                ImGui.TextDisabled(Loc.T("No results"));
            }

            PreferencesUi.EndSidebar();
        }

        /// <summary>Renders the active preferences category content.</summary>
        private void RenderContent(EditorState editor, float height)
        {
            PreferencesUi.BeginContent("##SettingsContent", new Vector2F(0f, height));
            PreferencesUi.PageTitle(SpaceWork, CategoryIcons[_activeCategory], Loc.T(CategoryKeys[_activeCategory]));
            switch (_activeCategory)
            {
                case 1:
                    Render2DScenePreferences(editor);
                    break;
                case 2:
                    RenderGraphicsPreferences();
                    break;
                case 3:
                    RenderAudioPreferences();
                    break;
                case 4:
                    RenderExtensionsPreferences();
                    break;
                case 5:
                    RenderDiagnosticsPreferences();
                    break;
                default:
                    RenderGeneralPreferences();
                    break;
            }

            PreferencesUi.EndContent();
        }

        /// <summary>Renders the footer with status, reset defaults, cancel and apply actions.</summary>
        private void RenderFooter()
        {
            ImGui.Separator();
            string message = !string.IsNullOrEmpty(_preferenceError) ? _preferenceError : _statusMessage;
            if (!string.IsNullOrEmpty(message))
            {
                ImGui.AlignTextToFramePadding();
                ImGui.TextColored(!string.IsNullOrEmpty(_preferenceError) ? EditorTheme.Error : EditorTheme.Success,
                    (!string.IsNullOrEmpty(_preferenceError) ? FontAwesome5.ExclamationCircle : FontAwesome5.CheckCircle) +
                    "  " + message);
                ImGui.SameLine();
            }

            float height = 28f;
            float resetWidth = 146f;
            float cancelWidth = 92f;
            float okWidth = 92f;
            float spacing = 8f;
            float total = resetWidth + cancelWidth + okWidth + (spacing * 2f);
            float startX = MathF.Max(0f, ImGui.GetWindowWidth() - total - 14f);
            ImGui.SetCursorPosX(startX);
            if (PreferencesUi.SecondaryButton(Loc.T("Reset defaults"), "settingsResetDefaults", resetWidth, height))
            {
                _preferences.ResetAll();
                ApplyAndSaveDiagnostics(true);
                _sessionSnapshot = _preferences.Clone();
            }

            ImGui.SameLine(0f, spacing);
            if (PreferencesUi.SecondaryButton(Loc.T("Cancel"), "settingsCancel", cancelWidth, height))
            {
                CancelSettings();
            }

            ImGui.SameLine(0f, spacing);
            if (PreferencesUi.PrimaryButton(Loc.T("OK"), "settingsOk", okWidth, height))
            {
                ApplyAndSaveDiagnostics(false);
                _sessionSnapshot = _preferences.Clone();
                SpaceWork?.ToolWindows?.Hide(EditorToolWindowId.Settings);
            }
        }

        /// <summary>Discards changes made during the current settings session.</summary>
        private void CancelSettings()
        {
            if (_sessionSnapshot != null)
            {
                _preferences = _sessionSnapshot.Clone();
                _preferences.Normalize();
                ApplyAndSaveDiagnostics(true);
                _sessionSnapshot = _preferences.Clone();
            }

            _preferenceError = string.Empty;
            _statusMessage = string.Empty;
            SpaceWork?.ToolWindows?.Hide(EditorToolWindowId.Settings);
        }

        /// <summary>Renders general application and editor preferences.</summary>
        private void RenderGeneralPreferences()
        {
            PreferencesUi.GroupHeader(Loc.T("Language"));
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

            string languageLabel = currentLanguage != null ? currentLanguage.NativeName : Loc.CurrentLanguage;
            if (PreferencesUi.BeginComboRow(Loc.T("Language") + "##settingsLanguage", languageLabel))
            {
                for (int i = 0; i < languages.Count; i++)
                {
                    LanguageInfo info = languages[i];
                    if (ImGui.Selectable(info.NativeName + "##settingsLanguageItem" + info.Code,
                            info.Code == Loc.CurrentLanguage))
                    {
                        EngineLocalization.SetLanguage(info.Code);
                        _preferences.LanguageCode = info.Code;
                        ApplyAndSaveDiagnostics(false);
                    }
                }

                ImGui.EndCombo();
            }

            if (!OperatingSystem.IsBrowser() &&
                PreferencesUi.RowButton(Loc.T("Language"), Loc.T("Reload external translations"), "reloadLocales", 250f))
            {
                EngineLocalization.ReloadExternalCatalogs();
            }

            PreferencesUi.GroupHeader(Loc.T("Tool Windows"));
            PreferencesUi.Hint(Loc.T("Use the sidebar buttons to open and focus tool windows. Shift+click hides a tool window. Clicking diagnostics in the status bar opens the console filtered by severity."));
            if (PreferencesUi.RowButton(Loc.T("Workspace"), Loc.T("Reset Tool Window Layout"), "settingsResetLayout", 250f))
            {
                SpaceWork?.ToolWindows?.RequestResetLayout();
            }
        }

        /// <summary>Renders the 2D scene view and snapping preferences.</summary>
        private void Render2DScenePreferences(EditorState editor)
        {
            PreferencesUi.GroupHeader(Loc.T("2D Scene View"));
            bool showGrid = editor.ShowGrid;
            if (PreferencesUi.ToggleRow(Loc.T("Show Grid"), ref showGrid))
            {
                editor.ShowGrid = showGrid;
                _preferences.ShowGrid = showGrid;
                ApplyAndSaveDiagnostics(false);
            }

            bool snap = editor.SnapEnabled;
            if (PreferencesUi.ToggleRow(Loc.T("Snap to Grid"), ref snap))
            {
                editor.SnapEnabled = snap;
            }

            float gridSize = editor.GridSize;
            if (PreferencesUi.DragFloatRow(Loc.T("Grid Size"), ref gridSize, 0.5f, 4f, 512f))
            {
                editor.GridSize = gridSize;
            }

            float snapSize = editor.SnapSize;
            if (PreferencesUi.DragFloatRow(Loc.T("Snap Step"), ref snapSize, 0.5f, 1f, 256f))
            {
                editor.SnapSize = snapSize;
            }

            PreferencesUi.GroupHeader(Loc.T("Scene"));
            float gravity = editor.Scene.Gravity;
            if (PreferencesUi.DragFloatRow(Loc.T("Gravity"), ref gravity, 1f, -10000f, 10000f))
            {
                editor.Scene.Gravity = gravity;
            }

            PreferencesUi.ValueRow(Loc.T("Frames"), ImGui.GetFrameCount().ToString());
            PreferencesUi.GroupHeader(Loc.T("View"));
            int clicked = PreferencesUi.RowButtons(Loc.T("View"), Loc.T("Reset View"), "settingsResetView",
                Loc.T("Frame Scene"), "settingsFrameScene");
            if (clicked == 1)
            {
                editor.ResetView();
            }
            else if (clicked == 2)
            {
                editor.FrameScene();
            }
        }

        /// <summary>Renders extensions as Rider-style cards with enable toggles.</summary>
        private void RenderExtensionsPreferences()
        {
            ExtensionsWindow extensionsWindow = SpaceWork?.ExtensionsWindow;
            string projectRoot = SpaceWork?.Project.Path ?? string.Empty;
            int enabledCount = extensionsWindow != null
                ? extensionsWindow.GetEnabledCount()
                : ProjectExtensionStore.CountEnabled(projectRoot);
            IReadOnlyList<EngineExtensionDefinition> all = EngineExtensionCatalog.All;
            PreferencesUi.GroupHeader(Loc.T("Extensions"));
            PreferencesUi.Hint(Loc.F("Enabled {0} of {1} extensions for this project.", enabledCount, all.Count));
            ProjectExtensionSettings fallbackSettings = extensionsWindow == null
                ? ProjectExtensionStore.Load(projectRoot)
                : null;
            for (int i = 0; i < all.Count; i++)
            {
                EngineExtensionDefinition definition = all[i];
                bool enabled = extensionsWindow != null
                    ? extensionsWindow.IsEnabled(definition.Id)
                    : fallbackSettings.IsEnabled(definition.Id);
                string state = definition.Required
                    ? Loc.T("Required")
                    : definition.CompiledInCurrentBuild
                        ? Loc.T("Compiled in engine build")
                        : Loc.T("Not compiled in engine build");
                bool next = enabled;
                if (PreferencesUi.ToggleCardRow(definition.Id, FontAwesome5.PuzzlePiece, definition.DisplayName,
                        definition.Description + " · " + state + " · " + definition.Id, ref next, !definition.Required))
                {
                    if (extensionsWindow != null)
                    {
                        if (!extensionsWindow.SetEnabled(definition.Id, next))
                        {
                            _preferenceError = extensionsWindow.Feedback;
                        }
                        else
                        {
                            _preferenceError = string.Empty;
                            _statusMessage = Loc.T("Settings saved.");
                        }
                    }
                    else if (ProjectExtensionStore.SetEnabled(projectRoot, definition.Id, next, out string error))
                    {
                        _preferenceError = string.Empty;
                        _statusMessage = Loc.T("Settings saved.");
                    }
                    else
                    {
                        _preferenceError = error;
                    }
                }
            }

            ImGui.Dummy(new Vector2F(0f, 4f));
            if (PreferencesUi.RowButton(Loc.T("Extensions"), Loc.T("Manage extensions..."), "settingsManageExtensions", 240f))
            {
                SpaceWork?.ToolWindows?.ShowAndFocus(EditorToolWindowId.Extensions);
            }

            if (SpaceWork?.IsAiAgentExtensionEnabled == true)
            {
                PreferencesUi.GroupHeader(Loc.T("Agents"));
                PreferencesUi.Hint(Loc.T("Configure the embedded MCP server and OpenCode local-model integration for the active project."));
                if (PreferencesUi.RowButton(Loc.T("Agents"), Loc.T("Manage agents..."), "settingsManageAgents", 240f))
                {
                    SpaceWork?.ToolWindows?.ShowAndFocus(EditorToolWindowId.Agents);
                }
            }
        }

        /// <summary>Renders tracing, validation and logging preferences.</summary>
        private void RenderDiagnosticsPreferences()
        {
            EnsureDiagnosticsPreferences();
            PreferencesUi.GroupHeader(Loc.T("Build"));
            if (EngineBuildInfo.IsDebugBuild)
            {
                ImGui.PushStyleColor(ImGuiCol.Text, EditorTheme.Error);
                ImGui.TextWrapped(Loc.T("Debug build: do not distribute"));
                ImGui.PopStyleColor();
            }
            else
            {
                PreferencesUi.Hint(Loc.T("Release build"));
            }

            PreferencesUi.GroupHeader(Loc.T("Diagnostics and traces"));
            LogLevel currentLevel = EngineDiagnostics.Options.TraceLevel;
            if (PreferencesUi.BeginComboRow(Loc.T("Trace level") + "##engineTraceLevel",
                    Loc.T(EngineDiagnostics.LevelName(currentLevel))))
            {
                LogLevel[] levels =
                {
                    LogLevel.None, LogLevel.Critical, LogLevel.Error, LogLevel.Warning, LogLevel.Info,
                    LogLevel.Debug, LogLevel.Trace
                };
                for (int i = 0; i < levels.Length; i++)
                {
                    LogLevel level = levels[i];
                    if (ImGui.Selectable(Loc.T(EngineDiagnostics.LevelName(level)) + "##traceLevel" + i,
                            level == currentLevel))
                    {
                        _preferences.TraceLevel = EngineDiagnostics.LevelName(level);
                        ApplyAndSaveDiagnostics();
                    }
                }

                ImGui.EndCombo();
            }

            PreferencesUi.Hint(Loc.T("Trace: most detailed. Info: normal. Warning/Error/Critical: only problems. Off: disables logs."));
            bool debugValidation = _preferences.EnableDebugValidation;
            if (PreferencesUi.ToggleRow(Loc.T("Enable debug validations"), ref debugValidation))
            {
                _preferences.EnableDebugValidation = debugValidation;
                ApplyAndSaveDiagnostics();
            }

            bool strictValidation = _preferences.StrictValidation;
            if (PreferencesUi.ToggleRow(Loc.T("Strict validation (Debug)"), ref strictValidation))
            {
                _preferences.StrictValidation = strictValidation;
                ApplyAndSaveDiagnostics();
            }

            bool consoleLogs = _preferences.WriteLogsToConsole;
            if (PreferencesUi.ToggleRow(Loc.T("Write logs to console"), ref consoleLogs))
            {
                _preferences.WriteLogsToConsole = consoleLogs;
                ApplyAndSaveDiagnostics();
            }

            bool fileLogs = _preferences.WriteLogsToFile;
            if (PreferencesUi.ToggleRow(Loc.T("Write logs to file"), ref fileLogs))
            {
                _preferences.WriteLogsToFile = fileLogs;
                ApplyAndSaveDiagnostics();
            }

            EngineDiagnosticsStatistics stats = EngineDiagnostics.GetStatistics();
            PreferencesUi.GroupHeader(Loc.T("Statistics"));
            PreferencesUi.Hint(Loc.F("Logs: {0} · warnings {1} · errors {2} · dropped {3}",
                stats.TotalLogged, stats.Warnings, stats.Errors, stats.Dropped));
        }

        /// <summary>
        /// Renders the graphics preferences
        /// </summary>
        private void RenderGraphicsPreferences()
        {
            GraphicsBackendSettings.RegisterBackends();
            PreferencesUi.GroupHeader(Loc.T("Graphics API"));
            IGraphicsBackend activeBackend = GraphicsRuntime.Backend;
            PreferencesUi.ValueRow(Loc.T("Active"),
                activeBackend != null ? activeBackend.DisplayName + " (" + activeBackend.Id + ")" : Loc.T("None"));
            PreferencesUi.Hint(Loc.T("The active API is selected at startup; the preference is applied on the next launch."));
            string preferredId = GraphicsBackendSettings.GetPreferredBackendId();
            IReadOnlyList<IGraphicsBackend> backends = GraphicsBackendRegistry.GetBackends();
            IGraphicsBackend preferredBackend = null;
            for (int i = 0; i < backends.Count; i++)
            {
                if (string.Equals(preferredId, backends[i].Id, StringComparison.OrdinalIgnoreCase))
                {
                    preferredBackend = backends[i];
                    break;
                }
            }

            string preferredLabel = preferredBackend != null ? preferredBackend.DisplayName : Loc.T("Auto");
            if (PreferencesUi.BeginComboRow(Loc.T("Preferred backend") + "##graphicsBackend", preferredLabel))
            {
                if (ImGui.Selectable(Loc.T("Auto") + "##graphicsBackendAuto", string.IsNullOrEmpty(preferredId)))
                {
                    GraphicsBackendSettings.SetPreferredBackendId(string.Empty);
                }

                for (int i = 0; i < backends.Count; i++)
                {
                    IGraphicsBackend backend = backends[i];
                    string availability = backend.IsAvailable ? Loc.T("Available") : Loc.T("Unavailable");
                    if (ImGui.Selectable(backend.DisplayName + " · " + availability + "##graphicsBackend" + backend.Id,
                            string.Equals(preferredId, backend.Id, StringComparison.OrdinalIgnoreCase)))
                    {
                        GraphicsBackendSettings.SetPreferredBackendId(backend.Id);
                    }

                    if (ImGui.IsItemHovered())
                    {
                        ImGui.SetTooltip(backend.StatusMessage);
                    }
                }

                ImGui.EndCombo();
            }

            PreferencesUi.GroupHeader(Loc.T("Display & performance"));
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
            if (PreferencesUi.SliderFloatRow(Loc.T("Render scale"), ref renderScale, 0.25f, 2f, "%.2f"))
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
            if (PreferencesUi.SliderIntRow(Loc.T("Target FPS"), ref targetFps, 0, 480, "%d"))
            {
                _preferences.TargetFps = targetFps;
                ApplyAndSaveDiagnostics(false);
            }

            bool vsync = _preferences.VSync;
            if (PreferencesUi.ToggleRow(Loc.T("VSync"), ref vsync))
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
            if (PreferencesUi.DragIntRow(Loc.T("Resolution width"), ref resolutionWidth, 8f, 320, 7680, "%d"))
            {
                _preferences.ResolutionWidth = resolutionWidth;
                ApplyAndSaveDiagnostics(true);
            }

            int resolutionHeight = _preferences.ResolutionHeight;
            if (PreferencesUi.DragIntRow(Loc.T("Resolution height"), ref resolutionHeight, 8f, 240, 4320, "%d"))
            {
                _preferences.ResolutionHeight = resolutionHeight;
                ApplyAndSaveDiagnostics(true);
            }

            PreferencesUi.Hint(Loc.T("Resolution and fullscreen are applied immediately on desktop; restart if unsupported."));
            if (DrawChoice("textureFilter", "Texture filtering", TextureFilterValues, TextureFilterValues,
                    _preferences.TextureFilter, out string textureFilter))
            {
                _preferences.TextureFilter = textureFilter;
                MarkGraphicsCustom();
                ApplyAndSaveDiagnostics(false);
            }

            bool frustumCulling = _preferences.FrustumCulling;
            if (PreferencesUi.ToggleRow(Loc.T("Frustum culling"), ref frustumCulling))
            {
                _preferences.FrustumCulling = frustumCulling;
                MarkGraphicsCustom();
                ApplyAndSaveDiagnostics(false);
            }

            int cullMargin = _preferences.CullMargin;
            if (PreferencesUi.SliderIntRow(Loc.T("Cull margin (px)"), ref cullMargin, 0, 512, "%d"))
            {
                _preferences.CullMargin = cullMargin;
                MarkGraphicsCustom();
                ApplyAndSaveDiagnostics(false);
            }

            bool batchDrawCalls = _preferences.BatchDrawCalls;
            if (PreferencesUi.ToggleRow(Loc.T("Batch draw calls"), ref batchDrawCalls))
            {
                _preferences.BatchDrawCalls = batchDrawCalls;
                MarkGraphicsCustom();
                ApplyAndSaveDiagnostics(false);
            }

            bool pixelPerfect = _preferences.PixelPerfect;
            if (PreferencesUi.ToggleRow(Loc.T("Pixel perfect"), ref pixelPerfect))
            {
                _preferences.PixelPerfect = pixelPerfect;
                MarkGraphicsCustom();
                ApplyAndSaveDiagnostics(false);
            }

            PreferencesUi.GroupHeader(Loc.T("Color and post-processing"));
            bool colorChanged = false;
            float brightness = _preferences.Brightness;
            if (PreferencesUi.SliderFloatRow(Loc.T("Brightness"), ref brightness, 0.25f, 2f, "%.2f"))
            {
                _preferences.Brightness = brightness;
                colorChanged = true;
            }

            float contrast = _preferences.Contrast;
            if (PreferencesUi.SliderFloatRow(Loc.T("Contrast"), ref contrast, 0.25f, 2f, "%.2f"))
            {
                _preferences.Contrast = contrast;
                colorChanged = true;
            }

            float saturation = _preferences.Saturation;
            if (PreferencesUi.SliderFloatRow(Loc.T("Saturation"), ref saturation, 0f, 2f, "%.2f"))
            {
                _preferences.Saturation = saturation;
                colorChanged = true;
            }

            float gamma = _preferences.Gamma;
            if (PreferencesUi.SliderFloatRow(Loc.T("Gamma"), ref gamma, 0.25f, 2.5f, "%.2f"))
            {
                _preferences.Gamma = gamma;
                colorChanged = true;
            }

            float vignette = _preferences.Vignette;
            if (PreferencesUi.SliderFloatRow(Loc.T("Vignette"), ref vignette, 0f, 1f, "%.2f"))
            {
                _preferences.Vignette = vignette;
                colorChanged = true;
            }

            if (colorChanged)
            {
                MarkGraphicsCustom();
                ApplyAndSaveDiagnostics(false);
            }

            ImGui.Dummy(new Vector2F(0f, 4f));
            if (PreferencesUi.RowButton(Loc.T("Graphics"), Loc.T("Reset graphics"), "resetGraphics", 200f))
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
            PreferencesUi.GroupHeader(Loc.T("Audio mixer"));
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

            PreferencesUi.GroupHeader(Loc.T("Audio"));
            int maxVoices = _preferences.MaxAudioVoices;
            if (PreferencesUi.SliderIntRow(Loc.T("Max voices"), ref maxVoices, 1, 256, "%d"))
            {
                _preferences.MaxAudioVoices = maxVoices;
                ApplyAndSaveDiagnostics(false);
            }

            bool spatialAudio = _preferences.SpatialAudioEnabled;
            if (PreferencesUi.ToggleRow(Loc.T("Spatial audio"), ref spatialAudio))
            {
                _preferences.SpatialAudioEnabled = spatialAudio;
                ApplyAndSaveDiagnostics(false);
            }

            ImGui.Dummy(new Vector2F(0f, 4f));
            if (PreferencesUi.RowButton(Loc.T("Audio"), Loc.T("Reset audio"), "resetAudio", 200f))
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

            bool changed = false;
            if (PreferencesUi.BeginComboRow(Loc.T(labelKey) + "##" + id, Loc.T(previewKey)))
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
            ImGui.PushId("mixer_" + id);
            float controlWidth = PreferencesUi.BeginRow(Loc.T(volumeKey));
            float toggleWidth = MathF.Max(18f, ImGui.GetFrameHeight()) * 1.85f;
            float sliderWidth = MathF.Max(60f, controlWidth - toggleWidth - 10f);
            ImGui.SetNextItemWidth(sliderWidth);
            float percentage = MathF.Round(volume * 100f);
            bool volumeChanged = ImGui.SliderFloat("##vol", ref percentage, 0f, 100f, "%.0f%%");
            if (volumeChanged)
            {
                volume = Math.Clamp(percentage / 100f, 0f, 1f);
            }

            ImGui.SameLine(0f, 8f);
            bool muteChanged = PreferencesUi.ToggleInline("mute", ref muted);
            if (ImGui.IsItemHovered())
            {
                ImGui.SetTooltip(Loc.T(muteKey));
            }

            ImGui.PopId();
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
                _preferences.Normalize();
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
                    _statusMessage = Loc.T("Settings saved.");
                }
                else
                {
                    _preferenceError = error;
                    _statusMessage = string.Empty;
                    EngineDiagnostics.Error("Settings", "PREFERENCES_SAVE_FAILED", error);
                }
            }
            catch (Exception exception)
            {
                _preferenceError = exception.Message;
                _statusMessage = string.Empty;
                EngineDiagnostics.Error("Settings", "PREFERENCES_SAVE_FAILED", exception.Message, exception);
            }
        }
    }
}
