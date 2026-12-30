// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:IconDemo.cs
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

using System.Diagnostics;
using Alis.Extension.Graphic.Ui;
using Alis.Extension.Graphic.Ui.Fonts;

namespace Alis.App.Engine.Demos
{
    /// <summary>
    ///     The icon demo class
    /// </summary>
    /// <seealso cref="IDemo" />
    public class IconDemo : IDemoWindow
    {
        /// <summary>
        /// The is open
        /// </summary>
        private bool _isOpen;
        /// <summary>
        /// The focus requested
        /// </summary>
        private bool _focusRequested;

        /// <summary>
        ///     Gets the value of the name
        /// </summary>
        public static string Name => "Icon Demo";

        /// <summary>Gets whether the demo window is currently open.</summary>
        public bool IsOpen => _isOpen;

        /// <summary>Opens and focuses the icon demo.</summary>
        public void Open()
        {
            _isOpen = true;
            _focusRequested = true;
        }

        /// <summary>Closes the icon demo.</summary>
        public void Close()
        {
            _isOpen = false;
            _focusRequested = false;
        }

        /// <summary>Toggles the icon demo window.</summary>
        public void Toggle()
        {
            if (_isOpen)
            {
                Close();
            }
            else
            {
                Open();
            }
        }

        /// <summary>
        ///     Starts this instance
        /// </summary>
        public void Start()
        {
        }

        /// <summary>
        ///     Runs this instance
        /// </summary>
        public void Run()
        {
            if (_isOpen)
            {
                SimpleIcons();
            }
        }

        /// <summary>
        ///     Initializes this instance
        /// </summary>
        public void Initialize()
        {
        }

        /// <summary>
        ///     Simples the icons
        /// </summary>
        [Conditional("DEBUG")]
        internal void SimpleIcons()
        {
            if (!_isOpen)
            {
                return;
            }

            if (_focusRequested)
            {
                ImGui.SetNextWindowFocus();
                _focusRequested = false;
            }

            if (ImGui.Begin(Name, ref _isOpen))
            {
                ImGui.Separator();
                ImGui.Text("Font Awesome 5");
                ImGui.Text($" {FontAwesome5.Bug} {FontAwesome5.Bullhorn} {FontAwesome5.Bullseye} {FontAwesome5.Calendar}");
            }

            ImGui.End();
        }
    }
}