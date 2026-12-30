// --------------------------------------------------------------------------
//  File:SurvivalGame.Interaction.cs
//  Alis: WILDERNESS - The Last Survivor - harvesting, structures, stations and drops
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
        /// <summary>Handles interact key press near resources, structures or water.</summary>
        public void PressInteract()
        {
            if (!CanActInWorld())
            {
                return;
            }

            StructureEntity structure = FindNearestInteractableStructure(36f);
            if (structure != null)
            {
                InteractWithStructure(structure);
                return;
            }

            ResourceNode node = FindNearestResource(SurvivalConfig.InteractRange);
            if (node != null)
            {
                if (!node.Def.IsHarvestable)
                {
                    ShowNotice("CAVE ENTRANCE - DANGEROUS AT NIGHT", 1.8f);
                    return;
                }

                if (!node.IsAvailable)
                {
                    ShowNotice(node.Def.Name + " IS DEPLETED", 1.3f);
                    return;
                }

                int toolSlot = -1;
                float efficiency = 1f;
                if (node.Def.Tool != ToolRequirement.None)
                {
                    toolSlot = _player.Inventory.FindBestHarvestTool(node.Def.Tool);
                    if (toolSlot < 0)
                    {
                        ShowNotice(node.Def.Tool == ToolRequirement.Axe
                            ? "REQUIRES AN AXE"
                            : "REQUIRES A PICKAXE", 1.8f);
                        QueueSound("ui_deny");
                        return;
                    }

                    InventorySlot tool = _player.Inventory.GetSlot(toolSlot);
                    ItemDef toolDef = tool?.Def;
                    efficiency = toolDef != null && toolDef.GatherEfficiency > 0f ? toolDef.GatherEfficiency : 1f;
                }

                _gatherNode = node;
                _gatherProgress = 0f;
                _gatherDuration = Math.Max(0.25f, node.Def.BaseGatherSeconds / Math.Max(0.1f, efficiency));
                _fishingActive = false;
                _interactHeld = true;
                _player.AnimState = node.Def.AnimState;
                _hasInteractionMarker = true;
                _interactionMarkerX = node.X;
                _interactionMarkerY = node.Y - 8f;
                return;
            }

            if (TryFindNearbyWater(out TileType waterTile, out float wx, out float wy, out BiomeType waterBiome))
            {
                ItemDef selected = _player.SelectedItemDef;
                if (selected != null && selected.ToolKind == ToolKind.FishingRod)
                {
                    InventorySlot rodSlot = _player.SelectedSlot;
                    if (rodSlot == null || rodSlot.IsEmpty || rodSlot.Durability <= 0f)
                    {
                        ShowNotice("FISHING ROD IS BROKEN", 1.4f);
                        return;
                    }

                    _fishingActive = true;
                    _gatherNode = null;
                    _gatherProgress = 0f;
                    _gatherDuration = 2.8f;
                    _interactHeld = true;
                    _player.AnimState = PlayerAnimState.Fishing;
                    _hasInteractionMarker = true;
                    _interactionMarkerX = wx;
                    _interactionMarkerY = wy - 5f;
                    QueueSound("water_splash");
                    _effects.WaterSplash(wx, wy);
                    return;
                }

                if (selected != null && selected.ToolKind == ToolKind.WaterContainer)
                {
                    InventorySlot container = _player.SelectedSlot;
                    if (container == null || container.IsEmpty)
                    {
                        return;
                    }

                    if (container.Charges >= selected.WaterCapacity)
                    {
                        ShowNotice("WATER CONTAINER IS FULL - PRESS F TO DRINK", 1.8f);
                        QueueSound("ui_deny");
                        return;
                    }

                    container.Charges = selected.WaterCapacity;
                    container.Contaminated = waterBiome == BiomeType.DarkSwamp;
                    ShowNotice(container.Contaminated ? "FILLED WITH SWAMP WATER" : "FILLED WATER CONTAINER", 1.6f);
                    QueueSound("water_splash");
                    _effects.WaterSplash(wx, wy);
                    return;
                }

                DrinkFromWater(waterTile, waterBiome, wx, wy);
                return;
            }

            ShowNotice("NOTHING TO INTERACT WITH", 1.2f);
        }

        /// <summary>Releases the interact key, cancelling gather/fishing progress.</summary>
        public void ReleaseInteract()
        {
            _interactHeld = false;
            _fishingActive = false;
            _gatherNode = null;
            _gatherProgress = 0f;
            _interactionPrompt = string.Empty;
            _hasInteractionMarker = false;
            if (!_player.Dead && _player.AnimState != PlayerAnimState.Sleep &&
                _player.AnimState != PlayerAnimState.Attack && _player.AnimState != PlayerAnimState.Dodge)
            {
                _player.AnimState = PlayerAnimState.Idle;
            }
        }

        /// <summary>
        /// Releases the interaction for action
        /// </summary>
        internal void ReleaseInteractionForAction()
        {
            _interactHeld = false;
            _fishingActive = false;
            _gatherNode = null;
            _gatherProgress = 0f;
        }

        /// <summary>
        /// Interacts the with structure using the specified structure
        /// </summary>
        /// <param name="structure">The structure</param>
        private void InteractWithStructure(StructureEntity structure)
        {
            switch (structure.Kind)
            {
                case StructureKind.WoodenChest:
                    OpenStoragePanel(structure);
                    break;
                case StructureKind.Campfire:
                    if (!structure.Lit)
                    {
                        if (_player.Inventory.TryRemove(ItemIds.Wood, 1))
                        {
                            structure.Lit = true;
                            structure.HitFlashTimer = 0.25f;
                            _effects.FireMote(structure.X, structure.Y - 4f, new Color(255, 190, 86, 230));
                            ShowNotice("RELIT CAMPFIRE", 1.4f);
                            QueueSound("fire");
                        }
                        else
                        {
                            ShowNotice("NEED 1 WOOD TO RELIGHT THE CAMPFIRE", 1.8f);
                            QueueSound("ui_deny");
                        }
                    }
                    else
                    {
                        OpenStationPanel(structure);
                    }

                    break;
                case StructureKind.Furnace:
                    OpenStationPanel(structure);
                    break;
                case StructureKind.Workbench:
                    OpenCraftingPanel();
                    ShowNotice("WORKBENCH READY - ADVANCED RECIPES UNLOCKED", 1.8f);
                    break;
                case StructureKind.Bed:
                    TrySleepInBed(structure);
                    break;
                case StructureKind.WoodenDoor:
                    structure.Open = !structure.Open;
                    structure.HitFlashTimer = 0.2f;
                    RefreshDynamicBlockedTiles();
                    ShowNotice(structure.Open ? "DOOR OPENED" : "DOOR CLOSED", 1.2f);
                    QueueSound("door");
                    break;
            }
        }

        /// <summary>Attempts to set respawn point and sleep in a bed at night.</summary>
        /// <param name="bed">Bed structure.</param>
        /// <returns>True when sleep starts.</returns>
        public bool TrySleepInBed(StructureEntity bed)
        {
            if (bed == null || bed.Kind != StructureKind.Bed || _player.Sleeping)
            {
                return false;
            }

            if (!_clock.IsDuskOrNight)
            {
                ShowNotice("YOU CAN ONLY SLEEP AT NIGHT", 1.7f);
                QueueSound("ui_deny");
                return false;
            }

            float bestX = bed.X;
            float bestY = bed.Y + 16f;
            float[] ox = { 0f, 16f, -16f, 0f };
            float[] oy = { 16f, 0f, 0f, -16f };
            for (int i = 0; i < ox.Length; i++)
            {
                float tx = bed.X + ox[i];
                float ty = bed.Y + oy[i];
                if (!IsCircleBlocked(tx, ty, SurvivalConfig.PlayerRadius))
                {
                    bestX = tx;
                    bestY = ty;
                    break;
                }
            }

            _player.HasRespawnBed = true;
            _player.RespawnX = bestX;
            _player.RespawnY = bestY;
            _player.BeginSleep();
            ReleaseInteractionForAction();
            ShowNotice("RESPAWN POINT SET - SLEEPING...", 1.5f);
            QueueSound("sleep");
            return true;
        }

        /// <summary>
        /// Updates the interaction using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        private void UpdateInteraction(float deltaTime)
        {
            _interactionMarkerX = 0f;
            _interactionMarkerY = 0f;
            _hasInteractionMarker = false;
            _interactionPrompt = string.Empty;

            if (_fishingActive && _interactHeld)
            {
                if (_player.SelectedItemDef == null || _player.SelectedItemDef.ToolKind != ToolKind.FishingRod)
                {
                    ReleaseInteract();
                    return;
                }

                _gatherProgress += deltaTime;
                _player.AnimState = PlayerAnimState.Fishing;
                _interactionPrompt = "FISHING...";
                _hasInteractionMarker = true;
                _interactionMarkerX = _player.X + FacingVectorX(_player.Facing) * 14f;
                _interactionMarkerY = _player.Y + FacingVectorY(_player.Facing) * 14f - 6f;
                if (_gatherProgress >= _gatherDuration)
                {
                    CompleteFishing();
                }

                return;
            }

            if (_interactHeld && _gatherNode != null)
            {
                float dx = _gatherNode.X - _player.X;
                float dy = _gatherNode.Y - _player.Y;
                float range = SurvivalConfig.InteractRange + _gatherNode.Def.CollisionRadius + 6f;
                if (!_gatherNode.IsAvailable || !_gatherNode.Active || dx * dx + dy * dy > range * range)
                {
                    ReleaseInteract();
                    return;
                }

                _gatherProgress += deltaTime;
                _player.AnimState = _gatherNode.Def.AnimState;
                _interactionPrompt = _gatherNode.Def.Verb + " " + _gatherNode.Def.Name;
                _hasInteractionMarker = true;
                _interactionMarkerX = _gatherNode.X;
                _interactionMarkerY = _gatherNode.Y - 10f;
                if (_gatherProgress >= _gatherDuration)
                {
                    CompleteHarvestCycle(_gatherNode);
                    if (_gatherNode == null || !_gatherNode.IsAvailable)
                    {
                        ReleaseInteract();
                    }
                    else
                    {
                        _gatherProgress = 0f;
                    }
                }

                return;
            }

            UpdateInteractionDisplay();
        }

        /// <summary>
        /// Updates the interaction display
        /// </summary>
        private void UpdateInteractionDisplay()
        {
            if (_screen != SurvivalScreen.Playing || _player.Dead)
            {
                return;
            }

            StructureEntity structure = FindNearestInteractableStructure(36f);
            if (structure != null)
            {
                _hasInteractionMarker = true;
                _interactionMarkerX = structure.X;
                _interactionMarkerY = structure.Y - 12f;
                switch (structure.Kind)
                {
                    case StructureKind.WoodenChest:
                        _interactionPrompt = "[E] OPEN CHEST";
                        break;
                    case StructureKind.Campfire:
                        _interactionPrompt = structure.Lit ? "[E] COOK AT CAMPFIRE" : "[E] RELIGHT CAMPFIRE (1 WOOD)";
                        break;
                    case StructureKind.Furnace:
                        _interactionPrompt = "[E] USE FURNACE";
                        break;
                    case StructureKind.Workbench:
                        _interactionPrompt = "[E] USE WORKBENCH";
                        break;
                    case StructureKind.Bed:
                        _interactionPrompt = "[E] SLEEP IN BED";
                        break;
                    case StructureKind.WoodenDoor:
                        _interactionPrompt = structure.Open ? "[E] CLOSE DOOR" : "[E] OPEN DOOR";
                        break;
                }

                return;
            }

            ResourceNode node = FindNearestResource(SurvivalConfig.InteractRange);
            if (node != null)
            {
                _hasInteractionMarker = true;
                _interactionMarkerX = node.X;
                _interactionMarkerY = node.Y - 10f;
                if (!node.Def.IsHarvestable)
                {
                    _interactionPrompt = "CAVE - DANGER AT NIGHT";
                }
                else if (!node.IsAvailable)
                {
                    _interactionPrompt = node.Def.Name + " (DEPLETED)";
                }
                else if (node.Def.Tool == ToolRequirement.None)
                {
                    _interactionPrompt = "[E] " + node.Def.Verb + " " + node.Def.Name;
                }
                else
                {
                    int toolSlot = _player.Inventory.FindBestHarvestTool(node.Def.Tool);
                    string toolName = toolSlot >= 0 && _player.Inventory.GetSlot(toolSlot).Def != null
                        ? _player.Inventory.GetSlot(toolSlot).Def.Name
                        : node.Def.Tool == ToolRequirement.Axe ? "AXE REQUIRED" : "PICKAXE REQUIRED";
                    _interactionPrompt = "[E] " + node.Def.Verb + " " + node.Def.Name + " (" + toolName + ")";
                }

                return;
            }

            if (TryFindNearbyWater(out TileType waterTile, out float wx, out float wy, out BiomeType waterBiome))
            {
                _hasInteractionMarker = true;
                _interactionMarkerX = wx;
                _interactionMarkerY = wy - 5f;
                ItemDef selected = _player.SelectedItemDef;
                if (selected != null && selected.ToolKind == ToolKind.FishingRod)
                {
                    _interactionPrompt = "[E] FISH";
                }
                else if (selected != null && selected.ToolKind == ToolKind.WaterContainer)
                {
                    _interactionPrompt = "[E] FILL WATER CONTAINER";
                }
                else
                {
                    _interactionPrompt = waterBiome == BiomeType.DarkSwamp
                        ? "[E] DRINK SWAMP WATER (RISKY)"
                        : "[E] DRINK WATER";
                }
            }
        }

        /// <summary>
        /// Finds the nearest interactable structure using the specified range
        /// </summary>
        /// <param name="range">The range</param>
        /// <returns>The best</returns>
        private StructureEntity FindNearestInteractableStructure(float range)
        {
            float bestDist = range * range;
            StructureEntity best = null;
            for (int i = 0; i < _structures.Count; i++)
            {
                StructureEntity structure = _structures[i];
                if (!IsInteractableStructure(structure.Kind))
                {
                    continue;
                }

                float dx = structure.X - _player.X;
                float dy = structure.Y - _player.Y;
                float d = dx * dx + dy * dy;
                if (d < bestDist)
                {
                    bestDist = d;
                    best = structure;
                }
            }

            return best;
        }

        /// <summary>
        /// Ises the interactable structure using the specified kind
        /// </summary>
        /// <param name="kind">The kind</param>
        /// <returns>The bool</returns>
        private static bool IsInteractableStructure(StructureKind kind)
        {
            return kind == StructureKind.WoodenChest || kind == StructureKind.Campfire ||
                   kind == StructureKind.Furnace || kind == StructureKind.Workbench ||
                   kind == StructureKind.Bed || kind == StructureKind.WoodenDoor;
        }

        /// <summary>
        /// Finds the nearest resource using the specified range
        /// </summary>
        /// <param name="range">The range</param>
        /// <returns>The best</returns>
        private ResourceNode FindNearestResource(float range)
        {
            ResourceNode best = null;
            float bestScore = float.MaxValue;
            for (int i = 0; i < _activeResources.Count; i++)
            {
                ResourceNode node = _activeResources[i];
                float dx = node.X - _player.X;
                float dy = node.Y - _player.Y;
                float max = range + node.Def.CollisionRadius;
                float d = dx * dx + dy * dy;
                if (d > max * max || !node.Active)
                {
                    continue;
                }

                if (d < bestScore)
                {
                    bestScore = d;
                    best = node;
                }
            }

            return best;
        }

        /// <summary>
        /// Tries the find nearby water using the specified tile
        /// </summary>
        /// <param name="tile">The tile</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="biome">The biome</param>
        /// <returns>The found</returns>
        private bool TryFindNearbyWater(out TileType tile, out float x, out float y, out BiomeType biome)
        {
            int tx = (int) Math.Floor(_player.X / _map.TileSize);
            int ty = (int) Math.Floor(_player.Y / _map.TileSize);
            float best = 34f * 34f;
            tile = TileType.Water;
            biome = BiomeType.SandyBeach;
            x = 0f;
            y = 0f;
            bool found = false;
            for (int oy = -2; oy <= 2; oy++)
            {
                for (int ox = -2; ox <= 2; ox++)
                {
                    int cx = tx + ox;
                    int cy = ty + oy;
                    TileType t = _map.GetTile(cx, cy);
                    if (t != TileType.Water && t != TileType.ShallowWater)
                    {
                        continue;
                    }

                    float wx = _map.TileCenterX(cx);
                    float wy = _map.TileCenterY(cy);
                    float dx = wx - _player.X;
                    float dy = wy - _player.Y;
                    float d = dx * dx + dy * dy;
                    if (d < best)
                    {
                        best = d;
                        tile = t;
                        biome = _map.GetBiome(cx, cy);
                        x = wx;
                        y = wy;
                        found = true;
                    }
                }
            }

            return found;
        }

        /// <summary>
        /// Drinks the from water using the specified water tile
        /// </summary>
        /// <param name="waterTile">The water tile</param>
        /// <param name="biome">The biome</param>
        /// <param name="wx">The wx</param>
        /// <param name="wy">The wy</param>
        private void DrinkFromWater(TileType waterTile, BiomeType biome, float wx, float wy)
        {
            bool contaminated = biome == BiomeType.DarkSwamp;
            _player.Thirst = Math.Min(SurvivalConfig.MaxThirst, _player.Thirst + 30f);
            if (contaminated && NextRandomFloat() < 0.35f)
            {
                ApplyPoison(10f);
            }

            ShowNotice(contaminated ? "DRANK CONTAMINATED SWAMP WATER" : "DRANK FRESH WATER", 1.5f);
            QueueSound("drink");
            QueueSound("water_splash");
            _effects.WaterSplash(wx, wy);
            _effects.FloatingText(_player.X, _player.Y - 16f, "+30 WATER", new Color(150, 224, 250, 255), 0.65f, 0.8f);
        }

        /// <summary>
        /// Completes the fishing
        /// </summary>
        private void CompleteFishing()
        {
            int rodSlot = _player.SelectedHotbar;
            InventorySlot rod = _player.Inventory.GetSlot(rodSlot);
            if (rod == null || rod.IsEmpty || rod.Def == null || rod.Def.ToolKind != ToolKind.FishingRod)
            {
                ReleaseInteract();
                return;
            }

            _gatherProgress = 0f;
            _effects.WaterSplash(_player.X + FacingVectorX(_player.Facing) * 16f,
                _player.Y + FacingVectorY(_player.Facing) * 12f);
            if (NextRandomFloat() < 0.74f)
            {
                int count = NextRandomFloat() < 0.18f ? 2 : 1;
                if (!TryAddItem(ItemIds.RawFish, count))
                {
                    SpawnDrop(ItemIds.RawFish, count, -1f, 0, false, _player.X, _player.Y + 8f);
                    ShowNotice("INVENTORY FULL - FISH DROPPED", 1.6f);
                }
                else
                {
                    ShowNotice("CAUGHT RAW FISH x" + count, 1.6f);
                }

                _resourcesGathered += count;
                QueueSound("pickup");
            }
            else
            {
                ShowNotice("NOTHING BIT...", 1.3f);
            }

            if (_player.Inventory.WearDurability(rodSlot, 1f))
            {
                ShowNotice("FISHING ROD BROKE!", 1.6f);
                ReleaseInteract();
            }
        }

        /// <summary>
        /// Completes the harvest cycle using the specified node
        /// </summary>
        /// <param name="node">The node</param>
        private void CompleteHarvestCycle(ResourceNode node)
        {
            if (node == null || !node.IsAvailable)
            {
                return;
            }

            ResourceDef def = node.Def;
            int toolSlot = -1;
            if (def.Tool != ToolRequirement.None)
            {
                toolSlot = _player.Inventory.FindBestHarvestTool(def.Tool);
                if (toolSlot < 0)
                {
                    ShowNotice("TOOL REQUIRED", 1.4f);
                    ReleaseInteract();
                    return;
                }
            }

            int totalItems = 0;
            for (int i = 0; i < def.Drops.Length; i++)
            {
                ItemDrop drop = def.Drops[i];
                if (drop.Chance < 1f && NextRandomFloat() > drop.Chance)
                {
                    continue;
                }

                int count = NextRandomRange(drop.MinCount, drop.MaxCount + 1);
                if (count <= 0)
                {
                    continue;
                }

                totalItems += count;
                if (!TryAddItem(drop.ItemId, count))
                {
                    SpawnDrop(drop.ItemId, count, -1f, 0, false, node.X + 4f, node.Y + 4f);
                    if (_inventoryFullNoticeCooldown <= 0f)
                    {
                        _inventoryFullNoticeCooldown = 1.4f;
                        ShowNotice("INVENTORY FULL - ITEMS DROPPED", 1.5f);
                    }
                }
            }

            _resourcesGathered += totalItems;
            ItemDef shownDef = def.Drops.Length > 0 ? ItemDatabase.Get(def.Drops[0].ItemId) : null;
            if (shownDef != null)
            {
                _effects.FloatingText(node.X, node.Y - 12f, "+" + totalItems + " " + shownDef.Name,
                    new Color(244, 238, 190, 255), 0.65f, 0.85f);
            }

            switch (def.Kind)
            {
                case ResourceKind.Tree:
                case ResourceKind.PineTree:
                case ResourceKind.PalmTree:
                case ResourceKind.DeadTree:
                case ResourceKind.AppleTree:
                    _effects.WoodChips(node.X, node.Y);
                    QueueSound("chop");
                    break;
                case ResourceKind.Rock:
                case ResourceKind.IronVein:
                case ResourceKind.CoalVein:
                case ResourceKind.CrystalCluster:
                    _effects.RockDebris(node.X, node.Y, def.Kind != ResourceKind.Rock);
                    QueueSound("mine");
                    break;
                case ResourceKind.TreasureChest:
                    QueueSound("chest_open");
                    _effects.PickupSparkle(node.X, node.Y - 4f);
                    break;
                case ResourceKind.Shipwreck:
                    _effects.WoodChips(node.X, node.Y);
                    QueueSound("chop");
                    break;
                default:
                    _effects.PickupSparkle(node.X, node.Y - 4f);
                    QueueSound("pickup");
                    break;
            }

            node.YieldsRemaining = Math.Max(0, node.YieldsRemaining - 1);
            node.ShakeTimer = 0.18f;
            node.HitFlashTimer = 0.12f;
            if (node.YieldsRemaining <= 0)
            {
                node.RespawnTimer = def.RespawnSeconds;
                RefreshDynamicBlockedTiles();
            }

            RecordResourceState(node);
            if (toolSlot >= 0 && _player.Inventory.WearDurability(toolSlot, 1f))
            {
                ShowNotice("TOOL BROKE!", 1.6f);
            }
        }

        /// <summary>
        /// Records the resource state using the specified node
        /// </summary>
        /// <param name="node">The node</param>
        internal void RecordResourceState(ResourceNode node)
        {
            if (node == null || string.IsNullOrEmpty(node.Id))
            {
                return;
            }

            if (node.YieldsRemaining >= node.MaxYields && node.RespawnTimer <= 0f)
            {
                _resourceOverrides.Remove(node.Id);
                return;
            }

            if (!_resourceOverrides.TryGetValue(node.Id, out SavedResource saved))
            {
                saved = new SavedResource { Id = node.Id };
                _resourceOverrides[node.Id] = saved;
            }

            saved.YieldsRemaining = node.YieldsRemaining;
            saved.RespawnTimer = node.RespawnTimer;
        }

        /// <summary>
        /// Updates the resources using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        private void UpdateResources(float deltaTime)
        {
            for (int i = 0; i < _activeResources.Count; i++)
            {
                ResourceNode node = _activeResources[i];
                if (node.ShakeTimer > 0f)
                {
                    node.ShakeTimer = Math.Max(0f, node.ShakeTimer - deltaTime);
                }

                if (node.HitFlashTimer > 0f)
                {
                    node.HitFlashTimer = Math.Max(0f, node.HitFlashTimer - deltaTime);
                }

                if (!node.IsAvailable && node.Def.RespawnSeconds > 0f)
                {
                    node.RespawnTimer -= deltaTime;
                    if (_resourceOverrides.TryGetValue(node.Id, out SavedResource saved))
                    {
                        saved.RespawnTimer = Math.Max(0f, node.RespawnTimer);
                    }

                    if (node.RespawnTimer <= 0f)
                    {
                        node.YieldsRemaining = node.MaxYields;
                        node.RespawnTimer = 0f;
                        RecordResourceState(node);
                        RefreshDynamicBlockedTiles();
                        _effects.PickupSparkle(node.X, node.Y - 4f);
                    }
                }
            }
        }

        /// <summary>
        /// Updates the structures using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        private void UpdateStructures(float deltaTime)
        {
            for (int i = 0; i < _structures.Count; i++)
            {
                StructureEntity structure = _structures[i];
                structure.AnimationTime += deltaTime;
                if (structure.Storage != null)
                {
                    structure.Storage.UpdateSpoilage(deltaTime, _player.Temperature >= 55f ? 0.7f : 1f);
                }

                if (structure.HitFlashTimer > 0f)
                {
                    structure.HitFlashTimer = Math.Max(0f, structure.HitFlashTimer - deltaTime);
                }

                if (structure.TrapCooldown > 0f)
                {
                    structure.TrapCooldown = Math.Max(0f, structure.TrapCooldown - deltaTime);
                }

                if (structure.HasActiveJob)
                {
                    if (structure.Kind == StructureKind.Campfire && !structure.Lit)
                    {
                        continue;
                    }

                    structure.JobTimer -= deltaTime;
                    if (structure.JobTimer <= 0f)
                    {
                        CompleteStationJob(structure);
                    }
                }

                if (structure.Kind == StructureKind.SpikeTrap && structure.TrapCooldown <= 0f)
                {
                    bool triggered = false;
                    for (int e = 0; e < _enemies.Count; e++)
                    {
                        EnemyEntity enemy = _enemies[e];
                        if (!enemy.IsAlive)
                        {
                            continue;
                        }

                        float dx = enemy.X - structure.X;
                        float dy = enemy.Y - structure.Y;
                        float reach = 12f + enemy.Def.Radius;
                        if (dx * dx + dy * dy <= reach * reach)
                        {
                            ApplyDamageToEnemy(enemy, 10f, 0f, 0f, false);
                            _effects.Sparks(structure.X, structure.Y, new Color(255, 190, 140, 255), 4);
                            QueueSound("hit");
                            triggered = true;
                            break;
                        }
                    }

                    if (triggered)
                    {
                        structure.TrapCooldown = 0.75f;
                        structure.HitFlashTimer = 0.15f;
                    }
                }
            }
        }

        /// <summary>
        /// Completes the station job using the specified structure
        /// </summary>
        /// <param name="structure">The structure</param>
        private void CompleteStationJob(StructureEntity structure)
        {
            string recipeId = structure.JobRecipeId;
            string resultId = structure.JobResultItemId;
            int count = structure.JobResultCount;
            structure.ClearJob();
            structure.HitFlashTimer = 0.25f;
            RecipeDef recipe = RecipeDatabase.Get(recipeId);
            if (!string.IsNullOrEmpty(resultId))
            {
                if (!TryAddItem(resultId, count))
                {
                    SpawnDrop(resultId, count, -1f, 0, false, structure.X, structure.Y + 8f);
                    ShowNotice("STATION OUTPUT DROPPED - INVENTORY FULL", 1.8f);
                }
                else
                {
                    ShowNotice((structure.Kind == StructureKind.Furnace ? "SMELTED " : "COOKED ") + recipe.Name, 1.7f);
                }
            }

            if (recipe != null)
            {
                _progression.RegisterCraft(recipe);
            }

            _effects.PickupSparkle(structure.X, structure.Y - 6f);
            QueueSound("craft");
        }

        /// <summary>
        /// Updates the drops using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        private void UpdateDrops(float deltaTime)
        {
            float rangeSq = SurvivalConfig.PickupRange * SurvivalConfig.PickupRange;
            for (int i = _drops.Count - 1; i >= 0; i--)
            {
                SurvivalDrop drop = _drops[i];
                drop.Age += deltaTime;
                if (!drop.IsActive)
                {
                    _drops.RemoveAt(i);
                    continue;
                }

                float dx = drop.X - _player.X;
                float dy = drop.Y - _player.Y;
                if (dx * dx + dy * dy > rangeSq || _player.Dead)
                {
                    continue;
                }

                if (_player.Inventory.TryAdd(drop.ItemId, drop.Count, drop.Durability, drop.Charges, drop.Contaminated))
                {
                    _progression.RegisterItemCollected(drop.ItemId);
                    _resourcesGathered += drop.Count;
                    if (_player.AnimState == PlayerAnimState.Idle && _player.ActionTimer <= 0f)
                    {
                        _player.AnimState = PlayerAnimState.PickUp;
                        _player.ActionTimer = 0.16f;
                    }

                    _effects.PickupSparkle(drop.X, drop.Y);
                    QueueSound("pickup");
                    _drops.RemoveAt(i);
                }
                else if (_inventoryFullNoticeCooldown <= 0f)
                {
                    _inventoryFullNoticeCooldown = 1.5f;
                    ShowNotice("INVENTORY FULL", 1.4f);
                    QueueSound("ui_deny");
                }
            }
        }
    }
}
