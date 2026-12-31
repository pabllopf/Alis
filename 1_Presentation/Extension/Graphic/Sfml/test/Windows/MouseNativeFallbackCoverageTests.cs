// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:MouseNativeFallbackCoverageTests.cs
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
using System.IO;
using System.Runtime.InteropServices;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Sfml.Systems;
using Alis.Extension.Graphic.Sfml.Windows;
using Xunit;

namespace Alis.Extension.Graphic.Sfml.Test.Windows
{
    /// <summary>
    ///     Verifies the desktop mouse entry points that reach the native window library.
    /// </summary>
    public class MouseNativeFallbackCoverageTests
    {
        /// <summary>
        ///     Reads the number of set-position calls recorded by the native mouse shim.
        /// </summary>
        /// <returns>The recorded call count.</returns>
        [DllImport(Csfml.Window, EntryPoint = "alis_mouse_shim_set_position_calls", CallingConvention = CallingConvention.Cdecl)]
        private static extern int GetShimSetPositionCalls();

        /// <summary>
        ///     Resets the call counter recorded by the native mouse shim.
        /// </summary>
        [DllImport(Csfml.Window, EntryPoint = "alis_mouse_shim_reset", CallingConvention = CallingConvention.Cdecl)]
        private static extern void ResetShim();

        /// <summary>
        ///     Tests that the default desktop mouse position overload delegates to the native
        ///     desktop entry point.
        /// </summary>
        [Fact]
        public void SetPosition_WhenWindowIsNotSpecified_DelegatesToNativeDesktopMouse()
        {
            // Arrange
            string shimPath = GetShimPath();
            Vector2F position = new Vector2F(10f, 20f);

            // Act
            if (File.Exists(shimPath))
            {
                using (NativeUnavailableScope.Redirect(Csfml.Window, shimPath))
                {
                    ResetShim();
                    Mouse.SetPosition(position);
                    int calls = GetShimSetPositionCalls();

                    // Assert
                    Assert.Equal(1, calls);
                }
            }
            else
            {
                using (NativeUnavailableScope.Block(Csfml.Window))
                {
                    // Assert
                    Assert.Throws<DllNotFoundException>(() => Mouse.SetPosition(position));
                }
            }
        }

        /// <summary>
        ///     Tests that the explicit null window overload delegates to the native desktop
        ///     entry point.
        /// </summary>
        [Fact]
        public void SetPosition_WhenWindowIsNull_DelegatesToNativeDesktopMouse()
        {
            // Arrange
            string shimPath = GetShimPath();
            Vector2F position = new Vector2F(30f, 40f);

            // Act
            if (File.Exists(shimPath))
            {
                using (NativeUnavailableScope.Redirect(Csfml.Window, shimPath))
                {
                    ResetShim();
                    Mouse.SetPosition(position, null);
                    int calls = GetShimSetPositionCalls();

                    // Assert
                    Assert.Equal(1, calls);
                }
            }
            else
            {
                using (NativeUnavailableScope.Block(Csfml.Window))
                {
                    // Assert
                    Assert.Throws<DllNotFoundException>(() => Mouse.SetPosition(position, null));
                }
            }
        }

        /// <summary>
        ///     Resolves the path of the native mouse shim next to the test assembly.
        /// </summary>
        /// <returns>The full path of the expected native mouse shim.</returns>
        private static string GetShimPath()
        {
            string directory = Path.GetDirectoryName(typeof(MouseNativeFallbackCoverageTests).Assembly.Location) ?? string.Empty;
            if (OperatingSystem.IsMacOS())
            {
                return Path.Combine(directory, "libalis_mouse_shim.dylib");
            }

            if (OperatingSystem.IsLinux())
            {
                return Path.Combine(directory, "libalis_mouse_shim.so");
            }

            return Path.Combine(directory, "alis_mouse_shim.dll");
        }
    }
}
