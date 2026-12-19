// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:GlfwNativeJoystickTests.cs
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

using System.IO;
using Alis.Extension.Graphic.Glfw.Enums;
using Xunit;

namespace Alis.Extension.Graphic.Glfw.Test
{
    /// <summary>
    ///     Tests the joystick wrapper conversions in <see cref="GlfwNative" /> with the synthetic device exposed by the
    ///     test native shim. The shim only answers for the dedicated synthetic joystick id and forwards every other id to
    ///     the bundled GLFW library, so the tests do not depend on physical controller hardware.
    /// </summary>
    public class GlfwNativeJoystickTests
    {
        /// <summary>
        ///     The synthetic joystick id handled by the test native shim.
        /// </summary>
        private const int SyntheticJoystickId = 42;

        /// <summary>
        ///     The marker file created by the test build when the joystick shim is available.
        /// </summary>
        private const string ShimMarkerFileName = "glfw-joystick-shim.enabled";

        /// <summary>
        ///     Determines whether the joystick shim was built for this test run.
        /// </summary>
        private static bool IsShimAvailable =>
            File.Exists(Path.Combine(System.AppContext.BaseDirectory, ShimMarkerFileName));

        /// <summary>
        ///     Tests that two hats from the native array are combined into the returned bitmask.
        /// </summary>
        [Fact]
        public void GetJoystickHats_WhenSyntheticDeviceHasTwoHats_MergesHatFlags()
        {
            if (!GlfwTestBootstrap.Ready || !IsShimAvailable)
            {
                return;
            }

            // Act
            Hats hats = GlfwNative.GetJoystickHats(SyntheticJoystickId);

            // Assert
            Assert.Equal(Hats.Up | Hats.Left, hats);
        }

        /// <summary>
        ///     Tests that a non-null native GUID pointer is decoded into a managed string.
        /// </summary>
        [Fact]
        public void GetJoystickGuid_WhenSyntheticDevicePresent_ReturnsNativeGuid()
        {
            if (!GlfwTestBootstrap.Ready || !IsShimAvailable)
            {
                return;
            }

            // Act
            string guid = GlfwNative.GetJoystickGuid(SyntheticJoystickId);

            // Assert
            Assert.Equal("03000000010000000000000000000000", guid);
        }

        /// <summary>
        ///     Tests that a non-null native gamepad name pointer is decoded into a managed string.
        /// </summary>
        [Fact]
        public void GetGamepadName_WhenSyntheticGamepadPresent_ReturnsNativeName()
        {
            if (!GlfwTestBootstrap.Ready || !IsShimAvailable)
            {
                return;
            }

            // Act
            string name = GlfwNative.GetGamepadName(SyntheticJoystickId);

            // Assert
            Assert.Equal("Alis Synthetic Gamepad", name);
        }

        /// <summary>
        ///     Tests that the native axis buffer is copied into the managed array.
        /// </summary>
        [Fact]
        public void GetJoystickAxes_WhenSyntheticDeviceHasTwoAxes_ReturnsAxisValues()
        {
            if (!GlfwTestBootstrap.Ready || !IsShimAvailable)
            {
                return;
            }

            // Act
            float[] axes = GlfwNative.GetJoystickAxes((Joystick) SyntheticJoystickId);

            // Assert
            Assert.Equal(new[] {0.25f, -0.5f}, axes);
        }

        /// <summary>
        ///     Tests that each native button byte is mapped to the matching input state.
        /// </summary>
        [Fact]
        public void GetJoystickButtons_WhenSyntheticDeviceHasThreeButtons_MapsEveryState()
        {
            if (!GlfwTestBootstrap.Ready || !IsShimAvailable)
            {
                return;
            }

            // Act
            InputState[] states = GlfwNative.GetJoystickButtons((Joystick) SyntheticJoystickId);

            // Assert
            Assert.Equal(new[] {InputState.Press, InputState.Release, InputState.Press}, states);
        }
    }
}
