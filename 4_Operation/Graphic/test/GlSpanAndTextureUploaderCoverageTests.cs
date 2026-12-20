// --------------------------------------------------------------------------
//  File:GlSpanAndTextureUploaderCoverageTests.cs
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Reflection;
using Alis.Core.Graphic.OpenGL;
using Alis.Core.Graphic.OpenGL.Enums;
using Xunit;

namespace Alis.Core.Graphic.Test
{
    /// <summary>
    ///     Coverage for span-based GL commands and texture upload when GL is not initialized.
    /// </summary>
    public class GlSpanAndTextureUploaderCoverageTests
    {
        /// <summary>
        ///     Tests that span GL commands throw when no command resolver is initialized.
        /// </summary>
        [Fact]
        public void SpanCommands_WithoutInitializedGl_ShouldThrowInvalidOperationException()
        {
            Gl.Initialize(null);

            Assert.Throws<InvalidOperationException>(() =>
                Gl.GlBufferDataSpan(BufferTarget.ArrayBuffer, new float[4], BufferUsageHint.StaticDraw));
            Assert.Throws<InvalidOperationException>(() =>
                Gl.GlUniformMatrix4FvSpan(0, 1, false, new float[16]));
            Assert.Throws<InvalidOperationException>(() =>
                Gl.GlUniformMatrix3FvSpan(0, 1, false, new float[9]));
        }

        /// <summary>
        ///     Tests that texture upload fails fast when GL commands are unavailable.
        /// </summary>
        [Fact]
        public void CreateTexture_WithoutInitializedGl_ShouldThrowInvalidOperationException()
        {
            Gl.Initialize(null);
            ConstructorInfo constructor = typeof(Image).GetConstructor(
                BindingFlags.NonPublic | BindingFlags.Instance,
                null,
                new[] { typeof(int), typeof(int), typeof(byte[]) },
                null);
            Image image = (Image)constructor.Invoke(new object[] { 1, 1, new byte[4] });

            Assert.Throws<InvalidOperationException>(() => TextureUploader.CreateTexture(image));
        }
    }
}
