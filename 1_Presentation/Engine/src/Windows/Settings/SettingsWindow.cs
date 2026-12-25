using System;
using System.Collections.Generic;
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Graphic.Backends;
using Alis.Extension.Graphic.Ui;
using Alis.Extension.Graphic.Ui.Fonts;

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
        public static readonly string WindowName = $"{FontAwesome5.Wrench} Settings";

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

            EditorUi.Section("2D Scene View");
            bool showGrid = editor.ShowGrid;
            if (ImGui.Checkbox("Show Grid", ref showGrid))
            {
                editor.ShowGrid = showGrid;
            }

            bool snap = editor.SnapEnabled;
            if (ImGui.Checkbox("Snap to Grid", ref snap))
            {
                editor.SnapEnabled = snap;
            }

            float gridSize = editor.GridSize;
            if (ImGui.DragFloat("Grid Size", ref gridSize, 0.5f, 4f, 512f))
            {
                editor.GridSize = gridSize;
            }

            float snapSize = editor.SnapSize;
            if (ImGui.DragFloat("Snap Step", ref snapSize, 0.5f, 1f, 256f))
            {
                editor.SnapSize = snapSize;
            }

            EditorUi.Section("Scene");
            float gravity = editor.Scene.Gravity;
            if (ImGui.DragFloat("Gravity", ref gravity, 1f, -10000f, 10000f))
            {
                editor.Scene.Gravity = gravity;
            }

            ImGui.TextDisabled("Frames: " + ImGui.GetFrameCount());

            EditorUi.Section("View");
            if (ImGui.Button("Reset View"))
            {
                editor.ResetView();
            }

            ImGui.SameLine();
            if (ImGui.Button("Frame Scene"))
            {
                editor.FrameScene();
            }

            GraphicsBackendSettings.RegisterBackends();
            EditorUi.Section("Graphics API");
            IGraphicsBackend activeBackend = GraphicsRuntime.Backend;
            ImGui.TextWrapped("Activo: " + (activeBackend != null ? activeBackend.DisplayName + " (" + activeBackend.Id + ")" : "Ninguno"));
            ImGui.TextDisabled("La API activa se elige al iniciar; la preferencia se aplica en el próximo arranque.");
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
                ImGui.TextWrapped((backend.IsAvailable ? "Disponible: " : "No disponible: ") + backend.StatusMessage);
                ImGui.PopStyleColor();
            }

            if (ImGui.SmallButton("Usar backend automático##graphicsBackendAuto"))
            {
                GraphicsBackendSettings.SetPreferredBackendId(string.Empty);
            }

            EditorUi.Section("Tool Windows");
            ImGui.TextWrapped("Use the sidebar buttons to open and focus tool windows. Shift+click hides a tool window. Clicking diagnostics in the status bar opens the console filtered by severity.");
            if (ImGui.Button("Reset Tool Window Layout"))
            {
                SpaceWork?.ToolWindows?.RequestResetLayout();
            }

            ImGui.End();
        }
    }
}
