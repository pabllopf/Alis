// --------------------------------------------------------------------------
//  File:SurvivalGame.Persistence.cs
//  Alis: WILDERNESS - The Last Survivor - save capture and load restoration
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Definition;

namespace Alis.Sample.Survival
{
    /// <summary>
    /// The survival game class
    /// </summary>
    public sealed partial class SurvivalGame
    {
        /// <summary>Saves the current run to the configured save file.</summary>
        /// <returns>True on success.</returns>
        public bool SaveGame()
        {
            return SaveGame(false);
        }

        /// <summary>Saves the current run, optionally without UI feedback.</summary>
        /// <param name="silent">True for autosave.</param>
        /// <returns>True on success.</returns>
        public bool SaveGame(bool silent)
        {
            if (_screen != SurvivalScreen.Playing && _screen != SurvivalScreen.Paused)
            {
                return false;
            }

            SurvivalSaveData data = CaptureSaveData();
            bool ok = _saveManager.Save(data);
            if (!silent)
            {
                ShowNotice(ok ? "GAME SAVED" : "SAVE FAILED", 1.6f);
                QueueSound(ok ? "ui_click" : "ui_deny");
            }

            return ok;
        }

        /// <summary>Loads the latest save file and restores the run.</summary>
        /// <returns>True on success.</returns>
        public bool LoadGame()
        {
            SurvivalSaveData data = _saveManager.Load();
            if (data == null)
            {
                return false;
            }

            BuildWorld(data.Seed, false);
            _selectedSeed = data.Seed;
            _screen = SurvivalScreen.Playing;
            _panel = SurvivalPanel.None;
            _placementKind = null;
            _openStructure = null;
            _resourceOverrides.Clear();
            for (int i = 0; i < data.Resources.Count; i++)
            {
                SavedResource r = data.Resources[i];
                if (!string.IsNullOrEmpty(r.Id))
                {
                    _resourceOverrides[r.Id] = new SavedResource
                    {
                        Id = r.Id,
                        YieldsRemaining = r.YieldsRemaining,
                        RespawnTimer = r.RespawnTimer
                    };
                }
            }

            SurvivalPlayer p = _player;
            p.X = data.PlayerX;
            p.Y = data.PlayerY;
            p.Facing = data.Facing;
            p.SetHealth(data.Health);
            p.Hunger = Math.Max(0f, Math.Min(SurvivalConfig.MaxHunger, data.Hunger));
            p.Thirst = Math.Max(0f, Math.Min(SurvivalConfig.MaxThirst, data.Thirst));
            p.Energy = Math.Max(0f, Math.Min(SurvivalConfig.MaxEnergy, data.Energy));
            p.Temperature = data.Temperature;
            p.PoisonTimer = Math.Max(0f, data.PoisonTimer);
            p.SelectedHotbar = Math.Max(0, Math.Min(SurvivalConfig.HotbarSlots - 1, data.SelectedHotbar));
            p.Dead = false;
            p.Sleeping = false;
            p.AnimTime = 0f;
            p.ActionTimer = 0f;
            p.AttackCooldown = 0f;
            p.AttackTimer = 0f;
            p.AttackHitDone = false;
            p.DodgeTimer = 0f;
            p.InvulnerableTimer = 0f;
            p.HurtTimer = 0f;
            p.FootstepTimer = 0f;
            p.SleepTimer = 0f;
            p.AnimState = PlayerAnimState.Idle;
            p.HasRespawnBed = data.HasRespawnBed;
            p.RespawnX = data.RespawnX;
            p.RespawnY = data.RespawnY;
            p.Inventory.Clear();
            int slotCount = Math.Min(p.Inventory.Capacity, data.Inventory.Count);
            for (int i = 0; i < slotCount; i++)
            {
                p.Inventory.LoadSlot(i, ToInventorySlot(data.Inventory[i]));
            }

            if (data.ArmorSlot != null)
            {
                p.ArmorSlot.CopyFrom(ToInventorySlot(data.ArmorSlot));
            }
            else
            {
                p.ArmorSlot.Clear();
            }

            _progression.Restore(data.Tier, data.CraftedCount, data.StructuresBuilt, data.HasIronOre,
                data.HasSmeltedIngot);
            _clock.SetState(data.DayNumber, data.ClockTime, data.ClockTotal);
            _weather.RestoreState(data.Weather, data.WeatherTimeRemaining);
            _daysSurvived = data.DaysSurvived;
            _resourcesGathered = data.ResourcesGathered;
            _enemiesDefeated = data.EnemiesDefeated;
            _animalsHunted = data.AnimalsHunted;
            _lastPhase = _clock.Phase;
            _lastDay = _clock.DayNumber;

            _structures.Clear();
            _nextStructureId = 1;
            for (int i = 0; i < data.Structures.Count; i++)
            {
                SavedStructure saved = data.Structures[i];
                StructureEntity entity = new StructureEntity
                {
                    Id = saved.Id,
                    Kind = saved.Kind,
                    X = saved.X,
                    Y = saved.Y,
                    Rotation = ((saved.Rotation % 4) + 4) % 4,
                    Lit = saved.Lit,
                    Open = saved.Open,
                    AnimationTime = 0f,
                    JobRecipeId = saved.JobRecipeId ?? string.Empty,
                    JobTimer = saved.JobTimer,
                    JobTotal = saved.JobTotal,
                    JobResultItemId = saved.JobResultItemId ?? string.Empty,
                    JobResultCount = saved.JobResultCount
                };
                entity.EnsureStorage();
                if (entity.Storage != null && saved.Storage != null)
                {
                    int count = Math.Min(entity.Storage.Capacity, saved.Storage.Count);
                    for (int k = 0; k < count; k++)
                    {
                        entity.Storage.LoadSlot(k, ToInventorySlot(saved.Storage[k]));
                    }
                }

                _structures.Add(entity);
                if (entity.Id >= _nextStructureId)
                {
                    _nextStructureId = entity.Id + 1;
                }
            }

            _discoveredChunks.Clear();
            for (int i = 0; i < data.DiscoveredChunks.Count; i++)
            {
                _discoveredChunks.Add(data.DiscoveredChunks[i]);
            }

            _discoveredBiomes.Clear();
            for (int i = 0; i < data.DiscoveredBiomes.Count; i++)
            {
                int value = data.DiscoveredBiomes[i];
                if (Enum.IsDefined(typeof(BiomeType), value))
                {
                    _discoveredBiomes.Add((BiomeType) value);
                }
            }

            for (int i = 0; i < _map.PointsOfInterest.Count; i++)
            {
                PointOfInterest poi = _map.PointsOfInterest[i];
                int cx = (int) Math.Floor(poi.X / SurvivalConfig.ChunkPixels);
                int cy = (int) Math.Floor(poi.Y / SurvivalConfig.ChunkPixels);
                poi.Discovered = IsChunkDiscovered(cx, cy);
            }

            _enemies.Clear();
            _drops.Clear();
            _activeResources.Clear();
            _activeAnimals.Clear();
            _activeResourceById.Clear();
            _effects.Clear();
            _chunks.RefreshAround(p.X, p.Y, OnChunkLoaded, OnChunkUnloaded);
            RefreshDynamicBlockedTiles();
            _cameraX = Math.Max(SurvivalConfig.DesignWidth * 0.5f,
                Math.Min(_map.PixelWidth - SurvivalConfig.DesignWidth * 0.5f, p.X));
            _cameraY = Math.Max(SurvivalConfig.DesignHeight * 0.5f,
                Math.Min(_map.PixelHeight - SurvivalConfig.DesignHeight * 0.5f, p.Y));
            _craftRecipe = null;
            _craftTimer = 0f;
            _craftTotal = 0f;
            _interactHeld = false;
            _fishingActive = false;
            _gatherNode = null;
            _gatherProgress = 0f;
            _autoSaveTimer = 0f;
            _shakeTime = 0f;
            _shakeX = 0f;
            _shakeY = 0f;
            _lastRainIntensity = _weather.RainIntensity;
            ReleaseInputStates();
            MarkCurrentChunkDiscovered();
            ShowBanner("GAME LOADED  -  DAY " + _clock.DayNumber, 2.2f);
            return true;
        }

        /// <summary>
        /// Captures the save data
        /// </summary>
        /// <returns>The data</returns>
        private SurvivalSaveData CaptureSaveData()
        {
            for (int i = 0; i < _activeResources.Count; i++)
            {
                ResourceNode node = _activeResources[i];
                if (node.YieldsRemaining < node.MaxYields || node.RespawnTimer > 0f)
                {
                    RecordResourceState(node);
                }
            }

            SurvivalSaveData data = new SurvivalSaveData
            {
                Seed = _seed,
                PlayerX = _player.X,
                PlayerY = _player.Y,
                Facing = _player.Facing,
                Health = _player.Health,
                Hunger = _player.Hunger,
                Thirst = _player.Thirst,
                Energy = _player.Energy,
                Temperature = _player.Temperature,
                PoisonTimer = _player.PoisonTimer,
                SelectedHotbar = _player.SelectedHotbar,
                DayNumber = _clock.DayNumber,
                ClockTime = _clock.TimeInCycle,
                ClockTotal = _clock.TotalElapsed,
                Weather = _weather.Weather,
                WeatherTimeRemaining = _weather.TimeRemaining,
                ArmorSlot = ToSavedSlot(_player.ArmorSlot),
                Tier = _progression.Tier,
                CraftedCount = _progression.CraftedCount,
                StructuresBuilt = _progression.StructuresBuilt,
                HasIronOre = _progression.HasIronOre,
                HasSmeltedIngot = _progression.HasSmeltedIngot,
                ResourcesGathered = _resourcesGathered,
                EnemiesDefeated = _enemiesDefeated,
                AnimalsHunted = _animalsHunted,
                DaysSurvived = _daysSurvived,
                HasRespawnBed = _player.HasRespawnBed,
                RespawnX = _player.RespawnX,
                RespawnY = _player.RespawnY
            };

            for (int i = 0; i < _player.Inventory.Capacity; i++)
            {
                data.Inventory.Add(ToSavedSlot(_player.Inventory.GetSlot(i)));
            }

            for (int i = 0; i < _structures.Count; i++)
            {
                StructureEntity s = _structures[i];
                SavedStructure ss = new SavedStructure
                {
                    Id = s.Id,
                    Kind = s.Kind,
                    X = s.X,
                    Y = s.Y,
                    Rotation = s.Rotation,
                    Lit = s.Lit,
                    Open = s.Open,
                    JobRecipeId = s.JobRecipeId,
                    JobTimer = s.JobTimer,
                    JobTotal = s.JobTotal,
                    JobResultItemId = s.JobResultItemId,
                    JobResultCount = s.JobResultCount
                };
                if (s.Storage != null)
                {
                    for (int k = 0; k < s.Storage.Capacity; k++)
                    {
                        ss.Storage.Add(ToSavedSlot(s.Storage.GetSlot(k)));
                    }
                }

                data.Structures.Add(ss);
            }

            foreach (KeyValuePair<string, SavedResource> pair in _resourceOverrides)
            {
                SavedResource r = pair.Value;
                if (r == null || string.IsNullOrEmpty(r.Id))
                {
                    continue;
                }

                data.Resources.Add(new SavedResource
                {
                    Id = r.Id,
                    YieldsRemaining = r.YieldsRemaining,
                    RespawnTimer = r.RespawnTimer
                });
            }

            foreach (int key in _discoveredChunks)
            {
                data.DiscoveredChunks.Add(key);
            }

            data.DiscoveredChunks.Sort();
            foreach (BiomeType biome in _discoveredBiomes)
            {
                data.DiscoveredBiomes.Add((int) biome);
            }

            data.DiscoveredBiomes.Sort();
            return data;
        }

        /// <summary>
        /// Returns the saved slot using the specified slot
        /// </summary>
        /// <param name="slot">The slot</param>
        /// <returns>The saved slot</returns>
        private static SavedSlot ToSavedSlot(InventorySlot slot)
        {
            if (slot == null)
            {
                return new SavedSlot();
            }

            return new SavedSlot
            {
                ItemId = slot.ItemId,
                Count = slot.Count,
                Durability = slot.Durability,
                Charges = slot.Charges,
                Age = slot.Age,
                Contaminated = slot.Contaminated
            };
        }

        /// <summary>
        /// Returns the inventory slot using the specified saved
        /// </summary>
        /// <param name="saved">The saved</param>
        /// <returns>The slot</returns>
        private static InventorySlot ToInventorySlot(SavedSlot saved)
        {
            InventorySlot slot = new InventorySlot();
            if (saved == null)
            {
                return slot;
            }

            slot.ItemId = saved.ItemId ?? string.Empty;
            slot.Count = saved.Count;
            slot.Durability = saved.Durability;
            slot.Charges = saved.Charges;
            slot.Age = saved.Age;
            slot.Contaminated = saved.Contaminated;
            return slot;
        }
    }
}
