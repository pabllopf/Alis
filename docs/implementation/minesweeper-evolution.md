# Minesweeper Evolution Implementation Notes

`MINESWEEPER EVOLUTION` is a complete Minesweeper sample under
`2_Application/Alis/samples/Minesweeper/`. Its projects are
`src/Alis.Sample.Minesweeper.csproj` and
`test/Alis.Sample.Minesweeper.Test.csproj`, registered in `alis.slnx` in the
`Minesweeper` solution folder. It uses ALIS `ImmediateModeGame`, `UiBatch`, `UiWidgets`,
`AudioSource`/`PlaySound`, the shared `SampleLocalization` facade (F8 cycles
English / Español / Français) and the embedded `Alis.Assets.assets.zip` pack at a 1280x720
logical canvas.

## Architecture

- `Core/MinesweeperTypes.cs`, `DifficultyCatalog.cs`, `TimerFormat.cs` - enums, board configuration and validation, result models, five centralized difficulty definitions, mode rules and clock formatting.
- `Board/MineGenerator.cs` - deterministic SplitMix64 random source and protected-cell mine placement. Mines are unique, in bounds and exactly match the configured count. On tiny dense boards the protected neighborhood automatically falls back to only the clicked cell.
- `Board/Adjacency.cs` - eight-neighbor mine counting, bounds-safe for all edges and corners, computed once per generation/load.
- `Board/RevealSystem.cs` - iterative queue-based zero-region flood fill. No recursion is used. Flags and question marks stop automatic expansion and are never auto-revealed.
- `Board/MinesweeperBoard.cs` - pure rules state: deferred generation on first reveal, safe first click, reveal, expansion, flags, question marks, chording, win/loss, counters, clone, reset, preset creation and validated restore.
- `Solver/LogicSolver.cs` - independent logical solver using revealed clues only (never trusting player flags): single-clue saturated/all-mine rules, subset comparison, and small pair-combination enumeration. It returns proven mine/safe cells and explanations.
- `Solver/NoGuessGenerator.cs` - bounded candidate generation. Each candidate is simulated after the protected first reveal and cleared only with logically proven safe moves. A board is marked `NoGuessProven` only when the simulation succeeds; otherwise the game says fallback was used. Attempt count and a 1.5 second budget bound the work.
- `Solver/HintSystem.cs` - turns solver deductions into safe-cell, mine-cell, remove-flag or no-logical-move hints. It never reads hidden mine data.
- `Game/GameSession.cs` - mode rules, first-click configuration, real-time timers, pause, Time Attack penalties, Survival progression, Daily deterministic seeds, hint bookkeeping, outcome/snapshot creation and validated restore.
- `Persistence/MinesweeperSaveSystem.cs`, `Achievements.cs`, `GameConfiguration.cs` - versioned validated save format (settings, overall and per-mode/difficulty stats, achievements, top-50 leaderboard, last-100 history, daily records and exact continue snapshot), achievement evaluation from real outcomes, and application coordination.
- `Core/BoardTheme.cs` - six complete themes with adapted number colors: Classic, Modern, Dark, Neon, Retro and High Contrast.
- `Director/MinesweeperDirector*.cs` - immediate-mode menus, HUD, board renderer, animations/particles, mouse and keyboard input, audio routing and overlays.
- `Localization/strings-en.json`, `strings-es.json`, `strings-fr.json` - 115-key UI tables with parity.

## Rules and correctness

- First click is always safe in every mode and board size. The first click generates the board lazily; the clicked cell is always protected and its eight neighbors are protected when the remaining cells can still hold all mines.
- Adjacent values count all eight neighbors, ignoring off-board positions at edges and corners.
- Zero regions are expanded with an explicit queue. Connected empty cells and their numbered boundary are revealed; flagged or questioned cells are not touched.
- Win occurs only when every safe cell is revealed. A loss on a mine stores the detonated cell; timeout or abandonment forces a loss without changing the mine layout.
- Chording requires a revealed positive number whose adjacent flag count equals the number. It opens hidden unflagged neighbors (including question-marked ones). An incorrect flag can therefore detonate a mine.
- Flags never alter mines. The HUD shows `mines - flags`, including negative surplus values. Question marks cycle None -> Flag -> Question -> None when enabled, or only Flag toggle otherwise. Hardcore disables question marks.
- Counters (`FlagsPlaced`, `QuestionsPlaced`, `RevealedSafeCount`, `MinesRemaining`) are maintained by state transitions rather than recomputed every frame.

## Modes and difficulty

| Difficulty | Board | Mines |
|---|---:|---:|
| Beginner | 9 x 9 | 10 |
| Intermediate | 16 x 16 | 40 |
| Expert | 30 x 16 | 99 |
| Master | 30 x 24 | 180 |
| Insane | 40 x 30 | 300 |

- **Classic**: no timer, flags and optional questions, hints allowed.
- **Time Attack**: countdown based on difficulty; useful hints add the configurable penalty to Final Time; wins enter the local leaderboard. Timeout ends in a loss.
- **Survival**: starting at level 1 the board grows (up to 40x30) and adds mines after each clear; each level has a shrinking countdown. Progression continues until a mine or timeout ends the run; best level and levels cleared are recorded.
- **Hardcore**: board dimensions +4, higher mine density, no question marks, no hints, no solver assist and no hints button.
- **Daily Challenge**: deterministic seed from the UTC date plus difficulty; hints disabled; the same date/difficulty/configuration produces the same board. Attempts and best completion times are stored per date and difficulty.
- **Custom**: width 4-40, height 4-30, or up to 2400 cells; 1..cells-1 mines; neighborhood protection toggle; question-mark toggle; no-guess toggle; fixed seed display/new seed; live preview and validation. First-click cell safety is always on.
- **No-guess option**: available in Classic, Time Attack and Custom. Successful proof is shown; if no candidate is proven within the bounded attempts, the UI explicitly states that a fallback standard layout is used.
- **Hints**: only outside Hardcore and Daily. In those modes the UI explains that hints are disabled.
- **Solver status**: optional indicator showing whether a logically proven move exists. It is disabled in Hardcore and Daily fair-play modes.

## Input and presentation

- Mouse: left click reveals, right click cycles marks, middle click chords, double-clicking a revealed number chords, wheel zooms. Left-handed mouse swaps reveal/flag buttons in Settings.
- Keyboard: arrow keys select, Enter/Space reveal, F flag, Q question, H hint, R restart, Esc pause, +/- zoom, WASD pan, 0 reset view, F8 language, F11 fullscreen. Keyboard cursor can be disabled in Settings.
- Board layout uses a uniform cell size: preferred cell size from Settings (Compact 24, Normal 32, Large 42), clamped to fit the board area, multiplied by user zoom (0.8x-2.0x), centered with margins; camera pan is clamped. Cells are never stretched.
- Cell visuals: hidden, revealed empty, revealed numbers with theme-specific colors, flag, question mark, mine, detonated mine, wrong flag, hover highlight, keyboard selection and pulsing hint highlight. On a loss all mines are displayed, correct flags stay and wrong flags are crossed out. On a win remaining mines are shown as flags.
- Animations: cascading reveal scaling, flag/question pop, unflag, staggered mine reveal, explosion pulse and flash, victory particles, explosion particles, level banner and screen fades. Reduced Motion and Animations/Particles toggles disable visual effects without changing logic.
- Themes: generated backgrounds and seven cell sprites per theme (hidden, revealed, flag, question, mine, exploded, wrong) plus a sample digit preview in Settings.
- Audio: 11 original synthesized sound effects (reveal, flag, unflag, question, empty-zone, explosion, victory, defeat, click, hint, warning) and two looping music tracks (menu and game). Music and SFX volumes are independent; music can be muted with volume 0; interaction button sounds can be disabled.
- Settings: theme, cell size, music/SFX volumes, animations, particles, reduced motion, interaction sounds, confirm restart, question marks, keyboard cursor, swapped mouse buttons, no-guess default, solver status, Time Attack hint penalty and restore defaults.
- Accessibility: High Contrast theme with maximum-contrast digits and mine/flag symbols, large cell size and zoom, complete keyboard control, non-color symbols for flags/questions/mines/wrong flags, reduced motion and optional sounds.

## Persistence

Versioned UTF-8 text save (`minesweeper_evolution_v1.sav`, no BOM) stores:

- Every setting.
- Overall and per mode/difficulty buckets: games, wins, losses, win rate, best time, average time, best streak, current streak, maximum mines identified, flags placed, mistakes, perfect games, best Survival level.
- Achievement ids.
- Top-50 leaderboard wins and latest-100 game history.
- Daily Challenge records keyed by UTC date and difficulty.
- Optional exact continue snapshot: mode, difficulty, base and current board config, seed, generated flag, status, loss reason, detonated index, first-reveal index, mine bits, revealed bits, mark digits, no-guess proof/attempts, elapsed time, remaining time, penalty, hints used, placements, mistakes, Survival level and cleared levels.

Loading validates header, record count, enums/ranges, base64 fields, board dimensions, mine count vs layout, legal revealed/mine relationships, Won state completeness, continue board arrays and Survival level configuration. Unknown records, truncated files and impossible continue snapshots are rejected and return defaults without throwing.

Achievements are evaluated only from recorded outcomes: First Win, Perfect Sweep (no wrong flag placement and no incorrect flags at win), Speed Demon (win at or below par time), Expert Player, Mine Master, Unstoppable (10-win streak), No Guessing (proven no-guess board), Daily Champion, Flag Artisan (100 flags placed) and Insane Legend.

## Assets

`docs/scripts/macos/generate_minesweeper_assets.py` deterministically generates 68 original files:

- `app.bmp`.
- 6 theme backgrounds.
- 42 cell sprites (6 themes x 7 states).
- 6 icons (flag, mine, clock, trophy, hint, chart).
- 11 WAV sound effects and 2 looping WAV music tracks.

## Tests

`Alis.Sample.Minesweeper.Test` contains 44 xUnit tests covering the mandatory logic cases and more:

- Exact mine count, no duplicates, bounds, deterministic seed reproduction, protected first click and neighborhood fallback on 2x2/2x3/3x3 dense boards.
- Adjacency for interior, edges and corners; iterative flood expansion including 40x30 boards.
- Flag/question cycles, flags-only configuration, blocked auto-reveal, counters/surplus, chord success, chord with wrong flag causing loss, win only when all safe cells are open.
- Reset/restart, large-board performance, invalid configuration rejection.
- Solver single-clue/subset rules, logical soundness vs generated mines, hints (safe, mine, remove-flag, no-move), no-guess generation proof simulation.
- All six modes: Classic, Time Attack timeout/penalty, Survival multi-level progression, Hardcore sizing/restrictions, Daily deterministic seed/date behavior, Custom validation/seeds.
- Pause freezing timers, exact Continue round-trip and corrupt snapshot rejection.
- Stats, leaderboard, history, daily records, achievements from real outcomes (including an explicit negative test that a wrong flag prevents Perfect Sweep and that a normal board does not grant No Guessing).
- Save corruption/truncation/unknown record rejection, asset pack completeness and localization parity on both `net8.0` and `net10.0`.
