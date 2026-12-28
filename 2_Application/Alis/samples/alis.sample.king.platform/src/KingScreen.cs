namespace Alis.Sample.King.Platform
{
    /// <summary>
    ///     Identifies which screen the King Platform sample is showing.
    /// </summary>
    public enum KingScreen
    {
        /// <summary>Main menu.</summary>
        Menu,

        /// <summary>Active level.</summary>
        Playing,

        /// <summary>Paused level.</summary>
        Paused,

        /// <summary>Failed run.</summary>
        GameOver,

        /// <summary>Level completed with more levels remaining.</summary>
        LevelComplete,

        /// <summary>All levels completed.</summary>
        Victory
    }
}