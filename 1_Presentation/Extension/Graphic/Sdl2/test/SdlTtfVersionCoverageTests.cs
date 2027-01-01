// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:SdlTtfVersionCoverageTests.cs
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
using Alis.Extension.Graphic.Sdl2.Sdl2Ttf;
using Xunit;
using Version = Alis.Extension.Graphic.Sdl2.Structs.Version;

namespace Alis.Extension.Graphic.Sdl2.Test
{
    /// <summary>
    ///     The sdl ttf version coverage tests class
    /// </summary>
    public class SdlTtfVersionCoverageTests
    {
        /// <summary>
        ///     Tests that GetVersion returns the native version or reports a missing library
        /// </summary>
        [Fact]
        public void GetVersion_ReturnsVersionOrReportsMissingLibrary()
        {
            try
            {
                Version version = SdlTtf.GetVersion();

                Assert.True(version.major > 0);
            }
            catch (Exception exception)
            {
                Assert.True(exception is DllNotFoundException or EntryPointNotFoundException or TypeInitializationException);
            }
        }
    }
}
