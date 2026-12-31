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
        public NativeImGuiFactAttribute() : this(false)
        {
        }

        /// <summary>
        ///     Initializes a new instance of the <see cref="NativeImGuiFactAttribute" /> class,
        ///     optionally skipping the test when the optional ImGuizmo, ImNodes and ImPlot extras
        ///     are not exported by the loaded cimgui native library.
        /// </summary>
        /// <param name="requiresExtras">Whether the test requires the optional native extras.</param>
        public NativeImGuiFactAttribute(bool requiresExtras)
        {
            if (!NativeImGuiSession.CanLoadCImgui())
            {
                Skip = "A compatible cimgui native library is not available on this platform";
            }
            else if (requiresExtras && !NativeImGuiSession.SupportsExtras())
            {
                Skip = "cimgui native library does not export the ImGuizmo, ImNodes and ImPlot extras on this platform";
            }
        }
    }
}
