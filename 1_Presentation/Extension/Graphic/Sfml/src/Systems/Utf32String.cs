// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:Utf32String.cs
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
using System.Text;

namespace Alis.Extension.Graphic.Sfml.Systems
{
    /// <summary>
    ///     Shared UTF-32 native string marshaling helpers.
    /// </summary>
    internal static class Utf32String
    {
        /// <summary>
        ///     Reads a null-terminated UTF-32 string from a native pointer.
        /// </summary>
        internal static string Read(IntPtr source)
        {
            uint length = 0;
            while (Marshal.ReadInt32(source, (int) (length * 4)) != 0)
            {
                length++;
            }

            byte[] sourceBytes = new byte[length * 4];
            Marshal.Copy(source, sourceBytes, 0, sourceBytes.Length);
            return Encoding.UTF32.GetString(sourceBytes);
        }

        /// <summary>
        ///     Invokes a native setter with a pinned UTF-32 copy of the value.
        /// </summary>
        internal static void Set(string value, Action<IntPtr> setter)
        {
            byte[] utf32 = Encoding.UTF32.GetBytes(value + '\0');
            GCHandle handle = GCHandle.Alloc(utf32, GCHandleType.Pinned);
            try
            {
                setter(handle.AddrOfPinnedObject());
            }
            finally
            {
                handle.Free();
            }
        }
    }
}
