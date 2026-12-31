// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:HubEngine.cs
// 
//  Author:Pablo Perdomo Falcón
//  Web:https://www.pabllopf.dev/
// 
//  Copyright (c) 2021 GNU General Public License v3.0
// 
//  This program is free software:you can redistribute it and/or modify
//  it under the terms of the GNU General Public License as published by
//  the Free Software Foundation, either version 3 of the License, or
//  (at your option) any later version.
// 
//  This program is distributed in the hope that it will be useful,
//  but WITHOUT ANY WARRANTY without even the implied warranty of
//  MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.See the
//  GNU General Public License for more details.
// 
//  You should have received a copy of the GNU General Public License
//  along with this program.If not, see <http://www.gnu.org/licenses/>.
// 
//  --------------------------------------------------------------------------

using Alis.Core.Graphic;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
#if browserwasm
using System.Runtime.CompilerServices;
using Alis.Core.Graphic.Platforms.Web;
#endif
using Alis.App.Engine.Core;
using Alis.App.Engine.Demos;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Engine2D;
using Alis.App.Engine.Menus;
using Alis.App.Engine.Shortcut;
using Alis.App.Engine.Windows;
using Alis.App.Engine.Windows.Settings;
using Alis.Core.Aspect.Fluent;
using Alis.Core.Aspect.Logging;
using Alis.Core.Aspect.Math.Matrix;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Aspect.Data.Localization;
using Alis.Core.Aspect.Memory;
using Alis.Core.Graphic.Backends;
using Alis.Core.Graphic.Platforms;
using Alis.Extension.Graphic.Ui;
using Alis.Extension.Graphic.Ui.Extras.GuizMo;
using Alis.Extension.Graphic.Ui.Extras.Node;
using Alis.Extension.Graphic.Ui.Extras.Plot;
using Alis.Extension.Graphic.Ui.Fonts;

namespace Alis.App.Engine
{
    /// <summary>
    ///     Sample host application that creates a native window, initializes OpenGL and ImGui,
    ///     and runs the selected example. Code is organized for clarity and maintainability.
    /// </summary>
    public class Engine
    {
        /// <summary>
        ///     The vector
        /// </summary>
        internal readonly Vector2F[] _lastClickPos = new Vector2F[5];

        /// <summary>
        ///     The last click time
        /// </summary>
        internal readonly double[] _lastClickTime = new double[5];

        /// <summary>
        ///     The mouse clicked
        /// </summary>
        internal readonly bool[] _mouseClicked = new bool[5];

        /// <summary>
        ///     The mouse clicked count
        /// </summary>
        internal readonly ushort[] _mouseClickedCount = new ushort[5];

        /// <summary>
        ///     The mouse clicked time
        /// </summary>
        internal readonly double[] _mouseClickedTime = new double[5];

        /// <summary>
        ///     The mouse double clicked
        /// </summary>
        internal readonly bool[] _mouseDoubleClicked = new bool[5];

        /// <summary>
        ///     The prev mouse down
        /// </summary>
        internal readonly bool[] _prevMouseDown = new bool[5];

        /// <summary>
        ///     The space work
        /// </summary>
        internal readonly SpaceWork _spaceWork = new SpaceWork();

        /// <summary>
        ///     Last workspace mode applied to the native window title.
        /// </summary>
        private HostMode lastHostMode;
        /// <summary>Project root whose saved layout is currently active.</summary>
        private string _layoutProjectRoot = "\0";
        /// <summary>Whether the dock layout has been built or restored for the active project.</summary>
        private bool _layoutReady;
        /// <summary>Last serialized project layout successfully written or loaded.</summary>
        private string _lastSavedLayoutJson = string.Empty;
        /// <summary>Frame counter used to periodically persist user layout changes.</summary>
        private int _layoutSavePollCounter;
        /// <summary>Persisted layout awaiting a dock-builder pass because its ini data was empty.</summary>
        private EditorWorkspaceLayout? _pendingLayoutBuild;
        /// <summary>Last dockspace content size measured from ImGui for layout rebuilds.</summary>
        private Vector2F _lastDockContentSize;

        /// <summary>
        ///     Initializes a new instance of the <see cref="Engine" /> class in the requested workspace mode.
        /// </summary>
        /// <param name="initialMode">The workspace shown first.</param>
        public Engine(HostMode initialMode = HostMode.Hub)
        {
            _spaceWork.SetMode(initialMode);
            lastHostMode = initialMode;
        }

        /// <summary>
        ///     Gets the window title for the active workspace.
        /// </summary>
        private string HostWindowTitle =>
            _spaceWork.Mode == HostMode.Hub ? "Alis Hub - by @pabllopf" : "Alis Engine - by @pabllopf";

        /// <summary>
        ///     The design width used to calculate the user interface scale.
        /// </summary>
        private const float DesignWidth = 1920;

        /// <summary>
        ///     The design height used to calculate the user interface scale.
        /// </summary>
        private const float DesignHeight = 1080;

        /// <summary>
        ///     The last logical window width.
        /// </summary>
        private int lastWindowWidth;

        /// <summary>
        ///     The last logical window height.
        /// </summary>
        private int lastWindowHeight;

        /// <summary>
        ///     The last framebuffer width.
        /// </summary>
        private int lastFramebufferWidth;

        /// <summary>
        ///     The last framebuffer height.
        /// </summary>
        private int lastFramebufferHeight;

        /// <summary>
        ///     The style scale currently applied to ImGui.
        /// </summary>
        private float appliedStyleScale = 1.0f;
        /// <summary>Last editor theme revision applied to the live ImGui style.</summary>
        private int appliedThemeRevision;

        /// <summary>
        ///     The ebo
        /// </summary>
        private uint _ebo;

        /// <summary>
        ///     The font texture.
        /// </summary>
        private uint _fontTexture;

        /// <summary>
        ///     Active graphics backend session and device supplied by optional backend modules.
        /// </summary>
        private IGraphicsSession graphicsSession;
        /// <summary>
        /// The graphics
        /// </summary>
        private IGraphicsDevice graphics;

        /// <summary>
        ///     The shader program
        /// </summary>
        private uint _shaderProgram;

        /// <summary>
        ///     The vao
        /// </summary>
        private uint _vao;

        /// <summary>
        ///     The vbo
        /// </summary>
        private uint _vbo;

        /// <summary>
        ///     The platform
        /// </summary>
        private INativePlatform platform;

#if browserwasm
        /// <summary>
        ///     Pinned handle passed as user data to the browser animation frame callback.
        /// </summary>
        private GCHandle _webLoopHandle;

        /// <summary>
        ///     True once the browser frame loop has been started.
        /// </summary>
        private bool _webLoopStarted;

        /// <summary>
        ///     True once the browser loop has stopped and resources have been released.
        /// </summary>
        private bool _webLoopStopped;

        /// <summary>
        ///     Frame timer shared with the browser animation frame callback.
        /// </summary>
        private Stopwatch _webFrameTimer;

        /// <summary>
        ///     Last frame timestamp used by the browser loop.
        /// </summary>
        private double _webLastTime;

        /// <summary>
        ///     Target frame duration used by the browser loop.
        /// </summary>
        private double _webTargetFrameTime;

        /// <summary>
        ///     ImGui IO state updated on every browser frame.
        /// </summary>
        private ImGuiIoPtr _webIo;

        /// <summary>
        ///     High-resolution timestamp of the last executed browser frame.
        /// </summary>
        private long _webLastFrameTimestamp;

        /// <summary>
        ///     True once at least one browser frame has run.
        /// </summary>
        private bool _webFrameHasRun;

        /// <summary>
        ///     Consecutive unhandled exceptions raised while running browser frames.
        /// </summary>
        private int _webFrameExceptionCount;

        /// <summary>Last observed browser WebGL context restore serial handled by this host.</summary>
        private int _webContextRestoreSerial;

        /// <summary>CPU copy of the ImGui font atlas used to re-upload the texture after context loss.</summary>
        private byte[] _fontAtlasPixels;

        /// <summary>Width in pixels of the stored ImGui font atlas.</summary>
        private int _fontAtlasWidth;

        /// <summary>Height in pixels of the stored ImGui font atlas.</summary>
        private int _fontAtlasHeight;
#endif

        /// <summary>
        ///     The scale factor
        /// </summary>
        internal float scaleFactor;

        /// <summary>
        /// The dockspaceflags
        /// </summary>
        private ImGuiWindowFlags dockspaceflags;


        /// <summary>
        ///     Application entry point.
        /// </summary>
        public void Run()
        {
            bool desktopHost = OperatingSystem.IsMacOS() || OperatingSystem.IsWindows() || OperatingSystem.IsLinux();
            ScenePreferences preferences = _spaceWork.Aspect.CreateDefaultPreferences();
            try
            {
                ScenePreferencesStore preferencesStore = new ScenePreferencesStore();
                preferences = preferencesStore.LoadOrDefault(out string preferenceDiagnostic);
                if (EngineRuntimeSettings.NormalizeDesktopStartupWindowMode(preferences, desktopHost))
                {
                    if (!preferencesStore.Save(preferences, out string startupPreferenceError))
                    {
                        EngineDiagnostics.Warning("Engine", "PREFERENCES_SAVE_FAILED", startupPreferenceError);
                    }
                }

                EngineRuntimeSettings.Apply(preferences);
                _spaceWork?.Editor?.ApplyPreferences(preferences);
                if (!string.IsNullOrEmpty(preferenceDiagnostic) &&
                    preferenceDiagnostic.IndexOf("not found", StringComparison.OrdinalIgnoreCase) < 0)
                {
                    EngineDiagnostics.Warning("Engine", "PREFERENCES_LOAD_FALLBACK", preferenceDiagnostic);
                }
            }
            catch (Exception exception)
            {
                EngineRuntimeSettings.NormalizeDesktopStartupWindowMode(preferences, desktopHost);
                EngineRuntimeSettings.Apply(preferences);
                _spaceWork?.Editor?.ApplyPreferences(preferences);
                EngineDiagnostics.Warning("Engine", "PREFERENCES_LOAD_FAILED", exception.Message);
            }

            EngineBuildInfo.LogBanner();
            EngineDiagnostics.Info("Engine", "ENGINE_START", "Alis Engine starting.",
                "build=" + EngineBuildInfo.ConfigurationName + " " + EngineRuntimeSettings.Describe());
            _spaceWork.Aspect.Record("Engine starting: " + _spaceWork.Aspect.Describe());
            Alis.App.Engine.Localization.EngineLocalization.Initialize();
            double targetFrameTime = EngineRuntimeSettings.TargetFrameTime;
            Stopwatch frameTimer = Stopwatch.StartNew();
            double lastTime = frameTimer.Elapsed.TotalSeconds;


            graphicsSession = GraphicsBackendSettings.CreatePreferredSession(
                preferences.ResolutionWidth,
                preferences.ResolutionHeight,
                EngineBuildInfo.DecorateTitle(HostWindowTitle),
                out string backendMessage);
            if (graphicsSession == null)
            {
                Logger.Info("No graphics backend module could be initialized. " + backendMessage);
                EngineDiagnostics.Error("Engine", "ENGINE_BACKEND_UNAVAILABLE",
                    "No graphics backend module could be initialized.", null, "detail=" + backendMessage);
                return;
            }

            graphics = graphicsSession.Device;
            platform = graphicsSession.Platform;
            GraphicsRuntime.SetActive(graphicsSession.Backend, graphics, platform);
            Logger.Info(backendMessage);
            if (GraphicsDisplaySettings.Apply(platform, EngineRuntimeSettings.Graphics, false, out string displayMessage))
            {
                EngineDiagnostics.Info("Graphics", "DISPLAY_OPTIONS_APPLIED", displayMessage);
            }
            else
            {
                EngineDiagnostics.Warning("Graphics", "DISPLAY_OPTIONS_FAILED", displayMessage);
            }
            EngineDiagnostics.Info("Engine", "ENGINE_BACKEND_READY", backendMessage,
                "backend=" + (graphicsSession.Backend != null ? graphicsSession.Backend.Id : "unknown"));
            SceneGlRenderer.Initialize();
            graphics.SetCapability(GraphicsCapability.DepthTest, true);

            IntPtr imguiContext = ImGui.CreateContext();
            ImGui.SetCurrentContext(imguiContext);

            graphicsSession.MakeCurrent();

            IntPtr currentCtx = ImGui.GetCurrentContext();
            if (currentCtx == IntPtr.Zero)
            {
                currentCtx = ImGui.CreateContext();
            }

            ImGui.SetCurrentContext(currentCtx);

            _spaceWork.io = ImGui.GetIo();

            _spaceWork.io.BackendFlags |= ImGuiBackendFlags.RendererHasVtxOffset |
                                          ImGuiBackendFlags.HasGamepad |
                                          ImGuiBackendFlags.HasMouseHoveredViewport |
                                          ImGuiBackendFlags.HasMouseCursors;


            _spaceWork.io.ConfigFlags |= ImGuiConfigFlags.NavEnableKeyboard |
                                         ImGuiConfigFlags.NavEnableGamepad;

            _spaceWork.io.ConfigFlags |= ImGuiConfigFlags.DockingEnable;
            if (!OperatingSystem.IsBrowser())
            {
                _spaceWork.io.ConfigFlags |= ImGuiConfigFlags.ViewportsEnable;
            }


            _spaceWork.io = ImGui.GetIo();
            _spaceWork.io.WantSaveIniSettings = false;
            
            
            _spaceWork.Viewport = ImGui.GetMainViewport();
            

            CreateImGuiGraphicsResources();

            platform.ShowWindow();
            platform.SetTitle(EngineBuildInfo.DecorateTitle(HostWindowTitle));
            if (desktopHost && platform is IWindowPlacementPlatform windowPlacement)
            {
                windowPlacement.FillWorkArea();
            }

            _spaceWork.io = ImGui.GetIo();
            Logger.Info($"IMGUI VERSION {ImGui.GetVersion()}");

            _spaceWork.io.BackendFlags |= ImGuiBackendFlags.RendererHasVtxOffset
                                          | ImGuiBackendFlags.HasGamepad
                                          | ImGuiBackendFlags.HasMouseHoveredViewport
                                          | ImGuiBackendFlags.HasMouseCursors;

            _spaceWork.io.ConfigFlags |= ImGuiConfigFlags.NavEnableKeyboard
                                         | ImGuiConfigFlags.NavEnableGamepad
                                         | ImGuiConfigFlags.DockingEnable;

            
            
            ImNodes.CreateContext();
            ImPlot.CreateContext();
            ImGuizMo.SetImGuiContext(imguiContext);
            ImGui.SetCurrentContext(imguiContext);

            LoadFonts();
#if browserwasm
            if (platform is WebAssemblyPlatform webPlatform)
            {
                _webContextRestoreSerial = WebAssemblyPlatform.WebGLContextRestoreSerial;
            }
#endif

            SetStyle();
            lastWindowWidth = 0;
            lastWindowHeight = 0;
            lastFramebufferWidth = 0;
            lastFramebufferHeight = 0;
            UpdateWindowMetrics();

            _spaceWork.OnInit();
            _spaceWork.OnStart();
            ApplyApplicationIcon();
            _spaceWork.TopMenuMac.EnsureInstalled();

            for (int i = 0; i < 5; i++)
            {
                _mouseClicked[i] = false;
                _mouseDoubleClicked[i] = false;
                _mouseClickedCount[i] = 0;
                _mouseClickedTime[i] = 1e6; // valor grande = "no activo"
                _prevMouseDown[i] = false;
                _lastClickTime[i] = 0.0;
                _lastClickPos[i] = new Vector2F(0, 0);
            }
            
            dockspaceflags |= ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoCollapse | ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoMove;
            dockspaceflags |= ImGuiWindowFlags.NoBringToFrontOnFocus | ImGuiWindowFlags.NoNavFocus;

            ImGuiIoPtr io = ImGui.GetIo();

            try
            {
                RunGameLoop(frameTimer, ref lastTime, targetFrameTime, io);
            }
            finally
            {
#if browserwasm
                if (!OperatingSystem.IsBrowser())
                {
                    CleanupResources();
                }
#else
                CleanupResources();
#endif
            }
        }

        /// <summary>
        ///     Applies the platform-specific application icon to the native window (PNG on macOS,
        ///     ICO on Windows, BMP on Linux and the favicon on web).
        /// </summary>
        private void ApplyApplicationIcon()
        {
            try
            {
                string iconFile;
                if (OperatingSystem.IsBrowser())
                {
                    iconFile = "app.png";
                }
                else if (OperatingSystem.IsMacOS())
                {
                    iconFile = "Engine_app.png";
                }
                else if (OperatingSystem.IsWindows())
                {
                    iconFile = "Engine_app.ico";
                }
                else
                {
                    iconFile = "Engine_app_256.bmp";
                }

                string iconPath = ResolveIconPath(iconFile);
                if (!string.IsNullOrEmpty(iconPath))
                {
                    platform?.SetWindowIcon(iconPath);
                }
            }
            catch (Exception exception)
            {
                Logger.Info("Could not apply the application icon: " + exception.Message);
                EngineDiagnostics.Warning("Engine", "ICON_APPLY_FAILED", exception.Message);
            }
        }

        /// <summary>
        /// Resolves the icon path using the specified file name
        /// </summary>
        /// <param name="fileName">The file name</param>
        /// <returns>The file name</returns>
        private static string ResolveIconPath(string fileName)
        {
            if (OperatingSystem.IsBrowser())
            {
                return fileName;
            }

            string baseDir = AppContext.BaseDirectory;
            string[] candidates =
            {
                Path.Combine(baseDir, fileName),
                Path.Combine(baseDir, "Assets", "Logo", fileName),
                Path.Combine(Directory.GetCurrentDirectory(), "Assets", "Logo", fileName)
            };
            for (int i = 0; i < candidates.Length; i++)
            {
                if (File.Exists(candidates[i]))
                {
                    return candidates[i];
                }
            }

            return fileName;
        }

        /// <summary>
        ///     Releases ImGui, OpenGL and native platform resources.
        /// </summary>
        private void CleanupResources()
        {
            SafeCleanup(SaveCurrentProjectLayoutOnExit, "LAYOUT_SAVE_FAILED");
            if (_vbo != 0)
            {
                uint vbo = _vbo;
                _vbo = 0;
                SafeCleanup(() => graphics?.DeleteBuffer(vbo), "BUFFER_DELETE_FAILED");
            }

            if (_ebo != 0)
            {
                uint ebo = _ebo;
                _ebo = 0;
                SafeCleanup(() => graphics?.DeleteBuffer(ebo), "BUFFER_DELETE_FAILED");
            }

            if (_vao != 0)
            {
                uint vao = _vao;
                _vao = 0;
                SafeCleanup(() => graphics?.DeleteVertexArray(vao), "VERTEX_ARRAY_DELETE_FAILED");
            }

            if (_shaderProgram != 0)
            {
                uint program = _shaderProgram;
                _shaderProgram = 0;
                SafeCleanup(() => graphics?.DeleteProgram(program), "PROGRAM_DELETE_FAILED");
            }

            if (_fontTexture != 0)
            {
                uint fontTexture = _fontTexture;
                _fontTexture = 0;
                SafeCleanup(() => graphics?.DeleteTexture(fontTexture), "TEXTURE_DELETE_FAILED");
            }

            SafeCleanup(() =>
            {
                EngineDiagnostics.Info("Engine", "ENGINE_STOP", "Cleaning up engine resources.",
                    "build=" + EngineBuildInfo.ConfigurationName);
                _spaceWork?.Aspect?.Record("Engine stopping: " + _spaceWork.Aspect.Describe());
            }, "ENGINE_STOP_LOG_FAILED");
            SafeCleanup(TextureLibrary.Clear, "TEXTURE_LIBRARY_CLEAR_FAILED");
#if ALIS_EXTENSION_AI_AGENT
            SafeCleanup(() => _spaceWork?.AgentRuntime?.Dispose(), "AGENT_DISPOSE_FAILED");
#endif
            SafeCleanup(() => _spaceWork?.HubWindow?.OnDestroy(), "HUB_DESTROY_FAILED");
            SafeCleanup(SceneGlRenderer.Dispose, "SCENE_RENDERER_DISPOSE_FAILED");
            SafeCleanup(GraphicsRuntime.Clear, "GRAPHICS_RUNTIME_CLEAR_FAILED");
            SafeCleanup(() => ImGui.SetCurrentContext(new IntPtr()), "IMGUI_CONTEXT_CLEAR_FAILED");
            SafeCleanup(() => _spaceWork?.Aspect?.Dispose(), "ASPECT_DISPOSE_FAILED");
            SafeCleanup(() => graphicsSession?.Dispose(), "GRAPHICS_SESSION_DISPOSE_FAILED");
            graphicsSession = null;
            graphics = null;
            platform = null;
        }

        /// <summary>Runs one cleanup step and logs failures so remaining resources are still released.</summary>
        private static void SafeCleanup(Action action, string code)
        {
            try
            {
                action?.Invoke();
            }
            catch (Exception exception)
            {
                EngineDiagnostics.Error("Engine", code, "Cleanup step failed: " + exception.Message, exception);
            }
        }

        /// <summary>
        ///     Creates the ImGui shader program and vertex buffers for the current GL context.
        /// </summary>
        private void CreateImGuiGraphicsResources()
        {
            if (graphics == null)
            {
                return;
            }

            const string vertexShaderSource = "#version 330 core\n" +
                                              "layout (location = 0) in vec2 Position;\n" +
                                              "layout (location = 1) in vec2 UV;\n" +
                                              "layout (location = 2) in vec4 Color;\n" +
                                              "out vec2 Frag_UV;\n" +
                                              "out vec4 Frag_Color;\n" +
                                              "uniform mat4 ProjMtx;\n" +
                                              "void main() { Frag_UV = UV; Frag_Color = Color; gl_Position = ProjMtx * vec4(Position.xy, 0, 1); }\n";

            const string fragmentShaderSource = "#version 330 core\n" +
                                                "in vec2 Frag_UV;\n" +
                                                "in vec4 Frag_Color;\n" +
                                                "uniform sampler2D Texture;\n" +
                                                "out vec4 Out_Color;\n" +
                                                "void main() { Out_Color = Frag_Color * texture(Texture, Frag_UV.st); }\n";

            uint vert = graphics.CreateShader(GraphicsShaderStage.Vertex, vertexShaderSource, out bool vertexOk, out string vertexLog);
            if (!vertexOk)
            {
                Logger.Info("Vertex shader compile error: " + vertexLog);
                EngineDiagnostics.Error("Graphics", "SHADER_VERTEX_COMPILE_FAILED", vertexLog);
            }

            uint frag = graphics.CreateShader(GraphicsShaderStage.Fragment, fragmentShaderSource, out bool fragmentOk, out string fragmentLog);
            if (!fragmentOk)
            {
                Logger.Info("Fragment shader compile error: " + fragmentLog);
                EngineDiagnostics.Error("Graphics", "SHADER_FRAGMENT_COMPILE_FAILED", fragmentLog);
            }

            _shaderProgram = graphics.CreateProgram();
            graphics.AttachShader(_shaderProgram, vert);
            graphics.AttachShader(_shaderProgram, frag);
            if (!graphics.LinkProgram(_shaderProgram, out string linkLog))
            {
                Logger.Info("Shader link error: " + linkLog);
                EngineDiagnostics.Error("Graphics", "SHADER_LINK_FAILED", linkLog);
            }

            graphics.DeleteShader(vert);
            graphics.DeleteShader(frag);

            _vao = graphics.GenVertexArray();
            _vbo = graphics.GenBuffer();
            _ebo = graphics.GenBuffer();

            graphics.BindVertexArray(_vao);
            graphics.BindBuffer(GraphicsBufferTarget.ArrayBuffer, _vbo);
            graphics.BindBuffer(GraphicsBufferTarget.ElementArrayBuffer, _ebo);

            int stride = Marshal.SizeOf<ImDrawVert>();
            graphics.DefineVertexAttribute(0, 2, GraphicsAttributeType.Float, false, stride, 0);
            graphics.EnableVertexAttribute(0);
            graphics.DefineVertexAttribute(1, 2, GraphicsAttributeType.Float, false, stride, 8);
            graphics.EnableVertexAttribute(1);
            graphics.DefineVertexAttribute(2, 4, GraphicsAttributeType.UnsignedByte, true, stride, 16);
            graphics.EnableVertexAttribute(2);

            graphics.BindBuffer(GraphicsBufferTarget.ArrayBuffer, 0);
            graphics.BindVertexArray(0);
        }

        /// <summary>
        ///     Runs the game loop
        /// </summary>
        internal void RunGameLoop(Stopwatch frameTimer, ref double lastTime, double targetFrameTime, ImGuiIoPtr io)
        {
#if browserwasm
            if (OperatingSystem.IsBrowser())
            {
                StartBrowserLoop(frameTimer, lastTime, targetFrameTime, io);
                return;
            }
#endif

            while (_spaceWork.IsRunning)
            {
                targetFrameTime = EngineRuntimeSettings.TargetFrameTime;
                double fallbackFrameTime = targetFrameTime > 0.0 ? targetFrameTime : 1.0 / 60.0;
                double now = frameTimer.Elapsed.TotalSeconds;
                double delta = CalculateDeltaTime(ref lastTime, now, fallbackFrameTime);
                io.DeltaTime = (float) delta;

                _spaceWork.IsRunning = platform.PollEvents();
                if (_spaceWork.QuitRequested)
                {
                    _spaceWork.IsRunning = false;
                }

                if (!_spaceWork.IsRunning)
                {
                    break;
                }

                if (!UpdateWindowMetrics())
                {
                    Thread.Sleep(16);
                    continue;
                }

                ProcessKeyWithImgui();
                UpdateMousePosAndButtons();
                ProcessPendingInput();
                Draw();
                graphicsSession?.SwapBuffers();
                CheckGlError();
                if (targetFrameTime > 0.0)
                {
                    ApplyFrameTiming(frameTimer, now, targetFrameTime);
                }
            }
        }

#if browserwasm
        /// <summary>
        ///     Starts a requestAnimationFrame-driven browser loop so the managed entry point can
        ///     return control to the browser event loop.
        /// </summary>
        private unsafe void StartBrowserLoop(Stopwatch frameTimer, double lastTime, double targetFrameTime, ImGuiIoPtr io)
        {
            if (_webLoopStarted)
            {
                return;
            }

            _webLoopStarted = true;
            _webLoopStopped = false;
            _webFrameTimer = frameTimer;
            _webLastTime = lastTime;
            _webTargetFrameTime = targetFrameTime;
            _webIo = io;
            _webFrameHasRun = false;
            _webLoopHandle = GCHandle.Alloc(this);
            IntPtr state = GCHandle.ToIntPtr(_webLoopHandle);
            IntPtr callback = (IntPtr) (delegate* unmanaged[Cdecl]<IntPtr, void>) &RunBrowserFrameCallback;
            Emscripten.SetMainLoopArg(callback, state, 0, 0);
        }

        /// <summary>
        ///     Browser animation frame callback; forwards the call to the active engine instance.
        /// </summary>
        /// <param name="state">GCHandle pointer to the owning engine.</param>
        [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
        private static void RunBrowserFrameCallback(IntPtr state)
        {
            if (state == IntPtr.Zero)
            {
                return;
            }

            GCHandle handle = GCHandle.FromIntPtr(state);
            if (handle.IsAllocated && handle.Target is Engine engine)
            {
                try
                {
                    engine.RunBrowserFrame();
                    engine._webFrameExceptionCount = 0;
                }
                catch (Exception exception)
                {
                    engine.HandleBrowserFrameException(exception);
                }
            }
        }

        /// <summary>
        ///     Logs a browser frame failure and stops the loop cleanly after repeated errors instead
        ///     of aborting the WebAssembly runtime with a fatal unhandled exception.
        /// </summary>
        /// <param name="exception">The exception raised by the frame callback.</param>
        private void HandleBrowserFrameException(Exception exception)
        {
            _webFrameExceptionCount++;
            string message = exception != null ? EngineExceptionNames.GetTypeName(exception) + ": " + exception.Message : "Unknown frame error";
            Logger.Error("Browser frame failed (" + _webFrameExceptionCount + "): " + message);
            EngineDiagnostics.Error("Engine", "BROWSER_FRAME_FAILED", message, exception);
            try
            {
                _spaceWork?.Editor?.SetStatus("Engine error: " + (exception != null ? exception.Message : message));
            }
            catch
            {
                // Keep the frame error path itself safe.
            }

            if (_webFrameExceptionCount >= 3)
            {
                Logger.Error("Stopping browser frame loop after repeated frame errors.");
                try
                {
                    StopBrowserLoop();
                }
                catch
                {
                    _webLoopStopped = true;
                }
            }
        }

        /// <summary>
        ///     Runs one browser frame and stops cleanly when the application exits.
        /// </summary>
        private void RunBrowserFrame()
        {
            if (_webLoopStopped)
            {
                return;
            }

            if (!_spaceWork.IsRunning)
            {
                StopBrowserLoop();
                return;
            }

            if (platform is WebAssemblyPlatform browserPlatform)
            {
                if (WebAssemblyPlatform.IsWebGLContextLost)
                {
                    return;
                }

                RefreshWebGLContext(browserPlatform);
            }

            double targetFrameTime = EngineRuntimeSettings.TargetFrameTime;
            _webTargetFrameTime = targetFrameTime > 0.0 ? targetFrameTime : 0.0;
            long nowTimestamp = Stopwatch.GetTimestamp();
            if (_webTargetFrameTime > 0.0 && _webFrameHasRun &&
                (nowTimestamp - _webLastFrameTimestamp) < (long) (_webTargetFrameTime * Stopwatch.Frequency * 0.85))
            {
                return;
            }

            _webLastFrameTimestamp = nowTimestamp;
            _webFrameHasRun = true;

            double now = _webFrameTimer.Elapsed.TotalSeconds;
            double delta = CalculateDeltaTime(ref _webLastTime, now,
                _webTargetFrameTime > 0.0 ? _webTargetFrameTime : 1.0 / 60.0);
            _webIo.DeltaTime = (float) delta;

            _spaceWork.IsRunning = platform.PollEvents();
            if (_spaceWork.QuitRequested)
            {
                _spaceWork.IsRunning = false;
            }

            if (_spaceWork.IsRunning && UpdateWindowMetrics())
            {
                ProcessKeyWithImgui();
                UpdateMousePosAndButtons();
                ProcessPendingInput();
                Draw();
                graphicsSession?.SwapBuffers();
                CheckGlError();
            }

            if (!_spaceWork.IsRunning)
            {
                StopBrowserLoop();
            }
        }

        /// <summary>
        ///     Recreates host GPU resources after the browser restores a lost WebGL context.
        /// </summary>
        private void RefreshWebGLContext(WebAssemblyPlatform webPlatform)
        {
            int serial = WebAssemblyPlatform.WebGLContextRestoreSerial;
            if (serial == _webContextRestoreSerial)
            {
                return;
            }

            _webContextRestoreSerial = serial;
            Logger.Info("WebGL context restored; recreating GPU resources.");
            EngineDiagnostics.Warning("Graphics", "WEBGL_CONTEXT_RESTORED",
                "WebGL context restored; recreating GPU resources.");
            webPlatform.MakeContextCurrent();
            Alis.Core.Graphic.OpenGL.Gl.Initialize(platform.GetProcAddress);
            Alis.Core.Graphic.OpenGL.Gl.WebGLMode = true;
            _shaderProgram = 0;
            _vao = 0;
            _vbo = 0;
            _ebo = 0;
            _fontTexture = 0;
            if (graphics == null)
            {
                return;
            }

            CreateImGuiGraphicsResources();
            RestoreFontTexture();
            TextureLibrary.ResetForContextRestore();
            SceneGlRenderer.ResetForContextRestore();
            SceneGlRenderer.Initialize();
            lastWindowWidth = 0;
            lastWindowHeight = 0;
            lastFramebufferWidth = 0;
            lastFramebufferHeight = 0;
            UpdateWindowMetrics();
        }

        /// <summary>
        ///     Re-uploads the stored ImGui font atlas after a WebGL context restoration.
        /// </summary>
        private void RestoreFontTexture()
        {
            if (_fontAtlasPixels == null || _fontAtlasWidth <= 0 || _fontAtlasHeight <= 0)
            {
                return;
            }

            GCHandle handle = GCHandle.Alloc(_fontAtlasPixels, GCHandleType.Pinned);
            try
            {
                _fontTexture = LoadTexture(handle.AddrOfPinnedObject(), _fontAtlasWidth, _fontAtlasHeight);
            }
            finally
            {
                handle.Free();
            }

            _spaceWork.FontTextureId = _fontTexture;
            ImFontAtlasPtr fonts = ImGui.GetIo().Fonts;
            fonts.TexId = (IntPtr) _fontTexture;
        }

        /// <summary>
        ///     Cancels the browser animation frame loop and releases resources once.
        /// </summary>
        private void StopBrowserLoop()
        {
            if (_webLoopStopped)
            {
                return;
            }

            _webLoopStopped = true;
            _webLoopStarted = false;
            Emscripten.CancelMainLoop();
            CleanupResources();
            if (_webLoopHandle.IsAllocated)
            {
                _webLoopHandle.Free();
            }
        }
#endif

        /// <summary>
        /// Calculates the delta time using the specified last time
        /// </summary>
        /// <param name="lastTime">The last time</param>
        /// <param name="now">The now</param>
        /// <param name="targetFrameTime">The target frame time</param>
        /// <returns>The delta</returns>
        private static double CalculateDeltaTime(ref double lastTime, double now, double targetFrameTime)
        {
            double delta = now - lastTime;
            lastTime = now;
            if (delta <= 0.0)
            {
                delta = targetFrameTime;
            }
            else if (delta > 0.25)
            {
                delta = 0.25;
            }

            return delta;
        }

        /// <summary>
        /// Processes the pending input
        /// </summary>
        internal void ProcessPendingInput()
        {
            if (platform.TryGetLastInputCharacters(out string pendingChars) && !string.IsNullOrEmpty(pendingChars))
            {
                _spaceWork.io.AddInputCharactersUtf8(pendingChars);
            }
        }

        /// <summary>
        /// Checks the gl error
        /// </summary>
        private void CheckGlError()
        {
            int glError = graphics?.GetError() ?? 0;
            if (glError != 0)
            {
                Logger.Info($"Graphics error after SwapBuffers: 0x{glError:X}");
            }
        }

        /// <summary>
        ///     Applies frame timing to maintain target frame rate
        /// </summary>
        private static void ApplyFrameTiming(Stopwatch frameTimer, double now, double targetFrameTime)
        {
            double frameEnd = frameTimer.Elapsed.TotalSeconds;
            double frameElapsed = frameEnd - now;
            double sleepTime = targetFrameTime - frameElapsed;
            if (sleepTime > 0.0)
            {
                int sleepMs = (int) (sleepTime * 1000.0);
                if (sleepMs > 0)
                {
                    Thread.Sleep(sleepMs);
                }

                while (frameTimer.Elapsed.TotalSeconds - now < targetFrameTime)
                {
                    Thread.SpinWait(10);
                }
            }
        }

        /// <summary>
        ///     Updates the mouse pos and buttons
        /// </summary>
        internal void UpdateMousePosAndButtons()
        {
            ImGuiIoPtr io = ImGui.GetIo();
            bool useButtonTransitions = platform is IMouseButtonTransitionSource;
            Span<bool> mouseButtons = stackalloc bool[5];
            if (!useButtonTransitions)
            {
                if (platform is ISpanNativePlatform spanPlatform)
                {
                    spanPlatform.GetMouseState(out _, out _, mouseButtons);
                }
                else
                {
                    platform.GetMouseState(out _, out _, out bool[] fallbackButtons);
                    int copyLength = Math.Min(fallbackButtons.Length, mouseButtons.Length);
                    fallbackButtons.AsSpan(0, copyLength).CopyTo(mouseButtons);
                }
            }
            platform.GetMousePositionInView(out float mx, out float my);

            if (OperatingSystem.IsBrowser())
            {
                // Browser events report logical top-left pixel coordinates already scaled to the canvas.
                ScaleMousePosition(ref mx, ref my, lastWindowWidth, lastWindowHeight, false, false);
            }
            else if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
            {
                // AppKit view coordinates are absolute pixels with a bottom-left origin.
                ScaleMousePosition(ref mx, ref my, lastWindowWidth, lastWindowHeight, true, false);
            }
            else if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                // WinNativePlatform reports normalized top-left coordinates.
                ScaleMousePosition(ref mx, ref my, lastWindowWidth, lastWindowHeight, false, true);
            }
            else
            {
                // X11/Linux reports absolute top-left pixel coordinates.
                ScaleMousePosition(ref mx, ref my, lastWindowWidth, lastWindowHeight, false, false);
            }

            io.AddMousePosEvent(mx, my);

            if (platform is IMouseButtonTransitionSource buttonTransitions)
            {
                while (buttonTransitions.TryDequeueMouseButtonTransition(out int button, out bool down))
                {
                    if (button >= 0 && button < 5)
                    {
                        io.AddMouseButtonEvent(button, down);
                    }
                }
            }
            else
            {
                for (int i = 0; i < 5; i++)
                {
                    bool isDown = i < mouseButtons.Length ? mouseButtons[i] : default;
                    io.AddMouseButtonEvent(i, isDown);

                    if (isDown)
                    {
                        Logger.Trace($"Mouse button {i}: {"PRESSED"}");
                    }
                }
            }

            float wheel = platform.GetMouseWheel();
#if browserwasm
            if (platform is WebAssemblyPlatform webPlatform)
            {
                wheel = webPlatform.ConsumeMouseWheel();
            }
#endif
            if (Math.Abs(wheel) > float.Epsilon)
            {
                io.AddMouseWheelEvent(0.0f, wheel);
                Logger.Trace($"Mouse wheel: {wheel}");
            }

            if (ImGui.IsAnyMouseDown())
            {
                Logger.Trace("A mouse button is pressed.");
            }
        }

        /// <summary>
        ///     Updates the logical display size, framebuffer scale and OpenGL viewport.
        /// </summary>
        /// <returns><see langword="true"/> when the window has a drawable framebuffer.</returns>
        internal bool UpdateWindowMetrics()
        {
            platform.GetWindowMetrics(out _, out _, out int windowWidth, out int windowHeight, out int framebufferWidth, out int framebufferHeight);
            if (windowWidth <= 0 || windowHeight <= 0 || framebufferWidth <= 0 || framebufferHeight <= 0)
            {
                return false;
            }

            bool metricsChanged = windowWidth != lastWindowWidth || windowHeight != lastWindowHeight ||
                                  framebufferWidth != lastFramebufferWidth || framebufferHeight != lastFramebufferHeight;
            if (metricsChanged)
            {
                lastWindowWidth = windowWidth;
                lastWindowHeight = windowHeight;
                lastFramebufferWidth = framebufferWidth;
                lastFramebufferHeight = framebufferHeight;
                _spaceWork.WidthMainWindow = windowWidth;
                _spaceWork.HeightMainWindow = windowHeight;

                ImGuiIoPtr io = ImGui.GetIo();
                io.DisplaySize = new Vector2F(windowWidth, windowHeight);
                io.DisplayFramebufferScale = new Vector2F(
                    (float) framebufferWidth / windowWidth,
                    (float) framebufferHeight / windowHeight);
                graphics?.SetViewport(0, 0, framebufferWidth, framebufferHeight);
            }

            float nextScale = Math.Min(windowWidth / DesignWidth, windowHeight / DesignHeight);
            if (nextScale <= 0)
            {
                nextScale = 1.0f;
            }

            nextScale *= Math.Clamp(EngineRuntimeSettings.UiScale, 0.5f, 2f);

            if (metricsChanged || Math.Abs(nextScale - appliedStyleScale) > 0.001f ||
                EditorTheme.Revision != appliedThemeRevision)
            {
                appliedThemeRevision = EditorTheme.Revision;
                SetStyle();
                ref ImGuiStyle style = ref ImGui.GetStyle();
                style.ScaleAllSizes(nextScale);
                _spaceWork.Style = style;
                _spaceWork.io.FontGlobalScale = nextScale;
                appliedStyleScale = nextScale;
            }

            scaleFactor = nextScale;

            return true;
        }

        /// <summary>
        ///     Converts platform mouse coordinates to ImGui logical coordinates.
        /// </summary>
        /// <param name="x">The mouse x coordinate.</param>
        /// <param name="y">The mouse y coordinate.</param>
        /// <param name="windowWidth">The logical window width.</param>
        /// <param name="windowHeight">The logical window height.</param>
        public static void ScaleMousePosition(ref float x, ref float y, int windowWidth, int windowHeight)
        {
            ScaleMousePosition(ref x, ref y, windowWidth, windowHeight, true, true);
        }

        /// <summary>
        ///     Converts platform mouse coordinates to ImGui logical coordinates.
        /// </summary>
        /// <param name="x">The mouse x coordinate.</param>
        /// <param name="y">The mouse y coordinate.</param>
        /// <param name="windowWidth">The logical window width.</param>
        /// <param name="windowHeight">The logical window height.</param>
        /// <param name="invertY">Whether the platform uses a bottom-left origin.</param>
        /// <param name="normalized">Whether the platform reports coordinates normalized to the window size.</param>
        public static void ScaleMousePosition(
            ref float x,
            ref float y,
            int windowWidth,
            int windowHeight,
            bool invertY,
            bool normalized)
        {
            if (windowWidth <= 0 || windowHeight <= 0)
            {
                x = -1;
                y = -1;
                return;
            }

            if (normalized)
            {
                x *= windowWidth;
                y *= windowHeight;
            }

            if (invertY)
            {
                y = windowHeight - y;
            }

            x = Math.Clamp(x, 0, windowWidth);
            y = Math.Clamp(y, 0, windowHeight);
        }

        /// <summary>
        ///     Processes the key with imgui
        /// </summary>
        internal void ProcessKeyWithImgui()
        {
            ProcessModifiersWithImgui();
            if (platform is IKeyTransitionSource keyTransitions)
            {
                while (keyTransitions.TryDequeueKeyTransition(out ConsoleKey key, out bool down))
                {
                    if (TryMapConsoleKeyToImgui(key, out ImGuiKey mapped))
                    {
                        _spaceWork.io.AddKeyEvent(mapped, down);
                    }
                }

                return;
            }

            ProcessKey(_spaceWork.io, ConsoleKey.Backspace, ImGuiKey.Backspace);
            ProcessKey(_spaceWork.io, ConsoleKey.Tab, ImGuiKey.Tab);
            ProcessKey(_spaceWork.io, ConsoleKey.Enter, ImGuiKey.Enter);
            ProcessKey(_spaceWork.io, ConsoleKey.Pause, ImGuiKey.Pause);
            ProcessKey(_spaceWork.io, ConsoleKey.PrintScreen, ImGuiKey.PrintScreen);
            ProcessKey(_spaceWork.io, ConsoleKey.Escape, ImGuiKey.Escape);
            ProcessKey(_spaceWork.io, ConsoleKey.Spacebar, ImGuiKey.Space);
            ProcessKey(_spaceWork.io, ConsoleKey.PageUp, ImGuiKey.PageUp);
            ProcessKey(_spaceWork.io, ConsoleKey.PageDown, ImGuiKey.PageDown);
            ProcessKey(_spaceWork.io, ConsoleKey.End, ImGuiKey.End);
            ProcessKey(_spaceWork.io, ConsoleKey.Home, ImGuiKey.Home);
            ProcessKey(_spaceWork.io, ConsoleKey.Insert, ImGuiKey.Insert);
            ProcessKey(_spaceWork.io, ConsoleKey.Delete, ImGuiKey.Delete);
            ProcessKey(_spaceWork.io, ConsoleKey.LeftArrow, ImGuiKey.LeftArrow);
            ProcessKey(_spaceWork.io, ConsoleKey.UpArrow, ImGuiKey.UpArrow);
            ProcessKey(_spaceWork.io, ConsoleKey.RightArrow, ImGuiKey.RightArrow);
            ProcessKey(_spaceWork.io, ConsoleKey.DownArrow, ImGuiKey.DownArrow);
            ProcessKey(_spaceWork.io, ConsoleKey.D0, ImGuiKey._0);
            ProcessKey(_spaceWork.io, ConsoleKey.D1, ImGuiKey._1);
            ProcessKey(_spaceWork.io, ConsoleKey.D2, ImGuiKey._2);
            ProcessKey(_spaceWork.io, ConsoleKey.D3, ImGuiKey._3);
            ProcessKey(_spaceWork.io, ConsoleKey.D4, ImGuiKey._4);
            ProcessKey(_spaceWork.io, ConsoleKey.D5, ImGuiKey._5);
            ProcessKey(_spaceWork.io, ConsoleKey.D6, ImGuiKey._6);
            ProcessKey(_spaceWork.io, ConsoleKey.D7, ImGuiKey._7);
            ProcessKey(_spaceWork.io, ConsoleKey.D8, ImGuiKey._8);
            ProcessKey(_spaceWork.io, ConsoleKey.D9, ImGuiKey._9);
            ProcessKey(_spaceWork.io, ConsoleKey.A, ImGuiKey.A);
            ProcessKey(_spaceWork.io, ConsoleKey.B, ImGuiKey.B);
            ProcessKey(_spaceWork.io, ConsoleKey.C, ImGuiKey.C);
            ProcessKey(_spaceWork.io, ConsoleKey.D, ImGuiKey.D);
            ProcessKey(_spaceWork.io, ConsoleKey.E, ImGuiKey.E);
            ProcessKey(_spaceWork.io, ConsoleKey.F, ImGuiKey.F);
            ProcessKey(_spaceWork.io, ConsoleKey.G, ImGuiKey.G);
            ProcessKey(_spaceWork.io, ConsoleKey.H, ImGuiKey.H);
            ProcessKey(_spaceWork.io, ConsoleKey.I, ImGuiKey.I);
            ProcessKey(_spaceWork.io, ConsoleKey.J, ImGuiKey.J);
            ProcessKey(_spaceWork.io, ConsoleKey.K, ImGuiKey.K);
            ProcessKey(_spaceWork.io, ConsoleKey.L, ImGuiKey.L);
            ProcessKey(_spaceWork.io, ConsoleKey.M, ImGuiKey.M);
            ProcessKey(_spaceWork.io, ConsoleKey.N, ImGuiKey.N);
            ProcessKey(_spaceWork.io, ConsoleKey.O, ImGuiKey.O);
            ProcessKey(_spaceWork.io, ConsoleKey.P, ImGuiKey.P);
            ProcessKey(_spaceWork.io, ConsoleKey.Q, ImGuiKey.Q);
            ProcessKey(_spaceWork.io, ConsoleKey.R, ImGuiKey.R);
            ProcessKey(_spaceWork.io, ConsoleKey.S, ImGuiKey.S);
            ProcessKey(_spaceWork.io, ConsoleKey.T, ImGuiKey.T);
            ProcessKey(_spaceWork.io, ConsoleKey.U, ImGuiKey.U);
            ProcessKey(_spaceWork.io, ConsoleKey.V, ImGuiKey.V);
            ProcessKey(_spaceWork.io, ConsoleKey.W, ImGuiKey.W);
            ProcessKey(_spaceWork.io, ConsoleKey.X, ImGuiKey.X);
            ProcessKey(_spaceWork.io, ConsoleKey.Y, ImGuiKey.Y);
            ProcessKey(_spaceWork.io, ConsoleKey.Z, ImGuiKey.Z);
            ProcessKey(_spaceWork.io, ConsoleKey.F1, ImGuiKey.F1);
            ProcessKey(_spaceWork.io, ConsoleKey.F2, ImGuiKey.F2);
            ProcessKey(_spaceWork.io, ConsoleKey.F3, ImGuiKey.F3);
            ProcessKey(_spaceWork.io, ConsoleKey.F4, ImGuiKey.F4);
            ProcessKey(_spaceWork.io, ConsoleKey.F5, ImGuiKey.F5);
            ProcessKey(_spaceWork.io, ConsoleKey.F6, ImGuiKey.F6);
            ProcessKey(_spaceWork.io, ConsoleKey.F7, ImGuiKey.F7);
            ProcessKey(_spaceWork.io, ConsoleKey.F8, ImGuiKey.F8);
            ProcessKey(_spaceWork.io, ConsoleKey.F9, ImGuiKey.F9);
            ProcessKey(_spaceWork.io, ConsoleKey.F10, ImGuiKey.F10);
            ProcessKey(_spaceWork.io, ConsoleKey.F11, ImGuiKey.F11);
            ProcessKey(_spaceWork.io, ConsoleKey.F12, ImGuiKey.F12);
            ProcessKey(_spaceWork.io, ConsoleKey.NumPad0, ImGuiKey.Keypad0);
            ProcessKey(_spaceWork.io, ConsoleKey.NumPad1, ImGuiKey.Keypad1);
            ProcessKey(_spaceWork.io, ConsoleKey.NumPad2, ImGuiKey.Keypad2);
            ProcessKey(_spaceWork.io, ConsoleKey.NumPad3, ImGuiKey.Keypad3);
            ProcessKey(_spaceWork.io, ConsoleKey.NumPad4, ImGuiKey.Keypad4);
            ProcessKey(_spaceWork.io, ConsoleKey.NumPad5, ImGuiKey.Keypad5);
            ProcessKey(_spaceWork.io, ConsoleKey.NumPad6, ImGuiKey.Keypad6);
            ProcessKey(_spaceWork.io, ConsoleKey.NumPad7, ImGuiKey.Keypad7);
            ProcessKey(_spaceWork.io, ConsoleKey.NumPad8, ImGuiKey.Keypad8);
            ProcessKey(_spaceWork.io, ConsoleKey.NumPad9, ImGuiKey.Keypad9);
            ProcessKey(_spaceWork.io, ConsoleKey.Multiply, ImGuiKey.KeypadMultiply);
            ProcessKey(_spaceWork.io, ConsoleKey.Add, ImGuiKey.KeypadAdd);
            ProcessKey(_spaceWork.io, ConsoleKey.Subtract, ImGuiKey.KeypadSubtract);
            ProcessKey(_spaceWork.io, ConsoleKey.Divide, ImGuiKey.KeypadDivide);
            ProcessKey(_spaceWork.io, ConsoleKey.Decimal, ImGuiKey.KeypadDecimal);
            ProcessKey(_spaceWork.io, ConsoleKey.OemMinus, ImGuiKey.Minus);
            ProcessKey(_spaceWork.io, ConsoleKey.OemComma, ImGuiKey.Comma);
            ProcessKey(_spaceWork.io, ConsoleKey.OemPeriod, ImGuiKey.Period);
            ProcessKey(_spaceWork.io, ConsoleKey.OemPlus, ImGuiKey.Equal);
            ProcessKey(_spaceWork.io, ConsoleKey.Oem1, ImGuiKey.Semicolon);
            ProcessKey(_spaceWork.io, ConsoleKey.Oem2, ImGuiKey.Slash);
            ProcessKey(_spaceWork.io, ConsoleKey.Oem3, ImGuiKey.GraveAccent);
            ProcessKey(_spaceWork.io, ConsoleKey.Oem4, ImGuiKey.LeftBracket);
            ProcessKey(_spaceWork.io, ConsoleKey.Oem5, ImGuiKey.Backslash);
            ProcessKey(_spaceWork.io, ConsoleKey.Oem6, ImGuiKey.RightBracket);
            ProcessKey(_spaceWork.io, ConsoleKey.Oem7, ImGuiKey.Apostrophe);
            ProcessKey(_spaceWork.io, ConsoleKey.LeftWindows, ImGuiKey.LeftSuper);
            ProcessKey(_spaceWork.io, ConsoleKey.RightWindows, ImGuiKey.RightSuper);
        }

        /// <summary>
        ///     Sends the held keyboard modifiers to ImGui.
        /// </summary>
        private void ProcessModifiersWithImgui()
        {
            KeyModifiers modifiers = platform is IModifierKeySource source
                ? source.GetModifiers()
                : KeyModifiers.None;
            _spaceWork.io.AddKeyEvent(ImGuiKey.LeftShift, (modifiers & KeyModifiers.Shift) != 0);
            _spaceWork.io.AddKeyEvent(ImGuiKey.LeftCtrl, (modifiers & KeyModifiers.Control) != 0);
            _spaceWork.io.AddKeyEvent(ImGuiKey.LeftAlt, (modifiers & KeyModifiers.Alt) != 0);
            _spaceWork.io.AddKeyEvent(ImGuiKey.LeftSuper, (modifiers & KeyModifiers.Super) != 0);
        }

        /// <summary>
        ///     Maps platform keyboard transitions to the corresponding ImGui key.
        /// </summary>
        private static bool TryMapConsoleKeyToImgui(ConsoleKey key, out ImGuiKey mapped)
        {
            switch (key)
            {
                case ConsoleKey.Backspace: mapped = ImGuiKey.Backspace; return true;
                case ConsoleKey.Tab: mapped = ImGuiKey.Tab; return true;
                case ConsoleKey.Enter: mapped = ImGuiKey.Enter; return true;
                case ConsoleKey.Pause: mapped = ImGuiKey.Pause; return true;
                case ConsoleKey.PrintScreen: mapped = ImGuiKey.PrintScreen; return true;
                case ConsoleKey.Escape: mapped = ImGuiKey.Escape; return true;
                case ConsoleKey.Spacebar: mapped = ImGuiKey.Space; return true;
                case ConsoleKey.PageUp: mapped = ImGuiKey.PageUp; return true;
                case ConsoleKey.PageDown: mapped = ImGuiKey.PageDown; return true;
                case ConsoleKey.End: mapped = ImGuiKey.End; return true;
                case ConsoleKey.Home: mapped = ImGuiKey.Home; return true;
                case ConsoleKey.Insert: mapped = ImGuiKey.Insert; return true;
                case ConsoleKey.Delete: mapped = ImGuiKey.Delete; return true;
                case ConsoleKey.LeftArrow: mapped = ImGuiKey.LeftArrow; return true;
                case ConsoleKey.UpArrow: mapped = ImGuiKey.UpArrow; return true;
                case ConsoleKey.RightArrow: mapped = ImGuiKey.RightArrow; return true;
                case ConsoleKey.DownArrow: mapped = ImGuiKey.DownArrow; return true;
                case ConsoleKey.D0: mapped = ImGuiKey._0; return true;
                case ConsoleKey.D1: mapped = ImGuiKey._1; return true;
                case ConsoleKey.D2: mapped = ImGuiKey._2; return true;
                case ConsoleKey.D3: mapped = ImGuiKey._3; return true;
                case ConsoleKey.D4: mapped = ImGuiKey._4; return true;
                case ConsoleKey.D5: mapped = ImGuiKey._5; return true;
                case ConsoleKey.D6: mapped = ImGuiKey._6; return true;
                case ConsoleKey.D7: mapped = ImGuiKey._7; return true;
                case ConsoleKey.D8: mapped = ImGuiKey._8; return true;
                case ConsoleKey.D9: mapped = ImGuiKey._9; return true;
                case ConsoleKey.A: mapped = ImGuiKey.A; return true;
                case ConsoleKey.B: mapped = ImGuiKey.B; return true;
                case ConsoleKey.C: mapped = ImGuiKey.C; return true;
                case ConsoleKey.D: mapped = ImGuiKey.D; return true;
                case ConsoleKey.E: mapped = ImGuiKey.E; return true;
                case ConsoleKey.F: mapped = ImGuiKey.F; return true;
                case ConsoleKey.G: mapped = ImGuiKey.G; return true;
                case ConsoleKey.H: mapped = ImGuiKey.H; return true;
                case ConsoleKey.I: mapped = ImGuiKey.I; return true;
                case ConsoleKey.J: mapped = ImGuiKey.J; return true;
                case ConsoleKey.K: mapped = ImGuiKey.K; return true;
                case ConsoleKey.L: mapped = ImGuiKey.L; return true;
                case ConsoleKey.M: mapped = ImGuiKey.M; return true;
                case ConsoleKey.N: mapped = ImGuiKey.N; return true;
                case ConsoleKey.O: mapped = ImGuiKey.O; return true;
                case ConsoleKey.P: mapped = ImGuiKey.P; return true;
                case ConsoleKey.Q: mapped = ImGuiKey.Q; return true;
                case ConsoleKey.R: mapped = ImGuiKey.R; return true;
                case ConsoleKey.S: mapped = ImGuiKey.S; return true;
                case ConsoleKey.T: mapped = ImGuiKey.T; return true;
                case ConsoleKey.U: mapped = ImGuiKey.U; return true;
                case ConsoleKey.V: mapped = ImGuiKey.V; return true;
                case ConsoleKey.W: mapped = ImGuiKey.W; return true;
                case ConsoleKey.X: mapped = ImGuiKey.X; return true;
                case ConsoleKey.Y: mapped = ImGuiKey.Y; return true;
                case ConsoleKey.Z: mapped = ImGuiKey.Z; return true;
                case ConsoleKey.F1: mapped = ImGuiKey.F1; return true;
                case ConsoleKey.F2: mapped = ImGuiKey.F2; return true;
                case ConsoleKey.F3: mapped = ImGuiKey.F3; return true;
                case ConsoleKey.F4: mapped = ImGuiKey.F4; return true;
                case ConsoleKey.F5: mapped = ImGuiKey.F5; return true;
                case ConsoleKey.F6: mapped = ImGuiKey.F6; return true;
                case ConsoleKey.F7: mapped = ImGuiKey.F7; return true;
                case ConsoleKey.F8: mapped = ImGuiKey.F8; return true;
                case ConsoleKey.F9: mapped = ImGuiKey.F9; return true;
                case ConsoleKey.F10: mapped = ImGuiKey.F10; return true;
                case ConsoleKey.F11: mapped = ImGuiKey.F11; return true;
                case ConsoleKey.F12: mapped = ImGuiKey.F12; return true;
                case ConsoleKey.NumPad0: mapped = ImGuiKey.Keypad0; return true;
                case ConsoleKey.NumPad1: mapped = ImGuiKey.Keypad1; return true;
                case ConsoleKey.NumPad2: mapped = ImGuiKey.Keypad2; return true;
                case ConsoleKey.NumPad3: mapped = ImGuiKey.Keypad3; return true;
                case ConsoleKey.NumPad4: mapped = ImGuiKey.Keypad4; return true;
                case ConsoleKey.NumPad5: mapped = ImGuiKey.Keypad5; return true;
                case ConsoleKey.NumPad6: mapped = ImGuiKey.Keypad6; return true;
                case ConsoleKey.NumPad7: mapped = ImGuiKey.Keypad7; return true;
                case ConsoleKey.NumPad8: mapped = ImGuiKey.Keypad8; return true;
                case ConsoleKey.NumPad9: mapped = ImGuiKey.Keypad9; return true;
                case ConsoleKey.Multiply: mapped = ImGuiKey.KeypadMultiply; return true;
                case ConsoleKey.Add: mapped = ImGuiKey.KeypadAdd; return true;
                case ConsoleKey.Subtract: mapped = ImGuiKey.KeypadSubtract; return true;
                case ConsoleKey.Divide: mapped = ImGuiKey.KeypadDivide; return true;
                case ConsoleKey.Decimal: mapped = ImGuiKey.KeypadDecimal; return true;
                case ConsoleKey.OemMinus: mapped = ImGuiKey.Minus; return true;
                case ConsoleKey.OemComma: mapped = ImGuiKey.Comma; return true;
                case ConsoleKey.OemPeriod: mapped = ImGuiKey.Period; return true;
                case ConsoleKey.OemPlus: mapped = ImGuiKey.Equal; return true;
                case ConsoleKey.Oem1: mapped = ImGuiKey.Semicolon; return true;
                case ConsoleKey.Oem2: mapped = ImGuiKey.Slash; return true;
                case ConsoleKey.Oem3: mapped = ImGuiKey.GraveAccent; return true;
                case ConsoleKey.Oem4: mapped = ImGuiKey.LeftBracket; return true;
                case ConsoleKey.Oem5: mapped = ImGuiKey.Backslash; return true;
                case ConsoleKey.Oem6: mapped = ImGuiKey.RightBracket; return true;
                case ConsoleKey.Oem7: mapped = ImGuiKey.Apostrophe; return true;
                case ConsoleKey.LeftWindows: mapped = ImGuiKey.LeftSuper; return true;
                case ConsoleKey.RightWindows: mapped = ImGuiKey.RightSuper; return true;
                default: mapped = ImGuiKey.None; return false;
            }
        }

        /// <summary>
        ///     Processes a single key mapping
        /// </summary>
        internal void ProcessKey(ImGuiIoPtr io, ConsoleKey consoleKey, ImGuiKey imguiKey)
        {
            io.AddKeyEvent(imguiKey, platform.IsKeyDown(consoleKey));
        }


        /// <summary>
        ///     Loads the fonts
        /// </summary>
        internal void LoadFonts()
        {
            ImFontAtlasPtr fonts = ImGui.GetIo().Fonts;

            int fontSize = EditorTheme.FontBodySize;
            int fontSizeIcon = EditorTheme.FontIconSize;

            MemoryStream fontFileSolid = AssetRegistry.GetResourceMemoryStreamByName(EditorTheme.FontRegularResource);
            IntPtr fontData = Marshal.AllocHGlobal((int) fontFileSolid.Length);
            byte[] fontDataBytes = new byte[fontFileSolid.Length];
            fontFileSolid.ReadExactly(fontDataBytes, 0, (int) fontFileSolid.Length);
            Marshal.Copy(fontDataBytes, 0, fontData, (int) fontFileSolid.Length);
            _spaceWork.FontLoaded16Solid = fonts.AddFontFromMemoryTtf(fontData, fontSize, fontSize);

            try
            {
                ImFontConfigPtr iconsConfig = ImGui.ImFontConfig();
                iconsConfig.MergeMode = true;
                iconsConfig.SnapH = true;
                iconsConfig.GlyphMinAdvanceX = EditorTheme.FontIconAdvance;

                ushort[] iconRanges = new ushort[3];
                iconRanges[0] = FontAwesome5.IconMin;
                iconRanges[1] = FontAwesome5.IconMax;
                iconRanges[2] = 0;

                GCHandle iconRangesHandle = GCHandle.Alloc(iconRanges, GCHandleType.Pinned);

                IntPtr rangePtr = iconRangesHandle.AddrOfPinnedObject();


                MemoryStream fontAwesome = AssetRegistry.GetResourceMemoryStreamByName(FontAwesome5.NameSolid);
                IntPtr fontAwesomeData = Marshal.AllocHGlobal((int) fontAwesome.Length);
                byte[] fontAwesomeDataBytes = new byte[fontAwesome.Length];
                fontAwesome.ReadExactly(fontAwesomeDataBytes, 0, (int) fontAwesome.Length);
                Marshal.Copy(fontAwesomeDataBytes, 0, fontAwesomeData, (int) fontAwesome.Length);
                fonts.AddFontFromMemoryTtf(fontAwesomeData, fontSizeIcon, fontSizeIcon, iconsConfig, rangePtr);
            }
            catch (Exception e)
            {
                Logger.Exception(@$"ERROR, FONT ICONS NOT FOUND: {FontAwesome5.NameSolid} {e.Message}");
                return;
            }

            MemoryStream fontFileSolid12 = AssetRegistry.GetResourceMemoryStreamByName(EditorTheme.FontRegularResource);
            IntPtr fontData12 = Marshal.AllocHGlobal((int) fontFileSolid12.Length);
            byte[] fontDataBytes12 = new byte[fontFileSolid12.Length];
            fontFileSolid12.ReadExactly(fontDataBytes12, 0, (int) fontFileSolid12.Length);
            Marshal.Copy(fontDataBytes12, 0, fontData12, (int) fontFileSolid12.Length);
            _spaceWork.FontLoaded10Solid = fonts.AddFontFromMemoryTtf(fontData12, EditorTheme.FontCaptionSize, EditorTheme.FontCaptionSize);

            try
            {
                ImFontConfigPtr iconsConfig = ImGui.ImFontConfig();
                iconsConfig.MergeMode = true;
                iconsConfig.SnapH = true;
                iconsConfig.GlyphMinAdvanceX = EditorTheme.FontIconAdvance;

                ushort[] iconRanges = new ushort[3];
                iconRanges[0] = FontAwesome5.IconMin;
                iconRanges[1] = FontAwesome5.IconMax;
                iconRanges[2] = 0;

                GCHandle iconRangesHandle = GCHandle.Alloc(iconRanges, GCHandleType.Pinned);

                IntPtr rangePtr = iconRangesHandle.AddrOfPinnedObject();

                MemoryStream fontAwesome12 = AssetRegistry.GetResourceMemoryStreamByName(FontAwesome5.NameSolid);
                IntPtr fontAwesomeData12 = Marshal.AllocHGlobal((int) fontAwesome12.Length);
                byte[] fontAwesomeDataBytes12 = new byte[fontAwesome12.Length];
                fontAwesome12.ReadExactly(fontAwesomeDataBytes12, 0, (int) fontAwesome12.Length);
                Marshal.Copy(fontAwesomeDataBytes12, 0, fontAwesomeData12, (int) fontAwesome12.Length);
                fonts.AddFontFromMemoryTtf(fontAwesomeData12, EditorTheme.FontCaptionSize, EditorTheme.FontCaptionSize, iconsConfig, rangePtr);
            }
            catch (Exception e)
            {
                Logger.Exception(@$"ERROR, FONT ICONS NOT FOUND: {FontAwesome5.NameSolid} {e.Message}");
                return;
            }

            MemoryStream fontFileSolid40 = AssetRegistry.GetResourceMemoryStreamByName(EditorTheme.FontBoldResource);
            IntPtr fontData40 = Marshal.AllocHGlobal((int) fontFileSolid40.Length);
            byte[] fontDataBytes40 = new byte[fontFileSolid40.Length];
            fontFileSolid40.ReadExactly(fontDataBytes40, 0, (int) fontFileSolid40.Length);
            Marshal.Copy(fontDataBytes40, 0, fontData40, (int) fontFileSolid40.Length);
            _spaceWork.FontLoaded45Bold = fonts.AddFontFromMemoryTtf(fontData40, EditorTheme.FontDisplaySize, EditorTheme.FontDisplaySize);

            try
            {
                ImFontConfigPtr iconsConfig = ImGui.ImFontConfig();
                iconsConfig.MergeMode = true;
                iconsConfig.SnapH = true;
                iconsConfig.GlyphMinAdvanceX = EditorTheme.FontIconAdvance;

                ushort[] iconRanges = new ushort[3];
                iconRanges[0] = FontAwesome5.IconMin;
                iconRanges[1] = FontAwesome5.IconMax;
                iconRanges[2] = 0;

                GCHandle iconRangesHandle = GCHandle.Alloc(iconRanges, GCHandleType.Pinned);

                IntPtr rangePtr = iconRangesHandle.AddrOfPinnedObject();

                MemoryStream fontAwesome40 = AssetRegistry.GetResourceMemoryStreamByName(FontAwesome5.NameSolid);
                IntPtr fontAwesomeData40 = Marshal.AllocHGlobal((int) fontAwesome40.Length);
                byte[] fontAwesomeDataBytes40 = new byte[fontAwesome40.Length];
                fontAwesome40.ReadExactly(fontAwesomeDataBytes40, 0, (int) fontAwesome40.Length);
                Marshal.Copy(fontAwesomeDataBytes40, 0, fontAwesomeData40, (int) fontAwesome40.Length);
                fonts.AddFontFromMemoryTtf(fontAwesomeData40, EditorTheme.FontDisplaySize, EditorTheme.FontDisplaySize, iconsConfig, rangePtr);
            }
            catch (Exception e)
            {
                Logger.Exception(@$"ERROR, FONT ICONS NOT FOUND: {FontAwesome5.NameSolid} {e.Message}");
                return;
            }

            MemoryStream fontFileSolid28 = AssetRegistry.GetResourceMemoryStreamByName(EditorTheme.FontBoldResource);
            IntPtr fontData28 = Marshal.AllocHGlobal((int) fontFileSolid28.Length);
            byte[] fontDataBytes28 = new byte[fontFileSolid28.Length];
            fontFileSolid28.ReadExactly(fontDataBytes28, 0, (int) fontFileSolid28.Length);
            Marshal.Copy(fontDataBytes28, 0, fontData28, (int) fontFileSolid28.Length);
            _spaceWork.FontLoaded30Bold = fonts.AddFontFromMemoryTtf(fontData28, EditorTheme.FontHeadingSize, EditorTheme.FontHeadingSize);
            try
            {
                ImFontConfigPtr iconsConfig = ImGui.ImFontConfig();
                iconsConfig.MergeMode = true;
                iconsConfig.SnapH = true;
                iconsConfig.GlyphMinAdvanceX = EditorTheme.FontIconAdvance;

                ushort[] iconRanges = new ushort[3];
                iconRanges[0] = FontAwesome5.IconMin;
                iconRanges[1] = FontAwesome5.IconMax;
                iconRanges[2] = 0;

                GCHandle iconRangesHandle = GCHandle.Alloc(iconRanges, GCHandleType.Pinned);

                IntPtr rangePtr = iconRangesHandle.AddrOfPinnedObject();

                MemoryStream fontAwesome28 = AssetRegistry.GetResourceMemoryStreamByName(FontAwesome5.NameSolid);
                IntPtr fontAwesomeData28 = Marshal.AllocHGlobal((int) fontAwesome28.Length);
                byte[] fontAwesomeDataBytes28 = new byte[fontAwesome28.Length];
                fontAwesome28.ReadExactly(fontAwesomeDataBytes28, 0, (int) fontAwesome28.Length);
                Marshal.Copy(fontAwesomeDataBytes28, 0, fontAwesomeData28, (int) fontAwesome28.Length);
                fonts.AddFontFromMemoryTtf(fontAwesomeData28, EditorTheme.FontHeadingSize, EditorTheme.FontHeadingSize, iconsConfig, rangePtr);
            }
            catch (Exception e)
            {
                Logger.Exception(@$"ERROR, FONT ICONS NOT FOUND: {FontAwesome5.NameSolid} {e.Message}");
                return;
            }

            MemoryStream fontFileSolidLight = AssetRegistry.GetResourceMemoryStreamByName(EditorTheme.FontRegularResource);
            IntPtr fontDataLight = Marshal.AllocHGlobal((int) fontFileSolidLight.Length);
            byte[] fontDataBytesLight = new byte[fontFileSolidLight.Length];
            fontFileSolidLight.ReadExactly(fontDataBytesLight, 0, (int) fontFileSolidLight.Length);
            Marshal.Copy(fontDataBytesLight, 0, fontDataLight, (int) fontFileSolidLight.Length);
            _spaceWork.FontLoaded16Light = fonts.AddFontFromMemoryTtf(fontDataLight, fontSize, fontSize);

            try
            {
                ImFontConfigPtr iconsConfig = ImGui.ImFontConfig();
                iconsConfig.MergeMode = true;
                iconsConfig.SnapH = true;
                iconsConfig.GlyphMinAdvanceX = 20f;

                ushort[] iconRanges = new ushort[3];
                iconRanges[0] = FontAwesome5.IconMin;
                iconRanges[1] = FontAwesome5.IconMax;
                iconRanges[2] = 0;

                GCHandle iconRangesHandle = GCHandle.Alloc(iconRanges, GCHandleType.Pinned);

                IntPtr rangePtr = iconRangesHandle.AddrOfPinnedObject();


                MemoryStream fontAwesome = AssetRegistry.GetResourceMemoryStreamByName(FontAwesome5.NameLight);
                IntPtr fontAwesomeData = Marshal.AllocHGlobal((int) fontAwesome.Length);
                byte[] fontAwesomeDataBytes = new byte[fontAwesome.Length];
                fontAwesome.ReadExactly(fontAwesomeDataBytes, 0, (int) fontAwesome.Length);
                Marshal.Copy(fontAwesomeDataBytes, 0, fontAwesomeData, (int) fontAwesome.Length);
                fonts.AddFontFromMemoryTtf(fontAwesomeData, fontSizeIcon, fontSizeIcon, iconsConfig, rangePtr);
            }
            catch (Exception e)
            {
                Logger.Exception(@$"ERROR, FONT ICONS NOT FOUND: {FontAwesome5.NameLight} {e.Message}");
                return;
            }

            fonts.GetTexDataAsRgba32(out IntPtr pixelData, out int texWidth, out int texHeight, out int bytesPerPixel);
#if browserwasm
            if (OperatingSystem.IsBrowser())
            {
                _fontAtlasPixels = new byte[texWidth * texHeight * bytesPerPixel];
                Marshal.Copy(pixelData, _fontAtlasPixels, 0, _fontAtlasPixels.Length);
                _fontAtlasWidth = texWidth;
                _fontAtlasHeight = texHeight;
            }
#endif
            _fontTexture = LoadTexture(pixelData, texWidth, texHeight);
            _spaceWork.FontTextureId = _fontTexture;
            fonts.TexId = (IntPtr) _fontTexture;
            fonts.ClearTexData();
        }

        /// <summary>
        ///     Sets the style
        /// </summary>
        internal void SetStyle()
        {
            ref ImGuiStyle style = ref ImGui.GetStyle();
            EditorTheme.Apply(ref style);
            _spaceWork.Style = style;
        }

        /// <summary>
        ///     Main per-frame draw. Updates ImGui _spaceWork.io from the platform and renders.
        ///     Avoids exception handling for common control flow.
        /// </summary>
        public void Draw()
        {
            _spaceWork.io = ImGui.GetIo();
            EnsureProjectLayoutLoaded();

            ImGui.NewFrame();

            if (_spaceWork.Mode != lastHostMode)
            {
                lastHostMode = _spaceWork.Mode;
                platform?.SetTitle(EngineBuildInfo.DecorateTitle(HostWindowTitle));
            }

            if (_spaceWork.IsHubMode)
            {
                _spaceWork.TopMenuMac.EnsureInstalled();
                _spaceWork.HubWindow.OnRender(scaleFactor);

                ImGui.Render();
                ImDrawData hubDrawData = ImGui.GetDrawData();
                RenderDrawData(hubDrawData);
                return;
            }
            
            RenderEditorDockHost(() =>
            {
                _spaceWork.OnRender(scaleFactor);
                RenderProject();

                if (_spaceWork.ToolWindows != null &&
                    _spaceWork.ToolWindows.ConsumeLayoutRequest(out EditorWorkspaceLayout requestedLayout))
                {
                    BuildWorkspaceLayout(requestedLayout);
                    IsInit = true;
                    MarkLayoutReady();
                }
                else if (_pendingLayoutBuild.HasValue)
                {
                    EditorWorkspaceLayout pendingLayout = _pendingLayoutBuild.Value;
                    _pendingLayoutBuild = null;
                    BuildWorkspaceLayout(pendingLayout);
                    IsInit = true;
                    MarkLayoutReady();
                }
                else if (!IsInit && (FrameCounter >= 2))
                {
                    BuildWorkspaceLayout(EditorWorkspaceLayout.Default);
                    ImGui.SetWindowFocus(SceneWindow.NameWindow);
                    IsInit = true;
                    MarkLayoutReady();
                }
            });

            ImGui.Render();
            ImDrawData drawData = ImGui.GetDrawData();
            RenderDrawData(drawData);
            UpdateLayoutPersistence();

            if (!IsInit)
            {
                FrameCounter++;
            }
        }

        /// <summary>
        ///     Renders the editor top rows, dockspace host and workspace content with viewport-aware
        ///     geometry. The host window bounds are set before Begin so its background cannot paint
        ///     over the in-window menu/control rows, including in macOS fullscreen.
        /// </summary>
        internal void RenderEditorDockHost(Action renderWorkspaceContent)
        {
            _spaceWork.TopMenuMac.EnsureInstalled();
            bool useNativeMacMenuLayout = _spaceWork.TopMenuMac != null && _spaceWork.TopMenuMac.UseNativeMacMenuLayout;

            // The full-width top chrome row(s) are always rendered before the dockspace host so
            // their controls cover the full window width and the host background starts below
            // them instead of painting over the toolbar.
            _spaceWork.DockSpaceMenu.Update();

            EditorChromeLayout chrome = EditorChromeLayout.Calculate(
                _spaceWork.Viewport,
                useNativeMacMenuLayout,
                _spaceWork.DockSpaceMenu.TopRowsHeight,
                GetSidebarStripWidth());
            if (_spaceWork.Viewport.NativePtr != IntPtr.Zero && _spaceWork.Viewport.Id != 0)
            {
                ImGui.SetNextWindowViewport(_spaceWork.Viewport.Id);
            }

            ImGui.SetNextWindowPos(chrome.DockWindowPos, ImGuiCond.Always);
            ImGui.SetNextWindowSize(chrome.DockWindowSize, ImGuiCond.Always);
            ImGui.Begin("DockSpace Demo", dockspaceflags);
            TopMenuAction.RenderModals();

            ShortcutManager.ProcessInput(_spaceWork);
            Vector2F dockSize = ImGui.GetContentRegionAvail();
            if (dockSize.X < 1f || dockSize.Y < 1f)
            {
                dockSize = chrome.DockContentSize;
            }

            _lastDockContentSize = dockSize;
            _spaceWork.ToolWindows?.SetDockAreaBounds(ImGui.GetCursorScreenPos(), dockSize);

            uint dockSpaceId = ImGui.GetId("MyDockSpace");
            ImGui.DockSpace(dockSpaceId, dockSize);

            renderWorkspaceContent?.Invoke();
            ImGui.End();
        }

        /// <summary>
        ///     Renders the project
        /// </summary>
        public void RenderProject()
        {
            DrawLeftSidebar();
            DrawRightSidebar();
        }

        /// <summary>
        ///     Draws the left tool window stripe with its draggable tool window buttons.
        /// </summary>
        internal void DrawLeftSidebar()
        {
            if (_spaceWork.ToolWindows == null)
            {
                return;
            }

            DrawSidebarFrame("Sidebar1", false);

            ImGui.PushFont(_spaceWork.FontLoaded16Solid);
            DrawSidebarSections(EditorToolWindowSidebar.Left, false);
            ImGui.PopFont();

            ImGui.End();
            ImGui.PopStyleVar();
            ImGui.PopStyleColor();
        }

        /// <summary>
        ///     Draws the right tool window stripe with its draggable tool window buttons and layout reset.
        /// </summary>
        internal void DrawRightSidebar()
        {
            if (_spaceWork.ToolWindows == null)
            {
                return;
            }

            DrawSidebarFrame("Sidebar2", true);

            ImGui.PushFont(_spaceWork.FontLoaded16Solid);
            DrawSidebarSections(EditorToolWindowSidebar.Right, true);
            ImGui.PopFont();

            ImGui.End();
            ImGui.PopStyleVar();
            ImGui.PopStyleColor();
        }

        /// <summary>
        /// Draws the sidebar sections using the specified side
        /// </summary>
        /// <param name="side">The side</param>
        /// <param name="includeResetButton">The include reset button</param>
        private void DrawSidebarSections(EditorToolWindowSidebar side, bool includeResetButton)
        {
            EditorToolWindowManager manager = _spaceWork.ToolWindows;
            float startY = ImGui.GetCursorPosY();
            float availableHeight = MathF.Max(0f, ImGui.GetContentRegionAvail().Y);
            float spacing = ImGui.GetStyle().ItemSpacing.Y;
            float buttonSize = EditorTheme.ToolButtonSize;
            int bottomCount = CountSidebarItems(side, EditorToolWindowSection.Bottom);

            DrawSidebarSectionItems(side, EditorToolWindowSection.Top);

            int bottomSlots = bottomCount + (includeResetButton ? 1 : 0);
            float bottomHeight = bottomSlots <= 0
                ? 0f
                : (bottomSlots * buttonSize) + (Math.Max(0, bottomSlots - 1) * spacing);
            float bottomStartY = startY + availableHeight - bottomHeight - 4f;
            float afterTopY = ImGui.GetCursorPosY();
            if (bottomStartY > afterTopY + 1f)
            {
                DrawSidebarSectionGap(side, bottomStartY - afterTopY);
            }

            ImGui.SetCursorPosY(MathF.Max(bottomStartY, afterTopY));
            DrawSidebarSectionItems(side, EditorToolWindowSection.Bottom);
            if (includeResetButton)
            {
                DrawSidebarResetButton();
            }
        }

        /// <summary>
        /// Counts the sidebar items using the specified side
        /// </summary>
        /// <param name="side">The side</param>
        /// <param name="section">The section</param>
        /// <returns>The count</returns>
        private int CountSidebarItems(EditorToolWindowSidebar side, EditorToolWindowSection section)
        {
            IReadOnlyList<EditorToolWindowId> items = _spaceWork.ToolWindows.GetSidebarItems(side, section);
            int count = 0;
            for (int i = 0; i < items.Count; i++)
            {
                if (_spaceWork.IsToolWindowAvailable(items[i]) &&
                    _spaceWork.ToolWindows.IsSidebarButtonVisible(items[i]))
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>
        /// Draws the sidebar section items using the specified side
        /// </summary>
        /// <param name="side">The side</param>
        /// <param name="section">The section</param>
        private void DrawSidebarSectionItems(EditorToolWindowSidebar side, EditorToolWindowSection section)
        {
            IReadOnlyList<EditorToolWindowId> items = _spaceWork.ToolWindows.GetSidebarItems(side, section);
            for (int i = 0; i < items.Count; i++)
            {
                EditorToolWindowId id = items[i];
                if (!_spaceWork.IsToolWindowAvailable(id) ||
                    !_spaceWork.ToolWindows.IsSidebarButtonVisible(id))
                {
                    continue;
                }

                DrawSidebarToolButton(id, side, GetSidebarIcon(id), Loc.T(GetSidebarTooltipKey(id)));
            }
        }

        /// <summary>
        /// Draws the sidebar reset button
        /// </summary>
        private void DrawSidebarResetButton()
        {
            PushSidebarButtonStyle(EditorTheme.TextSecondary);
            bool clicked = ImGui.Button($"{FontAwesome5.Sync}##toolResetLayout",
                new Vector2F(EditorTheme.ToolButtonSize, EditorTheme.ToolButtonSize));
            bool hovered = ImGui.IsItemHovered();
            ImGui.PopStyleColor(4);
            if (clicked)
            {
                _spaceWork.ToolWindows.RequestResetLayout();
            }

            if (hovered)
            {
                ImGui.BeginTooltip();
                ImGui.TextUnformatted(Loc.T("Reset tool window layout"));
                ImGui.EndTooltip();
            }
        }

        /// <summary>
        /// Draws the sidebar section gap using the specified side
        /// </summary>
        /// <param name="side">The side</param>
        /// <param name="height">The height</param>
        private void DrawSidebarSectionGap(EditorToolWindowSidebar side, float height)
        {
            if (height <= 0f)
            {
                return;
            }

            EditorToolWindowManager manager = _spaceWork.ToolWindows;
            Vector2F size = new Vector2F(MathF.Max(1f, ImGui.GetContentRegionAvail().X), height);
            ImGui.InvisibleButton($"##sidebarSectionGap{(int) side}", size);
            Vector2F min = ImGui.GetItemRectMin();
            Vector2F max = ImGui.GetItemRectMax();
            if (ToolWindowDragDrop.TryAcceptTarget(out EditorToolWindowId draggedId, out bool delivery))
            {
                Vector2F mouse = ImGui.GetMousePos();
                bool top = mouse.Y <= (min.Y + max.Y) * 0.5f;
                EditorToolWindowSection section = top ? EditorToolWindowSection.Top : EditorToolWindowSection.Bottom;
                ImGui.GetWindowDrawList().AddRectFilled(min, max,
                    ImGui.GetColorU32(EditorTheme.WithAlpha(EditorTheme.Accent, 0.10f)), 3f);
                float lineY = top ? min.Y + 1.5f : max.Y - 1.5f;
                DrawSidebarDropIndicator(new Vector2F(min.X + 4f, lineY), new Vector2F(max.X - 4f, lineY));
                if (delivery)
                {
                    manager.MoveToolWindowToSection(draggedId, side, section,
                        section == EditorToolWindowSection.Bottom);
                }
            }
        }

        /// <summary>
        /// Gets the sidebar icon using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The string</returns>
        internal static string GetSidebarIcon(EditorToolWindowId id)
        {
            return id switch
            {
                EditorToolWindowId.Hierarchy => FontAwesome5.ProjectDiagram,
                EditorToolWindowId.Project => FontAwesome5.Stream,
                EditorToolWindowId.Inspector => FontAwesome5.InfoCircle,
                EditorToolWindowId.NodeGraph => FontAwesome5.ProjectDiagram,
                EditorToolWindowId.ScriptEditor => FontAwesome5.FileCode,
                EditorToolWindowId.Extensions => FontAwesome5.PuzzlePiece,
                EditorToolWindowId.Agents => FontAwesome5.Robot,
                EditorToolWindowId.Assets => FontAwesome5.FolderOpen,
                EditorToolWindowId.Preview => FontAwesome5.FileImage,
                EditorToolWindowId.VideoPlayer => FontAwesome5.Film,
                EditorToolWindowId.Console => FontAwesome5.Terminal,
                EditorToolWindowId.Changes => FontAwesome5.FileAlt,
                EditorToolWindowId.History => FontAwesome5.History,
                EditorToolWindowId.Export => FontAwesome5.FileExport,
                EditorToolWindowId.Notifications => FontAwesome5.Bell,
                EditorToolWindowId.Settings => FontAwesome5.Wrench,
                EditorToolWindowId.AudioPlayer => FontAwesome5.Music,
                EditorToolWindowId.Game => FontAwesome5.Gamepad,
                EditorToolWindowId.Metrics => FontAwesome5.ChartLine,
                EditorToolWindowId.Scene => FontAwesome5.Hashtag,
                _ => FontAwesome5.InfoCircle
            };
        }

        /// <summary>
        /// Gets the sidebar tooltip key using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The string</returns>
        internal static string GetSidebarTooltipKey(EditorToolWindowId id)
        {
            return id switch
            {
                EditorToolWindowId.Hierarchy => "Explorer / Hierarchy (Shift+click to hide)",
                EditorToolWindowId.Project => "Project & Scenes (Shift+click to hide)",
                EditorToolWindowId.Inspector => "Inspector (Shift+click to hide)",
                EditorToolWindowId.NodeGraph => "Node Graph / Visual Scripting (Shift+click to hide)",
                EditorToolWindowId.ScriptEditor => "Script Editor (Shift+click to hide)",
                EditorToolWindowId.Extensions => "Extensions / Plugins (Shift+click to hide)",
                EditorToolWindowId.Agents => "Agents (Shift+click to hide)",
                EditorToolWindowId.Assets => "Assets / Files (Shift+click to hide)",
                EditorToolWindowId.Preview => "Preview (Shift+click to hide)",
                EditorToolWindowId.VideoPlayer => "Video Player (Shift+click to hide)",
                EditorToolWindowId.Console => "Run / Output console (Shift+click to hide)",
                EditorToolWindowId.Changes => "Git Changes (Shift+click to hide)",
                EditorToolWindowId.History => "Git History & Branches (Shift+click to hide)",
                EditorToolWindowId.Export => "Export / Build (Shift+click to hide)",
                EditorToolWindowId.Notifications => "Notifications (Shift+click to hide)",
                EditorToolWindowId.Settings => "Settings (Shift+click to hide)",
                EditorToolWindowId.AudioPlayer => "Audio Player & Mixer (Shift+click to hide)",
                EditorToolWindowId.Game => "Game View (Shift+click to hide)",
                EditorToolWindowId.Metrics => "Runtime Metrics",
                EditorToolWindowId.Scene => "Scene View (Shift+click to hide)",
                _ => "Inspector (Shift+click to hide)"
            };
        }

        /// <summary>
        /// Draws the sidebar frame using the specified name
        /// </summary>
        /// <param name="name">The name</param>
        /// <param name="right">The right</param>
        private void DrawSidebarFrame(string name, bool right)
        {
            ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 0);
            ImGui.PushStyleColor(ImGuiCol.WindowBg, EditorTheme.Background);

            bool useNativeMacMenuLayout = _spaceWork.TopMenuMac != null && _spaceWork.TopMenuMac.UseNativeMacMenuLayout;
            float sidebarStripWidth = GetSidebarStripWidth();
            EditorChromeLayout chrome = EditorChromeLayout.Calculate(
                _spaceWork.Viewport,
                useNativeMacMenuLayout,
                _spaceWork.DockSpaceMenu.TopRowsHeight,
                sidebarStripWidth);
            Vector2F sidebarPos = right ? chrome.RightSidebarPos : chrome.LeftSidebarPos;
            if (_spaceWork.Viewport.NativePtr != IntPtr.Zero && _spaceWork.Viewport.Id != 0)
            {
                ImGui.SetNextWindowViewport(_spaceWork.Viewport.Id);
            }

            ImGui.SetNextWindowPos(sidebarPos, ImGuiCond.Always);
            ImGui.SetNextWindowSize(chrome.SidebarSize, ImGuiCond.Always);
            ImGui.Begin(name, ImGuiWindowFlags.NoTitleBar |
                               ImGuiWindowFlags.NoResize |
                               ImGuiWindowFlags.NoMove |
                               ImGuiWindowFlags.NoScrollbar |
                               ImGuiWindowFlags.NoScrollWithMouse);

            if (right && _spaceWork.ToolWindows.ShowToolWindowNames)
            {
                float padding = ImGui.GetStyle().WindowPadding.X;
                ImGui.SetCursorPosX(MathF.Max(0f, sidebarStripWidth - EditorTheme.ToolButtonSize - padding));
            }

            ImGui.SetCursorPosY(EditorChromeLayout.DockWindowPadding);
        }

        /// <summary>Gets the active sidebar width, expanded when tool window names are shown.</summary>
        private float GetSidebarStripWidth()
        {
            return _spaceWork.ToolWindows != null && _spaceWork.ToolWindows.ShowToolWindowNames
                ? 184f
                : EditorTheme.ToolStripWidth;
        }

        /// <summary>
        /// Draws the sidebar tool button using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <param name="side">The side</param>
        /// <param name="icon">The icon</param>
        /// <param name="tooltip">The tooltip</param>
        internal void DrawSidebarToolButton(EditorToolWindowId id, EditorToolWindowSidebar side, string icon, string tooltip)
        {
            EditorToolWindowManager manager = _spaceWork.ToolWindows;
            bool focused = manager.IsFocused(id);
            bool sidebarButtonVisible = manager.IsSidebarButtonVisible(id);
            bool notificationsButton = id == EditorToolWindowId.Notifications;
            if (focused)
            {
                ImGui.PushStyleColor(ImGuiCol.Button, EditorTheme.Accent);
                ImGui.PushStyleColor(ImGuiCol.ButtonHovered, EditorTheme.AccentHover);
                ImGui.PushStyleColor(ImGuiCol.ButtonActive, EditorTheme.AccentPressed);
                ImGui.PushStyleColor(ImGuiCol.Text, EditorTheme.TextPrimary);
                ImGui.PushStyleColor(ImGuiCol.Border, EditorTheme.SelectionBorder);
                ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, 6f);
            }
            else
            {
                PushSidebarButtonStyle(EditorTheme.TextSecondary);
            }

            bool clicked = ImGui.Button($"{icon}##sidebar{id}", new Vector2F(EditorTheme.ToolButtonSize, EditorTheme.ToolButtonSize));
            bool hovered = ImGui.IsItemHovered();
            Vector2F min = ImGui.GetItemRectMin();
            Vector2F max = ImGui.GetItemRectMax();
            if (focused)
            {
                ImGui.PopStyleVar();
                ImGui.PopStyleColor(5);
            }
            else
            {
                ImGui.PopStyleColor(4);
            }

            if (notificationsButton && _spaceWork?.Notifications?.UnreadCount > 0)
            {
                ImDrawListPtr drawList = ImGui.GetWindowDrawList();
                Vector2F dot = new Vector2F(max.X - 7f, min.Y + 7f);
                drawList.AddCircleFilled(dot, 4.5f, ImGui.GetColorU32(EditorTheme.Background));
                drawList.AddCircleFilled(dot, 3.3f, ImGui.GetColorU32(EditorTheme.Error));
            }

            ToolWindowDragDrop.BeginSource(id, tooltip);
            if (ToolWindowDragDrop.TryAcceptTarget(out EditorToolWindowId draggedId, out bool delivery))
            {
                Vector2F mouse = ImGui.GetMousePos();
                bool after = mouse.Y > (min.Y + max.Y) * 0.5f;
                DrawSidebarDropIndicator(min, max, after);
                if (delivery)
                {
                    manager.MoveToolWindowRelative(draggedId, side, id, after);
                }
            }

            if (clicked)
            {
                if (ImGui.GetIo().KeyShift)
                {
                    manager.HideFromSidebar(id);
                }
                else if (focused)
                {
                    // Clicking the focused tool window's button closes it and releases its
                    // docked space while keeping the button available.
                    manager.Hide(id);
                }
                else
                {
                    // Open or activate a visible but unfocused tool window.
                    manager.ShowAndFocus(id);
                }
            }

            if (manager.ShowToolWindowNames)
            {
                DrawSidebarToolWindowName(side, tooltip, min, max);
            }

            string contextPopupId = "##sidebarContext" + id;
            if (hovered && ImGui.IsMouseReleased(ImGuiMouseButton.Right))
            {
                ImGui.OpenPopup(contextPopupId);
            }

            if (ImGui.BeginPopup(contextPopupId))
            {
                SidebarContextMenuId = contextPopupId;
                if (ImGui.MenuItem(Loc.T("Hide") + "##sidebarHide", string.Empty, false, sidebarButtonVisible))
                {
                    HideSidebarToolWindow(id);
                }

                ImGui.Separator();
                if (ImGui.BeginMenu(Loc.T("Move to") + "##sidebarMoveTo"))
                {
                    EditorToolWindowSidebar currentSide = manager.GetSidebar(id);
                    EditorToolWindowSection currentSection = manager.GetSidebarSection(id);
                    if (ImGui.MenuItem(Loc.T("Left") + "##sidebarMoveLeft", string.Empty,
                            currentSide == EditorToolWindowSidebar.Left,
                            currentSide != EditorToolWindowSidebar.Left))
                    {
                        MoveSidebarToolWindow(id, EditorToolWindowSidebar.Left, currentSection);
                    }

                    if (ImGui.MenuItem(Loc.T("Right") + "##sidebarMoveRight", string.Empty,
                            currentSide == EditorToolWindowSidebar.Right,
                            currentSide != EditorToolWindowSidebar.Right))
                    {
                        MoveSidebarToolWindow(id, EditorToolWindowSidebar.Right, currentSection);
                    }

                    ImGui.Separator();
                    if (ImGui.MenuItem(Loc.T("Top") + "##sidebarMoveTop", string.Empty,
                            currentSection == EditorToolWindowSection.Top,
                            currentSection != EditorToolWindowSection.Top))
                    {
                        MoveSidebarToolWindow(id, currentSide, EditorToolWindowSection.Top);
                    }

                    if (ImGui.MenuItem(Loc.T("Bottom") + "##sidebarMoveBottom", string.Empty,
                            currentSection == EditorToolWindowSection.Bottom,
                            currentSection != EditorToolWindowSection.Bottom))
                    {
                        MoveSidebarToolWindow(id, currentSide, EditorToolWindowSection.Bottom);
                    }

                    ImGui.EndMenu();
                }

                ImGui.Separator();
                if (ImGui.MenuItem(Loc.T("Show Tool Window Names") + "##sidebarShowNames", string.Empty,
                        manager.ShowToolWindowNames))
                {
                    ToggleSidebarToolWindowNames();
                }

                ImGui.EndPopup();
            }
            else if (string.Equals(SidebarContextMenuId, contextPopupId, StringComparison.Ordinal))
            {
                SidebarContextMenuId = string.Empty;
            }

            if (hovered)
            {
                ImGui.BeginTooltip();
                ImGui.TextUnformatted(tooltip);
                ImGui.EndTooltip();
            }
        }

        /// <summary>Gets the popup identifier currently rendered for a sidebar context menu.</summary>
        internal string SidebarContextMenuId { get; private set; } = string.Empty;

        /// <summary>Hides a tool window and removes its sidebar button.</summary>
        internal void HideSidebarToolWindow(EditorToolWindowId id)
        {
            _spaceWork?.ToolWindows?.HideFromSidebar(id);
        }

        /// <summary>Moves a tool window to the requested sidebar and section.</summary>
        internal void MoveSidebarToolWindow(EditorToolWindowId id, EditorToolWindowSidebar side,
            EditorToolWindowSection section)
        {
            EditorToolWindowManager manager = _spaceWork?.ToolWindows;
            if (manager == null)
            {
                return;
            }

            manager.MoveToolWindowToSection(id, side, section);
        }

        /// <summary>Toggles displaying tool window names next to sidebar buttons.</summary>
        internal void ToggleSidebarToolWindowNames()
        {
            if (_spaceWork?.ToolWindows != null)
            {
                _spaceWork.ToolWindows.ShowToolWindowNames = !_spaceWork.ToolWindows.ShowToolWindowNames;
            }
        }

        /// <summary>Returns the visible tool window name from a sidebar tooltip title.</summary>
        internal static string GetSidebarDisplayName(string tooltip)
        {
            string text = (tooltip ?? string.Empty).Trim();
            int suffix = text.IndexOf(" (", StringComparison.Ordinal);
            return suffix > 0 ? text.Substring(0, suffix) : text;
        }

        /// <summary>Draws a compact tool window name pill beside a sidebar button.</summary>
        private static void DrawSidebarToolWindowName(EditorToolWindowSidebar side, string tooltip, Vector2F buttonMin,
            Vector2F buttonMax)
        {
            string label = GetSidebarDisplayName(tooltip);
            if (label.Length == 0)
            {
                return;
            }

            Vector2F windowPos = ImGui.GetWindowPos();
            float windowWidth = ImGui.GetWindowSize().X;
            float available = side == EditorToolWindowSidebar.Left
                ? windowPos.X + windowWidth - (buttonMax.X + 4f) - 8f
                : buttonMin.X - (windowPos.X + 8f) - 10f;
            if (available < 28f)
            {
                return;
            }

            string displayed = EditorUi.Ellipsize(label, available - 14f);
            Vector2F textSize = EditorUi.MeasureText(displayed);
            float height = MathF.Max(22f, textSize.Y + 8f);
            float width = MathF.Min(available, textSize.X + 14f);
            float x = side == EditorToolWindowSidebar.Left ? buttonMax.X + 4f : buttonMin.X - 10f - width;
            float y = buttonMin.Y + ((buttonMax.Y - buttonMin.Y - height) * 0.5f);
            Vector2F min = new Vector2F(x, y);
            Vector2F max = new Vector2F(x + width, y + height);
            ImDrawListPtr drawList = ImGui.GetWindowDrawList();
            drawList.AddRectFilled(min, max, ImGui.GetColorU32(EditorTheme.PanelAlt), 5f);
            drawList.AddRect(min, max, ImGui.GetColorU32(EditorTheme.BorderStrong), 5f);
            drawList.AddText(new Vector2F(min.X + 7f, min.Y + ((height - textSize.Y) * 0.5f)),
                ImGui.GetColorU32(EditorTheme.TextPrimary), displayed);
        }

        /// <summary>
        /// Draws the sidebar drop zone using the specified side
        /// </summary>
        /// <param name="side">The side</param>
        internal void DrawSidebarDropZone(EditorToolWindowSidebar side)
        {
            EditorToolWindowManager manager = _spaceWork.ToolWindows;
            float availableHeight = ImGui.GetContentRegionAvail().Y;
            float height = Math.Max(24f, availableHeight);
            ImGui.InvisibleButton($"##sidebarDropZone{(int) side}", new Vector2F(32f, height));

            if (ToolWindowDragDrop.TryAcceptTarget(out EditorToolWindowId draggedId, out bool delivery))
            {
                Vector2F min = ImGui.GetItemRectMin();
                Vector2F max = ImGui.GetItemRectMax();
                ImGui.GetWindowDrawList().AddRectFilled(min, max,
                    ImGui.GetColorU32(EditorTheme.WithAlpha(EditorTheme.Accent, 0.18f)), 3f);
                if (delivery)
                {
                    manager.MoveToolWindowToSection(draggedId, side, EditorToolWindowSection.Bottom);
                }
            }
        }

        /// <summary>
        /// Draws the sidebar drop indicator using the specified min
        /// </summary>
        /// <param name="min">The min</param>
        /// <param name="max">The max</param>
        /// <param name="after">The after</param>
        private static void DrawSidebarDropIndicator(Vector2F min, Vector2F max, bool after)
        {
            float y = after ? max.Y + 2f : min.Y - 2f;
            DrawSidebarDropIndicator(new Vector2F(min.X - 2f, y), new Vector2F(max.X + 2f, y));
        }

        /// <summary>
        /// Draws the sidebar drop indicator using the specified start
        /// </summary>
        /// <param name="start">The start</param>
        /// <param name="end">The end</param>
        private static void DrawSidebarDropIndicator(Vector2F start, Vector2F end)
        {
            ImGui.GetWindowDrawList().AddLine(
                start,
                end,
                ImGui.GetColorU32(EditorTheme.AccentHover),
                2.5f);
        }

        /// <summary>
        /// Pushes the sidebar button style using the specified text color
        /// </summary>
        /// <param name="textColor">The text color</param>
        private static void PushSidebarButtonStyle(Vector4F textColor)
        {
            ImGui.PushStyleColor(ImGuiCol.Button, EditorTheme.WithAlpha(EditorTheme.Background, 0f));
            ImGui.PushStyleColor(ImGuiCol.ButtonHovered, EditorTheme.SurfaceHover);
            ImGui.PushStyleColor(ImGuiCol.ButtonActive, EditorTheme.Selection);
            ImGui.PushStyleColor(ImGuiCol.Text, textColor);
        }

        /// <summary>
        /// Draws the sidebar separator
        /// </summary>
        private static void DrawSidebarSeparator()
        {
            ImGui.Dummy(new Vector2F(1f, 2f));
            ImGui.Separator();
            ImGui.Dummy(new Vector2F(1f, 2f));
        }

        /// <summary>
        /// Gets or sets the value of the is init
        /// </summary>
        public bool IsInit { get; set; } = false;

        /// <summary>
        /// Gets or sets the value of the frame counter
        /// </summary>
        public int FrameCounter { get; set; } = 0;


        /// <summary>
        ///     Renders the draw data using the specified draw data
        /// </summary>
        /// <param name="drawData">The draw data</param>
        internal void RenderDrawData(ImDrawData drawData)
        {
            if (drawData.CmdListsCount == 0)
            {
                return;
            }

            ImGuiIoPtr io = ImGui.GetIo();
            float framebufferScaleX = io.DisplayFramebufferScale.X;
            float framebufferScaleY = io.DisplayFramebufferScale.Y;
            int fbWidth = (int) (drawData.DisplaySize.X * framebufferScaleX);
            int fbHeight = (int) (drawData.DisplaySize.Y * framebufferScaleY);
            if (fbWidth <= 0 || fbHeight <= 0)
            {
                return;
            }

            if (graphics == null)
            {
                return;
            }

            graphics.SetCapability(GraphicsCapability.Blend, true);
            graphics.SetBlendEquation(GraphicsBlendEquation.Add);
            graphics.SetBlendFunction(GraphicsBlendFactor.SourceAlpha, GraphicsBlendFactor.OneMinusSourceAlpha);
            graphics.SetCapability(GraphicsCapability.CullFace, false);
            graphics.SetCapability(GraphicsCapability.DepthTest, false);
            graphics.SetCapability(GraphicsCapability.ScissorTest, true);
            graphics.SetViewport(0, 0, fbWidth, fbHeight);
            float l = 0.0f;
            float r = drawData.DisplaySize.X;
            float t = 0.0f;
            float b = drawData.DisplaySize.Y;

            Matrix4X4 ortho = new Matrix4X4(
                2.0f / (r - l), 0, 0, 0,
                0, 2.0f / (t - b), 0, 0,
                0, 0, -1.0f, 0,
                (r + l) / (l - r), (t + b) / (b - t), 0, 1.0f);

            graphics.UseProgram(_shaderProgram);
            int projLocation = graphics.GetUniformLocation(_shaderProgram, "ProjMtx");
            float[] projection =
            {
                ortho.M11, ortho.M12, ortho.M13, ortho.M14,
                ortho.M21, ortho.M22, ortho.M23, ortho.M24,
                ortho.M31, ortho.M32, ortho.M33, ortho.M34,
                ortho.M41, ortho.M42, ortho.M43, ortho.M44
            };
            graphics.SetUniformMatrix4(projLocation, projection);
            int texLocation = graphics.GetUniformLocation(_shaderProgram, "Texture");
            graphics.SetUniform1(_shaderProgram, texLocation, 0);

            graphics.BindVertexArray(_vao);

            for (int n = 0; n < drawData.CmdListsCount; n++)
            {
                ImDrawListPtr cmdList = drawData.CmdListsRange[n];

                int vtxBufferSize = cmdList.VtxBuffer.Size * Marshal.SizeOf<ImDrawVert>();
                int idxBufferSize = cmdList.IdxBuffer.Size * sizeof(ushort);

                graphics.BindBuffer(GraphicsBufferTarget.ArrayBuffer, _vbo);
                graphics.UploadBuffer(GraphicsBufferTarget.ArrayBuffer, cmdList.VtxBuffer.Data, vtxBufferSize, GraphicsBufferUsage.StreamDraw);

                graphics.BindBuffer(GraphicsBufferTarget.ElementArrayBuffer, _ebo);
                graphics.UploadBuffer(GraphicsBufferTarget.ElementArrayBuffer, cmdList.IdxBuffer.Data, idxBufferSize, GraphicsBufferUsage.StreamDraw);

                long idxOffset = 0;
                for (int cmdi = 0; cmdi < cmdList.CmdBuffer.Size; cmdi++)
                {
                    ImDrawCmd pcmd = cmdList.CmdBuffer[cmdi];
                    if (pcmd.UserCallback == IntPtr.Zero)
                    {
                        IntPtr texIdPtr = pcmd.GetTexId();
                        uint texId = texIdPtr == IntPtr.Zero ? _fontTexture : (uint) texIdPtr.ToInt64();

                        graphics.ActiveTexture(0);
                        graphics.BindTexture(texId);

                        float clipMinX = (pcmd.ClipRect.X - drawData.DisplayPos.X) * framebufferScaleX;
                        float clipMinY = (pcmd.ClipRect.Y - drawData.DisplayPos.Y) * framebufferScaleY;
                        float clipMaxX = (pcmd.ClipRect.Z - drawData.DisplayPos.X) * framebufferScaleX;
                        float clipMaxY = (pcmd.ClipRect.W - drawData.DisplayPos.Y) * framebufferScaleY;
                        int x = (int) clipMinX;
                        int y = (int) (fbHeight - clipMaxY);
                        int width = (int) (clipMaxX - clipMinX);
                        int height = (int) (clipMaxY - clipMinY);
                        x = Math.Clamp(x, 0, fbWidth);
                        y = Math.Clamp(y, 0, fbHeight);
                        width = Math.Clamp(width, 0, fbWidth - x);
                        height = Math.Clamp(height, 0, fbHeight - y);
                        if (width == 0 || height == 0)
                        {
                            idxOffset += pcmd.ElemCount;
                            continue;
                        }

                        graphics.SetScissor(x, y, width, height);
                        graphics.DrawElements(GraphicsPrimitiveType.Triangles, (int) pcmd.ElemCount,
                            GraphicsIndexType.UnsignedShort, (int) (idxOffset * sizeof(ushort)));
                    }

                    idxOffset += pcmd.ElemCount;
                }
            }

            graphics.SetCapability(GraphicsCapability.ScissorTest, false);
            graphics.SetCapability(GraphicsCapability.DepthTest, true);
            graphics.SetCapability(GraphicsCapability.Blend, false);
            graphics.BindVertexArray(0);
            graphics.UseProgram(0);
        }

        /// <summary>
        ///     Loads the texture using the specified pixel data
        /// </summary>
        /// <param name="pixelData">The pixel data</param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="format">The format</param>
        /// <param name="internalFormat">The internal format</param>
        /// <returns>The texture id</returns>
        private uint LoadTexture(IntPtr pixelData, int width, int height)
        {
            uint textureId = graphics.GenTexture();
            graphics.ActiveTexture(0);
            graphics.BindTexture(textureId);
            graphics.UploadTexture2D(width, height, pixelData, GraphicsTextureFilter.Linear, GraphicsTextureWrap.ClampToEdge);
            graphics.BindTexture(0);
            return textureId;
        }
        
        
        /// <summary>
        ///     Loads the active project's saved layout (or schedules the default layout) when the
        ///     project root changes.
        /// </summary>
        internal void EnsureProjectLayoutLoaded()
        {
            if (_spaceWork.Mode != HostMode.Editor)
            {
                return;
            }

            string root = _spaceWork.Project.Path ?? string.Empty;
            if (string.Equals(root, _layoutProjectRoot, StringComparison.Ordinal))
            {
                return;
            }

            if (_layoutReady && _layoutProjectRoot != "\0" && _layoutProjectRoot.Length > 0 &&
                ImGui.GetCurrentContext() != IntPtr.Zero)
            {
                SaveCurrentProjectLayout(_layoutProjectRoot);
            }

            _layoutProjectRoot = root;
            _layoutReady = false;
            _lastSavedLayoutJson = string.Empty;
            _layoutSavePollCounter = 0;
            _pendingLayoutBuild = null;

            EditorToolWindowManager tools = _spaceWork.ToolWindows;
            if (tools == null)
            {
                return;
            }

            if (ProjectLayoutStore.TryLoad(root, out ProjectLayoutSettings saved, out _))
            {
                tools.ApplyLayoutState(saved.ToolWindows);
                if (EditorWorkspaceLayouts.TryParse(saved.ActiveLayout, out EditorWorkspaceLayout activeLayout))
                {
                    tools.ActiveLayout = activeLayout;
                }

                if (!string.IsNullOrEmpty(saved.ImGuiSettings) && ImGui.GetCurrentContext() != IntPtr.Zero)
                {
                    ImGui.LoadIniSettingsFromMemory(saved.ImGuiSettings);
                    IsInit = true;
                    FrameCounter = 0;
                    _layoutReady = true;
                    _lastSavedLayoutJson = ProjectLayoutCodec.Serialize(saved);
                    return;
                }

                EditorWorkspaceLayouts.TryParse(saved.ActiveLayout, out EditorWorkspaceLayout pendingLayout);
                _pendingLayoutBuild = pendingLayout;
                IsInit = false;
                FrameCounter = 0;
                return;
            }

            tools.ResetToStartupDefaults();
            IsInit = false;
            FrameCounter = 0;
        }

        /// <summary>Marks the live dock layout as ready and schedules its next persistence pass.</summary>
        internal void MarkLayoutReady()
        {
            _layoutReady = true;
            _lastSavedLayoutJson = string.Empty;
            _layoutSavePollCounter = 29;
        }

        /// <summary>Periodically persists user dock/window changes into the active project.</summary>
        private void UpdateLayoutPersistence()
        {
            if (!_layoutReady || _spaceWork.IsHubMode || _layoutProjectRoot == "\0" ||
                _layoutProjectRoot.Length == 0 || ImGui.GetCurrentContext() == IntPtr.Zero)
            {
                return;
            }

            _layoutSavePollCounter++;
            if (_layoutSavePollCounter < 30)
            {
                return;
            }

            _layoutSavePollCounter = 0;
            SaveCurrentProjectLayout(_layoutProjectRoot);
        }

        /// <summary>Captures and saves the live layout when it differs from the last persisted JSON.</summary>
        internal void SaveCurrentProjectLayout(string projectRoot)
        {
            if (!_layoutReady || string.IsNullOrEmpty(projectRoot) || ImGui.GetCurrentContext() == IntPtr.Zero)
            {
                return;
            }

            EditorToolWindowManager tools = _spaceWork.ToolWindows;
            ProjectLayoutSettings settings = new ProjectLayoutSettings
            {
                ActiveLayout = (tools != null ? tools.ActiveLayout : EditorWorkspaceLayout.Default).ToString(),
                ImGuiSettings = ImGui.SaveIniSettingsToMemory(),
                ToolWindows = tools != null ? tools.CaptureLayoutState() : new EditorToolWindowLayoutState()
            };
            string json = ProjectLayoutCodec.Serialize(settings);
            if (string.Equals(json, _lastSavedLayoutJson, StringComparison.Ordinal))
            {
                return;
            }

            if (ProjectLayoutStore.Save(projectRoot, settings, out _))
            {
                _lastSavedLayoutJson = json;
            }
        }

        /// <summary>Saves the active project layout before the ImGui context is destroyed.</summary>
        private void SaveCurrentProjectLayoutOnExit()
        {
            if (!_layoutReady || _layoutProjectRoot == "\0" || string.IsNullOrEmpty(_layoutProjectRoot) ||
                ImGui.GetCurrentContext() == IntPtr.Zero)
            {
                return;
            }

            SaveCurrentProjectLayout(_layoutProjectRoot);
        }

        /// <summary>
        /// Docks the group using the specified dock id
        /// </summary>
        /// <param name="dockId">The dock id</param>
        /// <param name="items">The items</param>
        private void DockGroup(uint dockId, params (string Window, EditorToolWindowId Id)[] items)
        {
            for (int i = 0; i < items.Length; i++)
            {
                ImGui.DockBuilderDockWindow(items[i].Window, dockId);
                _spaceWork.ToolWindows?.RegisterDock(items[i].Id, dockId);
            }
        }

        /// <summary>
        ///     Rebuilds the ImGui dockspace using the requested named workspace layout.
        /// </summary>
        internal void BuildWorkspaceLayout(EditorWorkspaceLayout layout)
        {
            uint dockspaceId = ImGui.GetId("MyDockSpace");
            Vector2F fullSize = _lastDockContentSize;
            if (fullSize.X < 1f || fullSize.Y < 1f)
            {
                bool useNativeMacMenuLayout = _spaceWork.TopMenuMac != null && _spaceWork.TopMenuMac.UseNativeMacMenuLayout;
                fullSize = EditorChromeLayout.Calculate(
                    _spaceWork.Viewport,
                    useNativeMacMenuLayout,
                    _spaceWork.DockSpaceMenu.TopRowsHeight,
                    GetSidebarStripWidth()).DockContentSize;
            }

            ImGui.DockBuilderRemoveNode(dockspaceId);
            ImGui.DockBuilderAddNode(dockspaceId, ImGuiDockNodeFlags.NoWindowMenuButton);
            ImGui.DockBuilderSetNodeSize(dockspaceId, fullSize);
            if (_spaceWork.ToolWindows != null)
            {
                _spaceWork.ToolWindows.ActiveLayout = layout;
            }

            switch (layout)
            {
                case EditorWorkspaceLayout.TwoByThree:
                {
                    uint top = ImGui.DockBuilderSplitNode(dockspaceId, ImGuiDir.Up, 0.50f, null, out uint bottom);
                    uint topLeft = ImGui.DockBuilderSplitNode(top, ImGuiDir.Left, 1f / 3f, null, out uint topRemaining);
                    uint topCenter = ImGui.DockBuilderSplitNode(topRemaining, ImGuiDir.Left, 0.50f, null, out uint topRight);
                    uint bottomLeft = ImGui.DockBuilderSplitNode(bottom, ImGuiDir.Left, 1f / 3f, null, out uint bottomRemaining);
                    uint bottomCenter = ImGui.DockBuilderSplitNode(bottomRemaining, ImGuiDir.Left, 0.50f, null, out uint bottomRight);
                    DockGroup(topLeft,
                        (ProjectWindow.NameWindow, EditorToolWindowId.Project),
                        (SolutionWindow.NameWindow, EditorToolWindowId.Hierarchy));
                    DockGroup(topCenter,
                        (SceneWindow.NameWindow, EditorToolWindowId.Scene),
                        (GameWindow.NameWindow, EditorToolWindowId.Game),
                        (PreviewWindow.WindowName, EditorToolWindowId.Preview),
                        (VideoPlayerWindow.WindowName, EditorToolWindowId.VideoPlayer));
                    DockGroup(topRight,
                        (InspectorWindow.NameWindow, EditorToolWindowId.Inspector),
                        (SettingsWindow.WindowName, EditorToolWindowId.Settings),
                        (ExtensionsWindow.WindowName, EditorToolWindowId.Extensions),
                        (AgentsWindow.WindowName, EditorToolWindowId.Agents),
                        (NotificationsWindow.WindowName, EditorToolWindowId.Notifications));
                    DockGroup(bottomLeft,
                        (AssetsWindow.WindowName, EditorToolWindowId.Assets),
                        (ConsoleWindow.NameWindow, EditorToolWindowId.Console));
                    DockGroup(bottomCenter,
                        (NodeGraphWindow.WindowName, EditorToolWindowId.NodeGraph),
                        (ScriptEditorWindow.WindowName, EditorToolWindowId.ScriptEditor));
                    DockGroup(bottomRight,
                        (AudioPlayerWindow.WindowName, EditorToolWindowId.AudioPlayer),
                        (MetricsWindow.NameWindow, EditorToolWindowId.Metrics),
                        (ChangesWindow.WindowName, EditorToolWindowId.Changes),
                        (HistoryWindow.WindowName, EditorToolWindowId.History),
                        (ExportWindow.WindowName, EditorToolWindowId.Export));
                    break;
                }
                case EditorWorkspaceLayout.FourSplit:
                {
                    uint top = ImGui.DockBuilderSplitNode(dockspaceId, ImGuiDir.Up, 0.50f, null, out uint bottom);
                    uint topLeft = ImGui.DockBuilderSplitNode(top, ImGuiDir.Left, 0.50f, null, out uint topRight);
                    uint bottomLeft = ImGui.DockBuilderSplitNode(bottom, ImGuiDir.Left, 0.50f, null, out uint bottomRight);
                    DockGroup(topLeft,
                        (ProjectWindow.NameWindow, EditorToolWindowId.Project),
                        (SolutionWindow.NameWindow, EditorToolWindowId.Hierarchy),
                        (AssetsWindow.WindowName, EditorToolWindowId.Assets));
                    DockGroup(topRight,
                        (SceneWindow.NameWindow, EditorToolWindowId.Scene),
                        (GameWindow.NameWindow, EditorToolWindowId.Game),
                        (PreviewWindow.WindowName, EditorToolWindowId.Preview),
                        (VideoPlayerWindow.WindowName, EditorToolWindowId.VideoPlayer),
                        (NodeGraphWindow.WindowName, EditorToolWindowId.NodeGraph),
                        (ScriptEditorWindow.WindowName, EditorToolWindowId.ScriptEditor));
                    DockGroup(bottomLeft,
                        (ConsoleWindow.NameWindow, EditorToolWindowId.Console),
                        (ChangesWindow.WindowName, EditorToolWindowId.Changes),
                        (HistoryWindow.WindowName, EditorToolWindowId.History),
                        (ExportWindow.WindowName, EditorToolWindowId.Export));
                    DockGroup(bottomRight,
                        (InspectorWindow.NameWindow, EditorToolWindowId.Inspector),
                        (SettingsWindow.WindowName, EditorToolWindowId.Settings),
                        (ExtensionsWindow.WindowName, EditorToolWindowId.Extensions),
                        (AgentsWindow.WindowName, EditorToolWindowId.Agents),
                        (NotificationsWindow.WindowName, EditorToolWindowId.Notifications),
                        (AudioPlayerWindow.WindowName, EditorToolWindowId.AudioPlayer),
                        (MetricsWindow.NameWindow, EditorToolWindowId.Metrics));
                    break;
                }
                case EditorWorkspaceLayout.Tall:
                {
                    uint left = ImGui.DockBuilderSplitNode(dockspaceId, ImGuiDir.Left, 0.30f, null, out uint right);
                    uint leftTop = ImGui.DockBuilderSplitNode(left, ImGuiDir.Up, 0.65f, null, out uint leftBottom);
                    uint rightTop = ImGui.DockBuilderSplitNode(right, ImGuiDir.Up, 0.58f, null, out uint rightBottom);
                    DockGroup(leftTop,
                        (ProjectWindow.NameWindow, EditorToolWindowId.Project),
                        (SolutionWindow.NameWindow, EditorToolWindowId.Hierarchy),
                        (AssetsWindow.WindowName, EditorToolWindowId.Assets));
                    DockGroup(leftBottom,
                        (ConsoleWindow.NameWindow, EditorToolWindowId.Console),
                        (ChangesWindow.WindowName, EditorToolWindowId.Changes),
                        (HistoryWindow.WindowName, EditorToolWindowId.History),
                        (ExportWindow.WindowName, EditorToolWindowId.Export),
                        (NodeGraphWindow.WindowName, EditorToolWindowId.NodeGraph),
                        (ScriptEditorWindow.WindowName, EditorToolWindowId.ScriptEditor));
                    DockGroup(rightTop,
                        (SceneWindow.NameWindow, EditorToolWindowId.Scene),
                        (GameWindow.NameWindow, EditorToolWindowId.Game),
                        (PreviewWindow.WindowName, EditorToolWindowId.Preview),
                        (VideoPlayerWindow.WindowName, EditorToolWindowId.VideoPlayer));
                    DockGroup(rightBottom,
                        (InspectorWindow.NameWindow, EditorToolWindowId.Inspector),
                        (SettingsWindow.WindowName, EditorToolWindowId.Settings),
                        (ExtensionsWindow.WindowName, EditorToolWindowId.Extensions),
                        (AgentsWindow.WindowName, EditorToolWindowId.Agents),
                        (NotificationsWindow.WindowName, EditorToolWindowId.Notifications),
                        (AudioPlayerWindow.WindowName, EditorToolWindowId.AudioPlayer),
                        (MetricsWindow.NameWindow, EditorToolWindowId.Metrics));
                    break;
                }
                case EditorWorkspaceLayout.Wide:
                {
                    uint top = ImGui.DockBuilderSplitNode(dockspaceId, ImGuiDir.Up, 0.68f, null, out uint bottom);
                    uint topLeft = ImGui.DockBuilderSplitNode(top, ImGuiDir.Left, 0.22f, null, out uint topRemaining);
                    uint topCenter = ImGui.DockBuilderSplitNode(topRemaining, ImGuiDir.Left, 0.68f, null, out uint topRight);
                    uint bottomLeft = ImGui.DockBuilderSplitNode(bottom, ImGuiDir.Left, 0.34f, null, out uint bottomRemaining);
                    uint bottomCenter = ImGui.DockBuilderSplitNode(bottomRemaining, ImGuiDir.Left, 0.50f, null, out uint bottomRight);
                    DockGroup(topLeft,
                        (ProjectWindow.NameWindow, EditorToolWindowId.Project),
                        (SolutionWindow.NameWindow, EditorToolWindowId.Hierarchy));
                    DockGroup(topCenter,
                        (SceneWindow.NameWindow, EditorToolWindowId.Scene),
                        (GameWindow.NameWindow, EditorToolWindowId.Game),
                        (PreviewWindow.WindowName, EditorToolWindowId.Preview),
                        (VideoPlayerWindow.WindowName, EditorToolWindowId.VideoPlayer),
                        (NodeGraphWindow.WindowName, EditorToolWindowId.NodeGraph),
                        (ScriptEditorWindow.WindowName, EditorToolWindowId.ScriptEditor));
                    DockGroup(topRight,
                        (InspectorWindow.NameWindow, EditorToolWindowId.Inspector),
                        (SettingsWindow.WindowName, EditorToolWindowId.Settings),
                        (ExtensionsWindow.WindowName, EditorToolWindowId.Extensions),
                        (AgentsWindow.WindowName, EditorToolWindowId.Agents),
                        (NotificationsWindow.WindowName, EditorToolWindowId.Notifications));
                    DockGroup(bottomLeft,
                        (AssetsWindow.WindowName, EditorToolWindowId.Assets),
                        (ConsoleWindow.NameWindow, EditorToolWindowId.Console),
                        (ChangesWindow.WindowName, EditorToolWindowId.Changes));
                    DockGroup(bottomCenter,
                        (AudioPlayerWindow.WindowName, EditorToolWindowId.AudioPlayer),
                        (MetricsWindow.NameWindow, EditorToolWindowId.Metrics));
                    DockGroup(bottomRight,
                        (HistoryWindow.WindowName, EditorToolWindowId.History),
                        (ExportWindow.WindowName, EditorToolWindowId.Export));
                    break;
                }
                default:
                {
                    const float leftRatio = 0.20f;
                    const float rightRatio = 0.25f;
                    const float bottomRatio = 0.30f;
                    uint dockIdLeft = ImGui.DockBuilderSplitNode(dockspaceId, ImGuiDir.Left, leftRatio, null, out uint dockRemaining);
                    uint dockIdLeftTop = ImGui.DockBuilderSplitNode(dockIdLeft, ImGuiDir.Up, 1.0f - bottomRatio, null, out uint _);
                    uint dockIdRight = ImGui.DockBuilderSplitNode(dockRemaining, ImGuiDir.Right, rightRatio, null, out uint dockIdCenter);
                    uint dockIdRightTop = ImGui.DockBuilderSplitNode(dockIdRight, ImGuiDir.Up, 1.0f - bottomRatio, null, out uint dockIdRightBottom);
                    uint dockIdCenterTop = ImGui.DockBuilderSplitNode(dockIdCenter, ImGuiDir.Up, 1.0f - bottomRatio, null, out uint dockIdCenterBottom);
                    ImGui.DockBuilderSplitNode(dockIdCenterBottom, ImGuiDir.Left, 0.50f, null, out uint dockIdCenterBottomLeft);
                    DockGroup(dockIdLeftTop,
                        (ProjectWindow.NameWindow, EditorToolWindowId.Project),
                        (SolutionWindow.NameWindow, EditorToolWindowId.Hierarchy));
                    DockGroup(dockIdRightTop,
                        (InspectorWindow.NameWindow, EditorToolWindowId.Inspector),
                        (SettingsWindow.WindowName, EditorToolWindowId.Settings),
                        (ExtensionsWindow.WindowName, EditorToolWindowId.Extensions),
                        (AgentsWindow.WindowName, EditorToolWindowId.Agents),
                        (NotificationsWindow.WindowName, EditorToolWindowId.Notifications));
                    DockGroup(dockIdRightBottom,
                        (AudioPlayerWindow.WindowName, EditorToolWindowId.AudioPlayer),
                        (MetricsWindow.NameWindow, EditorToolWindowId.Metrics));
                    DockGroup(dockIdCenterTop,
                        (GameWindow.NameWindow, EditorToolWindowId.Game),
                        (SceneWindow.NameWindow, EditorToolWindowId.Scene),
                        (PreviewWindow.WindowName, EditorToolWindowId.Preview),
                        (VideoPlayerWindow.WindowName, EditorToolWindowId.VideoPlayer),
                        (NodeGraphWindow.WindowName, EditorToolWindowId.NodeGraph),
                        (ScriptEditorWindow.WindowName, EditorToolWindowId.ScriptEditor));
                    DockGroup(dockIdCenterBottomLeft,
                        (AssetsWindow.WindowName, EditorToolWindowId.Assets),
                        (ConsoleWindow.NameWindow, EditorToolWindowId.Console),
                        (ChangesWindow.WindowName, EditorToolWindowId.Changes),
                        (HistoryWindow.WindowName, EditorToolWindowId.History),
                        (ExportWindow.WindowName, EditorToolWindowId.Export));
                    break;
                }
            }

            ImGui.DockBuilderFinish(dockspaceId);
        }
        
        
    }
}