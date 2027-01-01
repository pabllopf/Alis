// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:CoreModuleManifestGeneratorCoverageTest.cs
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
using Alis.Core.Generator;
using Xunit;

namespace Alis.Core.Test.Generator
{
    /// <summary>
    ///     Coverage tests for the generated core module manifest behavior.
    /// </summary>
    public class CoreModuleManifestGeneratorCoverageTest
    {
        /// <summary>
        ///     Verifies that the manifest exposes a sorted module list with populated names and versions.
        /// </summary>
        [Fact]
        public void CoreModuleManifest_ShouldExposeSortedModulesWithVersions()
        {
            Assert.NotNull(CoreModuleManifest.Modules);
            Assert.NotEmpty(CoreModuleManifest.Modules);
            for (int i = 0; i < CoreModuleManifest.Modules.Length; i++)
            {
                CoreModuleInfo module = CoreModuleManifest.Modules[i];
                Assert.False(string.IsNullOrEmpty(module.Name));
                Assert.False(string.IsNullOrEmpty(module.Version));
                if (i > 0)
                {
                    Assert.True(string.CompareOrdinal(CoreModuleManifest.Modules[i - 1].Name, module.Name) <= 0);
                }
            }
        }

        /// <summary>
        ///     Verifies Contains behavior for known, unknown, null and case-mismatched names.
        /// </summary>
        [Fact]
        public void CoreModuleManifest_Contains_ShouldRespectOrdinalMatching()
        {
            Assert.True(CoreModuleManifest.Contains("Alis.Core"));
            Assert.False(CoreModuleManifest.Contains("alis.core"));
            Assert.False(CoreModuleManifest.Contains("Alis.Missing"));
            Assert.False(CoreModuleManifest.Contains(null));
            Assert.False(CoreModuleManifest.Contains(string.Empty));
        }

        /// <summary>
        ///     Verifies FindVersion behavior for known, unknown, null and case-mismatched names.
        /// </summary>
        [Fact]
        public void CoreModuleManifest_FindVersion_ShouldReturnMatchingVersionOrNull()
        {
            string version = CoreModuleManifest.FindVersion("Alis.Core");
            Assert.NotNull(version);
            Assert.Equal(CoreModuleManifest.Modules[Array.FindIndex(CoreModuleManifest.Modules, module => module.Name == "Alis.Core")].Version, version);
            Assert.Null(CoreModuleManifest.FindVersion("alis.core"));
            Assert.Null(CoreModuleManifest.FindVersion("Alis.Missing"));
            Assert.Null(CoreModuleManifest.FindVersion(null));
            Assert.Null(CoreModuleManifest.FindVersion(string.Empty));
        }

        /// <summary>
        ///     Verifies that the generated module info struct stores constructor values.
        /// </summary>
        [Fact]
        public void CoreModuleInfo_ShouldStoreNameAndVersion()
        {
            CoreModuleInfo info = new CoreModuleInfo("Alis.Test", "1.2.3.4");

            Assert.Equal("Alis.Test", info.Name);
            Assert.Equal("1.2.3.4", info.Version);
        }

        /// <summary>
        ///     Verifies that the manifest assembly name matches the owning assembly.
        /// </summary>
        [Fact]
        public void CoreModuleManifest_ShouldExposeOwningAssemblyIdentity()
        {
            Assert.Equal("Alis.Core.Test", CoreModuleManifest.AssemblyName);
            Assert.True(Version.TryParse(CoreModuleManifest.AssemblyVersion, out Version version));
            Assert.NotNull(version);
        }
    }
}
