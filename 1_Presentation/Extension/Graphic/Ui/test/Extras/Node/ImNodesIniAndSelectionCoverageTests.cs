// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:ImNodesIniAndSelectionCoverageTests.cs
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
using System.Runtime.InteropServices;
using Alis.Extension.Graphic.Ui.Extras.Node;
using Alis.Extension.Graphic.Ui.Test.Attributes;
using Xunit;

namespace Alis.Extension.Graphic.Ui.Test.Extras.Node
{
    /// <summary>
    ///     Covers the empty-data INI parsing branches of <see cref="ImNodes" />.
    /// </summary>
    public class ImNodesIniAndSelectionCoverageTests
    {
        /// <summary>
        ///     The no load mode of the dyld dynamic loader.
        /// </summary>
        private const int RtlNoLoad = 0x10;

        /// <summary>
        ///     Returns the number of loaded dynamic images.
        /// </summary>
        [DllImport("libSystem.dylib", EntryPoint = "_dyld_image_count")]
        private static extern int DyldImageCount();

        /// <summary>
        ///     Returns the path of a loaded dynamic image.
        /// </summary>
        [DllImport("libSystem.dylib", EntryPoint = "_dyld_get_image_name")]
        private static extern IntPtr DyldGetImageName(int index);

        /// <summary>
        ///     Opens an already loaded dynamic library.
        /// </summary>
        [DllImport("libSystem.dylib", EntryPoint = "dlopen")]
        private static extern IntPtr DlOpen(string path, int mode);

        /// <summary>
        ///     Resolves an exported symbol address.
        /// </summary>
        [DllImport("libSystem.dylib", EntryPoint = "dlsym")]
        private static extern IntPtr Dlsym(IntPtr handle, string symbol);

        /// <summary>
        ///     Returns information about the loaded image that owns the address.
        /// </summary>
        [DllImport("libSystem.dylib", EntryPoint = "dladdr")]
        private static extern int DlAddr(IntPtr address, ref DlInfo info);

        /// <summary>
        ///     The image information returned by the dladdr call.
        /// </summary>
        [StructLayout(LayoutKind.Sequential)]
        private struct DlInfo
        {
            /// <summary>
            ///     The file name of the loaded image.
            /// </summary>
            public IntPtr FileName;

            /// <summary>
            ///     The base address of the loaded image.
            /// </summary>
            public IntPtr Base;

            /// <summary>
            ///     The nearest symbol name.
            /// </summary>
            public IntPtr SymbolName;

            /// <summary>
            ///     The nearest symbol address.
            /// </summary>
            public IntPtr SymbolAddress;
        }

        /// <summary>
        ///     Creates a native ImGui context bound as current.
        /// </summary>
        private static IntPtr CreateImGuiContext()
        {
            IntPtr context = ImGuiNative.igCreateContext(IntPtr.Zero);
            ImGuiNative.igSetCurrentContext(context);
            SyncContextSlots(context);
            return context;
        }

        /// <summary>
        ///     Synchronizes the ImGui context pointer of every loaded cimgui image.
        /// </summary>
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

        /// <summary>
        ///     Determines whether the address belongs to a loaded cimgui image.
        /// </summary>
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
        ///     Verifies loading empty current editor state text keeps the panning at the origin.
        /// </summary>
        [RequireImNodesSystemFact]
        public void LoadCurrentEditorStateFromIniString_WithEmptyData_KeepsPanningAtOrigin()
        {
            IntPtr imgui = CreateImGuiContext();
            try
            {
                ImNodes.CreateContext();
                ImNodes.LoadCurrentEditorStateFromIniString(string.Empty, 0);

                Assert.Equal(0f, ImNodes.EditorContextGetPanning().X);
                Assert.Equal(0f, ImNodes.EditorContextGetPanning().Y);
            }
            finally
            {
                ImNodes.DestroyContext();
                ImGuiNative.igDestroyContext(imgui);
            }
        }

        /// <summary>
        ///     Verifies loading empty editor state text for an editor context does not throw.
        /// </summary>
        [RequireImNodesSystemFact]
        public void LoadEditorStateFromIniString_WithEmptyData_DoesNotThrow()
        {
            ImNodesContext context = ImNodes.CreateContext();
            ImNodes.SetCurrentContext(context);
            ImNodesEditorContext editor = ImNodes.EditorContextCreate();

            Exception exception = Record.Exception(() => ImNodes.LoadEditorStateFromIniString(editor, string.Empty, 0));

            Assert.Null(exception);
        }
    }
}
