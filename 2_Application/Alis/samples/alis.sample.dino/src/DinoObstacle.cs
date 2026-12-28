namespace Alis.Sample.Dino
{
    /// <summary>
    ///     One obstacle in the endless-runner simulation.
    /// </summary>
    public sealed class DinoObstacle
    {
        /// <summary>Gets or sets X coordinate of the left edge.</summary>
        public float X { get; set; }

        /// <summary>Gets or sets Y coordinate of the top edge.</summary>
        public float Y { get; set; }

        /// <summary>Gets or sets obstacle width.</summary>
        public float Width { get; set; }

        /// <summary>Gets or sets obstacle height.</summary>
        public float Height { get; set; }

        /// <summary>Gets or sets whether the obstacle is a flying bird.</summary>
        public bool IsBird { get; set; }
    }
}