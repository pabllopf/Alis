// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:MacWindow.cs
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
    ///     Represents a native macOS window
    /// </summary>
    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
    internal class MacWindow
    {
        /// <summary>
        ///     Initializes a new instance of the <see cref="MacWindow" /> class
        /// </summary>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="title">The title</param>
        public MacWindow(int width, int height, string title)
        {
            Width = width;
            Height = height;
            Title = title;
            CrearVentana();
        }

        /// <summary>
        ///     Gets or sets the value of the handle
        /// </summary>
        public IntPtr Handle { get; private set; }

        /// <summary>
        ///     Gets or sets the value of the width
        /// </summary>
        public int Width { get; private set; }

        /// <summary>
        ///     Gets or sets the value of the height
        /// </summary>
        public int Height { get; private set; }

        /// <summary>
        ///     Gets or sets the value of the title
        /// </summary>
        public string Title { get; private set; }

        /// <summary>
        ///     Creates the window
        /// </summary>
        internal void CrearVentana()
        {
            Handle = ObjectiveCInterop.objc_msgSend(ObjectiveCInterop.Class("NSWindow"), ObjectiveCInterop.Sel("alloc"));
            Handle = ObjectiveCInterop.objc_msgSend_NSRect_UL_UL_Bool(
                Handle, ObjectiveCInterop.Sel("initWithContentRect:styleMask:backing:defer:"),
                100.0, 100.0, Width, Height,
                MacConstants.NsWindowStyleMaskTitled | MacConstants.NsWindowStyleMaskClosable | MacConstants.NsWindowStyleMaskMiniaturizable | MacConstants.NsWindowStyleMaskResizable,
                MacConstants.NsBackingStoreBuffered, false);
            ObjectiveCInterop.objc_msgSend_void_IntPtr(Handle, ObjectiveCInterop.Sel("setTitle:"), ObjectiveCInterop.NsString(Title));
            ObjectiveCInterop.objc_msgSend_void(Handle, ObjectiveCInterop.Sel("center"));
        }

        /// <summary>
        ///     Shows this instance
        /// </summary>
        public void Show() => ObjectiveCInterop.objc_msgSend_void_IntPtr(Handle, ObjectiveCInterop.Sel("makeKeyAndOrderFront:"), IntPtr.Zero);

        /// <summary>
        ///     Hides this instance
        /// </summary>
        public void Hide() => ObjectiveCInterop.objc_msgSend_void(Handle, ObjectiveCInterop.Sel("orderOut:"));

        /// <summary>
        ///     Sets the title using the specified title
        /// </summary>
        /// <param name="title">The title</param>
        public void SetTitle(string title)
        {
            Title = title;
            ObjectiveCInterop.objc_msgSend_void_IntPtr(Handle, ObjectiveCInterop.Sel("setTitle:"), ObjectiveCInterop.NsString(Title));
        }

        /// <summary>
        ///     Sets the content size of the window and updates the cached dimensions.
        /// </summary>
        /// <param name="width">The content width in points.</param>
        /// <param name="height">The content height in points.</param>
        public void SetSize(int width, int height)
        {
            if (width < 1 || height < 1)
            {
                return;
            }

            int targetWidth = width;
            int targetHeight = height;
            bool hasVisible = TryGetVisibleDesktop(out NsRect visible, out int maxWidth, out int maxHeight);
            if (hasVisible)
            {
                targetWidth = Math.Min(targetWidth, maxWidth);
                targetHeight = Math.Min(targetHeight, maxHeight);
            }

            Width = targetWidth;
            Height = targetHeight;
            if (Handle == IntPtr.Zero)
            {
                return;
            }

            ObjectiveCInterop.objc_msgSend_void_Double_Double(Handle, ObjectiveCInterop.Sel("setContentSize:"), targetWidth, targetHeight);
            if (hasVisible)
            {
                ClampWindowToVisibleFrame(visible);
            }
        }

        /// <summary>
        ///     Resizes and positions the windowed frame to fill the visible desktop work area,
        ///     keeping the title bar and the menu bar/Dock visible.
        /// </summary>
        public void FillVisibleWorkArea()
        {
            if (Handle == IntPtr.Zero)
            {
                return;
            }

            if (!TryGetVisibleDesktop(out NsRect visible, out int maxWidth, out int maxHeight))
            {
                return;
            }

            ObjectiveCInterop.objc_msgSend_void_Double_Double(Handle, ObjectiveCInterop.Sel("setContentSize:"), maxWidth, maxHeight);
            ObjectiveCInterop.objc_msgSend_void_Double_Double(Handle, ObjectiveCInterop.Sel("setFrameOrigin:"), visible.x, visible.y);
            Width = maxWidth;
            Height = maxHeight;
        }

        private bool TryGetVisibleDesktop(out NsRect visible, out int maxWidth, out int maxHeight)
        {
            visible = default(NsRect);
            maxWidth = 0;
            maxHeight = 0;
            if (Handle == IntPtr.Zero)
            {
                return false;
            }

            // Keep the resizable window inside the current screen's visible desktop so
            // selecting a resolution larger than the display cannot push controls off-screen.
            IntPtr screen = ObjectiveCInterop.objc_msgSend(Handle, ObjectiveCInterop.Sel("screen"));
            if (screen == IntPtr.Zero)
            {
                screen = ObjectiveCInterop.objc_msgSend(ObjectiveCInterop.Class("NSScreen"), ObjectiveCInterop.Sel("mainScreen"));
            }

            if (screen == IntPtr.Zero)
            {
                return false;
            }

            visible = ObjectiveCInterop.GetScreenVisibleFrame(screen);
            if (visible.width < 320.0 || visible.height < 240.0)
            {
                return false;
            }

            double titleHeight = 0.0;
            NsRect oldFrame = ObjectiveCInterop.GetWindowFrame(Handle);
            IntPtr contentView = ObjectiveCInterop.objc_msgSend(Handle, ObjectiveCInterop.Sel("contentView"));
            if (contentView != IntPtr.Zero)
            {
                NsRect contentFrame = ObjectiveCInterop.NSViewGetFrame(contentView);
                titleHeight = Math.Max(0.0, oldFrame.height - contentFrame.height);
            }

            maxWidth = Math.Max(320, (int) Math.Floor(visible.width));
            maxHeight = Math.Max(240, (int) Math.Floor(visible.height - titleHeight));
            return true;
        }

        private void ClampWindowToVisibleFrame(NsRect visible)
        {
            NsRect frame = ObjectiveCInterop.GetWindowFrame(Handle);
            double maxX = visible.x + visible.width - frame.width;
            double maxY = visible.y + visible.height - frame.height;
            double originX = Math.Max(visible.x, Math.Min(frame.x, Math.Max(visible.x, maxX)));
            double originY = Math.Max(visible.y, Math.Min(frame.y, Math.Max(visible.y, maxY)));
            if (Math.Abs(originX - frame.x) > 0.5 || Math.Abs(originY - frame.y) > 0.5)
            {
                ObjectiveCInterop.objc_msgSend_void_Double_Double(Handle, ObjectiveCInterop.Sel("setFrameOrigin:"), originX, originY);
            }
        }
        /// <summary>
        ///     Reads the current content-view size from AppKit so user window resizes are observed
        ///     by the engine. Falls back to the cached dimensions when no view is available.
        /// </summary>
        public void RefreshSize()
        {
            if (Handle == IntPtr.Zero)
            {
                return;
            }

            IntPtr contentView = ObjectiveCInterop.objc_msgSend(Handle, ObjectiveCInterop.Sel("contentView"));
            if (contentView == IntPtr.Zero)
            {
                return;
            }

            NsRect frame = ObjectiveCInterop.NSViewGetFrame(contentView);
            int width = (int) Math.Round(frame.width);
            int height = (int) Math.Round(frame.height);
            if (width > 0 && height > 0)
            {
                Width = width;
                Height = height;
            }
        }

        /// <summary>
        ///     Ises the visible
        /// </summary>
        /// <returns>The bool</returns>
        public bool IsVisible() => ObjectiveCInterop.objc_msgSend(Handle, ObjectiveCInterop.Sel("isVisible")) != IntPtr.Zero;

        /// <summary>
        ///     Gets the frame
        /// </summary>
        /// <returns>The ns rect</returns>
        public NsRect GetFrame()
        {
            return ObjectiveCInterop.GetWindowFrame(Handle);
        }
    }
}

#endif