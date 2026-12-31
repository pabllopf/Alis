// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:NativeImGuiSession.cs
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
using Alis.App.Engine.Core;
using Alis.App.Engine.Menus;
using Alis.App.Engine.Windows;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Ui;
using Alis.Extension.Graphic.Ui.Extras.GuizMo;
using Alis.Extension.Graphic.Ui.Extras.Node;
using Alis.Extension.Graphic.Ui.Extras.Plot;

namespace Alis.App.Engine.Test
{
    /// <summary>
    ///     Owns a real native ImGui context prepared for framing, plus a valid viewport for
    ///     <see cref="SpaceWork" /> instances during rendering tests.
    /// </summary>
    internal sealed class NativeImGuiSession : IDisposable
    {
        /// <summary>
        ///     The native context pointer.
        /// </summary>
        private readonly IntPtr context;

        /// <summary>
        ///     The unmanaged viewport backing the SpaceWork helper.
        /// </summary>
        private IntPtr viewportBuffer;

        /// <summary>
        ///     The default font created in the native atlas.
        /// </summary>
        private readonly ImFontPtr defaultFont;

        /// <summary>
        ///     The ImPlot context created for demo rendering tests.
        /// </summary>
        private readonly IntPtr imPlotContext;


        /// <summary>
        ///     The no load mode of the dyld dynamic loader.
        /// </summary>
        private const int RtlNoLoad = 0x10;

        /// <summary>
        ///     Determines whether a compatible 1.89.2-era cimgui native library can be loaded by
        ///     name or from the test assembly output directory.
        /// </summary>
        /// <returns>True when a compatible library can be loaded; otherwise false.</returns>
        internal static bool CanLoadCImgui()
        {
            return TryLoadCImgui(out IntPtr handle) &&
                   HasExport(handle, "igConvertShortcutMod") &&
                   HasExport(handle, "igGetKeyMagnitude2d");
        }

        /// <summary>
        ///     Determines whether the loaded cimgui library exports the optional ImGuizmo,
        ///     ImNodes and ImPlot entry points used by the engine demos.
        /// </summary>
        /// <returns>True when every optional extra is available; otherwise false.</returns>
        internal static bool SupportsExtras()
        {
            if (!TryLoadCImgui(out IntPtr handle))
            {
                return false;
            }

            return HasExport(handle, "ImGuizmo_SetImGuiContext") &&
                   HasExport(handle, "ImNodes_CreateContext") &&
                   HasExport(handle, "ImPlot_CreateContext") &&
                   HasExport(handle, "ImPlot_SetCurrentContext");
        }

        /// <summary>
        ///     Attempts to load the cimgui native library by name or from the output directory.
        /// </summary>
        /// <param name="handle">The loaded native library handle.</param>
        /// <returns>True when the library can be loaded; otherwise false.</returns>
        internal static bool TryLoadCImgui(out IntPtr handle)
        {
            if (NativeLibrary.TryLoad("cimgui", out handle))
            {
                return true;
            }

            string assemblyDir = Path.GetDirectoryName(typeof(NativeImGuiSession).Assembly.Location);
            if (assemblyDir == null)
            {
                return false;
            }

            string[] candidates =
            {
                Path.Combine(assemblyDir, "cimgui"),
                Path.Combine(assemblyDir, "libcimgui"),
                Path.Combine(assemblyDir, "cimgui.dylib"),
                Path.Combine(assemblyDir, "libcimgui.dylib"),
                Path.Combine(assemblyDir, "libcimgui.so"),
                Path.Combine(assemblyDir, "cimgui.dll")
            };

            foreach (string candidate in candidates)
            {
                if (File.Exists(candidate) && NativeLibrary.TryLoad(candidate, out handle))
                {
                    return true;
                }
            }

            handle = IntPtr.Zero;
            return false;
        }

        /// <summary>
        ///     Determines whether the given native library exports the named symbol.
        /// </summary>
        /// <param name="handle">The loaded native library handle.</param>
        /// <param name="exportName">The export name to probe.</param>
        /// <returns>True when the export exists; otherwise false.</returns>
        private static bool HasExport(IntPtr handle, string exportName)
        {
            return handle != IntPtr.Zero && NativeLibrary.TryGetExport(handle, exportName, out _);
        }

        /// <summary>
        ///     Destroys a native ImGui context.
        /// </summary>
        /// <param name="ctx">The context pointer to destroy.</param>
        [DllImport("cimgui", CallingConvention = CallingConvention.Cdecl, EntryPoint = "igDestroyContext")]
        private static extern void DestroyNativeContext(IntPtr ctx);

        /// <summary>
        ///     Returns the number of loaded Mach-O images.
        /// </summary>
        /// <returns>The image count.</returns>
        [DllImport("libSystem.dylib", EntryPoint = "_dyld_image_count")]
        private static extern int DyldImageCount();

        /// <summary>
        ///     Returns the path of a loaded Mach-O image.
        /// </summary>
        /// <param name="index">The image index.</param>
        /// <returns>The image path pointer.</returns>
        [DllImport("libSystem.dylib", EntryPoint = "_dyld_get_image_name")]
        private static extern IntPtr DyldGetImageName(int index);

        /// <summary>
        ///     Opens an already loaded dynamic library without loading a new image.
        /// </summary>
        /// <param name="path">The image path.</param>
        /// <param name="mode">The open mode.</param>
        /// <returns>The library handle.</returns>
        [DllImport("libSystem.dylib", EntryPoint = "dlopen")]
        private static extern IntPtr DlOpen(string path, int mode);

        /// <summary>
        ///     Resolves a symbol inside a loaded dynamic library.
        /// </summary>
        /// <param name="handle">The library handle.</param>
        /// <param name="symbol">The symbol name.</param>
        /// <returns>The symbol address.</returns>
        [DllImport("libSystem.dylib", EntryPoint = "dlsym")]
        private static extern IntPtr Dlsym(IntPtr handle, string symbol);

        /// <summary>
        ///     Resolves information about the image owning an address.
        /// </summary>
        /// <param name="address">The address.</param>
        /// <param name="info">The image information.</param>
        /// <returns>The result code.</returns>
        [DllImport("libSystem.dylib", EntryPoint = "dladdr")]
        private static extern int DlAddr(IntPtr address, ref DlInfo info);

        /// <summary>
        ///     The image information returned by dladdr.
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
            ///     The name of the nearest symbol.
            /// </summary>
            public IntPtr SymbolName;

            /// <summary>
            ///     The address of the nearest symbol.
            /// </summary>
            public IntPtr SymbolAddress;
        }

        /// <summary>
        ///     Synchronizes the GImGui slot of every loaded cimgui image with the created context.
        /// </summary>
        /// <param name="imgui">The created ImGui context pointer.</param>
        private static void SyncContextSlots(IntPtr imgui)
        {
            if (!OperatingSystem.IsMacOS())
            {
                return;
            }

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
        ///     Verifies that an address belongs to a loaded cimgui image.
        /// </summary>
        /// <param name="address">The address to verify.</param>
        /// <returns>True when the address belongs to cimgui.</returns>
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
        ///     Initializes a new instance of the <see cref="NativeImGuiSession" /> class.
        /// </summary>
        /// <param name="context">The created native ImGui context pointer.</param>
        private NativeImGuiSession(IntPtr context, ImFontPtr defaultFont, IntPtr imPlotContext)
        {
            this.context = context;
            this.defaultFont = defaultFont;
            this.imPlotContext = imPlotContext;
        }

        /// <summary>
        ///     Clears process-wide menu, modal and dialog state so a fresh native context does not
        ///     inherit pending UI actions from an earlier test.
        /// </summary>
        private static void ResetTransientUiState()
        {
            TopMenuAction.ResetForTests();
            AssetPackageDialogs.ResetForTests();
        }

        /// <summary>
        ///     Creates a native ImGui context with a display size and a built font atlas so that
        ///     <see cref="ImGui.NewFrame" /> can run safely in a headless test.
        /// </summary>
        /// <returns>The created session.</returns>
        public static NativeImGuiSession Create(bool enableDocking = false)
        {
            ResetTransientUiState();
            IntPtr ctx = ImGui.CreateContext();
            ImGui.SetCurrentContext(ctx);
            SyncContextSlots(ctx);

            ImGuiIoPtr io = ImGui.GetIo();
            if (enableDocking)
            {
                io.ConfigFlags |= ImGuiConfigFlags.DockingEnable;
            }

            IntPtr ioPtr = io.NativePtr;
            Marshal.StructureToPtr(1280.0f, IntPtr.Add(ioPtr, 8), false);
            Marshal.StructureToPtr(720.0f, IntPtr.Add(ioPtr, 12), false);
            Marshal.StructureToPtr(1.0f / 60.0f, IntPtr.Add(ioPtr, 16), false);

            IntPtr fontsPtr = Marshal.ReadIntPtr(ioPtr, 80);
            ImFontAtlasPtr fonts = new ImFontAtlasPtr(fontsPtr);
            ImFontPtr font = fonts.AddFontDefault();
            fonts.GetTexDataAsRgba32(out IntPtr _, out int _, out int _);

            TryLoadCImgui(out IntPtr nativeHandle);

            if (HasExport(nativeHandle, "ImGuizmo_SetImGuiContext"))
            {
                ImGuizMo.SetImGuiContext(ctx);
            }

            if (HasExport(nativeHandle, "ImNodes_CreateContext"))
            {
                ImNodes.CreateContext();
            }

            IntPtr plotContext = IntPtr.Zero;

            if (HasExport(nativeHandle, "ImPlot_CreateContext") && HasExport(nativeHandle, "ImPlot_SetCurrentContext"))
            {
                plotContext = ImPlot.CreateContext();
                ImPlot.SetCurrentContext(plotContext);
            }

            // Warm up one frame so the first rendered test frame already has a stable ImGui state.
            ImGui.NewFrame();
            ImGui.Render();

            return new NativeImGuiSession(ctx, font, plotContext);
        }

        /// <summary>
        ///     Starts a new ImGui frame.
        /// </summary>
        public void BeginFrame()
        {
            ImGui.NewFrame();
        }

        /// <summary>
        ///     Renders the current frame and returns the produced draw data.
        /// </summary>
        /// <returns>The draw data produced by the frame.</returns>
        public ImDrawData RenderFrame()
        {
            ImGui.Render();
            return ImGui.GetDrawData();
        }

        /// <summary>
        ///     Executes a UI render action inside a frame whose next window is sized explicitly so
        ///     the window is visible on its first appearance.
        /// </summary>
        /// <param name="renderAction">The UI render action to execute.</param>
        /// <returns>The draw data produced by the frame.</returns>
        public ImDrawData RenderWindow(Action renderAction)
        {
            ImGui.NewFrame();
            ImGui.SetNextWindowSize(new Vector2F(1280, 720));
            renderAction();
            return RenderFrame();
        }

        /// <summary>
        ///     Creates a real <see cref="SpaceWork" /> instance whose viewport points at a valid
        ///     native structure so rendering code can read its size and work position.
        /// </summary>
        /// <returns>The created space work.</returns>
        public SpaceWork CreateSpaceWork()
        {
            SpaceWork spaceWork = new SpaceWork();

            ImGuiViewport viewport = new ImGuiViewport
            {
                Size = new Vector2F(1920, 1080),
                WorkPos = new Vector2F(0, 0),
                WorkSize = new Vector2F(1920, 1080)
            };

            viewportBuffer = Marshal.AllocHGlobal(Marshal.SizeOf<ImGuiViewport>());
            Marshal.StructureToPtr(viewport, viewportBuffer, false);
            spaceWork.Viewport = new ImGuiViewportPtr(viewportBuffer);
            spaceWork.io = ImGui.GetIo();

            return spaceWork;
        }

        /// <summary>
        ///     Creates a <see cref="SpaceWork" /> whose font fields point to the current ImGui
        ///     default font so font-pushing windows can render inside a frame.
        /// </summary>
        /// <returns>The created space work.</returns>
        public SpaceWork CreateSpaceWorkWithFonts()
        {
            SpaceWork spaceWork = CreateSpaceWork();
            spaceWork.FontLoaded10Solid = defaultFont;
            spaceWork.FontLoaded16Light = defaultFont;
            spaceWork.FontLoaded16Solid = defaultFont;
            spaceWork.FontLoaded30Bold = defaultFont;
            spaceWork.FontLoaded45Bold = defaultFont;
            return spaceWork;
        }

        /// <summary>
        ///     Destroys the native context and releases the viewport buffer.
        /// </summary>
        public void Dispose()
        {
            ResetTransientUiState();
            ImGui.SetCurrentContext(IntPtr.Zero);
            if (imPlotContext != IntPtr.Zero)
            {
                ImPlot.DestroyContext(imPlotContext);
            }

            DestroyNativeContext(context);

            if (viewportBuffer != IntPtr.Zero)
            {
                Marshal.FreeHGlobal(viewportBuffer);
                viewportBuffer = IntPtr.Zero;
            }
        }
    }
}
