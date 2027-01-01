// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:NativeWindowIconAndHandleCoverageTests.cs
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
using System.Runtime.InteropServices;
using Alis.Core.Graphic;
using Xunit;

namespace Alis.Extension.Graphic.Glfw.Test
{
    /// <summary>
    ///     Covers the remaining <see cref="NativeWindow" /> icon dispatch path with a non-empty image array.
    /// </summary>
    public class NativeWindowIconAndHandleCoverageTests
    {
        /// <summary>
        ///     Verifies a non-empty image array reaches native icon dispatch and surfaces the marshaling failure
        ///     without corrupting the window handle.
        /// </summary>
        [Fact]
        public void SetIcons_WhenImagesProvided_ThrowsMarshalDirectiveExceptionAndPreservesHandle()
        {
            if (!GlfwTestBootstrap.Ready)
            {
                return;
            }

            NativeWindow window = GlfwTestBootstrap.Window;
            IntPtr handleBefore = window.Handle;
            Image icon = Image.FromRgba(1, 1, new byte[] { 255, 255, 255, 255 });

            Assert.Throws<MarshalDirectiveException>(() => window.SetIcons(icon));
            Assert.Equal(handleBefore, window.Handle);
            Assert.False(window.IsInvalid);
        }
    }
}
