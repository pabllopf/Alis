// --------------------------------------------------------------------------
//  File:HistoryManager.cs
//  Alis: GRANDMASTER CHESS - full move records, SAN, cursor and annotations
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System.Collections.Generic;

namespace Alis.Sample.GrandmasterChess
{
    public sealed class MoveRecord
    {
        public int Ply;
        public ChessMove Move;
        public string San = string.Empty;
        public string FenBefore = string.Empty;
        public string FenAfter = string.Empty;
        public PieceType CapturedType = PieceType.None;
        public PieceType MovedType = PieceType.None;
        public PieceColor MovedColor = PieceColor.None;
        public bool IsCheck;
        public bool IsCheckmate;
        public bool IsCastle;
        public bool IsPromotion;
        public double WhiteClockMs;
        public double BlackClockMs;
        public MoveAnalysis Analysis;
    }

    /// <summary>Complete move history with an analysis/replay cursor. New moves at an earlier cursor truncate the future.</summary>
    public sealed class HistoryManager
    {
        private readonly List<MoveRecord> _records = new List<MoveRecord>();
        private int _currentPly;

        public IReadOnlyList<MoveRecord> Records => _records;
        public int CurrentPly => _currentPly;
        public int TotalPlies => _records.Count;
        public bool CanGoBack => _currentPly > 0;
        public bool CanGoForward => _currentPly < _records.Count;

        public void Reset()
        {
            _records.Clear();
            _currentPly = 0;
        }

        public void Append(MoveRecord record)
        {
            if (_currentPly < _records.Count)
                _records.RemoveRange(_currentPly, _records.Count - _currentPly);
            record.Ply = _records.Count + 1;
            _records.Add(record);
            _currentPly = _records.Count;
        }

        public void SetCursor(int ply)
        {
            _currentPly = System.Math.Max(0, System.Math.Min(_records.Count, ply));
        }

        public MoveRecord At(int oneBasedPly) => oneBasedPly >= 1 && oneBasedPly <= _records.Count ? _records[oneBasedPly - 1] : null;

        public List<string> SanMoves(int count = -1)
        {
            if (count < 0 || count > _records.Count) count = _records.Count;
            List<string> list = new List<string>(count);
            for (int i = 0; i < count; i++) list.Add(_records[i].San);
            return list;
        }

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
