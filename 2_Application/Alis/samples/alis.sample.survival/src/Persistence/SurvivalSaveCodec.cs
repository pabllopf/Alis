// --------------------------------------------------------------------------
//  File:SurvivalSaveCodec.cs
//  Alis: WILDERNESS - The Last Survivor - save data model and text persistence
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Alis.Sample.Survival
{
    /// <summary>Serializable slot snapshot.</summary>
    public sealed class SavedSlot
    {
        /// <summary>Gets or sets item id.</summary>
        public string ItemId { get; set; } = string.Empty;

        /// <summary>Gets or sets count.</summary>
        public int Count { get; set; }

        /// <summary>Gets or sets durability.</summary>
        public float Durability { get; set; }

        /// <summary>Gets or sets water charges.</summary>
        public int Charges { get; set; }

        /// <summary>Gets or sets food age.</summary>
        public float Age { get; set; }

        /// <summary>Gets or sets contamination.</summary>
        public bool Contaminated { get; set; }
    }

    /// <summary>Serializable structure snapshot.</summary>
    public sealed class SavedStructure
    {
        /// <summary>Gets or sets id.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets structure kind.</summary>
        public StructureKind Kind { get; set; }

        /// <summary>Gets or sets world X.</summary>
        public float X { get; set; }

        /// <summary>Gets or sets world Y.</summary>
        public float Y { get; set; }

        /// <summary>Gets or sets rotation quarter turns.</summary>
        public int Rotation { get; set; }

        /// <summary>Gets or sets lit state.</summary>
        public bool Lit { get; set; }

        /// <summary>Gets or sets door open state.</summary>
        public bool Open { get; set; }

        /// <summary>Gets or sets active station recipe id.</summary>
        public string JobRecipeId { get; set; } = string.Empty;

        /// <summary>Gets or sets station job remaining seconds.</summary>
        public float JobTimer { get; set; }

        /// <summary>Gets or sets station job total seconds.</summary>
        public float JobTotal { get; set; }

        /// <summary>Gets or sets station result item id.</summary>
        public string JobResultItemId { get; set; } = string.Empty;

        /// <summary>Gets or sets station result count.</summary>
        public int JobResultCount { get; set; }

        /// <summary>Gets or sets chest storage snapshots.</summary>
        public List<SavedSlot> Storage { get; set; } = new List<SavedSlot>();
    }

    /// <summary>Serializable persistent resource modification.</summary>
    public sealed class SavedResource
    {
        /// <summary>Gets or sets stable resource node id.</summary>
        public string Id { get; set; } = string.Empty;

        /// <summary>Gets or sets remaining yields.</summary>
        public int YieldsRemaining { get; set; }

        /// <summary>Gets or sets respawn timer.</summary>
        public float RespawnTimer { get; set; }
    }

    /// <summary>Complete save snapshot of a Wilderness run.</summary>
    public sealed class SurvivalSaveData
    {
        /// <summary>Gets or sets format version.</summary>
        public int Version { get; set; } = 1;
        /// <summary>Gets or sets world seed.</summary>
        public int Seed { get; set; }
        /// <summary>Gets or sets player X.</summary>
        public float PlayerX { get; set; }
        /// <summary>Gets or sets player Y.</summary>
        public float PlayerY { get; set; }
        /// <summary>Gets or sets facing.</summary>
        public FacingDirection Facing { get; set; }
        /// <summary>Gets or sets health.</summary>
        public float Health { get; set; }
        /// <summary>Gets or sets hunger.</summary>
        public float Hunger { get; set; }
        /// <summary>Gets or sets thirst.</summary>
        public float Thirst { get; set; }
        /// <summary>Gets or sets energy.</summary>
        public float Energy { get; set; }
        /// <summary>Gets or sets temperature.</summary>
        public float Temperature { get; set; }
        /// <summary>Gets or sets poison timer.</summary>
        public float PoisonTimer { get; set; }
        /// <summary>Gets or sets selected hotbar slot.</summary>
        public int SelectedHotbar { get; set; }
        /// <summary>Gets or sets day number.</summary>
        public int DayNumber { get; set; }
        /// <summary>Gets or sets clock time in cycle.</summary>
        public float ClockTime { get; set; }
        /// <summary>Gets or sets total elapsed clock.</summary>
        public float ClockTotal { get; set; }
        /// <summary>Gets or sets weather.</summary>
        public WeatherType Weather { get; set; }
        /// <summary>Gets or sets weather remaining timer.</summary>
        public float WeatherTimeRemaining { get; set; }
        /// <summary>Gets or sets inventory slots.</summary>
        public List<SavedSlot> Inventory { get; set; } = new List<SavedSlot>();
        /// <summary>Gets or sets equipped armor slot.</summary>
        public SavedSlot ArmorSlot { get; set; } = new SavedSlot();
        /// <summary>Gets or sets structures.</summary>
        public List<SavedStructure> Structures { get; set; } = new List<SavedStructure>();
        /// <summary>Gets or sets persistent resource modifications.</summary>
        public List<SavedResource> Resources { get; set; } = new List<SavedResource>();
        /// <summary>Gets or sets discovered chunk keys.</summary>
        public List<int> DiscoveredChunks { get; set; } = new List<int>();
        /// <summary>Gets or sets discovered biome ints.</summary>
        public List<int> DiscoveredBiomes { get; set; } = new List<int>();
        /// <summary>Gets or sets progression tier.</summary>
        public ProgressionTier Tier { get; set; }
        /// <summary>Gets or sets crafted count.</summary>
        public int CraftedCount { get; set; }
        /// <summary>Gets or sets structures built count.</summary>
        public int StructuresBuilt { get; set; }
        /// <summary>Gets or sets whether iron ore found.</summary>
        public bool HasIronOre { get; set; }
        /// <summary>Gets or sets whether iron ingot smelted.</summary>
        public bool HasSmeltedIngot { get; set; }
        /// <summary>Gets or sets resource gather total.</summary>
        public int ResourcesGathered { get; set; }
        /// <summary>Gets or sets enemies defeated.</summary>
        public int EnemiesDefeated { get; set; }
        /// <summary>Gets or sets animals hunted.</summary>
        public int AnimalsHunted { get; set; }
        /// <summary>Gets or sets days survived.</summary>
        public int DaysSurvived { get; set; }
        /// <summary>Gets or sets whether a bed respawn point exists.</summary>
        public bool HasRespawnBed { get; set; }
        /// <summary>Gets or sets respawn bed X.</summary>
        public float RespawnX { get; set; }
        /// <summary>Gets or sets respawn bed Y.</summary>
        public float RespawnY { get; set; }
    }

    /// <summary>File save/load manager using a stable plain-text key/value format.</summary>
    public sealed class SurvivalSaveManager
    {
        /// <summary>Initializes the save manager.</summary>
        /// <param name="filePath">Optional explicit file path; defaults to local app data.</param>
        public SurvivalSaveManager(string filePath = null)
        {
            SaveFilePath = string.IsNullOrEmpty(filePath) ? BuildDefaultPath() : filePath;
        }

        /// <summary>Gets or sets the active save file path.</summary>
        public string SaveFilePath { get; set; }

        /// <summary>Returns whether a save file exists.</summary>
        /// <returns>True when present.</returns>
        public bool HasSave()
        {
            return !string.IsNullOrEmpty(SaveFilePath) && File.Exists(SaveFilePath);
        }

        /// <summary>Deletes the save file if present.</summary>
        public void DeleteSave()
        {
            try
            {
                if (HasSave())
                {
                    File.Delete(SaveFilePath);
                }
            }
            catch (Exception)
            {
            }
        }

        /// <summary>Serializes and writes save data.</summary>
        /// <param name="data">Save data.</param>
        /// <returns>True on success.</returns>
        public bool Save(SurvivalSaveData data)
        {
            if (data == null || string.IsNullOrEmpty(SaveFilePath))
            {
                return false;
            }

            try
            {
                string dir = Path.GetDirectoryName(SaveFilePath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                File.WriteAllText(SaveFilePath, Serialize(data), Encoding.UTF8);
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>Reads and deserializes the save file.</summary>
        /// <returns>Data or null when missing/invalid.</returns>
        public SurvivalSaveData Load()
        {
            if (!HasSave())
            {
                return null;
            }

            try
            {
                return Deserialize(File.ReadAllText(SaveFilePath, Encoding.UTF8));
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>Serializes save data into the persistent text format.</summary>
        /// <param name="d">Data.</param>
        /// <returns>Text.</returns>
        public static string Serialize(SurvivalSaveData d)
        {
            CultureInfo ci = CultureInfo.InvariantCulture;
            StringBuilder sb = new StringBuilder(4096);
            sb.AppendLine("ALIS_WILDERNESS_SAVE_V1");
            sb.AppendLine("seed=" + d.Seed.ToString(ci));
            sb.AppendLine("player_x=" + d.PlayerX.ToString("R", ci));
            sb.AppendLine("player_y=" + d.PlayerY.ToString("R", ci));
            sb.AppendLine("facing=" + ((int) d.Facing).ToString(ci));
            sb.AppendLine("health=" + d.Health.ToString("R", ci));
            sb.AppendLine("hunger=" + d.Hunger.ToString("R", ci));
            sb.AppendLine("thirst=" + d.Thirst.ToString("R", ci));
            sb.AppendLine("energy=" + d.Energy.ToString("R", ci));
            sb.AppendLine("temperature=" + d.Temperature.ToString("R", ci));
            sb.AppendLine("poison=" + d.PoisonTimer.ToString("R", ci));
            sb.AppendLine("hotbar=" + d.SelectedHotbar.ToString(ci));
            sb.AppendLine("day=" + d.DayNumber.ToString(ci));
            sb.AppendLine("clock_time=" + d.ClockTime.ToString("R", ci));
            sb.AppendLine("clock_total=" + d.ClockTotal.ToString("R", ci));
            sb.AppendLine("weather=" + ((int) d.Weather).ToString(ci));
            sb.AppendLine("weather_timer=" + d.WeatherTimeRemaining.ToString("R", ci));
            sb.AppendLine("inventory_count=" + d.Inventory.Count.ToString(ci));
            for (int i = 0; i < d.Inventory.Count; i++)
            {
                sb.Append("inventory_slot=").AppendLine(EncodeSlot(d.Inventory[i]));
            }

            sb.Append("armor_slot=").AppendLine(EncodeSlot(d.ArmorSlot ?? new SavedSlot()));
            sb.AppendLine("structures_count=" + d.Structures.Count.ToString(ci));
            for (int i = 0; i < d.Structures.Count; i++)
            {
                SavedStructure s = d.Structures[i];
                sb.Append("structure=").Append(s.Id.ToString(ci)).Append('|')
                    .Append(((int) s.Kind).ToString(ci)).Append('|')
                    .Append(s.X.ToString("R", ci)).Append('|')
                    .Append(s.Y.ToString("R", ci)).Append('|')
                    .Append(s.Rotation.ToString(ci)).Append('|')
                    .Append(s.Lit ? "1" : "0").Append('|')
                    .Append(s.Open ? "1" : "0").Append('|')
                    .Append(s.JobRecipeId ?? string.Empty).Append('|')
                    .Append(s.JobTimer.ToString("R", ci)).Append('|')
                    .Append(s.JobTotal.ToString("R", ci)).Append('|')
                    .Append(s.JobResultItemId ?? string.Empty).Append('|')
                    .Append(s.JobResultCount.ToString(ci)).Append('|');
                for (int k = 0; k < s.Storage.Count; k++)
                {
                    if (k > 0)
                    {
                        sb.Append(';');
                    }

                    sb.Append(EncodeSlot(s.Storage[k]).Replace('|', ','));
                }

                sb.AppendLine();
            }

            sb.AppendLine("resources_count=" + d.Resources.Count.ToString(ci));
            for (int i = 0; i < d.Resources.Count; i++)
            {
                SavedResource r = d.Resources[i];
                sb.Append("resource=").Append(r.Id ?? string.Empty).Append('|')
                    .Append(r.YieldsRemaining.ToString(ci)).Append('|')
                    .AppendLine(r.RespawnTimer.ToString("R", ci));
            }

            sb.AppendLine("discovered_chunks_count=" + d.DiscoveredChunks.Count.ToString(ci));
            for (int i = 0; i < d.DiscoveredChunks.Count; i++)
            {
                sb.Append("discovered_chunk=").AppendLine(d.DiscoveredChunks[i].ToString(ci));
            }

            sb.AppendLine("discovered_biomes_count=" + d.DiscoveredBiomes.Count.ToString(ci));
            for (int i = 0; i < d.DiscoveredBiomes.Count; i++)
            {
                sb.Append("discovered_biome=").AppendLine(d.DiscoveredBiomes[i].ToString(ci));
            }

            sb.AppendLine("tier=" + ((int) d.Tier).ToString(ci));
            sb.AppendLine("crafted_count=" + d.CraftedCount.ToString(ci));
            sb.AppendLine("structures_built=" + d.StructuresBuilt.ToString(ci));
            sb.AppendLine("has_iron_ore=" + (d.HasIronOre ? "1" : "0"));
            sb.AppendLine("has_smelted_ingot=" + (d.HasSmeltedIngot ? "1" : "0"));
            sb.AppendLine("resources_gathered=" + d.ResourcesGathered.ToString(ci));
            sb.AppendLine("enemies_defeated=" + d.EnemiesDefeated.ToString(ci));
            sb.AppendLine("animals_hunted=" + d.AnimalsHunted.ToString(ci));
            sb.AppendLine("days_survived=" + d.DaysSurvived.ToString(ci));
            sb.AppendLine("has_respawn_bed=" + (d.HasRespawnBed ? "1" : "0"));
            sb.AppendLine("respawn_x=" + d.RespawnX.ToString("R", ci));
            sb.AppendLine("respawn_y=" + d.RespawnY.ToString("R", ci));
            return sb.ToString();
        }

        /// <summary>Parses save data from text.</summary>
        /// <param name="text">Save file content.</param>
        /// <returns>Data or null when invalid.</returns>
        public static SurvivalSaveData Deserialize(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return null;
            }

            string[] lines = text.Replace("\r\n", "\n").Split('\n');
            if (lines.Length == 0 || lines[0].Trim() != "ALIS_WILDERNESS_SAVE_V1")
            {
                return null;
            }

            SurvivalSaveData d = new SurvivalSaveData();
            CultureInfo ci = CultureInfo.InvariantCulture;
            for (int i = 1; i < lines.Length; i++)
            {
                string line = lines[i];
                if (string.IsNullOrEmpty(line))
                {
                    continue;
                }

                int eq = line.IndexOf('=');
                if (eq <= 0)
                {
                    continue;
                }

                string key = line.Substring(0, eq);
                string value = line.Substring(eq + 1);
                switch (key)
                {
                    case "seed": d.Seed = ParseInt(value, d.Seed); break;
                    case "player_x": d.PlayerX = ParseFloat(value, d.PlayerX); break;
                    case "player_y": d.PlayerY = ParseFloat(value, d.PlayerY); break;
                    case "facing": d.Facing = (FacingDirection) ParseInt(value, 0); break;
                    case "health": d.Health = ParseFloat(value, 100f); break;
                    case "hunger": d.Hunger = ParseFloat(value, 100f); break;
                    case "thirst": d.Thirst = ParseFloat(value, 100f); break;
                    case "energy": d.Energy = ParseFloat(value, 100f); break;
                    case "temperature": d.Temperature = ParseFloat(value, 50f); break;
                    case "poison": d.PoisonTimer = ParseFloat(value, 0f); break;
                    case "hotbar": d.SelectedHotbar = ParseInt(value, 0); break;
                    case "day": d.DayNumber = ParseInt(value, 1); break;
                    case "clock_time": d.ClockTime = ParseFloat(value, 0f); break;
                    case "clock_total": d.ClockTotal = ParseFloat(value, 0f); break;
                    case "weather": d.Weather = (WeatherType) ParseInt(value, 0); break;
                    case "weather_timer": d.WeatherTimeRemaining = ParseFloat(value, 75f); break;
                    case "inventory_slot": d.Inventory.Add(DecodeSlot(value)); break;
                    case "armor_slot": d.ArmorSlot = DecodeSlot(value); break;
                    case "structure": d.Structures.Add(DecodeStructure(value)); break;
                    case "resource": d.Resources.Add(DecodeResource(value)); break;
                    case "discovered_chunk": d.DiscoveredChunks.Add(ParseInt(value, 0)); break;
                    case "discovered_biome": d.DiscoveredBiomes.Add(ParseInt(value, 0)); break;
                    case "tier": d.Tier = (ProgressionTier) ParseInt(value, 0); break;
                    case "crafted_count": d.CraftedCount = ParseInt(value, 0); break;
                    case "structures_built": d.StructuresBuilt = ParseInt(value, 0); break;
                    case "has_iron_ore": d.HasIronOre = value.Trim() == "1"; break;
                    case "has_smelted_ingot": d.HasSmeltedIngot = value.Trim() == "1"; break;
                    case "resources_gathered": d.ResourcesGathered = ParseInt(value, 0); break;
                    case "enemies_defeated": d.EnemiesDefeated = ParseInt(value, 0); break;
                    case "animals_hunted": d.AnimalsHunted = ParseInt(value, 0); break;
                    case "days_survived": d.DaysSurvived = ParseInt(value, 0); break;
                    case "has_respawn_bed": d.HasRespawnBed = value.Trim() == "1"; break;
                    case "respawn_x": d.RespawnX = ParseFloat(value, 0f); break;
                    case "respawn_y": d.RespawnY = ParseFloat(value, 0f); break;
                }
            }

            return d;
        }

        /// <summary>
        /// Encodes the slot using the specified s
        /// </summary>
        /// <param name="s">The </param>
        /// <returns>The string</returns>
        private static string EncodeSlot(SavedSlot s)
        {
            if (s == null)
            {
                return "|0|0|0|0|0";
            }

            CultureInfo ci = CultureInfo.InvariantCulture;
            return (s.ItemId ?? string.Empty) + "|" + s.Count.ToString(ci) + "|" +
                   s.Durability.ToString("R", ci) + "|" + s.Charges.ToString(ci) + "|" +
                   s.Age.ToString("R", ci) + "|" + (s.Contaminated ? "1" : "0");
        }

        /// <summary>
        /// Decodes the slot using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        /// <returns>The </returns>
        private static SavedSlot DecodeSlot(string value)
        {
            string[] p = value.Split('|');
            SavedSlot s = new SavedSlot();
            if (p.Length > 0) s.ItemId = p[0];
            if (p.Length > 1) s.Count = ParseInt(p[1], 0);
            if (p.Length > 2) s.Durability = ParseFloat(p[2], 0f);
            if (p.Length > 3) s.Charges = ParseInt(p[3], 0);
            if (p.Length > 4) s.Age = ParseFloat(p[4], 0f);
            if (p.Length > 5) s.Contaminated = p[5].Trim() == "1";
            return s;
        }

        /// <summary>
        /// Decodes the structure using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        /// <returns>The </returns>
        private static SavedStructure DecodeStructure(string value)
        {
            string[] p = value.Split('|');
            SavedStructure s = new SavedStructure();
            if (p.Length > 0) s.Id = ParseInt(p[0], 0);
            if (p.Length > 1) s.Kind = (StructureKind) ParseInt(p[1], 0);
            if (p.Length > 2) s.X = ParseFloat(p[2], 0f);
            if (p.Length > 3) s.Y = ParseFloat(p[3], 0f);
            if (p.Length > 4) s.Rotation = ParseInt(p[4], 0);
            if (p.Length > 5) s.Lit = p[5].Trim() == "1";
            if (p.Length > 6) s.Open = p[6].Trim() == "1";
            if (p.Length > 7) s.JobRecipeId = p[7];
            if (p.Length > 8) s.JobTimer = ParseFloat(p[8], 0f);
            if (p.Length > 9) s.JobTotal = ParseFloat(p[9], 0f);
            if (p.Length > 10) s.JobResultItemId = p[10];
            if (p.Length > 11) s.JobResultCount = ParseInt(p[11], 0);
            if (p.Length > 12 && !string.IsNullOrEmpty(p[12]))
            {
                string[] slots = p[12].Split(';');
                for (int i = 0; i < slots.Length; i++)
                {
                    s.Storage.Add(DecodeSlot(slots[i].Replace(',', '|')));
                }
            }

            return s;
        }

        /// <summary>
        /// Decodes the resource using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        /// <returns>The </returns>
        private static SavedResource DecodeResource(string value)
        {
            string[] p = value.Split('|');
            SavedResource r = new SavedResource();
            if (p.Length > 0) r.Id = p[0];
            if (p.Length > 1) r.YieldsRemaining = ParseInt(p[1], 0);
            if (p.Length > 2) r.RespawnTimer = ParseFloat(p[2], 0f);
            return r;
        }

        /// <summary>
        /// Parses the int using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        /// <param name="fallback">The fallback</param>
        /// <returns>The int</returns>
        private static int ParseInt(string value, int fallback)
        {
            return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int result)
                ? result
                : fallback;
        }

        /// <summary>
        /// Parses the float using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        /// <param name="fallback">The fallback</param>
        /// <returns>The float</returns>
        private static float ParseFloat(string value, float fallback)
        {
            return float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float result)
                ? result
                : fallback;
        }

        /// <summary>
        /// Builds the default path
        /// </summary>
        /// <returns>The string</returns>
        private static string BuildDefaultPath()
        {
            string root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (string.IsNullOrEmpty(root))
            {
                root = AppContext.BaseDirectory;
            }

            return Path.Combine(root, SurvivalConfig.SaveFolderName, SurvivalConfig.SaveFileName);
        }
    }
}
