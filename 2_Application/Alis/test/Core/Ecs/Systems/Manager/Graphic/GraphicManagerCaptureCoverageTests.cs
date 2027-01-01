// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:GraphicManagerCaptureCoverageTests.cs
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
using Alis.Core.Ecs.Systems.Manager.Graphic;
using Alis.Core.Graphic.OpenGL;
using Alis.Core.Graphic.OpenGL.Enums;
using Xunit;

namespace Alis.Test.Core.Ecs.Systems.Manager.Graphic
{
    /// <summary>
    ///     Covers the OpenGL back-buffer capture path of <see cref="GraphicManager" /> with fake GL delegates.
    /// </summary>
    public class GraphicManagerCaptureCoverageTests : IDisposable
    {
        /// <summary>
        ///     The fake glGetIntegerv delegate kept alive for native pointers.
        /// </summary>
        private static readonly Gl.GetIntegerv GetIntegervDelegate = FakeGetIntegerv;

        /// <summary>
        ///     The fake glReadPixels delegate kept alive for native pointers.
        /// </summary>
        private static readonly Gl.ReadPixels ReadPixelsDelegate = FakeReadPixels;

        /// <summary>
        ///     The viewport width returned by the fake glGetIntegerv.
        /// </summary>
        private static int _width = 2;

        /// <summary>
        ///     The viewport height returned by the fake glGetIntegerv.
        /// </summary>
        private static int _height = 2;

        /// <summary>
        ///     Resets the fake GL resolver after each test.
        /// </summary>
        public void Dispose()
        {
            Gl.Initialize(null);
            _width = 2;
            _height = 2;
        }

        /// <summary>
        ///     Verifies a non-empty viewport writes a bottom-up BMP file.
        /// </summary>
        [Fact]
        public void CaptureBackBuffer_WithFakeGl_WritesBmpFile()
        {
            Gl.Initialize(Resolve);
            string path = Path.Combine(Path.GetTempPath(), "alis-capture-" + Guid.NewGuid().ToString("N") + ".bmp");
            try
            {
                GraphicManager.CaptureBackBuffer(path);

                byte[] file = File.ReadAllBytes(path);
                Assert.Equal(54 + 2 * 2 * 4, file.Length);
                Assert.Equal((byte) 'B', file[0]);
                Assert.Equal((byte) 'M', file[1]);
                Assert.Equal(2, BitConverter.ToInt32(file, 18));
                Assert.Equal(2, BitConverter.ToInt32(file, 22));
                Assert.Equal(32, BitConverter.ToInt16(file, 28));
            }
            finally
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
        }

        /// <summary>
        ///     Verifies an empty viewport returns without creating a file.
        /// </summary>
        [Fact]
        public void CaptureBackBuffer_WhenViewportIsEmpty_DoesNotCreateFile()
        {
            _width = 0;
            _height = 0;
            Gl.Initialize(Resolve);
            string path = Path.Combine(Path.GetTempPath(), "alis-capture-empty-" + Guid.NewGuid().ToString("N") + ".bmp");
            try
            {
                GraphicManager.CaptureBackBuffer(path);

                Assert.False(File.Exists(path));
            }
            finally
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
        }

        /// <summary>
        ///     Fills the viewport array with the configured fake values.
        /// </summary>
        /// <param name="pname">The queried parameter name.</param>
        /// <param name="data">The destination array.</param>
        private static void FakeGetIntegerv(int pname, int[] data)
        {
            data[0] = 0;
            data[1] = 0;
            data[2] = _width;
            data[3] = _height;
        }

        /// <summary>
        ///     Fills the requested pixel buffer with opaque grayscale values.
        /// </summary>
        /// <param name="x">The source x coordinate.</param>
        /// <param name="y">The source y coordinate.</param>
        /// <param name="width">The pixel width.</param>
        /// <param name="height">The pixel height.</param>
        /// <param name="format">The pixel format.</param>
        /// <param name="type">The pixel type.</param>
        /// <param name="pixels">The destination pointer.</param>
        private static void FakeReadPixels(int x, int y, int width, int height, PixelFormat format,
            PixelType type, IntPtr pixels)
        {
            byte[] data = new byte[width * height * 4];
            for (int i = 0; i < data.Length; i += 4)
            {
                data[i] = 10;
                data[i + 1] = 20;
                data[i + 2] = 30;
                data[i + 3] = 255;
            }

            Marshal.Copy(data, 0, pixels, data.Length);
        }

        /// <summary>
        ///     Resolves the fake OpenGL entry points.
        /// </summary>
        /// <param name="name">The function name.</param>
        /// <returns>The function pointer.</returns>
        private static IntPtr Resolve(string name)
        {
            switch (name)
            {
                case "glGetIntegerv": return Marshal.GetFunctionPointerForDelegate(GetIntegervDelegate);
                case "glReadPixels": return Marshal.GetFunctionPointerForDelegate(ReadPixelsDelegate);
                default: return IntPtr.Zero;
            }
        }
    }
}
