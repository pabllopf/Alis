# Breakout Ultimate Arcade Edition Implementation Notes

`BREAKOUT ULTIMATE ARCADE EDITION` is a complete 2D arcade sample under
`2_Application/Alis/samples/Breakout/`. The source project is `Alis.Sample.Breakout.csproj`, the
test project is `Alis.Sample.Breakout.Test.csproj`, and both are registered in `alis.slnx` under the
`Breakout` folder. It uses ALIS `ImmediateModeGame`, `UiBatch`, `UiWidgets`, `AudioSource`/`PlaySound`,
the shared language translator and the embedded ALIS asset pack at a 1280x720 logical resolution
with proportional viewport scaling.

## Architecture

- `Core/BreakoutTypes.cs` - mode/screen/block/power-up/obstacle enums and models for balls, paddle,
  blocks, obstacles, particles, floating texts, levels, challenges, settings, records and run
  snapshots.
- `Core/BreakoutGame.cs` - main simulation state, screen flow, modes, scoring/combo multipliers,
  level transitions, power-up timers and stacking rules, puzzle/continue snapshots, records and
  persistence integration.
- `Core/BreakoutGame.Play.cs` - fixed-step ball movement with substeps, wall/ceiling/paddle/shield
  collision, block penetration correction, fireball piercing, block damage/destruction chains,
  explosive/electric effects, power-up drops and collection, laser projectiles and obstacle
  collision resolution.
- `Physics/BallPhysics.cs` - circle/rectangle collision, penetration normals, velocity reflection,
  speed clamping and minimum-vertical-speed enforcement.
- `Levels/LevelDefinitions.cs` - 30 authored levels built from 10 distinct formation builders
  (rectangular wall, pyramid, staircase, diamond, cross, spiral, zigzag, armoured wall, symmetrical,
  irregular), unique palettes/background styles, difficulty/speed progression, obstacle schedules,
  power-up availability, generated waves for Survival/Endless/Time Attack, and 10 challenge rulesets.
- `Gameplay/PowerUpSystem.cs` - catalog, durations, maximum stack duration, colors/icons and rules
  for Expand, Shrink, Multiball, Slow, Fast, Fireball, Laser, Extra Life, Magnet, Shield and Bonus.
- `Effects/EffectsSystem.cs` - brick shard bursts, sparks, explosions, trails and floating text
  lifetime handling.
- `Persistence/BreakoutSaveSystem.cs` - versioned text persistence for music/SFX volumes, paddle
  and mouse settings, accessibility toggles, records, challenge scores/completions and full
  continue-run snapshots (block states, effects, scorer, lives and level metadata) with validation
  and corrupt/truncated file rejection.
- `Director/BreakoutDirector*.cs` - menu, mode select, 30-level selector, challenge selector,
  records, options, pause/victory/game-over overlays, live playfield/HUD rendering, keyboard and
  mouse paddle control, music/SFX routing, particle/trail visuals and F8 language toggle.

## Gameplay systems

- **Paddle**: configurable speed/acceleration/deceleration, keyboard arrows/WASD, optional
  smooth mouse control with sensitivity setting, clamped to the playfield, bounce animation and
  paddle-position-dependent return angles (max 60 degrees with a guaranteed vertical component).
- **Ball physics**: fixed 120 Hz simulation step independent of render FPS, movement split into
  sub-steps to prevent tunneling at high speed, minimum/maximum speed caps, penetration correction,
  minimum vertical velocity, wall/top/paddle/block/obstacle reflection and a temporary bottom shield.
- **Blocks**: Basic, Resistant, Armored, Explosive (area damage chain), Indestructible, Bonus,
  Power-Up (drops capsules), Regenerative (restores health over time), Electric (chains to nearby
  blocks) and Multicolor (cycles visual phases); damage flashes, cracks, pips, particles and score.
- **Power-ups**: real gameplay effects with timing, refresh/extend-to-cap on duplicate pickup,
  incompatible pair cancellation (Expand/Shrink, Slow/Fast), multiball cap, extra life cap, magnet
  capture, shield barrier, fireball piercing and paddle laser firing (F/Up/click).
- **Obstacles**: moving barriers, internal walls, rotating arms (oriented collision), sliding
  blocks, bouncing bumper fields, linked portals with cooldown, temporary timed barriers and speed
  zones.
- **Modes**: Classic (30-level campaign, 3 lives), Time Attack (120s timer, wave clears add time),
  Survival (timed generated wave arrivals), Hardcore (1 life, faster balls, x2 score, limited
  power-ups), Endless (procedural wave progression) and Challenge Mode (10 objective rulesets:
  no-life-loss, time limits, score targets and launch limits).
- **Score/records**: combo multiplier up to x5, floating score text, high score, best level,
  play time, blocks destroyed, wins/losses, max combo, runs played and challenge records persisted
  locally; full continue run saved on start/pause/menu return.
- **UI/audio**: main menu, mode select, level select, challenge select, records, options, HUD,
  pause, victory and game-over screens; original synthesized arcade music loop and 14 SFX cues
  with independent music/SFX volume controls; 44 procedural art/audio assets generated by
  `docs/scripts/macos/generate_breakout_assets.py`.

## Controls

- Left/Right arrows or A/D: move paddle.
- Mouse: optional paddle control when moved inside the playfield (toggle in Options).
- Space: launch stuck balls. F or Up arrow (or left click in playfield): fire lasers when active.
- Escape: pause/resume or back. F5: quick save. F8: English/Español/Français. F11: fullscreen.

## Tests

`Alis.Sample.Breakout.Test` contains 21 xUnit tests covering paddle movement/clamping, launch and
angled paddle rebounds, wall/ceiling/shield bounces, high-speed non-tunneling, penetration
correction, minimum vertical speed, life loss/game over, magnet/multiball, all power-up timers and
effects, all block types and chains, combo multipliers/reset, all 30 levels and 10 formations,
generated waves, all obstacle types, Classic campaign flow, all six modes, challenge conditions and
persistence, records/settings/continue round-trip and corrupt files, frame-rate-independent fixed
step updates, localization parity and embedded asset integrity on both `net8.0` and `net10.0`.
