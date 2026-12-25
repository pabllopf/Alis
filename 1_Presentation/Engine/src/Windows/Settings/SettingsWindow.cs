using System;
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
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

        private bool isOpen = true;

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
            if (!isOpen)
            {
                return;
            }

            ImGui.Begin(WindowName, ref isOpen);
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

            ImGui.End();
        }
    }
}
