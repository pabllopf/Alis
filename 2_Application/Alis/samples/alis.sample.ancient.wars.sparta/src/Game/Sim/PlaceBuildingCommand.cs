namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>Places a new building on the grid, deducting its cost.</summary>
    public sealed class PlaceBuildingCommand : SimCommand
    {
        /// <summary>
        /// Gets or sets the value of the def id
        /// </summary>
        public string DefId { get; set; }
        /// <summary>
        /// Gets or sets the value of the col
        /// </summary>
        public int Col { get; set; }
        /// <summary>
        /// Gets or sets the value of the row
        /// </summary>
        public int Row { get; set; }
    }
}