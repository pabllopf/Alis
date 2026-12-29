// --------------------------------------------------------------------------
//  File:TetrisRunResult.cs
//  Alis: TETRIS BLOCK MASTER - immutable run summary used by UI, records and achievements
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;

namespace Alis.Sample.Tetris
{
    public sealed class TetrisRunResult
    {
        public GameMode Mode;
        public int Score;
        public int LevelReached;
        public int StartLevel = 1;
        public int LinesCleared;
        public int GoalLines;
        public double DurationSeconds;
        public double TimeRemaining;
        public bool TimeExpired;
        public bool Completed;
        public bool ChallengeWon;
        public bool ChallengeFailed;
        public bool Abandoned;
        public bool GameOver;
        public bool TopOut;
        public string ChallengeId = string.Empty;
        public string ChallengeName = string.Empty;
        public int PiecesUsed;
        public int HoldUses;
        public int Tetrises;
        public int TSpins;
        public int TSpinMinis;
        public int TSpinFulls;
        public int TSpinsWithLines;
        public int TSpinsNoLines;
        public int PerfectClears;
        public int MaxCombo;
        public int MaxBackToBack;
        public int MaxConsecutiveTetrises;
        public int SingleLines;
        public int DoubleLines;
        public int TripleLines;
        public int QuadLines;
        public int SoftDropCells;
        public int HardDropCells;
        public bool ScoredDouble;
        public bool ScoredTriple;
        public bool ScoredTetris;
        public bool HadPerfectClear;
        public bool UsedHold;
        public bool UsedTSpin;
        public int[] LinesByPiece = new int[7];
        public int[] PiecesByType = new int[7];
        public DateTime FinishedUtc;

        public double LinesPerMinute => DurationSeconds > 0.001 ? LinesCleared / DurationSeconds * 60.0 : 0.0;
        public double PiecesPerMinute => DurationSeconds > 0.001 ? PiecesUsed / DurationSeconds * 60.0 : 0.0;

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
