using System;
using System.IO;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Backends;
using Alis.Core.Graphic.Platforms;
using Moq;
using Xunit;

namespace Alis.Core.Graphic.Test
{
    /// <summary>
    ///     Covers the browser callback loading, project/embedded fallbacks, upload device routing,
    ///     filter changes, cache lifecycle and error tolerance of <see cref="TextureLibrary" />.
    /// </summary>
    public class TextureLibraryCoverageTests
    {
        private static byte[] CreateMinimalBmp24Bit(int width, int height)
        {
            int rowSize = (width * 3 + 3) / 4 * 4;
            int pixelDataSize = rowSize * height;
            int fileSize = 54 + pixelDataSize;
            byte[] bmp = new byte[fileSize];
            bmp[0] = (byte) 'B';
            bmp[1] = (byte) 'M';
            WriteUInt32(bmp, 2, (uint) fileSize);
            WriteUInt32(bmp, 10, 54u);
            WriteUInt32(bmp, 14, 40u);
            WriteUInt32(bmp, 18, (uint) width);
            WriteUInt32(bmp, 22, (uint) height);
            WriteUInt16(bmp, 26, 1);
            WriteUInt16(bmp, 28, 24);
            WriteUInt32(bmp, 34, (uint) pixelDataSize);
            int offset = 54;
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    bmp[offset++] = 255;
                    bmp[offset++] = 255;
                    bmp[offset++] = 255;
                }

                while (offset < 54 + rowSize * (y + 1))
                {
                    bmp[offset++] = 0;
                }
            }

            return bmp;
        }

        private static void WriteUInt32(byte[] buffer, int offset, uint value)
        {
            buffer[offset] = (byte) value;
            buffer[offset + 1] = (byte) (value >> 8);
            buffer[offset + 2] = (byte) (value >> 16);
            buffer[offset + 3] = (byte) (value >> 24);
        }

        private static void WriteUInt16(byte[] buffer, int offset, ushort value)
        {
            buffer[offset] = (byte) value;
            buffer[offset + 1] = (byte) (value >> 8);
        }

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
        ///     Verifies browser callback bytes are uploaded, cached and queryable by size.
        /// </summary>
        [Fact]
        public void GetOrLoad_WithBrowserBytes_UploadsCachesAndReportsImageSize()
        {
            PreserveGlobals(() =>
            {
                Mock<IGraphicsDevice> device = new Mock<IGraphicsDevice>();
                device.Setup(d => d.GenTexture()).Returns(7u);
                GraphicsRuntime.SetActive(null, device.Object);
                byte[] bmp = CreateMinimalBmp24Bit(2, 2);
                TextureLibrary.BrowserFileReader = (path, root) => path == "sprite.bmp" ? bmp : null;

                IntPtr first = TextureLibrary.GetOrLoad("sprite.bmp", "root");
                IntPtr second = TextureLibrary.GetOrLoad("sprite.bmp", "root");

                Assert.Equal((IntPtr) 7, first);
                Assert.Equal((IntPtr) 7, second);
                device.Verify(d => d.GenTexture(), Times.Once);
                device.Verify(d => d.ActiveTexture(0), Times.Once);
                device.Verify(d => d.BindTexture(7), Times.Once);
                device.Verify(d => d.UploadTexture2D(2, 2, It.IsAny<IntPtr>(), GraphicsTextureFilter.Linear, GraphicsTextureWrap.ClampToEdge), Times.Once);
                device.Verify(d => d.BindTexture(0), Times.Once);
                Assert.True(TextureLibrary.TryGetImageSize("sprite.bmp", "root", out int width, out int height));
                Assert.Equal(2, width);
                Assert.Equal(2, height);
                Assert.False(TextureLibrary.TryGetImageSize("missing.bmp", "root", out int missingWidth, out int missingHeight));
                Assert.Equal(0, missingWidth);
                Assert.Equal(0, missingHeight);
                Assert.False(TextureLibrary.TryGetImageSize("   ", "root", out _, out _));
            });
        }

        /// <summary>
        ///     Verifies invalid paths are rejected before invoking the browser callback.
        /// </summary>
        [Fact]
        public void GetOrLoad_WithInvalidPath_ReturnsZeroWithoutReading()
        {
            PreserveGlobals(() =>
            {
                int readerCalls = 0;
                TextureLibrary.BrowserFileReader = (path, root) =>
                {
                    readerCalls++;
                    return CreateMinimalBmp24Bit(1, 1);
                };

                Assert.Equal(IntPtr.Zero, TextureLibrary.GetOrLoad(null, "root"));
                Assert.Equal(IntPtr.Zero, TextureLibrary.GetOrLoad(string.Empty, "root"));
                Assert.Equal(IntPtr.Zero, TextureLibrary.GetOrLoad("   ", "root"));
                Assert.Equal(IntPtr.Zero, TextureLibrary.GetOrLoad("../escape.bmp", "root"));
                Assert.Equal(0, readerCalls);
            });
        }

        /// <summary>
        ///     Verifies failing browser and embedded lookups return zero without throwing.
        /// </summary>
        [Fact]
        public void GetOrLoad_WhenLoadersFail_ReturnsZero()
        {
            PreserveGlobals(() =>
            {
                TextureLibrary.BrowserFileReader = (path, root) => throw new InvalidOperationException("reader failed");
                Assert.Equal(IntPtr.Zero, TextureLibrary.GetOrLoad("folder/sprite.bmp", "/alis/browser-root"));
                Assert.Equal(IntPtr.Zero, TextureLibrary.GetOrLoad("sprite.bmp", "/alis/browser-root"));

                TextureLibrary.BrowserFileReader = (path, root) => new byte[0];
                Assert.Equal(IntPtr.Zero, TextureLibrary.GetOrLoad("sprite.bmp", null));
            });
        }

        /// <summary>
        ///     Verifies upload, delete and cache clearing route through the active device and tolerate failures.
        /// </summary>
        [Fact]
        public void UploadDeleteFilterAndClear_UseActiveDeviceAndTolerateFailures()
        {
            PreserveGlobals(() =>
            {
                Assert.Equal(IntPtr.Zero, TextureLibrary.Upload(null));
                GraphicsRuntime.SetActive(null, null);
                Image image = Image.FromRgba(2, 1, new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 });
                Assert.Equal(IntPtr.Zero, TextureLibrary.Upload(image));
                TextureLibrary.DeleteTexture((IntPtr) 5);
                TextureLibrary.DeleteTexture(IntPtr.Zero);

                Mock<IGraphicsDevice> device = new Mock<IGraphicsDevice>();
                device.Setup(d => d.GenTexture()).Returns(11u);
                GraphicsRuntime.SetActive(null, device.Object);
                Assert.Equal((IntPtr) 11, TextureLibrary.Upload(image));
                device.Verify(d => d.ActiveTexture(0), Times.Once);
                device.Verify(d => d.UploadTexture2D(2, 1, It.IsAny<IntPtr>(), GraphicsTextureFilter.Linear, GraphicsTextureWrap.ClampToEdge), Times.Once);
                device.Verify(d => d.BindTexture(0), Times.Once);

                TextureLibrary.DeleteTexture((IntPtr) 11);
                device.Verify(d => d.DeleteTexture(11), Times.Once);

                TextureLibrary.BrowserFileReader = (path, root) => path == "sprite.bmp" ? CreateMinimalBmp24Bit(2, 2) : null;
                Assert.Equal((IntPtr) 11, TextureLibrary.GetOrLoad("sprite.bmp", "root"));
                TextureLibrary.SetFilter(GraphicsTextureFilter.Linear);
                Assert.Equal(GraphicsTextureFilter.Linear, TextureLibrary.FilterMode);
                TextureLibrary.SetFilter(GraphicsTextureFilter.Nearest);
                Assert.Equal(GraphicsTextureFilter.Nearest, TextureLibrary.FilterMode);
                device.Verify(d => d.DeleteTexture(11), Times.AtLeast(2));

                Assert.Equal((IntPtr) 11, TextureLibrary.GetOrLoad("sprite.bmp", "root"));
                TextureLibrary.Clear();
                device.Verify(d => d.DeleteTexture(11), Times.AtLeast(3));
            });
        }

        /// <summary>
        ///     Verifies upload cleanup and cache operations ignore device failures.
        /// </summary>
        [Fact]
        public void DeviceFailures_AreIgnoredDuringUploadCleanupAndFilterReset()
        {
            PreserveGlobals(() =>
            {
                Image image = Image.FromRgba(1, 1, new byte[] { 1, 2, 3, 4 });
                Mock<IGraphicsDevice> uploadFails = new Mock<IGraphicsDevice>();
                uploadFails.Setup(d => d.GenTexture()).Returns(5u);
                uploadFails.Setup(d => d.UploadTexture2D(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<IntPtr>(),
                    It.IsAny<GraphicsTextureFilter>(), It.IsAny<GraphicsTextureWrap>())).Throws(new InvalidOperationException("upload"));
                uploadFails.Setup(d => d.DeleteTexture(It.IsAny<uint>())).Throws(new InvalidOperationException("delete"));
                GraphicsRuntime.SetActive(null, uploadFails.Object);

                Assert.Equal(IntPtr.Zero, TextureLibrary.Upload(image));
                uploadFails.Verify(d => d.DeleteTexture(5), Times.Once);
                uploadFails.Setup(d => d.UploadTexture2D(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<IntPtr>(),
                    It.IsAny<GraphicsTextureFilter>(), It.IsAny<GraphicsTextureWrap>()));

                TextureLibrary.BrowserFileReader = (path, root) => path == "sprite.bmp" ? CreateMinimalBmp24Bit(1, 1) : null;
                Assert.Equal((IntPtr) 5, TextureLibrary.GetOrLoad("sprite.bmp", "root"));
                Assert.Equal((IntPtr) 5, TextureLibrary.GetOrLoad("sprite.bmp", "root"));
                Assert.Null(Record.Exception(() => TextureLibrary.SetFilter(GraphicsTextureFilter.Nearest)));
                Assert.Equal((IntPtr) 5, TextureLibrary.GetOrLoad("sprite.bmp", "root"));
                Assert.Null(Record.Exception(() => TextureLibrary.Clear()));
                Assert.Null(Record.Exception(() => TextureLibrary.DeleteTexture((IntPtr) 5)));
            });
        }
    }
}
