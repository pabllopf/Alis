// --------------------------------------------------------------------------
//  File:ProjectZSaveSystem.cs
//  Alis: PROJECT Z - versioned JSON-in-text saves, validation, settings, slots and atomic writes
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;

namespace Alis.Sample.ProjectZ
{
    public sealed class ProjectZSaveContainer
    {
        public string Format = ProjectZSaveSystem.Header;
        public int Version = ProjectZConstants.Version;
        public bool Autosave;
        public bool Dead;
        public string Slot = "slot1";
        public string PlayerName = "Alex";
        public string WorldName = "Willow Creek";
        public string ModeName = "Survival";
        public double TotalHours;
        public int Days = 1;
        public int CharacterGeneration = 1;
        public int SurvivalScore;
        public int ZombiesKilled;
        public int BuildingsDiscovered;
        public DateTime SavedUtc;
        public ProjectZRules Rules = new ProjectZRules();
        public WorldState World = new WorldState();
    }

    public sealed class ProjectZSaveMeta
    {
        public string Slot = string.Empty;
        public string PlayerName = string.Empty;
        public string WorldName = string.Empty;
        public string ModeName = string.Empty;
        public string Status = string.Empty;
        public double TotalHours;
        public int Days = 1;
        public int CharacterGeneration = 1;
        public int SurvivalScore;
        public int ZombiesKilled;
        public bool Autosave;
        public bool Dead;
        public bool Permadeath;
        public DateTime SavedUtc;
        public long FileBytes;
    }

    public sealed class ProjectZSettings
    {
        public bool MusicEnabled = true;
        public bool SfxEnabled = true;
        public int MusicVolume = 42;
        public int SfxVolume = 72;
        public bool ShowHints = true;
        public bool ShowMinimap = true;
        public bool ShowFps = false;
        public int AutosaveMinutes = 2;

        public void Sanitize()
        {
            MusicVolume = Math.Max(0, Math.Min(100, MusicVolume));
            SfxVolume = Math.Max(0, Math.Min(100, SfxVolume));
            AutosaveMinutes = Math.Max(0, Math.Min(30, AutosaveMinutes));
        }
    }

    public static class ProjectZSaveSystem
    {
        public const string Header = "PROJECTZ_SAVE_V1";
        public const string EndMarker = "END";
        public static readonly string[] Slots = { "slot1", "slot2", "slot3", "autosave" };
        public static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
        {
            IncludeFields = true, IgnoreReadOnlyProperties = true, WriteIndented = false, PropertyNameCaseInsensitive = true
        };

        public static string GetDefaultDirectory()
        {
            string root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (string.IsNullOrWhiteSpace(root)) root = Path.GetTempPath();
            return Path.Combine(root, "ProjectZ", "Saves");
        }

        public static string NormalizeSlot(string slot)
        {
            if (string.IsNullOrWhiteSpace(slot)) return "slot1";
            string clean = slot.Trim().ToLowerInvariant();
            if (clean != "slot1" && clean != "slot2" && clean != "slot3" && clean != "autosave") return "slot1";
            return clean;
        }

        public static string SlotPath(string directory, string slot)
        {
            if (string.IsNullOrWhiteSpace(directory)) directory = GetDefaultDirectory();
            return Path.Combine(directory, NormalizeSlot(slot) + ".pzsav");
        }

        public static string SettingsPath(string directory)
        {
            if (string.IsNullOrWhiteSpace(directory)) directory = GetDefaultDirectory();
            return Path.Combine(directory, "settings.json");
        }

        public static bool Save(string directory, string slot, ProjectZGame game, bool autosave, out string error)
        {
            error = string.Empty;
            if (game == null || game.World == null) { error = "No game to save."; return false; }
            if (!autosave && !game.World.Rules.ManualSaveAllowed)
            {
                error = "Permadeath disables manual saves. Only the autosave is kept.";
                return false;
            }
            try
            {
                string dir = string.IsNullOrWhiteSpace(directory) ? GetDefaultDirectory() : directory;
                Directory.CreateDirectory(dir);
                slot = NormalizeSlot(slot);
                ProjectZRunResult result = game.CreateResult();
                ProjectZSaveContainer container = new ProjectZSaveContainer
                {
                    Format = Header, Version = ProjectZConstants.Version, Autosave = autosave, Dead = result.Dead,
                    Slot = slot, PlayerName = result.CharacterName, WorldName = result.WorldName, ModeName = EnumNames.ModeName(result.Mode),
                    TotalHours = game.World.Time.TotalHours, Days = TimeSystem.Day(game.World), CharacterGeneration = game.World.CharacterGeneration,
                    SurvivalScore = result.SurvivalScore, ZombiesKilled = result.ZombiesKilled, BuildingsDiscovered = result.BuildingsDiscovered,
                    SavedUtc = DateTime.UtcNow, Rules = game.World.Rules, World = game.World
                };
                string json = JsonSerializer.Serialize(container, JsonOptions);
                string path = SlotPath(dir, slot);
                string temp = path + ".tmp";
                StringBuilder sb = new StringBuilder(json.Length + 64);
                sb.AppendLine(Header).AppendLine(json).AppendLine(EndMarker);
                File.WriteAllText(temp, sb.ToString(), new UTF8Encoding(false));
                if (File.Exists(path)) File.Delete(path);
                File.Move(temp, path);
                return true;
            }
            catch (Exception ex) { error = "Save failed: " + ex.Message; return false; }
        }

        public static ProjectZGame Load(string directory, string slot, out string error)
        {
            error = string.Empty;
            string path = SlotPath(string.IsNullOrWhiteSpace(directory) ? GetDefaultDirectory() : directory, slot);
            if (!File.Exists(path)) { error = "No save in that slot."; return null; }
            try
            {
                FileInfo info = new FileInfo(path);
                if (info.Length > 64L * 1024 * 1024) { error = "Load failed: save file is unreasonably large."; return null; }
                string[] lines = File.ReadAllLines(path, Encoding.UTF8);
                if (lines.Length < 3 || lines[0].Trim().Trim('\uFEFF') != Header) { error = "Load failed: unsupported or corrupted save header."; return null; }
                string end = lines[lines.Length - 1].Trim();
                if (end != EndMarker) { error = "Load failed: save is truncated (missing END marker)."; return null; }
                string json = lines[1].Trim();
                if (json.Length == 0) { error = "Load failed: empty save payload."; return null; }
                ProjectZSaveContainer container = JsonSerializer.Deserialize<ProjectZSaveContainer>(json, JsonOptions);
                if (container == null || container.World == null) { error = "Load failed: save payload is empty."; return null; }
                if (container.Version != ProjectZConstants.Version) { error = "Load failed: unsupported save version " + container.Version + "."; return null; }
                WorldState world = container.World;
                if (!ValidateWorld(world, out string validation)) { error = "Load failed: " + validation; return null; }
                return ProjectZGame.FromLoadedWorld(world, ProjectZGame.OptionsFromWorld(world));
            }
            catch (Exception ex) { error = "Load failed: " + ex.Message; return null; }
        }

        private static bool ValidateWorld(WorldState world, out string error)
        {
            error = string.Empty;
            if (world == null) { error = "Missing world."; return false; }
            if (world.Width != ProjectZConstants.WorldSize || world.Height != ProjectZConstants.WorldSize) { error = "Unexpected world dimensions."; return false; }
            if (world.Tiles == null || world.Tiles.Length != world.Width * world.Height) { error = "Tile array has the wrong length."; return false; }
            for (int i = 0; i < world.Tiles.Length; i++) if (world.Tiles[i] == null) { error = "Tile array contains a null cell."; return false; }
            if (world.Player == null) { error = "Missing player state."; return false; }
            if (double.IsNaN(world.Time.TotalHours) || double.IsInfinity(world.Time.TotalHours) || world.Time.TotalHours < 0.0) world.Time.TotalHours = 8.0;
            world.Rules = world.Rules ?? new ProjectZRules();
            world.Rng = world.Rng ?? new Rng(world.Seed);
            world.Buildings = world.Buildings ?? new List<Building>();
            world.Containers = world.Containers ?? new List<WorldContainer>();
            world.GroundItems = world.GroundItems ?? new List<GroundItem>();
            world.Zombies = world.Zombies ?? new List<Zombie>();
            world.Vehicles = world.Vehicles ?? new List<Vehicle>();
            world.Survivors = world.Survivors ?? new List<Survivor>();
            world.Corpses = world.Corpses ?? new List<Corpse>();
            world.Noises = world.Noises ?? new List<NoiseStimulus>();
            world.Events = world.Events ?? new List<WorldEvent>();
            world.Constructions = world.Constructions ?? new List<ConstructionRecord>();
            world.Weather = world.Weather ?? new WeatherState();
            world.Weather.Forecast = world.Weather.Forecast ?? new List<WeatherForecastEntry>();
            world.Utilities = world.Utilities ?? new UtilitiesState();
            world.Utilities.Generators = world.Utilities.Generators ?? new List<GeneratorState>();
            world.Utilities.Collectors = world.Utilities.Collectors ?? new List<WaterCollectorState>();
            world.Radio = world.Radio ?? new RadioState();
            world.Radio.Messages = world.Radio.Messages ?? new List<RadioMessage>();
            world.Radio.DeliveredBroadcasts = world.Radio.DeliveredBroadcasts ?? new List<string>();
            world.ActiveAction = world.ActiveAction ?? new PendingAction();
            world.ReadBookIds = world.ReadBookIds ?? new List<string>();
            if (world.ChunkExplored == null || world.ChunkExplored.Length != 64) world.ChunkExplored = new bool[64];
            for (int i = 0; i < world.Containers.Count; i++) world.Containers[i].Items = world.Containers[i].Items ?? new List<ItemStack>();
            for (int i = 0; i < world.Vehicles.Count; i++)
            {
                Vehicle v = world.Vehicles[i];
                v.Cargo = v.Cargo ?? new List<ItemStack>();
                if (v.TireHealth == null || v.TireHealth.Length != 4) v.TireHealth = new[] { 50f, 50f, 50f, 50f };
                v.Occupied = false; v.EngineOn = false; v.Speed = 0f;
            }
            if (world.Player.IsInVehicle) { world.Player.IsInVehicle = false; world.Player.VehicleId = -1; }
            world.Player.Survival = world.Player.Survival ?? new SurvivalState();
            world.Player.Inventory = world.Player.Inventory ?? new Inventory();
            world.Player.Inventory.Items = world.Player.Inventory.Items ?? new List<ItemStack>();
            world.Player.Equipment = world.Player.Equipment ?? new Equipment();
            world.Player.Skills = world.Player.Skills ?? new SkillSet();
            if (world.Player.Skills.Levels == null || world.Player.Skills.Levels.Length != 14) world.Player.Skills.Levels = new int[14];
            if (world.Player.Skills.Xp == null || world.Player.Skills.Xp.Length != 14) world.Player.Skills.Xp = new float[14];
            world.Player.EnsureBody();
            return true;
        }

        public static ProjectZSaveMeta ReadMeta(string directory, string slot)
        {
            string path = SlotPath(string.IsNullOrWhiteSpace(directory) ? GetDefaultDirectory() : directory, slot);
            if (!File.Exists(path)) return null;
            try
            {
                string[] lines = File.ReadAllLines(path, Encoding.UTF8);
                if (lines.Length < 3 || lines[0].Trim().Trim('\uFEFF') != Header || lines[lines.Length - 1].Trim() != EndMarker) return null;
                ProjectZSaveContainer container = JsonSerializer.Deserialize<ProjectZSaveContainer>(lines[1].Trim(), JsonOptions);
                if (container == null) return null;
                return new ProjectZSaveMeta
                {
                    Slot = NormalizeSlot(slot), PlayerName = container.PlayerName, WorldName = container.WorldName, ModeName = container.ModeName,
                    TotalHours = container.TotalHours, Days = container.Days, CharacterGeneration = container.CharacterGeneration,
                    SurvivalScore = container.SurvivalScore, ZombiesKilled = container.ZombiesKilled, Autosave = container.Autosave,
                    Dead = container.Dead, Permadeath = container.Rules != null && (container.Rules.Permadeath || container.Rules.Mode == GameMode.Permadeath),
                    SavedUtc = container.SavedUtc, FileBytes = new FileInfo(path).Length,
                    Status = container.Dead ? "DEAD" : container.Autosave ? "AUTOSAVE" : "ACTIVE"
                };
            }
            catch (Exception) { return null; }
        }

        public static List<ProjectZSaveMeta> ListSlots(string directory)
        {
            List<ProjectZSaveMeta> list = new List<ProjectZSaveMeta>();
            for (int i = 0; i < Slots.Length; i++)
            {
                ProjectZSaveMeta meta = ReadMeta(directory, Slots[i]);
                if (meta != null) list.Add(meta);
            }
            return list;
        }

        public static bool DeleteSlot(string directory, string slot)
        {
            try
            {
                string path = SlotPath(string.IsNullOrWhiteSpace(directory) ? GetDefaultDirectory() : directory, slot);
                if (File.Exists(path)) File.Delete(path);
                return true;
            }
            catch (Exception) { return false; }
        }

        public static ProjectZSettings LoadSettings(string directory, out string error)
        {
            error = string.Empty;
            string path = SettingsPath(directory);
            if (!File.Exists(path)) return new ProjectZSettings();
            try
            {
                ProjectZSettings settings = JsonSerializer.Deserialize<ProjectZSettings>(File.ReadAllText(path, Encoding.UTF8), JsonOptions);
                if (settings == null) return new ProjectZSettings();
                settings.Sanitize();
                return settings;
            }
            catch (Exception ex) { error = "Settings load failed: " + ex.Message; return new ProjectZSettings(); }
        }

        public static bool SaveSettings(string directory, ProjectZSettings settings, out string error)
        {
            error = string.Empty;
            try
            {
                settings = settings ?? new ProjectZSettings(); settings.Sanitize();
                string dir = string.IsNullOrWhiteSpace(directory) ? GetDefaultDirectory() : directory;
                Directory.CreateDirectory(dir);
                File.WriteAllText(SettingsPath(dir), JsonSerializer.Serialize(settings, JsonOptions), new UTF8Encoding(false));
                return true;
            }
            catch (Exception ex) { error = "Settings save failed: " + ex.Message; return false; }
        }
    }

    /// <summary>Runtime configuration facade: save directory, persisted settings and slot helpers shared by the director and tests.</summary>
    public sealed class ProjectZConfiguration
    {
        public readonly string Directory;
        public ProjectZSettings Settings;
        public string LastError = string.Empty;
        public bool LastRunNewBest;

        public ProjectZConfiguration(string directory = null)
        {
            Directory = string.IsNullOrWhiteSpace(directory) ? ProjectZSaveSystem.GetDefaultDirectory() : directory;
            Settings = ProjectZSaveSystem.LoadSettings(Directory, out string error);
            if (!string.IsNullOrEmpty(error)) LastError = error;
        }

        public bool SaveSettings()
        {
            bool ok = ProjectZSaveSystem.SaveSettings(Directory, Settings, out string error);
            LastError = error;
            return ok;
        }

        public bool SaveGame(string slot, ProjectZGame game, bool autosave, out string error)
        {
            return ProjectZSaveSystem.Save(Directory, slot, game, autosave, out error);
        }

        public ProjectZGame LoadGame(string slot, out string error) => ProjectZSaveSystem.Load(Directory, slot, out error);

        public List<ProjectZSaveMeta> ListSlots() => ProjectZSaveSystem.ListSlots(Directory);
        public bool DeleteSlot(string slot) => ProjectZSaveSystem.DeleteSlot(Directory, slot);
        public bool HasAnySave => ProjectZSaveSystem.ListSlots(Directory).Count > 0;
    }
}
