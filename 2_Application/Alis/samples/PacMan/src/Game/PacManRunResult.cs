// --------------------------------------------------------------------------
//  File:PacManRunResult.cs
//  Alis: PAC-MAN THE MAZE MASTER - end-of-run summary used by statistics and UI
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

namespace Alis.Sample.PacMan
{
    public sealed class PacManRunResult
    {
        public GameMode Mode;
        public MazeVariant Variant;
        public DifficultyPreset Difficulty;
        public string ChallengeId = string.Empty;
        public int Score;
        public int LevelReached;
        public int LevelsCleared;
        public int GhostsEaten;
        public int FruitsCollected;
        public int PelletsCollected;
        public double ElapsedTime;
        public int MaxGhostChain;
        public int LivesRemaining;
        public bool ChallengeWon;
        public bool ChallengeFailed;
        public bool EndedByAbandon;
        public bool TimeUp;
    }
}
