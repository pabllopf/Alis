// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:Emscripten.cs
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

namespace Alis.Core.Graphic.Platforms.Web
{
    /// <summary>
    ///     The emscripten class
    /// </summary>
    public static class Emscripten
    {
        /// <summary>
        ///     Registers a requestAnimationFrame-driven callback with Emscripten.
        /// </summary>
        /// <param name="callback">Unmanaged function pointer invoked once per animation frame.</param>
        /// <param name="userData">Opaque pointer passed back to the callback.</param>
        /// <param name="fps">Target frame rate; 0 uses requestAnimationFrame timing.</param>
        /// <param name="simulateInfiniteLoop">Non-zero blocks forever after registering (not used in browsers).</param>
        [ExcludeFromCodeCoverage]
        [DllImport("emscripten", EntryPoint = "emscripten_set_main_loop_arg", CallingConvention = CallingConvention.Cdecl),
         DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        public static extern void SetMainLoopArg(IntPtr callback, IntPtr userData, int fps, int simulateInfiniteLoop);

        /// <summary>
        ///     Cancels the active Emscripten main loop callback.
        /// </summary>
        [ExcludeFromCodeCoverage]
        [DllImport("emscripten", EntryPoint = "emscripten_cancel_main_loop", CallingConvention = CallingConvention.Cdecl),
         DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        public static extern void CancelMainLoop();

        /// <summary>
        ///     Requests the animation frame loop using the specified function pointer.
        ///     Kept for compatibility with earlier platform bindings.
        /// </summary>
        /// <param name="f">Function pointer invoked for each animation frame.</param>
        /// <param name="userDataPtr">Opaque user data pointer.</param>
        [ExcludeFromCodeCoverage]
        [DllImport("emscripten", EntryPoint = "emscripten_request_animation_frame_loop", CallingConvention = CallingConvention.Cdecl),
         DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        public static extern void RequestAnimationFrameLoop(IntPtr f, nint userDataPtr);
    }
}