//  --------------------------------------------------------------------------
//  File:FrontEndCatalogTests.cs
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using Alis.Sample.Ancient.Wars.Sparta.Game.Presentation;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Presentation
{
    /// <summary>Tests the front-end campaign, map and difficulty catalogue.</summary>
    public class FrontEndCatalogTests
    {
        /// <summary>The three campaigns map to the three playable missions in order.</summary>
        [Fact]
        public void ShouldMapEachCampaignToItsMission()
        {
            Assert.Equal(3, FrontEndCatalog.Campaigns.Length);
            Assert.Equal("termopilas", FrontEndCatalog.Campaigns[0].MissionId);
            Assert.Equal("persia", FrontEndCatalog.Campaigns[1].MissionId);
            Assert.Equal("egipto", FrontEndCatalog.Campaigns[2].MissionId);
            Assert.Equal(1, FrontEndCatalog.CampaignIndexForMission("persia"));
            Assert.Equal(2, FrontEndCatalog.CampaignIndexForMission("egipto"));
        }

        /// <summary>The custom map list exposes the nine documented maps and cycles difficulties.</summary>
        [Fact]
        public void ShouldExposeNineMapsAndCycleDifficulty()
        {
            Assert.Equal(9, FrontEndCatalog.Maps.Length);
            Assert.Equal(8, FrontEndCatalog.Maps[0].Players);
            Assert.Equal(2, FrontEndCatalog.Maps[8].Players);
            Assert.Equal("easy", FrontEndCatalog.CycleDifficulty("normal", -1));
            Assert.Equal("hard", FrontEndCatalog.CycleDifficulty("normal", 1));
            Assert.Equal("easy", FrontEndCatalog.CycleDifficulty("hard", 1));
        }
    }
}
