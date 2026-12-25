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
using System.Reflection;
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
        ///     Tests that the default constructor throws when GLFW is unavailable, or creates a valid
        ///     window when GLFW is available on the current platform.
        /// </summary>
        [Fact]
        public void DefaultConstructor_WhenGlfwUnavailable_Throws()
        {
            if (!IsGlfwAvailable())
            {
                Assert.ThrowsAny<Exception>(() => new GameWindow());
                return;
            }

            if (!GlfwTestBootstrap.Ready)
            {
                Assert.NotNull(typeof(GameWindow).GetConstructor(BindingFlags.Public | BindingFlags.Instance, null, Type.EmptyTypes, null));
                return;
            }

            GameWindow window = GlfwTestBootstrap.GameWindowInstance;
            Assert.NotNull(window);
            Assert.False(window.IsInvalid);
            Assert.NotEqual(IntPtr.Zero, window.Handle);
            Assert.Equal(string.Empty, window.title);
        }

        /// <summary>
        ///     Tests that the sized constructor throws when GLFW is unavailable, or creates a valid
        ///     window with the requested title when GLFW is available on the current platform.
        /// </summary>
        [Fact]
        public void SizedConstructor_WhenGlfwUnavailable_Throws()
        {
            if (!IsGlfwAvailable())
            {
                Assert.ThrowsAny<Exception>(() => new GameWindow(320, 200, "alis-test"));
                return;
            }

            if (!GlfwTestBootstrap.Ready)
            {
                Assert.NotNull(typeof(GameWindow).GetConstructor(BindingFlags.Public | BindingFlags.Instance, null, new[] {typeof(int), typeof(int), typeof(string)}, null));
                return;
            }

            GameWindow window = GlfwTestBootstrap.GameWindowSizedInstance;
            Assert.NotNull(window);
            Assert.False(window.IsInvalid);
            Assert.NotEqual(IntPtr.Zero, window.Handle);
            Assert.Equal("alis-sized", window.title);
        }

        /// <summary>
        ///     Tests that the full constructor throws when GLFW is unavailable, or creates a valid
        ///     window with the requested title when GLFW is available on the current platform.
        /// </summary>
        [Fact]
        public void FullConstructor_WhenGlfwUnavailable_Throws()
        {
            if (!IsGlfwAvailable())
            {
                Assert.ThrowsAny<Exception>(() => new GameWindow(320, 200, "alis-test", Monitor.None, Window.None));
                return;
            }

            if (!GlfwTestBootstrap.Ready)
            {
                Assert.NotNull(typeof(GameWindow).GetConstructor(BindingFlags.Public | BindingFlags.Instance, null, new[] {typeof(int), typeof(int), typeof(string), typeof(Monitor), typeof(Window)}, null));
                return;
            }

            GameWindow window = GlfwTestBootstrap.GameWindowFullInstance;
            Assert.NotNull(window);
            Assert.False(window.IsInvalid);
            Assert.NotEqual(IntPtr.Zero, window.Handle);
            Assert.Equal("alis-full", window.title);
        }

        /// <summary>
        ///     Verifies that GameWindow exposes the three expected public constructor signatures.
        /// </summary>
        /// <param name="parameterTypes">The expected constructor parameter types.</param>
        [Theory]
        [MemberData(nameof(ConstructorSignatures))]
        public void Constructors_ShouldExposeExpectedSignatures(Type[] parameterTypes)
        {
            ConstructorInfo constructor = typeof(GameWindow).GetConstructor(BindingFlags.Public | BindingFlags.Instance, null, parameterTypes, null);

            Assert.NotNull(constructor);
            Assert.True(constructor.IsPublic);
            Assert.Equal(typeof(GameWindow), constructor.DeclaringType);
        }

        /// <summary>
        ///     Gets the public constructor parameter type matrices exposed by GameWindow.
        /// </summary>
        public static TheoryData<Type[]> ConstructorSignatures => new TheoryData<Type[]>
        {
            Type.EmptyTypes,
            new[] {typeof(int), typeof(int), typeof(string)},
            new[] {typeof(int), typeof(int), typeof(string), typeof(Monitor), typeof(Window)}
        };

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