namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>The enemy AI launched an attack wave.</summary>
    public sealed class WaveEvent : SimEvent
    {
        /// <summary>
        /// Gets or sets the value of the size
        /// </summary>
        public int Size { get; set; }
        /// <summary>
        /// Gets or sets the value of the wave number
        /// </summary>
        public int WaveNumber { get; set; }
    }
}