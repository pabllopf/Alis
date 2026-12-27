// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:KeyModifiers.cs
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

namespace Alis.Core.Aspect.Fluent
{
    /// <summary>
    ///     Keyboard modifier keys that were held while a key event was generated.
    /// </summary>
    [Flags]
    public enum KeyModifiers
    {
        /// <summary>No modifier key is held.</summary>
        None = 0,

        /// <summary>Shift is held.</summary>
        Shift = 1,

        /// <summary>Control is held.</summary>
        Control = 2,

        /// <summary>Alt (Option on macOS) is held.</summary>
        Alt = 4,

        /// <summary>Super/Windows/Command is held.</summary>
        Super = 8
    }
}
