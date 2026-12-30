// --------------------------------------------------------------------------
//  File:FENManager.cs
//  Alis: GRANDMASTER CHESS - strict FEN import/export with special rights
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Alis.Sample.GrandmasterChess
{
    /// <summary>Parses and writes Forsyth-Edwards Notation while preserving all position state.</summary>
    public static class FENManager
    {
        /// <summary>
        /// The start fen
        /// </summary>
        public const string StartFen = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";

        /// <summary>
        /// Returns the fen using the specified pos
        /// </summary>
        /// <param name="pos">The pos</param>
        /// <returns>The string</returns>
        public static string ToFen(ChessPosition pos)
        {
            StringBuilder sb = new StringBuilder();
            for (int r = 0; r < 8; r++)
            {
                int empty = 0;
                for (int f = 0; f < 8; f++)
                {
                    Piece p = pos.Get(r * 8 + f);
                    if (p.IsNone) { empty++; continue; }
                    if (empty > 0) { sb.Append(empty); empty = 0; }
                    sb.Append(p.ToChar());
                }
                if (empty > 0) sb.Append(empty);
                if (r < 7) sb.Append('/');
            }
            sb.Append(pos.SideToMove == PieceColor.White ? " w " : " b ");
            if (pos.CastlingRights == 0) sb.Append('-');
            else
            {
                if ((pos.CastlingRights & ChessPosition.CastleWhiteKing) != 0) sb.Append('K');
                if ((pos.CastlingRights & ChessPosition.CastleWhiteQueen) != 0) sb.Append('Q');
                if ((pos.CastlingRights & ChessPosition.CastleBlackKing) != 0) sb.Append('k');
                if ((pos.CastlingRights & ChessPosition.CastleBlackQueen) != 0) sb.Append('q');
            }
            sb.Append(' ').Append(pos.EnPassantSquare >= 0 ? ChessMove.SquareName(pos.EnPassantSquare) : "-");
            sb.Append(' ').Append(pos.HalfmoveClock.ToString(CultureInfo.InvariantCulture));
            sb.Append(' ').Append(pos.FullmoveNumber.ToString(CultureInfo.InvariantCulture));
            return sb.ToString();
        }

        /// <summary>
        /// Tries the parse using the specified fen
        /// </summary>
        /// <param name="fen">The fen</param>
        /// <param name="position">The position</param>
        /// <param name="error">The error</param>
        /// <returns>The bool</returns>
        public static bool TryParse(string fen, out ChessPosition position, out string error)
        {
            position = null;
            error = string.Empty;
            if (string.IsNullOrWhiteSpace(fen)) { error = "FEN is empty."; return false; }
            string[] parts = fen.Trim().Split(new[] { ' ', '\t', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length != 6) { error = "FEN must contain six fields."; return false; }

            ChessPosition pos = ChessPosition.Empty();
            string[] rows = parts[0].Split('/');
            if (rows.Length != 8) { error = "FEN board must contain eight ranks."; return false; }
            for (int r = 0; r < 8; r++)
            {
                int file = 0;
                foreach (char ch in rows[r])
                {
                    if (ch >= '1' && ch <= '8')
                    {
                        int skip = ch - '0';
                        if (file + skip > 8) { error = "Rank " + (8 - r) + " exceeds eight files."; return false; }
                        file += skip;
                    }
                    else
                    {
                        if (file >= 8) { error = "Rank " + (8 - r) + " exceeds eight files."; return false; }
                        if (!Piece.TryFromChar(ch, out Piece piece)) { error = "Invalid piece '" + ch + "'."; return false; }
                        pos.Set(r * 8 + file, piece);
                        file++;
                    }
                }
                if (file != 8) { error = "Rank " + (8 - r) + " does not contain eight files."; return false; }
            }

            if (parts[1] == "w") pos.SideToMove = PieceColor.White;
            else if (parts[1] == "b") pos.SideToMove = PieceColor.Black;
            else { error = "Active color must be w or b."; return false; }

            int rights = 0;
            if (parts[2] != "-")
            {
                if (parts[2].Length > 4) { error = "Invalid castling rights."; return false; }
                foreach (char c in parts[2])
                {
                    int bit;
                    switch (c)
                    {
                        case 'K': bit = ChessPosition.CastleWhiteKing; break;
                        case 'Q': bit = ChessPosition.CastleWhiteQueen; break;
                        case 'k': bit = ChessPosition.CastleBlackKing; break;
                        case 'q': bit = ChessPosition.CastleBlackQueen; break;
                        default: error = "Invalid castling character '" + c + "'."; return false;
                    }
                    if ((rights & bit) != 0) { error = "Duplicate castling right."; return false; }
                    rights |= bit;
                }
            }
            pos.CastlingRights = rights;

            if (parts[3] == "-") pos.EnPassantSquare = -1;
            else
            {
                int ep = ChessMove.ParseSquare(parts[3]);
                if (ep < 0 || parts[3].Length != 2) { error = "Invalid en-passant square."; return false; }
                int rank = ep >> 3;
                if (rank != 2 && rank != 5) { error = "En-passant square must be on rank 3 or 6."; return false; }
                pos.EnPassantSquare = ep;
            }

            if (!int.TryParse(parts[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out int half) || half < 0)
            { error = "Halfmove clock must be a non-negative integer."; return false; }
            if (!int.TryParse(parts[5], NumberStyles.Integer, CultureInfo.InvariantCulture, out int full) || full < 1)
            { error = "Fullmove number must be a positive integer."; return false; }
            pos.HalfmoveClock = half;
            pos.FullmoveNumber = full;
            pos.RecalculateHash();

            List<string> issues = GameValidator.Validate(pos, pos.SideToMove);
            if (issues.Count > 0) { error = issues[0]; return false; }
            pos.ResetHistoryFromCurrent();
            position = pos;
            return true;
        }

        /// <summary>
        /// Parses the fen
        /// </summary>
        /// <param name="fen">The fen</param>
        /// <exception cref="FormatException"></exception>
        /// <returns>The pos</returns>
        public static ChessPosition Parse(string fen)
        {
            if (!TryParse(fen, out ChessPosition pos, out string error)) throw new FormatException(error);
            return pos;
        }
    }
}
