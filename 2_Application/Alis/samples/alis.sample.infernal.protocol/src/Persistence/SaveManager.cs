// --------------------------------------------------------------------------
//  File: SaveManager.cs
//  Alis: INFERNAL PROTOCOL - versioned plain-text checkpoints, slots, progress and corruption guards
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Alis.Sample.InfernalProtocol
{
    /// <summary>
    /// The checkpoint data class
    /// </summary>
    public sealed class CheckpointData
    {
        /// <summary>
        /// The level index
        /// </summary>
        public int LevelIndex;
        /// <summary>
        /// The normal
        /// </summary>
        public Difficulty Difficulty = Difficulty.Normal;
        /// <summary>
        /// The player
        /// </summary>
        public float PlayerX;
        /// <summary>
        /// The player
        /// </summary>
        public float PlayerY;
        /// <summary>
        /// The player
        /// </summary>
        public float PlayerZ;
        /// <summary>
        /// The yaw
        /// </summary>
        public float Yaw;
        /// <summary>
        /// The pitch
        /// </summary>
        public float Pitch;
        /// <summary>
        /// The health
        /// </summary>
        public float Health;
        /// <summary>
        /// The armor
        /// </summary>
        public float Armor;
        /// <summary>
        /// The ammo
        /// </summary>
        public float Ammo;
        /// <summary>
        /// The fuel
        /// </summary>
        public float Fuel;
        /// <summary>
        /// The grenades
        /// </summary>
        public int Grenades;
        /// <summary>
        /// The max health
        /// </summary>
        public float MaxHealth = GameConfig.MaxHealth;
        /// <summary>
        /// The max armor
        /// </summary>
        public float MaxArmor = GameConfig.MaxArmor;
        /// <summary>
        /// The max ammo
        /// </summary>
        public float MaxAmmo = GameConfig.MaxAmmo;
        /// <summary>
        /// The max fuel
        /// </summary>
        public float MaxFuel = GameConfig.MaxFuel;
        /// <summary>
        /// The combat shotgun
        /// </summary>
        public WeaponId CurrentWeapon = WeaponId.CombatShotgun;
        /// <summary>
        /// The combat shotgun
        /// </summary>
        public WeaponId PreviousWeapon = WeaponId.CombatShotgun;
        /// <summary>
        /// The weapon count
        /// </summary>
        public int[] Magazines = new int[GameConfig.WeaponCount];
        /// <summary>
        /// The weapon count
        /// </summary>
        public bool[] UnlockedWeapons = new bool[GameConfig.WeaponCount];
        /// <summary>
        /// The weapon count
        /// </summary>
        public bool[] UnlockedMods = new bool[GameConfig.WeaponCount * 2];
        /// <summary>
        /// The weapon count
        /// </summary>
        public int[] ActiveMods = new int[GameConfig.WeaponCount];
        /// <summary>
        /// The skills
        /// </summary>
        public bool[] Skills = new bool[8];
        /// <summary>
        /// The arenas completed
        /// </summary>
        public bool[] ArenasCompleted = new bool[3];
        /// <summary>
        /// The kills
        /// </summary>
        public int Kills;
        /// <summary>
        /// The boss kills
        /// </summary>
        public int BossKills;
        /// <summary>
        /// The shots
        /// </summary>
        public int Shots;
        /// <summary>
        /// The hits
        /// </summary>
        public int Hits;
        /// <summary>
        /// The weak points
        /// </summary>
        public int WeakPoints;
        /// <summary>
        /// The staggers
        /// </summary>
        public int Staggers;
        /// <summary>
        /// The glory kills
        /// </summary>
        public int GloryKills;
        /// <summary>
        /// The chainsaw kills
        /// </summary>
        public int ChainsawKills;
        /// <summary>
        /// The waves
        /// </summary>
        public int Waves;
        /// <summary>
        /// The summons
        /// </summary>
        public int Summons;
        /// <summary>
        /// The secrets
        /// </summary>
        public int Secrets;
        /// <summary>
        /// The deaths
        /// </summary>
        public int Deaths;
        /// <summary>
        /// The damage dealt
        /// </summary>
        public float DamageDealt;
        /// <summary>
        /// The damage taken
        /// </summary>
        public float DamageTaken;
        /// <summary>
        /// The armor from flame
        /// </summary>
        public float ArmorFromFlame;
        /// <summary>
        /// The time seconds
        /// </summary>
        public float TimeSeconds;
        /// <summary>
        /// The score
        /// </summary>
        public float Score;
        /// <summary>
        /// The empty
        /// </summary>
        public string Objective = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string DateLabel = string.Empty;
    }

    /// <summary>
    /// The save summary class
    /// </summary>
    public sealed class SaveSummary
    {
        /// <summary>
        /// The exists
        /// </summary>
        public bool Exists;
        /// <summary>
        /// The level index
        /// </summary>
        public int LevelIndex;
        /// <summary>
        /// The kills
        /// </summary>
        public int Kills;
        /// <summary>
        /// The secrets
        /// </summary>
        public int Secrets;
        /// <summary>
        /// The time seconds
        /// </summary>
        public float TimeSeconds;
        /// <summary>
        /// The score
        /// </summary>
        public float Score;
        /// <summary>
        /// The empty
        /// </summary>
        public string DateLabel = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Objective = string.Empty;
    }

    /// <summary>
    /// The save manager class
    /// </summary>
    public sealed class SaveManager
    {
        /// <summary>
        /// The save header
        /// </summary>
        public const string SaveHeader = "INFERNAL_PROTOCOL_SAVE_V1";
        /// <summary>
        /// The progress header
        /// </summary>
        public const string ProgressHeader = "INFERNAL_PROTOCOL_PROGRESS_V1";
        /// <summary>
        /// The max slot
        /// </summary>
        public const int MaxSlot = 3;
        /// <summary>
        /// The invariant culture
        /// </summary>
        private static readonly CultureInfo Ci = CultureInfo.InvariantCulture;
        /// <summary>
        /// The directory
        /// </summary>
        private string _directory;

        /// <summary>
        /// Initializes a new instance of the <see cref="SaveManager"/> class
        /// </summary>
        /// <param name="directory">The directory</param>
        public SaveManager(string directory = null)
        {
            _directory = string.IsNullOrWhiteSpace(directory) ? BuildDefaultDirectory() : directory;
        }

        /// <summary>
        /// Gets or sets the value of the save directory
        /// </summary>
        public string SaveDirectory
        {
            get => _directory;
            set => _directory = string.IsNullOrWhiteSpace(value) ? BuildDefaultDirectory() : value;
        }

        /// <summary>
        /// Gets the value of the checkpoint path
        /// </summary>
        public string CheckpointPath => Path.Combine(_directory, "checkpoint.txt");
        /// <summary>
        /// Gets the value of the progress path
        /// </summary>
        public string ProgressPath => Path.Combine(_directory, "progress.txt");
        /// <summary>
        /// Slots the path using the specified slot
        /// </summary>
        /// <param name="slot">The slot</param>
        /// <returns>The string</returns>
        public string SlotPath(int slot)
        {
            int safe = GameConfig.ClampInt(slot, 1, MaxSlot);
            return Path.Combine(_directory, "slot" + safe + ".txt");
        }

        /// <summary>
        /// Gets the value of the has checkpoint
        /// </summary>
        public bool HasCheckpoint => File.Exists(CheckpointPath);

        /// <summary>
        /// Saves the checkpoint using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <returns>The bool</returns>
        public bool SaveCheckpoint(InfernalGame game)
        {
            if (game == null) return false;
            return WriteFile(CheckpointPath, SerializeCheckpoint(game));
        }

        /// <summary>
        /// Loads the checkpoint using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <returns>The bool</returns>
        public bool LoadCheckpoint(InfernalGame game)
        {
            if (game == null) return false;
            string text = ReadFile(CheckpointPath);
            if (string.IsNullOrEmpty(text)) return false;
            return DeserializeCheckpoint(game, text);
        }

        /// <summary>
        /// Saves the slot using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="slot">The slot</param>
        /// <returns>The bool</returns>
        public bool SaveSlot(InfernalGame game, int slot)
        {
            if (game == null) return false;
            return WriteFile(SlotPath(slot), SerializeCheckpoint(game));
        }

        /// <summary>
        /// Loads the slot using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="slot">The slot</param>
        /// <returns>The bool</returns>
        public bool LoadSlot(InfernalGame game, int slot)
        {
            if (game == null) return false;
            string text = ReadFile(SlotPath(slot));
            return !string.IsNullOrEmpty(text) && DeserializeCheckpoint(game, text);
        }

        /// <summary>
        /// Reads the slot text using the specified slot
        /// </summary>
        /// <param name="slot">The slot</param>
        /// <returns>The string</returns>
        public string ReadSlotText(int slot) => ReadFile(SlotPath(slot));
        /// <summary>
        /// Deletes the slot using the specified slot
        /// </summary>
        /// <param name="slot">The slot</param>
        /// <returns>The bool</returns>
        public bool DeleteSlot(int slot)
        {
            try
            {
                if (File.Exists(SlotPath(slot))) File.Delete(SlotPath(slot));
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>
        /// Hases the slot using the specified slot
        /// </summary>
        /// <param name="slot">The slot</param>
        /// <returns>The bool</returns>
        public bool HasSlot(int slot) => File.Exists(SlotPath(slot));

        /// <summary>
        /// Saves the progress using the specified progress
        /// </summary>
        /// <param name="progress">The progress</param>
        /// <returns>The bool</returns>
        public bool SaveProgress(CampaignProgress progress)
        {
            if (progress == null) return false;
            return WriteFile(ProgressPath, SerializeProgress(progress));
        }

        /// <summary>
        /// Loads the progress using the specified progress
        /// </summary>
        /// <param name="progress">The progress</param>
        /// <returns>The bool</returns>
        public bool LoadProgress(CampaignProgress progress)
        {
            if (progress == null) return false;
            string text = ReadFile(ProgressPath);
            if (string.IsNullOrEmpty(text)) return false;
            return DeserializeProgress(progress, text);
        }

        /// <summary>
        /// Reads the summary using the specified text
        /// </summary>
        /// <param name="text">The text</param>
        /// <returns>The summary</returns>
        public SaveSummary ReadSummary(string text)
        {
            SaveSummary summary = new SaveSummary();
            if (string.IsNullOrWhiteSpace(text)) return summary;
            string[] lines = text.Replace("\r\n", "\n").Split('\n');
            if (lines.Length == 0 || lines[0].Trim() != SaveHeader) return summary;
            summary.Exists = true;
            Dictionary<string, string> scalars = ParseScalars(lines);
            summary.LevelIndex = ParseInt(scalars, "level", 0);
            summary.Kills = ParseInt(scalars, "kills", 0);
            summary.Secrets = ParseInt(scalars, "secrets", 0);
            summary.TimeSeconds = ParseFloat(scalars, "time", 0f);
            summary.Score = ParseFloat(scalars, "score", 0f);
            summary.Objective = scalars.TryGetValue("objective", out string ob) ? ob : string.Empty;
            summary.DateLabel = scalars.TryGetValue("date", out string dt) ? dt : string.Empty;
            return summary;
        }

        /// <summary>
        /// Gets the slot summary using the specified slot
        /// </summary>
        /// <param name="slot">The slot</param>
        /// <returns>The save summary</returns>
        public SaveSummary GetSlotSummary(int slot) => ReadSummary(ReadSlotText(slot));
        /// <summary>
        /// Gets the checkpoint summary
        /// </summary>
        /// <returns>The save summary</returns>
        public SaveSummary GetCheckpointSummary() => ReadSummary(ReadFile(CheckpointPath));

        /// <summary>
        /// Serializes the checkpoint using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <returns>The string</returns>
        public static string SerializeCheckpoint(InfernalGame game)
        {
            StringBuilder sb = new StringBuilder(4096);
            sb.AppendLine(SaveHeader);
            sb.AppendLine("level=" + game.CurrentLevelIndex);
            sb.AppendLine("difficulty=" + game.Settings.Difficulty);
            sb.AppendLine("px=" + game.Player.Position.X.ToString("R", Ci));
            sb.AppendLine("py=" + game.Player.Position.Y.ToString("R", Ci));
            sb.AppendLine("pz=" + game.Player.Z.ToString("R", Ci));
            sb.AppendLine("yaw=" + game.Player.Yaw.ToString("R", Ci));
            sb.AppendLine("pitch=" + game.Player.Pitch.ToString("R", Ci));
            sb.AppendLine("health=" + game.Resources.Health.ToString("R", Ci));
            sb.AppendLine("armor=" + game.Resources.Armor.ToString("R", Ci));
            sb.AppendLine("ammo=" + game.Resources.Ammo.ToString("R", Ci));
            sb.AppendLine("fuel=" + game.Resources.Fuel.ToString("R", Ci));
            sb.AppendLine("grenades=" + game.Resources.Grenades);
            sb.AppendLine("max_health=" + game.Resources.MaxHealth.ToString("R", Ci));
            sb.AppendLine("max_armor=" + game.Resources.MaxArmor.ToString("R", Ci));
            sb.AppendLine("max_ammo=" + game.Resources.MaxAmmo.ToString("R", Ci));
            sb.AppendLine("max_fuel=" + game.Resources.MaxFuel.ToString("R", Ci));
            sb.AppendLine("weapon=" + game.Weapons.Current);
            sb.AppendLine("previous_weapon=" + game.Weapons.Previous);
            StringBuilder mags = new StringBuilder();
            for (int i = 0; i < GameConfig.WeaponCount; i++)
            {
                if (i > 0) mags.Append(',');
                mags.Append(game.Weapons.Runtime((WeaponId)i).MagazineAmmo);
            }
            sb.AppendLine("magazines=" + mags);
            game.Resources.ExportUnlocks(out bool[] weapons, out bool[] mods, out int[] activeMods, out bool[] skills);
            sb.AppendLine("unlocked_weapons=" + JoinBools(weapons));
            sb.AppendLine("unlocked_mods=" + JoinBools(mods));
            sb.AppendLine("active_mods=" + JoinInts(activeMods));
            sb.AppendLine("skills=" + JoinBools(skills));
            StringBuilder arenas = new StringBuilder();
            for (int i = 0; i < 3; i++)
            {
                if (i > 0) arenas.Append(',');
                bool completed = game.Level != null && i < game.Level.Arenas.Count && game.Level.Arenas[i].Completed;
                arenas.Append(completed ? '1' : '0');
            }
            sb.AppendLine("arenas=" + arenas);
            sb.AppendLine("kills=" + game.Statistics.Kills);
            sb.AppendLine("boss_kills=" + game.Statistics.BossKills);
            sb.AppendLine("shots=" + game.Statistics.ShotsFired);
            sb.AppendLine("hits=" + game.Statistics.ShotsHit);
            sb.AppendLine("weak=" + game.Statistics.WeakPointHits);
            sb.AppendLine("staggers=" + game.Statistics.Staggers);
            sb.AppendLine("glory=" + game.Statistics.GloryKills);
            sb.AppendLine("chainsaw=" + game.Statistics.ChainsawKills);
            sb.AppendLine("waves=" + game.Statistics.WavesCleared);
            sb.AppendLine("summons=" + game.Statistics.Summons);
            sb.AppendLine("secrets=" + game.Statistics.SecretsFound);
            sb.AppendLine("deaths=" + game.Statistics.Deaths);
            sb.AppendLine("damage_dealt=" + game.Statistics.DamageDealt.ToString("R", Ci));
            sb.AppendLine("damage_taken=" + game.Statistics.DamageTaken.ToString("R", Ci));
            sb.AppendLine("armor_from_flame=" + game.Statistics.ArmorFromFlame.ToString("R", Ci));
            sb.AppendLine("time=" + game.Statistics.TimeSeconds.ToString("R", Ci));
            sb.AppendLine("score=" + game.Statistics.Score.ToString("R", Ci));
            sb.AppendLine("objective=" + (game.ObjectiveText ?? string.Empty).Replace("\n", " "));
            sb.AppendLine("date=" + DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm", Ci));
            return sb.ToString();
        }

        /// <summary>
        /// Deserializes the checkpoint using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="text">The text</param>
        /// <returns>The bool</returns>
        public static bool DeserializeCheckpoint(InfernalGame game, string text)
        {
            if (game == null || string.IsNullOrWhiteSpace(text)) return false;
            string[] lines = text.Replace("\r\n", "\n").Split('\n');
            if (lines.Length < 4 || lines[0].Trim() != SaveHeader) return false;
            Dictionary<string, string> s = ParseScalars(lines);
            CheckpointData data = new CheckpointData();
            data.LevelIndex = ParseInt(s, "level", -1);
            if (data.LevelIndex < 0 || data.LevelIndex >= GameConfig.LevelCount) return false;
            if (!s.TryGetValue("px", out _) || !s.TryGetValue("py", out _)) return false;
            data.Difficulty = ParseDifficulty(s, "difficulty");
            data.PlayerX = ParseFloat(s, "px", 0f);
            data.PlayerY = ParseFloat(s, "py", 0f);
            data.PlayerZ = ParseFloat(s, "pz", 0f);
            data.Yaw = ParseFloat(s, "yaw", 0f);
            data.Pitch = ParseFloat(s, "pitch", 0f);
            data.Health = ParseFloat(s, "health", GameConfig.MaxHealth);
            data.Armor = ParseFloat(s, "armor", 0f);
            data.Ammo = ParseFloat(s, "ammo", 96f);
            data.Fuel = ParseFloat(s, "fuel", 60f);
            data.Grenades = ParseInt(s, "grenades", 3);
            data.MaxHealth = ParseFloat(s, "max_health", GameConfig.MaxHealth);
            data.MaxArmor = ParseFloat(s, "max_armor", GameConfig.MaxArmor);
            data.MaxAmmo = ParseFloat(s, "max_ammo", GameConfig.MaxAmmo);
            data.MaxFuel = ParseFloat(s, "max_fuel", GameConfig.MaxFuel);
            string weaponText = s.TryGetValue("weapon", out string w) ? w : WeaponId.CombatShotgun.ToString();
            if (!Enum.TryParse(weaponText, out data.CurrentWeapon)) data.CurrentWeapon = WeaponId.CombatShotgun;
            string prevText = s.TryGetValue("previous_weapon", out string pw) ? pw : data.CurrentWeapon.ToString();
            if (!Enum.TryParse(prevText, out data.PreviousWeapon)) data.PreviousWeapon = data.CurrentWeapon;
            ParseIntList(s, "magazines", data.Magazines);
            ParseBoolList(s, "unlocked_weapons", data.UnlockedWeapons);
            ParseBoolList(s, "unlocked_mods", data.UnlockedMods);
            ParseIntList(s, "active_mods", data.ActiveMods);
            ParseBoolList(s, "skills", data.Skills);
            ParseBoolList(s, "arenas", data.ArenasCompleted);
            data.Kills = ParseInt(s, "kills", 0);
            data.BossKills = ParseInt(s, "boss_kills", 0);
            data.Shots = ParseInt(s, "shots", 0);
            data.Hits = ParseInt(s, "hits", 0);
            data.WeakPoints = ParseInt(s, "weak", 0);
            data.Staggers = ParseInt(s, "staggers", 0);
            data.GloryKills = ParseInt(s, "glory", 0);
            data.ChainsawKills = ParseInt(s, "chainsaw", 0);
            data.Waves = ParseInt(s, "waves", 0);
            data.Summons = ParseInt(s, "summons", 0);
            data.Secrets = ParseInt(s, "secrets", 0);
            data.Deaths = ParseInt(s, "deaths", 0);
            data.DamageDealt = ParseFloat(s, "damage_dealt", 0f);
            data.DamageTaken = ParseFloat(s, "damage_taken", 0f);
            data.ArmorFromFlame = ParseFloat(s, "armor_from_flame", 0f);
            data.TimeSeconds = ParseFloat(s, "time", 0f);
            data.Score = ParseFloat(s, "score", 0f);
            data.Objective = s.TryGetValue("objective", out string obj) ? obj : string.Empty;
            data.DateLabel = s.TryGetValue("date", out string dt) ? dt : string.Empty;
            game.ApplyCheckpoint(data);
            return true;
        }

        /// <summary>
        /// Serializes the progress using the specified progress
        /// </summary>
        /// <param name="progress">The progress</param>
        /// <returns>The string</returns>
        public static string SerializeProgress(CampaignProgress progress)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine(ProgressHeader);
            sb.AppendLine("completed=" + JoinBools(progress.Completed));
            sb.AppendLine("best_times=" + JoinFloats(progress.BestTime));
            sb.AppendLine("best_scores=" + JoinFloats(progress.BestScore));
            return sb.ToString();
        }

        /// <summary>
        /// Deserializes the progress using the specified progress
        /// </summary>
        /// <param name="progress">The progress</param>
        /// <param name="text">The text</param>
        /// <returns>The bool</returns>
        public static bool DeserializeProgress(CampaignProgress progress, string text)
        {
            if (progress == null || string.IsNullOrWhiteSpace(text)) return false;
            string[] lines = text.Replace("\r\n", "\n").Split('\n');
            if (lines.Length < 2 || lines[0].Trim() != ProgressHeader) return false;
            Dictionary<string, string> s = ParseScalars(lines);
            ParseBoolList(s, "completed", progress.Completed);
            ParseFloatList(s, "best_times", progress.BestTime);
            ParseFloatList(s, "best_scores", progress.BestScore);
            return true;
        }

        /// <summary>
        /// Writes the file using the specified path
        /// </summary>
        /// <param name="path">The path</param>
        /// <param name="text">The text</param>
        /// <returns>The bool</returns>
        private bool WriteFile(string path, string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            try
            {
                Directory.CreateDirectory(_directory);
                File.WriteAllText(path, text);
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>
        /// Reads the file using the specified path
        /// </summary>
        /// <param name="path">The path</param>
        /// <returns>The string</returns>
        private static string ReadFile(string path)
        {
            try { return File.Exists(path) ? File.ReadAllText(path) : null; }
            catch (Exception) { return null; }
        }

        /// <summary>
        /// Parses the scalars using the specified lines
        /// </summary>
        /// <param name="lines">The lines</param>
        /// <returns>The result</returns>
        private static Dictionary<string, string> ParseScalars(string[] lines)
        {
            Dictionary<string, string> result = new Dictionary<string, string>(StringComparer.Ordinal);
            for (int i = 1; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.Length == 0) continue;
                int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                result[line.Substring(0, eq)] = line.Substring(eq + 1);
            }
            return result;
        }

        /// <summary>
        /// Joins the bools using the specified values
        /// </summary>
        /// <param name="values">The values</param>
        /// <returns>The string</returns>
        private static string JoinBools(bool[] values)
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < values.Length; i++) { if (i > 0) sb.Append(','); sb.Append(values[i] ? '1' : '0'); }
            return sb.ToString();
        }

        /// <summary>
        /// Joins the ints using the specified values
        /// </summary>
        /// <param name="values">The values</param>
        /// <returns>The string</returns>
        private static string JoinInts(int[] values)
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < values.Length; i++) { if (i > 0) sb.Append(','); sb.Append(values[i]); }
            return sb.ToString();
        }

        /// <summary>
        /// Joins the floats using the specified values
        /// </summary>
        /// <param name="values">The values</param>
        /// <returns>The string</returns>
        private static string JoinFloats(float[] values)
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < values.Length; i++) { if (i > 0) sb.Append(','); sb.Append(values[i].ToString("R", Ci)); }
            return sb.ToString();
        }

        /// <summary>
        /// Parses the int using the specified s
        /// </summary>
        /// <param name="s">The </param>
        /// <param name="key">The key</param>
        /// <param name="fallback">The fallback</param>
        /// <returns>The int</returns>
        private static int ParseInt(Dictionary<string, string> s, string key, int fallback)
        {
            return s.TryGetValue(key, out string v) && int.TryParse(v, NumberStyles.Integer, Ci, out int r) ? r : fallback;
        }

        /// <summary>
        /// Parses the float using the specified s
        /// </summary>
        /// <param name="s">The </param>
        /// <param name="key">The key</param>
        /// <param name="fallback">The fallback</param>
        /// <returns>The float</returns>
        private static float ParseFloat(Dictionary<string, string> s, string key, float fallback)
        {
            return s.TryGetValue(key, out string v) && float.TryParse(v, NumberStyles.Float, Ci, out float r) ? r : fallback;
        }

        /// <summary>
        /// Parses the difficulty using the specified s
        /// </summary>
        /// <param name="s">The </param>
        /// <param name="key">The key</param>
        /// <returns>The difficulty</returns>
        private static Difficulty ParseDifficulty(Dictionary<string, string> s, string key)
        {
            return s.TryGetValue(key, out string v) && Enum.TryParse(v, out Difficulty d) ? d : Difficulty.Normal;
        }

        /// <summary>
        /// Parses the int list using the specified s
        /// </summary>
        /// <param name="s">The </param>
        /// <param name="key">The key</param>
        /// <param name="target">The target</param>
        private static void ParseIntList(Dictionary<string, string> s, string key, int[] target)
        {
            if (!s.TryGetValue(key, out string value)) return;
            string[] parts = value.Split(',');
            for (int i = 0; i < parts.Length && i < target.Length; i++) int.TryParse(parts[i], NumberStyles.Integer, Ci, out target[i]);
        }

        /// <summary>
        /// Parses the bool list using the specified s
        /// </summary>
        /// <param name="s">The </param>
        /// <param name="key">The key</param>
        /// <param name="target">The target</param>
        private static void ParseBoolList(Dictionary<string, string> s, string key, bool[] target)
        {
            if (!s.TryGetValue(key, out string value)) return;
            string[] parts = value.Split(',');
            for (int i = 0; i < parts.Length && i < target.Length; i++) target[i] = parts[i].Trim() == "1" || parts[i].Trim().Equals("true", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Parses the float list using the specified s
        /// </summary>
        /// <param name="s">The </param>
        /// <param name="key">The key</param>
        /// <param name="target">The target</param>
        private static void ParseFloatList(Dictionary<string, string> s, string key, float[] target)
        {
            if (!s.TryGetValue(key, out string value)) return;
            string[] parts = value.Split(',');
            for (int i = 0; i < parts.Length && i < target.Length; i++) float.TryParse(parts[i], NumberStyles.Float, Ci, out target[i]);
        }

        /// <summary>
        /// Builds the default directory
        /// </summary>
        /// <returns>The string</returns>
        private static string BuildDefaultDirectory()
        {
            string root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (string.IsNullOrEmpty(root)) root = AppContext.BaseDirectory;
            return Path.Combine(root, "Alis", "infernal-protocol");
        }
    }
}
