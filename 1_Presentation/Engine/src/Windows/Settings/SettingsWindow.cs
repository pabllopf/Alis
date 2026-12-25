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

namespace Alis.App.Engine.Windows.Settings
{
    /// <summary>
    ///     The editor settings window.
    /// </summary>
    public class SettingsWindow : IWindow
    {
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

            ImGui.End();
        }
    }
}
