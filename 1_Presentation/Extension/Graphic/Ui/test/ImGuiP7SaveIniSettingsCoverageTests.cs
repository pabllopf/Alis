using System;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using Alis.Extension.Graphic.Ui.Test.Attributes;
using Xunit;

namespace Alis.Extension.Graphic.Ui.Test
{
    /// <summary>
    ///     Covers non-empty INI settings serialization in <see cref="ImGui.SaveIniSettingsToMemory" />.
    /// </summary>
    public class ImGuiP7SaveIniSettingsCoverageTests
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
            IntPtr context = ImGuiNative.igCreateContext(IntPtr.Zero);
            ImGuiNative.igSetCurrentContext(context);
            SynchronizeContextSlots(context);
            IntPtr io = ImGuiNative.igGetIO();
            Marshal.StructureToPtr(1280.0f, IntPtr.Add(io, 8), false);
            Marshal.StructureToPtr(720.0f, IntPtr.Add(io, 12), false);
            IntPtr fonts = Marshal.ReadIntPtr(io, 80);
            ImGuiNative.ImFontAtlas_GetTexDataAsRGBA32(fonts, out IntPtr _, out int _, out int _, out int _);
            return context;
        }

        private static void SynchronizeContextSlots(IntPtr context)
        {
            int count = DyldImageCount();
            for (int i = 0; i < count; i++)
            {
                string name = Marshal.PtrToStringAnsi(DyldGetImageName(i));
                if (name == null || !name.Contains("cimgui"))
                {
                    continue;
                }

                IntPtr handle = DlOpen(name, RtlNoLoad);
                if (handle == IntPtr.Zero)
                {
                    continue;
                }

                IntPtr slot = Dlsym(handle, "GImGui");
                if (slot == IntPtr.Zero)
                {
                    continue;
                }

                DlInfo info = default;
                if (DlAddr(slot, ref info) != 0 && info.FileName != IntPtr.Zero)
                {
                    Marshal.WriteIntPtr(slot, context);
                }
            }
        }

        /// <summary>
        ///     Verifies saving settings after a completed windowed frame returns non-empty data.
        /// </summary>
        [RequireCImguiSystemFact]
        public void SaveIniSettingsToMemory_AfterWindowedFrame_ReturnsNonEmptySettings()
        {
            IntPtr context = CreateFramedContext();
            try
            {
                ImGuiNative.igNewFrame();
                ImGui.Begin("ini-window");
                ImGui.End();
                ImGuiNative.igEndFrame();

                string settings = ImGui.SaveIniSettingsToMemory(out uint size);

                Assert.False(string.IsNullOrEmpty(settings));
                Assert.True(size > 0u);
            }
            finally
            {
                ImGuiNative.igDestroyContext(context);
            }
        }
    }
}
