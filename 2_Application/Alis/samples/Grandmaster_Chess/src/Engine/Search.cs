// --------------------------------------------------------------------------
//  File:Search.cs
//  Alis: GRANDMASTER CHESS - iterative deepening alpha-beta with quiescence
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;

namespace Alis.Sample.GrandmasterChess
{
    public sealed class RootMoveScore
    {
        public ChessMove Move;
        public int Score;
        public string San;
    }

    public sealed class SearchResult
    {
        public ChessMove BestMove;
        public int Score;
        public int Depth;
        public long Nodes;
        public long ElapsedMilliseconds;
        public int MateIn;
        public readonly List<ChessMove> PrincipalVariation = new List<ChessMove>();
        public readonly List<RootMoveScore> RootMoves = new List<RootMoveScore>();
        public bool LegalFound => !BestMove.Equals(default(ChessMove)) || RootMoves.Count > 0;
    }

    /// <summary>Negamax alpha-beta search with TT, killers, history, quiescence and iterative deepening.</summary>
    internal sealed class AlphaBetaSearch
    {
        public const int MateScore = 30_000;
        private const int Infinity = 40_000;
        private const int MaxPly = 64;

        private readonly ChessPosition _pos;
        private readonly TranspositionTable _tt;
        private readonly MoveOrderingState _ordering = new MoveOrderingState();
        private readonly Stopwatch _clock = new Stopwatch();
        private CancellationToken _token;
        private int _timeLimitMs;
        private long _nodes;
        private bool _aborted;

        public AlphaBetaSearch(ChessPosition position)
        {
            _pos = position;
            _tt = new TranspositionTable(17);
        }

        public TranspositionTable Table => _tt;
        public long Nodes => _nodes;

        public SearchResult Search(int maxDepth, int timeLimitMs, CancellationToken token)
        {
            _token = token;
            _timeLimitMs = Math.Max(1, timeLimitMs);
            _nodes = 0;
            _aborted = false;
            _tt.Clear();
            _ordering.Clear();
            _clock.Restart();

            SearchResult result = new SearchResult();
            List<ChessMove> legal = MoveGenerator.GenerateLegalMoves(_pos);
            if (legal.Count == 0) { result.ElapsedMilliseconds = _clock.ElapsedMilliseconds; return result; }
            result.BestMove = legal[0];
            result.Score = 0;
            result.RootMoves.Add(new RootMoveScore { Move = legal[0], Score = 0, San = PGNManager.ToSan(_pos, legal[0]) });

            for (int depth = 1; depth <= Math.Max(1, maxDepth); depth++)
            {
                List<RootMoveScore> iteration = new List<RootMoveScore>();
                ChessMove bestThis = default(ChessMove);
                int bestScoreThis = -Infinity;
                bool haveBest = false;

                // Search the previous iteration's best move first.
                ChessMove preferred = result.BestMove;
                MoveOrdering.Order(_pos, legal, preferred, null, null, 0);
                int alpha = -Infinity, beta = Infinity;
                for (int i = 0; i < legal.Count; i++)
                {
                    if (ShouldAbort()) { _aborted = true; break; }
                    ChessMove move = legal[i];
                    _pos.MakeMove(move);
                    int score = -AlphaBeta(depth - 1, -beta, -alpha, 1, true);
                    _pos.UndoMove();
                    if (_aborted) break;
                    int sanScore = score;
                    iteration.Add(new RootMoveScore { Move = move, Score = sanScore, San = PGNManager.ToSan(_pos, move) });
                    if (!haveBest || score > bestScoreThis)
                    {
                        bestScoreThis = score;
                        bestThis = move;
                        haveBest = true;
                    }
                    if (score > alpha) alpha = score;
                }

                if (!_aborted && haveBest)
                {
                    result.BestMove = bestThis;
                    result.Score = bestScoreThis;
                    result.Depth = depth;
                    result.Nodes = _nodes;
                    result.ElapsedMilliseconds = _clock.ElapsedMilliseconds;
                    result.RootMoves.Clear();
                    // Keep only the fully searched iteration and sort best-first.
                    iteration.Sort((a, b) => b.Score.CompareTo(a.Score));
                    result.RootMoves.AddRange(iteration);
                    // Stop early on a forced mate once a shortest mate is proven at this iteration depth.
                    if (Math.Abs(bestScoreThis) >= MateScore - 100) break;
                    if (_clock.ElapsedMilliseconds >= _timeLimitMs) break;
                }
                else break;
            }

            BuildPrincipalVariation(result);
            result.Nodes = _nodes;
            result.ElapsedMilliseconds = _clock.ElapsedMilliseconds;
            if (Math.Abs(result.Score) > MateScore - 1000)
                result.MateIn = result.Score > 0 ? (MateScore - result.Score + 1) / 2 : -((MateScore + result.Score + 1) / 2);
            else result.MateIn = 0;
            return result;
        }

        private void BuildPrincipalVariation(SearchResult result)
        {
            int made = 0;
            HashSet<ulong> seen = new HashSet<ulong>();
            while (made < 16)
            {
                if (!_tt.TryProbe(_pos.Hash, out TTEntry entry)) break;
                ChessMove move = entry.BestMove;
                if (!LegalMoveGenerator.IsLegal(_pos, move)) break;
                result.PrincipalVariation.Add(move);
                _pos.MakeMove(move);
                made++;
                if (!seen.Add(_pos.Hash)) break;
            }
            for (int i = 0; i < made; i++) _pos.UndoMove();
        }

        private bool ShouldAbort()
        {
            if (_aborted) return true;
            if (_token.IsCancellationRequested) { _aborted = true; return true; }
            if ((_nodes & 2047) == 0 && _clock.ElapsedMilliseconds >= _timeLimitMs) { _aborted = true; return true; }
            return false;
        }

        private int AlphaBeta(int depth, int alpha, int beta, int ply, bool allowNull)
        {
            if (MaterialDraw()) return 0;
            if (ply > 0)
            {
                if (_pos.RepetitionCount() >= 2 || _pos.HalfmoveClock >= 100) return 0;
                if (ply >= MaxPly) return Evaluation.EvaluateForSideToMove(_pos);
            }
            if (depth <= 0) return Quiescence(alpha, beta, ply, 0);

            _nodes++;
            if (ShouldAbort()) return 0;
            bool inCheck = MoveGenerator.InCheck(_pos, _pos.SideToMove);
            List<ChessMove> legal = MoveGenerator.GenerateLegalMoves(_pos);
            if (legal.Count == 0) return inCheck ? -MateScore + ply : 0;

            ChessMove ttMove = default(ChessMove);
            int originalAlpha = alpha;
            if (_tt.TryProbe(_pos.Hash, out TTEntry entry))
            {
                ttMove = entry.BestMove;
                if (entry.Depth >= depth)
                {
                    if (entry.Flag == TranspositionTable.Exact) return entry.Score;
                    if (entry.Flag == TranspositionTable.LowerBound && entry.Score >= beta) return entry.Score;
                    if (entry.Flag == TranspositionTable.UpperBound && entry.Score <= alpha) return entry.Score;
                }
            }

            MoveOrdering.Order(_pos, legal, ttMove, _ordering.Killers, _ordering.History, ply);
            int bestScore = -Infinity;
            ChessMove bestMove = legal[0];

            for (int i = 0; i < legal.Count; i++)
            {
                ChessMove move = legal[i];
                _pos.MakeMove(move);
                int score = -AlphaBeta(depth - 1, -beta, -alpha, ply + 1, true);
                _pos.UndoMove();
                if (_aborted) return 0;
                if (score > bestScore) { bestScore = score; bestMove = move; }
                if (score > alpha) alpha = score;
                if (alpha >= beta)
                {
                    if (!move.IsCapture && !move.IsPromotion)
                    {
                        _ordering.StoreKiller(ply, move);
                        _ordering.AddHistory(move.From, move.To, depth);
                    }
                    break;
                }
            }

            byte flag = bestScore <= originalAlpha ? TranspositionTable.UpperBound
                : bestScore >= beta ? TranspositionTable.LowerBound : TranspositionTable.Exact;
            _tt.Store(_pos.Hash, depth, bestScore, flag, bestMove);
            return bestScore;
        }

        private int Quiescence(int alpha, int beta, int ply, int qdepth)
        {
            if (MaterialDraw()) return 0;
            _nodes++;
            if (ShouldAbort()) return 0;
            if (ply > 0 && (_pos.RepetitionCount() >= 2 || _pos.HalfmoveClock >= 100)) return 0;
            if (ply >= MaxPly || qdepth >= 8) return Evaluation.EvaluateForSideToMove(_pos);

            bool inCheck = MoveGenerator.InCheck(_pos, _pos.SideToMove);
            if (!inCheck)
            {
                int standPat = Evaluation.EvaluateForSideToMove(_pos);
                if (standPat >= beta) return beta;
                if (standPat > alpha) alpha = standPat;
            }

            List<ChessMove> legal = MoveGenerator.GenerateLegalMoves(_pos);
            if (legal.Count == 0) return inCheck ? -MateScore + ply : 0;

            List<ChessMove> candidates = new List<ChessMove>(inCheck ? legal.Count : 12);
            for (int i = 0; i < legal.Count; i++)
            {
                ChessMove m = legal[i];
                if (inCheck || m.IsCapture || m.IsPromotion) candidates.Add(m);
            }
            if (candidates.Count == 0) return alpha;
            MoveOrdering.Order(_pos, candidates, default(ChessMove), null, null, ply);

            for (int i = 0; i < candidates.Count; i++)
            {
                ChessMove move = candidates[i];
                _pos.MakeMove(move);
                int score = -Quiescence(-beta, -alpha, ply + 1, qdepth + 1);
                _pos.UndoMove();
                if (_aborted) return 0;
                if (score >= beta) return beta;
                if (score > alpha) alpha = score;
            }
            return alpha;
        }

        private bool MaterialDraw()
        {
            // Cheap exact check only when the board is nearly empty; the evaluator's draw rules are mirrored here.
            return _pos.HalfmoveClock >= 150; // definitive automatic 50-move threshold (100 halfmoves is claimable in match rules)
        }
    }

    internal sealed class MoveOrderingState
    {
        public readonly ChessMove[,] Killers = new ChessMove[64, 2];
        public readonly int[,] History = new int[64, 64];

        public MoveOrderingState() { Clear(); }

        public void Clear()
        {
            for (int i = 0; i < 64; i++)
            {
                Killers[i, 0] = default(ChessMove);
                Killers[i, 1] = default(ChessMove);
                for (int j = 0; j < 64; j++) History[i, j] = 0;
            }
        }

        public void StoreKiller(int ply, ChessMove move)
        {
            if (ply < 0 || ply >= 64) return;
            if (!Killers[ply, 0].Equals(move))
            {
                Killers[ply, 1] = Killers[ply, 0];
                Killers[ply, 0] = move;
            }
        }

        public void AddHistory(int from, int to, int depth)
        {
            int value = History[from, to] + depth * depth * 4;
            History[from, to] = Math.Min(value, 400_000);
        }
    }
}
