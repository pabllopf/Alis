using System;
using System.Runtime.InteropServices;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Ui.Extras.Node;
using Xunit;

namespace Alis.Extension.Graphic.Ui.Test.Extras.Node
{
    /// <summary>
    ///     Covers the remaining ImNodes wrappers and managed argument-conversion branches
    ///     that are not exercised by the existing editor-frame tests.
    /// </summary>
    public class ImNodesAdditionalManagedCoverageTests
    {
        private const int RtlNoLoad = 0x10;

        [DllImport("libSystem.dylib", EntryPoint = "_dyld_image_count")]
        private static extern int DyldImageCount();

        [DllImport("libSystem.dylib", EntryPoint = "_dyld_get_image_name")]
        private static extern IntPtr DyldGetImageName(int index);

        [DllImport("libSystem.dylib", EntryPoint = "dlopen")]
        private static extern IntPtr DlOpen(string path, int mode);

        [DllImport("libSystem.dylib", EntryPoint = "dlsym")]
        private static extern IntPtr Dlsym(IntPtr handle, string symbol);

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

        private static IntPtr CreateImGuiContext()
        {
            IntPtr ctx = ImGuiNative.igCreateContext(IntPtr.Zero);
            ImGuiNative.igSetCurrentContext(ctx);
            SyncContextSlots(ctx);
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

        private static bool IsNativeAvailable()
        {
            try
            {
                ImNodes.CreateContext();
                ImNodes.DestroyContext();
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        [Fact]
        public void LoadCurrentEditorStateFromIniFile_MissingFile_Executes()
        {
            if (!IsNativeAvailable())
            {
                Assert.ThrowsAny<Exception>(() => ImNodes.LoadCurrentEditorStateFromIniFile("/alis-nonexistent-directory/state.ini"));
                return;
            }

            IntPtr imgui = CreateImGuiContext();
            try
            {
                ImNodes.CreateContext();
                ImNodes.LoadCurrentEditorStateFromIniFile("/alis-nonexistent-directory/state.ini");
            }
            finally
            {
                ImNodes.DestroyContext();
                ImGuiNative.igDestroyContext(imgui);
            }
        }

        [Fact]
        public void SaveCurrentEditorStateToIniFile_MissingDirectory_Executes()
        {
            if (!IsNativeAvailable())
            {
                Assert.ThrowsAny<Exception>(() => ImNodes.SaveCurrentEditorStateToIniFile("/alis-nonexistent-directory/state.ini"));
                return;
            }

            IntPtr imgui = CreateImGuiContext();
            try
            {
                ImNodes.CreateContext();
                ImNodes.SaveCurrentEditorStateToIniFile("/alis-nonexistent-directory/state.ini");
            }
            finally
            {
                ImNodes.DestroyContext();
                ImGuiNative.igDestroyContext(imgui);
            }
        }

        [Fact]
        public void LoadCurrentEditorStateFromIniString_Executes()
        {
            if (!IsNativeAvailable())
            {
                Assert.ThrowsAny<Exception>(() => ImNodes.LoadCurrentEditorStateFromIniString("[Window] Pos=0,0", 18));
                return;
            }

            IntPtr imgui = CreateImGuiContext();
            try
            {
                ImNodes.CreateContext();
                ImNodes.LoadCurrentEditorStateFromIniString("[Window] Pos=0,0", 18);
            }
            finally
            {
                ImNodes.DestroyContext();
                ImGuiNative.igDestroyContext(imgui);
            }
        }

        [Fact]
        public void BranchingWrappers_CoverBothFlagValues()
        {
            if (!IsNativeAvailable())
            {
                int attributeId = 4;
                int linkId = 5;
                int nodeId = 6;
                Assert.ThrowsAny<Exception>(() => ImNodes.IsLinkDropped(ref attributeId, false));
                Assert.ThrowsAny<Exception>(() => ImNodes.IsLinkDropped(ref attributeId, true));
                Assert.ThrowsAny<Exception>(() => ImNodes.IsLinkDestroyed(ref linkId));
                Assert.ThrowsAny<Exception>(() => ImNodes.IsPinHovered(ref attributeId));
                Assert.ThrowsAny<Exception>(() => ImNodes.IsNodeHovered(ref nodeId));
                Assert.ThrowsAny<Exception>(() => ImNodes.SetNodeDraggable(nodeId, false));
                Assert.ThrowsAny<Exception>(() => ImNodes.SetNodeDraggable(nodeId, true));
                Assert.ThrowsAny<Exception>(() => ImNodes.PushStyleVar(ImNodesStyleVar.GridSpacing, 10.0f));
                Assert.ThrowsAny<Exception>(() => ImNodes.PopStyleVar());
                Assert.ThrowsAny<Exception>(() => ImNodes.PushStyleVar(ImNodesStyleVar.NodePadding, new Vector2F(2.0f, 3.0f)));
                Assert.ThrowsAny<Exception>(() => ImNodes.PopStyleVar(1));
                return;
            }

            IntPtr imgui = CreateImGuiContext();
            try
            {
                ImNodes.CreateContext();
                int attributeId = 4;
                int linkId = 5;
                int nodeId = 6;

                Assert.False(ImNodes.IsLinkDropped(ref attributeId, false));
                Assert.False(ImNodes.IsLinkDropped(ref attributeId, true));
                Assert.False(ImNodes.IsAnyAttributeActive(ref attributeId));
                Assert.False(ImNodes.IsLinkDestroyed(ref linkId));
                Assert.False(ImNodes.IsPinHovered(ref attributeId));
                Assert.False(ImNodes.IsNodeHovered(ref nodeId));
                ImNodes.SetNodeDraggable(nodeId, false);
                ImNodes.SetNodeDraggable(nodeId, true);
                ImNodes.PushStyleVar(ImNodesStyleVar.GridSpacing, 10.0f);
                ImNodes.PopStyleVar();
                ImNodes.PushStyleVar(ImNodesStyleVar.NodePadding, new Vector2F(2.0f, 3.0f));
                ImNodes.PopStyleVar(1);
            }
            finally
            {
                ImNodes.DestroyContext();
                ImGuiNative.igDestroyContext(imgui);
            }
        }
    }
}
