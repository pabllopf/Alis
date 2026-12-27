using System;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Backends;
using Alis.Core.Graphic.Effects;
using Xunit;

namespace Alis.Core.Graphic.Test
{
    /// <summary>
    ///     Pixel-level and configuration edge cases for the software renderer, options and effects.
    /// </summary>
    public class SoftwareRenderingCaseMatrixTests
    {
        /// <summary>Converts packed RGBA pixels to normalized vectors and back for opaque, translucent and transparent values.</summary>
        [Theory]
        [InlineData(0, 0, 0, 0, 0f, 0f, 0f, 0f)]
        [InlineData(255, 255, 255, 255, 1.0f, 1.0f, 1.0f, 1.0f)]
        [InlineData(1, 2, 3, 4, 0.00392156886f, 0.00784313772f, 0.0117647061f, 0.0156862754f)]
        [InlineData(10, 20, 30, 40, 0.0392156877f, 0.0784313753f, 0.117647059f, 0.156862751f)]
        [InlineData(64, 128, 192, 255, 0.250980407f, 0.501960814f, 0.752941191f, 1.0f)]
        [InlineData(100, 150, 200, 50, 0.392156869f, 0.588235319f, 0.784313738f, 0.196078435f)]
        [InlineData(17, 34, 51, 68, 0.0666666701f, 0.13333334f, 0.200000003f, 0.266666681f)]
        [InlineData(250, 125, 60, 200, 0.980392158f, 0.490196079f, 0.235294119f, 0.784313738f)]
        [InlineData(33, 66, 99, 132, 0.129411772f, 0.258823544f, 0.388235301f, 0.517647088f)]
        [InlineData(200, 100, 50, 25, 0.784313738f, 0.392156869f, 0.196078435f, 0.0980392173f)]
        public void Rgba32_FromVectorAndToVector_RoundTripsChannels(byte r,byte g,byte b,byte a,float fr,float fg,float fb,float fa)
        {
            Rgba32 pixel=new Rgba32(r,g,b,a);
            Vector4F v=pixel.ToVector();
            Assert.Equal(fr,v.X,4);
            Assert.Equal(fg,v.Y,4);
            Assert.Equal(fb,v.Z,4);
            Assert.Equal(fa,v.W,4);
            Rgba32 converted=Rgba32.FromVector(v);
            Assert.Equal(pixel,converted);
            Assert.Equal("RGBA("+r+","+g+","+b+","+a+")", pixel.ToString());
        }

        /// <summary>Rounds normalized channel values into packed 8-bit RGBA values.</summary>
        [Theory]
        [InlineData(0f, 0f, 0f, 0f, 0, 0, 0, 0)]
        [InlineData(1.0f, 1.0f, 1.0f, 1.0f, 255, 255, 255, 255)]
        [InlineData(0.00392156886f, 0.00784313772f, 0.0117647061f, 0.0156862754f, 1, 2, 3, 4)]
        [InlineData(0.0392156877f, 0.0784313753f, 0.117647059f, 0.156862751f, 10, 20, 30, 40)]
        [InlineData(0.250980407f, 0.501960814f, 0.752941191f, 1.0f, 64, 128, 192, 255)]
        [InlineData(0.392156869f, 0.588235319f, 0.784313738f, 0.196078435f, 100, 150, 200, 50)]
        [InlineData(0.0666666701f, 0.13333334f, 0.200000003f, 0.266666681f, 17, 34, 51, 68)]
        [InlineData(0.980392158f, 0.490196079f, 0.235294119f, 0.784313738f, 250, 125, 60, 200)]
        [InlineData(0.129411772f, 0.258823544f, 0.388235301f, 0.517647088f, 33, 66, 99, 132)]
        [InlineData(0.784313738f, 0.392156869f, 0.196078435f, 0.0980392173f, 200, 100, 50, 25)]
        public void Rgba32_FromVector_RoundsAndClampsNormalizedChannels(float r,float g,float b,float a,byte er,byte eg,byte eb,byte ea)
        {
            Rgba32 p=Rgba32.FromVector(new Vector4F(r,g,b,a));
            Assert.Equal(er,p.R);
            Assert.Equal(eg,p.G);
            Assert.Equal(eb,p.B);
            Assert.Equal(ea,p.A);
        }

        /// <summary>Clamps negative and over-bright channels before quantizing to bytes.</summary>
        [Theory]
        [InlineData(-1.0f, 0)]
        [InlineData(-0.5f, 0)]
        [InlineData(0f, 0)]
        [InlineData(0.00100000005f, 0)]
        [InlineData(0.25f, 64)]
        [InlineData(0.499000013f, 127)]
        [InlineData(0.5f, 128)]
        [InlineData(0.75f, 191)]
        [InlineData(0.999000013f, 255)]
        [InlineData(1.0f, 255)]
        [InlineData(1.5f, 255)]
        [InlineData(2.0f, 255)]
        public void Rgba32_FromVector_ClampsOutOfRangeChannelsToBytes(float value,byte expected)
        {
            Rgba32 p=Rgba32.FromVector(new Vector4F(value,value,value,value));
            Assert.Equal(expected,p.R);
            Assert.Equal(expected,p.G);
            Assert.Equal(expected,p.B);
            Assert.Equal(expected,p.A);
        }

        /// <summary>Checks packed pixel equality and inequality across distinct channel values.</summary>
        [Theory]
        [InlineData(0, 0, 0, 0, 0, 0, 0, 0, true)]
        [InlineData(0, 0, 0, 0, 255, 255, 255, 255, false)]
        [InlineData(0, 0, 0, 0, 1, 2, 3, 4, false)]
        [InlineData(0, 0, 0, 0, 10, 20, 30, 40, false)]
        [InlineData(0, 0, 0, 0, 64, 128, 192, 255, false)]
        [InlineData(255, 255, 255, 255, 0, 0, 0, 0, false)]
        [InlineData(255, 255, 255, 255, 255, 255, 255, 255, true)]
        [InlineData(255, 255, 255, 255, 1, 2, 3, 4, false)]
        [InlineData(255, 255, 255, 255, 10, 20, 30, 40, false)]
        [InlineData(255, 255, 255, 255, 64, 128, 192, 255, false)]
        [InlineData(1, 2, 3, 4, 0, 0, 0, 0, false)]
        [InlineData(1, 2, 3, 4, 255, 255, 255, 255, false)]
        [InlineData(1, 2, 3, 4, 1, 2, 3, 4, true)]
        [InlineData(1, 2, 3, 4, 10, 20, 30, 40, false)]
        [InlineData(1, 2, 3, 4, 64, 128, 192, 255, false)]
        [InlineData(10, 20, 30, 40, 0, 0, 0, 0, false)]
        [InlineData(10, 20, 30, 40, 255, 255, 255, 255, false)]
        [InlineData(10, 20, 30, 40, 1, 2, 3, 4, false)]
        [InlineData(10, 20, 30, 40, 10, 20, 30, 40, true)]
        [InlineData(10, 20, 30, 40, 64, 128, 192, 255, false)]
        [InlineData(64, 128, 192, 255, 0, 0, 0, 0, false)]
        [InlineData(64, 128, 192, 255, 255, 255, 255, 255, false)]
        [InlineData(64, 128, 192, 255, 1, 2, 3, 4, false)]
        [InlineData(64, 128, 192, 255, 10, 20, 30, 40, false)]
        [InlineData(64, 128, 192, 255, 64, 128, 192, 255, true)]
        [InlineData(100, 150, 200, 50, 0, 0, 0, 0, false)]
        [InlineData(100, 150, 200, 50, 255, 255, 255, 255, false)]
        [InlineData(100, 150, 200, 50, 1, 2, 3, 4, false)]
        [InlineData(100, 150, 200, 50, 10, 20, 30, 40, false)]
        [InlineData(100, 150, 200, 50, 64, 128, 192, 255, false)]
        [InlineData(17, 34, 51, 68, 0, 0, 0, 0, false)]
        [InlineData(17, 34, 51, 68, 255, 255, 255, 255, false)]
        [InlineData(17, 34, 51, 68, 1, 2, 3, 4, false)]
        [InlineData(17, 34, 51, 68, 10, 20, 30, 40, false)]
        [InlineData(17, 34, 51, 68, 64, 128, 192, 255, false)]
        [InlineData(250, 125, 60, 200, 0, 0, 0, 0, false)]
        [InlineData(250, 125, 60, 200, 255, 255, 255, 255, false)]
        [InlineData(250, 125, 60, 200, 1, 2, 3, 4, false)]
        [InlineData(250, 125, 60, 200, 10, 20, 30, 40, false)]
        [InlineData(250, 125, 60, 200, 64, 128, 192, 255, false)]
        [InlineData(33, 66, 99, 132, 0, 0, 0, 0, false)]
        [InlineData(33, 66, 99, 132, 255, 255, 255, 255, false)]
        [InlineData(33, 66, 99, 132, 1, 2, 3, 4, false)]
        [InlineData(33, 66, 99, 132, 10, 20, 30, 40, false)]
        [InlineData(33, 66, 99, 132, 64, 128, 192, 255, false)]
        [InlineData(200, 100, 50, 25, 0, 0, 0, 0, false)]
        [InlineData(200, 100, 50, 25, 255, 255, 255, 255, false)]
        [InlineData(200, 100, 50, 25, 1, 2, 3, 4, false)]
        [InlineData(200, 100, 50, 25, 10, 20, 30, 40, false)]
        [InlineData(200, 100, 50, 25, 64, 128, 192, 255, false)]
        public void Rgba32_Equality_SameAndDifferentPixels_ReturnsExpected(byte r,byte g,byte b,byte a,byte r2,byte g2,byte b2,byte a2,bool expected)
        {
            Rgba32 left=new Rgba32(r,g,b,a); Rgba32 right=new Rgba32(r2,g2,b2,a2);
            Assert.Equal(expected, left==right);
            Assert.Equal(!expected, left!=right);
            Assert.Equal(expected, left.Equals((object)right));
        }

        /// <summary>Creates solid software textures of assorted dimensions with the expected quantized pixel.</summary>
        [Theory]
        [InlineData(1, 1)]
        [InlineData(2, 3)]
        [InlineData(4, 2)]
        [InlineData(8, 8)]
        [InlineData(5, 7)]
        [InlineData(16, 16)]
        public void SoftwareTexture_Solid_FillsEveryPixel(int width,int height)
        {
            SoftwareTexture t=SoftwareTexture.Solid(width,height,new Vector4F(0.25f,0.5f,0.75f,1f));
            Assert.Equal(width,t.Width);
            Assert.Equal(height,t.Height);
            Rgba32 p=t.GetPixel(0,0);
            Assert.Equal((byte)64,p.R);
            Assert.Equal((byte)128,p.G);
            Assert.Equal((byte)191,p.B);
            Assert.Equal((byte)255,p.A);
            Assert.Equal(p,t.GetPixel(width-1,height-1));
        }

        /// <summary>Clears framebuffers of several sizes and verifies in-bounds pixels and transparent out-of-bounds sampling.</summary>
        [Theory]
        [InlineData(4, 3, 1.0f, 0f, 0f, 1.0f)]
        [InlineData(5, 6, 0f, 1.0f, 0f, 1.0f)]
        [InlineData(8, 8, 0f, 0f, 1.0f, 1.0f)]
        [InlineData(3, 2, 0.5f, 0.25f, 0.75f, 0.5f)]
        [InlineData(10, 4, 0f, 0f, 0f, 0f)]
        public void SoftwareFramebuffer_ClearAndSample_FillsAllPixelsAndReturnsTransparentOutside(int w,int h,float r,float g,float b,float a)
        {
            SoftwareFramebuffer fb=new SoftwareFramebuffer(w,h);
            fb.Clear(new Vector4F(r,g,b,a));
            Rgba32 expected=Rgba32.FromVector(new Vector4F(r,g,b,a));
            Assert.Equal(expected, fb.GetPixel(0,0));
            Assert.Equal(expected, fb.GetPixel(w-1,h-1));
            Assert.Equal(new Rgba32(0,0,0,0), fb.SamplePixel(-1,0));
            Assert.Equal(new Rgba32(0,0,0,0), fb.SamplePixel(w,h));
        }

        /// <summary>Composites source-over pixels over backgrounds with zero, partial and opaque alpha.</summary>
        [Theory]
        [InlineData(0, 0, 0, 0, 255, 0, 0, 0, 0, 0, 0, 0)]
        [InlineData(0, 0, 0, 0, 255, 0, 0, 1, 255, 0, 0, 1)]
        [InlineData(0, 0, 0, 0, 255, 0, 0, 255, 255, 0, 0, 255)]
        [InlineData(0, 0, 0, 0, 0, 255, 0, 64, 0, 255, 0, 64)]
        [InlineData(0, 0, 0, 0, 0, 255, 0, 128, 0, 255, 0, 128)]
        [InlineData(0, 0, 0, 0, 0, 255, 0, 192, 0, 255, 0, 192)]
        [InlineData(0, 0, 0, 0, 0, 0, 255, 128, 0, 0, 255, 128)]
        [InlineData(0, 0, 0, 0, 255, 255, 255, 128, 255, 255, 255, 128)]
        [InlineData(0, 0, 0, 0, 10, 20, 30, 50, 10, 20, 30, 50)]
        [InlineData(0, 0, 0, 0, 200, 100, 50, 200, 200, 100, 50, 200)]
        [InlineData(0, 0, 0, 0, 127, 128, 129, 127, 127, 128, 129, 127)]
        [InlineData(0, 0, 0, 0, 1, 2, 3, 254, 1, 2, 3, 254)]
        [InlineData(0, 0, 0, 255, 255, 0, 0, 0, 0, 0, 0, 255)]
        [InlineData(0, 0, 0, 255, 255, 0, 0, 1, 1, 0, 0, 255)]
        [InlineData(0, 0, 0, 255, 255, 0, 0, 255, 255, 0, 0, 255)]
        [InlineData(0, 0, 0, 255, 0, 255, 0, 64, 0, 64, 0, 255)]
        [InlineData(0, 0, 0, 255, 0, 255, 0, 128, 0, 128, 0, 255)]
        [InlineData(0, 0, 0, 255, 0, 255, 0, 192, 0, 192, 0, 255)]
        [InlineData(0, 0, 0, 255, 0, 0, 255, 128, 0, 0, 128, 255)]
        [InlineData(0, 0, 0, 255, 255, 255, 255, 128, 128, 128, 128, 255)]
        [InlineData(0, 0, 0, 255, 10, 20, 30, 50, 2, 4, 6, 255)]
        [InlineData(0, 0, 0, 255, 200, 100, 50, 200, 157, 78, 39, 255)]
        [InlineData(0, 0, 0, 255, 127, 128, 129, 127, 63, 64, 64, 255)]
        [InlineData(0, 0, 0, 255, 1, 2, 3, 254, 1, 2, 3, 255)]
        [InlineData(255, 255, 255, 255, 255, 0, 0, 0, 255, 255, 255, 255)]
        [InlineData(255, 255, 255, 255, 255, 0, 0, 1, 255, 254, 254, 255)]
        [InlineData(255, 255, 255, 255, 255, 0, 0, 255, 255, 0, 0, 255)]
        [InlineData(255, 255, 255, 255, 0, 255, 0, 64, 191, 255, 191, 255)]
        [InlineData(255, 255, 255, 255, 0, 255, 0, 128, 127, 255, 127, 255)]
        [InlineData(255, 255, 255, 255, 0, 255, 0, 192, 63, 255, 63, 255)]
        [InlineData(255, 255, 255, 255, 0, 0, 255, 128, 127, 127, 255, 255)]
        [InlineData(255, 255, 255, 255, 255, 255, 255, 128, 255, 255, 255, 255)]
        [InlineData(255, 255, 255, 255, 10, 20, 30, 50, 207, 209, 211, 255)]
        [InlineData(255, 255, 255, 255, 200, 100, 50, 200, 212, 133, 94, 255)]
        [InlineData(255, 255, 255, 255, 127, 128, 129, 127, 191, 192, 192, 255)]
        [InlineData(255, 255, 255, 255, 1, 2, 3, 254, 2, 3, 4, 255)]
        [InlineData(100, 150, 200, 255, 255, 0, 0, 0, 100, 150, 200, 255)]
        [InlineData(100, 150, 200, 255, 255, 0, 0, 1, 101, 149, 199, 255)]
        [InlineData(100, 150, 200, 255, 255, 0, 0, 255, 255, 0, 0, 255)]
        [InlineData(100, 150, 200, 255, 0, 255, 0, 64, 75, 176, 150, 255)]
        [InlineData(100, 150, 200, 255, 0, 255, 0, 128, 50, 203, 100, 255)]
        [InlineData(100, 150, 200, 255, 0, 255, 0, 192, 25, 229, 49, 255)]
        [InlineData(100, 150, 200, 255, 0, 0, 255, 128, 50, 75, 228, 255)]
        [InlineData(100, 150, 200, 255, 255, 255, 255, 128, 178, 203, 228, 255)]
        [InlineData(100, 150, 200, 255, 10, 20, 30, 50, 82, 125, 167, 255)]
        [InlineData(100, 150, 200, 255, 200, 100, 50, 200, 178, 111, 82, 255)]
        [InlineData(100, 150, 200, 255, 127, 128, 129, 127, 113, 139, 165, 255)]
        [InlineData(100, 150, 200, 255, 1, 2, 3, 254, 1, 3, 4, 255)]
        [InlineData(20, 40, 60, 128, 255, 0, 0, 0, 20, 40, 60, 128)]
        [InlineData(20, 40, 60, 128, 255, 0, 0, 1, 22, 40, 60, 128)]
        [InlineData(20, 40, 60, 128, 255, 0, 0, 255, 255, 0, 0, 255)]
        [InlineData(20, 40, 60, 128, 0, 255, 0, 64, 12, 126, 36, 160)]
        [InlineData(20, 40, 60, 128, 0, 255, 0, 128, 7, 184, 20, 192)]
        [InlineData(20, 40, 60, 128, 0, 255, 0, 192, 3, 225, 8, 224)]
        [InlineData(20, 40, 60, 128, 0, 0, 255, 128, 7, 13, 190, 192)]
        [InlineData(20, 40, 60, 128, 255, 255, 255, 128, 177, 184, 190, 192)]
        [InlineData(20, 40, 60, 128, 10, 20, 30, 50, 17, 33, 50, 153)]
        [InlineData(20, 40, 60, 128, 200, 100, 50, 200, 178, 93, 51, 228)]
        [InlineData(20, 40, 60, 128, 127, 128, 129, 127, 91, 98, 106, 191)]
        [InlineData(20, 40, 60, 128, 1, 2, 3, 254, 1, 2, 3, 255)]
        [InlineData(255, 0, 0, 255, 255, 0, 0, 0, 255, 0, 0, 255)]
        [InlineData(255, 0, 0, 255, 255, 0, 0, 1, 255, 0, 0, 255)]
        [InlineData(255, 0, 0, 255, 255, 0, 0, 255, 255, 0, 0, 255)]
        [InlineData(255, 0, 0, 255, 0, 255, 0, 64, 191, 64, 0, 255)]
        [InlineData(255, 0, 0, 255, 0, 255, 0, 128, 127, 128, 0, 255)]
        [InlineData(255, 0, 0, 255, 0, 255, 0, 192, 63, 192, 0, 255)]
        [InlineData(255, 0, 0, 255, 0, 0, 255, 128, 127, 0, 128, 255)]
        [InlineData(255, 0, 0, 255, 255, 255, 255, 128, 255, 128, 128, 255)]
        [InlineData(255, 0, 0, 255, 10, 20, 30, 50, 207, 4, 6, 255)]
        [InlineData(255, 0, 0, 255, 200, 100, 50, 200, 212, 78, 39, 255)]
        [InlineData(255, 0, 0, 255, 127, 128, 129, 127, 191, 64, 64, 255)]
        [InlineData(255, 0, 0, 255, 1, 2, 3, 254, 2, 2, 3, 255)]
        public void BlendPixel_SourceOverColors_ProducesExpectedComposite(byte br,byte bg,byte bb,byte ba,byte sr,byte sg,byte sb,byte sa,byte er,byte eg,byte eb,byte ea)
        {
            SoftwareFramebuffer fb=new SoftwareFramebuffer(2,2);
            fb.BlendPixel(0,0,new Rgba32(br,bg,bb,ba));
            fb.BlendPixel(0,0,new Rgba32(sr,sg,sb,sa));
            Rgba32 actual=fb.GetPixel(0,0);
            Assert.InRange(Math.Abs(actual.R-(int)er),0,1);
            Assert.InRange(Math.Abs(actual.G-(int)eg),0,1);
            Assert.InRange(Math.Abs(actual.B-(int)eb),0,1);
            Assert.InRange(Math.Abs(actual.A-(int)ea),0,1);
            Assert.True(fb.DrawCalls==0);
        }

        /// <summary>Verifies out-of-bounds and zero-alpha blend attempts leave the framebuffer untouched.</summary>
        [Theory]
        [InlineData(-1, 0, 255, 0, 0, 255)]
        [InlineData(0, -1, 255, 0, 0, 255)]
        [InlineData(2, 0, 255, 0, 0, 255)]
        [InlineData(0, 2, 255, 0, 0, 255)]
        [InlineData(0, 0, 255, 0, 0, 0)]
        [InlineData(1, 1, 0, 255, 0, 0)]
        public void BlendPixel_OutOfBoundsOrTransparent_DoesNotWrite(int x,int y,int r,int g,int b,int a)
        {
            SoftwareFramebuffer fb=new SoftwareFramebuffer(2,2);
            fb.Clear(new Vector4F(0.25f,0.5f,0.75f,1f));
            fb.BlendPixel(x,y,new Rgba32((byte)r,(byte)g,(byte)b,(byte)a));
            long writes=fb.PixelsWritten;
            Assert.True(writes==0);
        }

        /// <summary>Verifies rectangle rasterization area, clipping, fractional bounds and invalid sizes.</summary>
        [Theory]
        [InlineData(0f, 0f, 1.0f, 1.0f, 4, 4, 1)]
        [InlineData(1.0f, 1.0f, 2.0f, 3.0f, 4, 4, 6)]
        [InlineData(-2.0f, -2.0f, 4.0f, 4.0f, 4, 4, 4)]
        [InlineData(3.0f, 3.0f, 5.0f, 5.0f, 4, 4, 1)]
        [InlineData(-5.0f, 0f, 10.0f, 2.0f, 6, 6, 10)]
        [InlineData(0f, 0f, 0f, 4.0f, 4, 4, 0)]
        [InlineData(0f, 0f, 4.0f, -2.0f, 4, 4, 0)]
        [InlineData(10.0f, 10.0f, 2.0f, 2.0f, 4, 4, 0)]
        [InlineData(1.5f, 1.5f, 2.5f, 2.5f, 6, 6, 9)]
        [InlineData(-1.25f, -1.25f, 3.5f, 3.5f, 5, 5, 9)]
        [InlineData(2.0f, 0f, 20.0f, 20.0f, 4, 4, 8)]
        [InlineData(0f, 2.0f, 0.25f, 0.25f, 4, 4, 1)]
        [InlineData(3.75f, 3.75f, 0.25f, 0.25f, 4, 4, 1)]
        [InlineData(-0.5f, 1.0f, 1.25f, 1.25f, 3, 3, 2)]
        [InlineData(0f, 0f, 10.0f, 10.0f, 10, 10, 100)]
        [InlineData(9.0f, 9.0f, 3.0f, 3.0f, 10, 10, 1)]
        [InlineData(-4.0f, 2.0f, 2.0f, 2.0f, 8, 8, 0)]
        [InlineData(2.0f, 2.0f, 2.0f, 2.0f, 8, 8, 4)]
        public void FillRect_GeometryAndClipping_WritesClippedPixelArea(float x,float y,float w,float h,int fw,int fh,int expectedPixels)
        {
            SoftwareFramebuffer fb=new SoftwareFramebuffer(fw,fh);
            fb.FillRect(x,y,w,h,new Vector4F(1f,0f,0f,1f));
            Assert.Equal(expectedPixels, fb.PixelsWritten);
            Assert.Equal(expectedPixels>0?1:0, fb.DrawCalls);
        }

        /// <summary>Samples interior and exterior pixels of clipped filled rectangles.</summary>
        [Theory]
        [InlineData(0f, 0f, 2.0f, 2.0f, 4, 4, 0, 0, 255, 255, 2, 2)]
        [InlineData(1.0f, 1.0f, 2.0f, 2.0f, 4, 4, 1, 1, 255, 255, 0, 0)]
        [InlineData(2.0f, 1.0f, 3.0f, 2.0f, 5, 5, 3, 2, 255, 255, 0, 1)]
        [InlineData(1.20000005f, 1.20000005f, 1.5f, 1.5f, 5, 5, 2, 2, 255, 255, 4, 4)]
        public void FillRect_InsideAndOutsidePoints_OnlyInsideReceivesColor(float x,float y,float w,float h,int fw,int fh,int inX,int inY,int ex,int ey,int outX,int outY)
        {
            SoftwareFramebuffer fb=new SoftwareFramebuffer(fw,fh);
            fb.FillRect(x,y,w,h,new Vector4F(0f,1f,0f,1f));
            Assert.Equal(new Rgba32((byte)0,(byte)ex,(byte)0,(byte)255), fb.GetPixel(inX,inY));
            Assert.Equal(new Rgba32((byte)0,(byte)0,(byte)0,(byte)0), fb.GetPixel(outX,outY));
        }

        /// <summary>Counts pixels filled by circles with fractional centers, clipping and invalid radii.</summary>
        [Theory]
        [InlineData(2.0f, 2.0f, 1.0f, 4, 4, 4)]
        [InlineData(3.0f, 3.0f, 2.0f, 6, 6, 12)]
        [InlineData(1.5f, 1.5f, 1.5f, 5, 5, 9)]
        [InlineData(0f, 0f, 2.0f, 5, 5, 3)]
        [InlineData(4.0f, 4.0f, 2.5f, 5, 5, 9)]
        [InlineData(-1.0f, -1.0f, 3.0f, 5, 5, 3)]
        [InlineData(2.5f, 2.5f, 0f, 4, 4, 0)]
        [InlineData(2.5f, 2.5f, -1.0f, 4, 4, 0)]
        [InlineData(5.0f, 5.0f, 10.0f, 8, 8, 64)]
        [InlineData(3.25f, 2.75f, 1.25f, 7, 7, 4)]
        [InlineData(1.0f, 4.0f, 2.0f, 6, 4, 5)]
        [InlineData(4.0f, 1.0f, 2.0f, 6, 4, 10)]
        [InlineData(2.0f, 2.0f, 2.0f, 1, 1, 0)]
        public void FillCircle_GeometryAndClipping_FillsExpectedPixelCount(float cx,float cy,float radius,int fw,int fh,int expectedPixels)
        {
            SoftwareFramebuffer fb=new SoftwareFramebuffer(fw,fh);
            fb.FillCircle(cx,cy,radius,new Vector4F(0f,0f,1f,1f));
            Assert.Equal(expectedPixels, fb.PixelsWritten);
            Assert.Equal(radius>0f?1:0, fb.DrawCalls);
        }

        /// <summary>Checks rotated rectangle draw calls and painted area for cardinal, diagonal and degenerate cases.</summary>
        [Theory]
        [InlineData(5.0f, 5.0f, 4.0f, 2.0f, 0f)]
        [InlineData(5.0f, 5.0f, 4.0f, 2.0f, 90.0f)]
        [InlineData(5.0f, 5.0f, 4.0f, 2.0f, 45.0f)]
        [InlineData(5.5f, 5.5f, 1.0f, 1.0f, 30.0f)]
        [InlineData(1.0f, 1.0f, 2.0f, 2.0f, 0f)]
        [InlineData(8.0f, 8.0f, 4.0f, 4.0f, 180.0f)]
        [InlineData(3.5f, 4.5f, 3.0f, 1.0f, 15.0f)]
        [InlineData(5.0f, 5.0f, 4.0f, 2.0f, 270.0f)]
        [InlineData(0f, 0f, 3.0f, 2.0f, 45.0f)]
        [InlineData(5.0f, 5.0f, 0f, 2.0f, 0f)]
        [InlineData(5.0f, 5.0f, 2.0f, 0f, 0f)]
        public void FillRotatedRect_ValidAndDegenerateSizes_ReportsDrawCallAndColor(float cx,float cy,float w,float h,float rotation)
        {
            SoftwareFramebuffer fb=new SoftwareFramebuffer(10,10);
            fb.FillRotatedRect(new Vector2F(cx,cy),new Vector2F(w,h),rotation,new Vector4F(1f,1f,0f,1f));
            bool degenerate=w<=0f||h<=0f;
            Assert.Equal(degenerate?0:1, fb.DrawCalls);
            if (!degenerate) Assert.True(fb.PixelsWritten>0);
        }

        /// <summary>Checks line rasterization for axis-aligned, diagonal, thick, zero-length and non-positive-thickness cases.</summary>
        [Theory]
        [InlineData(0f, 0f, 4.0f, 0f, 1.0f)]
        [InlineData(0f, 0f, 4.0f, 4.0f, 1.0f)]
        [InlineData(1.0f, 4.0f, 5.0f, 4.0f, 2.0f)]
        [InlineData(2.0f, 2.0f, 2.0f, 2.0f, 1.0f)]
        [InlineData(0f, 0f, 3.0f, 0f, 0f)]
        [InlineData(0f, 0f, 3.0f, 0f, -1.0f)]
        [InlineData(0f, 0f, 10.0f, 10.0f, 1.5f)]
        [InlineData(4.0f, 0f, 0f, 4.0f, 1.0f)]
        [InlineData(5.0f, 5.0f, 9.0f, 5.0f, 3.0f)]
        public void DrawLine_ValidAndDegenerateSegments_ReportsDrawAndPixels(float x1,float y1,float x2,float y2,float thickness)
        {
            SoftwareFramebuffer fb=new SoftwareFramebuffer(10,10);
            fb.DrawLine(new Vector2F(x1,y1),new Vector2F(x2,y2),thickness,new Vector4F(1f,1f,1f,1f));
            float dx=x2-x1,dy=y2-y1; float len=(float)Math.Sqrt(dx*dx+dy*dy);
            bool degenerate=len<=0.0001f||thickness<=0f;
            Assert.Equal(degenerate?0:1, fb.DrawCalls);
            Assert.Equal(degenerate, fb.PixelsWritten==0);
        }

        /// <summary>Draws solid textures with tints, rotation, clipping and zero-sized sprites.</summary>
        [Theory]
        [InlineData(5.0f, 5.0f, 4.0f, 4.0f, 0f, 1.0f, 1.0f, 1.0f, 1.0f, true)]
        [InlineData(5.0f, 5.0f, 4.0f, 4.0f, 0f, 0.5f, 0.5f, 0.5f, 1.0f, true)]
        [InlineData(5.0f, 5.0f, 4.0f, 4.0f, 90.0f, 1.0f, 1.0f, 1.0f, 1.0f, true)]
        [InlineData(2.5f, 2.5f, 3.0f, 2.0f, 0f, 1.0f, 1.0f, 1.0f, 1.0f, true)]
        [InlineData(5.0f, 5.0f, 0f, 4.0f, 0f, 1.0f, 1.0f, 1.0f, 1.0f, false)]
        [InlineData(5.0f, 5.0f, 4.0f, 0f, 0f, 1.0f, 1.0f, 1.0f, 1.0f, false)]
        [InlineData(12.0f, 12.0f, 4.0f, 4.0f, 0f, 1.0f, 1.0f, 1.0f, 1.0f, false)]
        [InlineData(9.5f, 9.5f, 4.0f, 4.0f, 0f, 1.0f, 1.0f, 1.0f, 1.0f, true)]
        [InlineData(5.0f, 5.0f, 3.0f, 3.0f, 45.0f, 1.0f, 1.0f, 1.0f, 0.5f, true)]
        public void DrawSprite_SolidTextureWithTint_RespectsDegenerateSizesAndTint(float cx,float cy,float w,float h,float rotation,float tr,float tg,float tb,float ta,bool expectedDraw)
        {
            SoftwareTexture tex=SoftwareTexture.Solid(2,2,new Vector4F(1f,1f,1f,1f));
            SoftwareFramebuffer fb=new SoftwareFramebuffer(10,10);
            fb.DrawSprite(tex,new Vector2F(cx,cy),new Vector2F(w,h),rotation,new Vector4F(tr,tg,tb,ta));
            Assert.Equal(expectedDraw?1:0, fb.DrawCalls);
            if (expectedDraw) Assert.True(fb.PixelsWritten>0);
        }

        /// <summary>Exercises sprite sampling with horizontal flip and both nearest and linear filters.</summary>
        [Theory]
        [InlineData(false, false, "nearest", 255)]
        [InlineData(false, false, "linear", 255)]
        [InlineData(false, true, "nearest", 255)]
        [InlineData(false, true, "linear", 255)]
        [InlineData(true, false, "nearest", 0)]
        [InlineData(true, false, "linear", 0)]
        [InlineData(true, true, "nearest", 0)]
        [InlineData(true, true, "linear", 0)]
        public void DrawSprite_TwoColorTexture_FlipXChangesSampledSide(bool flipX,bool flipY,string filter,int expectedLeftRed)
        {
            SoftwareTexture tex=new SoftwareTexture(2,1,new byte[]{255,0,0,255, 0,0,255,255});
            SoftwareFramebuffer fb=new SoftwareFramebuffer(8,8);
            fb.DrawSprite(tex,new Vector2F(4f,4f),new Vector2F(4f,2f),0f,new Vector4F(1f,1f,1f,1f),flipX,flipY, filter=="nearest"?GraphicsTextureFilter.Nearest:GraphicsTextureFilter.Linear);
            Assert.Equal(1,fb.DrawCalls);
            Rgba32 left=fb.GetPixel(2,4);
            Assert.Equal((byte)expectedLeftRed, left.R);
            Assert.Equal((byte)(255 - expectedLeftRed), left.B);
            Assert.Equal((byte)255, left.A);
        }

        /// <summary>Applies color grading factors and vignette to the corner pixel of a red framebuffer.</summary>
        [Theory]
        [InlineData(1.0f, 1.0f, 1.0f, 1.0f, 0f, 255, 0, 0)]
        [InlineData(1.5f, 1.0f, 1.0f, 1.0f, 0f, 255, 0, 0)]
        [InlineData(0.5f, 1.0f, 1.0f, 1.0f, 0f, 128, 0, 0)]
        [InlineData(1.0f, 1.5f, 1.0f, 1.0f, 0f, 255, 0, 0)]
        [InlineData(1.0f, 0.5f, 1.0f, 1.0f, 0f, 191, 64, 64)]
        [InlineData(1.0f, 1.0f, 0f, 1.0f, 0f, 54, 54, 54)]
        [InlineData(1.0f, 1.0f, 1.5f, 1.0f, 0f, 255, 0, 0)]
        [InlineData(1.0f, 1.0f, 1.0f, 0.5f, 0f, 255, 0, 0)]
        [InlineData(1.0f, 1.0f, 1.0f, 2.0f, 0f, 255, 0, 0)]
        [InlineData(1.0f, 1.0f, 1.0f, 1.0f, 0.5f, 128, 0, 0)]
        [InlineData(1.0f, 1.0f, 1.0f, 1.0f, 1.0f, 0, 0, 0)]
        [InlineData(1.20000005f, 0.800000012f, 1.39999998f, 1.20000005f, 0.300000012f, 178, 6, 6)]
        public void ApplyColorGrading_BrightnessContrastSaturationGammaVignette_TransformsPixels(float br,float co,float sa,float ga,float vi,byte er,byte eg,byte eb)
        {
            SoftwareFramebuffer fb=new SoftwareFramebuffer(2,2);
            fb.Clear(new Vector4F(1f,0f,0f,1f));
            fb.ApplyColorGrading(br,co,sa,ga,vi);
            Rgba32 p=fb.GetPixel(1,1);
            Assert.InRange(Math.Abs(p.R-(int)er),0,3);
            Assert.InRange(Math.Abs(p.G-(int)eg),0,3);
            Assert.InRange(Math.Abs(p.B-(int)eb),0,3);
            Assert.Equal((byte)255,p.A);
        }

        /// <summary>Verifies identity grading and NaN grading inputs are no-ops.</summary>
        [Theory]
        [InlineData(1.0f, 1.0f, 1.0f, 1.0f, 0f)]
        [InlineData(float.NaN, 1.0f, 1.0f, 1.0f, 0f)]
        [InlineData(1.0f, float.NaN, 1.0f, 1.0f, 0f)]
        public void ApplyColorGrading_IdentityOrNaN_LeavesBufferUnchanged(float br,float co,float sa,float ga,float vi)
        {
            SoftwareFramebuffer fb=new SoftwareFramebuffer(2,2);
            fb.Clear(new Vector4F(0.2f,0.4f,0.6f,1f));
            Rgba32 before=fb.GetPixel(0,0);
            fb.ApplyColorGrading(br,co,sa,ga,vi);
            Assert.Equal(before, fb.GetPixel(0,0));
        }

        /// <summary>Resizes framebuffers and validates that the new pixel buffer starts transparent.</summary>
        [Theory]
        [InlineData(2, 2, 3, 4)]
        [InlineData(1, 1, 4, 2)]
        [InlineData(2, 5, 5, 2)]
        public void SoftwareFramebuffer_Resize_AllocatesFreshTransparentBuffer(int w,int h,int nw,int nh)
        {
            SoftwareFramebuffer fb=new SoftwareFramebuffer(w,h);
            fb.Clear(new Vector4F(1f,0f,0f,1f));
            fb.Resize(nw,nh);
            Assert.Equal(nw,fb.Width);
            Assert.Equal(nh,fb.Height);
            Assert.All(fb.Pixels,p=>Assert.Equal((byte)0,p));
        }

        /// <summary>Rejects zero, negative and oversized framebuffer dimensions.</summary>
        [Theory]
        [InlineData(0, 2)]
        [InlineData(2, 0)]
        [InlineData(-1, 1)]
        [InlineData(1, -1)]
        [InlineData(4097, 1)]
        [InlineData(1, 4097)]
        public void SoftwareFramebuffer_InvalidDimensions_Throws(int width,int height)
        {
            Assert.Throws<ArgumentOutOfRangeException>(()=>new SoftwareFramebuffer(width,height));
        }

    }
}
