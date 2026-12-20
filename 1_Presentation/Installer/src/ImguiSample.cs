// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:ImguiSample.cs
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
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Alis.Core.Aspect.Logging;
using Alis.Core.Aspect.Math.Matrix;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Graphic.OpenGL;
using Alis.Core.Graphic.OpenGL.Enums;
using Alis.Core.Graphic.Platforms;
using Alis.Extension.Graphic.Ui;
using Alis.Extension.Graphic.Ui.Extras.GuizMo;
using Alis.Extension.Graphic.Ui.Extras.Node;
using Alis.Extension.Graphic.Ui.Extras.Plot;

namespace Alis.App.Installer
{
    /// <summary>
    ///     Simple ImGui example using the native platform and OpenGL.
    ///     The code is structured to avoid exception-heavy control flow and uses
    ///     Debug assertions / conditional checks instead of try/catch for validation.
    /// </summary>
    public class ImguiSample : IExample
    {
        /// <summary>
        ///     The vector
        /// </summary>
        internal readonly Vector2F[] _lastClickPos = new Vector2F[5];

        /// <summary>
        ///     The last click time
        /// </summary>
        internal readonly double[] _lastClickTime = new double[5];

        /// <summary>
        ///     The platform
        /// </summary>
        internal readonly INativePlatform _platform;

        /// <summary>
        ///     The prev mouse down
        /// </summary>
        internal readonly bool[] _prevMouseDown = new bool[5];

        /// <summary>
        ///     The mouse buttons from platform
        /// </summary>
        private bool[] _mButtons = new bool[5];

        /// <summary>
        ///     The mouse down list
        /// </summary>
        private List<bool> _mouseDownList;

        /// <summary>
        ///     The mouse clicked
        /// </summary>
        private List<bool> _mouseClicked;

        /// <summary>
        ///     The mouse double clicked
        /// </summary>
        private List<bool> _mouseDoubleClicked;

        /// <summary>
        ///     The mouse clicked time
        /// </summary>
        private List<double> _mouseClickedTime;

        /// <summary>
        ///     The mouse clicked count
        /// </summary>
        private List<ushort> _mouseClickedCount;

        /// <summary>
        ///     The counter
        /// </summary>
        internal int _counter = 0;

        /// <summary>
        ///     The ebo
        /// </summary>
        private uint _ebo;

        /// <summary>
        ///     The font texture
        /// </summary>
        private uint _fontTexture;

        /// <summary>
        ///     The shader program
        /// </summary>
        private uint _shaderProgram;

        /// <summary>
        ///     The show demo
        /// </summary>
        private bool _showDemo = true;

        /// <summary>
        ///     The vao
        /// </summary>
        private uint _vao;

        /// <summary>
        ///     The vbo
        /// </summary>
        private uint _vbo;

        /// <summary>
        ///     Initializes a new instance of the <see cref="ImguiSample" /> class
        /// </summary>
        /// <param name="platform">The platform</param>
        public ImguiSample(INativePlatform platform) : this() => _platform = platform;

        /// <summary>
        ///     Initializes a new instance of the <see cref="ImguiSample" /> class
        /// </summary>
        public ImguiSample()
        {
            _mouseDownList = new List<bool>(new bool[5]);
            _mouseClicked = new List<bool>(new bool[5]);
            _mouseDoubleClicked = new List<bool>(new bool[5]);
            _mouseClickedTime = new List<double>(new double[5]);
            _mouseClickedCount = new List<ushort>(new ushort[5]);
        }

        /// <summary>
        ///     Initialize GL resources and ImGui context. Uses assertions and guards
        ///     instead of exception handling for faster execution paths.
        /// </summary>
        public void Initialize()
        {
_platform.MakeContextCurrent();

            IntPtr currentCtx = ImGui.GetCurrentContext();
            
            if (currentCtx == IntPtr.Zero)
            {
                currentCtx = ImGui.CreateContext();
            }
            
            ImGui.SetCurrentContext(currentCtx);

            ImGuiIoPtr io = ImGui.GetIo();
io.BackendFlags |= ImGuiBackendFlags.HasMouseCursors | ImGuiBackendFlags.HasSetMousePos;
            io.ConfigFlags |= ImGuiConfigFlags.NavEnableKeyboard;
            ImGui.StyleColorsDark();

            ImFontAtlasPtr fonts = io.Fonts;
            fonts.GetTexDataAsRgba32(out IntPtr pixelPtr, out int widthPtr, out int heightPtr);

            if ((pixelPtr != IntPtr.Zero) && (widthPtr > 0) && (heightPtr > 0))
            {
_platform.MakeContextCurrent();

                _fontTexture = Gl.GenTexture();
                Gl.GlBindTexture(TextureTarget.Texture2D, _fontTexture);
                Gl.GlTexParameteri(TextureTarget.Texture2D, TextureParameterName.TextureWrapS, TextureParameter.ClampToEdge);
                Gl.GlTexParameteri(TextureTarget.Texture2D, TextureParameterName.TextureWrapT, TextureParameter.ClampToEdge);
                Gl.GlTexParameteri(TextureTarget.Texture2D, TextureParameterName.TextureMinFilter, TextureParameter.Nearest);
                Gl.GlTexParameteri(TextureTarget.Texture2D, TextureParameterName.TextureMagFilter, TextureParameter.Nearest);
                Gl.GlPixelStorei(StoreParameter.UnpackAlignment, 1);

                Logger.Info($"Uploading font texture: width={widthPtr}, height={heightPtr}, ptr=0x{pixelPtr.ToInt64():X}");
                Gl.GlTexImage2D(TextureTarget.Texture2D, 0, PixelInternalFormat.Rgba, widthPtr, heightPtr, 0, PixelFormat.Rgba, PixelType.UnsignedByte, pixelPtr);
                int errPtr = Gl.GlGetError();
                if (errPtr != 0)
                {
                    Logger.Info($"GL error after TexImage2D: 0x{errPtr:X}");
                }

                fonts.SetTexId((IntPtr) _fontTexture);
            }

            const string vertexShaderSource = "#version 330 core\n" +
                                              "layout (location = 0) in vec2 Position;\n" +
                                              "layout (location = 1) in vec2 UV;\n" +
                                              "layout (location = 2) in vec4 Color;\n" +
                                              "out vec2 Frag_UV;\n" +
                                              "out vec4 Frag_Color;\n" +
                                              "uniform mat4 ProjMtx;\n" +
                                              "void main() { Frag_UV = UV; Frag_Color = Color; gl_Position = ProjMtx * vec4(Position.xy, 0, 1); }\n";

            const string fragmentShaderSource = "#version 330 core\n" +
                                                "in vec2 Frag_UV;\n" +
                                                "in vec4 Frag_Color;\n" +
                                                "uniform sampler2D Texture;\n" +
                                                "out vec4 Out_Color;\n" +
                                                "void main() { Out_Color = Frag_Color * texture(Texture, Frag_UV.st); }\n";

            uint vert = Gl.GlCreateShader(ShaderType.VertexShader);
            Gl.ShaderSource(vert, vertexShaderSource);
            Gl.GlCompileShader(vert);
            if (!Gl.GetShaderCompileStatus(vert))
            {
                Logger.Info("Vertex shader compile error: " + Gl.GetShaderInfoLog(vert));
            }

            uint frag = Gl.GlCreateShader(ShaderType.FragmentShader);
            Gl.ShaderSource(frag, fragmentShaderSource);
            Gl.GlCompileShader(frag);
            if (!Gl.GetShaderCompileStatus(frag))
            {
                Logger.Info("Fragment shader compile error: " + Gl.GetShaderInfoLog(frag));
            }

            _shaderProgram = Gl.GlCreateProgram();
            Gl.GlAttachShader(_shaderProgram, vert);
            Gl.GlAttachShader(_shaderProgram, frag);
            Gl.GlLinkProgram(_shaderProgram);
            if (!Gl.GetProgramLinkStatus(_shaderProgram))
            {
                Logger.Info("Shader link error: " + Gl.GetProgramInfoLog(_shaderProgram));
            }

            Gl.GlDeleteShader(vert);
            Gl.GlDeleteShader(frag);

            _vao = Gl.GenVertexArray();
            _vbo = Gl.GenBuffer();
            _ebo = Gl.GenBuffer();

            Gl.GlBindVertexArray(_vao);
            Gl.GlBindBuffer(BufferTarget.ArrayBuffer, _vbo);
            Gl.GlBindBuffer(BufferTarget.ElementArrayBuffer, _ebo);

            int stride = Marshal.SizeOf<ImDrawVert>();
            Gl.VertexAttribPointer(0, 2, VertexAttribPointerType.Float, false, stride, IntPtr.Zero);
            Gl.EnableVertexAttribArray(0);
            Gl.VertexAttribPointer(1, 2, VertexAttribPointerType.Float, false, stride, new IntPtr(8));
            Gl.EnableVertexAttribArray(1);
            Gl.VertexAttribPointer(2, 4, VertexAttribPointerType.UnsignedByte, true, stride, new IntPtr(16));
            Gl.EnableVertexAttribArray(2);

            Gl.GlBindBuffer(BufferTarget.ArrayBuffer, 0);
            Gl.GlBindVertexArray(0);
        }

        /// <summary>
        ///     Main per-frame draw. Updates ImGui IO from the platform and renders.
        ///     Avoids exception handling for common control flow.
        /// </summary>
        public void Draw()
        {
            ImGuiIoPtr io = ImGui.GetIo();

            io.DisplaySize = new Vector2F(_platform.GetWindowWidth(), _platform.GetWindowHeight());

            Span<bool> mouseButtons = _mButtons.AsSpan();
            if (_platform is ISpanNativePlatform spanPlatform)
            {
                spanPlatform.GetMouseState(out int mx, out int my, mouseButtons);
                io.MousePos = new Vector2F(mx, my);
            }
            else
            {
                _platform.GetMouseState(out int mx, out int my, out bool[] mButtons);
                io.MousePos = new Vector2F(mx, my);
                mouseButtons.Clear();
                int copyLength = Math.Min(mButtons.Length, mouseButtons.Length);
                mButtons.AsSpan(0, copyLength).CopyTo(mouseButtons);
            }

            ResetList(_mouseDownList, 5);
            ResetList(_mouseClicked, 5);
            ResetList(_mouseDoubleClicked, 5);
            ResetList(_mouseClickedTime, 5);
            ResetList(_mouseClickedCount, 5);

            UpdateMouseState(io);
            

            ImGui.NewFrame();

            if ((io.ConfigFlags & ImGuiConfigFlags.DockingEnable) != 0)
            {
                ImGui.DockSpaceOverViewport();
            }

            if (_showDemo)
            {
                ImGui.ShowDemoWindow(ref _showDemo);
            }

            ImPlot.ShowDemoWindow();
            ImGuizMo.ShowDemoWindow();
            ImNodes.ShowDemoWindow();

            ImGui.Begin("Alis ImGui Sample");
            ImGui.Text($"Counter: {_counter}");
            if (ImGui.Button("Increment"))
            {
                _counter++;
            }

            ImGui.End();

            ImGui.Render();
            ImDrawData drawData = ImGui.GetDrawData();
            RenderDrawData(drawData);

        }

        /// <summary>
        ///     Resets the supplied list to the specified element count without reallocating its backing storage.
        /// </summary>
        /// <typeparam name="T">The list element type.</typeparam>
        /// <param name="list">The list to reset.</param>
        /// <param name="count">The number of default elements to retain.</param>
        private static void ResetList<T>(List<T> list, int count)
        {
            list.Clear();
            for (int i = 0; i < count; i++)
            {
                list.Add(default);
            }
        }

        /// <summary>
        ///     Updates mouse state from platform input.
        /// </summary>
        internal void UpdateMouseState(ImGuiIoPtr io)
        {
            double now = (double) Stopwatch.GetTimestamp() / Stopwatch.Frequency;

            for (int i = 0; i < 5; i++)
            {
                bool down = i < _mButtons.Length ? _mButtons[i] : default;
                bool prev = _prevMouseDown[i];

                if (down && !prev)
                {
                    _mouseClicked[i] = true;
                    _mouseClickedTime[i] = now;
                    _mouseClickedCount[i] = (ushort) (_mouseClickedCount[i] + 1);

                    double dt = now - _lastClickTime[i];
                    float maxDist = io.MouseDoubleClickMaxDist;
                    float dx = io.MousePos.X - _lastClickPos[i].X;
                    float dy = io.MousePos.Y - _lastClickPos[i].Y;
                    float dist2 = dx * dx + dy * dy;
                    if ((dt <= io.MouseDoubleClickTime) && (dist2 <= maxDist * maxDist))
                    {
                        _mouseDoubleClicked[i] = true;
                        _mouseClickedCount[i] = 2;
                    }

                    _lastClickTime[i] = now;
                    _lastClickPos[i] = io.MousePos;
                }

                _prevMouseDown[i] = down;
            }

            io.MouseDown = _mouseDownList;
            io.MouseClicked = _mouseClicked;
            io.MouseClickedTime = _mouseClickedTime;
            io.MouseClickedCount = _mouseClickedCount;
            io.MouseDoubleClicked = _mouseDoubleClicked;
            io.MouseWheel = _platform.GetMouseWheel();
        }

        /// <summary>
        ///     Cleanups this instance
        /// </summary>
        public void Cleanup()
        {
            if (_vbo != 0)
            {
                Gl.DeleteBuffer(_vbo);
            }

            if (_ebo != 0)
            {
                Gl.DeleteBuffer(_ebo);
            }

            if (_vao != 0)
            {
                Gl.DeleteVertexArray(_vao);
            }

            if (_shaderProgram != 0)
            {
                Gl.GlDeleteProgram(_shaderProgram);
            }

            if (_fontTexture != 0)
            {
                Gl.DeleteTexture(_fontTexture);
            }

            ImGui.SetCurrentContext(new IntPtr());
        }

        /// <summary>
        ///     Renders the draw data using the specified draw data
        /// </summary>
        /// <param name="drawData">The draw data</param>
        internal void RenderDrawData(ImDrawData drawData)
        {
            if (drawData.CmdListsCount == 0)
            {
                return;
            }

            Gl.GlEnable(EnableCap.Blend);
            Gl.GlBlendEquation(BlendEquationMode.FuncAdd);
            Gl.GlBlendFunc(BlendingFactorSrc.SrcAlpha, BlendingFactorDest.OneMinusSrcAlpha);
            Gl.GlDisable(EnableCap.CullFace);
            Gl.GlDisable(EnableCap.DepthTest);
            Gl.GlEnable(EnableCap.ScissorTest);

            Gl.GlViewport(0, 0, _platform.GetWindowWidth(), _platform.GetWindowHeight());

            float l = 0.0f;
            float r = ImGui.GetIo().DisplaySize.X;
            float t = 0.0f;
            float b = ImGui.GetIo().DisplaySize.Y;

            Matrix4X4 ortho = new Matrix4X4(
                2.0f / (r - l), 0, 0, 0,
                0, 2.0f / (t - b), 0, 0,
                0, 0, -1.0f, 0,
                (r + l) / (l - r), (t + b) / (b - t), 0, 1.0f);

            Gl.GlUseProgram(_shaderProgram);
            int projLocation = Gl.GlGetUniformLocation(_shaderProgram, "ProjMtx");
            Gl.UniformMatrix4Fv(projLocation, ortho);
            int texLocation = Gl.GlGetUniformLocation(_shaderProgram, "Texture");
            Gl.GlUniform1I(texLocation, 0);

            Gl.GlBindVertexArray(_vao);

            for (int n = 0; n < drawData.CmdListsCount; n++)
            {
                ImDrawListPtr cmdList = drawData.CmdListsRange[n];

                int vtxBufferSize = cmdList.VtxBuffer.Size * Marshal.SizeOf<ImDrawVert>();
                int idxBufferSize = cmdList.IdxBuffer.Size * sizeof(ushort);

                Gl.GlBindBuffer(BufferTarget.ArrayBuffer, _vbo);
                Gl.GlBufferData(BufferTarget.ArrayBuffer, new IntPtr(vtxBufferSize), cmdList.VtxBuffer.Data, BufferUsageHint.StreamDraw);

                Gl.GlBindBuffer(BufferTarget.ElementArrayBuffer, _ebo);
                Gl.GlBufferData(BufferTarget.ElementArrayBuffer, new IntPtr(idxBufferSize), cmdList.IdxBuffer.Data, BufferUsageHint.StreamDraw);

                long idxOffset = 0;
                for (int cmdi = 0; cmdi < cmdList.CmdBuffer.Size; cmdi++)
                {
                    ImDrawCmd pcmd = cmdList.CmdBuffer[cmdi];
                    if (pcmd.UserCallback == IntPtr.Zero)
                    {
                        IntPtr texIdPtr = pcmd.GetTexId();
                        uint texId = texIdPtr == IntPtr.Zero ? _fontTexture : (uint) texIdPtr.ToInt64();

                        Gl.GlActiveTexture(TextureUnit.Texture0);
                        Gl.GlBindTexture(TextureTarget.Texture2D, texId);

                        int x = (int) pcmd.ClipRect.X;
                        int y = (int) (ImGui.GetIo().DisplaySize.Y - pcmd.ClipRect.W);
                        int width = (int) (pcmd.ClipRect.Z - pcmd.ClipRect.X);
                        int height = (int) (pcmd.ClipRect.W - pcmd.ClipRect.Y);
                        Gl.GlScissor(x, y, width, height);

                        Gl.GlDrawElements(PrimitiveType.Triangles, (int) pcmd.ElemCount, DrawElementsType.UnsignedShort, new IntPtr(idxOffset * sizeof(ushort)));
                    }

                    idxOffset += pcmd.ElemCount;
                }
            }

            Gl.GlDisable(EnableCap.ScissorTest);
            Gl.GlEnable(EnableCap.DepthTest);
            Gl.GlDisable(EnableCap.Blend);
            Gl.GlBindVertexArray(0);
            Gl.GlUseProgram(0);
        }
    }
}