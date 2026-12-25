using System;
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Ui;
using Alis.Extension.Graphic.Ui.Fonts;

namespace Alis.App.Engine.Windows
{
    /// <summary>
    ///     The runtime preview window.
    /// </summary>
    internal class GameWindow : IWindow
    {
        /// <summary>
        ///     The window name.
        /// </summary>
        public static readonly string NameWindow = $"{FontAwesome5.Gamepad} Game";

        /// <summary>
        ///     Initializes a new instance of the <see cref="GameWindow" /> class.
        /// </summary>
        public GameWindow(SpaceWork spaceWork) => SpaceWork = spaceWork;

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
        ///     Renders the game window.
        /// </summary>
        public void Render()
        {
            ImGui.Begin(NameWindow, ImGuiWindowFlags.MenuBar | ImGuiWindowFlags.NoCollapse);
            EditorState editor = SpaceWork?.Editor;
            if (editor == null)
            {
                ImGui.End();
                return;
            }

            RenderToolbar(editor);
            ImGui.Separator();
            RenderViewport(editor);
            ImGui.End();
        }

        private static void RenderToolbar(EditorState editor)
        {
            if (EditorUi.ToolbarButton(FontAwesome5.Play, "Play", editor.IsPlaying && !editor.IsPaused, !editor.IsPlaying))
            {
                editor.Play();
            }

            ImGui.SameLine();
            if (EditorUi.ToolbarButton(FontAwesome5.Stop, "Stop", false, editor.IsPlaying))
            {
                editor.Stop();
            }

            ImGui.SameLine();
            string pauseIcon = editor.IsPaused ? FontAwesome5.Play : FontAwesome5.Pause;
            if (EditorUi.ToolbarButton(pauseIcon, editor.IsPaused ? "Resume" : "Pause", editor.IsPlaying && editor.IsPaused, editor.IsPlaying))
            {
                editor.TogglePause();
            }

            ImGui.SameLine();
            if (EditorUi.ToolbarButton(FontAwesome5.StepForward, "Step one frame"))
            {
                editor.Step();
            }

            ImGui.SameLine();
            string state = editor.IsPlaying ? (editor.IsPaused ? "Paused" : "Playing") : "Edit Mode";
            if (editor.IsPlaying)
            {
                ImGui.TextColored(new Vector4F(1f, 0.72f, 0.28f, 1f), state);
            }
            else
            {
                ImGui.TextDisabled(state);
            }

            ImGui.SameLine();
            ImGui.Text($"Time {editor.RuntimeTime:0.00}s  |  FPS {ImGui.GetIo().Framerate:0}");
        }

        private static void RenderViewport(EditorState editor)
        {
            Vector2F available = ImGui.GetContentRegionAvail();
            if (available.X < 8f || available.Y < 8f)
            {
                return;
            }

            Vector2F canvasMin = ImGui.GetCursorScreenPos();
            Vector2F canvasSize = new Vector2F(MathF.Max(1f, available.X), MathF.Max(1f, available.Y));
            ImGui.InvisibleButton("##GameCanvas", canvasSize, ImGuiButtonFlags.MouseButtonLeft);

            SceneDocument scene = editor.ActiveScene;
            SceneView view = new SceneView
            {
                Origin = canvasMin,
                Size = canvasSize,
                Center = new Vector2F(scene.WorldSize.X * 0.5f, scene.WorldSize.Y * 0.5f),
                Zoom = 1f
            };

            float padding = 8f;
            float worldWidth = MathF.Max(1f, scene.WorldSize.X);
            float worldHeight = MathF.Max(1f, scene.WorldSize.Y);
            view.Zoom = Math.Clamp(
                MathF.Min(
                    MathF.Max(1f, canvasSize.X - padding * 2f) / worldWidth,
                    MathF.Max(1f, canvasSize.Y - padding * 2f) / worldHeight),
                0.02f,
                16f);

            ImDrawListPtr drawList = ImGui.GetWindowDrawList();
            SceneRenderer.DrawCanvasBackground(drawList, view, scene);

            Vector2F worldMin = view.WorldToScreen(new Vector2F(0f, 0f));
            Vector2F worldMax = view.WorldToScreen(scene.WorldSize);
            Vector2F clipMin = new Vector2F(
                MathF.Max(canvasMin.X, MathF.Min(worldMin.X, worldMax.X)),
                MathF.Max(canvasMin.Y, MathF.Min(worldMin.Y, worldMax.Y)));
            Vector2F clipMax = new Vector2F(
                MathF.Min(canvasMin.X + canvasSize.X, MathF.Max(worldMin.X, worldMax.X)),
                MathF.Min(canvasMin.Y + canvasSize.Y, MathF.Max(worldMin.Y, worldMax.Y)));

            drawList.PushClipRect(clipMin, clipMax, true);
            SceneRenderer.DrawSceneObjects(drawList, scene, view, false);
            drawList.PopClipRect();

            if (!editor.IsPlaying)
            {
                string message = "Scene preview - press Play to simulate";
                Vector2F size = ImGui.CalcTextSize(message);
                Vector2F min = new Vector2F(canvasMin.X + 8f, canvasMin.Y + canvasSize.Y - size.Y - 12f);
                drawList.AddRectFilled(min, new Vector2F(min.X + size.X + 12f, min.Y + size.Y + 6f), ImGui.GetColorU32(new Vector4F(0.02f, 0.025f, 0.03f, 0.78f)), 3f);
                drawList.AddText(new Vector2F(min.X + 6f, min.Y + 3f), ImGui.GetColorU32(new Vector4F(0.85f, 0.88f, 0.92f, 0.9f)), message);
            }
        }
    }
}
