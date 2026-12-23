//  --------------------------------------------------------------------------
//  File:FrontEndCatalogTests.cs
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using Alis.Sample.Ancient.Wars.Sparta.Game.Core;
using Alis.Sample.Ancient.Wars.Sparta.Game.Localization;
using Alis.Sample.Ancient.Wars.Sparta.Game.Persistence;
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
            Assert.Equal("thermopylae", FrontEndCatalog.Campaigns[0].MissionId);
            Assert.Equal("persia", FrontEndCatalog.Campaigns[1].MissionId);
            Assert.Equal("egypt", FrontEndCatalog.Campaigns[2].MissionId);
            Assert.Equal(1, FrontEndCatalog.CampaignIndexForMission("persia"));
            Assert.Equal(2, FrontEndCatalog.CampaignIndexForMission("egypt"));
        }

        /// <summary>The custom map list exposes the nine documented maps, three special maps, debug testing grounds and cycles difficulties.</summary>
        [Fact]
        public void ShouldExposeNineMapsAndCycleDifficulty()
        {
            Assert.Equal(9, FrontEndCatalog.Maps.Length);
            Assert.Equal(8, FrontEndCatalog.Maps[0].Players);
            Assert.Equal(2, FrontEndCatalog.Maps[8].Players);
            Assert.Equal(3, FrontEndCatalog.SpecialMaps.Length);
            Assert.Equal(GameBuild.IsDebug ? 13 : 12, FrontEndCatalog.AllMaps.Length);
            Assert.Equal(GameBuild.IsDebug ? 13 : 12, FrontEndCatalog.MapCount);
            Assert.Equal(GameBuild.IsDebug ? 1 : 0, FrontEndCatalog.DebugMaps.Length);
            if (GameBuild.IsDebug)
            {
                Assert.Equal("testing_grounds", FrontEndCatalog.DebugMaps[0].MissionId);
                Assert.True(FrontEndCatalog.DebugMaps[0].IsDebugOnly);
                Assert.False(FrontEndCatalog.DebugMaps[0].IsSpecial);
                Assert.True(FrontEndCatalog.DebugMaps[0].IsUnlocked(new PlayerProfile()));
            }
            for (int i = 0; i < FrontEndCatalog.SpecialMaps.Length; i++)
            {
                CustomMapInfo special = FrontEndCatalog.SpecialMaps[i];
                Assert.True(special.IsSpecial);
                Assert.Equal(i, special.UnlockCampaign);
                Assert.False(special.IsUnlocked(new Alis.Sample.Ancient.Wars.Sparta.Game.Persistence.PlayerProfile()));
            }
            Assert.Equal("easy", FrontEndCatalog.CycleDifficulty("normal", -1));
            Assert.Equal("hard", FrontEndCatalog.CycleDifficulty("normal", 1));
            Assert.Equal("easy", FrontEndCatalog.CycleDifficulty("hard", 1));
            Assert.Equal(new[] { 0, 2, 1 }, FrontEndCatalog.FactionSelectOrder);
            Assert.Equal("faction.select.lacedaemonian", FrontEndCatalog.FactionSelectNameKey(0));
            Assert.Equal("faction.select.persian", FrontEndCatalog.FactionSelectNameKey(1));
            Assert.Equal("faction.select.egyptian", FrontEndCatalog.FactionSelectNameKey(2));
            Assert.Equal("faction.select.egyptian", FrontEndCatalog.FactionSelectNameKey(-1));
            Assert.Equal("ui_faction_lacedaemonian.bmp", FrontEndCatalog.FactionBannerArt(0));
            Assert.Equal("ui_faction_persian.bmp", FrontEndCatalog.FactionBannerArt(4));
            Assert.Equal("ui_faction_egyptian.bmp", FrontEndCatalog.FactionBannerArt(-1));
            Assert.False(string.IsNullOrEmpty(Loc.T("faction.select_title")));
            Assert.False(string.IsNullOrEmpty(Loc.T("faction.back")));
        }
    }
}
