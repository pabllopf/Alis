// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:ImageLoaderGenerationRefreshCoverageTests.cs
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
using Alis.Core.Aspect.Memory;
using Alis.Core.Graphic;
using Alis.Core.Graphic.OpenGL;
using Alis.Core.Graphic.OpenGL.Delegates;
using Alis.Core.Graphic.OpenGL.Enums;
using Xunit;

namespace Alis.Core.Graphic.Test
{
    /// <summary>
    ///     Covers cache generation refresh and missing-resource failures in <see cref="ImageLoader" />.
    /// </summary>
    public class ImageLoaderGenerationRefreshCoverageTests
    {
        /// <summary>
        ///     The asset file name used by the generation refresh test.
        /// </summary>
        private const string ResourceKey = "generation_refresh_loader.bmp";

        /// <summary>
        ///     The resource path passed to the loader.
        /// </summary>
        private const string ResourcePath = "folder/" + ResourceKey;

        /// <summary>
        ///     The generated texture delegate.
        /// </summary>
        private static readonly GenTextures GenTexturesDelegate = FakeGenTextures;

        /// <summary>
        ///     The deleted texture delegate.
        /// </summary>
        private static readonly DeleteTextures DeleteTexturesDelegate = FakeDeleteTextures;

        /// <summary>
        ///     The bound texture delegate.
        /// </summary>
        private static readonly BindTexture BindTextureDelegate = FakeBindTexture;

        /// <summary>
        ///     The texture parameter delegate.
        /// </summary>
        private static readonly TexParameteri TexParameteriDelegate = FakeTexParameteri;

        /// <summary>
        ///     The texture upload delegate.
        /// </summary>
        private static readonly TexImage2D TexImage2DDelegate = FakeTexImage2D;

        /// <summary>
        ///     The mipmap delegate.
        /// </summary>
        private static readonly GetString GenerateMipmapDelegate = FakeGenerateMipmap;

        /// <summary>
        ///     The next generated texture identifier.
        /// </summary>
        private static uint _nextTextureId;

        /// <summary>
        ///     The number of texture uploads performed.
        /// </summary>
        private static int _uploadCount;

        /// <summary>
        ///     Verifies a resolver generation change drops cached entries and reuploads the image.
        /// </summary>
        [Fact]
        public void LoadTextureFromFile_AfterResolverGenerationChange_ReuploadsImage()
        {
            byte[] zip = CoverageAssetFixtures.Zip((ResourceKey, CoverageAssetFixtures.MinimalBmp(2, 2)));
            Func<Stream> loader = () => new MemoryStream(zip, false);
            AssetRegistry.RegisterAssembly("Alis.Core.Graphic.Test", loader);
            AssetRegistry.RegisterAssembly("Alis.Core.Graphic", loader);
            _nextTextureId = 1200;
            _uploadCount = 0;
            Gl.Initialize(Resolve);
            try
            {
                IntPtr first = ImageLoader.LoadTextureFromFile(ResourcePath);
                IntPtr cached = ImageLoader.LoadTextureFromFile(ResourceKey);

                Assert.Equal((IntPtr) 1200, first);
                Assert.Equal(first, cached);
                Assert.Equal(1, _uploadCount);

                Gl.Initialize(Resolve);
                IntPtr refreshed = ImageLoader.LoadTextureFromFile(ResourcePath);

                Assert.NotEqual(first, refreshed);
                Assert.Equal(2, _uploadCount);
            }
            finally
            {
                Gl.Initialize(null);
            }
        }

        /// <summary>
        ///     Verifies a missing embedded resource reports a file-not-found exception with the resource key.
        /// </summary>
        [Fact]
        public void LoadTextureFromFile_WhenResourceIsMissing_ThrowsFileNotFoundException()
        {
            string missingKey = "missing-loader-resource.bmp";

            FileNotFoundException exception = Assert.Throws<FileNotFoundException>(
                () => ImageLoader.LoadTextureFromFile("folder/" + missingKey));

            Assert.Contains(missingKey, exception.Message);
        }

        /// <summary>
        ///     Generates sequential texture identifiers.
        /// </summary>
        /// <param name="count">The number of textures to generate.</param>
        /// <param name="textures">The destination array.</param>
        private static void FakeGenTextures(int count, uint[] textures)
        {
            for (int i = 0; i < count && i < textures.Length; i++)
            {
                textures[i] = _nextTextureId++;
            }
        }

        /// <summary>
        ///     Records deleted texture identifiers without calling native code.
        /// </summary>
        /// <param name="count">The number of textures.</param>
        /// <param name="textures">The texture identifiers.</param>
        private static void FakeDeleteTextures(int count, uint[] textures)
        {
        }

        /// <summary>
        ///     Ignores texture binding without calling native code.
        /// </summary>
        /// <param name="target">The texture target.</param>
        /// <param name="texture">The texture identifier.</param>
        private static void FakeBindTexture(TextureTarget target, uint texture)
        {
        }

        /// <summary>
        ///     Ignores texture parameter changes without calling native code.
        /// </summary>
        /// <param name="target">The texture target.</param>
        /// <param name="name">The parameter name.</param>
        /// <param name="parameter">The parameter value.</param>
        private static void FakeTexParameteri(TextureTarget target, TextureParameterName name, TextureParameter parameter)
        {
        }

        /// <summary>
        ///     Counts texture uploads without calling native code.
        /// </summary>
        /// <param name="target">The texture target.</param>
        /// <param name="level">The mipmap level.</param>
        /// <param name="internalFormat">The internal pixel format.</param>
        /// <param name="width">The pixel width.</param>
        /// <param name="height">The pixel height.</param>
        /// <param name="border">The border width.</param>
        /// <param name="format">The pixel format.</param>
        /// <param name="type">The pixel type.</param>
        /// <param name="data">The pixel data pointer.</param>
        private static void FakeTexImage2D(TextureTarget target, int level, PixelInternalFormat internalFormat,
            int width, int height, int border, PixelFormat format, PixelType type, IntPtr data)
        {
            _uploadCount++;
        }

        /// <summary>
        ///     Ignores mipmap generation without calling native code.
        /// </summary>
        /// <param name="name">The unmanaged name.</param>
        /// <returns>A zero pointer.</returns>
        private static IntPtr FakeGenerateMipmap(StringName name) => IntPtr.Zero;

        /// <summary>
        ///     Resolves the fake OpenGL entry points.
        /// </summary>
        /// <param name="name">The function name.</param>
        /// <returns>The function pointer.</returns>
        private static IntPtr Resolve(string name)
        {
            switch (name)
            {
                case "glGenTextures": return Marshal.GetFunctionPointerForDelegate(GenTexturesDelegate);
                case "glDeleteTextures": return Marshal.GetFunctionPointerForDelegate(DeleteTexturesDelegate);
                case "glBindTexture": return Marshal.GetFunctionPointerForDelegate(BindTextureDelegate);
                case "glTexParameteri": return Marshal.GetFunctionPointerForDelegate(TexParameteriDelegate);
                case "glTexImage2D": return Marshal.GetFunctionPointerForDelegate(TexImage2DDelegate);
                case "glGenerateMipmap": return Marshal.GetFunctionPointerForDelegate(GenerateMipmapDelegate);
                default: return IntPtr.Zero;
            }
        }
    }
}
