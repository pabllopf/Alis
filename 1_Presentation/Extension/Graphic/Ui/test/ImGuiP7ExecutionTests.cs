// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:ImGuiP7ExecutionTests.cs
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
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using System.Text;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Ui.Test.Attributes;
using Xunit;

namespace Alis.Extension.Graphic.Ui.Test
{
    /// <summary>
    ///     Executes the native-backed wrappers of the ImGuiP7 partial class against the real
    ///     cimgui library. Each test owns a fresh context destroyed in finally, and every
    ///     window-scoped call is wrapped in a real NewFrame/Begin/End/EndFrame cycle.
    /// </summary>
    public class ImGuiP7ExecutionTests
    {
        /// <summary>
        ///     The no load mode of the dyld dynamic loader
        /// </summary>
        private const int RtlNoLoad = 0x10;

        /// <summary>
        ///     The dyld image count
        /// </summary>
        /// <returns>The int</returns>
        [ExcludeFromCodeCoverage]
        [DllImport("libSystem.dylib", EntryPoint = "_dyld_image_count")]
        private static extern int DyldImageCount();

        /// <summary>
        ///     The dyld get image name
        /// </summary>
        /// <param name="index">The index</param>
        /// <returns>The int ptr</returns>
        [ExcludeFromCodeCoverage]
        [DllImport("libSystem.dylib", EntryPoint = "_dyld_get_image_name")]
        private static extern IntPtr DyldGetImageName(int index);

        /// <summary>
        ///     Opens an already loaded dynamic library
        /// </summary>
        /// <param name="path">The image path</param>
        /// <param name="mode">The open mode</param>
        /// <returns>The library handle</returns>
        [ExcludeFromCodeCoverage]
        [DllImport("libSystem.dylib", EntryPoint = "dlopen")]
        private static extern IntPtr DlOpen(string path, int mode);

        /// <summary>
        ///     Resolves the address of an exported symbol inside a loaded library
        /// </summary>
        /// <param name="handle">The library handle</param>
        /// <param name="symbol">The symbol name</param>
        /// <returns>The symbol address</returns>
        [ExcludeFromCodeCoverage]
        [DllImport("libSystem.dylib", EntryPoint = "dlsym")]
        private static extern IntPtr Dlsym(IntPtr handle, string symbol);

        /// <summary>
        ///     Returns information about the loaded image that owns the given address
        /// </summary>
        /// <param name="address">The address to resolve</param>
        /// <param name="info">The image information</param>
        /// <returns>The result</returns>
        [ExcludeFromCodeCoverage]
        [DllImport("libSystem.dylib", EntryPoint = "dladdr")]
        private static extern int DlAddr(IntPtr address, ref DlInfo info);

        /// <summary>
        ///     The image information returned by the dladdr call
        /// </summary>
        [StructLayout(LayoutKind.Sequential)]
        private struct DlInfo
        {
            /// <summary>
            ///     The file name of the loaded image
            /// </summary>
            public IntPtr FileName;

            /// <summary>
            ///     The base address of the loaded image
            /// </summary>
            public IntPtr Base;

            /// <summary>
            ///     The name of the nearest symbol
            /// </summary>
            public IntPtr SymbolName;

            /// <summary>
            ///     The address of the nearest symbol
            /// </summary>
            public IntPtr SymbolAddress;
        }

        /// <summary>
        ///     Begins a legacy column group so that the column setters execute against a live
        ///     column layout instead of aborting on the native IM_ASSERT.
        /// </summary>
        /// <param name="strId">The str id</param>
        /// <param name="count">The count</param>
        /// <param name="flags">The flags</param>
        [ExcludeFromCodeCoverage]
        [DllImport("cimgui", CallingConvention = CallingConvention.Cdecl, EntryPoint = "igBeginColumns")]
        private static extern void BeginColumnsNative(byte[] strId, int count, int flags);

        /// <summary>
        ///     Ends a legacy column group.
        /// </summary>
        [ExcludeFromCodeCoverage]
        [DllImport("cimgui", CallingConvention = CallingConvention.Cdecl, EntryPoint = "igEndColumns")]
        private static extern void EndColumnsNative();

        /// <summary>
        ///     Creates a raw ImGui context and binds it as the current context.
        /// </summary>
        /// <returns>The created context pointer</returns>
        private static IntPtr CreateContext()
        {
            IntPtr ctx = ImGuiNative.igCreateContext(IntPtr.Zero);
            ImGuiNative.igSetCurrentContext(ctx);
            return ctx;
        }

        /// <summary>
        ///     Creates an ImGui context ready for a real frame: the native context slot of every
        ///     loaded cimgui image is synchronized, a display size is written into the io struct
        ///     and the font atlas is built so that igNewFrame can run without aborting.
        /// </summary>
        /// <returns>The created context pointer</returns>
        private static IntPtr CreateFramedContext()
        {
            IntPtr ctx = CreateContext();
            SyncContextSlots(ctx);
            IntPtr ioPtr = ImGuiNative.igGetIO();
            Marshal.StructureToPtr(1280.0f, IntPtr.Add(ioPtr, 8), false);
            Marshal.StructureToPtr(720.0f, IntPtr.Add(ioPtr, 12), false);
            IntPtr fontsPtr = Marshal.ReadIntPtr(ioPtr, 80);
            ImGuiNative.ImFontAtlas_GetTexDataAsRGBA32(fontsPtr, out IntPtr _, out int _, out int _, out int _);
            return ctx;
        }

        /// <summary>
        ///     Synchronizes the ImGui context pointer of every loaded cimgui image so that a frame
        ///     started through one image copy is visible to all the other copies. The GImGui slot is
        ///     resolved through the exported symbol of each image instead of a hardcoded offset, which
        ///     varies between the x64 and arm64 slices of the native library. The handle opened with
        ///     RtlNoLoad is never closed because dlclose can unload the image, and the resolved address
        ///     is verified with dladdr before the write so a stale slot can never fault the test host.
        /// </summary>
        /// <param name="imgui">The imgui context</param>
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
        ///     Verifies that the given address belongs to a currently loaded cimgui image, so that a stale
        ///     symbol address can never trigger an access violation while synchronizing the context slot.
        /// </summary>
        /// <param name="address">The resolved symbol address</param>
        /// <returns>The bool</returns>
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
        ///     Verifies the PushStyleColor, PushStyleVar and PushTextWrapPos wrappers paired with
        ///     their Pop counterparts execute inside a framed window.
        /// </summary>
        [RequireCImguiSystemFact]
        public void PushAndPopStyle_ExecuteInsideWindow()
        {
            IntPtr ctx = CreateFramedContext();
            try
            {
                ImGui.NewFrame();
                ImGui.Begin("p7-style-window");
                ImGui.PushStyleColor(ImGuiCol.Text, 0xFF112233u);
                ImGui.PopStyleColor();
                ImGui.PushStyleColor(ImGuiCol.Text, new Vector4F(1, 0, 0, 1));
                ImGui.PushStyleColor(ImGuiCol.TextDisabled, new Vector4F(0, 1, 0, 1));
                ImGui.PopStyleColor(2);
                ImGui.PushStyleVar(ImGuiStyleVar.Alpha, 0.5f);
                ImGui.PopStyleVar();
                ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2F(8, 8));
                ImGui.PushStyleVar(ImGuiStyleVar.WindowRounding, 4.0f);
                ImGui.PopStyleVar(2);
                ImGui.PushTextWrapPos();
                ImGui.PopTextWrapPos();
                ImGui.PushTextWrapPos(100.0f);
                ImGui.PopTextWrapPos();
                ImGui.End();
                ImGui.EndFrame();
            }
            finally
            {
                ImGuiNative.igDestroyContext(ctx);
            }
        }

        /// <summary>
        ///     Verifies the PushItemWidth, PushAllowKeyboardFocus, PushButtonRepeat, PushClipRect
        ///     and the three PushId overloads paired with their Pop counterparts execute inside a
        ///     framed window.
        /// </summary>
        [RequireCImguiSystemFact]
        public void PushAndPopItemState_ExecuteInsideWindow()
        {
            IntPtr ctx = CreateFramedContext();
            try
            {
                ImGui.NewFrame();
                ImGui.Begin("p7-item-window");
                ImGui.PushItemWidth(150.0f);
                ImGui.PopItemWidth();
                ImGui.PushAllowKeyboardFocus(true);
                ImGui.PopAllowKeyboardFocus();
                ImGui.PushButtonRepeat(true);
                ImGui.PopButtonRepeat();
                ImGui.PushClipRect(new Vector2F(0, 0), new Vector2F(200, 200), true);
                ImGui.PopClipRect();
                ImGui.PushId("p7-string-id");
                ImGui.PopId();
                ImGui.PushId(new IntPtr(0x1234));
                ImGui.PopId();
                ImGui.PushId(42);
                ImGui.PopId();
                ImGui.End();
                ImGui.EndFrame();
            }
            finally
            {
                ImGuiNative.igDestroyContext(ctx);
            }
        }

        /// <summary>
        ///     Verifies PushFont executes with the font resolved from the live context and pairs
        ///     with PopFont inside a framed window.
        /// </summary>
        [RequireCImguiSystemFact]
        public void PushFont_And_PopFont_ExecuteInsideWindow()
        {
            IntPtr ctx = CreateFramedContext();
            try
            {
                ImGui.NewFrame();
                ImGui.Begin("p7-font-window");
                ImFontPtr font = ImGui.GetFont();
                ImGui.PushFont(font);
                ImGui.PopFont();
                ImGui.End();
                ImGui.EndFrame();
            }
            finally
            {
                ImGuiNative.igDestroyContext(ctx);
            }
        }

        /// <summary>
        ///     Verifies every SetNextWindow* wrapper executes before a window begins, followed by a
        ///     real Begin/End/EndFrame cycle that consumes the stacked next-window data.
        /// </summary>
        [RequireCImguiSystemFact]
        public void SetNextWindowState_BeforeBegin_Execute()
        {
            IntPtr ctx = CreateFramedContext();
            try
            {
                ImGui.NewFrame();
                ImGui.SetNextFrameWantCaptureKeyboard(true);
                ImGui.SetNextFrameWantCaptureMouse(true);
                ImGui.SetNextWindowPos(new Vector2F(10, 10));
                ImGui.SetNextWindowPos(new Vector2F(10, 10), ImGuiCond.Always);
                ImGui.SetNextWindowPos(new Vector2F(10, 10), ImGuiCond.Always, new Vector2F(0.5f, 0.5f));
                ImGui.SetNextWindowSize(new Vector2F(300, 200));
                ImGui.SetNextWindowSize(new Vector2F(300, 200), ImGuiCond.Always);
                ImGui.SetNextWindowContentSize(new Vector2F(200, 100));
                ImGui.SetNextWindowCollapsed(false);
                ImGui.SetNextWindowCollapsed(false, ImGuiCond.Always);
                ImGui.SetNextWindowFocus();
                ImGui.SetNextWindowBgAlpha(0.5f);
                ImGui.SetNextWindowDockId(0u);
                ImGui.SetNextWindowDockId(0u, ImGuiCond.Always);
                ImGui.SetNextWindowSizeConstraints(new Vector2F(100, 50), new Vector2F(400, 300));
                ImGui.SetNextWindowSizeConstraints(new Vector2F(100, 50), new Vector2F(400, 300), null);
                ImGui.SetNextWindowSizeConstraints(new Vector2F(100, 50), new Vector2F(400, 300), null, IntPtr.Zero);
                ImGui.SetNextWindowScroll(new Vector2F(0, 0));
                ImGui.SetNextWindowClass(new ImGuiWindowClass());
                ImGui.SetNextWindowViewport(0u);
                ImGui.Begin("p7-setnext-window");
                ImGui.End();
                ImGui.EndFrame();
            }
            finally
            {
                ImGuiNative.igDestroyContext(ctx);
            }
        }

        /// <summary>
        ///     Verifies every item wrapper of the partial executes inside a framed window: SameLine,
        ///     NewLine, Separator, Selectable, ProgressBar, RadioButton, MenuItem and the SetItem,
        ///     SetCursor, SetScroll and SetTooltip family.
        /// </summary>
        [RequireCImguiSystemFact]
        public void Items_ExecuteInsideWindow()
        {
            IntPtr ctx = CreateFramedContext();
            try
            {
                ImGui.NewFrame();
                ImGui.Begin("p7-items-window");
                ImGui.SameLine();
                ImGui.SameLine(10.0f);
                ImGui.SameLine(10.0f, 2.0f);
                ImGui.NewLine();
                ImGui.Separator();
                _ = ImGui.Selectable("p7-selectable-1");
                _ = ImGui.Selectable("p7-selectable-2", true);
                _ = ImGui.Selectable("p7-selectable-3", true, ImGuiSelectableFlags.None);
                _ = ImGui.Selectable("p7-selectable-4", true, ImGuiSelectableFlags.None, new Vector2F(100, 20));
                ImGui.ProgressBar(0.5f);
                ImGui.ProgressBar(0.5f, new Vector2F(100, 10));
                ImGui.ProgressBar(0.5f, new Vector2F(100, 10), "p7-overlay");
                _ = ImGui.RadioButton("p7-radio-1", true);
                int radioValue = 0;
                _ = ImGui.RadioButton("p7-radio-2", ref radioValue, 1);
                bool menuSelected = false;
                _ = ImGui.MenuItem("p7-menu-item", "Ctrl+S", ref menuSelected, true);
                ImGui.SetTooltip("p7-tooltip");
                ImGui.SetTabItemClosed("p7-tab");
                ImGui.SetItemAllowOverlap();
                ImGui.SetItemDefaultFocus();
                ImGui.SetKeyboardFocusHere();
                ImGui.SetKeyboardFocusHere(-1);
                ImGui.SetNextItemOpen(true);
                ImGui.SetNextItemOpen(true, ImGuiCond.Always);
                ImGui.SetNextItemWidth(120.0f);
                ImGui.SetCursorPos(new Vector2F(5, 5));
                ImGui.SetCursorPosX(5.0f);
                ImGui.SetCursorPosY(5.0f);
                ImGui.SetCursorScreenPos(new Vector2F(5, 5));
                ImGui.SetClipboardText("p7-clipboard");
                ImGui.SetScrollX(0.0f);
                ImGui.SetScrollY(0.0f);
                ImGui.SetScrollFromPosX(0.0f);
                ImGui.SetScrollFromPosX(0.0f, 0.5f);
                ImGui.SetScrollFromPosY(0.0f);
                ImGui.SetScrollFromPosY(0.0f, 0.5f);
                ImGui.SetScrollHereX();
                ImGui.SetScrollHereX(0.5f);
                ImGui.SetScrollHereY();
                ImGui.SetScrollHereY(0.5f);
                ImGui.End();
                ImGui.EndFrame();
            }
            finally
            {
                ImGuiNative.igDestroyContext(ctx);
            }
        }

        /// <summary>
        ///     Verifies every SetWindow* wrapper executes against the active window inside a framed
        ///     window, including the named overloads that resolve the window by name.
        /// </summary>
        [RequireCImguiSystemFact]
        public void WindowSetters_ExecuteInsideWindow()
        {
            IntPtr ctx = CreateFramedContext();
            try
            {
                ImGui.NewFrame();
                ImGui.Begin("p7-setter-window");
                ImGui.SetWindowPos(new Vector2F(10, 10));
                ImGui.SetWindowPos(new Vector2F(10, 10), ImGuiCond.Always);
                ImGui.SetWindowPos("p7-setter-window", new Vector2F(10, 10));
                ImGui.SetWindowPos("p7-setter-window", new Vector2F(10, 10), ImGuiCond.Always);
                ImGui.SetWindowSize(new Vector2F(300, 200));
                ImGui.SetWindowSize(new Vector2F(300, 200), ImGuiCond.Always);
                ImGui.SetWindowSize("p7-setter-window", new Vector2F(300, 200));
                ImGui.SetWindowSize("p7-setter-window", new Vector2F(300, 200), ImGuiCond.Always);
                ImGui.SetWindowCollapsed(false);
                ImGui.SetWindowCollapsed(false, ImGuiCond.Always);
                ImGui.SetWindowCollapsed("p7-setter-window", false);
                ImGui.SetWindowCollapsed("p7-setter-window", false, ImGuiCond.Always);
                ImGui.SetWindowFocus();
                ImGui.SetWindowFocus("p7-setter-window");
                ImGui.SetWindowFontScale(1.0f);
                ImGui.End();
                ImGui.EndFrame();
            }
            finally
            {
                ImGuiNative.igDestroyContext(ctx);
            }
        }

        /// <summary>
        ///     Verifies every OpenPopup and OpenPopupOnItemClick overload executes inside a framed
        ///     window, together with NextColumn.
        /// </summary>
        [RequireCImguiSystemFact]
        public void OpenPopup_And_OpenPopupOnItemClick_ExecuteInsideWindow()
        {
            IntPtr ctx = CreateFramedContext();
            try
            {
                ImGui.NewFrame();
                ImGui.Begin("p7-popup-window");
                ImGui.OpenPopup("p7-popup");
                ImGui.OpenPopup("p7-popup", ImGuiPopupFlags.MouseButtonRight);
                ImGui.OpenPopup(0x12345678u);
                ImGui.OpenPopup(0x12345678u, ImGuiPopupFlags.MouseButtonRight);
                ImGui.OpenPopupOnItemClick();
                ImGui.OpenPopupOnItemClick("p7-item");
                ImGui.OpenPopupOnItemClick("p7-item", ImGuiPopupFlags.MouseButtonRight);
                ImGui.NextColumn();
                ImGui.End();
                ImGui.EndFrame();
            }
            finally
            {
                ImGuiNative.igDestroyContext(ctx);
            }
        }

        /// <summary>
        ///     Verifies SetColumnOffset, SetColumnWidth and NextColumn execute inside a real legacy
        ///     column group opened with the native igBeginColumns entry point.
        /// </summary>
        [RequireCImguiSystemFact]
        public void Columns_ExecuteInsideWindow()
        {
            IntPtr ctx = CreateFramedContext();
            try
            {
                ImGui.NewFrame();
                ImGui.Begin("p7-columns-window");
                BeginColumnsNative(Encoding.UTF8.GetBytes("p7-columns"), 2, 0);
                ImGui.SetColumnOffset(0, 10.0f);
                ImGui.SetColumnWidth(0, 50.0f);
                ImGui.NextColumn();
                EndColumnsNative();
                ImGui.End();
                ImGui.EndFrame();
            }
            finally
            {
                ImGuiNative.igDestroyContext(ctx);
            }
        }

        /// <summary>
        ///     Verifies Render, every RenderPlatformWindowsDefault overload, ResetMouseDragDelta,
        ///     SetMouseCursor, SetColorEditOptions and the ini helpers execute against a framed
        ///     context. The memory helpers throw MarshalDirectiveException because the native
        ///     const char return value cannot be marshalled to a byte array.
        /// </summary>
        [RequireCImguiSystemFact]
        public void Render_And_Misc_Execute()
        {
            IntPtr ctx = CreateFramedContext();
            try
            {
                ImGui.NewFrame();
                ImGui.Begin("p7-render-window");
                ImGui.End();
                ImGui.Render();
                ImGui.RenderPlatformWindowsDefault();
                ImGui.RenderPlatformWindowsDefault(IntPtr.Zero);
                ImGui.RenderPlatformWindowsDefault(IntPtr.Zero, IntPtr.Zero);
                ImGui.ResetMouseDragDelta();
                ImGui.ResetMouseDragDelta(ImGuiMouseButton.Left);
                ImGui.SetMouseCursor(ImGuiMouseCursor.Arrow);
                ImGui.SetColorEditOptions((ImGuiColorEditFlags) 0);
                ImGui.SaveIniSettingsToDisk("p7.ini");
                Assert.NotNull(ImGui.SaveIniSettingsToMemory());
                Assert.NotNull(ImGui.SaveIniSettingsToMemory(out _));
                ImGui.EndFrame();
            }
            finally
            {
                ImGuiNative.igDestroyContext(ctx);
            }
        }

        /// <summary>
        ///     Verifies the private UTF-8 pointer helper returns an empty string when the framework
        ///     decoder returns null for a null pointer.
        /// </summary>
        [Fact]
        public void PtrToStringUtf8_WithNullPointer_ReturnsEmptyString()
        {
            System.Reflection.MethodInfo method = typeof(ImGui).GetMethod(
                "PtrToStringUtf8",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            Assert.NotNull(method);

            object result = method.Invoke(null, new object[] { IntPtr.Zero });

            Assert.Equal(string.Empty, result);
        }

        /// <summary>
        ///     Verifies SetStateStorage and SetCurrentContext execute against a live context.
        /// </summary>
        [RequireCImguiSystemFact]
        public void StateStorage_And_CurrentContext_Execute()
        {
            IntPtr ctx = CreateFramedContext();
            try
            {
                ImGui.NewFrame();
                ImGui.Begin("p7-storage-window");
                ImGui.SetStateStorage(new ImGuiStorage());
                ImGui.End();
                ImGui.EndFrame();
                ImGui.SetCurrentContext(ctx);
            }
            finally
            {
                ImGuiNative.igDestroyContext(ctx);
            }
        }

    }
}
