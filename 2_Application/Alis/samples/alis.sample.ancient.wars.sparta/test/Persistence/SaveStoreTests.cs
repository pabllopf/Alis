//  --------------------------------------------------------------------------
//  File:SaveStoreTests.cs
//  F5-01 versioned save/load roundtrip with identical SimHash and evolution
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.IO;
using System.Linq;
using Alis.Sample.Ancient.Wars.Sparta.Game.Core;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Localization;
using Alis.Sample.Ancient.Wars.Sparta.Game.Missions;
using Alis.Sample.Ancient.Wars.Sparta.Game.Persistence;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;
using Alis.Sample.Ancient.Wars.Sparta.Test.Sim;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Persistence
{
    /// <summary>Verifies deterministic full-state save and load.</summary>
    [Collection("SaveStoreEnvironment")]
    public class SaveStoreTests
    {
        /// <summary>A running mission saved mid-battle restores the same SimHash and evolves identically.</summary>
        [Fact]
        public void ShouldRestoreExactHashAndSameEvolutionAfterLoad()
        {
            GameDatabase db = TestWorld.Database();
            MissionDef mission = GameDatabase.LoadMission("thermopylae");
            SimWorld world = SimWorld.Create(db, mission, 987654UL);
            TestWorld.Run(world, 18f);

            SaveMetadata metadata = new SaveMetadata { MissionId = "thermopylae" };
            string json = SaveStore.SaveToJson(world, metadata, out string hash);
            SimWorld loaded = SaveStore.LoadFromJson(json, db, out SaveMetadata readMetadata);

            Assert.Equal(1, readMetadata.Version);
            Assert.Equal("thermopylae", readMetadata.MissionId);
            Assert.Equal(hash, SimHash.ComputeHex(loaded));
            Assert.Equal(world.Tick, loaded.Tick);
            Assert.Equal(world.Units.Count, loaded.Units.Count);
            Assert.Equal(world.Buildings.Count, loaded.Buildings.Count);
            Assert.Equal(world.Player(0).Gold, loaded.Player(0).Gold);

            for (int i = 0; i < 240; i++)
            {
                world.Step();
                loaded.Step();
                if (i == 59 || i == 179 || i == 239)
                {
                    Assert.Equal(SimHash.ComputeHex(world), SimHash.ComputeHex(loaded));
                }
            }

            Assert.Equal(SimHash.ComputeHex(world), SimHash.ComputeHex(loaded));
        }

        /// <summary>Skirmish battles with multiple AIs survive slot persistence and keep their mission settings.</summary>
        [Fact]
        public void ShouldSaveAndLoadSkirmishSlotWithMultipleAi()
        {
            string dir = Path.Combine(Path.GetTempPath(), "alis_save_test_" + Guid.NewGuid().ToString("N"));
            string previous = Environment.GetEnvironmentVariable("ALIS_RTS_SAVE_DIR");
            Environment.SetEnvironmentVariable("ALIS_RTS_SAVE_DIR", dir);
            try
            {
                GameDatabase db = TestWorld.Database();
                MissionDef mission = SkirmishBuilder.Build(db, "persia_plain", "egyptians", "hard", 2, 1);
                SimWorld world = SimWorld.Create(db, mission, 44UL);
                TestWorld.Run(world, 9f);
                SaveMetadata metadata = new SaveMetadata
                {
                    MissionId = "skirmish",
                    SkirmishTemplate = "persia_plain",
                    SkirmishFaction = "egyptians",
                    SkirmishDifficulty = "hard",
                    SkirmishOpponents = 2,
                    SkirmishOpenSlots = 1
                };

                Assert.True(SaveStore.Save(2, world, metadata, out string error), error);
                SaveSlotInfo info = SaveStore.SlotInfo(2);
                Assert.True(info.Exists);
                Assert.True(info.IsSkirmish);
                Assert.Equal("skirmish", info.MissionId);
                Assert.Equal(world.Time, info.WorldTime, 2);

                LoadedSave loaded = SaveStore.LoadSlot(2, db);
                Assert.NotNull(loaded);
                Assert.True(loaded.Metadata.IsSkirmish);
                Assert.Equal("persia_plain", loaded.Metadata.SkirmishTemplate);
                Assert.Equal(2, loaded.Metadata.SkirmishOpponents);
                Assert.Equal(4, loaded.World.Players.Count);
                Assert.Equal(2, loaded.World.Ais.Count);
                Assert.Equal(SimHash.ComputeHex(world), SimHash.ComputeHex(loaded.World));

                TestWorld.Run(world, 4f);
                TestWorld.Run(loaded.World, 4f);
                Assert.Equal(SimHash.ComputeHex(world), SimHash.ComputeHex(loaded.World));

                Assert.True(SaveStore.DeleteSlot(2));
                Assert.False(SaveStore.SlotInfo(2).Exists);
                Assert.Null(SaveStore.LoadSlot(2, db));
            }
            finally
            {
                Environment.SetEnvironmentVariable("ALIS_RTS_SAVE_DIR", previous);
                try { if (Directory.Exists(dir)) Directory.Delete(dir, true); } catch (Exception) { }
            }
        }

        /// <summary>Teams, learned skill bonuses and active healing camps survive a full save/load roundtrip.</summary>
        [Fact]
        public void ShouldPersistTeamsSkillsAndHealingZonesAcrossSave()
        {
            GameDatabase db = TestWorld.Database();
            MissionDef mission = TestWorld.FlatMission(40, 30);
            mission.Players[0].Team = 1;
            mission.Players[1].Team = 1;
            mission.Players.Add(new PlayerDef
            {
                Id = 2,
                Name = new LocalizedText("Egyptians", "Egipcios", "Égyptiens"),
                Faction = "egyptians",
                Human = false,
                Team = 2,
                Gold = 500,
                Wood = 500,
                Food = 500
            });
            SimWorld world = SimWorld.Create(db, mission, 77UL);
            world.Player(0).Gold = 1000;
            world.Player(0).Wood = 1000;
            world.Player(0).Food = 1000;
            Unit hero = TestWorld.AddUnit(world, "leonidas", 0, 20.5f, 10.5f);
            world.GrantHeroXp(hero, 2000f);
            foreach (string skillId in new[] { "spartan_standard", "wide_cry", "bronze_will" })
            {
                world.Enqueue(new ChooseHeroSkillCommand { PlayerId = 0, UnitId = hero.Id, SkillId = skillId });
                world.Step();
            }

            Unit healer = TestWorld.AddUnit(world, "healer", 0, 24.5f, 10.5f);
            Unit ally = TestWorld.AddUnit(world, "hoplite", 0, 25.5f, 10.5f);
            healer.Stance = Stance.Passive;
            ally.Stance = Stance.Passive;
            ally.Hp = 30f;
            world.Enqueue(new UseAbilityCommand { PlayerId = 0, UnitId = healer.Id });
            world.Step();
            Assert.Single(world.HealingZones);

            string json = SaveStore.SaveToJson(world, new SaveMetadata { MissionId = "test" }, out string hash);
            SimWorld loaded = SaveStore.LoadFromJson(json, db, out _);

            Assert.Equal(hash, SimHash.ComputeHex(loaded));
            Assert.Equal(1, loaded.Player(0).Team);
            Assert.Equal(1, loaded.Player(1).Team);
            Assert.Equal(2, loaded.Player(2).Team);
            Unit loadedHero = loaded.Units.Single(u => u.DefId == "leonidas");
            Assert.Contains("spartan_standard", loadedHero.LearnedHeroSkills);
            Assert.Equal(hero.SkillAbilityPowerBonus, loadedHero.SkillAbilityPowerBonus, 3);
            Assert.Equal(hero.SkillAbilityRadiusBonus, loadedHero.SkillAbilityRadiusBonus, 3);
            Assert.Equal(hero.SkillArmorBonus, loadedHero.SkillArmorBonus, 3);
            Assert.Single(loaded.HealingZones);
            Assert.Equal(world.HealingZones[0].TimeLeft, loaded.HealingZones[0].TimeLeft, 3);
        }

        /// <summary>Malformed or unknown saves fail safely without throwing.</summary>
        [Fact]
        public void ShouldRejectUnknownVersionSafely()
        {
            GameDatabase db = TestWorld.Database();
            Assert.Throws<GameDataException>(() => SaveStore.LoadFromJson("{\"Version\":99,\"Metadata\":{},\"State\":{}}", db, out _));
            string dir = Path.Combine(Path.GetTempPath(), "alis_bad_save_" + Guid.NewGuid().ToString("N"));
            string previous = Environment.GetEnvironmentVariable("ALIS_RTS_SAVE_DIR");
            Environment.SetEnvironmentVariable("ALIS_RTS_SAVE_DIR", dir);
            try
            {
                Directory.CreateDirectory(dir);
                File.WriteAllText(SaveStore.SlotPath(1), "not json");
                Assert.False(SaveStore.SlotInfo(1).Exists);
                Assert.Null(SaveStore.LoadSlot(1, db));
            }
            finally
            {
                Environment.SetEnvironmentVariable("ALIS_RTS_SAVE_DIR", previous);
                try { if (Directory.Exists(dir)) Directory.Delete(dir, true); } catch (Exception) { }
            }
        }
    }
}
