namespace Alis.Sample.King.Platform
{
    /// <summary>
    ///     Patrolling or flying enemy placed in a platformer level.
    /// </summary>
    public sealed class KingEnemy
    {
        /// <summary>Gets or sets left X.</summary>
        public float X { get; set; }

        /// <summary>Gets or sets top Y.</summary>
        public float Y { get; set; }

        /// <summary>Gets or sets base top Y used by flying bob motion.</summary>
        public float BaseY { get; set; }

        /// <summary>Gets or sets patrol minimum X.</summary>
        public float MinX { get; set; }

        /// <summary>Gets or sets patrol maximum X.</summary>
        public float MaxX { get; set; }

        /// <summary>Gets or sets horizontal velocity.</summary>
        public float Vx { get; set; }

        /// <summary>Gets or sets whether the enemy is alive.</summary>
        public bool Alive { get; set; } = true;

        /// <summary>Gets or sets the enemy kind.</summary>
        public KingEnemyKind Kind { get; set; }

        /// <summary>Gets or sets the flight bob phase.</summary>
        public float BobPhase { get; set; }

        /// <summary>Gets or sets points awarded when stomped.</summary>
        public int Points { get; set; } = 25;
    }
}