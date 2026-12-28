// --------------------------------------------------------------------------
//  File:BeatTypes.cs
//  Alis: NEON RAMPAGE - shared enums, constants and small value types
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using Alis.Core.Aspect.Math.Shapes.Rectangle;

namespace Alis.Sample.BeatEmUp
{
    /// <summary>All screens of the game flow.</summary>
    public enum BeatScreen
    {
        /// <summary>Animated title screen.</summary>
        Title,

        /// <summary>Short narrative introduction.</summary>
        Story,

        /// <summary>Character selection.</summary>
        CharacterSelect,

        /// <summary>Options (volumes and key bindings).</summary>
        Options,

        /// <summary>Active gameplay.</summary>
        Playing,

        /// <summary>Paused gameplay.</summary>
        Paused,

        /// <summary>Zone cleared transition.</summary>
        LevelComplete,

        /// <summary>Run failed.</summary>
        GameOver,

        /// <summary>All five zones cleared.</summary>
        Victory
    }

    /// <summary>Visual theme of each level.</summary>
    public enum BeatTheme
    {
        /// <summary>Downtown city streets.</summary>
        DowntownStreets,

        /// <summary>Underground subway station.</summary>
        UndergroundSubway,

        /// <summary>Industrial district.</summary>
        IndustrialDistrict,

        /// <summary>Black Veil headquarters.</summary>
        BlackVeilHeadquarters,

        /// <summary>Rooftop showdown.</summary>
        RooftopShowdown
    }

    /// <summary>Unified combat state for players and enemies.</summary>
    public enum FighterState
    {
        /// <summary>Standing still.</summary>
        Neutral,

        /// <summary>Walking or running.</summary>
        Moving,

        /// <summary>Executing an attack animation.</summary>
        Attacking,

        /// <summary>Holding block.</summary>
        Blocking,

        /// <summary>Dashing.</summary>
        Dashing,

        /// <summary>Rising or hovering in a jump.</summary>
        Jumping,

        /// <summary>Launched or airborne from an uppercut/knockback.</summary>
        Airborne,

        /// <summary>Falling toward the ground.</summary>
        Falling,

        /// <summary>Brief hit-stun.</summary>
        Hurt,

        /// <summary>Stunned and unable to act.</summary>
        Stunned,

        /// <summary>Being pushed by knockback.</summary>
        Knockback,

        /// <summary>Getting back up or recovering.</summary>
        Recovering,

        /// <summary>Held by a grappler and mashing escape.</summary>
        Grabbed,

        /// <summary>Defeated.</summary>
        Dead
    }

    /// <summary>AI planning states for enemies.</summary>
    public enum EnemyAiState
    {
        /// <summary>Waiting at spawn.</summary>
        Idle,

        /// <summary>Patrolling slowly.</summary>
        Patrol,

        /// <summary>Closing distance to the player.</summary>
        Chase,

        /// <summary>Aligning depth and looking for an attack slot.</summary>
        Approach,

        /// <summary>Executing an attack.</summary>
        Attack,

        /// <summary>Reacting to damage.</summary>
        Hurt,

        /// <summary>Pushed by knockback.</summary>
        Knockback,

        /// <summary>Stunned briefly.</summary>
        Stunned,

        /// <summary>Knocked down.</summary>
        Fall,

        /// <summary>Standing back up.</summary>
        GetUp,

        /// <summary>Guarding.</summary>
        Block,

        /// <summary>Backing away to reset spacing.</summary>
        Retreat,

        /// <summary>Defeated.</summary>
        Dead
    }

    /// <summary>Enemy archetypes.</summary>
    public enum EnemyKind
    {
        /// <summary>Basic street thug.</summary>
        StreetThug,

        /// <summary>Fast runner.</summary>
        Runner,

        /// <summary>Heavy bruiser.</summary>
        Bruiser,

        /// <summary>Grapple specialist.</summary>
        Grappler,

        /// <summary>Final boss The Executioner.</summary>
        Boss
    }

    /// <summary>Attack identifiers shared by players, enemies and the boss.</summary>
    public enum AttackId
    {
        /// <summary>Light attack 1.</summary>
        PlayerLight1,

        /// <summary>Light attack 2.</summary>
        PlayerLight2,

        /// <summary>Light attack 3.</summary>
        PlayerLight3,

        /// <summary>Heavy attack.</summary>
        PlayerHeavy,

        /// <summary>Uppercut launcher.</summary>
        PlayerUppercut,

        /// <summary>Dash attack.</summary>
        PlayerDashAttack,

        /// <summary>Air attack.</summary>
        PlayerJumpAttack,

        /// <summary>Enemy light strike.</summary>
        EnemyLight,

        /// <summary>Enemy heavy strike.</summary>
        EnemyHeavy,

        /// <summary>Grappler grab.</summary>
        EnemyGrab,

        /// <summary>Boss heavy punch.</summary>
        BossHeavyPunch,

        /// <summary>Boss ground slam.</summary>
        BossGroundSlam,

        /// <summary>Boss charge attack.</summary>
        BossChargeAttack,

        /// <summary>Boss double strike.</summary>
        BossDoubleStrike,

        /// <summary>Boss rage shockwave.</summary>
        BossRageShockwave
    }

    /// <summary>Knockback response classes.</summary>
    public enum KnockbackType
    {
        /// <summary>No knockback.</summary>
        None,

        /// <summary>Small push.</summary>
        Light,

        /// <summary>Moderate push and brief stun.</summary>
        Medium,

        /// <summary>Large push and knockdown.</summary>
        Heavy,

        /// <summary>Vertical launch into the air.</summary>
        Launch
    }

    /// <summary>Attack animation identifiers.</summary>
    public enum AnimationId
    {
        /// <summary>Player idle.</summary>
        Idle,

        /// <summary>Player walk.</summary>
        Walk,

        /// <summary>Player run.</summary>
        Run,

        /// <summary>Player jump.</summary>
        Jump,

        /// <summary>Player jump attack.</summary>
        JumpAttack,

        /// <summary>Player light 1.</summary>
        LightAttack1,

        /// <summary>Player light 2.</summary>
        LightAttack2,

        /// <summary>Player light 3.</summary>
        LightAttack3,

        /// <summary>Player heavy attack.</summary>
        HeavyAttack,

        /// <summary>Player uppercut.</summary>
        Uppercut,

        /// <summary>Player dash.</summary>
        Dash,

        /// <summary>Player dash attack.</summary>
        DashAttack,

        /// <summary>Player hurt.</summary>
        Hurt,

        /// <summary>Player knockback.</summary>
        Knockback,

        /// <summary>Player fall.</summary>
        Fall,

        /// <summary>Player get up.</summary>
        GetUp,

        /// <summary>Player block.</summary>
        Block,

        /// <summary>Player death.</summary>
        Death,

        /// <summary>Player victory.</summary>
        Victory,

        /// <summary>Enemy idle.</summary>
        EnemyIdle,

        /// <summary>Enemy walk.</summary>
        EnemyWalk,

        /// <summary>Enemy light attack.</summary>
        EnemyAttackLight,

        /// <summary>Enemy heavy attack.</summary>
        EnemyAttackHeavy,

        /// <summary>Enemy grab.</summary>
        EnemyGrab,

        /// <summary>Enemy hurt.</summary>
        EnemyHurt,

        /// <summary>Enemy knockback.</summary>
        EnemyKnockback,

        /// <summary>Enemy fall.</summary>
        EnemyFall,

        /// <summary>Enemy get up.</summary>
        EnemyGetUp,

        /// <summary>Enemy block.</summary>
        EnemyBlock,

        /// <summary>Enemy dead.</summary>
        EnemyDead,

        /// <summary>Boss idle.</summary>
        BossIdle,

        /// <summary>Boss walk.</summary>
        BossWalk,

        /// <summary>Boss heavy punch.</summary>
        BossPunch,

        /// <summary>Boss ground slam.</summary>
        BossSlam,

        /// <summary>Boss charge.</summary>
        BossCharge,

        /// <summary>Boss double strike.</summary>
        BossDouble,

        /// <summary>Boss rage roar.</summary>
        BossRage,

        /// <summary>Boss hurt.</summary>
        BossHurt,

        /// <summary>Boss knockback.</summary>
        BossKnockback,

        /// <summary>Boss dead.</summary>
        BossDead
    }

    /// <summary>Destructible / throwable prop types.</summary>
    public enum PropType
    {
        /// <summary>Wooden crate.</summary>
        Crate,

        /// <summary>Explosive red barrel.</summary>
        Barrel,

        /// <summary>Metal trash can.</summary>
        TrashCan,

        /// <summary>Traffic cone.</summary>
        Cone
    }

    /// <summary>Pickup kinds dropped by props and enemies.</summary>
    public enum PickupKind
    {
        /// <summary>Restores health.</summary>
        Health,

        /// <summary>Restores energy.</summary>
        Energy,

        /// <summary>Adds score.</summary>
        Score
    }

    /// <summary>Logical input actions that can be rebound in the options menu.</summary>
    public enum BeatInputAction
    {
        /// <summary>Move up (decrease depth).</summary>
        MoveUp,

        /// <summary>Move down (increase depth).</summary>
        MoveDown,

        /// <summary>Move left.</summary>
        MoveLeft,

        /// <summary>Move right.</summary>
        MoveRight,

        /// <summary>Light attack.</summary>
        LightAttack,

        /// <summary>Heavy attack.</summary>
        HeavyAttack,

        /// <summary>Dash.</summary>
        Dash,

        /// <summary>Jump.</summary>
        Jump,

        /// <summary>Block.</summary>
        Block,

        /// <summary>Pick up or throw object.</summary>
        Interact
    }

    /// <summary>Single frame input snapshot consumed by the simulation.</summary>
    public struct PlayerInput
    {
        /// <summary>Horizontal movement axis in [-1, 1].</summary>
        public float MoveX;

        /// <summary>Vertical depth movement axis in [-1, 1].</summary>
        public float MoveY;

        /// <summary>Whether block is held.</summary>
        public bool BlockHeld;

        /// <summary>Whether sprint (run) is held.</summary>
        public bool RunHeld;

        /// <summary>Pressed light attack edge.</summary>
        public bool LightPressed;

        /// <summary>Pressed heavy attack edge.</summary>
        public bool HeavyPressed;

        /// <summary>Pressed dash edge.</summary>
        public bool DashPressed;

        /// <summary>Pressed jump edge.</summary>
        public bool JumpPressed;

        /// <summary>Pressed interact edge.</summary>
        public bool InteractPressed;

        /// <summary>Pressed pause/Start edge.</summary>
        public bool PausePressed;
    }

    /// <summary>Global configuration constants for the sample.</summary>
    public static class BeatConfig
    {
        /// <summary>Logical viewport width.</summary>
        public const float DesignWidth = 1280f;

        /// <summary>Logical viewport height.</summary>
        public const float DesignHeight = 720f;

        /// <summary>Top playable depth boundary (feet Y).</summary>
        public const float LaneTop = 438f;

        /// <summary>Bottom playable depth boundary (feet Y).</summary>
        public const float LaneBottom = 652f;

        /// <summary>Center of the playable depth lane.</summary>
        public const float LaneCenter = (LaneTop + LaneBottom) * 0.5f;

        /// <summary>Left stage boundary.</summary>
        public const float StageLeft = 28f;

        /// <summary>Right stage margin.</summary>
        public const float StageRightMargin = 42f;

        /// <summary>Gravity applied to vertical jumps and launches.</summary>
        public const float Gravity = 1350f;

        /// <summary>Maximum simultaneous particles.</summary>
        public const int MaxParticles = 1024;

        /// <summary>Maximum simultaneous active enemy attackers.</summary>
        public const int MaxEnemyAttackers = 2;

        /// <summary>Number of player lives per run.</summary>
        public const int InitialLives = 3;

        /// <summary>Player respawn invulnerability time.</summary>
        public const float RespawnInvulnerability = 2.0f;

        /// <summary>Sprite display width for normal fighters.</summary>
        public const float FighterDrawWidth = 96f;

        /// <summary>Sprite display height for normal fighters.</summary>
        public const float FighterDrawHeight = 144f;

        /// <summary>Boss sprite display width.</summary>
        public const float BossDrawWidth = 144f;

        /// <summary>Boss sprite display height.</summary>
        public const float BossDrawHeight = 216f;
    }

    /// <summary>Small geometry helpers built on ALIS math primitives.</summary>
    public static class BeatGeometry
    {
        /// <summary>Tests whether two axis-aligned rectangles overlap.</summary>
        /// <param name="a">First rectangle.</param>
        /// <param name="b">Second rectangle.</param>
        /// <returns>True when the rectangles intersect.</returns>
        public static bool Overlaps(RectangleF a, RectangleF b)
        {
            return a.X < b.X + b.W && a.X + a.W > b.X && a.Y < b.Y + b.H && a.Y + a.H > b.Y;
        }

        /// <summary>Tests whether a point is inside a rectangle.</summary>
        /// <param name="rect">Rectangle.</param>
        /// <param name="x">Point X.</param>
        /// <param name="y">Point Y.</param>
        /// <returns>True when inside.</returns>
        public static bool Contains(RectangleF rect, float x, float y)
        {
            return x >= rect.X && x <= rect.X + rect.W && y >= rect.Y && y <= rect.Y + rect.H;
        }

        /// <summary>Clamps a value to a range.</summary>
        /// <param name="value">Value to clamp.</param>
        /// <param name="min">Lower bound.</param>
        /// <param name="max">Upper bound.</param>
        /// <returns>Clamped value.</returns>
        public static float Clamp(float value, float min, float max)
        {
            return value < min ? min : value > max ? max : value;
        }

        /// <summary>Creates a rectangle from center and size.</summary>
        /// <param name="centerX">Center X.</param>
        /// <param name="centerY">Center Y.</param>
        /// <param name="width">Width.</param>
        /// <param name="height">Height.</param>
        /// <returns>Rectangle.</returns>
        public static RectangleF Rect(float centerX, float centerY, float width, float height)
        {
            return new RectangleF(centerX - width * 0.5f, centerY - height * 0.5f, width, height);
        }

        /// <summary>Linearly interpolates two floats.</summary>
        /// <param name="from">Start value.</param>
        /// <param name="to">End value.</param>
        /// <param name="t">Interpolation factor.</param>
        /// <returns>Interpolated value.</returns>
        public static float Lerp(float from, float to, float t)
        {
            return from + (to - from) * t;
        }

        /// <summary>Computes horizontal distance.</summary>
        /// <param name="x1">First X.</param>
        /// <param name="y1">First Y.</param>
        /// <param name="x2">Second X.</param>
        /// <param name="y2">Second Y.</param>
        /// <returns>Euclidean distance.</returns>
        public static float Distance(float x1, float y1, float x2, float y2)
        {
            float dx = x2 - x1;
            float dy = y2 - y1;
            return (float) Math.Sqrt(dx * dx + dy * dy);
        }
    }
}
