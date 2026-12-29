// --------------------------------------------------------------------------
//  File:TetrisGame.cs
//  Alis: TETRIS BLOCK MASTER - deterministic fixed-timer Tetris simulation
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.Tetris
{
    public sealed class TetrisGame
    {
        public const double FixedStep = 1.0 / 120.0;
        public const int SpawnX = 3;
        public const int SpawnY = 0;

        private static int _seedCounter;

        private readonly List<GameEvent> _events = new List<GameEvent>();
        private TetrisGameOptions _options = new TetrisGameOptions();
        private TetrisBoard _board = new TetrisBoard();
        private PieceGenerator _generator;
        private ActivePiece _current;
        private TetrominoType? _holdPiece;
        private bool _holdUsed;
        private bool _paused;
        private bool _softDropHeld;
        private bool _abandoned;
        private bool _timeExpired;
        private bool _challengeFailed;
        private bool _statsRecorded;
        private TetrisGameState _state = TetrisGameState.Playing;
        private int _heldDirection;
        private double _dasTimer;
        private double _arrTimer;
        private double _gravityAccumulator;
        private double _lockTimer;
        private int _lockResetCount;
        private double _elapsedTime;
        private double _timeRemaining;
        private int _score;
        private int _linesCleared;
        private int _level = 1;
        private int _piecesUsed;
        private int _combo;
        private int _maxCombo;
        private int _backToBackChain;
        private int _maxBackToBack;
        private int _consecutiveTetrises;
        private int _maxConsecutiveTetrises;
        private int _tetrises;
        private int _tspinsTotal;
        private int _tspinMinis;
        private int _tspinFulls;
        private int _tspinsWithLines;
        private int _tspinsNoLines;
        private int _perfectClears;
        private int _holdUses;
        private int _singleLines;
        private int _doubleLines;
        private int _tripleLines;
        private int _quadLines;
        private int _softDropCells;
        private int _hardDropCells;
        private TSpinKind _lastTSpinKind;
        private int _lastClearLines;
        private ulong _seedUsed;

        private readonly int[] _linesByPiece = new int[7];
        private readonly int[] _piecesByType = new int[7];

        private TetrisGame(TetrisGameOptions options)
        {
            Initialize(options ?? new TetrisGameOptions());
        }

        public static TetrisGame Create(TetrisGameOptions options) => new TetrisGame(options);

        public TetrisGameOptions Options => _options;
        public TetrisBoard Board => _board;
        public ActivePiece Current => _current;
        public PieceGenerator Generator => _generator;
        public TetrominoType? HoldPiece => _holdPiece;
        public bool HoldUsed => _holdUsed;
        public bool HoldEnabled => _options.HoldEnabled;
        public bool SoftDropHeld => _softDropHeld;
        public int HeldDirection => _heldDirection;
        public TetrisGameState State => _state;
        public TetrisGameState GameState => _state;
        public bool GameEnded => _state != TetrisGameState.Playing;
        public bool CompletedSuccessfully => _state == TetrisGameState.Completed && !_challengeFailed;
        public bool ChallengeFailed => _challengeFailed;
        public bool ChallengeWon => _options.Mode == GameMode.Challenge && _state == TetrisGameState.Completed && !_challengeFailed;
        public bool TimeExpired => _timeExpired;
        public bool Abandoned => _abandoned;
        public bool StatsRecorded { get { return _statsRecorded; } set { _statsRecorded = value; } }
        public TetrisChallengeDefinition Challenge => _options.Challenge;
        public ulong SeedUsed => _seedUsed;

        public int Score => _score;
        public int LinesCleared => _linesCleared;
        public int Level => _level;
        public int StartLevel => _options.StartLevel;
        public int LinesGoal => _options.GoalLines;
        public int PieceLimit => _options.PieceLimit;
        public int PiecesUsed => _piecesUsed;
        public int Combo => _combo;
        public int MaxCombo => _maxCombo;
        public int BackToBackChain => _backToBackChain;
        public int MaxBackToBack => _maxBackToBack;
        public int ConsecutiveTetrises => _consecutiveTetrises;
        public int MaxConsecutiveTetrises => _maxConsecutiveTetrises;
        public int Tetrises => _tetrises;
        public int TSpinsTotal => _tspinsTotal;
        public int TSpinMinis => _tspinMinis;
        public int TSpinFulls => _tspinFulls;
        public int TSpinsWithLines => _tspinsWithLines;
        public int TSpinsNoLines => _tspinsNoLines;
        public int PerfectClears => _perfectClears;
        public int HoldUses => _holdUses;
        public int SingleLines => _singleLines;
        public int DoubleLines => _doubleLines;
        public int TripleLines => _tripleLines;
        public int QuadLines => _quadLines;
        public int SoftDropCells => _softDropCells;
        public int HardDropCells => _hardDropCells;
        public TSpinKind LastTSpinKind => _lastTSpinKind;
        public int LastClearLines => _lastClearLines;
        public double ElapsedTime => _elapsedTime;
        public double TimeRemaining => _timeRemaining;
        public bool HasTimeLimit => _options.TimeLimitSeconds > 0;
        public double GravitySeconds => GravityTable.GetSeconds(_level, _options.GravityScale);
        public double SoftDropSeconds => GravityTable.GetSoftDropSeconds(GravitySeconds);
        public bool IsGrounded => _current != null && !_board.IsValid(_current.Type, _current.Rotation, _current.X, _current.Y + 1);
        public double LockTimer => _lockTimer;
        public int LockResetCount => _lockResetCount;
        public int GhostY => _current == null ? 0 : _board.GetDropY(_current);
        public IReadOnlyList<TetrominoType> NextPreview => _generator != null ? _generator.Preview : Array.Empty<TetrominoType>();

        public int LinesFromPiece(int pieceIndex) => pieceIndex >= 0 && pieceIndex < 7 ? _linesByPiece[pieceIndex] : 0;
        public int PiecesOfType(int pieceIndex) => pieceIndex >= 0 && pieceIndex < 7 ? _piecesByType[pieceIndex] : 0;

        /// <summary>When true, Update, timers and input are frozen. Finished games cannot be paused.</summary>
        public bool Paused
        {
            get { return _paused; }
            set
            {
                if (_state != TetrisGameState.Playing) { _paused = false; return; }
                if (_paused == value) return;
                _paused = value;
                if (_paused)
                {
                    _heldDirection = 0;
                    _softDropHeld = false;
                }
            }
        }

        private static ulong NextSeed()
        {
            _seedCounter++;
            ulong ticks = (ulong)DateTime.UtcNow.Ticks;
            return ticks ^ ((ulong)_seedCounter * 0x9E3779B97F4A7C15UL) ^ 0xA5A5A5A5A5A5A5A5UL | 1UL;
        }

        private static void Sanitize(TetrisGameOptions o)
        {
            o.StartLevel = Math.Max(1, Math.Min(99, o.StartLevel));
            o.LinesPerLevel = Math.Max(1, Math.Min(100, o.LinesPerLevel));
            if (double.IsNaN(o.GravityScale) || double.IsInfinity(o.GravityScale)) o.GravityScale = 1.0;
            o.GravityScale = Math.Max(0.05, Math.Min(20.0, o.GravityScale));
            if (double.IsNaN(o.LockDelay) || double.IsInfinity(o.LockDelay)) o.LockDelay = 0.5;
            o.LockDelay = Math.Max(0.0, Math.Min(10.0, o.LockDelay));
            o.MaxLockResets = Math.Max(0, Math.Min(100, o.MaxLockResets));
            o.NextCount = Math.Max(1, Math.Min(5, o.NextCount));
            if (double.IsNaN(o.DasSeconds) || double.IsInfinity(o.DasSeconds)) o.DasSeconds = 0.167;
            o.DasSeconds = Math.Max(0.0, Math.Min(2.0, o.DasSeconds));
            if (double.IsNaN(o.ArrSeconds) || double.IsInfinity(o.ArrSeconds)) o.ArrSeconds = 0.033;
            o.ArrSeconds = Math.Max(0.0, Math.Min(1.0, o.ArrSeconds));
            o.SoftDropScorePerCell = Math.Max(0, Math.Min(100, o.SoftDropScorePerCell));
            o.HardDropScorePerCell = Math.Max(0, Math.Min(100, o.HardDropScorePerCell));
            o.GoalLines = Math.Max(0, Math.Min(10000, o.GoalLines));
            o.PieceLimit = Math.Max(0, Math.Min(100000, o.PieceLimit));
            if (double.IsNaN(o.TimeLimitSeconds) || double.IsInfinity(o.TimeLimitSeconds) || o.TimeLimitSeconds < 0) o.TimeLimitSeconds = 0;
            o.TimeLimitSeconds = Math.Min(86400.0, o.TimeLimitSeconds);
            if (double.IsNaN(o.GhostOpacity) || double.IsInfinity(o.GhostOpacity)) o.GhostOpacity = 0.35;
            o.GhostOpacity = Math.Max(0.05, Math.Min(0.95, o.GhostOpacity));
        }

        private void Initialize(TetrisGameOptions requested)
        {
            _options = requested.Clone();
            if (_options.Mode == GameMode.Challenge && _options.Challenge != null)
            {
                _options.Challenge = _options.Challenge.Clone();
                _options.Challenge.ApplyToOptions(_options);
            }
            Sanitize(_options);
            _board = new TetrisBoard();
            _events.Clear();
            _holdPiece = null;
            _holdUsed = false;
            _paused = false;
            _softDropHeld = false;
            _abandoned = false;
            _timeExpired = false;
            _challengeFailed = false;
            _statsRecorded = false;
            _state = TetrisGameState.Playing;
            _heldDirection = 0;
            _dasTimer = 0;
            _arrTimer = 0;
            _gravityAccumulator = 0;
            _lockTimer = 0;
            _lockResetCount = 0;
            _elapsedTime = 0;
            _timeRemaining = _options.TimeLimitSeconds > 0 ? _options.TimeLimitSeconds : double.PositiveInfinity;
            _score = 0;
            _linesCleared = 0;
            _level = _options.StartLevel;
            _piecesUsed = 0;
            _combo = 0;
            _maxCombo = 0;
            _backToBackChain = 0;
            _maxBackToBack = 0;
            _consecutiveTetrises = 0;
            _maxConsecutiveTetrises = 0;
            _tetrises = 0;
            _tspinsTotal = 0;
            _tspinMinis = 0;
            _tspinFulls = 0;
            _tspinsWithLines = 0;
            _tspinsNoLines = 0;
            _perfectClears = 0;
            _holdUses = 0;
            _singleLines = 0;
            _doubleLines = 0;
            _tripleLines = 0;
            _quadLines = 0;
            _softDropCells = 0;
            _hardDropCells = 0;
            _lastTSpinKind = TSpinKind.None;
            _lastClearLines = 0;
            Array.Clear(_linesByPiece, 0, _linesByPiece.Length);
            Array.Clear(_piecesByType, 0, _piecesByType.Length);
            _seedUsed = _options.Seed ?? NextSeed();
            _options.Seed = _seedUsed;
            _generator = new PieceGenerator(_seedUsed, _options.FixedPieceSequence);
            _generator.EnsurePreview(_options.NextCount);
            SpawnNextInternal();
        }

        /// <summary>Restarts the run with the same rules, clearing every transient board and scoring value.</summary>
        public void Restart()
        {
            Initialize(_options);
        }

        /// <summary>Marks a still-running game as abandoned so the host can record it once.</summary>
        public void Abandon()
        {
            if (_state != TetrisGameState.Playing) return;
            _abandoned = true;
            _paused = false;
            _heldDirection = 0;
            _softDropHeld = false;
            if (_options.Mode == GameMode.Challenge) _challengeFailed = true;
            _state = TetrisGameState.GameOver;
        }

        private void Emit(GameEventType type, int points = 0, int lines = 0, TetrominoType piece = TetrominoType.I,
            int combo = 0, int backToBack = 0, TSpinKind spin = TSpinKind.None, bool perfect = false, int rowMask = 0)
        {
            _events.Add(new GameEvent
            {
                Type = type, Points = points, Lines = lines, Piece = piece, Combo = combo,
                BackToBack = backToBack, TSpin = spin, PerfectClear = perfect, RowMask = rowMask
            });
        }

        public void DrainEvents(List<GameEvent> destination)
        {
            if (destination == null) { _events.Clear(); return; }
            for (int i = 0; i < _events.Count; i++) destination.Add(_events[i]);
            _events.Clear();
        }

        private void SpawnNextInternal()
        {
            _generator.EnsurePreview(_options.NextCount);
            TetrominoType type = _generator.NextType(Math.Max(_options.NextCount, 1));
            SpawnPiece(type);
        }

        private void SpawnPiece(TetrominoType type)
        {
            _current = new ActivePiece(type, SpawnX, SpawnY);
            _holdUsed = false;
            _gravityAccumulator = 0;
            _lockTimer = 0;
            _lockResetCount = 0;
            _arrTimer = 0;
            if (!_board.IsValid(_current))
            {
                EndGameOver();
                return;
            }
            Emit(GameEventType.PieceSpawn, piece: type);
        }

        private void EndGameOver()
        {
            if (_state != TetrisGameState.Playing) return;
            _state = TetrisGameState.GameOver;
            _paused = false;
            _heldDirection = 0;
            _softDropHeld = false;
            if (_options.Mode == GameMode.Challenge) _challengeFailed = true;
            Emit(GameEventType.GameOver);
        }

        private void CompleteRun()
        {
            if (_state != TetrisGameState.Playing) return;
            _state = TetrisGameState.Completed;
            _paused = false;
            _heldDirection = 0;
            _softDropHeld = false;
            Emit(GameEventType.Completed);
        }

        private void FailChallenge()
        {
            if (_state != TetrisGameState.Playing) return;
            _challengeFailed = true;
            _state = TetrisGameState.Completed;
            _paused = false;
            _heldDirection = 0;
            _softDropHeld = false;
            Emit(GameEventType.Completed);
        }

        /// <summary>Advances timers, horizontal auto-repeat, gravity and lock delay. Paused or finished games do nothing.</summary>
        public void Update(double deltaTime)
        {
            if (_paused || _state != TetrisGameState.Playing) return;
            if (double.IsNaN(deltaTime) || deltaTime <= 0) return;
            double dt = Math.Min(deltaTime, 3600.0);
            _elapsedTime += dt;

            if (_options.TimeLimitSeconds > 0)
            {
                _timeRemaining = Math.Max(0.0, _timeRemaining - dt);
                if (_timeRemaining <= 0.0)
                {
                    _timeExpired = true;
                    if (_options.Mode == GameMode.Challenge && _options.Challenge != null)
                    {
                        if (_options.Challenge.TargetConsecutiveTetrises <= 0 && _options.Challenge.TargetTSpins <= 0 && _options.Challenge.GoalLines <= 0)
                            CompleteRun();
                        else
                            FailChallenge();
                    }
                    else CompleteRun();
                    return;
                }
            }

            UpdateHorizontalRepeat(dt);
            if (_state != TetrisGameState.Playing) return;

            double interval = _softDropHeld ? SoftDropSeconds : GravitySeconds;
            _gravityAccumulator += dt;
            if (_gravityAccumulator > interval * 64.0) _gravityAccumulator = interval * 64.0;
            int steps = 0;
            while (_gravityAccumulator >= interval && steps < 64 && _state == TetrisGameState.Playing)
            {
                _gravityAccumulator -= interval;
                if (_board.IsValid(_current.Type, _current.Rotation, _current.X, _current.Y + 1))
                {
                    _current.Y++;
                    _current.LastActionWasRotation = false;
                    _lockTimer = 0;
                    _lockResetCount = 0;
                    if (_softDropHeld)
                    {
                        _score += _options.SoftDropScorePerCell;
                        _softDropCells++;
                    }
                    steps++;
                }
                else
                {
                    _gravityAccumulator = 0;
                    break;
                }
            }

            if (_state != TetrisGameState.Playing) return;
            if (IsGrounded)
            {
                _lockTimer += dt;
                if (_lockTimer >= _options.LockDelay) LockActivePiece();
            }
            else _lockTimer = 0;
        }

        private void UpdateHorizontalRepeat(double dt)
        {
            if (_heldDirection == 0) return;
            _dasTimer += dt;
            if (_dasTimer < _options.DasSeconds) return;
            if (_options.ArrSeconds <= 0.0)
            {
                if (_state == TetrisGameState.Playing) TryMoveHorizontal(_heldDirection);
                return;
            }
            _arrTimer += dt;
            int guard = 0;
            while (_arrTimer >= _options.ArrSeconds && guard < 12 && _state == TetrisGameState.Playing)
            {
                _arrTimer -= _options.ArrSeconds;
                if (!TryMoveHorizontal(_heldDirection)) { _arrTimer = 0; break; }
                guard++;
            }
        }

        private bool CanAct => _state == TetrisGameState.Playing && !_paused;

        /// <summary>Starts holding Left: performs one immediate step and begins the DAS/ARR timer.</summary>
        public bool PressLeft() => PressHorizontal(-1);

        /// <summary>Starts holding Right: performs one immediate step and begins the DAS/ARR timer.</summary>
        public bool PressRight() => PressHorizontal(1);

        private bool PressHorizontal(int direction)
        {
            if (!CanAct) return false;
            _heldDirection = direction;
            _dasTimer = 0;
            _arrTimer = 0;
            return TryMoveHorizontal(direction);
        }

        public void ReleaseLeft() { if (_heldDirection < 0) _heldDirection = 0; }
        public void ReleaseRight() { if (_heldDirection > 0) _heldDirection = 0; }
        public void ReleaseHorizontal() { _heldDirection = 0; }

        /// <summary>Moves one cell in the supplied direction. Does not start or alter key-repeat state.</summary>
        public bool MoveHorizontal(int direction)
        {
            if (!CanAct || (direction != 1 && direction != -1)) return false;
            return TryMoveHorizontal(direction);
        }

        private bool TryMoveHorizontal(int direction)
        {
            if (!CanAct) return false;
            if (!_board.IsValid(_current.Type, _current.Rotation, _current.X + direction, _current.Y)) return false;
            _current.X += direction;
            _current.LastActionWasRotation = false;
            AfterManipulation();
            Emit(GameEventType.PieceMoved, piece: _current.Type);
            return true;
        }

        public bool RotateClockwise() => Rotate(true);
        public bool RotateCounterClockwise() => Rotate(false);

        private bool Rotate(bool clockwise)
        {
            if (!CanAct) return false;
            RotationResult preview = RotationSystem.TryRotate(_board, _current, clockwise, _options.Rotation);
            if (!preview.Success)
            {
                Emit(GameEventType.InvalidAction, piece: _current.Type);
                return false;
            }
            RotationSystem.Apply(_board, _current, clockwise, _options.Rotation);
            AfterManipulation();
            Emit(GameEventType.PieceRotated, piece: _current.Type);
            return true;
        }

        /// <summary>Successful horizontal movement or rotation may restart lock delay, up to the configured reset limit.</summary>
        private void AfterManipulation()
        {
            if (IsGrounded)
            {
                if (_lockResetCount < _options.MaxLockResets)
                {
                    _lockTimer = 0;
                    _lockResetCount++;
                }
            }
            else
            {
                _lockTimer = 0;
                _lockResetCount = 0;
            }
        }

        /// <summary>Enables or disables accelerated falling. Score is granted per cell actually descended.</summary>
        public void SetSoftDrop(bool held)
        {
            if (!CanAct) return;
            if (_softDropHeld == held) return;
            _softDropHeld = held;
            if (held) Emit(GameEventType.SoftDrop, piece: _current.Type);
        }

        /// <summary>Drops to the lowest valid position, awards distance points and locks immediately.</summary>
        public int HardDrop()
        {
            if (!CanAct) return 0;
            int distance = _board.GetDropDistance(_current.Type, _current.Rotation, _current.X, _current.Y);
            int points = distance * _options.HardDropScorePerCell;
            if (distance > 0)
            {
                _current.Y += distance;
                _hardDropCells += distance;
                _score += points;
            }
            _gravityAccumulator = 0;
            Emit(GameEventType.HardDrop, points: points, piece: _current.Type);
            LockActivePiece();
            return distance;
        }

        /// <summary>Stores or swaps the current piece once per locked piece. Also used by challenges.</summary>
        public bool Hold()
        {
            if (!CanAct || !_options.HoldEnabled || _holdUsed) return false;
            if (_options.Challenge != null && _options.Challenge.NoHold)
            {
                _holdUses++;
                _holdUsed = true;
                FailChallenge();
                return false;
            }
            _holdUses++;
            _holdUsed = true;
            if (!_holdPiece.HasValue)
            {
                _holdPiece = _current.Type;
                SpawnNextInternal();
            }
            else
            {
                TetrominoType swap = _holdPiece.Value;
                _holdPiece = _current.Type;
                SpawnPiece(swap);
            }
            if (_state != TetrisGameState.Playing) return false;
            _holdUsed = true;
            Emit(GameEventType.Hold, piece: _holdPiece ?? _current.Type);
            return true;
        }

        /// <summary>Unique cells the active piece would occupy if dropped straight down.</summary>
        public bool GetGhostBlocks(BlockOffset[] destination)
        {
            if (destination == null || destination.Length < 4 || _current == null) return false;
            Tetromino.GetAbsoluteBlocks(_current.Type, _current.Rotation, _current.X, GhostY, destination);
            return true;
        }

        private TSpinKind DetectTSpin(ActivePiece piece, bool lastActionWasRotation)
        {
            if (piece == null || piece.Type != TetrominoType.T || !lastActionWasRotation) return TSpinKind.None;
            int x = piece.X, y = piece.Y;
            int filled = 0;
            if (CornerFilled(x, y)) filled++;
            if (CornerFilled(x + 2, y)) filled++;
            if (CornerFilled(x, y + 2)) filled++;
            if (CornerFilled(x + 2, y + 2)) filled++;
            if (filled < 3) return TSpinKind.None;
            bool frontA, frontB;
            switch (piece.Rotation)
            {
                case RotationState.Right:
                    frontA = CornerFilled(x + 2, y);
                    frontB = CornerFilled(x + 2, y + 2);
                    break;
                case RotationState.Two:
                    frontA = CornerFilled(x, y + 2);
                    frontB = CornerFilled(x + 2, y + 2);
                    break;
                case RotationState.Left:
                    frontA = CornerFilled(x, y);
                    frontB = CornerFilled(x, y + 2);
                    break;
                default:
                    frontA = CornerFilled(x, y);
                    frontB = CornerFilled(x + 2, y);
                    break;
            }
            if (frontA && frontB) return TSpinKind.Full;
            return piece.LastKickIndex == 4 ? TSpinKind.Full : TSpinKind.Mini;
        }

        private bool CornerFilled(int x, int y)
        {
            if (x < 0 || x >= TetrisBoard.Width || y >= TetrisBoard.TotalHeight) return true;
            if (y < 0) return false;
            return _board.CellAt(x, y).Occupied;
        }

        private static int BaseLineScore(int lines)
        {
            switch (lines)
            {
                case 1: return 100;
                case 2: return 300;
                case 3: return 500;
                case 4: return 800;
                default: return 0;
            }
        }

        private static int PerfectClearScore(int lines)
        {
            switch (lines)
            {
                case 1: return 800;
                case 2: return 1200;
                case 3: return 1800;
                case 4: return 2000;
                default: return 0;
            }
        }

        private void LockActivePiece()
        {
            if (_state != TetrisGameState.Playing || _current == null) return;
            ActivePiece locked = _current;
            TetrominoType type = locked.Type;
            TSpinKind spin = DetectTSpin(locked, locked.LastActionWasRotation);
            bool lockOut = _board.LockPiece(locked);
            _lastTSpinKind = spin;

            _piecesUsed++;
            _piecesByType[(int)type]++;
            _holdUsed = false;
            _heldDirection = 0;
            _softDropHeld = false;
            _gravityAccumulator = 0;
            _lockTimer = 0;
            _lockResetCount = 0;

            List<int> clearedRows;
            int cleared = _board.ClearFullLines(out clearedRows);
            int rowMask = 0;
            for (int i = 0; i < clearedRows.Count; i++) rowMask |= 1 << clearedRows[i];
            _lastClearLines = cleared;

            int levelForScore = Math.Max(1, _level);
            int lineBase = BaseLineScore(cleared) * levelForScore;
            int clearScore = 0;
            bool tSpinLineClear = spin != TSpinKind.None && cleared > 0;
            if (spin != TSpinKind.None)
            {
                if (_options.Scoring == ScoringStyle.Modern)
                {
                    if (spin == TSpinKind.Mini)
                    {
                        switch (cleared) { case 0: clearScore = 100 * levelForScore; break; case 1: clearScore = 200 * levelForScore; break; case 2: clearScore = 400 * levelForScore; break; default: clearScore = 600 * levelForScore; break; }
                    }
                    else
                    {
                        switch (cleared) { case 0: clearScore = 400 * levelForScore; break; case 1: clearScore = 800 * levelForScore; break; case 2: clearScore = 1200 * levelForScore; break; case 3: clearScore = 1600 * levelForScore; break; default: clearScore = 2000 * levelForScore; break; }
                    }
                }
                else
                {
                    if (cleared == 0) clearScore = (spin == TSpinKind.Mini ? 100 : 400) * levelForScore;
                    else clearScore = lineBase + lineBase / 2;
                }
            }
            else clearScore = lineBase;

            if (cleared > 0) _combo++; else _combo = 0;
            if (_combo > _maxCombo) _maxCombo = _combo;

            bool difficult = cleared == 4 || tSpinLineClear;
            if (difficult) _backToBackChain++;
            else if (cleared > 0) _backToBackChain = 0;
            if (_backToBackChain > _maxBackToBack) _maxBackToBack = _backToBackChain;
            bool backToBackActive = _backToBackChain >= 2;

            int comboBonus = 0;
            int b2bBonus = 0;
            if (_options.Scoring == ScoringStyle.Modern)
            {
                if (_combo > 1) comboBonus = 50 * (_combo - 1) * levelForScore;
                if (backToBackActive && cleared > 0 && difficult) b2bBonus = clearScore / 2;
            }

            bool perfect = cleared > 0 && _board.IsEmpty();
            int perfectBonus = 0;
            if (perfect)
            {
                _perfectClears++;
                int pcBase = PerfectClearScore(cleared);
                if (cleared == 4 && backToBackActive && _options.Scoring == ScoringStyle.Modern) pcBase += 1200;
                perfectBonus = pcBase * levelForScore;
            }

            int totalPoints = clearScore + comboBonus + b2bBonus + perfectBonus;
            _score += totalPoints;

            if (cleared > 0)
            {
                _linesCleared += cleared;
                _linesByPiece[(int)type] += cleared;
                switch (cleared)
                {
                    case 1: _singleLines++; break;
                    case 2: _doubleLines++; break;
                    case 3: _tripleLines++; break;
                    case 4: _quadLines++; _tetrises++; break;
                }
                if (cleared == 4) _consecutiveTetrises++;
                else _consecutiveTetrises = 0;
                if (_consecutiveTetrises > _maxConsecutiveTetrises) _maxConsecutiveTetrises = _consecutiveTetrises;
            }

            if (spin != TSpinKind.None)
            {
                _tspinsTotal++;
                if (spin == TSpinKind.Mini) _tspinMinis++; else _tspinFulls++;
                if (cleared > 0) _tspinsWithLines++; else _tspinsNoLines++;
            }

            int oldLevel = _level;
            if (_options.LevelProgression) _level = _options.StartLevel + _linesCleared / _options.LinesPerLevel;
            else _level = _options.StartLevel;

            Emit(GameEventType.PieceLocked, piece: type, lines: cleared, combo: _combo, backToBack: _backToBackChain, spin: spin, perfect: perfect, rowMask: rowMask);
            if (cleared > 0)
            {
                Emit(GameEventType.LineClear, points: totalPoints, lines: cleared, piece: type, combo: _combo,
                    backToBack: _backToBackChain, spin: spin, perfect: perfect, rowMask: rowMask);
                if (cleared == 4) Emit(GameEventType.Tetris, lines: 4, piece: type, combo: _combo, backToBack: _backToBackChain, perfect: perfect, rowMask: rowMask);
                if (spin != TSpinKind.None) Emit(GameEventType.TSpin, lines: cleared, piece: type, combo: _combo, backToBack: _backToBackChain, spin: spin, perfect: perfect, rowMask: rowMask);
                if (perfect) Emit(GameEventType.PerfectClear, points: perfectBonus, lines: cleared, piece: type, combo: _combo, backToBack: _backToBackChain, spin: spin, perfect: true, rowMask: rowMask);
            }
            else if (spin != TSpinKind.None)
            {
                Emit(GameEventType.TSpin, points: clearScore, lines: 0, piece: type, combo: _combo, backToBack: _backToBackChain, spin: spin);
            }

            if (_level > oldLevel) Emit(GameEventType.LevelUp, piece: type, lines: cleared, combo: _combo);

            // Objective evaluation happens before spawning the next piece so a winning lock always counts.
            EvaluateRunAfterLock();
            if (_state != TetrisGameState.Playing) return;
            if (lockOut) { EndGameOver(); return; }
            SpawnNextInternal();
        }

        private void EvaluateRunAfterLock()
        {
            if (_state != TetrisGameState.Playing) return;
            if (_options.Mode == GameMode.Challenge && _options.Challenge != null)
            {
                TetrisChallengeDefinition def = _options.Challenge;
                if (def.NoHold && _holdUses > 0) { FailChallenge(); return; }
                if (def.MaxPieces > 0 && _piecesUsed > def.MaxPieces && _linesCleared < def.GoalLines) { FailChallenge(); return; }
                bool done = false;
                if (def.GoalLines > 0 && _linesCleared >= def.GoalLines) done = true;
                if (def.TargetTSpins > 0 && _tspinsTotal >= def.TargetTSpins) done = true;
                if (def.TargetConsecutiveTetrises > 0 && _maxConsecutiveTetrises >= def.TargetConsecutiveTetrises) done = true;
                if (done) { CompleteRun(); return; }
                return;
            }
            if (_options.GoalLines > 0 && _linesCleared >= _options.GoalLines)
            {
                CompleteRun();
            }
        }

        public TetrisRunResult CreateResult()
        {
            TetrisRunResult r = new TetrisRunResult
            {
                Mode = _options.Mode, Score = _score, LevelReached = _level, StartLevel = _options.StartLevel,
                LinesCleared = _linesCleared, GoalLines = _options.GoalLines, DurationSeconds = _elapsedTime,
                TimeRemaining = HasTimeLimit ? Math.Max(0, _timeRemaining) : 0, TimeExpired = _timeExpired,
                Completed = _state == TetrisGameState.Completed && !_challengeFailed,
                ChallengeWon = ChallengeWon, ChallengeFailed = _challengeFailed, Abandoned = _abandoned,
                GameOver = _state == TetrisGameState.GameOver, TopOut = _state == TetrisGameState.GameOver && !_abandoned,
                ChallengeId = _options.Challenge != null ? _options.Challenge.Id : string.Empty,
                ChallengeName = _options.Challenge != null ? _options.Challenge.Name : string.Empty,
                PiecesUsed = _piecesUsed, HoldUses = _holdUses, Tetrises = _tetrises, TSpins = _tspinsTotal,
                TSpinMinis = _tspinMinis, TSpinFulls = _tspinFulls, TSpinsWithLines = _tspinsWithLines,
                TSpinsNoLines = _tspinsNoLines, PerfectClears = _perfectClears, MaxCombo = _maxCombo,
                MaxBackToBack = _maxBackToBack, MaxConsecutiveTetrises = _maxConsecutiveTetrises,
                SingleLines = _singleLines, DoubleLines = _doubleLines, TripleLines = _tripleLines, QuadLines = _quadLines,
                SoftDropCells = _softDropCells, HardDropCells = _hardDropCells,
                ScoredDouble = _doubleLines > 0, ScoredTriple = _tripleLines > 0, ScoredTetris = _tetrises > 0,
                HadPerfectClear = _perfectClears > 0, UsedHold = _holdUses > 0, UsedTSpin = _tspinsTotal > 0,
                FinishedUtc = DateTime.UtcNow
            };
            Array.Copy(_linesByPiece, r.LinesByPiece, 7);
            Array.Copy(_piecesByType, r.PiecesByType, 7);
            return r;
        }

        // ------------------------------------------------------------------
        // Test and tooling helpers. They intentionally remain internal.
        // ------------------------------------------------------------------

        /// <summary>Test helper: replaces the active piece without touching the board or score.</summary>
        internal void SetCurrentPiece(TetrominoType type, int x, int y, RotationState rotation = RotationState.Spawn, bool lastActionWasRotation = false, int lastKickIndex = 0)
        {
            _current = new ActivePiece(type, x, y)
            {
                Rotation = rotation, LastActionWasRotation = lastActionWasRotation, LastKickIndex = lastKickIndex
            };
            _gravityAccumulator = 0;
            _lockTimer = 0;
            _lockResetCount = 0;
        }

        /// <summary>Test helper: directly sets the stored HOLD piece.</summary>
        internal void SetHoldPiece(TetrominoType? type)
        {
            _holdPiece = type;
            _holdUsed = false;
        }

        /// <summary>Test helper: replaces the generator with a deterministic sequence.</summary>
        internal void SetGeneratorSequence(TetrominoType[] sequence)
        {
            _generator = new PieceGenerator(1UL, sequence);
            _generator.EnsurePreview(_options.NextCount);
        }

        /// <summary>Test helper: locks the current piece immediately, ignoring lock delay.</summary>
        internal void ForceLock()
        {
            if (_state == TetrisGameState.Playing && !_paused) LockActivePiece();
        }
    }
}
