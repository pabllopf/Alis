// --------------------------------------------------------------------------
//  File:RuinsTypes.cs
//  Alis: Ruins of Tartarus - dungeon enter types, entities and input snapshot
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using Alis.Core.Aspect.Math.Definition;

namespace Alis.Sample.RuinsOfTartarus
{
    /// <summary>Identifies which screen the Ruins of Tartarus sample is showing.</summary>
    public enum RuinsScreen
    {
        /// <summary>Main menu.</summary>
        Menu,

        /// <summary>Active dungeon exploration / encounter.</summary>
        Playing,

        /// <summary>Paused dungeon.</summary>
        Paused,

        /// <summary>Dungeon exit reached; transition screen.</summary>
        DungeonClear,

        /// <summary>Finished run.</summary>
        GameOver,

        /// <summary>All dungeons cleared.</summary>
        Victory
    }

    /// <summary>Enemy archetypes found in the ruins.</summary>
    public enum RuinsEnemyKind
    {
        /// <summary>Melee hopping mushroom.</summary>
        Mushroom,

        /// <summary>Fast erratic bat.</summary>
        Bat,

        /// <summary>Ranged floating eye.</summary>
        Eye,

        /// <summary>Bouncing slime that splits.</summary>
        Slime,

        /// <summary>Final dungeon boss: the Ruin Warden.</summary>
        Boss
    }

    /// <summary>AI / combat states shared by every enemy.</summary>
    public enum RuinsEnemyState
    {
        /// <summary>Warming up at the spawn portal.</summary>
        Spawning,

        /// <summary>Waiting / idle.</summary>
        Idle,

        /// <summary>Pursuing the player.</summary>
        Chase,

        /// <summary>Telegraphing a dangerous attack.</summary>
        Windup,

        /// <summary>Executing an attack / lunge.</summary>
        Attack,

        /// <summary>Charging in a straight line (boss / bat / mushroom).</summary>
        Dash,

        /// <summary>Recovering after an attack.</summary>
        Recover,

        /// <summary>Stunned by knockback or wall impact.</summary>
        Stunned,

        /// <summary>Defeated; removed after death FX.</summary>
        Dead
    }

    /// <summary>Pickup kinds.</summary>
    public enum RuinsPickupKind
    {
        /// <summary>Coin worth score.</summary>
        Coin,

        /// <summary>Heart restoring one health point.</summary>
        Heart,

        /// <summary>Potion added to the player's flask inventory.</summary>
        Potion
    }

    /// <summary>Boss attack patterns.</summary>
    public enum RuinsBossPattern
    {
        /// <summary>No pattern selected.</summary>
        None,

        /// <summary>Telegraphed line charge.</summary>
        Charge,

        /// <summary>Radial spore bullet volley.</summary>
        Volley,

        /// <summary>Ground slam shockwave.</summary>
        Slam,

        /// <summary>Summon additional creatures.</summary>
        Summon
    }

    /// <summary>One frame input snapshot consumed by the simulation.</summary>
    public struct RuinsInput
    {
        /// <summary>Horizontal move axis in [-1, 1].</summary>
        public float MoveX;

        /// <summary>Vertical move axis in [-1, 1].</summary>
        public float MoveY;

        /// <summary>Pressed sword attack edge.</summary>
        public bool AttackPressed;

        /// <summary>Pressed whirlwind / heavy edge.</summary>
        public bool HeavyPressed;

        /// <summary>Pressed dash / dodge edge.</summary>
        public bool DashPressed;

        /// <summary>Pressed arcane bolt edge.</summary>
        public bool ShootPressed;

        /// <summary>Pressed potion edge.</summary>
        public bool PotionPressed;

        /// <summary>Pressed interact edge.</summary>
        public bool InteractPressed;

        /// <summary>True when a mouse aim point is supplied.</summary>
        public bool AimValid;

        /// <summary>World aim X.</summary>
        public float AimX;

        /// <summary>World aim Y.</summary>
        public float AimY;
    }

    /// <summary>A rectangular dungeon room in grid and world coordinates.</summary>
    public sealed class RuinsRoom
    {
        /// <summary>Gets or sets left cell.</summary>
        public int X { get; set; }

        /// <summary>Gets or sets top cell.</summary>
        public int Y { get; set; }

        /// <summary>Gets or sets width in cells.</summary>
        public int Width { get; set; }

        /// <summary>Gets or sets height in cells.</summary>
        public int Height { get; set; }

        /// <summary>Gets or sets the left world coordinate.</summary>
        public float WorldX { get; set; }

        /// <summary>Gets or sets the top world coordinate.</summary>
        public float WorldY { get; set; }

        /// <summary>Gets or sets the world width.</summary>
        public float WorldWidth { get; set; }

        /// <summary>Gets or sets the world height.</summary>
        public float WorldHeight { get; set; }

        /// <summary>Gets the center cell X.</summary>
        public int CenterX => X + Width / 2;

        /// <summary>Gets the center cell Y.</summary>
        public int CenterY => Y + Height / 2;

        /// <summary>Gets the center world X.</summary>
        public float CenterWorldX => WorldX + WorldWidth * 0.5f;

        /// <summary>Gets the center world Y.</summary>
        public float CenterWorldY => WorldY + WorldHeight * 0.5f;

        /// <summary>Gets the world right edge.</summary>
        public float WorldRight => WorldX + WorldWidth;

        /// <summary>Gets the world bottom edge.</summary>
        public float WorldBottom => WorldY + WorldHeight;

        /// <summary>Returns true when a world point is inside the room bounds.</summary>
        /// <param name="worldX">World X.</param>
        /// <param name="worldY">World Y.</param>
        /// <returns>True when inside.</returns>
        public bool Contains(float worldX, float worldY)
        {
            return worldX >= WorldX && worldX <= WorldRight && worldY >= WorldY && worldY <= WorldBottom;
        }
    }

    /// <summary>One static ruin pillar in the dungeon.</summary>
    public sealed class RuinsObstacle
    {
        /// <summary>Gets or sets left X.</summary>
        public float X { get; set; }

        /// <summary>Gets or sets top Y.</summary>
        public float Y { get; set; }

        /// <summary>Gets or sets width.</summary>
        public float Width { get; set; } = 40f;

        /// <summary>Gets or sets height.</summary>
        public float Height { get; set; } = 40f;

        /// <summary>Gets the center X.</summary>
        public float CenterX => X + Width * 0.5f;

        /// <summary>Gets the center Y.</summary>
        public float CenterY => Y + Height * 0.5f;
    }

    /// <summary>One non-blocking decorative sprite placed on the dungeon floor.</summary>
    public sealed class RuinsDecor
    {
        /// <summary>Gets or sets world X.</summary>
        public float X { get; set; }

        /// <summary>Gets or sets world Y.</summary>
        public float Y { get; set; }

        /// <summary>Gets or sets the resource path.</summary>
        public string SpriteResource { get; set; } = string.Empty;

        /// <summary>Gets or sets draw scale.</summary>
        public float Scale { get; set; } = 1f;

        /// <summary>Gets or sets draw tint.</summary>
        public Color Tint { get; set; } = new Color(255, 255, 255, 255);

        /// <summary>Gets or sets animation phase.</summary>
        public float Phase { get; set; }
    }

    /// <summary>Destructible vase or barrel standing on the dungeon floor.</summary>
    public sealed class RuinsBreakable
    {
        /// <summary>Gets or sets runtime id.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets center X.</summary>
        public float X { get; set; }

        /// <summary>Gets or sets center Y.</summary>
        public float Y { get; set; }

        /// <summary>Gets or sets collision radius.</summary>
        public float Radius { get; set; } = 15f;

        /// <summary>Gets or sets remaining health.</summary>
        public int Health { get; set; } = 2;

        /// <summary>Gets or sets maximum health.</summary>
        public int MaxHealth { get; set; } = 2;

        /// <summary>Gets or sets sprite resource path.</summary>
        public string SpriteResource { get; set; } = string.Empty;

        /// <summary>Gets or sets hit flash seconds.</summary>
        public float HitFlash { get; set; }

        /// <summary>Gets or sets whether the prop is alive.</summary>
        public bool Alive { get; set; } = true;

        /// <summary>Gets or sets whether it can drop a potion.</summary>
        public bool CanDropPotion { get; set; }

        /// <summary>Gets or sets the pickup dropped on break.</summary>
        public RuinsPickupKind? DropKind { get; set; }

        /// <summary>Gets or sets score awarded on break.</summary>
        public int ScoreValue { get; set; } = 10;
    }

    /// <summary>One enemy in the current dungeon.</summary>
    public sealed class RuinsEnemy
    {
        /// <summary>Gets or sets runtime id.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets center X.</summary>
        public float X { get; set; }

        /// <summary>Gets or sets center Y.</summary>
        public float Y { get; set; }

        /// <summary>Gets or sets remaining health.</summary>
        public int Health { get; set; } = 2;

        /// <summary>Gets or sets maximum health.</summary>
        public int MaxHealth { get; set; } = 2;

        /// <summary>Gets or sets movement speed.</summary>
        public float Speed { get; set; } = 95f;

        /// <summary>Gets or sets enemy archetype.</summary>
        public RuinsEnemyKind Kind { get; set; }

        /// <summary>Gets or sets AI state.</summary>
        public RuinsEnemyState State { get; set; } = RuinsEnemyState.Chase;

        /// <summary>Gets or sets generic state timer.</summary>
        public float StateTimer { get; set; }

        /// <summary>Gets or sets attack cooldown.</summary>
        public float AttackCooldown { get; set; }

        /// <summary>Gets or sets stun timer.</summary>
        public float StunTimer { get; set; }

        /// <summary>Gets or sets hit flash timer.</summary>
        public float HitFlash { get; set; }

        /// <summary>Gets or sets animation clock.</summary>
        public float AnimationTime { get; set; }

        /// <summary>Gets or sets facing X.</summary>
        public float FacingX { get; set; } = 1f;

        /// <summary>Gets or sets facing Y.</summary>
        public float FacingY { get; set; }

        /// <summary>Gets or sets movement velocity X.</summary>
        public float VelocityX { get; set; }

        /// <summary>Gets or sets movement velocity Y.</summary>
        public float VelocityY { get; set; }

        /// <summary>Gets or sets knockback velocity X.</summary>
        public float KnockbackX { get; set; }

        /// <summary>Gets or sets knockback velocity Y.</summary>
        public float KnockbackY { get; set; }

        /// <summary>Gets or sets collision radius.</summary>
        public float Radius { get; set; } = 14f;

        /// <summary>Gets or sets score awarded on defeat.</summary>
        public int ScoreValue { get; set; } = 15;

        /// <summary>Gets or sets contact damage.</summary>
        public int ContactDamage { get; set; } = 1;

        /// <summary>Gets or sets whether this is the boss.</summary>
        public bool IsBoss { get; set; }

        /// <summary>Gets or sets whether this is a small slime.</summary>
        public bool IsSmall { get; set; }

        /// <summary>Gets or sets whether this enemy can split on death.</summary>
        public bool CanSplit { get; set; }

        /// <summary>Gets or sets whether split children were spawned.</summary>
        public bool SplitSpawned { get; set; }

        /// <summary>Gets or sets boss phase (1..3).</summary>
        public int BossPhase { get; set; } = 1;

        /// <summary>Gets or sets current boss pattern.</summary>
        public RuinsBossPattern BossPattern { get; set; }

        /// <summary>Gets or sets next boss pattern index.</summary>
        public int BossPatternIndex { get; set; }

        /// <summary>Gets or sets boss intro timer.</summary>
        public float BossIntroTimer { get; set; }

        /// <summary>Gets or sets invulnerability timer.</summary>
        public float InvulnerableTimer { get; set; }

        /// <summary>Gets or sets hop height for slimes.</summary>
        public float HopZ { get; set; }

        /// <summary>Gets or sets hop clock.</summary>
        public float HopClock { get; set; }

        /// <summary>Gets or sets spawn invulnerability / animation timer.</summary>
        public float SpawnTimer { get; set; }

        /// <summary>Gets whether the enemy is alive.</summary>
        public bool IsAlive => Health > 0 && State != RuinsEnemyState.Dead;

        /// <summary>Gets whether the enemy is telegraphing an attack.</summary>
        public bool IsTelegraphing => State == RuinsEnemyState.Windup;

        /// <summary>Gets health as a normalized ratio.</summary>
        public float HealthRatio => MaxHealth <= 0 ? 0f : Math.Max(0f, Math.Min(1f, (float) Health / MaxHealth));
    }

    /// <summary>One projectile (player arcane bolt or hostile enemy shot).</summary>
    public sealed class RuinsShot
    {
        /// <summary>Gets or sets center X.</summary>
        public float X { get; set; }

        /// <summary>Gets or sets center Y.</summary>
        public float Y { get; set; }

        /// <summary>Gets or sets velocity X.</summary>
        public float Vx { get; set; }

        /// <summary>Gets or sets velocity Y.</summary>
        public float Vy { get; set; }

        /// <summary>Gets or sets remaining lifetime.</summary>
        public float Life { get; set; } = 1.25f;

        /// <summary>Gets or sets whether the shot belongs to enemies.</summary>
        public bool Hostile { get; set; }

        /// <summary>Gets or sets damage dealt on hit.</summary>
        public int Damage { get; set; } = 1;

        /// <summary>Gets or sets collision radius.</summary>
        public float Radius { get; set; } = 6f;

        /// <summary>Gets or sets the bullet sprite index (1..7).</summary>
        public int SpriteIndex { get; set; } = 4;

        /// <summary>Gets or sets trail timer.</summary>
        public float TrailTimer { get; set; }
    }

    /// <summary>One collectible pickup.</summary>
    public sealed class RuinsPickup
    {
        /// <summary>Gets or sets center X.</summary>
        public float X { get; set; }

        /// <summary>Gets or sets center Y.</summary>
        public float Y { get; set; }

        /// <summary>Gets or sets whether this pickup is a heart (legacy compatibility).</summary>
        public bool IsHeart
        {
            get => Kind == RuinsPickupKind.Heart;
            set => Kind = value ? RuinsPickupKind.Heart : RuinsPickupKind.Coin;
        }

        /// <summary>Gets or sets pickup kind.</summary>
        public RuinsPickupKind Kind { get; set; }

        /// <summary>Gets or sets elapsed lifetime.</summary>
        public float Age { get; set; }

        /// <summary>Gets or sets total lifetime.</summary>
        public float Lifetime { get; set; } = 22f;

        /// <summary>Gets or sets velocity X.</summary>
        public float Vx { get; set; }

        /// <summary>Gets or sets velocity Y.</summary>
        public float Vy { get; set; }

        /// <summary>Gets or sets whether the pickup was collected.</summary>
        public bool Collected { get; set; }

        /// <summary>Gets whether the pickup is still active.</summary>
        public bool IsActive => !Collected && Age < Lifetime;
    }

    /// <summary>Delayed spawn marker signalizing an enemy arriving through a portal.</summary>
    public sealed class RuinsPendingSpawn
    {
        /// <summary>Gets or sets enemy kind.</summary>
        public RuinsEnemyKind Kind { get; set; }

        /// <summary>Gets or sets spawn X.</summary>
        public float X { get; set; }

        /// <summary>Gets or sets spawn Y.</summary>
        public float Y { get; set; }

        /// <summary>Gets or sets remaining delay.</summary>
        public float Delay { get; set; }

        /// <summary>Gets or sets initial delay for portal animation normalization.</summary>
        public float TotalDelay { get; set; } = 1f;
    }

    /// <summary>Complete definition of one dungeon level.</summary>
    public sealed class RuinsDungeonDef
    {
        /// <summary>Gets or sets one-based dungeon number.</summary>
        public int Number { get; set; }

        /// <summary>Gets or sets display name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets subtitle.</summary>
        public string Subtitle { get; set; } = string.Empty;

        /// <summary>Gets or sets intro banner text.</summary>
        public string IntroText { get; set; } = string.Empty;

        /// <summary>Gets or sets floor tile resource.</summary>
        public string FloorResource { get; set; } = string.Empty;

        /// <summary>Gets or sets wall tile resource.</summary>
        public string WallResource { get; set; } = string.Empty;

        /// <summary>Gets or sets floor tile tint.</summary>
        public Color FloorTint { get; set; } = new Color(255, 255, 255, 255);

        /// <summary>Gets or sets wall tile tint.</summary>
        public Color WallTint { get; set; } = new Color(255, 255, 255, 255);

        /// <summary>Gets or sets UI accent color.</summary>
        public Color Accent { get; set; } = new Color(255, 220, 140, 255);

        /// <summary>Gets or sets decoration resource paths.</summary>
        public string[] DecorPool { get; set; } = Array.Empty<string>();

        /// <summary>Gets or sets enemy archetypes available in the dungeon.</summary>
        public RuinsEnemyKind[] EnemyPool { get; set; } = Array.Empty<RuinsEnemyKind>();

        /// <summary>Gets or sets the number of rounds/encounters.</summary>
        public int Rounds { get; set; } = 2;

        /// <summary>Gets or sets deterministic generation seed.</summary>
        public uint Seed { get; set; } = 1u;
    }
}
