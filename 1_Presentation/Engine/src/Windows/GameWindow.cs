using System;
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Engine2D;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Graphic.Backends;
using Alis.Extension.Graphic.Ui;
using Alis.Extension.Graphic.Ui.Fonts;

using Alis.Core.Aspect.Data.Localization;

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
        public static string NameWindow => $"{FontAwesome5.Gamepad} {Loc.T("Game")}###GameWindow";

        /// <summary>
        /// The graphics render options
        /// </summary>
        private static readonly GraphicsRenderOptions RenderOptionsScratch = new GraphicsRenderOptions();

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
            ImGui.Begin(NameWindow, ImGuiWindowFlags.NoCollapse);
            EditorUi.ObserveToolWindowBounds(SpaceWork, EditorToolWindowId.Game);
            EditorState editor = SpaceWork?.Editor;
            if (editor == null)
            {
                ImGui.End();
                return;
            }

            RenderStatus(editor, SpaceWork?.Aspect);
            ImGui.Separator();
            string projectRoot = SpaceWork != null ? SpaceWork.Project.Path : string.Empty;
            RenderViewport(editor, projectRoot);
            ImGui.End();
        }

        /// <summary>
        /// Renders the status using the specified editor
        /// </summary>
        /// <param name="editor">The editor</param>
        /// <param name="aspect">The aspect</param>
        private static void RenderStatus(EditorState editor, EngineAspectRuntime aspect)
        {
            string state = editor.IsPlaying ? (editor.IsPaused ? Loc.T("Paused") : Loc.T("Playing")) : Loc.T("Edit Mode");
            if (editor.IsPlaying)
            {
                ImGui.TextColored(EditorTheme.Warning, state);
            }
            else
            {
                ImGui.TextDisabled(state);
            }

            ImGui.SameLine();
            ImGui.Text(Loc.F("Time {0:0.00}s  |  FPS {1:0}", editor.RuntimeTime, ImGui.GetIo().Framerate));
            if (aspect != null)
            {
                ImGui.SameLine();
                ImGui.TextDisabled($"Aspect {aspect.SessionSeconds:0}s | logs {aspect.MemoryLogCount}");
            }

            if (editor.IsPlaying && editor.Metrics.History.Count > 0)
            {
                RuntimeMetricSample metrics = editor.Metrics.History.Latest;
                ImGui.SameLine();
                ImGui.TextDisabled($"| CPU {metrics.CpuPercent:0.0}% | Mem {metrics.WorkingSetBytes / (1024.0 * 1024.0):0.0} MB | Alloc {metrics.AllocatedBytes / 1024.0:0} KB/f");
            }

            ImGui.SameLine();
            ImGui.TextDisabled(Loc.T("Playback controls are in the Edit menu."));
        }

        /// <summary>
        /// Renders the viewport using the specified editor
        /// </summary>
        /// <param name="editor">The editor</param>
        /// <param name="projectRoot">The project root</param>
        private static void RenderViewport(EditorState editor, string projectRoot)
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
            float worldWidth = MathF.Max(1f, scene.WorldSize.X);
            float worldHeight = MathF.Max(1f, scene.WorldSize.Y);
            Vector2F worldCenter = new Vector2F(worldWidth * 0.5f, worldHeight * 0.5f);
            float padding = 8f;
            float zoom = Math.Clamp(
                MathF.Min(
                    MathF.Max(1f, canvasSize.X - padding * 2f) / worldWidth,
                    MathF.Max(1f, canvasSize.Y - padding * 2f) / worldHeight),
                0.02f,
                16f);

            SceneRuntime runtime = editor.Runtime;
            if (runtime != null)
            {
                runtime.UpdateViewport(canvasSize);
                runtime.GetCameraView(out worldCenter, out zoom);
            }

            SceneView view = new SceneView
            {
                Origin = canvasMin,
                Size = canvasSize,
                Center = worldCenter,
                Zoom = zoom
            };

            ImDrawListPtr drawList = ImGui.GetWindowDrawList();
            bool usedFramebuffer = false;

            if (SceneGlRenderer.IsAvailable)
            {
                ImGuiIoPtr io = ImGui.GetIo();
                float dpr = io.DisplayFramebufferScale.X;
                if (!(dpr > 0.1f) || float.IsNaN(dpr) || float.IsInfinity(dpr))
                {
                    dpr = 1f;
                }

                dpr = Math.Clamp(dpr, 0.5f, 3f);
                int pixelWidth = Math.Max(1, (int) MathF.Round(canvasSize.X * dpr));
                int pixelHeight = Math.Max(1, (int) MathF.Round(canvasSize.Y * dpr));
                GraphicsRenderConfiguration.CopyCurrentTo(RenderOptionsScratch);
                RenderOptionsScratch.ResolveRenderSize(pixelWidth, pixelHeight, out int renderWidth, out int renderHeight);
                float renderFactor = renderWidth / (float) pixelWidth;
                SceneView framebufferView = new SceneView
                {
                    Origin = new Vector2F(0f, 0f),
                    Size = new Vector2F(renderWidth, renderHeight),
                    Center = worldCenter,
                    Zoom = zoom * dpr * renderFactor
                };
                if (SceneGlRenderer.Render(scene, framebufferView, renderWidth, renderHeight, projectRoot))
                {
                    IntPtr texture = SceneGlRenderer.OutputTexture;
                    if (texture != IntPtr.Zero)
                    {
                        Vector2F canvasMax = new Vector2F(canvasMin.X + canvasSize.X, canvasMin.Y + canvasSize.Y);
                        drawList.AddImage(texture, canvasMin, canvasMax, new Vector2F(0f, 1f), new Vector2F(1f, 0f));
                        Vector2F worldMin = view.WorldToScreen(new Vector2F(0f, 0f));
                        Vector2F worldMax = view.WorldToScreen(scene.WorldSize);
                        Vector2F clipMin = new Vector2F(
                            MathF.Max(canvasMin.X, MathF.Min(worldMin.X, worldMax.X)),
                            MathF.Max(canvasMin.Y, MathF.Min(worldMin.Y, worldMax.Y)));
                        Vector2F clipMax = new Vector2F(
                            MathF.Min(canvasMax.X, MathF.Max(worldMin.X, worldMax.X)),
                            MathF.Min(canvasMax.Y, MathF.Max(worldMin.Y, worldMax.Y)));
                        if (clipMax.X > clipMin.X && clipMax.Y > clipMin.Y)
                        {
                            drawList.PushClipRect(clipMin, clipMax, true);
                            SceneRenderer.DrawTextObjects(drawList, scene, view, false, projectRoot);
                            drawList.PopClipRect();
                        }

                        usedFramebuffer = true;
                    }
                }
            }

            if (!usedFramebuffer)
            {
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
                SceneRenderer.DrawSceneObjects(drawList, scene, view, false, projectRoot);
                drawList.PopClipRect();
            }

            string message;
            if (!editor.IsPlaying)
            {
                message = usedFramebuffer
                    ? Loc.F("Scene preview - OpenGL FBO ({0} batches) - use Play in the top menu to simulate", SceneGlRenderer.LastDrawCalls)
                    : Loc.T("Scene preview - use Play in the top menu to simulate");
            }
            else
            {
                message = runtime != null
                    ? $"Modules: {runtime.ModuleStatus().Describe()} | Anim {runtime.Animation.Events.Count} | Cull {runtime.Culling.LastVisible}/{runtime.Culling.LastCulled} | Cam ({runtime.Camera.CurrentCenter.X:0},{runtime.Camera.CurrentCenter.Y:0}) z{zoom:0.00}"
                    : Loc.T("Playing");
            }

            Vector2F size = ImGui.CalcTextSize(message);
            Vector2F min = new Vector2F(canvasMin.X + 8f, canvasMin.Y + canvasSize.Y - size.Y - 12f);
            drawList.AddRectFilled(min, new Vector2F(min.X + size.X + 12f, min.Y + size.Y + 6f), ImGui.GetColorU32(EditorTheme.WithAlpha(EditorTheme.Background, 0.78f)), 3f);
            drawList.AddText(new Vector2F(min.X + 6f, min.Y + 3f), ImGui.GetColorU32(EditorTheme.WithAlpha(EditorTheme.TextPrimary, 0.9f)), message);

            if (editor.IsPlaying)
            {
                drawList.AddText(
                    new Vector2F(canvasMin.X + 8f, canvasMin.Y + 8f),
                    ImGui.GetColorU32(EditorTheme.WithAlpha(EditorTheme.TextPrimary, 0.7f)),
                    Loc.T("WASD/Arrows Move  |  Space Jump  |  E Action  |  F Fire"));
            }
        }
    }
}
