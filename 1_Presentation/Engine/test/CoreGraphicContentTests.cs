using System;
using Alis.Core.Graphic;
using Xunit;

namespace Alis.App.Engine.Test
{
    /// <summary>Tests for content/graphics utilities moved into Alis.Core.Graphic.</summary>
    public class CoreGraphicContentTests
    {
        [Fact]
        public void TextureImageLoader_DecodesPngThroughPortableZlibFallback()
        {
            byte[] png = Convert.FromBase64String(
                "iVBORw0KGgoAAAANSUhEUgAAAAIAAAACCAYAAABytg0kAAAAFElEQVR4nGP4z8DwHwyBNBAw/AcAR8oI+ItOQ4UAAAAASUVORK5CYII=");
            Image image = TextureImageLoader.LoadBytes(png);
            Assert.Equal(2, image.Width);
            Assert.Equal(2, image.Height);
            Assert.Equal(16, image.Data.Length);
            // Pixel (0,0) red, (1,0) green, (0,1) blue, (1,1) yellow (RGBA).
            Assert.Equal(255, image.Data[0]);
            Assert.Equal(0, image.Data[1]);
            Assert.Equal(0, image.Data[2]);
            Assert.Equal(255, image.Data[3]);
            Assert.Equal(0, image.Data[4]);
            Assert.Equal(255, image.Data[5]);
            Assert.Equal(0, image.Data[6]);
            Assert.Equal(0, image.Data[8]);
            Assert.Equal(0, image.Data[9]);
            Assert.Equal(255, image.Data[10]);
            Assert.Equal(255, image.Data[12]);
            Assert.Equal(255, image.Data[13]);
            Assert.Equal(0, image.Data[14]);
        }

        [Fact]
        public void TextureImageLoader_RejectsInvalidData()
        {
            Assert.Throws<System.IO.InvalidDataException>(() => TextureImageLoader.LoadBytes(new byte[] {1}));
            Assert.Throws<System.IO.InvalidDataException>(() => TextureImageLoader.LoadBytes(null));
        }
    }
}
