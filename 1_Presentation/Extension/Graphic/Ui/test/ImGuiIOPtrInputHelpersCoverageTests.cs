// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:ImGuiIOPtrInputHelpersCoverageTests.cs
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
using Xunit;

namespace Alis.Extension.Graphic.Ui.Test
{
    /// <summary>
    ///     The im gui io ptr input helpers coverage tests class
    /// </summary>
    public class ImGuiIOPtrInputHelpersCoverageTests
    {
        /// <summary>
        ///     Executes the action against a live native context when available, otherwise against
        ///     an unmanaged buffer and verifies the native call fails without crashing.
        /// </summary>
        /// <param name="action">The action to execute</param>
        /// <param name="expectNativeThrow">Whether a missing native library should throw</param>
        private static void Execute(Action<ImGuiIoPtr> action, bool expectNativeThrow)
        {
            if (HasNativeLibrary())
            {
                IntPtr ctx = ImGuiNative.igCreateContext(IntPtr.Zero);
                try
                {
                    ImGuiNative.igSetCurrentContext(ctx);
                    action(new ImGuiIoPtr(ImGuiNative.igGetIO()));
                }
                finally
                {
                    ImGuiNative.igDestroyContext(ctx);
                }

                return;
            }

            IntPtr buffer = Marshal.AllocHGlobal(Marshal.SizeOf<ImGuiIo>());
            try
            {
                if (expectNativeThrow)
                {
                    Assert.Throws<DllNotFoundException>(() => action(new ImGuiIoPtr(buffer)));
                }
                else
                {
                    action(new ImGuiIoPtr(buffer));
                }
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }

        /// <summary>
        ///     Determines whether the native cimgui library is available
        /// </summary>
        /// <returns>The bool</returns>
        private static bool HasNativeLibrary()
        {
            if (NativeLibrary.TryLoad("cimgui", out _))
            {
                return true;
            }

            string assemblyDir = Path.GetDirectoryName(typeof(ImGuiIOPtrInputHelpersCoverageTests).Assembly.Location);
            if (assemblyDir == null)
            {
                return false;
            }

            string[] candidates =
            {
                Path.Combine(assemblyDir, "cimgui"),
                Path.Combine(assemblyDir, "libcimgui"),
                Path.Combine(assemblyDir, "cimgui.dylib"),
                Path.Combine(assemblyDir, "libcimgui.dylib")
            };

            foreach (string candidate in candidates)
            {
                if (File.Exists(candidate) && NativeLibrary.TryLoad(candidate, out _))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        ///     Tests that add focus event handles both boolean states
        /// </summary>
        [Fact]
        public void AddFocusEvent_HandlesTrueAndFalse()
        {
            Execute(io => io.AddFocusEvent(true), true);
            Execute(io => io.AddFocusEvent(false), true);
        }

        /// <summary>
        ///     Tests that add input character reaches the native call
        /// </summary>
        [Fact]
        public void AddInputCharacter_ReachesNativeCall()
        {
            Execute(io => io.AddInputCharacter(65u), true);
        }

        /// <summary>
        ///     Tests that add input characters utf 8 skips null and empty strings
        /// </summary>
        [Fact]
        public void AddInputCharactersUtf8_IgnoresNullAndEmpty()
        {
            Execute(io => io.AddInputCharactersUtf8(null), false);
            Execute(io => io.AddInputCharactersUtf8(string.Empty), false);
        }

        /// <summary>
        ///     Tests that add input characters utf 8 encodes and reaches the native call
        /// </summary>
        [Fact]
        public void AddInputCharactersUtf8_EncodesValue()
        {
            Execute(io => io.AddInputCharactersUtf8("ab"), true);
        }

        /// <summary>
        ///     Tests that add input character utf 16 reaches the native call
        /// </summary>
        [Fact]
        public void AddInputCharacterUtf16_ReachesNativeCall()
        {
            Execute(io => io.AddInputCharacterUtf16(0x41), true);
        }

        /// <summary>
        ///     Tests that add key analog event handles both boolean states
        /// </summary>
        [Fact]
        public void AddKeyAnalogEvent_HandlesTrueAndFalse()
        {
            Execute(io => io.AddKeyAnalogEvent(ImGuiKey.Tab, true, 0.5f), true);
            Execute(io => io.AddKeyAnalogEvent(ImGuiKey.Tab, false, 0.0f), true);
        }

        /// <summary>
        ///     Tests that add key event handles both boolean states
        /// </summary>
        [Fact]
        public void AddKeyEvent_HandlesTrueAndFalse()
        {
            Execute(io => io.AddKeyEvent(ImGuiKey.Tab, true), true);
            Execute(io => io.AddKeyEvent(ImGuiKey.Tab, false), true);
        }

        /// <summary>
        ///     Tests that add mouse button event handles both boolean states
        /// </summary>
        [Fact]
        public void AddMouseButtonEvent_HandlesTrueAndFalse()
        {
            Execute(io => io.AddMouseButtonEvent(0, true), true);
            Execute(io => io.AddMouseButtonEvent(0, false), true);
        }

        /// <summary>
        ///     Tests that add mouse position event reaches the native call
        /// </summary>
        [Fact]
        public void AddMousePosEvent_ReachesNativeCall()
        {
            Execute(io => io.AddMousePosEvent(10f, 20f), true);
        }

        /// <summary>
        ///     Tests that add mouse viewport event reaches the native call
        /// </summary>
        [Fact]
        public void AddMouseViewportEvent_ReachesNativeCall()
        {
            Execute(io =>
            {
                io.BackendFlags |= ImGuiBackendFlags.HasMouseHoveredViewport;
                io.AddMouseViewportEvent(7u);
            }, true);
        }

        /// <summary>
        ///     Tests that add mouse wheel event reaches the native call
        /// </summary>
        [Fact]
        public void AddMouseWheelEvent_ReachesNativeCall()
        {
            Execute(io => io.AddMouseWheelEvent(0.1f, 0.2f), true);
        }

        /// <summary>
        ///     Tests that clear input characters reaches the native call
        /// </summary>
        [Fact]
        public void ClearInputCharacters_ReachesNativeCall()
        {
            Execute(io => io.ClearInputCharacters(), true);
        }

        /// <summary>
        ///     Tests that clear input keys reaches the native call
        /// </summary>
        [Fact]
        public void ClearInputKeys_ReachesNativeCall()
        {
            Execute(io => io.ClearInputKeys(), true);
        }

        /// <summary>
        ///     Tests that set app accepting events handles both boolean states
        /// </summary>
        [Fact]
        public void SetAppAcceptingEvents_HandlesTrueAndFalse()
        {
            Execute(io => io.SetAppAcceptingEvents(true), true);
            Execute(io => io.SetAppAcceptingEvents(false), true);
        }

        /// <summary>
        ///     Tests that set key event native data reaches the native call
        /// </summary>
        [Fact]
        public void SetKeyEventNativeData_ReachesNativeCall()
        {
            Execute(io => io.SetKeyEventNativeData(ImGuiKey.Tab, 65, 30), true);
            Execute(io => io.SetKeyEventNativeData(ImGuiKey.Tab, 65, 30, 0), true);
        }
    }
}
