using Alis.Sample.Ancient.Wars.Sparta.Game.Localization;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Data
{
    /// <summary>Raw mission objective descriptor.</summary>
    public sealed class ObjectiveDef
    {
        public string Id { get; set; } = string.Empty;
        public bool Primary { get; set; }
        public string Kind { get; set; } = string.Empty; // DestroyAll | CollectResource | ProtectBuilding | KillHero | SurviveTime | Escort | CaptureArea
        public string Building { get; set; } = string.Empty;
        public string Unit { get; set; } = string.Empty;
        public int Owner { get; set; }
        public int Col { get; set; }
        public int Row { get; set; }
        public float Radius { get; set; }
        public string Resource { get; set; } = string.Empty;
        public float Amount { get; set; }
        public bool Sequential { get; set; }
        public LocalizedText Text { get; set; } = new LocalizedText();
        public RewardDef Reward { get; set; }
    }
}