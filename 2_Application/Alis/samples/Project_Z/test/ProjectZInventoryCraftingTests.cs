using System;
using System.Collections.Generic;
using System.Linq;
using Alis.Sample.ProjectZ;
using Xunit;

namespace Alis.Sample.ProjectZ.Tests
{
    /// <summary>
    /// The project inventory crafting tests class
    /// </summary>
    public sealed class ProjectZInventoryCraftingTests
    {
        /// <summary>
        /// Tests that inventory weight capacity stacks containers transfers and equipment
        /// </summary>
        [Fact]
        public void Inventory_WeightCapacityStacksContainersTransfersAndEquipment()
        {
            WorldState w = TestSupport.FlatWorld();
            CharacterState p = w.Player;
            float baseCapacity = InventorySystem.CapacityKg(p);
            Assert.True(baseCapacity > 12f);
            Assert.True(InventorySystem.TotalWeight(p) > 0f);
            // Stacking respects max stack size.
            int added = InventorySystem.AddToCharacter(p, "planks", 25);
            Assert.Equal(25, added);
            List<ItemStack> plankStacks = InventorySystem.FindStacks(p.Inventory, "planks");
            Assert.Equal(2, plankStacks.Count);
            Assert.Contains(plankStacks, s => s.Quantity == 20);
            Assert.Contains(plankStacks, s => s.Quantity == 5);

            // Capacity is hard-capped at 160% for normal pickups; overburden begins above 100%.
            InventorySystem.AddItems(p.Inventory, "tire", 3);
            Assert.True(InventorySystem.IsOverburdened(p));
            Assert.True(InventorySystem.OverburdenRatio(p) > 1f);
            Assert.True(InventorySystem.CarryPenalty(p) > 0f);
            CharacterState limited = CharacterFactory.Create("Limited", ProfessionType.Unemployed, new List<TraitType>(), true);
            limited.X = p.X; limited.Y = p.Y;
            int firstTires = InventorySystem.AddToCharacter(limited, "tire", 3);
            Assert.Equal(2, firstTires);
            Assert.Equal(0, InventorySystem.AddToCharacter(limited, "tire", 1));
            Assert.True(InventorySystem.TotalWeight(limited) <= InventorySystem.MaxCarryKg(limited) + 0.01f);

            // Use a fresh, unencumbered carrier for container, cargo and equipment operations.
            p = CharacterFactory.Create("Carrier", ProfessionType.Unemployed, new List<TraitType>(), true);
            p.X = TestSupport.Px(40); p.Y = TestSupport.Px(40); w.Player = p;
            TestSupport.Give(p, "planks", 25);

            // Container capacity limits transfers and preserves stack metadata.
            WorldContainer crate = TestSupport.AddContainer(w, 41, 40, ContainerKind.Crate);
            crate.CapacityKg = 1.7f; // enough for two 0.8 kg planks but not the whole 20-stack
            ItemStack planks = InventorySystem.FindStacks(p.Inventory, "planks").First();
            int toCrate = InventorySystem.TransferFromCharacter(p, crate, planks, 20);
            Assert.True(toCrate >= 2 && toCrate <= 3);
            Assert.Equal(toCrate, InventorySystem.CountItem(crate, "planks"));
            // Transfer back to character is weight-limited and item count matches.
            ItemStack inCrate = crate.Items.First(i => i.ItemId == "planks");
            int beforeBack = InventorySystem.CountItem(p.Inventory, "planks");
            int back = InventorySystem.TransferToCharacter(p, crate, inCrate, inCrate.Quantity);
            Assert.True(back > 0);
            Assert.Equal(beforeBack + back, InventorySystem.CountItem(p.Inventory, "planks"));

            // Vehicle cargo works with the same transfer helpers and has its own limit.
            Vehicle car = VehicleSystem.SpawnVehicle(w, VehicleType.Car, 45, 45, 0f, true);
            car.CargoCapacityKg = 1.5f;
            TestSupport.Give(p, "duct_tape", 4); // 0.1 kg each
            ItemStack tapes = InventorySystem.FindStacks(p.Inventory, "duct_tape").First();
            int loaded = InventorySystem.TransferCharacterToVehicle(p, car, tapes, 4);
            Assert.Equal(4, loaded);
            Assert.Equal(4, InventorySystem.CountItem(new Inventory { Items = car.Cargo }, "duct_tape"));
            ItemStack cargoTape = car.Cargo.First(i => i.ItemId == "duct_tape");
            int unloaded = InventorySystem.TransferVehicleToCharacter(p, car, cargoTape, 2);
            Assert.Equal(2, unloaded);

            // Equipping swaps items and the bag changes carrying capacity; unequipping returns the item.
            ItemStack largeBag = InventorySystem.MakeStack("large_backpack", 1);
            p.Inventory.Items.Add(largeBag);
            float capBefore = InventorySystem.CapacityKg(p);
            Assert.True(InventorySystem.Equip(p, largeBag));
            Assert.Same(largeBag, p.Equipment.Bag);
            Assert.True(InventorySystem.CapacityKg(p) > capBefore + 5f);
            Assert.True(p.Inventory.Items.Any(i => i.ItemId == "backpack")); // previous bag returned to inventory
            EquipmentSlot? weaponSlot = InventorySystem.SlotFor(ItemDatabase.Get("baseball_bat"));
            Assert.Equal(EquipmentSlot.Weapon, weaponSlot);
            TestSupport.Give(p, "baseball_bat", 1);
            ItemStack bat = p.Inventory.Items.First(i => i.ItemId == "baseball_bat");
            Assert.True(InventorySystem.Equip(p, bat));
            Assert.Equal("baseball_bat", p.Equipment.Weapon.ItemId);
            Assert.True(InventorySystem.Unequip(p, EquipmentSlot.Weapon));
            Assert.Null(p.Equipment.Weapon);
            Assert.Equal("baseball_bat", InventorySystem.FindStacks(p.Inventory, "baseball_bat").First().ItemId);

            // Dropping and picking up items uses ground stacks and respects capacity.
            int beforeDrop = InventorySystem.CountItem(p.Inventory, "planks");
            InventorySystem.DropFromInventory(w, p, "planks", 3);
            Assert.Equal(beforeDrop - 3, InventorySystem.CountItem(p.Inventory, "planks"));
            GroundItem ground = w.GroundItems.Last();
            int beforePickup = InventorySystem.CountItem(p.Inventory, "planks");
            Assert.True(InventorySystem.PickUpGroundItem(w, p, ground));
            Assert.Equal(beforePickup + 3, InventorySystem.CountItem(p.Inventory, "planks"));
            Assert.True(w.TotalItemsLooted >= 3);
            // Tools works from bag or hand.
            TestSupport.Give(p, "hammer", 1);
            Assert.True(InventorySystem.HasToolTag(p, "hammer"));
            Assert.False(InventorySystem.HasToolTag(p, "saw"));
        }

        /// <summary>
        /// Tests that crafting consumes real materials tools and skill and grants experience
        /// </summary>
        [Fact]
        public void Crafting_ConsumesRealMaterialsToolsAndSkillAndGrantsExperience()
        {
            foreach (RecipeDefinition recipe in RecipeDatabase.All)
            {
                Assert.False(string.IsNullOrWhiteSpace(recipe.Name));
                foreach (KeyValuePair<string, int> kv in recipe.Ingredients)
                {
                    Assert.True(ItemDatabase.Exists(kv.Key), recipe.Id + " references missing ingredient " + kv.Key);
                }
                foreach (RecipeOutput output in recipe.Outputs) Assert.True(ItemDatabase.Exists(output.ItemId), recipe.Id + " references missing output " + output.ItemId);
            }
            WorldState w = TestSupport.FlatWorld();
            CharacterState p = w.Player;
            // Spear needs planks, knife, tape, saw and Carpentry 1.
            RecipeDefinition spear = RecipeDatabase.Get("craft_spear");
            Assert.False(CraftingSystem.CanCraft(p, spear));
            Assert.False(string.IsNullOrEmpty(CraftingSystem.MissingRequirement(p, spear)));
            Assert.False(CraftingSystem.Craft(w, p, "craft_spear", null));
            TestSupport.Give(p, "planks", 2); TestSupport.Give(p, "kitchen_knife", 1); TestSupport.Give(p, "duct_tape", 1);
            Assert.False(CraftingSystem.HasTools(p, spear));
            TestSupport.Give(p, "saw", 1);
            Assert.False(CraftingSystem.MeetsSkill(p, spear));
            TestSupport.SetSkill(p, SkillType.Carpentry, 5);
            Assert.True(CraftingSystem.CanCraft(p, spear));
            int beforePlanks = InventorySystem.CountItem(p.Inventory, "planks");
            float xpBefore = p.Skills.Experience(SkillType.Carpentry);
            int levelBefore = p.Skills.Level(SkillType.Carpentry);
            Assert.True(CraftingSystem.Craft(w, p, "craft_spear", null));
            Assert.Equal(1, InventorySystem.CountItem(p.Inventory, "spear"));
            Assert.Equal(beforePlanks - 2, InventorySystem.CountItem(p.Inventory, "planks"));
            Assert.Equal(0, InventorySystem.CountItem(p.Inventory, "kitchen_knife"));
            Assert.Equal(0, InventorySystem.CountItem(p.Inventory, "duct_tape"));
            Assert.True(w.TotalCrafted >= 1);
            Assert.True(p.Skills.Experience(SkillType.Carpentry) > xpBefore || p.Skills.Level(SkillType.Carpentry) > levelBefore);

            // Nail bat needs a hammer tool, bat, nails and tape.
            TestSupport.SetSkill(p, SkillType.Carpentry, 5);
            TestSupport.Give(p, "baseball_bat", 1); TestSupport.Give(p, "nails", 8); TestSupport.Give(p, "duct_tape", 1); TestSupport.Give(p, "hammer", 1);
            Assert.True(CraftingSystem.Craft(w, p, "craft_nail_bat", null));
            Assert.True(InventorySystem.HasItem(p, "nail_bat"));

            // Improvised bandage and trap are craftable from common materials.
            TestSupport.Give(p, "cloth", 2);
            Assert.True(CraftingSystem.Craft(w, p, "craft_rag_bandage", null));
            Assert.True(InventorySystem.HasItem(p, "rag_bandage"));
            TestSupport.Give(p, "planks", 3); TestSupport.Give(p, "nails", 10); TestSupport.Give(p, "metal_parts", 1);
            Assert.True(CraftingSystem.Craft(w, p, "craft_trap", null));
            Assert.True(InventorySystem.HasItem(p, "spike_trap"));

            // Advanced mechanics recipe needs Mechanics 2 and a wrench.
            TestSupport.Give(p, "metal_parts", 3); TestSupport.Give(p, "duct_tape", 1);
            RecipeDefinition engine = RecipeDatabase.Get("craft_engine_part");
            Assert.False(CraftingSystem.CanCraft(p, engine)); // no wrench and low mechanics
            TestSupport.Give(p, "wrench", 1);
            TestSupport.SetSkill(p, SkillType.Mechanics, 2);
            Assert.True(CraftingSystem.CanCraft(p, engine));
            Assert.True(CraftingSystem.Craft(w, p, "craft_engine_part", null));
            Assert.Equal(1, InventorySystem.CountItem(p.Inventory, "engine_part"));

            // Disassembly recovers materials; skill increases yield.
            TestSupport.Give(p, "battery_radio", 1); TestSupport.Give(p, "screwdriver", 1);
            TestSupport.SetSkill(p, SkillType.Electrical, 1);
            int beforeElectronics = InventorySystem.CountItem(p.Inventory, "electronics");
            int radiosBefore = InventorySystem.CountItem(p.Inventory, "battery_radio");
            Assert.True(CraftingSystem.Craft(w, p, "dismantle_radio", null));
            Assert.Equal(beforeElectronics + 2, InventorySystem.CountItem(p.Inventory, "electronics"));
            Assert.Equal(radiosBefore - 1, InventorySystem.CountItem(p.Inventory, "battery_radio"));
            TestSupport.Give(p, "tshirt", 1);
            int clothBefore = InventorySystem.CountItem(p.Inventory, "cloth");
            int carpLevel = p.Skills.Level(SkillType.Carpentry);
            Assert.True(CraftingSystem.Craft(w, p, "salvage_tshirt", null));
            Assert.True(InventorySystem.CountItem(p.Inventory, "cloth") >= clothBefore + 2, "Disassembly solve should recover at least two cloth (more with high Carpentry).");
            // Available recipes list respects craftability.
            List<RecipeDefinition> all = CraftingSystem.AvailableRecipes(p, false);
            List<RecipeDefinition> can = CraftingSystem.AvailableRecipes(p, true);
            Assert.True(all.Count > can.Count);
            Assert.All(can, r => Assert.True(CraftingSystem.CanCraft(p, r)));
        }

        /// <summary>
        /// Tests that professions and traits grant real bonuses and starting gear
        /// </summary>
        [Fact]
        public void ProfessionsAndTraits_GrantRealBonusesAndStartingGear()
        {
            Assert.Equal(12, ProfessionDatabase.SelectableProfessions.Length);
            Assert.Equal(10, TraitDatabase.AllTraits.Length);
            foreach (ProfessionType profession in ProfessionDatabase.SelectableProfessions)
            {
                ProfessionDefinition def = ProfessionDatabase.Get(profession);
                CharacterState c = CharacterFactory.Create("Test", profession, new List<TraitType>(), true);
                foreach (KeyValuePair<SkillType, int> kv in def.SkillBonuses) Assert.True(c.Skills.Level(kv.Key) >= kv.Value);
                foreach (KeyValuePair<string, int> item in def.StartingItems) Assert.True(ItemDatabase.Exists(item.Key), "Missing starting item " + item.Key);
                Assert.False(c.IsDead);
                Assert.Equal(11, c.Body.Count);
                Assert.NotNull(c.Equipment.Bag);
            }
            CharacterState doctor = CharacterFactory.Create("Doc", ProfessionType.Doctor, new List<TraitType>(), true);
            Assert.True(doctor.Skills.Level(SkillType.FirstAid) >= 3);
            Assert.True(InventorySystem.HasItem(doctor, "first_aid_kit") || doctor.Inventory.Items.Any(i => i.ItemId == "suture_kit"));
            CharacterState officer = CharacterFactory.Create("Cop", ProfessionType.PoliceOfficer, new List<TraitType>(), true);
            Assert.True(officer.Skills.Level(SkillType.Firearms) >= 2);
            Assert.Equal("pistol", officer.Equipment.Weapon.ItemId);
            CharacterState firefighter = CharacterFactory.Create("Fire", ProfessionType.Firefighter, new List<TraitType>(), true);
            Assert.Equal("axe", firefighter.Equipment.Weapon.ItemId);
            Assert.True(firefighter.Skills.Level(SkillType.Strength) >= 2);
            CharacterState worker = CharacterFactory.Create("Warehouse", ProfessionType.WarehouseWorker, new List<TraitType>(), true);
            Assert.Equal("large_backpack", worker.Equipment.Bag.ItemId);
            Assert.True(InventorySystem.CapacityKg(worker) > InventorySystem.CapacityKg(CharacterFactory.Create("Plain", ProfessionType.Unemployed, new List<TraitType>(), true)) + 6f);

            // Trait effects are not cosmetic.
            CharacterState strong = CharacterFactory.Create("S", ProfessionType.Unemployed, new List<TraitType> { TraitType.Strong }, true);
            CharacterState weak = CharacterFactory.Create("W", ProfessionType.Unemployed, new List<TraitType> { TraitType.Weak }, true);
            Assert.True(InventorySystem.CapacityKg(strong) > InventorySystem.CapacityKg(weak) + 3f);
            CharacterState smoker = CharacterFactory.Create("Sm", ProfessionType.Unemployed, new List<TraitType> { TraitType.Smoker }, true);
            Assert.True(smoker.Survival.Stress > 10f);
            CharacterState insomniac = CharacterFactory.Create("In", ProfessionType.Unemployed, new List<TraitType> { TraitType.Insomniac }, true);
            Assert.True(insomniac.Survival.Sleepiness > 10f);
            Assert.False(TraitDatabase.Get(TraitType.Insomniac).Positive);
            Assert.True(TraitDatabase.Get(TraitType.Insomniac).Negative);
            Assert.True(TraitDatabase.Get(TraitType.Strong).Positive);
            Assert.True(TraitDatabase.Get(TraitType.Agile).Positive);
        }

        /// <summary>
        /// Tests that skills level up through experience cap at ten and good memory learns faster
        /// </summary>
        [Fact]
        public void Skills_LevelUpThroughExperienceCapAtTenAndGoodMemoryLearnsFaster()
        {
            CharacterState a = CharacterFactory.Create("A", ProfessionType.Unemployed, new List<TraitType>(), true);
            int gained = 0;
            float needed = SkillSystem.XpForNextLevel(0) + 1f;
            gained = SkillSystem.GainXp(a, SkillType.Melee, needed);
            Assert.Equal(1, gained);
            Assert.Equal(1, a.Skills.Level(SkillType.Melee));
            Assert.True(a.Skills.Experience(SkillType.Melee) >= 1f);
            // Massive XP caps at level 10, not beyond.
            int levels = SkillSystem.GainXp(a, SkillType.Melee, 1000000f);
            Assert.Equal(SkillSystem.MaxLevel, a.Skills.Level(SkillType.Melee));
            Assert.Equal(9, levels);
            Assert.Equal(1f, SkillSystem.ProgressToNextLevel(a, SkillType.Melee), 3);
            CharacterState b = CharacterFactory.Create("B", ProfessionType.Unemployed, new List<TraitType> { TraitType.GoodMemory }, true);
            SkillSystem.GainXp(a, SkillType.Cooking, 50f);
            SkillSystem.GainXp(b, SkillType.Cooking, 50f);
            Assert.True(b.Skills.Experience(SkillType.Cooking) > a.Skills.Experience(SkillType.Cooking));
            Assert.False(string.IsNullOrEmpty(SkillSystem.BonusSummary(SkillType.Carpentry, 3)));
            foreach (SkillType skill in Enum.GetValues(typeof(SkillType))) Assert.False(string.IsNullOrEmpty(SkillSystem.BonusSummary(skill, 2)));
            // Actions raise the matching skill through the real systems.
            WorldState w = TestSupport.FlatWorld();
            CharacterState p = w.Player;
            TestSupport.SetSkill(p, SkillType.Cooking, 3);
            TestSupport.Give(p, "lighter", 1); TestSupport.Give(p, "cooking_pot", 1); TestSupport.Give(p, "dirty_water", 1);
            float cookXpBefore = p.Skills.Level(SkillType.Cooking) * 10000f + p.Skills.Experience(SkillType.Cooking);
            Assert.True(FoodSystem.Cook(w, p, "boil_water", out string msg));
            Assert.True(p.Skills.Level(SkillType.Cooking) * 10000f + p.Skills.Experience(SkillType.Cooking) > cookXpBefore);
        }

        /// <summary>
        /// Tests that construction builds every structure with real materials and modifies the map
        /// </summary>
        [Fact]
        public void Construction_BuildsEveryStructureWithRealMaterialsAndModifiesTheMap()
        {
            WorldState w = TestSupport.FlatWorld();
            CharacterState p = w.Player;
            TestSupport.SetSkill(p, SkillType.Carpentry, 6); TestSupport.SetSkill(p, SkillType.Electrical, 4); TestSupport.SetSkill(p, SkillType.Strength, 8);
            // Make sure all target tiles are plain buildable grass far from containers.
            void Stock(string[] ids, int qty = 1) { foreach (string id in ids) TestSupport.Give(p, id, qty); }
            int builtBefore = w.TotalBuilt;
            TestSupport.Give(p, "hammer", 1);
            // Floor
            Stock(new[] { "planks", "nails" }, 6);
            Assert.True(ConstructionSystem.Build(w, p, ConstructionType.Floor, 42, 40, null));
            Assert.Equal(TileKind.Floor, w.TileAt(42, 40).Kind);
            // Wall
            Stock(new[] { "planks", "nails" }, 12);
            Assert.True(ConstructionSystem.Build(w, p, ConstructionType.Wall, 38, 40, null));
            Tile wall = w.TileAt(38, 40);
            Assert.Equal(TileKind.Wall, wall.Kind); Assert.True(wall.PlayerBuilt); Assert.True(wall.MaxStructureHp > 150f); Assert.True(wall.BlocksSight());
            // Door
            Stock(new[] { "planks", "nails", "metal_parts" }, 8);
            Assert.True(ConstructionSystem.Build(w, p, ConstructionType.Door, 39, 40, null));
            Tile door = w.TileAt(39, 40);
            Assert.Equal(TileKind.Door, door.Kind); Assert.False(door.Open); Assert.True(door.MaxStructureHp > 80f);
            // Window
            Stock(new[] { "planks", "nails" }, 6);
            Assert.True(ConstructionSystem.Build(w, p, ConstructionType.Window, 40, 39, null));
            Assert.Equal(TileKind.Window, w.TileAt(40, 39).Kind);
            // Fence
            Stock(new[] { "planks", "nails" }, 10);
            Assert.True(ConstructionSystem.Build(w, p, ConstructionType.Fence, 41, 41, null));
            Assert.Equal(TileKind.Fence, w.TileAt(41, 41).Kind);
            // Storage crate
            Stock(new[] { "planks", "nails", "metal_parts" }, 12);
            Assert.True(ConstructionSystem.Build(w, p, ConstructionType.Storage, 41, 40, null));
            Tile storage = w.TileAt(41, 40);
            Assert.Equal(PropKind.Crate, storage.Prop);
            WorldContainer crate = w.GetContainer(storage.ContainerId);
            Assert.NotNull(crate); Assert.True(crate.CapacityKg >= 40f); Assert.Equal(ContainerKind.Crate, crate.Kind);
            Assert.True(InventorySystem.AddItems(crate.Items, "canned_beans", 2) == 2);
            // Table, Bed
            Stock(new[] { "planks", "nails" }, 10);
            Assert.True(ConstructionSystem.Build(w, p, ConstructionType.Table, 40, 41, null));
            Assert.Equal(PropKind.Table, w.TileAt(40, 41).Prop);
            Stock(new[] { "planks", "cloth", "nails" }, 8);
            Assert.True(ConstructionSystem.Build(w, p, ConstructionType.Bed, 39, 41, null));
            Assert.Equal(PropKind.Bed, w.TileAt(39, 41).Prop);
            // Generator
            Stock(new[] { "engine_part", "electronics", "wire", "metal_parts", "screwdriver" }, 5);
            Assert.True(ConstructionSystem.Build(w, p, ConstructionType.Generator, 40, 42, null));
            Assert.Equal(PropKind.Generator, w.TileAt(40, 42).Prop);
            ConstructionRecord genRecord = ConstructionSystem.FindRecord(w, 40, 42);
            Assert.NotNull(genRecord); GeneratorState gen = w.GetGenerator(genRecord.GeneratorId); Assert.NotNull(gen); Assert.Equal(0f, gen.FuelLiters);
            // Trap deploy
            TestSupport.Give(p, "spike_trap", 1);
            Assert.True(ConstructionSystem.Build(w, p, ConstructionType.Trap, 42, 41, null));
            Assert.Equal(PropKind.Trap, w.TileAt(42, 41).Prop);
            // Water collector
            Stock(new[] { "planks", "tarp", "metal_parts", "hammer" }, 2);
            Assert.True(ConstructionSystem.Build(w, p, ConstructionType.WaterCollector, 38, 41, null));
            Assert.Equal(PropKind.WaterCollector, w.TileAt(38, 41).Prop);
            Assert.NotEmpty(w.Utilities.Collectors);
            // Stairs marker
            Stock(new[] { "planks", "nails", "metal_parts", "hammer" }, 15);
            Assert.True(ConstructionSystem.Build(w, p, ConstructionType.Stairs, 42, 39, null));
            Assert.NotNull(ConstructionSystem.FindRecord(w, 42, 39));
            Assert.Equal(builtBefore + 12, w.TotalBuilt);
            Assert.Equal(12, w.Constructions.Count);
            Assert.True(p.Skills.Level(SkillType.Carpentry) >= 6);

            // Placing on an occupied tile is rejected with a reason and consumes nothing.
            Assert.False(ConstructionSystem.CanBuild(w, p, ConstructionType.Wall, 38, 40, out string reason));
            Assert.False(string.IsNullOrEmpty(reason));
            int planksBefore = InventorySystem.CountItem(p.Inventory, "planks");
            Assert.False(ConstructionSystem.Build(w, p, ConstructionType.Wall, 38, 40, null));
            Assert.Equal(planksBefore, InventorySystem.CountItem(p.Inventory, "planks"));
            // Building beyond reach fails too.
            Assert.False(ConstructionSystem.CanBuild(w, p, ConstructionType.Floor, 50, 50, out reason));
            Assert.Contains("far", reason.ToLowerInvariant());
        }

        /// <summary>
        /// Tests that construction barricades protect doors and windows until zombies smash them
        /// </summary>
        [Fact]
        public void Construction_BarricadesProtectDoorsAndWindowsUntilZombiesSmashThem()
        {
            WorldState w = TestSupport.FlatWorld();
            CharacterState p = w.Player;
            TestSupport.SetSkill(p, SkillType.Carpentry, 0);
            // Door at (39,40) and window at (40,39)
            Tile door = w.TileAt(39, 40); door.Kind = TileKind.Door; door.Open = false; door.MaxStructureHp = 95f; door.StructureHp = 95f; door.BuildingId = -1;
            Tile window = w.TileAt(40, 39); window.Kind = TileKind.Window; window.Broken = false; window.MaxStructureHp = 45f; window.StructureHp = 45f; window.BuildingId = -1;
            for (int layer = 1; layer <= 2; layer++)
            {
                TestSupport.Give(p, "planks", 3); TestSupport.Give(p, "nails", 8); TestSupport.Give(p, "hammer", 1);
                Assert.True(ConstructionSystem.Build(w, p, ConstructionType.Barricade, 39, 40, null));
                Assert.True(door.BarricadeHp >= 140f * layer - 0.1f);
                Assert.Equal(320f, door.MaxBarricadeHp);
                Assert.False(door.Open);
                Assert.True(door.IsSolidForPlayer());
            }
            TestSupport.Give(p, "planks", 3); TestSupport.Give(p, "nails", 8); TestSupport.Give(p, "hammer", 1);
            Assert.True(ConstructionSystem.Build(w, p, ConstructionType.Barricade, 39, 40, null));
            Assert.Equal(320f, door.BarricadeHp);
            TestSupport.Give(p, "planks", 3); TestSupport.Give(p, "nails", 8); TestSupport.Give(p, "hammer", 1);
            Assert.False(ConstructionSystem.CanBuild(w, p, ConstructionType.Barricade, 39, 40, out string reason));
            Assert.Contains("reinforced", reason.ToLowerInvariant());
            TestSupport.Give(p, "planks", 3); TestSupport.Give(p, "nails", 8);
            Assert.True(ConstructionSystem.Build(w, p, ConstructionType.Barricade, 40, 39, null));
            Assert.True(window.BarricadeHp >= 140f);

            // A zombie smashes the barricade first; the door underneath survives until the barricade is gone.
            float doorHpBefore = door.StructureHp;
            for (int i = 0; i < 30 && door.BarricadeHp > 0f; i++) CombatSystem.DamageTile(w, 39, 40, 20f, null, null);
            Assert.Equal(0f, door.BarricadeHp);
            Assert.Equal(doorHpBefore, door.StructureHp);
            Assert.False(door.Open);
            // Once the barricade is broken, the door takes damage and eventually collapses into rubble.
            for (int i = 0; i < 12 && door.Kind == TileKind.Door; i++) CombatSystem.DamageTile(w, 39, 40, 20f, null, null);
            Assert.Equal(TileKind.Rubble, door.Kind);
            Assert.True(door.Open);
            Assert.True(GridNavigation.IsPassableForPlayer(w, 39, 40, true));
            // Window barricade: break barricade, then window shatters and becomes passable (no longer an obstacle).
            for (int i = 0; i < 30 && window.BarricadeHp > 0f; i++) CombatSystem.DamageTile(w, 40, 39, 20f, null, null);
            Assert.True(window.Broken == false);
            for (int i = 0; i < 8 && !window.Broken; i++) CombatSystem.DamageTile(w, 40, 39, 15f, null, null);
            Assert.True(window.Broken);
            Assert.False(window.IsObstacleForZombie());
            Assert.True(GridNavigation.ZombieTileCost(w, 40, 39, false) > 0f);
        }

        /// <summary>
        /// Tests that construction moves light furniture and disassembles player built structures for materials
        /// </summary>
        [Fact]
        public void Construction_MovesLightFurnitureAndDisassemblesPlayerBuiltStructuresForMaterials()
        {
            WorldState w = TestSupport.FlatWorld();
            CharacterState p = w.Player;
            TestSupport.SetSkill(p, SkillType.Strength, 10);
            if (!p.HasTrait(TraitType.Strong)) p.Traits.Add(TraitType.Strong);
            TestSupport.SetSkill(p, SkillType.Carpentry, 6);
            // Build a table at (40,41) then push it east to (41,41).
            TestSupport.Give(p, "planks", 3); TestSupport.Give(p, "nails", 6); TestSupport.Give(p, "hammer", 1);
            Assert.True(ConstructionSystem.Build(w, p, ConstructionType.Table, 40, 41, null));
            Assert.Equal(PropKind.Table, w.TileAt(40, 41).Prop);
            bool moved = false;
            for (int i = 0; i < 10 && !moved; i++) moved = ConstructionSystem.MoveFurniture(w, p, 40, 41, 1, 0, null);
            Assert.True(moved);
            Assert.Equal(PropKind.Table, w.TileAt(41, 41).Prop);
            Assert.NotEqual(PropKind.Table, w.TileAt(40, 41).Prop);
            ConstructionRecord record = ConstructionSystem.FindRecord(w, 41, 41);
            Assert.NotNull(record);
            // A container cannot be pushed like a table.
            Assert.False(ConstructionSystem.MoveFurniture(w, p, 41, 40, 0, 1, null));
            // Disassemble the moved table.
            int planksBefore = InventorySystem.CountItem(p.Inventory, "planks");
            Assert.True(ConstructionSystem.Disassemble(w, p, 41, 41, null));
            Assert.Null(ConstructionSystem.FindRecord(w, 41, 41));
            Assert.True(InventorySystem.CountItem(p.Inventory, "planks") > planksBefore);
            Assert.NotEqual(PropKind.Table, w.TileAt(41, 41).Prop);
            // Disassemble a player-built wall at range fails, but works up close and recovers materials.
            TestSupport.Give(p, "planks", 4); TestSupport.Give(p, "nails", 10);
            Assert.True(ConstructionSystem.Build(w, p, ConstructionType.Wall, 38, 40, null));
            int planksBeforeWall = InventorySystem.CountItem(p.Inventory, "planks");
            Assert.True(ConstructionSystem.Disassemble(w, p, 38, 40, null));
            Assert.True(InventorySystem.CountItem(p.Inventory, "planks") > planksBeforeWall);
            Assert.NotEqual(TileKind.Wall, w.TileAt(38, 40).Kind);
            Assert.False(ConstructionSystem.Disassemble(w, p, 60, 60, null));
        }
    }
}
