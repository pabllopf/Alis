// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:GraphicManager.cs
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

using System;
using System.Collections.Generic;
using System.IO;
using Alis.Core.Aspect.Fluent;
using Alis.Core.Aspect.Fluent.Components;
using Alis.Core.Aspect.Logging;
using Alis.Core.Aspect.Math;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Aspect.Memory;
using Alis.Core.Ecs.Components;
using Alis.Core.Ecs.Components.Collider;
using Alis.Core.Ecs.Components.Render;
using Alis.Core.Ecs.Components.Ui;
using Alis.Core.Ecs.Kernel;
using Alis.Core.Ecs.Systems.Configuration;
using Alis.Core.Ecs.Systems.Configuration.Graphic;
using Alis.Core.Ecs.Systems.Configuration.Physic;
using Alis.Core.Ecs.Systems.Scope;
using Alis.Core.Graphic.Effects;
using Alis.Core.Graphic.OpenGL;
using Alis.Core.Graphic.OpenGL.Enums;
using Alis.Core.Graphic.Platforms;
using Alis.Core.Graphic.Platforms.Osx;
using Alis.Core.Graphic.Platforms.Web;
using Alis.Core.Graphic.Platforms.Mobile;
#if ANDROID
using Alis.Core.Graphic.Platforms.Android;
#endif
#if IOS
using Alis.Core.Graphic.Platforms.Ios;
#endif
using Alis.Core.Graphic.Ui;
using Color = Alis.Core.Aspect.Math.Definition.Color;

namespace Alis.Core.Ecs.Systems.Manager.Graphic
{
    /// <summary>
    ///     The graphic manager base class
    /// </summary>
    /// <seealso cref="AManager" />
    public class GraphicManager : AManager, IDisposable
    {
        /// <summary>
        ///     The pixels per meter
        /// </summary>
        private const float PixelsPerMeter = 32.0f;

        /// <summary>
        ///     The escape
        /// </summary>
        internal readonly ConsoleKey[] allKeys = new[]
        {
            ConsoleKey.A, ConsoleKey.B, ConsoleKey.C, ConsoleKey.D, ConsoleKey.E,
            ConsoleKey.F, ConsoleKey.G, ConsoleKey.H, ConsoleKey.I, ConsoleKey.J,
            ConsoleKey.K, ConsoleKey.L, ConsoleKey.M, ConsoleKey.N, ConsoleKey.O,
            ConsoleKey.P, ConsoleKey.Q, ConsoleKey.R, ConsoleKey.S, ConsoleKey.T,
            ConsoleKey.U, ConsoleKey.V, ConsoleKey.W, ConsoleKey.X, ConsoleKey.Y,
            ConsoleKey.Z,
            ConsoleKey.Spacebar, ConsoleKey.Enter, ConsoleKey.Escape,
            ConsoleKey.D0, ConsoleKey.D1, ConsoleKey.D2, ConsoleKey.D3, ConsoleKey.D4,
            ConsoleKey.D5, ConsoleKey.D6, ConsoleKey.D7, ConsoleKey.D8, ConsoleKey.D9,
            ConsoleKey.LeftArrow, ConsoleKey.RightArrow, ConsoleKey.UpArrow, ConsoleKey.DownArrow,
            ConsoleKey.F1, ConsoleKey.F2, ConsoleKey.F3, ConsoleKey.F4,
            ConsoleKey.F5, ConsoleKey.F6, ConsoleKey.F7, ConsoleKey.F8,
            ConsoleKey.F9, ConsoleKey.F10, ConsoleKey.F11, ConsoleKey.F12, ConsoleKey.Tab,
            ConsoleKey.OemPlus, ConsoleKey.OemMinus
        };

        /// <summary>
        ///     The date time
        /// </summary>
        internal readonly Dictionary<ConsoleKey, DateTime> keyDownTimestamps = new Dictionary<ConsoleKey, DateTime>();

        /// <summary>
        ///     The console key
        /// </summary>
        private HashSet<ConsoleKey> currentKeys = new HashSet<ConsoleKey>();

        /// <summary>
        ///     Reusable buffer for pressed keys calculation to avoid per-frame allocations.
        /// </summary>
        private readonly HashSet<ConsoleKey> _pressedKeysBuffer = new HashSet<ConsoleKey>();

        /// <summary>
        ///     Reusable buffer for held keys calculation to avoid per-frame allocations.
        /// </summary>
        private readonly HashSet<ConsoleKey> _heldKeysBuffer = new HashSet<ConsoleKey>();

        /// <summary>
        ///     Reusable buffer for released keys calculation to avoid per-frame allocations.
        /// </summary>
        private readonly HashSet<ConsoleKey> _releasedKeysBuffer = new HashSet<ConsoleKey>();

        /// <summary>
        ///     The platform
        /// </summary>
        private INativePlatform platform;

        /// <summary>
        ///     Provides the last OpenGL error code; replaceable for tests.
        /// </summary>
        public Func<int> glErrorProvider = () => Gl.GlGetError();

        /// <summary>
        ///     Initializes a new instance of the <see cref="GraphicManager" /> class
        /// </summary>
        public GraphicManager(Context context) : base(context)
        {
        }

        /// <summary>
        ///     Gets or sets the value of the renderer
        /// </summary>
        public IntPtr Renderer { get; set; }

        /// <summary>Window logical width in pixels (content-area points on Retina macOS), refreshed each frame.</summary>
        public int WindowWidth => _viewportMetricsValid ? _windowWidth : FallbackWindowWidth();

        /// <summary>Window logical height in pixels, refreshed each frame.</summary>
        public int WindowHeight => _viewportMetricsValid ? _windowHeight : FallbackWindowHeight();

        /// <summary>Framebuffer width in physical pixels (differs from <see cref="WindowWidth"/> on HiDPI displays).</summary>
        public int FramebufferWidth => _viewportMetricsValid ? _framebufferWidth : FallbackWindowWidth();

        /// <summary>Framebuffer height in physical pixels.</summary>
        public int FramebufferHeight => _viewportMetricsValid ? _framebufferHeight : FallbackWindowHeight();

        /// <summary>Increments whenever the window/framebuffer size changes; useful for layout caches.</summary>
        public int ViewportChangeSerial { get; private set; }

        /// <summary>
        /// The window width
        /// </summary>
        private int _windowWidth;
        /// <summary>
        /// The window height
        /// </summary>
        private int _windowHeight;
        /// <summary>
        /// The framebuffer width
        /// </summary>
        private int _framebufferWidth;
        /// <summary>
        /// The framebuffer height
        /// </summary>
        private int _framebufferHeight;
        /// <summary>
        /// The viewport metrics valid
        /// </summary>
        private bool _viewportMetricsValid;
        /// <summary>
        /// The last web gl restore serial
        /// </summary>
        private int _lastWebGLRestoreSerial;

        /// <summary>
        /// Dedicated command batch used to draw the Alis startup splash before the game starts.
        /// </summary>
        private readonly UiBatch _alisBannerBatch = new UiBatch();

        /// <summary>
        /// Indicates whether native graphics initialization has already been performed.
        /// </summary>
        private bool _initialized;

        /// <summary>
        /// Fallbacks the window width
        /// </summary>
        /// <returns>The int</returns>
        private int FallbackWindowWidth()
        {
            float configured = Context?.Setting.Graphic.WindowSize.X ?? 0f;
            return configured > 0f ? (int) configured : 800;
        }

        /// <summary>
        /// Fallbacks the window height
        /// </summary>
        /// <returns>The int</returns>
        private int FallbackWindowHeight()
        {
            float configured = Context?.Setting.Graphic.WindowSize.Y ?? 0f;
            return configured > 0f ? (int) configured : 600;
        }

        /// <summary>
        ///     Queries the native window for its logical size and framebuffer size and updates the
        ///     OpenGL viewport when it changed. Called once per frame after native events are polled.
        /// </summary>
        /// <returns>True when the metrics changed during this refresh.</returns>
        public bool RefreshViewportMetrics()
        {
            if (platform == null)
            {
                return false;
            }

            int winX = 0, winY = 0, winW = 0, winH = 0, fbW = 0, fbH = 0;
            try
            {
                platform.GetWindowMetrics(out winX, out winY, out winW, out winH, out fbW, out fbH);
            }
            catch (Exception)
            {
                winW = 0;
                winH = 0;
                fbW = 0;
                fbH = 0;
            }

            if (winW <= 0 || winH <= 0)
            {
                try
                {
                    winW = platform.GetWindowWidth();
                    winH = platform.GetWindowHeight();
                }
                catch (Exception)
                {
                    winW = 0;
                    winH = 0;
                }
            }

            if (winW <= 0)
            {
                winW = FallbackWindowWidth();
            }

            if (winH <= 0)
            {
                winH = FallbackWindowHeight();
            }

            if (fbW <= 0 || fbH <= 0)
            {
                fbW = winW;
                fbH = winH;
            }

            bool changed = !_viewportMetricsValid || winW != _windowWidth || winH != _windowHeight ||
                           fbW != _framebufferWidth || fbH != _framebufferHeight;
            _windowWidth = winW;
            _windowHeight = winH;
            _framebufferWidth = fbW;
            _framebufferHeight = fbH;
            _viewportMetricsValid = true;
            if (changed)
            {
                ViewportChangeSerial++;
                GraphicSetting graphic = Context.Setting.Graphic;
                graphic.WindowSize = new Vector2F(winW, winH);
                Context.Setting.Graphic = graphic;
                ApplyViewport();
            }

            return changed;
        }

        /// <summary>
        ///     Shows or hides the OS mouse pointer while the game draws a custom cursor.
        /// </summary>
        /// <param name="visible">True to show the system pointer; false to hide it.</param>
        public void SetCursorVisible(bool visible)
        {
            if (platform is ICursorVisibilityPlatform cursorPlatform)
            {
                try
                {
                    cursorPlatform.SetCursorVisible(visible);
                }
                catch (Exception)
                {
                    // A headless or unsupported platform simply keeps its system pointer.
                }
            }
        }

        /// <summary>True when the native window currently reports fullscreen mode.</summary>
        public bool IsFullscreen => platform is IWindowModePlatform windowMode && windowMode.IsFullscreen;

        /// <summary>
        ///     Switches the native window between fullscreen and windowed modes when the active
        ///     platform supports it.
        /// </summary>
        /// <param name="fullscreen">True for fullscreen, false for a resizable window.</param>
        public void SetFullscreen(bool fullscreen)
        {
            if (platform is IWindowModePlatform windowMode)
            {
                try
                {
                    windowMode.SetFullscreen(fullscreen);
                }
                catch (Exception)
                {
                    // Unsupported/headless platforms fall back to their current window mode.
                }
            }

            RefreshViewportMetrics();
        }

        /// <summary>
        ///     Requests a new logical window size and refreshes the viewport metrics. The window is
        ///     resizable on all platforms, and the framebuffer viewport follows automatically.
        /// </summary>
        /// <param name="width">Requested width in window units (320–7680).</param>
        /// <param name="height">Requested height in window units (240–4320).</param>
        public void ResizeWindow(int width, int height)
        {
            if (platform == null)
            {
                return;
            }

            int clampedWidth = (int)CustomMathF.Clamp(width, 320, 7680);
            int clampedHeight = (int)CustomMathF.Clamp(height, 240, 4320);
            if (_viewportMetricsValid && clampedWidth == _windowWidth && clampedHeight == _windowHeight)
            {
                return;
            }

            try
            {
                platform.SetSize(clampedWidth, clampedHeight);
            }
            catch (Exception)
            {
                // A platform that cannot resize must not crash the game; metrics refresh on next frame.
            }

            RefreshViewportMetrics();
        }

        /// <summary>
        /// Applies the viewport
        /// </summary>
        private void ApplyViewport()
        {
            if (_framebufferWidth <= 0 || _framebufferHeight <= 0)
            {
                return;
            }

            try
            {
                Gl.GlViewport(0, 0, _framebufferWidth, _framebufferHeight);
            }
            catch (Exception)
            {
                // Ignore when GL is unavailable (headless tests or preview mode).
            }
        }

        /// <summary>
        ///     Creates the native platform implementation for the current target operating system.
        /// </summary>
        /// <returns>The native platform instance.</returns>
        protected virtual INativePlatform CreateNativePlatform()
        {
#if osxarm64 || osxarm || osxx64 || osx
            return new MacNativePlatform();
#elif winx64 || winx86 || winarm64 || winarm || win
            return new Alis.Core.Graphic.Platforms.Win.WinNativePlatform();
#elif linuxarm64 || linuxarm || linuxx64
            return new Alis.Core.Graphic.Platforms.Linux.LinuxNativePlatform();
#elif browserwasm || webassembly || browser
            return new WebAssemblyPlatform();
#elif ANDROID
            return new Alis.Core.Graphic.Platforms.Android.AndroidNativePlatform();
#elif IOS
            return new Alis.Core.Graphic.Platforms.Ios.IosNativePlatform();
#else
            return null;
#endif
        }

        /// <summary>
        ///     Ons the init
        /// </summary>
        public override void OnInit()
        {
            if (_initialized)
            {
                return;
            }

            _initialized = true;
            if (Context.Setting.Graphic.PreviewMode)
            {
                Console.WriteLine("Preview mode enabled, skipping graphics initialization.");
                return;
            }

            platform = CreateNativePlatform();
            if (Context.Setting.Graphic.WindowSize != default(Vector2F))
            {
                platform.Initialize((int) Context.Setting.Graphic.WindowSize.X, (int) Context.Setting.Graphic.WindowSize.Y, "Alis Game");
            }
            else
            {
                platform.Initialize(800, 600, "Alis Game");
            }


            platform.MakeContextCurrent();

            Gl.Initialize(platform.GetProcAddress);
            if (platform is WebAssemblyPlatform)
            {
                _lastWebGLRestoreSerial = WebAssemblyPlatform.WebGLContextRestoreSerial;
            }

            if (platform is ISwapIntervalPlatform swapIntervalPlatform)
            {
                try
                {
                    // The engine paces frames with its own high-resolution limiter; driver vsync
                    // would otherwise quantize 30/60/120 caps to missed display deadlines.
                    swapIntervalPlatform.SetSwapInterval(0);
                }
                catch (Exception)
                {
                    // A headless or unsupported driver simply keeps its default swap interval.
                }
            }

            if (!string.IsNullOrEmpty(Context.Setting.General.Name))
            {
                platform.SetTitle(Context.Setting.General.Name);
            }
            else
            {
                platform.SetTitle("Alis Game");
            }


            ApplyPlatformWindowIcon(platform, Context.Setting.General.Icon);

            platform.ShowWindow();
            RefreshViewportMetrics();
        }


        /// <summary>
        ///     Ons the start
        /// </summary>
        public override void OnStart()
        {
            _alisBannerBatch.Clear();
        }

        /// <summary>
        ///     Ons the before draw
        /// </summary>
        public override void OnBeforeDraw()
        {
            // Method intentionally left empty.
        }

        /// <summary>
        ///     Ons the draw
        /// </summary>
        public override void OnDraw()
        {
            if (Context.Setting.Graphic.PreviewMode)
            {
                RenderPreview();
                return;
            }

            if (platform is WebAssemblyPlatform browserPlatform)
            {
                if (WebAssemblyPlatform.IsWebGLContextLost)
                {
                    return;
                }

                int restoreSerial = WebAssemblyPlatform.WebGLContextRestoreSerial;
                if (restoreSerial != _lastWebGLRestoreSerial)
                {
                    _lastWebGLRestoreSerial = restoreSerial;
                    browserPlatform.MakeContextCurrent();
                    Gl.Initialize(platform.GetProcAddress);
                    Gl.WebGLMode = true;
                    ApplyViewport();
                    Logger.Info("WebGL context restored; graphics resources will be recreated lazily.");
                }
            }


            bool running = platform.PollEvents();
            if (!running)
            {
                Context.Exit();
            }

            RefreshViewportMetrics();
            UpdatePointerState();
            Context.Modifiers = ReadModifiers();

            DateTime now = DateTime.UtcNow;
            HashSet<ConsoleKey> newKeys = BuildNewKeys();

            ComputePressedKeys(newKeys, currentKeys, _pressedKeysBuffer);
            ComputeHeldKeys(newKeys, currentKeys, _heldKeysBuffer);
            ComputeReleasedKeys(currentKeys, newKeys, _releasedKeysBuffer);

            UpdateKeyTimestamps(_pressedKeysBuffer, _releasedKeysBuffer, now);
            ProcessKeyEventComponents(_pressedKeysBuffer, _heldKeysBuffer, _releasedKeysBuffer, now);

            currentKeys = newKeys;


            RenderScene();
            RenderUiOverlay();
            ProcessFrameCapture();
            ProcessRawRecording();

            // Swap the buffers to display the triangle
            platform.SwapBuffers();
            int glError = glErrorProvider();
            if (glError != 0)
            {
                Logger.Info($"OpenGL error tras flushBuffer: 0x{glError:X}");
            }
        }

        /// <summary>
        ///     Refreshes <see cref="Context.Pointer" /> from the native platform. Pointer coordinates
        ///     use window units with the origin at the top-left corner and the Y axis pointing down.
        /// </summary>
        private KeyModifiers ReadModifiers() => platform is IModifierKeySource source ? source.GetModifiers() : KeyModifiers.None;

        /// <summary>
        /// Updates the pointer state
        /// </summary>
        public void UpdatePointerState()
        {
            if (platform == null)
            {
                return;
            }

            platform.GetMouseState(out int x, out int y, out bool[] buttons);
            float wheel = platform is WebAssemblyPlatform webPlatform ? webPlatform.ConsumeMouseWheel() : platform.GetMouseWheel();
            bool left = buttons != null && buttons.Length > 0 && buttons[0];
            bool right = buttons != null && buttons.Length > 1 && buttons[1];
            bool middle = buttons != null && buttons.Length > 2 && buttons[2];
            int width = platform.GetWindowWidth();
            int height = platform.GetWindowHeight();
            Context.Pointer.Update(x, y, left, right, middle, wheel, width, height);
        }

        /// <summary>
        ///     Renders and clears the immediate-mode UI batch on top of the scene. Uses the
        ///     configured window size as the logical viewport so layout is resolution independent.
        /// </summary>
        private void RenderUiOverlay()
        {
            int width = _viewportMetricsValid ? _windowWidth : FallbackWindowWidth();
            int height = _viewportMetricsValid ? _windowHeight : FallbackWindowHeight();

            if (platform is ITouchControlsPlatform touchPlatform)
            {
                IReadOnlyList<MobileTouchButton> touchButtons = touchPlatform.GetTouchButtons();
                Color fill = new Color(20, 30, 44, 110);
                Color activeFill = new Color(230, 190, 110, 150);
                Color border = new Color(235, 220, 180, 180);
                Color label = new Color(255, 248, 230, 230);
                for (int i = 0; i < touchButtons.Count; i++)
                {
                    MobileTouchButton button = touchButtons[i];
                    Context.Ui.Rect(button.X, button.Y, button.Width, button.Height, button.Active ? activeFill : fill);
                    Context.Ui.Outline(button.X, button.Y, button.Width, button.Height, 2f, border);
                    float scale = Math.Max(1f, Math.Min(button.Width, button.Height) / 24f);
                    Context.Ui.Text(button.Label, button.X + button.Width * 0.5f,
                        button.Y + button.Height * 0.5f - scale * 7f, label, scale, UiTextAlign.Center, false);
                }
            }

            if (Context.Ui.Count == 0)
            {
                return;
            }

            UiRenderer.Render(Context.Ui, width, height);
        }

        /// <summary>
        ///     Gets whether the graphic manager owns a native window able to present the startup splash.
        /// </summary>
        internal virtual bool CanPresentSplash => platform != null && Context != null && !Context.Setting.Graphic.PreviewMode;

        /// <summary>
        ///     Builds the startup splash commands for one frame using the configured colors and duration.
        /// </summary>
        /// <param name="width">Logical viewport width in pixels.</param>
        /// <param name="height">Logical viewport height in pixels.</param>
        /// <param name="elapsedSeconds">Seconds elapsed since the splash started.</param>
        /// <param name="durationSeconds">Configured splash duration in seconds.</param>
        internal void QueueSplashFrame(int width, int height, float elapsedSeconds, float durationSeconds)
        {
            _alisBannerBatch.Clear();
            if (Context == null || Context.Setting == null || !Context.Setting.General.ShowAlisBanner ||
                durationSeconds <= 0f)
            {
                return;
            }

            AlisBanner.Render(_alisBannerBatch, width, height, elapsedSeconds, durationSeconds,
                Context.Setting.General.AlisBannerBackgroundColor,
                Context.Setting.General.AlisBannerForegroundColor);
        }

        /// <summary>
        ///     Presents one splash frame in the native window before the game runtime starts.
        /// </summary>
        /// <param name="elapsedSeconds">Seconds elapsed since the splash started.</param>
        /// <param name="durationSeconds">Configured splash duration in seconds.</param>
        /// <returns>
        ///     True while the window remains open and the frame was presented; false when the window
        ///     closed or no native presentation surface is available.
        /// </returns>
        internal virtual bool PresentSplashFrame(float elapsedSeconds, float durationSeconds)
        {
            if (!CanPresentSplash)
            {
                return false;
            }

            bool running;
            try
            {
                running = platform.PollEvents();
            }
            catch (Exception)
            {
                running = true;
            }

            if (!running)
            {
                Context.Exit();
                return false;
            }

            RefreshViewportMetrics();
            int width = WindowWidth;
            int height = WindowHeight;
            Color background = Context.Setting.General.AlisBannerBackgroundColor;
            try
            {
                Gl.GlClearColor(background.R / 255.0f, background.G / 255.0f, background.B / 255.0f, 1f);
                Gl.GlClear(ClearBufferMasks.ColorBufferBit);
                QueueSplashFrame(width, height, elapsedSeconds, durationSeconds);
                if (_alisBannerBatch.Count > 0)
                {
                    UiRenderer.Render(_alisBannerBatch, width, height);
                }

                platform.SwapBuffers();
            }
            catch (Exception)
            {
                return false;
            }

            return true;
        }

        /// <summary>
        ///     Gets the command batch currently queued for the Alis startup splash.
        /// </summary>
        internal UiBatch AlisBannerBatch => _alisBannerBatch;

        /// <summary>
        ///     Path of a BMP file that receives the next rendered frame (back buffer, captured before
        ///     swapping), or null. Useful for automated visual checks and documentation captures.
        /// </summary>
        public string CaptureFramePath { get; set; }

        /// <summary>Number of frames to wait before capturing <see cref="CaptureFramePath" />.</summary>
        public int CaptureFrameDelay { get; set; }

        /// <summary>When true the game loop exits right after the frame capture completes.</summary>
        public bool ExitAfterCapture { get; set; }

        /// <summary>
        ///     Optional output path (regular file or FIFO) that receives every rendered frame as raw
        ///     bottom-up RGBA pixels. Used by the documentation/trailer capture tooling together with
        ///     an external ffmpeg rawvideo reader.
        /// </summary>
        public string RecordRawPath { get; set; }

        /// <summary>Number of raw frames to record before stopping; zero records until exit.</summary>
        public int RecordFrameLimit { get; set; }

        /// <summary>When true the game loop exits once <see cref="RecordFrameLimit" /> frames are written.</summary>
        public bool ExitAfterRecord { get; set; }

        /// <summary>
        /// The record stream
        /// </summary>
        private FileStream _recordStream;
        /// <summary>
        /// The record pixels
        /// </summary>
        private byte[] _recordPixels;
        /// <summary>
        /// The recorded frames
        /// </summary>
        private int _recordedFrames;
        /// <summary>
        /// The record completed
        /// </summary>
        private bool _recordCompleted;

        /// <summary>
        ///     Captures the current frame to <see cref="RecordRawPath" /> as raw RGBA pixels. The
        ///     stream is opened lazily so a FIFO can be connected to ffmpeg before the first frame.
        /// </summary>
        private void ProcessRawRecording()
        {
            if (string.IsNullOrEmpty(RecordRawPath) || _recordCompleted ||
                (RecordFrameLimit > 0 && _recordedFrames >= RecordFrameLimit))
            {
                return;
            }

            try
            {
                if (_recordStream == null)
                {
                    _recordStream = new FileStream(RecordRawPath, FileMode.Open, FileAccess.Write,
                        FileShare.ReadWrite, 1 << 20, FileOptions.SequentialScan);
                }

                int[] viewport = new int[4];
                Gl.GlGetIntegerv(0x0BA2, viewport);
                int width = viewport[2];
                int height = viewport[3];
                if (width <= 0 || height <= 0)
                {
                    return;
                }

                int byteCount = width * height * 4;
                if (_recordPixels == null || _recordPixels.Length != byteCount)
                {
                    _recordPixels = new byte[byteCount];
                }

                System.Runtime.InteropServices.GCHandle pin = System.Runtime.InteropServices.GCHandle.Alloc(
                    _recordPixels, System.Runtime.InteropServices.GCHandleType.Pinned);
                try
                {
                    Gl.GlReadPixels(0, 0, width, height, PixelFormat.Rgba, PixelType.UnsignedByte, pin.AddrOfPinnedObject());
                }
                finally
                {
                    pin.Free();
                }

                _recordStream.Write(_recordPixels, 0, byteCount);
                _recordedFrames++;
                if (RecordFrameLimit > 0 && _recordedFrames >= RecordFrameLimit)
                {
                    _recordCompleted = true;
                    _recordStream.Flush();
                    _recordStream.Dispose();
                    _recordStream = null;
                    RecordRawPath = null;
                    if (ExitAfterRecord)
                    {
                        Context.Exit();
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.Warning($"Could not record the frame: {ex.Message}");
                _recordCompleted = true;
                try
                {
                    _recordStream?.Dispose();
                }
                catch (Exception)
                {
                    // Ignore cleanup failures after a broken pipe.
                }

                _recordStream = null;
            }
        }

        /// <summary>
        ///     Captures the frame when a capture has been requested and the delay elapsed. The frame is
        ///     read from the OpenGL back buffer and stored as a standard bottom-up 32-bit BMP.
        /// </summary>
        private void ProcessFrameCapture()
        {
            if (string.IsNullOrEmpty(CaptureFramePath))
            {
                return;
            }

            if (CaptureFrameDelay > 0)
            {
                CaptureFrameDelay--;
                return;
            }

            string path = CaptureFramePath;
            CaptureFramePath = null;
            try
            {
                CaptureBackBuffer(path);
            }
            catch (Exception ex)
            {
                Logger.Warning($"Could not capture the frame: {ex.Message}");
            }

            if (ExitAfterCapture)
            {
                ExitAfterCapture = false;
                Context.Exit();
            }
        }

        /// <summary>Reads the current OpenGL back buffer and writes it as a 32-bit BMP file.</summary>
        /// <param name="path">Destination file path.</param>
        public static void CaptureBackBuffer(string path)
        {
            int[] viewport = new int[4];
            Gl.GlGetIntegerv(0x0BA2, viewport); // GL_VIEWPORT
            int x = viewport[0];
            int y = viewport[1];
            int width = viewport[2];
            int height = viewport[3];
            if (width <= 0 || height <= 0)
            {
                return;
            }

            byte[] pixels = new byte[width * height * 4];
            System.Runtime.InteropServices.GCHandle handle = System.Runtime.InteropServices.GCHandle.Alloc(pixels, System.Runtime.InteropServices.GCHandleType.Pinned);
            try
            {
                Gl.GlReadPixels(x, y, width, height, PixelFormat.Rgba, PixelType.UnsignedByte, handle.AddrOfPinnedObject());
            }
            finally
            {
                handle.Free();
            }

            WriteBmp(path, width, height, pixels);
        }

        /// <summary>Writes RGBA pixels (bottom row first) as a 32-bit BI_RGB BMP file.</summary>
        /// <param name="path">Destination file path.</param>
        /// <param name="width">Image width.</param>
        /// <param name="height">Image height.</param>
        /// <param name="rgba">Pixels in RGBA order, bottom row first.</param>
        internal static void WriteBmp(string path, int width, int height, byte[] rgba)
        {
            int pixelSize = width * height * 4;
            using System.IO.FileStream stream = new System.IO.FileStream(path, System.IO.FileMode.Create, System.IO.FileAccess.Write);
            using System.IO.BinaryWriter writer = new System.IO.BinaryWriter(stream);
            writer.Write((byte) 'B');
            writer.Write((byte) 'M');
            writer.Write(54 + pixelSize);
            writer.Write(0);
            writer.Write(54);
            writer.Write(40);
            writer.Write(width);
            writer.Write(height);
            writer.Write((short) 1);
            writer.Write((short) 32);
            writer.Write(0);
            writer.Write(pixelSize);
            writer.Write(2835);
            writer.Write(2835);
            writer.Write(0);
            writer.Write(0);
            for (int i = 0; i < rgba.Length; i += 4)
            {
                writer.Write(rgba[i + 2]);
                writer.Write(rgba[i + 1]);
                writer.Write(rgba[i]);
                writer.Write(rgba[i + 3]);
            }
        }

        /// <summary>
        ///     Renders the preview
        /// </summary>
        internal void RenderPreview()
        {
            RenderScene();
        }

        /// <summary>
        ///     Renders sprites and box colliders for all active cameras.
        /// </summary>
        private void RenderScene()
        {
            float pixelsPerMeter = PixelsPerMeter;
            Setting contextSetting = Context.Setting;
            PhysicSetting physicSettings = contextSetting.Physic;
            Color backgrounColor = contextSetting.Graphic.BackgroundColor;


            // Set the clear color (convert from 0-255 range to 0.0-1.0 range)
            Gl.GlClearColor(backgrounColor.R / 255.0f, backgrounColor.G / 255.0f, backgrounColor.B / 255.0f, backgrounColor.A / 255.0f);

            // Clear the screen
            Gl.GlClear(ClearBufferMasks.ColorBufferBit);

            GameObjectQueryEnumerator.QueryEnumerable spriteGameObjects = Context.SceneManager.CurrentWorld
                .Query<With<Sprite>>()
                .EnumerateWithEntities();

            GameObjectQueryEnumerator.QueryEnumerable boxColliderGameObjects = Context.SceneManager.CurrentWorld
                .Query<With<BoxCollider>>()
                .EnumerateWithEntities();

            WorldEffectsBatch effects = Context.WorldEffects;
            foreach (RefTuple<Camera> camera in Context.SceneManager.CurrentWorld
                         .Query<With<Camera>>()
                         .Enumerate<Camera>())
            {
                RenderBoxColliders(boxColliderGameObjects, physicSettings, camera, pixelsPerMeter);
                RenderSprites(spriteGameObjects, effects, camera, pixelsPerMeter);
            }

            effects.Clear();
        }

        /// <summary>
        ///     Builds the set of currently pressed keys using a manual loop to avoid LINQ allocations.
        /// </summary>
        private HashSet<ConsoleKey> BuildNewKeys()
        {
            HashSet<ConsoleKey> keys = new HashSet<ConsoleKey>();
            for (int i = 0; i < allKeys.Length; i++)
            {
                if (platform.IsKeyDown(allKeys[i]))
                {
                    keys.Add(allKeys[i]);
                }
            }

            return keys;
        }

        /// <summary>
        /// Computes the pressed keys into a reusable destination set.
        /// </summary>
        internal static void ComputePressedKeys(HashSet<ConsoleKey> newKeys, HashSet<ConsoleKey> currentKeys, HashSet<ConsoleKey> result)
        {
            result.Clear();
            result.UnionWith(newKeys);
            result.ExceptWith(currentKeys);
        }

        /// <summary>
        /// Computes the held keys into a reusable destination set.
        /// </summary>
        internal static void ComputeHeldKeys(HashSet<ConsoleKey> newKeys, HashSet<ConsoleKey> currentKeys, HashSet<ConsoleKey> result)
        {
            result.Clear();
            result.UnionWith(newKeys);
            result.IntersectWith(currentKeys);
        }

        /// <summary>
        /// Computes the released keys into a reusable destination set.
        /// </summary>
        internal static void ComputeReleasedKeys(HashSet<ConsoleKey> currentKeys, HashSet<ConsoleKey> newKeys, HashSet<ConsoleKey> result)
        {
            result.Clear();
            result.UnionWith(currentKeys);
            result.ExceptWith(newKeys);
        }

        /// <summary>
        /// Updates the key timestamps using the specified pressed keys
        /// </summary>
        /// <param name="pressedKeys">The pressed keys</param>
        /// <param name="releasedKeys">The released keys</param>
        /// <param name="now">The now</param>
        internal void UpdateKeyTimestamps(HashSet<ConsoleKey> pressedKeys, HashSet<ConsoleKey> releasedKeys, DateTime now)
        {
            foreach (ConsoleKey key in pressedKeys)
            {
                keyDownTimestamps[key] = now;
            }

            foreach (ConsoleKey key in releasedKeys)
            {
                keyDownTimestamps.Remove(key);
            }
        }

        /// <summary>
        /// Processes the key event components using the specified pressed keys
        /// </summary>
        /// <param name="pressedKeys">The pressed keys</param>
        /// <param name="heldKeys">The held keys</param>
        /// <param name="releasedKeys">The released keys</param>
        /// <param name="now">The now</param>
        internal void ProcessKeyEventComponents(HashSet<ConsoleKey> pressedKeys, HashSet<ConsoleKey> heldKeys, HashSet<ConsoleKey> releasedKeys, DateTime now)
        {
            KeyModifiers modifiers = Context.Modifiers;
            foreach (GameObject gameObject in Context.SceneManager.CurrentWorld
                         .Query<With<Info>>()
                         .EnumerateWithEntities())
            {
                foreach (ComponentId component in gameObject.ComponentTypes)
                {
                    Type componentType = component.Type;
                    ProcessKeyEventForComponent(componentType, gameObject, pressedKeys, heldKeys, releasedKeys, now, modifiers);
                }
            }
        }

        /// <summary>
        /// Processes the key event for component using the specified component type
        /// </summary>
        /// <param name="componentType">The component type</param>
        /// <param name="gameObject">The game object</param>
        /// <param name="pressedKeys">The pressed keys</param>
        /// <param name="heldKeys">The held keys</param>
        /// <param name="releasedKeys">The released keys</param>
        /// <param name="now">The now</param>
        internal void ProcessKeyEventForComponent(Type componentType, GameObject gameObject, HashSet<ConsoleKey> pressedKeys, HashSet<ConsoleKey> heldKeys, HashSet<ConsoleKey> releasedKeys, DateTime now, KeyModifiers modifiers = KeyModifiers.None)
        {
            if (typeof(IOnPressKey).IsAssignableFrom(componentType))
            {
                IOnPressKey onPressKey = (IOnPressKey)gameObject.Get(componentType);
                foreach (ConsoleKey k in pressedKeys)
                {
                    onPressKey.OnPressKey(new KeyEventInfo(k, now, TimeSpan.Zero, modifiers));
                }
            }

            if (typeof(IOnHoldKey).IsAssignableFrom(componentType))
            {
                IOnHoldKey onHoldKey = (IOnHoldKey)gameObject.Get(componentType);
                foreach (ConsoleKey k in heldKeys)
                {
                    TimeSpan holdDuration = keyDownTimestamps.TryGetValue(k, out DateTime downTime) ? now - downTime : TimeSpan.Zero;
                    onHoldKey.OnHoldKey(new KeyEventInfo(k, now, holdDuration, modifiers));
                }
            }

            if (typeof(IOnReleaseKey).IsAssignableFrom(componentType))
            {
                IOnReleaseKey onReleaseKey = (IOnReleaseKey)gameObject.Get(componentType);
                foreach (ConsoleKey k in releasedKeys)
                {
                    TimeSpan holdDuration = keyDownTimestamps.TryGetValue(k, out DateTime downTime) ? now - downTime : TimeSpan.Zero;
                    onReleaseKey.OnReleaseKey(new KeyEventInfo(k, now, holdDuration, modifiers));
                }
            }
        }

        /// <summary>
        /// Renders the box colliders using the specified box collider game objects
        /// </summary>
        /// <param name="boxColliderGameObjects">The box collider game objects</param>
        /// <param name="physicSettings">The physic settings</param>
        /// <param name="camera">The camera</param>
        /// <param name="pixelsPerMeter">The pixels per meter</param>
        internal static void RenderBoxColliders(GameObjectQueryEnumerator.QueryEnumerable boxColliderGameObjects, PhysicSetting physicSettings, RefTuple<Camera> camera, float pixelsPerMeter)
        {
            foreach (GameObject boxColliderGameobject in boxColliderGameObjects)
            {
                if (boxColliderGameobject.Has<BoxCollider>())
                {
                    ref BoxCollider boxCollider = ref boxColliderGameobject.Get<BoxCollider>();
                    if (physicSettings.Debug)
                    {
                        boxCollider.Render(boxColliderGameobject, camera.Item1.Value.Position, camera.Item1.Value.Resolution, pixelsPerMeter);
                    }
                }
            }
        }

        /// <summary>
        ///     Reusable buffer holding the sprites of a camera sorted by depth before drawing.
        /// </summary>
        private static readonly List<GameObject> SpriteDrawBuffer = new List<GameObject>();

        /// <summary>Reusable scratch buffer for the stable O(n log n) depth sort.</summary>
        private static readonly List<GameObject> SpriteSortBuffer = new List<GameObject>();

        /// <summary>
        ///     Renders the sprites using the specified sprite game objects.
        ///     Sprites are drawn in ascending <see cref="Sprite.Depth" /> order (painter's algorithm)
        ///     and equal depths keep the query order, so content authored first stays behind.
        /// </summary>
        /// <param name="spriteGameObjects">The sprite game objects</param>
        /// <param name="camera">The camera</param>
        /// <param name="pixelsPerMeter">The pixels per meter</param>
        public static void RenderSprites(GameObjectQueryEnumerator.QueryEnumerable spriteGameObjects, RefTuple<Camera> camera, float pixelsPerMeter)
        {
            RenderSprites(spriteGameObjects, null, camera, pixelsPerMeter);
        }

        /// <summary>
        ///     Renders sprites together with the queued world effects. Sprites with negative depth
        ///     form the background layer (terrain/water); soft shadows are drawn on top of that
        ///     layer and below every foreground sprite, and particles are drawn after the sprites.
        /// </summary>
        /// <param name="spriteGameObjects">Sprite game objects.</param>
        /// <param name="effects">Optional world effects batch; null keeps the plain sprite pass.</param>
        /// <param name="camera">Camera query tuple.</param>
        /// <param name="pixelsPerMeter">Pixels per world unit at zoom 1.</param>
        public static void RenderSprites(GameObjectQueryEnumerator.QueryEnumerable spriteGameObjects, WorldEffectsBatch effects,
            RefTuple<Camera> camera, float pixelsPerMeter)
        {
            SpriteDrawBuffer.Clear();
            foreach (GameObject spriteGameobject in spriteGameObjects)
            {
                if (!spriteGameobject.Has<Sprite>())
                {
                    continue;
                }

                ref Sprite sprite = ref spriteGameobject.Get<Sprite>();
                if (!sprite.Visible)
                {
                    continue;
                }

                if (spriteGameobject.Has<Animator>())
                {
                    ref Animator animator = ref spriteGameobject.Get<Animator>();
                    animator.DrawAnimation(ref sprite);
                }

                SpriteDrawBuffer.Add(spriteGameobject);
            }

            SortSpritesByDepth(SpriteDrawBuffer);

            if (effects == null || effects.Count == 0)
            {
                RenderSpriteRange(0, SpriteDrawBuffer.Count, camera, pixelsPerMeter);
                return;
            }

            int split = 0;
            while (split < SpriteDrawBuffer.Count && SpriteDrawBuffer[split].Get<Sprite>().Depth < 0)
            {
                split++;
            }

            RenderSpriteRange(0, split, camera, pixelsPerMeter);
            Vector2F cameraPosition = camera.Item1.Value.Position;
            Vector2F cameraResolution = camera.Item1.Value.Resolution;
            WorldEffectsRenderer.RenderShadows(effects, cameraPosition, cameraResolution, pixelsPerMeter);
            RenderSpriteRange(split, SpriteDrawBuffer.Count, camera, pixelsPerMeter);
            WorldEffectsRenderer.RenderParticles(effects, cameraPosition, cameraResolution, pixelsPerMeter);
        }

        /// <summary>
        /// Renders the sprite range using the specified start
        /// </summary>
        /// <param name="start">The start</param>
        /// <param name="end">The end</param>
        /// <param name="camera">The camera</param>
        /// <param name="pixelsPerMeter">The pixels per meter</param>
        private static void RenderSpriteRange(int start, int end, RefTuple<Camera> camera, float pixelsPerMeter)
        {
            Vector2F cameraPosition = camera.Item1.Value.Position;
            Vector2F cameraResolution = camera.Item1.Value.Resolution;
            Sprite.BeginRenderPass();
            try
            {
                for (int i = start; i < end; i++)
                {
                    GameObject spriteGameobject = SpriteDrawBuffer[i];
                    ref Sprite sprite = ref spriteGameobject.Get<Sprite>();
                    sprite.Render(spriteGameobject, cameraPosition, cameraResolution, pixelsPerMeter);
                }
            }
            finally
            {
                Sprite.EndRenderPass();
            }
        }

        /// <summary>
        ///     Stable insertion sort of game objects by their sprite depth. Lower depths are drawn
        ///     first (behind) and equal depths keep their relative order.
        /// </summary>
        /// <param name="sprites">The list of game objects holding a sprite component.</param>
        public static void SortSpritesByDepth(List<GameObject> sprites)
        {
            if (sprites == null || sprites.Count < 2)
            {
                return;
            }

            if (sprites.Count <= 32)
            {
                SortSpritesByInsertion(sprites);
                return;
            }

            SortSpritesByMerge(sprites);
        }

        /// <summary>
        /// Sorts the sprites by insertion using the specified sprites
        /// </summary>
        /// <param name="sprites">The sprites</param>
        private static void SortSpritesByInsertion(List<GameObject> sprites)
        {
            int count = sprites.Count;
            for (int i = 1; i < count; i++)
            {
                GameObject current = sprites[i];
                int currentDepth = current.Get<Sprite>().Depth;
                int j = i - 1;
                while (j >= 0 && sprites[j].Get<Sprite>().Depth > currentDepth)
                {
                    sprites[j + 1] = sprites[j];
                    j--;
                }

                sprites[j + 1] = current;
            }
        }

        /// <summary>
        /// Sorts the sprites by merge using the specified sprites
        /// </summary>
        /// <param name="sprites">The sprites</param>
        private static void SortSpritesByMerge(List<GameObject> sprites)
        {
            // Bottom-up stable merge sort keeps equal depths in insertion order while avoiding the
            // quadratic worst case of insertion sort on maps with hundreds of visible sprites.
            int count = sprites.Count;
            while (SpriteSortBuffer.Count < count)
            {
                SpriteSortBuffer.Add(default);
            }

            for (int width = 1; width < count; width <<= 1)
            {
                for (int left = 0; left < count; left += width << 1)
                {
                    int mid = Math.Min(left + width, count);
                    int right = Math.Min(left + (width << 1), count);
                    MergeSpriteRange(sprites, left, mid, right);
                }

                for (int i = 0; i < count; i++)
                {
                    sprites[i] = SpriteSortBuffer[i];
                }
            }
        }

        /// <summary>
        /// Merges the sprite range using the specified sprites
        /// </summary>
        /// <param name="sprites">The sprites</param>
        /// <param name="left">The left</param>
        /// <param name="mid">The mid</param>
        /// <param name="right">The right</param>
        private static void MergeSpriteRange(List<GameObject> sprites, int left, int mid, int right)
        {
            int i = left;
            int j = mid;
            int k = left;
            while (i < mid && j < right)
            {
                if (sprites[j].Get<Sprite>().Depth < sprites[i].Get<Sprite>().Depth)
                {
                    SpriteSortBuffer[k++] = sprites[j++];
                }
                else
                {
                    SpriteSortBuffer[k++] = sprites[i++];
                }
            }

            while (i < mid)
            {
                SpriteSortBuffer[k++] = sprites[i++];
            }

            while (j < right)
            {
                SpriteSortBuffer[k++] = sprites[j++];
            }
        }


        /// <summary>Browser detector kept replaceable so the browser icon path can be unit tested without WebAssembly.</summary>
        private static Func<bool> browserDetector = DetectBrowser;

        /// <summary>
        /// Detects the browser
        /// </summary>
        /// <returns>The bool</returns>
        private static bool DetectBrowser()
        {
#if NET5_0_OR_GREATER
            return OperatingSystem.IsBrowser();
#else
            return false;
#endif
        }

        /// <summary>
        /// Applies the platform window icon using the specified platform
        /// </summary>
        /// <param name="platform">The platform</param>
        /// <param name="iconPath">The icon path</param>
        private static void ApplyPlatformWindowIcon(INativePlatform platform, string iconPath)
        {
            if (string.IsNullOrEmpty(iconPath))
            {
                return;
            }

            bool browser = browserDetector();
            string icon = browser ? Path.GetFileName(iconPath) : AssetRegistry.GetResourcePathByName(iconPath);
            if (browser || icon != null)
            {
                platform.SetWindowIcon(icon);
            }
        }

        /// <summary>
        /// Disposes this instance
        /// </summary>
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        /// <summary>
        /// Disposes the disposing
        /// </summary>
        /// <param name="disposing">The disposing</param>
        protected virtual void Dispose(bool disposing)
        {
            if (disposing)
            {
                platform = null;
            }
        }
    }
}