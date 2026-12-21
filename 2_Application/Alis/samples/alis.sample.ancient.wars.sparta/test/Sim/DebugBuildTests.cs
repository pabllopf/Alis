//  --------------------------------------------------------------------------
//  File:DebugBuildTests.cs
//  Tests the Debug/Release build profile, unlock overrides and debug traces
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System.Collections.Generic;
using System.Linq;
using Alis.Sample.Ancient.Wars.Sparta.Game.Core;
using Alis.Sample.Ancient.Wars.Sparta.Game.Missions;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Sim
{
    /// <summary>Verifies compile-time debug unlocks/traces without changing Release progression.</summary>
    public class DebugBuildTests
    {
        /// <summary>Debug builds expose the unlock-all override while Release keeps sequential locks.</summary>
        [Fact]
        public void ShouldSupportUnlockAllMissionSelectableOverride()
        {
            List<MissionInfo> chain = MissionCatalog.MissionsForCampaign(0);
            List<string> completed = new List<string>();

            Assert.False(MissionCatalog.IsSelectable(false, completed, chain[1].Id));
            Assert.True(MissionCatalog.IsSelectable(false, completed, chain[0].Id));
            Assert.True(MissionCatalog.IsSelectable(true, completed, chain[1].Id));
            Assert.True(MissionCatalog.IsSelectable(true, completed, chain[3].Id));
            Assert.False(MissionCatalog.IsSelectable(true, completed, "unknown_mission"));

#if DEBUG
            Assert.True(GameBuild.IsDebug);
            Assert.True(GameBuild.UnlockAllContent);
#else
            Assert.False(GameBuild.IsDebug);
            Assert.False(GameBuild.UnlockAllContent);
#endif
        }

        /// <summary>Debug unlock helper grants all technologies and equipment once, applying passive tech bonuses.</summary>
        [Fact]
        public void ShouldUnlockAllTechnologiesAndEquipmentForTestingOnce()
        {
            SimWorld world = TestWorld.Create();
            PlayerState player = world.Player(0);
            int initialTechs = player.Techs.Count;
            int initialEquipment = player.AvailableEquipment.Count;
            Assert.True(initialTechs < world.Db.Techs.Count);
            Assert.True(initialEquipment < world.Db.Equipment.Count);

            int added = world.UnlockAllContentForTesting(player);
            float armor = player.ArmorBonus;
            float damage = player.DamageMultiplier;

            Assert.Equal(world.Db.Techs.Count, player.Techs.Count);
            Assert.Equal(world.Db.Equipment.Count, player.AvailableEquipment.Count);
            Assert.Equal(world.Db.Equipment.Count, player.CraftedEquipment.Count);
            Assert.Equal(world.Db.Techs.Sum(t => t.Effect == "armorBonus" ? t.EffectValue : 0f), player.ArmorBonus, 3);
            Assert.Equal(1f + world.Db.Techs.Sum(t => t.Effect == "damageMultiplier" ? t.EffectValue : 0f), player.DamageMultiplier, 3);
            Assert.True(added > 0);
            Assert.False(world.CanCraftEquipment(player, "war_axe"));

            int second = world.UnlockAllContentForTesting(player);
            Assert.Equal(0, second);
            Assert.Equal(armor, player.ArmorBonus, 3);
            Assert.Equal(damage, player.DamageMultiplier, 3);
        }

        /// <summary>Diagnostic traces are buffered and visible only in DEBUG builds.</summary>
        [Fact]
        public void ShouldExposeRecentDiagnosticTracesOnlyInDebugBuilds()
        {
            GameBuild.ClearRecentTraces();
            GameBuild.Trace("unit-test-trace");

#if DEBUG
            Assert.Equal("DEBUG", GameBuild.ModeLabel);
            Assert.Contains("unit-test-trace", GameBuild.RecentTraceText(4));
#else
            Assert.Equal("RELEASE", GameBuild.ModeLabel);
            Assert.Equal(string.Empty, GameBuild.RecentTraceText(4));
#endif
            GameBuild.ClearRecentTraces();
            Assert.Equal(string.Empty, GameBuild.RecentTraceText(4));
        }
    }
}
