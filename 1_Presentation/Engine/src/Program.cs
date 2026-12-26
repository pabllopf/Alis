// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:Program.cs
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

namespace Alis.App.Engine
{
    /// <summary>
    ///     The program class
    /// </summary>
    internal static class Program
    {
        /// <summary>
        ///     Main the args
        /// </summary>
        /// <param name="args">The args</param>
        public static void Main(string[] args)
        {
            Alis.App.Engine.Localization.EngineLocalization.Initialize();
            if (args != null && args.Length > 0 &&
                (string.Equals(args[0], "--export", StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(args[0], "--list-export-targets", StringComparison.OrdinalIgnoreCase)))
            {
                int exportCode = Alis.App.Engine.Export.EngineExportCli.Run(args);
                if (exportCode != 0)
                {
                    System.Environment.ExitCode = exportCode;
                }

                return;
            }

            if (args != null && args.Length > 0)
            {
                int exitCode = Alis.Core.Engine2D.EngineCli.Run(args);
                if (exitCode != 0)
                {
                    System.Environment.ExitCode = exitCode;
                }

                return;
            }

            new Engine().Run();
        }
    }
}
