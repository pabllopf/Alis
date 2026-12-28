namespace Alis.Sample.Egg
{
    /// <summary>
    ///     Static definition for one egg type available in the cooking game.
    /// </summary>
    public sealed class EggTypeInfo
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="EggTypeInfo"/> class
        /// </summary>
        /// <param name="type">The type</param>
        /// <param name="name">The name</param>
        /// <param name="description">The description</param>
        /// <param name="basePoints">The base points</param>
        /// <param name="perfectMin">The perfect min</param>
        /// <param name="perfectMax">The perfect max</param>
        /// <param name="burnAt">The burn at</param>
        /// <param name="heatRate">The heat rate</param>
        internal EggTypeInfo(EggType type, string name, string description, int basePoints,
            float perfectMin, float perfectMax, float burnAt, float heatRate)
        {
            Type = type;
            Name = name;
            Description = description;
            BasePoints = basePoints;
            PerfectMin = perfectMin;
            PerfectMax = perfectMax;
            BurnAt = burnAt;
            HeatRate = heatRate;
        }

        /// <summary>Gets the egg type identifier.</summary>
        public EggType Type { get; }

        /// <summary>Gets the display name.</summary>
        public string Name { get; }

        /// <summary>Gets the short cooking description.</summary>
        public string Description { get; }

        /// <summary>Gets the base points awarded for a perfect egg.</summary>
        public int BasePoints { get; }

        /// <summary>Gets the minimum doneness for the perfect window.</summary>
        public float PerfectMin { get; }

        /// <summary>Gets the maximum doneness for the perfect window.</summary>
        public float PerfectMax { get; }

        /// <summary>Gets the doneness where the egg burns.</summary>
        public float BurnAt { get; }

        /// <summary>Gets how quickly this egg type cooks at the same heat.</summary>
        public float HeatRate { get; }

        /// <summary>Gets the midpoint of the perfect doneness window.</summary>
        public float PerfectCenter => (PerfectMin + PerfectMax) * 0.5f;
    }
}