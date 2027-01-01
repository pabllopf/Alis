// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:WebAssemblyInputManagerGamepadOverflowCoverageTests.cs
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
    ///     The web assembly input manager gamepad overflow coverage tests class
    /// </summary>
    public class WebAssemblyInputManagerGamepadOverflowCoverageTests
    {
        /// <summary>
        ///     Tests that more than sixteen connected gamepads use the array fallback and the span accessor.
        /// </summary>
        [Fact]
        public void UpdateGamepadStates_WithMoreThanSixteenGamepads_TracksFallbackIndices()
        {
            WebAssemblyPlatform platform = new WebAssemblyPlatform();
            for (int i = 0; i < 17; i++)
            {
                platform.OnGamepadConnect(i);
            }

            WebAssemblyInputManager manager = new WebAssemblyInputManager(platform);
            int[] destination = new int[20];

            manager.UpdateGamepadStates();

            int copied = manager.GetConnectedGamepadIndices(destination.AsSpan());
            Assert.Equal(17, copied);
            Assert.Equal(17, manager._previousGamepadStates.Count);
        }
    }
}
