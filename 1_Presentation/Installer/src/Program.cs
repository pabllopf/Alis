// --------------------------------------------------------------------------
//  File:Program.cs
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;

namespace Alis.App.Installer
{
    /// <summary>
    ///     Entry point for the minimal Alis editor installer.
    /// </summary>
    public static class Program
    {
        /// <summary>
        ///     Runs the installer and returns its process exit code.
        /// </summary>
        /// <param name="args">Command-line arguments.</param>
        /// <returns>The process exit code.</returns>
        public static int Main(string[] args)
        {
            int exitCode = Installer.Run(args);
            if (exitCode != 0)
            {
                Environment.ExitCode = exitCode;
            }

            return exitCode;
        }
    }
}
