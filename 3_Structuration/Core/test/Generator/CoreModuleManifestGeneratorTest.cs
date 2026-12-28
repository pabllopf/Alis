// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:CoreModuleManifestGeneratorTest.cs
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

using Alis.Core.Generator;
using Xunit;

namespace Alis.Core.Test.Generator
{
    /// <summary>
    ///     Verifies the module manifest generated at compile time.
    /// </summary>
    public class CoreModuleManifestGeneratorTest
    {
        /// <summary>
        ///     Tests that the manifest describes the current assembly and referenced Alis modules.
        /// </summary>
        [Fact]
        public void CoreModuleManifest_ShouldDescribeReferencedModules()
        {
            Assert.Equal("Alis.Core.Test", CoreModuleManifest.AssemblyName);
            Assert.NotEmpty(CoreModuleManifest.AssemblyVersion);
            Assert.True(CoreModuleManifest.Contains("Alis.Core"));
            Assert.NotNull(CoreModuleManifest.FindVersion("Alis.Core"));
        }
    }
}
