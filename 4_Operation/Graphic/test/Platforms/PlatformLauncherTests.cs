// --------------------------------------------------------------------------
//
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
//
//  --------------------------------------------------------------------------
//  File:PlatformLauncherTests.cs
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
using System.IO;
using System.Threading;
using Alis.Core.Graphic.Platforms;
using Xunit;

namespace Alis.Core.Graphic.Test.Platforms
{
    /// <summary>
    ///     Tests for <see cref="PlatformLauncher" /> desktop process launching behavior.
    /// </summary>
    public class PlatformLauncherTests
    {
        /// <summary>
        ///     Verifies that requesting to open a null URL fails before starting an external process.
        /// </summary>
        [Fact]
        public void OpenUrl_WhenUrlIsNull_ThrowsInvalidOperationException()
        {
            Exception exception = Record.Exception(() => PlatformLauncher.OpenUrl(null));

            Assert.IsType<InvalidOperationException>(exception);
        }

        /// <summary>
        ///     Verifies that opening an executable target starts it with shell execution and returns normally.
        /// </summary>
        [Fact]
        public void OpenUrl_WhenTargetIsExecutableScript_StartsProcessAndReturns()
        {
            if (OperatingSystem.IsWindows())
            {
                return;
            }

            string directory = Path.Combine(Path.GetTempPath(), "alis-platform-launcher-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            string marker = Path.Combine(directory, "started.txt");
            string script = Path.Combine(directory, "launch.sh");
            try
            {
                File.WriteAllText(script, "#!/bin/sh\n/usr/bin/touch \"" + marker + "\"\n");
                File.SetUnixFileMode(script, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);

                Exception exception = Record.Exception(() => PlatformLauncher.OpenUrl(script));

                Assert.Null(exception);
                Assert.True(SpinWait.SpinUntil(() => File.Exists(marker), 5000));
                Assert.True(File.Exists(marker));
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }
    }
}
