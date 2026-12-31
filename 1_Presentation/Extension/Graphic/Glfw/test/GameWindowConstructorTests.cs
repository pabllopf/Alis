// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:GameWindowConstructorTests.cs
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
using Alis.Extension.Graphic.Glfw.Structs;
using Xunit;

namespace Alis.Extension.Graphic.Glfw.Test
{
    /// <summary>
    ///     The game window constructor tests class
    /// </summary>
    public class GameWindowConstructorTests
    {
        /// <summary>
        ///     Verifies that the parameterless constructor creates a valid hidden window with the
        ///     default title and dimensions, or throws when the native GLFW library is unavailable.
        /// </summary>
        [Fact]
        public void DefaultConstructor_WhenGlfwAvailable_CreatesValidWindowWithDefaultState()
        {
            if (!IsGlfwAvailable())
            {
                Assert.ThrowsAny<Exception>(() => new GameWindow());
                return;
            }

            if (!GlfwTestBootstrap.Ready)
            {
                Assert.Null(GlfwTestBootstrap.GameWindowInstance);
                return;
            }

            GameWindow window = GlfwTestBootstrap.GameWindowInstance;

            Assert.NotNull(window);
            Assert.False(window.IsInvalid);
            Assert.False(window.IsClosed);
            Assert.NotEqual(IntPtr.Zero, window.Handle);
            Assert.Equal(string.Empty, window.Title);
            Assert.Equal(800, window.ClientWidth);
            Assert.Equal(600, window.ClientHeight);
        }

        /// <summary>
        ///     Verifies that the sized constructor creates a valid hidden window with the requested
        ///     dimensions and title, or throws when the native GLFW library is unavailable.
        /// </summary>
        [Fact]
        public void SizedConstructor_WhenGlfwAvailable_CreatesWindowWithRequestedDimensionsAndTitle()
        {
            if (!IsGlfwAvailable())
            {
                Assert.ThrowsAny<Exception>(() => new GameWindow(320, 200, "alis-test"));
                return;
            }

            if (!GlfwTestBootstrap.Ready)
            {
                Assert.Null(GlfwTestBootstrap.GameWindowSizedInstance);
                return;
            }

            GameWindow window = GlfwTestBootstrap.GameWindowSizedInstance;

            Assert.NotNull(window);
            Assert.False(window.IsInvalid);
            Assert.False(window.IsClosed);
            Assert.NotEqual(IntPtr.Zero, window.Handle);
            Assert.Equal("alis-sized", window.Title);
            Assert.Equal(320, window.ClientWidth);
            Assert.Equal(200, window.ClientHeight);
        }

        /// <summary>
        ///     Verifies that the full constructor creates a valid hidden window with the requested
        ///     title and shared monitor/window parameters, or throws when GLFW is unavailable.
        /// </summary>
        [Fact]
        public void FullConstructor_WhenGlfwAvailable_CreatesWindowWithRequestedTitleAndState()
        {
            if (!IsGlfwAvailable())
            {
                Assert.ThrowsAny<Exception>(() => new GameWindow(320, 200, "alis-test", Monitor.None, Window.None));
                return;
            }

            if (!GlfwTestBootstrap.Ready)
            {
                Assert.Null(GlfwTestBootstrap.GameWindowFullInstance);
                return;
            }

            GameWindow window = GlfwTestBootstrap.GameWindowFullInstance;

            Assert.NotNull(window);
            Assert.False(window.IsInvalid);
            Assert.False(window.IsClosed);
            Assert.NotEqual(IntPtr.Zero, window.Handle);
            Assert.Equal("alis-full", window.Title);
            Assert.Equal(320, window.ClientWidth);
            Assert.Equal(200, window.ClientHeight);
        }

        /// <summary>
        ///     Determines whether the native GLFW library can be resolved from the process or the
        ///     test assembly output and well-known installation directories.
        /// </summary>
        private static bool IsGlfwAvailable()
        {
            if (NativeLibrary.TryLoad("glfw", out _))
            {
                return true;
            }

            string assemblyDir = Path.GetDirectoryName(typeof(GameWindowConstructorTests).Assembly.Location);
            if (assemblyDir == null)
            {
                return false;
            }

            string[] searchDirs =
            {
                assemblyDir,
                "/opt/homebrew/lib",
                "/usr/local/lib",
                "/usr/lib",
                "/usr/lib/x86_64-linux-gnu",
                "/usr/lib/aarch64-linux-gnu"
            };

            foreach (string dir in searchDirs)
            {
                string[] candidates =
                {
                    Path.Combine(dir, "glfw"),
                    Path.Combine(dir, "libglfw"),
                    Path.Combine(dir, "glfw.dylib"),
                    Path.Combine(dir, "libglfw.dylib"),
                    Path.Combine(dir, "glfw.so"),
                    Path.Combine(dir, "libglfw.so"),
                    Path.Combine(dir, "libglfw.so.3")
                };

                foreach (string candidate in candidates)
                {
                    if (File.Exists(candidate) && NativeLibrary.TryLoad(candidate, out _))
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }
}
