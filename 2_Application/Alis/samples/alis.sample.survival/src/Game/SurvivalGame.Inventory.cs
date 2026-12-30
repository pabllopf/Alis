// --------------------------------------------------------------------------
//  File:SurvivalGame.Inventory.cs
//  Alis: WILDERNESS - The Last Survivor - inventory UI actions, equipment and crafting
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
        /// <summary>Opens the inventory panel.</summary>
        public void OpenInventoryPanel()
        {
            if (_screen != SurvivalScreen.Playing || _player.Dead)
            {
                return;
            }

            _panel = SurvivalPanel.Inventory;
            _placementKind = null;
            _selectedInventorySlot = -1;
            ReleaseInputStates();
            QueueSound("ui_click");
        }

        /// <summary>Opens the crafting panel and refreshes the recipe list.</summary>
        public void OpenCraftingPanel()
        {
            if (_screen != SurvivalScreen.Playing || _player.Dead)
            {
                return;
            }

            _panel = SurvivalPanel.Crafting;
            _placementKind = null;
            RefreshCraftingRecipes();
            _selectedRecipeIndex = 0;
            ReleaseInputStates();
            QueueSound("ui_click");
        }

        /// <summary>Toggles inventory panel.</summary>
        public void ToggleInventory()
        {
            if (_panel == SurvivalPanel.Inventory)
            {
                ClosePanel();
            }
            else
            {
                OpenInventoryPanel();
            }
        }

        /// <summary>Toggles crafting panel.</summary>
        public void ToggleCrafting()
        {
            if (_panel == SurvivalPanel.Crafting)
            {
                ClosePanel();
            }
            else
            {
                OpenCraftingPanel();
            }
        }

        /// <summary>Selects inventory slot directly (also selects hotbar when index &lt; 8).</summary>
        /// <param name="index">Slot index.</param>
        public void SelectInventorySlot(int index)
        {
            if (index < 0 || index >= _player.Inventory.Capacity)
            {
                _selectedInventorySlot = -1;
                return;
            }

            _selectedInventorySlot = index;
            if (index < SurvivalConfig.HotbarSlots)
            {
                _player.SelectedHotbar = index;
            }

            QueueSound("ui_click");
        }

        /// <summary>Handles a left/right pointer click on an inventory slot.</summary>
        /// <param name="slotIndex">Slot index.</param>
        /// <param name="rightClick">True for split-stack action.</param>
        public void HandleInventorySlotClick(int slotIndex, bool rightClick)
        {
            if (slotIndex < 0 || slotIndex >= _player.Inventory.Capacity)
            {
                return;
            }

            if (rightClick)
            {
                if (_player.Inventory.SplitStack(slotIndex))
                {
                    QueueSound("ui_click");
                }

                return;
            }

            if (_selectedInventorySlot < 0)
            {
                SelectInventorySlot(slotIndex);
                return;
            }

            if (_selectedInventorySlot == slotIndex)
            {
                _selectedInventorySlot = -1;
                QueueSound("ui_click");
                return;
            }

            _player.Inventory.MoveOrSwap(_selectedInventorySlot, slotIndex);
            _selectedInventorySlot = slotIndex;
            if (slotIndex < SurvivalConfig.HotbarSlots)
            {
                _player.SelectedHotbar = slotIndex;
            }

            QueueSound("ui_click");
        }

        /// <summary>Moves or swaps two inventory slots.</summary>
        /// <param name="fromIndex">Source.</param>
        /// <param name="toIndex">Destination.</param>
        /// <returns>True when changed.</returns>
        public bool MoveInventorySlot(int fromIndex, int toIndex)
        {
            bool result = _player.Inventory.MoveOrSwap(fromIndex, toIndex);
            if (result)
            {
                QueueSound("ui_click");
            }

            return result;
        }

        /// <summary>Splits a stack in half into the first empty slot.</summary>
        /// <param name="slotIndex">Source slot.</param>
        /// <returns>True when split.</returns>
        public bool SplitInventorySlot(int slotIndex)
        {
            bool result = _player.Inventory.SplitStack(slotIndex);
            if (result)
            {
                QueueSound("ui_click");
            }

            return result;
        }

        /// <summary>Uses/consumes/equips an inventory slot item.</summary>
        /// <param name="index">Slot index.</param>
        /// <returns>True when used.</returns>
        public bool UseInventorySlot(int index)
        {
            InventorySlot slot = _player.Inventory.GetSlot(index);
            if (slot == null || slot.IsEmpty || _player.Dead)
            {
                return false;
            }

            ItemDef def = slot.Def;
            if (def == null)
            {
                return false;
            }

            if (def.IsArmor)
            {
                return EquipInventorySlot(index);
            }

            if (def.IsFood || def.Category == ItemCategory.Consumables || def.ToolKind == ToolKind.WaterContainer)
            {
                return ConsumeSlot(index);
            }

            ShowNotice("CANNOT USE " + def.Name + " DIRECTLY", 1.3f);
            QueueSound("ui_deny");
            return false;
        }

        /// <summary>Uses the currently selected hotbar item.</summary>
        /// <returns>True when used.</returns>
        public bool UseSelectedHotbarItem()
        {
            return UseInventorySlot(_player.SelectedHotbar);
        }

        /// <summary>Consumes food, medicine or a water charge from a slot.</summary>
        /// <param name="index">Slot index.</param>
        /// <returns>True when consumed.</returns>
        public bool ConsumeSlot(int index)
        {
            InventorySlot slot = _player.Inventory.GetSlot(index);
            if (slot == null || slot.IsEmpty || _player.Dead)
            {
                return false;
            }

            ItemDef def = slot.Def;
            if (def == null)
            {
                return false;
            }

            if (def.ToolKind == ToolKind.WaterContainer)
            {
                if (slot.Charges <= 0)
                {
                    ShowNotice("WATER CONTAINER IS EMPTY", 1.5f);
                    QueueSound("ui_deny");
                    return false;
                }

                slot.Charges--;
                _player.Thirst = Math.Min(SurvivalConfig.MaxThirst, _player.Thirst + (slot.Contaminated ? 28f : 35f));
                if (slot.Contaminated && NextRandomFloat() < 0.45f)
                {
                    ApplyPoison(8f);
                }

                ShowNotice(slot.Contaminated ? "DRANK CONTAMINATED WATER" : "DRANK WATER", 1.5f);
                QueueSound("drink");
                return true;
            }

            if (!def.IsFood && def.Category != ItemCategory.Consumables)
            {
                return false;
            }

            if (def.HungerRestore > 0f)
            {
                _player.Hunger = Math.Min(SurvivalConfig.MaxHunger, _player.Hunger + def.HungerRestore);
            }

            if (def.ThirstRestore > 0f)
            {
                _player.Thirst = Math.Min(SurvivalConfig.MaxThirst, _player.Thirst + def.ThirstRestore);
            }

            if (def.HealthRestore > 0f)
            {
                _player.SetHealth(_player.Health + def.HealthRestore);
            }

            if (def.CuresPoison)
            {
                _player.PoisonTimer = 0f;
            }

            if (def.PoisonChance > 0f && NextRandomFloat() < def.PoisonChance)
            {
                ApplyPoison(def.FoodState == FoodState.Spoiled ? 14f : 9f);
            }

            slot.Count--;
            if (slot.Count <= 0)
            {
                slot.Clear();
            }

            string verb = def.IsFood ? "ATE " : "USED ";
            ShowNotice(verb + def.Name, 1.4f);
            _effects.FloatingText(_player.X, _player.Y - 16f, "+" + (int) def.HungerRestore + " FOOD",
                new Color(255, 206, 126, 255), 0.65f, 0.8f);
            QueueSound(def.IsFood ? "eat" : "drink");
            return true;
        }

        /// <summary>Applies poison for a duration.</summary>
        /// <param name="seconds">Poison seconds.</param>
        public void ApplyPoison(float seconds)
        {
            _player.PoisonTimer = Math.Max(_player.PoisonTimer, seconds);
            ShowNotice("POISONED!", 1.7f);
            QueueSound("player_hurt");
            _effects.FloatingText(_player.X, _player.Y - 18f, "POISONED", new Color(174, 232, 104, 255), 0.65f, 1f);
        }

        /// <summary>Equips armor from an inventory slot, swapping with current armor.</summary>
        /// <param name="index">Inventory slot.</param>
        /// <returns>True when equipped.</returns>
        public bool EquipInventorySlot(int index)
        {
            InventorySlot slot = _player.Inventory.GetSlot(index);
            if (slot == null || slot.IsEmpty)
            {
                return false;
            }

            ItemDef def = slot.Def;
            if (def == null || !def.IsArmor)
            {
                return false;
            }

            InventorySlot old = _player.ArmorSlot.Clone();
            _player.ArmorSlot.CopyFrom(slot);
            if (old.IsEmpty)
            {
                slot.Clear();
            }
            else
            {
                slot.CopyFrom(old);
            }

            ShowNotice("EQUIPPED " + def.Name, 1.5f);
            QueueSound("pickup");
            return true;
        }

        /// <summary>Unequips armor into the inventory.</summary>
        /// <returns>True when unequipped.</returns>
        public bool UnequipArmor()
        {
            if (_player.ArmorSlot.IsEmpty)
            {
                return false;
            }

            InventorySlot src = _player.ArmorSlot;
            if (!_player.Inventory.CanAdd(src.ItemId, src.Count))
            {
                ShowNotice("INVENTORY FULL", 1.5f);
                QueueSound("ui_deny");
                return false;
            }

            _player.Inventory.TryAdd(src.ItemId, src.Count, src.Durability, src.Charges, src.Contaminated);
            _player.ArmorSlot.Clear();
            QueueSound("ui_click");
            return true;
        }

        /// <summary>Drops an inventory slot's stack into the world.</summary>
        /// <param name="index">Slot index.</param>
        /// <returns>True when dropped.</returns>
        public bool DropInventorySlot(int index)
        {
            InventorySlot slot = _player.Inventory.TakeSlot(index);
            if (slot == null)
            {
                return false;
            }

            float fx = FacingVectorX(_player.Facing);
            float fy = FacingVectorY(_player.Facing);
            SpawnDrop(slot.ItemId, slot.Count, slot.Durability, slot.Charges, slot.Contaminated,
                _player.X + fx * 9f, _player.Y + fy * 9f);
            _selectedInventorySlot = -1;
            ShowNotice("DROPPED " + slot.Count + "x " + (slot.Def != null ? slot.Def.Name : slot.ItemId), 1.4f);
            QueueSound("ui_click");
            return true;
        }

        /// <summary>Repairs a damaged tool/weapon at an inventory slot using materials.</summary>
        /// <param name="index">Slot index.</param>
        /// <returns>True when repaired.</returns>
        public bool RepairInventorySlot(int index)
        {
            InventorySlot slot = _player.Inventory.GetSlot(index);
            if (slot == null || slot.IsEmpty)
            {
                return false;
            }

            if (!TryRepairSlot(slot))
            {
                return false;
            }

            QueueSound("craft");
            _effects.PickupSparkle(_player.X, _player.Y - 6f);
            return true;
        }

        /// <summary>Repairs equipped armor if damaged and materials are available.</summary>
        /// <returns>True when repaired.</returns>
        public bool RepairEquippedArmor()
        {
            if (_player.ArmorSlot.IsEmpty)
            {
                return false;
            }

            if (!TryRepairSlot(_player.ArmorSlot))
            {
                return false;
            }

            QueueSound("craft");
            return true;
        }

        /// <summary>
        /// Tries the repair slot using the specified slot
        /// </summary>
        /// <param name="slot">The slot</param>
        /// <returns>The bool</returns>
        private bool TryRepairSlot(InventorySlot slot)
        {
            ItemDef def = slot.Def;
            if (def == null || def.MaxDurability <= 0f || def.RepairMaterials.Length == 0)
            {
                ShowNotice("ITEM CANNOT BE REPAIRED", 1.4f);
                QueueSound("ui_deny");
                return false;
            }

            if (slot.Durability >= def.MaxDurability)
            {
                ShowNotice("ITEM IS NOT DAMAGED", 1.4f);
                QueueSound("ui_deny");
                return false;
            }

            for (int i = 0; i < def.RepairMaterials.Length; i++)
            {
                if (_player.Inventory.Count(def.RepairMaterials[i].ItemId) < def.RepairMaterials[i].Count)
                {
                    ShowNotice("MISSING REPAIR MATERIALS", 1.5f);
                    QueueSound("ui_deny");
                    return false;
                }
            }

            for (int i = 0; i < def.RepairMaterials.Length; i++)
            {
                _player.Inventory.TryRemove(def.RepairMaterials[i].ItemId, def.RepairMaterials[i].Count);
            }

            slot.Durability = Math.Min(def.MaxDurability, slot.Durability + def.MaxDurability * 0.45f);
            ShowNotice("REPAIRED " + def.Name, 1.5f);
            return true;
        }

        /// <summary>Adds an item and updates progression item discoveries.</summary>
        /// <param name="itemId">Item id.</param>
        /// <param name="count">Count.</param>
        /// <param name="durability">Durability override.</param>
        /// <param name="charges">Water charges.</param>
        /// <param name="contaminated">Contamination.</param>
        /// <returns>True when all added.</returns>
        public bool TryAddItem(string itemId, int count, float durability = -1f, int charges = 0,
            bool contaminated = false)
        {
            if (!_player.Inventory.TryAdd(itemId, count, durability, charges, contaminated))
            {
                return false;
            }

            _progression.RegisterItemCollected(itemId);
            return true;
        }

        /// <summary>Spawns a dropped item at a world position.</summary>
        /// <param name="itemId">Item id.</param>
        /// <param name="count">Count.</param>
        /// <param name="durability">Durability.</param>
        /// <param name="charges">Charges.</param>
        /// <param name="contaminated">Contamination.</param>
        /// <param name="x">X.</param>
        /// <param name="y">Y.</param>
        /// <returns>Drop entity.</returns>
        internal SurvivalDrop SpawnDrop(string itemId, int count, float durability, int charges, bool contaminated,
            float x, float y)
        {
            if (string.IsNullOrEmpty(itemId) || count <= 0)
            {
                return null;
            }

            if (_drops.Count >= SurvivalConfig.MaxDrops)
            {
                _drops.RemoveAt(0);
            }

            SurvivalDrop drop = new SurvivalDrop
            {
                Id = _nextDropId++,
                ItemId = itemId,
                Count = count,
                Durability = durability,
                Charges = charges,
                Contaminated = contaminated,
                X = x,
                Y = y,
                Lifetime = 180f
            };
            _drops.Add(drop);
            return drop;
        }

        /// <summary>Switches crafting category and refreshes recipe list.</summary>
        /// <param name="category">Category.</param>
        public void SetCraftingCategory(RecipeCategory category)
        {
            _craftingCategory = category == RecipeCategory.Structures ? RecipeCategory.Materials : category;
            RefreshCraftingRecipes();
            _selectedRecipeIndex = 0;
        }

        /// <summary>Cycles crafting categories (Materials, Tools, Consumables).</summary>
        /// <param name="delta">Delta.</param>
        public void MoveCraftingCategory(int delta)
        {
            int value = (int) _craftingCategory + delta;
            if (value < 0)
            {
                value = 2;
            }
            else if (value > 2)
            {
                value = 0;
            }

            _craftingCategory = (RecipeCategory) value;
            RefreshCraftingRecipes();
            _selectedRecipeIndex = 0;
            QueueSound("ui_click");
        }

        /// <summary>Moves crafting recipe selection with wrapping.</summary>
        /// <param name="delta">Delta.</param>
        public void MoveRecipeSelection(int delta)
        {
            if (_uiRecipes.Count == 0)
            {
                return;
            }

            int next = (_selectedRecipeIndex + delta) % _uiRecipes.Count;
            if (next < 0)
            {
                next += _uiRecipes.Count;
            }

            _selectedRecipeIndex = next;
            QueueSound("ui_click");
        }

        /// <summary>Selects a recipe index in the displayed list.</summary>
        /// <param name="index">Index.</param>
        public void SelectRecipeIndex(int index)
        {
            if (index >= 0 && index < _uiRecipes.Count)
            {
                _selectedRecipeIndex = index;
                QueueSound("ui_click");
            }
        }

        /// <summary>Crafts the currently selected recipe.</summary>
        /// <returns>True when crafting started.</returns>
        public bool TryCraftSelectedRecipe()
        {
            if (_selectedRecipeIndex < 0 || _selectedRecipeIndex >= _uiRecipes.Count)
            {
                return false;
            }

            return TryCraft(_uiRecipes[_selectedRecipeIndex].Id);
        }

        /// <summary>Attempts to start crafting a recipe by id.</summary>
        /// <param name="recipeId">Recipe id.</param>
        /// <returns>True when craft began.</returns>
        public bool TryCraft(string recipeId)
        {
            RecipeDef recipe = RecipeDatabase.Get(recipeId);
            if (recipe == null || _screen != SurvivalScreen.Playing || _player.Dead)
            {
                return false;
            }

            if (recipe.IsStructure)
            {
                ShowNotice("STRUCTURES ARE BUILT FROM BUILD MODE (B)", 1.8f);
                QueueSound("ui_deny");
                return false;
            }

            if (recipe.IsStationRecipe)
            {
                ShowNotice("USE A " + recipe.RequiredStation.ToString().ToUpperInvariant() + " STATION", 1.8f);
                QueueSound("ui_deny");
                return false;
            }

            if (!_progression.IsTierUnlocked(recipe.RequiredTier))
            {
                ShowNotice("LOCKED - REQUIRES " + recipe.RequiredTier.ToString().ToUpperInvariant() + " TIER", 1.8f);
                QueueSound("ui_deny");
                return false;
            }

            if (recipe.RequiredStation == StationType.Workbench && !IsNearWorkbench())
            {
                ShowNotice("REQUIRES A WORKBENCH NEARBY", 1.8f);
                QueueSound("ui_deny");
                return false;
            }

            if (CraftingInProgress)
            {
                ShowNotice("ALREADY CRAFTING " + _craftRecipe.Name, 1.5f);
                QueueSound("ui_deny");
                return false;
            }

            if (!HasIngredients(recipe))
            {
                ShowNotice("MISSING INGREDIENTS", 1.6f);
                QueueSound("ui_deny");
                return false;
            }

            if (!string.IsNullOrEmpty(recipe.ResultItemId) && !_player.Inventory.CanAdd(recipe.ResultItemId, recipe.ResultCount))
            {
                ShowNotice("INVENTORY FULL", 1.5f);
                QueueSound("ui_deny");
                return false;
            }

            ConsumeIngredients(recipe);
            _craftRecipe = recipe;
            _craftResultItemId = recipe.ResultItemId;
            _craftResultCount = recipe.ResultCount;
            _craftTimer = recipe.CraftSeconds;
            _craftTotal = recipe.CraftSeconds;
            ShowNotice("CRAFTING " + recipe.Name + "...", 1.3f);
            return true;
        }

        /// <summary>Checks whether the player carries all ingredients of a recipe.</summary>
        /// <param name="recipe">Recipe.</param>
        /// <returns>True when all present.</returns>
        public bool HasIngredients(RecipeDef recipe)
        {
            if (recipe == null)
            {
                return false;
            }

            for (int i = 0; i < recipe.Ingredients.Length; i++)
            {
                if (_player.Inventory.Count(recipe.Ingredients[i].ItemId) < recipe.Ingredients[i].Count)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Consumes the ingredients using the specified recipe
        /// </summary>
        /// <param name="recipe">The recipe</param>
        internal void ConsumeIngredients(RecipeDef recipe)
        {
            for (int i = 0; i < recipe.Ingredients.Length; i++)
            {
                _player.Inventory.TryRemove(recipe.Ingredients[i].ItemId, recipe.Ingredients[i].Count);
            }
        }

        /// <summary>
        /// Refreshes the crafting recipes
        /// </summary>
        private void RefreshCraftingRecipes()
        {
            _uiRecipes.Clear();
            for (int i = 0; i < RecipeDatabase.Count; i++)
            {
                RecipeDef recipe = RecipeDatabase.All[i];
                if (recipe.Category != _craftingCategory || recipe.IsStructure || recipe.IsStationRecipe)
                {
                    continue;
                }

                _uiRecipes.Add(recipe);
            }
        }

        /// <summary>
        /// Updates the crafting job using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        private void UpdateCraftingJob(float deltaTime)
        {
            if (_craftRecipe == null)
            {
                return;
            }

            _craftTimer -= deltaTime;
            if (_craftTimer > 0f)
            {
                return;
            }

            RecipeDef recipe = _craftRecipe;
            string result = _craftResultItemId;
            int count = _craftResultCount;
            _craftRecipe = null;
            _craftTimer = 0f;
            _craftTotal = 0f;
            if (!string.IsNullOrEmpty(result) && !TryAddItem(result, count))
            {
                SpawnDrop(result, count, -1f, 0, false, _player.X, _player.Y + 6f);
                ShowNotice("INVENTORY FULL - DROPPED RESULT", 1.6f);
            }

            _progression.RegisterCraft(recipe);
            ShowNotice("CRAFTED " + recipe.Name, 1.7f);
            QueueSound("craft");
            _effects.PickupSparkle(_player.X, _player.Y - 8f);
        }

        /// <summary>Returns whether a workbench is within interaction distance.</summary>
        /// <returns>True when near workbench.</returns>
        public bool IsNearWorkbench()
        {
            for (int i = 0; i < _structures.Count; i++)
            {
                StructureEntity structure = _structures[i];
                if (structure.Kind != StructureKind.Workbench)
                {
                    continue;
                }

                float dx = structure.X - _player.X;
                float dy = structure.Y - _player.Y;
                if (dx * dx + dy * dy <= 42f * 42f)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
