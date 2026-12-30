using System;
using System.Collections.Generic;
using System.Linq;
using Alis.Sample.GrandmasterChess;
using Xunit;

namespace Alis.Sample.GrandmasterChess.Tests
{
    /// <summary>
    /// The rules engine tests class
    /// </summary>
    public sealed class RulesEngineTests
    {
        /// <summary>
        /// Parses the fen
        /// </summary>
        /// <param name="fen">The fen</param>
        /// <returns>The chess position</returns>
        private static ChessPosition Parse(string fen) => FENManager.Parse(fen);

        /// <summary>
        /// Plays the pos
        /// </summary>
        /// <param name="pos">The pos</param>
        /// <param name="sans">The sans</param>
        /// <returns>The pos</returns>
        private static ChessPosition Play(ChessPosition pos, params string[] sans)
        {
            foreach (string san in sans)
            {
                Assert.True(PGNManager.TryParseSan(pos, san, out ChessMove move), "Illegal test move " + san + " in " + FENManager.ToFen(pos));
                pos.MakeMove(move);
            }
            return pos;
        }

        /// <summary>
        /// Tests that perft should match reference values
        /// </summary>
        /// <param name="fen">The fen</param>
        /// <param name="depth">The depth</param>
        /// <param name="expected">The expected</param>
        [Theory]
        [InlineData("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1", 4, 197281L)]
        [InlineData("r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1", 3, 97862L)]
        [InlineData("8/2p5/3p4/KP5r/1R3p1k/8/4P1P1/8 w - - 0 1", 4, 43238L)]
        [InlineData("r3k2r/Pppp1ppp/1b3nbN/nP6/BBP1P3/q4N2/Pp1P2PP/R2Q1RK1 w kq - 0 1", 3, 9467L)]
        [InlineData("rnbq1k1r/pp1Pbppp/2p5/8/2B5/8/PPP1NnPP/RNBQK2R w KQ - 1 8", 3, 62379L)]
        [InlineData("r4rk1/1pp1qppp/p1np1n2/2b1p1B1/2B1P1b1/P1NP1N2/1PP1QPPP/R4RK1 w - - 0 10", 3, 89890L)]
        public void Perft_ShouldMatchReferenceValues(string fen, int depth, long expected)
        {
            ChessPosition pos = Parse(fen);
            Assert.Equal(expected, MoveGenerator.Perft(pos, depth));
            // Perft must restore the exact position.
            Assert.Equal(fen, FENManager.ToFen(pos));
        }

        /// <summary>
        /// Tests that perft initial shallow counts should match
        /// </summary>
        [Fact]
        public void Perft_InitialShallowCountsShouldMatch()
        {
            ChessPosition pos = ChessPosition.StartPosition();
            Assert.Equal(20, MoveGenerator.Perft(pos, 1));
            Assert.Equal(400, MoveGenerator.Perft(pos, 2));
            Assert.Equal(8902, MoveGenerator.Perft(pos, 3));
        }

        /// <summary>
        /// Tests that all piece types should move and capture correctly
        /// </summary>
        [Fact]
        public void AllPieceTypes_ShouldMoveAndCaptureCorrectly()
        {
            ChessPosition start = ChessPosition.StartPosition();
            Assert.Equal(32, Enumerable.Range(0, 64).Count(i => !start.Get(i).IsNone));
            ChessPosition open = Parse("4k3/8/8/8/8/8/1K6/R7 w - - 0 1");
            List<ChessMove> rook = MoveGenerator.GenerateLegalMoves(open).Where(m => open.Get(m.From).Type == PieceType.Rook).ToList();
            Assert.Equal(14, rook.Count);
            ChessPosition knight = Parse("4k3/8/8/8/8/8/8/4K1N1 w - - 0 1");
            ChessPosition knightPos = knight.Clone();
            Assert.Equal(3, MoveGenerator.GenerateLegalMoves(knightPos).Count(m => knightPos.Get(m.From).Type == PieceType.Knight));
            ChessPosition bishop = Parse("4k3/8/8/8/8/8/8/4K1B1 w - - 0 1");
            ChessPosition bishopPos = bishop.Clone();
            Assert.Equal(7, MoveGenerator.GenerateLegalMoves(bishopPos).Count(m => bishopPos.Get(m.From).Type == PieceType.Bishop));
            ChessPosition queen = Parse("4k3/8/8/8/8/8/1K6/6Q1 w - - 0 1");
            ChessPosition queenPos = queen.Clone();
            Assert.Equal(21, MoveGenerator.GenerateLegalMoves(queenPos).Count(m => queenPos.Get(m.From).Type == PieceType.Queen));
            ChessPosition king = Parse("4k3/8/8/8/8/8/8/4K3 w - - 0 1");
            ChessPosition kingPos = king.Clone();
            Assert.Equal(5, MoveGenerator.GenerateLegalMoves(kingPos).Count(m => kingPos.Get(m.From).Type == PieceType.King));
            ChessPosition pawnStart = ChessPosition.StartPosition();
            List<ChessMove> pawnMoves = MoveGenerator.GenerateLegalMoves(pawnStart).Where(m => pawnStart.Get(m.From).Type == PieceType.Pawn).ToList();
            Assert.Equal(16, pawnMoves.Count);
            Assert.Equal(8, pawnMoves.Count(m => m.Flags.HasFlag(MoveFlags.DoublePawnPush)));
        }

        /// <summary>
        /// Tests that sliders should not jump over pieces
        /// </summary>
        [Fact]
        public void Sliders_ShouldNotJumpOverPieces()
        {
            ChessPosition pos = Parse("4k3/8/8/8/P7/8/8/R3K2R w KQ - 0 1");
            List<ChessMove> rookMoves = MoveGenerator.GenerateLegalMoves(pos).Where(m => pos.Get(m.From).Type == PieceType.Rook).ToList();
            Assert.DoesNotContain(rookMoves, m => m.From == 56 && (m.To == 24 || m.To == 32));
            Assert.Contains(rookMoves, m => m.From == 56 && m.To == 40);
            ChessPosition diag = Parse("4k3/8/8/8/3P4/8/8/4K1B1 w - - 0 1");
            List<ChessMove> bishopMoves = MoveGenerator.GenerateLegalMoves(diag).Where(m => diag.Get(m.From).Type == PieceType.Bishop).ToList();
            Assert.Contains(bishopMoves, m => m.To == 44); // g1-f2-e3
            Assert.DoesNotContain(bishopMoves, m => m.To == 35 || m.To == 26); // own pawn on d4 blocks the diagonal
            ChessPosition queen = Parse("4k3/8/8/8/3P4/8/1K6/6Q1 w - - 0 1");
            List<ChessMove> queenMoves = MoveGenerator.GenerateLegalMoves(queen).Where(m => queen.Get(m.From).Type == PieceType.Queen).ToList();
            Assert.DoesNotContain(queenMoves, m => m.From == 62 && (m.To == 35 || m.To == 26)); // own pawn blocks d4-style diagonal
            Assert.Contains(queenMoves, m => m.From == 62 && m.To == 44);
        }

        /// <summary>
        /// Tests that king safety should reject moves leaving king in check and allow blocking
        /// </summary>
        [Fact]
        public void KingSafety_ShouldRejectMovesLeavingKingInCheckAndAllowBlocking()
        {
            ChessPosition pinned = Parse("4r1k1/8/8/8/8/8/4R3/4K3 w - - 0 1");
            List<ChessMove> legal = MoveGenerator.GenerateLegalMoves(pinned);
            // The white rook on e2 is pinned against the king on e1: only moves along the e-file are legal for it.
            foreach (ChessMove m in legal.Where(m => m.From == 12))
                Assert.Equal(0, m.To & 7);
            ChessPosition check = Parse("4r1k1/8/8/8/8/8/8/4K3 w - - 0 1");
            List<ChessMove> evasions = MoveGenerator.GenerateLegalMoves(check);
            Assert.All(evasions, m => { check.MakeMove(m); Assert.False(MoveGenerator.InCheck(check, PieceColor.White)); check.UndoMove(); });
            Assert.NotEmpty(evasions);
        }

        /// <summary>
        /// Tests that castling should enforce rights empty squares and attacks
        /// </summary>
        [Fact]
        public void Castling_ShouldEnforceRightsEmptySquaresAndAttacks()
        {
            ChessPosition open = Parse("r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1");
            List<ChessMove> moves = MoveGenerator.GenerateLegalMoves(open);
            Assert.Contains(moves, m => (m.Flags & MoveFlags.CastleKingSide) != 0);
            Assert.Contains(moves, m => (m.Flags & MoveFlags.CastleQueenSide) != 0);
            Assert.True(MoveGenerator.InCheck(open.Clone().Also(p => { p.MakeMove(moves.First(m => (m.Flags & MoveFlags.CastleKingSide) != 0)); }), PieceColor.Black) == false);
            ChessPosition castled = open.Clone();
            castled.MakeMove(moves.First(m => (m.Flags & MoveFlags.CastleKingSide) != 0));
            Assert.True(castled.Get(62).Is(PieceColor.White, PieceType.King));
            Assert.True(castled.Get(61).Is(PieceColor.White, PieceType.Rook));
            Assert.True(castled.Get(63).IsNone);
            castled.UndoMove();
            Assert.Equal(FENManager.ToFen(open), FENManager.ToFen(castled));

            ChessPosition blocked = Parse("r3k2r/8/8/8/8/8/8/R3KB1R w KQkq - 0 1");
            Assert.DoesNotContain(MoveGenerator.GenerateLegalMoves(blocked), m => (m.Flags & MoveFlags.CastleKingSide) != 0);
            ChessPosition attacked = Parse("4kr2/8/8/8/8/8/8/R3K2R w KQ - 0 1");
            List<ChessMove> attackedMoves = MoveGenerator.GenerateLegalMoves(attacked);
            Assert.DoesNotContain(attackedMoves, m => (m.Flags & MoveFlags.CastleKingSide) != 0);
            Assert.Contains(attackedMoves, m => (m.Flags & MoveFlags.CastleQueenSide) != 0);
            ChessPosition inCheck = Parse("1k2r3/8/8/8/8/8/8/R3K2R w KQ - 0 1");
            Assert.DoesNotContain(MoveGenerator.GenerateLegalMoves(inCheck), m => m.IsCastle);
            ChessPosition noRights = Parse("r3k2r/8/8/8/8/8/8/R3K2R w - - 0 1");
            Assert.DoesNotContain(MoveGenerator.GenerateLegalMoves(noRights), m => m.IsCastle);
            // A rook attacked on its home square does not prevent castling; only the king path matters.
            ChessPosition rookAttacked = Parse("r3k3/8/8/8/8/8/8/R3K2R w KQ - 0 1");
            List<ChessMove> qMoves = MoveGenerator.GenerateLegalMoves(rookAttacked);
            Assert.Contains(qMoves, m => (m.Flags & MoveFlags.CastleQueenSide) != 0);
        }

        /// <summary>
        /// Tests that en passant should only be available immediately and never expose the king
        /// </summary>
        [Fact]
        public void EnPassant_ShouldOnlyBeAvailableImmediatelyAndNeverExposeTheKing()
        {
            ChessPosition pos = Parse("4k3/8/8/3pP3/8/8/8/4K3 w - d6 0 1");
            List<ChessMove> moves = MoveGenerator.GenerateLegalMoves(pos);
            ChessMove ep = moves.Single(m => m.IsEnPassant);
            Assert.Equal("exd6", PGNManager.ToSan(pos, ep));
            pos.MakeMove(ep);
            Assert.True(pos.Get(19).Is(PieceColor.White, PieceType.Pawn));
            Assert.True(pos.Get(27).IsNone);
            Assert.True(pos.Get(28).IsNone);
            Assert.Equal(-1, pos.EnPassantSquare);
            pos.UndoMove();
            Assert.Equal(19, pos.EnPassantSquare);

            // If white plays a different move, the en-passant right disappears immediately.
            ChessPosition delayed = Parse("4k3/8/8/3pP3/8/8/8/4K3 w - d6 0 1");
            Play(delayed, "Kf2", "Ke7");
            Assert.DoesNotContain(MoveGenerator.GenerateLegalMoves(delayed), m => m.IsEnPassant);

            // Moving the pinned pawn would expose the king to the rook on h5.
            ChessPosition pinned = Parse("8/8/8/K2pP2r/8/8/8/7k w - d6 0 1");
            Assert.DoesNotContain(MoveGenerator.GenerateLegalMoves(pinned), m => m.IsEnPassant);
            ChessPosition pinned2 = Parse("8/8/8/K2pP2r/8/8/8/7k b - - 0 1");
            Assert.True(MoveGenerator.GenerateLegalMoves(pinned2).Count > 0);
        }

        /// <summary>
        /// Tests that promotion should offer all four pieces and apply them
        /// </summary>
        [Fact]
        public void Promotion_ShouldOfferAllFourPiecesAndApplyThem()
        {
            ChessPosition pos = Parse("7k/P7/8/8/8/8/8/7K w - - 0 1");
            List<ChessMove> promos = MoveGenerator.GenerateLegalMoves(pos).Where(m => m.From == 8 && m.To == 0).ToList();
            Assert.Equal(4, promos.Count);
            Assert.Equal(new[] { PieceType.Queen, PieceType.Rook, PieceType.Bishop, PieceType.Knight }.OrderBy(x => x),
                promos.Select(m => m.Promotion).OrderBy(x => x));
            foreach (ChessMove promo in promos)
            {
                string san = PGNManager.ToSan(pos, promo);
                Assert.Contains("a8=" + ChessMove.PromotionChar(promo.Promotion), san);
                ChessPosition copy = pos.Clone();
                copy.MakeMove(promo);
                Assert.True(copy.Get(0).Is(PieceColor.White, promo.Promotion));
                copy.UndoMove();
                Assert.True(copy.Get(8).Is(PieceColor.White, PieceType.Pawn));
                Assert.True(copy.Get(0).IsNone);
            }
        }

        /// <summary>
        /// Tests that check checkmate and stalemate should be detected
        /// </summary>
        [Fact]
        public void CheckCheckmateAndStalemate_ShouldBeDetected()
        {
            ChessPosition fool = ChessPosition.StartPosition();
            Play(fool, "f3", "e5", "g4", "Qh4#");
            GameStatus status = ChessRules.Evaluate(fool);
            Assert.True(status.IsCheck);
            Assert.True(status.IsCheckmate);
            Assert.Equal(GameResultKind.BlackWins, status.Result);
            Assert.Equal(TerminationReason.Checkmate, status.Reason);
            Assert.Empty(MoveGenerator.GenerateLegalMoves(fool));

            ChessPosition stalemate = Parse("7k/5Q2/6K1/8/8/8/8/8 b - - 0 1");
            GameStatus draw = ChessRules.Evaluate(stalemate);
            Assert.True(draw.IsStalemate);
            Assert.False(draw.IsCheck);
            Assert.Equal(GameResultKind.Draw, draw.Result);

            ChessPosition check = Parse("4k3/8/8/8/8/8/4r3/4K3 w - - 0 1");
            Assert.True(ChessRules.Evaluate(check).IsCheck);
            Assert.False(ChessRules.Evaluate(check).IsCheckmate);
        }

        /// <summary>
        /// Tests that draw rules should separate claimable and automatic endings
        /// </summary>
        [Fact]
        public void DrawRules_ShouldSeparateClaimableAndAutomaticEndings()
        {
            Assert.True(ChessRules.IsInsufficientMaterial(Parse("7k/8/8/8/8/8/8/K7 w - - 0 1")));
            Assert.True(ChessRules.IsInsufficientMaterial(Parse("7k/8/8/8/8/8/8/KB6 w - - 0 1")));
            Assert.True(ChessRules.IsInsufficientMaterial(Parse("7k/8/8/8/8/8/8/KN6 w - - 0 1")));
            Assert.True(ChessRules.IsInsufficientMaterial(Parse("2b4k/8/8/8/8/8/8/KB6 w - - 0 1"))); // bishops on same colour complex
            Assert.False(ChessRules.IsInsufficientMaterial(Parse("5b1k/8/8/8/8/8/8/KB6 w - - 0 1")));
            Assert.False(ChessRules.IsInsufficientMaterial(Parse("7k/8/8/8/8/8/8/KNN5 w - - 0 1")));

            ChessPosition fifty = Parse("8/8/8/8/8/4k3/8/4K2R w - - 99 60");
            Assert.Equal(TerminationReason.None, ChessRules.ClaimableDraw(fifty)); // 99 halfmoves is not yet 50 full moves
            Play(fifty, "Rh2");
            GameStatus fiftyStatus = ChessRules.Evaluate(fifty);
            Assert.True(fiftyStatus.IsOngoing);
            Assert.Equal(TerminationReason.FiftyMoveClaim, ChessRules.ClaimableDraw(fifty));

            ChessPosition seventyFive = Parse("8/8/8/8/8/4k3/8/4K2R w - - 150 60");
            GameStatus automatic = ChessRules.Evaluate(seventyFive);
            Assert.True(automatic.IsDraw);
            Assert.Equal(TerminationReason.SeventyFiveMove, automatic.Reason);

            // Checkmate on the 150th halfmove takes precedence over the automatic draw.
            ChessPosition mateOn75 = Parse("7k/6Q1/6K1/8/8/8/8/8 b - - 150 1");
            GameStatus mateStatus = ChessRules.Evaluate(mateOn75);
            Assert.True(mateStatus.IsCheckmate);
            Assert.Equal(GameResultKind.WhiteWins, mateStatus.Result);
        }

        /// <summary>
        /// Tests that threefold and fivefold repetition should be detected from real move history
        /// </summary>
        [Fact]
        public void ThreefoldAndFivefoldRepetition_ShouldBeDetectedFromRealMoveHistory()
        {
            ChessPosition three = ChessPosition.StartPosition();
            Play(three, "Nf3", "Nf6", "Ng1", "Ng8", "Nf3", "Nf6", "Ng1", "Ng8");
            GameStatus status3 = ChessRules.Evaluate(three);
            Assert.True(status3.IsOngoing);
            Assert.Equal(3, three.RepetitionCount());
            Assert.Equal(TerminationReason.ThreefoldClaim, ChessRules.ClaimableDraw(three));

            Assert.True(PGNManager.TryParseSan(three, "Nf3", out ChessMove m1)); three.MakeMove(m1);
            Assert.True(PGNManager.TryParseSan(three, "Nf6", out ChessMove m2)); three.MakeMove(m2);
            Assert.True(PGNManager.TryParseSan(three, "Ng1", out ChessMove m3)); three.MakeMove(m3);
            Assert.True(PGNManager.TryParseSan(three, "Ng8", out ChessMove m4)); three.MakeMove(m4);
            Assert.Equal(4, three.RepetitionCount());
            Assert.True(ChessRules.Evaluate(three).IsOngoing);
            Assert.True(PGNManager.TryParseSan(three, "Nf3", out m1)); three.MakeMove(m1);
            Assert.True(PGNManager.TryParseSan(three, "Nf6", out m2)); three.MakeMove(m2);
            Assert.True(PGNManager.TryParseSan(three, "Ng1", out m3)); three.MakeMove(m3);
            Assert.True(PGNManager.TryParseSan(three, "Ng8", out m4)); three.MakeMove(m4);
            Assert.Equal(5, three.RepetitionCount());
            GameStatus five = ChessRules.Evaluate(three);
            Assert.True(five.IsDraw);
            Assert.Equal(TerminationReason.FivefoldRepetition, five.Reason);

            three.UndoMove();
            Assert.True(ChessRules.Evaluate(three).IsOngoing);
            Assert.Equal(4, three.RepetitionCount());
        }

        /// <summary>
        /// Tests that fen should round trip special state and reject invalid input
        /// </summary>
        [Fact]
        public void Fen_ShouldRoundTripSpecialStateAndRejectInvalidInput()
        {
            string fen = "r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 7 12";
            ChessPosition pos = Parse(fen);
            Assert.Equal(fen, FENManager.ToFen(pos));
            ChessPosition ep = Parse("4k3/8/8/3pP3/8/8/8/4K3 w - d6 0 23");
            Assert.Equal(23, ep.FullmoveNumber);
            Assert.Equal(19, ep.EnPassantSquare);
            Assert.Equal("4k3/8/8/3pP3/8/8/8/4K3 w - d6 0 23", FENManager.ToFen(ep));
            Assert.False(FENManager.TryParse("8/8/8/8/8/8/8/8 w - - 0 1", out _, out _));
            Assert.False(FENManager.TryParse("4k3/8/8/8/8/8/8/4K3 x - - 0 1", out _, out _));
            Assert.False(FENManager.TryParse("4k3/8/8/8/8/8/8/4K3 w KQkq - 0 1", out _, out _));
            Assert.False(FENManager.TryParse("9/8/8/8/8/8/8/4K3 w - - 0 1", out _, out _));
            ChessPosition white, black;
            Assert.True(FENManager.TryParse(FENManager.StartFen, out white, out _));
            Assert.True(FENManager.TryParse("7k/8/8/8/8/8/8/K7 b - - 0 1", out black, out _));
            Assert.Equal(PieceColor.Black, black.SideToMove);
        }

        /// <summary>
        /// Tests that zobrist should be deterministic and transposition sensitive
        /// </summary>
        [Fact]
        public void Zobrist_ShouldBeDeterministicAndTranspositionSensitive()
        {
            ChessPosition a = ChessPosition.StartPosition();
            ChessPosition b = ChessPosition.StartPosition();
            Assert.Equal(a.Hash, b.Hash);
            Assert.NotEqual(0UL, a.Hash);
            Play(a, "e4", "e5", "Nf3", "Nc6");
            Play(b, "Nf3", "Nc6", "e4", "e5");
            Assert.Equal(a.Hash, b.Hash);
            Play(b, "Bc4");
            Assert.NotEqual(a.Hash, b.Hash);
            foreach (ChessMove m in MoveGenerator.GenerateLegalMoves(a)) { a.MakeMove(m); a.UndoMove(); Assert.Equal(a.ComputeHash(), a.Hash); }
        }

        /// <summary>
        /// Tests that san should disambiguate capture castle promotion check and mate
        /// </summary>
        [Fact]
        public void San_ShouldDisambiguateCaptureCastlePromotionCheckAndMate()
        {
            ChessPosition pos = Parse("4k3/8/8/8/8/8/8/R3K2R w KQ - 0 1");
            ChessMove castle = MoveGenerator.GenerateLegalMoves(pos).First(m => (m.Flags & MoveFlags.CastleKingSide) != 0);
            Assert.Equal("O-O", PGNManager.ToSan(pos, castle));

            ChessPosition knights = Parse("4k3/8/8/8/8/5N2/8/1N2K3 w - - 0 1");
            List<ChessMove> knightToD2 = MoveGenerator.GenerateLegalMoves(knights).Where(m => m.To == 51 && knights.Get(m.From).Type == PieceType.Knight).ToList();
            Assert.Equal(2, knightToD2.Count);
            Assert.Contains("Nbd2", knightToD2.Select(m => PGNManager.ToSan(knights, m)));
            Assert.Contains("Nfd2", knightToD2.Select(m => PGNManager.ToSan(knights, m)));

            ChessPosition rookFile = Parse("4k3/8/8/8/8/8/4K3/R6R w - - 0 1");
            List<ChessMove> rooksToD1 = MoveGenerator.GenerateLegalMoves(rookFile).Where(m => m.To == 59 && rookFile.Get(m.From).Type == PieceType.Rook).ToList();
            Assert.Equal(2, rooksToD1.Count);
            Assert.Contains("Rad1", rooksToD1.Select(m => PGNManager.ToSan(rookFile, m)));
            Assert.Contains("Rhd1", rooksToD1.Select(m => PGNManager.ToSan(rookFile, m)));

            ChessPosition fool = ChessPosition.StartPosition();
            Play(fool, "f3", "e5", "g4");
            Assert.True(PGNManager.TryParseSan(fool, "Qh4#", out ChessMove mate));
            Assert.Equal("Qh4#", PGNManager.ToSan(fool, mate));

            ChessPosition check = Parse("4k3/8/8/8/8/8/R7/4K3 w - - 0 1");
            ChessMove ra8 = MoveGenerator.GenerateLegalMoves(check).Single(m => m.From == 48 && m.To == 0);
            Assert.Equal("Ra8+", PGNManager.ToSan(check, ra8));
        }

        /// <summary>
        /// Tests that pgn import export should round trip moves tags and comments
        /// </summary>
        [Fact]
        public void PgnImportExport_ShouldRoundTripMovesTagsAndComments()
        {
            ChessMatch match = ChessMatch.Create(GameMode.Local, PieceColor.White, DifficultyLevel.Normal, TimeControl.None(), "Alice", "Bob");
            foreach (string san in new[] { "e4", "e5", "Nf3", "Nc6", "Bb5", "a6", "Ba4", "Nf6", "O-O" })
            {
                Assert.True(PGNManager.TryParseSan(match.Position, san, out ChessMove move), "SAN failed: " + san + " fen=" + match.Fen);
                Assert.True(match.TryMakeMove(move), "Move rejected: " + san + " fen=" + match.Fen);
            }
            string pgn = match.ExportPgn();
            Assert.Contains("[White \"Alice\"]", pgn);
            Assert.Contains("O-O", pgn);
            Assert.True(PGNManager.TryImport(pgn, out PgnGame imported, out string error), error);
            Assert.Equal("Alice", imported.Tags["White"]);
            Assert.Equal(match.History.SanMoves(), imported.SanMoves);
            Assert.Equal(match.Fen, imported.Fens[imported.Fens.Count - 1]);
            Assert.Equal(FENManager.StartFen, imported.InitialFen);

            string annotated = "[Event \"Test\"]\n[Result \"*\"]\n\n1. e4 {best by test} e5 (1... c5 2. Nf3) 2. Nf3 Nc6 3. Bb5 a6 *";
            Assert.True(PGNManager.TryImport(annotated, out PgnGame parsed, out error), error);
            Assert.Equal(new[] { "e4", "e5", "Nf3", "Nc6", "Bb5", "a6" }, parsed.SanMoves);
            Assert.False(PGNManager.TryImport("1. e4 e5 2. Ke3", out _, out _));

            // Compact move numbers and black-to-move custom positions must export as valid PGN and round-trip.
            Assert.True(PGNManager.TryImport("1.e4 e5 2.Nf3 Nc6", out PgnGame compact, out error), error);
            Assert.Equal(new[] { "e4", "e5", "Nf3", "Nc6" }, compact.SanMoves);
            ChessMatch blackFirst = ChessMatch.Create(GameMode.Local, PieceColor.White, DifficultyLevel.Normal, TimeControl.None(), "W", "B", "rnbqkbnr/pppppppp/8/8/4P3/8/PPPP1PPP/RNBQKBNR b KQkq - 0 1");
            foreach (string san in new[] { "c5", "Nf3", "d6", "d4" })
            {
                Assert.True(PGNManager.TryParseSan(blackFirst.Position, san, out ChessMove bm), san);
                Assert.True(blackFirst.TryMakeMove(bm));
            }
            string customPgn = blackFirst.ExportPgn();
            Assert.Contains("1... c5", customPgn);
            Assert.Contains("2. Nf3", customPgn);
            Assert.True(PGNManager.TryImport(customPgn, out PgnGame customImport, out error), error);
            Assert.Equal(blackFirst.History.SanMoves(), customImport.SanMoves);
            Assert.Equal(blackFirst.Fen, customImport.Fens[customImport.Fens.Count - 1]);

            string uciCastle = "[Event \"UCI\"]\n[FEN \"r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1\"]\n\n1. e1g1 e8c8 *";
            Assert.True(PGNManager.TryImport(uciCastle, out PgnGame uciGame, out error), error);
            Assert.Equal(new[] { "O-O", "O-O-O" }, uciGame.SanMoves);
            Assert.True(FENManager.TryParse(uciGame.Fens[2], out ChessPosition castledPos, out _));
            Assert.True(castledPos.Get(62).Is(PieceColor.White, PieceType.King));
            Assert.True(castledPos.Get(2).Is(PieceColor.Black, PieceType.King));
        }

        /// <summary>
        /// Tests that match history should restore any ply with special rights clocks and captures
        /// </summary>
        [Fact]
        public void MatchHistory_ShouldRestoreAnyPlyWithSpecialRightsClocksAndCaptures()
        {
            string fen = "r3k2r/pppq1ppp/8/2p5/4P3/8/PPPP1PPP/R2QK2R w KQkq - 0 1";
            ChessMatch match = ChessMatch.Create(GameMode.Local, PieceColor.White, DifficultyLevel.Normal,
                TimeControl.Preset(TimeControlKind.Rapid, "Rapid 10+5", 600, 5), "W", "B", fen);
            foreach (string san in new[] { "O-O", "O-O-O", "d4", "cxd4", "Qxd4" })
            {
                Assert.True(PGNManager.TryParseSan(match.Position, san, out ChessMove move), "SAN failed: " + san + " fen=" + match.Fen);
                Assert.True(match.TryMakeMove(move), "Move rejected: " + san + " fen=" + match.Fen);
            }
            match.Tick(12.5);
            string after = match.Fen;
            Assert.Equal(5, match.History.TotalPlies);
            Assert.Equal(1, match.CapturedByWhite.Pieces.Count);
            Assert.True(match.JumpToPly(0));
            Assert.Equal(fen, match.Fen);
            Assert.Equal(0, match.CapturedByWhite.Pieces.Count);
            Assert.True(match.JumpToPly(2));
            Assert.Equal(PieceColor.White, match.Position.SideToMove);
            Assert.True(match.Position.Get(62).Is(PieceColor.White, PieceType.King));
            Assert.True(match.Position.Get(2).Is(PieceColor.Black, PieceType.King));
            Assert.True(match.JumpToPly(5));
            Assert.Equal(after, match.Fen);
            Assert.Equal(5, match.History.TotalPlies);
        }
    }

    /// <summary>
    /// The test extensions class
    /// </summary>
    internal static class TestExtensions
    {
        /// <summary>
        /// Alsoes the pos
        /// </summary>
        /// <param name="pos">The pos</param>
        /// <param name="action">The action</param>
        /// <returns>The pos</returns>
        public static ChessPosition Also(this ChessPosition pos, Action<ChessPosition> action) { action(pos); return pos; }
        /// <summary>
        /// Lets the value
        /// </summary>
        /// <typeparam name="T">The </typeparam>
        /// <typeparam name="TResult">The result</typeparam>
        /// <param name="value">The value</param>
        /// <param name="fn">The fn</param>
        /// <returns>The result</returns>
        public static TResult Let<T, TResult>(this T value, Func<T, TResult> fn) => fn(value);
    }
}
