//  --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:GraphicManagerPointerTests.cs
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
using Alis.Core.Ecs.Systems.Configuration;
using Alis.Core.Ecs.Systems.Manager.Graphic;
using Alis.Core.Ecs.Systems.Scope;
using Alis.Core.Graphic.Platforms;
using Xunit;

namespace Alis.Test.Core.Ecs.Systems.Manager.Graphic
{
    /// <summary>
    ///     Tests that <see cref="GraphicManager" /> refreshes the shared pointer state from the
    ///     native platform using the engine convention (top-left origin, Y pointing down).
    /// </summary>
    public class GraphicManagerPointerTests
    {
        /// <summary>
        ///     Verifies that UpdatePointerState copies position, buttons, wheel and viewport into Context.Pointer.
        /// </summary>
        [Fact]
        public void ShouldPopulateContextPointerWhenPlatformReportsMouseData()
        {
            PointerFakePlatform platform = new PointerFakePlatform
            {
                MouseX = 320,
                MouseY = 180,
                LeftButton = true,
                MiddleButton = true,
                Wheel = 2.5f,
                WindowWidth = 1280,
                WindowHeight = 720
            };
            Context context = new Context(new Setting());
            PointerTestGraphicManager manager = new PointerTestGraphicManager(context, platform);

            manager.InvokeUpdatePointerState();

            Assert.True(context.Pointer.HasData);
            Assert.Equal(320f, context.Pointer.X);
            Assert.Equal(180f, context.Pointer.Y);
            Assert.True(context.Pointer.Left);
            Assert.False(context.Pointer.Right);
            Assert.True(context.Pointer.Middle);
            Assert.True(context.Pointer.LeftPressed);
            Assert.True(context.Pointer.MiddlePressed);
            Assert.Equal(2.5f, context.Pointer.Wheel);
            Assert.Equal(1280, context.Pointer.ViewportWidth);
            Assert.Equal(720, context.Pointer.ViewportHeight);
            Assert.Equal(0.25f, context.Pointer.NormalizedX, 4);
            Assert.Equal(0.25f, context.Pointer.NormalizedY, 4);
        }

        /// <summary>
        ///     Verifies that consecutive refreshes compute movement deltas and button release edges.
        /// </summary>
        [Fact]
        public void ShouldComputeMovementAndReleaseEdgesAcrossRefreshFrames()
        {
            PointerFakePlatform platform = new PointerFakePlatform
            {
                MouseX = 100,
                MouseY = 100,
                LeftButton = true,
                WindowWidth = 800,
                WindowHeight = 600
            };
            Context context = new Context(new Setting());
            PointerTestGraphicManager manager = new PointerTestGraphicManager(context, platform);
            manager.InvokeUpdatePointerState();

            platform.MouseX = 140;
            platform.MouseY = 80;
            platform.LeftButton = false;
            platform.Wheel = -1f;
            manager.InvokeUpdatePointerState();

            Assert.Equal(40f, context.Pointer.DeltaX);
            Assert.Equal(-20f, context.Pointer.DeltaY);
            Assert.True(context.Pointer.LeftReleased);
            Assert.False(context.Pointer.LeftPressed);
            Assert.False(context.Pointer.Left);
            Assert.Equal(-1f, context.Pointer.Wheel);
        }

        /// <summary>
        ///     Verifies that the refresh is a no-op when no platform has been initialized yet.
        /// </summary>
        [Fact]
        public void ShouldDoNothingWhenPlatformIsNull()
        {
            Context context = new Context(new Setting());
            PointerTestGraphicManager manager = new PointerTestGraphicManager(context, null);

            manager.InvokeUpdatePointerState();

            Assert.False(context.Pointer.HasData);
        }

        /// <summary>
        ///     Graphic manager exposing the internal pointer refresh with an injected platform.
        /// </summary>
        private sealed class PointerTestGraphicManager : GraphicManager
        {
            /// <summary>The platform injected by the test, or null to simulate an uninitialized manager.</summary>
            private readonly INativePlatform _platform;

            /// <summary>Initializes the manager with the given context and platform.</summary>
            /// <param name="context">The game context.</param>
            /// <param name="platform">The platform double, or null.</param>
            public PointerTestGraphicManager(Context context, INativePlatform platform) : base(context)
            {
                _platform = platform;
            }

            /// <summary>Returns the test platform or null when none was provided.</summary>
            /// <returns>The injected platform.</returns>
            protected override INativePlatform CreateNativePlatform() => _platform;

            /// <summary>Initializes the manager when a platform was provided and then refreshes the pointer.</summary>
            public void InvokeUpdatePointerState()
            {
                if (_platform != null)
                {
                    // OnInit would create a real window through the platform, so the private field is
                    // populated by the base class only when the platform factory is used. Set it via reflection.
                    typeof(GraphicManager)
                        .GetField("platform", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
                        .SetValue(this, _platform);
                }

                base.UpdatePointerState();
            }
        }

        /// <summary>
        ///     Minimal <see cref="INativePlatform" /> double that reports scripted pointer values.
        /// </summary>
        private sealed class PointerFakePlatform : INativePlatform
        {
            /// <summary>Scripted mouse X coordinate.</summary>
            public int MouseX;

            /// <summary>Scripted mouse Y coordinate.</summary>
            public int MouseY;

            /// <summary>Scripted left button state.</summary>
            public bool LeftButton;

            /// <summary>Scripted right button state.</summary>
            public bool RightButton;

            /// <summary>Scripted middle button state.</summary>
            public bool MiddleButton;

            /// <summary>Scripted wheel value.</summary>
            public float Wheel;

            /// <summary>Scripted window width.</summary>
            public int WindowWidth = 800;

            /// <summary>Scripted window height.</summary>
            public int WindowHeight = 600;

            /// <inheritdoc />
            public bool Initialize(int width, int height, string title) => true;

            /// <inheritdoc />
            public bool Initialize(int width, int height, string title, string iconPath) => true;

            /// <inheritdoc />
            public void ShowWindow()
            {
            }

            /// <inheritdoc />
            public void HideWindow()
            {
            }

            /// <inheritdoc />
            public void SetTitle(string title)
            {
            }

            /// <inheritdoc />
            public void SetSize(int width, int height)
            {
            }

            /// <inheritdoc />
            public void MakeContextCurrent()
            {
            }

            /// <inheritdoc />
            public void SwapBuffers()
            {
            }

            /// <inheritdoc />
            public bool IsWindowVisible() => true;

            /// <inheritdoc />
            public bool PollEvents() => true;

            /// <inheritdoc />
            public void Cleanup()
            {
            }

            /// <inheritdoc />
            public int GetWindowWidth() => WindowWidth;

            /// <inheritdoc />
            public int GetWindowHeight() => WindowHeight;

            /// <inheritdoc />
            public IntPtr GetProcAddress(string procName) => IntPtr.Zero;

            /// <inheritdoc />
            public bool TryGetLastKeyPressed(out ConsoleKey key)
            {
                key = default;
                return false;
            }

            /// <inheritdoc />
            public bool IsKeyDown(ConsoleKey consoleKey) => false;

            /// <inheritdoc />
            public void SetWindowIcon(string iconPath)
            {
            }

            /// <inheritdoc />
            public void GetMouseState(out int x, out int y, out bool[] buttons)
            {
                buttons = new[] { LeftButton, RightButton, MiddleButton, false, false };
                GetMouseState(out x, out y, buttons.AsSpan());
            }

            /// <inheritdoc />
            public void GetMouseState(out int x, out int y, Span<bool> buttons)
            {
                x = MouseX;
                y = MouseY;
                if (buttons.Length > 0)
                {
                    buttons[0] = LeftButton;
                }

                if (buttons.Length > 1)
                {
                    buttons[1] = RightButton;
                }

                if (buttons.Length > 2)
                {
                    buttons[2] = MiddleButton;
                }
            }

            /// <inheritdoc />
            public float GetMouseWheel() => Wheel;

            /// <inheritdoc />
            public bool TryGetLastInputCharacters(out string chars)
            {
                chars = string.Empty;
                return false;
            }

            /// <inheritdoc />
            public int GetWindowPositionX() => 0;

            /// <inheritdoc />
            public int GetWindowPositionY() => 0;

            /// <inheritdoc />
            public void GetWindowMetrics(out int winX, out int winY, out int winW, out int winH, out int fbW, out int fbH)
            {
                winX = 0;
                winY = 0;
                winW = WindowWidth;
                winH = WindowHeight;
                fbW = WindowWidth;
                fbH = WindowHeight;
            }

            /// <inheritdoc />
            public void GetMousePositionInView(out float x, out float y)
            {
                x = MouseX;
                y = MouseY;
            }
        }
    }
}
