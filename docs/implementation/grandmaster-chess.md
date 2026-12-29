# Grandmaster Chess Implementation Notes

`GRANDMASTER CHESS` is a complete 2D chess sample under
`2_Application/Alis/samples/Grandmaster_Chess/`. Its projects are
`src/Alis.Sample.GrandmasterChess.csproj` and
`test/Alis.Sample.GrandmasterChess.Test.csproj`, registered in `alis.slnx` in the
`Grandmaster_Chess` solution folder. The game uses ALIS `ImmediateModeGame`, `UiBatch`,
`UiWidgets`, `AudioSource`/`PlaySound`, the shared `SampleLocalization` facade (F8 cycles
English / Español / Français) and the embedded `Alis.Assets.assets.zip` pack at a 1280x720
logical resolution with proportional viewport fitting.

## Architecture

- `Chess/ChessTypes.cs` - pieces, colors, move flags, immutable `ChessMove`, results, time controls, themes and captured material.
- `Chess/ChessPosition.cs` - 64-square position with side to move, castling rights, en-passant square, halfmove clock, fullmove number, reversible make/unmake, hash history and clone support.
- `Chess/ZobristHash.cs` - deterministic 64-bit Zobrist keys for pieces, side, castling rights and effective en-passant files, reused by repetition detection and the AI transposition table.
- `Chess/MoveGenerator.cs` - pseudo-legal generation for all pieces, castling, en passant and promotions, attack maps, legal filtering by king safety and a `Perft` implementation.
- `Chess/LegalMoveGenerator.cs` - legal-move facade and canonicalization of raw from/to/promotion input (used for UCI, saved games and PGN coordinate fallback).
- `Chess/ChessRules.cs` - check, checkmate, stalemate, dead-position material detection, automatic 75-move/fivefold draws, claimable 50-move/threefold draws, FEN/editor validation.
- `Engine/Evaluation.cs` - centipawn evaluation using material, piece-square placement, mobility, centre control, development, bishop pair, pawn structure, passed pawns and king safety.
- `Engine/Search.cs` - iterative-deepening negamax alpha-beta with quiescence search, check evasions, mate-distance scores, time budget, node checks and cancellation.
- `Engine/TranspositionTable.cs`, `MoveOrdering.cs` - bounded transposition table with exact/lower/upper bounds, TT move ordering, MVV-LVA captures, promotion ordering, killer moves and history heuristic.
- `Engine/ChessEngine.cs` - six difficulty profiles, async worker execution, deterministic controlled errors for Beginner/Easy, and move classification (Excellent, Good, Inaccuracy, Mistake, Grave error) by comparing the played move with the engine's choice.
- `Gameplay/MatchManager.cs` - `ChessMatch` lifecycle, turn ownership for AI/local play, clocks, captured pieces, history replay at any ply without losing later moves, resign/draw/timeout handling and PGN export.
- `Gameplay/ClockManager.cs` - independent white/black clocks advanced by real elapsed seconds with Fischer increment, formatting and flag-fall detection.
- `Gameplay/HistoryManager.cs` - SAN move records with FEN before/after, special-move metadata, clock snapshots, cursor navigation and analysis annotations.
- `Gameplay/OnlineContract.cs` - optional `IMatchTransport` boundary for future online play. No networking backend exists in this ALIS sample, so no fake online mode is shown; local play is complete.
- `Core/Configuration.cs` - six board themes, screen list and the application-level configuration/progression coordinator.
- `Training/PuzzleManager.cs`, `TrainingManager.cs`, `OpeningManager.cs` - 13 curated puzzles covering all 12 requested categories, 6 interactive lessons and a 10-opening library replayed through the real rules engine.
- `Persistence/FENManager.cs`, `PGNManager.cs`, `SaveManager.cs`, `StatisticsManager.cs` - strict FEN, SAN and PGN import/export, validated v1 text save data (settings, statistics, achievements, puzzle/lesson progress, up to 12 saved games), exports folder read/write, orientation rating and achievements.
- `Director/GrandmasterDirector*.cs` - immediate-mode UI, menus, board rendering, drag-and-drop, animations, HUD, evaluation bar, promotion picker, pause/result overlays, AI background scheduling and text entry.

## Official rules and validation

The rules engine never relies on simplified movement checks. Every candidate move is generated,
simulated on the real position and accepted only if the moving side's king is not attacked.
Castling checks rights, rook and king presence, empty path squares and attacks on the king's start,
transit and destination squares. En passant is available only immediately and is rejected when it
exposes the king (including horizontal pin cases). Promotions create all four pieces. SAN includes
disambiguation, captures, castling, promotion, check and mate suffixes.

Draw endings are separated correctly: checkmate/stalemate are evaluated first, then automatic
insufficient material, 75-move and fivefold repetition; 50-move and threefold repetition are
claimable through `ClaimDraw`/the HUD offer-draw control. Repetition is tracked from real position
hashes across the full move history. Flag-fall with no mating material for the opponent is a draw.

The test suite runs standard perft reference positions:

- Initial position: depth 4 = 197281
- Kiwipete: depth 3 = 97862
- Position 3: depth 4 = 43238
- Position 4: depth 3 = 9467
- Position 5: depth 3 = 62379
- Position 6: depth 3 = 89890

## Play and UI

- **Main menu**: Play vs AI, Two Players, Free Play, Analysis Board, Puzzles, Training, Openings, Statistics, Options, plus Continue, Saved Games, Import PGN/FEN, Position Editor and Exit.
- **Setup**: mode, color (White/Black/Random), six AI levels, preset or custom clock, standard or custom FEN.
- **Board**: six themes, generated sprites for all 12 pieces, coordinates, selected square, legal-move dots, capture rings, last-move tint, red check highlight, smooth move/capture/castle/promotion animations, drag-and-drop and click-click input, promotion chooser.
- **Side panel**: player cards with captured pieces/material, independent clocks (tenths under 20 seconds), turn/check/AI-thinking status, clickable move history, engine estimate panel, vertical evaluation bar, candidate moves, classification of selected moves.
- **Bottom bar**: Undo, Restart, Resign, Offer/Claim Draw, Save, Pause, Menu; Analysis mode adds first/previous/play/next/last, flip and menu.
- **Modes**: Player vs AI (six distinct profiles: depth/time limits, ordering, quiescence, controlled low-level errors), Local two players, Free Play (custom position without clocks/AI), Analysis (play both sides, background estimates, replay, alternatives, move classification), Puzzles (13), Training (6 lessons), Openings (10), plus Position Editor, Saved Games and Import/Export.
- **Clocks**: none, Bullet 1+0, Blitz 3+2, Blitz 5+0, Rapid 10+5, Rapid 15+10, Classical 30+0 and custom minutes/increment. Clocks pause with the pause overlay and advance from real elapsed time.
- **Persistence**: settings, statistics/estimated rating with a persisted rating trend, achievements, puzzle scores and completions, lesson completions, full saved-game snapshots (FEN, moves, clocks, mode, difficulty, color, result, names, elapsed time), exported PGN/FEN files and validated import.
- **Audio**: 12 synthesized cues including select, move, capture, check, checkmate, castle, promotion, illegal, clock countdown tick, victory, defeat and toggle; separate looping menu and training music tracks; independent music/SFX volume sliders.
- **Assets**: 46 original generated files by `docs/scripts/macos/generate_grandmaster_chess_assets.py` (12 piece sprites, 6 board tiles, 7 backgrounds, 6 icons, `app.bmp`, 12 SFX and 2 music loops).

## Controls

- Mouse: click a piece then a destination, or drag and drop; click history moves and on-screen controls.
- Left/Right arrows: step history or the current opening. U: undo in a game. F: offer/claim draw.
- F5: save game. H: puzzle hint. R: restart puzzle. N: next puzzle. Escape: cancel selection, pause (game) or return.
- In text fields (FEN/PGN): letters/digits type, TAB or the SHIFT button toggles case, Enter applies, Escape stops typing, Backspace deletes.
- F8: English / Español / Français. F11: fullscreen.

## Tests

`Alis.Sample.GrandmasterChess.Test` contains 43 xUnit tests covering all perft positions, piece
movement, blocking, pins, castling conditions, en passant including pinned cases, all four
promotions, checkmate/stalemate, draw rules, repetition, FEN round-trips and rejection, SAN/PGN,
history replay, AI legality at every difficulty, mate-in-one and hanging-piece tactics, search/TT,
move classification, clocks and timeout, local match flow, resign/draw claims, puzzle lines and
session validation, training lessons, openings, save/load/corruption, export files, localization
parity and embedded asset integrity on both `net8.0` and `net10.0`.
