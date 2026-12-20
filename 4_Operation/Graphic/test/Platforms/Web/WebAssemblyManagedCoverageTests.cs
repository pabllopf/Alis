// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:WebAssemblyManagedCoverageTests.cs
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
using Alis.Core.Graphic.Platforms.Web;
using Xunit;

namespace Alis.Core.Graphic.Test.Platforms.Web
{
    /// <summary>
    ///     Covers the managed surface of the WebAssembly wrappers by injecting
    ///     already-initialized dependencies through internal test seams.
    /// </summary>
    public class WebAssemblyManagedCoverageTests
    {
        /// <summary>
        /// Creates the context using the specified platform
        /// </summary>
        /// <param name="platform">The platform</param>
        /// <param name="inputManager">The input manager</param>
        /// <param name="inputContext">The input context</param>
        /// <param name="displayManager">The display manager</param>
        /// <returns>The web assembly game context</returns>
        private static WebAssemblyGameContext CreateContext(
            out WebAssemblyPlatform platform,
            out WebAssemblyInputManager inputManager,
            out WebAssemblyInputContext inputContext,
            out WebAssemblyDisplayManager displayManager)
        {
            platform = new WebAssemblyPlatform();
            inputManager = new WebAssemblyInputManager(platform);
            inputContext = new WebAssemblyInputContext(platform);
            displayManager = new WebAssemblyDisplayManager(platform);
            return new WebAssemblyGameContext(platform, inputManager, inputContext, displayManager, new WebAssemblyConfiguration());
        }

        /// <summary>
        /// Tests that game context managed members are covered
        /// </summary>
        [Fact]
        public void GameContextManagedMembers_AreCovered()
        {
            WebAssemblyGameContext context = CreateContext(out WebAssemblyPlatform platform, out WebAssemblyInputManager inputManager, out WebAssemblyInputContext inputContext, out WebAssemblyDisplayManager displayManager);

            Assert.Same(platform, context.Platform);
            Assert.Same(inputManager, context.InputManager);
            Assert.Same(inputContext, context.InputContext);
            Assert.Same(displayManager, context.DisplayManager);
            Assert.NotNull(context.Configuration);
            Assert.False(context.IsRunning);

            context.RegisterAction("jump", ConsoleKey.Spacebar);
            context.RegisterAction("move", new[] { ConsoleKey.W, ConsoleKey.A });

            platform.OnKeyDown(32, 0);
            platform.OnKeyDown(87, 0);
            platform.OnKeyDown(87, 0);
            platform._keyStates.Remove(ConsoleKey.W);
            platform.OnKeyDown(87, 0);
            platform.OnKeyDown(68, 0);
            platform.OnCharInput('x');
            platform.OnMouseMove(1, 2, 3, 4);
            platform.OnMouseDown(0, 1, 2, 3, 4);
            platform.OnMouseUp(-1, 1, 2, 3, 4);
            platform.OnMouseWheel(0, 5);
            inputManager.Update();
            platform.OnGamepadConnect(0);
            platform._gamepadStates[0].Connected = true;

            Assert.True(context.IsActionActive("jump"));
            Assert.True(context.IsActionJustPressed("jump"));
            Assert.Equal(800, context.GetWidth());
            Assert.Equal(600, context.GetHeight());
            Assert.InRange(context.GetAspectRatio(), 1.32f, 1.34f);

            context.GetMousePosition(out int mouseX, out int mouseY);
            Assert.Equal(3, mouseX);
            Assert.Equal(4, mouseY);
            Assert.True(context.IsMouseButtonDown(0));
            Assert.Equal(5f, context.GetMouseWheelDelta());
            Assert.True(context.IsKeyDown(ConsoleKey.W));
            Assert.True(context.TryGetKeyPressed(out _));
            Assert.True(context.TryGetInputText(out string text));
            Assert.Contains("x", text);
            Assert.Single(context.GetConnectedGamepadIndices());
            Assert.True(context.TryGetGamepadState(0, out GamepadInputState state));
            Assert.NotNull(state);

            context.Stop();
            Assert.False(context.IsRunning);
            Record.Exception(() => WebAssemblyGameContext.ShowAlert("test"));
            context.Dispose();

            WebAssemblyGameContext nullContext = new WebAssemblyGameContext(null, null, null, null, new WebAssemblyConfiguration());
            nullContext.Dispose();
            nullContext.Dispose();
        }

        /// <summary>
        /// Tests that integration managed members are covered
        /// </summary>
        [Fact]
        public void IntegrationManagedMembers_AreCovered()
        {
            WebAssemblyGameContext context = CreateContext(out WebAssemblyPlatform platform, out _, out _, out _);
            InputManager input = new InputManager(context);
            DisplayManager display = new DisplayManager(context);
            MultiplatformGameEngine engine = new MultiplatformGameEngine(context, input, display);

            Assert.Same(context, engine.GameContext);
            Assert.Same(input, engine.Input);
            Assert.Same(display, engine.Display);
            Assert.Equal(800, display.GetWidth());
            Assert.Equal(600, display.GetHeight());

            Assert.False(input.GetMovementInput(out float x, out float y));
            platform.OnKeyDown(87, 0);
            platform.OnKeyDown(87, 0);
            platform._keyStates.Remove(ConsoleKey.W);
            platform.OnKeyDown(87, 0);
            platform.OnKeyDown(68, 0);
            Assert.True(input.GetMovementInput(out x, out y));
            Assert.True(x > 0);
            Assert.True(y > 0);

            platform.OnKeyDown(83, 0);
            platform.OnKeyDown(65, 0);
            input.GetMovementInput(out _, out _);
            platform.OnKeyUp(83, 0);
            platform.OnKeyUp(65, 0);

            GamepadState gamepad = new GamepadState { Connected = true, LeftStickX = 0.5f, LeftStickY = 0.5f };
            platform._gamepadStates[0] = gamepad;
            Assert.True(input.GetMovementInput(out x, out y));

            platform.OnKeyDown(32, 0);
            Assert.True(input.IsJumpPressed());
            gamepad.Buttons[0] = true;
            platform.OnKeyUp(32, 0);
            Assert.True(input.IsJumpPressed());

            platform.OnKeyDown(69, 0);
            Assert.True(input.IsAttackPressed());
            gamepad.Buttons[2] = true;
            Assert.True(input.IsAttackPressed());

            gamepad.RightStickX = 1f;
            gamepad.RightStickY = 0.5f;
            input.GetCameraInput(out float pitch, out float yaw);
            Assert.InRange(pitch, 44f, 46f);
            Assert.InRange(yaw, 89f, 91f);

            platform._gamepadStates.Clear();
            platform.OnKeyUp(69, 0);
            input.GetCameraInput(out pitch, out yaw);
            Assert.Equal(0f, pitch);
            Assert.Equal(0f, yaw);
            Assert.False(input.IsJumpPressed());
            Assert.False(input.IsAttackPressed());

            engine.Dispose();
            engine.Dispose();
            Assert.False(context.IsRunning);

            MultiplatformGameEngine nullEngine = new MultiplatformGameEngine(null, null, null);
            nullEngine.Dispose();
        }
    }
}
