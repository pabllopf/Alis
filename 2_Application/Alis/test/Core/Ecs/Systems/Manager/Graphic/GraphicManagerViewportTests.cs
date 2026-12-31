//  --------------------------------------------------------------------------
//  File:GraphicManagerViewportTests.cs
//  Tests for dynamic window/framebuffer metrics and runtime window resizing
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Reflection;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Ecs.Systems.Configuration;
using Alis.Core.Ecs.Systems.Manager.Graphic;
using Alis.Core.Ecs.Systems.Scope;
using Alis.Core.Graphic.Platforms;
using Xunit;

namespace Alis.Test.Core.Ecs.Systems.Manager.Graphic
{
    /// <summary>Tests the resolution-independent viewport tracking added to <see cref="GraphicManager"/>.</summary>
    public class GraphicManagerViewportTests
    {
        /// <summary>Refreshing metrics updates logical/framebuffer sizes and only bumps the serial on changes.</summary>
        [Fact]
        public void ShouldTrackWindowAndFramebufferMetricsWhenTheyChange()
        {
            ViewportFakePlatform platform = new ViewportFakePlatform
            {
                WindowWidth = 1600,
                WindowHeight = 900,
                FramebufferWidth = 3200,
                FramebufferHeight = 1800
            };
            Context context = new Context(new Setting());
            ViewportTestGraphicManager manager = new ViewportTestGraphicManager(context, platform);

            Assert.True(manager.RefreshMetrics());
            Assert.Equal(1600, manager.WindowWidth);
            Assert.Equal(900, manager.WindowHeight);
            Assert.Equal(3200, manager.FramebufferWidth);
            Assert.Equal(1800, manager.FramebufferHeight);
            Assert.Equal(1, manager.ViewportChangeSerial);
            Assert.Equal(1600f, context.Setting.Graphic.WindowSize.X);
            Assert.Equal(900f, context.Setting.Graphic.WindowSize.Y);

            Assert.False(manager.RefreshMetrics());
            Assert.Equal(1, manager.ViewportChangeSerial);

            platform.WindowWidth = 1024;
            platform.WindowHeight = 768;
            platform.FramebufferWidth = 2048;
            platform.FramebufferHeight = 1536;
            Assert.True(manager.RefreshMetrics());
            Assert.Equal(1024, manager.WindowWidth);
            Assert.Equal(768, manager.WindowHeight);
            Assert.Equal(2048, manager.FramebufferWidth);
            Assert.Equal(1536, manager.FramebufferHeight);
            Assert.Equal(2, manager.ViewportChangeSerial);
        }

        /// <summary>ResizeWindow clamps to sane bounds, calls native SetSize and refreshes metrics.</summary>
        [Fact]
        public void ShouldResizeNativeWindowAndClampInvalidSizes()
        {
            ViewportFakePlatform platform = new ViewportFakePlatform
            {
                WindowWidth = 1280,
                WindowHeight = 720,
                FramebufferWidth = 2560,
                FramebufferHeight = 1440
            };
            Context context = new Context(new Setting());
            ViewportTestGraphicManager manager = new ViewportTestGraphicManager(context, platform);
            manager.RefreshMetrics();
            Assert.Equal(1, manager.ViewportChangeSerial);

            manager.ResizeWindow(1600, 900);
            Assert.Single(platform.SizeRequests);
            Assert.Equal((1600, 900), platform.SizeRequests[0]);
            Assert.Equal(1600, manager.WindowWidth);
            Assert.Equal(900, manager.WindowHeight);
            Assert.Equal(3200, manager.FramebufferWidth);
            Assert.Equal(1800, manager.FramebufferHeight);
            Assert.Equal(2, manager.ViewportChangeSerial);

            manager.ResizeWindow(10, 10);
            Assert.Equal((320, 240), platform.SizeRequests[1]);
            Assert.Equal(320, manager.WindowWidth);
            Assert.Equal(240, manager.WindowHeight);
            Assert.Equal(640, manager.FramebufferWidth);
            Assert.Equal(480, manager.FramebufferHeight);

            // Requesting the already active size is a no-op.
            manager.ResizeWindow(320, 240);
            Assert.Equal(2, platform.SizeRequests.Count);
        }

        /// <summary>Missing metrics fall back to the configured window size without throwing.</summary>
        [Fact]
        public void ShouldFallbackToConfiguredWindowSizeWhenMetricsAreUnavailable()
        {
            ViewportFakePlatform platform = new ViewportFakePlatform
            {
                WindowWidth = 0,
                WindowHeight = 0,
                FramebufferWidth = 0,
                FramebufferHeight = 0
            };
            Setting setting = new Setting
            {
                Graphic = new Alis.Core.Ecs.Systems.Configuration.Graphic.GraphicSetting { WindowSize = new Vector2F(1280, 720) }
            };
            Context context = new Context(setting);
            ViewportTestGraphicManager manager = new ViewportTestGraphicManager(context, platform);

            Assert.True(manager.RefreshMetrics());
            Assert.Equal(1280, manager.WindowWidth);
            Assert.Equal(720, manager.WindowHeight);
            Assert.Equal(1280, manager.FramebufferWidth);
            Assert.Equal(720, manager.FramebufferHeight);
        }

        /// <summary>
        /// The viewport test graphic manager class
        /// </summary>
        /// <seealso cref="GraphicManager"/>
        private sealed class ViewportTestGraphicManager : GraphicManager
        {
            /// <summary>
            /// The platform
            /// </summary>
            private readonly INativePlatform _platform;

            /// <summary>
            /// Initializes a new instance of the <see cref="ViewportTestGraphicManager"/> class
            /// </summary>
            /// <param name="context">The context</param>
            /// <param name="platform">The platform</param>
            public ViewportTestGraphicManager(Context context, INativePlatform platform) : base(context)
            {
                _platform = platform;
                typeof(GraphicManager)
                    .GetField("platform", BindingFlags.Instance | BindingFlags.NonPublic)!
                    .SetValue(this, platform);
            }

            /// <summary>
            /// Refreshes the metrics
            /// </summary>
            /// <returns>The bool</returns>
            public bool RefreshMetrics() => base.RefreshViewportMetrics();

            /// <summary>
            /// Resizes the window using the specified width
            /// </summary>
            /// <param name="width">The width</param>
            /// <param name="height">The height</param>
            public new void ResizeWindow(int width, int height) => base.ResizeWindow(width, height);
        }

        /// <summary>
        /// The viewport fake platform class
        /// </summary>
        /// <seealso cref="INativePlatform"/>
        private sealed class ViewportFakePlatform : INativePlatform
        {
            /// <summary>
            /// The window width
            /// </summary>
            public int WindowWidth;
            /// <summary>
            /// The window height
            /// </summary>
            public int WindowHeight;
            /// <summary>
            /// The framebuffer width
            /// </summary>
            public int FramebufferWidth;
            /// <summary>
            /// The framebuffer height
            /// </summary>
            public int FramebufferHeight;
            /// <summary>
            /// The list
            /// </summary>
            public readonly List<(int Width, int Height)> SizeRequests = new List<(int, int)>();

            /// <summary>
            /// Initializes the width
            /// </summary>
            /// <param name="width">The width</param>
            /// <param name="height">The height</param>
            /// <param name="title">The title</param>
            /// <returns>The bool</returns>
            public bool Initialize(int width, int height, string title) => true;
            /// <summary>
            /// Initializes the width
            /// </summary>
            /// <param name="width">The width</param>
            /// <param name="height">The height</param>
            /// <param name="title">The title</param>
            /// <param name="iconPath">The icon path</param>
            /// <returns>The bool</returns>
            public bool Initialize(int width, int height, string title, string iconPath) => true;
            /// <summary>
            /// Shows the window
            /// </summary>
            public void ShowWindow() { }
            /// <summary>
            /// Hides the window
            /// </summary>
            public void HideWindow() { }
            /// <summary>
            /// Sets the title using the specified title
            /// </summary>
            /// <param name="title">The title</param>
            public void SetTitle(string title) { }

            /// <summary>
            /// Sets the size using the specified width
            /// </summary>
            /// <param name="width">The width</param>
            /// <param name="height">The height</param>
            public void SetSize(int width, int height)
            {
                SizeRequests.Add((width, height));
                WindowWidth = width;
                WindowHeight = height;
                FramebufferWidth = width * 2;
                FramebufferHeight = height * 2;
            }

            /// <summary>
            /// Makes the context current
            /// </summary>
            public void MakeContextCurrent() { }
            /// <summary>
            /// Swaps the buffers
            /// </summary>
            public void SwapBuffers() { }
            /// <summary>
            /// Ises the window visible
            /// </summary>
            /// <returns>The bool</returns>
            public bool IsWindowVisible() => true;
            /// <summary>
            /// Polls the events
            /// </summary>
            /// <returns>The bool</returns>
            public bool PollEvents() => true;
            /// <summary>
            /// Cleanups this instance
            /// </summary>
            public void Cleanup() { }
            /// <summary>
            /// Gets the window width
            /// </summary>
            /// <returns>The int</returns>
            public int GetWindowWidth() => WindowWidth;
            /// <summary>
            /// Gets the window height
            /// </summary>
            /// <returns>The int</returns>
            public int GetWindowHeight() => WindowHeight;
            /// <summary>
            /// Gets the proc address using the specified proc name
            /// </summary>
            /// <param name="procName">The proc name</param>
            /// <returns>The int ptr</returns>
            public IntPtr GetProcAddress(string procName) => IntPtr.Zero;
            /// <summary>
            /// Tries the get last key pressed using the specified key
            /// </summary>
            /// <param name="key">The key</param>
            /// <returns>The bool</returns>
            public bool TryGetLastKeyPressed(out ConsoleKey key) { key = default; return false; }
            /// <summary>
            /// Ises the key down using the specified console key
            /// </summary>
            /// <param name="consoleKey">The console key</param>
            /// <returns>The bool</returns>
            public bool IsKeyDown(ConsoleKey consoleKey) => false;
            /// <summary>
            /// Sets the window icon using the specified icon path
            /// </summary>
            /// <param name="iconPath">The icon path</param>
            public void SetWindowIcon(string iconPath) { }

            /// <summary>
            /// Gets the mouse state using the specified x
            /// </summary>
            /// <param name="x">The </param>
            /// <param name="y">The </param>
            /// <param name="buttons">The buttons</param>
            public void GetMouseState(out int x, out int y, out bool[] buttons)
            {
                x = 0;
                y = 0;
                buttons = new bool[5];
            }

            /// <summary>
            /// Gets the mouse wheel
            /// </summary>
            /// <returns>The float</returns>
            public float GetMouseWheel() => 0f;
            /// <summary>
            /// Tries the get last input characters using the specified chars
            /// </summary>
            /// <param name="chars">The chars</param>
            /// <returns>The bool</returns>
            public bool TryGetLastInputCharacters(out string chars) { chars = string.Empty; return false; }
            /// <summary>
            /// Gets the window position x
            /// </summary>
            /// <returns>The int</returns>
            public int GetWindowPositionX() => 0;
            /// <summary>
            /// Gets the window position y
            /// </summary>
            /// <returns>The int</returns>
            public int GetWindowPositionY() => 0;

            /// <summary>
            /// Gets the window metrics using the specified win x
            /// </summary>
            /// <param name="winX">The win</param>
            /// <param name="winY">The win</param>
            /// <param name="winW">The win</param>
            /// <param name="winH">The win</param>
            /// <param name="fbW">The fb</param>
            /// <param name="fbH">The fb</param>
            public void GetWindowMetrics(out int winX, out int winY, out int winW, out int winH, out int fbW, out int fbH)
            {
                winX = 0;
                winY = 0;
                winW = WindowWidth;
                winH = WindowHeight;
                fbW = FramebufferWidth;
                fbH = FramebufferHeight;
            }

            /// <summary>
            /// Gets the mouse position in view using the specified x
            /// </summary>
            /// <param name="x">The </param>
            /// <param name="y">The </param>
            public void GetMousePositionInView(out float x, out float y)
            {
                x = 0f;
                y = 0f;
            }
        }
    }
}
