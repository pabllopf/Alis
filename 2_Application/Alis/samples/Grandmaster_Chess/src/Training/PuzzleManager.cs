// --------------------------------------------------------------------------
//  File:PuzzleManager.cs
//  Alis: GRANDMASTER CHESS - curated puzzles, accepted lines and live validation
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.GrandmasterChess
{
    /// <summary>
    /// The puzzle category enum
    /// </summary>
    public enum PuzzleCategory
    {
        /// <summary>
        /// The mate in one puzzle category
        /// </summary>
        MateInOne, /// <summary>
/// The mate in two puzzle category
/// </summary>
MateInTwo, /// <summary>
/// The mate in three puzzle category
/// </summary>
MateInThree, /// <summary>
/// The tactics puzzle category
/// </summary>
Tactics, /// <summary>
/// The pin puzzle category
/// </summary>
Pin, /// <summary>
/// The fork puzzle category
/// </summary>
Fork, /// <summary>
/// The discovered attack puzzle category
/// </summary>
DiscoveredAttack,
        /// <summary>
        /// The deflection puzzle category
        /// </summary>
        Deflection, /// <summary>
/// The attraction puzzle category
/// </summary>
Attraction, /// <summary>
/// The overload puzzle category
/// </summary>
Overload, /// <summary>
/// The sacrifice puzzle category
/// </summary>
Sacrifice, /// <summary>
/// The endgame puzzle category
/// </summary>
Endgame
    }

    /// <summary>
    /// The puzzle definition class
    /// </summary>
    public sealed class PuzzleDefinition
    {
        /// <summary>
        /// The empty
        /// </summary>
        public string Id = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Title = string.Empty;
        /// <summary>
        /// The category
        /// </summary>
        public PuzzleCategory Category;
        /// <summary>
        /// The start fen
        /// </summary>
        public string Fen = FENManager.StartFen;
        /// <summary>
        /// The list
        /// </summary>
        public List<List<string>> AcceptedLines = new List<List<string>>();
        /// <summary>
        /// The empty
        /// </summary>
        public string Explanation = string.Empty;
        /// <summary>
        /// The difficulty
        /// </summary>
        public int Difficulty = 1;
        /// <summary>
        /// The points
        /// </summary>
        public int Points = 100;
        /// <summary>
        /// Gets the value of the is mate
        /// </summary>
        public bool IsMate => Category == PuzzleCategory.MateInOne || Category == PuzzleCategory.MateInTwo || Category == PuzzleCategory.MateInThree;

        /// <summary>
        /// Gets the value of the category name
        /// </summary>
        public string CategoryName
        {
            get
            {
                switch (Category)
                {
                    case PuzzleCategory.MateInOne: return "Mate in 1";
                    case PuzzleCategory.MateInTwo: return "Mate in 2";
                    case PuzzleCategory.MateInThree: return "Mate in 3";
                    case PuzzleCategory.Tactics: return "Tactics";
                    case PuzzleCategory.Pin: return "Pin";
                    case PuzzleCategory.Fork: return "Double attack";
                    case PuzzleCategory.DiscoveredAttack: return "Discovered attack";
                    case PuzzleCategory.Deflection: return "Deflection";
                    case PuzzleCategory.Attraction: return "Attraction";
                    case PuzzleCategory.Overload: return "Overload";
                    case PuzzleCategory.Sacrifice: return "Sacrifice";
                    default: return "Endgame";
                }
            }
        }
    }

    /// <summary>
    /// The puzzle manager class
    /// </summary>
    public static class PuzzleManager
    {
        /// <summary>
        /// The build puzzles
        /// </summary>
        private static readonly List<PuzzleDefinition> Puzzles = BuildPuzzles();
        /// <summary>
        /// Gets the value of the all
        /// </summary>
        public static IReadOnlyList<PuzzleDefinition> All => Puzzles;

        /// <summary>
        /// Gets the id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The puzzle definition</returns>
        public static PuzzleDefinition Get(string id)
        {
            for (int i = 0; i < Puzzles.Count; i++) if (Puzzles[i].Id == id) return Puzzles[i];
            return Puzzles[0];
        }

        /// <summary>
        /// Makes the id
        /// </summary>
        /// <param name="id">The id</param>
        /// <param name="title">The title</param>
        /// <param name="category">The category</param>
        /// <param name="fen">The fen</param>
        /// <param name="explanation">The explanation</param>
        /// <param name="difficulty">The difficulty</param>
        /// <param name="points">The points</param>
        /// <param name="lines">The lines</param>
        /// <returns>The </returns>
        private static PuzzleDefinition Make(string id, string title, PuzzleCategory category, string fen, string explanation,
            int difficulty, int points, params string[][] lines)
        {
            PuzzleDefinition p = new PuzzleDefinition
            {
                Id = id, Title = title, Category = category, Fen = fen, Explanation = explanation,
                Difficulty = difficulty, Points = points
            };
            for (int i = 0; i < lines.Length; i++) p.AcceptedLines.Add(new List<string>(lines[i]));
            return p;
        }

        /// <summary>
        /// Builds the puzzles
        /// </summary>
        /// <returns>A list of puzzle definition</returns>
        private static List<PuzzleDefinition> BuildPuzzles()
        {
            return new List<PuzzleDefinition>
            {
                Make("p01", "Back-rank finish", PuzzleCategory.MateInOne,
                    "6k1/5ppp/8/8/8/8/5PPP/R5K1 w - - 0 1",
                    "The black king is boxed in by its own pawns. The rook delivers mate along the eighth rank.", 1, 100,
                    new[] { "Ra8#" }),
                Make("p02", "Protected queen mate", PuzzleCategory.MateInOne,
                    "7k/8/5KQ1/8/8/8/8/8 w - - 0 1",
                    "The white king protects g7, so the queen can step next to the cornered king and mate.", 1, 100,
                    new[] { "Qg7#" }),
                Make("p03", "Ladder mate", PuzzleCategory.MateInTwo,
                    "6k1/6p1/6P1/8/8/8/7R/R5K1 w - - 0 1",
                    "Rh8+ sacrifices the rook to drag the king to the corner, then Ra8 is checkmate. The pawn on g6 covers the escape squares f7 and h7.", 2, 200,
                    new[] { "Rh8+", "Kxh8", "Ra8#" }),
                Make("p04", "Queen sacrifice smother", PuzzleCategory.MateInThree,
                    "5r1k/6pp/8/6N1/8/1Q6/4N3/6K1 w - - 0 1",
                    "Qg8+!! removes the rook's defensive duty. After Rxg8, Nf7 is a smothered checkmate: the king is trapped by its own pawns.", 4, 400,
                    new[] { "Qg8+", "Rxg8", "Nf7#" }),
                Make("p05", "Absolute pin", PuzzleCategory.Pin,
                    "4k3/pp3ppp/2n5/1B1P4/8/8/PPP2PPP/4K3 w - - 0 1",
                    "The knight on c6 is pinned to the king by the bishop on b5. dxc6 wins it because the knight cannot legally escape.", 2, 150,
                    new[] { "dxc6" }),
                Make("p06", "Royal fork", PuzzleCategory.Fork,
                    "2q1k3/pp6/8/5N2/8/8/PP6/3K4 w - - 0 1",
                    "Nd6+ attacks the king on e8 and the queen on c8 at the same time. After the king moves, the knight takes the queen.", 1, 120,
                    new[] { "Nd6+" }),
                Make("p07", "Discovered check", PuzzleCategory.DiscoveredAttack,
                    "8/8/7k/4q3/3N4/8/1B4PP/6K1 w - - 0 1",
                    "Moving the knight uncovers the bishop's attack on the queen while Nf5 gives check to the king on h6.", 2, 180,
                    new[] { "Nf5+" }),
                Make("p08", "Deflect the king", PuzzleCategory.Deflection,
                    "3qk3/8/8/8/8/8/8/3RK3 w - - 0 1",
                    "Rxd8+ forces Kxd8: the rook trades itself for the queen and wins material.", 2, 160,
                    new[] { "Rxd8+", "Kxd8" }),
                Make("p09", "Overloaded defender", PuzzleCategory.Overload,
                    "3q1rk1/6pp/8/8/8/8/5PPP/3R2K1 w - - 0 1",
                    "The rook on f8 is overloaded: it must guard the back rank and the queen. Rxd8 wins the queen for a rook.", 2, 160,
                    new[] { "Rxd8", "Rxd8" }),
                Make("p10", "Attraction to the corner", PuzzleCategory.Attraction,
                    "5r1k/6pp/8/6N1/8/1Q6/4N3/6K1 w - - 0 1",
                    "Qg8+! attracts the rook onto g8; the knight on f7 then mates because the king is smothered by its own pawns.", 3, 300,
                    new[] { "Qg8+", "Rxg8", "Nf7#" }),
                Make("p11", "Sacrifice on g8", PuzzleCategory.Sacrifice,
                    "5r1k/6pp/p7/6N1/8/1Q6/P3N3/6K1 w - - 0 1",
                    "A second smothered-mate pattern: Qg8+ sacrifices the queen to deflect the rook, and Nf7 is mate.", 3, 280,
                    new[] { "Qg8+", "Rxg8", "Nf7#" }),
                Make("p12", "Promotion with check", PuzzleCategory.Endgame,
                    "k7/7P/8/8/8/8/8/6K1 w - - 0 1",
                    "h8=Q+ promotes immediately with check along the eighth rank. In a king-and-pawn endgame, pushing the pawn decides the game.", 1, 120,
                    new[] { "h8=Q+" }, new[] { "h8=R+" }),
                Make("p13", "Queen invasion", PuzzleCategory.Tactics,
                    "6k1/5ppp/8/8/8/8/5PPP/3Q2K1 w - - 0 1",
                    "Qd8 is checkmate: the queen covers the entire back rank and the king's own pawns block every escape.", 1, 110,
                    new[] { "Qd8#" })
            };
        }
    }

    /// <summary>Stateful puzzle attempt. Correctness is decided by legal moves matched against accepted lines.</summary>
    public sealed class PuzzleSession
    {
        /// <summary>
        /// Gets or sets the value of the puzzle
        /// </summary>
        public PuzzleDefinition Puzzle { get; private set; }
        /// <summary>
        /// Gets or sets the value of the match
        /// </summary>
        public ChessMatch Match { get; private set; }
        /// <summary>
        /// The list
        /// </summary>
        private List<List<string>> _candidates = new List<List<string>>();
        /// <summary>
        /// The step
        /// </summary>
        private int _step;
        /// <summary>
        /// Gets or sets the value of the solved
        /// </summary>
        public bool Solved { get; private set; }
        /// <summary>
        /// Gets or sets the value of the failed
        /// </summary>
        public bool Failed { get; private set; }
        /// <summary>
        /// Gets or sets the value of the hints used
        /// </summary>
        public int HintsUsed { get; private set; }
        /// <summary>
        /// Gets or sets the value of the moves made
        /// </summary>
        public int MovesMade { get; private set; }
        /// <summary>
        /// The feedback
        /// </summary>
        public string Feedback = "Find the best move for the side to move.";
        /// <summary>
        /// The empty
        /// </summary>
        public string LastPlayedSan = string.Empty;

        /// <summary>
        /// Initializes a new instance of the <see cref="PuzzleSession"/> class
        /// </summary>
        /// <param name="puzzle">The puzzle</param>
        /// <exception cref="ArgumentNullException"></exception>
        public PuzzleSession(PuzzleDefinition puzzle)
        {
            Puzzle = puzzle ?? throw new ArgumentNullException(nameof(puzzle));
            Restart();
        }

        /// <summary>
        /// Restarts this instance
        /// </summary>
        public void Restart()
        {
            Match = ChessMatch.Create(GameMode.Puzzle, PieceColor.White, DifficultyLevel.Normal, TimeControl.None(), "You", "Opponent", Puzzle.Fen, Puzzle.Title);
            _candidates = new List<List<string>>();
            for (int i = 0; i < Puzzle.AcceptedLines.Count; i++) _candidates.Add(new List<string>(Puzzle.AcceptedLines[i]));
            _step = 0;
            Solved = Failed = false;
            HintsUsed = 0;
            MovesMade = 0;
            LastPlayedSan = string.Empty;
            Feedback = "Find the best move for the side to move.";
        }

        /// <summary>
        /// Gets the value of the expected ply
        /// </summary>
        public int ExpectedPly => _step;

        /// <summary>
        /// Tries the move using the specified move
        /// </summary>
        /// <param name="move">The move</param>
        /// <returns>The bool</returns>
        public bool TryMove(ChessMove move)
        {
            if (Solved || Failed) return false;
            if (!Match.TryMakeMove(move)) { Failed = true; Feedback = "That move is illegal."; return false; }
            string san = PGNManager.NormalizeSan(Match.History.Records[Match.History.Records.Count - 1].San);
            LastPlayedSan = san;
            return AdvanceWithPlayerMove(san);
        }

        /// <summary>
        /// Advances the with player move using the specified san
        /// </summary>
        /// <param name="san">The san</param>
        /// <returns>The bool</returns>
        private bool AdvanceWithPlayerMove(string san)
        {
            MovesMade++;
            List<List<string>> kept = new List<List<string>>();
            for (int i = 0; i < _candidates.Count; i++)
            {
                List<string> line = _candidates[i];
                if (_step < line.Count && PGNManager.NormalizeSan(line[_step]) == san) kept.Add(line);
            }
            if (kept.Count == 0)
            {
                Failed = true;
                Feedback = "Incorrect. Try again and look for checks, captures and threats.";
                return false;
            }
            _candidates = kept;
            _step++;
            bool exhausted = false;
            for (int i = 0; i < _candidates.Count; i++) if (_candidates[i].Count <= _step) { exhausted = true; break; }
            if (exhausted)
            {
                Solved = true;
                Feedback = "Solved! " + Puzzle.Explanation;
                return true;
            }

            // Play the scripted defensive reply for the opponent.
            string reply = _candidates[0][_step];
            if (!PGNManager.TryParseSan(Match.Position, reply, out ChessMove replyMove) || !Match.TryMakeMove(replyMove))
            {
                Failed = true;
                Feedback = "The accepted line could not be replayed.";
                return false;
            }
            string replySan = PGNManager.NormalizeSan(Match.History.Records[Match.History.Records.Count - 1].San);
            List<List<string>> afterReply = new List<List<string>>();
            for (int i = 0; i < _candidates.Count; i++)
            {
                List<string> line = _candidates[i];
                if (_step < line.Count && PGNManager.NormalizeSan(line[_step]) == replySan) afterReply.Add(line);
            }
            _candidates = afterReply;
            _step++;
            if (_candidates.Count == 0) { Failed = true; Feedback = "The accepted line could not be replayed."; return false; }
            for (int i = 0; i < _candidates.Count; i++)
                if (_candidates[i].Count <= _step) { Solved = true; Feedback = "Solved! " + Puzzle.Explanation; return true; }
            Feedback = "Correct. Keep going: " + (_step % 2 == 0 ? "find the continuation." : "continue the combination.");
            return true;
        }

        /// <summary>
        /// Hints this instance
        /// </summary>
        /// <returns>The string</returns>
        public string Hint()
        {
            if (Solved || Failed || _candidates.Count == 0) return Feedback;
            List<string> line = _candidates[0];
            if (_step >= line.Count) return "The line is complete.";
            string expected = PGNManager.NormalizeSan(line[_step]);
            HintsUsed++;
            string side = Match.Position.SideToMove == PieceColor.White ? "White" : "Black";
            return "Hint: " + side + " to move; the key move begins with " + expected.Substring(0, 1) + " (" + Puzzle.CategoryName + ").";
        }

        /// <summary>
        /// Earneds the points
        /// </summary>
        /// <returns>The int</returns>
        public int EarnedPoints()
        {
            if (!Solved) return 0;
            return Math.Max(20, Puzzle.Points - HintsUsed * 25 - Math.Max(0, MovesMade - 1) * 10);
        }
    }
}
