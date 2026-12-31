using System;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using Alis.Core.Graphic.Backends;
using Alis.Core.Graphic.OpenGL;
using Alis.Core.Graphic.OpenGL.Enums;

namespace Alis.Extension.Graphic.OpenGL
{
    /// <summary>
    ///     OpenGL implementation of the neutral <see cref="IGraphicsDevice" /> contract.
    /// </summary>
    public sealed class OpenGlGraphicsDevice : IGraphicsDevice
    {
        /// <summary>
        /// The renderer name
        /// </summary>
        private string _rendererName;

        /// <summary>
        ///     Initializes a new instance of the <see cref="OpenGlGraphicsDevice" /> class.
        /// </summary>
        public OpenGlGraphicsDevice()
        {
        }

        /// <inheritdoc />
        public string ApiName => "OpenGL";

        /// <inheritdoc />
        public string RendererName
        {
            get
            {
                if (_rendererName != null)
                {
                    return _rendererName;
                }

                try
                {
                    _rendererName = Gl.GlGetString(StringName.Renderer);
                }
                catch
                {
                    _rendererName = string.Empty;
                }

                return _rendererName;
            }
        }

        /// <inheritdoc />
        public uint CreateShader(GraphicsShaderStage stage, string source, out bool success, out string infoLog)
        {
            uint shader = Gl.GlCreateShader(stage == GraphicsShaderStage.Vertex ? ShaderType.VertexShader : ShaderType.FragmentShader);
            Gl.ShaderSource(shader, source ?? string.Empty);
            Gl.GlCompileShader(shader);
            success = Gl.GetShaderCompileStatus(shader);
            infoLog = success ? string.Empty : Gl.GetShaderInfoLog(shader);
            return shader;
        }

        /// <inheritdoc />
        public void DeleteShader(uint shader)
        {
            if (shader != 0)
            {
                Gl.GlDeleteShader(shader);
            }
        }

        /// <inheritdoc />
        public uint CreateProgram()
        {
            return Gl.GlCreateProgram();
        }

        /// <inheritdoc />
        public void AttachShader(uint program, uint shader)
        {
            Gl.GlAttachShader(program, shader);
        }

        /// <inheritdoc />
        public bool LinkProgram(uint program, out string infoLog)
        {
            Gl.GlLinkProgram(program);
            bool success = Gl.GetProgramLinkStatus(program);
            infoLog = success ? string.Empty : Gl.GetProgramInfoLog(program);
            return success;
        }

        /// <inheritdoc />
        public void DeleteProgram(uint program)
        {
            if (program != 0)
            {
                Gl.GlDeleteProgram(program);
            }
        }

        /// <inheritdoc />
        public int GetUniformLocation(uint program, string name)
        {
            return Gl.GlGetUniformLocation(program, name);
        }

        /// <inheritdoc />
        public void SetUniform1(uint program, int location, int value)
        {
            Gl.GlUniform1I(location, value);
        }

        /// <inheritdoc />
        public void SetUniform1(uint program, int location, float value)
        {
            Gl.GlUniform1F(location, value);
        }

        /// <inheritdoc />
        public void SetUniform2(uint program, int location, float x, float y)
        {
            Gl.GlUniform2F(location, x, y);
        }

        /// <inheritdoc />
        public void SetUniformMatrix4(int location, ReadOnlySpan<float> matrix)
        {
            Gl.GlUniformMatrix4FvSpan(location, 1, false, matrix);
        }

        /// <inheritdoc />
        public uint GenVertexArray()
        {
            return Gl.GenVertexArray();
        }

        /// <inheritdoc />
        public void BindVertexArray(uint vertexArray)
        {
            Gl.GlBindVertexArray(vertexArray);
        }

        /// <inheritdoc />
        public void DeleteVertexArray(uint vertexArray)
        {
            if (vertexArray != 0)
            {
                Gl.DeleteVertexArray(vertexArray);
            }
        }

        /// <inheritdoc />
        public uint GenBuffer()
        {
            return Gl.GenBuffer();
        }

        /// <inheritdoc />
        public void BindBuffer(GraphicsBufferTarget target, uint buffer)
        {
            Gl.GlBindBuffer(MapBufferTarget(target), buffer);
        }

        /// <inheritdoc />
        [SuppressMessage("SonarAnalyzer.CSharp", "S6640", Justification = "Pinned span pointer is required for the native buffer upload")]
        public unsafe void UploadBuffer(GraphicsBufferTarget target, ReadOnlySpan<byte> data, GraphicsBufferUsage usage)
        {
            fixed (byte* pointer = data)
            {
                Gl.GlBufferData(MapBufferTarget(target), new IntPtr(data.Length), new IntPtr(pointer), MapUsage(usage));
            }
        }

        /// <inheritdoc />
        public void UploadBuffer(GraphicsBufferTarget target, IntPtr data, int byteLength, GraphicsBufferUsage usage)
        {
            Gl.GlBufferData(MapBufferTarget(target), new IntPtr(byteLength), data, MapUsage(usage));
        }

        /// <inheritdoc />
        public void DeleteBuffer(uint buffer)
        {
            if (buffer != 0)
            {
                Gl.DeleteBuffer(buffer);
            }
        }

        /// <inheritdoc />
        public void DefineVertexAttribute(int index, int components, GraphicsAttributeType type, bool normalized, int stride, int offset)
        {
            Gl.VertexAttribPointer(index, components,
                type == GraphicsAttributeType.Float ? VertexAttribPointerType.Float : VertexAttribPointerType.UnsignedByte,
                normalized, stride, new IntPtr(offset));
        }

        /// <inheritdoc />
        public void EnableVertexAttribute(int index)
        {
            Gl.EnableVertexAttribArray(index);
        }

        /// <inheritdoc />
        public uint GenTexture()
        {
            return Gl.GenTexture();
        }

        /// <inheritdoc />
        public void DeleteTexture(uint texture)
        {
            if (texture != 0)
            {
                Gl.DeleteTexture(texture);
            }
        }

        /// <inheritdoc />
        public void ActiveTexture(int unit)
        {
            Gl.GlActiveTexture((TextureUnit) (0x84C0 + Math.Clamp(unit, 0, 31)));
        }

        /// <inheritdoc />
        public void BindTexture(uint texture)
        {
            Gl.GlBindTexture(TextureTarget.Texture2D, texture);
        }

        /// <inheritdoc />
        public void UploadTexture2D(int width, int height, IntPtr rgbaPixels, GraphicsTextureFilter filter, GraphicsTextureWrap wrap)
        {
            Gl.GlPixelStorei(StoreParameter.UnpackAlignment, 1);
            TextureParameter wrapParameter = wrap == GraphicsTextureWrap.ClampToEdge ? TextureParameter.ClampToEdge : TextureParameter.Repeat;
            TextureParameter filterParameter = filter == GraphicsTextureFilter.Nearest ? TextureParameter.Nearest : TextureParameter.Linear;
            Gl.GlTexParameteri(TextureTarget.Texture2D, TextureParameterName.TextureWrapS, wrapParameter);
            Gl.GlTexParameteri(TextureTarget.Texture2D, TextureParameterName.TextureWrapT, wrapParameter);
            Gl.GlTexParameteri(TextureTarget.Texture2D, TextureParameterName.TextureMagFilter, filterParameter);
            Gl.GlTexParameteri(TextureTarget.Texture2D, TextureParameterName.TextureMinFilter, filterParameter);
            Gl.GlTexImage2D(TextureTarget.Texture2D, 0, PixelInternalFormat.Rgba, width, height, 0, PixelFormat.Rgba,
                PixelType.UnsignedByte, rgbaPixels);
        }

        /// <inheritdoc />
        public uint GenFramebuffer()
        {
            return Gl.GenFramebuffer();
        }

        /// <inheritdoc />
        public void BindFramebuffer(uint framebuffer)
        {
            Gl.GlBindFramebuffer(FramebufferTarget.Framebuffer, framebuffer);
        }

        /// <inheritdoc />
        public void AttachColorTexture(uint texture)
        {
            Gl.GlFramebufferTexture2D(FramebufferTarget.Framebuffer, FramebufferAttachment.ColorAttachment0,
                TextureTarget.Texture2D, texture, 0);
        }

        /// <inheritdoc />
        public void SetViewport(int x, int y, int width, int height)
        {
            Gl.GlViewport(x, y, width, height);
        }

        /// <inheritdoc />
        public void SetScissor(int x, int y, int width, int height)
        {
            Gl.GlScissor(x, y, width, height);
        }

        /// <inheritdoc />
        public void SetCapability(GraphicsCapability capability, bool enabled)
        {
            EnableCap cap = capability switch
            {
                GraphicsCapability.Blend => EnableCap.Blend,
                GraphicsCapability.CullFace => EnableCap.CullFace,
                GraphicsCapability.DepthTest => EnableCap.DepthTest,
                _ => EnableCap.ScissorTest
            };
            if (enabled)
            {
                Gl.GlEnable(cap);
            }
            else
            {
                Gl.GlDisable(cap);
            }
        }

        /// <inheritdoc />
        public void SetBlendEquation(GraphicsBlendEquation equation)
        {
            Gl.GlBlendEquation(MapBlendEquation(equation));
        }

        /// <summary>Maps a neutral blend equation to its OpenGL enum value.</summary>
        private static BlendEquationMode MapBlendEquation(GraphicsBlendEquation equation)
        {
            if (equation == GraphicsBlendEquation.Add)
            {
                return BlendEquationMode.FuncAdd;
            }

            return equation == GraphicsBlendEquation.Subtract
                ? BlendEquationMode.FuncSubtract
                : BlendEquationMode.FuncReverseSubtract;
        }

        /// <inheritdoc />
        public void SetBlendFunction(GraphicsBlendFactor source, GraphicsBlendFactor destination)
        {
            Gl.GlBlendFunc(MapBlendSource(source), MapBlendDestination(destination));
        }

        /// <inheritdoc />
        public void SetClearColor(float red, float green, float blue, float alpha)
        {
            Gl.GlClearColor(red, green, blue, alpha);
        }

        /// <inheritdoc />
        public void Clear(GraphicsClearMasks mask)
        {
            ClearBufferMasks glMask = 0;
            if ((mask & GraphicsClearMasks.Color) != 0)
            {
                glMask |= ClearBufferMasks.ColorBufferBit;
            }

            if ((mask & GraphicsClearMasks.Depth) != 0)
            {
                glMask |= ClearBufferMasks.DepthBufferBit;
            }

            if ((mask & GraphicsClearMasks.Stencil) != 0)
            {
                glMask |= ClearBufferMasks.StencilBufferBit;
            }

            Gl.GlClear(glMask);
        }

        /// <inheritdoc />
        public void UseProgram(uint program)
        {
            Gl.GlUseProgram(program);
        }

        /// <inheritdoc />
        public void DrawArrays(GraphicsPrimitiveType mode, int first, int count)
        {
            Gl.GlDrawArrays(MapPrimitiveType(mode), first, count);
        }

        /// <inheritdoc />
        public void DrawElements(GraphicsPrimitiveType mode, int count, GraphicsIndexType type, int offsetBytes)
        {
            Gl.GlDrawElements(MapPrimitiveType(mode), count,
                type == GraphicsIndexType.UnsignedShort ? DrawElementsType.UnsignedShort : DrawElementsType.UnsignedInt,
                new IntPtr(offsetBytes));
        }

        /// <inheritdoc />
        public int GetError()
        {
            return Gl.GlGetError();
        }

        /// <summary>
        /// Maps the buffer target using the specified target
        /// </summary>
        /// <param name="target">The target</param>
        /// <returns>The buffer target</returns>
        private static BufferTarget MapBufferTarget(GraphicsBufferTarget target)
        {
            return target == GraphicsBufferTarget.ArrayBuffer ? BufferTarget.ArrayBuffer : BufferTarget.ElementArrayBuffer;
        }

        /// <summary>
        /// Maps the usage using the specified usage
        /// </summary>
        /// <param name="usage">The usage</param>
        /// <returns>The buffer usage hint</returns>
        private static BufferUsageHint MapUsage(GraphicsBufferUsage usage)
        {
            return usage switch
            {
                GraphicsBufferUsage.StreamDraw => BufferUsageHint.StreamDraw,
                GraphicsBufferUsage.StaticDraw => BufferUsageHint.StaticDraw,
                _ => BufferUsageHint.DynamicDraw
            };
        }

        /// <summary>
        /// Maps the blend source using the specified factor
        /// </summary>
        /// <param name="factor">The factor</param>
        /// <returns>The blending factor src</returns>
        private static BlendingFactorSrc MapBlendSource(GraphicsBlendFactor factor)
        {
            switch (factor)
            {
                case GraphicsBlendFactor.Zero:
                    return BlendingFactorSrc.Zero;
                case GraphicsBlendFactor.One:
                    return BlendingFactorSrc.One;
                case GraphicsBlendFactor.OneMinusSourceAlpha:
                    return BlendingFactorSrc.OneMinusSrcAlpha;
                case GraphicsBlendFactor.SourceColor:
                    return (BlendingFactorSrc) 0x0300;
                case GraphicsBlendFactor.OneMinusSourceColor:
                    return (BlendingFactorSrc) 0x0301;
                default:
                    return BlendingFactorSrc.SrcAlpha;
            }
        }

        /// <summary>
        /// Maps the blend destination using the specified factor
        /// </summary>
        /// <param name="factor">The factor</param>
        /// <returns>The blending factor dest</returns>
        private static BlendingFactorDest MapBlendDestination(GraphicsBlendFactor factor)
        {
            switch (factor)
            {
                case GraphicsBlendFactor.Zero:
                    return BlendingFactorDest.Zero;
                case GraphicsBlendFactor.One:
                    return BlendingFactorDest.One;
                case GraphicsBlendFactor.SourceAlpha:
                    return BlendingFactorDest.SrcAlpha;
                case GraphicsBlendFactor.SourceColor:
                    return BlendingFactorDest.SrcColor;
                case GraphicsBlendFactor.OneMinusSourceColor:
                    return BlendingFactorDest.OneMinusSrcColor;
                default:
                    return BlendingFactorDest.OneMinusSrcAlpha;
            }
        }

        /// <summary>
        /// Maps the primitive type using the specified mode
        /// </summary>
        /// <param name="mode">The mode</param>
        /// <returns>The primitive type</returns>
        private static PrimitiveType MapPrimitiveType(GraphicsPrimitiveType mode)
        {
            return mode switch
            {
                GraphicsPrimitiveType.Lines => PrimitiveType.Lines,
                GraphicsPrimitiveType.TriangleStrip => PrimitiveType.TriangleStrip,
                _ => PrimitiveType.Triangles
            };
        }
    }
}
