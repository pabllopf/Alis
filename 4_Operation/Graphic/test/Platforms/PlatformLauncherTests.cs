// --------------------------------------------------------------------------
//
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
//
//  --------------------------------------------------------------------------
//  File:PlatformLauncherTests.cs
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
using Alis.Core.Graphic.Platforms;
using Xunit;

namespace Alis.Core.Graphic.Test.Platforms
{
    /// <summary>
    ///     Tests for <see cref="PlatformLauncher" /> desktop process launching behavior.
    /// </summary>
    public class PlatformLauncherTests
    {
        /// <summary>
        ///     Verifies that requesting to open a null URL fails before starting an external process.
        /// </summary>
        [Fact]
        public void OpenUrl_WhenUrlIsNull_ThrowsException()
        {
            Exception exception = Record.Exception(() => PlatformLauncher.OpenUrl(null));

            Assert.IsType<InvalidOperationException>(exception);
        }
    }
}
