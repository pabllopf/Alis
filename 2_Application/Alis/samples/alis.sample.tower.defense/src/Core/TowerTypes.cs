// --------------------------------------------------------------------------
//  File:TowerTypes.cs
//  Alis: Tower Defense - Last Bastion - shared enums and small value types
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using Alis.Core.Aspect.Math.Definition;

namespace Alis.Sample.TowerDefense
{
    /// <summary>All screens of the game flow.</summary>
    public enum TowerScreen
    {
        /// <summary>Main menu with PLAY, HOW TO PLAY, OPTIONS and EXIT.</summary>
        MainMenu,

        /// <summary>Instructions and bestiary/tower guide.</summary>
        HowToPlay,

        /// <summary>Volume options (opened from main menu or pause).</summary>
        Options,

        /// <summary>Active tower defense gameplay.</summary>
        Playing,

        /// <summary>Paused gameplay overlay.</summary>
        Paused,

        /// <summary>The fortress fell.</summary>
        GameOver,

        /// <summary>All waves survived.</summary>
        Victory
    }

    /// <summary>Terrain types stored in every grid cell.</summary>
    public enum TileTerrain
    {
        /// <summary>Decorative grass, not walkable and not buildable.</summary>
        Grass,

        /// <summary>Enemy road; walkable at cost 1 and never buildable.</summary>
        Path,

        /// <summary>Lake/river water; blocks ground navigation.</summary>
        Water,

        /// <summary>Boulder/rock obstacle; blocks navigation and building.</summary>
        Rock,

        /// <summary>Build plot; buildable and walkable at higher navigation cost while empty.</summary>
        Buildable,

        /// <summary>Dense forest/cliff; blocked for navigation and building.</summary>
        Blocked,

        /// <summary>Last Bastion fortress footprint; blocks navigation and building.</summary>
        Base
    }

    /// <summary>Defensive structure archetypes.</summary>
    public enum TowerKind
    {
        /// <summary>Fast single-target physical arrows; can hit air.</summary>
        Archer,

        /// <summary>Slow explosive area damage; ground only.</summary>
        Cannon,

        /// <summary>Long-range magical homing orbs; strong against armor.</summary>
        Magic,

        /// <summary>Ice shards that damage and slow enemies.</summary>
        Ice,

        /// <summary>Instant chain lightning that hits several enemies.</summary>
        Lightning
    }

    /// <summary>Enemy archetypes in the bestiary.</summary>
    public enum EnemyKind
    {
        /// <summary>Basic low-health goblin.</summary>
        Goblin,

        /// <summary>Fast, fragile runner.</summary>
        Runner,

        /// <summary>Heavy orc with medium armor.</summary>
        Orc,

        /// <summary>Very durable armored tank resisting light projectiles.</summary>
        Tank,

        /// <summary>Flying bat that ignores ground obstacles and needs anti-air defenses.</summary>
        FlyingBat,

        /// <summary>Magic-resistant dark mage that curses the fortress if it arrives.</summary>
        DarkMage,

        /// <summary>Huge boss with high health, special roar and heavy fortress damage.</summary>
        Boss
    }

    /// <summary>Damage categories processed centrally by DamageSystem.</summary>
    public enum DamageType
    {
        /// <summary>Physical arrows and impacts, reduced by physical armor.</summary>
        Physical,

        /// <summary>Arcane magic, reduced by magic resistance.</summary>
        Magical,

        /// <summary>Cannon explosions, area damage reduced by explosive resistance.</summary>
        Explosive,

        /// <summary>Chain lightning, reduced by electric resistance.</summary>
        Electric,

        /// <summary>Ice shards, reduced by ice resistance.</summary>
        Ice
    }

    /// <summary>Target selection priority for towers.</summary>
    public enum TargetingMode
    {
        /// <summary>Enemy closest to completing its route to the fortress.</summary>
        First,

        /// <summary>Enemy furthest from the fortress.</summary>
        Last,

        /// <summary>Enemy geometrically closest to the tower.</summary>
        Closest,

        /// <summary>Enemy with the highest current health.</summary>
        Strongest
    }

    /// <summary>Projectile archetypes.</summary>
    public enum ProjectileKind
    {
        /// <summary>Archer arrow.</summary>
        Arrow,

        /// <summary>Explosive cannonball with splash damage.</summary>
        Cannonball,

        /// <summary>Homing magic orb.</summary>
        MagicOrb,

        /// <summary>Homing ice shard applying slow.</summary>
        IceShard,

        /// <summary>Instant chain lightning visual.</summary>
        Lightning
    }

    /// <summary>Enemy state machine values.</summary>
    public enum EnemyState
    {
        /// <summary>Spawning fade-in.</summary>
        Idle,

        /// <summary>Following the nav path toward the fortress.</summary>
        Walking,

        /// <summary>Attacking the Last Bastion at the end of the path.</summary>
        Attack,

        /// <summary>Brief hit reaction.</summary>
        Hurt,

        /// <summary>Defeated or leaked; death animation plays before removal.</summary>
        Dead
    }

    /// <summary>Tower animation/logic states.</summary>
    public enum TowerState
    {
        /// <summary>Scanning for targets.</summary>
        Idle,

        /// <summary>Windup/release attack animation.</summary>
        Attack,

        /// <summary>Upgrade celebration pulse.</summary>
        Upgrade,

        /// <summary>Sold/removed marker state.</summary>
        Destroyed
    }

    /// <summary>Reason why a cell cannot host a tower.</summary>
    public enum BuildBlockReason
    {
        /// <summary>Placement is valid.</summary>
        None,

        /// <summary>Cell is outside the map grid.</summary>
        OutOfBounds,

        /// <summary>Terrain is not a build plot.</summary>
        InvalidTerrain,

        /// <summary>Another tower or ground enemy occupies the cell.</summary>
        Occupied,

        /// <summary>Gold is insufficient.</summary>
        InsufficientGold,

        /// <summary>The tower would disconnect a spawn from the fortress.</summary>
        WouldBlockPath,

        /// <summary>Tower cap reached.</summary>
        TowerLimit
    }

    /// <summary>Integer grid coordinate.</summary>
    public readonly struct GridPoint : IEquatable<GridPoint>
    {
        /// <summary>Initializes a grid coordinate.</summary>
        /// <param name="x">Cell X.</param>
        /// <param name="y">Cell Y.</param>
        public GridPoint(int x, int y)
        {
            X = x;
            Y = y;
        }

        /// <summary>Gets cell X.</summary>
        public int X { get; }

        /// <summary>Gets cell Y.</summary>
        public int Y { get; }

        /// <inheritdoc />
        public bool Equals(GridPoint other)
        {
            return X == other.X && Y == other.Y;
        }

        /// <inheritdoc />
        public override bool Equals(object obj)
        {
            return obj is GridPoint other && Equals(other);
        }

        /// <inheritdoc />
        public override int GetHashCode()
        {
            return (X * 397) ^ Y;
        }

        /// <summary>Returns true when both points are equal.</summary>
        /// <param name="a">Left point.</param>
        /// <param name="b">Right point.</param>
        /// <returns>Equality result.</returns>
        public static bool operator ==(GridPoint a, GridPoint b)
        {
            return a.Equals(b);
        }

        /// <summary>Returns true when points differ.</summary>
        /// <param name="a">Left point.</param>
        /// <param name="b">Right point.</param>
        /// <returns>Inequality result.</returns>
        public static bool operator !=(GridPoint a, GridPoint b)
        {
            return !a.Equals(b);
        }

        /// <inheritdoc />
        public override string ToString()
        {
            return "(" + X + "," + Y + ")";
        }
    }

    /// <summary>Result of validating a potential tower placement.</summary>
    public readonly struct BuildValidation
    {
        /// <summary>Initializes a validation result.</summary>
        /// <param name="valid">Whether placement is allowed.</param>
        /// <param name="reason">Blocking reason when invalid.</param>
        /// <param name="cost">Tower cost.</param>
        /// <param name="canAfford">Whether current gold covers the cost.</param>
        /// <param name="message">Short UI explanation.</param>
        public BuildValidation(bool valid, BuildBlockReason reason, int cost, bool canAfford, string message)
        {
            Valid = valid;
            Reason = reason;
            Cost = cost;
            CanAfford = canAfford;
            Message = message ?? string.Empty;
        }

        /// <summary>Gets whether placement is valid.</summary>
        public bool Valid { get; }

        /// <summary>Gets the blocking reason, or None.</summary>
        public BuildBlockReason Reason { get; }

        /// <summary>Gets the tower cost.</summary>
        public int Cost { get; }

        /// <summary>Gets whether the player has enough gold.</summary>
        public bool CanAfford { get; }

        /// <summary>Gets a short player-facing explanation.</summary>
        public string Message { get; }
    }

    /// <summary>Computed stats for a tower at a given level.</summary>
    public sealed class TowerStats
    {
        /// <summary>Gets or sets damage per attack.</summary>
        public float Damage { get; set; }

        /// <summary>Gets or sets attack range in pixels.</summary>
        public float Range { get; set; }

        /// <summary>Gets or sets full attack cycle in seconds.</summary>
        public float FireInterval { get; set; }

        /// <summary>Gets or sets projectile travel speed.</summary>
        public float ProjectileSpeed { get; set; }

        /// <summary>Gets or sets area explosion radius (Cannon).</summary>
        public float SplashRadius { get; set; }

        /// <summary>Gets or sets slow strength in [0, 1] (Ice).</summary>
        public float SlowFactor { get; set; }

        /// <summary>Gets or sets slow duration in seconds (Ice).</summary>
        public float SlowDuration { get; set; }

        /// <summary>Gets or sets maximum chain targets (Lightning).</summary>
        public int ChainTargets { get; set; }

        /// <summary>Gets or sets chain jump radius (Lightning).</summary>
        public float ChainRange { get; set; }

        /// <summary>Gets or sets whether the tower can target flying enemies.</summary>
        public bool CanTargetAir { get; set; }

        /// <summary>Gets or sets damage category.</summary>
        public DamageType DamageType { get; set; }

        /// <summary>Gets attacks per second for UI display.</summary>
        public float AttacksPerSecond => FireInterval <= 0.0001f ? 0f : 1f / FireInterval;
    }

    /// <summary>Decorative map sprite placed deterministically by the map generator.</summary>
    public sealed class MapDecoration
    {
        /// <summary>Gets or sets resource path.</summary>
        public string Resource { get; set; } = string.Empty;

        /// <summary>Gets or sets world X.</summary>
        public float X { get; set; }

        /// <summary>Gets or sets world Y (anchor bottom-center).</summary>
        public float Y { get; set; }

        /// <summary>Gets or sets draw width.</summary>
        public float Width { get; set; }

        /// <summary>Gets or sets draw height.</summary>
        public float Height { get; set; }

        /// <summary>Gets or sets animation phase.</summary>
        public float Phase { get; set; }

        /// <summary>Gets or sets whether the prop sways in the wind.</summary>
        public bool Sway { get; set; }

        /// <summary>Gets or sets the decoration kind label used by tests and rendering.</summary>
        public string Tag { get; set; } = string.Empty;
    }
}
