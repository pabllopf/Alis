// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:Gl.cs
// 
//  Author:Pablo Perdomo Falcón
//  Web:https://www.pabllopf.dev/
// 
//  Copyright (c) 2021 GNU General Public License v3.0
// 
//  This program is free software:you can redistribute it and/or modify
//  it under the terms of the GNU General Public License as published by
//  the Free Software Foundation, either version 3 of the License, or
//  (at your option) any later version.
// 
//  This program is distributed in the hope that it will be useful,
//  but WITHOUT ANY WARRANTY without even the implied warranty of
//  MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.See the
//  GNU General Public License for more details.
// 
//  You should have received a copy of the GNU General Public License
//  along with this program.If not, see <http://www.gnu.org/licenses/>.
// 
//  --------------------------------------------------------------------------

using System;
using System.Buffers;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using System.Text;
using Alis.Core.Aspect.Math.Matrix;
using Alis.Core.Graphic.OpenGL.Delegates;
using Alis.Core.Graphic.OpenGL.Enums;

namespace Alis.Core.Graphic.OpenGL
{
    /// <summary>
    ///     The gl class
    /// </summary>
    public static class Gl
    {
        /// <summary>
        ///     Activates the specified texture unit
        /// </summary>
        /// <param name="texture">The texture unit</param>
        public delegate void ActiveTexture(TextureUnit texture);

        // Enum para FramebufferTarget

        /// <summary>
        ///     The bind framebuffer
        /// </summary>
        public delegate void BindFramebuffer(FramebufferTarget target, uint framebuffer);

        /// <summary>
        ///     The framebuffer texture
        /// </summary>
        public delegate void FramebufferTexture2D(FramebufferTarget target, FramebufferAttachment attachment, TextureTarget texTarget, uint texture, int level);

        /// <summary>
        ///     Generates framebuffer object names.
        /// </summary>
        public delegate void GenFramebuffers(int count, uint[] framebuffers);

        /// <summary>
        ///     The get integerv
        /// </summary>
        public delegate void GetIntegerv(int pname, int[] data);

        /// <summary>
        ///     The get proc address delegate
        /// </summary>
        public delegate IntPtr GetProcAddressDelegate(string procName);

        /// <summary>
        ///     Sets the width of lines to be rasterized
        /// </summary>
        /// <param name="width">The width of the line</param>
        public delegate void LineWidth(float width);

        /// <summary>
        ///     The read pixels
        /// </summary>
        public delegate void ReadPixels(int x, int y, int width, int height, PixelFormat format, PixelType type, IntPtr pixels);

        /// <summary>
        ///     The uniform matrix 2x fv del
        /// </summary>
        public delegate void UniformMatrix2x3FvDel(int location, int count, bool transpose, Span<float> value);

        /// <summary>
        ///     The get proc address
        /// </summary>
        private static GetProcAddressDelegate _getProcAddress;

        /// <summary>
        ///     Resolver for which the cached delegates were created. Kept as a reference so tests
        ///     that replace <see cref="_getProcAddress" /> through reflection still resolve fresh
        ///     commands instead of invoking stale native pointers.
        /// </summary>
        private static GetProcAddressDelegate _cachedResolver;

        /// <summary>
        ///     Monotonic generation used to invalidate every per-type delegate cache when the
        ///     resolver changes.
        /// </summary>
        private static int _commandGeneration;

        /// <summary>
        ///     Temporary array for single uint OpenGL operations
        /// </summary>
        private static readonly uint[] Uint1 = new uint[1];

        /// <summary>
        ///     Temporary array for single int OpenGL operations
        /// </summary>
        private static readonly int[] Int1 = new int[1];

        /// <summary>
        ///     Temporary array for 4x4 matrix float operations
        /// </summary>
        private static readonly float[] Matrix4Float = new float[16];

        /// <summary>
        ///     The get string
        /// </summary>
        public static GetString GetString => GetCommand<GetString>("glGetString");

        /// <summary>
        ///     The gen buffers
        /// </summary>
        public static GenBuffers GlGenBuffers => GetCommand<GenBuffers>("glGenBuffers");

        /// <summary>
        ///     The delete buffers
        /// </summary>
        public static DeleteBuffers GlDeleteBuffers => GetCommand<DeleteBuffers>("glDeleteBuffers");

        /// <summary>
        ///     Gets the value of the gl get integer v
        /// </summary>
        public static GetIntegerv GlGetIntegerV => GetCommand<GetIntegerv>("glGetIntegerv");

        /// <summary>
        ///     The viewport
        /// </summary>
        public static Viewport GlViewport => GetCommand<Viewport>("glViewport");

        /// <summary>
        ///     The clear color
        /// </summary>
        public static ClearColor GlClearColor => GetCommand<ClearColor>("glClearColor");

        /// <summary>
        ///     The color 4f
        /// </summary>
        public static Color4F GlColor4F => GetCommand<Color4F>("glColor4f");


        /// <summary>
        ///     The end
        /// </summary>
        public static End GlEnd => GetCommand<End>("glEnd");

        /// <summary>
        ///     The clear
        /// </summary>
        public static Clear GlClear => GetCommand<Clear>("glClear");

        /// <summary>
        ///     The enable
        /// </summary>
        public static Enable GlEnable => GetCommand<Enable>("glEnable");

        /// <summary>
        ///     The disable
        /// </summary>
        public static Disable GlDisable => GetCommand<Disable>("glDisable");

        /// <summary>
        ///     The blend equation
        /// </summary>
        public static BlendEquation GlBlendEquation => GetCommand<BlendEquation>("glBlendEquation");

        /// <summary>
        ///     The blend func
        /// </summary>
        public static BlendFunc GlBlendFunc => GetCommand<BlendFunc>("glBlendFunc");

        /// <summary>
        ///     The use program
        /// </summary>
        public static UseProgram GlUseProgram => GetCommand<UseProgram>("glUseProgram");

        /// <summary>
        ///     The get shader
        /// </summary>
        public static GetShaderiv GlGetShaderIv => GetCommand<GetShaderiv>("glGetShaderiv");

        /// <summary>
        ///     The get shader info log del
        /// </summary>
        public static GetShaderInfoLogDel GlGetShaderInfoLog => GetCommand<GetShaderInfoLogDel>("glGetShaderInfoLog");

        /// <summary>
        ///     The create shader
        /// </summary>
        public static CreateShader GlCreateShader => GetCommand<CreateShader>("glCreateShader");

        /// <summary>
        ///     The begin
        /// </summary>
        public static Begin GlBegin => GetCommand<Begin>("glBegin");

        /// <summary>
        ///     The shader source del
        /// </summary>
        public static ShaderSourceDel GlShaderSource => GetCommand<ShaderSourceDel>("glShaderSource");

        /// <summary>
        ///     The compile shader
        /// </summary>
        public static CompileShader GlCompileShader => GetCommand<CompileShader>("glCompileShader");

        /// <summary>
        ///     The delete shader
        /// </summary>
        public static DeleteShader GlDeleteShader => GetCommand<DeleteShader>("glDeleteShader");

        /// <summary>
        ///     The get programiv
        /// </summary>
        public static GetProgramiv GlGetProgramiv => GetCommand<GetProgramiv>("glGetProgramiv");

        /// <summary>
        ///     The get program info log del
        /// </summary>
        public static GetProgramInfoLogDel GlGetProgramInfoLog => GetCommand<GetProgramInfoLogDel>("glGetProgramInfoLog");

        /// <summary>
        ///     The create program
        /// </summary>
        public static CreateProgram GlCreateProgram => GetCommand<CreateProgram>("glCreateProgram");

        /// <summary>
        ///     The attach shader
        /// </summary>
        public static AttachShader GlAttachShader => GetCommand<AttachShader>("glAttachShader");

        /// <summary>
        ///     The link program
        /// </summary>
        public static LinkProgram GlLinkProgram => GetCommand<LinkProgram>("glLinkProgram");

        /// <summary>
        ///     The get uniform location
        /// </summary>
        public static GetUniformLocation GlGetUniformLocation => GetCommand<GetUniformLocation>("glGetUniformLocation");

        /// <summary>
        ///     The get attrib location
        /// </summary>
        public static GetAttribLocation GlGetAttribLocation => GetCommand<GetAttribLocation>("glGetAttribLocation");

        /// <summary>
        ///     The detach shader
        /// </summary>
        public static DetachShader GlDetachShader => GetCommand<DetachShader>("glDetachShader");

        /// <summary>
        ///     The delete program
        /// </summary>
        public static DeleteProgram GlDeleteProgram => GetCommand<DeleteProgram>("glDeleteProgram");

        /// <summary>
        ///     The get active attrib
        /// </summary>
        public static GetActiveAttrib GlGetActiveAttrib => GetCommand<GetActiveAttrib>("glGetActiveAttrib");

        /// <summary>
        ///     The get active uniform
        /// </summary>
        public static GetActiveUniform GlGetActiveUniform => GetCommand<GetActiveUniform>("glGetActiveUniform");

        /// <summary>
        ///     The uniform 1f
        /// </summary>
        public static Uniform1F GlUniform1F => GetCommand<Uniform1F>("glUniform1f");

        /// <summary>
        ///     The uniform 2f
        /// </summary>
        public static Uniform2F GlUniform2F => GetCommand<Uniform2F>("glUniform2f");

        /// <summary>
        ///     The uniform 3f
        /// </summary>
        public static Uniform3F GlUniform3F => GetCommand<Uniform3F>("glUniform3f");

        /// <summary>
        ///     The uniform 4f
        /// </summary>
        public static Uniform4F GlUniform4F => GetCommand<Uniform4F>("glUniform4f");

        /// <summary>
        ///     The uniform 1i
        /// </summary>
        public static Uniform1I GlUniform1I => GetCommand<Uniform1I>("glUniform1i");

        /// <summary>
        ///     Gets the value of the gl read pixels
        /// </summary>
        public static ReadPixels GlReadPixels => GetCommand<ReadPixels>("glReadPixels");


        /// <summary>
        ///     Gets the value of the gl gen framebuffers
        /// </summary>
        public static GenFramebuffers GlGenFramebuffers => GetCommand<GenFramebuffers>("glGenFramebuffers");

        /// <summary>
        ///     Gets the value of the gl framebuffer texture 2 d
        /// </summary>
        public static FramebufferTexture2D GlFramebufferTexture2D => GetCommand<FramebufferTexture2D>("glFramebufferTexture2D");

        /// <summary>
        ///     The uniform matrix 3fv del
        /// </summary>
        public static UniformMatrix3FvDel GlUniformMatrix3Fv => GetCommand<UniformMatrix3FvDel>("glUniformMatrix3fv");

        /// <summary>
        ///     The uniform matrix 4fv del
        /// </summary>
        public static UniformMatrix4FvDel GlUniformMatrix4Fv => GetCommand<UniformMatrix4FvDel>("glUniformMatrix4fv");

        /// <summary>
        ///     The bind sampler
        /// </summary>
        public static BindSampler GlBindSampler => GetCommand<BindSampler>("glBindSampler");

        /// <summary>
        ///     The bind vertex array
        /// </summary>
        public static BindVertexArray GlBindVertexArray => GetCommand<BindVertexArray>("glBindVertexArray");

        /// <summary>
        ///     The bind buffer
        /// </summary>
        public static BindBuffer GlBindBuffer => GetCommand<BindBuffer>("glBindBuffer");

        /// <summary>
        ///     The vertex 2f
        /// </summary>
        public static Vertex2F GlVertex2F => GetCommand<Vertex2F>("glVertex2f");

        /// <summary>
        ///     Gets the value of the gl tex coord 2 f
        /// </summary>
        public static TexCoord2F GlTexCoord2F => GetCommand<TexCoord2F>("glTexCoord2f");

        /// <summary>
        ///     The enable vertex attrib array del
        /// </summary>
        public static EnableVertexAttribArrayDel GlEnableVertexAttribArray => GetCommand<EnableVertexAttribArrayDel>("glEnableVertexAttribArray");

        /// <summary>
        ///     The disable vertex attrib array
        /// </summary>
        public static DisableVertexAttribArray GlDisableVertexAttribArray => GetCommand<DisableVertexAttribArray>("glDisableVertexAttribArray");

        /// <summary>
        ///     The vertex attrib pointer del
        /// </summary>
        public static VertexAttribPointerDel GlVertexAttribPointer => GetCommand<VertexAttribPointerDel>("glVertexAttribPointer");

        /// <summary>
        ///     Gets the value of the gl bind framebuffer
        /// </summary>
        public static BindFramebuffer GlBindFramebuffer => GetCommand<BindFramebuffer>("glBindFramebuffer");

        /// <summary>
        ///     The bind texture
        /// </summary>
        public static BindTexture GlBindTexture => GetCommand<BindTexture>("glBindTexture");

        /// <summary>
        ///     The buffer data
        /// </summary>
        public static BufferData GlBufferData => GetCommand<BufferData>("glBufferData");

        /// <summary>
        ///     The scissor
        /// </summary>
        public static Scissor GlScissor => GetCommand<Scissor>("glScissor");

        /// <summary>
        ///     The draw elements base vertex
        /// </summary>
        public static DrawElementsBaseVertex GlDrawElementsBaseVertex => GetCommand<DrawElementsBaseVertex>("glDrawElementsBaseVertex");

        /// <summary>
        ///     The delete vertex arrays
        /// </summary>
        public static DeleteVertexArrays GlDeleteVertexArrays => GetCommand<DeleteVertexArrays>("glDeleteVertexArrays");

        /// <summary>
        ///     The gen vertex arrays
        /// </summary>
        public static GenVertexArrays GlGenVertexArrays => GetCommand<GenVertexArrays>("glGenVertexArrays");

        /// <summary>
        ///     The gen textures
        /// </summary>
        public static GenTextures GlGenTextures => GetCommand<GenTextures>("glGenTextures");

        /// <summary>
        ///     The pixel storei
        /// </summary>
        public static Storei GlPixelStorei => GetCommand<Storei>("glPixelStorei");

        /// <summary>
        ///     The tex image
        /// </summary>
        public static TexImage2D GlTexImage2D => GetCommand<TexImage2D>("glTexImage2D");

        /// <summary>
        ///     The tex parameteri
        /// </summary>
        public static TexParameteri GlTexParameteri => GetCommand<TexParameteri>("glTexParameteri");

        /// <summary>
        ///     The delete textures
        /// </summary>
        public static DeleteTextures GlDeleteTextures => GetCommand<DeleteTextures>("glDeleteTextures");

        /// <summary>
        ///     The draw arrays
        /// </summary>
        public static DrawArrays GlDrawArrays => GetCommand<DrawArrays>("glDrawArrays");

        /// <summary>
        ///     The draw elements
        /// </summary>
        public static DrawElements GlDrawElements => GetCommand<DrawElements>("glDrawElements");

        /// <summary>
        ///     The polygon mode
        /// </summary>
        public static PolygonMode GlPolygonMode => GetCommand<PolygonMode>("glPolygonMode");

        /// <summary>
        ///     Gets or sets whether shader sources are adapted to OpenGL ES 3.00 / WebGL2.
        ///     Set by the WebAssembly platform once its GL context is ready.
        /// </summary>
        public static bool WebGLMode { get; set; }

        /// <summary>
        ///     Monotonic generation that changes whenever the GL command resolver is replaced.
        ///     Caches that own GPU objects (such as shared sprite textures) can use it to discard
        ///     stale handles after a context reset.
        /// </summary>
        public static int ResolverGeneration => _commandGeneration;

        /// <summary>
        ///     Gets the value of glGetError
        /// </summary>
        internal static GetError GlGetErrorDelegate => GetCommand<GetError>("glGetError");

        /// <summary>
        ///     Gets the value of the gl line width delegate
        /// </summary>
        public static LineWidth GlLineWidthDelegate => GetCommand<LineWidth>("glLineWidth");

        /// <summary>
        ///     Gets the value of the gl active texture delegate
        /// </summary>
        public static ActiveTexture GlActiveTextureDelegate => GetCommand<ActiveTexture>("glActiveTexture");

        /// <summary>
        ///     Initializes the get proc address
        /// </summary>
        /// <param name="getProcAddress">The get proc address</param>
        public static void Initialize(GetProcAddressDelegate getProcAddress)
        {
            _getProcAddress = getProcAddress;
            _cachedResolver = null;
            _commandGeneration++;
        }

        /// <summary>
        ///     Per-delegate-type cache of resolved OpenGL entry points. Resolving a symbol with
        ///     dlsym and building a new marshalling stub on every GL call is extremely expensive,
        ///     so each command is resolved once per resolver generation.
        /// </summary>
        /// <typeparam name="T">Delegate type of the OpenGL command.</typeparam>
        private static class CommandSlot<T> where T : class
        {
            /// <summary>Gets or sets the cached marshalling delegate.</summary>
            internal static T Value { get; set; }
        }

        /// <summary>
        /// The type
        /// </summary>
        private static readonly Dictionary<Type, int> CommandGenerations = new Dictionary<Type, int>();
        /// <summary>
        /// The type
        /// </summary>
        private static readonly Dictionary<Type, string> CommandNames = new Dictionary<Type, string>();

        /// <summary>
        /// Gets the cached generation
        /// </summary>
        /// <typeparam name="T">The </typeparam>
        /// <returns>The int</returns>
        private static int GetCachedGeneration<T>() =>
            CommandGenerations.TryGetValue(typeof(T), out int generation) ? generation : -1;

        /// <summary>
        /// Sets the cached generation using the specified generation
        /// </summary>
        /// <typeparam name="T">The </typeparam>
        /// <param name="generation">The generation</param>
        private static void SetCachedGeneration<T>(int generation) => CommandGenerations[typeof(T)] = generation;

        /// <summary>
        /// Gets the cached name
        /// </summary>
        /// <typeparam name="T">The </typeparam>
        /// <returns>The string</returns>
        private static string GetCachedName<T>() =>
            CommandNames.TryGetValue(typeof(T), out string name) ? name : null;

        /// <summary>
        /// Sets the cached name using the specified name
        /// </summary>
        /// <typeparam name="T">The </typeparam>
        /// <param name="name">The name</param>
        private static void SetCachedName<T>(string name) => CommandNames[typeof(T)] = name;

        /// <summary>
        ///     Gets the command using the specified command
        /// </summary>
        /// <typeparam name="T">The delegate type to create from the function pointer</typeparam>
        /// <param name="command">The name of the OpenGL function to resolve</param>
        /// <exception cref="InvalidOperationException">Inicialize called before Initialize</exception>
        /// <exception cref="ExternalException">{command} from {typeof(T).Name}</exception>
        /// <returns>The delegate wrapping the native function pointer</returns>
        private static T GetCommand<T>(string command) where T : class
        {
            GetProcAddressDelegate resolver = _getProcAddress;
            if (resolver == null)
            {
                throw new InvalidOperationException("Inicialize called before Initialize");
            }

            if (!ReferenceEquals(_cachedResolver, resolver))
            {
                _cachedResolver = resolver;
                _commandGeneration++;
            }

            if (GetCachedGeneration<T>() == _commandGeneration && GetCachedName<T>() == command &&
                CommandSlot<T>.Value != null)
            {
                return CommandSlot<T>.Value;
            }

            IntPtr ptr = resolver(command);
            if (ptr == IntPtr.Zero)
            {
                throw new ExternalException($"{command} from {nameof(T)}");
            }

            T value = Marshal.GetDelegateForFunctionPointer<T>(ptr);
            SetCachedGeneration<T>(_commandGeneration);
            SetCachedName<T>(command);
            CommandSlot<T>.Value = value;
            return value;
        }

        /// <summary>
        ///     Gls the get string using the specified pname
        /// </summary>
        /// <param name="pname">The pname</param>
        /// <returns>The string</returns>
        public static string GlGetString(StringName pname)
        {
            IntPtr ptr = GetString(pname);
            if (ptr == IntPtr.Zero)
            {
                return string.Empty;
            }

            int length = 0;
            while (Marshal.ReadByte(ptr, length) != 0)
            {
                length++;
            }

            byte[] buffer = new byte[length];
            Marshal.Copy(ptr, buffer, 0, length);

            return Encoding.ASCII.GetString(buffer);
        }

        /// <summary>
        ///     Gens the buffer
        /// </summary>
        /// <returns>The generated buffer handle</returns>
        public static uint GenBuffer()
        {
            Uint1[0] = 0;
            GlGenBuffers(1, Uint1);
            return Uint1[0];
        }

        /// <summary>
        ///     Deletes the buffer using the specified buffer
        /// </summary>
        /// <param name="buffer">The buffer handle to delete</param>
        public static void DeleteBuffer(uint buffer)
        {
            Uint1[0] = 0;
            GlDeleteBuffers(1, Uint1);
            Uint1[0] = 0;
        }

        /// <summary>
        ///     Gets the shader info log using the specified shader
        /// </summary>
        /// <param name="shader">The shader object handle</param>
        /// <returns>The shader compilation info log</returns>
        public static string GetShaderInfoLog(uint shader)
        {
            GlGetShaderIv(shader, ShaderParameter.InfoLogLength, Int1);
            if (Int1[0] == 0)
            {
                return string.Empty;
            }

            StringBuilder sb = new StringBuilder(Int1[0]);
            GlGetShaderInfoLog(shader, sb.Capacity, Int1, sb);
            return sb.ToString();
        }

        /// <summary>
        ///     Shaders the source using the specified shader
        /// </summary>
        /// <param name="shader">The shader object handle</param>
        /// <param name="source">The shader source code string</param>
        public static void ShaderSource(uint shader, string source)
        {
            if (WebGLMode)
            {
                source = AdaptShaderForWebGL(source);
            }

            Int1[0] = source.Length;
            GlShaderSource(shader, 1, new[] {source}, Int1);
        }

        /// <summary>
        ///     Converts desktop GLSL 330/150 shader sources into GLSL ES 3.00 compatible with
        ///     WebGL2. Adds the mandatory float/int precision qualifiers when missing.
        /// </summary>
        /// <param name="source">Original shader source.</param>
        /// <returns>Shader source accepted by WebGL2.</returns>
        internal static string AdaptShaderForWebGL(string source)
        {
            if (string.IsNullOrEmpty(source))
            {
                return source;
            }

            string result = source;
            int versionIndex = result.IndexOf("#version", StringComparison.Ordinal);
            if (versionIndex < 0)
            {
                if (result.IndexOf("precision ", StringComparison.Ordinal) < 0)
                {
                    result = "precision highp float;\nprecision highp int;\n" + result;
                }

                return result;
            }

            // GLSL ES requires #version on the very first line with no preceding blank lines.
            if (versionIndex > 0)
            {
                result = result.Substring(versionIndex);
                versionIndex = 0;
            }

            int lineEnd = result.IndexOf('\n', versionIndex);
            string remainder = lineEnd >= 0 ? result.Substring(lineEnd + 1) : string.Empty;
            result = "#version 300 es\n" + remainder;
            if (result.IndexOf("precision ", StringComparison.Ordinal) < 0)
            {
                result = result.Insert("#version 300 es\n".Length, "precision highp float;\nprecision highp int;\n");
            }

            return result;
        }

        /// <summary>
        ///     Describes whether get shader compile status
        /// </summary>
        /// <param name="shader">The shader object handle</param>
        /// <returns>True if compilation succeeded, otherwise false</returns>
        public static bool GetShaderCompileStatus(uint shader)
        {
            GlGetShaderIv(shader, ShaderParameter.CompileStatus, Int1);
            return Int1[0] == 1;
        }

        /// <summary>
        ///     Gets the program info log using the specified program
        /// </summary>
        /// <param name="program">The program object handle</param>
        /// <returns>The program linking info log</returns>
        public static string GetProgramInfoLog(uint program)
        {
            GlGetProgramiv(program, ProgramParameter.InfoLogLength, Int1);
            if (Int1[0] == 0)
            {
                return string.Empty;
            }

            StringBuilder sb = new StringBuilder(Int1[0]);
            GlGetProgramInfoLog(program, sb.Capacity, Int1, sb);
            return sb.ToString();
        }

        /// <summary>
        ///     Describes whether get program link status
        /// </summary>
        /// <param name="program">The program object handle</param>
        /// <returns>True if linking succeeded, otherwise false</returns>
        public static bool GetProgramLinkStatus(uint program)
        {
            GlGetProgramiv(program, ProgramParameter.LinkStatus, Int1);
            return Int1[0] == 1;
        }

        /// <summary>
        ///     Uniforms the matrix 4fv using the specified location
        /// </summary>
        /// <param name="location">The uniform variable location</param>
        /// <param name="param">The 4x4 matrix value to set</param>
        public static void UniformMatrix4Fv(int location, Matrix4X4 param)
        {
            Matrix4Float[0] = param.M11;
            Matrix4Float[1] = param.M12;
            Matrix4Float[2] = param.M13;
            Matrix4Float[3] = param.M14;
            Matrix4Float[4] = param.M21;
            Matrix4Float[5] = param.M22;
            Matrix4Float[6] = param.M23;
            Matrix4Float[7] = param.M24;
            Matrix4Float[8] = param.M31;
            Matrix4Float[9] = param.M32;
            Matrix4Float[10] = param.M33;
            Matrix4Float[11] = param.M34;
            Matrix4Float[12] = param.M41;
            Matrix4Float[13] = param.M42;
            Matrix4Float[14] = param.M43;
            Matrix4Float[15] = param.M44;

            GlUniformMatrix4Fv(location, 1, false, Matrix4Float);
        }

        /// <summary>
        ///     Vertexes the attrib pointer using the specified index
        /// </summary>
        /// <param name="index">The vertex attribute index</param>
        /// <param name="size">The number of components per attribute</param>
        /// <param name="type">The data type of each component</param>
        /// <param name="normalized">Whether fixed-point values should be normalized</param>
        /// <param name="stride">The byte offset between consecutive attributes</param>
        /// <param name="pointer">The offset in bytes to the first component</param>
        /// <exception cref="ArgumentOutOfRangeException"></exception>
        public static void VertexAttribPointer(int index, int size, VertexAttribPointerType type, bool normalized, int stride, IntPtr pointer)
        {
            if (index < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            GlVertexAttribPointer((uint) index, size, type, normalized, stride, pointer);
        }

        /// <summary>
        ///     Enables the vertex attrib array using the specified index
        /// </summary>
        /// <param name="index">The vertex attribute index to enable</param>
        /// <exception cref="ArgumentOutOfRangeException"></exception>
        public static void EnableVertexAttribArray(int index)
        {
            if (index < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            GlEnableVertexAttribArray((uint) index);
        }

        /// <summary>
        ///     Gens the vertex array
        /// </summary>
        /// <returns>The generated vertex array handle</returns>
        public static uint GenVertexArray()
        {
            Uint1[0] = 0;
            GlGenVertexArrays(1, Uint1);
            return Uint1[0];
        }

        /// <summary>
        ///     Deletes the vertex array using the specified vao
        /// </summary>
        /// <param name="vao">The vertex array handle to delete</param>
        public static void DeleteVertexArray(uint vao)
        {
            Uint1[0] = vao;
            GlDeleteVertexArrays(1, Uint1);
        }

        /// <summary>
        ///     Generates a single framebuffer object handle.
        /// </summary>
        /// <returns>The generated framebuffer handle.</returns>
        public static uint GenFramebuffer()
        {
            Uint1[0] = 0;
            GlGenFramebuffers(1, Uint1);
            return Uint1[0];
        }

        /// <summary>
        ///     Generates the texture
        /// </summary>
        /// <returns>The generated texture handle</returns>
        public static uint GenTexture()
        {
            Uint1[0] = 0;
            GlGenTextures(1, Uint1);
            return Uint1[0];
        }

        /// <summary>
        ///     Deletes the texture using the specified texture
        /// </summary>
        /// <param name="texture">The texture handle to delete</param>
        public static void DeleteTexture(uint texture)
        {
            Uint1[0] = texture;
            GlDeleteTextures(1, Uint1);
        }

        /// <summary>
        ///     Generates the mipmap using the specified texture 2 d
        /// </summary>
        /// <param name="texture2D">The texture target for which to generate mipmaps</param>
        public static void GenerateMipmap(TextureTarget texture2D) => GetCommand<GetString>("glGenerateMipmap");

        /// <summary>
        ///     Gets the last error from OpenGL
        /// </summary>
        /// <returns>Error code</returns>
        public static int GlGetError() => GlGetErrorDelegate();

        /// <summary>
        ///     Gls the line width using the specified width
        /// </summary>
        /// <param name="width">The width of the line to set</param>
        public static void GlLineWidth(float width)
        {
            GlLineWidthDelegate(width);
        }

        /// <summary>
        ///     Gls the active texture using the specified texture
        /// </summary>
        /// <param name="texture">The texture unit to activate</param>
        public static void GlActiveTexture(TextureUnit texture)
        {
            GlActiveTextureDelegate(texture);
        }

        /// <summary>
        ///     Gls the get integerv using the specified i
        /// </summary>
        /// <param name="i">The parameter name to query</param>
        /// <param name="viewport">The array to receive the queried values</param>
        public static void GlGetIntegerv(int i, int[] viewport)
        {
            GlGetIntegerV(i, viewport);
        }

        /// <summary>
        ///     Gls the get integerv into the supplied span.
        /// </summary>
        /// <param name="i">The parameter name to query.</param>
        /// <param name="viewport">The destination span for the queried values.</param>
        [EditorBrowsable(EditorBrowsableState.Advanced)]
        public static void GlGetIntegerv(int i, Span<int> viewport)
        {
            GetIntegerv command = GlGetIntegerV;
            int[] buffer = ArrayPool<int>.Shared.Rent(viewport.Length);
            try
            {
                command(i, buffer);
                buffer.AsSpan(0, viewport.Length).CopyTo(viewport);
            }
            finally
            {
                ArrayPool<int>.Shared.Return(buffer);
            }
        }

        /// <summary>
        ///     Uploads span data to the specified OpenGL buffer.
        /// </summary>
        /// <param name="target">The buffer target.</param>
        /// <param name="data">The data to upload.</param>
        /// <param name="usage">The usage hint.</param>
        [EditorBrowsable(EditorBrowsableState.Advanced)]
        [SuppressMessage("SonarAnalyzer.CSharp", "S6640", Justification = "Pinned span pointer is required for the native buffer upload")]
        public static unsafe void GlBufferDataSpan(BufferTarget target, Span<float> data, BufferUsageHint usage)
        {
            BufferData command = GlBufferData;
            fixed (float* pointer = data)
            {
                command(target, new IntPtr(data.Length * sizeof(float)), new IntPtr(pointer), usage);
            }
        }

        /// <summary>
        ///     Sets a 4x4 uniform matrix from a readonly span.
        /// </summary>
        /// <param name="location">The uniform location.</param>
        /// <param name="count">The number of matrices.</param>
        /// <param name="transpose">Whether to transpose the matrix.</param>
        /// <param name="value">The matrix values.</param>
        [EditorBrowsable(EditorBrowsableState.Advanced)]
        public static void GlUniformMatrix4FvSpan(int location, int count, bool transpose, ReadOnlySpan<float> value)
        {
            UniformMatrix4FvDel command = GlUniformMatrix4Fv;
            float[] buffer = ArrayPool<float>.Shared.Rent(value.Length);
            try
            {
                value.CopyTo(buffer);
                command(location, count, transpose, buffer);
            }
            finally
            {
                ArrayPool<float>.Shared.Return(buffer);
            }
        }

        /// <summary>
        ///     Sets a 3x3 uniform matrix from a readonly span.
        /// </summary>
        /// <param name="location">The uniform location.</param>
        /// <param name="count">The number of matrices.</param>
        /// <param name="transpose">Whether to transpose the matrix.</param>
        /// <param name="value">The matrix values.</param>
        [EditorBrowsable(EditorBrowsableState.Advanced)]
        public static void GlUniformMatrix3FvSpan(int location, int count, bool transpose, ReadOnlySpan<float> value)
        {
            UniformMatrix3FvDel command = GlUniformMatrix3Fv;
            float[] buffer = ArrayPool<float>.Shared.Rent(value.Length);
            try
            {
                value.CopyTo(buffer);
                command(location, count, transpose, buffer);
            }
            finally
            {
                ArrayPool<float>.Shared.Return(buffer);
            }
        }

        /// <summary>
        ///     Gls the get shader using the specified vertex shader
        /// </summary>
        /// <param name="vertexShader">The vertex shader</param>
        /// <param name="compileStatus">The compile status</param>
        /// <param name="i">The output value for the queried shader parameter</param>
        public static void GlGetShader(uint vertexShader, object compileStatus, out int i)
        {
            GlGetShaderIv(vertexShader, (ShaderParameter) compileStatus, Int1);
            i = Int1[0];
        }

        /// <summary>
        ///     Gls the get program using the specified shader program
        /// </summary>
        /// <param name="shaderProgram">The shader program</param>
        /// <param name="linkStatus">The link status</param>
        /// <param name="res">The output value for the queried program parameter</param>
        public static void GlGetProgram(uint shaderProgram, object linkStatus, out int res)
        {
            GlGetProgramiv(shaderProgram, (ProgramParameter) linkStatus, Int1);
            res = Int1[0];
        }

        /// <summary>
        ///     Gls the uniform matrix 2x 3 using the specified view projection location
        /// </summary>
        /// <param name="viewProjectionLocation">The view projection location</param>
        /// <param name="b">Whether to transpose the matrix</param>
        /// <param name="matrix">The matrix values to set</param>
        public static void GlUniformMatrix2x3(int viewProjectionLocation, bool b, Span<float> matrix)
        {
            GetCommand<UniformMatrix2x3FvDel>("glUniformMatrix2x3fv")(viewProjectionLocation, 1, b, matrix);
        }

        /// <summary>
        ///     The get error
        /// </summary>
        internal delegate int GetError();
    }
}