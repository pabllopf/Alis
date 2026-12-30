// --------------------------------------------------------------------------
//  File:SurvivalGame.Build.cs
//  Alis: WILDERNESS - The Last Survivor - building placement, chests and stations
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
        /// <summary>Opens the structure selection panel.</summary>
        public void OpenBuildPanel()
        {
            if (_screen != SurvivalScreen.Playing || _player.Dead)
            {
                return;
            }

            _panel = SurvivalPanel.Build;
            _placementKind = null;
            _buildSelectionIndex = 0;
            ReleaseInputStates();
            QueueSound("ui_click");
        }

        /// <summary>Toggles the build selection panel.</summary>
        public void ToggleBuildPanel()
        {
            if (_panel == SurvivalPanel.Build)
            {
                ClosePanel();
            }
            else if (_placementKind.HasValue)
            {
                CancelPlacement();
            }
            else
            {
                OpenBuildPanel();
            }
        }

        /// <summary>Toggles the map panel.</summary>
        public void ToggleMapPanel()
        {
            if (_panel == SurvivalPanel.Map)
            {
                ClosePanel();
            }
            else if (_screen == SurvivalScreen.Playing)
            {
                _panel = SurvivalPanel.Map;
                _placementKind = null;
                ReleaseInputStates();
                QueueSound("ui_click");
            }
        }

        /// <summary>Moves structure selection in the build panel.</summary>
        /// <param name="delta">Delta.</param>
        public void MoveBuildSelection(int delta)
        {
            int count = StructureCatalog.Order.Length;
            int next = (_buildSelectionIndex + delta) % count;
            if (next < 0)
            {
                next += count;
            }

            _buildSelectionIndex = next;
            QueueSound("ui_click");
        }

        /// <summary>Selects a build panel entry.</summary>
        /// <param name="index">Index 0..9.</param>
        public void SelectBuildIndex(int index)
        {
            int count = StructureCatalog.Order.Length;
            _buildSelectionIndex = Math.Max(0, Math.Min(count - 1, index));
            QueueSound("ui_click");
        }

        /// <summary>Gets the selected structure kind in the build panel.</summary>
        /// <returns>Structure kind.</returns>
        public StructureKind GetSelectedBuildStructure()
        {
            return StructureCatalog.Order[Math.Max(0, Math.Min(StructureCatalog.Order.Length - 1,
                _buildSelectionIndex))];
        }

        /// <summary>Checks whether the player carries a usable wooden hammer.</summary>
        /// <returns>True when hammer present.</returns>
        public bool HasWoodenHammer()
        {
            return _player.Inventory.FindToolSlot(ToolKind.Hammer) >= 0;
        }

        /// <summary>Begins placement mode for a structure kind.</summary>
        /// <param name="kind">Structure kind.</param>
        /// <returns>True when placement mode started.</returns>
        public bool BeginPlacement(StructureKind kind)
        {
            if (_screen != SurvivalScreen.Playing || _player.Dead)
            {
                return false;
            }

            if (!HasWoodenHammer())
            {
                ShowNotice("REQUIRES WOODEN HAMMER", 1.7f);
                QueueSound("ui_deny");
                return false;
            }

            RecipeDef recipe = RecipeDatabase.GetForStructure(kind);
            if (recipe != null && !_progression.IsTierUnlocked(recipe.RequiredTier))
            {
                ShowNotice("LOCKED - REQUIRES " + recipe.RequiredTier.ToString().ToUpperInvariant() + " TIER", 1.8f);
                QueueSound("ui_deny");
                return false;
            }

            _panel = SurvivalPanel.None;
            _placementKind = kind;
            _placementRotation = 0;
            _openStructure = null;
            ReleaseInputStates();
            QueueSound("ui_click");
            return true;
        }

        /// <summary>Rotates current placement preview quarter turn clockwise.</summary>
        public void RotatePlacement()
        {
            if (!_placementKind.HasValue)
            {
                return;
            }

            _placementRotation = (_placementRotation + 1) & 3;
            QueueSound("ui_click");
        }

        /// <summary>Cancels placement mode.</summary>
        public void CancelPlacement()
        {
            _placementKind = null;
            _placementRotation = 0;
            QueueSound("ui_click");
        }

        /// <summary>Validates a structure placement at a world position.</summary>
        /// <param name="kind">Structure kind.</param>
        /// <param name="worldX">Cursor world X.</param>
        /// <param name="worldY">Cursor world Y.</param>
        /// <param name="rotation">Rotation quarter turns.</param>
        /// <returns>Validation result with snapped coordinates.</returns>
        public StructurePlacementResult EvaluatePlacement(StructureKind kind, float worldX, float worldY,
            int rotation = 0)
        {
            float tile = _map.TileSize;
            int tx = (int) Math.Floor(worldX / tile);
            int ty = (int) Math.Floor(worldY / tile);
            float snappedX = (tx + 0.5f) * tile;
            float snappedY = (ty + 0.5f) * tile;
            StructureDef def = StructureCatalog.Get(kind);
            RecipeDef recipe = RecipeDatabase.GetForStructure(kind);
            if (!_map.IsInside(tx, ty))
            {
                return new StructurePlacementResult(false, "OUT OF MAP", snappedX, snappedY);
            }

            TileType tt = _map.GetTile(tx, ty);
            if (tt == TileType.Water)
            {
                return new StructurePlacementResult(false, "CANNOT BUILD ON WATER", snappedX, snappedY);
            }

            if (tt == TileType.ShallowWater && kind != StructureKind.WoodenFloor)
            {
                return new StructurePlacementResult(false, "ONLY FLOORS ON SHALLOW WATER", snappedX, snappedY);
            }

            for (int i = 0; i < _activeResources.Count; i++)
            {
                ResourceNode node = _activeResources[i];
                _map.WorldToTile(node.X, node.Y, out int nx, out int ny);
                if (nx == tx && ny == ty)
                {
                    return new StructurePlacementResult(false, "BLOCKED BY RESOURCE", snappedX, snappedY);
                }
            }

            for (int i = 0; i < _structures.Count; i++)
            {
                StructureEntity structure = _structures[i];
                _map.WorldToTile(structure.X, structure.Y, out int sx, out int sy);
                if (sx == tx && sy == ty)
                {
                    return new StructurePlacementResult(false, "STRUCTURE ALREADY HERE", snappedX, snappedY);
                }
            }

            if (!HasWoodenHammer())
            {
                return new StructurePlacementResult(false, "REQUIRES WOODEN HAMMER", snappedX, snappedY);
            }

            if (recipe != null && !_progression.IsTierUnlocked(recipe.RequiredTier))
            {
                return new StructurePlacementResult(false, "LOCKED RECIPE", snappedX, snappedY);
            }

            if (recipe != null && !HasIngredients(recipe))
            {
                return new StructurePlacementResult(false, "MISSING MATERIALS", snappedX, snappedY);
            }

            if (def.IsSolid)
            {
                float dx = snappedX - _player.X;
                float dy = snappedY - _player.Y;
                if (dx * dx + dy * dy < 15f * 15f)
                {
                    return new StructurePlacementResult(false, "TOO CLOSE TO PLAYER", snappedX, snappedY);
                }
            }

            return new StructurePlacementResult(true, "PLACE " + def.Name, snappedX, snappedY);
        }

        /// <summary>Attempts to confirm placement at the current cursor world position.</summary>
        /// <param name="worldX">Cursor world X.</param>
        /// <param name="worldY">Cursor world Y.</param>
        /// <returns>True when structure was placed.</returns>
        public bool TryConfirmPlacement(float worldX, float worldY)
        {
            if (!_placementKind.HasValue)
            {
                return false;
            }

            return TryPlaceStructure(_placementKind.Value, worldX, worldY, _placementRotation);
        }

        /// <summary>Attempts to place a structure immediately after full validation.</summary>
        /// <param name="kind">Structure kind.</param>
        /// <param name="worldX">World X.</param>
        /// <param name="worldY">World Y.</param>
        /// <param name="rotation">Rotation quarter turns.</param>
        /// <returns>True when built.</returns>
        public bool TryPlaceStructure(StructureKind kind, float worldX, float worldY, int rotation = 0)
        {
            StructurePlacementResult result = EvaluatePlacement(kind, worldX, worldY, rotation);
            if (!result.Valid)
            {
                ShowNotice(result.Reason, 1.6f);
                QueueSound("ui_deny");
                return false;
            }

            RecipeDef recipe = RecipeDatabase.GetForStructure(kind);
            if (recipe == null)
            {
                return false;
            }

            ConsumeIngredients(recipe);
            StructureEntity structure = new StructureEntity
            {
                Id = _nextStructureId++,
                Kind = kind,
                X = result.X,
                Y = result.Y,
                Rotation = ((rotation % 4) + 4) % 4,
                Lit = kind == StructureKind.Campfire || kind == StructureKind.Torch,
                Open = false,
                AnimationTime = 0f,
                HitFlashTimer = 0.25f
            };
            structure.EnsureStorage();
            _structures.Add(structure);
            RefreshDynamicBlockedTiles();
            _progression.RegisterStructure();
            _effects.BuildDust(structure.X, structure.Y + 3f);
            _effects.FloatingText(structure.X, structure.Y - 14f, "BUILT " + structure.Def.Name,
                new Color(206, 244, 186, 255), 0.65f, 0.9f);
            QueueSound("build");
            Shake(1.2f, 0.08f);
            _player.AnimState = PlayerAnimState.Build;
            _player.ActionTimer = 0.28f;
            ShowNotice("BUILT " + structure.Def.Name, 1.4f);
            return true;
        }

        /// <summary>Opens chest storage transfer panel.</summary>
        /// <param name="chest">Chest structure.</param>
        public void OpenStoragePanel(StructureEntity chest)
        {
            if (chest == null || !chest.Def.IsStorage)
            {
                return;
            }

            chest.EnsureStorage();
            _panel = SurvivalPanel.Storage;
            _openStructure = chest;
            _selectedInventorySlot = -1;
            ReleaseInputStates();
            QueueSound("chest_open");
        }

        /// <summary>Transfers a full chest stack into the player inventory.</summary>
        /// <param name="chestSlotIndex">Chest slot index.</param>
        /// <returns>True when withdrawn.</returns>
        public bool WithdrawFromChest(int chestSlotIndex)
        {
            if (_openStructure == null || _openStructure.Storage == null)
            {
                return false;
            }

            InventorySlot chestSlot = _openStructure.Storage.GetSlot(chestSlotIndex);
            if (chestSlot == null || chestSlot.IsEmpty)
            {
                return false;
            }

            InventorySlot taken = _openStructure.Storage.TakeSlot(chestSlotIndex);
            if (taken == null)
            {
                return false;
            }

            if (!_player.Inventory.TryAdd(taken.ItemId, taken.Count, taken.Durability, taken.Charges,
                    taken.Contaminated))
            {
                _openStructure.Storage.LoadSlot(chestSlotIndex, taken);
                ShowNotice("INVENTORY FULL", 1.5f);
                QueueSound("ui_deny");
                return false;
            }

            _progression.RegisterItemCollected(taken.ItemId);
            QueueSound("pickup");
            return true;
        }

        /// <summary>Deposits a full player inventory stack into the open chest.</summary>
        /// <param name="inventorySlotIndex">Inventory slot index.</param>
        /// <returns>True when deposited.</returns>
        public bool DepositToChest(int inventorySlotIndex)
        {
            if (_openStructure == null || _openStructure.Storage == null)
            {
                return false;
            }

            InventorySlot playerSlot = _player.Inventory.GetSlot(inventorySlotIndex);
            if (playerSlot == null || playerSlot.IsEmpty)
            {
                return false;
            }

            InventorySlot taken = _player.Inventory.TakeSlot(inventorySlotIndex);
            if (!_openStructure.Storage.TryAdd(taken.ItemId, taken.Count, taken.Durability, taken.Charges,
                    taken.Contaminated))
            {
                _player.Inventory.LoadSlot(inventorySlotIndex, taken);
                ShowNotice("CHEST FULL", 1.5f);
                QueueSound("ui_deny");
                return false;
            }

            QueueSound("ui_click");
            return true;
        }

        /// <summary>Opens campfire or furnace station panel.</summary>
        /// <param name="structure">Station structure.</param>
        public void OpenStationPanel(StructureEntity structure)
        {
            if (structure == null)
            {
                return;
            }

            StationType station = structure.Kind == StructureKind.Campfire ? StationType.Campfire :
                structure.Kind == StructureKind.Furnace ? StationType.Furnace : StationType.None;
            if (station == StationType.None)
            {
                return;
            }

            _panel = station == StationType.Campfire ? SurvivalPanel.Campfire : SurvivalPanel.Furnace;
            _openStructure = structure;
            RefreshStationRecipes(station);
            _selectedStationRecipeIndex = 0;
            ReleaseInputStates();
            QueueSound("ui_click");
        }

        /// <summary>Moves station recipe selection.</summary>
        /// <param name="delta">Delta.</param>
        public void MoveStationRecipeSelection(int delta)
        {
            if (_stationRecipes.Count == 0)
            {
                return;
            }

            int next = (_selectedStationRecipeIndex + delta) % _stationRecipes.Count;
            if (next < 0)
            {
                next += _stationRecipes.Count;
            }

            _selectedStationRecipeIndex = next;
            QueueSound("ui_click");
        }

        /// <summary>Selects station recipe index.</summary>
        /// <param name="index">Index.</param>
        public void SelectStationRecipeIndex(int index)
        {
            if (index >= 0 && index < _stationRecipes.Count)
            {
                _selectedStationRecipeIndex = index;
                QueueSound("ui_click");
            }
        }

        /// <summary>Starts selected station recipe at open station structure.</summary>
        /// <returns>True when job started.</returns>
        public bool TryStartSelectedStationRecipe()
        {
            if (_openStructure == null || _selectedStationRecipeIndex < 0 ||
                _selectedStationRecipeIndex >= _stationRecipes.Count)
            {
                return false;
            }

            return TryStartStationRecipe(_stationRecipes[_selectedStationRecipeIndex].Id);
        }

        /// <summary>Starts a cooking or smelting job at the open station structure.</summary>
        /// <param name="recipeId">Recipe id.</param>
        /// <returns>True when started.</returns>
        public bool TryStartStationRecipe(string recipeId)
        {
            StructureEntity structure = _openStructure;
            RecipeDef recipe = RecipeDatabase.Get(recipeId);
            if (structure == null || recipe == null || !recipe.IsStationRecipe)
            {
                return false;
            }

            StationType station = structure.Kind == StructureKind.Campfire ? StationType.Campfire :
                structure.Kind == StructureKind.Furnace ? StationType.Furnace : StationType.None;
            if (station != recipe.RequiredStation)
            {
                ShowNotice("WRONG STATION", 1.4f);
                QueueSound("ui_deny");
                return false;
            }

            if (structure.Kind == StructureKind.Campfire && !structure.Lit)
            {
                ShowNotice("CAMPFIRE IS OUT - RELIGHT WITH 1 WOOD", 1.8f);
                QueueSound("ui_deny");
                return false;
            }

            if (structure.HasActiveJob)
            {
                ShowNotice("STATION IS BUSY", 1.5f);
                QueueSound("ui_deny");
                return false;
            }

            if (!_progression.IsTierUnlocked(recipe.RequiredTier))
            {
                ShowNotice("LOCKED - REQUIRES " + recipe.RequiredTier.ToString().ToUpperInvariant() + " TIER", 1.8f);
                QueueSound("ui_deny");
                return false;
            }

            if (!HasIngredients(recipe))
            {
                ShowNotice("MISSING INGREDIENTS", 1.5f);
                QueueSound("ui_deny");
                return false;
            }

            ConsumeIngredients(recipe);
            structure.StartJob(recipe);
            ShowNotice("STARTED " + recipe.Name, 1.4f);
            QueueSound(structure.Kind == StructureKind.Campfire ? "fire" : "craft");
            return true;
        }

        /// <summary>
        /// Refreshes the station recipes using the specified station
        /// </summary>
        /// <param name="station">The station</param>
        private void RefreshStationRecipes(StationType station)
        {
            _stationRecipes.Clear();
            for (int i = 0; i < RecipeDatabase.Count; i++)
            {
                RecipeDef recipe = RecipeDatabase.All[i];
                if (recipe.IsStationRecipe && recipe.RequiredStation == station)
                {
                    _stationRecipes.Add(recipe);
                }
            }
        }

        /// <summary>
        /// Hases the near structure using the specified kind
        /// </summary>
        /// <param name="kind">The kind</param>
        /// <param name="range">The range</param>
        /// <returns>The bool</returns>
        private bool HasNearStructure(StructureKind kind, float range)
        {
            float r2 = range * range;
            for (int i = 0; i < _structures.Count; i++)
            {
                StructureEntity structure = _structures[i];
                if (structure.Kind != kind)
                {
                    continue;
                }

                float dx = structure.X - _player.X;
                float dy = structure.Y - _player.Y;
                if (dx * dx + dy * dy <= r2)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
