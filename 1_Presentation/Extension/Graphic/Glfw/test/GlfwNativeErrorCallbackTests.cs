// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:GlfwNativeErrorCallbackTests.cs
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
using Alis.Extension.Graphic.Glfw.Enums;
using Xunit;

namespace Alis.Extension.Graphic.Glfw.Test
{
    /// <summary>
    ///     Tests for the error callback that <see cref="GlfwNative" /> registers during static initialization.
    /// </summary>
    public class GlfwNativeErrorCallbackTests
    {
        /// <summary>
        ///     Tests that the callback registered by the static constructor throws an invalid operation exception whose
        ///     message is decoded from the native UTF-8 pointer.
        /// </summary>
        [Fact]
        public void RegisteredErrorCallback_WhenInvokedWithErrorMessage_ThrowsInvalidOperationException()
        {
            if (!GlfwTestBootstrap.Ready)
            {
                return;
            }

            // Arrange
            ErrorCallback callback = GlfwTestBootstrap.PreviousErrorCallback;
            Assert.NotNull(callback);
            IntPtr message = Marshal.StringToCoTaskMemUTF8("alis-error-message");

            try
            {
                // Act
                InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() =>
                    callback(ErrorCode.InvalidValue, message));

                // Assert
                Assert.Equal("alis-error-message", exception.Message);
            }
            finally
            {
                Marshal.FreeCoTaskMem(message);
            }
        }
    }
}
