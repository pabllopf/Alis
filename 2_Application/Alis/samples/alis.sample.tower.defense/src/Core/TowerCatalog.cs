// --------------------------------------------------------------------------
//  File:TowerCatalog.cs
//  Alis: Tower Defense - Last Bastion - tower and enemy data catalogs
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Definition;

namespace Alis.Sample.TowerDefense
{
    /// <summary>Static definition of one defensive tower archetype.</summary>
    public sealed class TowerDef
    {
        /// <summary>Gets or sets the tower kind.</summary>
        public TowerKind Kind { get; set; }

        /// <summary>Gets or sets display name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets compact UI label.</summary>
        public string ShortName { get; set; } = string.Empty;

        /// <summary>Gets or sets short battlefield role.</summary>
        public string Role { get; set; } = string.Empty;

        /// <summary>Gets or sets longer help text.</summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>Gets or sets level-one build cost.</summary>
        public int Cost { get; set; }

        /// <summary>Gets or sets upgrade cost from level 1 to 2.</summary>
        public int UpgradeCost2 { get; set; }

        /// <summary>Gets or sets upgrade cost from level 2 to 3.</summary>
        public int UpgradeCost3 { get; set; }

        /// <summary>Gets or sets base damage at level one.</summary>
        public float BaseDamage { get; set; }

        /// <summary>Gets or sets base range at level one.</summary>
        public float BaseRange { get; set; }

        /// <summary>Gets or sets base full attack cycle in seconds.</summary>
        public float BaseFireInterval { get; set; }

        /// <summary>Gets or sets projectile speed.</summary>
        public float ProjectileSpeed { get; set; }

        /// <summary>Gets or sets base splash radius.</summary>
        public float BaseSplashRadius { get; set; }

        /// <summary>Gets or sets base slow strength.</summary>
        public float BaseSlowFactor { get; set; }

        /// <summary>Gets or sets base slow duration.</summary>
        public float BaseSlowDuration { get; set; }

        /// <summary>Gets or sets base chain target count (including primary).</summary>
        public int BaseChainTargets { get; set; } = 1;

        /// <summary>Gets or sets base chain jump radius.</summary>
        public float BaseChainRange { get; set; }

        /// <summary>Gets or sets whether the tower can target flying enemies.</summary>
        public bool CanTargetAir { get; set; } = true;

        /// <summary>Gets or sets damage category.</summary>
        public DamageType DamageType { get; set; }

        /// <summary>Gets or sets UI accent color.</summary>
        public Color Accent { get; set; } = new Color(240, 210, 140, 255);
    }

    /// <summary>Catalog of the five tower archetypes and level scaling rules.</summary>
    public static class TowerCatalog
    {
        /// <summary>
        /// The color
        /// </summary>
        private static readonly TowerDef[] Definitions =
        {
            new TowerDef
            {
                Kind = TowerKind.Archer,
                Name = "ARCHER TOWER",
                ShortName = "ARCHER",
                Role = "Fast single target • hits air",
                Description = "Rapid arrows with medium range. Cheap, reliable and the backbone of any defense.",
                Cost = 70,
                UpgradeCost2 = 90,
                UpgradeCost3 = 150,
                BaseDamage = 9f,
                BaseRange = 92f,
                BaseFireInterval = 0.59f,
                ProjectileSpeed = 300f,
                CanTargetAir = true,
                DamageType = DamageType.Physical,
                Accent = new Color(132, 206, 118, 255)
            },
            new TowerDef
            {
                Kind = TowerKind.Cannon,
                Name = "CANNON TOWER",
                ShortName = "CANNON",
                Role = "Explosive area damage • ground only",
                Description = "Slow iron cannonballs that explode on impact, damaging clustered ground enemies.",
                Cost = 120,
                UpgradeCost2 = 120,
                UpgradeCost3 = 200,
                BaseDamage = 26f,
                BaseRange = 88f,
                BaseFireInterval = 1.8f,
                ProjectileSpeed = 190f,
                BaseSplashRadius = 42f,
                CanTargetAir = false,
                DamageType = DamageType.Explosive,
                Accent = new Color(242, 158, 82, 255)
            },
            new TowerDef
            {
                Kind = TowerKind.Magic,
                Name = "MAGIC TOWER",
                ShortName = "MAGIC",
                Role = "Long range arcane • pierces armor",
                Description = "Homing arcane orbs deal magical damage that ignores physical armor. Excellent against tanks.",
                Cost = 100,
                UpgradeCost2 = 110,
                UpgradeCost3 = 180,
                BaseDamage = 18f,
                BaseRange = 128f,
                BaseFireInterval = 1.05f,
                ProjectileSpeed = 240f,
                CanTargetAir = true,
                DamageType = DamageType.Magical,
                Accent = new Color(142, 132, 250, 255)
            },
            new TowerDef
            {
                Kind = TowerKind.Ice,
                Name = "ICE TOWER",
                ShortName = "ICE",
                Role = "Frost slow • hits air",
                Description = "Frost shards deal light damage and slow enemies. Slows refresh but never stack forever.",
                Cost = 85,
                UpgradeCost2 = 90,
                UpgradeCost3 = 150,
                BaseDamage = 7f,
                BaseRange = 104f,
                BaseFireInterval = 0.9f,
                ProjectileSpeed = 270f,
                BaseSlowFactor = 0.35f,
                BaseSlowDuration = 1.4f,
                CanTargetAir = true,
                DamageType = DamageType.Ice,
                Accent = new Color(132, 220, 246, 255)
            },
            new TowerDef
            {
                Kind = TowerKind.Lightning,
                Name = "LIGHTNING TOWER",
                ShortName = "LIGHTNING",
                Role = "Chain lightning • hits air",
                Description = "Instant bolts jump between several nearby enemies. Expensive but devastating against packs.",
                Cost = 150,
                UpgradeCost2 = 140,
                UpgradeCost3 = 220,
                BaseDamage = 20f,
                BaseRange = 110f,
                BaseFireInterval = 1.25f,
                BaseChainTargets = 3,
                BaseChainRange = 54f,
                CanTargetAir = true,
                DamageType = DamageType.Electric,
                Accent = new Color(250, 226, 120, 255)
            }
        };

        /// <summary>Gets all tower definitions.</summary>
        public static IReadOnlyList<TowerDef> All => Definitions;

        /// <summary>Gets the number of tower kinds.</summary>
        public static int Count => Definitions.Length;

        /// <summary>Gets a tower definition by kind.</summary>
        /// <param name="kind">Tower kind.</param>
        /// <returns>Definition.</returns>
        public static TowerDef Get(TowerKind kind)
        {
            for (int i = 0; i < Definitions.Length; i++)
            {
                if (Definitions[i].Kind == kind)
                {
                    return Definitions[i];
                }
            }

            return Definitions[0];
        }

        /// <summary>Gets the upgrade cost for a tower's next level, or 0 when maxed.</summary>
        /// <param name="kind">Tower kind.</param>
        /// <param name="currentLevel">Current level (1..3).</param>
        /// <returns>Upgrade cost or 0 at max level.</returns>
        public static int GetUpgradeCost(TowerKind kind, int currentLevel)
        {
            TowerDef def = Get(kind);
            if (currentLevel == 1)
            {
                return def.UpgradeCost2;
            }

            if (currentLevel == 2)
            {
                return def.UpgradeCost3;
            }

            return 0;
        }

        /// <summary>Computes tower stats for a level using shared scaling tables.</summary>
        /// <param name="kind">Tower kind.</param>
        /// <param name="level">One-based level.</param>
        /// <returns>Computed stats.</returns>
        public static TowerStats GetStats(TowerKind kind, int level)
        {
            TowerDef def = Get(kind);
            int lv = Math.Max(1, Math.Min(3, level));
            float damageMul = lv == 1 ? 1f : lv == 2 ? 1.45f : 2.0f;
            float rangeMul = lv == 1 ? 1f : lv == 2 ? 1.12f : 1.25f;
            float intervalMul = lv == 1 ? 1f : lv == 2 ? 0.88f : 0.76f;
            TowerStats stats = new TowerStats
            {
                Damage = (float) Math.Round(def.BaseDamage * damageMul, 1),
                Range = def.BaseRange * rangeMul,
                FireInterval = def.BaseFireInterval * intervalMul,
                ProjectileSpeed = def.ProjectileSpeed,
                SplashRadius = def.BaseSplashRadius <= 0f ? 0f : def.BaseSplashRadius * (lv == 1 ? 1f : lv == 2 ? 1.15f : 1.35f),
                SlowFactor = def.BaseSlowFactor <= 0f ? 0f : Math.Min(0.75f, def.BaseSlowFactor * (lv == 1 ? 1f : lv == 2 ? 1.2f : 1.43f)),
                SlowDuration = def.BaseSlowDuration <= 0f ? 0f : def.BaseSlowDuration * (lv == 1 ? 1f : lv == 2 ? 1.2f : 1.5f),
                ChainTargets = def.Kind == TowerKind.Lightning ? def.BaseChainTargets + (lv - 1) : 1,
                ChainRange = def.BaseChainRange <= 0f ? 0f : def.BaseChainRange * (lv == 1 ? 1f : lv == 2 ? 1.1f : 1.22f),
                CanTargetAir = def.CanTargetAir,
                DamageType = def.DamageType
            };
            return stats;
        }
    }

    /// <summary>Static definition of one enemy archetype.</summary>
    public sealed class EnemyDef
    {
        /// <summary>Gets or sets enemy kind.</summary>
        public EnemyKind Kind { get; set; }

        /// <summary>Gets or sets display name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets bestiary description.</summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>Gets or sets base health.</summary>
        public float MaxHealth { get; set; }

        /// <summary>Gets or sets base movement speed in pixels/second.</summary>
        public float MoveSpeed { get; set; }

        /// <summary>Gets or sets gold reward.</summary>
        public int Reward { get; set; }

        /// <summary>Gets or sets fortress damage on arrival.</summary>
        public int BaseDamage { get; set; }

        /// <summary>Gets or sets collision radius.</summary>
        public float Radius { get; set; }

        /// <summary>Gets or sets whether the enemy flies over terrain.</summary>
        public bool IsFlying { get; set; }

        /// <summary>Gets or sets physical armor percentage reduction.</summary>
        public float PhysicalArmor { get; set; }

        /// <summary>Gets or sets magic resistance.</summary>
        public float MagicResist { get; set; }

        /// <summary>Gets or sets explosive resistance.</summary>
        public float ExplosiveResist { get; set; }

        /// <summary>Gets or sets electric resistance.</summary>
        public float ElectricResist { get; set; }

        /// <summary>Gets or sets ice resistance.</summary>
        public float IceResist { get; set; }

        /// <summary>Gets or sets resistance to light physical projectiles (arrows).</summary>
        public float LightProjectileResist { get; set; }

        /// <summary>Gets or sets slow resistance in [0, 1].</summary>
        public float SlowResist { get; set; }

        /// <summary>Gets or sets base attack duration at the fortress.</summary>
        public float AttackDuration { get; set; } = 0.45f;

        /// <summary>Gets or sets sprite sheet resource path.</summary>
        public string SpriteResource { get; set; } = string.Empty;

        /// <summary>Gets or sets single sprite-sheet frame width in pixels.</summary>
        public int FrameWidth { get; set; } = 16;

        /// <summary>Gets or sets single sprite-sheet frame height in pixels.</summary>
        public int FrameHeight { get; set; } = 16;

        /// <summary>Gets or sets on-screen draw size in logical pixels.</summary>
        public float DrawSize { get; set; } = 22f;

        /// <summary>Gets or sets accent color.</summary>
        public Color Accent { get; set; } = new Color(255, 120, 120, 255);

        /// <summary>Gets whether this is the boss.</summary>
        public bool IsBoss => Kind == EnemyKind.Boss;
    }

    /// <summary>Catalog of all seven enemy archetypes and their resistances.</summary>
    public static class EnemyCatalog
    {
        /// <summary>
        /// The color
        /// </summary>
        private static readonly EnemyDef[] Definitions =
        {
            new EnemyDef
            {
                Kind = EnemyKind.Goblin,
                Name = "GOBLIN",
                Description = "Basic raider. Low health, medium speed and low fortress damage.",
                MaxHealth = 34f,
                MoveSpeed = 45f,
                Reward = 10,
                BaseDamage = 1,
                Radius = 7f,
                AttackDuration = 0.42f,
                PhysicalArmor = 0f,
                MagicResist = 0f,
                SpriteResource = "Enemies/goblin.bmp",
                FrameWidth = 16,
                FrameHeight = 16,
                DrawSize = 22f,
                Accent = new Color(132, 196, 108, 255)
            },
            new EnemyDef
            {
                Kind = EnemyKind.Runner,
                Name = "RUNNER",
                Description = "Fragile sprint raider. High speed punishes slow-firing defenses.",
                MaxHealth = 24f,
                MoveSpeed = 82f,
                Reward = 12,
                BaseDamage = 1,
                Radius = 6.5f,
                AttackDuration = 0.36f,
                PhysicalArmor = 0.05f,
                MagicResist = 0f,
                SpriteResource = "Enemies/runner.bmp",
                FrameWidth = 16,
                FrameHeight = 16,
                DrawSize = 20f,
                Accent = new Color(236, 112, 90, 255)
            },
            new EnemyDef
            {
                Kind = EnemyKind.Orc,
                Name = "ORC",
                Description = "Heavy bruiser. High health, medium armor and solid fortress damage.",
                MaxHealth = 92f,
                MoveSpeed = 34f,
                Reward = 20,
                BaseDamage = 3,
                Radius = 9.5f,
                AttackDuration = 0.55f,
                PhysicalArmor = 0.25f,
                MagicResist = 0.05f,
                ExplosiveResist = 0.10f,
                IceResist = 0.10f,
                SlowResist = 0.15f,
                SpriteResource = "Enemies/orc.bmp",
                FrameWidth = 20,
                FrameHeight = 20,
                DrawSize = 28f,
                Accent = new Color(112, 170, 92, 255)
            },
            new EnemyDef
            {
                Kind = EnemyKind.Tank,
                Name = "TANK",
                Description = "Armored juggernaut. Very high health and armor; resists light physical projectiles.",
                MaxHealth = 210f,
                MoveSpeed = 24f,
                Reward = 35,
                BaseDamage = 5,
                Radius = 11.5f,
                AttackDuration = 0.7f,
                PhysicalArmor = 0.55f,
                MagicResist = 0f,
                ExplosiveResist = 0.25f,
                ElectricResist = 0.15f,
                IceResist = 0.10f,
                LightProjectileResist = 0.35f,
                SlowResist = 0.30f,
                SpriteResource = "Enemies/tank.bmp",
                FrameWidth = 24,
                FrameHeight = 24,
                DrawSize = 32f,
                Accent = new Color(150, 170, 200, 255)
            },
            new EnemyDef
            {
                Kind = EnemyKind.FlyingBat,
                Name = "FLYING BAT",
                Description = "Flying pest. Ignores ground paths and obstacles; only anti-air towers can hit it.",
                MaxHealth = 28f,
                MoveSpeed = 78f,
                Reward = 14,
                BaseDamage = 1,
                Radius = 6.5f,
                IsFlying = true,
                AttackDuration = 0.36f,
                MagicResist = 0.15f,
                SpriteResource = "Enemies/flyingbat.bmp",
                FrameWidth = 16,
                FrameHeight = 16,
                DrawSize = 22f,
                Accent = new Color(178, 122, 230, 255)
            },
            new EnemyDef
            {
                Kind = EnemyKind.DarkMage,
                Name = "DARK MAGE",
                Description = "Magic-resistant caster. Reaching the fortress curses it, amplifying further damage.",
                MaxHealth = 68f,
                MoveSpeed = 42f,
                Reward = 24,
                BaseDamage = 3,
                Radius = 8.5f,
                AttackDuration = 0.5f,
                PhysicalArmor = 0.15f,
                MagicResist = 0.55f,
                ExplosiveResist = 0.10f,
                IceResist = 0.15f,
                SlowResist = 0.15f,
                SpriteResource = "Enemies/darkmage.bmp",
                FrameWidth = 20,
                FrameHeight = 20,
                DrawSize = 26f,
                Accent = new Color(186, 124, 246, 255)
            },
            new EnemyDef
            {
                Kind = EnemyKind.Boss,
                Name = "BOSS",
                Description = "Ruin Warlord. Massive health, heavy armor and periodic roar that disables nearby towers.",
                MaxHealth = 720f,
                MoveSpeed = 21f,
                Reward = 150,
                BaseDamage = 12,
                Radius = 14.5f,
                AttackDuration = 0.9f,
                PhysicalArmor = 0.35f,
                MagicResist = 0.30f,
                ExplosiveResist = 0.25f,
                ElectricResist = 0.20f,
                IceResist = 0.20f,
                LightProjectileResist = 0.15f,
                SlowResist = 0.45f,
                SpriteResource = "Enemies/boss.bmp",
                FrameWidth = 32,
                FrameHeight = 32,
                DrawSize = 46f,
                Accent = new Color(255, 92, 110, 255)
            }
        };

        /// <summary>Gets all enemy definitions.</summary>
        public static IReadOnlyList<EnemyDef> All => Definitions;

        /// <summary>Gets the number of enemy kinds.</summary>
        public static int Count => Definitions.Length;

        /// <summary>Gets an enemy definition by kind.</summary>
        /// <param name="kind">Enemy kind.</param>
        /// <returns>Definition.</returns>
        public static EnemyDef Get(EnemyKind kind)
        {
            for (int i = 0; i < Definitions.Length; i++)
            {
                if (Definitions[i].Kind == kind)
                {
                    return Definitions[i];
                }
            }

            return Definitions[0];
        }
    }
}
