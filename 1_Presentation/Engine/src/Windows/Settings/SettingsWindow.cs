using System;
using System.Collections.Generic;
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Engine2D;
using Alis.App.Engine.Extensions;
using Alis.App.Engine.Shortcut;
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
        /// The theme preset values
        /// </summary>
        private static readonly string[] ThemePresetValues =
        {
            "Dark", "Midnight", "Nord", "Light", "HighContrast", "Dracula", "Monokai",
            "SolarizedDark", "SolarizedLight", "Gruvbox", "OneDark", "Classic", "Custom"
        };

        /// <summary>
        /// The theme preset labels
        /// </summary>
        private static readonly string[] ThemePresetLabels =
        {
            "Dark", "Midnight", "Nord", "Light", "High contrast", "Dracula", "Monokai",
            "Solarized dark", "Solarized light", "Gruvbox", "One Dark", "Classic", "Custom"
        };

        /// <summary>
        /// The direction none values
        /// </summary>
        private static readonly string[] DirectionNoneValues = {"None", "Left", "Right"};
        /// <summary>
        /// The direction values
        /// </summary>
        private static readonly string[] DirectionValues = {"Left", "Right"};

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
        /// The category keys
        /// </summary>
        private static readonly string[] CategoryKeys =
        {
            "General", "Appearance", "Colors", "2D Scene View", "Code Editor", "Shortcuts & Input",
            "Graphics", "Audio", "Extensions", "Diagnostics"
        };

        /// <summary>
        /// The clipboard list
        /// </summary>
        private static readonly string[] CategoryIcons =
        {
            FontAwesome5.SlidersH, FontAwesome5.PaintBrush, FontAwesome5.Tint, FontAwesome5.LayerGroup,
            FontAwesome5.Code, FontAwesome5.Keyboard, FontAwesome5.Palette, FontAwesome5.VolumeUp,
            FontAwesome5.PuzzlePiece, FontAwesome5.ClipboardList
        };

        /// <summary>
        /// The category search terms
        /// </summary>
        private static readonly string[] CategorySearchTerms =
        {
            "language translations interface scale ui tool windows workspace layout reset compact default large",
            "theme preset dark midnight nord light high contrast dracula monokai solarized gruvbox one dark classic saved styles library custom density corner radius rounding personalization appearance styling imgui style variables metrics padding spacing border scrollbar tab anti aliased tessellation alpha disabled alpha cursor scale imgui colors palette",
            "colors palette accent background panel canvas text selection success warning error syntax keyword type method string number comment preprocessor custom hex",
            "2d scene view grid snapping snap step gravity selection gizmos outline handles reset view frame scene zoom",
            "code editor line numbers syntax highlighting auto closing brackets quotes scripts csharp source",
            "shortcuts keybindings keyboard mouse wheel zoom pan speed invert zoom input overrides json navigation",
            "graphics api renderer quality vsync fps fps limit render scale anti aliasing window mode resolution texture filter culling batching pixel perfect brightness contrast saturation gamma vignette post processing",
            "audio mixer master music ambience effects sfx voices volume mute spatial max voices",
            "extensions plugins agents mcp opencode manage",
            "diagnostics traces log logs debug validation strict console file warnings errors statistics watermark buffer capacity"
        };

        /// <summary>Gets the number of settings categories.</summary>
        internal static int CategoryCount => CategoryKeys.Length;

        /// <summary>
        /// The active category
        /// </summary>
        private int _activeCategory;
        /// <summary>
        /// The empty
        /// </summary>
        private string _searchQuery = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        private string _statusMessage = string.Empty;
        /// <summary>
        /// The session snapshot
        /// </summary>
        private ScenePreferences _sessionSnapshot;
        /// <summary>
        /// The style library
        /// </summary>
        private EditorStyleLibrary _styleLibrary;
        /// <summary>
        /// The style store
        /// </summary>
        private EditorStyleLibraryStore _styleStore;
        /// <summary>
        /// The empty
        /// </summary>
        private string _newStyleName = string.Empty;
        /// <summary>
        /// The style profile cache
        /// </summary>
        private EditorStyleProfile _styleProfileCache;
        /// <summary>
        /// The style profile revision
        /// </summary>
        private int _styleProfileRevision = -1;
        /// <summary>
        /// The empty
        /// </summary>
        private string _styleMessage = string.Empty;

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
            EditorUi.ObserveToolWindowBounds(SpaceWork, EditorToolWindowId.Settings);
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
                    RenderAppearancePreferences();
                    break;
                case 2:
                    RenderColorPreferences();
                    break;
                case 3:
                    Render2DScenePreferences(editor);
                    break;
                case 4:
                    RenderCodeEditorPreferences();
                    break;
                case 5:
                    RenderShortcutsPreferences(editor);
                    break;
                case 6:
                    RenderGraphicsPreferences();
                    break;
                case 7:
                    RenderAudioPreferences();
                    break;
                case 8:
                    RenderExtensionsPreferences();
                    break;
                case 9:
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
                EngineLocalization.SetLanguage(_preferences.LanguageCode);
                ApplyAndSaveDiagnostics(true);
                SpaceWork?.Editor?.ApplyPreferences(_preferences);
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
                if (!string.IsNullOrWhiteSpace(_preferences.LanguageCode))
                {
                    EngineLocalization.SetLanguage(_preferences.LanguageCode);
                }

                ApplyAndSaveDiagnostics(true);
                SpaceWork?.Editor?.ApplyPreferences(_preferences);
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

            PreferencesUi.GroupHeader(Loc.T("Interface"));
            float uiScale = _preferences.UiScale;
            if (PreferencesUi.SliderFloatRow(Loc.T("Interface scale"), ref uiScale, 0.75f, 1.5f, "%.2f"))
            {
                _preferences.UiScale = MathF.Round(uiScale * 100f) / 100f;
                ApplyAndSaveDiagnostics(false);
            }

            float controlWidth = PreferencesUi.BeginRow(Loc.T("Interface presets"));
            float buttonWidth = MathF.Min(120f, MathF.Max(64f, (controlWidth - 12f) / 3f));
            float buttonHeight = MathF.Max(22f, ImGui.GetFrameHeight());
            if (PreferencesUi.SecondaryButton(Loc.T("Compact"), "settingsScaleCompact", buttonWidth, buttonHeight))
            {
                _preferences.UiScale = 0.85f;
                ApplyAndSaveDiagnostics(false);
            }

            ImGui.SameLine(0f, 6f);
            if (PreferencesUi.SecondaryButton(Loc.T("Default"), "settingsScaleDefault", buttonWidth, buttonHeight))
            {
                _preferences.UiScale = 1f;
                ApplyAndSaveDiagnostics(false);
            }

            ImGui.SameLine(0f, 6f);
            if (PreferencesUi.SecondaryButton(Loc.T("Large"), "settingsScaleLarge", buttonWidth, buttonHeight))
            {
                _preferences.UiScale = 1.15f;
                ApplyAndSaveDiagnostics(false);
            }

            PreferencesUi.GroupHeader(Loc.T("Tool Windows"));
            PreferencesUi.Hint(Loc.T("Use the sidebar buttons to open and focus tool windows. Shift+click hides a tool window. Clicking diagnostics in the status bar opens the console filtered by severity."));
            if (PreferencesUi.RowButton(Loc.T("Workspace"), Loc.T("Reset Tool Window Layout"), "settingsResetLayout", 250f))
            {
                SpaceWork?.ToolWindows?.RequestResetLayout();
            }
        }

        /// <summary>Renders theme preset, saved style library, rounding and density personalization settings.</summary>
        private void RenderAppearancePreferences()
        {
            PreferencesUi.GroupHeader(Loc.T("Theme"));
            if (DrawChoice("settingsThemePreset", "Theme preset", ThemePresetValues, ThemePresetLabels,
                    _preferences.ThemePreset, out string themePreset))
            {
                EditorTheme.ApplyPresetToPreferences(_preferences, themePreset);
                _styleProfileCache = null;
                ApplyAndSaveDiagnostics(false);
            }

            PreferencesUi.Hint(Loc.T("Choose a complete editor palette or customize individual colors in the Colors category. Editing a color switches the preset to Custom."));

            PreferencesUi.GroupHeader(Loc.T("Saved styles"));
            EnsureStyleLibrary();
            if (_styleLibrary.Styles.Count == 0)
            {
                PreferencesUi.Hint(Loc.T("No saved styles yet. Customize your theme and save it to reuse it in other projects."));
            }
            else
            {
                string activeName = _preferences.ActiveStyleName ?? string.Empty;
                string preview = string.IsNullOrEmpty(activeName) ? Loc.T("Select a saved style") : activeName;
                if (PreferencesUi.BeginComboRow(Loc.T("Saved styles") + "##settingsSavedStyle", preview))
                {
                    for (int i = 0; i < _styleLibrary.Styles.Count; i++)
                    {
                        EditorStylePreset style = _styleLibrary.Styles[i];
                        if (style == null)
                        {
                            continue;
                        }

                        bool selected = string.Equals(style.Name, activeName, StringComparison.OrdinalIgnoreCase);
                        if (ImGui.Selectable(style.Name + "##savedStyle" + i, selected))
                        {
                            ApplySavedStyle(style.Name);
                        }
                    }

                    ImGui.EndCombo();
                }

                if (!string.IsNullOrEmpty(_preferences.ActiveStyleName))
                {
                    if (PreferencesUi.RowButton(Loc.T("Saved styles"), Loc.T("Delete saved style"),
                            "settingsDeleteSavedStyle", 220f))
                    {
                        DeleteSavedStyle(_preferences.ActiveStyleName);
                    }
                }
            }

            if (PreferencesUi.InputTextRow(Loc.T("Style name") + "##settingsStyleName", ref _newStyleName, 64))
            {
                // The name is only committed when the user presses Save.
            }

            if (PreferencesUi.RowButton(Loc.T("Saved styles"), Loc.T("Save current style"), "settingsSaveStyle", 220f))
            {
                SaveCurrentStyle();
            }

            PreferencesUi.Hint(Loc.T("Saved styles are stored in your user profile and can be loaded from any project."));
            if (!string.IsNullOrEmpty(_styleMessage))
            {
                PreferencesUi.Hint(_styleMessage);
            }

            PreferencesUi.GroupHeader(Loc.T("Layout and styling"));
            int cornerRadius = _preferences.CornerRadius;
            if (PreferencesUi.SliderIntRow(Loc.T("Corner radius"), ref cornerRadius, 0, 12, "%d px"))
            {
                _preferences.CornerRadius = cornerRadius;
                _preferences.ActiveStyleName = string.Empty;
                EditorTheme.ApplyPreferences(_preferences);
                EditorTheme.SyncStyleProfileGeometry(_preferences);
                _styleProfileCache = null;
                ApplyAndSaveDiagnostics(false);
            }

            bool compact = _preferences.CompactDensity;
            if (PreferencesUi.ToggleRow(Loc.T("Compact density"), ref compact))
            {
                _preferences.CompactDensity = compact;
                _preferences.ActiveStyleName = string.Empty;
                EditorTheme.ApplyPreferences(_preferences);
                EditorTheme.SyncStyleProfileGeometry(_preferences);
                _styleProfileCache = null;
                ApplyAndSaveDiagnostics(false);
            }

            PreferencesUi.Hint(Loc.T("Compact density reduces padding and item spacing for denser tool windows."));
            ImGui.Dummy(new Vector2F(0f, 4f));
            if (PreferencesUi.RowButton(Loc.T("Theme"), Loc.T("Reset appearance"), "settingsResetAppearance", 220f))
            {
                _preferences.ResetAppearance();
                _styleProfileCache = null;
                _styleMessage = string.Empty;
                EditorTheme.ApplyPreferences(_preferences);
                ApplyAndSaveDiagnostics(false);
            }

            RenderImGuiStylePreferences();
        }

        /// <summary>Loads the global user style library once per settings session.</summary>
        private void EnsureStyleLibrary()
        {
            if (_styleLibrary != null)
            {
                return;
            }

            _styleStore ??= new EditorStyleLibraryStore();
            _styleLibrary = _styleStore.LoadOrDefault(out string diagnostic);
            if (!string.IsNullOrEmpty(diagnostic) &&
                diagnostic.IndexOf("not found", StringComparison.OrdinalIgnoreCase) < 0)
            {
                EngineDiagnostics.Warning("Settings", "STYLE_LIBRARY_LOAD_FALLBACK", diagnostic);
            }
        }

        /// <summary>Applies a saved custom style from the user style library.</summary>
        private void ApplySavedStyle(string name)
        {
            EnsureStyleLibrary();
            EditorStylePreset preset = _styleLibrary.Find(name);
            if (preset == null)
            {
                _styleMessage = Loc.T("Saved style not found.");
                return;
            }

            preset.ApplyTo(_preferences);
            _styleProfileCache = null;
            _styleMessage = Loc.T("Saved style applied.");
            ApplyAndSaveDiagnostics(false);
        }

        /// <summary>Saves the current theme and full ImGui style into the user style library.</summary>
        private void SaveCurrentStyle()
        {
            string name = (_newStyleName ?? string.Empty).Trim();
            if (!EditorStylePreset.IsValidName(name))
            {
                _preferenceError = Loc.T("Style name is required.");
                _styleMessage = string.Empty;
                return;
            }

            EnsureStyleLibrary();
            EditorStylePreset preset = EditorStylePreset.Capture(name, _preferences);
            _styleLibrary.Upsert(preset);
            if (!_styleStore.Save(_styleLibrary, out string error))
            {
                _preferenceError = error;
                _styleMessage = string.Empty;
                return;
            }

            _preferences.ActiveStyleName = name;
            _preferences.ThemePreset = "Custom";
            _preferences.ImGuiStyleOverridesJson = preset.Style.ToJson();
            _styleMessage = Loc.T("Style saved.");
            _styleProfileCache = null;
            ApplyAndSaveDiagnostics(false);
        }

        /// <summary>Deletes a saved style from the user style library.</summary>
        private void DeleteSavedStyle(string name)
        {
            EnsureStyleLibrary();
            if (!_styleLibrary.Remove(name))
            {
                _styleMessage = Loc.T("Saved style not found.");
                return;
            }

            if (!_styleStore.Save(_styleLibrary, out string error))
            {
                _preferenceError = error;
                _styleMessage = string.Empty;
                return;
            }

            if (string.Equals(_preferences.ActiveStyleName, name, StringComparison.OrdinalIgnoreCase))
            {
                _preferences.ActiveStyleName = string.Empty;
            }

            _styleMessage = Loc.T("Saved style deleted.");
            ApplyAndSaveDiagnostics(false);
        }

        /// <summary>Renders custom interface and syntax color pickers.</summary>
        private void RenderColorPreferences()
        {
            PreferencesUi.Hint(Loc.T("Colors are stored as #RRGGBB values. Changing any color switches the active theme preset to Custom."));
            PreferencesUi.GroupHeader(Loc.T("Interface colors"));
            RenderColorRow("colorAccent", "Accent", _preferences.AccentColor, "#3574F0",
                value => _preferences.AccentColor = value);
            RenderColorRow("colorBackground", "Background", _preferences.BackgroundColor, "#1E1F22",
                value => _preferences.BackgroundColor = value);
            RenderColorRow("colorPanel", "Panel", _preferences.PanelColor, "#2B2D30",
                value => _preferences.PanelColor = value);
            RenderColorRow("colorPanelAlt", "Panel alt", _preferences.PanelAltColor, "#313338",
                value => _preferences.PanelAltColor = value);
            RenderColorRow("colorCanvas", "Canvas", _preferences.CanvasColor, "#191A1C",
                value => _preferences.CanvasColor = value);
            RenderColorRow("colorText", "Text primary", _preferences.TextColor, "#DFE1E5",
                value => _preferences.TextColor = value);
            RenderColorRow("colorSelection", "Selection", _preferences.SelectionColor, "#2E436E",
                value => _preferences.SelectionColor = value);
            RenderColorRow("colorSuccess", "Success", _preferences.SuccessColor, "#57965C",
                value => _preferences.SuccessColor = value);
            RenderColorRow("colorWarning", "Warning", _preferences.WarningColor, "#E5A13A",
                value => _preferences.WarningColor = value);
            RenderColorRow("colorError", "Error", _preferences.ErrorColor, "#F75464",
                value => _preferences.ErrorColor = value);

            PreferencesUi.GroupHeader(Loc.T("Syntax highlighting"));
            RenderColorRow("colorSyntaxKeyword", "Keyword", _preferences.SyntaxKeywordColor, "#CF8E6D",
                value => _preferences.SyntaxKeywordColor = value);
            RenderColorRow("colorSyntaxType", "Type name", _preferences.SyntaxTypeColor, "#B5BCF0",
                value => _preferences.SyntaxTypeColor = value);
            RenderColorRow("colorSyntaxMethod", "Method", _preferences.SyntaxMethodColor, "#56A8F5",
                value => _preferences.SyntaxMethodColor = value);
            RenderColorRow("colorSyntaxString", "String", _preferences.SyntaxStringColor, "#6AAB73",
                value => _preferences.SyntaxStringColor = value);
            RenderColorRow("colorSyntaxNumber", "Number", _preferences.SyntaxNumberColor, "#2AACB8",
                value => _preferences.SyntaxNumberColor = value);
            RenderColorRow("colorSyntaxComment", "Comment", _preferences.SyntaxCommentColor, "#7A7E85",
                value => _preferences.SyntaxCommentColor = value);
            RenderColorRow("colorSyntaxPreprocessor", "Preprocessor", _preferences.SyntaxPreprocessorColor, "#B3AE60",
                value => _preferences.SyntaxPreprocessorColor = value);

            ImGui.Dummy(new Vector2F(0f, 4f));
            if (PreferencesUi.RowButton(Loc.T("Colors"), Loc.T("Reset colors"), "settingsResetColors", 220f))
            {
                _preferences.ResetAppearance();
                _styleProfileCache = null;
                _styleMessage = string.Empty;
                EditorTheme.ApplyPreferences(_preferences);
                ApplyAndSaveDiagnostics(false);
            }
        }

        /// <summary>Renders one color picker bound to a persisted #RRGGBB preference.</summary>
        private void RenderColorRow(string id, string labelKey, string currentHex, string fallbackHex,
            Action<string> assign)
        {
            Vector4F fallback = EditorTheme.FromHex(fallbackHex, EditorTheme.TextPrimary);
            Vector4F color = EditorTheme.FromHex(currentHex, fallback);
            if (PreferencesUi.ColorRow(Loc.T(labelKey) + "##" + id, ref color))
            {
                _preferences.ThemePreset = "Custom";
                _preferences.ActiveStyleName = string.Empty;
                assign(EditorTheme.ToHex(color));
                EditorTheme.ApplyPreferences(_preferences);
                EditorTheme.SyncStyleProfilePalette(_preferences);
                _styleProfileCache = null;
                ApplyAndSaveDiagnostics(false);
            }
        }

        /// <summary>Renders every editable ImGui style variable and color.</summary>
        private void RenderImGuiStylePreferences()
        {
            PreferencesUi.Hint(Loc.T("Every ImGui style variable and color is editable. Changes switch the active theme to Custom."));
            EditorStyleProfile profile = GetEditableStyleProfile();

            PreferencesUi.GroupHeader(Loc.T("Layout and spacing"));
            StyleVector2("styleWindowPadding", "WindowPadding", profile.WindowPadding, 0.5f, 0f, 64f,
                value => profile.WindowPadding = value);
            StyleVector2("styleWindowMinSize", "WindowMinSize", profile.WindowMinSize, 1f, 0f, 1024f,
                value => profile.WindowMinSize = value);
            StyleVector2("styleWindowTitleAlign", "WindowTitleAlign", profile.WindowTitleAlign, 0.05f, 0f, 1f,
                value => profile.WindowTitleAlign = value);
            StyleVector2("styleFramePadding", "FramePadding", profile.FramePadding, 0.5f, 0f, 64f,
                value => profile.FramePadding = value);
            StyleVector2("styleItemSpacing", "ItemSpacing", profile.ItemSpacing, 0.5f, 0f, 64f,
                value => profile.ItemSpacing = value);
            StyleVector2("styleItemInnerSpacing", "ItemInnerSpacing", profile.ItemInnerSpacing, 0.5f, 0f, 64f,
                value => profile.ItemInnerSpacing = value);
            StyleVector2("styleCellPadding", "CellPadding", profile.CellPadding, 0.5f, 0f, 64f,
                value => profile.CellPadding = value);
            StyleVector2("styleTouchExtraPadding", "TouchExtraPadding", profile.TouchExtraPadding, 0.5f, 0f, 64f,
                value => profile.TouchExtraPadding = value);
            StyleVector2("styleButtonTextAlign", "ButtonTextAlign", profile.ButtonTextAlign, 0.05f, 0f, 1f,
                value => profile.ButtonTextAlign = value);
            StyleVector2("styleSelectableTextAlign", "SelectableTextAlign", profile.SelectableTextAlign, 0.05f, 0f, 1f,
                value => profile.SelectableTextAlign = value);
            StyleVector2("styleDisplayWindowPadding", "DisplayWindowPadding", profile.DisplayWindowPadding, 0.5f, 0f, 128f,
                value => profile.DisplayWindowPadding = value);
            StyleVector2("styleDisplaySafeAreaPadding", "DisplaySafeAreaPadding", profile.DisplaySafeAreaPadding, 0.5f, 0f, 128f,
                value => profile.DisplaySafeAreaPadding = value);
            StyleFloat("styleIndentSpacing", "IndentSpacing", profile.IndentSpacing, value => profile.IndentSpacing = value,
                0f, 128f);
            StyleFloat("styleColumnsMinSpacing", "ColumnsMinSpacing", profile.ColumnsMinSpacing,
                value => profile.ColumnsMinSpacing = value, 0f, 128f);

            PreferencesUi.GroupHeader(Loc.T("Rounding and borders"));
            StyleFloat("styleAlpha", "Alpha", profile.Alpha, value => profile.Alpha = value, 0f, 1f);
            StyleFloat("styleDisabledAlpha", "DisabledAlpha", profile.DisabledAlpha,
                value => profile.DisabledAlpha = value, 0f, 1f);
            StyleFloat("styleWindowRounding", "WindowRounding", profile.WindowRounding,
                value => profile.WindowRounding = value, 0f, 32f);
            StyleFloat("styleWindowBorderSize", "WindowBorderSize", profile.WindowBorderSize,
                value => profile.WindowBorderSize = value, 0f, 16f);
            StyleFloat("styleChildRounding", "ChildRounding", profile.ChildRounding,
                value => profile.ChildRounding = value, 0f, 32f);
            StyleFloat("styleChildBorderSize", "ChildBorderSize", profile.ChildBorderSize,
                value => profile.ChildBorderSize = value, 0f, 16f);
            StyleFloat("stylePopupRounding", "PopupRounding", profile.PopupRounding,
                value => profile.PopupRounding = value, 0f, 32f);
            StyleFloat("stylePopupBorderSize", "PopupBorderSize", profile.PopupBorderSize,
                value => profile.PopupBorderSize = value, 0f, 16f);
            StyleFloat("styleFrameRounding", "FrameRounding", profile.FrameRounding,
                value => profile.FrameRounding = value, 0f, 32f);
            StyleFloat("styleFrameBorderSize", "FrameBorderSize", profile.FrameBorderSize,
                value => profile.FrameBorderSize = value, 0f, 16f);
            StyleFloat("styleScrollbarRounding", "ScrollbarRounding", profile.ScrollbarRounding,
                value => profile.ScrollbarRounding = value, 0f, 32f);
            StyleFloat("styleGrabRounding", "GrabRounding", profile.GrabRounding,
                value => profile.GrabRounding = value, 0f, 32f);
            StyleFloat("styleTabRounding", "TabRounding", profile.TabRounding,
                value => profile.TabRounding = value, 0f, 32f);
            StyleFloat("styleTabBorderSize", "TabBorderSize", profile.TabBorderSize,
                value => profile.TabBorderSize = value, 0f, 16f);
            StyleFloat("styleTabMinWidthForCloseButton", "TabMinWidthForCloseButton", profile.TabMinWidthForCloseButton,
                value => profile.TabMinWidthForCloseButton = value, 0f, 256f, "%.0f");

            PreferencesUi.GroupHeader(Loc.T("Sizing and misc"));
            StyleFloat("styleScrollbarSize", "ScrollbarSize", profile.ScrollbarSize,
                value => profile.ScrollbarSize = value, 4f, 48f, "%.0f");
            StyleFloat("styleGrabMinSize", "GrabMinSize", profile.GrabMinSize,
                value => profile.GrabMinSize = value, 4f, 64f, "%.0f");
            StyleFloat("styleLogSliderDeadzone", "LogSliderDeadzone", profile.LogSliderDeadzone,
                value => profile.LogSliderDeadzone = value, 0f, 32f);
            StyleDirection("styleWindowMenuButtonPosition", "WindowMenuButtonPosition",
                profile.WindowMenuButtonPosition, value => profile.WindowMenuButtonPosition = value, true);
            StyleDirection("styleColorButtonPosition", "ColorButtonPosition",
                profile.ColorButtonPosition, value => profile.ColorButtonPosition = value, false);
            StyleFloat("styleMouseCursorScale", "MouseCursorScale", profile.MouseCursorScale,
                value => profile.MouseCursorScale = value, 0.25f, 4f);
            StyleToggleByte("styleAntiAliasedLines", "AntiAliasedLines", profile.AntiAliasedLines,
                value => profile.AntiAliasedLines = value);
            StyleToggleByte("styleAntiAliasedLinesUseTex", "AntiAliasedLinesUseTex", profile.AntiAliasedLinesUseTex,
                value => profile.AntiAliasedLinesUseTex = value);
            StyleToggleByte("styleAntiAliasedFill", "AntiAliasedFill", profile.AntiAliasedFill,
                value => profile.AntiAliasedFill = value);
            StyleFloat("styleCurveTessellationTol", "CurveTessellationTol", profile.CurveTessellationTol,
                value => profile.CurveTessellationTol = value, 0.1f, 10f);
            StyleFloat("styleCircleTessellationMaxError", "CircleTessellationMaxError",
                profile.CircleTessellationMaxError, value => profile.CircleTessellationMaxError = value, 0.01f, 2f);

            PreferencesUi.GroupHeader(Loc.T("ImGui colors"));
            for (int i = 0; i < EditorStyleProfile.ColorCount; i++)
            {
                int index = i;
                Vector4F color = profile.Colors[index];
                if (PreferencesUi.ColorRow(EditorStyleProfile.GetColorName(index) + "##styleColor" + index, ref color))
                {
                    profile.Colors[index] = color;
                    CommitStyleProfile();
                }
            }

            ImGui.Dummy(new Vector2F(0f, 4f));
            if (PreferencesUi.RowButton(Loc.T("ImGui Style"), Loc.T("Reset ImGui style"), "settingsResetImGuiStyle", 220f))
            {
                EditorTheme.ClearStyleProfile(_preferences);
                _styleProfileCache = null;
                _styleMessage = Loc.T("ImGui style reset to the current palette defaults.");
                ApplyAndSaveDiagnostics(false);
            }
        }

        /// <summary>Returns the editable effective style profile and refreshes it after theme changes.</summary>
        private EditorStyleProfile GetEditableStyleProfile()
        {
            if (_styleProfileCache == null || _styleProfileRevision != EditorTheme.Revision)
            {
                _styleProfileCache = EditorTheme.CaptureCurrentStyleProfile("Custom");
                _styleProfileRevision = EditorTheme.Revision;
            }

            return _styleProfileCache;
        }

        /// <summary>Persists a changed style profile and applies it immediately.</summary>
        private void CommitStyleProfile()
        {
            EditorStyleProfile profile = _styleProfileCache ?? EditorTheme.CaptureCurrentStyleProfile("Custom");
            _preferences.ActiveStyleName = string.Empty;
            _styleMessage = string.Empty;
            EditorTheme.SetStyleProfile(_preferences, profile);
            _styleProfileRevision = EditorTheme.Revision;
            ApplyAndSaveDiagnostics(false);
        }

        /// <summary>
        /// Styles the float using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <param name="label">The label</param>
        /// <param name="current">The current</param>
        /// <param name="set">The set</param>
        /// <param name="min">The min</param>
        /// <param name="max">The max</param>
        /// <param name="format">The format</param>
        private void StyleFloat(string id, string label, float current, Action<float> set, float min, float max,
            string format = "%.2f")
        {
            float value = current;
            if (PreferencesUi.SliderFloatRow(label + "##" + id, ref value, min, max, format))
            {
                set(value);
                CommitStyleProfile();
            }
        }

        /// <summary>
        /// Styles the vector 2 using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <param name="label">The label</param>
        /// <param name="current">The current</param>
        /// <param name="speed">The speed</param>
        /// <param name="min">The min</param>
        /// <param name="max">The max</param>
        /// <param name="set">The set</param>
        private void StyleVector2(string id, string label, Vector2F current, float speed, float min, float max,
            Action<Vector2F> set)
        {
            Vector2F value = current;
            if (PreferencesUi.Vector2Row(label + "##" + id, ref value, speed, min, max))
            {
                set(value);
                CommitStyleProfile();
            }
        }

        /// <summary>
        /// Styles the toggle byte using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <param name="label">The label</param>
        /// <param name="current">The current</param>
        /// <param name="set">The set</param>
        private void StyleToggleByte(string id, string label, byte current, Action<byte> set)
        {
            bool value = current != 0;
            if (PreferencesUi.ToggleRow(label + "##" + id, ref value))
            {
                set(value ? (byte) 1 : (byte) 0);
                CommitStyleProfile();
            }
        }

        /// <summary>
        /// Styles the direction using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <param name="label">The label</param>
        /// <param name="current">The current</param>
        /// <param name="set">The set</param>
        /// <param name="includeNone">The include none</param>
        private void StyleDirection(string id, string label, ImGuiDir current, Action<ImGuiDir> set, bool includeNone)
        {
            string[] values = includeNone ? DirectionNoneValues : DirectionValues;
            if (PreferencesUi.BeginComboRow(label + "##" + id, current.ToString()))
            {
                for (int i = 0; i < values.Length; i++)
                {
                    if (ImGui.Selectable(values[i] + "##" + id + i,
                            string.Equals(values[i], current.ToString(), StringComparison.Ordinal)))
                    {
                        if (Enum.TryParse(values[i], out ImGuiDir direction))
                        {
                            set(direction);
                            ImGui.EndCombo();
                            CommitStyleProfile();
                            return;
                        }
                    }
                }

                ImGui.EndCombo();
            }
        }

        /// <summary>Renders the 2D scene view and snapping preferences.</summary>
        private void Render2DScenePreferences(EditorState editor)
        {
            PreferencesUi.GroupHeader(Loc.T("2D Scene View"));
            bool showGrid = editor.ShowGrid;
            if (PreferencesUi.ToggleRow(Loc.T("Show Grid"), ref showGrid))
            {
                _preferences.ShowGrid = showGrid;
                editor.ShowGrid = showGrid;
                ApplyAndSaveDiagnostics(false);
            }

            bool snap = editor.SnapEnabled;
            if (PreferencesUi.ToggleRow(Loc.T("Snap to Grid"), ref snap))
            {
                _preferences.SnapToGrid = snap;
                editor.SnapEnabled = snap;
                ApplyAndSaveDiagnostics(false);
            }

            float gridSize = editor.GridSize;
            if (PreferencesUi.DragFloatRow(Loc.T("Grid Size"), ref gridSize, 0.5f, 4f, 512f))
            {
                _preferences.GridSize = gridSize;
                editor.GridSize = gridSize;
                ApplyAndSaveDiagnostics(false);
            }

            float snapSize = editor.SnapSize;
            if (PreferencesUi.DragFloatRow(Loc.T("Snap Step"), ref snapSize, 0.5f, 1f, 256f))
            {
                _preferences.SnapStep = snapSize;
                editor.SnapSize = snapSize;
                ApplyAndSaveDiagnostics(false);
            }

            bool gizmos = editor.ShowSelectionGizmos;
            if (PreferencesUi.ToggleRow(Loc.T("Show selection gizmos"), ref gizmos))
            {
                _preferences.ShowSelectionGizmos = gizmos;
                editor.ShowSelectionGizmos = gizmos;
                ApplyAndSaveDiagnostics(false);
            }

            PreferencesUi.GroupHeader(Loc.T("Scene"));
            float gravity = editor.Scene.Gravity;
            if (PreferencesUi.DragFloatRow(Loc.T("Gravity"), ref gravity, 1f, -10000f, 10000f))
            {
                editor.BeforeChange();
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

        /// <summary>Renders code editor display and editing behavior settings.</summary>
        private void RenderCodeEditorPreferences()
        {
            PreferencesUi.GroupHeader(Loc.T("Code Editor"));
            bool lineNumbers = _preferences.ShowLineNumbers;
            if (PreferencesUi.ToggleRow(Loc.T("Show line numbers"), ref lineNumbers))
            {
                _preferences.ShowLineNumbers = lineNumbers;
                ApplyAndSaveDiagnostics(false);
            }

            bool syntax = _preferences.SyntaxHighlighting;
            if (PreferencesUi.ToggleRow(Loc.T("Syntax highlighting"), ref syntax))
            {
                _preferences.SyntaxHighlighting = syntax;
                ApplyAndSaveDiagnostics(false);
            }

            bool autoPairs = _preferences.AutoClosingPairs;
            if (PreferencesUi.ToggleRow(Loc.T("Auto-closing pairs"), ref autoPairs))
            {
                _preferences.AutoClosingPairs = autoPairs;
                ApplyAndSaveDiagnostics(false);
            }

            PreferencesUi.Hint(Loc.T("Syntax colors are configured in the Colors category. The built-in C# editor keeps undo, selection, clipboard and save shortcuts active."));
        }

        /// <summary>Renders navigation, zoom and shortcut reference preferences.</summary>
        private void RenderShortcutsPreferences(EditorState editor)
        {
            PreferencesUi.GroupHeader(Loc.T("Mouse and navigation"));
            bool zoomChanged = false;
            float panSpeed = _preferences.PanSpeed;
            if (PreferencesUi.SliderFloatRow(Loc.T("Pan speed"), ref panSpeed, 0.1f, 5f, "%.2f"))
            {
                _preferences.PanSpeed = panSpeed;
                zoomChanged = true;
            }

            float zoomStep = _preferences.ZoomStep;
            if (PreferencesUi.SliderFloatRow(Loc.T("Zoom step"), ref zoomStep, 1.01f, 2f, "%.2f"))
            {
                _preferences.ZoomStep = zoomStep;
                zoomChanged = true;
            }

            bool wheelZoom = _preferences.MouseWheelZoom;
            if (PreferencesUi.ToggleRow(Loc.T("Mouse wheel zoom"), ref wheelZoom))
            {
                _preferences.MouseWheelZoom = wheelZoom;
                zoomChanged = true;
            }

            bool invertZoom = _preferences.InvertZoomDirection;
            if (PreferencesUi.ToggleRow(Loc.T("Invert zoom direction"), ref invertZoom))
            {
                _preferences.InvertZoomDirection = invertZoom;
                zoomChanged = true;
            }

            if (zoomChanged)
            {
                editor.MouseWheelZoom = _preferences.MouseWheelZoom;
                editor.InvertZoomDirection = _preferences.InvertZoomDirection;
                editor.ZoomStep = _preferences.ZoomStep;
                editor.PanSpeed = _preferences.PanSpeed;
                ApplyAndSaveDiagnostics(false);
            }

            PreferencesUi.GroupHeader(Loc.T("Shortcut reference"));
            PreferencesUi.ValueRow(Loc.T("New scene"), Shortcuts.NewScene);
            PreferencesUi.ValueRow(Loc.T("Open scene"), Shortcuts.OpenScene);
            PreferencesUi.ValueRow(Loc.T("Save"), Shortcuts.Save);
            PreferencesUi.ValueRow(Loc.T("Undo"), Shortcuts.Undo);
            PreferencesUi.ValueRow(Loc.T("Redo"), Shortcuts.Redo);
            PreferencesUi.ValueRow(Loc.T("Play"), Shortcuts.Play);
            PreferencesUi.ValueRow(Loc.T("Pause"), Shortcuts.Pause);
            PreferencesUi.ValueRow(Loc.T("Duplicate"), Shortcuts.Duplicate);
            PreferencesUi.ValueRow(Loc.T("Delete"), Shortcuts.Delete);
            PreferencesUi.ValueRow(Loc.T("Search"), Shortcuts.Search);
            PreferencesUi.ValueRow(Loc.T("Preferences"), Shortcuts.Preferences);
            PreferencesUi.Hint(Loc.T("Shortcuts follow the active desktop platform. Scene hotkeys: Q/W/E/R switch tools, F frames the selection, Home frames the scene and arrow keys nudge."));
            if (PreferencesUi.RowButton(Loc.T("Shortcuts"), Loc.T("Open Shortcuts Window"), "settingsOpenShortcuts", 260f))
            {
                SpaceWork?.ShortcutsWindow?.Open();
            }

            if (PreferencesUi.RowButton(Loc.T("Shortcuts"), Loc.T("Reset defaults"), "settingsResetShortcuts", 260f))
            {
                ShortcutManager.ResetDefaults();
                _preferences.ShortcutOverridesJson = ShortcutManager.SerializeOverrides();
                ApplyAndSaveDiagnostics(false);
            }

            PreferencesUi.GroupHeader(Loc.T("Input overrides"));
            string overrides = _preferences.InputOverridesJson ?? string.Empty;
            if (PreferencesUi.InputTextRow(Loc.T("Input overrides JSON") + "##settingsInputOverrides", ref overrides, 1024))
            {
                _preferences.InputOverridesJson = overrides;
                ApplyAndSaveDiagnostics(false);
            }

            if (PreferencesUi.RowButton(Loc.T("Input overrides"), Loc.T("Reset input overrides"), "settingsResetInput", 240f))
            {
                _preferences.InputOverridesJson = string.Empty;
                ApplyAndSaveDiagnostics(false);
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

            string logPath = _preferences.LogFilePath ?? string.Empty;
            if (PreferencesUi.InputTextRow(Loc.T("Log file path") + "##settingsLogPath", ref logPath, 512))
            {
                _preferences.LogFilePath = logPath;
                ApplyAndSaveDiagnostics();
            }

            int bufferCapacity = _preferences.LogBufferCapacity;
            if (PreferencesUi.SliderIntRow(Loc.T("Log buffer capacity"), ref bufferCapacity, 64, 16384, "%d lines"))
            {
                _preferences.LogBufferCapacity = bufferCapacity;
                ApplyAndSaveDiagnostics();
            }

            PreferencesUi.Hint(Loc.T("The log file path is optional; empty uses the default user-data log location."));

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
                if (!string.IsNullOrWhiteSpace(EngineLocalization.CurrentLanguage))
                {
                    _preferences.LanguageCode = EngineLocalization.CurrentLanguage;
                }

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

            // Shortcut overrides and language are shared across windows; persist the live values
            // instead of a stale Settings-window snapshot.
            _preferences.ShortcutOverridesJson = ShortcutManager.SerializeOverrides();
            if (!string.IsNullOrWhiteSpace(EngineLocalization.CurrentLanguage))
            {
                _preferences.LanguageCode = EngineLocalization.CurrentLanguage;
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
