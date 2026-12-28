namespace Alis.Sample.King.Platform
{
    /// <summary>
    ///     Collectible coin placed in a platformer level.
    /// </summary>
    public sealed class KingCoin
    {
        /// <summary>Gets or sets center X.</summary>
        public float X { get; set; }

        /// <summary>Gets or sets center Y.</summary>
        public float Y { get; set; }

        /// <summary>Gets or sets whether the coin was collected.</summary>
        public bool Collected { get; set; }
    }
}