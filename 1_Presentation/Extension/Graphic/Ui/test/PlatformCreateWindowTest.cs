// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:PlatformCreateWindowTest.cs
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
using System.Collections.Generic;
using Xunit;

namespace Alis.Extension.Graphic.Ui.Test
{
    /// <summary>
    ///     Provides unit coverage for <see cref="PlatformCreateWindow" /> delegate behavior.
    /// </summary>
    public class PlatformCreateWindowTest
    {
        /// <summary>
        ///     Verifies that the delegate can be invoked with a viewport parameter.
        /// </summary>
        [Fact]
        public void Invoke_ShouldCallAssignedCallback()
        {
            bool called = false;
            IntPtr expected = new IntPtr(1234);
            IntPtr received = IntPtr.Zero;
            PlatformCreateWindow callback = viewport =>
            {
                called = true;
                received = viewport.NativePtr;
            };

            callback(new ImGuiViewportPtr(expected));

            Assert.True(called);
            Assert.Equal(expected, received);
        }

        /// <summary>
        ///     Verifies that each invocation forwards the exact viewport pointer to the callback.
        /// </summary>
        /// <param name="rawPointer">The native pointer value passed to the delegate.</param>
        [Theory]
        [InlineData(0L)]
        [InlineData(1L)]
        [InlineData(42L)]
        [InlineData(65535L)]
        [InlineData(123456789L)]
        public void Invoke_ShouldForwardViewportPointer(long rawPointer)
        {
            IntPtr expected = new IntPtr(rawPointer);
            List<IntPtr> received = new List<IntPtr>();
            PlatformCreateWindow callback = viewport => received.Add(viewport.NativePtr);

            callback(new ImGuiViewportPtr(expected));

            Assert.Single(received);
            Assert.Equal(expected, received[0]);
        }

        /// <summary>
        ///     Verifies that repeated invocations call the callback once per viewport request.
        /// </summary>
        [Fact]
        public void Invoke_MultipleTimes_ShouldInvokeCallbackForEachRequest()
        {
            List<IntPtr> received = new List<IntPtr>();
            PlatformCreateWindow callback = viewport => received.Add(viewport.NativePtr);
            IntPtr first = new IntPtr(10);
            IntPtr second = new IntPtr(20);

            callback(new ImGuiViewportPtr(first));
            callback(new ImGuiViewportPtr(second));

            Assert.Equal(2, received.Count);
            Assert.Equal(first, received[0]);
            Assert.Equal(second, received[1]);
        }

        /// <summary>
        ///     Verifies that invoking an unassigned delegate surfaces the standard null reference failure.
        /// </summary>
        [Fact]
        public void Invoke_WithNullCallback_ShouldThrowNullReferenceException()
        {
            PlatformCreateWindow callback = null;

            Assert.Throws<NullReferenceException>(() => callback(new ImGuiViewportPtr(IntPtr.Zero)));
        }
    }
}