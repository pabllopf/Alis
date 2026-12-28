// --------------------------------------------------------------------------
//  File:TowerConfig.cs
//  Alis: Tower Defense - Last Bastion - global layout, balance and capacity constants
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

namespace Alis.Sample.TowerDefense
{
    /// <summary>
    ///     Central configuration for the Last Bastion tower defense sample. The logical canvas is
    ///     640x360 so the pixel art scales cleanly to the 1280x720 host window.
    /// </summary>
    public static class TowerConfig
    {
        /// <summary>Logical design width in pixels.</summary>
        public const float DesignWidth = 640f;

        /// <summary>Logical design height in pixels.</summary>
        public const float DesignHeight = 360f;

        /// <summary>Top HUD height in pixels.</summary>
        public const float HudHeight = 34f;

        /// <summary>Bottom build panel top in pixels.</summary>
        public const float BuildPanelTop = 294f;

        /// <summary>Bottom build panel height in pixels.</summary>
        public const float BuildPanelHeight = 66f;

        /// <summary>Grid width in cells.</summary>
        public const int GridColumns = 32;

        /// <summary>Grid height in cells.</summary>
        public const int GridRows = 13;

        /// <summary>Default cell size in pixels.</summary>
        public const float GridTileSize = 20f;

        /// <summary>Default map left origin.</summary>
        public const float MapOriginX = 0f;

        /// <summary>Default map top origin (below the HUD).</summary>
        public const float MapOriginY = 34f;

        /// <summary>Starting gold for a new run.</summary>
        public const int StartingGold = 300;

        /// <summary>Maximum fortress health.</summary>
        public const int BaseMaxHealth = 20;

        /// <summary>Default refund fraction when selling a tower.</summary>
        public const float DefaultSellRatio = 0.7f;

        /// <summary>Duration of the dark mage curse applied to the fortress.</summary>
        public const float CurseDuration = 6f;

        /// <summary>Damage multiplier while the dark curse is active.</summary>
        public const float CurseDamageMultiplier = 1.5f;

        /// <summary>Maximum length of an ice slow in seconds (slows refresh, never accumulate forever).</summary>
        public const float MaxSlowDuration = 3f;

        /// <summary>Seconds between boss roar attacks that disable nearby towers.</summary>
        public const float BossSpecialInterval = 7f;

        /// <summary>Boss roar stun radius around the boss.</summary>
        public const float BossStunRadius = 72f;

        /// <summary>Boss roar tower disable duration.</summary>
        public const float BossStunDuration = 1.5f;

        /// <summary>Maximum simultaneous living enemies.</summary>
        public const int MaxEnemies = 120;

        /// <summary>Maximum towers the player can place.</summary>
        public const int MaxTowers = 48;

        /// <summary>Maximum active projectiles (visuals included).</summary>
        public const int MaxProjectiles = 200;

        /// <summary>Particle capacity for the ALIS ParticleSystem.</summary>
        public const int ParticleCapacity = 1500;

        /// <summary>Maximum game speed setting.</summary>
        public const int MaxGameSpeed = 3;

        /// <summary>Attack animation windup before a tower releases its shot.</summary>
        public const float AttackWindupSeconds = 0.12f;

        /// <summary>Maximum floating combat texts kept live.</summary>
        public const int MaxFloatingTexts = 48;

        /// <summary>Initial time before wave one auto-starts.</summary>
        public const float InitialPreparationSeconds = 10f;
    }
}
