using System;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Data
{
    /// <summary>Thrown when the game data or mission files contain invalid or inconsistent content.</summary>
    public sealed class GameDataException : Exception
    {
        /// <summary>Creates the exception with a descriptive message.</summary>
        /// <param name="message">The validation message.</param>
        public GameDataException(string message) : base(message)
        {
        }
    }
}