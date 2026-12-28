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
    public sealed class CheckpointData
    {
        public int LevelIndex;
        public Difficulty Difficulty = Difficulty.Normal;
        public float PlayerX;
        public float PlayerY;
        public float PlayerZ;
        public float Yaw;
        public float Pitch;
        public float Health;
        public float Armor;
        public float Ammo;
        public float Fuel;
        public int Grenades;
        public float MaxHealth = GameConfig.MaxHealth;
        public float MaxArmor = GameConfig.MaxArmor;
        public float MaxAmmo = GameConfig.MaxAmmo;
        public float MaxFuel = GameConfig.MaxFuel;
        public WeaponId CurrentWeapon = WeaponId.CombatShotgun;
        public WeaponId PreviousWeapon = WeaponId.CombatShotgun;
        public int[] Magazines = new int[GameConfig.WeaponCount];
        public bool[] UnlockedWeapons = new bool[GameConfig.WeaponCount];
        public bool[] UnlockedMods = new bool[GameConfig.WeaponCount * 2];
        public int[] ActiveMods = new int[GameConfig.WeaponCount];
        public bool[] Skills = new bool[8];
        public bool[] ArenasCompleted = new bool[3];
        public int Kills;
        public int BossKills;
        public int Shots;
        public int Hits;
        public int WeakPoints;
        public int Staggers;
        public int GloryKills;
        public int ChainsawKills;
        public int Waves;
        public int Summons;
        public int Secrets;
        public int Deaths;
        public float DamageDealt;
        public float DamageTaken;
        public float ArmorFromFlame;
        public float TimeSeconds;
        public float Score;
        public string Objective = string.Empty;
        public string DateLabel = string.Empty;
    }

    public sealed class SaveSummary
    {
        public bool Exists;
        public int LevelIndex;
        public int Kills;
        public int Secrets;
        public float TimeSeconds;
        public float Score;
        public string DateLabel = string.Empty;
        public string Objective = string.Empty;
    }

    public sealed class SaveManager
    {
        public const string SaveHeader = "INFERNAL_PROTOCOL_SAVE_V1";
        public const string ProgressHeader = "INFERNAL_PROTOCOL_PROGRESS_V1";
        public const int MaxSlot = 3;
        private static readonly CultureInfo Ci = CultureInfo.InvariantCulture;
        private string _directory;

        public SaveManager(string directory = null)
        {
            _directory = string.IsNullOrWhiteSpace(directory) ? BuildDefaultDirectory() : directory;
        }

        public string SaveDirectory
        {
            get => _directory;
            set => _directory = string.IsNullOrWhiteSpace(value) ? BuildDefaultDirectory() : value;
        }

        public string CheckpointPath => Path.Combine(_directory, "checkpoint.txt");
        public string ProgressPath => Path.Combine(_directory, "progress.txt");
        public string SlotPath(int slot)
        {
            int safe = GameConfig.ClampInt(slot, 1, MaxSlot);
            return Path.Combine(_directory, "slot" + safe + ".txt");
        }

        public bool HasCheckpoint => File.Exists(CheckpointPath);

        public bool SaveCheckpoint(InfernalGame game)
        {
            if (game == null) return false;
            return WriteFile(CheckpointPath, SerializeCheckpoint(game));
        }

        public bool LoadCheckpoint(InfernalGame game)
        {
            if (game == null) return false;
            string text = ReadFile(CheckpointPath);
            if (string.IsNullOrEmpty(text)) return false;
            return DeserializeCheckpoint(game, text);
        }

        public bool SaveSlot(InfernalGame game, int slot)
        {
            if (game == null) return false;
            return WriteFile(SlotPath(slot), SerializeCheckpoint(game));
        }

        public bool LoadSlot(InfernalGame game, int slot)
        {
            if (game == null) return false;
            string text = ReadFile(SlotPath(slot));
            return !string.IsNullOrEmpty(text) && DeserializeCheckpoint(game, text);
        }

        public string ReadSlotText(int slot) => ReadFile(SlotPath(slot));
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

        public bool HasSlot(int slot) => File.Exists(SlotPath(slot));

        public bool SaveProgress(CampaignProgress progress)
        {
            if (progress == null) return false;
            return WriteFile(ProgressPath, SerializeProgress(progress));
        }

        public bool LoadProgress(CampaignProgress progress)
        {
            if (progress == null) return false;
            string text = ReadFile(ProgressPath);
            if (string.IsNullOrEmpty(text)) return false;
            return DeserializeProgress(progress, text);
        }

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

        public SaveSummary GetSlotSummary(int slot) => ReadSummary(ReadSlotText(slot));
        public SaveSummary GetCheckpointSummary() => ReadSummary(ReadFile(CheckpointPath));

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

        public static string SerializeProgress(CampaignProgress progress)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine(ProgressHeader);
            sb.AppendLine("completed=" + JoinBools(progress.Completed));
            sb.AppendLine("best_times=" + JoinFloats(progress.BestTime));
            sb.AppendLine("best_scores=" + JoinFloats(progress.BestScore));
            return sb.ToString();
        }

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

        private static string ReadFile(string path)
        {
            try { return File.Exists(path) ? File.ReadAllText(path) : null; }
            catch (Exception) { return null; }
        }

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

        private static string JoinBools(bool[] values)
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < values.Length; i++) { if (i > 0) sb.Append(','); sb.Append(values[i] ? '1' : '0'); }
            return sb.ToString();
        }

        private static string JoinInts(int[] values)
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < values.Length; i++) { if (i > 0) sb.Append(','); sb.Append(values[i]); }
            return sb.ToString();
        }

        private static string JoinFloats(float[] values)
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < values.Length; i++) { if (i > 0) sb.Append(','); sb.Append(values[i].ToString("R", Ci)); }
            return sb.ToString();
        }

        private static int ParseInt(Dictionary<string, string> s, string key, int fallback)
        {
            return s.TryGetValue(key, out string v) && int.TryParse(v, NumberStyles.Integer, Ci, out int r) ? r : fallback;
        }

        private static float ParseFloat(Dictionary<string, string> s, string key, float fallback)
        {
            return s.TryGetValue(key, out string v) && float.TryParse(v, NumberStyles.Float, Ci, out float r) ? r : fallback;
        }

        private static Difficulty ParseDifficulty(Dictionary<string, string> s, string key)
        {
            return s.TryGetValue(key, out string v) && Enum.TryParse(v, out Difficulty d) ? d : Difficulty.Normal;
        }

        private static void ParseIntList(Dictionary<string, string> s, string key, int[] target)
        {
            if (!s.TryGetValue(key, out string value)) return;
            string[] parts = value.Split(',');
            for (int i = 0; i < parts.Length && i < target.Length; i++) int.TryParse(parts[i], NumberStyles.Integer, Ci, out target[i]);
        }

        private static void ParseBoolList(Dictionary<string, string> s, string key, bool[] target)
        {
            if (!s.TryGetValue(key, out string value)) return;
            string[] parts = value.Split(',');
            for (int i = 0; i < parts.Length && i < target.Length; i++) target[i] = parts[i].Trim() == "1" || parts[i].Trim().Equals("true", StringComparison.OrdinalIgnoreCase);
        }

        private static void ParseFloatList(Dictionary<string, string> s, string key, float[] target)
        {
            if (!s.TryGetValue(key, out string value)) return;
            string[] parts = value.Split(',');
            for (int i = 0; i < parts.Length && i < target.Length; i++) float.TryParse(parts[i], NumberStyles.Float, Ci, out target[i]);
        }

        private static string BuildDefaultDirectory()
        {
            string root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (string.IsNullOrEmpty(root)) root = AppContext.BaseDirectory;
            return Path.Combine(root, "Alis", "infernal-protocol");
        }
    }
}
