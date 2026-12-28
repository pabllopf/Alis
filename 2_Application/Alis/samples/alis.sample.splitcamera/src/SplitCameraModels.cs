// --------------------------------------------------------------------------
//  File:SplitCameraModels.cs
//  Alis: Split Camera - shared arena models, enemies, pickups and effects
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using Alis.Core.Aspect.Math.Definition;

namespace Alis.Sample.SplitCamera
{
    /// <summary>Identifies which screen the Split Camera sample is showing.</summary>
    public enum SplitCameraScreen
    {
        /// <summary>Main menu.</summary>
        Menu,

        /// <summary>Active shared arena run.</summary>
        Playing,

        /// <summary>Paused run.</summary>
        Paused,

        /// <summary>Finished run (victory or defeat).</summary>
        GameOver
    }

    /// <summary>Cardinal facing used for directional walk animations and attacks.</summary>
    public enum SplitDirection
    {
        /// <summary>Facing down / front.</summary>
        Down = 0,

        /// <summary>Facing right.</summary>
        Right = 1,

        /// <summary>Facing up / back.</summary>
        Up = 2,

        /// <summary>Facing left.</summary>
        Left = 3
    }

    /// <summary>Shared enemy archetypes.</summary>
    public enum SplitEnemyKind
    {
        /// <summary>Hopping melee slime.</summary>
        Slime,

        /// <summary>Fast erratic darting bat.</summary>
        Bat,

        /// <summary>Ranged floating eye.</summary>
        Eye,

        /// <summary>Final-wave Garden Warden boss.</summary>
        Brute
    }

    /// <summary>Enemy AI states.</summary>
    public enum SplitEnemyState
    {
        /// <summary>Spawn scale-in.</summary>
        Spawning,

        /// <summary>Pursuing players.</summary>
        Chasing,

        /// <summary>Telegraphing an attack.</summary>
        Windup,

        /// <summary>Executing lunge, charge or volley.</summary>
        Attacking,

        /// <summary>Post-attack pause.</summary>
        Recover,

        /// <summary>Defeated.</summary>
        Dead
    }

    /// <summary>Gameplay feedback events consumed by the presenter.</summary>
    public enum SplitEvent
    {
        /// <summary>No event.</summary>
        None,

        /// <summary>Player swung a sword.</summary>
        Attack,

        /// <summary>Damage was dealt to an enemy.</summary>
        Hit,

        /// <summary>An enemy was defeated.</summary>
        EnemyDefeat,

        /// <summary>A player was damaged.</summary>
        Hurt,

        /// <summary>A player started a dash.</summary>
        Dash,

        /// <summary>A player fired an arcane bolt.</summary>
        Shoot,

        /// <summary>A star was collected.</summary>
        PickupStar,

        /// <summary>A heart was collected.</summary>
        PickupHeart,

        /// <summary>A new shared wave started.</summary>
        WaveStart,

        /// <summary>A wave was cleared.</summary>
        WaveClear,

        /// <summary>The final boss spawned.</summary>
        BossSpawn,

        /// <summary>A boss attack executed.</summary>
        BossAttack,

        /// <summary>A downed player revived.</summary>
        Revive,

        /// <summary>All waves were cleared.</summary>
        Victory,

        /// <summary>Both players fell.</summary>
        Defeat
    }

    /// <summary>One player in the shared split-screen arena.</summary>
    public sealed class SplitPlayer
    {
        /// <summary>Gets or sets zero-based player index.</summary>
        public int Index { get; set; }

        /// <summary>Gets or sets display label ("P1"/"P2").</summary>
        public string Label { get; set; } = "P1";

        /// <summary>Gets or sets center X in world coordinates.</summary>
        public float X { get; set; }

        /// <summary>Gets or sets center Y in world coordinates.</summary>
        public float Y { get; set; }

        /// <summary>Gets or sets movement velocity X.</summary>
        public float Vx { get; set; }

        /// <summary>Gets or sets movement velocity Y.</summary>
        public float Vy { get; set; }

        /// <summary>Gets or sets knockback velocity X.</summary>
        public float KnockbackX { get; set; }

        /// <summary>Gets or sets knockback velocity Y.</summary>
        public float KnockbackY { get; set; }

        /// <summary>Gets or sets current hearts (0..MaxHealth).</summary>
        public int Health { get; set; } = 5;

        /// <summary>Gets or sets collected stars.</summary>
        public int Score { get; set; }

        /// <summary>Gets or sets defeated enemies.</summary>
        public int Kills { get; set; }

        /// <summary>Gets or sets current sword combo step (0..3).</summary>
        public int AttackCombo { get; set; }

        /// <summary>Gets or sets remaining combo window seconds.</summary>
        public float ComboTimer { get; set; }

        /// <summary>Gets or sets remaining sword animation seconds.</summary>
        public float AttackTimer { get; set; }

        /// <summary>Gets or sets remaining sword cooldown seconds.</summary>
        public float AttackCooldown { get; set; }

        /// <summary>Gets or sets current swing center angle in degrees.</summary>
        public float AttackAngle { get; set; }

        /// <summary>Gets or sets current swing arc in degrees.</summary>
        public float AttackArc { get; set; } = 115f;

        /// <summary>Gets or sets current swing reach in pixels.</summary>
        public float AttackRange { get; set; } = 78f;

        /// <summary>Gets or sets remaining dash cooldown seconds.</summary>
        public float DashCooldown { get; set; }

        /// <summary>Gets or sets remaining dash boost seconds.</summary>
        public float DashTime { get; set; }

        /// <summary>Gets or sets dash direction X.</summary>
        public float DashDirX { get; set; } = 1f;

        /// <summary>Gets or sets dash direction Y.</summary>
        public float DashDirY { get; set; }

        /// <summary>Gets or sets remaining bolt cooldown seconds.</summary>
        public float ShootCooldown { get; set; }

        /// <summary>Gets or sets remaining invulnerability seconds.</summary>
        public float Invulnerable { get; set; }

        /// <summary>Gets or sets remaining hit flash seconds.</summary>
        public float HitFlash { get; set; }

        /// <summary>Gets or sets animation clock.</summary>
        public float AnimationTime { get; set; }

        /// <summary>Gets or sets whether the player is moving.</summary>
        public bool Moving { get; set; }

        /// <summary>Gets or sets current cardinal facing.</summary>
        public SplitDirection Facing { get; set; } = SplitDirection.Down;

        /// <summary>Gets or sets whether the player is downed waiting to revive.</summary>
        public bool IsDowned { get; set; }

        /// <summary>Gets or sets remaining revive seconds.</summary>
        public float RespawnTimer { get; set; }

        /// <summary>Gets or sets camera left X.</summary>
        public float CameraX { get; set; }

        /// <summary>Gets or sets camera top Y.</summary>
        public float CameraY { get; set; }

        /// <summary>Gets whether the player can act.</summary>
        public bool IsAlive => !IsDowned && Health > 0;

        /// <summary>Gets normalized sword animation progress (0..1).</summary>
        public float AttackProgress => AttackTimer > 0f && AttackCooldown > 0f
            ? 1f - AttackTimer / Math.Max(0.001f, 0.22f)
            : 0f;
    }

    /// <summary>One collectible star.</summary>
    public sealed class SplitStar
    {
        /// <summary>Gets or sets center X.</summary>
        public float X { get; set; }

        /// <summary>Gets or sets center Y.</summary>
        public float Y { get; set; }

        /// <summary>Gets or sets bobbing phase.</summary>
        public float Phase { get; set; }

        /// <summary>Gets or sets pickup age.</summary>
        public float Age { get; set; }
    }

    /// <summary>One healing heart pickup.</summary>
    public sealed class SplitHeart
    {
        /// <summary>Gets or sets center X.</summary>
        public float X { get; set; }

        /// <summary>Gets or sets center Y.</summary>
        public float Y { get; set; }

        /// <summary>Gets or sets bobbing phase.</summary>
        public float Phase { get; set; }

        /// <summary>Gets or sets pickup age.</summary>
        public float Age { get; set; }
    }

    /// <summary>One shared enemy visible in both camera views.</summary>
    public sealed class SplitEnemy
    {
        /// <summary>Gets or sets runtime id.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets archetype.</summary>
        public SplitEnemyKind Kind { get; set; }

        /// <summary>Gets or sets center X.</summary>
        public float X { get; set; }

        /// <summary>Gets or sets center Y.</summary>
        public float Y { get; set; }

        /// <summary>Gets or sets velocity X.</summary>
        public float Vx { get; set; }

        /// <summary>Gets or sets velocity Y.</summary>
        public float Vy { get; set; }

        /// <summary>Gets or sets current health.</summary>
        public int Health { get; set; }

        /// <summary>Gets or sets maximum health.</summary>
        public int MaxHealth { get; set; }

        /// <summary>Gets or sets collision radius.</summary>
        public float Radius { get; set; } = 16f;

        /// <summary>Gets or sets move speed.</summary>
        public float Speed { get; set; } = 75f;

        /// <summary>Gets or sets AI state.</summary>
        public SplitEnemyState State { get; set; } = SplitEnemyState.Spawning;

        /// <summary>Gets or sets state timer.</summary>
        public float StateTimer { get; set; }

        /// <summary>Gets or sets attack cooldown.</summary>
        public float AttackCooldown { get; set; }

        /// <summary>Gets or sets animation clock.</summary>
        public float AnimationTime { get; set; }

        /// <summary>Gets or sets facing X.</summary>
        public float FacingX { get; set; } = 1f;

        /// <summary>Gets or sets facing Y.</summary>
        public float FacingY { get; set; }

        /// <summary>Gets or sets hit flash seconds.</summary>
        public float HitFlash { get; set; }

        /// <summary>Gets or sets spawn scale timer.</summary>
        public float SpawnTimer { get; set; }

        /// <summary>Gets or sets whether this is the boss.</summary>
        public bool IsBoss { get; set; }

        /// <summary>Gets or sets boss phase (1..3).</summary>
        public int BossPhase { get; set; } = 1;

        /// <summary>Gets or sets boss pattern index cycling 0..2.</summary>
        public int PatternIndex { get; set; }

        /// <summary>Gets or sets current boss pattern index for telegraphs.</summary>
        public int ActivePattern { get; set; }

        /// <summary>Gets or sets contact damage.</summary>
        public int ContactDamage { get; set; } = 1;

        /// <summary>Gets or sets score value.</summary>
        public int ScoreValue { get; set; } = 1;

        /// <summary>Gets whether the enemy is alive.</summary>
        public bool IsAlive => Health > 0 && State != SplitEnemyState.Dead;

        /// <summary>Gets health as normalized ratio.</summary>
        public float HealthRatio => MaxHealth <= 0 ? 0f : Math.Max(0f, Math.Min(1f, (float) Health / MaxHealth));
    }

    /// <summary>One player or enemy projectile in the shared arena.</summary>
    public sealed class SplitProjectile
    {
        /// <summary>Gets or sets center X.</summary>
        public float X { get; set; }

        /// <summary>Gets or sets center Y.</summary>
        public float Y { get; set; }

        /// <summary>Gets or sets velocity X.</summary>
        public float Vx { get; set; }

        /// <summary>Gets or sets velocity Y.</summary>
        public float Vy { get; set; }

        /// <summary>Gets or sets collision radius.</summary>
        public float Radius { get; set; } = 6f;

        /// <summary>Gets or sets damage.</summary>
        public int Damage { get; set; } = 1;

        /// <summary>Gets or sets whether the projectile hurts players.</summary>
        public bool Hostile { get; set; }

        /// <summary>Gets or sets remaining lifetime seconds.</summary>
        public float Life { get; set; } = 1.4f;

        /// <summary>Gets or sets animation clock.</summary>
        public float AnimationTime { get; set; }

        /// <summary>Gets or sets projectile owner player index (-1 for enemies).</summary>
        public int OwnerIndex { get; set; } = -1;

        /// <summary>Gets whether the projectile is still active.</summary>
        public bool IsAlive => Life > 0f;
    }

    /// <summary>One visual particle in the shared world.</summary>
    public sealed class SplitParticle
    {
        /// <summary>Gets or sets world X.</summary>
        public float X { get; set; }

        /// <summary>Gets or sets world Y.</summary>
        public float Y { get; set; }

        /// <summary>Gets or sets velocity X.</summary>
        public float Vx { get; set; }

        /// <summary>Gets or sets velocity Y.</summary>
        public float Vy { get; set; }

        /// <summary>Gets or sets remaining life seconds.</summary>
        public float Life { get; set; }

        /// <summary>Gets or sets maximum life seconds.</summary>
        public float MaxLife { get; set; } = 0.5f;

        /// <summary>Gets or sets starting size.</summary>
        public float Size { get; set; } = 5f;

        /// <summary>Gets or sets ending size.</summary>
        public float EndSize { get; set; }

        /// <summary>Gets or sets color.</summary>
        public Color Color { get; set; } = Color.White;

        /// <summary>Gets or sets drag.</summary>
        public float Drag { get; set; } = 3f;

        /// <summary>Gets whether this particle draws as a line.</summary>
        public bool IsLine { get; set; }
    }

    /// <summary>One floating combat/status text in world space.</summary>
    public sealed class SplitFloatingText
    {
        /// <summary>Gets or sets world X.</summary>
        public float X { get; set; }

        /// <summary>Gets or sets world Y.</summary>
        public float Y { get; set; }

        /// <summary>Gets or sets text.</summary>
        public string Text { get; set; } = string.Empty;

        /// <summary>Gets or sets color.</summary>
        public Color Color { get; set; } = Color.White;

        /// <summary>Gets or sets remaining lifetime.</summary>
        public float Life { get; set; } = 0.8f;

        /// <summary>Gets or sets total lifetime.</summary>
        public float MaxLife { get; set; } = 0.8f;

        /// <summary>Gets or sets text scale.</summary>
        public float Scale { get; set; } = 0.8f;
    }

    /// <summary>World decoration/obstacle kind using existing tilemap sprites.</summary>
    public enum SplitPropKind
    {
        /// <summary>Large blocking tree.</summary>
        Tree,

        /// <summary>Blocking stone well.</summary>
        Well,

        /// <summary>Blocking rail cart.</summary>
        Train,

        /// <summary>Decorative flower.</summary>
        Flower
    }

    /// <summary>One deterministic world prop.</summary>
    public sealed class SplitProp
    {
        /// <summary>Gets or sets prop kind.</summary>
        public SplitPropKind Kind { get; set; }

        /// <summary>Gets or sets world X.</summary>
        public float X { get; set; }

        /// <summary>Gets or sets world Y.</summary>
        public float Y { get; set; }

        /// <summary>Gets or sets collision radius (0 for decorative props).</summary>
        public float Radius { get; set; }

        /// <summary>Gets or sets draw size in pixels.</summary>
        public float DrawSize { get; set; }

        /// <summary>Gets or sets sprite resource.</summary>
        public string SpriteResource { get; set; } = string.Empty;

        /// <summary>Gets or sets vertical visual offset.</summary>
        public float DrawOffsetY { get; set; }

        /// <summary>Gets whether the prop blocks movement/projectiles.</summary>
        public bool Blocking => Radius > 0f;
    }
}
