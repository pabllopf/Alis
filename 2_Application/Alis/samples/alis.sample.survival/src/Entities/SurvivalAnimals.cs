// --------------------------------------------------------------------------
//  File:SurvivalAnimals.cs
//  Alis: WILDERNESS - The Last Survivor - wild animal definitions and entities
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.Survival
{
    /// <summary>Static definition of one wild animal archetype.</summary>
    public sealed class AnimalDef
    {
        /// <summary>Gets or sets animal kind.</summary>
        public AnimalKind Kind { get; set; }

        /// <summary>Gets or sets display name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets maximum health.</summary>
        public float MaxHealth { get; set; }

        /// <summary>Gets or sets movement speed.</summary>
        public float Speed { get; set; }

        /// <summary>Gets or sets collision radius.</summary>
        public float Radius { get; set; }

        /// <summary>Gets or sets player detection radius.</summary>
        public float DetectRadius { get; set; }

        /// <summary>Gets or sets attack damage.</summary>
        public float Damage { get; set; }

        /// <summary>Gets or sets melee attack reach.</summary>
        public float AttackRange { get; set; }

        /// <summary>Gets or sets attack cooldown seconds.</summary>
        public float AttackCooldown { get; set; } = 1.0f;

        /// <summary>Gets or sets whether the animal hunts the player.</summary>
        public bool IsPredator { get; set; }

        /// <summary>Gets or sets whether the animal lives in water.</summary>
        public bool IsAquatic { get; set; }

        /// <summary>Gets or sets loot drops.</summary>
        public ItemDrop[] Drops { get; set; } = Array.Empty<ItemDrop>();

        /// <summary>Gets or sets sprite sheet resource.</summary>
        public string SpriteResource { get; set; } = string.Empty;

        /// <summary>Gets or sets frame width.</summary>
        public int FrameWidth { get; set; } = 16;

        /// <summary>Gets or sets frame height.</summary>
        public int FrameHeight { get; set; } = 16;

        /// <summary>Gets or sets on-screen draw size.</summary>
        public float DrawSize { get; set; } = 18f;
    }

    /// <summary>Catalog of rabbit, deer, wolf, boar and fish.</summary>
    public static class AnimalCatalog
    {
        /// <summary>
        /// The build
        /// </summary>
        private static readonly Dictionary<AnimalKind, AnimalDef> Map = Build();

        /// <summary>Gets all definitions.</summary>
        public static IReadOnlyDictionary<AnimalKind, AnimalDef> All => Map;

        /// <summary>Gets a definition by kind.</summary>
        /// <param name="kind">Animal kind.</param>
        /// <returns>Definition.</returns>
        public static AnimalDef Get(AnimalKind kind)
        {
            return Map[kind];
        }

        /// <summary>
        /// Builds
        /// </summary>
        /// <returns>The map</returns>
        private static Dictionary<AnimalKind, AnimalDef> Build()
        {
            AnimalDef[] defs =
            {
                new AnimalDef
                {
                    Kind = AnimalKind.Rabbit, Name = "RABBIT", MaxHealth = 18f, Speed = 58f, Radius = 4f,
                    DetectRadius = 58f, Damage = 0f, AttackRange = 0f, IsPredator = false,
                    Drops = new[]
                    {
                        new ItemDrop { ItemId = ItemIds.RawMeat, MinCount = 1, MaxCount = 1 },
                        new ItemDrop { ItemId = ItemIds.Leather, MinCount = 1, MaxCount = 1, Chance = 0.6f },
                        new ItemDrop { ItemId = ItemIds.Bone, MinCount = 1, MaxCount = 1, Chance = 0.25f }
                    },
                    SpriteResource = "Animals/rabbit.bmp", FrameWidth = 16, FrameHeight = 16, DrawSize = 17f
                },
                new AnimalDef
                {
                    Kind = AnimalKind.Deer, Name = "DEER", MaxHealth = 42f, Speed = 64f, Radius = 6f,
                    DetectRadius = 72f, Damage = 0f, AttackRange = 0f, IsPredator = false,
                    Drops = new[]
                    {
                        new ItemDrop { ItemId = ItemIds.RawMeat, MinCount = 2, MaxCount = 2 },
                        new ItemDrop { ItemId = ItemIds.Leather, MinCount = 1, MaxCount = 1 },
                        new ItemDrop { ItemId = ItemIds.Bone, MinCount = 1, MaxCount = 1, Chance = 0.5f }
                    },
                    SpriteResource = "Animals/deer.bmp", FrameWidth = 20, FrameHeight = 20, DrawSize = 24f
                },
                new AnimalDef
                {
                    Kind = AnimalKind.Wolf, Name = "WOLF", MaxHealth = 46f, Speed = 78f, Radius = 6f,
                    DetectRadius = 105f, Damage = 8f, AttackRange = 18f, AttackCooldown = 0.9f,
                    IsPredator = true,
                    Drops = new[]
                    {
                        new ItemDrop { ItemId = ItemIds.RawMeat, MinCount = 1, MaxCount = 1 },
                        new ItemDrop { ItemId = ItemIds.Leather, MinCount = 1, MaxCount = 1 },
                        new ItemDrop { ItemId = ItemIds.Bone, MinCount = 1, MaxCount = 1 }
                    },
                    SpriteResource = "Animals/wolf.bmp", FrameWidth = 20, FrameHeight = 18, DrawSize = 23f
                },
                new AnimalDef
                {
                    Kind = AnimalKind.Boar, Name = "BOAR", MaxHealth = 95f, Speed = 56f, Radius = 8f,
                    DetectRadius = 84f, Damage = 12f, AttackRange = 20f, AttackCooldown = 1.2f,
                    IsPredator = true,
                    Drops = new[]
                    {
                        new ItemDrop { ItemId = ItemIds.RawMeat, MinCount = 3, MaxCount = 3 },
                        new ItemDrop { ItemId = ItemIds.Leather, MinCount = 2, MaxCount = 2 },
                        new ItemDrop { ItemId = ItemIds.Bone, MinCount = 1, MaxCount = 1 }
                    },
                    SpriteResource = "Animals/boar.bmp", FrameWidth = 22, FrameHeight = 18, DrawSize = 26f
                },
                new AnimalDef
                {
                    Kind = AnimalKind.Fish, Name = "FISH", MaxHealth = 6f, Speed = 26f, Radius = 3f,
                    DetectRadius = 34f, Damage = 0f, AttackRange = 0f, IsPredator = false, IsAquatic = true,
                    Drops = new[]
                    {
                        new ItemDrop { ItemId = ItemIds.RawFish, MinCount = 1, MaxCount = 1 }
                    },
                    SpriteResource = "Animals/fish.bmp", FrameWidth = 14, FrameHeight = 10, DrawSize = 14f
                }
            };
            Dictionary<AnimalKind, AnimalDef> map = new Dictionary<AnimalKind, AnimalDef>();
            for (int i = 0; i < defs.Length; i++)
            {
                map[defs[i].Kind] = defs[i];
            }

            return map;
        }
    }

    /// <summary>Runtime wild animal with AI state, health, loot and chunk ownership.</summary>
    public sealed class AnimalEntity
    {
        /// <summary>Gets or sets unique runtime id.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets animal kind.</summary>
        public AnimalKind Kind { get; set; }

        /// <summary>Gets or sets world X.</summary>
        public float X { get; set; }

        /// <summary>Gets or sets world Y.</summary>
        public float Y { get; set; }

        /// <summary>Gets or sets home world X.</summary>
        public float HomeX { get; set; }

        /// <summary>Gets or sets home world Y.</summary>
        public float HomeY { get; set; }

        /// <summary>Gets or sets facing direction.</summary>
        public FacingDirection Facing { get; set; }

        /// <summary>Gets or sets AI state.</summary>
        public AnimalState State { get; set; } = AnimalState.Idle;

        /// <summary>Gets or sets current health.</summary>
        public float Health { get; set; }

        /// <summary>Gets or sets maximum health.</summary>
        public float MaxHealth { get; set; }

        /// <summary>Gets or sets AI state timer.</summary>
        public float StateTimer { get; set; }

        /// <summary>Gets or sets attack cooldown remaining.</summary>
        public float AttackCooldown { get; set; }

        /// <summary>Gets or sets attack charge timer.</summary>
        public float AttackTimer { get; set; }

        /// <summary>Gets or sets whether current attack already dealt damage.</summary>
        public bool AttackApplied { get; set; }

        /// <summary>Gets or sets knockback velocity X.</summary>
        public float KnockbackX { get; set; }

        /// <summary>Gets or sets knockback velocity Y.</summary>
        public float KnockbackY { get; set; }

        /// <summary>Gets or sets hit flash timer.</summary>
        public float HitFlashTimer { get; set; }

        /// <summary>Gets or sets hurt stun timer.</summary>
        public float HurtTimer { get; set; }

        /// <summary>Gets or sets animation clock.</summary>
        public float AnimationTime { get; set; }

        /// <summary>Gets or sets wander target X.</summary>
        public float TargetX { get; set; }

        /// <summary>Gets or sets wander target Y.</summary>
        public float TargetY { get; set; }

        /// <summary>Gets or sets aggro flag (animal was attacked).</summary>
        public bool Provoked { get; set; }

        /// <summary>Gets or sets chunk X.</summary>
        public int ChunkX { get; set; }

        /// <summary>Gets or sets chunk Y.</summary>
        public int ChunkY { get; set; }

        /// <summary>Gets or sets whether the animal belongs to an active chunk.</summary>
        public bool Active { get; set; }

        /// <summary>Gets or sets whether loot has been dropped.</summary>
        public bool DroppedLoot { get; set; }

        /// <summary>Gets the definition.</summary>
        public AnimalDef Def => AnimalCatalog.Get(Kind);

        /// <summary>Gets whether the animal is alive.</summary>
        public bool IsAlive => Health > 0f && State != AnimalState.Dead;
    }
}
