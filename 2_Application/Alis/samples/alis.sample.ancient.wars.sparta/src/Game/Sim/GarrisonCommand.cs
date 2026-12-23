namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>Garrisons selected land units/artillery inside an owned wall tower or releases its current garrison.</summary>
    public sealed class GarrisonCommand : SimCommand
    {
        /// <summary>Owned tower building id.</summary>
        public int BuildingId { get; set; }
        /// <summary>Unit ids to garrison (ignored when <see cref="Ungarrison" /> is true).</summary>
        public int[] UnitIds { get; set; }
        /// <summary>True to release every unit currently garrisoned in the tower.</summary>
        public bool Ungarrison { get; set; }
    }
}
