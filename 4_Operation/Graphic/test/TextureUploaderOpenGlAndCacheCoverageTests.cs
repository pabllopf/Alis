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
    ///     Covers OpenGL texture upload, resource scaling, sprite cache hits, misses,
    ///     generation invalidation, releases and delete-failure tolerance.
    /// </summary>
    public class TextureUploaderOpenGlAndCacheCoverageTests
    {
        private static uint _nextTextureId = 1;
        private static bool _throwOnDelete;
        private static readonly List<uint> DeletedTextures = new List<uint>();
        private static int _lastUploadWidth;
        private static int _lastUploadHeight;
        private static int _bindCount;
        private static int _parameterCount;

        private static readonly GenTextures GenTexturesDelegate = FakeGenTextures;
        private static readonly DeleteTextures DeleteTexturesDelegate = FakeDeleteTextures;
        private static readonly BindTexture BindTextureDelegate = FakeBindTexture;
        private static readonly TexParameteri TexParameteriDelegate = FakeTexParameteri;
        private static readonly TexImage2D TexImage2DDelegate = FakeTexImage2D;

        private static void FakeGenTextures(int n, uint[] textures)
        {
            if (textures.Length > 0)
            {
                textures[0] = _nextTextureId;
                _nextTextureId++;
            }
        }

        private static void FakeDeleteTextures(int n, uint[] textures)
        {
            if (_throwOnDelete)
            {
                throw new InvalidOperationException("delete failed");
            }

            if (textures.Length > 0)
            {
                DeletedTextures.Add(textures[0]);
            }
        }

        private static void FakeBindTexture(TextureTarget target, uint texture)
        {
            _bindCount++;
        }

        private static void FakeTexParameteri(TextureTarget target, TextureParameterName pname, TextureParameter param)
        {
            _parameterCount++;
        }

        private static void FakeTexImage2D(TextureTarget target, int level, PixelInternalFormat internalFormat,
            int width, int height, int border, PixelFormat format, PixelType type, IntPtr data)
        {
            _lastUploadWidth = width;
            _lastUploadHeight = height;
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

        private static Image CreateImage(int width, int height)
        {
            byte[] data = new byte[width * height * 4];
            for (int i = 0; i < data.Length; i++)
            {
                data[i] = (byte) (i * 37);
            }

            return Image.FromRgba(width, height, data);
        }

        private static void WithFakeGl(Action action)
        {
            Func<string, float> previousProvider = TextureUploader.ResourceScaleProvider;
            _nextTextureId = 1;
            _throwOnDelete = false;
            DeletedTextures.Clear();
            _lastUploadWidth = 0;
            _lastUploadHeight = 0;
            _bindCount = 0;
            _parameterCount = 0;
            Gl.Initialize(Resolve);
            try
            {
                Gl.GlBindTexture(TextureTarget.Texture2D, 0);
                _bindCount = 0;
                _parameterCount = 0;
                TextureUploader.ClearSpriteTextureCache();
                action();
            }
            finally
            {
                TextureUploader.ResourceScaleProvider = previousProvider;
                TextureUploader.ClearSpriteTextureCache();
                Gl.Initialize(null);
            }
        }

        /// <summary>
        ///     Verifies textures upload at full or scaled dimensions depending on the resource
        ///     scale provider and invalid provider results.
        /// </summary>
        [Fact]
        public void CreateTexture_UploadsWithScaleProviderAndInvalidScaleFallbacks()
        {
            WithFakeGl(() =>
            {
                Image image = CreateImage(4, 4);
                TextureUploader.ResourceScaleProvider = _ => 0.5f;
                uint scaled = TextureUploader.CreateTexture(image, "sprite");
                Assert.Equal(1u, scaled);
                Assert.Equal(2, _lastUploadWidth);
                Assert.Equal(2, _lastUploadHeight);
                Assert.True(_bindCount > 0);
                Assert.True(_parameterCount >= 4);

                TextureUploader.ResourceScaleProvider = _ => throw new InvalidOperationException("provider failed");
                Assert.Equal(2u, TextureUploader.CreateTexture(image, "sprite"));
                Assert.Equal(4, _lastUploadWidth);
                Assert.Equal(4, _lastUploadHeight);

                TextureUploader.ResourceScaleProvider = _ => float.NaN;
                Assert.Equal(3u, TextureUploader.CreateTexture(image, "sprite"));
                Assert.Equal(4, _lastUploadWidth);

                TextureUploader.ResourceScaleProvider = _ => 2f;
                Assert.Equal(4u, TextureUploader.CreateTexture(image, "sprite"));
                Assert.Equal(4, _lastUploadWidth);

                TextureUploader.ResourceScaleProvider = _ => 0.999f;
                Assert.Equal(5u, TextureUploader.CreateTexture(image, "sprite"));
                Assert.Equal(4, _lastUploadWidth);

                bool invoked = false;
                TextureUploader.ResourceScaleProvider = _ =>
                {
                    invoked = true;
                    return 0.5f;
                };
                Assert.Equal(6u, TextureUploader.CreateTexture(image));
                Assert.False(invoked);
                Assert.Equal(4, _lastUploadWidth);
            });
        }

        /// <summary>
        ///     Verifies cache hits avoid duplicate loaders and generation changes clear stale entries.
        /// </summary>
        [Fact]
        public void SpriteCache_HitsMissesTenuresAndGenerationChanges()
        {
            WithFakeGl(() =>
            {
                Image image = CreateImage(4, 2);
                int loaderCalls = 0;
                uint first = TextureUploader.GetOrCreateSpriteTexture("hero", () =>
                {
                    loaderCalls++;
                    return image;
                }, out int width, out int height);
                Assert.Equal(1u, first);
                Assert.Equal(4, width);
                Assert.Equal(2, height);
                Assert.Equal(1, loaderCalls);
                Assert.Equal(1, TextureUploader.CachedSpriteTextureCount);

                uint second = TextureUploader.GetOrCreateSpriteTexture("hero", () =>
                {
                    loaderCalls++;
                    return image;
                }, out width, out height);
                Assert.Equal(first, second);
                Assert.Equal(1, loaderCalls);
                Assert.Equal(4, width);
                Assert.Equal(2, height);

                uint uncached = TextureUploader.GetOrCreateSpriteTexture(string.Empty, () => image,
                    out _, out _);
                Assert.Equal(2u, uncached);
                Assert.Equal(1, TextureUploader.CachedSpriteTextureCount);

                Assert.True(TextureUploader.ReleaseSpriteTexture("hero"));
                Assert.Contains(1u, DeletedTextures);
                Assert.Equal(0, TextureUploader.CachedSpriteTextureCount);
                Assert.False(TextureUploader.ReleaseSpriteTexture("hero"));

                _nextTextureId = 0;
                uint zeroTexture = TextureUploader.GetOrCreateSpriteTexture("zero", () => image, out _, out _);
                Assert.Equal(0u, zeroTexture);
                Assert.Equal(1, TextureUploader.CachedSpriteTextureCount);
                int deletesBefore = DeletedTextures.Count;
                Assert.True(TextureUploader.ReleaseSpriteTexture("zero"));
                Assert.Equal(deletesBefore, DeletedTextures.Count);

                _nextTextureId = 7;
                Assert.Equal(7u, TextureUploader.GetOrCreateSpriteTexture("clear-me", () => image, out _, out _));
                _nextTextureId = 8;
                Assert.Equal(8u, TextureUploader.GetOrCreateSpriteTexture("release-stale", () => image, out _, out _));
                Gl.Initialize(Resolve);
                Assert.False(TextureUploader.ReleaseSpriteTexture("release-stale"));
                Assert.Equal(0, TextureUploader.CachedSpriteTextureCount);

                _nextTextureId = 8;
                Assert.Equal(8u, TextureUploader.GetOrCreateSpriteTexture("clear-gen", () => image, out _, out _));
                Gl.Initialize(Resolve);
                TextureUploader.ClearSpriteTextureCache();
                Assert.Equal(0, TextureUploader.CachedSpriteTextureCount);
            });
        }

        /// <summary>
        ///     Verifies clear and release paths ignore GPU delete failures and skip zero handles.
        /// </summary>
        [Fact]
        public void SpriteCacheDeleteFailures_AreIgnoredAndZeroHandlesSkipped()
        {
            WithFakeGl(() =>
            {
                Image image = CreateImage(2, 2);
                _nextTextureId = 4;
                TextureUploader.GetOrCreateSpriteTexture("release-fail", () => image, out _, out _);
                _throwOnDelete = true;
                Assert.True(TextureUploader.ReleaseSpriteTexture("release-fail"));
                Assert.Equal(0, TextureUploader.CachedSpriteTextureCount);

                _nextTextureId = 0;
                TextureUploader.GetOrCreateSpriteTexture("zero-clear", () => image, out _, out _);
                TextureUploader.ClearSpriteTextureCache();
                Assert.Equal(0, TextureUploader.CachedSpriteTextureCount);

                _nextTextureId = 5;
                TextureUploader.GetOrCreateSpriteTexture("clear-fail", () => image, out _, out _);
                TextureUploader.ClearSpriteTextureCache();
                Assert.Equal(0, TextureUploader.CachedSpriteTextureCount);
                _throwOnDelete = false;
            });
        }
    }
}
