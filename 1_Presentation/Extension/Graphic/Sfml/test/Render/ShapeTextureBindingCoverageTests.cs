// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:ShapeTextureBindingCoverageTests.cs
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

using System.IO;
using Alis.Extension.Graphic.Sfml.Render;
using Alis.Extension.Graphic.Sfml.Test.Attributes;
using Xunit;

namespace Alis.Extension.Graphic.Sfml.Test.Render
{
    /// <summary>
    ///     Covers the non-null branch of the <see cref="Shape.Texture" /> setter.
    /// </summary>
    public class ShapeTextureBindingCoverageTests
    {
        /// <summary>
        ///     The bitmap asset directory.
        /// </summary>
        private static readonly string AssetsDir;

        /// <summary>
        ///     Initializes static state for the test class.
        /// </summary>
        static ShapeTextureBindingCoverageTests()
        {
            string assemblyDir = Path.GetDirectoryName(typeof(ShapeTextureBindingCoverageTests).Assembly.Location);
            AssetsDir = Path.GetFullPath(Path.Combine(assemblyDir, "..", "..", "..", "..", "Assets"));
        }

        /// <summary>
        ///     Gets the bitmap sample path.
        /// </summary>
        private static string BitmapSamplePath => Path.Combine(AssetsDir, "tile000.bmp");

        /// <summary>
        ///     Tests that assigning a real texture stores it and releases it again when cleared.
        /// </summary>
        [RequireCSfmlSystemFact]
        public void Texture_SetToNativeTexture_StoresAndClearsReference()
        {
            using Texture texture = new Texture(BitmapSamplePath);
            using TestShape shape = new TestShape();

            shape.Texture = texture;
            Assert.Same(texture, shape.Texture);

            shape.Texture = null;
            Assert.Null(shape.Texture);
        }
    }
}
