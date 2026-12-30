// --------------------------------------------------------------------------
//  File:MinesweeperBoard.cs
//  Alis: MINESWEEPER EVOLUTION - pure board rules, deferred generation, marks and chording
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Text;

namespace Alis.Sample.Minesweeper
{
    /// <summary>Complete Minesweeper board independent from rendering. All public operations are deterministic.</summary>
    public sealed class MinesweeperBoard
    {
        /// <summary>
        /// The config
        /// </summary>
        private BoardConfig _config;
        /// <summary>
        /// The mine
        /// </summary>
        private bool[] _mine = new bool[0];
        /// <summary>
        /// The adjacent
        /// </summary>
        private byte[] _adjacent = new byte[0];
        /// <summary>
        /// The revealed
        /// </summary>
        private bool[] _revealed = new bool[0];
        /// <summary>
        /// The mark state
        /// </summary>
        private MarkState[] _marks = new MarkState[0];

        /// <summary>
        /// Gets the value of the adjacent internal
        /// </summary>
        internal byte[] AdjacentInternal => _adjacent;
        /// <summary>
        /// Gets the value of the revealed internal
        /// </summary>
        internal bool[] RevealedInternal => _revealed;
        /// <summary>
        /// Gets the value of the marks internal
        /// </summary>
        internal MarkState[] MarksInternal => _marks;

        /// <summary>
        /// Gets the value of the config
        /// </summary>
        public BoardConfig Config => _config;
        /// <summary>
        /// Gets the value of the width
        /// </summary>
        public int Width => _config.Width;
        /// <summary>
        /// Gets the value of the height
        /// </summary>
        public int Height => _config.Height;
        /// <summary>
        /// Gets the value of the cell count
        /// </summary>
        public int CellCount => _config.CellCount;
        /// <summary>
        /// Gets the value of the mine count
        /// </summary>
        public int MineCount => _config.Mines;
        /// <summary>
        /// Gets or sets the value of the seed
        /// </summary>
        public ulong Seed { get; private set; }
        /// <summary>
        /// Gets or sets the value of the generated
        /// </summary>
        public bool Generated { get; private set; }
        /// <summary>
        /// Gets or sets the value of the no guess proven
        /// </summary>
        public bool NoGuessProven { get; private set; }
        /// <summary>
        /// Gets or sets the value of the no guess attempts
        /// </summary>
        public int NoGuessAttempts { get; private set; }
        /// <summary>
        /// Gets or sets the value of the status
        /// </summary>
        public BoardStatus Status { get; private set; } = BoardStatus.Ready;
        /// <summary>
        /// Gets or sets the value of the loss reason
        /// </summary>
        public LossReason LossReason { get; private set; } = LossReason.None;
        /// <summary>
        /// Gets or sets the value of the detonated index
        /// </summary>
        public int DetonatedIndex { get; private set; } = -1;
        /// <summary>
        /// Gets or sets the value of the first reveal index
        /// </summary>
        public int FirstRevealIndex { get; private set; } = -1;
        /// <summary>
        /// Gets or sets the value of the flags placed
        /// </summary>
        public int FlagsPlaced { get; private set; }
        /// <summary>
        /// Gets or sets the value of the questions placed
        /// </summary>
        public int QuestionsPlaced { get; private set; }
        /// <summary>
        /// Gets or sets the value of the revealed safe count
        /// </summary>
        public int RevealedSafeCount { get; private set; }
        /// <summary>
        /// Gets or sets the value of the revision
        /// </summary>
        public int Revision { get; private set; }

        /// <summary>
        /// Initializes a new instance of the <see cref="MinesweeperBoard"/> class
        /// </summary>
        /// <param name="config">The config</param>
        /// <param name="seed">The seed</param>
        /// <exception cref="ArgumentException"></exception>
        /// <exception cref="ArgumentNullException"></exception>
        public MinesweeperBoard(BoardConfig config, ulong seed)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            if (!config.Validate(out string error)) throw new ArgumentException(error, nameof(config));
            _config = config.Clone();
            Seed = seed;
            InitializeArrays();
        }

        /// <summary>
        /// Initializes the arrays
        /// </summary>
        private void InitializeArrays()
        {
            _mine = new bool[CellCount];
            _adjacent = new byte[CellCount];
            _revealed = new bool[CellCount];
            _marks = new MarkState[CellCount];
            FlagsPlaced = 0;
            QuestionsPlaced = 0;
            RevealedSafeCount = 0;
            Generated = false;
            NoGuessProven = false;
            NoGuessAttempts = 0;
            Status = BoardStatus.Ready;
            LossReason = LossReason.None;
            DetonatedIndex = -1;
            FirstRevealIndex = -1;
            Revision++;
        }

        /// <summary>
        /// Ins the bounds using the specified index
        /// </summary>
        /// <param name="index">The index</param>
        /// <returns>The bool</returns>
        public bool InBounds(int index) => index >= 0 && index < CellCount;
        /// <summary>
        /// Xes the of using the specified index
        /// </summary>
        /// <param name="index">The index</param>
        /// <returns>The int</returns>
        public int XOf(int index) => index % Width;
        /// <summary>
        /// Ys the of using the specified index
        /// </summary>
        /// <param name="index">The index</param>
        /// <returns>The int</returns>
        public int YOf(int index) => index / Width;
        /// <summary>
        /// Indexes the of using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <returns>The int</returns>
        public int IndexOf(int x, int y) => y * Width + x;
        /// <summary>
        /// Coordinates the name using the specified index
        /// </summary>
        /// <param name="index">The index</param>
        /// <returns>The string</returns>
        public string CoordinateName(int index) => InBounds(index) ? "(" + (XOf(index) + 1) + "," + (YOf(index) + 1) + ")" : "(?)";
        /// <summary>
        /// Ises the mine at using the specified index
        /// </summary>
        /// <param name="index">The index</param>
        /// <returns>The bool</returns>
        public bool IsMineAt(int index) => InBounds(index) && _mine[index];
        /// <summary>
        /// Adjacents the at using the specified index
        /// </summary>
        /// <param name="index">The index</param>
        /// <returns>The int</returns>
        public int AdjacentAt(int index) => InBounds(index) ? _adjacent[index] : 0;
        /// <summary>
        /// Ises the revealed at using the specified index
        /// </summary>
        /// <param name="index">The index</param>
        /// <returns>The bool</returns>
        public bool IsRevealedAt(int index) => InBounds(index) && _revealed[index];
        /// <summary>
        /// Marks the at using the specified index
        /// </summary>
        /// <param name="index">The index</param>
        /// <returns>The mark state</returns>
        public MarkState MarkAt(int index) => InBounds(index) ? _marks[index] : MarkState.None;
        /// <summary>
        /// Ises the flagged using the specified index
        /// </summary>
        /// <param name="index">The index</param>
        /// <returns>The bool</returns>
        public bool IsFlagged(int index) => MarkAt(index) == MarkState.Flag;
        /// <summary>
        /// Ises the questioned using the specified index
        /// </summary>
        /// <param name="index">The index</param>
        /// <returns>The bool</returns>
        public bool IsQuestioned(int index) => MarkAt(index) == MarkState.Question;
        /// <summary>
        /// Gets the value of the mines remaining
        /// </summary>
        public int MinesRemaining => MineCount - FlagsPlaced;

        /// <summary>
        /// Corrects the flag count
        /// </summary>
        /// <returns>The </returns>
        public int CorrectFlagCount()
        {
            int n = 0;
            if (!Generated) return 0;
            for (int i = 0; i < CellCount; i++) if (_marks[i] == MarkState.Flag && _mine[i]) n++;
            return n;
        }

        /// <summary>
        /// Incorrects the flag count
        /// </summary>
        /// <returns>The </returns>
        public int IncorrectFlagCount()
        {
            int n = 0;
            if (!Generated) return 0;
            for (int i = 0; i < CellCount; i++) if (_marks[i] == MarkState.Flag && !_mine[i]) n++;
            return n;
        }

        /// <summary>
        /// Unrevealeds the safe count
        /// </summary>
        /// <returns>The int</returns>
        public int UnrevealedSafeCount()
        {
            if (!Generated) return CellCount - MineCount;
            return Math.Max(0, CellCount - MineCount - RevealedSafeCount);
        }

        /// <summary>Restarts the same board configuration with a new seed, clearing every cell and rule state.</summary>
        public void Reset(ulong seed)
        {
            Seed = seed;
            InitializeArrays();
        }

        /// <summary>
        /// Ensures the generated using the specified first index
        /// </summary>
        /// <param name="firstIndex">The first index</param>
        private void EnsureGenerated(int firstIndex)
        {
            if (Generated) return;
            FirstRevealIndex = firstIndex;
            if (_config.NoGuessing)
            {
                if (NoGuessGenerator.TryGenerateMines(_config, firstIndex, Seed, ModeRules.MaxNoGuessAttempts,
                        out bool[] mines, out int attempts, out _))
                {
                    _mine = mines;
                    NoGuessProven = true;
                    NoGuessAttempts = attempts;
                }
                else
                {
                    NoGuessProven = false;
                    NoGuessAttempts = attempts;
                    _mine = MineGenerator.GenerateForFirstClick(_config, firstIndex, SeedService.Mix(Seed, 0xD1B54A32D192ED03UL), out _);
                }
            }
            else
            {
                _mine = MineGenerator.GenerateForFirstClick(_config, firstIndex, Seed, out _);
                NoGuessProven = false;
            }
            Adjacency.Compute(_mine, _adjacent, Width, Height);
            Generated = true;
            Status = BoardStatus.Playing;
            Revision++;
        }

        /// <summary>Creates a prepared board from an already selected mine layout (used by the logical generator and tests).</summary>
        public static MinesweeperBoard CreatePreset(BoardConfig config, ulong seed, bool[] mines, bool noGuessProven = false)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            if (!config.Validate(out string error)) throw new ArgumentException(error, nameof(config));
            if (mines == null || mines.Length != config.CellCount) throw new ArgumentException("Mine layout length does not match the board.", nameof(mines));
            int count = 0;
            for (int i = 0; i < mines.Length; i++) if (mines[i]) count++;
            if (count != config.Mines) throw new ArgumentException("Mine layout count does not match the configuration.", nameof(mines));
            MinesweeperBoard board = new MinesweeperBoard(config, seed);
            Array.Copy(mines, board._mine, mines.Length);
            Adjacency.Compute(board._mine, board._adjacent, config.Width, config.Height);
            board.Generated = true;
            board.NoGuessProven = noGuessProven;
            board.Status = BoardStatus.Playing;
            board.Revision++;
            return board;
        }

        /// <summary>Left-click reveal. The first reveal generates the board and protects the clicked cell.</summary>
        public MoveResult Reveal(int index)
        {
            if (!InBounds(index)) return MoveResult.NoChange(Status, LossReason);
            if (Status == BoardStatus.Won || Status == BoardStatus.Lost) return MoveResult.NoChange(Status, LossReason);
            if (_marks[index] == MarkState.Flag) return MoveResult.NoChange(Status, LossReason);
            if (!Generated) EnsureGenerated(index);
            if (_revealed[index]) return MoveResult.NoChange(Status, LossReason);

            MoveResult result = new MoveResult();
            if (_mine[index])
            {
                SetMarkInternal(index, MarkState.None);
                _revealed[index] = true;
                DetonatedIndex = index;
                Status = BoardStatus.Lost;
                LossReason = LossReason.Mine;
                result.Changed = true;
                result.Lost = true;
                result.TriggeredMine = index;
                result.Revealed.Add(index);
                result.Status = Status;
                result.Reason = LossReason;
                Revision++;
                return result;
            }

            RevealSystem.RevealSafeFlood(this, index, result);
            result.Changed = true;
            result.Status = Status;
            result.Reason = LossReason;
            if (RevealedSafeCount >= CellCount - MineCount)
            {
                Status = BoardStatus.Won;
                result.Won = true;
                result.Status = Status;
            }
            Revision++;
            return result;
        }

        /// <summary>
        /// Reveals the safe cell using the specified index
        /// </summary>
        /// <param name="index">The index</param>
        /// <param name="result">The result</param>
        internal void RevealSafeCell(int index, MoveResult result)
        {
            if (_revealed[index] || _mine[index]) return;
            SetMarkInternal(index, MarkState.None);
            _revealed[index] = true;
            RevealedSafeCount++;
            result.Revealed.Add(index);
        }

        /// <summary>Right-click mark cycle: None -> Flag -> Question -> None when questions are enabled, otherwise Flag toggle.</summary>
        public MarkChange CycleMark(int index)
        {
            MarkChange change = new MarkChange { Changed = false, OldMark = MarkAt(index), NewMark = MarkAt(index) };
            if (!InBounds(index) || Status == BoardStatus.Won || Status == BoardStatus.Lost || _revealed[index]) return change;
            MarkState target;
            if (_config.AllowQuestionMarks)
            {
                switch (_marks[index])
                {
                    case MarkState.None: target = MarkState.Flag; break;
                    case MarkState.Flag: target = MarkState.Question; break;
                    default: target = MarkState.None; break;
                }
            }
            else target = _marks[index] == MarkState.Flag ? MarkState.None : MarkState.Flag;
            SetMarkInternal(index, target);
            change.Changed = true;
            change.NewMark = target;
            Revision++;
            return change;
        }

        /// <summary>Keyboard F action: toggles a flag without cycling through question mark.</summary>
        public MarkChange ToggleFlag(int index)
        {
            MarkChange change = new MarkChange { Changed = false, OldMark = MarkAt(index), NewMark = MarkAt(index) };
            if (!InBounds(index) || Status == BoardStatus.Won || Status == BoardStatus.Lost || _revealed[index]) return change;
            MarkState target = _marks[index] == MarkState.Flag ? MarkState.None : MarkState.Flag;
            SetMarkInternal(index, target);
            change.Changed = true;
            change.NewMark = target;
            Revision++;
            return change;
        }

        /// <summary>Keyboard Q action: places or removes a question mark when allowed.</summary>
        public MarkChange ToggleQuestion(int index)
        {
            MarkChange change = new MarkChange { Changed = false, OldMark = MarkAt(index), NewMark = MarkAt(index) };
            if (!InBounds(index) || !_config.AllowQuestionMarks || Status == BoardStatus.Won || Status == BoardStatus.Lost || _revealed[index]) return change;
            MarkState target = _marks[index] == MarkState.Question ? MarkState.None : MarkState.Question;
            SetMarkInternal(index, target);
            change.Changed = true;
            change.NewMark = target;
            Revision++;
            return change;
        }

        /// <summary>
        /// Sets the mark internal using the specified index
        /// </summary>
        /// <param name="index">The index</param>
        /// <param name="state">The state</param>
        private void SetMarkInternal(int index, MarkState state)
        {
            MarkState old = _marks[index];
            if (old == state) return;
            if (old == MarkState.Flag) FlagsPlaced--;
            else if (old == MarkState.Question) QuestionsPlaced--;
            _marks[index] = state;
            if (state == MarkState.Flag) FlagsPlaced++;
            else if (state == MarkState.Question) QuestionsPlaced++;
        }

        /// <summary>Reveals all unflagged hidden neighbours when the number of adjacent flags matches the number.</summary>
        public MoveResult Chord(int index)
        {
            if (!InBounds(index) || Status != BoardStatus.Playing || !Generated) return MoveResult.NoChange(Status, LossReason);
            if (!_revealed[index] || _adjacent[index] == 0) return MoveResult.NoChange(Status, LossReason);
            int x = XOf(index), y = YOf(index);
            int flags = 0;
            List<int> targets = new List<int>(8);
            for (int dy = -1; dy <= 1; dy++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dy == 0) continue;
                    int nx = x + dx, ny = y + dy;
                    if (nx < 0 || ny < 0 || nx >= Width || ny >= Height) continue;
                    int n = ny * Width + nx;
                    if (_marks[n] == MarkState.Flag) flags++;
                    else if (!_revealed[n]) targets.Add(n);
                }
            }
            if (flags != _adjacent[index] || targets.Count == 0) return MoveResult.NoChange(Status, LossReason);

            MoveResult aggregate = new MoveResult();
            for (int i = 0; i < targets.Count; i++)
            {
                MoveResult part = Reveal(targets[i]);
                if (!part.Changed) continue;
                aggregate.Changed = true;
                aggregate.ChordOpened++;
                aggregate.Revealed.AddRange(part.Revealed);
                if (part.Lost) { aggregate.Lost = true; aggregate.TriggeredMine = part.TriggeredMine; break; }
                if (part.Won) { aggregate.Won = true; break; }
            }
            aggregate.Status = Status;
            aggregate.Reason = LossReason;
            return aggregate;
        }

        /// <summary>Ends a board by timeout or abandonment. Mines remain intact for loss presentation.</summary>
        public void ForceLoss(LossReason reason)
        {
            if (Status == BoardStatus.Won || Status == BoardStatus.Lost) return;
            Status = BoardStatus.Lost;
            LossReason = reason == LossReason.None ? LossReason.Abandoned : reason;
            Revision++;
        }

        /// <summary>
        /// Clones this instance
        /// </summary>
        /// <returns>The copy</returns>
        public MinesweeperBoard Clone()
        {
            MinesweeperBoard copy = new MinesweeperBoard(_config, Seed);
            copy._config = _config.Clone();
            copy._mine = (bool[])_mine.Clone();
            copy._adjacent = (byte[])_adjacent.Clone();
            copy._revealed = (bool[])_revealed.Clone();
            copy._marks = (MarkState[])_marks.Clone();
            copy.FlagsPlaced = FlagsPlaced;
            copy.QuestionsPlaced = QuestionsPlaced;
            copy.RevealedSafeCount = RevealedSafeCount;
            copy.Generated = Generated;
            copy.NoGuessProven = NoGuessProven;
            copy.NoGuessAttempts = NoGuessAttempts;
            copy.Status = Status;
            copy.LossReason = LossReason;
            copy.DetonatedIndex = DetonatedIndex;
            copy.FirstRevealIndex = FirstRevealIndex;
            copy.Revision = Revision;
            return copy;
        }

        /// <summary>
        /// Mines the bits
        /// </summary>
        /// <returns>The string</returns>
        public string MineBits()
        {
            StringBuilder sb = new StringBuilder(CellCount);
            for (int i = 0; i < CellCount; i++) sb.Append(_mine[i] ? '1' : '0');
            return sb.ToString();
        }

        /// <summary>
        /// Revealeds the bits
        /// </summary>
        /// <returns>The string</returns>
        public string RevealedBits()
        {
            StringBuilder sb = new StringBuilder(CellCount);
            for (int i = 0; i < CellCount; i++) sb.Append(_revealed[i] ? '1' : '0');
            return sb.ToString();
        }

        /// <summary>
        /// Marks the digits
        /// </summary>
        /// <returns>The string</returns>
        public string MarkDigits()
        {
            StringBuilder sb = new StringBuilder(CellCount);
            for (int i = 0; i < CellCount; i++) sb.Append((char)('0' + (int)_marks[i]));
            return sb.ToString();
        }

        /// <summary>Reconstructs a board from persisted state and rejects inconsistent or corrupted data.</summary>
        public static bool TryRestore(BoardConfig config, ulong seed, bool generated, BoardStatus status, LossReason reason,
            int detonatedIndex, int firstRevealIndex, string mineBits, string revealedBits, string markDigits,
            bool noGuessProven, int noGuessAttempts, out MinesweeperBoard board, out string error)
        {
            board = null;
            error = string.Empty;
            if (config == null || !config.Validate(out error)) return false;
            if (mineBits == null || revealedBits == null || markDigits == null ||
                mineBits.Length != config.CellCount || revealedBits.Length != config.CellCount || markDigits.Length != config.CellCount)
            { error = "Saved cell arrays do not match the board dimensions."; return false; }
            if (firstRevealIndex < -1 || firstRevealIndex >= config.CellCount) { error = "Invalid first-reveal index."; return false; }
            if (detonatedIndex < -1 || detonatedIndex >= config.CellCount) { error = "Invalid detonated-mine index."; return false; }
            if (generated && status == BoardStatus.Ready) { error = "Generated board cannot be in Ready state."; return false; }
            if (!generated && status != BoardStatus.Ready) { error = "Ungenerated board must be in Ready state."; return false; }
            MinesweeperBoard result = new MinesweeperBoard(config, seed);
            int mineCount = 0;
            int revealedCount = 0;
            for (int i = 0; i < config.CellCount; i++)
            {
                char m = mineBits[i], r = revealedBits[i], k = markDigits[i];
                if ((m != '0' && m != '1') || (r != '0' && r != '1') || k < '0' || k > '2')
                { error = "Corrupted cell encoding."; return false; }
                result._mine[i] = m == '1';
                result._revealed[i] = r == '1';
                MarkState mark = (MarkState)(k - '0');
                if (!config.AllowQuestionMarks && mark == MarkState.Question) { error = "Question mark is not allowed by this board configuration."; return false; }
                result._marks[i] = mark;
                if (result._mine[i]) mineCount++;
                if (result._revealed[i]) revealedCount++;
                if (result._revealed[i] && mark != MarkState.None && !(status == BoardStatus.Lost && i == detonatedIndex))
                { error = "Revealed cell cannot keep a mark."; return false; }
                if (result._revealed[i] && result._mine[i] && !(status == BoardStatus.Lost && i == detonatedIndex))
                { error = "Only the detonated mine may be revealed on a lost board."; return false; }
                if (mark == MarkState.Flag) result.FlagsPlaced++;
                else if (mark == MarkState.Question) result.QuestionsPlaced++;
            }
            if (generated && mineCount != config.Mines) { error = "Saved mine count does not match configuration."; return false; }
            if (!generated && mineCount != 0) { error = "Ungenerated board cannot contain mines."; return false; }
            if (status == BoardStatus.Lost && reason == LossReason.Mine && detonatedIndex < 0) { error = "Mine loss requires a detonated cell."; return false; }
            if (detonatedIndex >= 0 && (!generated || !result._mine[detonatedIndex] || status != BoardStatus.Lost || reason != LossReason.Mine))
            { error = "Detonated cell is inconsistent with board state."; return false; }
            if (status == BoardStatus.Won)
            {
                int safeRevealed = 0;
                for (int i = 0; i < config.CellCount; i++) if (!result._mine[i] && result._revealed[i]) safeRevealed++;
                if (safeRevealed != config.CellCount - config.Mines) { error = "Won board does not have every safe cell revealed."; return false; }
                if (result.IncorrectFlagCount() > 0) { error = "Won board contains incorrect flags."; return false; }
            }
            result._adjacent = new byte[config.CellCount];
            if (generated) Adjacency.Compute(result._mine, result._adjacent, config.Width, config.Height);
            result.RevealedSafeCount = 0;
            for (int i = 0; i < config.CellCount; i++) if (result._revealed[i] && !result._mine[i]) result.RevealedSafeCount++;
            result.Generated = generated;
            result.Status = status;
            result.LossReason = reason;
            result.DetonatedIndex = detonatedIndex;
            result.FirstRevealIndex = firstRevealIndex;
            result.NoGuessProven = noGuessProven;
            result.NoGuessAttempts = Math.Max(0, noGuessAttempts);
            board = result;
            return true;
        }
    }
}
