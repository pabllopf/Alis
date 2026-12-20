namespace Alis.Sample.Ancient.Wars.Sparta.Game.Data
{
    /// <summary>Raw initial unit descriptor.</summary>
    public sealed class StartUnitDef
    {
        public string Def { get; set; } = string.Empty;
        public int Owner { get; set; }
        public float X { get; set; }
        public float Y { get; set; }
    }
}