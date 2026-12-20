// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:GraphicManagerPlatformCoverageTests.cs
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
using System.Runtime.InteropServices;
using Alis.Core.Aspect.Fluent;
using Alis.Core.Aspect.Fluent.Components;
using Alis.Core.Aspect.Logging;
using Alis.Core.Aspect.Logging.Abstractions;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Ecs;
using Alis.Core.Ecs.Components;
using Alis.Core.Ecs.Systems.Configuration;
using Alis.Core.Ecs.Systems.Configuration.General;
using Alis.Core.Ecs.Systems.Configuration.Graphic;
using Alis.Core.Ecs.Systems.Manager.Graphic;
using Alis.Core.Ecs.Systems.Scope;
using Alis.Core.Graphic.OpenGL;
using Alis.Core.Graphic.OpenGL.Delegates;
using Alis.Core.Graphic.OpenGL.Enums;
using Alis.Core.Graphic.Platforms;
using Xunit;

namespace Alis.Test.Core.Ecs.Systems.Manager.Graphic
{
    /// <summary>
    ///     Tests the non-preview initialization and draw lifecycle of <see cref="GraphicManager" />
    ///     using a simple hand-written <see cref="INativePlatform" /> test double.
    /// </summary>
    public class GraphicManagerPlatformCoverageTests : IDisposable
    {
        /// <summary>
        ///     The fake clear color delegate kept alive for native function pointers.
        /// </summary>
        private static readonly ClearColor FakeClearColorDelegate = FakeClearColor;

        /// <summary>
        ///     The fake clear delegate kept alive for native function pointers.
        /// </summary>
        private static readonly Clear FakeClearDelegate = FakeClear;

        /// <summary>
        ///     Verifies that initialization uses the default 800x600 window with default title
        ///     and skips setting an icon when no name or icon is configured.
        /// </summary>
        [Fact]
        public void OnInit_WithDefaultWindowAndNoNameOrIcon_InitializesPlatformWithDefaults()
        {
            FakeNativePlatform platform = new FakeNativePlatform();
            Setting setting = new Setting
            {
                General = new GeneralSetting { Name = null, Icon = null },
                Graphic = new GraphicSetting { PreviewMode = false, WindowSize = default }
            };
            TestGraphicManager manager = new TestGraphicManager(new Context(setting), platform);

            manager.OnInit();

            Assert.Single(platform.Initializations);
            Assert.Equal(800, platform.Initializations[0].Width);
            Assert.Equal(600, platform.Initializations[0].Height);
            Assert.Equal("Alis Game", platform.Initializations[0].Title);
            Assert.Equal("Alis Game", Assert.Single(platform.Titles));
            Assert.Empty(platform.IconPaths);
            Assert.Equal(1, platform.MakeContextCurrentCount);
            Assert.Equal(1, platform.ShowWindowCount);
        }

        /// <summary>
        ///     Verifies that initialization uses custom window dimensions, title and icon when configured.
        /// </summary>
        [Fact]
        public void OnInit_WithCustomWindowNameAndIcon_AppliesConfiguredValues()
        {
            FakeNativePlatform platform = new FakeNativePlatform();
            Setting setting = new Setting
            {
                General = new GeneralSetting { Name = "alis-exec", Icon = "dino_assets.bmp" },
                Graphic = new GraphicSetting { PreviewMode = false, WindowSize = new Vector2F(640, 480) }
            };
            TestGraphicManager manager = new TestGraphicManager(new Context(setting), platform);

            manager.OnInit();

            Assert.Single(platform.Initializations);
            Assert.Equal(640, platform.Initializations[0].Width);
            Assert.Equal(480, platform.Initializations[0].Height);
            Assert.Equal("Alis Game", platform.Initializations[0].Title);
            Assert.Equal("alis-exec", Assert.Single(platform.Titles));
            string iconPath = Assert.Single(platform.IconPaths);
            Assert.False(string.IsNullOrWhiteSpace(iconPath));
            Assert.True(File.Exists(iconPath));
            Assert.Equal(1, platform.MakeContextCurrentCount);
            Assert.Equal(1, platform.ShowWindowCount);
        }

        /// <summary>
        ///     Verifies that the default native platform factory returns a non-null platform instance.
        /// </summary>
        [Fact]
        public void CreateNativePlatform_WhenCalled_ReturnsNonNullPlatform()
        {
            TestGraphicManager manager = new TestGraphicManager(new Context(new Setting()), new FakeNativePlatform());

            INativePlatform platform = manager.InvokeBaseCreateNativePlatform();

            Assert.NotNull(platform);
        }

        /// <summary>
        ///     Verifies that drawing transitions key state across frames and notifies press, hold and release handlers.
        /// </summary>
        [Fact]
        public void OnDraw_AcrossFrames_NotifiesPressHoldReleaseAndSwapsBuffers()
        {
            FakeNativePlatform platform = new FakeNativePlatform { PollResult = true };
            platform.PressedKeys.Add(ConsoleKey.A);
            Setting setting = new Setting
            {
                General = new GeneralSetting { Name = null, Icon = null },
                Graphic = new GraphicSetting { PreviewMode = false, WindowSize = default }
            };
            Context context = new Context(setting);
            Alis.Core.Ecs.Scene scene = new Alis.Core.Ecs.Scene();
            KeySpyComponent spy = new KeySpyComponent();
            GameObject gameObject = scene.Create();
            gameObject.Add(new Info { Name = "player" });
            gameObject.Add(spy);
            context.SceneManager.AddScene(scene);
            context.SceneManager.CurrentWorld = scene;
            TestGraphicManager manager = new TestGraphicManager(context, platform);
            manager.OnInit();
            manager.glErrorProvider = () => 0;

            manager.OnDraw();
            manager.OnDraw();
            platform.PressedKeys.Clear();
            manager.OnDraw();

            Assert.True(context.IsRunning);
            Assert.Equal(3, platform.SwapBuffersCount);
            Assert.Single(spy.PressedKeys);
            Assert.Equal(ConsoleKey.A, spy.PressedKeys[0]);
            Assert.Single(spy.HeldKeys);
            Assert.Equal(ConsoleKey.A, spy.HeldKeys[0]);
            Assert.Single(spy.ReleasedKeys);
            Assert.Equal(ConsoleKey.A, spy.ReleasedKeys[0]);
            Assert.False(manager.keyDownTimestamps.ContainsKey(ConsoleKey.A));
        }

        /// <summary>
        ///     Verifies that a closed window exits the context and that a non-zero OpenGL error is logged.
        /// </summary>
        [Fact]
        public void OnDraw_WhenPollEventsReturnsFalseAndGlErrorOccurs_ExitsContextAndLogsError()
        {
            FakeNativePlatform platform = new FakeNativePlatform { PollResult = false };
            platform.PressedKeys.Add(ConsoleKey.B);
            Setting setting = new Setting
            {
                General = new GeneralSetting { Name = null, Icon = null },
                Graphic = new GraphicSetting { PreviewMode = false, WindowSize = default }
            };
            Context context = new Context(setting);
            Alis.Core.Ecs.Scene scene = new Alis.Core.Ecs.Scene();
            context.SceneManager.AddScene(scene);
            context.SceneManager.CurrentWorld = scene;
            CapturingLogger logger = new CapturingLogger();
            Logger.SetDefaultLogger(logger);
            TestGraphicManager manager = new TestGraphicManager(context, platform);
            manager.OnInit();
            manager.glErrorProvider = () => 0x502;

            manager.OnDraw();

            Assert.False(context.IsRunning);
            Assert.Equal(1, platform.SwapBuffersCount);
            Assert.Contains("OpenGL error tras flushBuffer: 0x502", Assert.Single(logger.InfoMessages));
        }

        /// <summary>
        ///     Resets the static OpenGL delegate resolver and default logger after each test.
        /// </summary>
        public void Dispose()
        {
            Gl.Initialize(null);
            Logger.SetDefaultLogger(null);
        }

        /// <summary>
        ///     The fake clear color command.
        /// </summary>
        private static void FakeClearColor(float red, float green, float blue, float alpha)
        {
        }

        /// <summary>
        ///     The fake clear command.
        /// </summary>
        private static void FakeClear(ClearBufferMasks mask)
        {
        }

        /// <summary>
        ///     Resolves only the OpenGL commands used by the graphic manager draw path.
        /// </summary>
        private static IntPtr FakeProcAddress(string name)
        {
            switch (name)
            {
                case "glClearColor":
                    return Marshal.GetFunctionPointerForDelegate(FakeClearColorDelegate);
                case "glClear":
                    return Marshal.GetFunctionPointerForDelegate(FakeClearDelegate);
                default:
                    return IntPtr.Zero;
            }
        }

        /// <summary>
        ///     A hand-written native platform double recording lifecycle interactions.
        /// </summary>
        private sealed class FakeNativePlatform : INativePlatform
        {
            /// <summary>
            ///     The recorded window initialization requests.
            /// </summary>
            public readonly List<(int Width, int Height, string Title)> Initializations = new List<(int Width, int Height, string Title)>();

            /// <summary>
            ///     The recorded window titles.
            /// </summary>
            public readonly List<string> Titles = new List<string>();

            /// <summary>
            ///     The recorded window icon paths.
            /// </summary>
            public readonly List<string> IconPaths = new List<string>();

            /// <summary>
            ///     The currently pressed keys returned by the fake platform.
            /// </summary>
            public readonly HashSet<ConsoleKey> PressedKeys = new HashSet<ConsoleKey>();

            /// <summary>
            ///     The value returned by PollEvents.
            /// </summary>
            public bool PollResult = true;

            /// <summary>
            ///     The number of ShowWindow calls.
            /// </summary>
            public int ShowWindowCount;

            /// <summary>
            ///     The number of MakeContextCurrent calls.
            /// </summary>
            public int MakeContextCurrentCount;

            /// <summary>
            ///     The number of SwapBuffers calls.
            /// </summary>
            public int SwapBuffersCount;

            /// <summary>
            ///     Records the initialization dimensions and title.
            /// </summary>
            public bool Initialize(int width, int height, string title)
            {
                Initializations.Add((width, height, title));
                return true;
            }

            /// <summary>
            ///     Records the initialization with icon path.
            /// </summary>
            public bool Initialize(int width, int height, string title, string iconPath)
            {
                Initializations.Add((width, height, title));
                IconPaths.Add(iconPath);
                return true;
            }

            /// <summary>
            ///     Records the ShowWindow call.
            /// </summary>
            public void ShowWindow() => ShowWindowCount++;

            /// <summary>
            ///     No-op hide operation.
            /// </summary>
            public void HideWindow()
            {
            }

            /// <summary>
            ///     Records a title change.
            /// </summary>
            public void SetTitle(string title) => Titles.Add(title);

            /// <summary>
            ///     No-op size update.
            /// </summary>
            public void SetSize(int width, int height)
            {
            }

            /// <summary>
            ///     Records the MakeContextCurrent call.
            /// </summary>
            public void MakeContextCurrent() => MakeContextCurrentCount++;

            /// <summary>
            ///     Records the SwapBuffers call.
            /// </summary>
            public void SwapBuffers() => SwapBuffersCount++;

            /// <summary>
            ///     Returns whether the fake window is visible.
            /// </summary>
            public bool IsWindowVisible() => true;

            /// <summary>
            ///     Returns the configured poll result.
            /// </summary>
            public bool PollEvents() => PollResult;

            /// <summary>
            ///     No-op cleanup.
            /// </summary>
            public void Cleanup()
            {
            }

            /// <summary>
            ///     Returns a fixed window width.
            /// </summary>
            public int GetWindowWidth() => 800;

            /// <summary>
            ///     Returns a fixed window height.
            /// </summary>
            public int GetWindowHeight() => 600;

            /// <summary>
            ///     Resolves the OpenGL command pointer for the draw path.
            /// </summary>
            public IntPtr GetProcAddress(string procName) => FakeProcAddress(procName);

            /// <summary>
            ///     Returns no last key.
            /// </summary>
            public bool TryGetLastKeyPressed(out ConsoleKey key)
            {
                key = default;
                return false;
            }

            /// <summary>
            ///     Returns whether the key is in the configured pressed set.
            /// </summary>
            public bool IsKeyDown(ConsoleKey consoleKey) => PressedKeys.Contains(consoleKey);

            /// <summary>
            ///     Records the icon path.
            /// </summary>
            public void SetWindowIcon(string iconPath) => IconPaths.Add(iconPath);

            /// <summary>
            ///     Returns zeroed mouse state.
            /// </summary>
            public void GetMouseState(out int x, out int y, out bool[] buttons)
            {
                x = 0;
                y = 0;
                buttons = new bool[5];
            }

            /// <summary>
            ///     Returns zero mouse wheel delta.
            /// </summary>
            public float GetMouseWheel() => 0f;

            /// <summary>
            ///     Returns no input characters.
            /// </summary>
            public bool TryGetLastInputCharacters(out string chars)
            {
                chars = string.Empty;
                return false;
            }

            /// <summary>
            ///     Returns a fixed X position.
            /// </summary>
            public int GetWindowPositionX() => 0;

            /// <summary>
            ///     Returns a fixed Y position.
            /// </summary>
            public int GetWindowPositionY() => 0;

            /// <summary>
            ///     Returns fixed window metrics.
            /// </summary>
            public void GetWindowMetrics(out int winX, out int winY, out int winW, out int winH, out int fbW, out int fbH)
            {
                winX = 0;
                winY = 0;
                winW = 800;
                winH = 600;
                fbW = 800;
                fbH = 600;
            }

            /// <summary>
            ///     Returns a zero mouse position in view.
            /// </summary>
            public void GetMousePositionInView(out float x, out float y)
            {
                x = 0f;
                y = 0f;
            }
        }

        /// <summary>
        ///     A graphic manager subclass that supplies a fake native platform and exposes the base factory.
        /// </summary>
        private sealed class TestGraphicManager : GraphicManager
        {
            /// <summary>
            ///     The platform supplied to initialization.
            /// </summary>
            private readonly INativePlatform _platform;

            /// <summary>
            ///     Initializes a new manager bound to the specified test platform.
            /// </summary>
            public TestGraphicManager(Context context, INativePlatform platform) : base(context)
            {
                _platform = platform;
            }

            /// <summary>
            ///     Returns the test platform instead of creating a native platform.
            /// </summary>
            protected override INativePlatform CreateNativePlatform() => _platform;

            /// <summary>
            ///     Calls the base native platform factory for coverage of the default path.
            /// </summary>
            public INativePlatform InvokeBaseCreateNativePlatform() => base.CreateNativePlatform();
        }

        /// <summary>
        ///     A key event component recording press, hold and release notifications.
        /// </summary>
        private sealed class KeySpyComponent : IOnPressKey, IOnHoldKey, IOnReleaseKey
        {
            /// <summary>
            ///     The pressed keys received.
            /// </summary>
            public readonly List<ConsoleKey> PressedKeys = new List<ConsoleKey>();

            /// <summary>
            ///     The held keys received.
            /// </summary>
            public readonly List<ConsoleKey> HeldKeys = new List<ConsoleKey>();

            /// <summary>
            ///     The released keys received.
            /// </summary>
            public readonly List<ConsoleKey> ReleasedKeys = new List<ConsoleKey>();

            /// <summary>
            ///     Records a press event.
            /// </summary>
            public void OnPressKey(KeyEventInfo keyEventInfo) => PressedKeys.Add(keyEventInfo.Key);

            /// <summary>
            ///     Records a hold event.
            /// </summary>
            public void OnHoldKey(KeyEventInfo keyEventInfo) => HeldKeys.Add(keyEventInfo.Key);

            /// <summary>
            ///     Records a release event.
            /// </summary>
            public void OnReleaseKey(KeyEventInfo keyEventInfo) => ReleasedKeys.Add(keyEventInfo.Key);
        }

        /// <summary>
        ///     A logger double capturing info messages for verification.
        /// </summary>
        private sealed class CapturingLogger : ILogger
        {
            /// <summary>
            ///     The captured info-level messages.
            /// </summary>
            public readonly List<string> InfoMessages = new List<string>();

            /// <summary>
            ///     Gets the logger name.
            /// </summary>
            public string Name => "Test";

            /// <summary>
            ///     Ignores trace messages.
            /// </summary>
            public void LogTrace(string message)
            {
            }

            /// <summary>
            ///     Ignores debug messages.
            /// </summary>
            public void LogDebug(string message)
            {
            }

            /// <summary>
            ///     Captures info messages.
            /// </summary>
            public void LogInfo(string message) => InfoMessages.Add(message);

            /// <summary>
            ///     Ignores warning messages.
            /// </summary>
            public void LogWarning(string message)
            {
            }

            /// <summary>
            ///     Ignores error messages.
            /// </summary>
            public void LogError(string message)
            {
            }

            /// <summary>
            ///     Ignores error messages with exceptions.
            /// </summary>
            public void LogError(string message, Exception exception)
            {
            }

            /// <summary>
            ///     Ignores critical messages.
            /// </summary>
            public void LogCritical(string message)
            {
            }

            /// <summary>
            ///     Ignores critical messages with exceptions.
            /// </summary>
            public void LogCritical(string message, Exception exception)
            {
            }

            /// <summary>
            ///     Ignores level-based messages.
            /// </summary>
            public void Log(LogLevel level, string message)
            {
            }

            /// <summary>
            ///     Ignores level-based messages with exceptions.
            /// </summary>
            public void Log(LogLevel level, string message, Exception exception)
            {
            }

            /// <summary>
            ///     Ignores structured messages.
            /// </summary>
            public void LogStructured(LogLevel level, string message, IReadOnlyDictionary<string, object> properties)
            {
            }

            /// <summary>
            ///     Ignores correlation ID changes.
            /// </summary>
            public void SetCorrelationId(string correlationId)
            {
            }

            /// <summary>
            ///     Returns no correlation ID.
            /// </summary>
            public string GetCorrelationId() => null;

            /// <summary>
            ///     Returns a no-op scope handle.
            /// </summary>
            public IDisposable BeginScope(object scope) => new NoOpDisposable();

            /// <summary>
            ///     Reports all levels enabled.
            /// </summary>
            public bool IsEnabled(LogLevel level) => true;
        }

        /// <summary>
        ///     A disposable scope handle that does nothing.
        /// </summary>
        private sealed class NoOpDisposable : IDisposable
        {
            /// <summary>
            ///     Does nothing on dispose.
            /// </summary>
            public void Dispose()
            {
            }
        }
    }
}
