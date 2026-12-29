# Tetris: Block Master Implementation Notes

`TETRIS BLOCK MASTER` is a complete 2D arcade Tetris sample under
`2_Application/Alis/samples/Tetris/`. Its projects are `src/Alis.Sample.Tetris.csproj` and
`test/Alis.Sample.Tetris.Test.csproj`; both are registered under the `Tetris` solution folder in
`alis.slnx`. The game uses ALIS `ImmediateModeGame`, `UiBatch`, `UiWidgets`,
`AudioSource`/`PlaySound` and the embedded `Alis.Assets.assets.zip` pack on a 1280x720 logical
canvas. Simulation, input, rendering, audio and persistence are separate modules.

## Architecture

- `Core/TetrisTypes.cs` - enums for the seven tetrominoes, rotation states, game modes, states,
  scoring styles, rotation rules, T-Spin kinds, visual themes, block styles, board sizes, input
  actions, event types, options and immutable value types. Event payloads carry line counts,
  points, combo, back-to-back chain, T-Spin kind, Perfect Clear flag and a cleared-row bitmask.
- `Board/TetrisBoard.cs` - pure 10 x 20 visible matrix with two hidden spawn rows (10 x 22
  total). Stores occupancy, piece type and optional visual state per cell. Owns the single
  central `IsValid` collision check (width, floor, hidden rows, occupied cells), drop-distance
  calculation, locking, full-row detection, multi-row clear with downward compaction, cloning,
  highest-row query and 220-character encode/decode used by persistence tests.
- `Pieces/Tetromino.cs` - canonical four-state SRS shapes built from four-by-four matrices
  with startup assertions that every shape has exactly four connected cells. Also contains
  the deterministic SplitMix64-style `TetrisRandom` and the `PieceGenerator` 7-bag with a
  preview buffer, fixed-sequence support and serializable queue/state snapshots.
- `Pieces/ActivePiece.cs` - active piece identity, position, rotation, last-rotation flag and
  last kick index/offset used by T-Spin detection.
- `Pieces/RotationSystem.cs` - complete official Super Rotation System wall-kick tables for
  J, L, S, T, Z and I, plus the O no-kick rule. The official y-up tables are converted to
  board rows by negating Y. `TryRotate` returns a full result (including kick index and final
  position) without mutating the piece; `Apply` only commits successful rotations.
- `Game/TetrisGame.cs` - deterministic core simulation. A run owns a board, generator,
  active piece, hold slot, fixed-timer gravity accumulator, lock timer, DAS/ARR timers, input
  state and event queue. `Update` uses the exact supplied delta and never depends on frame
  rate. Pause freezes every timer and rejects input. Public input methods are `PressLeft`,
  `PressRight`, `ReleaseLeft`, `ReleaseRight`, `SetSoftDrop`, `RotateClockwise`,
  `RotateCounterClockwise`, `HardDrop`, `Hold` and `MoveHorizontal`.
- `Game/ModeCatalog.cs` - `GravityTable` (seconds per row, monotonic safe curve down to a
  0.5 ms floor including very high levels) and per-mode `TetrisGameOptions` presets.
- `Game/ChallengeCatalog.cs` - six verifiable challenge definitions and their rule options.
- `Game/AchievementCatalog.cs` - nine achievements, each with a predicate over real run facts.
- `Game/TetrisRunResult.cs` - immutable summary used by menus, statistics, records,
  achievements and challenge progress, including per-piece lines and piece counts.
- `Persistence/TetrisPersistence.cs` - validated versioned plain-text save, statistics blocks,
  leaderboard entries, history entries, achievements, challenge progress and
  `GameConfiguration`, which records each finished/abandoned run once.
- `Director/TetrisDirector*.cs` - ALIS host director split across lifecycle/input/audio/session
  flow, menu screens/settings and board/HUD/effects rendering.

## Board, pieces and rotation fidelity

The logical board is separated from drawing. `TetrisBoard.IsValid` is the only place that
answers whether a shape may occupy a position. It rejects every cell outside columns 0-9 or
outside the 10 x 22 matrix and any overlap with locked cells. The two top rows (0 and 1) are the
hidden spawn rows; visible playfield row `r` maps to matrix row `r + 2`. A piece locks into all
four cells through `LockPiece`, which reports lock-out when all four cells land above the
visible field. Spawning into blocked cells also ends the run.

SRS shapes use the standard four-by-four spawn matrices (I on row 1, O in columns 1-2, T/J/L/S/Z
in their conventional two-row spawn forms). Rotation tests use the official tables:

- JLSTZ: `(0,0)`, `(-1,0)`, `(-1,+1)`, `(0,-2)`, `(-1,-2)` for Spawn->Right, with the mirrored
  variants for every other 90-degree transition.
- I: `(0,0)`, `(-2,0)`, `(+1,0)`, `(-2,-1)`, `(+1,+2)` for Spawn->Right and the official
  rotation-specific variants.
- O: only `(0,0)`; its shape is rotationally symmetric, so a confined O can change rotation
  state without moving.

If no test position is valid, the rotation is cancelled and rotation, position and score stay
untouched; an `InvalidAction` event is emitted. Custom mode can choose the Simple rotation rule,
which permits only the unshifted test. The engine does not implement 180-degree rotation.

Movement is one cell per step. Horizontal presses move immediately, then DAS (delay before
auto-repeat) and ARR (interval between repeats) drive held repeats. Repeats stop cleanly at
walls or stacks; if DAS or ARR is zero, the engine still performs at most one repeat per update.
The physically held keys are tracked by the director so holding Left/Right/SoftDrop continues on
the next piece after a lock, while the engine itself clears transient held directions on every
lock to keep unit tests deterministic.

## Piece generation, HOLD and Ghost piece

`PieceGenerator` builds a shuffled bag of all seven pieces, draws them one by one and refills
when the preview falls below the requested count. Shuffling uses a deterministic 64-bit PRNG;
the seed is stored in the run options so tests reproduce whole runs and previews. The generator
also supports a fixed repeating sequence for the Lucky Seven challenge and for tests.

The upcoming preview queue is shown up to the configured count (1-5, default 5) in the right HUD
panel. `NextPreview` exposes the queue for drawing. HOLD swaps or stores once per locked piece;
the slot is dimmed and marked USED until the current piece locks. A new piece restores the
permission. When HOLD is disabled (Custom mode or settings), the input is ignored.

The Ghost piece is computed on demand by `GetGhostBlocks`: it copies the active shape at the
column position and the lowest valid row. It is drawn translucent before the locked stack and is
purely visual; the logical position is never changed by ghost rendering. Opacity and visibility
come from run options, which the director populates from persisted settings.

## Gravity, lock delay and dropping

`GravityTable.GetBaseSeconds(level)` follows the classic accelerating curve: 1.000 s per row at
level 1, about 0.794 s at level 2, below 0.1 s by level 10 and strictly non-increasing to the
0.0005 s floor at extreme levels. Options apply a gravity scale; values are clamped and never
produce NaN, infinity or zero divisions. `SoftDropSeconds` is one twentieth of the current
gravity interval with a 4 ms floor.

`TetrisGame.Update(deltaTime)` first handles Ultra-style time limits, then DAS/ARR repeats, then
adds delta to the gravity accumulator. Each elapsed gravity interval attempts one downward
step; a failed step grounds the piece and clears the accumulator. Grounded pieces accumulate
lock time; reaching `LockDelay` locks and spawns the next piece. Successful horizontal moves
and rotations on the ground reset the lock timer while the reset counter is below
`MaxLockResets`; when the cap is reached the timer keeps counting. Moving to a new lowest row
or becoming airborne clears the reset counter/timer. Lock delay zero locks on the first grounded
update. Soft drop grants its configured points only for cells actually descended via gravity or
soft drop. Hard drop moves to the lowest valid row, grants `distance * HardDropScorePerCell` and
locks immediately even when the distance is zero.

Settings let the player tune DAS, ARR and lock delay globally. Master mode keeps its own stricter
lock delay when the global value is slower, and uses fewer lock resets.

## Line clearing and scoring

After a lock, every full row is detected, recorded in a bitmask, removed and every row above is
compacted down by the number of removed rows; rows below stay in order. The logical clear is
immediate, so visual effects never delay input or gravity. The director reads the event mask
to play line flash bands, particles, floating points and screen shake without touching the
board.

Base line scores are `100 / 300 / 500 / 800` for `1 / 2 / 3 / 4` lines, multiplied by the level
of the locking piece. A four-line clear increments Tetrises, sets the consecutive-Tetris streak
(any other line-clear resets it, no-line placements preserve it) and emits a Tetris event.

Scoring styles:

- **Modern** (default): guideline T-Spin tables apply (Mini `100 / 200 / 400`; Full
  `400 / 800 / 1200 / 1600` for zero to three lines; a defensive four-line fallback uses
  2000). Combo chain: the first consecutive clear is chain 1 with no bonus, every additional
  consecutive clear adds `50 x (chain - 1) x level`; a no-line lock resets the chain. Difficult
  clears (Tetris or any T-Spin with lines) build a back-to-back chain across no-line locks; the
  second and later difficult clears receive +50% of their clear score, while a non-difficult
  line clear resets the chain. Perfect Clear (board empty after clearing) adds
  `800 / 1200 / 1800 / 2000` x level for `1 / 2 / 3 / 4` lines, plus 1200 x level for a
  back-to-back Tetris Perfect Clear.
- **Classic** (Custom choice): base table remains, T-Spin line clears add +50% to the line
  score, T-Spin without lines uses `100 x level` (Mini) or `400 x level` (Full), and Perfect
  Clear uses the same bonus table. Combo and back-to-back chains are still tracked for stats
  but no combo or back-to-back bonus points are added.

Every score event carries the total points for the lock, the clearing piece, combo and
back-to-back values, T-Spin kind and Perfect Clear flag.

## T-Spin detection

Detection runs before locking the piece. It requires a T piece, a successful rotation as the
last action (`LastActionWasRotation`) and at least three occupied or wall/out-of-bounds corners
among the four corners of the T's three-by-three bounding box. The two front corners depend on
the final rotation. Both front corners occupied means a full T-Spin; three corners with only
one front corner occupied means Mini, except that a fifth-test SRS kick (kick index 4) promotes
it to Full. Merely ending in a T orientation, or moving/falling after the rotation, produces no
T-Spin. Mini and Full counts, with-line/without-line counts and the last T-Spin kind are stored
on the run and included in results and statistics.

## Modes and challenges

- **Classic Marathon**: configurable starting level (default 1, 1-15), 10 lines per level,
  endless until top-out.
- **Sprint 40 Lines**: level fixed at 1, goal 40 lines, completion stored as a completed run
  with time, pieces per minute, lines per minute, Tetrises, T-Spins and combos.
- **Ultra**: 120-second countdown; the run ends at time zero or top-out; the clock freezes on
  pause and completion records the expired-time result.
- **Survival**: starts at level 8 with level advancement every five lines.
- **Master**: starts at level 10, gravity scale 0.85 (about 15% faster), 5 lines per level,
  0.35 s lock delay, 5 lock resets and four preview slots.
- **Custom**: level 1-15, gravity speed 0.50x-2.00x (mapped to the engine's time scale),
  line goal 0-100 in steps of 10, time limit 0-600 s in steps of 30 s, 5/10/15/20 lines per
  level, HOLD on/off, Ghost on/off (also requires the global Ghost setting), Modern/Classic
  scoring and SRS/Simple rotation. DAS, ARR, lock delay and preview count come from Settings.
- **Challenges**: six curated runs built from the same options and engine:
  - Clean Hands - clear 10 lines without using HOLD; using HOLD fails immediately.
  - Triple Tetris - land three consecutive Tetris line clears; any other line clear resets
    the streak (no-line placements do not).
  - Efficient Sprint - clear 40 lines with at most 140 pieces; exceeding the budget before
    the goal fails.
  - Spin Doctor - perform three T-Spins; Mini and full, with or without lines, all count.
  - Gravity Gauntlet - clear 10 lines at fixed level-12 gravity with level progression off.
  - Lucky Seven - clear 10 lines while the generator is locked to the repeating sequence
    I, O, T, S, Z, J, L.

A challenge result records attempts, completion, best score, best lines, fewest pieces and best
time; completion/failure is evaluated by the engine after every lock, never inferred by the UI.

## Achievements, statistics, records and history

Nine achievements depend on real run facts:

| Id | Name | Trigger |
|---|---|---|
| `first_line` | First Line | At least one line cleared |
| `double_trouble` | Double Trouble | A double line clear |
| `triple_master` | Triple Master | A triple line clear |
| `tetris_clear` | Tetris! | A four-line clear |
| `combo_master` | Combo Master | Combo chain of at least 5 |
| `spin_doctor` | Spin Doctor | Any detected T-Spin |
| `speed_runner` | Speed Runner | Sprint 40 Lines completed |
| `marathon_survivor` | Marathon Survivor | Marathon level 10 reached |
| `perfect_clear` | Perfect Clear | Board emptied by a line clear |

Statistics are stored globally and for each mode: games played, runs finished, runs completed,
high score, highest level, highest lines, total lines, total play time, Tetrises, T-Spins
(total, Mini, Full), Perfect Clears, best combo, best back-to-back, pieces used, HOLD uses,
soft/hard drop cells and per-piece line-clear and piece-lock counts. The statistics screen shows
line percentage and piece usage percentage derived from those arrays. A run is recorded once
through `StatsRecorded`; abandoning a run records it as played and in history but not finished
or completed.

The leaderboard keeps the ten best scores per mode (newest first on ties); a global sorted view
is available under ALL. History keeps the last 30 runs with mode, level, lines, duration,
pieces, Tetrises, T-Spins, max combo, completion/challenge/abandon/time-expiry flags and date.
Every recorded run is saved immediately.

## Presentation, themes and audio

The game renders the 10 x 20 board in the centre of a 1280x720 canvas, leaving side panels for
HOLD, score, level, lines, time, pieces, mode description and live progress on the left, and the
next-piece queue plus current control bindings on the right. Board tile size follows the Compact
(27 px), Normal (29 px) or Large (31 px) setting and stays centred without deforming pieces.
Blocks are drawn with a 2D bevel, inner gloss, shadow and optional neon outer glow; Ghost pieces
use a translucent fill plus outline; hard drops leave vertical trails; line clears flash the
original row positions while particles, floating point values and banner text fire from the
same event stream. Banners show Single/Double/Triple/Tetris, T-Spin Mini/Full, active combo and
back-to-back chain, Perfect Clear, level-up and run-ending states. Screen shake, white flash,
lock dust and tetromino sparkles are short and never block simulation.

Six themes are included: Classic, Modern, Neon, Retro, Minimal and High Contrast. Each provides
a complete panel, border, accent, text, board and default piece palette. Block style can be
Beveled, Flat or Glow. Three original backgrounds (Arcade Grid, Dark Grid, Neon Aurora) are
embedded as BMP images. Each of the seven pieces can override its default color by cycling a
palette of custom colors; overrides persist and can be reset to the theme. The settings preview
and menu demo board use the current theme, block style, background, piece overrides, grid and
ghost settings live.

The HUD shows score, mode high score, level, lines, time/remaining time, pieces used, HOLD state,
next 1-5 pieces, current combo and back-to-back state, T-Spin/Tetris/Perfect Clear counts, mode
progress, Ghost piece and active controls. Pause (Pause key, 0.5 s delay on game over/result)
provides Resume, Restart Run, Main Menu and quick toggles for Ghost, grid lines, music, sound
effects and theme. The result panel shows the final score, new mode record indicator, level,
lines, Tetrises, T-Spins, Perfect Clears, combo, back-to-back, pieces, time, lines/minute,
pieces/minute, clear breakdown, goal status, HOLD uses, drop cells, Tetris chain, newly unlocked
achievements and Play Again / Main Menu actions.

Seventeen original audio tracks are generated by `docs/scripts/macos/generate_tetris_assets.py`:
15 synthesized effects (move, rotate, lock, soft drop, hard drop, HOLD swap, single, double,
triple, Tetris, T-Spin, level up, run completion, game over, menu click) and two original looping
music tracks (menu and gameplay). Music and effects have independent enable switches and volume
sliders. The generator also creates the app logo and three backgrounds, for 21 assets total.
No commercial Tetris music, sprites or recordings are used.

## Controls and input handling

Default bindings are Left/Right arrows for movement, Down for soft drop, X or Up Arrow for
clockwise rotation, Z for counter-clockwise, Space for hard drop, C for HOLD and Escape for
pause. Every action can be rebound in Settings > Controls. Binding a key already assigned to
another action swaps the two keys so bindings remain unique; Escape cancels an active capture;
Up Arrow continues as a clockwise alias only while it is not explicitly bound elsewhere. Keys
are processed as press edges, while held movement and soft drop use the engine's deterministic
DAS/ARR and a physical-held tracker so held inputs carry cleanly to the next piece after a lock.
F11 toggles fullscreen. Menu screens are mouse-driven with hover, selected and disabled states.

## Persistence and validation

`TetrisSaveSystem` writes the UTF-8 (no BOM) `tetris_block_master_v1.sav` file with header
`TETRIS_BLOCK_MASTER_SAVE_V1`, one settings row, overall and seven per-mode statistics rows,
leaderboard and history rows, achievement rows, challenge-progress rows and an `END` terminator.
Settings cover audio, DAS/ARR/lock delay, default starting level, Ghost visibility and opacity,
next-preview count, board size, visual theme, block style, background, grid visibility, all
eight key bindings and seven piece color overrides. Numeric ranges are clamped on load; invalid
colors revert to automatic; date ticks outside the valid range become the current UTC time.
Records with unknown types, an unsupported header, malformed STAT rows, invalid Base64 or a
missing `END` return a clean default save plus an explanatory error, never an exception.
Leaderboards prune to ten per mode and history to thirty newest entries on both save and load.

The optional mid-run snapshot/continue slot is intentionally not included; live board, queue and
timer state are not serialized. Completed and abandoned runs are fully recorded, and all
settings, statistics, records, achievements and challenge progress persist across sessions.

## Tests

`Alis.Sample.Tetris.Test` contains 54 xUnit tests on both `net8.0` and `net10.0`, covering the
32 mandatory validation topics plus broader system checks:

- Board: dimensions, side/floor/occupied-cell rejection, hidden rows, drop distance, locking
  updates, clearing and compaction, no-op clear.
- Pieces: exact seven spawn geometries, four-block connectivity and bounding-box preservation
  through all rotations, deterministic seeded 7-bag with every piece once per bag, preview queue
  ordering and replenishment, fixed sequences, HOLD store/swap/limit and disabled HOLD.
- Rotation: all official JLSTZ and I kick tables, O no-kick rule, left/right I wall kicks,
  Simple-rule rejection, sealed-cavity cancellation, T wall-notched kick, floor kick and engine
  state preservation on invalid rotation.
- Lines: single/double/triple/Tetris clearing, simultaneous multi-line clear, partial row
  retention, exact downward shift, four-row compaction, base table at several level
  multipliers, soft/hard drop scoring.
- Gameplay: gravity curve monotonicity/floors, 30 vs 60 FPS independence, per-cell soft drop
  scoring, hard drop to lowest row, lock delay timing, grounded move/rotation resets, reset cap,
  zero-delay lock, spawn-blocked Game Over, hidden-row lock-out, level progression/fixed-level
  modes, pause freezing gravity/lock/elapsed/time-limit, DAS/ARR including zero timing and wall
  stops.
- Advanced systems: real SRS-rotated full T-Spin Double, Mini with/without line, Full without
  lines, rejection without last rotation, combo bonus/reset/max, back-to-back bonus across
  no-line locks and reset on a single, Perfect Clear bonus, Classic scoring differences.
- Modes and challenges: preset values for all six modes and real gravity comparisons, Ultra
  timeout, Sprint completion, custom rules applied through the same engine, six challenge
  definitions, no-HOLD immediate failure, Spin Doctor win, Efficient Sprint win and piece-budget
  failure, Triple Tetris streak reset, Gravity Gauntlet completion, Lucky Seven fixed sequence.
- Persistence: every setting/key/color round-trip, finished-run statistics/leaderboard/history/
  achievement updates exactly once, abandoned-run handling, challenge progress completion and
  replay improvement, corrupt/truncated/unknown record rejection, malformed value sanitization,
  top-ten-per-mode and history trimming, all nine achievement predicates and embedded asset-pack
  integrity (logo, three BMP backgrounds, 15 WAV effects, two WAV music loops and RIFF/BM headers).
