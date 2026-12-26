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
using Alis.App.Engine.Windows;
using Alis.App.Engine.Windows.Settings;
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
        /// The hub jet brains mono bold ttf
        /// </summary>
        private const string HubJetBrainsMonoBoldTtf = "Engine_JetBrainsMono-Bold.ttf";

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

        /// <summary>
        ///     Initializes a new instance of the <see cref="Engine" /> class in the requested workspace mode.
        /// </summary>
        /// <param name="initialMode">The workspace shown first.</param>
        public Engine(HostMode initialMode = HostMode.Editor)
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
            ScenePreferences preferences = _spaceWork.Aspect.CreateDefaultPreferences();
            try
            {
                ScenePreferencesStore preferencesStore = new ScenePreferencesStore();
                preferences = preferencesStore.LoadOrDefault(out string preferenceDiagnostic);
                EngineRuntimeSettings.Apply(preferences);
                if (!string.IsNullOrEmpty(preferenceDiagnostic) &&
                    preferenceDiagnostic.IndexOf("not found", StringComparison.OrdinalIgnoreCase) < 0)
                {
                    EngineDiagnostics.Warning("Engine", "PREFERENCES_LOAD_FALLBACK", preferenceDiagnostic);
                }
            }
            catch (Exception exception)
            {
                EngineRuntimeSettings.Apply(preferences);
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

            platform.ShowWindow();
            platform.SetTitle(EngineBuildInfo.DecorateTitle(HostWindowTitle));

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
            
            dockspaceflags |= ImGuiWindowFlags.MenuBar;
            dockspaceflags |= ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoCollapse | ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoMove;
            dockspaceflags |= ImGuiWindowFlags.NoBringToFrontOnFocus | ImGuiWindowFlags.NoNavFocus;

            ImGuiIoPtr io = ImGui.GetIo();

            RunGameLoop(frameTimer, ref lastTime, targetFrameTime, io);

#if browserwasm
            if (OperatingSystem.IsBrowser())
            {
                return;
            }
#endif

            CleanupResources();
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
            if (_vbo != 0)
            {
                graphics?.DeleteBuffer(_vbo);
                _vbo = 0;
            }

            if (_ebo != 0)
            {
                graphics?.DeleteBuffer(_ebo);
                _ebo = 0;
            }

            if (_vao != 0)
            {
                graphics?.DeleteVertexArray(_vao);
                _vao = 0;
            }

            if (_shaderProgram != 0)
            {
                graphics?.DeleteProgram(_shaderProgram);
                _shaderProgram = 0;
            }

            if (_fontTexture != 0)
            {
                graphics?.DeleteTexture(_fontTexture);
                _fontTexture = 0;
            }

            EngineDiagnostics.Info("Engine", "ENGINE_STOP", "Cleaning up engine resources.",
                "build=" + EngineBuildInfo.ConfigurationName);
            _spaceWork.Aspect.Record("Engine stopping: " + _spaceWork.Aspect.Describe());
            TextureLibrary.Clear();
            SceneGlRenderer.Dispose();
            GraphicsRuntime.Clear();
            ImGui.SetCurrentContext(new IntPtr());
            graphicsSession?.Dispose();
            graphicsSession = null;
            graphics = null;
            platform = null;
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
                engine.RunBrowserFrame();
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
            Span<bool> mouseButtons = stackalloc bool[5];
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

            for (int i = 0; i < 5; i++)
            {
                bool isDown = i < mouseButtons.Length ? mouseButtons[i] : default;
                io.AddMouseButtonEvent(i, isDown);

                if (isDown)
                {
                    Logger.Trace($"Botón ratón {i}: {"PRESIONADO"}");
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
                Logger.Trace($"Rueda ratón: {wheel}");
            }

            if (ImGui.IsAnyMouseDown())
            {
                Logger.Trace("Algún botón de ratón está presionado.");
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

            if (windowWidth != lastWindowWidth || windowHeight != lastWindowHeight ||
                framebufferWidth != lastFramebufferWidth || framebufferHeight != lastFramebufferHeight)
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

                float nextScale = Math.Min(windowWidth / DesignWidth, windowHeight / DesignHeight);
                if (nextScale <= 0)
                {
                    nextScale = 1.0f;
                }

                if (Math.Abs(nextScale - appliedStyleScale) > 0.001f)
                {
                    SetStyle();
                    _spaceWork.Style.ScaleAllSizes(nextScale);
                    _spaceWork.io.FontGlobalScale = nextScale;
                    appliedStyleScale = nextScale;
                }

                scaleFactor = nextScale;
            }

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
            ProcessKey(_spaceWork.io, ConsoleKey.Divide, ImGuiKey.KeypadDecimal);
            ProcessKey(_spaceWork.io, ConsoleKey.Decimal, ImGuiKey.Period);
            ProcessKey(_spaceWork.io, ConsoleKey.OemPeriod, ImGuiKey.Period);
            ProcessKey(_spaceWork.io, ConsoleKey.OemPlus, ImGuiKey.Equal);
            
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
            ProcessKey(_spaceWork.io, ConsoleKey.OemPeriod, ImGuiKey.Period);
            ProcessKey(_spaceWork.io, ConsoleKey.OemPlus, ImGuiKey.Equal);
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

            int fontSize = 14;
            int fontSizeIcon = 13;

            MemoryStream fontFileSolid = AssetRegistry.GetResourceMemoryStreamByName(HubJetBrainsMonoBoldTtf);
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
                iconsConfig.GlyphMinAdvanceX = 18;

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

            MemoryStream fontFileSolid12 = AssetRegistry.GetResourceMemoryStreamByName(HubJetBrainsMonoBoldTtf);
            IntPtr fontData12 = Marshal.AllocHGlobal((int) fontFileSolid12.Length);
            byte[] fontDataBytes12 = new byte[fontFileSolid12.Length];
            fontFileSolid12.ReadExactly(fontDataBytes12, 0, (int) fontFileSolid12.Length);
            Marshal.Copy(fontDataBytes12, 0, fontData12, (int) fontFileSolid12.Length);
            _spaceWork.FontLoaded10Solid = fonts.AddFontFromMemoryTtf(fontData12, 12, 12);

            try
            {
                ImFontConfigPtr iconsConfig = ImGui.ImFontConfig();
                iconsConfig.MergeMode = true;
                iconsConfig.SnapH = true;
                iconsConfig.GlyphMinAdvanceX = 18;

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
                fonts.AddFontFromMemoryTtf(fontAwesomeData12, 12, 12, iconsConfig, rangePtr);
            }
            catch (Exception e)
            {
                Logger.Exception(@$"ERROR, FONT ICONS NOT FOUND: {FontAwesome5.NameSolid} {e.Message}");
                return;
            }

            MemoryStream fontFileSolid40 = AssetRegistry.GetResourceMemoryStreamByName(HubJetBrainsMonoBoldTtf);
            IntPtr fontData40 = Marshal.AllocHGlobal((int) fontFileSolid40.Length);
            byte[] fontDataBytes40 = new byte[fontFileSolid40.Length];
            fontFileSolid40.ReadExactly(fontDataBytes40, 0, (int) fontFileSolid40.Length);
            Marshal.Copy(fontDataBytes40, 0, fontData40, (int) fontFileSolid40.Length);
            _spaceWork.FontLoaded45Bold = fonts.AddFontFromMemoryTtf(fontData40, 40, 40);

            try
            {
                ImFontConfigPtr iconsConfig = ImGui.ImFontConfig();
                iconsConfig.MergeMode = true;
                iconsConfig.SnapH = true;
                iconsConfig.GlyphMinAdvanceX = 18;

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
                fonts.AddFontFromMemoryTtf(fontAwesomeData40, 40, 40, iconsConfig, rangePtr);
            }
            catch (Exception e)
            {
                Logger.Exception(@$"ERROR, FONT ICONS NOT FOUND: {FontAwesome5.NameSolid} {e.Message}");
                return;
            }

            MemoryStream fontFileSolid28 = AssetRegistry.GetResourceMemoryStreamByName(HubJetBrainsMonoBoldTtf);
            IntPtr fontData28 = Marshal.AllocHGlobal((int) fontFileSolid28.Length);
            byte[] fontDataBytes28 = new byte[fontFileSolid28.Length];
            fontFileSolid28.ReadExactly(fontDataBytes28, 0, (int) fontFileSolid28.Length);
            Marshal.Copy(fontDataBytes28, 0, fontData28, (int) fontFileSolid28.Length);
            _spaceWork.FontLoaded30Bold = fonts.AddFontFromMemoryTtf(fontData28, 28, 28);
            try
            {
                ImFontConfigPtr iconsConfig = ImGui.ImFontConfig();
                iconsConfig.MergeMode = true;
                iconsConfig.SnapH = true;
                iconsConfig.GlyphMinAdvanceX = 18;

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
                fonts.AddFontFromMemoryTtf(fontAwesomeData28, 28, 28, iconsConfig, rangePtr);
            }
            catch (Exception e)
            {
                Logger.Exception(@$"ERROR, FONT ICONS NOT FOUND: {FontAwesome5.NameSolid} {e.Message}");
                return;
            }

            MemoryStream fontFileSolidLight = AssetRegistry.GetResourceMemoryStreamByName(HubJetBrainsMonoBoldTtf);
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
                iconsConfig.GlyphMinAdvanceX = 20;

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

            fonts.GetTexDataAsRgba32(out IntPtr pixelData, out int texWidth, out int texHeight, out int _);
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

            style[(int) ImGuiCol.Text] = new Vector4F(1.0f, 1.0f, 1.0f, 1.0f);

            style[(int) ImGuiCol.TextDisabled] = new Vector4F(0.5f, 0.5f, 0.5f, 1.0f);

            style[(int) ImGuiCol.WindowBg] = new Vector4F(0.13f, 0.14f, 0.15f, 1.0f);

            style[(int) ImGuiCol.ChildBg] = new Vector4F(0.13f, 0.14f, 0.15f, 1.0f);

            style[(int) ImGuiCol.PopupBg] = new Vector4F(0.13f, 0.14f, 0.15f, 1.0f);

            style[(int) ImGuiCol.Border] = new Vector4F(0.25f, 0.25f, 0.25f, 1.0f);

            style[(int) ImGuiCol.BorderShadow] = new Vector4F(0.0f, 0.0f, 0.0f, 0.0f);

            style[(int) ImGuiCol.FrameBg] = new Vector4F(0.2f, 0.2f, 0.2f, 1.0f);

            style[(int) ImGuiCol.FrameBgHovered] = new Vector4F(0.3f, 0.3f, 0.3f, 1.0f);

            style[(int) ImGuiCol.FrameBgActive] = new Vector4F(0.4f, 0.4f, 0.4f, 1.0f);

            style[(int) ImGuiCol.TitleBg] = new Vector4F(0.1f, 0.1f, 0.1f, 1.0f);

            style[(int) ImGuiCol.TitleBgActive] = new Vector4F(0.1f, 0.1f, 0.1f, 1.0f);

            style[(int) ImGuiCol.TitleBgCollapsed] = new Vector4F(0.1f, 0.1f, 0.1f, 1.0f);

            style[(int) ImGuiCol.MenuBarBg] = new Vector4F(0.15f, 0.15f, 0.15f, 1.0f);

            style[(int) ImGuiCol.ScrollbarBg] = new Vector4F(0.1f, 0.1f, 0.1f, 1.0f);

            style[(int) ImGuiCol.ScrollbarGrab] = new Vector4F(0.3f, 0.3f, 0.3f, 1.0f);

            style[(int) ImGuiCol.ScrollbarGrabHovered] = new Vector4F(0.4f, 0.4f, 0.4f, 1.0f);

            style[(int) ImGuiCol.ScrollbarGrabActive] = new Vector4F(0.5f, 0.5f, 0.5f, 1.0f);

            style[(int) ImGuiCol.CheckMark] = new Vector4F(0.26f, 0.59f, 0.98f, 1.0f);

            style[(int) ImGuiCol.SliderGrab] = new Vector4F(0.26f, 0.59f, 0.98f, 1.0f);

            style[(int) ImGuiCol.SliderGrabActive] = new Vector4F(0.26f, 0.59f, 0.98f, 1.0f);

            style[(int) ImGuiCol.Button] = new Vector4F(0.2f, 0.2f, 0.2f, 1.0f);

            style[(int) ImGuiCol.ButtonHovered] = new Vector4F(0.3f, 0.3f, 0.3f, 1.0f);

            style[(int) ImGuiCol.ButtonActive] = new Vector4F(0.4f, 0.4f, 0.4f, 1.0f);

            style[(int) ImGuiCol.Header] = new Vector4F(0.2f, 0.2f, 0.2f, 1.0f);

            style[(int) ImGuiCol.HeaderHovered] = new Vector4F(0.3f, 0.3f, 0.3f, 1.0f);

            style[(int) ImGuiCol.HeaderActive] = new Vector4F(0.4f, 0.4f, 0.4f, 1.0f);

            style[(int) ImGuiCol.Separator] = new Vector4F(0.25f, 0.25f, 0.25f, 1.0f);

            style[(int) ImGuiCol.SeparatorHovered] = new Vector4F(0.3f, 0.3f, 0.3f, 1.0f);

            style[(int) ImGuiCol.SeparatorActive] = new Vector4F(0.4f, 0.4f, 0.4f, 1.0f);

            style[(int) ImGuiCol.ResizeGrip] = new Vector4F(0.2f, 0.2f, 0.2f, 1.0f);

            style[(int) ImGuiCol.ResizeGripHovered] = new Vector4F(0.3f, 0.3f, 0.3f, 1.0f);

            style[(int) ImGuiCol.ResizeGripActive] = new Vector4F(0.4f, 0.4f, 0.4f, 1.0f);

            style[(int) ImGuiCol.Tab] = new Vector4F(0.1f, 0.1f, 0.1f, 1.0f);

            style[(int) ImGuiCol.TabHovered] = new Vector4F(0.3f, 0.3f, 0.3f, 1.0f);

            style[(int) ImGuiCol.TabActive] = new Vector4F(0.4f, 0.4f, 0.4f, 1.0f);

            style[(int) ImGuiCol.TabUnfocused] = new Vector4F(0.1f, 0.1f, 0.1f, 1.0f);

            style[(int) ImGuiCol.TabUnfocusedActive] = new Vector4F(0.4f, 0.4f, 0.4f, 1.0f);

            style[(int) ImGuiCol.PlotLines] = new Vector4F(0.61f, 0.61f, 0.61f, 1.0f);

            style[(int) ImGuiCol.PlotLinesHovered] = new Vector4F(0.7f, 0.7f, 0.7f, 1.0f);

            style[(int) ImGuiCol.PlotHistogram] = new Vector4F(0.61f, 0.61f, 0.61f, 1.0f);

            style[(int) ImGuiCol.PlotHistogramHovered] = new Vector4F(0.7f, 0.7f, 0.7f, 1.0f);

            style[(int) ImGuiCol.TextSelectedBg] = new Vector4F(0.26f, 0.59f, 0.98f, 1.0f);

            style[(int) ImGuiCol.DragDropTarget] = new Vector4F(0.26f, 0.59f, 0.98f, 1.0f);

            style[(int) ImGuiCol.NavHighlight] = new Vector4F(0.26f, 0.59f, 0.98f, 1.0f);

            style[(int) ImGuiCol.NavWindowingHighlight] = new Vector4F(0.26f, 0.59f, 0.98f, 1.0f);

            style[(int) ImGuiCol.NavWindowingDimBg] = new Vector4F(0.2f, 0.2f, 0.2f, 0.6f);

            style[(int) ImGuiCol.ModalWindowDimBg] = new Vector4F(0.2f, 0.2f, 0.2f, 0.6f);

            style.WindowRounding = 0.0f;

            style.ChildRounding = 3.0f;

            style.FrameRounding = 3.0f;

            style.PopupRounding = 1.0f;

            style.ScrollbarRounding = 2.0f;

            style.GrabRounding = 1.0f;

            style.LogSliderDeadzone = 4.0f;

            style.TabRounding = 3.0f;

            style.WindowBorderSize = 1.0f;

            style.ChildBorderSize = 1.0f;

            style.PopupBorderSize = 1.0f;

            style.FrameBorderSize = 0.0f;

            style.TabBorderSize = 0.0f;

            style.WindowPadding = new Vector2F(4, 4);

            style.FramePadding = new Vector2F(7, 7);

            style.ItemSpacing = new Vector2F(6, 6);

            style.ItemInnerSpacing = new Vector2F(6, 6);

            style.CellPadding = new Vector2F(10, 10);

            style.TouchExtraPadding = new Vector2F(0, 0);

            style.IndentSpacing = 21;

            style.ScrollbarSize = 13;

            style.GrabMinSize = 13;

            style.WindowTitleAlign = new Vector2F(0.5f, 0.5f);

            style.WindowMenuButtonPosition = ImGuiDir.None;

            style.ColorButtonPosition = 0;

            style.ButtonTextAlign = new Vector2F(0.5f, 0.5f);

            style.DisplayWindowPadding = new Vector2F(19, 19);

            style.DisplaySafeAreaPadding = new Vector2F(3, 3);

            style.AntiAliasedLines = 1;

            style.AntiAliasedFill = 1;

            style.CurveTessellationTol = 1.25f;

            style.CircleTessellationMaxError = 0.2f;

            style.Alpha = 1.0f;

            style.DisabledAlpha = 0.6f;

            _spaceWork.Style = style;
        }

        /// <summary>
        ///     Main per-frame draw. Updates ImGui _spaceWork.io from the platform and renders.
        ///     Avoids exception handling for common control flow.
        /// </summary>
        public void Draw()
        {
            _spaceWork.io = ImGui.GetIo();
            
            ImGui.NewFrame();
            if (EngineBuildInfo.IsDebugBuild && EngineDiagnostics.Options.ShowDebugWatermark)
            {
                DrawDebugBuildWatermark();
            }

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
            
            ImGui.SetNextWindowPos(_spaceWork.Viewport.WorkPos);
            ImGui.SetNextWindowSize(_spaceWork.Viewport.Size);
            ImGui.Begin("DockSpace Demo", dockspaceflags);
            TopMenuAction.RenderModals();
            _spaceWork.TopMenuMac.EnsureInstalled();
                
            _spaceWork.DockSpaceMenu.Update();
               
            Vector2F dockSize = _spaceWork.Viewport.Size - new Vector2F(5, 85);

            if (SpaceWork.IsMacOs)
            {
                dockSize = _spaceWork.Viewport.Size - new Vector2F(5, 60);
            }

            dockSize = dockSize - new Vector2F(80, 0);

            if (SpaceWork.IsMacOs)
            {
                ImGui.SetWindowPos(new Vector2F(40, 0));
            }
            else
            {
                ImGui.SetWindowPos(new Vector2F(40, 25));
            }

            uint dockSpaceId = ImGui.GetId("MyDockSpace");
            ImGui.DockSpace(dockSpaceId, dockSize);

            _spaceWork.OnRender(scaleFactor);
            RenderProject();

            if (!IsInit && (FrameCounter >= 2))
            {
                BuildDefaultLayout();
                ImGui.SetWindowFocus(SceneWindow.NameWindow);
                IsInit = true;
            }
            else if (_spaceWork.ToolWindows != null && _spaceWork.ToolWindows.ConsumeResetLayoutRequest())
            {
                BuildDefaultLayout();
            }
                
            ImGui.End();

            ImGui.Render();
            ImDrawData drawData = ImGui.GetDrawData();
            RenderDrawData(drawData);

            if (!IsInit)
            {
                FrameCounter++;  
            }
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
        ///     Draws the left tool window stripe (Explorer, Project, Inspector, Assets, Console).
        /// </summary>
        internal void DrawLeftSidebar()
        {
            if (_spaceWork.ToolWindows == null)
            {
                return;
            }

            DrawSidebarFrame("Sidebar1", false);

            ImGui.PushFont(_spaceWork.FontLoaded16Solid);
            DrawSidebarToolButton(EditorToolWindowId.Hierarchy, FontAwesome5.ProjectDiagram, Loc.T("Explorer / Hierarchy (Shift+click to hide)"));
            DrawSidebarToolButton(EditorToolWindowId.Project, FontAwesome5.Stream, Loc.T("Project & Scenes (Shift+click to hide)"));
            DrawSidebarToolButton(EditorToolWindowId.Inspector, FontAwesome5.InfoCircle, Loc.T("Inspector (Shift+click to hide)"));
            DrawSidebarToolButton(EditorToolWindowId.NodeGraph, FontAwesome5.ProjectDiagram, Loc.T("Node Graph / Visual Scripting (Shift+click to hide)"));
            DrawSidebarToolButton(EditorToolWindowId.Assets, FontAwesome5.FolderOpen, Loc.T("Assets / Files (Shift+click to hide)"));
            DrawSidebarToolButton(EditorToolWindowId.Preview, FontAwesome5.FileImage, Loc.T("Preview (Shift+click to hide)"));
            DrawSidebarToolButton(EditorToolWindowId.VideoPlayer, FontAwesome5.Film, Loc.T("Video Player (Shift+click to hide)"));
            DrawSidebarSeparator();
            DrawSidebarToolButton(EditorToolWindowId.Console, FontAwesome5.Terminal, Loc.T("Run / Output console (Shift+click to hide)"));
            DrawSidebarToolButton(EditorToolWindowId.Changes, FontAwesome5.FileAlt, Loc.T("Git Changes (Shift+click to hide)"));
            DrawSidebarToolButton(EditorToolWindowId.History, FontAwesome5.History, Loc.T("Git History & Branches (Shift+click to hide)"));
            DrawSidebarToolButton(EditorToolWindowId.Export, FontAwesome5.FileExport, Loc.T("Export / Build (Shift+click to hide)"));
            ImGui.PopFont();

            ImGui.End();
            ImGui.PopStyleVar();
            ImGui.PopStyleColor();
        }

        /// <summary>
        ///     Draws the right tool window stripe (Settings, Audio, Game, Scene and layout reset).
        /// </summary>
        internal void DrawRightSidebar()
        {
            if (_spaceWork.ToolWindows == null)
            {
                return;
            }

            DrawSidebarFrame("Sidebar2", true);

            ImGui.PushFont(_spaceWork.FontLoaded16Solid);
            DrawSidebarToolButton(EditorToolWindowId.Settings, FontAwesome5.Wrench, Loc.T("Settings (Shift+click to hide)"));
            DrawSidebarToolButton(EditorToolWindowId.AudioPlayer, FontAwesome5.Music, Loc.T("Audio Player & Mixer (Shift+click to hide)"));
            DrawSidebarSeparator();
            DrawSidebarToolButton(EditorToolWindowId.Game, FontAwesome5.Gamepad, Loc.T("Game View (Shift+click to hide)"));
            DrawSidebarToolButton(EditorToolWindowId.Metrics, FontAwesome5.ChartLine, Loc.T("Runtime Metrics"));
            DrawSidebarToolButton(EditorToolWindowId.Scene, FontAwesome5.Hashtag, Loc.T("Scene View (Shift+click to hide)"));
            DrawSidebarSeparator();

            PushSidebarButtonStyle(new Vector4F(0.72f, 0.76f, 0.82f, 1f));
            if (ImGui.Button($"{FontAwesome5.Sync}##toolResetLayout", new Vector2F(32f, 32f)))
            {
                _spaceWork.ToolWindows.RequestResetLayout();
            }

            bool resetHovered = ImGui.IsItemHovered();
            ImGui.PopStyleColor(4);
            if (resetHovered)
            {
                ImGui.BeginTooltip();
                ImGui.TextUnformatted(Loc.T("Reset tool window layout"));
                ImGui.EndTooltip();
            }

            ImGui.PopFont();

            ImGui.End();
            ImGui.PopStyleVar();
            ImGui.PopStyleColor();
        }

        private void DrawDebugBuildWatermark()
        {
            try
            {
                ImDrawListPtr foreground = ImGui.GetForegroundDrawList();
                string label = EngineBuildInfo.DistributionLabel;
                Vector2F textSize = EditorUi.MeasureText(label);
                Vector2F viewportPos = _spaceWork.Viewport.WorkPos;
                Vector2F viewportSize = _spaceWork.Viewport.Size;
                Vector2F min = new Vector2F(viewportPos.X + viewportSize.X - textSize.X - 28f, viewportPos.Y + 32f);
                Vector2F max = new Vector2F(min.X + textSize.X + 16f, min.Y + textSize.Y + 10f);
                foreground.AddRectFilled(min, max, ImGui.GetColorU32(new Vector4F(0.62f, 0.08f, 0.08f, 0.90f)), 4f);
                foreground.AddText(new Vector2F(min.X + 8f, min.Y + 5f), ImGui.GetColorU32(new Vector4F(1f, 1f, 1f, 1f)), label);
            }
            catch (Exception exception)
            {
                EngineDiagnostics.Error("Engine", "DEBUG_WATERMARK_FAILED", exception.Message, exception);
            }
        }

        private void DrawSidebarFrame(string name, bool right)
        {
            ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 0);
            ImGui.PushStyleColor(ImGuiCol.WindowBg, new Vector4F(0.098f, 0.102f, 0.114f, 1.0f));

            Vector2F dockSize = _spaceWork.Viewport.Size - new Vector2F(5, 85);
            if (SpaceWork.IsMacOs)
            {
                dockSize = _spaceWork.Viewport.Size - new Vector2F(5, 55);
            }

            ImGui.Begin(name, ImGuiWindowFlags.NoTitleBar |
                               ImGuiWindowFlags.NoResize |
                               ImGuiWindowFlags.NoMove |
                               ImGuiWindowFlags.NoScrollbar |
                               ImGuiWindowFlags.NoScrollWithMouse);

            float x = right ? dockSize.X - 35 : 0f;
            float y = SpaceWork.IsMacOs ? 30f : 56f;
            ImGui.SetWindowPos(new Vector2F(x, y));
            ImGui.SetWindowSize(new Vector2F(40f, dockSize.Y));
            ImGui.SetCursorPosY(6f);
        }

        private void DrawSidebarToolButton(EditorToolWindowId id, string icon, string tooltip)
        {
            EditorToolWindowManager manager = _spaceWork.ToolWindows;
            bool visible = manager.IsVisible(id);
            Vector4F textColor = visible
                ? new Vector4F(0.88f, 0.91f, 0.95f, 1f)
                : new Vector4F(0.42f, 0.45f, 0.50f, 1f);
            PushSidebarButtonStyle(textColor);
            bool clicked = ImGui.Button($"{icon}##sidebar{id}", new Vector2F(32f, 32f));
            bool hovered = ImGui.IsItemHovered();
            Vector2F min = ImGui.GetItemRectMin();
            Vector2F max = ImGui.GetItemRectMax();
            ImGui.PopStyleColor(4);

            if (visible)
            {
                ImGui.GetWindowDrawList().AddRectFilled(
                    new Vector2F(min.X + 1f, min.Y + 5f),
                    new Vector2F(min.X + 3f, max.Y - 5f),
                    ImGui.GetColorU32(new Vector4F(0.24f, 0.58f, 0.90f, 1f)),
                    1f);
            }

            if (clicked)
            {
                if (ImGui.GetIo().KeyShift)
                {
                    manager.Hide(id);
                }
                else
                {
                    manager.ShowAndFocus(id);
                }
            }

            if (hovered)
            {
                ImGui.BeginTooltip();
                ImGui.TextUnformatted(tooltip);
                ImGui.EndTooltip();
            }
        }

        private static void PushSidebarButtonStyle(Vector4F textColor)
        {
            ImGui.PushStyleColor(ImGuiCol.Button, new Vector4F(0.098f, 0.102f, 0.114f, 0.0f));
            ImGui.PushStyleColor(ImGuiCol.ButtonHovered, new Vector4F(0.16f, 0.18f, 0.21f, 1f));
            ImGui.PushStyleColor(ImGuiCol.ButtonActive, new Vector4F(0.18f, 0.38f, 0.58f, 1f));
            ImGui.PushStyleColor(ImGuiCol.Text, textColor);
        }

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
        ///     Builds the default layout
        /// </summary>
        private void BuildDefaultLayout()
        {
            uint dockspaceId = ImGui.GetId("MyDockSpace");

            Vector2F fullSize = _spaceWork.Viewport.Size;

            ImGui.DockBuilderRemoveNode(dockspaceId);
            ImGui.DockBuilderAddNode(dockspaceId, ImGuiDockNodeFlags.NoWindowMenuButton);

            ImGui.DockBuilderSetNodeSize(dockspaceId, fullSize);

            float leftRatio = 0.20f; // ancho de la columna izquierda (20%)
            float rightRatio = 0.25f; // ancho de la columna derecha (20%)
            float bottomRatio = 0.30f; // altura común para todas las zonas inferiores (20%)

            uint dockMainId = dockspaceId;

            uint dockIdLeft = ImGui.DockBuilderSplitNode(dockMainId, ImGuiDir.Left, leftRatio, null, out uint dockRemaining);

            uint dockIdLeftTop = ImGui.DockBuilderSplitNode(dockIdLeft, ImGuiDir.Up, 1.0f - bottomRatio, null, out uint dockIdLeftBottom);

            uint dockIdRight = ImGui.DockBuilderSplitNode(dockRemaining, ImGuiDir.Right, rightRatio, null, out uint dockIdCenter);

            uint dockIdRightTop = ImGui.DockBuilderSplitNode(dockIdRight, ImGuiDir.Up, 1.0f - bottomRatio, null, out uint dockIdRightBottom);

            uint dockIdCenterTop = ImGui.DockBuilderSplitNode(dockIdCenter, ImGuiDir.Up, 1.0f - bottomRatio, null, out uint dockIdCenterBottom);

            ImGui.DockBuilderSplitNode(dockIdCenterBottom, ImGuiDir.Left, 0.50f, null, out uint dockIdCenterBottomLeft);

            ImGui.DockBuilderDockWindow(InspectorWindow.NameWindow, dockIdLeftTop);
            ImGui.DockBuilderDockWindow(ProjectWindow.NameWindow, dockIdLeftTop);
            ImGui.DockBuilderDockWindow(SolutionWindow.NameWindow, dockIdLeftTop);

            ImGui.DockBuilderDockWindow(IconDemo.Name, dockIdLeftBottom);

            ImGui.DockBuilderDockWindow(SettingsWindow.WindowName, dockIdRightTop);

            ImGui.DockBuilderDockWindow(AudioPlayerWindow.WindowName, dockIdRightBottom);
            ImGui.DockBuilderDockWindow(MetricsWindow.NameWindow, dockIdRightBottom);

            ImGui.DockBuilderDockWindow(GameWindow.NameWindow, dockIdCenterTop);
            ImGui.DockBuilderDockWindow(SceneWindow.NameWindow, dockIdCenterTop);
            ImGui.DockBuilderDockWindow(PreviewWindow.WindowName, dockIdCenterTop);
            ImGui.DockBuilderDockWindow(VideoPlayerWindow.WindowName, dockIdCenterTop);
            ImGui.DockBuilderDockWindow(NodeGraphWindow.WindowName, dockIdCenterTop);

            
            ImGui.DockBuilderDockWindow("Gizmo", dockIdCenterTop);
            ImGui.DockBuilderDockWindow("Simple plot", dockIdCenterTop);
            ImGui.DockBuilderDockWindow("ImPlot Demo", dockIdCenterTop);
            ImGui.DockBuilderDockWindow("Dear ImGui Demo", dockIdCenterTop);
            ImGui.DockBuilderDockWindow("simple node editor", dockIdCenterTop);

            ImGui.DockBuilderDockWindow(AssetsWindow.WindowName, dockIdCenterBottomLeft);
            ImGui.DockBuilderDockWindow(ConsoleWindow.NameWindow, dockIdCenterBottomLeft);
            ImGui.DockBuilderDockWindow(ChangesWindow.WindowName, dockIdCenterBottomLeft);
            ImGui.DockBuilderDockWindow(HistoryWindow.WindowName, dockIdCenterBottomLeft);
            ImGui.DockBuilderDockWindow(ExportWindow.WindowName, dockIdCenterBottomLeft);

            if (_spaceWork.ToolWindows != null)
            {
                _spaceWork.ToolWindows.RegisterDock(EditorToolWindowId.Hierarchy, dockIdLeftTop);
                _spaceWork.ToolWindows.RegisterDock(EditorToolWindowId.Project, dockIdLeftTop);
                _spaceWork.ToolWindows.RegisterDock(EditorToolWindowId.Inspector, dockIdLeftTop);
                _spaceWork.ToolWindows.RegisterDock(EditorToolWindowId.Settings, dockIdRightTop);
                _spaceWork.ToolWindows.RegisterDock(EditorToolWindowId.AudioPlayer, dockIdRightBottom);
                _spaceWork.ToolWindows.RegisterDock(EditorToolWindowId.Metrics, dockIdRightBottom);
                _spaceWork.ToolWindows.RegisterDock(EditorToolWindowId.Game, dockIdCenterTop);
                _spaceWork.ToolWindows.RegisterDock(EditorToolWindowId.Scene, dockIdCenterTop);
                _spaceWork.ToolWindows.RegisterDock(EditorToolWindowId.Preview, dockIdCenterTop);
                _spaceWork.ToolWindows.RegisterDock(EditorToolWindowId.VideoPlayer, dockIdCenterTop);
                _spaceWork.ToolWindows.RegisterDock(EditorToolWindowId.NodeGraph, dockIdCenterTop);
                _spaceWork.ToolWindows.RegisterDock(EditorToolWindowId.Assets, dockIdCenterBottomLeft);
                _spaceWork.ToolWindows.RegisterDock(EditorToolWindowId.Console, dockIdCenterBottomLeft);
                _spaceWork.ToolWindows.RegisterDock(EditorToolWindowId.Changes, dockIdCenterBottomLeft);
                _spaceWork.ToolWindows.RegisterDock(EditorToolWindowId.History, dockIdCenterBottomLeft);
                _spaceWork.ToolWindows.RegisterDock(EditorToolWindowId.Export, dockIdCenterBottomLeft);
            }

            ImGui.DockBuilderFinish(dockspaceId);
        }
        
        
    }
}