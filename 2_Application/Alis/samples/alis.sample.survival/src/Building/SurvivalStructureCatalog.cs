// --------------------------------------------------------------------------
//  File:SurvivalStructureCatalog.cs
//  Alis: WILDERNESS - The Last Survivor - structure catalog definitions
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.Survival
{
    /// <summary>Static definition of one buildable structure.</summary>
    public sealed class StructureDef
    {
        /// <summary>Gets or sets structure kind.</summary>
        public StructureKind Kind { get; set; }

        /// <summary>Gets or sets name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets description.</summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>Gets or sets building recipe id.</summary>
        public string RecipeId { get; set; } = string.Empty;

        /// <summary>Gets or sets whether the structure blocks movement.</summary>
        public bool IsSolid { get; set; }

        /// <summary>Gets or sets whether rotation is meaningful.</summary>
        public bool IsRotatable { get; set; }

        /// <summary>Gets or sets light radius in pixels (0 = no light).</summary>
        public float LightRadius { get; set; }

        /// <summary>Gets or sets station type when interacted with.</summary>
        public StationType Station { get; set; }

        /// <summary>Gets or sets whether the structure is a chest.</summary>
        public bool IsStorage { get; set; }

        /// <summary>Gets or sets storage capacity when chest.</summary>
        public int StorageSlots { get; set; }

        /// <summary>Gets or sets icon/sprite base resource name.</summary>
        public string SpriteResource { get; set; } = string.Empty;
    }

    /// <summary>Catalog of the ten player-buildable structures.</summary>
    public static class StructureCatalog
    {
        /// <summary>
        /// The build
        /// </summary>
        private static readonly Dictionary<StructureKind, StructureDef> Map = Build();

        /// <summary>Gets all structure definitions.</summary>
        public static IReadOnlyDictionary<StructureKind, StructureDef> All => Map;

        /// <summary>Gets structure count.</summary>
        public static int Count => Map.Count;

        /// <summary>Gets a structure definition.</summary>
        /// <param name="kind">Structure kind.</param>
        /// <returns>Definition.</returns>
        public static StructureDef Get(StructureKind kind)
        {
            return Map[kind];
        }

        /// <summary>Gets all structure kinds in display order.</summary>
        /// <returns>Array of structure kinds.</returns>
        public static StructureKind[] Order { get; } =
        {
            StructureKind.Campfire, StructureKind.WoodenWall, StructureKind.WoodenFloor, StructureKind.WoodenDoor,
            StructureKind.WoodenChest, StructureKind.Workbench, StructureKind.Furnace, StructureKind.Bed,
            StructureKind.SpikeTrap, StructureKind.Torch
        };

        /// <summary>
        /// Builds
        /// </summary>
        /// <returns>The map</returns>
        private static Dictionary<StructureKind, StructureDef> Build()
        {
            StructureDef[] defs =
            {
                new StructureDef
                {
                    Kind = StructureKind.Campfire, Name = "CAMPFIRE",
                    Description = "Cooks food and lights the night. Rain can extinguish it.",
                    RecipeId = "campfire", IsSolid = true, LightRadius = 92f, Station = StationType.Campfire,
                    SpriteResource = "Structures/campfire.bmp"
                },
                new StructureDef
                {
                    Kind = StructureKind.WoodenWall, Name = "WOODEN WALL",
                    Description = "Solid defensive wall blocking creatures.",
                    RecipeId = "wooden_wall", IsSolid = true, IsRotatable = true,
                    SpriteResource = "Structures/wooden_wall.bmp"
                },
                new StructureDef
                {
                    Kind = StructureKind.WoodenFloor, Name = "WOODEN FLOOR",
                    Description = "Walkable wooden floor for your base.",
                    RecipeId = "wooden_floor", IsSolid = false, IsRotatable = true,
                    SpriteResource = "Structures/wooden_floor.bmp"
                },
                new StructureDef
                {
                    Kind = StructureKind.WoodenDoor, Name = "WOODEN DOOR",
                    Description = "Interactive door. Press E to open or close it.",
                    RecipeId = "wooden_door_recipe", IsSolid = true, IsRotatable = true,
                    SpriteResource = "Structures/wooden_door.bmp"
                },
                new StructureDef
                {
                    Kind = StructureKind.WoodenChest, Name = "WOODEN CHEST",
                    Description = "Stores up to 16 item stacks safely.",
                    RecipeId = "wooden_chest", IsSolid = true, IsStorage = true,
                    StorageSlots = SurvivalConfig.ChestSlots, SpriteResource = "Structures/wooden_chest.bmp"
                },
                new StructureDef
                {
                    Kind = StructureKind.Workbench, Name = "WORKBENCH",
                    Description = "Enables advanced crafting while standing nearby.",
                    RecipeId = "workbench", IsSolid = true, Station = StationType.Workbench,
                    SpriteResource = "Structures/workbench.bmp"
                },
                new StructureDef
                {
                    Kind = StructureKind.Furnace, Name = "FURNACE",
                    Description = "Smelts iron ore and coal into iron ingots over time.",
                    RecipeId = "furnace", IsSolid = true, Station = StationType.Furnace,
                    SpriteResource = "Structures/furnace.bmp"
                },
                new StructureDef
                {
                    Kind = StructureKind.Bed, Name = "BED",
                    Description = "Sets respawn point and sleeps through the night.",
                    RecipeId = "bed", IsSolid = true, IsRotatable = true,
                    SpriteResource = "Structures/bed.bmp"
                },
                new StructureDef
                {
                    Kind = StructureKind.SpikeTrap, Name = "SPIKE TRAP",
                    Description = "Damages enemies stepping on the spikes.",
                    RecipeId = "spike_trap", IsSolid = false,
                    SpriteResource = "Structures/spike_trap.bmp"
                },
                new StructureDef
                {
                    Kind = StructureKind.Torch, Name = "TORCH",
                    Description = "A warm standing light for the night.",
                    RecipeId = "torch", IsSolid = true, LightRadius = 62f,
                    SpriteResource = "Structures/torch.bmp"
                }
            };
            Dictionary<StructureKind, StructureDef> map = new Dictionary<StructureKind, StructureDef>();
            for (int i = 0; i < defs.Length; i++)
            {
                map[defs[i].Kind] = defs[i];
            }

            return map;
        }
    }
}
