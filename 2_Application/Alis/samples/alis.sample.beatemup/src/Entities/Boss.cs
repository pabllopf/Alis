// --------------------------------------------------------------------------
//  File:Boss.cs
//  Alis: NEON RAMPAGE - The Executioner boss phases and pattern state
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

namespace Alis.Sample.BeatEmUp
{
    /// <summary>
    ///     Final boss The Executioner. Adds three phases, an intro timer, pattern selection and
    ///     rage mode state on top of <see cref="Enemy" />.
    /// </summary>
    public sealed class Boss : Enemy
    {
        /// <summary>Initializes the boss.</summary>
        public Boss() : base(EnemyKind.Boss)
        {
            Phase = 1;
            IntroTimer = 0f;
            PatternTimer = 0f;
            PatternIndex = 0;
            RageTriggered = false;
            LastAttack = AttackId.BossHeavyPunch;
        }

        /// <summary>Gets or sets the current boss phase (1, 2 or 3).</summary>
        public int Phase { get; set; }

        /// <summary>Gets or sets remaining combat introduction seconds.</summary>
        public float IntroTimer { get; set; }

        /// <summary>Gets or sets whether the intro has started.</summary>
        public bool IntroStarted { get; set; }

        /// <summary>Gets or sets the delay between boss patterns.</summary>
        public float PatternTimer { get; set; }

        /// <summary>Gets or sets the rotating attack pattern index.</summary>
        public int PatternIndex { get; set; }

        /// <summary>Gets or sets whether rage mode has been triggered.</summary>
        public bool RageTriggered { get; set; }

        /// <summary>Gets or sets the most recent attack pattern selected.</summary>
        public AttackId LastAttack { get; set; }

        /// <summary>Gets or sets remaining rage presentation timer.</summary>
        public float RageFlashTimer { get; set; }

        /// <summary>Gets whether the boss is currently in the combat intro.</summary>
        public bool InIntro => IntroTimer > 0f;

        /// <summary>Gets the phase label for HUD/debug.</summary>
        public string PhaseLabel => "PHASE " + Phase + (Phase >= 3 ? " - RAGE" : string.Empty);
    }
}
