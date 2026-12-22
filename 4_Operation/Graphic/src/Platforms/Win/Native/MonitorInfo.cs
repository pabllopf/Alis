//  --------------------------------------------------------------------------
//  File:MonitorInfo.cs
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

#if winx64 || winx86 || winarm64 || winarm || win
using System.Runtime.InteropServices;

namespace Alis.Core.Graphic.Platforms.Win.Native
{
    /// <summary>Win32 MONITORINFO structure with the full monitor bounds and work area.</summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct MonitorInfo
    {
        /// <summary>Size of this structure in bytes.</summary>
        public uint cbSize;
        /// <summary>Full monitor bounds in virtual-screen coordinates.</summary>
        public Rect rcMonitor;
        /// <summary>Monitor work area excluding taskbars.</summary>
        public Rect rcWork;
        /// <summary>Monitor flags.</summary>
        public uint dwFlags;
    }
}

#endif
