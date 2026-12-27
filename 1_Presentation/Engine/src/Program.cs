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
using Alis.App.Engine.Engine2D;

namespace Alis.App.Engine
{
    /// <summary>
    ///     The program class
    /// </summary>
    public static class Program
    {
        /// <summary>
        ///     Main the args
        /// </summary>
        /// <param name="args">The args</param>
        public static void Main(string[] args)
        {
            Alis.App.Engine.Localization.EngineLocalization.Initialize();
            if (args != null && TryResolveHostMode(args, out Alis.App.Engine.Core.HostMode hostMode, out bool hostModeOnly))
            {
                if (hostModeOnly)
                {
                    new Engine(hostMode).Run();
                    return;
                }
            }

#if ALIS_EXTENSION_AI_AGENT
            if (Alis.App.Engine.Agent.AgentCli.TryRun(args, out int agentExitCode))
            {
                if (agentExitCode != 0)
                {
                    System.Environment.ExitCode = agentExitCode;
                }

                return;
            }
#endif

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
                int exitCode = EngineCli.Run(args);
                if (exitCode != 0)
                {
                    System.Environment.ExitCode = exitCode;
                }

                return;
            }

            new Engine().Run();
        }

        /// <summary>
        ///     Resolves explicit workspace flags passed on startup (--hub / --editor).
        /// </summary>
        public static bool TryResolveHostMode(string[] args, out Alis.App.Engine.Core.HostMode mode, out bool hostModeOnly)
        {
            mode = Alis.App.Engine.Core.HostMode.Editor;
            hostModeOnly = false;
            if (args == null || args.Length == 0)
            {
                return false;
            }

            bool sawMode = false;
            for (int i = 0; i < args.Length; i++)
            {
                string argument = args[i];
                if (string.Equals(argument, "--hub", StringComparison.OrdinalIgnoreCase))
                {
                    mode = Alis.App.Engine.Core.HostMode.Hub;
                    sawMode = true;
                }
                else if (string.Equals(argument, "--editor", StringComparison.OrdinalIgnoreCase))
                {
                    mode = Alis.App.Engine.Core.HostMode.Editor;
                    sawMode = true;
                }
                else
                {
                    return false;
                }
            }

            hostModeOnly = sawMode;
            return sawMode;
        }
    }
}
