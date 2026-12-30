// --------------------------------------------------------------------------
//  File:HistoryManager.cs
//  Alis: GRANDMASTER CHESS - full move records, SAN, cursor and annotations
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System.Collections.Generic;

namespace Alis.Sample.GrandmasterChess
{
    /// <summary>
    /// The move record class
    /// </summary>
    public sealed class MoveRecord
    {
        /// <summary>
        /// The ply
        /// </summary>
        public int Ply;
        /// <summary>
        /// The move
        /// </summary>
        public ChessMove Move;
        /// <summary>
        /// The empty
        /// </summary>
        public string San = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string FenBefore = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string FenAfter = string.Empty;
        /// <summary>
        /// The none
        /// </summary>
        public PieceType CapturedType = PieceType.None;
        /// <summary>
        /// The none
        /// </summary>
        public PieceType MovedType = PieceType.None;
        /// <summary>
        /// The none
        /// </summary>
        public PieceColor MovedColor = PieceColor.None;
        /// <summary>
        /// The is check
        /// </summary>
        public bool IsCheck;
        /// <summary>
        /// The is checkmate
        /// </summary>
        public bool IsCheckmate;
        /// <summary>
        /// The is castle
        /// </summary>
        public bool IsCastle;
        /// <summary>
        /// The is promotion
        /// </summary>
        public bool IsPromotion;
        /// <summary>
        /// The white clock ms
        /// </summary>
        public double WhiteClockMs;
        /// <summary>
        /// The black clock ms
        /// </summary>
        public double BlackClockMs;
        /// <summary>
        /// The analysis
        /// </summary>
        public MoveAnalysis Analysis;
    }

    /// <summary>Complete move history with an analysis/replay cursor. New moves at an earlier cursor truncate the future.</summary>
    public sealed class HistoryManager
    {
        /// <summary>
        /// The move record
        /// </summary>
        private readonly List<MoveRecord> _records = new List<MoveRecord>();
        /// <summary>
        /// The current ply
        /// </summary>
        private int _currentPly;

        /// <summary>
        /// Gets the value of the records
        /// </summary>
        public IReadOnlyList<MoveRecord> Records => _records;
        /// <summary>
        /// Gets the value of the current ply
        /// </summary>
        public int CurrentPly => _currentPly;
        /// <summary>
        /// Gets the value of the total plies
        /// </summary>
        public int TotalPlies => _records.Count;
        /// <summary>
        /// Gets the value of the can go back
        /// </summary>
        public bool CanGoBack => _currentPly > 0;
        /// <summary>
        /// Gets the value of the can go forward
        /// </summary>
        public bool CanGoForward => _currentPly < _records.Count;

        /// <summary>
        /// Resets this instance
        /// </summary>
        public void Reset()
        {
            _records.Clear();
            _currentPly = 0;
        }

        /// <summary>
        /// Appends the record
        /// </summary>
        /// <param name="record">The record</param>
        public void Append(MoveRecord record)
        {
            if (_currentPly < _records.Count)
                _records.RemoveRange(_currentPly, _records.Count - _currentPly);
            record.Ply = _records.Count + 1;
            _records.Add(record);
            _currentPly = _records.Count;
        }

        /// <summary>
        /// Sets the cursor using the specified ply
        /// </summary>
        /// <param name="ply">The ply</param>
        public void SetCursor(int ply)
        {
            _currentPly = System.Math.Max(0, System.Math.Min(_records.Count, ply));
        }

        /// <summary>
        /// Ats the one based ply
        /// </summary>
        /// <param name="oneBasedPly">The one based ply</param>
        /// <returns>The move record</returns>
        public MoveRecord At(int oneBasedPly) => oneBasedPly >= 1 && oneBasedPly <= _records.Count ? _records[oneBasedPly - 1] : null;

        /// <summary>
        /// Sans the moves using the specified count
        /// </summary>
        /// <param name="count">The count</param>
        /// <returns>The list</returns>
        public List<string> SanMoves(int count = -1)
        {
            if (count < 0 || count > _records.Count) count = _records.Count;
            List<string> list = new List<string>(count);
            for (int i = 0; i < count; i++) list.Add(_records[i].San);
            return list;
        }

        /// <summary>
        /// Moveses the count
        /// </summary>
        /// <param name="count">The count</param>
        /// <returns>The list</returns>
        public List<ChessMove> Moves(int count = -1)
        {
            if (count < 0 || count > _records.Count) count = _records.Count;
            List<ChessMove> list = new List<ChessMove>(count);
            for (int i = 0; i < count; i++) list.Add(_records[i].Move);
            return list;
        }

        /// <summary>Formats SAN moves as numbered pairs for the side panel.</summary>
        public static string NumberedLine(int fullmoveNumber, string whiteSan, string blackSan, bool blackFirst = false)
        {
            if (blackFirst) return fullmoveNumber + "... " + (blackSan ?? string.Empty);
            return fullmoveNumber + ". " + whiteSan + (string.IsNullOrEmpty(blackSan) ? string.Empty : " " + blackSan);
        }
    }
}
