// --------------------------------------------------------------------------
//  File:TrainingManager.cs
//  Alis: GRANDMASTER CHESS - interactive fundamentals exercises
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System.Collections.Generic;

namespace Alis.Sample.GrandmasterChess
{
    /// <summary>
    /// The training lesson class
    /// </summary>
    public sealed class TrainingLesson
    {
        /// <summary>
        /// The empty
        /// </summary>
        public string Title = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Concept = string.Empty;
        /// <summary>
        /// The exercise
        /// </summary>
        public PuzzleDefinition Exercise;
    }

    /// <summary>
    /// The training manager class
    /// </summary>
    public static class TrainingManager
    {
        /// <summary>
        /// The build
        /// </summary>
        private static readonly List<TrainingLesson> Lessons = Build();

        /// <summary>
        /// Gets the value of the all
        /// </summary>
        public static IReadOnlyList<TrainingLesson> All => Lessons;

        /// <summary>
        /// Builds
        /// </summary>
        /// <returns>A list of training lesson</returns>
        private static List<TrainingLesson> Build()
        {
            return new List<TrainingLesson>
            {
                new TrainingLesson
                {
                    Title = "01 - Occupy the centre", Concept = "Pawns in the centre control key squares and open lines for your pieces.",
                    Exercise = new PuzzleDefinition
                    {
                        Id = "t01", Title = "Occupy the centre", Category = PuzzleCategory.Tactics,
                        Fen = FENManager.StartFen, Difficulty = 1, Points = 20,
                        AcceptedLines = { new List<string> { "e4" } },
                        Explanation = "1.e4 stakes a claim in the centre and frees the bishop and queen."
                    }
                },
                new TrainingLesson
                {
                    Title = "02 - Develop a knight", Concept = "Develop knights toward the centre before launching an attack.",
                    Exercise = new PuzzleDefinition
                    {
                        Id = "t02", Title = "Develop a knight", Category = PuzzleCategory.Tactics,
                        Fen = FENManager.StartFen, Difficulty = 1, Points = 20,
                        AcceptedLines = { new List<string> { "Nf3" } },
                        Explanation = "1.Nf3 develops a piece toward the centre and prepares castling."
                    }
                },
                new TrainingLesson
                {
                    Title = "03 - Castle short", Concept = "Castling moves the king to safety and activates a rook in one move.",
                    Exercise = new PuzzleDefinition
                    {
                        Id = "t03", Title = "Castle to safety", Category = PuzzleCategory.Tactics,
                        Fen = "r1bqkbnr/pppp1ppp/2n5/4p3/2B1P3/5N2/PPPP1PPP/RNBQK2R w KQkq - 0 4",
                        Difficulty = 1, Points = 20,
                        AcceptedLines = { new List<string> { "O-O" } },
                        Explanation = "O-O castles kingside: the king reaches g1 and the rook h1 moves to f1."
                    }
                },
                new TrainingLesson
                {
                    Title = "04 - Win a hanging piece", Concept = "Scan every check, capture and threat before moving.",
                    Exercise = new PuzzleDefinition
                    {
                        Id = "t04", Title = "Win a hanging piece", Category = PuzzleCategory.Tactics,
                        Fen = "4k3/8/8/8/3q4/8/8/3QK3 w - - 0 1", Difficulty = 1, Points = 25,
                        AcceptedLines = { new List<string> { "Qxd4" } },
                        Explanation = "The black queen on d4 is undefended. Qxd4 wins it immediately."
                    }
                },
                new TrainingLesson
                {
                    Title = "05 - Promote the pawn", Concept = "A pawn on the seventh rank is one step from becoming a queen.",
                    Exercise = new PuzzleDefinition
                    {
                        Id = "t05", Title = "Promote the pawn", Category = PuzzleCategory.Endgame,
                        Fen = "7k/5P2/6K1/8/8/8/8/8 w - - 0 1", Difficulty = 1, Points = 25,
                        AcceptedLines = { new List<string> { "f8=Q#" } },
                        Explanation = "f8=Q# promotes with checkmate: the queen covers the back rank while the king on g6 guards the escape squares."
                    }
                },
                new TrainingLesson
                {
                    Title = "06 - Back-rank mate", Concept = "A boxed-in king can be mated on its own back rank.",
                    Exercise = new PuzzleDefinition
                    {
                        Id = "t06", Title = "Deliver back-rank mate", Category = PuzzleCategory.MateInOne,
                        Fen = "6k1/5ppp/8/8/8/8/5PPP/R5K1 w - - 0 1", Difficulty = 1, Points = 25,
                        AcceptedLines = { new List<string> { "Ra8#" } },
                        Explanation = "Ra8 is checkmate: the king cannot leave the eighth rank and its pawns block the seventh."
                    }
                }
            };
        }
    }
}
