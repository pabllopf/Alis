namespace Alis.Sample.Egg
{
    /// <summary>
    ///     Identifies which screen the Egg cooking sample is showing.
    /// </summary>
    public enum EggScreen
    {
        /// <summary>Main menu.</summary>
        Menu,

        /// <summary>Egg type selection before cracking the egg into the pan.</summary>
        ChoosingEgg,

        /// <summary>Whole egg waiting to be cracked into the frying pan.</summary>
        Cracking,

        /// <summary>Egg is cooking in the pan while the player controls heat by moving the pan.</summary>
        Cooking,

        /// <summary>Result summary after serving or burning an egg.</summary>
        RoundResult,

        /// <summary>Paused run.</summary>
        Paused,

        /// <summary>Finished run.</summary>
        GameOver
    }
}