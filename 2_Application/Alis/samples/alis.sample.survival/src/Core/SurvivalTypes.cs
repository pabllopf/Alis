// --------------------------------------------------------------------------
//  File:SurvivalTypes.cs
//  Alis: WILDERNESS - The Last Survivor - shared enums and small value types
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Definition;

namespace Alis.Sample.Survival
{
    /// <summary>Top-level screens.</summary>
    public enum SurvivalScreen
    {
        /// <summary>Title/main menu.</summary>
        MainMenu,

        /// <summary>Audio/gameplay options.</summary>
        Options,

        /// <summary>Active survival gameplay.</summary>
        Playing,

        /// <summary>Pause menu overlay.</summary>
        Paused,

        /// <summary>You died screen.</summary>
        Death
    }

    /// <summary>Modal panels shown over gameplay.</summary>
    public enum SurvivalPanel
    {
        /// <summary>No panel; world simulation runs.</summary>
        None,

        /// <summary>Inventory and equipment.</summary>
        Inventory,

        /// <summary>Recipe crafting.</summary>
        Crafting,

        /// <summary>Structure selection for building.</summary>
        Build,

        /// <summary>Island map.</summary>
        Map,

        /// <summary>Chest storage transfer.</summary>
        Storage,

        /// <summary>Campfire cooking station.</summary>
        Campfire,

        /// <summary>Furnace smelting station.</summary>
        Furnace
    }

    /// <summary>World terrain tile types.</summary>
    public enum TileType
    {
        /// <summary>Light forest grass.</summary>
        Grass,

        /// <summary>Dark grass in swamp and ruins.</summary>
        DarkGrass,

        /// <summary>Beach sand.</summary>
        Sand,

        /// <summary>Deep water (impassable).</summary>
        Water,

        /// <summary>Shallow water (walkable slowly).</summary>
        ShallowWater,

        /// <summary>Rocky mountain ground.</summary>
        Rock,

        /// <summary>Swamp mud.</summary>
        Mud,

        /// <summary>Snowy mountain peaks.</summary>
        Snow
    }

    /// <summary>Island regions/biomes.</summary>
    public enum BiomeType
    {
        /// <summary>Lush forest.</summary>
        GreenForest,

        /// <summary>Coastal beach.</summary>
        SandyBeach,

        /// <summary>Rocky mountains with iron and crystals.</summary>
        RockyMountains,

        /// <summary>Dark swamp with mushrooms and dangerous creatures.</summary>
        DarkSwamp,

        /// <summary>Ancient ruins with treasure chests and knights.</summary>
        AncientRuins
    }

    /// <summary>Weather states.</summary>
    public enum WeatherType
    {
        /// <summary>Clear sunny day.</summary>
        Sunny,

        /// <summary>Overcast but dry.</summary>
        Cloudy,

        /// <summary>Rain that extinguishes exposed fires.</summary>
        Rainy,

        /// <summary>Heavy rain with lightning and thunder.</summary>
        Storm,

        /// <summary>Thick fog reducing visibility.</summary>
        Foggy
    }

    /// <summary>Time of day phase.</summary>
    public enum TimePhase
    {
        /// <summary>Daytime.</summary>
        Day,

        /// <summary>Sunset transition.</summary>
        Sunset,

        /// <summary>Nighttime.</summary>
        Night,

        /// <summary>Dawn transition.</summary>
        Dawn
    }

    /// <summary>Inventory item categories.</summary>
    public enum ItemCategory
    {
        /// <summary>Raw natural resources.</summary>
        Resources,

        /// <summary>Tools.</summary>
        Tools,

        /// <summary>Weapons.</summary>
        Weapons,

        /// <summary>Food items.</summary>
        Food,

        /// <summary>Processed materials.</summary>
        Materials,

        /// <summary>Medical/consumable items.</summary>
        Consumables,

        /// <summary>Wearable equipment.</summary>
        Equipment
    }

    /// <summary>Food condition.</summary>
    public enum FoodState
    {
        /// <summary>Not a food item.</summary>
        None,

        /// <summary>Raw food.</summary>
        Raw,

        /// <summary>Cooked food.</summary>
        Cooked,

        /// <summary>Spoiled food.</summary>
        Spoiled
    }

    /// <summary>Tool/weapon usage family.</summary>
    public enum ToolKind
    {
        /// <summary>Not a tool/weapon.</summary>
        None,

        /// <summary>Wood cutting axe.</summary>
        Axe,

        /// <summary>Mining pickaxe.</summary>
        Pickaxe,

        /// <summary>Construction hammer.</summary>
        Hammer,

        /// <summary>Fishing rod.</summary>
        FishingRod,

        /// <summary>Spear weapon.</summary>
        Spear,

        /// <summary>Sword weapon.</summary>
        Sword,

        /// <summary>Water carrying container.</summary>
        WaterContainer
    }

    /// <summary>Required tool category for harvesting a resource.</summary>
    public enum ToolRequirement
    {
        /// <summary>Can be gathered by hand.</summary>
        None,

        /// <summary>Requires an axe.</summary>
        Axe,

        /// <summary>Requires a pickaxe.</summary>
        Pickaxe
    }

    /// <summary>Player animation states.</summary>
    public enum PlayerAnimState
    {
        /// <summary>Standing idle.</summary>
        Idle,

        /// <summary>Walking.</summary>
        Walk,

        /// <summary>Running.</summary>
        Run,

        /// <summary>Melee attack.</summary>
        Attack,

        /// <summary>Generic plant gathering.</summary>
        Gather,

        /// <summary>Chopping trees.</summary>
        Chop,

        /// <summary>Mining rocks/ore.</summary>
        Mine,

        /// <summary>Constructing a structure.</summary>
        Build,

        /// <summary>Picking up an item.</summary>
        PickUp,

        /// <summary>Taking damage.</summary>
        Hurt,

        /// <summary>Dodge roll.</summary>
        Dodge,

        /// <summary>Dead.</summary>
        Death,

        /// <summary>Sleeping in bed.</summary>
        Sleep,

        /// <summary>Fishing.</summary>
        Fishing
    }

    /// <summary>Facing direction (sheet row).</summary>
    public enum FacingDirection
    {
        /// <summary>Down/front.</summary>
        Down,

        /// <summary>Left/side.</summary>
        Left,

        /// <summary>Right/side.</summary>
        Right,

        /// <summary>Up/back.</summary>
        Up
    }

    /// <summary>Player survival status.</summary>
    public enum PlayerStatus
    {
        /// <summary>All vitals fine.</summary>
        Normal,

        /// <summary>Low hunger.</summary>
        Hungry,

        /// <summary>Low hydration.</summary>
        Thirsty,

        /// <summary>Low energy.</summary>
        Exhausted,

        /// <summary>Low health.</summary>
        Injured,

        /// <summary>Poisoned.</summary>
        Poisoned,

        /// <summary>Dead.</summary>
        Dead
    }

    /// <summary>Harvestable resource and landmark node kinds.</summary>
    public enum ResourceKind
    {
        /// <summary>Leafy forest tree.</summary>
        Tree,

        /// <summary>Mountain pine.</summary>
        PineTree,

        /// <summary>Beach palm.</summary>
        PalmTree,

        /// <summary>Swamp dead tree.</summary>
        DeadTree,

        /// <summary>Fruit-bearing forest tree.</summary>
        AppleTree,

        /// <summary>Plain rock.</summary>
        Rock,

        /// <summary>Iron ore vein.</summary>
        IronVein,

        /// <summary>Coal vein.</summary>
        CoalVein,

        /// <summary>Crystal cluster.</summary>
        CrystalCluster,

        /// <summary>Fiber plant.</summary>
        FiberPlant,

        /// <summary>Berry bush.</summary>
        BerryBush,

        /// <summary>Medicinal herb plant.</summary>
        HerbPlant,

        /// <summary>Edible mushroom cluster.</summary>
        Mushroom,

        /// <summary>Seashell on the beach.</summary>
        Shell,

        /// <summary>Lootable ruin chest.</summary>
        TreasureChest,

        /// <summary>Salvageable shipwreck.</summary>
        Shipwreck,

        /// <summary>Cave entrance landmark where cave monsters lurk.</summary>
        CaveEntrance
    }

    /// <summary>Player-built structure types.</summary>
    public enum StructureKind
    {
        /// <summary>Lit cooking campfire and light.</summary>
        Campfire,

        /// <summary>Defensive solid wooden wall.</summary>
        WoodenWall,

        /// <summary>Walkable wooden floor.</summary>
        WoodenFloor,

        /// <summary>Toggled wooden door.</summary>
        WoodenDoor,

        /// <summary>Storage chest.</summary>
        WoodenChest,

        /// <summary>Advanced crafting station.</summary>
        Workbench,

        /// <summary>Ore smelting furnace.</summary>
        Furnace,

        /// <summary>Respawn bed that skips night.</summary>
        Bed,

        /// <summary>Spike trap damaging approaching enemies.</summary>
        SpikeTrap,

        /// <summary>Standing light torch.</summary>
        Torch
    }

    /// <summary>Crafting station requirement.</summary>
    public enum StationType
    {
        /// <summary>Craftable anywhere.</summary>
        None,

        /// <summary>Requires nearby workbench.</summary>
        Workbench,

        /// <summary>Crafted/cooked at a campfire.</summary>
        Campfire,

        /// <summary>Smelted at a furnace.</summary>
        Furnace
    }

    /// <summary>Recipe UI categories.</summary>
    public enum RecipeCategory
    {
        /// <summary>Processed materials.</summary>
        Materials,

        /// <summary>Tools and weapons.</summary>
        Tools,

        /// <summary>Food and medicine.</summary>
        Consumables,

        /// <summary>Placeable structures.</summary>
        Structures
    }

    /// <summary>Survival progression tiers.</summary>
    public enum ProgressionTier
    {
        /// <summary>Stone/wood basics.</summary>
        Primitive,

        /// <summary>Improved structures, storage and cooking.</summary>
        Basic,

        /// <summary>Iron tools, weapons and defenses.</summary>
        Advanced,

        /// <summary>Advanced processing and equipment.</summary>
        Industrial
    }

    /// <summary>Animal behaviors and kinds.</summary>
    public enum AnimalKind
    {
        /// <summary>Small fleeing rabbit.</summary>
        Rabbit,

        /// <summary>Medium fleeing deer.</summary>
        Deer,

        /// <summary>Predatory pack wolf.</summary>
        Wolf,

        /// <summary>Aggressive sturdy boar.</summary>
        Boar,

        /// <summary>Aquatic fish.</summary>
        Fish
    }

    /// <summary>Animal AI states.</summary>
    public enum AnimalState
    {
        /// <summary>Resting.</summary>
        Idle,

        /// <summary>Wandering around home.</summary>
        Wander,

        /// <summary>Fleeing from player.</summary>
        Flee,

        /// <summary>Chasing prey/player.</summary>
        Chase,

        /// <summary>Attacking.</summary>
        Attack,

        /// <summary>Hit stagger.</summary>
        Hurt,

        /// <summary>Dead.</summary>
        Dead
    }

    /// <summary>Supernatural enemy kinds.</summary>
    public enum EnemyKind
    {
        /// <summary>Weak basic shadow slime.</summary>
        ShadowSlime,

        /// <summary>Forest goblin.</summary>
        ForestGoblin,

        /// <summary>Fast night wolf.</summary>
        NightWolf,

        /// <summary>Armored dark knight.</summary>
        DarkKnight,

        /// <summary>Cave monster.</summary>
        CaveMonster
    }

    /// <summary>Enemy AI states.</summary>
    public enum EnemyState
    {
        /// <summary>Standing alert.</summary>
        Idle,

        /// <summary>Patrolling near spawn.</summary>
        Patrol,

        /// <summary>Noticed player, brief telegraph.</summary>
        Detect,

        /// <summary>Pursuing player.</summary>
        Chase,

        /// <summary>Windup/attack.</summary>
        Attack,

        /// <summary>Staggered by damage.</summary>
        Hurt,

        /// <summary>Low health retreat.</summary>
        Retreat,

        /// <summary>Dying/dead.</summary>
        Death
    }

    /// <summary>Fish/water interaction state.</summary>
    public enum WaterInteractionResult
    {
        /// <summary>No water nearby.</summary>
        None,

        /// <summary>Drank directly from water.</summary>
        Drank,

        /// <summary>Filled a water container.</summary>
        Filled,

        /// <summary>No container available to fill.</summary>
        NoContainer
    }

    /// <summary>Stable id strings for items.</summary>
    public static class ItemIds
    {
        /// <summary>Wood resource.</summary>
        public const string Wood = "wood";
        /// <summary>Stone resource.</summary>
        public const string Stone = "stone";
        /// <summary>Plant fiber resource.</summary>
        public const string Fiber = "fiber";
        /// <summary>Wild berry food.</summary>
        public const string Berry = "berry";
        /// <summary>Apple food.</summary>
        public const string Apple = "apple";
        /// <summary>Raw meat food.</summary>
        public const string RawMeat = "raw_meat";
        /// <summary>Cooked meat food.</summary>
        public const string CookedMeat = "cooked_meat";
        /// <summary>Raw fish food.</summary>
        public const string RawFish = "raw_fish";
        /// <summary>Cooked fish food.</summary>
        public const string CookedFish = "cooked_fish";
        /// <summary>Raw mushroom food.</summary>
        public const string Mushroom = "mushroom";
        /// <summary>Cooked mushroom food.</summary>
        public const string CookedMushroom = "cooked_mushroom";
        /// <summary>Spoiled food.</summary>
        public const string SpoiledFood = "spoiled_food";
        /// <summary>Iron ore resource.</summary>
        public const string IronOre = "iron_ore";
        /// <summary>Coal resource.</summary>
        public const string Coal = "coal";
        /// <summary>Crystal resource.</summary>
        public const string Crystal = "crystal";
        /// <summary>Medicinal herb resource.</summary>
        public const string Herb = "herb";
        /// <summary>Animal leather resource.</summary>
        public const string Leather = "leather";
        /// <summary>Animal bone resource.</summary>
        public const string Bone = "bone";
        /// <summary>Seashell resource.</summary>
        public const string Shell = "shell";
        /// <summary>Crafted wooden plank.</summary>
        public const string WoodPlank = "wood_plank";
        /// <summary>Crafted rope.</summary>
        public const string Rope = "rope";
        /// <summary>Smelted iron ingot.</summary>
        public const string IronIngot = "iron_ingot";
        /// <summary>Stone axe tool.</summary>
        public const string StoneAxe = "stone_axe";
        /// <summary>Stone pickaxe tool.</summary>
        public const string StonePickaxe = "stone_pickaxe";
        /// <summary>Wooden hammer tool.</summary>
        public const string WoodenHammer = "wooden_hammer";
        /// <summary>Fishing rod tool.</summary>
        public const string FishingRod = "fishing_rod";
        /// <summary>Water container tool.</summary>
        public const string WaterContainer = "water_container";
        /// <summary>Iron axe tool.</summary>
        public const string IronAxe = "iron_axe";
        /// <summary>Iron pickaxe tool.</summary>
        public const string IronPickaxe = "iron_pickaxe";
        /// <summary>Stone spear weapon.</summary>
        public const string StoneSpear = "stone_spear";
        /// <summary>Wooden spear weapon.</summary>
        public const string WoodenSpear = "wooden_spear";
        /// <summary>Iron sword weapon.</summary>
        public const string IronSword = "iron_sword";
        /// <summary>Leather armor equipment.</summary>
        public const string LeatherArmor = "leather_armor";
        /// <summary>Iron armor equipment.</summary>
        public const string IronArmor = "iron_armor";
        /// <summary>Herbal medicine consumable.</summary>
        public const string HerbalMedicine = "herbal_medicine";
    }

    /// <summary>One ingredient requirement in a recipe or repair rule.</summary>
    public sealed class ItemRequirement
    {
        /// <summary>Initializes an ingredient requirement.</summary>
        /// <param name="itemId">Item id.</param>
        /// <param name="count">Quantity.</param>
        public ItemRequirement(string itemId, int count)
        {
            ItemId = itemId;
            Count = count;
        }

        /// <summary>Gets item id.</summary>
        public string ItemId { get; }

        /// <summary>Gets required quantity.</summary>
        public int Count { get; }
    }

    /// <summary>Weighted random item drop description.</summary>
    public sealed class ItemDrop
    {
        /// <summary>Gets or sets item id.</summary>
        public string ItemId { get; set; } = string.Empty;

        /// <summary>Gets or sets minimum count.</summary>
        public int MinCount { get; set; } = 1;

        /// <summary>Gets or sets maximum count.</summary>
        public int MaxCount { get; set; } = 1;

        /// <summary>Gets or sets drop chance in (0, 1].</summary>
        public float Chance { get; set; } = 1f;
    }

    /// <summary>Deterministic LCG random source used by world, crafting and loot logic.</summary>
    public struct SurvivalRandom
    {
        /// <summary>
        /// The state
        /// </summary>
        private uint _state;

        /// <summary>Initializes the generator.</summary>
        /// <param name="seed">Seed value.</param>
        public SurvivalRandom(uint seed)
        {
            _state = seed == 0u ? 0x9E3779B9u : seed;
        }

        /// <summary>Returns next 32-bit value.</summary>
        /// <returns>Random value.</returns>
        public uint Next()
        {
            _state = _state * 1664525u + 1013904223u;
            return _state;
        }

        /// <summary>Returns next float in [0, 1).</summary>
        /// <returns>Random float.</returns>
        public float NextFloat()
        {
            return (Next() & 0x00FFFFFFu) / 16777216f;
        }

        /// <summary>Returns integer in [minInclusive, maxExclusive).</summary>
        /// <param name="minInclusive">Inclusive lower bound.</param>
        /// <param name="maxExclusive">Exclusive upper bound.</param>
        /// <returns>Random integer.</returns>
        public int Range(int minInclusive, int maxExclusive)
        {
            if (maxExclusive <= minInclusive)
            {
                return minInclusive;
            }

            return minInclusive + (int) (Next() % (uint) (maxExclusive - minInclusive));
        }

        /// <summary>Returns float in [min, max).</summary>
        /// <param name="min">Minimum.</param>
        /// <param name="max">Maximum.</param>
        /// <returns>Random float.</returns>
        public float Range(float min, float max)
        {
            return min + NextFloat() * (max - min);
        }
    }

    /// <summary>Point of interest marker for minimap and discovery.</summary>
    public sealed class PointOfInterest
    {
        /// <summary>Gets or sets display kind ("RUINS", "CAVE", "WRECK").</summary>
        public string Kind { get; set; } = string.Empty;

        /// <summary>Gets or sets world X.</summary>
        public float X { get; set; }

        /// <summary>Gets or sets world Y.</summary>
        public float Y { get; set; }

        /// <summary>Gets or sets discovery flag.</summary>
        public bool Discovered { get; set; }
    }

    /// <summary>Result of validating a potential structure placement.</summary>
    public readonly struct StructurePlacementResult
    {
        /// <summary>Initializes the result.</summary>
        /// <param name="valid">Validity.</param>
        /// <param name="reason">Reason text.</param>
        /// <param name="x">Snapped world X.</param>
        /// <param name="y">Snapped world Y.</param>
        public StructurePlacementResult(bool valid, string reason, float x, float y)
        {
            Valid = valid;
            Reason = reason ?? string.Empty;
            X = x;
            Y = y;
        }

        /// <summary>Gets whether placement is valid.</summary>
        public bool Valid { get; }

        /// <summary>Gets reason when invalid.</summary>
        public string Reason { get; }

        /// <summary>Gets snapped world X.</summary>
        public float X { get; }

        /// <summary>Gets snapped world Y.</summary>
        public float Y { get; }
    }
}
