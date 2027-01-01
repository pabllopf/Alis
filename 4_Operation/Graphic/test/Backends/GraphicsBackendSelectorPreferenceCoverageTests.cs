// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:GraphicsBackendSelectorPreferenceCoverageTests.cs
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
using Alis.Core.Graphic.Backends;
using Xunit;

namespace Alis.Core.Graphic.Test.Backends
{
    /// <summary>
    ///     Covers successful preference persistence read, write and clear paths of
    ///     <see cref="GraphicsBackendSelector" /> in an isolated temporary directory.
    /// </summary>
    public class GraphicsBackendSelectorPreferenceCoverageTests
    {
        /// <summary>
        ///     The preference file name used by the selector.
        /// </summary>
        private const string PreferenceFile = "alis_graphics_backend.txt";

        /// <summary>
        ///     Verifies saving, reading and clearing a preferred backend id through the preference file.
        /// </summary>
        [Fact]
        public void SetAndGetPreferredBackendId_WithIsolatedTempDirectory_RoundTripsAndClears()
        {
            string previousTemp = Environment.GetEnvironmentVariable("TMPDIR");
            string previousEnvironment = Environment.GetEnvironmentVariable(GraphicsBackendSelector.EnvironmentVariable);
            string directory = Directory.CreateTempSubdirectory("alis-graphics-pref-").FullName;
            string path = Path.Combine(directory, PreferenceFile);
            try
            {
                Environment.SetEnvironmentVariable(GraphicsBackendSelector.EnvironmentVariable, null);
                Environment.SetEnvironmentVariable("TMPDIR", directory);

                Assert.Equal(string.Empty, GraphicsBackendSelector.GetPreferredBackendId());

                GraphicsBackendSelector.SetPreferredBackendId("  metal  ");
                Assert.True(File.Exists(path));
                Assert.Equal("metal", GraphicsBackendSelector.GetPreferredBackendId());

                GraphicsBackendSelector.SetPreferredBackendId("   ");
                Assert.False(File.Exists(path));
                Assert.Equal(string.Empty, GraphicsBackendSelector.GetPreferredBackendId());
            }
            finally
            {
                Environment.SetEnvironmentVariable("TMPDIR", previousTemp);
                Environment.SetEnvironmentVariable(GraphicsBackendSelector.EnvironmentVariable, previousEnvironment);
                if (Directory.Exists(directory))
                {
                    Directory.Delete(directory, true);
                }
            }
        }
    }
}
