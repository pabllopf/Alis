// --------------------------------------------------------------------------
//  File:TetrisRunResult.cs
//  Alis: TETRIS BLOCK MASTER - immutable run summary used by UI, records and achievements
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;

namespace Alis.Sample.Tetris
{
    /// <summary>
    /// The tetris run result class
    /// </summary>
    public sealed class TetrisRunResult
    {
        /// <summary>
        /// The mode
        /// </summary>
        public GameMode Mode;
        /// <summary>
        /// The score
        /// </summary>
        public int Score;
        /// <summary>
        /// The level reached
        /// </summary>
        public int LevelReached;
        /// <summary>
        /// The start level
        /// </summary>
        public int StartLevel = 1;
        /// <summary>
        /// The lines cleared
        /// </summary>
        public int LinesCleared;
        /// <summary>
        /// The goal lines
        /// </summary>
        public int GoalLines;
        /// <summary>
        /// The duration seconds
        /// </summary>
        public double DurationSeconds;
        /// <summary>
        /// The time remaining
        /// </summary>
        public double TimeRemaining;
        /// <summary>
        /// The time expired
        /// </summary>
        public bool TimeExpired;
        /// <summary>
        /// The completed
        /// </summary>
        public bool Completed;
        /// <summary>
        /// The challenge won
        /// </summary>
        public bool ChallengeWon;
        /// <summary>
        /// The challenge failed
        /// </summary>
        public bool ChallengeFailed;
        /// <summary>
        /// The abandoned
        /// </summary>
        public bool Abandoned;
        /// <summary>
        /// The game over
        /// </summary>
        public bool GameOver;
        /// <summary>
        /// The top out
        /// </summary>
        public bool TopOut;
        /// <summary>
        /// The empty
        /// </summary>
        public string ChallengeId = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string ChallengeName = string.Empty;
        /// <summary>
        /// The pieces used
        /// </summary>
        public int PiecesUsed;
        /// <summary>
        /// The hold uses
        /// </summary>
        public int HoldUses;
        /// <summary>
        /// The tetrises
        /// </summary>
        public int Tetrises;
        /// <summary>
        /// The spins
        /// </summary>
        public int TSpins;
        /// <summary>
        /// The spin minis
        /// </summary>
        public int TSpinMinis;
        /// <summary>
        /// The spin fulls
        /// </summary>
        public int TSpinFulls;
        /// <summary>
        /// The spins with lines
        /// </summary>
        public int TSpinsWithLines;
        /// <summary>
        /// The spins no lines
        /// </summary>
        public int TSpinsNoLines;
        /// <summary>
        /// The perfect clears
        /// </summary>
        public int PerfectClears;
        /// <summary>
        /// The max combo
        /// </summary>
        public int MaxCombo;
        /// <summary>
        /// The max back to back
        /// </summary>
        public int MaxBackToBack;
        /// <summary>
        /// The max consecutive tetrises
        /// </summary>
        public int MaxConsecutiveTetrises;
        /// <summary>
        /// The single lines
        /// </summary>
        public int SingleLines;
        /// <summary>
        /// The double lines
        /// </summary>
        public int DoubleLines;
        /// <summary>
        /// The triple lines
        /// </summary>
        public int TripleLines;
        /// <summary>
        /// The quad lines
        /// </summary>
        public int QuadLines;
        /// <summary>
        /// The soft drop cells
        /// </summary>
        public int SoftDropCells;
        /// <summary>
        /// The hard drop cells
        /// </summary>
        public int HardDropCells;
        /// <summary>
        /// The scored double
        /// </summary>
        public bool ScoredDouble;
        /// <summary>
        /// The scored triple
        /// </summary>
        public bool ScoredTriple;
        /// <summary>
        /// The scored tetris
        /// </summary>
        public bool ScoredTetris;
        /// <summary>
        /// The had perfect clear
        /// </summary>
        public bool HadPerfectClear;
        /// <summary>
        /// The used hold
        /// </summary>
        public bool UsedHold;
        /// <summary>
        /// The used spin
        /// </summary>
        public bool UsedTSpin;
        /// <summary>
        /// The lines by piece
        /// </summary>
        public int[] LinesByPiece = new int[7];
        /// <summary>
        /// The pieces by type
        /// </summary>
        public int[] PiecesByType = new int[7];
        /// <summary>
        /// The finished utc
        /// </summary>
        public DateTime FinishedUtc;

        /// <summary>
        /// Gets the value of the lines per minute
        /// </summary>
        public double LinesPerMinute => DurationSeconds > 0.001 ? LinesCleared / DurationSeconds * 60.0 : 0.0;
        /// <summary>
        /// Gets the value of the pieces per minute
        /// </summary>
        public double PiecesPerMinute => DurationSeconds > 0.001 ? PiecesUsed / DurationSeconds * 60.0 : 0.0;

        /// <summary>
        /// Lines the share using the specified piece index
        /// </summary>
        /// <param name="pieceIndex">The piece index</param>
        /// <returns>The double</returns>
        public double LineShare(int pieceIndex)
        {
            if (LinesByPiece == null || pieceIndex < 0 || pieceIndex >= LinesByPiece.Length) return 0.0;
            int total = 0;
            for (int i = 0; i < LinesByPiece.Length; i++) total += Math.Max(0, LinesByPiece[i]);
            if (total <= 0) return 0.0;
            return (double)LinesByPiece[pieceIndex] / total * 100.0;
        }
    }
}
