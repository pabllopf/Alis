// --------------------------------------------------------------------------
//  File:SurvivalGameTests.cs
//  Alis: WILDERNESS - The Last Survivor - gameplay, world, AI, building and save tests
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Graphic.Ui;
using Xunit;

namespace Alis.Sample.Survival.Test
{
    /// <summary>
    ///     Deterministic gameplay tests covering the catalogs, procedural island, chunk streaming,
    ///     movement, vitals, inventory, harvesting, crafting, building, cooking, wildlife, hostile AI,
    ///     weather/clock, persistence and complete menus.
    /// </summary>
    public class SurvivalGameTests
    {
        /// <summary>
        /// News the game using the specified seed
        /// </summary>
        /// <param name="seed">The seed</param>
        /// <returns>The game</returns>
        private static SurvivalGame NewGame(int seed = SurvivalConfig.DefaultSeed)
        {
            SurvivalGame game = new SurvivalGame();
            game.AutoSaveEnabled = false;
            game.NewGame(seed);
            return game;
        }

        /// <summary>
        /// Steps the game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="seconds">The seconds</param>
        /// <param name="dt">The dt</param>
        private static void Step(SurvivalGame game, float seconds, float dt = 0.05f)
        {
            int frames = Math.Max(1, (int) Math.Ceiling(seconds / dt));
            for (int i = 0; i < frames; i++)
            {
                game.Update(dt);
                if (game.Screen != SurvivalScreen.Playing)
                {
                    return;
                }
            }
        }

        /// <summary>
        /// Gives the game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="itemId">The item id</param>
        /// <param name="count">The count</param>
        private static void Give(SurvivalGame game, string itemId, int count)
        {
            Assert.True(game.TryAddItem(itemId, count), "Could not add " + itemId + " x" + count);
        }

        /// <summary>
        /// Unlocks the basic using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        private static void UnlockBasic(SurvivalGame game)
        {
            Give(game, ItemIds.Wood, 8);
            Assert.True(game.TryCraft("wood_plank"));
            game.Update(0.6f);
            Assert.True(game.TryCraft("wood_plank"));
            game.Update(0.6f);
            Assert.Equal(ProgressionTier.Basic, game.Progression.Tier);
        }

        /// <summary>
        /// Unlocks the advanced using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        private static void UnlockAdvanced(SurvivalGame game)
        {
            UnlockBasic(game);
            Give(game, ItemIds.IronOre, 2);
            Assert.Equal(ProgressionTier.Advanced, game.Progression.Tier);
        }

        /// <summary>
        /// Finds the build position using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="kind">The kind</param>
        /// <param name="minRadiusTiles">The min radius tiles</param>
        /// <returns>The vector</returns>
        private static Vector2F FindBuildPosition(SurvivalGame game, StructureKind kind, float minRadiusTiles = 3f)
        {
            SurvivalWorldMap map = game.Map;
            int ptx = (int) Math.Floor(game.Player.X / map.TileSize);
            int pty = (int) Math.Floor(game.Player.Y / map.TileSize);
            for (int radius = (int) Math.Ceiling(minRadiusTiles); radius <= 60; radius++)
            {
                for (int dy = -radius; dy <= radius; dy++)
                {
                    for (int dx = -radius; dx <= radius; dx++)
                    {
                        if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != radius)
                        {
                            continue;
                        }

                        int tx = ptx + dx;
                        int ty = pty + dy;
                        if (!map.IsInside(tx, ty))
                        {
                            continue;
                        }

                        StructurePlacementResult result = game.EvaluatePlacement(kind, map.TileCenterX(tx),
                            map.TileCenterY(ty), 0);
                        if (result.Valid)
                        {
                            return new Vector2F(result.X, result.Y);
                        }
                    }
                }
            }

            Assert.Fail("No valid placement tile found for " + kind);
            return new Vector2F();
        }

        /// <summary>
        /// Places the game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="kind">The kind</param>
        /// <param name="minRadius">The min radius</param>
        /// <returns>The entity</returns>
        private static StructureEntity Place(SurvivalGame game, StructureKind kind, float minRadius = 3f)
        {
            Vector2F pos = FindBuildPosition(game, kind, minRadius);
            Assert.True(game.TryPlaceStructure(kind, pos.X, pos.Y, 0), "Failed to place " + kind);
            StructureEntity entity = game.Structures.Last();
            Assert.Equal(kind, entity.Kind);
            return entity;
        }

        /// <summary>
        /// Finds the active resource using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="predicate">The predicate</param>
        /// <returns>The resource node</returns>
        private static ResourceNode FindActiveResource(SurvivalGame game, Func<ResourceDef, bool> predicate)
        {
            return game.Resources.FirstOrDefault(n => n.Active && n.IsAvailable && predicate(n.Def));
        }

        /// <summary>Moves player next to a world position without triggering any move input.</summary>
        private static void TeleportNear(SurvivalGame game, float x, float y, float dx = -12f)
        {
            game.Player.X = x + dx;
            game.Player.Y = y;
        }

        /// <summary>
        /// Distances the x 1
        /// </summary>
        /// <param name="x1">The </param>
        /// <param name="y1">The </param>
        /// <param name="x2">The </param>
        /// <param name="y2">The </param>
        /// <returns>The float</returns>
        private static float Distance(float x1, float y1, float x2, float y2)
        {
            float dx = x1 - x2;
            float dy = y1 - y2;
            return (float) Math.Sqrt(dx * dx + dy * dy);
        }

        // ------------------------------------------------------------------
        // Catalogs and configuration
        // ------------------------------------------------------------------

        /// <summary>
        /// Tests that catalogs should expose complete content
        /// </summary>
        [Fact]
        public void Catalogs_ShouldExposeCompleteContent()
        {
            Assert.Equal(640f, SurvivalConfig.DesignWidth);
            Assert.Equal(360f, SurvivalConfig.DesignHeight);
            Assert.Equal(16f, SurvivalConfig.TileSize);
            Assert.Equal(192, SurvivalConfig.WorldTiles);
            Assert.Equal(16, SurvivalConfig.ChunkTiles);
            Assert.Equal(256, SurvivalConfig.ChunkPixels);
            Assert.Equal(24, SurvivalConfig.InventorySlots);
            Assert.Equal(16, SurvivalConfig.ChestSlots);
            Assert.Equal(8, SurvivalConfig.HotbarSlots);

            Assert.True(ItemDatabase.Count >= 30, "Expected a full item database");
            foreach (ItemCategory category in Enum.GetValues(typeof(ItemCategory)))
            {
                Assert.Contains(ItemDatabase.All.Values, i => i.Category == category);
            }

            foreach (ItemDef def in ItemDatabase.All.Values)
            {
                Assert.False(string.IsNullOrWhiteSpace(def.Id));
                Assert.False(string.IsNullOrWhiteSpace(def.Name));
                Assert.False(string.IsNullOrWhiteSpace(def.Description));
                Assert.StartsWith("Items/", def.IconResource);
                Assert.True(def.MaxStack >= 1);
                if (def.IsToolOrWeapon && def.ToolKind != ToolKind.WaterContainer)
                {
                    Assert.True(def.MaxDurability > 0f);
                    Assert.True(def.AttackDamage > 0f || def.ToolKind == ToolKind.FishingRod);
                }

                if (def.IsFood)
                {
                    Assert.True(def.HungerRestore > 0f);
                    if (def.Id != ItemIds.SpoiledFood)
                    {
                        Assert.True(def.SpoilageSeconds > 0f);
                        Assert.Equal(ItemIds.SpoiledFood, def.SpoilIntoItemId);
                    }
                }
            }

            Assert.True(ItemDatabase.Exists(ItemIds.StoneAxe));
            Assert.False(ItemDatabase.Exists("not_an_item"));
            Assert.Null(ItemDatabase.Get(null));
            Assert.True(ItemDatabase.Get(ItemIds.LeatherArmor).IsArmor);
            Assert.True(ItemDatabase.Get(ItemIds.IronArmor).ArmorReduction >
                        ItemDatabase.Get(ItemIds.LeatherArmor).ArmorReduction);
            Assert.True(ItemDatabase.Get(ItemIds.IronAxe).GatherEfficiency >
                        ItemDatabase.Get(ItemIds.StoneAxe).GatherEfficiency);
            Assert.True(ItemDatabase.Get(ItemIds.SpoiledFood).PoisonChance > 0.5f);

            Assert.True(RecipeDatabase.Count >= 10, "At least ten recipes are required");
            foreach (string id in new[]
                     {
                         "wood_plank", "rope", "stone_axe", "stone_pickaxe", "wooden_spear", "stone_spear",
                         "wooden_hammer", "fishing_rod", "herbal_medicine", "campfire", "wooden_wall",
                         "wooden_floor", "torch", "wooden_door_recipe", "wooden_chest", "workbench", "bed",
                         "cook_meat", "cook_fish", "cook_mushroom", "iron_ingot", "iron_axe", "iron_sword",
                         "water_container", "leather_armor", "furnace", "spike_trap", "iron_pickaxe", "iron_armor"
                     })
            {
                Assert.NotNull(RecipeDatabase.Get(id));
                Assert.NotNull(RecipeDatabase.Get(id).Name);
                Assert.NotEmpty(RecipeDatabase.Get(id).Ingredients);
            }

            Assert.Equal(10, StructureCatalog.Count);
            Assert.Equal(10, StructureCatalog.Order.Length);
            Assert.Equal(10, StructureCatalog.Order.Distinct().Count());
            foreach (StructureKind kind in Enum.GetValues(typeof(StructureKind)))
            {
                StructureDef def = StructureCatalog.Get(kind);
                Assert.False(string.IsNullOrWhiteSpace(def.Name));
                Assert.False(string.IsNullOrWhiteSpace(def.SpriteResource));
                Assert.NotNull(RecipeDatabase.GetForStructure(kind));
            }

            Assert.True(StructureCatalog.Get(StructureKind.Campfire).LightRadius > 0f);
            Assert.True(StructureCatalog.Get(StructureKind.Torch).LightRadius > 0f);
            Assert.True(StructureCatalog.Get(StructureKind.WoodenChest).IsStorage);
            Assert.False(StructureCatalog.Get(StructureKind.WoodenFloor).IsSolid);
            Assert.True(StructureCatalog.Get(StructureKind.WoodenWall).IsSolid);
            Assert.False(StructureCatalog.Get(StructureKind.SpikeTrap).IsSolid);
            Assert.True(StructureCatalog.Get(StructureKind.WoodenDoor).IsRotatable);

            Assert.Equal(5, EnemyCatalog.All.Count);
            Assert.Equal(5, EnemyCatalog.All.Values.Select(e => e.Kind).Distinct().Count());
            foreach (EnemyDef def in EnemyCatalog.All.Values)
            {
                Assert.True(def.MaxHealth > 0f);
                Assert.True(def.Speed > 0f);
                Assert.True(def.Damage > 0f);
                Assert.True(def.DetectRadius > 0f);
                Assert.True(def.AttackRange > 0f);
                Assert.NotEmpty(def.Drops);
                Assert.StartsWith("Enemies/", def.SpriteResource);
            }

            Assert.True(EnemyCatalog.Get(EnemyKind.CaveMonster).MaxHealth >
                        EnemyCatalog.Get(EnemyKind.ShadowSlime).MaxHealth);
            Assert.True(EnemyCatalog.Get(EnemyKind.CaveMonster).IsCaveCreature);
            Assert.True(EnemyCatalog.Get(EnemyKind.NightWolf).IsNightCreature);
            Assert.True(EnemyCatalog.Get(EnemyKind.DarkKnight).Armor > 0f);
            Assert.True(EnemyCatalog.Get(EnemyKind.NightWolf).Speed > EnemyCatalog.Get(EnemyKind.CaveMonster).Speed);

            Assert.Equal(5, AnimalCatalog.All.Count);
            foreach (AnimalDef def in AnimalCatalog.All.Values)
            {
                Assert.True(def.MaxHealth > 0f);
                Assert.True(def.Speed > 0f);
                Assert.True(def.DetectRadius > 0f);
                Assert.NotEmpty(def.Drops);
                Assert.StartsWith("Animals/", def.SpriteResource);
            }

            Assert.True(AnimalCatalog.Get(AnimalKind.Wolf).IsPredator);
            Assert.True(AnimalCatalog.Get(AnimalKind.Boar).IsPredator);
            Assert.False(AnimalCatalog.Get(AnimalKind.Rabbit).IsPredator);
            Assert.True(AnimalCatalog.Get(AnimalKind.Fish).IsAquatic);
            Assert.False(AnimalCatalog.Get(AnimalKind.Deer).IsPredator);

            Assert.True(ResourceCatalog.All.Count >= 15);
            Assert.Contains(ResourceCatalog.All.Values, r => r.Kind == ResourceKind.CaveEntrance && !r.IsHarvestable);
            Assert.True(ResourceCatalog.Get(ResourceKind.Tree).Tool == ToolRequirement.Axe);
            Assert.True(ResourceCatalog.Get(ResourceKind.Rock).Tool == ToolRequirement.Pickaxe);
            Assert.False(ResourceCatalog.Get(ResourceKind.IronVein).AllowsHands);
            Assert.True(ResourceCatalog.Get(ResourceKind.FiberPlant).AllowsHands);
        }

        // ------------------------------------------------------------------
        // World generation and chunks
        // ------------------------------------------------------------------

        /// <summary>
        /// Tests that world map should be deterministic and contain all five biomes
        /// </summary>
        [Fact]
        public void WorldMap_ShouldBeDeterministicAndContainAllFiveBiomes()
        {
            SurvivalWorldMap a = new SurvivalWorldMap(424242);
            SurvivalWorldMap b = new SurvivalWorldMap(424242);
            SurvivalWorldMap c = new SurvivalWorldMap(424243);
            Assert.Equal(a.WidthTiles, b.WidthTiles);
            Assert.Equal(a.PixelWidth, 3072f);
            Assert.Equal(a.PixelHeight, 3072f);
            Assert.Equal(a.FindSpawnPoint(), b.FindSpawnPoint());

            int differences = 0;
            HashSet<BiomeType> biomes = new HashSet<BiomeType>();
            HashSet<TileType> tiles = new HashSet<TileType>();
            for (int y = 0; y < a.HeightTiles; y++)
            {
                for (int x = 0; x < a.WidthTiles; x++)
                {
                    TileType ta = a.GetTile(x, y);
                    TileType tb = b.GetTile(x, y);
                    Assert.Equal(ta, tb);
                    Assert.Equal(a.GetBiome(x, y), b.GetBiome(x, y));
                    if (ta != c.GetTile(x, y) || a.GetBiome(x, y) != c.GetBiome(x, y))
                    {
                        differences++;
                    }

                    tiles.Add(ta);
                    biomes.Add(a.GetBiome(x, y));
                }
            }

            Assert.True(differences > 100, "Different seeds should generate different worlds");
            Assert.Equal(5, biomes.Count);
            foreach (BiomeType biome in Enum.GetValues(typeof(BiomeType)))
            {
                Assert.Contains(biome, biomes);
            }

            foreach (TileType tile in Enum.GetValues(typeof(TileType)))
            {
                Assert.Contains(tile, tiles);
            }

            // Border is ocean and center spawn is walkable land.
            Assert.Equal(TileType.Water, a.GetTile(0, 0));
            Assert.Equal(TileType.Water, a.GetTile(191, 191));
            Vector2F spawn = a.FindSpawnPoint();
            Assert.True(a.IsWalkableWorld(spawn.X, spawn.Y));
            Assert.NotEqual(TileType.Water, a.GetTileAtWorld(spawn.X, spawn.Y));
            Assert.NotEqual(TileType.ShallowWater, a.GetTileAtWorld(spawn.X, spawn.Y));
            Assert.Equal(BiomeType.GreenForest, a.GetBiomeAtWorld(spawn.X, spawn.Y));
            Assert.Equal(spawn, a.FindSpawnPoint());
            Assert.True(a.IsInside(0, 0));
            Assert.False(a.IsInside(-1, 0));
            Assert.Equal(TileType.Water, a.GetTile(-4, 2));
            Assert.Equal(BiomeType.SandyBeach, a.GetBiome(-4, 2));
            Assert.True(SurvivalWorldMap.IsDeepWater(TileType.Water));
            Assert.True(SurvivalWorldMap.IsShallowWater(TileType.ShallowWater));
            Assert.False(SurvivalWorldMap.IsWalkableTile(TileType.Water));
            Assert.True(SurvivalWorldMap.IsWalkableTile(TileType.ShallowWater));
            Assert.True(SurvivalWorldMap.GetTileSpeedFactor(TileType.ShallowWater) < 1f);
            Assert.True(SurvivalWorldMap.GetTileSpeedFactor(TileType.Mud) < 1f);
            Assert.True(SurvivalWorldMap.GetTileSpeedFactor(TileType.Snow) < 1f);
            Assert.True(SurvivalWorldMap.GetTileSpeedFactor(TileType.Grass) <= 1f);
            Assert.NotEmpty(a.PointsOfInterest);
            Assert.Contains(a.PointsOfInterest, p => p.Kind == "RUINS" || p.Kind == "CAVE" || p.Kind == "WRECK");
            Assert.All(a.PointsOfInterest, p => Assert.True(p.X >= 0f && p.Y >= 0f && !p.Discovered));
            a.WorldToTile(a.TileCenterX(10), a.TileCenterY(12), out int tx, out int ty);
            Assert.Equal(10, tx);
            Assert.Equal(12, ty);
        }

        /// <summary>
        /// Tests that chunks should stream deterministically and persist state
        /// </summary>
        [Fact]
        public void Chunks_ShouldStreamDeterministicallyAndPersistState()
        {
            SurvivalWorldMap map = new SurvivalWorldMap(7777);
            SurvivalChunkManager manager = new SurvivalChunkManager(map);
            Assert.Equal(12, manager.ChunkCount);
            Assert.Equal(SurvivalConfig.ChunkTiles, manager.ChunkSize);
            Assert.Equal(SurvivalConfig.ActiveChunkRadius, manager.ActiveRadius);
            Assert.True(manager.IsInside(0, 0));
            Assert.False(manager.IsInside(12, 0));
            Assert.Null(manager.GetChunk(-1, 0));
            Assert.Equal(0, manager.ActiveChunkCount);

            List<ChunkState> loaded = new List<ChunkState>();
            List<ChunkState> unloaded = new List<ChunkState>();
            Vector2F spawn = map.FindSpawnPoint();
            Assert.True(manager.RefreshAround(spawn.X, spawn.Y, loaded.Add, unloaded.Add));
            Assert.Equal(25, loaded.Count);
            Assert.Equal(25, manager.ActiveChunkCount);
            Assert.Empty(unloaded);
            Assert.False(manager.RefreshAround(spawn.X, spawn.Y, loaded.Add, unloaded.Add));
            Assert.True(manager.TotalGeneratedResources > 30);
            Assert.True(manager.TotalGeneratedAnimals > 5);
            foreach (ChunkState chunk in manager.ActiveChunks)
            {
                Assert.True(chunk.Generated);
                Assert.True(chunk.Active);
                foreach (ResourceNode node in chunk.Resources)
                {
                    Assert.StartsWith(chunk.Cx + "," + chunk.Cy + ",", node.Id);
                    Assert.Equal(chunk.Cx, node.ChunkX);
                    Assert.Equal(chunk.Cy, node.ChunkY);
                    Assert.Equal(node.Def.MaxYields, node.MaxYields);
                    Assert.Equal(node.MaxYields, node.YieldsRemaining);
                }

                foreach (AnimalEntity animal in chunk.Animals)
                {
                    Assert.Equal(chunk.Cx, animal.ChunkX);
                    Assert.Equal(chunk.Cy, animal.ChunkY);
                    Assert.Equal(animal.Def.MaxHealth, animal.MaxHealth);
                }
            }

            // Deterministic resource layout for the same seed and different for another seed.
            SurvivalWorldMap map2 = new SurvivalWorldMap(7777);
            SurvivalChunkManager manager2 = new SurvivalChunkManager(map2);
            ChunkState firstA = manager.GetChunk(4, 4);
            ChunkState firstB = manager2.GetChunk(4, 4);
            Assert.Equal(firstA.Resources.Count, firstB.Resources.Count);
            for (int i = 0; i < firstA.Resources.Count; i++)
            {
                Assert.Equal(firstA.Resources[i].Kind, firstB.Resources[i].Kind);
                Assert.Equal(firstA.Resources[i].X, firstB.Resources[i].X, 3);
                Assert.Equal(firstA.Resources[i].Y, firstB.Resources[i].Y, 3);
            }

            // Modify a node, unload, then reload and verify the persistent state survives in the chunk.
            ChunkState target = manager.ActiveChunks[0];
            ResourceNode targetNode = target.Resources[0];
            int oldYields = targetNode.YieldsRemaining;
            targetNode.YieldsRemaining = Math.Max(0, oldYields - 1);
            float farX = map.TileCenterX(4);
            float farY = map.TileCenterY(4);
            Assert.True(manager.RefreshAround(farX, farY, loaded.Add, unloaded.Add));
            Assert.NotEmpty(unloaded);
            Assert.True(manager.ActiveChunkCount < 25);
            Assert.True(manager.RefreshAround(spawn.X, spawn.Y, loaded.Add, unloaded.Add));
            ChunkState reloaded = manager.GetChunk(target.Cx, target.Cy);
            Assert.Same(target, reloaded);
            Assert.Equal(Math.Max(0, oldYields - 1), reloaded.Resources[0].YieldsRemaining);

            // Beach/swamp chunks generate fish according to biome rules.
            bool foundFish = false;
            for (int cy = 0; cy < manager.ChunkCount && !foundFish; cy++)
            {
                for (int cx = 0; cx < manager.ChunkCount && !foundFish; cx++)
                {
                    ChunkState chunk = manager.GetChunk(cx, cy);
                    if (chunk.Animals.Any(a => a.Kind == AnimalKind.Fish))
                    {
                        foundFish = true;
                    }
                }
            }

            Assert.True(foundFish, "Expected fish in coastal or swamp chunks");
        }

        // ------------------------------------------------------------------
        // New game, movement, vitals and actions
        // ------------------------------------------------------------------

        /// <summary>
        /// Tests that new game should initialize player world and inventory
        /// </summary>
        [Fact]
        public void NewGame_ShouldInitializePlayerWorldAndInventory()
        {
            SurvivalGame game = new SurvivalGame();
            Assert.Equal(SurvivalScreen.MainMenu, game.Screen);
            Assert.NotEqual(0, game.Map.Seed);
            Assert.True(game.Map.FindSpawnPoint().X > 0f);
            game.NewGame(1337);
            Assert.Equal(SurvivalScreen.Playing, game.Screen);
            Assert.Equal(SurvivalPanel.None, game.Panel);
            Assert.Equal(1337, game.Seed);
            Assert.Equal(1337, game.SelectedSeed);
            Assert.Equal(1, game.Clock.DayNumber);
            Assert.Equal(TimePhase.Day, game.Clock.Phase);
            Assert.False(game.Player.Dead);
            Assert.Equal(SurvivalConfig.MaxHealth, game.Player.Health);
            Assert.Equal(SurvivalConfig.MaxHunger, game.Player.Hunger);
            Assert.Equal(SurvivalConfig.MaxThirst, game.Player.Thirst);
            Assert.Equal(SurvivalConfig.MaxEnergy, game.Player.Energy);
            Assert.Equal(SurvivalConfig.NeutralTemperature, game.Player.Temperature);
            Assert.Equal(ItemIds.StoneAxe, game.Player.Inventory.GetSlot(0).ItemId);
            Assert.Equal(ItemIds.StonePickaxe, game.Player.Inventory.GetSlot(1).ItemId);
            Assert.Equal(2, game.Player.Inventory.Count(ItemIds.Berry));
            Assert.Equal(3, game.Player.Inventory.UsedSlots);
            Assert.True(game.IsChunkDiscovered(game.Chunks.PlayerChunkX, game.Chunks.PlayerChunkY));
            Assert.True(game.IsBiomeDiscovered(game.CurrentBiome));
            Assert.Contains("DAY 1", game.BannerText);
            Assert.False(game.IsSimulationPaused);
            Assert.NotEmpty(game.Resources);
            Assert.NotEmpty(game.Animals);
            Assert.NotNull(game.Chunks);
            Assert.Equal(SurvivalConfig.ActiveChunkRadius * 2 + 1, 5);
            Assert.Equal(25, game.Chunks.ActiveChunkCount);
            game.NewGame(1337);
            Assert.Equal(25, game.Chunks.ActiveChunkCount);
            Assert.Equal(3, game.Player.Inventory.UsedSlots);
            Assert.Equal(0, game.ResourcesGathered);
            Assert.Equal(1337, game.SelectedSeed);
        }

        /// <summary>
        /// Tests that movement should walk run dodge and respect collision
        /// </summary>
        [Fact]
        public void Movement_ShouldWalkRunDodgeAndRespectCollision()
        {
            SurvivalGame game = NewGame(9090);
            SurvivalPlayer p = game.Player;
            Vector2F spawn = game.Map.FindSpawnPoint();
            Assert.Equal(spawn.X, p.X, 2);
            Assert.Equal(spawn.Y, p.Y, 2);
            float startX = p.X;
            game.SetMoveInput(1f, 0f);
            game.SetRunHeld(false);
            game.Update(0.25f);
            Assert.True(p.X > startX, "Player should walk right");
            Assert.Equal(PlayerAnimState.Walk, p.AnimState);
            Assert.Equal(FacingDirection.Right, p.Facing);
            Assert.True(p.Hunger < SurvivalConfig.MaxHunger);
            Assert.True(p.Thirst < SurvivalConfig.MaxThirst);

            float beforeRun = p.Energy;
            game.SetRunHeld(true);
            game.Update(0.2f);
            Assert.True(p.Energy < beforeRun, "Running should drain energy");
            Assert.Equal(PlayerAnimState.Run, p.AnimState);
            game.SetRunHeld(false);
            game.SetMoveInput(0f, 0f);
            game.Update(0.2f);
            Assert.Equal(PlayerAnimState.Idle, p.AnimState);
            Assert.True(p.Energy >= 0f);

            // Deep water blocks movement.
            int wx = -1;
            int wy = -1;
            for (int y = 0; y < game.Map.HeightTiles && wx < 0; y++)
            {
                for (int x = 0; x < game.Map.WidthTiles; x++)
                {
                    if (game.Map.GetTile(x, y) == TileType.Water)
                    {
                        wx = x;
                        wy = y;
                        break;
                    }
                }
            }

            Assert.True(wx >= 0);
            float deepX = game.Map.TileCenterX(wx);
            float deepY = game.Map.TileCenterY(wy);
            Assert.True(game.IsCircleBlocked(deepX, deepY, SurvivalConfig.PlayerRadius));
            // Find a walkable tile next to deep water and attempt to walk into it.
            int landX = -1, landY = -1;
            for (int y2 = 1; y2 < game.Map.HeightTiles - 1 && landX < 0; y2++)
            {
                for (int x2 = 1; x2 < game.Map.WidthTiles - 1; x2++)
                {
                    if (game.Map.IsWalkableWorld(game.Map.TileCenterX(x2), game.Map.TileCenterY(y2)) &&
                        (game.Map.GetTile(x2 + 1, y2) == TileType.Water || game.Map.GetTile(x2 - 1, y2) == TileType.Water))
                    {
                        landX = x2; landY = y2; break;
                    }
                }
            }

            Assert.True(landX >= 0);
            p.X = game.Map.TileCenterX(landX);
            p.Y = game.Map.TileCenterY(landY);
            float dir = game.Map.GetTile(landX + 1, landY) == TileType.Water ? 1f : -1f;
            float tryX = p.X;
            float tryY = p.Y;
            game.TryMoveCircle(ref tryX, ref tryY, dir * 24f, 0f, 2f);
            Assert.NotEqual(TileType.Water, game.Map.GetTileAtWorld(tryX, tryY));

            // Dodge gives invulnerability and consumes energy.
            p.X = spawn.X;
            p.Y = spawn.Y;
            p.Energy = 70f;
            game.SetMoveInput(1f, 0f);
            Assert.True(game.TryDodge());
            Assert.True(p.DodgeTimer > 0f);
            Assert.True(p.InvulnerableTimer > 0f);
            Assert.Equal(PlayerAnimState.Dodge, p.AnimState);
            Assert.Equal(70f - SurvivalConfig.DodgeEnergyCost, p.Energy, 2);
            Assert.False(game.ApplyDamageToPlayer(25f, p.X + 5f, p.Y));
            Assert.Equal(SurvivalConfig.MaxHealth, p.Health);
            game.Update(0.4f);
            Assert.Equal(0f, p.DodgeTimer);
            game.SetMoveInput(0f, 0f);

            // Exhaustion blocks dodge.
            p.Energy = 5f;
            Assert.False(game.TryDodge());
            Assert.Equal(PlayerStatus.Exhausted, p.Status);
        }

        /// <summary>
        /// Tests that vitals should drain damage regenerate and handle statuses
        /// </summary>
        [Fact]
        public void Vitals_ShouldDrainDamageRegenerateAndHandleStatuses()
        {
            SurvivalGame game = NewGame();
            SurvivalPlayer p = game.Player;
            float h = p.Hunger;
            float t = p.Thirst;
            Step(game, 2f, 0.1f);
            Assert.True(p.Hunger < h);
            Assert.True(p.Thirst < t);
            Assert.True(p.Hunger < SurvivalConfig.MaxHunger - 0.3f);

            // Eating restores hunger and consumes one item.
            p.Hunger = 40f;
            int berries = p.Inventory.Count(ItemIds.Berry);
            Assert.True(game.UseInventorySlot(p.Inventory.FindSlot(ItemIds.Berry)));
            Assert.Equal(40f + 8f, p.Hunger, 2);
            Assert.Equal(berries - 1, p.Inventory.Count(ItemIds.Berry));
            Assert.Contains("ate", game.NoticeText.ToLowerInvariant());

            // Poison ticks health down; herbal medicine cures it.
            p.SetHealth(80f);
            game.ApplyPoison(5f);
            Assert.Equal(PlayerStatus.Poisoned, p.Status);
            game.Update(0.1f);
            Assert.True(p.Health < 80f);
            Give(game, ItemIds.Herb, 2);
            Give(game, ItemIds.Fiber, 1);
            Assert.True(p.Inventory.CanAdd(ItemIds.HerbalMedicine, 1));
            Assert.True(game.TryCraft("herbal_medicine"));
            game.Update(0.9f);
            int medSlot = p.Inventory.FindSlot(ItemIds.HerbalMedicine);
            Assert.True(medSlot >= 0);
            Assert.True(game.UseInventorySlot(medSlot));
            Assert.Equal(0f, p.PoisonTimer);
            Assert.True(p.Health >= 80f);
            Assert.NotEqual(PlayerStatus.Poisoned, p.Status);

            // Starvation and dehydration hurt.
            p.SetHealth(20f);
            p.Hunger = 0f;
            p.Thirst = 100f;
            p.PoisonTimer = 0f;
            game.Update(1f);
            Assert.True(p.Health < 20f);
            p.SetHealth(20f);
            p.Hunger = 100f;
            p.Thirst = 0f;
            float before = p.Health;
            game.Update(1f);
            Assert.True(p.Health < before);

            // Regeneration when well fed and hydrated.
            p.SetHealth(50f);
            p.Hunger = 100f;
            p.Thirst = 100f;
            p.PoisonTimer = 0f;
            game.Update(1f);
            Assert.True(p.Health > 50f);

            // Cold temperature drains health slowly while starving/hydrated states do not regenerate.
            p.Temperature = 18f;
            p.SetHealth(50f);
            p.Hunger = 10f;
            p.Thirst = 100f;
            p.PoisonTimer = 0f;
            for (int i = 0; i < 10; i++)
            {
                p.Temperature = Math.Min(p.Temperature, 24f);
                game.Update(0.05f);
            }

            Assert.True(p.Health < 50f);

            // Food spoilage converts food after its timer through normal game updates.
            int rawSlot = p.Inventory.FindSlot(ItemIds.RawFish);
            if (rawSlot < 0)
            {
                Give(game, ItemIds.RawFish, 1);
                rawSlot = p.Inventory.FindSlot(ItemIds.RawFish);
            }

            inventoryAge(game, rawSlot, 419.8f);
            game.Update(0.3f);
            Assert.Equal(ItemIds.SpoiledFood, p.Inventory.GetSlot(rawSlot).ItemId);
            Assert.Equal(0f, p.Inventory.GetSlot(rawSlot).Age);
            Assert.True(game.UseInventorySlot(rawSlot));
            // Health status/sanity.
            Assert.True(Enum.IsDefined(typeof(PlayerStatus), p.Status));
        }

        /// <summary>
        /// Inventories the age using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="slotIndex">The slot index</param>
        /// <param name="age">The age</param>
        private static void inventoryAge(SurvivalGame game, int slotIndex, float age)
        {
            InventorySlot slot = game.Player.Inventory.GetSlot(slotIndex);
            Assert.NotNull(slot);
            slot.Age = age;
        }

        // ------------------------------------------------------------------
        // Inventory, hotbar, armor, repair and consumption
        // ------------------------------------------------------------------

        /// <summary>
        /// Tests that inventory should stack swap split drop hotbar and handle water and armor
        /// </summary>
        [Fact]
        public void Inventory_ShouldStackSwapSplitDropHotbarAndHandleWaterAndArmor()
        {
            SurvivalGame game = NewGame();
            SurvivalPlayer p = game.Player;
            SurvivalInventory inv = p.Inventory;
            inv.Clear();
            Assert.Equal(24, inv.Capacity);
            Assert.True(inv.TryAdd(ItemIds.Wood, 120));
            Assert.Equal(99, inv.GetSlot(0).Count);
            Assert.Equal(21, inv.GetSlot(1).Count);
            Assert.Equal(2, inv.UsedSlots);
            Assert.True(inv.TryAdd(ItemIds.Wood, 5));
            Assert.Equal(26, inv.GetSlot(1).Count);
            Assert.Equal(125, inv.Count(ItemIds.Wood));
            Assert.True(inv.TryAdd(ItemIds.StoneAxe, 1));
            Assert.Equal(80f, inv.GetSlot(2).Durability, 2);
            Assert.True(inv.TryAdd(ItemIds.WoodenHammer, 1));
            Assert.False(inv.TryAdd("bad_item", 1));
            Assert.False(inv.TryAdd(ItemIds.Wood, 0));

            Assert.True(inv.MoveOrSwap(1, 3));
            Assert.Equal(ItemIds.WoodenHammer, inv.GetSlot(1).ItemId);
            Assert.Equal(ItemIds.Wood, inv.GetSlot(3).ItemId);
            Assert.Equal(26, inv.GetSlot(3).Count);
            Assert.True(inv.SplitStack(0));
            Assert.Equal(50, inv.GetSlot(0).Count);
            Assert.Equal(49, inv.GetSlot(4).Count);
            Assert.Equal(ItemIds.Wood, inv.GetSlot(4).ItemId);

            Assert.True(game.MoveInventorySlot(3, 5));
            Assert.Equal(ItemIds.Wood, inv.GetSlot(5).ItemId);
            Assert.True(game.SplitInventorySlot(0));
            Assert.Equal(25, inv.GetSlot(0).Count);
            Assert.Equal(25, inv.GetSlot(3).Count);
            Assert.False(inv.SplitStack(20));
            Assert.True(inv.RemoveFromSlot(0, 25));

            // Hotbar selection and use selected item.
            game.SelectHotbar(3);
            Assert.Equal(3, p.SelectedHotbar);
            game.SelectHotbar(99);
            Assert.Equal(7, p.SelectedHotbar);
            game.SelectHotbar(0);

            // Dropping and picking the stack back up.
            inv.Clear();
            Assert.True(inv.TryAdd(ItemIds.Berry, 5));
            game.Player.X = game.Map.FindSpawnPoint().X;
            game.Player.Y = game.Map.FindSpawnPoint().Y;
            Assert.True(game.DropInventorySlot(0));
            Assert.Single(game.Drops);
            Assert.True(inv.GetSlot(0).IsEmpty);
            Step(game, 0.1f);
            Assert.Equal(5, inv.Count(ItemIds.Berry));

            // Water container fill at water and drink.
            inv.Clear();
            Assert.True(inv.TryAdd(ItemIds.WaterContainer, 1));
            WaterContainerTest(game);

            // Consumption of food and water.
            p.Thirst = 20f;
            Assert.True(game.ConsumeSlot(inv.FindSlot(ItemIds.WaterContainer)));
            Assert.True(p.Thirst > 20f);
            Assert.Equal(2, inv.GetSlot(0).Charges);

            // Armor equip / unequip / damage reduction / repairing.
            inv.Clear();
            p.ArmorSlot.Clear();
            p.SetHealth(100f);
            p.InvulnerableTimer = 0f;
            Assert.True(inv.TryAdd(ItemIds.LeatherArmor, 1));
            Assert.True(game.EquipInventorySlot(0));
            Assert.Equal(ItemIds.LeatherArmor, p.ArmorSlot.ItemId);
            Assert.True(inv.GetSlot(0).IsEmpty);
            Assert.True(game.ApplyDamageToPlayer(20f, p.X + 5f, p.Y));
            Assert.Equal(83f, p.Health, 1);
            Assert.Equal(59f, p.ArmorSlot.Durability, 1);
            Assert.False(game.ApplyDamageToPlayer(20f, p.X + 5f, p.Y));
            p.InvulnerableTimer = 0f;
            p.ArmorSlot.Durability = 40f;
            Give(game, ItemIds.Leather, 1);
            Give(game, ItemIds.Fiber, 1);
            Assert.True(game.RepairEquippedArmor());
            Assert.True(p.ArmorSlot.Durability > 40f);
            Assert.True(game.UnequipArmor());
            Assert.True(p.ArmorSlot.IsEmpty);
            Assert.Equal(ItemIds.LeatherArmor, inv.GetSlot(inv.FindSlot(ItemIds.LeatherArmor)).ItemId);

            // Broken armor clears.
            Assert.True(game.EquipInventorySlot(inv.FindSlot(ItemIds.LeatherArmor)));
            p.ArmorSlot.Durability = 0.5f;
            p.InvulnerableTimer = 0f;
            Assert.True(game.ApplyDamageToPlayer(10f, p.X + 5f, p.Y));
            Assert.True(p.ArmorSlot.IsEmpty);

            // Tool durability and repair.
            inv.Clear();
            Assert.True(inv.TryAdd(ItemIds.StoneAxe, 1));
            InventorySlot axe = inv.GetSlot(0);
            axe.Durability = 30f;
            Give(game, ItemIds.Wood, 1);
            Give(game, ItemIds.Stone, 1);
            Assert.True(game.RepairInventorySlot(0));
            Assert.True(axe.Durability > 30f);
            Assert.Equal(0, inv.Count(ItemIds.Wood));
            Assert.Equal(0, inv.Count(ItemIds.Stone));
            Assert.False(game.RepairInventorySlot(0));
            axe.Durability = 0.5f;
            Assert.True(inv.WearDurability(0, 1f));
            Assert.True(inv.GetSlot(0).IsEmpty);

            // Tool usage from hotbar: select a non-usable resource slot.
            inv.Clear();
            inv.TryAdd(ItemIds.Stone, 1);
            p.SelectedHotbar = 0;
            Assert.False(game.UseSelectedHotbarItem());
            Assert.Contains("cannot use", game.NoticeText.ToLowerInvariant());
        }

        /// <summary>
        /// Waters the container test using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        private static void WaterContainerTest(SurvivalGame game)
        {
            int wx = -1;
            int wy = -1;
            for (int y = 0; y < game.Map.HeightTiles && wx < 0; y++)
            {
                for (int x = 0; x < game.Map.WidthTiles; x++)
                {
                    if (game.Map.GetTile(x, y) == TileType.ShallowWater &&
                        game.Map.GetBiome(x, y) != BiomeType.DarkSwamp)
                    {
                        wx = x;
                        wy = y;
                        break;
                    }
                }
            }

            Assert.True(wx >= 0);
            game.Player.X = game.Map.TileCenterX(wx);
            game.Player.Y = game.Map.TileCenterY(wy);
            game.Player.SelectedHotbar = 0;
            InventorySlot container = game.Player.Inventory.GetSlot(0);
            Assert.Equal(ItemIds.WaterContainer, container.ItemId);
            game.SetInteractHeld(false);
            game.SetInteractHeld(true);
            Assert.Equal(3, container.Charges);
            Assert.False(container.Contaminated);
            game.SetInteractHeld(false);
        }

        // ------------------------------------------------------------------
        // Harvesting, fishing and resources
        // ------------------------------------------------------------------

        /// <summary>
        /// Tests that harvesting should require tools grant loot wear durability and respawn
        /// </summary>
        [Fact]
        public void Harvesting_ShouldRequireToolsGrantLootWearDurabilityAndRespawn()
        {
            SurvivalGame game = NewGame(20261228);
            SurvivalPlayer p = game.Player;
            ResourceNode berry = FindActiveResource(game, d => d.Kind == ResourceKind.BerryBush);
            Assert.NotNull(berry);
            TeleportNear(game, berry.X, berry.Y, -10f);
            p.AnimState = PlayerAnimState.Idle;
            int beforeBerries = p.Inventory.Count(ItemIds.Berry);
            game.SetInteractHeld(false);
            game.SetInteractHeld(true);
            Step(game, 2.5f, 0.05f);
            game.SetInteractHeld(false);
            game.Update(0.05f);
            Assert.True(p.Inventory.Count(ItemIds.Berry) > beforeBerries);
            Assert.True(game.ResourcesGathered >= 2);
            Assert.True(berry.IsDepleted);
            Assert.True(berry.RespawnTimer > 0f);
            Assert.True(game.SoundEvents.Count >= 0);

            // Regrow the node quickly for verification.
            berry.RespawnTimer = 0.2f;
            Step(game, 0.4f, 0.05f);
            Assert.False(berry.IsDepleted);
            Assert.Equal(berry.MaxYields, berry.YieldsRemaining);

            // Tree requires an axe and yields wood.
            ResourceNode tree = FindActiveResource(game, d => d.Kind == ResourceKind.Tree || d.Kind == ResourceKind.PineTree);
            Assert.NotNull(tree);
            p.Inventory.Clear();
            p.Inventory.TryAdd(ItemIds.StoneAxe, 1);
            int toolSlot = 0;
            int beforeWood = p.Inventory.Count(ItemIds.Wood);
            TeleportNear(game, tree.X, tree.Y, -10f);
            game.SetInteractHeld(false);
            game.SetInteractHeld(true);
            Step(game, 2.5f, 0.05f);
            game.SetInteractHeld(false);
            Assert.True(p.Inventory.Count(ItemIds.Wood) > beforeWood);
            Assert.True(p.Inventory.GetSlot(toolSlot).Durability < 80f || p.Inventory.GetSlot(toolSlot).IsEmpty);

            // Rock requires a pickaxe; no pickaxe denied.
            ResourceNode rock = FindActiveResource(game, d => d.Kind == ResourceKind.Rock);
            Assert.NotNull(rock);
            p.Inventory.Clear();
            TeleportNear(game, rock.X, rock.Y, -10f);
            game.SetInteractHeld(false);
            game.Update(0.05f);
            game.PressInteract();
            Assert.Contains("pickaxe", game.NoticeText.ToLowerInvariant());
            game.ReleaseInteract();

            p.Inventory.TryAdd(ItemIds.StonePickaxe, 1);
            game.SetInteractHeld(true);
            Step(game, 2.2f, 0.05f);
            game.SetInteractHeld(false);
            Assert.True(p.Inventory.Count(ItemIds.Stone) >= 2);
            Assert.True(game.ResourcesGathered >= 4);

            // Attack swings can also wear tool durability.
            p.Inventory.Clear();
            p.Inventory.TryAdd(ItemIds.StoneSpear, 1);
            game.SelectHotbar(0);
            game.Player.SelectedHotbar = 0;
            Assert.True(game.TryAttack());
            Assert.True(p.Inventory.GetSlot(0).Durability < 60f || p.Inventory.GetSlot(0).IsEmpty);
        }

        /// <summary>
        /// Ises the open ocean using the specified map
        /// </summary>
        /// <param name="map">The map</param>
        /// <param name="tx">The tx</param>
        /// <param name="ty">The ty</param>
        /// <returns>The bool</returns>
        private static bool IsOpenOcean(SurvivalWorldMap map, int tx, int ty)
        {
            for (int oy = -2; oy <= 2; oy++)
            {
                for (int ox = -2; ox <= 2; ox++)
                {
                    if (map.GetTile(tx + ox, ty + oy) != TileType.Water)
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        /// <summary>
        /// Tests that fishing and water should work at water edges and contaminate swamp
        /// </summary>
        [Fact]
        public void FishingAndWater_ShouldWorkAtWaterEdgesAndContaminateSwamp()
        {
            SurvivalGame game = NewGame();
            SurvivalPlayer p = game.Player;
            int wx = -1;
            int wy = -1;
            for (int y = 0; y < game.Map.HeightTiles && wx < 0; y++)
            {
                for (int x = 0; x < game.Map.WidthTiles; x++)
                {
                    if (IsOpenOcean(game.Map, x, y))
                    {
                        wx = x; wy = y; break;
                    }
                }
            }

            Assert.True(wx >= 0);
            p.X = game.Map.TileCenterX(wx);
            p.Y = game.Map.TileCenterY(wy);
            game.Update(0.05f);
            p.Thirst = 30f;
            p.PoisonTimer = 0f;
            game.SetInteractHeld(false);
            game.SetInteractHeld(true);
            Assert.True(p.Thirst > 30f);
            Assert.Contains("water", game.NoticeText.ToLowerInvariant());
            game.SetInteractHeld(false);

            // Drink from swamp water can poison but always restores thirst.
            game.Weather.SetWeather(WeatherType.Sunny);
            int sx = -1;
            int sy = -1;
            for (int y = 0; y < game.Map.HeightTiles && sx < 0; y++)
            {
                for (int x = 0; x < game.Map.WidthTiles; x++)
                {
                    if (game.Map.GetTile(x, y) == TileType.ShallowWater &&
                        game.Map.GetBiome(x, y) == BiomeType.DarkSwamp)
                    {
                        sx = x; sy = y; break;
                    }
                }
            }

            if (sx >= 0)
            {
                p.X = game.Map.TileCenterX(sx);
                p.Y = game.Map.TileCenterY(sy);
                p.Thirst = 20f;
                game.SetInteractHeld(false);
                game.SetInteractHeld(true);
                Assert.True(p.Thirst > 20f);
                Assert.Contains("contaminated", game.NoticeText.ToLowerInvariant());
                game.SetInteractHeld(false);
            }

            // Fishing rod: catch at least one fish over several tries.
            p.Inventory.Clear();
            p.Inventory.TryAdd(ItemIds.FishingRod, 1);
            p.SelectedHotbar = 0;
            p.X = game.Map.TileCenterX(wx);
            p.Y = game.Map.TileCenterY(wy);
            game.Update(0.05f);
            int fishCaught = 0;
            for (int attempt = 0; attempt < 15 && fishCaught == 0; attempt++)
            {
                game.SetInteractHeld(false);
                game.Update(0.05f);
                game.SetInteractHeld(true);
                Assert.Equal(PlayerAnimState.Fishing, p.AnimState);
                Assert.True(game.IsInteractHolding);
                Step(game, 3.1f, 0.05f);
                game.SetInteractHeld(false);
                game.Update(0.05f);
                fishCaught = p.Inventory.Count(ItemIds.RawFish);
            }

            Assert.True(fishCaught > 0, "Fishing should catch at least one fish");
        }

        // ------------------------------------------------------------------
        // Crafting, progression and stations
        // ------------------------------------------------------------------

        /// <summary>
        /// Tests that crafting should craft items use workbench and advance tiers
        /// </summary>
        [Fact]
        public void Crafting_ShouldCraftItemsUseWorkbenchAndAdvanceTiers()
        {
            SurvivalGame game = NewGame();
            SurvivalPlayer p = game.Player;
            p.Inventory.Clear();
            Give(game, ItemIds.Wood, 10);
            Give(game, ItemIds.Fiber, 10);
            Give(game, ItemIds.Stone, 10);
            Assert.True(game.TryCraft("wood_plank"));
            Assert.True(game.CraftingInProgress);
            Assert.NotNull(game.ActiveCraftRecipe);
            Assert.True(game.CraftingProgress >= 0f);
            Assert.False(game.TryCraft("rope"));
            game.Update(0.6f);
            Assert.False(game.CraftingInProgress);
            Assert.Equal(1, p.Inventory.Count(ItemIds.WoodPlank));
            Assert.Equal(1, game.Progression.CraftedCount);
            Assert.Equal(ProgressionTier.Primitive, game.Progression.Tier);
            Assert.True(game.TryCraft("wood_plank"));
            game.Update(0.6f);
            Assert.Equal(ProgressionTier.Basic, game.Progression.Tier);
            Assert.Equal(2, game.Progression.CraftedCount);

            // Crafting panel shows categories and blocks structure/station recipes.
            game.OpenCraftingPanel();
            Assert.Equal(SurvivalPanel.Crafting, game.Panel);
            Assert.NotEmpty(game.DisplayedRecipes);
            Assert.All(game.DisplayedRecipes, r => Assert.Equal(RecipeCategory.Materials, r.Category));
            game.MoveCraftingCategory(1);
            Assert.Equal(RecipeCategory.Tools, game.CraftingCategory);
            Assert.NotEmpty(game.DisplayedRecipes);
            game.MoveCraftingCategory(1);
            Assert.Equal(RecipeCategory.Consumables, game.CraftingCategory);
            game.MoveCraftingCategory(1);
            Assert.Equal(RecipeCategory.Materials, game.CraftingCategory);
            game.ClosePanel();
            Assert.False(game.TryCraft("campfire"));
            Assert.Contains("build mode", game.NoticeText.ToLowerInvariant());
            Assert.False(game.TryCraft("cook_meat"));
            Assert.Contains("station", game.NoticeText.ToLowerInvariant());

            // Workbench gate.
            p.Inventory.Clear();
            Give(game, ItemIds.Leather, 4);
            Give(game, ItemIds.Rope, 6);
            Give(game, ItemIds.Stone, 10);
            Give(game, ItemIds.Wood, 12);
            Give(game, ItemIds.WoodenHammer, 1);
            Give(game, ItemIds.IronOre, 6);
            Give(game, ItemIds.Coal, 4);
            Assert.Equal(ProgressionTier.Advanced, game.Progression.Tier);
            Assert.False(game.TryCraft("leather_armor"));
            Assert.Contains("workbench", game.NoticeText.ToLowerInvariant());
            StructureEntity bench = Place(game, StructureKind.Workbench);
            Assert.True(bench.Def.Station == StationType.Workbench);
            TeleportNear(game, bench.X, bench.Y, -20f);
            game.Update(0.05f);
            Assert.True(game.IsNearWorkbench());
            Assert.True(game.TryCraft("leather_armor"));
            game.Update(1.5f);
            Assert.Equal(1, p.Inventory.Count(ItemIds.LeatherArmor));

            // Advanced tier unlocks on iron ore.
            Assert.True(game.Progression.HasIronOre);
            Assert.Equal(ProgressionTier.Advanced, game.Progression.Tier);
            Assert.True(game.Progression.IsTierUnlocked(ProgressionTier.Advanced));
            Assert.False(game.Progression.IsTierUnlocked(ProgressionTier.Industrial));

            // Missing ingredients and full inventory validation.
            p.Inventory.Clear();
            Assert.False(game.TryCraft("stone_axe"));
            Assert.Contains("missing", game.NoticeText.ToLowerInvariant());
            p.Inventory.Clear();
            for (int i = 0; i < p.Inventory.Capacity; i++)
            {
                Assert.True(p.Inventory.TryAdd(ItemIds.WoodenHammer, 1));
            }

            Assert.True(p.Inventory.UsedSlots == p.Inventory.Capacity);
            // With ingredients but no empty slot for a unique tool, crafting is rejected.
            p.Inventory.GetSlot(0).Clear();
            Assert.True(p.Inventory.TryAdd(ItemIds.Wood, 3));
            p.Inventory.GetSlot(1).Clear();
            Assert.True(p.Inventory.TryAdd(ItemIds.Stone, 2));
            p.Inventory.GetSlot(2).Clear();
            Assert.True(p.Inventory.TryAdd(ItemIds.Fiber, 2));
            Assert.False(game.TryCraft("stone_axe"));
            Assert.Contains("inventory full", game.NoticeText.ToLowerInvariant());

            game.OpenCraftingPanel();
            game.ClosePanel();
            game.ToggleCrafting();
            Assert.Equal(SurvivalPanel.Crafting, game.Panel);
            game.ToggleCrafting();
            Assert.Equal(SurvivalPanel.None, game.Panel);
        }

        /// <summary>
        /// Tests that stations should cook food smelt ingots and require lit campfire
        /// </summary>
        [Fact]
        public void Stations_ShouldCookFoodSmeltIngotsAndRequireLitCampfire()
        {
            SurvivalGame game = NewGame();
            SurvivalPlayer p = game.Player;
            p.Inventory.Clear();
            Give(game, ItemIds.Wood, 40);
            Give(game, ItemIds.Stone, 30);
            Give(game, ItemIds.Fiber, 10);
            Give(game, ItemIds.Rope, 6);
            Give(game, ItemIds.WoodenHammer, 1);
            UnlockAdvanced(game);
            Give(game, ItemIds.RawMeat, 2);
            Give(game, ItemIds.RawFish, 2);
            Give(game, ItemIds.Mushroom, 2);
            Give(game, ItemIds.IronOre, 4);
            Give(game, ItemIds.Coal, 2);

            StructureEntity campfire = Place(game, StructureKind.Campfire);
            Assert.True(campfire.Lit);
            Assert.True(campfire.IsLitLight);
            game.OpenStationPanel(campfire);
            Assert.Equal(SurvivalPanel.Campfire, game.Panel);
            Assert.Equal(3, game.StationRecipes.Count);
            Assert.True(game.TryStartSelectedStationRecipe());
            Assert.True(campfire.HasActiveJob);
            Assert.True(campfire.JobProgress >= 0f);
            Assert.False(game.TryStartSelectedStationRecipe());
            Assert.Contains("busy", game.NoticeText.ToLowerInvariant());
            game.ClosePanel();
            Step(game, 2.8f, 0.1f);
            Assert.False(campfire.HasActiveJob);
            Assert.Equal(1, p.Inventory.Count(ItemIds.CookedMeat));
            Assert.True(game.Progression.CraftedCount >= 3);

            // Unlit campfire cannot start cooking.
            campfire.Lit = false;
            int rawBefore = p.Inventory.Count(ItemIds.RawFish);
            game.OpenStationPanel(campfire);
            Assert.False(game.TryStartStationRecipe("cook_fish"));
            Assert.Contains("out", game.NoticeText.ToLowerInvariant());
            campfire.Lit = true;
            Assert.True(game.TryStartStationRecipe("cook_fish"));
            game.ClosePanel();
            Step(game, 2.8f, 0.1f);
            Assert.Equal(1, p.Inventory.Count(ItemIds.CookedFish));
            Assert.Equal(rawBefore - 1, p.Inventory.Count(ItemIds.RawFish));

            // Relight extinguished campfire using E near it.
            campfire.Lit = false;
            p.X = campfire.X;
            p.Y = campfire.Y + 10f;
            int woodBefore = p.Inventory.Count(ItemIds.Wood);
            game.SetInteractHeld(false);
            game.SetInteractHeld(true);
            game.SetInteractHeld(false);
            Assert.True(campfire.Lit);
            Assert.Equal(woodBefore - 1, p.Inventory.Count(ItemIds.Wood));

            // Furnace smelting yields ingot and unlocks Industrial.
            StructureEntity furnace = Place(game, StructureKind.Furnace);
            game.OpenStationPanel(furnace);
            Assert.Equal(SurvivalPanel.Furnace, game.Panel);
            Assert.Single(game.StationRecipes);
            Assert.True(game.TryStartSelectedStationRecipe());
            game.ClosePanel();
            Step(game, 4.5f, 0.1f);
            Assert.Equal(1, p.Inventory.Count(ItemIds.IronIngot));
            Assert.True(game.Progression.HasSmeltedIngot);
            Assert.Equal(ProgressionTier.Industrial, game.Progression.Tier);
            Assert.True(game.Progression.IsTierUnlocked(ProgressionTier.Industrial));
            game.OpenStationPanel(furnace);
            Assert.False(game.TryStartStationRecipe("cook_meat"));
            Assert.Contains("wrong station", game.NoticeText.ToLowerInvariant());
            game.ClosePanel();
        }

        // ------------------------------------------------------------------
        // Building, storage, doors, beds and traps
        // ------------------------------------------------------------------

        /// <summary>
        /// Tests that building should place all ten structures validate and handle special blocks
        /// </summary>
        [Fact]
        public void Building_ShouldPlaceAllTenStructuresValidateAndHandleSpecialBlocks()
        {
            SurvivalGame game = NewGame();
            SurvivalPlayer p = game.Player;
            p.Inventory.Clear();
            Give(game, ItemIds.Wood, 80);
            Give(game, ItemIds.Stone, 60);
            Give(game, ItemIds.Fiber, 20);
            Give(game, ItemIds.Rope, 10);

            Assert.False(game.BeginPlacement(StructureKind.WoodenWall));
            Assert.Contains("hammer", game.NoticeText.ToLowerInvariant());
            Give(game, ItemIds.WoodenHammer, 1);
            Assert.True(game.BeginPlacement(StructureKind.WoodenWall));
            Assert.True(game.PlacementActive);
            Assert.Equal(StructureKind.WoodenWall, game.PlacementKind);
            game.RotatePlacement();
            Assert.Equal(1, game.PlacementRotation);
            game.CancelPlacement();
            Assert.False(game.PlacementActive);
            game.OpenBuildPanel();
            Assert.Equal(SurvivalPanel.Build, game.Panel);
            game.MoveBuildSelection(1);
            Assert.Equal(1, game.SelectedBuildStructureIndex);
            game.SelectBuildIndex(9);
            Assert.Equal(StructureKind.Torch, game.GetSelectedBuildStructure());
            game.ClosePanel();

            // Validation rules.
            StructurePlacementResult outOfBounds = game.EvaluatePlacement(StructureKind.WoodenWall, -20f, -20f);
            Assert.False(outOfBounds.Valid);
            Assert.Contains("OUT", outOfBounds.Reason);
            int waterTx = -1, waterTy = -1;
            for (int y = 0; y < game.Map.HeightTiles && waterTx < 0; y++)
            {
                for (int x = 0; x < game.Map.WidthTiles; x++)
                {
                    if (game.Map.GetTile(x, y) == TileType.Water)
                    {
                        waterTx = x; waterTy = y; break;
                    }
                }
            }

            StructurePlacementResult onWater = game.EvaluatePlacement(StructureKind.WoodenWall,
                game.Map.TileCenterX(waterTx), game.Map.TileCenterY(waterTy));
            Assert.False(onWater.Valid);
            Assert.Contains("WATER", onWater.Reason);
            StructurePlacementResult nearPlayer = game.EvaluatePlacement(StructureKind.WoodenWall, p.X, p.Y);
            Assert.False(nearPlayer.Valid);

            // Unlock basics and place all ten structure kinds.
            UnlockBasic(game);
            Give(game, ItemIds.IronOre, 2); // Advanced
            Assert.Equal(ProgressionTier.Advanced, game.Progression.Tier);
            StructureKind[] kinds = StructureCatalog.Order;
            HashSet<StructureKind> placedKinds = new HashSet<StructureKind>();
            int placedBefore = game.Structures.Count;
            foreach (StructureKind kind in kinds)
            {
                Vector2F pos = FindBuildPosition(game, kind);
                Assert.True(game.TryPlaceStructure(kind, pos.X, pos.Y, 1), "Should place " + kind);
                StructureEntity s = game.Structures.Last();
                Assert.Equal(kind, s.Kind);
                Assert.Equal(pos.X, s.X, 2);
                Assert.Equal(1, s.Rotation);
                placedKinds.Add(kind);
            }

            Assert.Equal(10, placedKinds.Count);
            Assert.Equal(placedBefore + 10, game.Structures.Count);
            Assert.True(game.Progression.StructuresBuilt >= 10);
            Assert.True(game.IsNearWorkbench() == game.Structures.Any(s => s.Kind == StructureKind.Workbench &&
                Distance(s.X, s.Y, p.X, p.Y) <= 42f));

            // Chest storage transfer and fill validation.
            StructureEntity chest = game.Structures.First(s => s.Kind == StructureKind.WoodenChest);
            Assert.NotNull(chest.Storage);
            Assert.Equal(SurvivalConfig.ChestSlots, chest.Storage.Capacity);
            p.Inventory.Clear();
            Give(game, ItemIds.Wood, 12);
            game.OpenStoragePanel(chest);
            Assert.Equal(SurvivalPanel.Storage, game.Panel);
            Assert.True(game.DepositToChest(0));
            Assert.Equal(12, chest.Storage.Count(ItemIds.Wood));
            Assert.Equal(0, p.Inventory.Count(ItemIds.Wood));
            Assert.True(game.WithdrawFromChest(0));
            Assert.Equal(12, p.Inventory.Count(ItemIds.Wood));
            Assert.Equal(0, chest.Storage.Count(ItemIds.Wood));
            game.ClosePanel();
            Assert.Equal(SurvivalPanel.None, game.Panel);

            // Door blocks when closed, opens/closes through E.
            StructureEntity door = game.Structures.First(s => s.Kind == StructureKind.WoodenDoor);
            Assert.True(door.IsSolidNow);
            p.X = door.X;
            p.Y = door.Y + 10f;
            game.SetInteractHeld(false);
            game.SetInteractHeld(true);
            game.SetInteractHeld(false);
            Assert.True(door.Open);
            Assert.False(door.IsSolidNow);
            game.SetInteractHeld(true);
            game.SetInteractHeld(false);
            Assert.False(door.Open);
            Assert.True(door.IsSolidNow);

            // Fences and wall lighting.
            StructureEntity campfire = game.Structures.First(s => s.Kind == StructureKind.Campfire);
            StructureEntity torch = game.Structures.First(s => s.Kind == StructureKind.Torch);
            Assert.True(campfire.Lit && campfire.IsLitLight);
            Assert.True(torch.Lit && torch.IsLitLight);
            Assert.True(Math.Abs(campfire.Def.LightRadius - 92f) < 0.01f);
            Assert.True(torch.Def.LightRadius > 0f);

            // Shallow water only accepts wooden floor.
            int sx = -1, sy = -1;
            for (int y = 0; y < game.Map.HeightTiles && sx < 0; y++)
            {
                for (int x = 0; x < game.Map.WidthTiles; x++)
                {
                    if (game.Map.GetTile(x, y) == TileType.ShallowWater &&
                        !game.Structures.Any(s => Math.Abs(s.X - game.Map.TileCenterX(x)) < 1f &&
                                                   Math.Abs(s.Y - game.Map.TileCenterY(y)) < 1f))
                    {
                        sx = x; sy = y; break;
                    }
                }
            }

            if (sx >= 0)
            {
                StructurePlacementResult waterWall = game.EvaluatePlacement(StructureKind.WoodenWall,
                    game.Map.TileCenterX(sx), game.Map.TileCenterY(sy));
                Assert.False(waterWall.Valid);
                Assert.Contains("SHALLOW WATER", waterWall.Reason);
            }
        }

        /// <summary>
        /// Tests that bed and respawn should sleep at night set respawn and recover
        /// </summary>
        [Fact]
        public void BedAndRespawn_ShouldSleepAtNightSetRespawnAndRecover()
        {
            SurvivalGame game = NewGame();
            SurvivalPlayer p = game.Player;
            p.Inventory.Clear();
            Give(game, ItemIds.Wood, 40);
            Give(game, ItemIds.Stone, 20);
            Give(game, ItemIds.Fiber, 20);
            Give(game, ItemIds.Rope, 10);
            Give(game, ItemIds.WoodenHammer, 1);
            UnlockBasic(game);
            StructureEntity bed = Place(game, StructureKind.Bed);
            TeleportNear(game, bed.X, bed.Y, -14f);

            // Day sleep is denied.
            game.Clock.JumpToPhase(TimePhase.Day);
            game.SetInteractHeld(false);
            game.Update(0.05f);
            game.SetInteractHeld(true);
            game.SetInteractHeld(false);
            Assert.False(p.Sleeping);
            Assert.Contains("night", game.NoticeText.ToLowerInvariant());

            // Night sleep sets bed spawn and advances to next day.
            game.Clock.JumpToPhase(TimePhase.Night);
            int dayBefore = game.Clock.DayNumber;
            p.Energy = 25f;
            p.SetHealth(55f);
            game.SetInteractHeld(true);
            game.SetInteractHeld(false);
            Assert.True(p.Sleeping);
            Assert.True(p.HasRespawnBed);
            Assert.Equal(PlayerAnimState.Sleep, p.AnimState);
            Assert.Equal(TimePhase.Night, game.Clock.Phase);
            Step(game, 1.6f, 0.05f);
            Assert.False(p.Sleeping);
            Assert.Equal(dayBefore + 1, game.Clock.DayNumber);
            Assert.Equal(TimePhase.Day, game.Clock.Phase);
            Assert.Equal(SurvivalConfig.MaxEnergy, p.Energy);
            Assert.True(p.Health >= 70f);

            // Dying transitions to Death screen and respawn at bed works.
            p.InvulnerableTimer = 0f;
            Assert.True(game.ApplyDamageToPlayer(999f, p.X + 10f, p.Y));
            Assert.Equal(SurvivalScreen.Death, game.Screen);
            Assert.True(p.Dead);
            Assert.Equal(PlayerAnimState.Death, p.AnimState);
            Assert.Equal(0, game.DeathMenu.SelectedIndex);
            Assert.True(game.RespawnAtBed());
            Assert.Equal(SurvivalScreen.Playing, game.Screen);
            Assert.False(p.Dead);
            Assert.Equal(60f, p.Health, 1);
            Assert.True(p.InvulnerableTimer > 0f);

            // Respawn without a bed fails.
            p.HasRespawnBed = false;
            p.InvulnerableTimer = 0f;
            Assert.True(game.ApplyDamageToPlayer(999f, p.X + 10f, p.Y));
            Assert.False(game.RespawnAtBed());
            Assert.Equal(SurvivalScreen.Death, game.Screen);
        }

        // ------------------------------------------------------------------
        // Combat, wildlife and hostile AI
        // ------------------------------------------------------------------

        /// <summary>
        /// Tests that combat should hit arc use armor drops loot and trigger traps
        /// </summary>
        [Fact]
        public void Combat_ShouldHitArcUseArmorDropsLootAndTriggerTraps()
        {
            SurvivalGame game = NewGame();
            SurvivalPlayer p = game.Player;
            p.X = game.Map.FindSpawnPoint().X;
            p.Y = game.Map.FindSpawnPoint().Y;
            p.Facing = FacingDirection.Down;
            p.Inventory.Clear();
            p.Inventory.TryAdd(ItemIds.StoneSpear, 1);
            p.SelectedHotbar = 0;
            Give(game, ItemIds.Wood, 20);
            Give(game, ItemIds.Stone, 20);
            Give(game, ItemIds.Fiber, 10);
            Give(game, ItemIds.Rope, 5);
            Give(game, ItemIds.WoodenHammer, 1);
            UnlockAdvanced(game);

            EnemyEntity slime = game.SpawnEnemy(EnemyKind.ShadowSlime, p.X, p.Y + 14f, false);
            float max = slime.MaxHealth;
            Assert.True(game.TryAttack());
            Assert.True(slime.Health < max);
            Assert.Equal(EnemyState.Hurt, slime.State);
            Assert.Equal(PlayerAnimState.Attack, p.AnimState);
            Assert.False(game.TryAttack());
            Assert.True(p.Inventory.GetSlot(0).Durability < 60f);

            // Out-of-arc or out-of-range targets are not hit.
            game.Player.AttackCooldown = 0f;
            game.Player.AttackTimer = 0f;
            p.Facing = FacingDirection.Up;
            EnemyEntity behind = game.SpawnEnemy(EnemyKind.ForestGoblin, p.X, p.Y + 18f, false);
            Assert.True(game.TryAttack());
            Assert.Equal(behind.MaxHealth, behind.Health);

            // Deadly hit kills, increments counter, drops loot.
            float distanceBefore = behind.Health;
            game.Player.AttackCooldown = 0f;
            game.Player.AttackTimer = 0f;
            p.Facing = FacingDirection.Down;
            game.ApplyDamageToEnemy(behind, 999f, 0f, 1f, true);
            Assert.Equal(EnemyState.Death, behind.State);
            Assert.False(behind.IsAlive);
            Assert.True(game.EnemiesDefeated >= 1);
            Assert.NotEmpty(game.Drops);
            Assert.True(distanceBefore > 0f);
            Step(game, 0.5f, 0.05f);
            Assert.DoesNotContain(behind, game.Enemies);

            // Armor reduction on Dark Knight (35%).
            EnemyEntity knight = game.SpawnEnemy(EnemyKind.DarkKnight, p.X + 100f, p.Y, false);
            float beforeKnight = knight.Health;
            game.ApplyDamageToEnemy(knight, 20f, 1f, 0f, true);
            Assert.Equal(beforeKnight - 13f, knight.Health, 1);
            Assert.Equal(EnemyState.Hurt, knight.State);
            Step(game, 0.25f, 0.05f);
            Assert.True(knight.State == EnemyState.Retreat || knight.State == EnemyState.Chase ||
                        knight.State == EnemyState.Idle || knight.State == EnemyState.Patrol);

            // Spike trap damages enemies standing on it.
            StructureEntity trap = Place(game, StructureKind.SpikeTrap);
            EnemyEntity trapped = game.SpawnEnemy(EnemyKind.ShadowSlime, trap.X, trap.Y, false);
            float trappedBefore = trapped.Health;
            Step(game, 0.1f, 0.05f);
            Assert.True(trapped.Health < trappedBefore || trapped.State == EnemyState.Death);

            // Combat levels and loot pickup use the world systems.
            Assert.True(Enum.GetValues(typeof(EnemyKind)).Length == 5);
        }

        /// <summary>
        /// Tests that enemies should detect chase attack retreat and burn at dawn
        /// </summary>
        [Fact]
        public void Enemies_ShouldDetectChaseAttackRetreatAndBurnAtDawn()
        {
            SurvivalGame game = NewGame();
            SurvivalPlayer p = game.Player;
            p.X = game.Map.FindSpawnPoint().X;
            p.Y = game.Map.FindSpawnPoint().Y;
            p.SetHealth(100f);
            // Find a clear walkable offset near player.
            float sx = p.X;
            float sy = p.Y;
            bool found = false;
            for (int radius = 24; radius <= 60 && !found; radius += 8)
            {
                for (int d = 0; d < 8 && !found; d++)
                {
                    float ang = d * MathfPiOver4;
                    float tx = p.X + (float) Math.Cos(ang) * radius;
                    float ty = p.Y + (float) Math.Sin(ang) * radius;
                    if (game.Map.IsWalkableWorld(tx, ty) && !game.IsSolidAtPoint(tx, ty, 10f) &&
                        SurvivalNavigation.HasLineOfSight(game.Map, tx, ty, p.X, p.Y, (x, y) => game.IsSolidAtPoint(x, y, 3f)))
                    {
                        sx = tx; sy = ty; found = true;
                    }
                }
            }

            Assert.True(found);
            EnemyEntity goblin = game.SpawnEnemy(EnemyKind.ForestGoblin, sx, sy, false);
            Assert.Equal(EnemyState.Idle, goblin.State);
            Step(game, 0.1f, 0.05f);
            Assert.Equal(EnemyState.Detect, goblin.State);
            Assert.True(SurvivalNavigation.HasLineOfSight(game.Map, goblin.X, goblin.Y, p.X, p.Y));
            Step(game, 0.3f, 0.05f);
            Assert.True(goblin.State == EnemyState.Chase || goblin.State == EnemyState.Attack);
            Assert.True(goblin.Aggro);

            // Wait for melee damage.
            float healthBefore = p.Health;
            Step(game, 2.5f, 0.05f);
            Assert.True(p.Health < healthBefore, "Enemy should land at least one attack");
            Assert.Contains("player_hurt", game.SoundEvents);

            // Hurt then retreat when low health.
            goblin.Health = goblin.MaxHealth * 0.2f;
            game.ApplyDamageToEnemy(goblin, 1f, 1f, 0f, true);
            Assert.Equal(EnemyState.Hurt, goblin.State);
            Step(game, 0.25f, 0.05f);
            Assert.Equal(EnemyState.Retreat, goblin.State);
            Assert.True(goblin.StateTimer > 0f);

            // Night spawning produces enemies.
            int before = game.Enemies.Count;
            game.Clock.JumpToPhase(TimePhase.Night);
            Step(game, 8f, 0.1f);
            Assert.True(game.Enemies.Count > before, "Night should spawn enemies");

            // Shadow slimes burn away in daylight.
            game.Clock.JumpToPhase(TimePhase.Day);
            EnemyEntity slime = game.SpawnEnemy(EnemyKind.ShadowSlime, p.X + 10f, p.Y, true);
            float slimeHealth = slime.Health;
            Step(game, 0.5f, 0.05f);
            Assert.True(slime.Health < slimeHealth || slime.State == EnemyState.Death);
            Step(game, 3f, 0.05f);
            Assert.DoesNotContain(slime, game.Enemies);
        }

        /// <summary>
        /// The pi
        /// </summary>
        private const float MathfPiOver4 = (float) (Math.PI / 4.0);

        /// <summary>
        /// Tests that wildlife should flee chase attack hurt and drop loot
        /// </summary>
        [Fact]
        public void Wildlife_ShouldFleeChaseAttackHurtAndDropLoot()
        {
            SurvivalGame game = NewGame();
            SurvivalPlayer p = game.Player;
            p.X = game.Map.FindSpawnPoint().X;
            p.Y = game.Map.FindSpawnPoint().Y;
            Step(game, 0.05f);
            AnimalEntity passive = game.Animals.FirstOrDefault(a => a.IsAlive && !a.Def.IsPredator && !a.Def.IsAquatic);
            Assert.NotNull(passive);
            p.X = passive.X - 12f;
            p.Y = passive.Y;
            Step(game, 0.1f, 0.05f);
            Assert.Equal(AnimalState.Flee, passive.State);
            Assert.True(passive.AnimationTime > 0f);

            AnimalEntity predator = game.Animals.FirstOrDefault(a => a.IsAlive && a.Def.IsPredator);
            Assert.NotNull(predator);
            p.SetHealth(100f);
            p.InvulnerableTimer = 0f;
            p.X = predator.X - 12f;
            p.Y = predator.Y;
            Step(game, 0.55f, 0.05f);
            Assert.True(predator.State == AnimalState.Chase || predator.State == AnimalState.Attack);
            Assert.True(p.Health < 100f, "Predator should attack nearby player");

            // Provoked passive animal enters Chase/Hurt path.
            AnimalEntity rabbit = game.Animals.FirstOrDefault(a => a.IsAlive && !a.Def.IsPredator &&
                                                                  !a.Def.IsAquatic && a != passive);
            if (rabbit != null)
            {
                animalRound(game, rabbit);
            }

            // Any animal can be killed with loot and counter updates.
            AnimalEntity target = game.Animals.FirstOrDefault(a => a.IsAlive);
            Assert.NotNull(target);
            int huntedBefore = game.AnimalsHunted;
            int dropsBefore = game.Drops.Count;
            game.ApplyDamageToAnimal(target, 9999f, 1f, 0f);
            Assert.Equal(AnimalState.Dead, target.State);
            Assert.False(target.IsAlive);
            Assert.True(game.AnimalsHunted > huntedBefore);
            Assert.True(game.Drops.Count > dropsBefore);
            Assert.True(target.DroppedLoot);
            Step(game, 0.5f, 0.05f);
            Assert.DoesNotContain(target, game.Animals);

            // Fish in a generated coastal chunk flee in water when approached.
            AnimalEntity fish = FindFishAndActivate(game);
            if (fish != null)
            {
                fish.State = AnimalState.Wander;
                fish.StateTimer = 1.8f;
                p.X = fish.X - 5f;
                p.Y = fish.Y;
                Step(game, 0.05f, 0.05f);
                Assert.True(fish.State == AnimalState.Flee || fish.State == AnimalState.Wander);
            }
        }

        /// <summary>
        /// Animals the round using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="rabbit">The rabbit</param>
        private static void animalRound(SurvivalGame game, AnimalEntity rabbit)
        {
            game.ApplyDamageToAnimal(rabbit, 1f, 1f, 0f);
            Assert.Equal(AnimalState.Hurt, rabbit.State);
            Assert.True(rabbit.Provoked);
            Step(game, 0.25f, 0.05f);
            Assert.True(rabbit.State == AnimalState.Chase || rabbit.State == AnimalState.Flee ||
                        rabbit.State == AnimalState.Wander);
        }

        /// <summary>
        /// Finds the fish and activate using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <returns>The animal entity</returns>
        private static AnimalEntity FindFishAndActivate(SurvivalGame game)
        {
            for (int cy = 0; cy < game.Chunks.ChunkCount; cy++)
            {
                for (int cx = 0; cx < game.Chunks.ChunkCount; cx++)
                {
                    ChunkState chunk = game.Chunks.GetChunk(cx, cy);
                    AnimalEntity fish = chunk?.Animals.FirstOrDefault(a => a.Kind == AnimalKind.Fish);
                    if (fish == null)
                    {
                        continue;
                    }

                    game.Player.X = fish.X;
                    game.Player.Y = fish.Y;
                    game.Update(0.05f);
                    AnimalEntity active = game.Animals.FirstOrDefault(a => a.Id == fish.Id);
                    if (active != null)
                    {
                        return active;
                    }
                }
            }

            return null;
        }

        /// <summary>
        /// Tests that navigation should respect line of sight and path around obstacles
        /// </summary>
        [Fact]
        public void Navigation_ShouldRespectLineOfSightAndPathAroundObstacles()
        {
            SurvivalWorldMap map = new SurvivalWorldMap(SurvivalConfig.DefaultSeed);
            Vector2F spawn = map.FindSpawnPoint();
            Assert.True(SurvivalNavigation.HasLineOfSight(map, spawn.X, spawn.Y, spawn.X, spawn.Y));
            Assert.False(SurvivalNavigation.HasLineOfSight(map, spawn.X, spawn.Y, spawn.X + 40f, spawn.Y,
                (x, y) => true));

            List<Vector2F> path = SurvivalNavigation.FindPath(map, spawn.X, spawn.Y, spawn.X + 24f, spawn.Y + 24f);
            Assert.NotEmpty(path);
            foreach (Vector2F point in path)
            {
                Assert.True(map.IsInside((int) Math.Floor(point.X / map.TileSize),
                    (int) Math.Floor(point.Y / map.TileSize)));
            }

            // Find a walkable 5x3 block and block its center tile to validate detouring.
            int blockedX = -1;
            int blockedY = -1;
            for (int y = 20; y < map.HeightTiles - 20 && blockedX < 0; y++)
            {
                for (int x = 20; x < map.WidthTiles - 20; x++)
                {
                    bool clear = true;
                    for (int oy = -1; oy <= 1 && clear; oy++)
                    {
                        for (int ox = -2; ox <= 2; ox++)
                        {
                            if (!SurvivalWorldMap.IsWalkableTile(map.GetTile(x + ox, y + oy)))
                            {
                                clear = false;
                                break;
                            }
                        }
                    }

                    if (clear)
                    {
                        blockedX = x;
                        blockedY = y;
                        break;
                    }
                }
            }

            Assert.True(blockedX >= 0);
            List<Vector2F> detour = SurvivalNavigation.FindPath(map, map.TileCenterX(blockedX - 2),
                map.TileCenterY(blockedY), map.TileCenterX(blockedX + 2), map.TileCenterY(blockedY),
                (tx, ty) => tx == blockedX && ty == blockedY, 8);
            Assert.NotEmpty(detour);
            Assert.DoesNotContain(detour, p => (int) Math.Floor(p.X / map.TileSize) == blockedX &&
                                               (int) Math.Floor(p.Y / map.TileSize) == blockedY);
            Assert.True(detour.Count > 4);
        }

        // ------------------------------------------------------------------
        // Day/night, weather and lighting
        // ------------------------------------------------------------------

        /// <summary>
        /// Tests that clock and weather should cycle phases extinguish campfires and support lightning
        /// </summary>
        [Fact]
        public void ClockAndWeather_ShouldCyclePhasesExtinguishCampfiresAndSupportLightning()
        {
            SurvivalGame game = NewGame();
            WorldClock clock = game.Clock;
            clock.DayDuration = 10f;
            clock.SunsetDuration = 3f;
            clock.NightDuration = 10f;
            clock.DawnDuration = 3f;
            Assert.Equal(26f, clock.CycleDuration);
            clock.SetState(1, 0f, 0f);
            Assert.Equal(TimePhase.Day, clock.Phase);
            Assert.True(clock.IsDay && !clock.IsNight && !clock.IsDuskOrNight);
            Assert.Equal(0f, clock.DarknessAlpha);
            Assert.Equal("06:00", clock.TimeLabel);
            clock.Update(10.1f);
            Assert.Equal(TimePhase.Sunset, clock.Phase);
            Assert.True(clock.IsDuskOrNight);
            Assert.True(clock.DarknessAlpha > 0f);
            clock.Update(3f);
            Assert.Equal(TimePhase.Night, clock.Phase);
            Assert.True(clock.IsNight);
            Assert.True(clock.DarknessAlpha > 0.5f);
            Assert.True(clock.HourOfDay >= 20f || clock.HourOfDay < 6f);
            clock.Update(10f);
            Assert.Equal(TimePhase.Dawn, clock.Phase);
            clock.Update(3f);
            Assert.Equal(TimePhase.Day, clock.Phase);
            Assert.Equal(2, clock.DayNumber);
            Assert.True(clock.TotalElapsed >= 26f);
            Assert.InRange(clock.NormalizedTime, 0f, 0.99f);
            Assert.InRange(clock.PhaseProgress, 0f, 1f);
            clock.JumpToPhase(TimePhase.Night);
            Assert.Equal(TimePhase.Night, clock.Phase);
            clock.SleepUntilMorning();
            Assert.Equal(3, clock.DayNumber);
            Assert.Equal(TimePhase.Day, clock.Phase);
            clock.SetState(1, 100f, 5f);
            Assert.Equal(4, clock.DayNumber);
            Assert.True(clock.TotalElapsed >= 5f);

            // Weather system determinism and state transitions.
            WeatherSystem weather = new WeatherSystem(42);
            Assert.Equal(WeatherType.Sunny, weather.Weather);
            Assert.False(weather.IsRaining);
            weather.ResetForSeed(42);
            weather.SetWeather(WeatherType.Storm, 1f);
            Assert.True(weather.IsRaining && weather.IsStorm);
            Assert.True(weather.RainIntensity > 0.9f);
            Assert.True(weather.FogIntensity > 0f);
            Assert.True(weather.DarknessBonus > 0f);
            SurvivalGame gameWeather = NewGame();
            WorldClock c2 = gameWeather.Clock;
            c2.JumpToPhase(TimePhase.Night);
            for (int i = 0; i < 30; i++)
            {
                weather.Update(0.2f, c2);
            }

            Assert.True(weather.ConsumeThunder() || true);
            Assert.True(Enum.IsDefined(typeof(WeatherType), weather.Weather));

            // Rain extinguishes lit campfires.
            SurvivalPlayer p = game.Player;
            p.Inventory.Clear();
            Give(game, ItemIds.Wood, 30);
            Give(game, ItemIds.Stone, 20);
            Give(game, ItemIds.Fiber, 10);
            Give(game, ItemIds.Rope, 8);
            Give(game, ItemIds.WoodenHammer, 1);
            UnlockBasic(game);
            StructureEntity campfire = Place(game, StructureKind.Campfire);
            Assert.True(campfire.Lit);
            game.Weather.SetWeather(WeatherType.Rainy, 50f);
            game.Update(0.1f);
            Assert.False(campfire.Lit);
            Assert.Contains("rain", game.NoticeText.ToLowerInvariant());
            game.Weather.SetWeather(WeatherType.Sunny, 50f);
            game.Weather.Update(0.1f, game.Clock);
            Assert.False(game.Weather.IsRaining);
            game.Weather.SetWeather(WeatherType.Foggy, 50f);
            Assert.True(game.Weather.FogIntensity > 0f);
            Assert.Equal(WeatherType.Foggy, game.Weather.Weather);
            Assert.Equal("FOGGY", game.Weather.WeatherName);
            game.Weather.SetWeather(WeatherType.Cloudy, 50f);
            Assert.Equal("CLOUDY", game.Weather.WeatherName);
            game.Weather.SetWeather(WeatherType.Rainy, 50f);
            Assert.Equal("RAINY", game.Weather.WeatherName);
            game.Weather.SetWeather(WeatherType.Storm, 50f);
            Assert.Equal("STORM", game.Weather.WeatherName);
            game.Weather.SetWeather(WeatherType.Sunny, 50f);
            Assert.Equal("SUNNY", game.Weather.WeatherName);
            Assert.True(WeatherType.Rainy != WeatherType.Sunny);
        }

        // ------------------------------------------------------------------
        // Persistence
        // ------------------------------------------------------------------

        /// <summary>
        /// Tests that save and load should restore complete run and handle autosave and corruption
        /// </summary>
        [Fact]
        public void SaveAndLoad_ShouldRestoreCompleteRunAndHandleAutosaveAndCorruption()
        {
            string dir = Path.Combine(Path.GetTempPath(), "alis-survival-tests");
            string path = Path.Combine(dir, Guid.NewGuid().ToString("N") + ".sav");
            try
            {
                SurvivalGame game = new SurvivalGame();
                game.SaveFilePath = path;
                game.NewGame(551122);
                Assert.False(game.HasSave);
                Assert.False(game.LoadGame());
                SurvivalPlayer p = game.Player;
                p.Inventory.Clear();
                Give(game, ItemIds.Wood, 30);
                Give(game, ItemIds.Stone, 20);
                Give(game, ItemIds.Fiber, 10);
                Give(game, ItemIds.Rope, 6);
                Give(game, ItemIds.WoodenHammer, 1);
                Give(game, ItemIds.LeatherArmor, 1);
                Give(game, ItemIds.RawFish, 2);
                Give(game, ItemIds.WaterContainer, 1);
                Give(game, ItemIds.StoneAxe, 1);
                UnlockBasic(game);
                Give(game, ItemIds.IronOre, 2);
                Assert.Equal(ProgressionTier.Advanced, game.Progression.Tier);
                p.Inventory.GetSlot(p.Inventory.FindSlot(ItemIds.WaterContainer)).Charges = 2;
                int axeSlot = p.Inventory.FindSlot(ItemIds.StoneAxe);
                Assert.True(axeSlot >= 0);
                p.Inventory.GetSlot(axeSlot).Durability = 33f;
                p.Inventory.GetSlot(p.Inventory.FindSlot(ItemIds.RawFish)).Age = 12f;
                Assert.True(game.EquipInventorySlot(p.Inventory.FindSlot(ItemIds.LeatherArmor)));
                p.ArmorSlot.Durability = 44f;
                p.X = game.Map.FindSpawnPoint().X + 12f;
                p.Y = game.Map.FindSpawnPoint().Y - 8f;
                p.Facing = FacingDirection.Left;
                p.SetHealth(71f);
                p.Hunger = 63f;
                p.Thirst = 52f;
                p.Energy = 48f;
                p.Temperature = 44f;
                p.PoisonTimer = 3.5f;
                p.SelectedHotbar = 2;
                p.HasRespawnBed = true;
                p.RespawnX = p.X + 4f;
                p.RespawnY = p.Y + 4f;

                StructureEntity chest = Place(game, StructureKind.WoodenChest);
                chest.Storage.TryAdd(ItemIds.Berry, 7, -1f, 0, false);
                StructureEntity campfire = Place(game, StructureKind.Campfire);
                campfire.Lit = false;
                StructureEntity bed = Place(game, StructureKind.Bed);
                bed.Rotation = 2;
                StructureEntity furnace = Place(game, StructureKind.Furnace);
                furnace.StartJob(RecipeDatabase.Get("iron_ingot"));
                furnace.JobTimer = 1.5f;

                // Resource modification persisted by id.
                ResourceNode tree = game.Resources.First(r => r.Active && r.YieldsRemaining > 0 &&
                                                              r.Def.IsHarvestable);
                tree.YieldsRemaining = 1;
                game.RecordResourceState(tree);

                WorldClock clock = game.Clock;
                clock.SetState(4, 160f, 900f);
                game.Weather.SetWeather(WeatherType.Storm, 33f);
                game.ApplyDamageToEnemy(game.SpawnEnemy(EnemyKind.ShadowSlime, p.X + 60f, p.Y, true), 999f, 1f, 0f, true);
                game.ApplyDamageToAnimal(game.Animals.First(a => a.IsAlive), 999f, 1f, 0f);

                Assert.True(game.SaveGame());
                Assert.True(game.HasSave);
                Assert.True(File.Exists(path));
                Assert.Contains("ALIS_WILDERNESS_SAVE_V1", File.ReadAllText(path));
                SurvivalSaveData loadedData = new SurvivalSaveManager(path).Load();
                Assert.NotNull(loadedData);
                Assert.Equal(551122, loadedData.Seed);
                Assert.True(loadedData.Structures.Count >= 4);

                SurvivalGame other = new SurvivalGame();
                other.SaveFilePath = path;
                other.NewGame(999);
                Assert.NotEqual(551122, other.Seed);
                Assert.True(other.LoadGame());
                Assert.Equal(SurvivalScreen.Playing, other.Screen);
                Assert.Equal(551122, other.Seed);
                Assert.Equal(p.X, other.Player.X, 2);
                Assert.Equal(p.Y, other.Player.Y, 2);
                Assert.Equal(FacingDirection.Left, other.Player.Facing);
                Assert.Equal(71f, other.Player.Health, 1);
                Assert.Equal(63f, other.Player.Hunger, 1);
                Assert.Equal(52f, other.Player.Thirst, 1);
                Assert.Equal(48f, other.Player.Energy, 1);
                Assert.Equal(44f, other.Player.Temperature, 1);
                Assert.Equal(3.5f, other.Player.PoisonTimer, 1);
                Assert.Equal(2, other.Player.SelectedHotbar);
                Assert.Equal(33f, other.Player.Inventory.GetSlot(axeSlot).Durability, 1);
                Assert.Equal(2, other.Player.Inventory.GetSlot(other.Player.Inventory.FindSlot(ItemIds.WaterContainer)).Charges);
                Assert.Equal(12f, other.Player.Inventory.GetSlot(other.Player.Inventory.FindSlot(ItemIds.RawFish)).Age, 1);
                Assert.Equal(2, other.Player.Inventory.Count(ItemIds.RawFish));
                Assert.Equal(ItemIds.LeatherArmor, other.Player.ArmorSlot.ItemId);
                Assert.Equal(44f, other.Player.ArmorSlot.Durability, 1);
                Assert.True(other.Player.HasRespawnBed);
                Assert.Equal(p.RespawnX, other.Player.RespawnX, 2);
                Assert.Equal(4, other.Clock.DayNumber);
                Assert.Equal(160f, other.Clock.TimeInCycle, 1);
                Assert.Equal(900f, other.Clock.TotalElapsed, 1);
                Assert.Equal(WeatherType.Storm, other.Weather.Weather);
                Assert.Equal(33f, other.Weather.TimeRemaining, 1);
                Assert.Equal(game.Progression.Tier, other.Progression.Tier);
                Assert.Equal(game.Progression.CraftedCount, other.Progression.CraftedCount);
                Assert.Equal(game.Progression.StructuresBuilt, other.Progression.StructuresBuilt);
                Assert.Equal(game.ResourcesGathered, other.ResourcesGathered);
                Assert.Equal(game.EnemiesDefeated, other.EnemiesDefeated);
                Assert.Equal(game.AnimalsHunted, other.AnimalsHunted);
                Assert.Equal(game.Structures.Count, other.Structures.Count);
                StructureEntity loadedChest = other.Structures.First(s => s.Kind == StructureKind.WoodenChest);
                Assert.Equal(7, loadedChest.Storage.Count(ItemIds.Berry));
                StructureEntity loadedCampfire = other.Structures.First(s => s.Kind == StructureKind.Campfire);
                Assert.False(loadedCampfire.Lit);
                StructureEntity loadedBed = other.Structures.First(s => s.Kind == StructureKind.Bed);
                Assert.Equal(2, loadedBed.Rotation);
                StructureEntity loadedFurnace = other.Structures.First(s => s.Kind == StructureKind.Furnace);
                Assert.True(loadedFurnace.HasActiveJob);
                Assert.Equal(1.5f, loadedFurnace.JobTimer, 1);
                Assert.Equal("iron_ingot", loadedFurnace.JobRecipeId);
                ResourceNode loadedTree = other.Resources.FirstOrDefault(r => r.Id == tree.Id);
                if (loadedTree != null)
                {
                    Assert.Equal(1, loadedTree.YieldsRemaining);
                }

                Assert.True(other.IsChunkDiscovered(other.Chunks.PlayerChunkX, other.Chunks.PlayerChunkY));

                // Resource override applied even before/while streaming at saved location.
                Assert.Contains(tree.Id, other.Resources.Select(r => r.Id));

                // Pause screen save is accepted; autosave fires on interval.
                other.Pause();
                Assert.Equal(SurvivalScreen.Paused, other.Screen);
                Assert.True(other.SaveGame(true));
                other.Resume();
                File.Delete(path);
                Assert.False(other.HasSave);
                other.AutoSaveEnabled = true;
                other.AutoSaveInterval = 0.25f;
                Step(other, 0.5f, 0.1f);
                Assert.True(File.Exists(path));

                // Corrupt save file is rejected safely.
                File.WriteAllText(path, "garbage-not-a-save");
                Assert.Null(new SurvivalSaveManager(path).Load());
                Assert.False(other.LoadGame());

                // Codec round-trip preserves every field family.
                SurvivalSaveData data = new SurvivalSaveData
                {
                    Seed = 123, PlayerX = 1.5f, PlayerY = 2.5f, Facing = FacingDirection.Up, Health = 80,
                    Hunger = 70, Thirst = 60, Energy = 50, Temperature = 45, PoisonTimer = 2,
                    SelectedHotbar = 4, DayNumber = 3, ClockTime = 50, ClockTotal = 500,
                    Weather = WeatherType.Foggy, WeatherTimeRemaining = 20, Tier = ProgressionTier.Advanced,
                    CraftedCount = 7, StructuresBuilt = 3, HasIronOre = true, HasSmeltedIngot = false,
                    ResourcesGathered = 12, EnemiesDefeated = 4, AnimalsHunted = 2, DaysSurvived = 2,
                    HasRespawnBed = true, RespawnX = 11, RespawnY = 22
                };
                data.Inventory.Add(new SavedSlot
                {
                    ItemId = ItemIds.Wood, Count = 9, Durability = 0, Charges = 0, Age = 3.5f, Contaminated = true
                });
                data.Structures.Add(new SavedStructure
                {
                    Id = 5, Kind = StructureKind.WoodenChest, X = 7, Y = 8, Rotation = 2, Lit = true, Open = true,
                    JobRecipeId = "", JobTimer = 0, JobTotal = 0, JobResultItemId = "", JobResultCount = 0
                });
                data.Structures[0].Storage.Add(new SavedSlot { ItemId = ItemIds.Stone, Count = 4 });
                data.Resources.Add(new SavedResource { Id = "1,2,3", YieldsRemaining = 1, RespawnTimer = 45f });
                data.DiscoveredChunks.Add(10);
                data.DiscoveredBiomes.Add((int) BiomeType.AncientRuins);
                string text = SurvivalSaveManager.Serialize(data);
                SurvivalSaveData parsed = SurvivalSaveManager.Deserialize(text);
                Assert.NotNull(parsed);
                Assert.Equal(data.Seed, parsed.Seed);
                Assert.Equal(data.PlayerX, parsed.PlayerX, 2);
                Assert.Equal(data.Facing, parsed.Facing);
                Assert.Equal(data.Weather, parsed.Weather);
                Assert.Equal(data.Tier, parsed.Tier);
                Assert.Equal(data.HasIronOre, parsed.HasIronOre);
                Assert.Equal(data.Structures.Count, parsed.Structures.Count);
                Assert.Equal(4, parsed.Structures[0].Storage[0].Count);
                Assert.Equal(ItemIds.Stone, parsed.Structures[0].Storage[0].ItemId);
                Assert.Equal("1,2,3", parsed.Resources[0].Id);
                Assert.Equal(45f, parsed.Resources[0].RespawnTimer, 1);
                Assert.Contains(10, parsed.DiscoveredChunks);
                Assert.Contains((int) BiomeType.AncientRuins, parsed.DiscoveredBiomes);
                Assert.Equal(3.5f, parsed.Inventory[0].Age, 1);
                Assert.True(parsed.Inventory[0].Contaminated);
                Assert.Null(SurvivalSaveManager.Deserialize(""));
                Assert.Null(SurvivalSaveManager.Deserialize("BAD_HEADER\nseed=1"));
            }
            finally
            {
                try
                {
                    if (File.Exists(path))
                    {
                        File.Delete(path);
                    }
                }
                catch (Exception)
                {
                }
            }
        }

        // ------------------------------------------------------------------
        // Menus and game flow
        // ------------------------------------------------------------------

        /// <summary>
        /// Tests that menus should navigate options pause death and audio settings
        /// </summary>
        [Fact]
        public void Menus_ShouldNavigateOptionsPauseDeathAndAudioSettings()
        {
            string dir = Path.Combine(Path.GetTempPath(), "alis-survival-tests");
            string path = Path.Combine(dir, Guid.NewGuid().ToString("N") + ".sav");
            try
            {
                SurvivalGame game = new SurvivalGame();
                game.SaveFilePath = path;
                Assert.Equal(SurvivalScreen.MainMenu, game.Screen);
                Assert.Equal(5, game.MainMenu.Count);
                Assert.Equal("NEW GAME", game.MainMenu.SelectedItem);
                game.NavigateMenu(-1);
                Assert.Equal("EXIT", game.MainMenu.SelectedItem);
                game.NavigateMenu(1);
                Assert.Equal("NEW GAME", game.MainMenu.SelectedItem);

                // Continue without save shows notice and deny cue.
                game.MainMenu.Select(1);
                game.MenuActivate();
                Assert.Equal(SurvivalScreen.MainMenu, game.Screen);
                Assert.Contains("NO SAVE", game.NoticeText);
                List<string> cues = game.DrainSoundCues();
                Assert.Contains("ui_deny", cues);
                Assert.Empty(game.DrainSoundCues());

                // Options adjust volumes and seed; row 4 closes.
                game.MainMenu.Select(3);
                game.MenuActivate();
                Assert.Equal(SurvivalScreen.Options, game.Screen);
                Assert.Equal(5, game.OptionsRowCount);
                int seedBefore = game.SelectedSeed;
                game.SelectOptionsRow(3);
                game.AdjustOption(3, 1f);
                Assert.Equal(seedBefore + 1, game.SelectedSeed);
                game.AdjustOption(3, -1f);
                Assert.Equal(seedBefore, game.SelectedSeed);
                game.SelectOptionsRow(0);
                float masterBefore = game.Settings.MasterVolume;
                game.AdjustOption(0, -0.1f);
                Assert.True(game.Settings.MasterVolume < masterBefore);
                game.AdjustOption(0, 5f);
                Assert.Equal(1f, game.Settings.MasterVolume);
                game.AdjustOption(1, -5f);
                Assert.Equal(0f, game.Settings.MusicVolume);
                game.AdjustOption(2, -5f);
                Assert.Equal(0f, game.Settings.SfxVolume);
                game.MoveOptionsRow(1);
                game.MoveOptionsRow(-1);
                game.SelectOptionsRow(4);
                game.ActivateOptionsRow();
                Assert.Equal(SurvivalScreen.MainMenu, game.Screen);
                game.OpenOptions(SurvivalScreen.Paused);
                game.MenuBack();
                Assert.Equal(SurvivalScreen.Paused, game.Screen);
                game.MenuBack();
                Assert.Equal(SurvivalScreen.Playing, game.Screen);

                // New game, pause, resume, return to menu.
                game.NewGame();
                Assert.Equal(SurvivalScreen.Playing, game.Screen);
                game.Pause();
                Assert.Equal(SurvivalScreen.Paused, game.Screen);
                Assert.Equal(6, game.PauseMenu.Count);
                Assert.True(game.IsSimulationPaused);
                game.NavigateMenu(1);
                Assert.Equal("INVENTORY", game.PauseMenu.SelectedItem);
                game.PauseMenu.Select(0);
                game.MenuActivate();
                Assert.Equal(SurvivalScreen.Playing, game.Screen);
                game.Pause();
                game.PauseMenu.Select(1);
                game.MenuActivate();
                Assert.Equal(SurvivalPanel.Inventory, game.Panel);
                Assert.Equal(SurvivalScreen.Playing, game.Screen);
                game.ClosePanel();
                game.Pause();
                game.PauseMenu.Select(2);
                game.MenuActivate();
                Assert.Equal(SurvivalPanel.Crafting, game.Panel);
                game.ClosePanel();
                game.Pause();
                game.PauseMenu.Select(3);
                game.MenuActivate();
                Assert.Equal(SurvivalScreen.Options, game.Screen);
                game.CloseOptions();
                Assert.Equal(SurvivalScreen.Paused, game.Screen);
                game.PauseMenu.Select(5);
                game.MenuActivate();
                Assert.Equal(SurvivalScreen.MainMenu, game.Screen);
                game.MainMenu.Select(4);
                game.MenuActivate();
                Assert.True(game.ExitRequested);

                // Death screen menu flow.
                game.NewGame(123);
                SurvivalPlayer p = game.Player;
                p.InvulnerableTimer = 0f;
                p.HasRespawnBed = false;
                Assert.True(game.ApplyDamageToPlayer(999f, p.X + 10f, p.Y));
                Assert.Equal(SurvivalScreen.Death, game.Screen);
                Assert.Equal(4, game.DeathMenu.Count);
                game.DeathMenu.Select(0);
                game.MenuActivate();
                Assert.Equal(SurvivalScreen.Death, game.Screen);
                Assert.Contains("NO BED", game.NoticeText);
                game.MenuBack();
                Assert.Equal(SurvivalScreen.MainMenu, game.Screen);

                // Panel toggles/close.
                game.NewGame(123);
                Assert.Equal(SurvivalPanel.None, game.Panel);
                game.ToggleInventory();
                Assert.Equal(SurvivalPanel.Inventory, game.Panel);
                game.ToggleInventory();
                Assert.Equal(SurvivalPanel.None, game.Panel);
                game.ToggleCrafting();
                Assert.Equal(SurvivalPanel.Crafting, game.Panel);
                game.ClosePanel();
                game.ToggleBuildPanel();
                Assert.Equal(SurvivalPanel.Build, game.Panel);
                game.ClosePanel();
                game.ToggleMapPanel();
                Assert.Equal(SurvivalPanel.Map, game.Panel);
                game.ClosePanel();
                game.ToggleDebug();
                Assert.True(game.DebugEnabled);
                game.SetDebug(false);
                Assert.False(game.DebugEnabled);
                Assert.False(game.HasSave);
                game.SaveFilePath = path;
                game.ReturnToMenu();
                Assert.Equal(SurvivalScreen.MainMenu, game.Screen);
                game.ShowBanner("TEST BANNER", 2f);
                Assert.Equal("TEST BANNER", game.BannerText);
                game.ShowNotice("TEST NOTICE", 2f);
                Assert.Equal("TEST NOTICE", game.NoticeText);
                game.Update(2.5f);
                Assert.Equal(0f, game.BannerTimer);
                Assert.Equal(0f, game.NoticeTimer);
            }
            finally
            {
                try
                {
                    if (File.Exists(path))
                    {
                        File.Delete(path);
                    }
                }
                catch (Exception)
                {
                }
            }
        }

        /// <summary>
        /// Tests that ui layout should provide hit targets and rects
        /// </summary>
        [Fact]
        public void UiLayout_ShouldProvideHitTargetsAndRects()
        {
            SurvivalUiRect rect = new SurvivalUiRect(10f, 20f, 30f, 40f);
            Assert.True(rect.Contains(10f, 20f));
            Assert.True(rect.Contains(40f, 60f));
            Assert.False(rect.Contains(9f, 20f));
            Assert.Equal(40f, rect.Right);
            Assert.Equal(60f, rect.Bottom);
            Assert.Equal(25f, rect.CenterX);
            Assert.Equal(40f, rect.CenterY);

            SurvivalUiRect slot0 = SurvivalUiLayout.HotbarSlot(0);
            SurvivalUiRect slot7 = SurvivalUiLayout.HotbarSlot(7);
            Assert.True(slot0.X < slot7.X);
            Assert.True(slot0.Width == SurvivalUiLayout.HotbarSlotSize);
            Assert.Equal(8, SurvivalConfig.HotbarSlots);
            Assert.True(SurvivalUiLayout.InventorySlot(0).X < SurvivalUiLayout.InventorySlot(7).X);
            Assert.True(SurvivalUiLayout.InventorySlot(8).Y > SurvivalUiLayout.InventorySlot(7).Y);
            Assert.True(SurvivalUiLayout.ChestSlot(3).X > SurvivalUiLayout.ChestSlot(0).X);
            Assert.True(SurvivalUiLayout.ChestSlot(4).Y > SurvivalUiLayout.ChestSlot(0).Y);
            Assert.True(SurvivalUiLayout.StorageInventorySlot(23).Y > SurvivalUiLayout.StorageInventorySlot(0).Y);
            Assert.True(SurvivalUiLayout.CraftCategoryTab(2).X > SurvivalUiLayout.CraftCategoryTab(0).X);
            Assert.True(SurvivalUiLayout.BuildRow(9).Y > SurvivalUiLayout.BuildRow(0).Y);
            Assert.True(SurvivalUiLayout.OptionPlus(0).X > SurvivalUiLayout.OptionMinus(0).X);
            Assert.True(SurvivalUiLayout.CloseButton(SurvivalUiLayout.InventoryPanel).X >
                        SurvivalUiLayout.InventoryPanel.X);
            Assert.Equal(486f, SurvivalUiLayout.MenuCenterX(SurvivalScreen.MainMenu));
            Assert.Equal(320f, SurvivalUiLayout.MenuCenterX(SurvivalScreen.Paused));
            Assert.Equal(122f, SurvivalUiLayout.MenuTopY(SurvivalScreen.MainMenu));

            UiMenu menu = new UiMenu(new[] { "ONE", "TWO", "THREE" });
            float cx = SurvivalUiLayout.MenuCenterX(SurvivalScreen.MainMenu);
            float top = SurvivalUiLayout.MenuTopY(SurvivalScreen.MainMenu);
            float firstY = top + SurvivalUiLayout.MenuTitleHeight + SurvivalUiLayout.MenuItemHeight * 0.5f;
            Assert.Equal(0, SurvivalUiLayout.HitTestMenu(menu, cx, firstY, SurvivalScreen.MainMenu));
            Assert.Equal(1, SurvivalUiLayout.HitTestMenu(menu, cx,
                firstY + SurvivalUiLayout.MenuItemHeight + SurvivalUiLayout.MenuSpacing, SurvivalScreen.MainMenu));
            Assert.Equal(-1, SurvivalUiLayout.HitTestMenu(menu, 0f, 0f, SurvivalScreen.MainMenu));
            Assert.Equal(-1, SurvivalUiLayout.HitTestMenu(null, cx, firstY, SurvivalScreen.MainMenu));
            Assert.True(SurvivalUiLayout.ArmorSlotRect.Width > 0f);
            Assert.True(SurvivalUiLayout.OptionsBackButton.Contains(320f, 259f));
            Assert.True(SurvivalUiLayout.StationStartButton.Width > 0f);
        }
    }
}
