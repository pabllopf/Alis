// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:GlfwNativeSpanAndMonitorContractTests.cs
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
using Alis.Extension.Graphic.Glfw.Structs;
using Xunit;

namespace Alis.Extension.Graphic.Glfw.Test
{
    /// <summary>
    ///     Verifies the span copy bounds and monitor ordering contracts of <see cref="GlfwNative" />.
    /// </summary>
    public class GlfwNativeSpanAndMonitorContractTests
    {
        /// <summary>
        ///     The synthetic joystick id handled by the test native shim.
        /// </summary>
        private const int SyntheticJoystickId = 42;

        /// <summary>
        ///     Determines whether the joystick shim was built for this test run.
        /// </summary>
        private static bool IsShimAvailable =>
            File.Exists(Path.Combine(System.AppContext.BaseDirectory, "glfw-joystick-shim.enabled"));

        /// <summary>
        ///     Verifies copying joystick axes into a larger span leaves the unused tail unchanged.
        /// </summary>
        [Fact]
        public void GetJoystickAxes_WhenDestinationIsLarger_LeavesTailUntouched()
        {
            if (!GlfwTestBootstrap.Ready || !IsShimAvailable)
            {
                return;
            }

            float[] destination = { 9f, 9f, 9f, 9f };

            int count = GlfwNative.GetJoystickAxes((Joystick) SyntheticJoystickId, destination);

            Assert.Equal(2, count);
            Assert.Equal(0.25f, destination[0]);
            Assert.Equal(-0.5f, destination[1]);
            Assert.Equal(9f, destination[2]);
            Assert.Equal(9f, destination[3]);
        }

        /// <summary>
        ///     Verifies copying joystick buttons into a larger span leaves the unused tail unchanged.
        /// </summary>
        [Fact]
        public void GetJoystickButtons_WhenDestinationIsLarger_LeavesTailUntouched()
        {
            if (!GlfwTestBootstrap.Ready || !IsShimAvailable)
            {
                return;
            }

            InputState[] destination =
            {
                InputState.Release,
                InputState.Release,
                InputState.Release,
                InputState.Release,
                InputState.Release
            };

            int count = GlfwNative.GetJoystickButtons((Joystick) SyntheticJoystickId, destination);

            Assert.Equal(3, count);
            Assert.Equal(InputState.Press, destination[0]);
            Assert.Equal(InputState.Release, destination[1]);
            Assert.Equal(InputState.Press, destination[2]);
            Assert.Equal(InputState.Release, destination[3]);
            Assert.Equal(InputState.Release, destination[4]);
        }

        /// <summary>
        ///     Verifies copying video modes into a larger span leaves the unused tail untouched.
        /// </summary>
        [Fact]
        public void GetVideoModes_WhenDestinationIsLarger_LeavesTailDefault()
        {
            if (!GlfwTestBootstrap.Ready || !GlfwTestBootstrap.HasMonitor)
            {
                return;
            }

            VideoMode[] modes = GlfwNative.GetVideoModes(GlfwTestBootstrap.PrimaryMonitor);
            if (modes.Length == 0)
            {
                return;
            }

            VideoMode[] destination = new VideoMode[modes.Length + 2];

            int count = GlfwNative.GetVideoModes(GlfwTestBootstrap.PrimaryMonitor, destination);

            Assert.Equal(modes.Length, count);
            Assert.Equal(modes[0].Width, destination[0].Width);
            Assert.Equal(modes[0].Height, destination[0].Height);
            Assert.Equal(default(VideoMode), destination[count]);
            Assert.Equal(default(VideoMode), destination[count + 1]);
        }

        /// <summary>
        ///     Verifies the monitor list starts with the primary monitor when monitors are available.
        /// </summary>
        [Fact]
        public void Monitors_WhenAvailable_StartsWithPrimaryMonitor()
        {
            if (!GlfwTestBootstrap.Ready || !GlfwTestBootstrap.HasMonitor)
            {
                return;
            }

            Monitor[] monitors = GlfwNative.Monitors;

            Assert.NotEmpty(monitors);
            Assert.Equal(GlfwNative.PrimaryMonitor, monitors[0]);
        }
    }
}
