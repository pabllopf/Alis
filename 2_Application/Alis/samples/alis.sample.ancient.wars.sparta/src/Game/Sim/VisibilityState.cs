namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>Visibility state of one map cell for a player.</summary>
    public enum VisibilityState : byte
    {
        /// <summary>Never seen by the player (hidden terrain and entities).</summary>
        Unknown = 0,

        /// <summary>Seen before but currently outside every vision radius.</summary>
        Explored = 1,

        /// <summary>Currently inside a friendly vision radius.</summary>
        Visible = 2
    }
}