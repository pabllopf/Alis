// --------------------------------------------------------------------------
//  File:SurvivalEnemies.cs
//  Alis: WILDERNESS - The Last Survivor - hostile creature definitions and entities
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.Sample.Survival
{
    /// <summary>Static definition of one hostile creature archetype.</summary>
    public sealed class EnemyDef
    {
        /// <summary>Gets or sets enemy kind.</summary>
        public EnemyKind Kind { get; set; }

        /// <summary>Gets or sets display name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets maximum health.</summary>
        public float MaxHealth { get; set; }

        /// <summary>Gets or sets move speed.</summary>
        public float Speed { get; set; }

        /// <summary>Gets or sets attack damage.</summary>
        public float Damage { get; set; }

        /// <summary>Gets or sets collision radius.</summary>
        public float Radius { get; set; }

        /// <summary>Gets or sets base detection radius.</summary>
        public float DetectRadius { get; set; }

        /// <summary>Gets or sets melee attack reach.</summary>
        public float AttackRange { get; set; }

        /// <summary>Gets or sets attack cooldown seconds.</summary>
        public float AttackCooldown { get; set; } = 1.1f;

        /// <summary>Gets or sets attack windup seconds.</summary>
        public float AttackWindup { get; set; } = 0.32f;

        /// <summary>Gets or sets physical damage reduction in [0, 1].</summary>
        public float Armor { get; set; }

        /// <summary>Gets or sets whether the creature burns and retreats at dawn.</summary>
        public bool IsNightCreature { get; set; }

        /// <summary>Gets or sets whether it can spawn near cave entrances.</summary>
        public bool IsCaveCreature { get; set; }

        /// <summary>Gets or sets loot drops.</summary>
        public ItemDrop[] Drops { get; set; } = Array.Empty<ItemDrop>();

        /// <summary>Gets or sets sprite sheet resource.</summary>
        public string SpriteResource { get; set; } = string.Empty;

        /// <summary>Gets or sets frame width.</summary>
        public int FrameWidth { get; set; } = 20;

        /// <summary>Gets or sets frame height.</summary>
        public int FrameHeight { get; set; } = 20;

        /// <summary>Gets or sets on-screen draw size.</summary>
        public float DrawSize { get; set; } = 24f;
    }

    /// <summary>Catalog of Shadow Slime, Forest Goblin, Night Wolf, Dark Knight and Cave Monster.</summary>
    public static class EnemyCatalog
    {
        /// <summary>
        /// The build
        /// </summary>
        private static readonly Dictionary<EnemyKind, EnemyDef> Map = Build();

        /// <summary>Gets all definitions.</summary>
        public static IReadOnlyDictionary<EnemyKind, EnemyDef> All => Map;

        /// <summary>Gets definition by kind.</summary>
        /// <param name="kind">Enemy kind.</param>
        /// <returns>Definition.</returns>
        public static EnemyDef Get(EnemyKind kind)
        {
            return Map[kind];
        }

        /// <summary>
        /// Builds
        /// </summary>
        /// <returns>The map</returns>
        private static Dictionary<EnemyKind, EnemyDef> Build()
        {
            EnemyDef[] defs =
            {
                new EnemyDef
                {
                    Kind = EnemyKind.ShadowSlime, Name = "SHADOW SLIME", MaxHealth = 28f, Speed = 48f, Damage = 5f,
                    Radius = 6f, DetectRadius = 112f, AttackRange = 18f, AttackCooldown = 1.1f, AttackWindup = 0.28f,
                    Armor = 0f, IsNightCreature = true,
                    Drops = new[]
                    {
                        new ItemDrop { ItemId = ItemIds.Bone, MinCount = 1, MaxCount = 1, Chance = 0.3f },
                        new ItemDrop { ItemId = ItemIds.Crystal, MinCount = 1, MaxCount = 1, Chance = 0.06f }
                    },
                    SpriteResource = "Enemies/shadow_slime.bmp", FrameWidth = 16, FrameHeight = 16, DrawSize = 17f
                },
                new EnemyDef
                {
                    Kind = EnemyKind.ForestGoblin, Name = "FOREST GOBLIN", MaxHealth = 55f, Speed = 56f, Damage = 8f,
                    Radius = 7f, DetectRadius = 130f, AttackRange = 20f, AttackCooldown = 1.0f, AttackWindup = 0.34f,
                    Armor = 0.05f, IsNightCreature = false,
                    Drops = new[]
                    {
                        new ItemDrop { ItemId = ItemIds.Bone, MinCount = 1, MaxCount = 1 },
                        new ItemDrop { ItemId = ItemIds.Fiber, MinCount = 1, MaxCount = 2, Chance = 0.7f },
                        new ItemDrop { ItemId = ItemIds.Stone, MinCount = 1, MaxCount = 1, Chance = 0.4f }
                    },
                    SpriteResource = "Enemies/forest_goblin.bmp", FrameWidth = 16, FrameHeight = 20, DrawSize = 22f
                },
                new EnemyDef
                {
                    Kind = EnemyKind.NightWolf, Name = "NIGHT WOLF", MaxHealth = 40f, Speed = 88f, Damage = 9f,
                    Radius = 6f, DetectRadius = 158f, AttackRange = 18f, AttackCooldown = 0.75f, AttackWindup = 0.22f,
                    Armor = 0f, IsNightCreature = true,
                    Drops = new[]
                    {
                        new ItemDrop { ItemId = ItemIds.Leather, MinCount = 1, MaxCount = 1 },
                        new ItemDrop { ItemId = ItemIds.RawMeat, MinCount = 1, MaxCount = 1 },
                        new ItemDrop { ItemId = ItemIds.Bone, MinCount = 1, MaxCount = 1, Chance = 0.6f }
                    },
                    SpriteResource = "Enemies/night_wolf.bmp", FrameWidth = 20, FrameHeight = 18, DrawSize = 24f
                },
                new EnemyDef
                {
                    Kind = EnemyKind.DarkKnight, Name = "DARK KNIGHT", MaxHealth = 150f, Speed = 38f, Damage = 18f,
                    Radius = 8f, DetectRadius = 140f, AttackRange = 22f, AttackCooldown = 1.4f, AttackWindup = 0.5f,
                    Armor = 0.35f, IsNightCreature = false,
                    Drops = new[]
                    {
                        new ItemDrop { ItemId = ItemIds.IronOre, MinCount = 2, MaxCount = 2 },
                        new ItemDrop { ItemId = ItemIds.Bone, MinCount = 1, MaxCount = 1 },
                        new ItemDrop { ItemId = ItemIds.IronIngot, MinCount = 1, MaxCount = 1, Chance = 0.15f }
                    },
                    SpriteResource = "Enemies/dark_knight.bmp", FrameWidth = 20, FrameHeight = 24, DrawSize = 28f
                },
                new EnemyDef
                {
                    Kind = EnemyKind.CaveMonster, Name = "CAVE MONSTER", MaxHealth = 260f, Speed = 32f, Damage = 24f,
                    Radius = 12f, DetectRadius = 135f, AttackRange = 28f, AttackCooldown = 1.7f, AttackWindup = 0.62f,
                    Armor = 0.25f, IsNightCreature = false, IsCaveCreature = true,
                    Drops = new[]
                    {
                        new ItemDrop { ItemId = ItemIds.Crystal, MinCount = 1, MaxCount = 1 },
                        new ItemDrop { ItemId = ItemIds.IronOre, MinCount = 2, MaxCount = 2 },
                        new ItemDrop { ItemId = ItemIds.Coal, MinCount = 2, MaxCount = 2 },
                        new ItemDrop { ItemId = ItemIds.Bone, MinCount = 2, MaxCount = 2 }
                    },
                    SpriteResource = "Enemies/cave_monster.bmp", FrameWidth = 28, FrameHeight = 28, DrawSize = 34f
                }
            };
            Dictionary<EnemyKind, EnemyDef> map = new Dictionary<EnemyKind, EnemyDef>();
            for (int i = 0; i < defs.Length; i++)
            {
                map[defs[i].Kind] = defs[i];
            }

            return map;
        }
    }

    /// <summary>Runtime hostile creature with state-machine AI, local path and loot.</summary>
    public sealed class EnemyEntity
    {
        /// <summary>Gets or sets unique runtime id.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets enemy kind.</summary>
        public EnemyKind Kind { get; set; }

        /// <summary>Gets or sets world X.</summary>
        public float X { get; set; }

        /// <summary>Gets or sets world Y.</summary>
        public float Y { get; set; }

        /// <summary>Gets or sets home/spawn X.</summary>
        public float HomeX { get; set; }

        /// <summary>Gets or sets home/spawn Y.</summary>
        public float HomeY { get; set; }

        /// <summary>Gets or sets facing direction.</summary>
        public FacingDirection Facing { get; set; }

        /// <summary>Gets or sets AI state.</summary>
        public EnemyState State { get; set; } = EnemyState.Idle;

        /// <summary>Gets or sets current health.</summary>
        public float Health { get; set; }

        /// <summary>Gets or sets maximum health.</summary>
        public float MaxHealth { get; set; }

        /// <summary>Gets or sets state timer.</summary>
        public float StateTimer { get; set; }

        /// <summary>Gets or sets attack cooldown remaining.</summary>
        public float AttackCooldown { get; set; }

        /// <summary>Gets or sets attack windup timer.</summary>
        public float AttackTimer { get; set; }

        /// <summary>Gets or sets whether current attack has been applied.</summary>
        public bool AttackApplied { get; set; }

        /// <summary>Gets or sets knockback velocity X.</summary>
        public float KnockbackX { get; set; }

        /// <summary>Gets or sets knockback velocity Y.</summary>
        public float KnockbackY { get; set; }

        /// <summary>Gets or sets hit flash timer.</summary>
        public float HitFlashTimer { get; set; }

        /// <summary>Gets or sets hurt stagger timer.</summary>
        public float HurtTimer { get; set; }

        /// <summary>Gets or sets animation clock.</summary>
        public float AnimationTime { get; set; }

        /// <summary>Gets or sets patrol target X.</summary>
        public float PatrolX { get; set; }

        /// <summary>Gets or sets patrol target Y.</summary>
        public float PatrolY { get; set; }

        /// <summary>Gets or sets local navigation path.</summary>
        public List<Vector2F> Path { get; set; } = new List<Vector2F>();

        /// <summary>Gets or sets path waypoint index.</summary>
        public int PathIndex { get; set; }

        /// <summary>Gets or sets path recompute timer.</summary>
        public float PathTimer { get; set; }

        /// <summary>Gets or sets whether the enemy is currently aggroed.</summary>
        public bool Aggro { get; set; }

        /// <summary>Gets or sets whether loot has been dropped.</summary>
        public bool DroppedLoot { get; set; }

        /// <summary>Gets or sets seconds spent outside player awareness before despawn.</summary>
        public float InactiveTimer { get; set; }

        /// <summary>Gets or sets whether this enemy was spawned by night wave manager.</summary>
        public bool SpawnedAtNight { get; set; }

        /// <summary>Gets the definition.</summary>
        public EnemyDef Def => EnemyCatalog.Get(Kind);

        /// <summary>Gets whether the enemy is alive.</summary>
        public bool IsAlive => Health > 0f && State != EnemyState.Death;

        /// <summary>Gets health ratio.</summary>
        public float HealthRatio => MaxHealth <= 0f ? 0f : Math.Max(0f, Math.Min(1f, Health / MaxHealth));
    }
}
