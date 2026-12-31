// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:RenderStatesPointerMarshalCoverageTests.cs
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
using Alis.Extension.Graphic.Sfml.Test.Attributes;
using Xunit;

namespace Alis.Extension.Graphic.Sfml.Test.Render
{
    /// <summary>
    ///     Covers the non-null texture and shader pointer marshaling branches of <see cref="RenderStates" />.
    /// </summary>
    public class RenderStatesPointerMarshalCoverageTests
    {
        /// <summary>
        ///     The fragment shader source used to build a real shader.
        /// </summary>
        private const string FragmentSource = "void main(){ gl_FragColor = vec4(1.0); }";

        /// <summary>
        ///     The bitmap asset directory.
        /// </summary>
        private static readonly string AssetsDir;

        /// <summary>
        ///     Initializes static state for the test class.
        /// </summary>
        static RenderStatesPointerMarshalCoverageTests()
        {
            string assemblyDir = Path.GetDirectoryName(typeof(RenderStatesPointerMarshalCoverageTests).Assembly.Location);
            AssetsDir = Path.GetFullPath(Path.Combine(assemblyDir, "..", "..", "..", "..", "Assets"));
        }

        /// <summary>
        ///     Gets the bitmap sample path.
        /// </summary>
        private static string BitmapSamplePath => Path.Combine(AssetsDir, "tile000.bmp");

        /// <summary>
        ///     Tests that marshaling copies the native pointers of non-null texture and shader instances.
        /// </summary>
        [RequireCSfmlSystemFact]
        public void Marshal_WithTextureAndShader_UsesNativePointers()
        {
            using Texture texture = new Texture(BitmapSamplePath);
            using Shader shader = Shader.FromString(null, null, FragmentSource);
            RenderStates states = new RenderStates(BlendMode.Alpha, Transform.Identity, texture, shader);

            RenderStates.MarshalData data = states.Marshal();

            Assert.NotEqual(IntPtr.Zero, data.texture);
            Assert.NotEqual(IntPtr.Zero, data.shader);
            Assert.Equal(texture.CPointer, data.texture);
            Assert.Equal(shader.CPointer, data.shader);
        }
    }
}
