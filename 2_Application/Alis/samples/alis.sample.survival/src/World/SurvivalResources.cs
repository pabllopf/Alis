// --------------------------------------------------------------------------
//  File:SurvivalResources.cs
//  Alis: WILDERNESS - The Last Survivor - resource definitions and node entities
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.Survival
{
    /// <summary>Static definition of a harvestable resource or landmark.</summary>
    public sealed class ResourceDef
    {
        /// <summary>Gets or sets resource kind.</summary>
        public ResourceKind Kind { get; set; }

        /// <summary>Gets or sets display name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets required tool.</summary>
        public ToolRequirement Tool { get; set; }

        /// <summary>Gets or sets whether bare hands can gather this resource.</summary>
        public bool AllowsHands { get; set; } = true;

        /// <summary>Gets or sets base gather time per yield in seconds at efficiency 1.</summary>
        public float BaseGatherSeconds { get; set; } = 1.2f;

        /// <summary>Gets or sets maximum yield cycles.</summary>
        public int MaxYields { get; set; } = 1;

        /// <summary>Gets or sets drops per yield cycle.</summary>
        public ItemDrop[] Drops { get; set; } = Array.Empty<ItemDrop>();

        /// <summary>Gets or sets regeneration time in seconds (0 = never regrows).</summary>
        public float RespawnSeconds { get; set; }

        /// <summary>Gets or sets whether the node blocks movement while present.</summary>
        public bool IsSolid { get; set; } = true;

        /// <summary>Gets or sets collision radius.</summary>
        public float CollisionRadius { get; set; } = 6f;

        /// <summary>Gets or sets intact sprite resource.</summary>
        public string SpriteResource { get; set; } = string.Empty;

        /// <summary>Gets or sets depleted sprite resource.</summary>
        public string DepletedResource { get; set; } = string.Empty;

        /// <summary>Gets or sets draw width in pixels.</summary>
        public float DrawWidth { get; set; } = 20f;

        /// <summary>Gets or sets draw height in pixels.</summary>
        public float DrawHeight { get; set; } = 22f;

        /// <summary>Gets or sets interaction verb.</summary>
        public string Verb { get; set; } = "GATHER";

        /// <summary>Gets or sets player animation used to harvest.</summary>
        public PlayerAnimState AnimState { get; set; } = PlayerAnimState.Gather;

        /// <summary>Gets or sets whether the node can be harvested at all.</summary>
        public bool IsHarvestable { get; set; } = true;
    }

    /// <summary>Catalog of all resource and landmark kinds.</summary>
    public static class ResourceCatalog
    {
        /// <summary>
        /// The build
        /// </summary>
        private static readonly Dictionary<ResourceKind, ResourceDef> Map = Build();

        /// <summary>Gets all definitions.</summary>
        public static IReadOnlyDictionary<ResourceKind, ResourceDef> All => Map;

        /// <summary>Gets a definition by kind.</summary>
        /// <param name="kind">Resource kind.</param>
        /// <returns>Definition.</returns>
        public static ResourceDef Get(ResourceKind kind)
        {
            return Map[kind];
        }

        /// <summary>
        /// Builds
        /// </summary>
        /// <returns>The map</returns>
        private static Dictionary<ResourceKind, ResourceDef> Build()
        {
            Dictionary<ResourceKind, ResourceDef> map = new Dictionary<ResourceKind, ResourceDef>();
            Add(map, new ResourceDef
            {
                Kind = ResourceKind.Tree, Name = "TREE", Tool = ToolRequirement.Axe, AllowsHands = false,
                BaseGatherSeconds = 2.1f, MaxYields = 3, RespawnSeconds = 180f, CollisionRadius = 7f,
                SpriteResource = "Resources/tree.bmp", DepletedResource = "Resources/tree_depleted.bmp",
                DrawWidth = 26f, DrawHeight = 30f, Verb = "CHOP", AnimState = PlayerAnimState.Chop,
                Drops = new[] { new ItemDrop { ItemId = ItemIds.Wood, MinCount = 2, MaxCount = 2 } }
            });
            Add(map, new ResourceDef
            {
                Kind = ResourceKind.PineTree, Name = "PINE", Tool = ToolRequirement.Axe, AllowsHands = false,
                BaseGatherSeconds = 2.4f, MaxYields = 3, RespawnSeconds = 200f, CollisionRadius = 7f,
                SpriteResource = "Resources/pine_tree.bmp", DepletedResource = "Resources/pine_tree_depleted.bmp",
                DrawWidth = 24f, DrawHeight = 32f, Verb = "CHOP", AnimState = PlayerAnimState.Chop,
                Drops = new[] { new ItemDrop { ItemId = ItemIds.Wood, MinCount = 2, MaxCount = 3 } }
            });
            Add(map, new ResourceDef
            {
                Kind = ResourceKind.PalmTree, Name = "PALM TREE", Tool = ToolRequirement.Axe, AllowsHands = false,
                BaseGatherSeconds = 2.2f, MaxYields = 2, RespawnSeconds = 210f, CollisionRadius = 6f,
                SpriteResource = "Resources/palm_tree.bmp", DepletedResource = "Resources/palm_tree_depleted.bmp",
                DrawWidth = 26f, DrawHeight = 34f, Verb = "CHOP", AnimState = PlayerAnimState.Chop,
                Drops = new[]
                {
                    new ItemDrop { ItemId = ItemIds.Wood, MinCount = 2, MaxCount = 2 },
                    new ItemDrop { ItemId = ItemIds.Fiber, MinCount = 1, MaxCount = 1, Chance = 0.5f }
                }
            });
            Add(map, new ResourceDef
            {
                Kind = ResourceKind.DeadTree, Name = "DEAD TREE", Tool = ToolRequirement.Axe, AllowsHands = false,
                BaseGatherSeconds = 2.0f, MaxYields = 2, RespawnSeconds = 240f, CollisionRadius = 6f,
                SpriteResource = "Resources/dead_tree.bmp", DepletedResource = "Resources/dead_tree_depleted.bmp",
                DrawWidth = 22f, DrawHeight = 30f, Verb = "CHOP", AnimState = PlayerAnimState.Chop,
                Drops = new[]
                {
                    new ItemDrop { ItemId = ItemIds.Wood, MinCount = 2, MaxCount = 2 },
                    new ItemDrop { ItemId = ItemIds.Coal, MinCount = 1, MaxCount = 1, Chance = 0.2f }
                }
            });
            Add(map, new ResourceDef
            {
                Kind = ResourceKind.AppleTree, Name = "APPLE TREE", Tool = ToolRequirement.Axe, AllowsHands = false,
                BaseGatherSeconds = 2.0f, MaxYields = 3, RespawnSeconds = 170f, CollisionRadius = 7f,
                SpriteResource = "Resources/apple_tree.bmp", DepletedResource = "Resources/apple_tree_depleted.bmp",
                DrawWidth = 26f, DrawHeight = 30f, Verb = "CHOP", AnimState = PlayerAnimState.Chop,
                Drops = new[]
                {
                    new ItemDrop { ItemId = ItemIds.Apple, MinCount = 1, MaxCount = 2 },
                    new ItemDrop { ItemId = ItemIds.Wood, MinCount = 1, MaxCount = 1 }
                }
            });
            Add(map, new ResourceDef
            {
                Kind = ResourceKind.Rock, Name = "ROCK", Tool = ToolRequirement.Pickaxe, AllowsHands = false,
                BaseGatherSeconds = 1.9f, MaxYields = 3, RespawnSeconds = 240f, CollisionRadius = 7f,
                SpriteResource = "Resources/rock.bmp", DepletedResource = "Resources/rock_depleted.bmp",
                DrawWidth = 20f, DrawHeight = 18f, Verb = "MINE", AnimState = PlayerAnimState.Mine,
                Drops = new[] { new ItemDrop { ItemId = ItemIds.Stone, MinCount = 2, MaxCount = 2 } }
            });
            Add(map, new ResourceDef
            {
                Kind = ResourceKind.IronVein, Name = "IRON VEIN", Tool = ToolRequirement.Pickaxe, AllowsHands = false,
                BaseGatherSeconds = 2.6f, MaxYields = 3, RespawnSeconds = 320f, CollisionRadius = 7f,
                SpriteResource = "Resources/iron_vein.bmp", DepletedResource = "Resources/iron_vein_depleted.bmp",
                DrawWidth = 21f, DrawHeight = 19f, Verb = "MINE", AnimState = PlayerAnimState.Mine,
                Drops = new[] { new ItemDrop { ItemId = ItemIds.IronOre, MinCount = 2, MaxCount = 2 } }
            });
            Add(map, new ResourceDef
            {
                Kind = ResourceKind.CoalVein, Name = "COAL VEIN", Tool = ToolRequirement.Pickaxe, AllowsHands = false,
                BaseGatherSeconds = 2.4f, MaxYields = 3, RespawnSeconds = 300f, CollisionRadius = 7f,
                SpriteResource = "Resources/coal_vein.bmp", DepletedResource = "Resources/coal_vein_depleted.bmp",
                DrawWidth = 21f, DrawHeight = 19f, Verb = "MINE", AnimState = PlayerAnimState.Mine,
                Drops = new[] { new ItemDrop { ItemId = ItemIds.Coal, MinCount = 2, MaxCount = 2 } }
            });
            Add(map, new ResourceDef
            {
                Kind = ResourceKind.CrystalCluster, Name = "CRYSTAL CLUSTER", Tool = ToolRequirement.Pickaxe,
                AllowsHands = false, BaseGatherSeconds = 3.0f, MaxYields = 2, RespawnSeconds = 380f,
                CollisionRadius = 6f, SpriteResource = "Resources/crystal_cluster.bmp",
                DepletedResource = "Resources/crystal_cluster_depleted.bmp", DrawWidth = 20f, DrawHeight = 22f,
                Verb = "MINE", AnimState = PlayerAnimState.Mine,
                Drops = new[] { new ItemDrop { ItemId = ItemIds.Crystal, MinCount = 1, MaxCount = 1 } }
            });
            Add(map, new ResourceDef
            {
                Kind = ResourceKind.FiberPlant, Name = "FIBER PLANT", Tool = ToolRequirement.None, AllowsHands = true,
                BaseGatherSeconds = 0.9f, MaxYields = 2, RespawnSeconds = 90f, CollisionRadius = 3f, IsSolid = false,
                SpriteResource = "Resources/fiber_plant.bmp", DepletedResource = "Resources/fiber_plant_depleted.bmp",
                DrawWidth = 16f, DrawHeight = 16f, Verb = "GATHER", AnimState = PlayerAnimState.Gather,
                Drops = new[] { new ItemDrop { ItemId = ItemIds.Fiber, MinCount = 2, MaxCount = 2 } }
            });
            Add(map, new ResourceDef
            {
                Kind = ResourceKind.BerryBush, Name = "BERRY BUSH", Tool = ToolRequirement.None, AllowsHands = true,
                BaseGatherSeconds = 1.0f, MaxYields = 2, RespawnSeconds = 120f, CollisionRadius = 5f, IsSolid = false,
                SpriteResource = "Resources/berry_bush.bmp", DepletedResource = "Resources/berry_bush_depleted.bmp",
                DrawWidth = 18f, DrawHeight = 16f, Verb = "GATHER", AnimState = PlayerAnimState.Gather,
                Drops = new[] { new ItemDrop { ItemId = ItemIds.Berry, MinCount = 2, MaxCount = 2 } }
            });
            Add(map, new ResourceDef
            {
                Kind = ResourceKind.HerbPlant, Name = "HERB", Tool = ToolRequirement.None, AllowsHands = true,
                BaseGatherSeconds = 1.1f, MaxYields = 2, RespawnSeconds = 130f, CollisionRadius = 3f, IsSolid = false,
                SpriteResource = "Resources/herb_plant.bmp", DepletedResource = "Resources/herb_plant_depleted.bmp",
                DrawWidth = 16f, DrawHeight = 16f, Verb = "GATHER", AnimState = PlayerAnimState.Gather,
                Drops = new[] { new ItemDrop { ItemId = ItemIds.Herb, MinCount = 2, MaxCount = 2 } }
            });
            Add(map, new ResourceDef
            {
                Kind = ResourceKind.Mushroom, Name = "MUSHROOM", Tool = ToolRequirement.None, AllowsHands = true,
                BaseGatherSeconds = 0.8f, MaxYields = 2, RespawnSeconds = 100f, CollisionRadius = 3f, IsSolid = false,
                SpriteResource = "Resources/mushroom.bmp", DepletedResource = "Resources/mushroom_depleted.bmp",
                DrawWidth = 16f, DrawHeight = 14f, Verb = "GATHER", AnimState = PlayerAnimState.Gather,
                Drops = new[] { new ItemDrop { ItemId = ItemIds.Mushroom, MinCount = 2, MaxCount = 2 } }
            });
            Add(map, new ResourceDef
            {
                Kind = ResourceKind.Shell, Name = "SEASHELL", Tool = ToolRequirement.None, AllowsHands = true,
                BaseGatherSeconds = 0.6f, MaxYields = 1, RespawnSeconds = 150f, CollisionRadius = 2f, IsSolid = false,
                SpriteResource = "Resources/shell.bmp", DepletedResource = "Resources/shell_depleted.bmp",
                DrawWidth = 12f, DrawHeight = 10f, Verb = "PICK UP", AnimState = PlayerAnimState.PickUp,
                Drops = new[] { new ItemDrop { ItemId = ItemIds.Shell, MinCount = 1, MaxCount = 1 } }
            });
            Add(map, new ResourceDef
            {
                Kind = ResourceKind.TreasureChest, Name = "RUIN CHEST", Tool = ToolRequirement.None, AllowsHands = true,
                BaseGatherSeconds = 1.2f, MaxYields = 1, RespawnSeconds = 0f, CollisionRadius = 6f,
                SpriteResource = "Resources/treasure_chest.bmp",
                DepletedResource = "Resources/treasure_chest_depleted.bmp", DrawWidth = 20f, DrawHeight = 18f,
                Verb = "OPEN", AnimState = PlayerAnimState.Gather,
                Drops = new[]
                {
                    new ItemDrop { ItemId = ItemIds.Crystal, MinCount = 1, MaxCount = 1 },
                    new ItemDrop { ItemId = ItemIds.Rope, MinCount = 1, MaxCount = 1 },
                    new ItemDrop { ItemId = ItemIds.IronOre, MinCount = 2, MaxCount = 2 },
                    new ItemDrop { ItemId = ItemIds.Coal, MinCount = 1, MaxCount = 2 }
                }
            });
            Add(map, new ResourceDef
            {
                Kind = ResourceKind.Shipwreck, Name = "SHIPWRECK", Tool = ToolRequirement.None, AllowsHands = true,
                BaseGatherSeconds = 1.8f, MaxYields = 2, RespawnSeconds = 0f, CollisionRadius = 8f,
                SpriteResource = "Resources/shipwreck.bmp", DepletedResource = "Resources/shipwreck_depleted.bmp",
                DrawWidth = 30f, DrawHeight = 22f, Verb = "SALVAGE", AnimState = PlayerAnimState.Gather,
                Drops = new[]
                {
                    new ItemDrop { ItemId = ItemIds.Wood, MinCount = 2, MaxCount = 2 },
                    new ItemDrop { ItemId = ItemIds.Rope, MinCount = 1, MaxCount = 1, Chance = 0.7f },
                    new ItemDrop { ItemId = ItemIds.IronOre, MinCount = 1, MaxCount = 1, Chance = 0.4f }
                }
            });
            Add(map, new ResourceDef
            {
                Kind = ResourceKind.CaveEntrance, Name = "CAVE", Tool = ToolRequirement.None, AllowsHands = false,
                BaseGatherSeconds = 0f, MaxYields = 0, RespawnSeconds = 0f, CollisionRadius = 7f, IsSolid = true,
                SpriteResource = "Resources/cave_entrance.bmp", DepletedResource = string.Empty,
                DrawWidth = 28f, DrawHeight = 26f, Verb = "CAVE", AnimState = PlayerAnimState.Idle,
                IsHarvestable = false, Drops = Array.Empty<ItemDrop>()
            });
            return map;
        }

        /// <summary>
        /// Adds the map
        /// </summary>
        /// <param name="map">The map</param>
        /// <param name="def">The def</param>
        private static void Add(Dictionary<ResourceKind, ResourceDef> map, ResourceDef def)
        {
            map[def.Kind] = def;
        }
    }

    /// <summary>Runtime state of one resource or landmark node in a world chunk.</summary>
    public sealed class ResourceNode
    {
        /// <summary>Gets or sets globally stable node id.</summary>
        public string Id { get; set; } = string.Empty;

        /// <summary>Gets or sets resource kind.</summary>
        public ResourceKind Kind { get; set; }

        /// <summary>Gets or sets world X.</summary>
        public float X { get; set; }

        /// <summary>Gets or sets world Y.</summary>
        public float Y { get; set; }

        /// <summary>Gets or sets remaining yield cycles.</summary>
        public int YieldsRemaining { get; set; }

        /// <summary>Gets or sets maximum yield cycles.</summary>
        public int MaxYields { get; set; }

        /// <summary>Gets or sets remaining respawn timer seconds.</summary>
        public float RespawnTimer { get; set; }

        /// <summary>Gets or sets hit shake timer.</summary>
        public float ShakeTimer { get; set; }

        /// <summary>Gets or sets hit flash timer.</summary>
        public float HitFlashTimer { get; set; }

        /// <summary>Gets or sets chunk X.</summary>
        public int ChunkX { get; set; }

        /// <summary>Gets or sets chunk Y.</summary>
        public int ChunkY { get; set; }

        /// <summary>Gets or sets deterministic visual variant.</summary>
        public int Variant { get; set; }

        /// <summary>Gets or sets whether the node is in an active chunk.</summary>
        public bool Active { get; set; }

        /// <summary>Gets the resource definition.</summary>
        public ResourceDef Def => ResourceCatalog.Get(Kind);

        /// <summary>Gets whether the node is depleted.</summary>
        public bool IsDepleted => YieldsRemaining <= 0;

        /// <summary>Gets whether the node can currently be gathered/opened.</summary>
        public bool IsAvailable => Def.IsHarvestable && YieldsRemaining > 0;

        /// <summary>Gets whether the node currently blocks movement.</summary>
        public bool IsSolidNow => Def.IsSolid && !IsDepleted;
    }
}
