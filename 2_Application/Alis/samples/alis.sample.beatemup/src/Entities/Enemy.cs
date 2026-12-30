// --------------------------------------------------------------------------
//  File:Enemy.cs
//  Alis: NEON RAMPAGE - enemy archetype entity and AI state fields
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

namespace Alis.Sample.BeatEmUp
{
    /// <summary>
    ///     One enemy combatant with archetype stats, AI planning state and attack coordination
    ///     flags. Behaviour is executed by the <c>BeatGame</c> AI partial and the coordinator.
    /// </summary>
    public class Enemy : Fighter
    {
        /// <summary>Initializes an enemy archetype.</summary>
        /// <param name="kind">Enemy archetype.</param>
        public Enemy(EnemyKind kind)
        {
            Kind = kind;
            IsPlayer = false;
            Configure(kind);
        }

        /// <summary>Gets the enemy archetype.</summary>
        public EnemyKind Kind { get; }

        /// <summary>Gets or sets the AI planning state.</summary>
        public EnemyAiState AiState { get; set; } = EnemyAiState.Idle;

        /// <summary>Gets or sets a generic AI timer.</summary>
        public float AiTimer { get; set; }

        /// <summary>Gets or sets seconds until the enemy can attack again.</summary>
        public float AttackCooldown { get; set; }

        /// <summary>Gets or sets remaining retreat behavior seconds.</summary>
        public float RetreatTimer { get; set; }

        /// <summary>Gets or sets the horizontal preferred offset around the player.</summary>
        public float PreferredOffsetX { get; set; } = 64f;

        /// <summary>Gets or sets the depth slot offset around the player.</summary>
        public float PreferredOffsetY { get; set; }

        /// <summary>Gets or sets whether this enemy currently owns an attack token.</summary>
        public bool HasAttackToken { get; set; }

        /// <summary>Gets or sets the last navigation direction used for flanking.</summary>
        public float FlankSide { get; set; } = 1f;

        /// <summary>Gets or sets the score value awarded when defeated.</summary>
        public int ScoreValue { get; set; } = 100;

        /// <summary>Gets or sets the selected attack id for the current attack.</summary>
        public AttackId SelectedAttack { get; set; }

        /// <summary>Gets whether this enemy is the boss archetype.</summary>
        public override bool IsBoss => Kind == EnemyKind.Boss;

        /// <summary>Gets or sets whether the enemy is currently holding the player in a grab.</summary>
        public bool IsGrabbing { get; set; }

        /// <summary>Gets or sets whether the boss is currently dashing in a charge attack.</summary>
        public bool IsCharging { get; set; }

        /// <summary>Gets or sets whether death score/rewards were already processed.</summary>
        public bool DeathProcessed { get; set; }

        /// <summary>Gets whether the enemy is mid telegraph (boss/AI warning).</summary>
        public bool IsTelegraphing { get; set; }

        /// <summary>Gets whether the enemy can currently start an attack.</summary>
        public bool CanAttackNow => IsAlive && AttackCooldown <= 0f && State == FighterState.Neutral &&
                                    AiState != EnemyAiState.Attack && !IsTelegraphing;

        /// <summary>
        /// Configures the kind
        /// </summary>
        /// <param name="kind">The kind</param>
        private void Configure(EnemyKind kind)
        {
            switch (kind)
            {
                case EnemyKind.Runner:
                    Name = "RUNNER";
                    MaxHealth = 30f; Health = 30f; Strength = 7f; Defense = 0f;
                    Speed = 185f; DepthSpeed = 150f; KnockbackResistance = 1f;
                    HurtboxWidth = 40f; HurtboxHeight = 108f; BodyRadius = 20f;
                    ScoreValue = 120;
                    Animations = AnimationCatalog.EnemySet(kind);
                    break;
                case EnemyKind.Bruiser:
                    Name = "BRUISER";
                    MaxHealth = 95f; Health = 95f; Strength = 14f; Defense = 4f;
                    Speed = 72f; DepthSpeed = 70f; KnockbackResistance = 0.5f;
                    HurtboxWidth = 62f; HurtboxHeight = 136f; BodyRadius = 30f;
                    ScoreValue = 250;
                    Animations = AnimationCatalog.EnemySet(kind);
                    break;
                case EnemyKind.Grappler:
                    Name = "GRAPPLER";
                    MaxHealth = 58f; Health = 58f; Strength = 10f; Defense = 2f;
                    Speed = 115f; DepthSpeed = 110f; KnockbackResistance = 0.8f;
                    HurtboxWidth = 50f; HurtboxHeight = 120f; BodyRadius = 24f;
                    ScoreValue = 180;
                    Animations = AnimationCatalog.EnemySet(kind);
                    break;
                case EnemyKind.Boss:
                    Name = "THE EXECUTIONER";
                    MaxHealth = 420f; Health = 420f; Strength = 18f; Defense = 5f;
                    Speed = 85f; DepthSpeed = 80f; KnockbackResistance = 0.25f;
                    HurtboxWidth = 86f; HurtboxHeight = 190f; BodyRadius = 38f;
                    ScoreValue = 1500;
                    Animations = AnimationCatalog.EnemySet(kind);
                    PreferredOffsetX = 110f;
                    break;
                default:
                    Name = "STREET THUG";
                    MaxHealth = 42f; Health = 42f; Strength = 8f; Defense = 1f;
                    Speed = 120f; DepthSpeed = 105f; KnockbackResistance = 1f;
                    HurtboxWidth = 44f; HurtboxHeight = 116f; BodyRadius = 22f;
                    ScoreValue = 100;
                    Animations = AnimationCatalog.EnemySet(kind);
                    break;
            }

            MaxEnergy = 100f;
            Energy = 100f;
            PlayAnimation(IsBoss ? AnimationId.BossIdle : AnimationId.EnemyIdle, true);
        }

        /// <summary>Gets a display label for the enemy's AI state.</summary>
        /// <returns>Short state label for debug overlays.</returns>
        public string DebugLabel()
        {
            return Name + " [" + AiState + "/" + State + "]";
        }
    }
}
