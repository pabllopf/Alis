// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:EmptyGame.cs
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

using System.Collections.Generic;
using Alis.Core.Graphic.Ui;

namespace Alis.Sample.Empty
{
    /// <summary>
    ///     Identifies which screen the minimal base sample is showing.
    /// </summary>
    public enum EmptyScreen
    {
        /// <summary>Minimal Start / Exit menu.</summary>
        Menu,

        /// <summary>Read-only system health check screen.</summary>
        Running
    }

    /// <summary>
    ///     One system health row shown by the minimal base sample.
    /// </summary>
    public sealed class SystemCheck
    {
        /// <summary>Gets or sets the system name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets whether the system reported healthy.</summary>
        public bool Ok { get; set; }

        /// <summary>Gets or sets a short status detail.</summary>
        public string Detail { get; set; } = string.Empty;
    }

    /// <summary>
    ///     Minimal deterministic state for the base sample: a Start / Exit menu and a read-only
    ///     system health check screen. It intentionally contains no gameplay simulation.
    /// </summary>
    public sealed class EmptyGame
    {
        /// <summary>Logical design width.</summary>
        public const float DesignWidth = 1280f;

        /// <summary>Logical design height.</summary>
        public const float DesignHeight = 720f;

        /// <summary>
        /// The system check
        /// </summary>
        private readonly List<SystemCheck> _checks = new List<SystemCheck>();

        /// <summary>Initializes the sample in the Start / Exit menu.</summary>
        public EmptyGame()
        {
            MainMenu = new UiMenu(new[] { "Start", "Exit" });
            Screen = EmptyScreen.Menu;
        }

        /// <summary>Gets the current screen.</summary>
        public EmptyScreen Screen { get; private set; }

        /// <summary>Gets the two-item Start / Exit menu.</summary>
        public UiMenu MainMenu { get; }

        /// <summary>Gets whether Exit was requested.</summary>
        public bool ExitRequested { get; private set; }

        /// <summary>Gets the latest system health rows.</summary>
        public IReadOnlyList<SystemCheck> Checks => _checks;

        /// <summary>Gets whether every reported system is healthy.</summary>
        public bool AllSystemsOk
        {
            get
            {
                if (_checks.Count == 0)
                {
                    return false;
                }

                for (int i = 0; i < _checks.Count; i++)
                {
                    if (!_checks[i].Ok)
                    {
                        return false;
                    }
                }

                return true;
            }
        }

        /// <summary>Starts the system check screen from the menu.</summary>
        public void Start()
        {
            if (Screen == EmptyScreen.Menu)
            {
                Screen = EmptyScreen.Running;
            }
        }

        /// <summary>Requests application exit from the menu.</summary>
        public void RequestExit()
        {
            ExitRequested = true;
        }

        /// <summary>Clears all system health rows.</summary>
        public void ClearChecks()
        {
            _checks.Clear();
        }

        /// <summary>Adds or updates one system health row.</summary>
        /// <param name="name">System name.</param>
        /// <param name="ok">True when the system is healthy.</param>
        /// <param name="detail">Optional short status detail.</param>
        public void ReportSystem(string name, bool ok, string detail = "")
        {
            for (int i = 0; i < _checks.Count; i++)
            {
                if (_checks[i].Name == name)
                {
                    _checks[i].Ok = ok;
                    _checks[i].Detail = detail ?? string.Empty;
                    return;
                }
            }

            _checks.Add(new SystemCheck { Name = name ?? string.Empty, Ok = ok, Detail = detail ?? string.Empty });
        }
    }
}
