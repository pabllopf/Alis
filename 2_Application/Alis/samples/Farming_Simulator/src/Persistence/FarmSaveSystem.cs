// --------------------------------------------------------------------------
//  File:FarmSaveSystem.cs
//  Alis: FARMING SIMULATOR - versioned save slots, settings and configuration using source-generated JSON
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.IO;
using System.Text;
using System.Text.Json;

namespace Alis.Sample.FarmingSimulator
{
    /// <summary>
    /// The farm slot info class
    /// </summary>
    public sealed class FarmSlotInfo
    {
        /// <summary>
        /// The slot
        /// </summary>
        public int Slot;
        /// <summary>
        /// The exists
        /// </summary>
        public bool Exists;
        /// <summary>
        /// The empty
        /// </summary>
        public string FarmName = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Mode = string.Empty;
        /// <summary>
        /// The day
        /// </summary>
        public int Day;
        /// <summary>
        /// The season
        /// </summary>
        public int Season;
        /// <summary>
        /// The year
        /// </summary>
        public int Year;
        /// <summary>
        /// The money
        /// </summary>
        public double Money;
        /// <summary>
        /// The level
        /// </summary>
        public int Level;
        /// <summary>
        /// The net worth
        /// </summary>
        public double NetWorth;
        /// <summary>
        /// The vehicles
        /// </summary>
        public int Vehicles;
        /// <summary>
        /// The animals
        /// </summary>
        public int Animals;
        /// <summary>
        /// The empty
        /// </summary>
        public string SavedAt = string.Empty;
    }

    /// <summary>
    /// The farm save system class
    /// </summary>
    public static class FarmSaveSystem
    {
        /// <summary>
        /// The options
        /// </summary>
        public static readonly JsonSerializerOptions JsonOptions = FarmJsonContext.Default.Options;
        /// <summary>
        /// The slot count
        /// </summary>
        public const int SlotCount = 3;

        /// <summary>
        /// Gets the default directory
        /// </summary>
        /// <returns>The string</returns>
        public static string GetDefaultDirectory()
        {
            string root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (string.IsNullOrWhiteSpace(root)) root = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            if (string.IsNullOrWhiteSpace(root)) root = Path.GetTempPath();
            return Path.Combine(root, "Alis", "FarmingSimulator");
        }

        /// <summary>
        /// Dirs the directory
        /// </summary>
        /// <param name="directory">The directory</param>
        /// <returns>The string</returns>
        private static string Dir(string directory) => string.IsNullOrWhiteSpace(directory) ? GetDefaultDirectory() : directory;
        /// <summary>
        /// Slots the path using the specified directory
        /// </summary>
        /// <param name="directory">The directory</param>
        /// <param name="slot">The slot</param>
        /// <returns>The string</returns>
        public static string SlotPath(string directory, int slot) => Path.Combine(Dir(directory), "slot" + Math.Max(1, Math.Min(SlotCount, slot)) + ".farmsave");
        /// <summary>
        /// Settingses the path using the specified directory
        /// </summary>
        /// <param name="directory">The directory</param>
        /// <returns>The string</returns>
        public static string SettingsPath(string directory) => Path.Combine(Dir(directory), "settings.json");
        /// <summary>
        /// Autoes the save path using the specified directory
        /// </summary>
        /// <param name="directory">The directory</param>
        /// <returns>The string</returns>
        public static string AutoSavePath(string directory) => Path.Combine(Dir(directory), "autosave.farmsave");

        /// <summary>
        /// Saves the world using the specified directory
        /// </summary>
        /// <param name="directory">The directory</param>
        /// <param name="slot">The slot</param>
        /// <param name="world">The world</param>
        /// <param name="error">The error</param>
        /// <returns>The bool</returns>
        public static bool SaveWorld(string directory, int slot, FarmWorld world, out string error) => SaveToFile(SlotPath(directory, slot), world, out error);

        /// <summary>
        /// Saves the auto using the specified directory
        /// </summary>
        /// <param name="directory">The directory</param>
        /// <param name="world">The world</param>
        /// <param name="error">The error</param>
        /// <returns>The bool</returns>
        public static bool SaveAuto(string directory, FarmWorld world, out string error) => SaveToFile(AutoSavePath(directory), world, out error);

        /// <summary>
        /// Saves the to file using the specified path
        /// </summary>
        /// <param name="path">The path</param>
        /// <param name="world">The world</param>
        /// <param name="error">The error</param>
        /// <returns>The bool</returns>
        private static bool SaveToFile(string path, FarmWorld world, out string error)
        {
            error = string.Empty;
            try
            {
                if (world == null) { error = "No game world to save."; return false; }
                world.Options = world.Options ?? new FarmOptions();
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                string json = JsonSerializer.Serialize(world, FarmJsonContext.Default.FarmWorld);
                string tmp = path + ".tmp";
                StringBuilder sb = new StringBuilder(json.Length + 96);
                sb.AppendLine(FarmConstants.SaveHeader).AppendLine(json).AppendLine(FarmConstants.SaveEnd);
                File.WriteAllText(tmp, sb.ToString(), new UTF8Encoding(false));
                if (File.Exists(path)) File.Delete(path);
                File.Move(tmp, path);
                return true;
            }
            catch (Exception ex) { error = "Save failed: " + ex.Message; return false; }
        }

        /// <summary>
        /// Loads the world using the specified directory
        /// </summary>
        /// <param name="directory">The directory</param>
        /// <param name="slot">The slot</param>
        /// <param name="error">The error</param>
        /// <returns>The farm world</returns>
        public static FarmWorld LoadWorld(string directory, int slot, out string error) => LoadFromFile(SlotPath(directory, slot), out error);
        /// <summary>
        /// Loads the auto using the specified directory
        /// </summary>
        /// <param name="directory">The directory</param>
        /// <param name="error">The error</param>
        /// <returns>The farm world</returns>
        public static FarmWorld LoadAuto(string directory, out string error) => LoadFromFile(AutoSavePath(directory), out error);

        /// <summary>
        /// Loads the from file using the specified path
        /// </summary>
        /// <param name="path">The path</param>
        /// <param name="error">The error</param>
        /// <returns>The farm world</returns>
        private static FarmWorld LoadFromFile(string path, out string error)
        {
            error = string.Empty;
            if (!File.Exists(path)) { error = "No save file found."; return null; }
            try
            {
                string[] lines = File.ReadAllLines(path, Encoding.UTF8);
                if (lines.Length < 3 || lines[0].Trim().Trim('\uFEFF') != FarmConstants.SaveHeader || lines[lines.Length - 1].Trim() != FarmConstants.SaveEnd)
                { error = "Save file is corrupted or truncated."; return null; }
                string payload = lines[1].Trim();
                if (payload.Length == 0) { error = "Save payload is empty."; return null; }
                FarmWorld world = JsonSerializer.Deserialize(payload, FarmJsonContext.Default.FarmWorld);
                if (world == null) { error = "Save data could not be read."; return null; }
                if (world.Options == null) world.Options = new FarmOptions();
                return world;
            }
            catch (Exception ex) { error = "Load failed: " + ex.Message; return null; }
        }

        /// <summary>
        /// Saves the settings using the specified directory
        /// </summary>
        /// <param name="directory">The directory</param>
        /// <param name="settings">The settings</param>
        /// <param name="error">The error</param>
        /// <returns>The bool</returns>
        public static bool SaveSettings(string directory, FarmSettings settings, out string error)
        {
            error = string.Empty;
            try
            {
                if (settings == null) settings = new FarmSettings();
                settings.Sanitize();
                Directory.CreateDirectory(Dir(directory));
                string path = SettingsPath(directory);
                string tmp = path + ".tmp";
                File.WriteAllText(tmp, JsonSerializer.Serialize(settings, FarmJsonContext.Default.FarmSettings), new UTF8Encoding(false));
                if (File.Exists(path)) File.Delete(path);
                File.Move(tmp, path);
                return true;
            }
            catch (Exception ex) { error = "Settings save failed: " + ex.Message; return false; }
        }

        /// <summary>
        /// Loads the settings using the specified directory
        /// </summary>
        /// <param name="directory">The directory</param>
        /// <param name="error">The error</param>
        /// <returns>The farm settings</returns>
        public static FarmSettings LoadSettings(string directory, out string error)
        {
            error = string.Empty;
            string path = SettingsPath(directory);
            if (!File.Exists(path)) return new FarmSettings();
            try
            {
                FarmSettings s = JsonSerializer.Deserialize(File.ReadAllText(path, Encoding.UTF8), FarmJsonContext.Default.FarmSettings);
                if (s == null) s = new FarmSettings();
                s.Sanitize();
                return s;
            }
            catch (Exception ex) { error = "Settings load failed: " + ex.Message; return new FarmSettings(); }
        }

        /// <summary>
        /// Deletes the slot using the specified directory
        /// </summary>
        /// <param name="directory">The directory</param>
        /// <param name="slot">The slot</param>
        public static void DeleteSlot(string directory, int slot)
        {
            try { string p = SlotPath(directory, slot); if (File.Exists(p)) File.Delete(p); } catch (Exception) { }
        }

        /// <summary>
        /// Lists the slots using the specified directory
        /// </summary>
        /// <param name="directory">The directory</param>
        /// <returns>The list</returns>
        public static FarmSlotInfo[] ListSlots(string directory)
        {
            FarmSlotInfo[] list = new FarmSlotInfo[SlotCount];
            for (int i = 0; i < SlotCount; i++)
            {
                FarmSlotInfo info = new FarmSlotInfo { Slot = i + 1 };
                string p = SlotPath(directory, i + 1);
                if (File.Exists(p))
                {
                    FarmWorld w = LoadWorld(directory, i + 1, out _);
                    if (w != null)
                    {
                        info.Exists = true; info.FarmName = w.FarmName; info.Mode = w.Mode.ToString(); info.Day = w.Time.Day;
                        info.Season = (int)w.Time.Season; info.Year = w.Time.Year; info.Money = w.Money; info.Level = w.FarmLevel;
                        info.Vehicles = w.Vehicles.Count; info.Animals = w.Animals.Count; info.NetWorth = w.NetWorth();
                        info.SavedAt = File.GetLastWriteTime(p).ToString("yyyy-MM-dd HH:mm");
                    }
                }
                list[i] = info;
            }
            return list;
        }
    }

    /// <summary>
    /// The farm configuration class
    /// </summary>
    public sealed class FarmConfiguration
    {
        /// <summary>
        /// The directory
        /// </summary>
        public readonly string Directory;
        /// <summary>
        /// The settings
        /// </summary>
        public FarmSettings Settings;
        /// <summary>
        /// The empty
        /// </summary>
        public string LastError = string.Empty;

        /// <summary>
        /// Initializes a new instance of the <see cref="FarmConfiguration"/> class
        /// </summary>
        /// <param name="directory">The directory</param>
        public FarmConfiguration(string directory = null)
        {
            Directory = string.IsNullOrWhiteSpace(directory) ? FarmSaveSystem.GetDefaultDirectory() : directory;
            Settings = FarmSaveSystem.LoadSettings(Directory, out string err);
            if (!string.IsNullOrEmpty(err)) LastError = err;
        }

        /// <summary>
        /// Saves the settings
        /// </summary>
        /// <returns>The ok</returns>
        public bool SaveSettings()
        {
            bool ok = FarmSaveSystem.SaveSettings(Directory, Settings, out string err);
            LastError = err; return ok;
        }
    }
}
