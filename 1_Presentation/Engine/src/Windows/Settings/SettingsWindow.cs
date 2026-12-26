using System;
using System.Collections.Generic;
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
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
        private ScenePreferences _preferences;
        private ScenePreferencesStore _preferenceStore;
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

                ImGui.PushStyleColor(ImGuiCol.Text, new Vector4F(0.58f, 0.62f, 0.68f, 1f));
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

            EditorUi.Section(Loc.T("Diagnostics and traces"));
            EnsureDiagnosticsPreferences();
            if (EngineBuildInfo.IsDebugBuild)
            {
                ImGui.PushStyleColor(ImGuiCol.Text, new Vector4F(0.98f, 0.45f, 0.40f, 1f));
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

            if (!string.IsNullOrEmpty(_preferenceError))
            {
                ImGui.PushStyleColor(ImGuiCol.Text, new Vector4F(0.98f, 0.45f, 0.40f, 1f));
                ImGui.TextWrapped(_preferenceError);
                ImGui.PopStyleColor();
            }

            EngineDiagnosticsStatistics stats = EngineDiagnostics.GetStatistics();
            ImGui.TextDisabled(Loc.F("Logs: {0} · warnings {1} · errors {2} · dropped {3}",
                stats.TotalLogged, stats.Warnings, stats.Errors, stats.Dropped));

            ImGui.End();
        }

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

                EngineDiagnostics.ApplyPreferences(_preferences);
            }
            catch (Exception exception)
            {
                _preferences = new ScenePreferences();
                _preferenceError = exception.Message;
                EngineDiagnostics.Error("Settings", "PREFERENCES_LOAD_FAILED", exception.Message, exception);
            }
        }

        private void ApplyAndSaveDiagnostics()
        {
            if (_preferences == null)
            {
                _preferences = new ScenePreferences();
            }

            EngineDiagnostics.CapturePreferences(_preferences);
            EngineDiagnostics.ApplyPreferences(_preferences);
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
