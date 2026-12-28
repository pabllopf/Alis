// --------------------------------------------------------------------------
//  File:RogueModels.cs
//  Alis: Rogue sample - screens, entities, pickups, effects and inventory rows
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using Alis.Core.Aspect.Math.Definition;

namespace Alis.Sample.Rogue
{
    /// <summary>Identifies which screen the Rogue sample is showing.</summary>
    public enum RogueScreen
    {
        /// <summary>Main menu.</summary>
        Menu,

        /// <summary>Active dungeon floor.</summary>
        Playing,

        /// <summary>Paused floor.</summary>
        Paused,

        /// <summary>Finished run.</summary>
        GameOver,

        /// <summary>Dungeon cleared.</summary>
        Victory,

        /// <summary>Level-up upgrade choice screen.</summary>
        LevelUp,

        /// <summary>Equipment and backpack screen.</summary>
        Inventory,

        /// <summary>Controls and rules screen.</summary>
        Help
    }

    /// <summary>Four cardinal facing directions matching the player sprite rows.</summary>
    public enum RogueDirection
    {
        /// <summary>Facing down (front row).</summary>
        Down,

        /// <summary>Facing left (left profile row).</summary>
        Left,

        /// <summary>Facing up (back row).</summary>
        Up,

        /// <summary>Facing right (right profile row).</summary>
        Right
    }

    /// <summary>Enemy archetypes.</summary>
    public enum RogueEnemyKind
    {
        /// <summary>Fast weak melee enemy.</summary>
        Goblin,

        /// <summary>Sturdy melee skeleton.</summary>
        Skeleton,

        /// <summary>Ranged cultist that fires shadow bolts.</summary>
        Cultist,

        /// <summary>Slow heavy melee brute.</summary>
        Brute,

        /// <summary>Final floor boss with ranged spread attacks.</summary>
        Boss,

        /// <summary>Fast weak giant rat that swarms in packs.</summary>
        Rat,

        /// <summary>Floating spectral caster that fires shadow orbs.</summary>
        Wraith
    }

    /// <summary>Types of items dropped by defeated enemies.</summary>
    public enum RogueDropKind
    {
        /// <summary>Gold coins.</summary>
        Gold,

        /// <summary>Healing potions.</summary>
        Potion,

        /// <summary>Equipment item.</summary>
        Equipment
    }

    /// <summary>Gameplay events emitted for audio and particle feedback.</summary>
    public enum RogueEvent
    {
        /// <summary>No event.</summary>
        None,
        /// <summary>A melee attack swing started or missed.</summary>
        Attack,
        /// <summary>An enemy took damage.</summary>
        Hit,
        /// <summary>An enemy was defeated.</summary>
        EnemyDied,
        /// <summary>The floor boss was defeated.</summary>
        BossDied,
        /// <summary>The player took damage.</summary>
        Hurt,
        /// <summary>A healing potion was consumed.</summary>
        Potion,
        /// <summary>A relic treasure was collected.</summary>
        Treasure,
        /// <summary>Gold was picked up.</summary>
        PickupGold,
        /// <summary>A potion pickup was collected.</summary>
        PickupPotion,
        /// <summary>Equipment was picked up.</summary>
        PickupItem,
        /// <summary>A supply chest was opened.</summary>
        Chest,
        /// <summary>The hero gained a level.</summary>
        LevelUp,
        /// <summary>The run ended in defeat.</summary>
        GameOver,
        /// <summary>The final floor was cleared.</summary>
        Victory,
        /// <summary>The hero descended to the next floor.</summary>
        Stairs,
        /// <summary>An enemy fired a ranged projectile.</summary>
        EnemyShot
    }

    /// <summary>Kinds of transient visual effects.</summary>
    public enum RogueEffectKind
    {
        /// <summary>Whirlwind slash ring.</summary>
        Whirlwind,

        /// <summary>Blink dash trail.</summary>
        Blink,

        /// <summary>Enemy death burst.</summary>
        Death,

        /// <summary>Projectile impact spark.</summary>
        Impact,

        /// <summary>Healing glow.</summary>
        Heal,

        /// <summary>Level-up burst.</summary>
        LevelUp
    }

    /// <summary>Dungeon visual themes per floor.</summary>
    public enum RogueTheme
    {
        /// <summary>Mossy cellar floor.</summary>
        Cellar,

        /// <summary>Flooded blue halls.</summary>
        FloodedHalls,

        /// <summary>Ember-red catacombs.</summary>
        EmberCatacombs,

        /// <summary>Dark royal throne of ash.</summary>
        ThroneOfAsh
    }

    /// <summary>One relic bloom pickup on the current dungeon floor.</summary>
    public sealed class RogueTreasure
    {
        /// <summary>Gets or sets center X.</summary>
        public float X { get; set; }

        /// <summary>Gets or sets center Y.</summary>
        public float Y { get; set; }

        /// <summary>Gets or sets whether the treasure was collected.</summary>
        public bool Collected { get; set; }
    }

    /// <summary>One dungeon enemy.</summary>
    public sealed class RogueEnemy
    {
        /// <summary>Gets or sets center X.</summary>
        public float X { get; set; }

        /// <summary>Gets or sets center Y.</summary>
        public float Y { get; set; }

        /// <summary>Gets or sets remaining health.</summary>
        public int Health { get; set; } = 2;

        /// <summary>Gets or sets maximum health.</summary>
        public int MaxHealth { get; set; } = 2;

        /// <summary>Gets or sets whether the enemy is alive.</summary>
        public bool Alive { get; set; } = true;

        /// <summary>Gets or sets patrol direction X.</summary>
        public float PatrolX { get; set; } = 1f;

        /// <summary>Gets or sets the visual tile row index (legacy compatibility).</summary>
        public int Kind { get; set; }

        /// <summary>Gets or sets the enemy archetype.</summary>
        public RogueEnemyKind Type { get; set; }

        /// <summary>Gets or sets melee contact damage.</summary>
        public int AttackDamage { get; set; } = 1;

        /// <summary>Gets or sets movement speed in pixels per second.</summary>
        public float MoveSpeed { get; set; } = 70f;

        /// <summary>Gets or sets experience awarded on defeat.</summary>
        public int Experience { get; set; } = 8;

        /// <summary>Gets or sets gold dropped on defeat.</summary>
        public int GoldDrop { get; set; } = 3;

        /// <summary>Gets or sets score awarded on defeat.</summary>
        public int ScoreValue { get; set; } = 35;

        /// <summary>Gets or sets the distance at which the enemy pursues the hero.</summary>
        public float AggroRange { get; set; } = 280f;

        /// <summary>Gets or sets the distance at which the enemy shoots projectiles.</summary>
        public float RangedRange { get; set; }

        /// <summary>Gets or sets the interval between ranged attacks.</summary>
        public float RangedCooldown { get; set; }

        /// <summary>Gets or sets remaining time until the next ranged attack.</summary>
        public float RangedTimer { get; set; }

        /// <summary>Gets or sets whether this enemy uses ranged attacks.</summary>
        public bool RangedAttack { get; set; }

        /// <summary>Gets or sets the melee contact reach.</summary>
        public float ContactRange { get; set; } = 34f;

        /// <summary>Gets or sets the collision radius.</summary>
        public float Radius { get; set; } = 14f;

        /// <summary>Gets or sets remaining hit flash time for rendering.</summary>
        public float HitFlash { get; set; }

        /// <summary>Gets whether this enemy is the final floor boss.</summary>
        public bool IsBoss => Type == RogueEnemyKind.Boss;
    }

    /// <summary>Interactable supply chest placed on the floor.</summary>
    public sealed class RogueChest
    {
        /// <summary>Gets or sets center X.</summary>
        public float X { get; set; }

        /// <summary>Gets or sets center Y.</summary>
        public float Y { get; set; }

        /// <summary>Gets or sets whether the chest was opened.</summary>
        public bool Opened { get; set; }

        /// <summary>Gets or sets the equipment contained in the chest.</summary>
        public RogueItem Item { get; set; }

        /// <summary>Gets or sets the gold contained in the chest.</summary>
        public int Gold { get; set; }
    }

    /// <summary>Collectible drop spawned by defeated enemies.</summary>
    public sealed class RogueDrop
    {
        /// <summary>Gets or sets center X.</summary>
        public float X { get; set; }

        /// <summary>Gets or sets center Y.</summary>
        public float Y { get; set; }

        /// <summary>Gets or sets the drop kind.</summary>
        public RogueDropKind Kind { get; set; }

        /// <summary>Gets or sets the gold amount or potion count.</summary>
        public int Amount { get; set; }

        /// <summary>Gets or sets the equipment item when the drop is equipment.</summary>
        public RogueItem Item { get; set; }

        /// <summary>Gets or sets whether the drop was collected.</summary>
        public bool Collected { get; set; }
    }

    /// <summary>Projectile shared by enemy ranged attacks and the Shadow Bolt ability.</summary>
    public sealed class RogueProjectile
    {
        /// <summary>Gets or sets center X.</summary>
        public float X { get; set; }

        /// <summary>Gets or sets center Y.</summary>
        public float Y { get; set; }

        /// <summary>Gets or sets horizontal velocity.</summary>
        public float Vx { get; set; }

        /// <summary>Gets or sets vertical velocity.</summary>
        public float Vy { get; set; }

        /// <summary>Gets or sets damage on hit.</summary>
        public int Damage { get; set; }

        /// <summary>Gets or sets collision radius.</summary>
        public float Radius { get; set; } = 7f;

        /// <summary>Gets or sets remaining lifetime in seconds.</summary>
        public float Life { get; set; } = 2.2f;

        /// <summary>Gets or sets whether the projectile belongs to the hero.</summary>
        public bool Friendly { get; set; }
    }

    /// <summary>Transient visual effect emitted by gameplay events.</summary>
    public sealed class RogueEffect
    {
        /// <summary>Gets or sets center X.</summary>
        public float X { get; set; }

        /// <summary>Gets or sets center Y.</summary>
        public float Y { get; set; }

        /// <summary>Gets or sets effect radius.</summary>
        public float Radius { get; set; }

        /// <summary>Gets or sets remaining lifetime in seconds.</summary>
        public float Life { get; set; }

        /// <summary>Gets or sets total lifetime in seconds.</summary>
        public float MaxLife { get; set; }

        /// <summary>Gets or sets the effect kind.</summary>
        public RogueEffectKind Kind { get; set; }
    }

    /// <summary>Short-lived floating world text such as damage numbers or pickup messages.</summary>
    public sealed class RogueFloatingText
    {
        /// <summary>Gets or sets center X.</summary>
        public float X { get; set; }

        /// <summary>Gets or sets center Y.</summary>
        public float Y { get; set; }

        /// <summary>Gets or sets the literal text or localization key.</summary>
        public string Text { get; set; } = string.Empty;

        /// <summary>Gets or sets whether <see cref="Text" /> is literal instead of a localization key.</summary>
        public bool Literal { get; set; }

        /// <summary>Gets or sets optional formatting arguments for localized text.</summary>
        public object[] Args { get; set; } = Array.Empty<object>();

        /// <summary>Gets or sets text color.</summary>
        public Color Color { get; set; }

        /// <summary>Gets or sets remaining lifetime in seconds.</summary>
        public float Life { get; set; }

        /// <summary>Gets or sets total lifetime in seconds.</summary>
        public float MaxLife { get; set; }
    }

    /// <summary>Rectangular dungeon room in grid cells.</summary>
    internal sealed class RogueRoom
    {
        /// <summary>Initializes a room.</summary>
        /// <param name="x">Left cell.</param>
        /// <param name="y">Top cell.</param>
        /// <param name="width">Width in cells.</param>
        /// <param name="height">Height in cells.</param>
        public RogueRoom(int x, int y, int width, int height)
        {
            X = x;
            Y = y;
            Width = width;
            Height = height;
        }

        /// <summary>Gets left cell.</summary>
        public int X { get; }

        /// <summary>Gets top cell.</summary>
        public int Y { get; }

        /// <summary>Gets width in cells.</summary>
        public int Width { get; }

        /// <summary>Gets height in cells.</summary>
        public int Height { get; }

        /// <summary>Gets the center cell X.</summary>
        public int CenterX => X + Width / 2;

        /// <summary>Gets the center cell Y.</summary>
        public int CenterY => Y + Height / 2;

        /// <summary>Gets whether a cell lies inside the room.</summary>
        /// <param name="x">Cell X.</param>
        /// <param name="y">Cell Y.</param>
        /// <returns>True when inside.</returns>
        public bool Contains(int x, int y)
        {
            return x >= X && y >= Y && x < X + Width && y < Y + Height;
        }
    }

    /// <summary>One selectable row in the inventory screen.</summary>
    public sealed class RogueInventoryEntry
    {
        /// <summary>Gets or sets whether the row targets an equipped slot.</summary>
        public bool IsEquipped { get; set; }

        /// <summary>Gets or sets the slot when <see cref="IsEquipped" /> is true.</summary>
        public EquipmentSlot Slot { get; set; }

        /// <summary>Gets or sets the backpack index when <see cref="IsEquipped" /> is false.</summary>
        public int BackpackIndex { get; set; }

        /// <summary>Gets or sets the item represented by this row, or null for an empty slot.</summary>
        public RogueItem Item { get; set; }
    }

    /// <summary>Localization helpers for enemy names.</summary>
    public static class RogueEnemyCatalog
    {
        /// <summary>Gets the localization key of an enemy name.</summary>
        /// <param name="kind">Enemy archetype.</param>
        /// <returns>Localization key.</returns>
        public static string NameKey(RogueEnemyKind kind)
        {
            switch (kind)
            {
                case RogueEnemyKind.Skeleton:
                    return "enemy.skeleton.name";
                case RogueEnemyKind.Cultist:
                    return "enemy.cultist.name";
                case RogueEnemyKind.Brute:
                    return "enemy.brute.name";
                case RogueEnemyKind.Boss:
                    return "enemy.boss.name";
                case RogueEnemyKind.Rat:
                    return "enemy.rat.name";
                case RogueEnemyKind.Wraith:
                    return "enemy.wraith.name";
                default:
                    return "enemy.goblin.name";
            }
        }
    }
}
