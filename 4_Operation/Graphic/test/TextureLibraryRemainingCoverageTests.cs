using System;
using System.Collections;
using System.IO;
using System.Reflection;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Backends;
using Alis.Core.Graphic.Platforms;
using Moq;
using Xunit;

namespace Alis.Core.Graphic.Test
{
    /// <summary>
    ///     Covers project-root texture loading, fallback and error paths, filter and cache branch
    ///     combinations, upload cleanup and image-size metadata of <see cref="TextureLibrary" />.
    /// </summary>
    public class TextureLibraryRemainingCoverageTests
    {
        private static void PreserveGlobals(Action action)
        {
            IGraphicsBackend previousBackend = GraphicsRuntime.Backend;
            IGraphicsDevice previousDevice = GraphicsRuntime.Device;
            INativePlatform previousPlatform = GraphicsRuntime.Platform;
            Func<string, string, byte[]> previousReader = TextureLibrary.BrowserFileReader;
            GraphicsTextureFilter previousFilter = TextureLibrary.FilterMode;
            TextureLibrary.ResetForContextRestore();
            try
            {
                action();
            }
            finally
            {
                TextureLibrary.BrowserFileReader = previousReader;
                TextureLibrary.ResetForContextRestore();
                TextureLibrary.SetFilter(previousFilter);
                TextureLibrary.Clear();
                GraphicsRuntime.SetActive(previousBackend, previousDevice, previousPlatform);
            }
        }

        /// <summary>
        ///     Verifies successful project-root loads, broken file recovery and invalid project roots.
        /// </summary>
        [Fact]
        public void GetOrLoad_ProjectRootFiles_SuccessBrokenAndInvalidRoots()
        {
            PreserveGlobals(() =>
            {
                string root = Path.Combine(Path.GetTempPath(), "alis-texroot-" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(Path.Combine(root, "Assets"));
                string missingName = "missing-" + Guid.NewGuid().ToString("N") + ".bmp";
                try
                {
                    File.WriteAllBytes(Path.Combine(root, "Assets", "good.bmp"), CoverageAssetFixtures.MinimalBmp(2, 2));
                    File.WriteAllBytes(Path.Combine(root, "Assets", "broken.bmp"), new byte[] { 1, 2, 3, 4 });
                    File.WriteAllBytes(Path.Combine(root, "direct.bmp"), CoverageAssetFixtures.MinimalBmp(3, 2));

                    Mock<IGraphicsDevice> device = new Mock<IGraphicsDevice>();
                    device.Setup(d => d.GenTexture()).Returns(21u);
                    GraphicsRuntime.SetActive(null, device.Object);
                    TextureLibrary.BrowserFileReader = null;

                    Assert.Equal((IntPtr) 21, TextureLibrary.GetOrLoad("good.bmp", root));
                    Assert.True(TextureLibrary.TryGetImageSize("good.bmp", root, out int width, out int height));
                    Assert.Equal(2, width);
                    Assert.Equal(2, height);
                    Assert.Equal((IntPtr) 21, TextureLibrary.GetOrLoad("direct.bmp", root));
                    Assert.Equal(IntPtr.Zero, TextureLibrary.GetOrLoad("broken.bmp", root));
                    Assert.Equal(IntPtr.Zero, TextureLibrary.GetOrLoad(missingName, "\0"));
                    Assert.False(TextureLibrary.TryGetImageSize(missingName, null, out int nullWidth, out int nullHeight));
                    Assert.Equal(0, nullWidth);
                    Assert.Equal(0, nullHeight);

                    MethodInfo loadImage = typeof(TextureLibrary).GetMethod("LoadImage",
                        BindingFlags.Static | BindingFlags.NonPublic);
                    Assert.NotNull(loadImage);
                    Assert.Null(loadImage.Invoke(null, new object[] { null, "root" }));
                }
                finally
                {
                    Directory.Delete(root, true);
                }
            });
        }

        /// <summary>
        ///     Verifies filter changes and cache clearing handle device and texture null combinations.
        /// </summary>
        [Fact]
        public void SetFilterAndClear_HandleZeroTexturesAndMissingDevices()
        {
            PreserveGlobals(() =>
            {
                Mock<IGraphicsDevice> device = new Mock<IGraphicsDevice>();
                device.Setup(d => d.GenTexture()).Returns(5u);
                Mock<IGraphicsDevice> zeroDevice = new Mock<IGraphicsDevice>();
                zeroDevice.Setup(d => d.GenTexture()).Returns(0u);

                GraphicsRuntime.SetActive(null, device.Object);
                TextureLibrary.BrowserFileReader = (path, root) => CoverageAssetFixtures.MinimalBmp(1, 1);
                Assert.Equal((IntPtr) 5, TextureLibrary.GetOrLoad("nonzero.bmp", "root"));
                GraphicsRuntime.SetActive(null, null);
                TextureLibrary.SetFilter(GraphicsTextureFilter.Nearest);
                Assert.Equal(GraphicsTextureFilter.Nearest, TextureLibrary.FilterMode);

                GraphicsRuntime.SetActive(null, zeroDevice.Object);
                Assert.Equal(IntPtr.Zero, TextureLibrary.GetOrLoad("zero.bmp", "root"));
                TextureLibrary.SetFilter(GraphicsTextureFilter.Linear);
                Assert.Equal(GraphicsTextureFilter.Linear, TextureLibrary.FilterMode);

                GraphicsRuntime.SetActive(null, device.Object);
                Assert.Equal((IntPtr) 5, TextureLibrary.GetOrLoad("clear-nonzero.bmp", "root"));
                GraphicsRuntime.SetActive(null, null);
                Assert.Null(Record.Exception(() => TextureLibrary.Clear()));

                GraphicsRuntime.SetActive(null, zeroDevice.Object);
                Assert.Equal(IntPtr.Zero, TextureLibrary.GetOrLoad("clear-zero.bmp", "root"));
                Assert.Null(Record.Exception(() => TextureLibrary.Clear()));
            });
        }

        /// <summary>
        ///     Verifies TryGetImageSize reports false when a cached texture has no decoded dimensions.
        /// </summary>
        [Fact]
        public void TryGetImageSize_CachedEntryWithoutImage_ReturnsFalse()
        {
            PreserveGlobals(() =>
            {
                Mock<IGraphicsDevice> device = new Mock<IGraphicsDevice>();
                device.Setup(d => d.GenTexture()).Returns(5u);
                GraphicsRuntime.SetActive(null, device.Object);
                TextureLibrary.BrowserFileReader = (path, root) => CoverageAssetFixtures.MinimalBmp(1, 1);
                Assert.Equal((IntPtr) 5, TextureLibrary.GetOrLoad("nosize.bmp", "root"));

                FieldInfo entriesField = typeof(TextureLibrary).GetField("Entries",
                    BindingFlags.Static | BindingFlags.NonPublic);
                Assert.NotNull(entriesField);
                IDictionary entries = (IDictionary) entriesField.GetValue(null);
                object entry = entries["root|nosize.bmp"];
                Assert.NotNull(entry);
                FieldInfo hasImageField = entry.GetType().GetField("HasImage",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                Assert.NotNull(hasImageField);
                hasImageField.SetValue(entry, false);

                Assert.False(TextureLibrary.TryGetImageSize("nosize.bmp", "root", out int width, out int height));
                Assert.Equal(0, width);
                Assert.Equal(0, height);
            });
        }

        /// <summary>
        ///     Verifies failed uploads delete the created texture when cleanup succeeds.
        /// </summary>
        [Fact]
        public void Upload_WhenUploadFailsAfterCreatingTexture_DeletesTexture()
        {
            PreserveGlobals(() =>
            {
                Mock<IGraphicsDevice> device = new Mock<IGraphicsDevice>();
                device.Setup(d => d.GenTexture()).Returns(6u);
                device.Setup(d => d.UploadTexture2D(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<IntPtr>(),
                    It.IsAny<GraphicsTextureFilter>(), It.IsAny<GraphicsTextureWrap>()))
                    .Throws(new InvalidOperationException("upload failed"));
                GraphicsRuntime.SetActive(null, device.Object);
                Image image = Image.FromRgba(1, 1, new byte[] { 1, 2, 3, 4 });

                Assert.Equal(IntPtr.Zero, TextureLibrary.Upload(image));
                device.Verify(d => d.DeleteTexture(6), Times.Once);
            });
        }
    }
}
