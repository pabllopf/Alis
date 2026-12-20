namespace Alis.Sample.Ancient.Wars.Sparta.Game.Data
{
    /// <summary>Raw resource node descriptor.</summary>
    public sealed class NodeDef
    {
        public string Kind { get; set; } = "wood"; // wood | gold
        public int Col { get; set; }
        public int Row { get; set; }
        public int Amount { get; set; }
    }
}