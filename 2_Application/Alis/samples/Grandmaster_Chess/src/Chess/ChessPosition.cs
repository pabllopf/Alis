// --------------------------------------------------------------------------
//  File:ChessPosition.cs
//  Alis: GRANDMASTER CHESS - complete board state, make/unmake and repetition history
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.GrandmasterChess
{
    /// <summary>Complete legal chess position with reversible move state.</summary>
    public sealed class ChessPosition
    {
        /// <summary>
        /// The white king start
        /// </summary>
        public const int WhiteKingStart = 60;
        /// <summary>
        /// The black king start
        /// </summary>
        public const int BlackKingStart = 4;
        /// <summary>
        /// The castle white king
        /// </summary>
        public const int CastleWhiteKing = 1;
        /// <summary>
        /// The castle white queen
        /// </summary>
        public const int CastleWhiteQueen = 2;
        /// <summary>
        /// The castle black king
        /// </summary>
        public const int CastleBlackKing = 4;
        /// <summary>
        /// The castle black queen
        /// </summary>
        public const int CastleBlackQueen = 8;

        /// <summary>
        /// The piece
        /// </summary>
        private readonly Piece[] _board = new Piece[64];
        /// <summary>
        /// The undo info
        /// </summary>
        private readonly Stack<UndoInfo> _undo = new Stack<UndoInfo>();
        /// <summary>
        /// The list
        /// </summary>
        private readonly List<ulong> _hashHistory = new List<ulong>();

        /// <summary>
        /// The white
        /// </summary>
        public PieceColor SideToMove = PieceColor.White;
        /// <summary>
        /// The castle black queen
        /// </summary>
        public int CastlingRights = CastleWhiteKing | CastleWhiteQueen | CastleBlackKing | CastleBlackQueen;
        /// <summary>
        /// The en passant square
        /// </summary>
        public int EnPassantSquare = -1;
        /// <summary>
        /// The halfmove clock
        /// </summary>
        public int HalfmoveClock;
        /// <summary>
        /// The fullmove number
        /// </summary>
        public int FullmoveNumber = 1;
        /// <summary>
        /// The hash
        /// </summary>
        public ulong Hash;

        /// <summary>
        /// The undo info class
        /// </summary>
        private sealed class UndoInfo
        {
            /// <summary>
            /// The captured square
            /// </summary>
            public int From, To, CapturedSquare;
            /// <summary>
            /// The captured piece
            /// </summary>
            public Piece MovedPiece, CapturedPiece;
            /// <summary>
            /// The promotion
            /// </summary>
            public PieceType Promotion;
            /// <summary>
            /// The flags
            /// </summary>
            public MoveFlags Flags;
            /// <summary>
            /// The fullmove number
            /// </summary>
            public int CastlingRights, EnPassantSquare, HalfmoveClock, FullmoveNumber;
            /// <summary>
            /// The side to move
            /// </summary>
            public PieceColor SideToMove;
            /// <summary>
            /// The hash
            /// </summary>
            public ulong Hash;
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="ChessPosition"/> class
        /// </summary>
        public ChessPosition() { }

        /// <summary>Creates a position from the standard initial array.</summary>
        public static ChessPosition StartPosition()
        {
            ChessPosition p = new ChessPosition();
            string[] rows =
            {
                "rnbqkbnr", "pppppppp", "........", "........",
                "........", "........", "PPPPPPPP", "RNBQKBNR"
            };
            for (int r = 0; r < 8; r++)
                for (int f = 0; f < 8; f++)
                    if (rows[r][f] != '.' && Piece.TryFromChar(rows[r][f], out Piece piece))
                        p._board[r * 8 + f] = piece;
            p.RecalculateHash();
            p._hashHistory.Add(p.Hash);
            return p;
        }

        /// <summary>Creates an empty position (used by the position editor and FEN parser).</summary>
        public static ChessPosition Empty()
        {
            ChessPosition p = new ChessPosition();
            p.CastlingRights = 0;
            p.RecalculateHash();
            p._hashHistory.Add(p.Hash);
            return p;
        }

        /// <summary>
        /// Gets the square
        /// </summary>
        /// <param name="square">The square</param>
        /// <returns>The piece</returns>
        public Piece Get(int square) => square >= 0 && square < 64 ? _board[square] : Piece.None;
        /// <summary>
        /// Sets the square
        /// </summary>
        /// <param name="square">The square</param>
        /// <param name="piece">The piece</param>
        public void Set(int square, Piece piece) { if (square >= 0 && square < 64) _board[square] = piece; }
        /// <summary>
        /// Gets the value of the move history count
        /// </summary>
        public int MoveHistoryCount => _undo.Count;
        /// <summary>
        /// Gets the value of the hash history
        /// </summary>
        public IReadOnlyList<ulong> HashHistory => _hashHistory;

        /// <summary>
        /// Opponents the color
        /// </summary>
        /// <param name="color">The color</param>
        /// <returns>The piece color</returns>
        public PieceColor Opponent(PieceColor color) => color == PieceColor.White ? PieceColor.Black : PieceColor.White;

        /// <summary>
        /// Finds the king using the specified color
        /// </summary>
        /// <param name="color">The color</param>
        /// <returns>The int</returns>
        public int FindKing(PieceColor color)
        {
            for (int i = 0; i < 64; i++)
                if (_board[i].Is(color, PieceType.King)) return i;
            return -1;
        }

        /// <summary>
        /// Hases the non pawn material using the specified color
        /// </summary>
        /// <param name="color">The color</param>
        /// <returns>The bool</returns>
        public bool HasNonPawnMaterial(PieceColor color)
        {
            for (int i = 0; i < 64; i++)
            {
                Piece p = _board[i];
                if (p.Color == color && p.Type != PieceType.Pawn && p.Type != PieceType.King && !p.IsNone) return true;
            }
            return false;
        }

        /// <summary>Computes a fresh Zobrist hash including effective en-passant rights.</summary>
        public ulong ComputeHash()
        {
            ulong h = 0;
            for (int i = 0; i < 64; i++)
            {
                Piece p = _board[i];
                if (!p.IsNone) h ^= ZobristHash.PieceKeys[ZobristHash.PieceIndex(p), i];
            }
            if (SideToMove == PieceColor.Black) h ^= ZobristHash.SideKey;
            h ^= ZobristHash.CastlingKeys[CastlingRights & 15];
            int ep = EffectiveEnPassantSquare();
            if (ep >= 0) h ^= ZobristHash.EnPassantKeys[ep & 7];
            return h;
        }

        /// <summary>
        /// Recalculates the hash
        /// </summary>
        public void RecalculateHash() { Hash = ComputeHash(); }

        /// <summary>En-passant square only if a pawn of the side to move can actually capture there.</summary>
        public int EffectiveEnPassantSquare()
        {
            if (EnPassantSquare < 0 || EnPassantSquare > 63) return -1;
            int ep = EnPassantSquare;
            int file = ep & 7;
            if (SideToMove == PieceColor.White)
            {
                if (file > 0) { int s = ep + 7; if (s < 64 && _board[s].Is(PieceColor.White, PieceType.Pawn)) return ep; }
                if (file < 7) { int s = ep + 9; if (s < 64 && _board[s].Is(PieceColor.White, PieceType.Pawn)) return ep; }
            }
            else
            {
                if (file > 0) { int s = ep - 9; if (s >= 0 && _board[s].Is(PieceColor.Black, PieceType.Pawn)) return ep; }
                if (file < 7) { int s = ep - 7; if (s >= 0 && _board[s].Is(PieceColor.Black, PieceType.Pawn)) return ep; }
            }
            return -1;
        }

        /// <summary>
        /// Repetitions the count
        /// </summary>
        /// <returns>The int</returns>
        public int RepetitionCount() => RepetitionCount(Hash);

        /// <summary>
        /// Repetitions the count using the specified hash
        /// </summary>
        /// <param name="hash">The hash</param>
        /// <returns>The </returns>
        public int RepetitionCount(ulong hash)
        {
            int n = 0;
            for (int i = 0; i < _hashHistory.Count; i++) if (_hashHistory[i] == hash) n++;
            return n;
        }

        /// <summary>Executes a legal (or pseudo-legal) move with complete state updates.</summary>
        public void MakeMove(ChessMove move)
        {
            int from = move.From, to = move.To;
            Piece moved = _board[from];
            if (moved.IsNone) return;
            PieceColor us = moved.Color;
            PieceColor them = Opponent(us);

            bool isEp = (move.Flags & MoveFlags.EnPassant) != 0;
            bool isCastleKs = (move.Flags & MoveFlags.CastleKingSide) != 0;
            bool isCastleQs = (move.Flags & MoveFlags.CastleQueenSide) != 0;
            int capturedSquare = isEp ? (us == PieceColor.White ? to + 8 : to - 8) : to;
            Piece captured = _board[capturedSquare];

            UndoInfo info = new UndoInfo
            {
                From = from, To = to, CapturedSquare = capturedSquare, MovedPiece = moved,
                CapturedPiece = captured, Promotion = move.Promotion, Flags = move.Flags,
                CastlingRights = CastlingRights, EnPassantSquare = EnPassantSquare,
                HalfmoveClock = HalfmoveClock, FullmoveNumber = FullmoveNumber, SideToMove = SideToMove, Hash = Hash
            };

            // Remove old dynamic hash contributions.
            Hash ^= ZobristHash.CastlingKeys[CastlingRights & 15];
            int oldEp = EffectiveEnPassantSquare();
            if (oldEp >= 0) Hash ^= ZobristHash.EnPassantKeys[oldEp & 7];

            // Remove moving piece and captured piece.
            Hash ^= ZobristHash.PieceKeys[ZobristHash.PieceIndex(moved), from];
            if (!captured.IsNone) Hash ^= ZobristHash.PieceKeys[ZobristHash.PieceIndex(captured), capturedSquare];

            _board[from] = Piece.None;
            if (isEp) _board[capturedSquare] = Piece.None;
            else _board[to] = Piece.None;

            Piece placed = moved;
            if (move.Promotion != PieceType.None) placed = new Piece(move.Promotion, us);
            _board[to] = placed;
            Hash ^= ZobristHash.PieceKeys[ZobristHash.PieceIndex(placed), to];

            if (isCastleKs || isCastleQs)
            {
                int rookFrom = us == PieceColor.White ? (isCastleKs ? 63 : 56) : (isCastleKs ? 7 : 0);
                int rookTo = us == PieceColor.White ? (isCastleKs ? 61 : 59) : (isCastleKs ? 5 : 3);
                Piece rook = _board[rookFrom];
                if (!rook.IsNone)
                {
                    Hash ^= ZobristHash.PieceKeys[ZobristHash.PieceIndex(rook), rookFrom];
                    _board[rookFrom] = Piece.None;
                    _board[rookTo] = rook;
                    Hash ^= ZobristHash.PieceKeys[ZobristHash.PieceIndex(rook), rookTo];
                }
            }

            // Update castling rights.
            int rights = CastlingRights;
            if (moved.Type == PieceType.King)
            {
                rights &= us == PieceColor.White ? ~(CastleWhiteKing | CastleWhiteQueen) : ~(CastleBlackKing | CastleBlackQueen);
            }
            if (from == 63 || to == 63) rights &= ~CastleWhiteKing;
            if (from == 56 || to == 56) rights &= ~CastleWhiteQueen;
            if (from == 7 || to == 7) rights &= ~CastleBlackKing;
            if (from == 0 || to == 0) rights &= ~CastleBlackQueen;
            CastlingRights = rights & 15;
            Hash ^= ZobristHash.CastlingKeys[CastlingRights];

            // En-passant target and clocks.
            EnPassantSquare = (move.Flags & MoveFlags.DoublePawnPush) != 0 ? ((from + to) >> 1) : -1;
            int newEp = EffectiveEnPassantSquare();
            if (newEp >= 0) Hash ^= ZobristHash.EnPassantKeys[newEp & 7];

            if (moved.Type == PieceType.Pawn || !captured.IsNone) HalfmoveClock = 0;
            else HalfmoveClock++;
            if (us == PieceColor.Black) FullmoveNumber++;

            SideToMove = them;
            Hash ^= ZobristHash.SideKey;
            _hashHistory.Add(Hash);
            _undo.Push(info);
        }

        /// <summary>Undoes the most recent move and restores every special right and counter.</summary>
        public void UndoMove()
        {
            if (_undo.Count == 0) return;
            UndoInfo info = _undo.Pop();
            if (_hashHistory.Count > 0) _hashHistory.RemoveAt(_hashHistory.Count - 1);

            if ((info.Flags & MoveFlags.CastleKingSide) != 0 || (info.Flags & MoveFlags.CastleQueenSide) != 0)
            {
                PieceColor us = info.MovedPiece.Color;
                bool kingside = (info.Flags & MoveFlags.CastleKingSide) != 0;
                int rookFrom = us == PieceColor.White ? (kingside ? 63 : 56) : (kingside ? 7 : 0);
                int rookTo = us == PieceColor.White ? (kingside ? 61 : 59) : (kingside ? 5 : 3);
                _board[rookTo] = Piece.None;
                _board[rookFrom] = new Piece(PieceType.Rook, us);
            }

            _board[info.To] = Piece.None;
            _board[info.From] = info.MovedPiece;
            _board[info.CapturedSquare] = info.CapturedPiece;

            CastlingRights = info.CastlingRights;
            EnPassantSquare = info.EnPassantSquare;
            HalfmoveClock = info.HalfmoveClock;
            FullmoveNumber = info.FullmoveNumber;
            SideToMove = info.SideToMove;
            Hash = info.Hash;
        }

        /// <summary>Creates an independent copy preserving board and repetition history.</summary>
        public ChessPosition Clone()
        {
            ChessPosition copy = new ChessPosition();
            copy.CopyFrom(this);
            return copy;
        }

        /// <summary>
        /// Copies the from using the specified other
        /// </summary>
        /// <param name="other">The other</param>
        public void CopyFrom(ChessPosition other)
        {
            for (int i = 0; i < 64; i++) _board[i] = other._board[i];
            SideToMove = other.SideToMove;
            CastlingRights = other.CastlingRights;
            EnPassantSquare = other.EnPassantSquare;
            HalfmoveClock = other.HalfmoveClock;
            FullmoveNumber = other.FullmoveNumber;
            Hash = other.Hash;
            _undo.Clear();
            _hashHistory.Clear();
            _hashHistory.AddRange(other._hashHistory);
        }

        /// <summary>Finalizes hash history after editing a position by hand.</summary>
        public void ResetHistoryFromCurrent()
        {
            _undo.Clear();
            _hashHistory.Clear();
            RecalculateHash();
            _hashHistory.Add(Hash);
        }
    }
}
