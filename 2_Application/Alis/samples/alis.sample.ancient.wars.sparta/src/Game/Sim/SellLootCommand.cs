namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>Sells recovered loot stock (single piece or batch) for half its value.</summary>
    public sealed class SellLootCommand : SimCommand
    {
        /// <summary>Equipment id to sell.</summary>
        public string EquipmentId { get; set; } = string.Empty;
        /// <summary>Number of copies to sell (for example 1 or 5).</summary>
        public int Amount { get; set; } = 1;
    }
}