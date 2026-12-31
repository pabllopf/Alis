using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using Alis.Core.Graphic.Backends;
using Alis.Core.Graphic.OpenGL;
using Alis.Core.Graphic.OpenGL.Delegates;
using Alis.Core.Graphic.OpenGL.Enums;
using Alis.Extension.Graphic.OpenGL;
using Xunit;

namespace Alis.Extension.Graphic.OpenGL.Test
{
    /// <summary>
    ///     Verifies every behavior and branch of <see cref="OpenGlGraphicsDevice" /> against
    ///     hand-written fake OpenGL entry points.
    /// </summary>
    [Collection("OpenGlGraphicsDeviceCollection")]
    public class OpenGlGraphicsDeviceCoverageTests : IDisposable
    {
        private static readonly IntPtr RendererStringPointer = Marshal.StringToHGlobalAnsi("Fake OpenGL Renderer");

        private static bool _returnRendererString;
        private static int _getStringCallCount;
        private static StringName _getStringPname;

        private static uint _nextShaderId;
        private static ShaderType _lastShaderType;
        private static uint _shaderSourceShader;
        private static int _shaderSourceCallCount;
        private static string _capturedShaderSource;
        private static uint _compiledShader;
        private static int _compileShaderCallCount;
        private static uint _queriedShader;
        private static ShaderParameter _queriedShaderParameter;
        private static int _shaderCompileStatus;
        private static int _shaderInfoLogLength;
        private static string _shaderInfoLogText;
        private static int _shaderInfoLogCallCount;
        private static uint _deletedShader;
        private static int _deleteShaderCallCount;

        private static uint _createdProgramId;
        private static int _createProgramCallCount;
        private static uint _attachedProgram;
        private static uint _attachedShader;
        private static uint _linkedProgram;
        private static int _linkProgramCallCount;
        private static int _programLinkStatus;
        private static int _programInfoLogLength;
        private static string _programInfoLogText;
        private static int _programInfoLogCallCount;
        private static uint _deletedProgram;
        private static int _deleteProgramCallCount;

        private static int _uniformLocationResult;
        private static uint _uniformLocationProgram;
        private static string _uniformLocationName;
        private static int _uniform1ILocation;
        private static int _uniform1IValue;
        private static int _uniform1FLocation;
        private static float _uniform1FValue;
        private static int _uniform2FLocation;
        private static float _uniform2FX;
        private static float _uniform2FY;
        private static int _uniformMatrixLocation;
        private static int _uniformMatrixCount;
        private static bool _uniformMatrixTranspose;
        private static float[] _uniformMatrixValues;

        private static uint _generatedVertexArrayId;
        private static int _genVertexArrayCount;
        private static uint _boundVertexArray;
        private static uint _deletedVertexArray;
        private static int _deleteVertexArrayCount;
        private static uint _generatedBufferId;
        private static int _genBufferCount;
        private static BufferTarget _boundBufferTarget;
        private static uint _boundBuffer;
        private static BufferTarget _bufferDataTarget;
        private static IntPtr _bufferDataSize;
        private static IntPtr _bufferDataPointer;
        private static BufferUsageHint _bufferDataUsage;
        private static byte _bufferFirstByte;
        private static uint _deletedBuffer;
        private static int _deleteBufferCount;
        private static uint _vertexAttributeIndex;
        private static int _vertexAttributeSize;
        private static VertexAttribPointerType _vertexAttributeType;
        private static bool _vertexAttributeNormalized;
        private static int _vertexAttributeStride;
        private static IntPtr _vertexAttributePointer;
        private static uint _enabledVertexAttributeIndex;

        private static uint _generatedTextureId;
        private static int _genTextureCount;
        private static uint _deletedTexture;
        private static int _deleteTextureCount;
        private static TextureUnit _activeTexture;
        private static TextureTarget _boundTextureTarget;
        private static uint _boundTexture;
        private static StoreParameter _pixelStoreParameter;
        private static int _pixelStoreValue;
        private static readonly List<(TextureTarget Target, TextureParameterName Name, TextureParameter Value)> TextureParameters = new();
        private static TextureTarget _texImageTarget;
        private static int _texImageLevel;
        private static PixelInternalFormat _texImageInternalFormat;
        private static int _texImageWidth;
        private static int _texImageHeight;
        private static int _texImageBorder;
        private static PixelFormat _texImageFormat;
        private static PixelType _texImageType;
        private static IntPtr _texImageData;

        private static uint _generatedFramebufferId;
        private static int _genFramebufferCount;
        private static FramebufferTarget _boundFramebufferTarget;
        private static uint _boundFramebuffer;
        private static FramebufferTarget _framebufferTextureTarget;
        private static FramebufferAttachment _framebufferAttachment;
        private static TextureTarget _framebufferTextureTargetKind;
        private static uint _framebufferTexture;
        private static int _framebufferLevel;

        private static int _viewportX;
        private static int _viewportY;
        private static int _viewportWidth;
        private static int _viewportHeight;
        private static int _scissorX;
        private static int _scissorY;
        private static int _scissorWidth;
        private static int _scissorHeight;
        private static EnableCap _enabledCap;
        private static int _enableCallCount;
        private static EnableCap _disabledCap;
        private static int _disableCallCount;
        private static BlendEquationMode _blendEquation;
        private static BlendingFactorSrc _blendSource;
        private static BlendingFactorDest _blendDestination;
        private static float _clearRed;
        private static float _clearGreen;
        private static float _clearBlue;
        private static float _clearAlpha;
        private static ClearBufferMasks _clearMask;
        private static int _clearCallCount;
        private static uint _usedProgram;
        private static PrimitiveType _drawArraysMode;
        private static int _drawArraysFirst;
        private static int _drawArraysCount;
        private static PrimitiveType _drawElementsMode;
        private static int _drawElementsCount;
        private static DrawElementsType _drawElementsType;
        private static IntPtr _drawElementsIndices;
        private static IntPtr _nativeGetErrorPointer;
        private static bool _nativeGetErrorResolved;

        private readonly OpenGlGraphicsDevice _device = new();

        public OpenGlGraphicsDeviceCoverageTests()
        {
            ResetFakeState();
            Gl.Initialize(FakeProcAddress);
        }

        public void Dispose()
        {
            Gl.Initialize(null);
        }

        private static void ResetFakeState()
        {
            _returnRendererString = false;
            _getStringCallCount = 0;
            _getStringPname = 0;

            _nextShaderId = 0;
            _lastShaderType = 0;
            _shaderSourceShader = 0;
            _shaderSourceCallCount = 0;
            _capturedShaderSource = null;
            _compiledShader = 0;
            _compileShaderCallCount = 0;
            _queriedShader = 0;
            _queriedShaderParameter = 0;
            _shaderCompileStatus = 0;
            _shaderInfoLogLength = 0;
            _shaderInfoLogText = null;
            _shaderInfoLogCallCount = 0;
            _deletedShader = 0;
            _deleteShaderCallCount = 0;

            _createdProgramId = 0;
            _createProgramCallCount = 0;
            _attachedProgram = 0;
            _attachedShader = 0;
            _linkedProgram = 0;
            _linkProgramCallCount = 0;
            _programLinkStatus = 0;
            _programInfoLogLength = 0;
            _programInfoLogText = null;
            _programInfoLogCallCount = 0;
            _deletedProgram = 0;
            _deleteProgramCallCount = 0;

            _uniformLocationResult = 0;
            _uniformLocationProgram = 0;
            _uniformLocationName = null;
            _uniform1ILocation = 0;
            _uniform1IValue = 0;
            _uniform1FLocation = 0;
            _uniform1FValue = 0;
            _uniform2FLocation = 0;
            _uniform2FX = 0;
            _uniform2FY = 0;
            _uniformMatrixLocation = 0;
            _uniformMatrixCount = 0;
            _uniformMatrixTranspose = false;
            _uniformMatrixValues = null;

            _generatedVertexArrayId = 0;
            _genVertexArrayCount = 0;
            _boundVertexArray = 0;
            _deletedVertexArray = 0;
            _deleteVertexArrayCount = 0;
            _generatedBufferId = 0;
            _genBufferCount = 0;
            _boundBufferTarget = 0;
            _boundBuffer = 0;
            _bufferDataTarget = 0;
            _bufferDataSize = IntPtr.Zero;
            _bufferDataPointer = IntPtr.Zero;
            _bufferDataUsage = 0;
            _bufferFirstByte = 0;
            _deletedBuffer = 0;
            _deleteBufferCount = 0;
            _vertexAttributeIndex = 0;
            _vertexAttributeSize = 0;
            _vertexAttributeType = 0;
            _vertexAttributeNormalized = false;
            _vertexAttributeStride = 0;
            _vertexAttributePointer = IntPtr.Zero;
            _enabledVertexAttributeIndex = 0;

            _generatedTextureId = 0;
            _genTextureCount = 0;
            _deletedTexture = 0;
            _deleteTextureCount = 0;
            _activeTexture = 0;
            _boundTextureTarget = 0;
            _boundTexture = 0;
            _pixelStoreParameter = 0;
            _pixelStoreValue = 0;
            TextureParameters.Clear();
            _texImageTarget = 0;
            _texImageLevel = 0;
            _texImageInternalFormat = 0;
            _texImageWidth = 0;
            _texImageHeight = 0;
            _texImageBorder = 0;
            _texImageFormat = 0;
            _texImageType = 0;
            _texImageData = IntPtr.Zero;

            _generatedFramebufferId = 0;
            _genFramebufferCount = 0;
            _boundFramebufferTarget = 0;
            _boundFramebuffer = 0;
            _framebufferTextureTarget = 0;
            _framebufferAttachment = 0;
            _framebufferTextureTargetKind = 0;
            _framebufferTexture = 0;
            _framebufferLevel = 0;

            _viewportX = 0;
            _viewportY = 0;
            _viewportWidth = 0;
            _viewportHeight = 0;
            _scissorX = 0;
            _scissorY = 0;
            _scissorWidth = 0;
            _scissorHeight = 0;
            _enabledCap = 0;
            _enableCallCount = 0;
            _disabledCap = 0;
            _disableCallCount = 0;
            _blendEquation = 0;
            _blendSource = 0;
            _blendDestination = 0;
            _clearRed = 0;
            _clearGreen = 0;
            _clearBlue = 0;
            _clearAlpha = 0;
            _clearMask = 0;
            _clearCallCount = 0;
            _usedProgram = 0;
            _drawArraysMode = 0;
            _drawArraysFirst = 0;
            _drawArraysCount = 0;
            _drawElementsMode = 0;
            _drawElementsCount = 0;
            _drawElementsType = 0;
            _drawElementsIndices = IntPtr.Zero;
        }

        [Fact]
        public void ApiName_WhenAccessed_ReturnsOpenGL()
        {
            Assert.Equal("OpenGL", _device.ApiName);
        }

        [Fact]
        public void RendererName_WhenGlReturnsString_ReturnsAndCachesRenderer()
        {
            _returnRendererString = true;

            string first = _device.RendererName;
            string second = _device.RendererName;

            Assert.Equal("Fake OpenGL Renderer", first);
            Assert.Equal(first, second);
            Assert.Equal(1, _getStringCallCount);
            Assert.Equal(StringName.Renderer, _getStringPname);
        }

        [Fact]
        public void RendererName_WhenGlThrows_ReturnsEmptyAndCachesIt()
        {
            Gl.Initialize(null);

            string first = _device.RendererName;
            string second = _device.RendererName;

            Assert.Equal(string.Empty, first);
            Assert.Equal(string.Empty, second);
        }

        [Fact]
        public void CreateShader_WhenVertexStageAndCompileSucceeds_ReturnsShaderAndEmptyLog()
        {
            _nextShaderId = 77;
            _shaderCompileStatus = 1;

            uint shader = _device.CreateShader(GraphicsShaderStage.Vertex, "void main() {}", out bool success, out string infoLog);

            Assert.Equal(77u, shader);
            Assert.True(success);
            Assert.Equal(string.Empty, infoLog);
            Assert.Equal(ShaderType.VertexShader, _lastShaderType);
            Assert.Equal(77u, _shaderSourceShader);
            Assert.Equal("void main() {}", _capturedShaderSource);
            Assert.Equal(1, _shaderSourceCallCount);
            Assert.Equal(77u, _compiledShader);
            Assert.Equal(1, _compileShaderCallCount);
            Assert.Equal(77u, _queriedShader);
            Assert.Equal(ShaderParameter.CompileStatus, _queriedShaderParameter);
            Assert.Equal(0, _shaderInfoLogCallCount);
        }

        [Fact]
        public void CreateShader_WhenFragmentStageAndCompileFails_ReturnsInfoLogAndNormalizesNullSource()
        {
            _nextShaderId = 88;
            _shaderCompileStatus = 0;
            _shaderInfoLogLength = 5;
            _shaderInfoLogText = "error";

            uint shader = _device.CreateShader(GraphicsShaderStage.Fragment, null, out bool success, out string infoLog);

            Assert.Equal(88u, shader);
            Assert.False(success);
            Assert.Equal("error", infoLog);
            Assert.Equal(ShaderType.FragmentShader, _lastShaderType);
            Assert.Equal(string.Empty, _capturedShaderSource);
            Assert.Equal(88u, _shaderSourceShader);
            Assert.Equal(1, _shaderSourceCallCount);
            Assert.Equal(1, _shaderInfoLogCallCount);
        }

        [Fact]
        public void DeleteShader_WhenHandleIsNonZero_DeletesShader()
        {
            _device.DeleteShader(55);

            Assert.Equal(55u, _deletedShader);
            Assert.Equal(1, _deleteShaderCallCount);
        }

        [Fact]
        public void DeleteShader_WhenHandleIsZero_DoesNotCallGl()
        {
            _device.DeleteShader(0);

            Assert.Equal(0, _deleteShaderCallCount);
        }

        [Fact]
        public void CreateProgram_WhenCalled_ReturnsCreatedProgram()
        {
            _createdProgramId = 301;

            uint program = _device.CreateProgram();

            Assert.Equal(301u, program);
            Assert.Equal(1, _createProgramCallCount);
        }

        [Fact]
        public void AttachShader_WhenCalled_AttachesProgramAndShader()
        {
            _device.AttachShader(301, 77);

            Assert.Equal(301u, _attachedProgram);
            Assert.Equal(77u, _attachedShader);
        }

        [Fact]
        public void LinkProgram_WhenLinkSucceeds_ReturnsTrueAndEmptyLog()
        {
            _programLinkStatus = 1;

            bool linked = _device.LinkProgram(301, out string infoLog);

            Assert.True(linked);
            Assert.Equal(string.Empty, infoLog);
            Assert.Equal(301u, _linkedProgram);
            Assert.Equal(1, _linkProgramCallCount);
            Assert.Equal(0, _programInfoLogCallCount);
        }

        [Fact]
        public void LinkProgram_WhenLinkFails_ReturnsFalseAndInfoLog()
        {
            _programLinkStatus = 0;
            _programInfoLogLength = 6;
            _programInfoLogText = "failed";

            bool linked = _device.LinkProgram(302, out string infoLog);

            Assert.False(linked);
            Assert.Equal("failed", infoLog);
            Assert.Equal(302u, _linkedProgram);
            Assert.Equal(1, _programInfoLogCallCount);
        }

        [Fact]
        public void DeleteProgram_WhenHandleIsNonZero_DeletesProgram()
        {
            _device.DeleteProgram(302);

            Assert.Equal(302u, _deletedProgram);
            Assert.Equal(1, _deleteProgramCallCount);
        }

        [Fact]
        public void DeleteProgram_WhenHandleIsZero_DoesNotCallGl()
        {
            _device.DeleteProgram(0);

            Assert.Equal(0, _deleteProgramCallCount);
        }

        [Fact]
        public void GetUniformLocation_WhenCalled_ReturnsQueriedLocation()
        {
            _uniformLocationResult = 42;

            int location = _device.GetUniformLocation(301, "uProjection");

            Assert.Equal(42, location);
            Assert.Equal(301u, _uniformLocationProgram);
            Assert.Equal("uProjection", _uniformLocationName);
        }

        [Fact]
        public void SetUniform1_WhenIntValue_UploadsLocationAndValue()
        {
            _device.SetUniform1(301, 12, 99);

            Assert.Equal(12, _uniform1ILocation);
            Assert.Equal(99, _uniform1IValue);
        }

        [Fact]
        public void SetUniform1_WhenFloatValue_UploadsLocationAndValue()
        {
            _device.SetUniform1(301, 13, 1.5f);

            Assert.Equal(13, _uniform1FLocation);
            Assert.Equal(1.5f, _uniform1FValue);
        }

        [Fact]
        public void SetUniform2_WhenCalled_UploadsLocationAndBothComponents()
        {
            _device.SetUniform2(301, 14, 2.5f, -3.5f);

            Assert.Equal(14, _uniform2FLocation);
            Assert.Equal(2.5f, _uniform2FX);
            Assert.Equal(-3.5f, _uniform2FY);
        }

        [Fact]
        public void SetUniformMatrix4_WhenCalled_UploadsSpanAsSingleMatrix()
        {
            float[] matrix = {1f, 2f, 3f, 4f, 5f, 6f, 7f, 8f, 9f, 10f, 11f, 12f, 13f, 14f, 15f, 16f};

            _device.SetUniformMatrix4(15, matrix);

            Assert.Equal(15, _uniformMatrixLocation);
            Assert.Equal(1, _uniformMatrixCount);
            Assert.False(_uniformMatrixTranspose);
            Assert.Equal(matrix, _uniformMatrixValues);
        }

        [Fact]
        public void GenVertexArray_WhenCalled_ReturnsGeneratedHandle()
        {
            _generatedVertexArrayId = 501;

            uint vertexArray = _device.GenVertexArray();

            Assert.Equal(501u, vertexArray);
            Assert.Equal(1, _genVertexArrayCount);
        }

        [Fact]
        public void BindVertexArray_WhenCalled_BindsHandle()
        {
            _device.BindVertexArray(501);

            Assert.Equal(501u, _boundVertexArray);
        }

        [Fact]
        public void DeleteVertexArray_WhenHandleIsNonZero_DeletesHandle()
        {
            _device.DeleteVertexArray(501);

            Assert.Equal(501u, _deletedVertexArray);
            Assert.Equal(1, _deleteVertexArrayCount);
        }

        [Fact]
        public void DeleteVertexArray_WhenHandleIsZero_DoesNotCallGl()
        {
            _device.DeleteVertexArray(0);

            Assert.Equal(0, _deleteVertexArrayCount);
        }

        [Fact]
        public void GenBuffer_WhenCalled_ReturnsGeneratedHandle()
        {
            _generatedBufferId = 601;

            uint buffer = _device.GenBuffer();

            Assert.Equal(601u, buffer);
            Assert.Equal(1, _genBufferCount);
        }

        [Fact]
        public void BindBuffer_WhenTargetIsArrayBuffer_BindsArrayBuffer()
        {
            _device.BindBuffer(GraphicsBufferTarget.ArrayBuffer, 601);

            Assert.Equal(BufferTarget.ArrayBuffer, _boundBufferTarget);
            Assert.Equal(601u, _boundBuffer);
        }

        [Fact]
        public void BindBuffer_WhenTargetIsElementArrayBuffer_BindsElementArrayBuffer()
        {
            _device.BindBuffer(GraphicsBufferTarget.ElementArrayBuffer, 602);

            Assert.Equal(BufferTarget.ElementArrayBuffer, _boundBufferTarget);
            Assert.Equal(602u, _boundBuffer);
        }

        [Fact]
        public void UploadBuffer_WhenSpanWithStreamDraw_UploadsMappedTargetAndUsage()
        {
            byte[] data = {1, 2, 3, 4};

            _device.UploadBuffer(GraphicsBufferTarget.ArrayBuffer, data.AsSpan(), GraphicsBufferUsage.StreamDraw);

            Assert.Equal(BufferTarget.ArrayBuffer, _bufferDataTarget);
            Assert.Equal(new IntPtr(data.Length), _bufferDataSize);
            Assert.NotEqual(IntPtr.Zero, _bufferDataPointer);
            Assert.Equal((byte)1, _bufferFirstByte);
            Assert.Equal(BufferUsageHint.StreamDraw, _bufferDataUsage);
        }

        [Fact]
        public void UploadBuffer_WhenSpanWithStaticDraw_UploadsMappedTargetAndUsage()
        {
            byte[] data = {7, 8};

            _device.UploadBuffer(GraphicsBufferTarget.ElementArrayBuffer, data.AsSpan(), GraphicsBufferUsage.StaticDraw);

            Assert.Equal(BufferTarget.ElementArrayBuffer, _bufferDataTarget);
            Assert.Equal(new IntPtr(data.Length), _bufferDataSize);
            Assert.Equal(BufferUsageHint.StaticDraw, _bufferDataUsage);
        }

        [Fact]
        public void UploadBuffer_WhenSpanWithUnknownUsage_UsesDynamicDraw()
        {
            byte[] data = {9};

            _device.UploadBuffer(GraphicsBufferTarget.ArrayBuffer, data.AsSpan(), (GraphicsBufferUsage) 99);

            Assert.Equal(BufferUsageHint.DynamicDraw, _bufferDataUsage);
        }

        [Fact]
        public void UploadBuffer_WhenPointer_UploadsPointerLengthTargetAndUsage()
        {
            IntPtr pointer = Marshal.AllocHGlobal(1);
            try
            {
                Marshal.WriteByte(pointer, 42);

                _device.UploadBuffer(GraphicsBufferTarget.ElementArrayBuffer, pointer, 24, GraphicsBufferUsage.DynamicDraw);

                Assert.Equal(BufferTarget.ElementArrayBuffer, _bufferDataTarget);
                Assert.Equal(new IntPtr(24), _bufferDataSize);
                Assert.Equal(pointer, _bufferDataPointer);
                Assert.Equal((byte) 42, _bufferFirstByte);
                Assert.Equal(BufferUsageHint.DynamicDraw, _bufferDataUsage);
            }
            finally
            {
                Marshal.FreeHGlobal(pointer);
            }
        }

        [Fact]
        public void DeleteBuffer_WhenHandleIsNonZero_DeletesHandle()
        {
            _device.DeleteBuffer(601);

            Assert.Equal(1, _deleteBufferCount);
        }

        [Fact]
        public void DeleteBuffer_WhenHandleIsZero_DoesNotCallGl()
        {
            _device.DeleteBuffer(0);

            Assert.Equal(0, _deleteBufferCount);
        }

        [Fact]
        public void DefineVertexAttribute_WhenTypeIsFloat_UsesFloatPointer()
        {
            _device.DefineVertexAttribute(3, 4, GraphicsAttributeType.Float, true, 16, 8);

            Assert.Equal(3u, _vertexAttributeIndex);
            Assert.Equal(4, _vertexAttributeSize);
            Assert.Equal(VertexAttribPointerType.Float, _vertexAttributeType);
            Assert.True(_vertexAttributeNormalized);
            Assert.Equal(16, _vertexAttributeStride);
            Assert.Equal(new IntPtr(8), _vertexAttributePointer);
        }

        [Fact]
        public void DefineVertexAttribute_WhenTypeIsUnsignedByte_UsesUnsignedBytePointer()
        {
            _device.DefineVertexAttribute(4, 1, GraphicsAttributeType.UnsignedByte, false, 12, 0);

            Assert.Equal(4u, _vertexAttributeIndex);
            Assert.Equal(1, _vertexAttributeSize);
            Assert.Equal(VertexAttribPointerType.UnsignedByte, _vertexAttributeType);
            Assert.False(_vertexAttributeNormalized);
            Assert.Equal(12, _vertexAttributeStride);
            Assert.Equal(IntPtr.Zero, _vertexAttributePointer);
        }

        [Fact]
        public void EnableVertexAttribute_WhenCalled_EnablesAttributeArray()
        {
            _device.EnableVertexAttribute(5);

            Assert.Equal(5u, _enabledVertexAttributeIndex);
        }

        [Fact]
        public void GenTexture_WhenCalled_ReturnsGeneratedHandle()
        {
            _generatedTextureId = 701;

            uint texture = _device.GenTexture();

            Assert.Equal(701u, texture);
            Assert.Equal(1, _genTextureCount);
        }

        [Fact]
        public void DeleteTexture_WhenHandleIsNonZero_DeletesHandle()
        {
            _device.DeleteTexture(701);

            Assert.Equal(701u, _deletedTexture);
            Assert.Equal(1, _deleteTextureCount);
        }

        [Fact]
        public void DeleteTexture_WhenHandleIsZero_DoesNotCallGl()
        {
            _device.DeleteTexture(0);

            Assert.Equal(0, _deleteTextureCount);
        }

        [Fact]
        public void ActiveTexture_WhenUnitIsInRange_ActivatesRequestedUnit()
        {
            _device.ActiveTexture(5);

            Assert.Equal((TextureUnit) (0x84C0 + 5), _activeTexture);
        }

        [Fact]
        public void ActiveTexture_WhenUnitIsNegative_ClampsToZero()
        {
            _device.ActiveTexture(-4);

            Assert.Equal(TextureUnit.Texture0, _activeTexture);
        }

        [Fact]
        public void ActiveTexture_WhenUnitExceedsMaximum_ClampsToThirtyOne()
        {
            _device.ActiveTexture(100);

            Assert.Equal((TextureUnit) (0x84C0 + 31), _activeTexture);
        }

        [Fact]
        public void BindTexture_WhenCalled_BindsTexture2D()
        {
            _device.BindTexture(701);

            Assert.Equal(TextureTarget.Texture2D, _boundTextureTarget);
            Assert.Equal(701u, _boundTexture);
        }

        [Fact]
        public void UploadTexture2D_WhenClampToEdgeAndNearest_ConfiguresNearestClampParameters()
        {
            IntPtr pixels = new IntPtr(2222);

            _device.UploadTexture2D(4, 3, pixels, GraphicsTextureFilter.Nearest, GraphicsTextureWrap.ClampToEdge);

            Assert.Equal(StoreParameter.UnpackAlignment, _pixelStoreParameter);
            Assert.Equal(1, _pixelStoreValue);
            Assert.Equal(4, TextureParameters.Count);
            Assert.Equal((TextureTarget.Texture2D, TextureParameterName.TextureWrapS, TextureParameter.ClampToEdge), TextureParameters[0]);
            Assert.Equal((TextureTarget.Texture2D, TextureParameterName.TextureWrapT, TextureParameter.ClampToEdge), TextureParameters[1]);
            Assert.Equal((TextureTarget.Texture2D, TextureParameterName.TextureMagFilter, TextureParameter.Nearest), TextureParameters[2]);
            Assert.Equal((TextureTarget.Texture2D, TextureParameterName.TextureMinFilter, TextureParameter.Nearest), TextureParameters[3]);
            Assert.Equal(TextureTarget.Texture2D, _texImageTarget);
            Assert.Equal(0, _texImageLevel);
            Assert.Equal(PixelInternalFormat.Rgba, _texImageInternalFormat);
            Assert.Equal(4, _texImageWidth);
            Assert.Equal(3, _texImageHeight);
            Assert.Equal(0, _texImageBorder);
            Assert.Equal(PixelFormat.Rgba, _texImageFormat);
            Assert.Equal(PixelType.UnsignedByte, _texImageType);
            Assert.Equal(pixels, _texImageData);
        }

        [Fact]
        public void UploadTexture2D_WhenRepeatAndLinear_ConfiguresLinearRepeatParameters()
        {
            IntPtr pixels = new IntPtr(3333);

            _device.UploadTexture2D(8, 6, pixels, GraphicsTextureFilter.Linear, GraphicsTextureWrap.Repeat);

            Assert.Equal(4, TextureParameters.Count);
            Assert.Equal(TextureParameter.Repeat, TextureParameters[0].Value);
            Assert.Equal(TextureParameter.Repeat, TextureParameters[1].Value);
            Assert.Equal(TextureParameter.Linear, TextureParameters[2].Value);
            Assert.Equal(TextureParameter.Linear, TextureParameters[3].Value);
            Assert.Equal(8, _texImageWidth);
            Assert.Equal(6, _texImageHeight);
            Assert.Equal(pixels, _texImageData);
        }

        [Fact]
        public void GenFramebuffer_WhenCalled_ReturnsGeneratedHandle()
        {
            _generatedFramebufferId = 801;

            uint framebuffer = _device.GenFramebuffer();

            Assert.Equal(801u, framebuffer);
            Assert.Equal(1, _genFramebufferCount);
        }

        [Fact]
        public void BindFramebuffer_WhenCalled_BindsFramebufferTarget()
        {
            _device.BindFramebuffer(801);

            Assert.Equal(FramebufferTarget.Framebuffer, _boundFramebufferTarget);
            Assert.Equal(801u, _boundFramebuffer);
        }

        [Fact]
        public void AttachColorTexture_WhenCalled_AttachesColorAttachment()
        {
            _device.AttachColorTexture(701);

            Assert.Equal(FramebufferTarget.Framebuffer, _framebufferTextureTarget);
            Assert.Equal(FramebufferAttachment.ColorAttachment0, _framebufferAttachment);
            Assert.Equal(TextureTarget.Texture2D, _framebufferTextureTargetKind);
            Assert.Equal(701u, _framebufferTexture);
            Assert.Equal(0, _framebufferLevel);
        }

        [Fact]
        public void SetViewport_WhenCalled_ForwardsRectangle()
        {
            _device.SetViewport(1, 2, 1280, 720);

            Assert.Equal(1, _viewportX);
            Assert.Equal(2, _viewportY);
            Assert.Equal(1280, _viewportWidth);
            Assert.Equal(720, _viewportHeight);
        }

        [Fact]
        public void SetScissor_WhenCalled_ForwardsRectangle()
        {
            _device.SetScissor(10, 20, 640, 360);

            Assert.Equal(10, _scissorX);
            Assert.Equal(20, _scissorY);
            Assert.Equal(640, _scissorWidth);
            Assert.Equal(360, _scissorHeight);
        }

        [Fact]
        public void SetCapability_WhenBlendEnabled_EnablesBlend()
        {
            _device.SetCapability(GraphicsCapability.Blend, true);

            Assert.Equal(EnableCap.Blend, _enabledCap);
            Assert.Equal(1, _enableCallCount);
            Assert.Equal(0, _disableCallCount);
        }

        [Fact]
        public void SetCapability_WhenCullFaceDisabled_DisablesCullFace()
        {
            _device.SetCapability(GraphicsCapability.CullFace, false);

            Assert.Equal(EnableCap.CullFace, _disabledCap);
            Assert.Equal(0, _enableCallCount);
            Assert.Equal(1, _disableCallCount);
        }

        [Fact]
        public void SetCapability_WhenDepthTestEnabled_EnablesDepthTest()
        {
            _device.SetCapability(GraphicsCapability.DepthTest, true);

            Assert.Equal(EnableCap.DepthTest, _enabledCap);
        }

        [Fact]
        public void SetCapability_WhenScissorTestEnabled_EnablesScissorTest()
        {
            _device.SetCapability(GraphicsCapability.ScissorTest, true);

            Assert.Equal(EnableCap.ScissorTest, _enabledCap);
        }

        [Fact]
        public void SetBlendEquation_WhenAdd_UsesFuncAdd()
        {
            _device.SetBlendEquation(GraphicsBlendEquation.Add);

            Assert.Equal(BlendEquationMode.FuncAdd, _blendEquation);
        }

        [Fact]
        public void SetBlendEquation_WhenSubtract_UsesFuncSubtract()
        {
            _device.SetBlendEquation(GraphicsBlendEquation.Subtract);

            Assert.Equal(BlendEquationMode.FuncSubtract, _blendEquation);
        }

        [Fact]
        public void SetBlendEquation_WhenReverseSubtract_UsesFuncReverseSubtract()
        {
            _device.SetBlendEquation(GraphicsBlendEquation.ReverseSubtract);

            Assert.Equal(BlendEquationMode.FuncReverseSubtract, _blendEquation);
        }

        [Fact]
        public void SetBlendFunction_WhenZeroAndZero_UsesZeroFactors()
        {
            _device.SetBlendFunction(GraphicsBlendFactor.Zero, GraphicsBlendFactor.Zero);

            Assert.Equal(BlendingFactorSrc.Zero, _blendSource);
            Assert.Equal(BlendingFactorDest.Zero, _blendDestination);
        }

        [Fact]
        public void SetBlendFunction_WhenOneAndOne_UsesOneFactors()
        {
            _device.SetBlendFunction(GraphicsBlendFactor.One, GraphicsBlendFactor.One);

            Assert.Equal(BlendingFactorSrc.One, _blendSource);
            Assert.Equal(BlendingFactorDest.One, _blendDestination);
        }

        [Fact]
        public void SetBlendFunction_WhenOneMinusSourceAlphaAndSourceAlpha_UsesExpectedAlphaFactors()
        {
            _device.SetBlendFunction(GraphicsBlendFactor.OneMinusSourceAlpha, GraphicsBlendFactor.SourceAlpha);

            Assert.Equal(BlendingFactorSrc.OneMinusSrcAlpha, _blendSource);
            Assert.Equal(BlendingFactorDest.SrcAlpha, _blendDestination);
        }

        [Fact]
        public void SetBlendFunction_WhenSourceColorAndSourceColor_UsesSourceColorFactors()
        {
            _device.SetBlendFunction(GraphicsBlendFactor.SourceColor, GraphicsBlendFactor.SourceColor);

            Assert.Equal((BlendingFactorSrc) 0x0300, _blendSource);
            Assert.Equal(BlendingFactorDest.SrcColor, _blendDestination);
        }

        [Fact]
        public void SetBlendFunction_WhenOneMinusSourceColorAndOneMinusSourceColor_UsesInverseColorFactors()
        {
            _device.SetBlendFunction(GraphicsBlendFactor.OneMinusSourceColor, GraphicsBlendFactor.OneMinusSourceColor);

            Assert.Equal((BlendingFactorSrc) 0x0301, _blendSource);
            Assert.Equal(BlendingFactorDest.OneMinusSrcColor, _blendDestination);
        }

        [Fact]
        public void SetBlendFunction_WhenSourceAlphaAndOneMinusSourceAlpha_UsesDefaultAlphaMappings()
        {
            _device.SetBlendFunction(GraphicsBlendFactor.SourceAlpha, GraphicsBlendFactor.OneMinusSourceAlpha);

            Assert.Equal(BlendingFactorSrc.SrcAlpha, _blendSource);
            Assert.Equal(BlendingFactorDest.OneMinusSrcAlpha, _blendDestination);
        }

        [Fact]
        public void SetClearColor_WhenCalled_ForwardsAllComponents()
        {
            _device.SetClearColor(0.1f, 0.2f, 0.3f, 0.4f);

            Assert.Equal(0.1f, _clearRed);
            Assert.Equal(0.2f, _clearGreen);
            Assert.Equal(0.3f, _clearBlue);
            Assert.Equal(0.4f, _clearAlpha);
        }

        [Fact]
        public void Clear_WhenMaskIsEmpty_ClearsNothing()
        {
            _device.Clear((GraphicsClearMasks) 0);

            Assert.Equal((ClearBufferMasks) 0, _clearMask);
            Assert.Equal(1, _clearCallCount);
        }

        [Fact]
        public void Clear_WhenColorSelected_ClearsColorBuffer()
        {
            _device.Clear(GraphicsClearMasks.Color);

            Assert.Equal(ClearBufferMasks.ColorBufferBit, _clearMask);
        }

        [Fact]
        public void Clear_WhenDepthSelected_ClearsDepthBuffer()
        {
            _device.Clear(GraphicsClearMasks.Depth);

            Assert.Equal(ClearBufferMasks.DepthBufferBit, _clearMask);
        }

        [Fact]
        public void Clear_WhenStencilSelected_ClearsStencilBuffer()
        {
            _device.Clear(GraphicsClearMasks.Stencil);

            Assert.Equal(ClearBufferMasks.StencilBufferBit, _clearMask);
        }

        [Fact]
        public void Clear_WhenAllFlagsSelected_CombinesAllClearBits()
        {
            _device.Clear(GraphicsClearMasks.Color | GraphicsClearMasks.Depth | GraphicsClearMasks.Stencil);

            Assert.Equal(
                ClearBufferMasks.ColorBufferBit | ClearBufferMasks.DepthBufferBit | ClearBufferMasks.StencilBufferBit,
                _clearMask);
        }

        [Fact]
        public void UseProgram_WhenCalled_UsesProgram()
        {
            _device.UseProgram(301);

            Assert.Equal(301u, _usedProgram);
        }

        [Fact]
        public void DrawArrays_WhenLines_UsesLinesPrimitive()
        {
            _device.DrawArrays(GraphicsPrimitiveType.Lines, 3, 12);

            Assert.Equal(PrimitiveType.Lines, _drawArraysMode);
            Assert.Equal(3, _drawArraysFirst);
            Assert.Equal(12, _drawArraysCount);
        }

        [Fact]
        public void DrawArrays_WhenTriangleStrip_UsesTriangleStripPrimitive()
        {
            _device.DrawArrays(GraphicsPrimitiveType.TriangleStrip, 4, 16);

            Assert.Equal(PrimitiveType.TriangleStrip, _drawArraysMode);
            Assert.Equal(4, _drawArraysFirst);
            Assert.Equal(16, _drawArraysCount);
        }

        [Fact]
        public void DrawArrays_WhenDefault_UsesTrianglesPrimitive()
        {
            _device.DrawArrays(GraphicsPrimitiveType.Triangles, 0, 3);

            Assert.Equal(PrimitiveType.Triangles, _drawArraysMode);
            Assert.Equal(0, _drawArraysFirst);
            Assert.Equal(3, _drawArraysCount);
        }

        [Fact]
        public void DrawElements_WhenUnsignedShortIndices_UsesUnsignedShortType()
        {
            _device.DrawElements(GraphicsPrimitiveType.Lines, 6, GraphicsIndexType.UnsignedShort, 12);

            Assert.Equal(PrimitiveType.Lines, _drawElementsMode);
            Assert.Equal(6, _drawElementsCount);
            Assert.Equal(DrawElementsType.UnsignedShort, _drawElementsType);
            Assert.Equal(new IntPtr(12), _drawElementsIndices);
        }

        [Fact]
        public void DrawElements_WhenUnsignedIntIndices_UsesUnsignedIntType()
        {
            _device.DrawElements(GraphicsPrimitiveType.Triangles, 9, GraphicsIndexType.UnsignedInt, 24);

            Assert.Equal(PrimitiveType.Triangles, _drawElementsMode);
            Assert.Equal(9, _drawElementsCount);
            Assert.Equal(DrawElementsType.UnsignedInt, _drawElementsType);
            Assert.Equal(new IntPtr(24), _drawElementsIndices);
        }

        [Fact]
        public void GetError_WhenDriverReportsError_ReturnsDriverError()
        {
            int error = _device.GetError();

            Assert.True(error > 0);
        }

        private static IntPtr FakeProcAddress(string name)
        {
            switch (name)
            {
                case "glGetString": return Marshal.GetFunctionPointerForDelegate(FakeGetStringDelegate);
                case "glCreateShader": return Marshal.GetFunctionPointerForDelegate(FakeCreateShaderDelegate);
                case "glShaderSource": return Marshal.GetFunctionPointerForDelegate(FakeShaderSourceDelegate);
                case "glCompileShader": return Marshal.GetFunctionPointerForDelegate(FakeCompileShaderDelegate);
                case "glGetShaderiv": return Marshal.GetFunctionPointerForDelegate(FakeGetShaderivDelegate);
                case "glGetShaderInfoLog": return Marshal.GetFunctionPointerForDelegate(FakeGetShaderInfoLogDelegate);
                case "glDeleteShader": return Marshal.GetFunctionPointerForDelegate(FakeDeleteShaderDelegate);
                case "glCreateProgram": return Marshal.GetFunctionPointerForDelegate(FakeCreateProgramDelegate);
                case "glAttachShader": return Marshal.GetFunctionPointerForDelegate(FakeAttachShaderDelegate);
                case "glLinkProgram": return Marshal.GetFunctionPointerForDelegate(FakeLinkProgramDelegate);
                case "glGetProgramiv": return Marshal.GetFunctionPointerForDelegate(FakeGetProgramivDelegate);
                case "glGetProgramInfoLog": return Marshal.GetFunctionPointerForDelegate(FakeGetProgramInfoLogDelegate);
                case "glDeleteProgram": return Marshal.GetFunctionPointerForDelegate(FakeDeleteProgramDelegate);
                case "glGetUniformLocation": return Marshal.GetFunctionPointerForDelegate(FakeGetUniformLocationDelegate);
                case "glUniform1i": return Marshal.GetFunctionPointerForDelegate(FakeUniform1IDelegate);
                case "glUniform1f": return Marshal.GetFunctionPointerForDelegate(FakeUniform1FDelegate);
                case "glUniform2f": return Marshal.GetFunctionPointerForDelegate(FakeUniform2FDelegate);
                case "glUniformMatrix4fv": return Marshal.GetFunctionPointerForDelegate(FakeUniformMatrix4FvDelegate);
                case "glGenVertexArrays": return Marshal.GetFunctionPointerForDelegate(FakeGenVertexArraysDelegate);
                case "glBindVertexArray": return Marshal.GetFunctionPointerForDelegate(FakeBindVertexArrayDelegate);
                case "glDeleteVertexArrays": return Marshal.GetFunctionPointerForDelegate(FakeDeleteVertexArraysDelegate);
                case "glGenBuffers": return Marshal.GetFunctionPointerForDelegate(FakeGenBuffersDelegate);
                case "glBindBuffer": return Marshal.GetFunctionPointerForDelegate(FakeBindBufferDelegate);
                case "glBufferData": return Marshal.GetFunctionPointerForDelegate(FakeBufferDataDelegate);
                case "glDeleteBuffers": return Marshal.GetFunctionPointerForDelegate(FakeDeleteBuffersDelegate);
                case "glVertexAttribPointer": return Marshal.GetFunctionPointerForDelegate(FakeVertexAttribPointerDelegate);
                case "glEnableVertexAttribArray": return Marshal.GetFunctionPointerForDelegate(FakeEnableVertexAttribArrayDelegate);
                case "glGenTextures": return Marshal.GetFunctionPointerForDelegate(FakeGenTexturesDelegate);
                case "glDeleteTextures": return Marshal.GetFunctionPointerForDelegate(FakeDeleteTexturesDelegate);
                case "glActiveTexture": return Marshal.GetFunctionPointerForDelegate(FakeActiveTextureDelegate);
                case "glBindTexture": return Marshal.GetFunctionPointerForDelegate(FakeBindTextureDelegate);
                case "glPixelStorei": return Marshal.GetFunctionPointerForDelegate(FakePixelStoreiDelegate);
                case "glTexParameteri": return Marshal.GetFunctionPointerForDelegate(FakeTexParameteriDelegate);
                case "glTexImage2D": return Marshal.GetFunctionPointerForDelegate(FakeTexImage2DDelegate);
                case "glGenFramebuffers": return Marshal.GetFunctionPointerForDelegate(FakeGenFramebuffersDelegate);
                case "glBindFramebuffer": return Marshal.GetFunctionPointerForDelegate(FakeBindFramebufferDelegate);
                case "glFramebufferTexture2D": return Marshal.GetFunctionPointerForDelegate(FakeFramebufferTexture2DDelegate);
                case "glViewport": return Marshal.GetFunctionPointerForDelegate(FakeViewportDelegate);
                case "glScissor": return Marshal.GetFunctionPointerForDelegate(FakeScissorDelegate);
                case "glEnable": return Marshal.GetFunctionPointerForDelegate(FakeEnableDelegate);
                case "glDisable": return Marshal.GetFunctionPointerForDelegate(FakeDisableDelegate);
                case "glBlendEquation": return Marshal.GetFunctionPointerForDelegate(FakeBlendEquationDelegate);
                case "glBlendFunc": return Marshal.GetFunctionPointerForDelegate(FakeBlendFuncDelegate);
                case "glClearColor": return Marshal.GetFunctionPointerForDelegate(FakeClearColorDelegate);
                case "glClear": return Marshal.GetFunctionPointerForDelegate(FakeClearDelegate);
                case "glUseProgram": return Marshal.GetFunctionPointerForDelegate(FakeUseProgramDelegate);
                case "glDrawArrays": return Marshal.GetFunctionPointerForDelegate(FakeDrawArraysDelegate);
                case "glDrawElements": return Marshal.GetFunctionPointerForDelegate(FakeDrawElementsDelegate);
                case "glGetError": return ResolveNativeGetErrorPointer();
                default: throw new InvalidOperationException("Unexpected OpenGL command: " + name);
            }
        }

        private static readonly GetString FakeGetStringDelegate = FakeGetString;
        private static readonly CreateShader FakeCreateShaderDelegate = FakeCreateShader;
        private static readonly ShaderSourceDel FakeShaderSourceDelegate = FakeShaderSource;
        private static readonly CompileShader FakeCompileShaderDelegate = FakeCompileShader;
        private static readonly GetShaderiv FakeGetShaderivDelegate = FakeGetShaderiv;
        private static readonly GetShaderInfoLogDel FakeGetShaderInfoLogDelegate = FakeGetShaderInfoLog;
        private static readonly DeleteShader FakeDeleteShaderDelegate = FakeDeleteShader;
        private static readonly CreateProgram FakeCreateProgramDelegate = FakeCreateProgram;
        private static readonly AttachShader FakeAttachShaderDelegate = FakeAttachShader;
        private static readonly LinkProgram FakeLinkProgramDelegate = FakeLinkProgram;
        private static readonly GetProgramiv FakeGetProgramivDelegate = FakeGetProgramiv;
        private static readonly GetProgramInfoLogDel FakeGetProgramInfoLogDelegate = FakeGetProgramInfoLog;
        private static readonly DeleteProgram FakeDeleteProgramDelegate = FakeDeleteProgram;
        private static readonly GetUniformLocation FakeGetUniformLocationDelegate = FakeGetUniformLocation;
        private static readonly Uniform1I FakeUniform1IDelegate = FakeUniform1I;
        private static readonly Uniform1F FakeUniform1FDelegate = FakeUniform1F;
        private static readonly Uniform2F FakeUniform2FDelegate = FakeUniform2F;
        private static readonly UniformMatrix4FvDel FakeUniformMatrix4FvDelegate = FakeUniformMatrix4Fv;
        private static readonly GenVertexArrays FakeGenVertexArraysDelegate = FakeGenVertexArrays;
        private static readonly BindVertexArray FakeBindVertexArrayDelegate = FakeBindVertexArray;
        private static readonly DeleteVertexArrays FakeDeleteVertexArraysDelegate = FakeDeleteVertexArrays;
        private static readonly GenBuffers FakeGenBuffersDelegate = FakeGenBuffers;
        private static readonly BindBuffer FakeBindBufferDelegate = FakeBindBuffer;
        private static readonly BufferData FakeBufferDataDelegate = FakeBufferData;
        private static readonly DeleteBuffers FakeDeleteBuffersDelegate = FakeDeleteBuffers;
        private static readonly VertexAttribPointerDel FakeVertexAttribPointerDelegate = FakeVertexAttribPointer;
        private static readonly EnableVertexAttribArrayDel FakeEnableVertexAttribArrayDelegate = FakeEnableVertexAttribArray;
        private static readonly GenTextures FakeGenTexturesDelegate = FakeGenTextures;
        private static readonly DeleteTextures FakeDeleteTexturesDelegate = FakeDeleteTextures;
        private static readonly Gl.ActiveTexture FakeActiveTextureDelegate = FakeActiveTexture;
        private static readonly BindTexture FakeBindTextureDelegate = FakeBindTexture;
        private static readonly Storei FakePixelStoreiDelegate = FakePixelStorei;
        private static readonly TexParameteri FakeTexParameteriDelegate = FakeTexParameteri;
        private static readonly TexImage2D FakeTexImage2DDelegate = FakeTexImage2D;
        private static readonly Gl.GenFramebuffers FakeGenFramebuffersDelegate = FakeGenFramebuffers;
        private static readonly Gl.BindFramebuffer FakeBindFramebufferDelegate = FakeBindFramebuffer;
        private static readonly Gl.FramebufferTexture2D FakeFramebufferTexture2DDelegate = FakeFramebufferTexture2D;
        private static readonly Viewport FakeViewportDelegate = FakeViewport;
        private static readonly Scissor FakeScissorDelegate = FakeScissor;
        private static readonly Enable FakeEnableDelegate = FakeEnable;
        private static readonly Disable FakeDisableDelegate = FakeDisable;
        private static readonly BlendEquation FakeBlendEquationDelegate = FakeBlendEquation;
        private static readonly BlendFunc FakeBlendFuncDelegate = FakeBlendFunc;
        private static readonly ClearColor FakeClearColorDelegate = FakeClearColor;
        private static readonly Clear FakeClearDelegate = FakeClear;
        private static readonly UseProgram FakeUseProgramDelegate = FakeUseProgram;
        private static readonly DrawArrays FakeDrawArraysDelegate = FakeDrawArrays;
        private static readonly DrawElements FakeDrawElementsDelegate = FakeDrawElements;

        private static IntPtr FakeGetString(StringName pname)
        {
            _getStringPname = pname;
            _getStringCallCount++;
            return _returnRendererString ? RendererStringPointer : IntPtr.Zero;
        }

        private static uint FakeCreateShader(ShaderType shaderType)
        {
            _lastShaderType = shaderType;
            return _nextShaderId;
        }

        private static void FakeShaderSource(uint shader, int count, string[] strings, int[] length)
        {
            _shaderSourceShader = shader;
            _shaderSourceCallCount++;
            if (strings != null && strings.Length > 0)
            {
                _capturedShaderSource = strings[0];
            }
        }

        private static void FakeCompileShader(uint shader)
        {
            _compiledShader = shader;
            _compileShaderCallCount++;
        }

        private static void FakeGetShaderiv(uint shader, ShaderParameter pname, int[] @params)
        {
            _queriedShader = shader;
            _queriedShaderParameter = pname;
            if (pname == ShaderParameter.CompileStatus)
            {
                @params[0] = _shaderCompileStatus;
            }
            else if (pname == ShaderParameter.InfoLogLength)
            {
                @params[0] = _shaderInfoLogLength;
            }
        }

        private static void FakeGetShaderInfoLog(uint shader, int maxLength, int[] length, StringBuilder infoLog)
        {
            _shaderInfoLogCallCount++;
            if (length != null && length.Length > 0)
            {
                length[0] = _shaderInfoLogText?.Length ?? 0;
            }

            infoLog?.Append(_shaderInfoLogText);
        }

        private static void FakeDeleteShader(uint shader)
        {
            _deletedShader = shader;
            _deleteShaderCallCount++;
        }

        private static uint FakeCreateProgram()
        {
            _createProgramCallCount++;
            return _createdProgramId;
        }

        private static void FakeAttachShader(uint program, uint shader)
        {
            _attachedProgram = program;
            _attachedShader = shader;
        }

        private static void FakeLinkProgram(uint program)
        {
            _linkedProgram = program;
            _linkProgramCallCount++;
        }

        private static void FakeGetProgramiv(uint program, ProgramParameter pname, int[] @params)
        {
            if (pname == ProgramParameter.LinkStatus)
            {
                @params[0] = _programLinkStatus;
            }
            else if (pname == ProgramParameter.InfoLogLength)
            {
                @params[0] = _programInfoLogLength;
            }
        }

        private static void FakeGetProgramInfoLog(uint program, int maxLength, int[] length, StringBuilder infoLog)
        {
            _programInfoLogCallCount++;
            if (length != null && length.Length > 0)
            {
                length[0] = _programInfoLogText?.Length ?? 0;
            }

            infoLog?.Append(_programInfoLogText);
        }

        private static void FakeDeleteProgram(uint program)
        {
            _deletedProgram = program;
            _deleteProgramCallCount++;
        }

        private static int FakeGetUniformLocation(uint program, string name)
        {
            _uniformLocationProgram = program;
            _uniformLocationName = name;
            return _uniformLocationResult;
        }

        private static void FakeUniform1I(int location, int v0)
        {
            _uniform1ILocation = location;
            _uniform1IValue = v0;
        }

        private static void FakeUniform1F(int location, float v0)
        {
            _uniform1FLocation = location;
            _uniform1FValue = v0;
        }

        private static void FakeUniform2F(int location, float v0, float v1)
        {
            _uniform2FLocation = location;
            _uniform2FX = v0;
            _uniform2FY = v1;
        }

        private static void FakeUniformMatrix4Fv(int location, int count, bool transpose, float[] value)
        {
            _uniformMatrixLocation = location;
            _uniformMatrixCount = count;
            _uniformMatrixTranspose = transpose;
            _uniformMatrixValues = value == null ? Array.Empty<float>() : (float[]) value.Clone();
        }

        private static void FakeGenVertexArrays(int n, uint[] arrays)
        {
            _genVertexArrayCount = n;
            if (arrays != null && arrays.Length > 0)
            {
                arrays[0] = _generatedVertexArrayId;
            }
        }

        private static void FakeBindVertexArray(uint array)
        {
            _boundVertexArray = array;
        }

        private static void FakeDeleteVertexArrays(int n, uint[] arrays)
        {
            _deleteVertexArrayCount = n;
            if (arrays != null && arrays.Length > 0)
            {
                _deletedVertexArray = arrays[0];
            }
        }

        private static void FakeGenBuffers(int n, uint[] buffers)
        {
            _genBufferCount = n;
            if (buffers != null && buffers.Length > 0)
            {
                buffers[0] = _generatedBufferId;
            }
        }

        private static void FakeBindBuffer(BufferTarget target, uint buffer)
        {
            _boundBufferTarget = target;
            _boundBuffer = buffer;
        }

        private static void FakeBufferData(BufferTarget target, IntPtr size, IntPtr data, BufferUsageHint usage)
        {
            _bufferDataTarget = target;
            _bufferDataSize = size;
            _bufferDataPointer = data;
            _bufferDataUsage = usage;
            if (size.ToInt64() > 0 && data != IntPtr.Zero)
            {
                _bufferFirstByte = Marshal.ReadByte(data);
            }
        }

        private static void FakeDeleteBuffers(int n, uint[] buffers)
        {
            _deleteBufferCount = n;
            if (buffers != null && buffers.Length > 0)
            {
                _deletedBuffer = buffers[0];
            }
        }

        private static void FakeVertexAttribPointer(uint index, int size, VertexAttribPointerType type, bool normalized, int stride, IntPtr pointer)
        {
            _vertexAttributeIndex = index;
            _vertexAttributeSize = size;
            _vertexAttributeType = type;
            _vertexAttributeNormalized = normalized;
            _vertexAttributeStride = stride;
            _vertexAttributePointer = pointer;
        }

        private static void FakeEnableVertexAttribArray(uint index)
        {
            _enabledVertexAttributeIndex = index;
        }

        private static void FakeGenTextures(int n, uint[] textures)
        {
            _genTextureCount = n;
            if (textures != null && textures.Length > 0)
            {
                textures[0] = _generatedTextureId;
            }
        }

        private static void FakeDeleteTextures(int n, uint[] textures)
        {
            _deleteTextureCount = n;
            if (textures != null && textures.Length > 0)
            {
                _deletedTexture = textures[0];
            }
        }

        private static void FakeActiveTexture(TextureUnit texture)
        {
            _activeTexture = texture;
        }

        private static void FakeBindTexture(TextureTarget target, uint texture)
        {
            _boundTextureTarget = target;
            _boundTexture = texture;
        }

        private static void FakePixelStorei(StoreParameter pname, int param)
        {
            _pixelStoreParameter = pname;
            _pixelStoreValue = param;
        }

        private static void FakeTexParameteri(TextureTarget target, TextureParameterName pname, TextureParameter param)
        {
            TextureParameters.Add((target, pname, param));
        }

        private static void FakeTexImage2D(TextureTarget target, int level, PixelInternalFormat internalFormat, int width, int height, int border, PixelFormat format, PixelType type, IntPtr data)
        {
            _texImageTarget = target;
            _texImageLevel = level;
            _texImageInternalFormat = internalFormat;
            _texImageWidth = width;
            _texImageHeight = height;
            _texImageBorder = border;
            _texImageFormat = format;
            _texImageType = type;
            _texImageData = data;
        }

        private static void FakeGenFramebuffers(int count, uint[] framebuffers)
        {
            _genFramebufferCount = count;
            if (framebuffers != null && framebuffers.Length > 0)
            {
                framebuffers[0] = _generatedFramebufferId;
            }
        }

        private static void FakeBindFramebuffer(FramebufferTarget target, uint framebuffer)
        {
            _boundFramebufferTarget = target;
            _boundFramebuffer = framebuffer;
        }

        private static void FakeFramebufferTexture2D(FramebufferTarget target, FramebufferAttachment attachment, TextureTarget texTarget, uint texture, int level)
        {
            _framebufferTextureTarget = target;
            _framebufferAttachment = attachment;
            _framebufferTextureTargetKind = texTarget;
            _framebufferTexture = texture;
            _framebufferLevel = level;
        }

        private static void FakeViewport(int x, int y, int width, int height)
        {
            _viewportX = x;
            _viewportY = y;
            _viewportWidth = width;
            _viewportHeight = height;
        }

        private static void FakeScissor(int x, int y, int width, int height)
        {
            _scissorX = x;
            _scissorY = y;
            _scissorWidth = width;
            _scissorHeight = height;
        }

        private static void FakeEnable(EnableCap cap)
        {
            _enabledCap = cap;
            _enableCallCount++;
        }

        private static void FakeDisable(EnableCap cap)
        {
            _disabledCap = cap;
            _disableCallCount++;
        }

        private static void FakeBlendEquation(BlendEquationMode mode)
        {
            _blendEquation = mode;
        }

        private static void FakeBlendFunc(BlendingFactorSrc sfactor, BlendingFactorDest dfactor)
        {
            _blendSource = sfactor;
            _blendDestination = dfactor;
        }

        private static void FakeClearColor(float r, float g, float b, float a)
        {
            _clearRed = r;
            _clearGreen = g;
            _clearBlue = b;
            _clearAlpha = a;
        }

        private static void FakeClear(ClearBufferMasks mask)
        {
            _clearMask = mask;
            _clearCallCount++;
        }

        private static void FakeUseProgram(uint program)
        {
            _usedProgram = program;
        }

        private static void FakeDrawArrays(PrimitiveType mode, int first, int count)
        {
            _drawArraysMode = mode;
            _drawArraysFirst = first;
            _drawArraysCount = count;
        }

        private static void FakeDrawElements(PrimitiveType mode, int count, DrawElementsType type, IntPtr indices)
        {
            _drawElementsMode = mode;
            _drawElementsCount = count;
            _drawElementsType = type;
            _drawElementsIndices = indices;
        }

        private static IntPtr ResolveNativeGetErrorPointer()
        {
            if (_nativeGetErrorResolved)
            {
                return _nativeGetErrorPointer;
            }

            _nativeGetErrorResolved = true;

            string symbol;
            string[] libraryNames;
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                symbol = "GetCurrentProcessId";
                libraryNames = new[] {"kernel32.dll"};
            }
            else if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
            {
                symbol = "getpid";
                libraryNames = new[] {"libSystem.B.dylib", "/usr/lib/libSystem.B.dylib"};
            }
            else
            {
                symbol = "getpid";
                libraryNames = new[] {"libc.so.6", "libc"};
            }

            foreach (string libraryName in libraryNames)
            {
                if (NativeLibrary.TryLoad(libraryName, out IntPtr library) &&
                    NativeLibrary.TryGetExport(library, symbol, out IntPtr pointer))
                {
                    _nativeGetErrorPointer = pointer;
                    return pointer;
                }
            }

            return IntPtr.Zero;
        }
    }

    /// <summary>
    ///     Disables parallel execution for tests that replace the global fake OpenGL resolver.
    /// </summary>
    [CollectionDefinition("OpenGlGraphicsDeviceCollection", DisableParallelization = true)]
    public class OpenGlGraphicsDeviceCollectionDefinition
    {
    }
}
