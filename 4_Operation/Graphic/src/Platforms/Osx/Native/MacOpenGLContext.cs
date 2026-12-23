// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:MacOpenGLContext.cs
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

#if osxarm64 || osxarm || osxx64 || osx
using System;
using System.Runtime.InteropServices;

namespace Alis.Core.Graphic.Platforms.Osx.Native
{
    /// <summary>
    ///     Gestiona el contexto OpenGL nativo en macOS
    /// </summary>
    internal class MacOpenGLContext
    {
        /// <summary>
        ///     The Objective-C class lookup used to create the native OpenGL objects. Tests can replace
        ///     it because AppKit is unavailable in headless CI sessions.
        /// </summary>
        internal static Func<string, IntPtr> ClassLookup { get; set; } = ObjectiveCInterop.Class;

        /// <summary>
        ///     The Objective-C selector lookup used to create the native OpenGL objects. Tests can replace
        ///     it because AppKit is unavailable in headless CI sessions.
        /// </summary>
        internal static Func<string, IntPtr> SelectorLookup { get; set; } = ObjectiveCInterop.Sel;

        /// <summary>
        ///     The message send used to allocate the native OpenGL objects. Tests can replace it.
        /// </summary>
        internal static Func<IntPtr, IntPtr, IntPtr> SendMessage { get; set; } = ObjectiveCInterop.objc_msgSend;

        /// <summary>
        ///     The message send used for calls with one pointer argument. Tests can replace it.
        /// </summary>
        internal static Func<IntPtr, IntPtr, IntPtr, IntPtr> SendMessageWithPointer { get; set; } = ObjectiveCInterop.objc_msgSend_IntPtr;

        /// <summary>
        ///     The message send used for initWithFrame:pixelFormat:. Tests can replace it.
        /// </summary>
        internal static Func<IntPtr, IntPtr, double, double, double, double, IntPtr, IntPtr> SendMessageWithRectAndPointer { get; set; } = ObjectiveCInterop.objc_msgSend_NSRect_IntPtr;

        /// <summary>
        ///     The message send used for calls with a Boolean argument. Tests can replace it.
        /// </summary>
        internal static Action<IntPtr, IntPtr, bool> SendMessageWithBoolean { get; set; } = ObjectiveCInterop.objc_msgSend_void_Bool;

        /// <summary>
        ///     The message send used for calls with one pointer argument and no return value. Tests can replace it.
        /// </summary>
        internal static Action<IntPtr, IntPtr, IntPtr> SendMessageWithPointerNoReturn { get; set; } = ObjectiveCInterop.objc_msgSend_void_IntPtr;

        /// <summary>
        ///     The message send used for calls with no arguments and no return value. Tests can replace it.
        /// </summary>
        internal static Action<IntPtr, IntPtr> SendMessageNoReturn { get; set; } = ObjectiveCInterop.objc_msgSend_void;

        /// <summary>
        ///     The message send used for setValues:forParameter: with a pointer to an int value and a
        ///     long parameter constant. Tests can replace it.
        /// </summary>
        internal static Action<IntPtr, IntPtr, IntPtr, long> SendMessageWithPointerAndLong { get; set; } =
            ObjectiveCInterop.objc_msgSend_void_IntPtr_Long;

        /// <summary>
        ///     Initializes a new instance of the <see cref="MacOpenGLContext" /> class
        /// </summary>
        /// <param name="window">The window</param>
        public MacOpenGLContext(MacWindow window)
        {
            CrearContexto(window);
        }

        /// <summary>
        ///     Gets or sets the value of the view
        /// </summary>
        public IntPtr View { get; private set; }

        /// <summary>
        ///     Gets or sets the value of the context
        /// </summary>
        public IntPtr Context { get; private set; }

        /// <summary>
        ///     Gets or sets the value of the pixel format
        /// </summary>
        public IntPtr PixelFormat { get; private set; }

        /// <summary>
        ///     Crears the contexto using the specified window
        /// </summary>
        /// <param name="window">The window</param>
        internal void CrearContexto(MacWindow window)
        {
            int[] attrs =
            {
                MacConstants.NsOpenGlpfaOpenGlProfile, MacConstants.NsOpenGlProfileVersion32Core,
                MacConstants.NsOpenGlpfaDoubleBuffer,
                MacConstants.NsOpenGlpfaColorSize, 24,
                MacConstants.NsOpenGlpfaDepthSize, 24,
                0
            };
            PixelFormat = SendMessage(ClassLookup("NSOpenGLPixelFormat"), SelectorLookup("alloc"));
            GCHandle pin = GCHandle.Alloc(attrs, GCHandleType.Pinned);
            try
            {
                PixelFormat = SendMessageWithPointer(PixelFormat, SelectorLookup("initWithAttributes:"), pin.AddrOfPinnedObject());
            }
            finally
            {
                pin.Free();
            }

            View = SendMessage(ClassLookup("NSOpenGLView"), SelectorLookup("alloc"));
            View = SendMessageWithRectAndPointer(View, SelectorLookup("initWithFrame:pixelFormat:"),
                0.0, 0.0, window.Width, window.Height, PixelFormat);
            SendMessageWithBoolean(
                View,
                SelectorLookup("setWantsBestResolutionOpenGLSurface:"),
                true);
            SendMessageWithPointerNoReturn(window.Handle, SelectorLookup("setContentView:"), View);
            Context = SendMessage(View, SelectorLookup("openGLContext"));
        }

        /// <summary>
        ///     Makes the current
        /// </summary>
        public void MakeCurrent() => SendMessageNoReturn(Context, SelectorLookup("makeCurrentContext"));

        /// <summary>
        ///     Sets the NSOpenGLContext swap interval used by <see cref="SwapBuffers" />.
        /// </summary>
        /// <param name="interval">0 disables vsync; 1 synchronizes with the display refresh.</param>
        public void SetSwapInterval(int interval)
        {
            if (Context == IntPtr.Zero)
            {
                return;
            }

            IntPtr valuePointer = Marshal.AllocHGlobal(sizeof(int));
            try
            {
                Marshal.WriteInt32(valuePointer, interval);
                SendMessageWithPointerAndLong(Context, SelectorLookup("setValues:forParameter:"), valuePointer,
                    MacConstants.NsOpenGlContextParameterSwapInterval);
            }
            finally
            {
                Marshal.FreeHGlobal(valuePointer);
            }
        }

        /// <summary>
        ///     Swaps the buffers
        /// </summary>
        public void SwapBuffers() => SendMessageNoReturn(Context, SelectorLookup("flushBuffer"));
    }
}

#endif