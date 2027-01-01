using System;
using System.IO;
using System.Reflection;
using System.Text;
using Alis.Core.Aspect.Memory;
using Alis.Core.Graphic;
using Xunit;

namespace Alis.Core.Graphic.Test
{
    /// <summary>
    ///     Covers file and embedded-asset loading, malformed chunk lengths and defensive PNG
    ///     validation branches of <see cref="TextureImageLoader" />.
    /// </summary>
    public class TextureImageLoaderRemainingCoverageTests
    {
        private static string WriteTempFile(byte[] content)
        {
            string path = Path.Combine(Path.GetTempPath(), "alis-texture-" + Guid.NewGuid().ToString("N") + ".bin");
            File.WriteAllBytes(path, content);
            return path;
        }

        /// <summary>
        ///     Verifies file loading decodes JPEG, PNG and BMP while malformed files fall back to the BMP
        ///     reader and fail with the expected exception.
        /// </summary>
        [Fact]
        public void LoadFile_DispatchesJpegPngAndBmpFormats()
        {
            string jpegPath = WriteTempFile(CoverageAssetFixtures.MinimalGrayscaleJpeg(8, 8));
            string pngPath = WriteTempFile(CoverageAssetFixtures.MinimalPng());
            string bmpPath = WriteTempFile(CoverageAssetFixtures.MinimalBmp(2, 2));
            string tinyPath = WriteTempFile(new byte[] { 1 });
            string shortPath = WriteTempFile(Encoding.ASCII.GetBytes("abcd"));
            try
            {
                Image jpeg = TextureImageLoader.LoadFile(jpegPath);
                Assert.Equal(8, jpeg.Width);
                Assert.Equal(8, jpeg.Height);
                Assert.Equal(128, jpeg.Data[0]);

                Image png = TextureImageLoader.LoadFile(pngPath);
                Assert.Equal(1, png.Width);
                Assert.Equal(10, png.Data[0]);
                Assert.Equal(20, png.Data[1]);
                Assert.Equal(30, png.Data[2]);
                Assert.Equal(255, png.Data[3]);

                Image bmp = TextureImageLoader.LoadFile(bmpPath);
                Assert.Equal(2, bmp.Width);
                Assert.Equal(255, bmp.Data[0]);

                Assert.Throws<InvalidDataException>(() => TextureImageLoader.LoadFile(tinyPath));
                Assert.Throws<InvalidDataException>(() => TextureImageLoader.LoadFile(shortPath));
            }
            finally
            {
                File.Delete(jpegPath);
                File.Delete(pngPath);
                File.Delete(bmpPath);
                File.Delete(tinyPath);
                File.Delete(shortPath);
            }
        }

        /// <summary>
        ///     Verifies embedded asset loading dispatches JPEG, PNG and BMP bytes and rejects tiny entries.
        /// </summary>
        [Fact]
        public void LoadEmbedded_DispatchesJpegPngBmpAndTinyFallback()
        {
            FieldInfo activeField = typeof(AssetRegistry).GetField("<ActiveAssemblyName>k__BackingField",
                BindingFlags.NonPublic | BindingFlags.Static);
            Assert.NotNull(activeField);
            string previous = (string) activeField.GetValue(null);
            string assemblyName = "TextureImageLoaderRemediation_" + Guid.NewGuid().ToString("N");
            byte[] zip = CoverageAssetFixtures.Zip(
                ("photo.jpg", CoverageAssetFixtures.MinimalGrayscaleJpeg(8, 8)),
                ("icon.png", CoverageAssetFixtures.MinimalPng()),
                ("tile.bmp", CoverageAssetFixtures.MinimalBmp(2, 2)),
                ("tiny.bin", new byte[] { 1 }));
            AssetRegistry.RegisterAssembly(assemblyName, () => new MemoryStream(zip, false));
            activeField.SetValue(null, assemblyName);
            try
            {
                Image jpeg = TextureImageLoader.LoadEmbedded("photo.jpg");
                Assert.Equal(8, jpeg.Width);
                Assert.Equal(128, jpeg.Data[0]);

                Image png = TextureImageLoader.LoadEmbedded("icon.png");
                Assert.Equal(1, png.Width);
                Assert.Equal(10, png.Data[0]);
                Assert.Equal(255, png.Data[3]);

                Image bmp = TextureImageLoader.LoadEmbedded("tile.bmp");
                Assert.Equal(2, bmp.Height);
                Assert.Equal(255, bmp.Data[0]);

                Assert.Throws<InvalidDataException>(() => TextureImageLoader.LoadEmbedded("tiny.bin"));
            }
            finally
            {
                activeField.SetValue(null, previous);
            }
        }

        /// <summary>
        ///     Verifies short non-JPEG byte buffers use the managed BMP loader and fail on invalid headers.
        /// </summary>
        [Fact]
        public void LoadBytes_ShortNonJpeg_ReachesFallbackValidation()
        {
            Assert.Throws<InvalidDataException>(() =>
                TextureImageLoader.LoadBytes(new byte[] { 1, 2, 3, 4 }));
        }

        /// <summary>
        ///     Verifies negative PNG chunk lengths are rejected before payload parsing.
        /// </summary>
        [Fact]
        public void LoadBytes_NegativePngChunkLength_ThrowsInvalidChunkLength()
        {
            byte[] png = new byte[16];
            byte[] signature = { 137, 80, 78, 71, 13, 10, 26, 10 };
            Buffer.BlockCopy(signature, 0, png, 0, signature.Length);
            png[8] = 0xFF;
            png[9] = 0xFF;
            png[10] = 0xFF;
            png[11] = 0xFF;
            Encoding.ASCII.GetBytes("IHDR").CopyTo(png, 12);

            InvalidDataException error = Assert.Throws<InvalidDataException>(() =>
                TextureImageLoader.LoadBytes(png));
            Assert.Contains("Invalid PNG chunk length", error.Message);
        }

        /// <summary>
        ///     Verifies private PNG helpers handle null, short and invalid inputs and default bit depths.
        /// </summary>
        [Fact]
        public void PrivatePngHelpers_InvalidInputsAndDefaultBitDepth_BehaveAsDocumented()
        {
            MethodInfo isPng = typeof(TextureImageLoader).GetMethod("IsPng",
                BindingFlags.Static | BindingFlags.NonPublic);
            Assert.NotNull(isPng);
            Assert.Equal(false, isPng.Invoke(null, new object[] { null }));
            Assert.Equal(false, isPng.Invoke(null, new object[] { new byte[4] }));

            MethodInfo decodePng = typeof(TextureImageLoader).GetMethod("DecodePng",
                BindingFlags.Static | BindingFlags.NonPublic, null, new[] { typeof(byte[]) }, null);
            Assert.NotNull(decodePng);
            AssertInvalidData(() => decodePng.Invoke(null, new object[] { null }));
            AssertInvalidData(() => decodePng.Invoke(null, new object[] { new byte[4] }));
            AssertInvalidData(() => decodePng.Invoke(null, new object[] { new byte[8] }));

            MethodInfo openZlib = typeof(TextureImageLoader).GetMethod("OpenZlibStream",
                BindingFlags.Static | BindingFlags.NonPublic);
            Assert.NotNull(openZlib);
            AssertInvalidData(() => openZlib.Invoke(null, new object[] { null }));
            AssertInvalidData(() => openZlib.Invoke(null, new object[] { new byte[3] }));

            MethodInfo readSample = typeof(TextureImageLoader).GetMethod("ReadPngSample",
                BindingFlags.Static | BindingFlags.NonPublic);
            Assert.NotNull(readSample);
            object sample = readSample.Invoke(null, new object[] { new byte[] { 0x20 }, 0, 3, true });
            Assert.Equal(1, sample);
        }

        /// <summary>
        ///     Asserts that a reflected invocation throws <see cref="InvalidDataException" />.
        /// </summary>
        /// <param name="action">Invocation action.</param>
        private static void AssertInvalidData(Action action)
        {
            TargetInvocationException error = Assert.Throws<TargetInvocationException>(action);
            Assert.IsType<InvalidDataException>(error.InnerException);
        }
    }
}
