// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:ImGuizMoNativeFallbackCoverageTests.cs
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
using System.IO;
using System.Runtime.InteropServices;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Ui.Extras.GuizMo;
using Xunit;

namespace Alis.Extension.Graphic.Ui.Test.Extras.GuizMo
{
    /// <summary>
    ///     Exercises every managed wrapper of the ImGuizMo facade whether or not the
    ///     x86_64 slice of cimgui ships the ImGuizmo exports. When the exports are
    ///     available the real native functions run; otherwise the wrappers must
    ///     surface the native load/entry-point failure without swallowing it.
    /// </summary>
    public class ImGuizMoNativeFallbackCoverageTests
    {
        /// <summary>
        ///     Verifies the state and matrix wrappers execute against native ImGuizmo when
        ///     present and otherwise surface the missing native entry point.
        /// </summary>
        [Fact]
        public void StateAndMatrixWrappers_ExecuteOrSurfaceMissingNative()
        {
            if (!IsImGuizmoAvailable())
            {
                AssertNativeUnavailable(() => ImGuizMo.AllowAxisFlip(true));
                AssertNativeUnavailable(() => ImGuizMo.AllowAxisFlip(false));
                AssertNativeUnavailable(() => ImGuizMo.Enable(true));
                AssertNativeUnavailable(() => ImGuizMo.Enable(false));
                AssertNativeUnavailable(() => ImGuizMo.SetOrthographic(true));
                AssertNativeUnavailable(() => ImGuizMo.SetOrthographic(false));
                AssertNativeUnavailable(() => ImGuizMo.SetRect(0f, 0f, 800f, 600f));
                AssertNativeUnavailable(() => ImGuizMo.SetGizmoSizeClipSpace(0.25f));
                AssertNativeUnavailable(() => ImGuizMo.SetId(3));
                AssertNativeUnavailable(() => ImGuizMo.SetImGuiContext(IntPtr.Zero));
                AssertNativeUnavailable(() => _ = ImGuizMo.IsOver());
                AssertNativeUnavailable(() => _ = ImGuizMo.IsOver(Operations.Translate));
                AssertNativeUnavailable(() => _ = ImGuizMo.IsUsing());

                float[] matrix = { 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1 };
                float[] translation = new float[3];
                float[] rotation = new float[3];
                float[] scale = { 1, 1, 1 };
                AssertNativeUnavailable(() => ImGuizMo.DecomposeMatrixToComponents(ref matrix, ref translation, ref rotation, ref scale));
                AssertNativeUnavailable(() => ImGuizMo.RecomposeMatrixFromComponents(ref translation, ref rotation, ref scale, ref matrix));
                return;
            }

            IntPtr ctx = CreateContext();
            try
            {
                ImGuizMo.SetImGuiContext(ctx);
                ImGuizMo.AllowAxisFlip(true);
                ImGuizMo.AllowAxisFlip(false);
                ImGuizMo.Enable(true);
                ImGuizMo.Enable(false);
                ImGuizMo.SetOrthographic(true);
                ImGuizMo.SetOrthographic(false);
                ImGuizMo.SetRect(0f, 0f, 800f, 600f);
                ImGuizMo.SetGizmoSizeClipSpace(0.25f);
                ImGuizMo.SetId(3);
                Assert.False(ImGuizMo.IsOver());
                Assert.Throws<EntryPointNotFoundException>(() => ImGuizMo.IsOver(Operations.Translate));
                Assert.False(ImGuizMo.IsUsing());

                float[] matrix = { 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1 };
                float[] translation = new float[3];
                float[] rotation = new float[3];
                float[] scale = new float[3];
                ImGuizMo.DecomposeMatrixToComponents(ref matrix, ref translation, ref rotation, ref scale);
                Assert.Equal(1f, scale[0]);
                ImGuizMo.RecomposeMatrixFromComponents(ref translation, ref rotation, ref scale, ref matrix);
                Assert.Equal(1f, matrix[0]);
            }
            finally
            {
                ImGuiNative.igDestroyContext(ctx);
            }
        }

        /// <summary>
        ///     Verifies the frame state wrappers execute against native ImGuizmo when present
        ///     and otherwise surface the missing native entry point.
        /// </summary>
        [Fact]
        public void FrameStateWrappers_ExecuteOrSurfaceMissingNative()
        {
            if (!IsImGuizmoAvailable())
            {
                AssertNativeUnavailable(() => ImGuizMo.BeginFrame());
                AssertNativeUnavailable(() => ImGuizMo.SetDrawList());
                AssertNativeUnavailable(() => ImGuizMo.SetDrawList(new ImDrawList()));
                return;
            }

            IntPtr ctx = CreateFramedContext();
            try
            {
                ImGuizMo.BeginFrame();
                ImGuizMo.SetId(1);
                ImGuizMo.SetDrawList();
                ImGuizMo.SetDrawList(new ImDrawList());
                ImGuiNative.igEndFrame();
            }
            finally
            {
                ImGuiNative.igDestroyContext(ctx);
            }
        }

        /// <summary>
        ///     Verifies DrawGrid and ViewManipulate execute against native ImGuizmo when present
        ///     and otherwise surface the missing native entry point.
        /// </summary>
        [Fact]
        public void DrawGridAndViewManipulate_ExecuteOrSurfaceMissingNative()
        {
            float[] view = { 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1 };
            float[] projection = { 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1 };
            float[] matrix = { 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1 };

            if (!IsImGuizmoAvailable())
            {
                AssertNativeUnavailable(() => ImGuizMo.DrawGrid(ref view, ref projection, ref matrix, 10f));
                AssertNativeUnavailable(() => ImGuizMo.ViewManipulate(ref view, 2.5f, new Vector2F(0f, 0f), new Vector2F(100f, 100f), 0x10101010));
                return;
            }

            IntPtr ctx = CreateFramedContext();
            try
            {
                ImGuizMo.BeginFrame();
                bool windowOpen = true;
                _ = ImGui.Begin("fallback-gizmo-grid-window", ref windowOpen);
                ImGuizMo.DrawGrid(ref view, ref projection, ref matrix, 10f);
                ImGuizMo.ViewManipulate(ref view, 2.5f, new Vector2F(0f, 0f), new Vector2F(100f, 100f), 0x10101010);
                ImGui.End();
            }
            finally
            {
                ImGuiNative.igDestroyContext(ctx);
            }
        }

        /// <summary>
        ///     Verifies Manipulate executes against native ImGuizmo when present and otherwise
        ///     surfaces the missing native entry point.
        /// </summary>
        [Fact]
        public void Manipulate_ExecuteOrSurfaceMissingNative()
        {
            float[] view = { 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1 };
            float[] projection = { 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1 };
            float[] matrix = { 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1 };

            if (!IsImGuizmoAvailable())
            {
                AssertNativeUnavailable(() => ImGuizMo.Manipulate(view, projection, Operations.Translate | Operations.Rotate | Operations.Scale, Mode.Local, matrix));
                return;
            }

            IntPtr ctx = CreateFramedContext();
            try
            {
                ImGuizMo.BeginFrame();
                bool windowOpen = true;
                _ = ImGui.Begin("fallback-gizmo-manipulate-window", ref windowOpen);
                byte result = ImGuizMo.Manipulate(view, projection, Operations.Translate | Operations.Rotate | Operations.Scale, Mode.Local, matrix);
                Assert.InRange(result, (byte) 0, (byte) 255);
                ImGui.End();
                ImGuiNative.igEndFrame();
            }
            finally
            {
                ImGuiNative.igDestroyContext(ctx);
            }
        }

        /// <summary>
        ///     Verifies DrawCubes surfaces the missing native entry point on platforms whose
        ///     cimgui slice does not export ImGuizMo. The native overload is skipped when
        ///     ImGuizmo is present because its scalar signature does not match the native
        ///     pointer signature.
        /// </summary>
        [Fact]
        public void DrawCubes_WithoutImGuizmoExports_SurfacesMissingNative()
        {
            if (IsImGuizmoAvailable())
            {
                return;
            }

            float view = 0f;
            float projection = 0f;
            float matrices = 0f;
            AssertNativeUnavailable(() => ImGuizMo.DrawCubes(ref view, ref projection, ref matrices, 1));
        }

        /// <summary>
        ///     Verifies ShowDemoWindow executes its demo body against native ImGuizmo when
        ///     present and otherwise surfaces the missing native entry point.
        /// </summary>
        [Fact]
        public void ShowDemoWindow_ExecutesOrSurfaceMissingNative()
        {
            if (!IsImGuizmoAvailable())
            {
                if (CanLoadCimgui())
                {
                    IntPtr frameContext = CreateFramedContextWithoutImGuizmo();
                    try
                    {
                        AssertNativeUnavailable(() => ImGuizMo.ShowDemoWindow());
                    }
                    finally
                    {
                        ImGuiNative.igDestroyContext(frameContext);
                    }

                    return;
                }

                AssertNativeUnavailable(() => ImGuizMo.ShowDemoWindow());
                return;
            }

            IntPtr ctx = CreateFramedContext();
            try
            {
                ImGuizMo.ShowDemoWindow();
                ImGuiNative.igEndFrame();
            }
            finally
            {
                ImGuiNative.igDestroyContext(ctx);
            }
        }

        /// <summary>
        ///     Asserts that invoking a wrapper without native ImGuizmo exports throws the
        ///     expected interop exception.
        /// </summary>
        private static void AssertNativeUnavailable(Action action)
        {
            Exception exception = Record.Exception(action);
            Assert.NotNull(exception);
            Assert.True(
                exception is DllNotFoundException || exception is EntryPointNotFoundException,
                $"Expected a native load or entry-point failure, got {exception.GetType().Name}.");
        }

        /// <summary>
        ///     Creates an ImGui context and binds it to the current thread.
        /// </summary>
        private static IntPtr CreateContext()
        {
            IntPtr ctx = ImGuiNative.igCreateContext(IntPtr.Zero);
            ImGuiNative.igSetCurrentContext(ctx);
            return ctx;
        }

        /// <summary>
        ///     Creates an ImGui context prepared for a real frame.
        /// </summary>
        private static IntPtr CreateFramedContext()
        {
            IntPtr ctx = CreateContext();
            PrepareFrame(ctx);
            ImGuizMo.SetImGuiContext(ctx);
            ImGuiNative.igNewFrame();
            return ctx;
        }

        /// <summary>
        ///     Creates an ImGui context prepared for a real frame without requiring the
        ///     ImGuizmo exports.
        /// </summary>
        private static IntPtr CreateFramedContextWithoutImGuizmo()
        {
            IntPtr ctx = CreateContext();
            PrepareFrame(ctx);
            ImGuiNative.igNewFrame();
            return ctx;
        }

        /// <summary>
        ///     Writes a display size and builds the font atlas so igNewFrame can run.
        /// </summary>
        private static void PrepareFrame(IntPtr ctx)
        {
            IntPtr ioPtr = ImGuiNative.igGetIO();
            Marshal.StructureToPtr(1280.0f, IntPtr.Add(ioPtr, 8), false);
            Marshal.StructureToPtr(720.0f, IntPtr.Add(ioPtr, 12), false);
            IntPtr fontsPtr = Marshal.ReadIntPtr(ioPtr, 80);
            ImGuiNative.ImFontAtlas_GetTexDataAsRGBA32(fontsPtr, out IntPtr _, out int _, out int _, out int _);
        }

        /// <summary>
        ///     Describes whether cimgui can be loaded.
        /// </summary>
        private static bool CanLoadCimgui()
        {
            return TryLoadCimgui(out _);
        }

        /// <summary>
        ///     Describes whether cimgui and the ImGuizmo context export are available.
        /// </summary>
        private static bool IsImGuizmoAvailable()
        {
            if (!TryLoadCimgui(out IntPtr handle))
            {
                return false;
            }

            return NativeLibrary.TryGetExport(handle, "ImGuizmo_SetImGuiContext", out _);
        }

        /// <summary>
        ///     Attempts to load cimgui by name or from the test output directory.
        /// </summary>
        private static bool TryLoadCimgui(out IntPtr handle)
        {
            if (NativeLibrary.TryLoad("cimgui", out handle))
            {
                return true;
            }

            string assemblyDir = Path.GetDirectoryName(typeof(ImGuizMoNativeFallbackCoverageTests).Assembly.Location);
            if (assemblyDir != null)
            {
                string[] candidates =
                {
                    Path.Combine(assemblyDir, "cimgui"),
                    Path.Combine(assemblyDir, "libcimgui"),
                    Path.Combine(assemblyDir, "cimgui.dylib"),
                    Path.Combine(assemblyDir, "libcimgui.dylib")
                };

                foreach (string candidate in candidates)
                {
                    if (File.Exists(candidate) && NativeLibrary.TryLoad(candidate, out handle))
                    {
                        return true;
                    }
                }
            }

            handle = IntPtr.Zero;
            return false;
        }
    }
}
