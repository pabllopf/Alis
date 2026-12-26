using System;
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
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
            ImGui.Begin(NameWindow, ImGuiWindowFlags.MenuBar | ImGuiWindowFlags.NoCollapse);
            EditorState editor = SpaceWork?.Editor;
            if (editor == null)
            {
                ImGui.End();
                return;
            }

            RenderToolbar(editor);
            ImGui.Separator();
            string projectRoot = SpaceWork != null ? SpaceWork.Project.Path : string.Empty;
            RenderViewport(editor, projectRoot);
            ImGui.End();
        }

        private static void RenderToolbar(EditorState editor)
        {
            if (EditorUi.ToolbarButton(FontAwesome5.Play, Loc.T("Play"), editor.IsPlaying && !editor.IsPaused, !editor.IsPlaying))
            {
                editor.Play();
            }

            ImGui.SameLine();
            if (EditorUi.ToolbarButton(FontAwesome5.Stop, Loc.T("Stop"), false, editor.IsPlaying))
            {
                editor.Stop();
            }

            ImGui.SameLine();
            string pauseIcon = editor.IsPaused ? FontAwesome5.Play : FontAwesome5.Pause;
            if (EditorUi.ToolbarButton(pauseIcon, editor.IsPaused ? Loc.T("Resume") : Loc.T("Pause"), editor.IsPlaying && editor.IsPaused, editor.IsPlaying))
            {
                editor.TogglePause();
            }

            ImGui.SameLine();
            if (EditorUi.ToolbarButton(FontAwesome5.StepForward, Loc.T("Step one frame")))
            {
                editor.Step();
            }

            ImGui.SameLine();
            string state = editor.IsPlaying ? (editor.IsPaused ? Loc.T("Paused") : Loc.T("Playing")) : Loc.T("Edit Mode");
            if (editor.IsPlaying)
            {
                ImGui.TextColored(new Vector4F(1f, 0.72f, 0.28f, 1f), state);
            }
            else
            {
                ImGui.TextDisabled(state);
            }

            ImGui.SameLine();
            ImGui.Text(Loc.F("Time {0:0.00}s  |  FPS {1:0}", editor.RuntimeTime, ImGui.GetIo().Framerate));
        }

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
                    ? Loc.F("Scene preview - OpenGL FBO ({0} batches) - press Play to simulate", SceneGlRenderer.LastDrawCalls)
                    : Loc.T("Scene preview - press Play to simulate");
            }
            else
            {
                message = runtime != null
                    ? $"Bodies {runtime.Physics.BodyCount} | Contacts {runtime.Physics.ContactCount} | Anim {runtime.Animation.Events.Count} | Audio {runtime.Audio.ActiveVoices} | Cull {runtime.Culling.LastVisible}/{runtime.Culling.LastCulled} | Cam ({runtime.Camera.CurrentCenter.X:0},{runtime.Camera.CurrentCenter.Y:0}) z{zoom:0.00}"
                    : Loc.T("Playing");
            }

            Vector2F size = ImGui.CalcTextSize(message);
            Vector2F min = new Vector2F(canvasMin.X + 8f, canvasMin.Y + canvasSize.Y - size.Y - 12f);
            drawList.AddRectFilled(min, new Vector2F(min.X + size.X + 12f, min.Y + size.Y + 6f), ImGui.GetColorU32(new Vector4F(0.02f, 0.025f, 0.03f, 0.78f)), 3f);
            drawList.AddText(new Vector2F(min.X + 6f, min.Y + 3f), ImGui.GetColorU32(new Vector4F(0.85f, 0.88f, 0.92f, 0.9f)), message);

            if (editor.IsPlaying)
            {
                drawList.AddText(
                    new Vector2F(canvasMin.X + 8f, canvasMin.Y + 8f),
                    ImGui.GetColorU32(new Vector4F(0.85f, 0.88f, 0.92f, 0.7f)),
                    Loc.T("WASD/Arrows Move  |  Space Jump  |  E Action  |  F Fire"));
            }
        }
    }
}
