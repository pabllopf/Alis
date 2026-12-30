// --------------------------------------------------------------------------
//  File:TetrisGame.cs
//  Alis: TETRIS BLOCK MASTER - deterministic fixed-timer Tetris simulation
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.Tetris
{
    /// <summary>
    /// The tetris game class
    /// </summary>
    public sealed class TetrisGame
    {
        /// <summary>
        /// The fixed step
        /// </summary>
        public const double FixedStep = 1.0 / 120.0;
        /// <summary>
        /// The spawn
        /// </summary>
        public const int SpawnX = 3;
        /// <summary>
        /// The spawn
        /// </summary>
        public const int SpawnY = 0;

        /// <summary>
        /// The seed counter
        /// </summary>
        private static int _seedCounter;

        /// <summary>
        /// The game event
        /// </summary>
        private readonly List<GameEvent> _events = new List<GameEvent>();
        /// <summary>
        /// The tetris game options
        /// </summary>
        private TetrisGameOptions _options = new TetrisGameOptions();
        /// <summary>
        /// The tetris board
        /// </summary>
        private TetrisBoard _board = new TetrisBoard();
        /// <summary>
        /// The generator
        /// </summary>
        private PieceGenerator _generator;
        /// <summary>
        /// The current
        /// </summary>
        private ActivePiece _current;
        /// <summary>
        /// The hold piece
        /// </summary>
        private TetrominoType? _holdPiece;
        /// <summary>
        /// The hold used
        /// </summary>
        private bool _holdUsed;
        /// <summary>
        /// The paused
        /// </summary>
        private bool _paused;
        /// <summary>
        /// The soft drop held
        /// </summary>
        private bool _softDropHeld;
        /// <summary>
        /// The abandoned
        /// </summary>
        private bool _abandoned;
        /// <summary>
        /// The time expired
        /// </summary>
        private bool _timeExpired;
        /// <summary>
        /// The challenge failed
        /// </summary>
        private bool _challengeFailed;
        /// <summary>
        /// The stats recorded
        /// </summary>
        private bool _statsRecorded;
        /// <summary>
        /// The playing
        /// </summary>
        private TetrisGameState _state = TetrisGameState.Playing;
        /// <summary>
        /// The held direction
        /// </summary>
        private int _heldDirection;
        /// <summary>
        /// The das timer
        /// </summary>
        private double _dasTimer;
        /// <summary>
        /// The arr timer
        /// </summary>
        private double _arrTimer;
        /// <summary>
        /// The gravity accumulator
        /// </summary>
        private double _gravityAccumulator;
        /// <summary>
        /// The lock timer
        /// </summary>
        private double _lockTimer;
        /// <summary>
        /// The lock reset count
        /// </summary>
        private int _lockResetCount;
        /// <summary>
        /// The elapsed time
        /// </summary>
        private double _elapsedTime;
        /// <summary>
        /// The time remaining
        /// </summary>
        private double _timeRemaining;
        /// <summary>
        /// The score
        /// </summary>
        private int _score;
        /// <summary>
        /// The lines cleared
        /// </summary>
        private int _linesCleared;
        /// <summary>
        /// The level
        /// </summary>
        private int _level = 1;
        /// <summary>
        /// The pieces used
        /// </summary>
        private int _piecesUsed;
        /// <summary>
        /// The combo
        /// </summary>
        private int _combo;
        /// <summary>
        /// The max combo
        /// </summary>
        private int _maxCombo;
        /// <summary>
        /// The back to back chain
        /// </summary>
        private int _backToBackChain;
        /// <summary>
        /// The max back to back
        /// </summary>
        private int _maxBackToBack;
        /// <summary>
        /// The consecutive tetrises
        /// </summary>
        private int _consecutiveTetrises;
        /// <summary>
        /// The max consecutive tetrises
        /// </summary>
        private int _maxConsecutiveTetrises;
        /// <summary>
        /// The tetrises
        /// </summary>
        private int _tetrises;
        /// <summary>
        /// The tspins total
        /// </summary>
        private int _tspinsTotal;
        /// <summary>
        /// The tspin minis
        /// </summary>
        private int _tspinMinis;
        /// <summary>
        /// The tspin fulls
        /// </summary>
        private int _tspinFulls;
        /// <summary>
        /// The tspins with lines
        /// </summary>
        private int _tspinsWithLines;
        /// <summary>
        /// The tspins no lines
        /// </summary>
        private int _tspinsNoLines;
        /// <summary>
        /// The perfect clears
        /// </summary>
        private int _perfectClears;
        /// <summary>
        /// The hold uses
        /// </summary>
        private int _holdUses;
        /// <summary>
        /// The single lines
        /// </summary>
        private int _singleLines;
        /// <summary>
        /// The double lines
        /// </summary>
        private int _doubleLines;
        /// <summary>
        /// The triple lines
        /// </summary>
        private int _tripleLines;
        /// <summary>
        /// The quad lines
        /// </summary>
        private int _quadLines;
        /// <summary>
        /// The soft drop cells
        /// </summary>
        private int _softDropCells;
        /// <summary>
        /// The hard drop cells
        /// </summary>
        private int _hardDropCells;
        /// <summary>
        /// The last spin kind
        /// </summary>
        private TSpinKind _lastTSpinKind;
        /// <summary>
        /// The last clear lines
        /// </summary>
        private int _lastClearLines;
        /// <summary>
        /// The seed used
        /// </summary>
        private ulong _seedUsed;

        /// <summary>
        /// The lines by piece
        /// </summary>
        private readonly int[] _linesByPiece = new int[7];
        /// <summary>
        /// The pieces by type
        /// </summary>
        private readonly int[] _piecesByType = new int[7];

        /// <summary>
        /// Initializes a new instance of the <see cref="TetrisGame"/> class
        /// </summary>
        /// <param name="options">The options</param>
        private TetrisGame(TetrisGameOptions options)
        {
            Initialize(options ?? new TetrisGameOptions());
        }

        /// <summary>
        /// Creates the options
        /// </summary>
        /// <param name="options">The options</param>
        /// <returns>The tetris game</returns>
        public static TetrisGame Create(TetrisGameOptions options) => new TetrisGame(options);

        /// <summary>
        /// Gets the value of the options
        /// </summary>
        public TetrisGameOptions Options => _options;
        /// <summary>
        /// Gets the value of the board
        /// </summary>
        public TetrisBoard Board => _board;
        /// <summary>
        /// Gets the value of the current
        /// </summary>
        public ActivePiece Current => _current;
        /// <summary>
        /// Gets the value of the generator
        /// </summary>
        public PieceGenerator Generator => _generator;
        /// <summary>
        /// Gets the value of the hold piece
        /// </summary>
        public TetrominoType? HoldPiece => _holdPiece;
        /// <summary>
        /// Gets the value of the hold used
        /// </summary>
        public bool HoldUsed => _holdUsed;
        /// <summary>
        /// Gets the value of the hold enabled
        /// </summary>
        public bool HoldEnabled => _options.HoldEnabled;
        /// <summary>
        /// Gets the value of the soft drop held
        /// </summary>
        public bool SoftDropHeld => _softDropHeld;
        /// <summary>
        /// Gets the value of the held direction
        /// </summary>
        public int HeldDirection => _heldDirection;
        /// <summary>
        /// Gets the value of the state
        /// </summary>
        public TetrisGameState State => _state;
        /// <summary>
        /// Gets the value of the game state
        /// </summary>
        public TetrisGameState GameState => _state;
        /// <summary>
        /// Gets the value of the game ended
        /// </summary>
        public bool GameEnded => _state != TetrisGameState.Playing;
        /// <summary>
        /// Gets the value of the completed successfully
        /// </summary>
        public bool CompletedSuccessfully => _state == TetrisGameState.Completed && !_challengeFailed;
        /// <summary>
        /// Gets the value of the challenge failed
        /// </summary>
        public bool ChallengeFailed => _challengeFailed;
        /// <summary>
        /// Gets the value of the challenge won
        /// </summary>
        public bool ChallengeWon => _options.Mode == GameMode.Challenge && _state == TetrisGameState.Completed && !_challengeFailed;
        /// <summary>
        /// Gets the value of the time expired
        /// </summary>
        public bool TimeExpired => _timeExpired;
        /// <summary>
        /// Gets the value of the abandoned
        /// </summary>
        public bool Abandoned => _abandoned;
        /// <summary>
        /// Gets or sets the value of the stats recorded
        /// </summary>
        public bool StatsRecorded { get { return _statsRecorded; } set { _statsRecorded = value; } }
        /// <summary>
        /// Gets the value of the challenge
        /// </summary>
        public TetrisChallengeDefinition Challenge => _options.Challenge;
        /// <summary>
        /// Gets the value of the seed used
        /// </summary>
        public ulong SeedUsed => _seedUsed;

        /// <summary>
        /// Gets the value of the score
        /// </summary>
        public int Score => _score;
        /// <summary>
        /// Gets the value of the lines cleared
        /// </summary>
        public int LinesCleared => _linesCleared;
        /// <summary>
        /// Gets the value of the level
        /// </summary>
        public int Level => _level;
        /// <summary>
        /// Gets the value of the start level
        /// </summary>
        public int StartLevel => _options.StartLevel;
        /// <summary>
        /// Gets the value of the lines goal
        /// </summary>
        public int LinesGoal => _options.GoalLines;
        /// <summary>
        /// Gets the value of the piece limit
        /// </summary>
        public int PieceLimit => _options.PieceLimit;
        /// <summary>
        /// Gets the value of the pieces used
        /// </summary>
        public int PiecesUsed => _piecesUsed;
        /// <summary>
        /// Gets the value of the combo
        /// </summary>
        public int Combo => _combo;
        /// <summary>
        /// Gets the value of the max combo
        /// </summary>
        public int MaxCombo => _maxCombo;
        /// <summary>
        /// Gets the value of the back to back chain
        /// </summary>
        public int BackToBackChain => _backToBackChain;
        /// <summary>
        /// Gets the value of the max back to back
        /// </summary>
        public int MaxBackToBack => _maxBackToBack;
        /// <summary>
        /// Gets the value of the consecutive tetrises
        /// </summary>
        public int ConsecutiveTetrises => _consecutiveTetrises;
        /// <summary>
        /// Gets the value of the max consecutive tetrises
        /// </summary>
        public int MaxConsecutiveTetrises => _maxConsecutiveTetrises;
        /// <summary>
        /// Gets the value of the tetrises
        /// </summary>
        public int Tetrises => _tetrises;
        /// <summary>
        /// Gets the value of the t spins total
        /// </summary>
        public int TSpinsTotal => _tspinsTotal;
        /// <summary>
        /// Gets the value of the t spin minis
        /// </summary>
        public int TSpinMinis => _tspinMinis;
        /// <summary>
        /// Gets the value of the t spin fulls
        /// </summary>
        public int TSpinFulls => _tspinFulls;
        /// <summary>
        /// Gets the value of the t spins with lines
        /// </summary>
        public int TSpinsWithLines => _tspinsWithLines;
        /// <summary>
        /// Gets the value of the t spins no lines
        /// </summary>
        public int TSpinsNoLines => _tspinsNoLines;
        /// <summary>
        /// Gets the value of the perfect clears
        /// </summary>
        public int PerfectClears => _perfectClears;
        /// <summary>
        /// Gets the value of the hold uses
        /// </summary>
        public int HoldUses => _holdUses;
        /// <summary>
        /// Gets the value of the single lines
        /// </summary>
        public int SingleLines => _singleLines;
        /// <summary>
        /// Gets the value of the double lines
        /// </summary>
        public int DoubleLines => _doubleLines;
        /// <summary>
        /// Gets the value of the triple lines
        /// </summary>
        public int TripleLines => _tripleLines;
        /// <summary>
        /// Gets the value of the quad lines
        /// </summary>
        public int QuadLines => _quadLines;
        /// <summary>
        /// Gets the value of the soft drop cells
        /// </summary>
        public int SoftDropCells => _softDropCells;
        /// <summary>
        /// Gets the value of the hard drop cells
        /// </summary>
        public int HardDropCells => _hardDropCells;
        /// <summary>
        /// Gets the value of the last t spin kind
        /// </summary>
        public TSpinKind LastTSpinKind => _lastTSpinKind;
        /// <summary>
        /// Gets the value of the last clear lines
        /// </summary>
        public int LastClearLines => _lastClearLines;
        /// <summary>
        /// Gets the value of the elapsed time
        /// </summary>
        public double ElapsedTime => _elapsedTime;
        /// <summary>
        /// Gets the value of the time remaining
        /// </summary>
        public double TimeRemaining => _timeRemaining;
        /// <summary>
        /// Gets the value of the has time limit
        /// </summary>
        public bool HasTimeLimit => _options.TimeLimitSeconds > 0;
        /// <summary>
        /// Gets the value of the gravity seconds
        /// </summary>
        public double GravitySeconds => GravityTable.GetSeconds(_level, _options.GravityScale);
        /// <summary>
        /// Gets the value of the soft drop seconds
        /// </summary>
        public double SoftDropSeconds => GravityTable.GetSoftDropSeconds(GravitySeconds);
        /// <summary>
        /// Gets the value of the is grounded
        /// </summary>
        public bool IsGrounded => _current != null && !_board.IsValid(_current.Type, _current.Rotation, _current.X, _current.Y + 1);
        /// <summary>
        /// Gets the value of the lock timer
        /// </summary>
        public double LockTimer => _lockTimer;
        /// <summary>
        /// Gets the value of the lock reset count
        /// </summary>
        public int LockResetCount => _lockResetCount;
        /// <summary>
        /// Gets the value of the ghost y
        /// </summary>
        public int GhostY => _current == null ? 0 : _board.GetDropY(_current);
        /// <summary>
        /// Gets the value of the next preview
        /// </summary>
        public IReadOnlyList<TetrominoType> NextPreview => _generator != null ? _generator.Preview : Array.Empty<TetrominoType>();

        /// <summary>
        /// Lineses the from piece using the specified piece index
        /// </summary>
        /// <param name="pieceIndex">The piece index</param>
        /// <returns>The int</returns>
        public int LinesFromPiece(int pieceIndex) => pieceIndex >= 0 && pieceIndex < 7 ? _linesByPiece[pieceIndex] : 0;
        /// <summary>
        /// Pieceses the of type using the specified piece index
        /// </summary>
        /// <param name="pieceIndex">The piece index</param>
        /// <returns>The int</returns>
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

        /// <summary>
        /// Nexts the seed
        /// </summary>
        /// <returns>The ulong</returns>
        private static ulong NextSeed()
        {
            _seedCounter++;
            ulong ticks = (ulong)DateTime.UtcNow.Ticks;
            return ticks ^ ((ulong)_seedCounter * 0x9E3779B97F4A7C15UL) ^ 0xA5A5A5A5A5A5A5A5UL | 1UL;
        }

        /// <summary>
        /// Sanitizes the o
        /// </summary>
        /// <param name="o">The </param>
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

        /// <summary>
        /// Initializes the requested
        /// </summary>
        /// <param name="requested">The requested</param>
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

        /// <summary>
        /// Emits the type
        /// </summary>
        /// <param name="type">The type</param>
        /// <param name="points">The points</param>
        /// <param name="lines">The lines</param>
        /// <param name="piece">The piece</param>
        /// <param name="combo">The combo</param>
        /// <param name="backToBack">The back to back</param>
        /// <param name="spin">The spin</param>
        /// <param name="perfect">The perfect</param>
        /// <param name="rowMask">The row mask</param>
        private void Emit(GameEventType type, int points = 0, int lines = 0, TetrominoType piece = TetrominoType.I,
            int combo = 0, int backToBack = 0, TSpinKind spin = TSpinKind.None, bool perfect = false, int rowMask = 0)
        {
            _events.Add(new GameEvent
            {
                Type = type, Points = points, Lines = lines, Piece = piece, Combo = combo,
                BackToBack = backToBack, TSpin = spin, PerfectClear = perfect, RowMask = rowMask
            });
        }

        /// <summary>
        /// Drains the events using the specified destination
        /// </summary>
        /// <param name="destination">The destination</param>
        public void DrainEvents(List<GameEvent> destination)
        {
            if (destination == null) { _events.Clear(); return; }
            for (int i = 0; i < _events.Count; i++) destination.Add(_events[i]);
            _events.Clear();
        }

        /// <summary>
        /// Spawns the next internal
        /// </summary>
        private void SpawnNextInternal()
        {
            _generator.EnsurePreview(_options.NextCount);
            TetrominoType type = _generator.NextType(Math.Max(_options.NextCount, 1));
            SpawnPiece(type);
        }

        /// <summary>
        /// Spawns the piece using the specified type
        /// </summary>
        /// <param name="type">The type</param>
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

        /// <summary>
        /// Ends the game over
        /// </summary>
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

        /// <summary>
        /// Completes the run
        /// </summary>
        private void CompleteRun()
        {
            if (_state != TetrisGameState.Playing) return;
            _state = TetrisGameState.Completed;
            _paused = false;
            _heldDirection = 0;
            _softDropHeld = false;
            Emit(GameEventType.Completed);
        }

        /// <summary>
        /// Fails the challenge
        /// </summary>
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

        /// <summary>
        /// Updates the horizontal repeat using the specified dt
        /// </summary>
        /// <param name="dt">The dt</param>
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

        /// <summary>
        /// Gets the value of the can act
        /// </summary>
        private bool CanAct => _state == TetrisGameState.Playing && !_paused;

        /// <summary>Starts holding Left: performs one immediate step and begins the DAS/ARR timer.</summary>
        public bool PressLeft() => PressHorizontal(-1);

        /// <summary>Starts holding Right: performs one immediate step and begins the DAS/ARR timer.</summary>
        public bool PressRight() => PressHorizontal(1);

        /// <summary>
        /// Presses the horizontal using the specified direction
        /// </summary>
        /// <param name="direction">The direction</param>
        /// <returns>The bool</returns>
        private bool PressHorizontal(int direction)
        {
            if (!CanAct) return false;
            _heldDirection = direction;
            _dasTimer = 0;
            _arrTimer = 0;
            return TryMoveHorizontal(direction);
        }

        /// <summary>
        /// Releases the left
        /// </summary>
        public void ReleaseLeft() { if (_heldDirection < 0) _heldDirection = 0; }
        /// <summary>
        /// Releases the right
        /// </summary>
        public void ReleaseRight() { if (_heldDirection > 0) _heldDirection = 0; }
        /// <summary>
        /// Releases the horizontal
        /// </summary>
        public void ReleaseHorizontal() { _heldDirection = 0; }

        /// <summary>Moves one cell in the supplied direction. Does not start or alter key-repeat state.</summary>
        public bool MoveHorizontal(int direction)
        {
            if (!CanAct || (direction != 1 && direction != -1)) return false;
            return TryMoveHorizontal(direction);
        }

        /// <summary>
        /// Tries the move horizontal using the specified direction
        /// </summary>
        /// <param name="direction">The direction</param>
        /// <returns>The bool</returns>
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

        /// <summary>
        /// Rotates the clockwise
        /// </summary>
        /// <returns>The bool</returns>
        public bool RotateClockwise() => Rotate(true);
        /// <summary>
        /// Rotates the counter clockwise
        /// </summary>
        /// <returns>The bool</returns>
        public bool RotateCounterClockwise() => Rotate(false);

        /// <summary>
        /// Rotates the clockwise
        /// </summary>
        /// <param name="clockwise">The clockwise</param>
        /// <returns>The bool</returns>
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

        /// <summary>
        /// Detects the t spin using the specified piece
        /// </summary>
        /// <param name="piece">The piece</param>
        /// <param name="lastActionWasRotation">The last action was rotation</param>
        /// <returns>The spin kind</returns>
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

        /// <summary>
        /// Corners the filled using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <returns>The bool</returns>
        private bool CornerFilled(int x, int y)
        {
            if (x < 0 || x >= TetrisBoard.Width || y >= TetrisBoard.TotalHeight) return true;
            if (y < 0) return false;
            return _board.CellAt(x, y).Occupied;
        }

        /// <summary>
        /// Bases the line score using the specified lines
        /// </summary>
        /// <param name="lines">The lines</param>
        /// <returns>The int</returns>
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

        /// <summary>
        /// Perfects the clear score using the specified lines
        /// </summary>
        /// <param name="lines">The lines</param>
        /// <returns>The int</returns>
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

        /// <summary>
        /// Locks the active piece
        /// </summary>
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

        /// <summary>
        /// Evaluates the run after lock
        /// </summary>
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

        /// <summary>
        /// Creates the result
        /// </summary>
        /// <returns>The </returns>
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
