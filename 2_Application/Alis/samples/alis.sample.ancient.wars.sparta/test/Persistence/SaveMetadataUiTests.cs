//  --------------------------------------------------------------------------
//  File:SaveMetadataUiTests.cs
//  Alis Sample RTS - tests for save names and custom skirmish opponent metadata
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.IO;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Missions;
using Alis.Sample.Ancient.Wars.Sparta.Game.Persistence;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;
using Alis.Sample.Ancient.Wars.Sparta.Test.Sim;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Persistence
{
    /// <summary>Tests named save slots and per-opponent skirmish factions in metadata.</summary>
    [Collection("SaveStoreEnvironment")]
    public class SaveMetadataUiTests
    {
        /// <summary>Save names and custom opponent factions survive a slot roundtrip.</summary>
        [Fact]
        public void ShouldPersistSaveNameAndOpponentFactions()
        {
            string dir = Path.Combine(Path.GetTempPath(), "alis_save_meta_" + Guid.NewGuid().ToString("N"));
            string previous = Environment.GetEnvironmentVariable("ALIS_RTS_SAVE_DIR");
            Environment.SetEnvironmentVariable("ALIS_RTS_SAVE_DIR", dir);
            try
            {
                GameDatabase db = TestWorld.Database();
                MissionDef mission = SkirmishBuilder.Build(db, "persia_plain", "lacedaemonians", "normal", 2, 0,
                    new[] { "egyptians", "persians" });
                Assert.Equal("egyptians", mission.Players[1].Faction);
                Assert.Equal("persians", mission.Players[2].Faction);
                Assert.Empty(db.ValidateMission(mission));
                SimWorld world = SimWorld.Create(db, mission, 9UL);
                TestWorld.Run(world, 2f);
                SaveMetadata metadata = new SaveMetadata
                {
                    MissionId = "skirmish",
                    SkirmishTemplate = "persia_plain",
                    SkirmishFaction = "lacedaemonians",
                    SkirmishDifficulty = "normal",
                    SkirmishOpponents = 2,
                    SkirmishOpenSlots = 0,
                    SkirmishOpponentFactions = "egyptians,persians",
                    Name = "Named Battle"
                };
                Assert.True(SaveStore.Save(1, world, metadata, out string error), error);
                SaveSlotInfo info = SaveStore.SlotInfo(1);
                Assert.True(info.Exists);
                Assert.Equal("Named Battle", info.Name);
                Assert.True(info.IsSkirmish);

                LoadedSave loaded = SaveStore.LoadSlot(1, db);
                Assert.NotNull(loaded);
                Assert.Equal("Named Battle", loaded.Metadata.Name);
                Assert.Equal("egyptians,persians", loaded.Metadata.SkirmishOpponentFactions);
                Assert.Equal("egyptians", loaded.World.Player(1).Faction);
                Assert.Equal("persians", loaded.World.Player(2).Faction);
            }
            finally
            {
                Environment.SetEnvironmentVariable("ALIS_RTS_SAVE_DIR", previous);
                try { if (Directory.Exists(dir)) Directory.Delete(dir, true); } catch (Exception) { }
            }
        }
    }
}
