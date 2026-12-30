// --------------------------------------------------------------------------
//  File:PacManRunResult.cs
//  Alis: PAC-MAN THE MAZE MASTER - end-of-run summary used by statistics and UI
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

namespace Alis.Sample.PacMan
{
    /// <summary>
    /// The pac man run result class
    /// </summary>
    public sealed class PacManRunResult
    {
        /// <summary>
        /// The mode
        /// </summary>
        public GameMode Mode;
        /// <summary>
        /// The variant
        /// </summary>
        public MazeVariant Variant;
        /// <summary>
        /// The difficulty
        /// </summary>
        public DifficultyPreset Difficulty;
        /// <summary>
        /// The empty
        /// </summary>
        public string ChallengeId = string.Empty;
        /// <summary>
        /// The score
        /// </summary>
        public int Score;
        /// <summary>
        /// The level reached
        /// </summary>
        public int LevelReached;
        /// <summary>
        /// The levels cleared
        /// </summary>
        public int LevelsCleared;
        /// <summary>
        /// The ghosts eaten
        /// </summary>
        public int GhostsEaten;
        /// <summary>
        /// The fruits collected
        /// </summary>
        public int FruitsCollected;
        /// <summary>
        /// The pellets collected
        /// </summary>
        public int PelletsCollected;
        /// <summary>
        /// The elapsed time
        /// </summary>
        public double ElapsedTime;
        /// <summary>
        /// The max ghost chain
        /// </summary>
        public int MaxGhostChain;
        /// <summary>
        /// The lives remaining
        /// </summary>
        public int LivesRemaining;
        /// <summary>
        /// The challenge won
        /// </summary>
        public bool ChallengeWon;
        /// <summary>
        /// The challenge failed
        /// </summary>
        public bool ChallengeFailed;
        /// <summary>
        /// The ended by abandon
        /// </summary>
        public bool EndedByAbandon;
        /// <summary>
        /// The time up
        /// </summary>
        public bool TimeUp;
    }
}
