using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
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
    ///     Covers cache insertion races, unreferenced entry expiration, null resource names and
    ///     texture upload cleanup in <see cref="ImageLoader" />.
    /// </summary>
    public class ImageLoaderRemainingCoverageTests
    {
        private static readonly GenTextures GenTexturesDelegate = FakeGenTextures;
        private static readonly DeleteTextures DeleteTexturesDelegate = FakeDeleteTextures;
        private static readonly BindTexture BindTextureDelegate = FakeBindTexture;
        private static readonly TexParameteri TexParameteriDelegate = FakeTexParameteri;
        private static readonly TexImage2D TexImage2DDelegate = FakeTexImage2D;
        private static readonly GetString GenerateMipmapDelegate = FakeGenerateMipmap;

        private static uint _nextTextureId;
        private static bool _reenterOnUpload;
        private static bool _reenterCompleted;
        private static IntPtr _innerTexture;
        private static string _reentrantResourcePath;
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
            if (_reenterOnUpload && !_reenterCompleted)
            {
                _reenterCompleted = true;
                _innerTexture = ImageLoader.LoadTextureFromFile(_reentrantResourcePath);
            }
        }

        private static IntPtr FakeGenerateMipmap(StringName name) => IntPtr.Zero;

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

        /// <summary>
        ///     Verifies a resource inserted while an upload is in progress is reused and the duplicate
        ///     texture is deleted.
        /// </summary>
        [Fact]
        public void LoadTextureFromFile_WhenCacheEntryAddedDuringUpload_ReusesExistingTexture()
        {
            FieldInfo activeField = typeof(AssetRegistry).GetField("<ActiveAssemblyName>k__BackingField",
                BindingFlags.NonPublic | BindingFlags.Static);
            Assert.NotNull(activeField);
            string previous = (string) activeField.GetValue(null);
            string assemblyName = "ImageLoaderRemediation_" + Guid.NewGuid().ToString("N");
            string resourceKey = "reentrant_" + Guid.NewGuid().ToString("N") + ".bmp";
            string resourcePath = "folder/" + resourceKey;
            byte[] zip = CoverageAssetFixtures.Zip((resourceKey, CoverageAssetFixtures.MinimalBmp(2, 2)));
            AssetRegistry.RegisterAssembly(assemblyName, () => new MemoryStream(zip, false));
            activeField.SetValue(null, assemblyName);
            _nextTextureId = 400;
            _reenterOnUpload = true;
            _reenterCompleted = false;
            _innerTexture = IntPtr.Zero;
            _reentrantResourcePath = resourcePath;
            DeletedTextures.Clear();
            Gl.Initialize(Resolve);
            try
            {
                IntPtr outer = ImageLoader.LoadTextureFromFile(resourcePath);

                Assert.Equal((IntPtr) 401, _innerTexture);
                Assert.Equal((IntPtr) 401, outer);
                Assert.Contains(400u, DeletedTextures);
                Assert.DoesNotContain(401u, DeletedTextures);
                Assert.Equal((IntPtr) 401, ImageLoader.LoadTextureFromFile(resourceKey));
            }
            finally
            {
                _reenterOnUpload = false;
                Gl.Initialize(null);
                activeField.SetValue(null, previous);
            }
        }

        /// <summary>
        ///     Verifies release handles null resource paths on a stale generation and cleanup removes
        ///     expired unreferenced entries while retaining fresh or referenced ones.
        /// </summary>
        [Fact]
        public void ReleaseNullAndClearUnused_ExpiredEntriesAreDeleted()
        {
            Gl.Initialize(Resolve);
            try
            {
                FieldInfo cacheField = typeof(ImageLoader).GetField("s_cache",
                    BindingFlags.Static | BindingFlags.NonPublic);
                FieldInfo generationField = typeof(ImageLoader).GetField("s_cacheGeneration",
                    BindingFlags.Static | BindingFlags.NonPublic);
                FieldInfo lockField = typeof(ImageLoader).GetField("s_lock",
                    BindingFlags.Static | BindingFlags.NonPublic);
                Assert.NotNull(cacheField);
                Assert.NotNull(generationField);
                Assert.NotNull(lockField);
                Dictionary<string, ImageLoader.CachedTexture> cache =
                    (Dictionary<string, ImageLoader.CachedTexture>) cacheField.GetValue(null);
                object gate = lockField.GetValue(null);
                int previousGeneration = (int) generationField.GetValue(null);
                lock (gate)
                {
                    List<KeyValuePair<string, ImageLoader.CachedTexture>> snapshot =
                        new List<KeyValuePair<string, ImageLoader.CachedTexture>>(cache);
                    try
                    {
                        generationField.SetValue(null, Gl.ResolverGeneration - 1);
                        Assert.Null(Record.Exception(() => ImageLoader.ReleaseTexture(null)));

                        cache.Clear();
                        DeletedTextures.Clear();
                        generationField.SetValue(null, Gl.ResolverGeneration);
                        DateTime now = DateTime.UtcNow;
                        cache["expired-zero"] = new ImageLoader.CachedTexture
                        {
                            TextureId = 501, RefCount = 0, LastAccessUtc = now - TimeSpan.FromHours(1)
                        };
                        cache["fresh-zero"] = new ImageLoader.CachedTexture
                        {
                            TextureId = 502, RefCount = 0, LastAccessUtc = now
                        };
                        cache["referenced-old"] = new ImageLoader.CachedTexture
                        {
                            TextureId = 503, RefCount = 3, LastAccessUtc = now - TimeSpan.FromHours(1)
                        };

                        ImageLoader.ClearUnused();

                        Assert.False(cache.ContainsKey("expired-zero"));
                        Assert.True(cache.ContainsKey("fresh-zero"));
                        Assert.True(cache.ContainsKey("referenced-old"));
                        Assert.Contains(501u, DeletedTextures);
                        Assert.DoesNotContain(502u, DeletedTextures);
                        Assert.DoesNotContain(503u, DeletedTextures);
                    }
                    finally
                    {
                        cache.Clear();
                        for (int i = 0; i < snapshot.Count; i++)
                        {
                            cache[snapshot[i].Key] = snapshot[i].Value;
                        }

                        generationField.SetValue(null, previousGeneration);
                    }
                }
            }
            finally
            {
                Gl.Initialize(null);
            }
        }
    }
}
