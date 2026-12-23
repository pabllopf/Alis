// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:WindowMessage.cs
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

#if winx64 || winx86 || winarm64 || winarm || win
using System;
using System.Diagnostics.CodeAnalysis;

namespace Alis.Core.Graphic.Platforms.Win.Native
{
    /// <summary>
    ///     Window messages.
    /// </summary>
    [Flags]
    public enum WindowMessage : uint
    {
        /// <summary>
        /// </summary>
        Close = 0x0010,

        /// <summary>
        /// </summary>
        OnDestroy = 0x0002,

        /// <summary>
        /// </summary>
        KeyDown = 0x0100,

        /// <summary>
        /// </summary>
        Size = 0x0005,

        /// <summary>
        ///     Sent before the OS sets the cursor shape over the window.
        /// </summary>
        SetCursor = 0x0020,

        /// <summary>
        ///     The key up window message
        /// </summary>
        KeyUp = 0x0101
    }
}

#endif