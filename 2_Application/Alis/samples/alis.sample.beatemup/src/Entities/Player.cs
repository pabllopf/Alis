// --------------------------------------------------------------------------
//  File:Player.cs
//  Alis: NEON RAMPAGE - Ryan, the playable street brawler
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

namespace Alis.Sample.BeatEmUp
{
    /// <summary>
    ///     Ryan's runtime entity. Combat logic lives in the <c>BeatGame</c> partial files;
    ///     this entity stores stats, lives and combo/buffer/throw state.
    /// </summary>
    public sealed class Player : Fighter
    {
        /// <summary>Initializes Ryan with base stats and animations.</summary>
        public Player()
        {
            IsPlayer = true;
            Name = "RYAN";
            MaxHealth = 120f;
            Health = MaxHealth;
            MaxEnergy = 100f;
            Energy = MaxEnergy;
            Strength = 12f;
            Defense = 4f;
            Speed = 230f;
            DepthSpeed = 155f;
            KnockbackResistance = 1f;
            HurtboxWidth = 44f;
            HurtboxHeight = 120f;
            BodyRadius = 24f;
            Animations = AnimationCatalog.PlayerSet;
            PlayAnimation(AnimationId.Idle, true);
        }

        /// <summary>Gets or sets remaining lives.</summary>
        public int Lives { get; set; } = BeatConfig.InitialLives;

        /// <summary>Gets or sets the current attack chain step (0 none, 1-3 light attacks).</summary>
        public int ChainStep { get; set; }

        /// <summary>Gets or sets remaining seconds to continue the current attack chain.</summary>
        public float ChainWindow { get; set; }

        /// <summary>Gets or sets whether a light attack input is buffered.</summary>
        public bool LightBuffered { get; set; }

        /// <summary>Gets or sets whether a heavy attack input is buffered.</summary>
        public bool HeavyBuffered { get; set; }

        /// <summary>Gets or sets remaining seconds for the buffered input.</summary>
        public float BufferTimer { get; set; }

        /// <summary>Gets or sets the player's dash cooldown.</summary>
        public float DashCooldown { get; set; }

        /// <summary>Gets or sets remaining dash movement seconds.</summary>
        public float DashTimer { get; set; }

        /// <summary>Gets or sets the horizontal direction of the active dash.</summary>
        public float DashDirection { get; set; } = 1f;

        /// <summary>Gets or sets the prop currently held above the player's head.</summary>
        public Prop HeldProp { get; set; }

        /// <summary>Gets or sets remaining grab immobilization seconds.</summary>
        public float GrabTimer { get; set; }

        /// <summary>Gets or sets the enemy currently holding the player.</summary>
        public Fighter GrabbedBy { get; set; }

        /// <summary>Gets or sets remaining seconds until respawn after losing a life.</summary>
        public float RespawnTimer { get; set; }

        /// <summary>Gets or sets whether the player is waiting to respawn.</summary>
        public bool AwaitingRespawn { get; set; }

        /// <summary>Gets or sets the score of the current hit streak.</summary>
        public int ComboScore { get; set; }

        /// <summary>Gets or sets the last attack id started (for debug UI).</summary>
        public AttackId LastAttack { get; set; }

        /// <summary>Gets or sets whether the last frame pressed interact to drop/throw.</summary>
        public bool ThrowStarted { get; set; }

        /// <summary>Resets Ryan's combat state for a new run.</summary>
        public void ResetForRun()
        {
            Lives = BeatConfig.InitialLives;
            Health = MaxHealth;
            Energy = MaxEnergy;
            State = FighterState.Neutral;
            ChainStep = 0;
            ChainWindow = 0f;
            LightBuffered = false;
            HeavyBuffered = false;
            BufferTimer = 0f;
            DashCooldown = 0f;
            DashTimer = 0f;
            HeldProp = null;
            GrabTimer = 0f;
            GrabbedBy = null;
            RespawnTimer = 0f;
            AwaitingRespawn = false;
            InvulnerableTimer = 0f;
            HitFlashTimer = 0f;
            StateTimer = 0f;
            StunTimer = 0f;
            VelocityX = 0f;
            VelocityY = 0f;
            VelocityZ = 0f;
            Z = 0f;
            ComboScore = 0;
            CurrentAttack = null;
            HitboxActive = false;
            AttackHitTargets.Clear();
            Animation.Reset();
            PlayAnimation(AnimationId.Idle, true);
        }

        /// <summary>Places Ryan at a level spawn point with clean temporary state.</summary>
        /// <param name="x">Spawn X.</param>
        /// <param name="y">Spawn Y.</param>
        /// <param name="facing">Facing direction.</param>
        public void PlaceAt(float x, float y, int facing = 1)
        {
            X = x;
            Y = y;
            Z = 0f;
            Facing = facing >= 0 ? 1 : -1;
            VelocityX = 0f;
            VelocityY = 0f;
            VelocityZ = 0f;
            ChainStep = 0;
            ChainWindow = 0f;
            LightBuffered = false;
            HeavyBuffered = false;
            BufferTimer = 0f;
            DashTimer = 0f;
            State = FighterState.Neutral;
            StateTimer = 0f;
            StunTimer = 0f;
            GrabTimer = 0f;
            GrabbedBy = null;
            CancelAttack();
            IsBlocking = false;
            Animation.Reset();
            PlayAnimation(AnimationId.Idle, true);
        }
    }
}
