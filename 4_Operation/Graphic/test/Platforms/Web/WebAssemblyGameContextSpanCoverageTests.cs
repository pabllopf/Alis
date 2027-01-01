// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:WebAssemblyGameContextSpanCoverageTests.cs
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
    ///     The web assembly game context span coverage tests class
    /// </summary>
    public class WebAssemblyGameContextSpanCoverageTests
    {
        /// <summary>
        ///     Tests that GetConnectedGamepadIndices copies into the supplied span.
        /// </summary>
        [Fact]
        public void GetConnectedGamepadIndices_Span_ReturnsConnectedIndices()
        {
            WebAssemblyPlatform platform = new WebAssemblyPlatform();
            platform.OnGamepadConnect(2);
            WebAssemblyGameContext context = new WebAssemblyGameContext(
                platform,
                new WebAssemblyInputManager(platform),
                new WebAssemblyInputContext(platform),
                new WebAssemblyDisplayManager(platform),
                new WebAssemblyConfiguration());
            int[] destination = new int[4];

            int count = context.GetConnectedGamepadIndices(destination.AsSpan());

            Assert.Equal(1, count);
            Assert.Equal(2, destination[0]);
            context.Dispose();
        }
    }
}
