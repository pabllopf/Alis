//  --------------------------------------------------------------------------
//  File:SaveStore.cs
//  Versioned JSON save/load store using manual AOT-safe JsonDocument/JsonWriter
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Alis.Core.Aspect.Data.Json;
using Alis.Sample.Ancient.Wars.Sparta.Game.Ai;
using Alis.Sample.Ancient.Wars.Sparta.Game.Core;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Missions;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Persistence
{
    /// <summary>Summary of one save slot shown in the load screen.</summary>
    public sealed class SaveSlotInfo
    {
        /// <summary>
        /// Gets or sets the value of the exists
        /// </summary>
        public bool Exists { get; set; }
        /// <summary>
        /// Gets or sets the value of the slot
        /// </summary>
        public int Slot { get; set; }
        /// <summary>
        /// Gets or sets the value of the mission id
        /// </summary>
        public string MissionId { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the world time
        /// </summary>
        public float WorldTime { get; set; }
        /// <summary>
        /// Gets or sets the value of the sim hash
        /// </summary>
        public string SimHash { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the saved at
        /// </summary>
        public string SavedAt { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the name
        /// </summary>
        public string Name { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the is skirmish
        /// </summary>
        public bool IsSkirmish { get; set; }
    }

    /// <summary>Result of loading a save slot.</summary>
    public sealed class LoadedSave
    {
        /// <summary>
        /// Gets or sets the value of the world
        /// </summary>
        public SimWorld World { get; set; }
        /// <summary>
        /// Gets or sets the value of the mission
        /// </summary>
        public MissionDef Mission { get; set; }
        /// <summary>
        /// Gets or sets the value of the metadata
        /// </summary>
        public SaveMetadata Metadata { get; set; }
    }

    /// <summary>Persists complete simulation snapshots as versioned JSON files.</summary>
    public static class SaveStore
    {
        /// <summary>Number of save slots shown in the UI.</summary>
        public const int SlotCount = 6;

        /// <summary>
        /// The cached info class
        /// </summary>
        private sealed class CachedInfo
        {
            /// <summary>
            /// The write time
            /// </summary>
            public DateTime WriteTime;
            /// <summary>
            /// The length
            /// </summary>
            public long Length;
            /// <summary>
            /// The info
            /// </summary>
            public SaveSlotInfo Info;
        }

        /// <summary>
        /// The cached info
        /// </summary>
        private static readonly Dictionary<string, CachedInfo> Cache = new Dictionary<string, CachedInfo>();

        /// <summary>Directory holding save slot JSON files.</summary>
        public static string SavesDirectory()
        {
            string overrideDir = Environment.GetEnvironmentVariable("ALIS_RTS_SAVE_DIR");
            if (!string.IsNullOrEmpty(overrideDir))
            {
                return overrideDir;
            }

            string profile = ProfileStore.DefaultPath();
            string dir = Path.GetDirectoryName(profile);
            if (string.IsNullOrEmpty(dir))
            {
                dir = Path.Combine(Path.GetTempPath(), "AlisSample");
            }

            return Path.Combine(dir, "saves");
        }

        /// <summary>Absolute JSON path of a one-based slot.</summary>
        public static string SlotPath(int slot) => Path.Combine(SavesDirectory(), "slot" + slot.ToString(CultureInfo.InvariantCulture) + ".json");

        /// <summary>Returns the first empty slot, or slot 1 when all slots are full.</summary>
        public static int FirstEmptyOrFirstSlot()
        {
            for (int slot = 1; slot <= SlotCount; slot++)
            {
                if (!SlotInfo(slot).Exists)
                {
                    return slot;
                }
            }

            return 1;
        }

        /// <summary>Reads the cached metadata of a slot.</summary>
        public static SaveSlotInfo SlotInfo(int slot)
        {
            string path = SlotPath(slot);
            try
            {
                if (!PersistentStorage.FileExists(path))
                {
                    return new SaveSlotInfo { Exists = false, Slot = slot };
                }

                long length = PersistentStorage.GetLength(path);
                DateTime write = PersistentStorage.GetLastWriteTimeUtc(path);
                if (Cache.TryGetValue(path, out CachedInfo cached) && cached.Length == length && cached.WriteTime == write && cached.Info != null)
                {
                    return cached.Info;
                }

                using JsonDocument document = JsonDocument.Parse(PersistentStorage.ReadAllText(path), JsonRead.DocumentOptions);
                SaveFile save = ReadSaveFile(document.RootElement);
                SaveSlotInfo info = new SaveSlotInfo
                {
                    Exists = true, Slot = slot, MissionId = save.Metadata.MissionId,
                    WorldTime = save.Metadata.WorldTime, SimHash = save.Metadata.SimHash,
                    SavedAt = save.Metadata.SavedAt, Name = save.Metadata.Name ?? string.Empty, IsSkirmish = save.Metadata.IsSkirmish
                };
                Cache[path] = new CachedInfo { WriteTime = write, Length = length, Info = info };
                return info;
            }
            catch (Exception)
            {
                return new SaveSlotInfo { Exists = false, Slot = slot };
            }
        }

        /// <summary>Writes the current world into a slot.</summary>
        public static bool Save(int slot, SimWorld world, SaveMetadata metadata, out string error)
        {
            error = string.Empty;
            if (world == null || metadata == null)
            {
                error = "Nothing to save.";
                return false;
            }

            try
            {
                SaveFile file = new SaveFile
                {
                    Version = SaveFormat.Version,
                    Metadata = metadata,
                    State = world.CreateSaveState()
                };
                metadata.Version = SaveFormat.Version;
                metadata.WorldTime = world.Time;
                metadata.SimHash = SimHash.ComputeHex(world);
                metadata.SavedAt = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture);
                string path = SlotPath(slot);
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir)) PersistentStorage.CreateDirectory(dir);
                PersistentStorage.WriteAllText(path, WriteSaveFile(file));
                Cache.Remove(path);
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        /// <summary>Loads a slot, rebuilding the mission definition from metadata.</summary>
        public static LoadedSave LoadSlot(int slot, GameDatabase db)
        {
            string path = SlotPath(slot);
            if (!PersistentStorage.FileExists(path))
            {
                return null;
            }

            try
            {
                SaveFile file = ParseSaveFile(PersistentStorage.ReadAllText(path));
                if (file.Version != SaveFormat.Version)
                {
                    return null;
                }

                MissionDef mission = ResolveMission(file.Metadata.MissionId, file.Metadata, db);
                SimWorld world = SimWorld.FromSave(db, mission, file.State);
                return new LoadedSave { World = world, Mission = mission, Metadata = file.Metadata };
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>Deletes a save slot.</summary>
        public static bool DeleteSlot(int slot)
        {
            string path = SlotPath(slot);
            try
            {
                PersistentStorage.DeleteFile(path);
                Cache.Remove(path);
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>Serializes a world to standalone JSON text.</summary>
        public static string SaveToJson(SimWorld world, SaveMetadata metadata, out string hash)
        {
            SaveFile file = new SaveFile
            {
                Version = SaveFormat.Version,
                Metadata = metadata,
                State = world.CreateSaveState()
            };
            hash = SimHash.ComputeHex(world);
            metadata.Version = SaveFormat.Version;
            metadata.WorldTime = world.Time;
            metadata.SimHash = hash;
            metadata.SavedAt = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture);
            return WriteSaveFile(file);
        }

        /// <summary>Parses JSON text and restores a world. Mission override is used by tests and custom maps.</summary>
        public static SimWorld LoadFromJson(string json, GameDatabase db, out SaveMetadata metadata, MissionDef missionOverride = null)
        {
            SaveFile file = ParseSaveFile(json);
            if (file.Version != SaveFormat.Version)
            {
                throw new GameDataException($"Unsupported save version {file.Version}.");
            }

            metadata = file.Metadata;
            MissionDef mission = missionOverride ?? ResolveMission(file.Metadata.MissionId, file.Metadata, db);
            return SimWorld.FromSave(db, mission, file.State);
        }

        /// <summary>
        /// Resolves the mission using the specified mission id
        /// </summary>
        /// <param name="missionId">The mission id</param>
        /// <param name="metadata">The metadata</param>
        /// <param name="db">The db</param>
        /// <returns>The mission def</returns>
        private static MissionDef ResolveMission(string missionId, SaveMetadata metadata, GameDatabase db)
        {
            if (metadata != null && metadata.IsSkirmish)
            {
                string[] factions = string.IsNullOrEmpty(metadata.SkirmishOpponentFactions)
                    ? null
                    : metadata.SkirmishOpponentFactions.Split(',');
                return SkirmishBuilder.Build(db, metadata.SkirmishTemplate, metadata.SkirmishFaction,
                    metadata.SkirmishDifficulty, metadata.SkirmishOpponents, metadata.SkirmishOpenSlots, factions);
            }

            return GameDatabase.LoadMission(string.IsNullOrEmpty(missionId) || MissionCatalog.Find(missionId) == null ? MissionCatalog.DefaultId : missionId);
        }

        // ------------------------------------------------------------------
        // JSON writing
        // ------------------------------------------------------------------

        /// <summary>
        /// Writes the save file using the specified file
        /// </summary>
        /// <param name="file">The file</param>
        /// <returns>The string</returns>
        private static string WriteSaveFile(SaveFile file)
        {
            using MemoryStream stream = new MemoryStream();
            using (JsonWriter w = new JsonWriter(stream, new JsonWriterOptions { Indented = false }))
            {
                w.WriteStartObject();
                w.WriteNumber("Version", file.Version);
                SaveMetadata m = file.Metadata ?? new SaveMetadata();
                w.WriteStartObject("Metadata");
                w.WriteString("MissionId", m.MissionId ?? string.Empty);
                w.WriteString("SkirmishTemplate", m.SkirmishTemplate ?? string.Empty);
                w.WriteString("SkirmishFaction", m.SkirmishFaction ?? string.Empty);
                w.WriteString("SkirmishDifficulty", m.SkirmishDifficulty ?? "normal");
                w.WriteNumber("SkirmishOpponents", m.SkirmishOpponents);
                w.WriteNumber("SkirmishOpenSlots", m.SkirmishOpenSlots);
                w.WriteString("SkirmishOpponentFactions", m.SkirmishOpponentFactions ?? string.Empty);
                w.WriteNumber("WorldTime", m.WorldTime);
                w.WriteString("SimHash", m.SimHash ?? string.Empty);
                w.WriteString("SavedAt", m.SavedAt ?? string.Empty);
                w.WriteString("Name", m.Name ?? string.Empty);
                w.WriteEndObject();
                WriteState(w, file.State ?? new SaveState());
                w.WriteEndObject();
            }

            return Encoding.UTF8.GetString(stream.ToArray());
        }

        /// <summary>
        /// Writes the state using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="s">The </param>
        private static void WriteState(JsonWriter w, SaveState s)
        {
            w.WriteStartObject("State");
            w.WriteNumber("Tick", s.Tick);
            w.WriteNumber("Time", s.Time);
            w.WriteNumber("NextId", s.NextId);
            w.WriteNumber("RngState", s.RngState);
            w.WriteNumber("HumanPlayerId", s.HumanPlayerId);
            w.WriteBoolean("Ended", s.Ended);
            w.WriteBoolean("Victory", s.Victory);
            w.WriteNumber("PathBudget", s.PathBudget);

            w.WriteStartArray("Players");
            foreach (PlayerSave p in s.Players)
            {
                w.WriteStartObject();
                w.WriteNumber("Id", p.Id); w.WriteString("Name", p.Name ?? string.Empty); w.WriteString("Faction", p.Faction ?? string.Empty);
                w.WriteBoolean("IsHuman", p.IsHuman); w.WriteNumber("Team", p.Team);
                w.WriteNumber("Gold", p.Gold); w.WriteNumber("Wood", p.Wood); w.WriteNumber("Food", p.Food);
                w.WriteNumber("TotalGoldCollected", p.TotalGoldCollected); w.WriteNumber("TotalWoodCollected", p.TotalWoodCollected);
                w.WriteNumber("TotalFoodCollected", p.TotalFoodCollected); w.WriteNumber("StarvationTimer", p.StarvationTimer);
                w.WriteBoolean("Starving", p.Starving); w.WriteBoolean("HungerAlerted", p.HungerAlerted); w.WriteBoolean("Defeated", p.Defeated);
                w.WriteNumber("LastStorageWarningTime", p.LastStorageWarningTime); w.WriteBoolean("AutoSalvage", p.AutoSalvage);
                w.WriteBoolean("AutoRepair", p.AutoRepair); w.WriteNumber("ArmorBonus", p.ArmorBonus);
                w.WriteNumber("GatherMultiplier", p.GatherMultiplier); w.WriteNumber("DamageMultiplier", p.DamageMultiplier);
                w.WriteNumber("RangedDamageMultiplier", p.RangedDamageMultiplier); w.WriteNumber("SiegeDamageMultiplier", p.SiegeDamageMultiplier);
                w.WriteNumber("SpeedBonus", p.SpeedBonus); w.WriteNumber("SightBonus", p.SightBonus); w.WriteNumber("AbilityBonus", p.AbilityBonus);
                w.WriteNumber("BuildSpeedBonus", p.BuildSpeedBonus); w.WriteNumber("UpkeepReduction", p.UpkeepReduction);
                WriteStringArray(w, "Techs", p.Techs); WriteStringArray(w, "AvailableEquipment", p.AvailableEquipment);
                WriteStringArray(w, "CraftedEquipment", p.CraftedEquipment); WriteStringArray(w, "FallenHeroes", p.FallenHeroes);
                WriteStringArray(w, "UnlockedUnits", p.UnlockedUnits);
                WriteKeyCounts(w, "LootStock", p.LootStock);
                w.WriteEndObject();
            }
            w.WriteEndArray();

            w.WriteStartArray("Units");
            foreach (UnitSave u in s.Units)
            {
                w.WriteStartObject();
                w.WriteNumber("Id", u.Id); w.WriteNumber("OwnerId", u.OwnerId); w.WriteString("DefId", u.DefId ?? string.Empty);
                w.WriteNumber("PosX", u.PosX); w.WriteNumber("PosY", u.PosY); w.WriteNumber("PrevPosX", u.PrevPosX); w.WriteNumber("PrevPosY", u.PrevPosY);
                w.WriteNumber("Facing", u.Facing); w.WriteNumber("FormationFacing", u.FormationFacing);
                w.WriteBoolean("HasFormationFacing", u.HasFormationFacing); w.WriteNumber("Hp", u.Hp); w.WriteNumber("MaxHp", u.MaxHp);
                w.WriteNumber("State", u.State); w.WriteNumber("Order", u.Order);
                w.WriteNumber("DestinationX", u.DestinationX); w.WriteNumber("DestinationY", u.DestinationY); w.WriteNumber("TargetId", u.TargetId);
                WriteIntArray(w, "Path", u.Path); w.WriteBoolean("HasPath", u.HasPath); w.WriteNumber("PathIndex", u.PathIndex);
                w.WriteBoolean("DirectMove", u.DirectMove); w.WriteBoolean("PathPending", u.PathPending);
                w.WriteNumber("PathTargetX", u.PathTargetX); w.WriteNumber("PathTargetY", u.PathTargetY); w.WriteNumber("Formation", u.Formation);
                w.WriteNumber("AttackCooldown", u.AttackCooldown); w.WriteNumber("AttackTimer", u.AttackTimer); w.WriteNumber("AttackWindup", u.AttackWindup);
                w.WriteNumber("AcquisitionTimer", u.AcquisitionTimer); w.WriteNumber("RetaliateTimer", u.RetaliateTimer); w.WriteNumber("LastAttackerId", u.LastAttackerId);
                w.WriteNumber("CarryAmount", u.CarryAmount); w.WriteNumber("CarryNodeId", u.CarryNodeId); w.WriteNumber("ReturnNodeId", u.ReturnNodeId);
                w.WriteBoolean("ReturningCargo", u.ReturningCargo); w.WriteNumber("WorkBuildingId", u.WorkBuildingId);
                w.WriteNumber("GatherTimer", u.GatherTimer); w.WriteNumber("BuildTimer", u.BuildTimer);
                w.WriteString("LoadoutPrimary", u.LoadoutPrimary ?? string.Empty); w.WriteString("LoadoutSecondary", u.LoadoutSecondary ?? string.Empty);
                w.WriteString("LoadoutShield", u.LoadoutShield ?? string.Empty);
                w.WriteBoolean("IsRetraining", u.IsRetraining); w.WriteNumber("RetrainRemaining", u.RetrainRemaining);
                w.WriteNumber("RetrainTotal", u.RetrainTotal); w.WriteString("RetrainLoadoutPrimary", u.RetrainLoadoutPrimary ?? string.Empty);
                w.WriteString("RetrainLoadoutSecondary", u.RetrainLoadoutSecondary ?? string.Empty);
                w.WriteString("RetrainLoadoutShield", u.RetrainLoadoutShield ?? string.Empty);
                w.WriteNumber("RetrainBuildingId", u.RetrainBuildingId);
                w.WriteNumber("WeaponPreference", u.WeaponPreference);
                w.WriteStartArray("Statuses");
                foreach (StatusSave st in u.Statuses)
                {
                    w.WriteStartObject();
                    w.WriteNumber("Kind", st.Kind); w.WriteNumber("TimeLeft", st.TimeLeft); w.WriteNumber("Magnitude", st.Magnitude); w.WriteNumber("SourceOwnerId", st.SourceOwnerId);
                    w.WriteEndObject();
                }
                w.WriteEndArray();
                WriteFloatArray(w, "QueuedMoveX", u.QueuedMoveX); WriteFloatArray(w, "QueuedMoveY", u.QueuedMoveY);
                w.WriteNumber("Stance", u.Stance); w.WriteNumber("AnchorX", u.AnchorX); w.WriteNumber("AnchorY", u.AnchorY); w.WriteBoolean("HasAnchor", u.HasAnchor);
                w.WriteNumber("BuffDamageMultiplier", u.BuffDamageMultiplier); w.WriteNumber("BuffDamageUntil", u.BuffDamageUntil);
                w.WriteNumber("AbilityCooldownLeft", u.AbilityCooldownLeft); w.WriteNumber("AbilityBuffUntil", u.AbilityBuffUntil);
                w.WriteNumber("AbilityBuffMultiplier", u.AbilityBuffMultiplier); w.WriteNumber("Xp", u.Xp); w.WriteNumber("Level", u.Level);
                w.WriteNumber("VeteranLevel", u.VeteranLevel); w.WriteNumber("VeterancyXp", u.VeterancyXp); w.WriteNumber("PendingSkillPicks", u.PendingSkillPicks);
                WriteStringArray(w, "LearnedHeroSkills", u.LearnedHeroSkills);
                w.WriteNumber("SkillDamageBonus", u.SkillDamageBonus); w.WriteNumber("SkillAuraBonus", u.SkillAuraBonus); w.WriteNumber("SkillAuraRadius", u.SkillAuraRadius);
                w.WriteNumber("SkillArmorBonus", u.SkillArmorBonus); w.WriteNumber("SkillAbilityRadiusBonus", u.SkillAbilityRadiusBonus);
                w.WriteNumber("SkillCooldownReduction", u.SkillCooldownReduction); w.WriteNumber("SkillAbilityPowerBonus", u.SkillAbilityPowerBonus);
                w.WriteNumber("AnimPhase", u.AnimPhase); w.WriteNumber("HitFlash", u.HitFlash); w.WriteBoolean("IsDead", u.IsDead);
                w.WriteNumber("BoardedIn", u.BoardedIn); WriteIntArray(w, "Passengers", u.Passengers); w.WriteNumber("CrewOf", u.CrewOf);
                WriteIntArray(w, "CrewUnitIds", u.CrewUnitIds); w.WriteNumber("ChargeTravel", u.ChargeTravel);
                w.WriteNumber("GarrisonBuildingId", u.GarrisonBuildingId);
                w.WriteEndObject();
            }
            w.WriteEndArray();

            w.WriteStartArray("Buildings");
            foreach (BuildingSave b in s.Buildings)
            {
                w.WriteStartObject();
                w.WriteNumber("Id", b.Id); w.WriteNumber("OwnerId", b.OwnerId); w.WriteString("DefId", b.DefId ?? string.Empty);
                w.WriteString("BaseDefId", b.BaseDefId ?? string.Empty); w.WriteString("UpgradingTo", b.UpgradingTo ?? string.Empty);
                w.WriteNumber("UpgradeRemaining", b.UpgradeRemaining); w.WriteNumber("UpgradeTotal", b.UpgradeTotal);
                w.WriteNumber("Col", b.Col); w.WriteNumber("Row", b.Row); w.WriteNumber("Hp", b.Hp); w.WriteNumber("MaxHp", b.MaxHp);
                w.WriteBoolean("Complete", b.Complete); w.WriteNumber("BuildProgress", b.BuildProgress);
                WriteIntArray(w, "Workers", b.Workers);
                w.WriteStartArray("Queue");
                foreach (QueueSave q in b.Queue)
                {
                    w.WriteStartObject();
                    w.WriteNumber("Kind", q.Kind); w.WriteString("DefId", q.DefId ?? string.Empty); w.WriteNumber("Remaining", q.Remaining); w.WriteNumber("Total", q.Total);
                    w.WriteBoolean("HasCustomLoadout", q.HasCustomLoadout);
                    if (q.HasCustomLoadout)
                    {
                        w.WriteString("LoadoutPrimary", q.LoadoutPrimary ?? string.Empty); w.WriteString("LoadoutSecondary", q.LoadoutSecondary ?? string.Empty);
                        w.WriteString("LoadoutShield", q.LoadoutShield ?? string.Empty);
                    }
                    w.WriteNumber("RefundGold", q.RefundGold); w.WriteNumber("RefundWood", q.RefundWood); w.WriteNumber("RefundFood", q.RefundFood);
                    WriteStringArray(w, "StockPieces", q.StockPieces);
                    w.WriteEndObject();
                }
                w.WriteEndArray();
                w.WriteBoolean("HasRally", b.HasRally); w.WriteNumber("RallyX", b.RallyX); w.WriteNumber("RallyY", b.RallyY);
                w.WriteNumber("GoldNodeId", b.GoldNodeId); w.WriteBoolean("UnderAttackAlerted", b.UnderAttackAlerted);
                w.WriteNumber("BurnTime", b.BurnTime); w.WriteBoolean("IsDead", b.IsDead);
                w.WriteBoolean("GateOpen", b.GateOpen); w.WriteNumber("AttackCooldown", b.AttackCooldown);
                WriteIntArray(w, "Garrison", b.Garrison);
                w.WriteEndObject();
            }
            w.WriteEndArray();

            w.WriteStartArray("Nodes");
            foreach (NodeSave n in s.Nodes)
            {
                w.WriteStartObject();
                w.WriteNumber("Id", n.Id); w.WriteString("Kind", n.Kind ?? string.Empty); w.WriteNumber("Col", n.Col); w.WriteNumber("Row", n.Row);
                w.WriteNumber("Amount", n.Amount); w.WriteNumber("MaxAmount", n.MaxAmount); w.WriteBoolean("Depleted", n.Depleted);
                w.WriteBoolean("Covered", n.Covered); w.WriteNumber("ReservedBy", n.ReservedBy);
                w.WriteString("Species", n.Species ?? string.Empty); w.WriteNumber("PosX", n.PosX); w.WriteNumber("PosY", n.PosY);
                w.WriteNumber("HomeX", n.HomeX); w.WriteNumber("HomeY", n.HomeY); w.WriteNumber("TargetX", n.TargetX); w.WriteNumber("TargetY", n.TargetY);
                w.WriteNumber("IdleTimer", n.IdleTimer); w.WriteNumber("Facing", n.Facing);
                w.WriteEndObject();
            }
            w.WriteEndArray();

            w.WriteStartArray("Corpses");
            foreach (CorpseSave c in s.Corpses)
            {
                w.WriteStartObject();
                w.WriteNumber("Id", c.Id); w.WriteNumber("PosX", c.PosX); w.WriteNumber("PosY", c.PosY); w.WriteNumber("VictimOwnerId", c.VictimOwnerId);
                w.WriteString("LoadoutPrimary", c.LoadoutPrimary ?? string.Empty); w.WriteString("LoadoutSecondary", c.LoadoutSecondary ?? string.Empty);
                w.WriteString("LoadoutShield", c.LoadoutShield ?? string.Empty); w.WriteNumber("TimeLeft", c.TimeLeft); w.WriteBoolean("Removed", c.Removed);
                w.WriteEndObject();
            }
            w.WriteEndArray();

            w.WriteStartArray("Pulses");
            foreach (PulseSave p in s.Pulses)
            {
                w.WriteStartObject();
                w.WriteNumber("OwnerId", p.OwnerId); w.WriteNumber("CenterX", p.CenterX); w.WriteNumber("CenterY", p.CenterY);
                w.WriteNumber("Radius", p.Radius); w.WriteNumber("ExpireTime", p.ExpireTime);
                w.WriteEndObject();
            }
            w.WriteEndArray();

            w.WriteStartArray("HealingZones");
            foreach (HealingZoneSave z in s.HealingZones)
            {
                w.WriteStartObject();
                w.WriteNumber("Id", z.Id); w.WriteNumber("OwnerId", z.OwnerId); w.WriteNumber("PosX", z.PosX); w.WriteNumber("PosY", z.PosY);
                w.WriteNumber("Radius", z.Radius); w.WriteNumber("TimeLeft", z.TimeLeft); w.WriteNumber("HealPerSecond", z.HealPerSecond);
                w.WriteEndObject();
            }
            w.WriteEndArray();

            WriteStringArray(w, "VisibilityData", s.VisibilityData);

            w.WriteStartArray("PathRequests");
            foreach (PathRequestSnapshot r in s.PathRequests)
            {
                w.WriteStartObject();
                w.WriteNumber("EntityId", r.EntityId); w.WriteNumber("FromX", r.FromX); w.WriteNumber("FromY", r.FromY);
                w.WriteNumber("ToX", r.ToX); w.WriteNumber("ToY", r.ToY); w.WriteNumber("OwnerId", r.OwnerId);
                w.WriteBoolean("Naval", r.Naval); w.WriteBoolean("CrossWalls", r.CrossWalls);
                w.WriteEndObject();
            }
            w.WriteEndArray();

            WriteKeyCounts(w, "UnitDeaths", s.UnitDeaths);
            WriteKeyCounts(w, "BuildingDestructions", s.BuildingDestructions);

            MissionSave ms = s.Mission ?? new MissionSave();
            w.WriteStartObject("Mission");
            WriteStringArray(w, "ObjectiveIds", ms.ObjectiveIds);
            WriteIntArray(w, "ObjectiveStates", ms.ObjectiveStates);
            WriteFloatArray(w, "ObjectiveProgress", ms.ObjectiveProgress);
            w.WriteStartArray("TriggerFired");
            foreach (bool fired in ms.TriggerFired) w.WriteBooleanValue(fired);
            w.WriteEndArray();
            w.WriteBoolean("Finished", ms.Finished); w.WriteBoolean("Victory", ms.Victory);
            w.WriteString("EndReasonKey", ms.EndReasonKey ?? string.Empty);
            w.WriteEndObject();

            w.WriteStartArray("Ais");
            foreach (Ai.AiDirectorState ai in s.Ais)
            {
                w.WriteStartObject();
                w.WriteNumber("OwnerId", ai.OwnerId); w.WriteNumber("WaveTimer", ai.WaveTimer); w.WriteNumber("TrainTimer", ai.TrainTimer);
                w.WriteNumber("CompositionIndex", ai.CompositionIndex); w.WriteNumber("WaveNumber", ai.WaveNumber);
                w.WriteNumber("EconomyTimer", ai.EconomyTimer); w.WriteString("PendingBuildDef", ai.PendingBuildDef ?? string.Empty);
                w.WriteNumber("PendingBuildTimeout", ai.PendingBuildTimeout); w.WriteNumber("SupportTrainTimer", ai.SupportTrainTimer);
                w.WriteNumber("SiegeTrainTimer", ai.SiegeTrainTimer); w.WriteNumber("AbilityTimer", ai.AbilityTimer);
                w.WriteNumber("RetreatTimer", ai.RetreatTimer); w.WriteNumber("ReviveTimer", ai.ReviveTimer); w.WriteNumber("SupportIndex", ai.SupportIndex); w.WriteNumber("SiegeIndex", ai.SiegeIndex);
                w.WriteEndObject();
            }
            w.WriteEndArray();
            w.WriteEndObject();
        }

        /// <summary>
        /// Writes the string array using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="name">The name</param>
        /// <param name="values">The values</param>
        private static void WriteStringArray(JsonWriter w, string name, List<string> values)
        {
            w.WriteStartArray(name);
            if (values != null) foreach (string value in values) w.WriteStringValue(value ?? string.Empty);
            w.WriteEndArray();
        }

        /// <summary>
        /// Writes the int array using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="name">The name</param>
        /// <param name="values">The values</param>
        private static void WriteIntArray(JsonWriter w, string name, List<int> values)
        {
            w.WriteStartArray(name);
            if (values != null) foreach (int value in values) w.WriteNumberValue(value);
            w.WriteEndArray();
        }

        /// <summary>
        /// Writes the float array using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="name">The name</param>
        /// <param name="values">The values</param>
        private static void WriteFloatArray(JsonWriter w, string name, List<float> values)
        {
            w.WriteStartArray(name);
            if (values != null) foreach (float value in values) w.WriteNumberValue(value);
            w.WriteEndArray();
        }

        /// <summary>
        /// Writes the key counts using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="name">The name</param>
        /// <param name="values">The values</param>
        private static void WriteKeyCounts(JsonWriter w, string name, List<KeyCountSave> values)
        {
            w.WriteStartArray(name);
            if (values != null)
            {
                foreach (KeyCountSave pair in values)
                {
                    w.WriteStartObject();
                    w.WriteString("Key", pair.Key ?? string.Empty);
                    w.WriteNumber("Count", pair.Count);
                    w.WriteEndObject();
                }
            }
            w.WriteEndArray();
        }

        // ------------------------------------------------------------------
        // JSON reading
        // ------------------------------------------------------------------

        /// <summary>
        /// Parses the save file using the specified json
        /// </summary>
        /// <param name="json">The json</param>
        /// <returns>The file</returns>
        private static SaveFile ParseSaveFile(string json)
        {
            using JsonDocument document = JsonDocument.Parse(json, JsonRead.DocumentOptions);
            SaveFile file = ReadSaveFile(document.RootElement);
            return file;
        }

        /// <summary>
        /// Reads the save file using the specified root
        /// </summary>
        /// <param name="root">The root</param>
        /// <returns>The file</returns>
        private static SaveFile ReadSaveFile(JsonElement root)
        {
            SaveFile file = new SaveFile();
            if (root.ValueKind != JsonValueKind.Object) return file;
            file.Version = Int(root, "Version", 0);
            if (Try(root, "Metadata", out JsonElement metadata) && metadata.ValueKind == JsonValueKind.Object)
            {
                SaveMetadata m = file.Metadata;
                m.MissionId = Str(metadata, "MissionId", "thermopylae");
                m.SkirmishTemplate = Str(metadata, "SkirmishTemplate", string.Empty);
                m.SkirmishFaction = Str(metadata, "SkirmishFaction", string.Empty);
                m.SkirmishDifficulty = Str(metadata, "SkirmishDifficulty", "normal");
                m.SkirmishOpponents = Int(metadata, "SkirmishOpponents", 0);
                m.SkirmishOpenSlots = Int(metadata, "SkirmishOpenSlots", 0);
                m.SkirmishOpponentFactions = Str(metadata, "SkirmishOpponentFactions", string.Empty);
                m.WorldTime = Float(metadata, "WorldTime", 0f);
                m.SimHash = Str(metadata, "SimHash", string.Empty);
                m.SavedAt = Str(metadata, "SavedAt", string.Empty);
                m.Name = Str(metadata, "Name", string.Empty);
            }

            if (Try(root, "State", out JsonElement state) && state.ValueKind == JsonValueKind.Object)
            {
                file.State = ReadState(state);
            }

            return file;
        }

        /// <summary>
        /// Reads the state using the specified s
        /// </summary>
        /// <param name="s">The </param>
        /// <returns>The st</returns>
        private static SaveState ReadState(JsonElement s)
        {
            SaveState st = new SaveState();
            st.Tick = Int(s, "Tick", 0);
            st.Time = Float(s, "Time", 0f);
            st.NextId = Int(s, "NextId", 1);
            st.RngState = ULong(s, "RngState", 0UL);
            st.HumanPlayerId = Int(s, "HumanPlayerId", 0);
            st.Ended = Bool(s, "Ended", false);
            st.Victory = Bool(s, "Victory", false);
            st.PathBudget = Int(s, "PathBudget", 24);

            foreach (JsonElement e in Arr(s, "Players"))
            {
                PlayerSave p = new PlayerSave();
                p.Id = Int(e, "Id", 0); p.Name = Str(e, "Name", string.Empty); p.Faction = Str(e, "Faction", string.Empty);
                p.IsHuman = Bool(e, "IsHuman", false); p.Team = Int(e, "Team", 0);
                p.Gold = Float(e, "Gold", 0f); p.Wood = Float(e, "Wood", 0f); p.Food = Float(e, "Food", 0f);
                p.TotalGoldCollected = Float(e, "TotalGoldCollected", 0f); p.TotalWoodCollected = Float(e, "TotalWoodCollected", 0f);
                p.TotalFoodCollected = Float(e, "TotalFoodCollected", 0f); p.StarvationTimer = Float(e, "StarvationTimer", 0f);
                p.Starving = Bool(e, "Starving", false); p.HungerAlerted = Bool(e, "HungerAlerted", false); p.Defeated = Bool(e, "Defeated", false);
                p.LastStorageWarningTime = Float(e, "LastStorageWarningTime", -100f); p.AutoSalvage = Bool(e, "AutoSalvage", false);
                p.AutoRepair = Bool(e, "AutoRepair", false); p.ArmorBonus = Float(e, "ArmorBonus", 0f);
                p.GatherMultiplier = Float(e, "GatherMultiplier", 1f); p.DamageMultiplier = Float(e, "DamageMultiplier", 1f);
                p.RangedDamageMultiplier = Float(e, "RangedDamageMultiplier", 1f); p.SiegeDamageMultiplier = Float(e, "SiegeDamageMultiplier", 1f);
                p.SpeedBonus = Float(e, "SpeedBonus", 0f); p.SightBonus = Float(e, "SightBonus", 0f); p.AbilityBonus = Float(e, "AbilityBonus", 0f);
                p.BuildSpeedBonus = Float(e, "BuildSpeedBonus", 0f); p.UpkeepReduction = Float(e, "UpkeepReduction", 0f);
                p.Techs = StrList(e, "Techs"); p.AvailableEquipment = StrList(e, "AvailableEquipment");
                p.CraftedEquipment = StrList(e, "CraftedEquipment"); p.FallenHeroes = StrList(e, "FallenHeroes");
                p.UnlockedUnits = StrList(e, "UnlockedUnits");
                p.LootStock = KeyCounts(e, "LootStock");
                st.Players.Add(p);
            }

            foreach (JsonElement e in Arr(s, "Units"))
            {
                UnitSave u = new UnitSave();
                u.Id = Int(e, "Id", 0); u.OwnerId = Int(e, "OwnerId", 0); u.DefId = Str(e, "DefId", string.Empty);
                u.PosX = Float(e, "PosX", 0f); u.PosY = Float(e, "PosY", 0f); u.PrevPosX = Float(e, "PrevPosX", u.PosX); u.PrevPosY = Float(e, "PrevPosY", u.PosY);
                u.Facing = Float(e, "Facing", 0f); u.FormationFacing = Float(e, "FormationFacing", 0f);
                u.HasFormationFacing = Bool(e, "HasFormationFacing", false);
                u.Hp = Float(e, "Hp", 0f); u.MaxHp = Float(e, "MaxHp", 0f);
                u.State = Int(e, "State", 0); u.Order = Int(e, "Order", 0);
                u.DestinationX = Float(e, "DestinationX", 0f); u.DestinationY = Float(e, "DestinationY", 0f); u.TargetId = Int(e, "TargetId", -1);
                u.Path = IntList(e, "Path"); u.HasPath = Bool(e, "HasPath", false); u.PathIndex = Int(e, "PathIndex", 0);
                u.DirectMove = Bool(e, "DirectMove", false); u.PathPending = Bool(e, "PathPending", false);
                u.PathTargetX = Float(e, "PathTargetX", 0f); u.PathTargetY = Float(e, "PathTargetY", 0f);
                u.Formation = Int(e, "Formation", 0); u.AttackCooldown = Float(e, "AttackCooldown", 0f);
                u.AttackTimer = Float(e, "AttackTimer", 0f); u.AttackWindup = Float(e, "AttackWindup", 0f);
                u.AcquisitionTimer = Float(e, "AcquisitionTimer", 0f); u.RetaliateTimer = Float(e, "RetaliateTimer", 0f);
                u.LastAttackerId = Int(e, "LastAttackerId", -1); u.CarryAmount = Float(e, "CarryAmount", 0f);
                u.CarryNodeId = Int(e, "CarryNodeId", -1); u.ReturnNodeId = Int(e, "ReturnNodeId", -1);
                u.ReturningCargo = Bool(e, "ReturningCargo", false); u.WorkBuildingId = Int(e, "WorkBuildingId", -1);
                u.GatherTimer = Float(e, "GatherTimer", 0f); u.BuildTimer = Float(e, "BuildTimer", 0f);
                u.LoadoutPrimary = Str(e, "LoadoutPrimary", string.Empty); u.LoadoutSecondary = Str(e, "LoadoutSecondary", string.Empty);
                u.LoadoutShield = Str(e, "LoadoutShield", string.Empty);
                u.IsRetraining = Bool(e, "IsRetraining", false); u.RetrainRemaining = Float(e, "RetrainRemaining", 0f);
                u.RetrainTotal = Float(e, "RetrainTotal", 0f); u.RetrainLoadoutPrimary = Str(e, "RetrainLoadoutPrimary", string.Empty);
                u.RetrainLoadoutSecondary = Str(e, "RetrainLoadoutSecondary", string.Empty);
                u.RetrainLoadoutShield = Str(e, "RetrainLoadoutShield", string.Empty);
                u.RetrainBuildingId = Int(e, "RetrainBuildingId", -1);
                u.WeaponPreference = Int(e, "WeaponPreference", 0);
                foreach (JsonElement se in Arr(e, "Statuses"))
                {
                    u.Statuses.Add(new StatusSave
                    {
                        Kind = Int(se, "Kind", 0), TimeLeft = Float(se, "TimeLeft", 0f),
                        Magnitude = Float(se, "Magnitude", 0f), SourceOwnerId = Int(se, "SourceOwnerId", -1)
                    });
                }
                u.QueuedMoveX = FloatList(e, "QueuedMoveX"); u.QueuedMoveY = FloatList(e, "QueuedMoveY");
                u.Stance = Int(e, "Stance", 1); u.AnchorX = Float(e, "AnchorX", 0f); u.AnchorY = Float(e, "AnchorY", 0f); u.HasAnchor = Bool(e, "HasAnchor", false);
                u.BuffDamageMultiplier = Float(e, "BuffDamageMultiplier", 1f); u.BuffDamageUntil = Float(e, "BuffDamageUntil", 0f);
                u.AbilityCooldownLeft = Float(e, "AbilityCooldownLeft", 0f); u.AbilityBuffUntil = Float(e, "AbilityBuffUntil", 0f);
                u.AbilityBuffMultiplier = Float(e, "AbilityBuffMultiplier", 1f); u.Xp = Float(e, "Xp", 0f); u.Level = Int(e, "Level", 1);
                u.VeteranLevel = Int(e, "VeteranLevel", 1); u.VeterancyXp = Float(e, "VeterancyXp", 0f); u.PendingSkillPicks = Int(e, "PendingSkillPicks", 0);
                u.LearnedHeroSkills = StrList(e, "LearnedHeroSkills"); u.SkillDamageBonus = Float(e, "SkillDamageBonus", 0f);
                u.SkillAuraBonus = Float(e, "SkillAuraBonus", 0f); u.SkillAuraRadius = Float(e, "SkillAuraRadius", 0f);
                u.SkillArmorBonus = Float(e, "SkillArmorBonus", 0f); u.SkillAbilityRadiusBonus = Float(e, "SkillAbilityRadiusBonus", 0f);
                u.SkillCooldownReduction = Float(e, "SkillCooldownReduction", 0f); u.SkillAbilityPowerBonus = Float(e, "SkillAbilityPowerBonus", 0f);
                u.AnimPhase = Float(e, "AnimPhase", 0f); u.HitFlash = Float(e, "HitFlash", 0f); u.IsDead = Bool(e, "IsDead", false);
                u.BoardedIn = Int(e, "BoardedIn", -1); u.Passengers = IntList(e, "Passengers"); u.CrewOf = Int(e, "CrewOf", -1);
                u.CrewUnitIds = IntList(e, "CrewUnitIds"); u.ChargeTravel = Float(e, "ChargeTravel", 0f);
                u.GarrisonBuildingId = Int(e, "GarrisonBuildingId", -1);
                st.Units.Add(u);
            }

            foreach (JsonElement e in Arr(s, "Buildings"))
            {
                BuildingSave b = new BuildingSave();
                b.Id = Int(e, "Id", 0); b.OwnerId = Int(e, "OwnerId", 0); b.DefId = Str(e, "DefId", string.Empty);
                b.BaseDefId = Str(e, "BaseDefId", b.DefId); b.UpgradingTo = Str(e, "UpgradingTo", string.Empty);
                b.UpgradeRemaining = Float(e, "UpgradeRemaining", 0f); b.UpgradeTotal = Float(e, "UpgradeTotal", 0f);
                b.Col = Int(e, "Col", 0); b.Row = Int(e, "Row", 0); b.Hp = Float(e, "Hp", 0f); b.MaxHp = Float(e, "MaxHp", 0f);
                b.Complete = Bool(e, "Complete", false); b.BuildProgress = Float(e, "BuildProgress", 0f);
                b.Workers = IntList(e, "Workers");
                foreach (JsonElement qe in Arr(e, "Queue"))
                {
                    QueueSave q = new QueueSave
                    {
                        Kind = Int(qe, "Kind", 0), DefId = Str(qe, "DefId", string.Empty), Remaining = Float(qe, "Remaining", 0f),
                        Total = Float(qe, "Total", 0f), HasCustomLoadout = Bool(qe, "HasCustomLoadout", false),
                        RefundGold = Int(qe, "RefundGold", 0), RefundWood = Int(qe, "RefundWood", 0), RefundFood = Int(qe, "RefundFood", 0)
                    };
                    if (q.HasCustomLoadout)
                    {
                        q.LoadoutPrimary = Str(qe, "LoadoutPrimary", string.Empty); q.LoadoutSecondary = Str(qe, "LoadoutSecondary", string.Empty);
                        q.LoadoutShield = Str(qe, "LoadoutShield", string.Empty);
                    }
                    q.StockPieces = StrList(qe, "StockPieces");
                    b.Queue.Add(q);
                }
                b.HasRally = Bool(e, "HasRally", false); b.RallyX = Float(e, "RallyX", 0f); b.RallyY = Float(e, "RallyY", 0f);
                b.GoldNodeId = Int(e, "GoldNodeId", -1); b.UnderAttackAlerted = Bool(e, "UnderAttackAlerted", false);
                b.BurnTime = Float(e, "BurnTime", 0f); b.IsDead = Bool(e, "IsDead", false);
                b.GateOpen = Bool(e, "GateOpen", false); b.AttackCooldown = Float(e, "AttackCooldown", 0f);
                b.Garrison = IntList(e, "Garrison");
                st.Buildings.Add(b);
            }

            foreach (JsonElement e in Arr(s, "Nodes"))
            {
                st.Nodes.Add(new NodeSave
                {
                    Id = Int(e, "Id", 0), Kind = Str(e, "Kind", "wood"), Col = Int(e, "Col", 0), Row = Int(e, "Row", 0),
                    Amount = Float(e, "Amount", 0f), MaxAmount = Float(e, "MaxAmount", 0f), Depleted = Bool(e, "Depleted", false),
                    Covered = Bool(e, "Covered", false), ReservedBy = Int(e, "ReservedBy", -1),
                    Species = Str(e, "Species", string.Empty), PosX = Float(e, "PosX", 0f), PosY = Float(e, "PosY", 0f),
                    HomeX = Float(e, "HomeX", 0f), HomeY = Float(e, "HomeY", 0f), TargetX = Float(e, "TargetX", 0f),
                    TargetY = Float(e, "TargetY", 0f), IdleTimer = Float(e, "IdleTimer", 0f), Facing = Float(e, "Facing", 0f)
                });
            }

            foreach (JsonElement e in Arr(s, "Corpses"))
            {
                st.Corpses.Add(new CorpseSave
                {
                    Id = Int(e, "Id", 0), PosX = Float(e, "PosX", 0f), PosY = Float(e, "PosY", 0f), VictimOwnerId = Int(e, "VictimOwnerId", 0),
                    LoadoutPrimary = Str(e, "LoadoutPrimary", string.Empty), LoadoutSecondary = Str(e, "LoadoutSecondary", string.Empty),
                    LoadoutShield = Str(e, "LoadoutShield", string.Empty), TimeLeft = Float(e, "TimeLeft", 0f), Removed = Bool(e, "Removed", false)
                });
            }

            foreach (JsonElement e in Arr(s, "Pulses"))
            {
                st.Pulses.Add(new PulseSave
                {
                    OwnerId = Int(e, "OwnerId", 0), CenterX = Float(e, "CenterX", 0f), CenterY = Float(e, "CenterY", 0f),
                    Radius = Float(e, "Radius", 0f), ExpireTime = Float(e, "ExpireTime", 0f)
                });
            }

            foreach (JsonElement e in Arr(s, "HealingZones"))
            {
                st.HealingZones.Add(new HealingZoneSave
                {
                    Id = Int(e, "Id", 0), OwnerId = Int(e, "OwnerId", 0), PosX = Float(e, "PosX", 0f), PosY = Float(e, "PosY", 0f),
                    Radius = Float(e, "Radius", 0f), TimeLeft = Float(e, "TimeLeft", 0f), HealPerSecond = Float(e, "HealPerSecond", 0f)
                });
            }

            st.VisibilityData = StrList(s, "VisibilityData");

            foreach (JsonElement e in Arr(s, "PathRequests"))
            {
                st.PathRequests.Add(new PathRequestSnapshot
                {
                    EntityId = Int(e, "EntityId", 0), FromX = Float(e, "FromX", 0f), FromY = Float(e, "FromY", 0f),
                    ToX = Float(e, "ToX", 0f), ToY = Float(e, "ToY", 0f), OwnerId = Int(e, "OwnerId", -1),
                    Naval = Bool(e, "Naval", false), CrossWalls = Bool(e, "CrossWalls", false)
                });
            }

            st.UnitDeaths = KeyCounts(s, "UnitDeaths");
            st.BuildingDestructions = KeyCounts(s, "BuildingDestructions");

            if (Try(s, "Mission", out JsonElement mission) && mission.ValueKind == JsonValueKind.Object)
            {
                st.Mission.ObjectiveIds = StrList(mission, "ObjectiveIds");
                st.Mission.ObjectiveStates = IntList(mission, "ObjectiveStates");
                st.Mission.ObjectiveProgress = FloatList(mission, "ObjectiveProgress");
                foreach (JsonElement fired in Arr(mission, "TriggerFired"))
                {
                    st.Mission.TriggerFired.Add(fired.ValueKind == JsonValueKind.True);
                }
                st.Mission.Finished = Bool(mission, "Finished", false);
                st.Mission.Victory = Bool(mission, "Victory", false);
                st.Mission.EndReasonKey = Str(mission, "EndReasonKey", string.Empty);
            }

            foreach (JsonElement e in Arr(s, "Ais"))
            {
                st.Ais.Add(new Ai.AiDirectorState
                {
                    OwnerId = Int(e, "OwnerId", 0), WaveTimer = Float(e, "WaveTimer", 0f), TrainTimer = Float(e, "TrainTimer", 1f),
                    CompositionIndex = Int(e, "CompositionIndex", 0), WaveNumber = Int(e, "WaveNumber", 0),
                    EconomyTimer = Float(e, "EconomyTimer", 0f), PendingBuildDef = Str(e, "PendingBuildDef", string.Empty),
                    PendingBuildTimeout = Float(e, "PendingBuildTimeout", 0f), SupportTrainTimer = Float(e, "SupportTrainTimer", 3f),
                    SiegeTrainTimer = Float(e, "SiegeTrainTimer", 5f), AbilityTimer = Float(e, "AbilityTimer", 1.5f),
                    RetreatTimer = Float(e, "RetreatTimer", 1f), ReviveTimer = Float(e, "ReviveTimer", 4f),
                    SupportIndex = Int(e, "SupportIndex", 0), SiegeIndex = Int(e, "SiegeIndex", 0)
                });
            }

            return st;
        }

        /// <summary>
        /// Tries the parent
        /// </summary>
        /// <param name="parent">The parent</param>
        /// <param name="name">The name</param>
        /// <param name="value">The value</param>
        /// <returns>The bool</returns>
        private static bool Try(JsonElement parent, string name, out JsonElement value)
        {
            if (parent.ValueKind == JsonValueKind.Object && parent.TryGetProperty(name, out value))
            {
                return true;
            }

            value = default;
            return false;
        }

        /// <summary>
        /// Strs the parent
        /// </summary>
        /// <param name="parent">The parent</param>
        /// <param name="name">The name</param>
        /// <param name="fallback">The fallback</param>
        /// <returns>The string</returns>
        private static string Str(JsonElement parent, string name, string fallback)
            => Try(parent, name, out JsonElement value) && value.ValueKind == JsonValueKind.String ? value.GetString() : fallback;

        /// <summary>
        /// Ints the parent
        /// </summary>
        /// <param name="parent">The parent</param>
        /// <param name="name">The name</param>
        /// <param name="fallback">The fallback</param>
        /// <returns>The int</returns>
        private static int Int(JsonElement parent, string name, int fallback)
            => Try(parent, name, out JsonElement value) && value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out int result) ? result : fallback;

        /// <summary>
        /// Us the long using the specified parent
        /// </summary>
        /// <param name="parent">The parent</param>
        /// <param name="name">The name</param>
        /// <param name="fallback">The fallback</param>
        /// <returns>The ulong</returns>
        private static ulong ULong(JsonElement parent, string name, ulong fallback)
            => Try(parent, name, out JsonElement value) && value.ValueKind == JsonValueKind.Number && value.TryGetUInt64(out ulong result) ? result : fallback;

        /// <summary>
        /// Floats the parent
        /// </summary>
        /// <param name="parent">The parent</param>
        /// <param name="name">The name</param>
        /// <param name="fallback">The fallback</param>
        /// <returns>The float</returns>
        private static float Float(JsonElement parent, string name, float fallback)
            => Try(parent, name, out JsonElement value) && value.ValueKind == JsonValueKind.Number ? (float) value.GetDouble() : fallback;

        /// <summary>
        /// Bools the parent
        /// </summary>
        /// <param name="parent">The parent</param>
        /// <param name="name">The name</param>
        /// <param name="fallback">The fallback</param>
        /// <returns>The bool</returns>
        private static bool Bool(JsonElement parent, string name, bool fallback)
            => Try(parent, name, out JsonElement value) && (value.ValueKind == JsonValueKind.True || value.ValueKind == JsonValueKind.False) ? value.GetBoolean() : fallback;

        /// <summary>
        /// Arrs the parent
        /// </summary>
        /// <param name="parent">The parent</param>
        /// <param name="name">The name</param>
        /// <returns>The list</returns>
        private static List<JsonElement> Arr(JsonElement parent, string name)
        {
            List<JsonElement> list = new List<JsonElement>();
            if (Try(parent, name, out JsonElement value) && value.ValueKind == JsonValueKind.Array)
            {
                foreach (JsonElement item in value.EnumerateArray()) list.Add(item);
            }

            return list;
        }

        /// <summary>
        /// Strs the list using the specified parent
        /// </summary>
        /// <param name="parent">The parent</param>
        /// <param name="name">The name</param>
        /// <returns>The list</returns>
        private static List<string> StrList(JsonElement parent, string name)
        {
            List<string> list = new List<string>();
            foreach (JsonElement item in Arr(parent, name))
            {
                if (item.ValueKind == JsonValueKind.String) list.Add(item.GetString());
            }

            return list;
        }

        /// <summary>
        /// Ints the list using the specified parent
        /// </summary>
        /// <param name="parent">The parent</param>
        /// <param name="name">The name</param>
        /// <returns>The list</returns>
        private static List<int> IntList(JsonElement parent, string name)
        {
            List<int> list = new List<int>();
            foreach (JsonElement item in Arr(parent, name))
            {
                if (item.ValueKind == JsonValueKind.Number && item.TryGetInt32(out int value)) list.Add(value);
            }

            return list;
        }

        /// <summary>
        /// Floats the list using the specified parent
        /// </summary>
        /// <param name="parent">The parent</param>
        /// <param name="name">The name</param>
        /// <returns>The list</returns>
        private static List<float> FloatList(JsonElement parent, string name)
        {
            List<float> list = new List<float>();
            foreach (JsonElement item in Arr(parent, name))
            {
                if (item.ValueKind == JsonValueKind.Number) list.Add((float) item.GetDouble());
            }

            return list;
        }

        /// <summary>
        /// Keys the counts using the specified parent
        /// </summary>
        /// <param name="parent">The parent</param>
        /// <param name="name">The name</param>
        /// <returns>The list</returns>
        private static List<KeyCountSave> KeyCounts(JsonElement parent, string name)
        {
            List<KeyCountSave> list = new List<KeyCountSave>();
            foreach (JsonElement item in Arr(parent, name))
            {
                if (item.ValueKind != JsonValueKind.Object) continue;
                list.Add(new KeyCountSave { Key = Str(item, "Key", string.Empty), Count = Int(item, "Count", 0) });
            }

            return list;
        }
    }
}
