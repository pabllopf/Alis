// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:AgentProfileBranchCoverageTests.cs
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
using Xunit;

namespace Alis.Extension.Ai.Agent.Test
{
    /// <summary>
    ///     The agent profile branch coverage tests class
    /// </summary>
    public class AgentProfileBranchCoverageTests
    {
        /// <summary>
        ///     Tests that mode normalization and profile normalization handle null inputs
        /// </summary>
        [Fact]
        public void ModesAndProfile_WithNullInputs_FallBackToDefaults()
        {
            Assert.Equal(AgentModes.Build, AgentModes.Normalize(null));
            Assert.Equal("assistant", AgentProfile.NormalizeId(null));
            Assert.Equal("agent-1-a_b-c", AgentProfile.NormalizeId("Agent.1 A_B-C!"));

            AgentProfile profile = new AgentProfile
            {
                Id = null,
                Name = null,
                Description = null,
                SystemPrompt = null,
                Mode = null
            };
            profile.Normalize();

            Assert.Equal("assistant", profile.Id);
            Assert.Equal("assistant", profile.Name);
            Assert.Equal(string.Empty, profile.Description);
            Assert.Equal(string.Empty, profile.SystemPrompt);
            Assert.Equal(AgentModes.Build, profile.Mode);
        }

        /// <summary>
        ///     Tests that merge lets later custom profiles override earlier custom profiles
        /// </summary>
        [Fact]
        public void CatalogMerge_CustomDuplicate_OverridesWithoutDuplicatingOrder()
        {
            List<AgentProfile> merged = AgentProfileCatalog.Merge(new[]
            {
                new AgentProfile {Id = "custom", Name = "First"},
                new AgentProfile {Id = "custom", Name = "Second"}
            });

            AgentProfile custom = Assert.Single(merged, profile => profile.Id == "custom");
            Assert.Equal("Second", custom.Name);
        }

        /// <summary>
        ///     Tests that find returns a clone of a matching profile and skips null entries
        /// </summary>
        [Fact]
        public void CatalogFind_WithNullEntriesAndMatch_ReturnsClone()
        {
            List<AgentProfile> profiles = new List<AgentProfile>
            {
                null,
                new AgentProfile {Id = "custom", Name = "Custom"}
            };

            AgentProfile found = AgentProfileCatalog.Find(profiles, "custom");

            Assert.Equal("custom", found.Id);
            Assert.NotSame(profiles[1], found);
        }

        /// <summary>
        ///     Tests that sanitize custom skips null entries and preserves order
        /// </summary>
        [Fact]
        public void CatalogSanitizeCustom_WithNullEntries_SkipsNulls()
        {
            List<AgentProfile> sanitized = AgentProfileCatalog.SanitizeCustom(new AgentProfile[]
            {
                null,
                new AgentProfile {Id = "custom", Name = "Custom", BuiltIn = true}
            });

            AgentProfile custom = Assert.Single(sanitized);
            Assert.False(custom.BuiltIn);
        }

        /// <summary>
        ///     Tests that quick prompt constructor normalizes null text
        /// </summary>
        [Fact]
        public void QuickPrompt_WithNullValues_UsesEmptyStrings()
        {
            AgentQuickPrompt prompt = new AgentQuickPrompt(null, null);

            Assert.Equal(string.Empty, prompt.Title);
            Assert.Equal(string.Empty, prompt.Prompt);
        }
    }
}
