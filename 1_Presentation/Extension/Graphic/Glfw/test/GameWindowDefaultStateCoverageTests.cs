// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:GameWindowDefaultStateCoverageTests.cs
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

using Alis.Extension.Graphic.Glfw.Structs;
using Xunit;

namespace Alis.Extension.Graphic.Glfw.Test
{
    /// <summary>
    ///     Verifies the inherited default state exposed by <see cref="GameWindow" /> instances.
    /// </summary>
    public class GameWindowDefaultStateCoverageTests
    {
        /// <summary>
        ///     Verifies the default game window is hidden, resizable and not closing.
        /// </summary>
        [Fact]
        public void DefaultInstance_WhenCreated_IsHiddenResizableAndNotClosing()
        {
            if (!GlfwTestBootstrap.Ready)
            {
                return;
            }

            GameWindow window = GlfwTestBootstrap.GameWindowInstance;

            Assert.False(window.Visible);
            Assert.False(window.IsClosing);
            Assert.True(window.IsResizable);
            Assert.True(window.IsDecorated);
        }

        /// <summary>
        ///     Verifies every bootstrapped game window starts outside fullscreen mode.
        /// </summary>
        [Fact]
        public void BootstrappedInstances_WhenCreated_ReportNoMonitor()
        {
            if (!GlfwTestBootstrap.Ready)
            {
                return;
            }

            Assert.Equal(Monitor.None, GlfwTestBootstrap.GameWindowInstance.Monitor);
            Assert.Equal(Monitor.None, GlfwTestBootstrap.GameWindowSizedInstance.Monitor);
            Assert.Equal(Monitor.None, GlfwTestBootstrap.GameWindowFullInstance.Monitor);
        }
    }
}
