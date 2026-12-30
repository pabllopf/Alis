// --------------------------------------------------------------------------
//  File:PGNManager.cs
//  Alis: GRANDMASTER CHESS - SAN generation and PGN import/export
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Text;

namespace Alis.Sample.GrandmasterChess
{
    /// <summary>Imported PGN game description.</summary>
    public sealed class PgnGame
    {
        /// <summary>
        /// The ordinal ignore case
        /// </summary>
        public readonly Dictionary<string, string> Tags = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        /// <summary>
        /// The list
        /// </summary>
        public readonly List<string> SanMoves = new List<string>();
        /// <summary>
        /// The chess move
        /// </summary>
        public readonly List<ChessMove> Moves = new List<ChessMove>();
        /// <summary>
        /// The list
        /// </summary>
        public readonly List<string> Fens = new List<string>();
        /// <summary>
        /// The result
        /// </summary>
        public string Result = "*";
        /// <summary>
        /// The start fen
        /// </summary>
        public string InitialFen = FENManager.StartFen;
    }

    /// <summary>Standard Algebraic Notation and Portable Game Notation support.</summary>
    public static class PGNManager
    {
        /// <summary>
        /// The knight
        /// </summary>
        private static readonly PieceType[] Promotions = { PieceType.Queen, PieceType.Rook, PieceType.Bishop, PieceType.Knight };

        /// <summary>Converts a legal move in the supplied position to SAN, including check/mate suffixes.</summary>
        public static string ToSan(ChessPosition pos, ChessMove move)
        {
            Piece piece = pos.Get(move.From);
            if (piece.IsNone) return string.Empty;
            string san;
            if (move.IsCastle)
            {
                san = (move.Flags & MoveFlags.CastleKingSide) != 0 ? "O-O" : "O-O-O";
            }
            else if (piece.Type == PieceType.Pawn)
            {
                san = move.IsCapture ? ((char)('a' + (move.From & 7))).ToString() + "x" : string.Empty;
                san += ChessMove.SquareName(move.To);
                if (move.Promotion != PieceType.None) san += "=" + ChessMove.PromotionChar(move.Promotion);
            }
            else
            {
                char letter;
                switch (piece.Type)
                {
                    case PieceType.Knight: letter = 'N'; break;
                    case PieceType.Bishop: letter = 'B'; break;
                    case PieceType.Rook: letter = 'R'; break;
                    case PieceType.Queen: letter = 'Q'; break;
                    default: letter = 'K'; break;
                }
                string disambiguation = string.Empty;
                if (piece.Type != PieceType.King)
                {
                    List<ChessMove> legal = MoveGenerator.GenerateLegalMoves(pos);
                    bool sameFile = false, sameRank = false, ambiguous = false;
                    for (int i = 0; i < legal.Count; i++)
                    {
                        ChessMove other = legal[i];
                        if (other.From == move.From || other.To != move.To) continue;
                        Piece op = pos.Get(other.From);
                        if (op.Type != piece.Type || op.Color != piece.Color) continue;
                        ambiguous = true;
                        if ((other.From & 7) == (move.From & 7)) sameFile = true;
                        if ((other.From >> 3) == (move.From >> 3)) sameRank = true;
                    }
                    if (ambiguous)
                    {
                        if (!sameFile) disambiguation = ((char)('a' + (move.From & 7))).ToString();
                        else if (!sameRank) disambiguation = (8 - (move.From >> 3)).ToString();
                        else disambiguation = ((char)('a' + (move.From & 7))).ToString() + (8 - (move.From >> 3));
                    }
                }
                san = letter + disambiguation + (move.IsCapture ? "x" : string.Empty) + ChessMove.SquareName(move.To);
            }

            pos.MakeMove(move);
            GameStatus after = ChessRules.Evaluate(pos);
            pos.UndoMove();
            if (after.IsCheckmate) san += "#";
            else if (after.IsCheck) san += "+";
            return san;
        }

        /// <summary>Finds the legal move matching SAN text (tolerant of +/# and annotations).</summary>
        public static bool TryParseSan(ChessPosition pos, string sanText, out ChessMove move)
        {
            move = default(ChessMove);
            if (string.IsNullOrWhiteSpace(sanText)) return false;
            string wanted = NormalizeSan(sanText);
            List<ChessMove> legal = MoveGenerator.GenerateLegalMoves(pos);
            for (int i = 0; i < legal.Count; i++)
            {
                if (NormalizeSan(ToSan(pos, legal[i])) == wanted) { move = legal[i]; return true; }
            }
            return false;
        }

        /// <summary>
        /// Normalizes the san using the specified san
        /// </summary>
        /// <param name="san">The san</param>
        /// <returns>The </returns>
        public static string NormalizeSan(string san)
        {
            string s = (san ?? string.Empty).Trim();
            s = s.Replace("0-0-0", "O-O-O").Replace("0-0", "O-O");
            while (s.EndsWith("+", StringComparison.Ordinal) || s.EndsWith("#", StringComparison.Ordinal) ||
                   s.EndsWith("!", StringComparison.Ordinal) || s.EndsWith("?", StringComparison.Ordinal))
                s = s.Substring(0, s.Length - 1);
            s = s.Replace("e.p.", string.Empty).Replace("ep", string.Empty);
            return s;
        }

        /// <summary>
        /// Exports the pgn using the specified event name
        /// </summary>
        /// <param name="eventName">The event name</param>
        /// <param name="white">The white</param>
        /// <param name="black">The black</param>
        /// <param name="result">The result</param>
        /// <param name="initialFen">The initial fen</param>
        /// <param name="sanMoves">The san moves</param>
        /// <returns>The string</returns>
        public static string ExportPgn(string eventName, string white, string black, string result,
            string initialFen, IReadOnlyList<string> sanMoves)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("[Event \"" + Escape(eventName) + "\"]");
            sb.AppendLine("[Site \"Grandmaster Chess / ALIS\"]");
            sb.AppendLine("[Date \"" + DateTime.UtcNow.ToString("yyyy.MM.dd") + "\"]");
            sb.AppendLine("[Round \"1\"]");
            sb.AppendLine("[White \"" + Escape(white) + "\"]");
            sb.AppendLine("[Black \"" + Escape(black) + "\"]");
            sb.AppendLine("[Result \"" + result + "\"]");
            if (!string.IsNullOrEmpty(initialFen) && initialFen != FENManager.StartFen)
                sb.AppendLine("[SetUp \"1\"]").AppendLine("[FEN \"" + Escape(initialFen) + "\"]");
            sb.AppendLine();
            int startMove = 1;
            bool blackFirst = false;
            if (!string.IsNullOrEmpty(initialFen) && FENManager.TryParse(initialFen, out ChessPosition p, out _))
            {
                startMove = p.FullmoveNumber;
                blackFirst = p.SideToMove == PieceColor.Black;
            }
            int index = 0;
            int moveNo = startMove;
            bool whiteTurn = !blackFirst;
            while (index < sanMoves.Count)
            {
                if (whiteTurn) sb.Append(moveNo).Append(". ");
                else if (index == 0) sb.Append(moveNo).Append("... ");
                sb.Append(sanMoves[index]).Append(' ');
                if (!whiteTurn) moveNo++;
                whiteTurn = !whiteTurn;
                index++;
                if (index % 8 == 0) sb.AppendLine();
            }
            sb.AppendLine(result);
            return sb.ToString();
        }

        /// <summary>
        /// Escapes the text
        /// </summary>
        /// <param name="text">The text</param>
        /// <returns>The string</returns>
        private static string Escape(string text) => (text ?? string.Empty).Replace("\\", "\\\\").Replace("\"", "\\\"");

        /// <summary>Imports a PGN with headers, comments and SAN movetext, validating every move.</summary>
        public static bool TryImport(string pgn, out PgnGame game, out string error)
        {
            game = new PgnGame();
            error = string.Empty;
            if (string.IsNullOrWhiteSpace(pgn)) { error = "PGN is empty."; return false; }
            string text = pgn.Replace("\r\n", "\n").Replace('\r', '\n');
            int scan = 0;
            int movetextStart = text.Length;
            bool sawTag = false;
            while (scan < text.Length)
            {
                int lineEnd = text.IndexOf('\n', scan);
                if (lineEnd < 0) lineEnd = text.Length;
                string line = text.Substring(scan, lineEnd - scan).Trim();
                int next = lineEnd + 1;
                if (line.StartsWith("[", StringComparison.Ordinal) && line.EndsWith("]", StringComparison.Ordinal))
                {
                    sawTag = true;
                    int q1 = line.IndexOf('"'), q2 = line.LastIndexOf('"');
                    if (q1 > 0 && q2 > q1)
                    {
                        string key = line.Substring(1, q1 - 1).Trim();
                        string value = line.Substring(q1 + 1, q2 - q1 - 1).Replace("\\\"", "\"").Replace("\\\\", "\\");
                        game.Tags[key] = value;
                    }
                    scan = next;
                    continue;
                }
                if (line.Length == 0) { scan = next; continue; }
                movetextStart = scan;
                break;
            }
            if (!sawTag && movetextStart == text.Length) movetextStart = 0;
            string movetext = movetextStart < text.Length ? StripCommentsAndVariations(text.Substring(movetextStart)) : string.Empty;
            if (game.Tags.TryGetValue("FEN", out string fen))
            {
                if (!FENManager.TryParse(fen, out ChessPosition custom, out error)) return false;
                game.InitialFen = fen;
            }
            if (!FENManager.TryParse(game.InitialFen, out ChessPosition pos, out error)) return false;
            game.Fens.Add(FENManager.ToFen(pos));

            string[] tokens = movetext.Split(new[] { ' ', '\t', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string raw in tokens)
            {
                string token = raw.Trim();
                if (token.Length == 0 || token.StartsWith("$", StringComparison.Ordinal)) continue;
                if (token == "1-0" || token == "0-1" || token == "1/2-1/2" || token == "*")
                {
                    game.Result = token;
                    continue;
                }
                if (IsMoveNumber(token)) continue;
                if (char.IsDigit(token[0]))
                {
                    int dot = token.LastIndexOf('.');
                    if (dot >= 0 && dot + 1 < token.Length) token = token.Substring(dot + 1);
                    else continue;
                }
                if (token.StartsWith(";", StringComparison.Ordinal)) continue;
                if (!PGNManager.TryParseSan(pos, token, out ChessMove move))
                {
                    // Also accept coordinate notation inside PGN; canonicalize so castling/en-passant/promotion flags are correct.
                    if (!ChessMove.TryParseUci(token, out ChessMove rawMove) || !LegalMoveGenerator.TryCanonicalize(pos, rawMove, out move))
                    { error = "Illegal or unrecognised move '" + token + "' at ply " + game.Moves.Count + "."; return false; }
                }
                string san = ToSan(pos, move);
                pos.MakeMove(move);
                game.Moves.Add(move);
                game.SanMoves.Add(san);
                game.Fens.Add(FENManager.ToFen(pos));
            }
            if (!game.Tags.TryGetValue("Result", out string tagResult)) tagResult = game.Result;
            game.Result = tagResult;
            return true;
        }

        /// <summary>
        /// Ises the move number using the specified token
        /// </summary>
        /// <param name="token">The token</param>
        /// <returns>The bool</returns>
        private static bool IsMoveNumber(string token)
        {
            int i = 0;
            while (i < token.Length && char.IsDigit(token[i])) i++;
            if (i == 0) return false;
            while (i < token.Length && token[i] == '.') i++;
            return i == token.Length;
        }

        /// <summary>
        /// Strips the comments and variations using the specified text
        /// </summary>
        /// <param name="text">The text</param>
        /// <returns>The string</returns>
        private static string StripCommentsAndVariations(string text)
        {
            StringBuilder sb = new StringBuilder();
            int brace = 0, paren = 0;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c == '{') { brace++; continue; }
                if (c == '}') { if (brace > 0) brace--; sb.Append(' '); continue; }
                if (c == '(') { paren++; continue; }
                if (c == ')') { if (paren > 0) paren--; sb.Append(' '); continue; }
                if (brace > 0 || paren > 0)
                {
                    if (c == '\n') sb.Append(' ');
                    continue;
                }
                if (c == ';') { while (i < text.Length && text[i] != '\n') i++; sb.Append(' '); continue; }
                sb.Append(c);
            }
            return sb.ToString();
        }
    }
}
