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

        private sealed class ViewportTestGraphicManager : GraphicManager
        {
            private readonly INativePlatform _platform;

            public ViewportTestGraphicManager(Context context, INativePlatform platform) : base(context)
            {
                _platform = platform;
                typeof(GraphicManager)
                    .GetField("platform", BindingFlags.Instance | BindingFlags.NonPublic)!
                    .SetValue(this, platform);
            }

            public bool RefreshMetrics() => base.RefreshViewportMetrics();

            public void ResizeWindow(int width, int height) => base.ResizeWindow(width, height);
        }

        private sealed class ViewportFakePlatform : INativePlatform
        {
            public int WindowWidth;
            public int WindowHeight;
            public int FramebufferWidth;
            public int FramebufferHeight;
            public readonly List<(int Width, int Height)> SizeRequests = new List<(int, int)>();

            public bool Initialize(int width, int height, string title) => true;
            public bool Initialize(int width, int height, string title, string iconPath) => true;
            public void ShowWindow() { }
            public void HideWindow() { }
            public void SetTitle(string title) { }

            public void SetSize(int width, int height)
            {
                SizeRequests.Add((width, height));
                WindowWidth = width;
                WindowHeight = height;
                FramebufferWidth = width * 2;
                FramebufferHeight = height * 2;
            }

            public void MakeContextCurrent() { }
            public void SwapBuffers() { }
            public bool IsWindowVisible() => true;
            public bool PollEvents() => true;
            public void Cleanup() { }
            public int GetWindowWidth() => WindowWidth;
            public int GetWindowHeight() => WindowHeight;
            public IntPtr GetProcAddress(string procName) => IntPtr.Zero;
            public bool TryGetLastKeyPressed(out ConsoleKey key) { key = default; return false; }
            public bool IsKeyDown(ConsoleKey consoleKey) => false;
            public void SetWindowIcon(string iconPath) { }

            public void GetMouseState(out int x, out int y, out bool[] buttons)
            {
                x = 0;
                y = 0;
                buttons = new bool[5];
            }

            public float GetMouseWheel() => 0f;
            public bool TryGetLastInputCharacters(out string chars) { chars = string.Empty; return false; }
            public int GetWindowPositionX() => 0;
            public int GetWindowPositionY() => 0;

            public void GetWindowMetrics(out int winX, out int winY, out int winW, out int winH, out int fbW, out int fbH)
            {
                winX = 0;
                winY = 0;
                winW = WindowWidth;
                winH = WindowHeight;
                fbW = FramebufferWidth;
                fbH = FramebufferHeight;
            }

            public void GetMousePositionInView(out float x, out float y)
            {
                x = 0f;
                y = 0f;
            }
        }
    }
}
