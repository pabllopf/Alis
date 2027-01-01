using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.InteropServices;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Graphic.OpenGL;
using Alis.Core.Graphic.OpenGL.Delegates;
using Alis.Core.Graphic.OpenGL.Enums;
using Alis.Core.Graphic.Ui;
using Xunit;

namespace Alis.Core.Graphic.Test.Ui
{
    /// <summary>
    ///     Covers image-command fallback sizes, smoothing filter selection and GL draw execution
    ///     paths of <see cref="UiRenderer" />.
    /// </summary>
    public class UiRendererRemainingCoverageTests
    {
        private static readonly BindTexture BindTextureDelegate = FakeBindTexture;
        private static readonly TexParameteri TexParameteriDelegate = FakeTexParameteri;
        private static readonly UseProgram UseProgramDelegate = FakeUseProgram;
        private static readonly Uniform2F Uniform2FDelegate = FakeUniform2F;
        private static readonly Gl.ActiveTexture ActiveTextureDelegate = FakeActiveTexture;
        private static readonly Uniform1I Uniform1IDelegate = FakeUniform1I;
        private static readonly BindVertexArray BindVertexArrayDelegate = FakeBindVertexArray;
        private static readonly BindBuffer BindBufferDelegate = FakeBindBuffer;
        private static readonly BufferData BufferDataDelegate = FakeBufferData;
        private static readonly DrawArrays DrawArraysDelegate = FakeDrawArrays;

        private static readonly List<TextureParameter> Filters = new List<TextureParameter>();
        private static int _drawCalls;

        private static void FakeBindTexture(TextureTarget target, uint texture)
        {
        }

        private static void FakeTexParameteri(TextureTarget target, TextureParameterName pname, TextureParameter param)
        {
            Filters.Add(param);
        }

        private static void FakeUseProgram(uint program)
        {
        }

        private static void FakeUniform2F(int location, float v0, float v1)
        {
        }

        private static void FakeActiveTexture(TextureUnit texture)
        {
        }

        private static void FakeUniform1I(int location, int v0)
        {
        }

        private static void FakeBindVertexArray(uint array)
        {
        }

        private static void FakeBindBuffer(BufferTarget target, uint buffer)
        {
        }

        private static void FakeBufferData(BufferTarget target, IntPtr size, IntPtr data, BufferUsageHint usage)
        {
        }

        private static void FakeDrawArrays(PrimitiveType mode, int first, int count)
        {
            _drawCalls++;
        }

        private static IntPtr Resolve(string name)
        {
            switch (name)
            {
                case "glBindTexture": return Marshal.GetFunctionPointerForDelegate(BindTextureDelegate);
                case "glTexParameteri": return Marshal.GetFunctionPointerForDelegate(TexParameteriDelegate);
                case "glUseProgram": return Marshal.GetFunctionPointerForDelegate(UseProgramDelegate);
                case "glUniform2f": return Marshal.GetFunctionPointerForDelegate(Uniform2FDelegate);
                case "glActiveTexture": return Marshal.GetFunctionPointerForDelegate(ActiveTextureDelegate);
                case "glUniform1i": return Marshal.GetFunctionPointerForDelegate(Uniform1IDelegate);
                case "glBindVertexArray": return Marshal.GetFunctionPointerForDelegate(BindVertexArrayDelegate);
                case "glBindBuffer": return Marshal.GetFunctionPointerForDelegate(BindBufferDelegate);
                case "glBufferData": return Marshal.GetFunctionPointerForDelegate(BufferDataDelegate);
                case "glDrawArrays": return Marshal.GetFunctionPointerForDelegate(DrawArraysDelegate);
                default: return IntPtr.Zero;
            }
        }

        /// <summary>
        ///     Verifies image vertex building falls back to unit texture dimensions when commands contain
        ///     null or zero-sized images.
        /// </summary>
        [Fact]
        public void BuildImageVertexData_NullAndZeroSizedImages_UsesUnitTextureFallback()
        {
            FieldInfo imagesField = typeof(UiBatch).GetField("_images",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(imagesField);
            UiBatch batch = new UiBatch();
            List<UiImage> images = (List<UiImage>) imagesField.GetValue(batch);
            images.Add(new UiImage(null, 0f, 0f, 10f, 10f, new Color(255, 255, 255, 255), false));
            Image empty = Image.FromRgba(0, 0, Array.Empty<byte>());
            images.Add(new UiImage(empty, 0f, 0f, 10f, 10f, new Color(255, 255, 255, 255), false));

            UiRenderer.BuildImageVertexData(batch, out float[] vertices);

            Assert.Equal(96, vertices.Length);
            for (int i = 0; i < vertices.Length; i++)
            {
                Assert.False(float.IsNaN(vertices[i]));
            }

            batch.Clear();
        }

        /// <summary>
        ///     Verifies smoothed and nearest image draws select the matching texture filter and issue
        ///     the expected OpenGL calls.
        /// </summary>
        [Fact]
        public void DrawImages_SmoothAndNearest_SelectExpectedTextureFilter()
        {
            Image image = Image.FromRgba(2, 2, new byte[16]);
            UiBatch batch = new UiBatch();
            batch.Image(image, 0f, 0f, 2f, 2f, new Color(255, 255, 255, 255), 0f, true);
            UiRenderer.BuildImageVertexData(batch, out float[] vertices);
            Assert.Equal(48, vertices.Length);

            FieldInfo texturesField = typeof(UiRenderer).GetField("_imageTextures",
                BindingFlags.Static | BindingFlags.NonPublic);
            Assert.NotNull(texturesField);
            Dictionary<Image, uint> textures = (Dictionary<Image, uint>) texturesField.GetValue(null);
            MethodInfo drawImages = typeof(UiRenderer).GetMethod("DrawImages",
                BindingFlags.Static | BindingFlags.NonPublic);
            Assert.NotNull(drawImages);
            textures[image] = 77u;
            Gl.Initialize(Resolve);
            try
            {
                Filters.Clear();
                _drawCalls = 0;
                drawImages.Invoke(null, new object[] { image, 640, 360, true });
                Assert.Equal(2, Filters.Count);
                Assert.All(Filters, filter => Assert.Equal(TextureParameter.Linear, filter));
                Assert.Equal(1, _drawCalls);

                UiRenderer.BuildImageVertexData(batch, out _);
                Filters.Clear();
                drawImages.Invoke(null, new object[] { image, 640, 360, false });
                Assert.Equal(2, Filters.Count);
                Assert.All(Filters, filter => Assert.Equal(TextureParameter.Nearest, filter));
                Assert.Equal(2, _drawCalls);
            }
            finally
            {
                textures.Remove(image);
                Gl.Initialize(null);
            }
        }
    }
}
