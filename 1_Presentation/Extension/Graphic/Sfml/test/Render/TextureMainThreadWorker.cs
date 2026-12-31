// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:TextureMainThreadWorker.cs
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
using Alis.Extension.Graphic.Sfml.Render;
using Alis.Extension.Graphic.Sfml.Windows;
using Xunit;

namespace Alis.Extension.Graphic.Sfml.Test.Render
{
    /// <summary>
    ///     Exercises the window based <see cref="Texture" /> update overloads on the process main thread, because
    ///     AppKit aborts when a window is created on a worker thread. The startup hook invokes <see cref="Run" />
    ///     before the entry point and records the observed results for the xUnit tests.
    /// </summary>
    internal static class TextureMainThreadWorker
    {
        /// <summary>
        ///     Gets a value indicating whether the main-thread execution completed.
        /// </summary>
        internal static bool Ready { get; private set; }

        /// <summary>
        ///     Gets the failure raised while executing the native steps, or null when everything succeeded.
        /// </summary>
        internal static Exception Failure { get; private set; }

        /// <summary>
        ///     Gets a value indicating whether updating from a window completed and preserved the texture state.
        /// </summary>
        internal static bool WindowUpdateCompleted { get; private set; }

        /// <summary>
        ///     Gets a value indicating whether updating from a window with an offset completed and preserved the texture state.
        /// </summary>
        internal static bool WindowUpdateWithOffsetCompleted { get; private set; }

        /// <summary>
        ///     Gets a value indicating whether updating from a render window completed and preserved the texture state.
        /// </summary>
        internal static bool RenderWindowUpdateCompleted { get; private set; }

        /// <summary>
        ///     Gets a value indicating whether updating from a render window with an offset completed and preserved the texture state.
        /// </summary>
        internal static bool RenderWindowUpdateWithOffsetCompleted { get; private set; }

        /// <summary>
        ///     Runs the window based texture updates on the current (main) thread.
        /// </summary>
        internal static void Run()
        {
            try
            {
                string bitmapPath = ResolveBitmapPath();
                using Texture texture = new Texture(bitmapPath);
                uint nativeHandle = texture.NativeHandle;

                using (Window window = new Window(new VideoMode(160u, 90u), "alis-texture-window"))
                {
                    texture.Update(window);
                    WindowUpdateCompleted = IsTextureStatePreserved(texture, nativeHandle) && window.IsOpen;

                    texture.Update(window, 0, 0);
                    WindowUpdateWithOffsetCompleted = IsTextureStatePreserved(texture, nativeHandle) && window.IsOpen;
                }

                IntPtr renderWindowPointer = NativeWindowFactory.Create(160u, 90u, "alis-texture-render-window");
                TestRenderWindow renderWindow = NativeUnavailableScope.CreateWithoutConstructor<TestRenderWindow>();
                try
                {
                    renderWindow.SetPointer(renderWindowPointer);

                    texture.Update(renderWindow);
                    RenderWindowUpdateCompleted = IsTextureStatePreserved(texture, nativeHandle) && renderWindow.CPointer == renderWindowPointer;

                    texture.Update(renderWindow, 0, 0);
                    RenderWindowUpdateWithOffsetCompleted = IsTextureStatePreserved(texture, nativeHandle) && renderWindow.CPointer == renderWindowPointer;
                }
                finally
                {
                    renderWindow.SetPointer(IntPtr.Zero);
                    NativeWindowFactory.Destroy(renderWindowPointer);
                }

                Ready = true;
            }
            catch (Exception exception)
            {
                Failure = exception;
                Ready = false;
            }
        }

        /// <summary>
        ///     Verifies that a texture still points to a live native texture after an update.
        /// </summary>
        /// <param name="texture">The updated texture.</param>
        /// <param name="expectedHandle">The native handle captured before the update.</param>
        /// <returns>True when the pointer and native handle are still valid and unchanged.</returns>
        private static bool IsTextureStatePreserved(Texture texture, uint expectedHandle)
            => texture.CPointer != IntPtr.Zero && texture.NativeHandle == expectedHandle;

        /// <summary>
        ///     Resolves the bundled bitmap asset path relative to the test assembly output directory.
        /// </summary>
        /// <returns>The absolute path of the bitmap asset.</returns>
        private static string ResolveBitmapPath()
        {
            string assemblyDirectory = Path.GetDirectoryName(typeof(TextureMainThreadWorker).Assembly.Location);
            return Path.GetFullPath(Path.Combine(assemblyDirectory, "..", "..", "..", "..", "Assets", "tile000.bmp"));
        }

        /// <summary>
        ///     Test subclass that allows attaching a native render window pointer without resolving the production
        ///     render window entry points, which the native-unavailable fallback tests exercise separately.
        /// </summary>
        private sealed class TestRenderWindow : RenderWindow
        {
            /// <summary>
            ///     Initializes a new instance of the <see cref="TestRenderWindow" /> class. The tests obtain the
            ///     instance through <see cref="NativeUnavailableScope.CreateWithoutConstructor{T}" /> so this
            ///     constructor is never executed.
            /// </summary>
            private TestRenderWindow() : base(IntPtr.Zero)
            {
            }

            /// <summary>
            ///     Sets the native pointer of the render window.
            /// </summary>
            /// <param name="pointer">The native render window pointer.</param>
            internal void SetPointer(IntPtr pointer) => CPointer = pointer;
        }
    }

    /// <summary>
    ///     Coverage tests for the window based <see cref="Texture" /> update overloads.
    /// </summary>
    public class TextureWindowUpdateCoverageTests
    {
        /// <summary>
        ///     Tests that updating a texture from a window completes and preserves the texture state.
        /// </summary>
        [Fact]
        public void Update_WhenGivenWindow_CompletesAndPreservesTextureState()
        {
            // Arrange
            Assert.True(TextureMainThreadWorker.Ready, TextureMainThreadWorker.Failure?.ToString());

            // Act / Assert
            Assert.True(TextureMainThreadWorker.WindowUpdateCompleted);
        }

        /// <summary>
        ///     Tests that updating a texture from a window with an offset completes and preserves the texture state.
        /// </summary>
        [Fact]
        public void Update_WhenGivenWindowAndOffset_CompletesAndPreservesTextureState()
        {
            // Arrange
            Assert.True(TextureMainThreadWorker.Ready, TextureMainThreadWorker.Failure?.ToString());

            // Act / Assert
            Assert.True(TextureMainThreadWorker.WindowUpdateWithOffsetCompleted);
        }

        /// <summary>
        ///     Tests that updating a texture from a render window completes and preserves the texture state.
        /// </summary>
        [Fact]
        public void Update_WhenGivenRenderWindow_CompletesAndPreservesTextureState()
        {
            // Arrange
            Assert.True(TextureMainThreadWorker.Ready, TextureMainThreadWorker.Failure?.ToString());

            // Act / Assert
            Assert.True(TextureMainThreadWorker.RenderWindowUpdateCompleted);
        }

        /// <summary>
        ///     Tests that updating a texture from a render window with an offset completes and preserves the texture state.
        /// </summary>
        [Fact]
        public void Update_WhenGivenRenderWindowAndOffset_CompletesAndPreservesTextureState()
        {
            // Arrange
            Assert.True(TextureMainThreadWorker.Ready, TextureMainThreadWorker.Failure?.ToString());

            // Act / Assert
            Assert.True(TextureMainThreadWorker.RenderWindowUpdateWithOffsetCompleted);
        }
    }
}
