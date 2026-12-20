namespace Alis.Sample.Ancient.Wars.Sparta.Game.Data
{
    /// <summary>Raw initial building descriptor.</summary>
    public sealed class StartBuildingDef
    {
        public string Def { get; set; } = string.Empty;
        public int Owner { get; set; }
        public int Col { get; set; }
        public int Row { get; set; }
    }
}