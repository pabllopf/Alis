using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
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
    ///     Covers texture upload, cache hit, release, expiration and resolver-generation invalidation paths of
    ///     <see cref="ImageLoader" /> using fake OpenGL delegates and an in-memory asset pack.
    /// </summary>
    public class ImageLoaderCacheAndLifecycleCoverageTests
    {
        private const string ResourceKey = "alis_image_loader.bmp";
        private const string ResourcePath = "folder/" + ResourceKey;

        private static readonly GenTextures GenTexturesDelegate = FakeGenTextures;
        private static readonly DeleteTextures DeleteTexturesDelegate = FakeDeleteTextures;
        private static readonly BindTexture BindTextureDelegate = FakeBindTexture;
        private static readonly TexParameteri TexParameteriDelegate = FakeTexParameteri;
        private static readonly TexImage2D TexImage2DDelegate = FakeTexImage2D;
        private static readonly GetString GenerateMipmapDelegate = FakeGenerateMipmap;

        private static uint _nextTextureId;
        private static bool _failBind;
        private static int _uploadCount;
        private static int _lastUploadWidth;
        private static int _lastUploadHeight;
        private static readonly List<uint> DeletedTextures = new List<uint>();

        /// <summary>
        ///     Registers an asset pack containing a valid BMP resource for the active test assembly.
        /// </summary>
        private static void RegisterAssets()
        {
            byte[] zip = CreateZipWithEntry(ResourceKey, CreateMinimalBmp24Bit(2, 2));
            Func<Stream> loader = () => new MemoryStream(zip, false);
            AssetRegistry.RegisterAssembly("ImageLoaderCoverage_" + Guid.NewGuid().ToString("N"), loader);
            AssetRegistry.RegisterAssembly("Alis.Core.Graphic.Test", loader);
            AssetRegistry.RegisterAssembly("Alis.Core.Graphic", loader);
        }

        /// <summary>
        ///     Verifies the uploaded texture is cached, reference counted and deleted after the final release.
        /// </summary>
        [Fact]
        public void ShouldUploadCacheReferenceCountAndDeleteTexture()
        {
            RegisterAssets();
            _nextTextureId = 500;
            _failBind = false;
            _uploadCount = 0;
            DeletedTextures.Clear();
            Gl.Initialize(Resolve);
            try
            {
                IntPtr first = ImageLoader.LoadTextureFromFile(ResourcePath);
                IntPtr second = ImageLoader.LoadTextureFromFile(ResourceKey.ToUpperInvariant());

                Assert.Equal((IntPtr) 500, first);
                Assert.Equal(first, second);
                Assert.Equal(1, _uploadCount);
                Assert.Equal(2, _lastUploadWidth);
                Assert.Equal(2, _lastUploadHeight);

                ImageLoader.ReleaseTexture(ResourceKey.ToUpperInvariant());
                Assert.Empty(DeletedTextures);

                ImageLoader.ReleaseTexture(ResourcePath);
                Assert.Equal(new[] {500u}, DeletedTextures);

                ImageLoader.ReleaseTexture(ResourcePath);
                Assert.Single(DeletedTextures);
            }
            finally
            {
                Gl.Initialize(null);
            }
        }

        /// <summary>
        ///     Verifies a failed upload deletes the generated texture and does not cache it.
        /// </summary>
        [Fact]
        public void ShouldDeleteCreatedTextureWhenUploadFails()
        {
            RegisterAssets();
            _nextTextureId = 700;
            _failBind = true;
            _uploadCount = 0;
            DeletedTextures.Clear();
            Gl.Initialize(Resolve);
            try
            {
                Assert.ThrowsAny<Exception>(() => ImageLoader.LoadTextureFromFile(ResourcePath));
                Assert.Equal(new[] {700u}, DeletedTextures);
                Assert.Equal(0, _uploadCount);
            }
            finally
            {
                _failBind = false;
                Gl.Initialize(null);
            }
        }

        /// <summary>
        ///     Verifies cleanup keeps a still-referenced texture and deletion occurs after the final release.
        /// </summary>
        [Fact]
        public void ShouldKeepReferencedEntryDuringCleanupAndDeleteAfterRelease()
        {
            RegisterAssets();
            _nextTextureId = 800;
            _failBind = false;
            _uploadCount = 0;
            DeletedTextures.Clear();
            Gl.Initialize(Resolve);
            try
            {
                IntPtr first = ImageLoader.LoadTextureFromFile(ResourcePath);

                ImageLoader.ClearUnused(TimeSpan.Zero);
                Assert.Empty(DeletedTextures);
                Assert.Equal(first, ImageLoader.LoadTextureFromFile(ResourcePath));
                Assert.Equal(1, _uploadCount);

                ImageLoader.ReleaseTexture(ResourcePath);
                Assert.Empty(DeletedTextures);
                ImageLoader.ReleaseTexture(ResourcePath);
                Assert.Equal(new[] {800u}, DeletedTextures);
            }
            finally
            {
                Gl.Initialize(null);
            }
        }

        /// <summary>
        ///     Verifies release discards stale cache state after a resolver generation change without deleting the old texture.
        /// </summary>
        [Fact]
        public void ShouldDiscardStaleCacheOnReleaseAfterResolverChange()
        {
            RegisterAssets();
            _nextTextureId = 900;
            _failBind = false;
            _uploadCount = 0;
            DeletedTextures.Clear();
            Gl.Initialize(Resolve);
            try
            {
                IntPtr first = ImageLoader.LoadTextureFromFile(ResourcePath);
                Assert.Equal((IntPtr) 900, first);

                Gl.Initialize(Resolve);
                ImageLoader.ReleaseTexture(ResourcePath);
                Assert.Empty(DeletedTextures);
                Assert.Equal((IntPtr) 901, ImageLoader.LoadTextureFromFile(ResourcePath));
            }
            finally
            {
                Gl.Initialize(null);
            }
        }

        /// <summary>
        ///     Verifies cleanup discards stale cache state after a resolver generation change without deleting the old texture.
        /// </summary>
        [Fact]
        public void ShouldDiscardStaleCacheOnClearUnusedAfterResolverChange()
        {
            RegisterAssets();
            _nextTextureId = 1000;
            _failBind = false;
            _uploadCount = 0;
            DeletedTextures.Clear();
            Gl.Initialize(Resolve);
            try
            {
                IntPtr first = ImageLoader.LoadTextureFromFile(ResourcePath);
                Assert.Equal((IntPtr) 1000, first);

                Gl.Initialize(Resolve);
                ImageLoader.ClearUnused(TimeSpan.Zero);
                Assert.Empty(DeletedTextures);
                Assert.Equal((IntPtr) 1001, ImageLoader.LoadTextureFromFile(ResourcePath));
            }
            finally
            {
                Gl.Initialize(null);
            }
        }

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
            _uploadCount++;
            _lastUploadWidth = width;
            _lastUploadHeight = height;
        }

        private static IntPtr FakeGenerateMipmap(StringName name) => IntPtr.Zero;

        private static IntPtr Resolve(string name)
        {
            switch (name)
            {
                case "glGenTextures": return Marshal.GetFunctionPointerForDelegate(GenTexturesDelegate);
                case "glDeleteTextures": return Marshal.GetFunctionPointerForDelegate(DeleteTexturesDelegate);
                case "glBindTexture": return _failBind ? IntPtr.Zero : Marshal.GetFunctionPointerForDelegate(BindTextureDelegate);
                case "glTexParameteri": return Marshal.GetFunctionPointerForDelegate(TexParameteriDelegate);
                case "glTexImage2D": return Marshal.GetFunctionPointerForDelegate(TexImage2DDelegate);
                case "glGenerateMipmap": return Marshal.GetFunctionPointerForDelegate(GenerateMipmapDelegate);
                default: return IntPtr.Zero;
            }
        }

        private static byte[] CreateZipWithEntry(string entryName, byte[] content)
        {
            using MemoryStream zipStream = new MemoryStream();
            using (ZipArchive archive = new ZipArchive(zipStream, ZipArchiveMode.Create, true))
            {
                ZipArchiveEntry entry = archive.CreateEntry(entryName, CompressionLevel.Optimal);
                using Stream entryStream = entry.Open();
                entryStream.Write(content, 0, content.Length);
            }

            return zipStream.ToArray();
        }

        private static byte[] CreateMinimalBmp24Bit(int width, int height)
        {
            int rowSize = (width * 3 + 3) / 4 * 4;
            int imageSize = rowSize * height;
            int fileSize = 54 + imageSize;
            byte[] bmp = new byte[fileSize];
            bmp[0] = (byte) 'B';
            bmp[1] = (byte) 'M';
            WriteLittleEndian(bmp, 2, (uint) fileSize);
            WriteLittleEndian(bmp, 10, 54);
            WriteLittleEndian(bmp, 14, 40);
            WriteLittleEndian(bmp, 18, (uint) width);
            WriteLittleEndian(bmp, 22, (uint) height);
            WriteLittleEndian(bmp, 26, 1);
            WriteLittleEndian(bmp, 28, 24);
            WriteLittleEndian(bmp, 34, (uint) imageSize);
            int pixelOffset = 54;
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    bmp[pixelOffset++] = 255;
                    bmp[pixelOffset++] = 128;
                    bmp[pixelOffset++] = 64;
                }

                while (pixelOffset < 54 + rowSize * (y + 1))
                {
                    bmp[pixelOffset++] = 0;
                }
            }

            return bmp;
        }

        private static void WriteLittleEndian(byte[] buffer, int offset, uint value)
        {
            buffer[offset] = (byte) value;
            buffer[offset + 1] = (byte) (value >> 8);
            buffer[offset + 2] = (byte) (value >> 16);
            buffer[offset + 3] = (byte) (value >> 24);
        }
    }
}
