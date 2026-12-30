// --------------------------------------------------------------------------
//  File:OpeningManager.cs
//  Alis: GRANDMASTER CHESS - extensible opening library with computed positions
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.GrandmasterChess
{
    /// <summary>
    /// The opening definition class
    /// </summary>
    public sealed class OpeningDefinition
    {
        /// <summary>
        /// The empty
        /// </summary>
        public string Id = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Name = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Eco = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Description = string.Empty;
        /// <summary>
        /// The list
        /// </summary>
        public List<string> MovesSan = new List<string>();
        /// <summary>
        /// The list
        /// </summary>
        public List<string> Variations = new List<string>();
        /// <summary>
        /// The start fen
        /// </summary>
        public string ResultingFen = FENManager.StartFen;
    }

    /// <summary>Known opening library. Entries are SAN sequences replayed through the rules engine.</summary>
    public static class OpeningManager
    {
        /// <summary>
        /// The build
        /// </summary>
        private static readonly List<OpeningDefinition> Openings = Build();
        /// <summary>
        /// Gets the value of the all
        /// </summary>
        public static IReadOnlyList<OpeningDefinition> All => Openings;

        /// <summary>
        /// Gets the id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The opening definition</returns>
        public static OpeningDefinition Get(string id)
        {
            for (int i = 0; i < Openings.Count; i++) if (Openings[i].Id == id) return Openings[i];
            return Openings[0];
        }

        /// <summary>
        /// Makes the id
        /// </summary>
        /// <param name="id">The id</param>
        /// <param name="name">The name</param>
        /// <param name="eco">The eco</param>
        /// <param name="description">The description</param>
        /// <param name="moves">The moves</param>
        /// <param name="variations">The variations</param>
        /// <returns>The </returns>
        private static OpeningDefinition Make(string id, string name, string eco, string description, string[] moves, params string[] variations)
        {
            OpeningDefinition o = new OpeningDefinition
            {
                Id = id, Name = name, Eco = eco, Description = description,
                MovesSan = new List<string>(moves), Variations = new List<string>(variations)
            };
            o.ResultingFen = ApplySanMoves(ChessPosition.StartPosition(), moves, out _).Fen();
            return o;
        }

        /// <summary>
        /// Fens the pos
        /// </summary>
        /// <param name="pos">The pos</param>
        /// <returns>The string</returns>
        private static string Fen(this ChessPosition pos) => FENManager.ToFen(pos);

        /// <summary>Creates a position by replaying SAN moves; returns the start position and reports the first failure.</summary>
        public static ChessPosition ApplySanMoves(ChessPosition start, IReadOnlyList<string> sans, out string error)
        {
            error = string.Empty;
            ChessPosition pos = start.Clone();
            if (sans == null) return pos;
            for (int i = 0; i < sans.Count; i++)
            {
                if (!PGNManager.TryParseSan(pos, sans[i], out ChessMove move))
                {
                    error = "Illegal SAN move '" + sans[i] + "' at index " + i + ".";
                    return pos;
                }
                pos.MakeMove(move);
            }
            return pos;
        }

        /// <summary>
        /// Builds
        /// </summary>
        /// <returns>A list of opening definition</returns>
        private static List<OpeningDefinition> Build()
        {
            return new List<OpeningDefinition>
            {
                Make("spanish", "Spanish Opening (Ruy Lopez)", "C60", "White attacks the knight on c6 with the bishop, putting pressure on the centre and preparing a long fight.",
                    new[] { "e4", "e5", "Nf3", "Nc6", "Bb5" }, "Morphy Defence: 3...a6 4.Ba4 Nf6", "Closed: 3...a6 4.Ba4 Nf6 5.O-O Be7"),
                Make("italian", "Italian Opening", "C50", "White develops the bishop to c4, aiming at the weak f7 square and rapid kingside development.",
                    new[] { "e4", "e5", "Nf3", "Nc6", "Bc4" }, "Giuoco Piano: 3...Bc5 4.c3 Nf6", "Two Knights: 3...Nf6 4.d3 Bc5"),
                Make("queens-gambit", "Queen's Gambit", "D06", "White offers the c-pawn to deflect Black's d-pawn and gain central control.",
                    new[] { "d4", "d5", "c4" }, "Declined: 2...e6 3.Nc3 Nf6", "Accepted: 2...dxc4 3.Nf3 Nf6"),
                Make("sicilian", "Sicilian Defence", "B20", "Black answers 1.e4 with 1...c5, fighting for the centre asymmetrically and creating counterplay on the queenside.",
                    new[] { "e4", "c5", "Nf3", "d6", "d4", "cxd4", "Nxd4" }, "Najdorf: 4...Nf6 5.Nc3 a6", "Dragon: 4...Nf6 5.Nc3 g6"),
                Make("french", "French Defence", "C00", "Black builds a solid pawn chain with e6 and d5, challenging White's centre from a distance.",
                    new[] { "e4", "e6", "d4", "d5", "Nc3" }, "Winawer: 3.Nc3 Bb4", "Advance: 3.e5 c5"),
                Make("caro-kann", "Caro-Kann Defence", "B10", "Black prepares d5 with c6, keeping a robust pawn structure and aiming for a healthy endgame.",
                    new[] { "e4", "c6", "d4", "d5", "Nc3" }, "Advance: 3.e5 Bf5", "Classical: 3.Nc3 dxe4 4.Nxe4 Bf5"),
                Make("kings-indian", "King's Indian Defence", "E60", "Black allows White a broad centre and attacks it later with ...c5 and ...e5 while fianchettoing the bishop.",
                    new[] { "d4", "Nf6", "c4", "g6", "Nc3", "Bg7", "e4", "d6" }, "Classical: 5.Nf3 O-O 6.Be2 e5", "Sämisch: 5.f3 O-O 6.Be3 e5"),
                Make("slav", "Slav Defence", "D10", "Black supports d5 with c6, avoiding the blocked bishop that characterises the Queen's Gambit Declined.",
                    new[] { "d4", "d5", "c4", "c6", "Nf3", "Nf6" }, "Main line: 3.Nc3 dxc4 4.a4 Bf5", "Semi-Slav: 3.Nf3 Nf6 4.Nc3 e6"),
                Make("english", "English Opening", "A10", "White starts with the flank pawn c4, controlling d5 and steering toward a flexible kingside fianchetto.",
                    new[] { "c4", "e5", "Nc3", "Nf6", "g3" }, "Symmetrical: 1...c5 2.Nf3 Nf6 3.d4 cxd4", "Reversed Sicilian: 1...e5 2.Nc3 Nc6 3.g3"),
                Make("reti", "Réti Opening", "A09", "White develops the knight first and prepares a kingside fianchetto, aiming to undermine Black's centre with c4.",
                    new[] { "Nf3", "d5", "c4", "e6", "g3" }, "Catalan transfer: 2...e6 3.g3 Nf6 4.Bg2 Be7", "King's Indian Attack: 2...Nf6 3.g3 g6 4.Bg2 Bg7")
            };
        }

        /// <summary>Builds an exploration match positioned after the first N moves of an opening.</summary>
        public static ChessMatch CreateExplorer(OpeningDefinition opening, int plies)
        {
            ChessMatch match = ChessMatch.Create(GameMode.Opening, PieceColor.White, DifficultyLevel.Normal, TimeControl.None(),
                "Opening Explorer", "Theory", null, opening.Name);
            int count = Math.Max(0, Math.Min(plies, opening.MovesSan.Count));
            for (int i = 0; i < count; i++)
            {
                if (!PGNManager.TryParseSan(match.Position, opening.MovesSan[i], out ChessMove move)) break;
                match.History.Append(new MoveRecord
                {
                    Move = move, San = PGNManager.ToSan(match.Position, move),
                    FenBefore = match.Fen, MovedType = match.Position.Get(move.From).Type,
                    MovedColor = match.Position.Get(move.From).Color
                });
                match.Position.MakeMove(move);
                match.History.Records[match.History.Records.Count - 1].FenAfter = match.Fen;
            }
            return match;
        }
    }
}
