// --------------------------------------------------------------------------
//  File:MatchManager.cs
//  Alis: GRANDMASTER CHESS - match lifecycle, turns, clocks, history replay and results
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.GrandmasterChess
{
    /// <summary>Owns a single chess match from setup to result, independent from rendering.</summary>
    public sealed class ChessMatch
    {
        public GameMode Mode = GameMode.VsAI;
        public DifficultyLevel Difficulty = DifficultyLevel.Normal;
        public PieceColor HumanColor = PieceColor.White;
        public string WhiteName = "White";
        public string BlackName = "Black";
        public string EventName = "Grandmaster Chess";
        public string InitialFen = FENManager.StartFen;
        public TimeControl TimeControlConfig = TimeControl.None();
        public ClockManager Clocks = new ClockManager();
        public ChessPosition Position = ChessPosition.StartPosition();
        public readonly HistoryManager History = new HistoryManager();
        public readonly CapturedSet CapturedByWhite = new CapturedSet();
        public readonly CapturedSet CapturedByBlack = new CapturedSet();
        public GameOutcome Outcome;
        public DateTime StartedUtc = DateTime.UtcNow;
        public double ElapsedSeconds;
        public int MovesPlayedTotal;
        public bool StatsRecorded;
        private GameOutcome _storedOutcome;

        public bool IsFinished => Outcome != null;
        public bool IsOngoing => Outcome == null;
        public PieceColor SideToMove => Position.SideToMove;
        public bool IsAiTurn => Mode == GameMode.VsAI && !IsFinished && Position.SideToMove != HumanColor;
        public bool IsHumanTurn => Mode != GameMode.VsAI || Position.SideToMove == HumanColor;
        public bool ViewingLivePosition => History.CurrentPly == History.TotalPlies;
        public string Fen => FENManager.ToFen(Position);
        public GameStatus CurrentStatus => ChessRules.Evaluate(Position);
        public bool AllowUndo => Mode != GameMode.Puzzle && Mode != GameMode.Training && History.Records.Count > 0;

        public static ChessMatch Create(GameMode mode, PieceColor humanColor, DifficultyLevel difficulty, TimeControl timeControl,
            string whiteName, string blackName, string fen = null, string eventName = "Grandmaster Chess")
        {
            ChessMatch match = new ChessMatch();
            match.Mode = mode;
            match.HumanColor = humanColor;
            match.Difficulty = difficulty;
            match.TimeControlConfig = timeControl ?? TimeControl.None();
            match.Clocks = mode == GameMode.Analysis || mode == GameMode.Puzzle || mode == GameMode.Training
                ? new ClockManager() : new ClockManager(match.TimeControlConfig);
            match.InitialFen = string.IsNullOrWhiteSpace(fen) ? FENManager.StartFen : fen.Trim();
            match.Position = FENManager.Parse(match.InitialFen);
            if (mode == GameMode.VsAI)
            {
                match.WhiteName = string.IsNullOrWhiteSpace(whiteName) ? (humanColor == PieceColor.White ? "Player" : "Engine") : whiteName;
                match.BlackName = string.IsNullOrWhiteSpace(blackName) ? (humanColor == PieceColor.Black ? "Player" : "Engine") : blackName;
            }
            else
            {
                match.WhiteName = string.IsNullOrWhiteSpace(whiteName) ? "White" : whiteName;
                match.BlackName = string.IsNullOrWhiteSpace(blackName) ? "Black" : blackName;
            }
            match.EventName = eventName;
            return match;
        }

        public List<ChessMove> LegalMoves() => MoveGenerator.GenerateLegalMoves(Position);
        public List<ChessMove> LegalMovesFrom(int square)
        {
            List<ChessMove> all = LegalMoves();
            List<ChessMove> result = new List<ChessMove>();
            for (int i = 0; i < all.Count; i++) if (all[i].From == square) result.Add(all[i]);
            return result;
        }

        public bool IsLegal(ChessMove move) => LegalMoveGenerator.IsLegal(Position, move);

        /// <summary>Applies a move after full legality validation. AI moves must be flagged as fromAi.</summary>
        public bool TryMakeMove(ChessMove move, bool fromAi = false)
        {
            if (IsFinished) return false;
            if (!ViewingLivePosition && Mode != GameMode.Analysis && Mode != GameMode.FreePlay && Mode != GameMode.Opening) return false;
            if (Mode == GameMode.VsAI)
            {
                if (fromAi && Position.SideToMove == HumanColor) return false;
                if (!fromAi && Position.SideToMove != HumanColor) return false;
            }
            if (!LegalMoveGenerator.TryCanonicalize(Position, move, out ChessMove canonical)) return false;

            Piece movingPiece = Position.Get(canonical.From);
            Piece capturedPiece = canonical.IsEnPassant
                ? Position.Get(movingPiece.Color == PieceColor.White ? canonical.To + 8 : canonical.To - 8)
                : Position.Get(canonical.To);
            string san = PGNManager.ToSan(Position, canonical);
            string fenBefore = FENManager.ToFen(Position);
            GameStatus after;

            Position.MakeMove(canonical);
            Clocks.AddIncrement(movingPiece.Color);
            after = ChessRules.Evaluate(Position);
            MoveRecord record = new MoveRecord
            {
                Move = canonical,
                San = san,
                FenBefore = fenBefore,
                FenAfter = FENManager.ToFen(Position),
                CapturedType = capturedPiece.IsNone ? PieceType.None : capturedPiece.Type,
                MovedType = movingPiece.Type,
                MovedColor = movingPiece.Color,
                IsCheck = after.IsCheck,
                IsCheckmate = after.IsCheckmate,
                IsCastle = canonical.IsCastle,
                IsPromotion = canonical.IsPromotion,
                WhiteClockMs = Clocks.WhiteMilliseconds,
                BlackClockMs = Clocks.BlackMilliseconds
            };
            History.Append(record);
            if (!capturedPiece.IsNone)
            {
                if (movingPiece.Color == PieceColor.White) CapturedByWhite.Pieces.Add(capturedPiece.Type);
                else CapturedByBlack.Pieces.Add(capturedPiece.Type);
            }
            MovesPlayedTotal++;
            if (after.IsOver && Mode != GameMode.Analysis && Mode != GameMode.Opening) FinishFromStatus(after);
            return true;
        }

        /// <summary>Advances the real-time clock for the side to move and applies flag-fall.</summary>
        public void Tick(double deltaSeconds)
        {
            if (IsFinished) return;
            if (!Clocks.Enabled) { ElapsedSeconds += Math.Max(0, deltaSeconds); return; }
            ElapsedSeconds += Math.Max(0, deltaSeconds);
            PieceColor flagged = Clocks.Tick(deltaSeconds, Position.SideToMove);
            if (flagged != PieceColor.None) FinishTimeout(flagged);
        }

        private void FinishTimeout(PieceColor flagged)
        {
            PieceColor winner = flagged == PieceColor.White ? PieceColor.Black : PieceColor.White;
            if (!HasMatingMaterial(winner))
            {
                Finish(GameResultKind.Draw, TerminationReason.Timeout, "Time expired; draw because the opponent has no mating material.");
                return;
            }
            GameResultKind result = winner == PieceColor.White ? GameResultKind.WhiteWins : GameResultKind.BlackWins;
            ChessRules.Evaluate(Position);
            Finish(result, TerminationReason.Timeout, (winner == PieceColor.White ? WhiteName : BlackName) + " wins on time.");
        }

        private bool HasMatingMaterial(PieceColor color)
        {
            int minors = 0;
            bool bishop = false, knight = false;
            for (int i = 0; i < 64; i++)
            {
                Piece p = Position.Get(i);
                if (p.Color != color || p.IsNone) continue;
                if (p.Type == PieceType.Pawn || p.Type == PieceType.Rook || p.Type == PieceType.Queen) return true;
                if (p.Type == PieceType.Bishop) { minors++; bishop = true; }
                if (p.Type == PieceType.Knight) { minors++; knight = true; }
            }
            return minors >= 2 && (bishop || knight);
        }

        public bool ClaimDraw()
        {
            if (IsFinished) return false;
            TerminationReason claim = ChessRules.ClaimableDraw(Position);
            if (claim == TerminationReason.None) return false;
            Finish(GameResultKind.Draw, claim, ChessRules.ReasonText(claim) + ".");
            return true;
        }

        public void Resign(PieceColor color)
        {
            if (IsFinished) return;
            PieceColor winner = color == PieceColor.White ? PieceColor.Black : PieceColor.White;
            Finish(winner == PieceColor.White ? GameResultKind.WhiteWins : GameResultKind.BlackWins,
                TerminationReason.Resignation, (color == PieceColor.White ? WhiteName : BlackName) + " resigned.");
        }

        public void AgreeDraw()
        {
            if (IsFinished) return;
            Finish(GameResultKind.Draw, TerminationReason.Agreement, "Draw by agreement.");
        }

        public void Abandon()
        {
            if (IsFinished) return;
            Finish(GameResultKind.Draw, TerminationReason.Abandoned, "Game abandoned before completion.");
        }

        private void FinishFromStatus(GameStatus status)
        {
            string summary;
            if (status.IsCheckmate)
                summary = (status.Result == GameResultKind.WhiteWins ? BlackName : WhiteName) + " wins by checkmate.";
            else summary = ChessRules.ReasonText(status.Reason) + ".";
            Finish(status.Result, status.Reason, summary);
        }

        public void Finish(GameResultKind result, TerminationReason reason, string summary)
        {
            if (Outcome != null) return;
            GameOutcome outcome = new GameOutcome
            {
                Result = result,
                Reason = reason,
                Summary = summary,
                Plies = History.TotalPlies,
                DurationSeconds = (float)ElapsedSeconds
            };
            if (result == GameResultKind.WhiteWins) outcome.WinnerName = WhiteName;
            else if (result == GameResultKind.BlackWins) outcome.WinnerName = BlackName;
            if (Mode == GameMode.VsAI)
            {
                bool playerWhite = HumanColor == PieceColor.White;
                outcome.PlayerWon = (result == GameResultKind.WhiteWins && playerWhite) || (result == GameResultKind.BlackWins && !playerWhite);
            }
            Outcome = outcome;
            _storedOutcome = outcome;
        }

        /// <summary>Rebuilds the position at any historical ply without losing later moves.</summary>
        public bool JumpToPly(int ply)
        {
            ply = Math.Max(0, Math.Min(History.TotalPlies, ply));
            ChessPosition restored;
            try { restored = FENManager.Parse(InitialFen); }
            catch (Exception) { return false; }
            CapturedByWhite.Pieces.Clear();
            CapturedByBlack.Pieces.Clear();
            Clocks.Reset();
            for (int i = 0; i < ply; i++)
            {
                MoveRecord rec = History.Records[i];
                Piece mover = restored.Get(rec.Move.From);
                Piece captured = rec.Move.IsEnPassant
                    ? restored.Get(mover.Color == PieceColor.White ? rec.Move.To + 8 : rec.Move.To - 8)
                    : restored.Get(rec.Move.To);
                restored.MakeMove(rec.Move);
                if (!captured.IsNone)
                {
                    if (mover.Color == PieceColor.White) CapturedByWhite.Pieces.Add(captured.Type);
                    else CapturedByBlack.Pieces.Add(captured.Type);
                }
                Clocks.SetRemaining(PieceColor.White, rec.WhiteClockMs);
                Clocks.SetRemaining(PieceColor.Black, rec.BlackClockMs);
            }
            Position = restored;
            History.SetCursor(ply);
            Outcome = null;
            if (ply == History.TotalPlies && Mode != GameMode.Analysis && Mode != GameMode.Opening)
            {
                if (_storedOutcome != null) Outcome = _storedOutcome;
                else
                {
                    GameStatus status = ChessRules.Evaluate(Position);
                    if (status.IsOver) FinishFromStatus(status);
                }
            }
            return true;
        }

        public bool UndoLast()
        {
            if (IsFinished && Mode != GameMode.Analysis) return false;
            if (History.CurrentPly <= 0) return false;
            return JumpToPly(History.CurrentPly - 1);
        }

        public bool RedoNext()
        {
            if (History.CurrentPly >= History.TotalPlies) return false;
            return JumpToPly(History.CurrentPly + 1);
        }

        public string CurrentFenForSave() => FENManager.ToFen(Position);
        public string ExportPgn() => PGNManager.ExportPgn(EventName, WhiteName, BlackName, Outcome != null ? Outcome.Result.ResultText() : "*", InitialFen, History.SanMoves());
    }

    public static class GameResultExtensions
    {
        public static string ResultText(this GameResultKind result)
        {
            switch (result)
            {
                case GameResultKind.WhiteWins: return "1-0";
                case GameResultKind.BlackWins: return "0-1";
                case GameResultKind.Draw: return "1/2-1/2";
                default: return "*";
            }
        }
    }
}
