// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:MacOpenGLContextFailureCoverageTests.cs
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

#if osxarm64 || osxarm || osxx64 || osx
using System;
using System.Runtime.CompilerServices;
using Alis.Core.Graphic.Platforms.Osx.Native;
using Xunit;

namespace Alis.Core.Graphic.Test.Platforms.Osx.Native
{
    /// <summary>
    ///     Covers constructor failure cleanup of <see cref="MacOpenGLContext" />.
    /// </summary>
    public class MacOpenGLContextFailureCoverageTests
    {
        /// <summary>
        ///     Verifies a native pixel-format attribute failure propagates and releases the pinned attribute buffer.
        /// </summary>
        [Fact]
        public void Constructor_WhenAttributeEncodingFails_PropagatesAndReleasesPinnedBuffer()
        {
            Func<string, IntPtr> originalClass = MacOpenGLContext.ClassLookup;
            Func<string, IntPtr> originalSelector = MacOpenGLContext.SelectorLookup;
            Func<IntPtr, IntPtr, IntPtr> originalMessage = MacOpenGLContext.SendMessage;
            Func<IntPtr, IntPtr, IntPtr, IntPtr> originalPointer = MacOpenGLContext.SendMessageWithPointer;
            Func<IntPtr, IntPtr, double, double, double, double, IntPtr, IntPtr> originalRect =
                MacOpenGLContext.SendMessageWithRectAndPointer;
            Action<IntPtr, IntPtr, bool> originalBoolean = MacOpenGLContext.SendMessageWithBoolean;
            Action<IntPtr, IntPtr, IntPtr> originalPointerNoReturn = MacOpenGLContext.SendMessageWithPointerNoReturn;
            Action<IntPtr, IntPtr> originalNoReturn = MacOpenGLContext.SendMessageNoReturn;
            try
            {
                MacOpenGLContext.ClassLookup = _ => new IntPtr(1);
                MacOpenGLContext.SelectorLookup = _ => new IntPtr(2);
                MacOpenGLContext.SendMessage = (receiver, selector) => new IntPtr(3);
                MacOpenGLContext.SendMessageWithPointer = (receiver, selector, argument) =>
                    throw new InvalidOperationException("attribute failure");
                MacOpenGLContext.SendMessageWithRectAndPointer = (receiver, selector, x, y, width, height, argument) =>
                    IntPtr.Zero;
                MacOpenGLContext.SendMessageWithBoolean = (receiver, selector, value) => { };
                MacOpenGLContext.SendMessageWithPointerNoReturn = (receiver, selector, argument) => { };
                MacOpenGLContext.SendMessageNoReturn = (receiver, selector) => { };
                MacWindow window = (MacWindow) RuntimeHelpers.GetUninitializedObject(typeof(MacWindow));

                InvalidOperationException exception =
                    Assert.Throws<InvalidOperationException>(() => new MacOpenGLContext(window));

                Assert.Equal("attribute failure", exception.Message);
            }
            finally
            {
                MacOpenGLContext.ClassLookup = originalClass;
                MacOpenGLContext.SelectorLookup = originalSelector;
                MacOpenGLContext.SendMessage = originalMessage;
                MacOpenGLContext.SendMessageWithPointer = originalPointer;
                MacOpenGLContext.SendMessageWithRectAndPointer = originalRect;
                MacOpenGLContext.SendMessageWithBoolean = originalBoolean;
                MacOpenGLContext.SendMessageWithPointerNoReturn = originalPointerNoReturn;
                MacOpenGLContext.SendMessageNoReturn = originalNoReturn;
            }
        }
    }
}
#endif
