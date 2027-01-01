using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Alis.Core.Graphic;
using Alis.Core.Graphic.OpenGL;
using Alis.Core.Graphic.OpenGL.Delegates;
using Alis.Core.Graphic.OpenGL.Enums;
using Xunit;

namespace Alis.Core.Graphic.Test
{
    /// <summary>
    ///     Covers successful sprite texture deletion from the cache and zero-sample downscaling in
    ///     <see cref="TextureUploader" />.
    /// </summary>
    public class TextureUploaderRemainingCoverageTests
    {
        private static readonly GenTextures GenTexturesDelegate = FakeGenTextures;
        private static readonly DeleteTextures DeleteTexturesDelegate = FakeDeleteTextures;
        private static readonly BindTexture BindTextureDelegate = FakeBindTexture;
        private static readonly TexParameteri TexParameteriDelegate = FakeTexParameteri;
        private static readonly TexImage2D TexImage2DDelegate = FakeTexImage2D;

        private static uint _nextTextureId;
        private static readonly List<uint> DeletedTextures = new List<uint>();

        private static void FakeGenTextures(int n, uint[] textures)
        {
            for (int i = 0; i < n && i < textures.Length; i++)
            {
                textures[i] = _nextTextureId++;
            }
        }

        private static void FakeDeleteTextures(int n, uint[] textures)
        {
            for (int i = 0; i < n && i < textures.Length; i++)
            {
                DeletedTextures.Add(textures[i]);
            }
        }

        private static void FakeBindTexture(TextureTarget target, uint texture)
        {
        }

        private static void FakeTexParameteri(TextureTarget target, TextureParameterName pname, TextureParameter param)
        {
        }

        private static void FakeTexImage2D(TextureTarget target, int level, PixelInternalFormat internalFormat,
            int width, int height, int border, PixelFormat format, PixelType type, IntPtr data)
        {
        }

        private static IntPtr Resolve(string name)
        {
            switch (name)
            {
                case "glGenTextures": return Marshal.GetFunctionPointerForDelegate(GenTexturesDelegate);
                case "glDeleteTextures": return Marshal.GetFunctionPointerForDelegate(DeleteTexturesDelegate);
                case "glBindTexture": return Marshal.GetFunctionPointerForDelegate(BindTextureDelegate);
                case "glTexParameteri": return Marshal.GetFunctionPointerForDelegate(TexParameteriDelegate);
                case "glTexImage2D": return Marshal.GetFunctionPointerForDelegate(TexImage2DDelegate);
                default: return IntPtr.Zero;
            }
        }

        /// <summary>
        ///     Verifies clearing the sprite cache deletes cached textures when the resolver generation
        ///     is unchanged and the delete call succeeds.
        /// </summary>
        [Fact]
        public void ClearSpriteTextureCache_WithStableGeneration_DeletesCachedTexture()
        {
            Gl.Initialize(Resolve);
            try
            {
                _nextTextureId = 10;
                DeletedTextures.Clear();
                Image dummy = Image.FromRgba(1, 1, new byte[4]);
                Image image = Image.FromRgba(2, 2, new byte[16]);
                TextureUploader.ResourceScaleProvider = null;
                TextureUploader.CreateTexture(dummy);
                TextureUploader.ClearSpriteTextureCache();

                uint texture = TextureUploader.GetOrCreateSpriteTexture("clear-success", () => image, out int width,
                    out int height);
                Assert.Equal(11u, texture);
                Assert.Equal(2, width);
                Assert.Equal(2, height);
                Assert.Equal(1, TextureUploader.CachedSpriteTextureCount);

                DeletedTextures.Clear();
                TextureUploader.ClearSpriteTextureCache();

                Assert.Contains(11u, DeletedTextures);
                Assert.Equal(0, TextureUploader.CachedSpriteTextureCount);
            }
            finally
            {
                TextureUploader.ClearSpriteTextureCache();
                Gl.Initialize(null);
            }
        }

        /// <summary>
        ///     Verifies downscaling a zero-height image produces a transparent one-pixel result with no
        ///     sampled source rows.
        /// </summary>
        [Fact]
        public void Downscale_ZeroHeightSource_UsesZeroSampleAlphaFallback()
        {
            Image source = Image.FromRgba(2, 0, Array.Empty<byte>());

            Image result = TextureUploader.Downscale(source, 0.5f);

            Assert.NotNull(result);
            Assert.Equal(1, result.Width);
            Assert.Equal(1, result.Height);
            Assert.All(result.Data, value => Assert.Equal(0, value));
        }
    }
}
