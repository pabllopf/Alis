//  --------------------------------------------------------------------------
//  File:PersistenceEdgeTests.cs
//  Alis Sample RTS - edge-case tests for desktop storage, profiles and save slots
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.IO;
using System.Linq;
using Alis.Sample.Ancient.Wars.Sparta.Game.Core;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Persistence;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;
using Alis.Sample.Ancient.Wars.Sparta.Game.Missions;
using Alis.Sample.Ancient.Wars.Sparta.Test.Sim;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Persistence
{
    /// <summary>Exercises persistence fallbacks, cache invalidation, save metadata and environment overrides.</summary>
    [Collection("SaveStoreEnvironment")]
    public class PersistenceEdgeTests
    {
        /// <summary>
        /// Temps the directory using the specified prefix
        /// </summary>
        /// <param name="prefix">The prefix</param>
        /// <returns>The string</returns>
        private static string TempDirectory(string prefix)
        {
            return Path.Combine(Path.GetTempPath(), prefix + "_" + Guid.NewGuid().ToString("N"));
        }

        /// <summary>
        /// Adds the save directory using the specified directory
        /// </summary>
        /// <param name="directory">The directory</param>
        /// <param name="action">The action</param>
        private static void WithSaveDirectory(string directory, Action action)
        {
            string previous = Environment.GetEnvironmentVariable("ALIS_RTS_SAVE_DIR");
            Environment.SetEnvironmentVariable("ALIS_RTS_SAVE_DIR", directory);
            try
            {
                action();
            }
            finally
            {
                Environment.SetEnvironmentVariable("ALIS_RTS_SAVE_DIR", previous);
                try { if (Directory.Exists(directory)) Directory.Delete(directory, true); } catch (Exception) { }
            }
        }

        /// <summary>Desktop persistent storage handles invalid/missing operations and wildcard patterns safely.</summary>
        [Fact]
        public void PersistentStorage_ShouldHandleEdgeOperationsAndWildcardPatterns()
        {
            string folder = TempDirectory("alis_storage_edges");
            string first = Path.Combine(folder, "profile_alpha.json");
            string second = Path.Combine(folder, "profile_beta.json");
            string third = Path.Combine(folder, "other.txt");
            try
            {
                Assert.False(PersistentStorage.IsBrowser);
                Assert.False(PersistentStorage.DirectoryExists(folder));
                PersistentStorage.CreateDirectory(string.Empty);
                PersistentStorage.CreateDirectory(null);

                PersistentStorage.CreateDirectory(folder);
                PersistentStorage.WriteAllText(first, "one");
                PersistentStorage.WriteAllText(second, "two");
                PersistentStorage.WriteAllText(third, "three");

                Assert.Equal(3, PersistentStorage.GetLength(first));
                Assert.True(PersistentStorage.GetLastWriteTimeUtc(first) > DateTime.MinValue);
                Assert.Equal(2, PersistentStorage.GetFiles(folder, "profile_*.json").Length);
                Assert.Single(PersistentStorage.GetFiles(folder, "PROFILE_ALPHA.JSON"));
                Assert.Equal(2, PersistentStorage.GetFiles(folder, "*.json").Length);
                Assert.Equal(3, PersistentStorage.GetFiles(folder, "*").Length);
                Assert.Equal(3, PersistentStorage.GetFiles(folder, null).Length);
                Assert.Empty(PersistentStorage.GetFiles(folder, "missing*.json"));

                PersistentStorage.DeleteFile(first);
                PersistentStorage.DeleteFile(first);
                PersistentStorage.DeleteFile(null);
                Assert.False(PersistentStorage.FileExists(first));
                Assert.ThrowsAny<IOException>(() => PersistentStorage.ReadAllText(first));
                Assert.ThrowsAny<IOException>(() => PersistentStorage.GetLength(first));
            }
            finally
            {
                try { if (Directory.Exists(folder)) Directory.Delete(folder, true); } catch (Exception) { }
            }
        }

        /// <summary>ProfileStore fallbacks handle missing names, explicit defaults and environment overrides.</summary>
        [Fact]
        public void ProfileStore_ShouldHandleEasyFallbackCases()
        {
            string previous = Environment.GetEnvironmentVariable("ALIS_RTS_PROFILE");
            string directory = TempDirectory("alis_profile_edges");
            string path = Path.Combine(directory, "profile.json");
            try
            {
                Environment.SetEnvironmentVariable("ALIS_RTS_PROFILE", path);
                try
                {
                    Assert.Equal(path, ProfileStore.DefaultPath());
                }
                finally
                {
                    Environment.SetEnvironmentVariable("ALIS_RTS_PROFILE", null);
                }

                ProfileStore.Save(null, path);
                ProfileStore.Save(new PlayerProfile { ProfileName = "   " }, path);
                PlayerProfile loaded = ProfileStore.Load(path);
                Assert.Equal("Player", loaded.ProfileName);
                Assert.False(ProfileStore.DeleteProfile("Player", path));
                Assert.False(ProfileStore.DeleteProfile("", path));
                Assert.Null(ProfileStore.SelectProfile("Nobody", path));

                PlayerProfile created = ProfileStore.CreateProfile("ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789", path);
                Assert.Equal(20, created.ProfileName.Length);
                Assert.Equal("ABCDEFGHIJKLMNOPQRST", created.ProfileName);
                Assert.Contains(created.ProfileName, ProfileStore.ListProfiles(path));
                PlayerProfile again = ProfileStore.CreateProfile(created.ProfileName, path);
                Assert.Equal(created.ProfileName, again.ProfileName);
                Assert.Equal(2, ProfileStore.ListProfiles(path).Count);
            }
            finally
            {
                Environment.SetEnvironmentVariable("ALIS_RTS_PROFILE", previous);
                try { if (Directory.Exists(directory)) Directory.Delete(directory, true); } catch (Exception) { }
            }
        }

        /// <summary>Save directory override, slot naming and the first-free-slot scan behave deterministically.</summary>
        [Fact]
        public void SaveStore_ShouldLocateSlotsAndFindFirstFreeSlot()
        {
            string dir = TempDirectory("alis_saves_slots");
            WithSaveDirectory(dir, () =>
            {
                Assert.Equal(dir, SaveStore.SavesDirectory());
                Assert.EndsWith("slot1.json", SaveStore.SlotPath(1));
                Assert.EndsWith("slot6.json", SaveStore.SlotPath(6));
                Assert.Equal(1, SaveStore.FirstEmptyOrFirstSlot());
                Assert.False(SaveStore.SlotInfo(1).Exists);

                for (int slot = 1; slot <= 6; slot++)
                {
                    string json = "{\"Version\":1,\"Metadata\":{\"MissionId\":\"persia\",\"WorldTime\":12.5,\"SimHash\":\"ABC\",\"Name\":\"Slot " + slot + "\"},\"State\":{}}";
                    PersistentStorage.CreateDirectory(Path.GetDirectoryName(SaveStore.SlotPath(slot)));
                    File.WriteAllText(SaveStore.SlotPath(slot), json);
                    SaveSlotInfo info = SaveStore.SlotInfo(slot);
                    Assert.True(info.Exists);
                    Assert.Equal(slot, info.Slot);
                    Assert.Equal("persia", info.MissionId);
                    Assert.Equal(12.5f, info.WorldTime, 3);
                    Assert.Equal("ABC", info.SimHash);
                    Assert.Equal("Slot " + slot, info.Name);
                }

                Assert.Equal(1, SaveStore.FirstEmptyOrFirstSlot());
                Assert.True(SaveStore.DeleteSlot(1));
                Assert.Equal(1, SaveStore.FirstEmptyOrFirstSlot());
                Assert.True(SaveStore.DeleteSlot(1));
                Assert.Equal(1, SaveStore.FirstEmptyOrFirstSlot());
            });
        }

        /// <summary>Slot metadata cache refreshes after rewrites and tolerates corrupt or minimal files.</summary>
        [Fact]
        public void SaveStore_ShouldInvalidateMetadataCacheAndRejectCorruptSlots()
        {
            string dir = TempDirectory("alis_saves_cache");
            WithSaveDirectory(dir, () =>
            {
                PersistentStorage.CreateDirectory(dir);
                string path = SaveStore.SlotPath(2);
                File.WriteAllText(path, "{\"Version\":1,\"Metadata\":{\"MissionId\":\"thermopylae\",\"Name\":\"A\"},\"State\":{}}");
                SaveSlotInfo first = SaveStore.SlotInfo(2);
                Assert.Equal("A", first.Name);
                Assert.False(first.IsSkirmish);

                File.WriteAllText(path, "{\"Version\":1,\"Metadata\":{\"MissionId\":\"skirmish\",\"SkirmishTemplate\":\"persia_plain\",\"Name\":\"Longer name\"},\"State\":{}}");
                SaveSlotInfo second = SaveStore.SlotInfo(2);
                Assert.Equal("Longer name", second.Name);
                Assert.True(second.IsSkirmish);

                File.WriteAllText(path, "{ corrupt !!");
                Assert.False(SaveStore.SlotInfo(2).Exists);

                File.WriteAllText(path, "{\"Version\":1}");
                SaveSlotInfo defaults = SaveStore.SlotInfo(2);
                Assert.True(defaults.Exists);
                Assert.Equal("thermopylae", defaults.MissionId);
                Assert.Equal(string.Empty, defaults.Name);
            });
        }

        /// <summary>Saving rejects null inputs and writes complete metadata while loading rejects bad versions/corrupt files.</summary>
        [Fact]
        public void SaveStore_ShouldRejectInvalidInputsAndHandleVersionErrors()
        {
            string dir = TempDirectory("alis_saves_invalid");
            WithSaveDirectory(dir, () =>
            {
                GameDatabase db = TestWorld.Database();
                SimWorld world = TestWorld.Create();
                Assert.False(SaveStore.Save(1, null, new SaveMetadata(), out string error));
                Assert.Equal("Nothing to save.", error);
                Assert.False(SaveStore.Save(1, world, null, out error));
                Assert.Equal("Nothing to save.", error);

                SaveMetadata metadata = new SaveMetadata { MissionId = "test", Name = "Named" };
                string json = SaveStore.SaveToJson(world, metadata, out string hash);
                Assert.Equal(SaveFormat.Version, metadata.Version);
                Assert.Equal(world.Time, metadata.WorldTime, 3);
                Assert.Equal(hash, metadata.SimHash);
                Assert.True(DateTime.TryParse(metadata.SavedAt, out _));
                Assert.Equal(hash, SimHash.ComputeHex(world));

                PersistentStorage.CreateDirectory(dir);
                File.WriteAllText(SaveStore.SlotPath(3), "{\"Version\":99,\"Metadata\":{},\"State\":{}}");
                Assert.Null(SaveStore.LoadSlot(3, db));
                File.WriteAllText(SaveStore.SlotPath(3), "not json");
                Assert.Null(SaveStore.LoadSlot(3, db));
                File.WriteAllText(SaveStore.SlotPath(3), "{\"Version\":1,\"Metadata\":{\"MissionId\":\"unknown\"},\"State\":{}}");
                Assert.NotNull(SaveStore.LoadSlot(3, db));
                Assert.Equal("thermopylae", SaveStore.LoadSlot(3, db).Mission.Id);
            });
        }

        /// <summary>Skirmish metadata with explicit opponent factions rebuilds the right set of AI players.</summary>
        [Fact]
        public void SaveStore_ShouldRebuildSkirmishWithOpponentFactionMetadata()
        {
            string dir = TempDirectory("alis_saves_skirmish");
            WithSaveDirectory(dir, () =>
            {
                GameDatabase db = TestWorld.Database();
                MissionDef mission = SkirmishBuilder.Build(db, "persia_plain", "lacedaemonians", "hard", 2, 1,
                    new[] { "persians", "egyptians" }, 0, new[] { 0, 0 });
                SimWorld world = SimWorld.Create(db, mission, 33UL);
                TestWorld.Run(world, 2f);
                SaveMetadata metadata = new SaveMetadata
                {
                    MissionId = "skirmish",
                    SkirmishTemplate = "persia_plain",
                    SkirmishFaction = "lacedaemonians",
                    SkirmishDifficulty = "hard",
                    SkirmishOpponents = 2,
                    SkirmishOpenSlots = 1,
                    SkirmishOpponentFactions = "persians,egyptians"
                };
                Assert.True(SaveStore.Save(4, world, metadata, out string error), error);
                LoadedSave loaded = SaveStore.LoadSlot(4, db);
                Assert.NotNull(loaded);
                Assert.Equal("persians", loaded.World.Player(1).Faction);
                Assert.Equal("egyptians", loaded.World.Player(2).Faction);
                Assert.Equal("lacedaemonians", loaded.World.Player(3).Faction);
                Assert.Equal(2, loaded.World.Ais.Count);
                Assert.Equal(SimHash.ComputeHex(world), SimHash.ComputeHex(loaded.World));
            });
        }

        /// <summary>Loading standalone JSON supports an explicit mission override for custom test maps.</summary>
        [Fact]
        public void SaveStore_ShouldLoadWithMissionOverrideAndDefaultMetadata()
        {
            GameDatabase db = TestWorld.Database();
            MissionDef flat = TestWorld.FlatMission(20, 14);
            MissionDef original = TestWorld.FlatMission(20, 14);
            SimWorld world = SimWorld.Create(db, original, 11UL);
            SaveMetadata metadata = new SaveMetadata { MissionId = "custom_test" };
            string json = SaveStore.SaveToJson(world, metadata, out string hash);
            SimWorld loaded = SaveStore.LoadFromJson(json, db, out SaveMetadata read, flat);
            Assert.Equal("custom_test", read.MissionId);
            Assert.Equal("test", loaded.MissionDef.Id);
            Assert.Equal(hash, SimHash.ComputeHex(loaded));
            Assert.Empty(db.ValidateMission(loaded.MissionDef));

            SaveMetadata minimal = new SaveMetadata();
            string minimalJson = SaveStore.SaveToJson(world, minimal, out _);
            Assert.Contains("\"SkirmishDifficulty\":\"normal\"", minimalJson);
            Assert.Contains("\"Version\":1", minimalJson);
        }
    }
}
