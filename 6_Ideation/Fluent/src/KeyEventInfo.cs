// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:KeyEventInfo.cs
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
    ///     Value type holding metadata about a keyboard event, including which key was pressed or released,
    ///     when the event occurred, and how long the key was held down.
    /// </summary>
    public struct KeyEventInfo
    {
        /// <summary>
        ///     The console key associated with this event.
        /// </summary>
        public readonly ConsoleKey Key;

        /// <summary>
        ///     The UTC timestamp when the keyboard event occurred.
        /// </summary>
        public readonly DateTime Timestamp;

        /// <summary>
        ///     The duration the key was held down, measured from press to release.
        ///     Zero <see cref="TimeSpan" /> if the key was simply pressed or released without a hold.
        /// </summary>
        public readonly TimeSpan HoldDuration;

        /// <summary>
        ///     Keyboard modifiers held when the event occurred.
        /// </summary>
        public readonly KeyModifiers Modifiers;

        /// <summary>True when Shift was held during the event.</summary>
        public bool Shift => (Modifiers & KeyModifiers.Shift) != 0;

        /// <summary>True when Control was held during the event.</summary>
        public bool Control => (Modifiers & KeyModifiers.Control) != 0;

        /// <summary>True when Alt (Option on macOS) was held during the event.</summary>
        public bool Alt => (Modifiers & KeyModifiers.Alt) != 0;

        /// <summary>
        ///     Initializes a new instance of the <see cref="KeyEventInfo" /> struct.
        /// </summary>
        /// <param name="key">The console key associated with the event.</param>
        /// <param name="timestamp">The UTC timestamp when the event occurred.</param>
        /// <param name="holdDuration">The duration the key was held down.</param>
        /// <param name="modifiers">Keyboard modifiers held during the event.</param>
        public KeyEventInfo(ConsoleKey key, DateTime timestamp, TimeSpan holdDuration, KeyModifiers modifiers = KeyModifiers.None)
        {
            Key = key;
            Timestamp = timestamp;
            HoldDuration = holdDuration;
            Modifiers = modifiers;
        }
    }
}