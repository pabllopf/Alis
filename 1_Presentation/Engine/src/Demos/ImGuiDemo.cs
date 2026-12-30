// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:ImGuiDemo.cs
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

namespace Alis.App.Engine.Demos
{
    /// <summary>
    ///     The im gui demo class
    /// </summary>
    /// <seealso cref="IDemo" />
    public class ImGuiDemo : IDemoWindow
    {
        /// <summary>
        /// The is open
        /// </summary>
        private bool _isOpen;
        /// <summary>
        /// The focus requested
        /// </summary>
        private bool _focusRequested;

        /// <summary>Gets whether the Dear ImGui demo window is currently open.</summary>
        public bool IsOpen => _isOpen;

        /// <summary>Opens and focuses the Dear ImGui demo window.</summary>
        public void Open()
        {
            _isOpen = true;
            _focusRequested = true;
        }

        /// <summary>Closes the Dear ImGui demo window.</summary>
        public void Close()
        {
            _isOpen = false;
            _focusRequested = false;
        }

        /// <summary>Toggles the Dear ImGui demo window.</summary>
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
        ///     Initializes this instance
        /// </summary>
        public void Initialize()
        {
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
                DefaultDemo();
            }
        }

        /// <summary>
        ///     Defaults the demo
        /// </summary>
        [Conditional("DEBUG")]
        internal void DefaultDemo()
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

            ImGui.ShowDemoWindow(ref _isOpen);
        }
    }
}