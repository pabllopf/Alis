# Pac-Man: The Maze Master Implementation Notes

`PAC-MAN THE MAZE MASTER` is a complete 2D arcade game sample under
`2_Application/Alis/samples/PacMan/`. Its projects are `src/Alis.Sample.PacMan.csproj` and
`test/Alis.Sample.PacMan.Test.csproj`, registered in `alis.slnx` in the `PacMan` solution
folder. The game uses ALIS `ImmediateModeGame`, `UiBatch`, `UiWidgets`,
`AudioSource`/`PlaySound` and the embedded `Alis.Assets.assets.zip` pack at a 1280x720
logical canvas. Rendering, audio, input and menus are completely separate from the
simulation.

## Architecture

- `Core/PacManTypes.cs` - directions ordered by classic tie-break priority (Up, Left, Down,
  Right), modes, game states, ghost states, fruit types, events, tile points and helpers.
- `Maze/MazeCatalog.cs` - data-driven 28x30 ASCII maze layouts: Classic, Open Core and Twin
  Lanes. Variants only open documented wall cells, keeping every original pellet reachable.
- `Maze/MazeGrid.cs` - cell model with type, coordinates, precomputed Pac-Man and ghost
  connection bitmasks, pellet-collected state, occupancy state, tunnel wrapping, pellet
  collection and reset. Supported cell types: wall, empty, pellet, power pellet, spawn,
  ghost house, ghost door, tunnel and special (fruit) zone.
- `Movement/MazeMath.cs`, `PacManActor.cs` - center-aligned continuous movement with exact
  next-center distances, tunnel normalization, buffered desired direction, immediate legal
  reversals and mouth-animation distance accumulation.
- `Movement/CollisionSystem.cs` - real circle-overlap collision with periodic tunnel-aware
  distance; a 0.62-tile overlap is required, so nearby non-touching sprites are safe.
- `Ghosts/GhostAI.cs` - pure personality targets and intersection decisions:
  - Blinky targets Pac-Man's current tile.
  - Pinky targets four tiles ahead, including the arcade Up-direction overflow quirk
    (`x - 4, y - 4`).
  - Inky doubles the vector from Blinky through the tile two tiles ahead of Pac-Man (with the
    same Up quirk).
  - Clyde chases only when farther than the configurable 8-tile threshold; otherwise he
    retreats to his scatter corner.
  - Scatter corners are distinct per ghost. Chase/Scatter choices use squared Euclidean
    distance to the target and classic Up, Left, Down, Right tie ordering; reversing is
    excluded unless it is the only legal move.
  - Frightened ghosts choose the legal non-reverse direction farthest from Pac-Man.
- `Navigation/MazeNavigation.cs` - BFS shortest-path first-step search with ghost-house access
  for eyes returning home and ghosts exiting the house.
- `Ghosts/Ghost.cs` - Home, Exiting, Scatter, Chase, Frightened, Eaten and Respawning state
  handling, house release timers, mode reversal, eye return, respawn delay, exit transition
  and movement. Eaten ghosts do not become edible again until they have returned home, exited
  and returned to a normal state; a new power pellet can then affect them.
- `Game/LevelConfig.cs` - centralized per-level values: Pac-Man/ghost/frightened/eaten
  speeds, tunnel slowdown, frightened duration, Scatter/Chase schedule, ghost release delays,
  Blinky Elroy dot thresholds and bonuses, fruit threshold/duration, extra-life threshold,
  Clyde threshold and difficulty preset multipliers.
- `Game/PacManGame.cs` - fixed 120 Hz accumulator simulation: first Scatter/Chase schedule,
  power pellet activation and expiration, ghost chain scoring, ghost-house release, fruit
  spawning/expiration/collection, death and respawn, level completion and transition, extra
  life, Time Attack countdown/bonus, Endless extra life every five cleared levels, Ghost
  Challenge objectives, occupied-cell updates and event emission for UI/audio.
- `Game/GhostChallengeCatalog.cs` - First Feast, Double Trouble, Blinky's Gauntlet, Maze
  Sweep and Power Play definitions with real objective evaluation.
- `Persistence/PacManSaveSystem.cs` - validated plain-text save of settings, statistics,
  top-10 leaderboard and last-30 history; rejects unknown records, truncated files and
  malformed fields without throwing.
- `Director/PacManDirector*.cs` - ALIS director, menus, custom maze setup, in-game HUD, maze
  and actor rendering, floating score text, particles, screen flash, pause/level-complete/
  Game Over/Challenge overlays and audio event routing.

## Maze and movement fidelity

The classic layout contains 246 pellets (242 small, 4 power pellets), a central ghost house
with a two-tile door, a fruit zone below the house, and wrapping tunnels on row 14. The
renderer draws only from cell data; no maze positions are hardcoded in drawing code. Walls
are blue filled tiles with bright outlines on walkable boundaries; the outer frame omits
the tunnel row so both exits stay visibly open.

Pac-Man moves in center-to-center steps. Turning requests are recorded immediately and
applied at the next compatible tile center; perpendicular turns never happen mid-corridor.
Reversing direction is allowed immediately on the current corridor centerline. The
simulation uses a fixed 1/120 s step and a clamped accumulator, so 30, 60 or irregular frame
intervals produce the same result.

Coins, power pellets, fruit and tunnel distance are all evaluated logically in tile
coordinates. Pac-Man and ghost sprites are drawn at `(X + 0.5) * tile` and copied at the
opposite side near tunnel edges for seamless wrapping.

## Ghost state machine and schedule

All four ghosts share one global Scatter/Chase phase schedule. Level 1 uses
`7, 20, 7, 20, 5, 20, 5, infinite` seconds; levels 2-4 use the classic long-chase variant
(`7, 20, 7, 20, 5, 1033, 0.02, infinite`); level 5+ uses `5, 20, 5, 20, 5, 1037, 0.02,
infinite`. Phase changes update all ghosts in Scatter/Chase and reverse them when a legal
behind tile exists. The schedule timer pauses while frightened mode is active.

- Blinky starts outside above the house; Pinky, Inky and Clyde start inside with level-based
  release timers.
- Exiting ghosts follow BFS to the exit tile, then enter the current global mode (or
  Frightened when a power timer is active and they were not previously eaten).
- Power pellets set Frightened state on Scatter/Chase ghosts, reverse them, reset the ghost
  chain and restart the level's frightened timer. Home/Exiting/Respawning ghosts become
  vulnerable when they exit if the timer is still active. Eaten ghosts ignore the current
  frightened timer until they return to normal.
- Eaten ghosts become eyes, use BFS through the house door to the home tile, spend 1.1 s in
  Respawning, exit, and resume the current mode.
- Ghosts avoid entering the ghost house/door in normal chase/scatter/frightened states.
- Tunnel tiles apply the configured ghost slow-down; Pac-Man is unaffected. Blinky gains
  Elroy speed bonuses when remaining pellets fall below the level thresholds.
- Frightened ghosts blink during the final 2 seconds (visual only); the timer itself is
  state-driven.

## Modes

- **Classic Arcade**: 3 lives, safe classic timings, fruit at 70 and 170 pellets, extra life
  once at 10,000 points, classic ghost targets and tie-breaking.
- **Endless**: same core rules with an additional extra life every five cleared levels.
- **Time Attack**: 120-second countdown. Losing all lives or reaching zero ends the run;
  clearing a maze adds 15 seconds and 1,000 points and advances the level while the timer
  persists (countdown pauses during the level-transition screen).
- **Ghost Challenge**: five selectable objectives evaluated by simulation:
  First Feast (eat 4 ghosts), Double Trouble (eat 2 ghosts in one power pellet),
  Blinky's Gauntlet (survive 45 s with only Blinky, any death fails), Maze Sweep (clear a maze
  within 90 s) and Power Play (eat 6 ghosts within 120 s).
- **Custom Maze**: three maze variants, Easy/Normal/Hard/Expert speed and frightened
  multipliers, 1-5 starting lives and starting level 1-10. Classic Arcade is unaffected.

## Scoring, fruit, lives and levels

- Small pellet 10, power pellet 50.
- Ghost chain during one power activation: 200, 400, 800, 1600 (later ghosts cap at 1600),
  reset when the power timer ends or a new power pellet is eaten.
- Fruit values: Cherry 100, Strawberry 300, Orange 500, Apple 700, Melon 1000, Galaxian 2000,
  Bell 3000, Key 5000. Level mapping follows the classic progression; each level has two
  spawn opportunities at 70 and 170 dots eaten, with a 9-second lifetime. A second threshold
  replaces an active fruit timer.
- Extra life once at 10,000 points; Endless adds one every five cleared levels.
- Contact with Scatter, Chase or Exiting ghosts costs one life, starts a 1.9 s death pause,
  then respawns actors while keeping collected pellets and score. Frightened ghosts are eaten;
  Home, Respawning and Eaten ghosts never hurt Pac-Man.
- Clearing all pellets increments the level-clear counter, shows the level-complete overlay
  with level score, and automatically starts the next level after the transition with fresh
  pellets and updated level timings.

## UI, audio and presentation

- Main menu: Play (Classic Arcade), Game Modes, High Scores, Instructions, Settings, Exit.
- Mode select, Ghost Challenge select, Custom Maze setup with live maze preview, High Scores
  (statistics, top-10 leaderboard, recent runs), Instructions (controls, scoring, ghost
  personalities, modes) and Settings (music/SFX enable, independent volumes, WASD alternative
  controls, ghost-state panel toggle, restore defaults).
- In-game top bar: logo/title, score, high score, level, mode chip, Pause button.
- Left HUD: score, high score, lives icons, level/mode, pellets left, current fruit and
  active timer, frightened-mode timer bar, Scatter/Chase phase and countdown, ghosts eaten,
  fruits, best chain, run time, control hints.
- Right HUD: Ghost Team panel with active state per ghost, personality summaries, Elroy
  indicator, fruit progress and thresholds, dots-eaten progress bar, status/timer and session
  totals.
- Overlays: READY!, pause (Resume, Restart, Main Menu, controls), level-complete transition
  with level score and progress bar, level victory data, and Game Over/Challenge result with
  final score, high score/new record, level, ghosts, fruit, chain, time and Play Again/Menu.
- Animations: Pac-Man mouth frames synchronized to distance traveled, death frame sequence,
  ghost body/eye pulse frames, frightened blinking, power-pellet pulsing, fruit pulse,
  floating score numbers, burst particles and screen flash. They never mutate game logic.
- Audio: 11 original synthesized SFX (two alternating chomp sounds, power pellet, ghost eaten,
  fruit, death, extra life, level start, level complete, game over, UI button) and two
  original looping music tracks (menu and gameplay). Music and effects can be toggled and
  volume-adjusted independently.
- Sprites: 16 directional Pac-Man frames (4 directions x 4 mouth frames), 8 death frames,
  32 colored ghost frames (4 ghosts x 4 directions x 2 body frames), 2 frightened frames,
  2 frightened-blink frames, 4 eye-direction frames, 2 pellet sprites, 8 fruit sprites, logo
  and background. Total generated assets: 89.

## Persistence and statistics

Versioned UTF-8 text save (`pacman_maze_master_v1.sav`, no BOM) stores:

- Settings: music enabled, effects enabled, both volumes, WASD alternative controls and
  ghost-state panel visibility.
- Statistics: high score, games played, games completed (challenge wins), highest level
  reached, total levels cleared, total ghosts eaten, fruits collected, pellets collected,
  longest single-activation ghost chain and total play time.
- Top-10 leaderboard sorted by score (newest first on ties) and last-30 run history.
- Each finished run is recorded once through `PacManGame.StatsRecorded`, preventing double
  counting. Manual restart/menu during play records the abandoned run before resetting.

Loading validates the header, integer ranges, Base64 fields, record counts; corrupt,
truncated or unknown-record files return clean defaults with an error message.

## Tests

`Alis.Sample.PacMan.Test` contains 27 xUnit tests covering the 20 mandatory validation areas
and additional AI/navigation checks:

- Maze data: variants, 246 pellets/4 power pellets, cell types, connections, reachable
  pellets, tunnel wrapping, ghost-house door access, variant openings.
- Pac-Man: no wall crossing, center alignment, buffered early turns, corridor reversal, tunnel
  wrapping both Pac-Man and ghosts.
- Pellets and scoring: collect once, 10 points, power pellet 50, frightened activation and
  expiry, ghost chain 200/400/800/1600, eyes return through Respawning to Scatter/Chase.
- Ghost AI: Blinky/Pinky/Inky/Clyde target formulas, Up overflow, Clyde threshold, distinct
  targets, classic Up/Left/Down/Right tie order, frightened fleeing, BFS exit/house paths.
- Ghost state flow: staged house release, Exiting state, Scatter->Chase->Scatter reversals.
- Collision radius, near-miss safety, harmless ghost states, lives loss/respawn/Game Over.
- Level clear transition, pellet reset and level advance; Time Attack countdown/bonus/timeout.
- Pause freezes actors, score, timer and elapsed time; extra life awarded once; fruit spawn,
  expiration, collection and the full 8-fruit value/level table; Custom Maze settings.
- Ghost Challenge First Feast, Double Trouble, Blinky's Gauntlet survival and fail-on-death,
  Maze Sweep win and timeout fail.
- Restart clears all transient state; frame-rate independence (30 vs 60 FPS); large delta
  clamp; persistence/statistics/leaderboard/history round-trip, corruption rejection and
  embedded asset pack integrity on both `net8.0` and `net10.0`.
