// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:NativeImGuiFactAttribute.cs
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

using System.IO;
using System.Runtime.InteropServices;
using Xunit;

namespace Alis.App.Engine.Test
{
    /// <summary>
    ///     Fact attribute that skips the test when the native cimgui library cannot be loaded
    ///     from the system or the test assembly output directory.
    /// </summary>
    public class NativeImGuiFactAttribute : FactAttribute
    {
        /// <summary>
        ///     Initializes a new instance of the <see cref="NativeImGuiFactAttribute" /> class.
        /// </summary>
        public NativeImGuiFactAttribute()
        {
            if (!CanLoadCImgui())
            {
                Skip = "cimgui native library is not available on this platform";
            }
        }

        /// <summary>
        ///     Attempts to load the cimgui native library by name or from the output directory.
        /// </summary>
        /// <returns>True when the library can be loaded; otherwise false.</returns>
        private static bool CanLoadCImgui()
        {
            if (NativeLibrary.TryLoad("cimgui", out _))
            {
                return true;
            }

            string assemblyDir = Path.GetDirectoryName(typeof(NativeImGuiFactAttribute).Assembly.Location);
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
                if (File.Exists(candidate) && NativeLibrary.TryLoad(candidate, out _))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
