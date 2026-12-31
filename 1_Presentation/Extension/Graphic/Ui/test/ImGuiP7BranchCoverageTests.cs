using System;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Ui.Test.Attributes;
using Xunit;

namespace Alis.Extension.Graphic.Ui.Test
{
    /// <summary>
    ///     Covers the PlotHistogram, PlotLines, Selectable, drag-drop and allocator wrapper
    ///     overloads of ImGuiP7 through the test-only native shim, and covers the false/true
    ///     boolean conversion branches against a framed real cimgui context.
    /// </summary>
    public class ImGuiP7BranchCoverageTests
    {
        private const int RtlNoLoad = 0x10;

        [ExcludeFromCodeCoverage]
        [DllImport("libSystem.dylib", EntryPoint = "_dyld_image_count")]
        private static extern int DyldImageCount();

        [ExcludeFromCodeCoverage]
        [DllImport("libSystem.dylib", EntryPoint = "_dyld_get_image_name")]
        private static extern IntPtr DyldGetImageName(int index);

        [ExcludeFromCodeCoverage]
        [DllImport("libSystem.dylib", EntryPoint = "dlopen")]
        private static extern IntPtr DlOpen(string path, int mode);

        [ExcludeFromCodeCoverage]
        [DllImport("libSystem.dylib", EntryPoint = "dlsym")]
        private static extern IntPtr Dlsym(IntPtr handle, string symbol);

        [ExcludeFromCodeCoverage]
        [DllImport("libSystem.dylib", EntryPoint = "dladdr")]
        private static extern int DlAddr(IntPtr address, ref DlInfo info);

        [ExcludeFromCodeCoverage]
        [DllImport("cimgui", EntryPoint = "alis_imgui_p7_shim_reset_counts", CallingConvention = CallingConvention.Cdecl)]
        private static extern void ResetShimCounts();

        [ExcludeFromCodeCoverage]
        [DllImport("cimgui", EntryPoint = "alis_imgui_p7_shim_get_count", CallingConvention = CallingConvention.Cdecl)]
        private static extern int GetShimCount(int which);

        [StructLayout(LayoutKind.Sequential)]
        private struct DlInfo
        {
            public IntPtr FileName;
            public IntPtr Base;
            public IntPtr SymbolName;
            public IntPtr SymbolAddress;
        }

        private static IntPtr CreateFramedContext()
        {
            IntPtr ctx = ImGuiNative.igCreateContext(IntPtr.Zero);
            ImGuiNative.igSetCurrentContext(ctx);
            SyncContextSlots(ctx);
            IntPtr ioPtr = ImGuiNative.igGetIO();
            Marshal.StructureToPtr(1280.0f, IntPtr.Add(ioPtr, 8), false);
            Marshal.StructureToPtr(720.0f, IntPtr.Add(ioPtr, 12), false);
            IntPtr fontsPtr = Marshal.ReadIntPtr(ioPtr, 80);
            ImGuiNative.ImFontAtlas_GetTexDataAsRGBA32(fontsPtr, out IntPtr _, out int _, out int _, out int _);
            return ctx;
        }

        private static void SyncContextSlots(IntPtr imgui)
        {
            int count = DyldImageCount();

            for (int i = 0; i < count; i++)
            {
                string name = Marshal.PtrToStringAnsi(DyldGetImageName(i));

                if (name != null && name.Contains("cimgui"))
                {
                    IntPtr handle = DlOpen(name, RtlNoLoad);

                    if (handle != IntPtr.Zero)
                    {
                        IntPtr slot = Dlsym(handle, "GImGui");

                        if (slot != IntPtr.Zero && IsLoadedCimgui(slot))
                        {
                            Marshal.WriteIntPtr(slot, imgui);
                        }
                    }
                }
            }
        }

        private static bool IsLoadedCimgui(IntPtr address)
        {
            DlInfo info = new DlInfo();

            if (DlAddr(address, ref info) == 0)
            {
                return false;
            }

            string fileName = Marshal.PtrToStringAnsi(info.FileName);
            return fileName != null && fileName.Contains("cimgui");
        }

        /// <summary>
        ///     Verifies every PlotHistogram, PlotLines, Selectable, SetDragDropPayload and
        ///     SetAllocatorFunctions overload delegates to the native entry point with the
        ///     expected call count.
        /// </summary>
        [Fact]
        public void PlotSelectableDragDropAllocator_AllOverloads_DelegateThroughShim()
        {
            using IDisposable shimScope = ImGuiTestNativeShim.RedirectToShim();
            if (shimScope == null)
            {
                return;
            }

            ResetShimCounts();
            float values = 0.5f;
            ImGui.PlotHistogram("p7-hist-1", ref values, 1);
            ImGui.PlotHistogram("p7-hist-2", ref values, 1, 0);
            ImGui.PlotHistogram("p7-hist-3", ref values, 1, 0, "overlay");
            ImGui.PlotHistogram("p7-hist-4", ref values, 1, 0, "overlay", 0.0f);
            ImGui.PlotHistogram("p7-hist-5", ref values, 1, 0, "overlay", 0.0f, 1.0f);
            ImGui.PlotHistogram("p7-hist-6", ref values, 1, 0, "overlay", 0.0f, 1.0f, new Vector2F(50, 50));
            ImGui.PlotHistogram("p7-hist-7", ref values, 1, 0, "overlay", 0.0f, 1.0f, new Vector2F(50, 50), sizeof(float));

            ImGui.PlotLines("p7-line-1", ref values, 1);
            ImGui.PlotLines("p7-line-2", ref values, 1, 0);
            ImGui.PlotLines("p7-line-3", ref values, 1, 0, "overlay");
            ImGui.PlotLines("p7-line-4", ref values, 1, 0, "overlay", 0.0f);
            ImGui.PlotLines("p7-line-5", ref values, 1, 0, "overlay", 0.0f, 1.0f);
            ImGui.PlotLines("p7-line-6", ref values, 1, 0, "overlay", 0.0f, 1.0f, new Vector2F(50, 50));
            ImGui.PlotLines("p7-line-7", ref values, 1, 0, "overlay", 0.0f, 1.0f, new Vector2F(50, 50), sizeof(float));

            bool selected = false;
            Assert.False(ImGui.Selectable("p7-selectable-ref-1", ref selected));
            Assert.False(ImGui.Selectable("p7-selectable-ref-2", ref selected, ImGuiSelectableFlags.None));
            Assert.False(ImGui.Selectable("p7-selectable-ref-3", ref selected, ImGuiSelectableFlags.None, new Vector2F(100, 20)));

            Assert.False(ImGui.SetDragDropPayload("p7-drag-1", IntPtr.Zero, 0));
            Assert.False(ImGui.SetDragDropPayload("p7-drag-2", IntPtr.Zero, 0, ImGuiCond.Always));
            ImGui.SetAllocatorFunctions(IntPtr.Zero, IntPtr.Zero);
            ImGui.SetAllocatorFunctions(IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);

            Assert.Equal(7, GetShimCount(0));
            Assert.Equal(7, GetShimCount(1));
            Assert.Equal(3, GetShimCount(2));
            Assert.Equal(2, GetShimCount(3));
            Assert.Equal(2, GetShimCount(4));
        }

        /// <summary>
        ///     Verifies the boolean conversion ternary wrappers execute their opposite branches
        ///     against a live cimgui context and frame.
        /// </summary>
        [RequireCImguiSystemFact]
        public void BooleanConversionBranches_WithOppositeValues_ExecuteInsideWindow()
        {
            IntPtr ctx = CreateFramedContext();
            try
            {
                ImGui.NewFrame();
                ImGui.SetNextWindowCollapsed(true);
                ImGui.SetNextWindowCollapsed(true, ImGuiCond.Always);
                ImGui.SetNextFrameWantCaptureKeyboard(false);
                ImGui.SetNextFrameWantCaptureMouse(false);
                ImGui.SetNextItemOpen(false);
                ImGui.SetNextItemOpen(false, ImGuiCond.Always);
                ImGui.Begin("p7-opposite-bool-window");
                ImGui.PushAllowKeyboardFocus(false);
                ImGui.PopAllowKeyboardFocus();
                ImGui.PushButtonRepeat(false);
                ImGui.PopButtonRepeat();
                ImGui.PushClipRect(new Vector2F(0, 0), new Vector2F(100, 100), false);
                ImGui.PopClipRect();
                ImGui.SetWindowCollapsed(true);
                ImGui.SetWindowCollapsed(true, ImGuiCond.Always);
                ImGui.End();
                ImGui.EndFrame();
            }
            finally
            {
                ImGuiNative.igDestroyContext(ctx);
            }
        }
    }
}
