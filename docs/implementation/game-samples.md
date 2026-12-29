# Playable Game Samples

Every game sample under `2_Application/Alis/samples` is now playable, uses its existing art/audio assets
(or newly generated generic assets where an existing sample lacked them), includes a main menu, pause
overlay and restart/game-over flow, and has a dedicated xUnit test project.

All samples share the same layout: the game project, source files, `Assets` and optional `Docs`
live under `2_Application/Alis/samples/<sample>/src/`, while the test project and tests live under
`2_Application/Alis/samples/<sample>/test/`. In `alis.slnx`, each sample is grouped in its own
solution folder with both projects underneath it.

The automotive workshop simulator is documented in depth in
[Mechanic Empire implementation notes](mechanic-empire.md), the electronics simulator in
[Circuit Master implementation notes](circuit-master.md), the arcade brick-breaker in
[Breakout Ultimate Arcade Edition notes](breakout.md), the chess game in
[Grandmaster Chess implementation notes](grandmaster-chess.md), the puzzle game in
[Minesweeper Evolution implementation notes](minesweeper-evolution.md), the arcade maze game in
[Pac-Man The Maze Master implementation notes](pacman-maze-master.md), the block-stacking arcade
game in [Tetris Block Master implementation notes](tetris-block-master.md) and the open-world
survival sample in [Project Z implementation notes](project-z.md), the physics puzzle platformer in
[Spherical implementation notes](spherical.md), the complete farming management game in
[Farming Simulator implementation notes](farming-simulator.md) and the complete 2D billiards
simulator in [Pool Legends implementation notes](pool-legends.md).

## Samples

| Sample | Test project | Mechanics and menus |
|---|---|---|
| `alis.sample.ancient.wars.sparta` | `Alis.Sample.Ancient.Wars.Sparta.Test` | Existing complete RTS sample; verified and included in the solution. |
| `alis.sample.beatemup` | `Alis.Sample.BeatEmUp.Test` | **NEON RAMPAGE** - complete 2D side-scrolling beat 'em up: Ryan, five zones (Downtown Streets, Underground Subway, Industrial District, Black Veil HQ, Rooftop Showdown), arena-locked waves, five enemy archetypes, three-phase boss The Executioner, combo chain with input buffer, heavy/uppercut/dash/jump attacks, block, blockable grabs, hitstop, screen shake, depth sorting, destructible/throwable props, pickups, HUD, title/story/character/options/pause/game-over/victory screens, five music loops, SFX, debug overlay and 42 tests. |
| `alis.sample.asteroid` | `Alis.Sample.Asteroid.Test` | Rotating/thrusting ship, wrapping arena, bullets, splitting asteroid waves, lives, score, pause and menus. Uses high-resolution `ship_fighter.bmp`, `asteroid_rock_*.bmp`, `bullet_plasma.bmp`, animated `fx_thrust_*`/`fx_explosion_*`/`fx_shield.bmp`/`fx_spark.bmp`, `star_*.bmp`, `bg_nebula.bmp`, `bg_planet.bmp`, music and SFX. |
| `Breakout` (`Alis.Sample.Breakout`) | `Alis.Sample.Breakout.Test` | **BREAKOUT ULTIMATE ARCADE EDITION** - complete 2D arcade brick-breaker: fixed-step sub-stepped ball physics with paddle-position angle control, 10 block types, 11 functional power-ups, 8 collidable obstacles, 30 designed levels across 10 formations, Classic / Time Attack / Survival / Hardcore / Endless / Challenge modes, 10 challenge rulesets, combo scoring, particles/trails/explosions, original arcade music/SFX, persistent records/settings/continue-run, EN/ES/FR tables, procedural art/audio and 21 tests. |
| `alis.sample.city.builder` | `Alis.Sample.CityBuilder.Test` | **METROPOLIS - CITY ARCHITECT** - complete 2D isometric city builder: deterministic configurable 12-96 map with 64x32 tiles, camera pan/zoom/clamp, zoning and private auto-growth, 45 buildings across residential/commercial/industrial/services/decoration, four road types with all 16 connection masks, sidewalks and variants, timed three-level upgrades, demolition refunds, electricity and water networks with pumps/towers/pipes/treatment, traffic routing/congestion and public transport, aggregate citizens with needs/health/education/happiness/employment plus visual agents, independent taxes and hourly budget with debt, education/health/security/fire/parks services, pollution heatmaps and absorption, day/night/lighting/weather, twelve events, eight goals, statistics graphs, nine information layers, versioned plain-text save/load/autosave slots, F3 debug overlay, ALIS ImmediateModeGame/UiBatch/particles/audio and 36 tests. |
| `Circuit_Master` (`Alis.Sample.CircuitMaster`) | `Alis.Sample.CircuitMaster.Test` | **CIRCUIT MASTER** - advanced electronics and automation simulator: reusable event-driven digital engine (LOW/HIGH/UNKNOWN/HIGH-Z, propagation delays, conflict/bus resolution, combinational cycle and oscillation detection), full schematic editor (grid, camera zoom/pan, placement, multi-select, rotation, multi-segment wires, undo/redo, clipboard, grouping, labels), 66-component library (gates, inputs/clocks, LEDs/displays, combinational, flip-flops, counters/registers, memory, buses, timers/controllers, automation sensors/motor), multimeter, logic analyzer, oscilloscope, signal generator, 10 examples, 26 behavioral challenges across 5 levels, interactive tutorials, hierarchical reusable subcircuits, validated plain-text save/load and progress persistence, EN/ES/FR tables, procedural PCB/component art/audio and 35 tests. |
| `Grandmaster_Chess` (`Alis.Sample.GrandmasterChess`) | `Alis.Sample.GrandmasterChess.Test` | **GRANDMASTER CHESS** - complete 2D chess game: official-rules engine validated by perft (castling, en passant, four promotions, check/checkmate/stalemate, 50/75-move rules, threefold/fivefold repetition, insufficient material, claims vs automatic draws), SAN/FEN/PGN, six visual themes, 12 piece sprites, click and drag-and-drop board, legal/capture/last-move/check indicators, smooth animations, Player vs AI with six real difficulty profiles, local multiplayer, free play, analysis with evaluation bar/candidate moves/move classification, engine estimate labels, 13 puzzles across all 12 categories, 6 interactive training lessons, 10-opening library, position editor, Bullet/Blitz/Rapid/Classical/custom real-time clocks, saved games, import/export, EN/ES/FR tables, 46 procedural assets and 43 tests including standard perft positions. |
| `alis.sample.dino` | `Alis.Sample.Dino.Test` | Endless runner with jump, duck, scrolling cacti/birds, increasing speed, score and menus. Uses animated `dino_run_*`/`dino_jump`/`dino_hit`/`dino_duck_*` sprites, `cactus_*`, animated `bird_*`, `cloud_*`, `sun.bmp`, `ground_tile.bmp`, `bg_desert.bmp`, `fx_dust.bmp`, `app.bmp` and soundtrack. |
| `alis.sample.egg` | `Alis.Sample.Egg.Test` | Egg cooking challenge: choose Classic, Double Yolk, Duck or Quail eggs, align and crack the egg, move the pan on/off the burner to hit each egg's perfect doneness window, collect counter ingredients with the pan, chain perfect streaks, satisfy rotating chef orders (Golden, Rush and Harvest), score by quality plus bonuses, meet increasing round goals and beat the session record with three lives. Uses crisp integer-scaled bitmap typography, new `Sprites/` kitchen, egg, pan, flame, plate, heart, ingredient and FX art with legacy `Assets/Player` fallbacks and audio. |
| `alis.sample.empty` | `Alis.Sample.Empty.Test` | Minimal base sample with only a `Start` / `Exit` menu. `Start` opens a read-only system health check (ECS/Scene, Graphics, Immediate UI, Input, Audio, Physics, Time, Network, Assets) and does nothing else; `Exit` closes the sample. Uses `app.bmp` for the asset check. |
| `alis.sample.flappy.bird` | `Alis.Sample.Flappy.Bird.Test` | Gravity/flap physics, scrolling pipes, scoring, collisions, pause and menus. Uses the original bird, pipe, background, message/game-over art and audio; `F11` / `F` toggles native fullscreen. |
| `alis.sample.inefable` | `Alis.Sample.Inefable.Test` | Top-down dungeon wave shooter with movement, aim-aware projectiles, sub-stepped obstacle collision, dash with invulnerability, hold-to-fire, combo scoring, overcharge triple shot, Blob/Skeleton/Witch waves, final Warden boss with radial bursts, enemy projectiles, coins/hearts/powerups, animated HUD, wave banners, menus and 13 tests. Uses dungeon tiles, characters, projectiles, UI art and sounds. |
| `alis.sample.infernal.protocol` | `Alis.Sample.InfernalProtocol.Test` | **INFERNAL PROTOCOL** - complete 2.5D billboard first-person shooter: 1280x720 logical canvas, textured DDA raycasting with fisheye correction, perspective floor/ceiling texture bands, depth-sorted billboard renderer with per-column wall occlusion, eight-orientation multi-state enemy sprites, three-phase bosses, eight original weapons with two mods each plus chainsaw and flamethrower, projectiles/explosions/particles/dynamic lighting, glory kills, health/armor/ammo/fuel loop, eight-level campaign with locked arenas and extraction gates, full HUD/menus/settings/controls remapping, versioned checkpoints/slots/progress, ALIS audio mixer and 30 tests. |
| `alis.sample.king.platform` | `Alis.Sample.King.Platform.Test` | Three-level side-scrolling platformer (`Green Meadows`, `Sunset Ruins`, `Castle Rooftops`) with moving platforms, animated collectible coins, Walker/Flyer/Spiker enemies, stomping, lives, level-complete flow, final victory, HUD coin/level counters and `F11`/`F` fullscreen. Uses original king/slime art plus new coins, bats, spikers, goal flag, themed tiles and backgrounds. |
| `Mechanic_Empire` (`Alis.Sample.MechanicEmpire`) | `Alis.Sample.MechanicEmpire.Test` | **MECHANIC EMPIRE** - complete 2D automotive workshop simulator: 12 original vehicle models across 8 categories, 71 independently simulated components with dependencies, hidden fault diagnosis using OBD/multimeter/battery/pressure/compression/thermal/coolant tools, battery terminal sequencing, disassembly/assembly with hold tasks and prerequisites, repair/replacement with unrepairable parts, fluids and leaks, tires/pressure/wear/balancing/alignment, 2D test-track driving physics, customers and work-order lifecycle, quotes/invoices/ledger/stock/suppliers, 10 workshop upgrades/expanded zones, 13 performance/cosmetic mods, paint finishes/vinyl/rims, employees, classic restoration, events, reputation, plain-text save/load, EN/ES/FR localization, original procedural art/audio and 14 tests. |
| `Minesweeper` (`Alis.Sample.Minesweeper`) | `Alis.Sample.Minesweeper.Test` | **MINESWEEPER EVOLUTION** - complete 2D Minesweeper: deterministic mine generator with deferred safe first click and neighborhood protection, eight-neighbor adjacency, iterative zero-flood expansion, flags and optional question marks, chord/double-click opening, independent logical solver (single clues, subset comparison, small combinations), bounded no-guess generator with honest proofs, safe hints and uncertainty indicator, Classic / Time Attack / Survival / Hardcore / Daily Challenge / Custom modes, five predefined difficulties, six visual themes, cell/zoom/pan view, mouse and full keyboard controls, animations/particles, 11 original SFX with optional music, accessibility options, per-mode/difficulty statistics, local leaderboard, history, daily records, ten real achievements, validated persistence and continue-run, EN/ES/FR tables, 68 procedural assets and 44 tests. |
| `PacMan` (`Alis.Sample.PacMan`) | `Alis.Sample.PacMan.Test` | **PAC-MAN THE MAZE MASTER** - complete 2D arcade Pac-Man: data-driven 28x30 classic maze with 246 pellets, 4 power pellets, ghost house, door, wrapping side tunnels and two variant layouts; fixed-step 120 Hz center-aligned movement with buffered turns and reversals; Blinky, Pinky (4-ahead + Up overflow), Inky (Blinky vector) and Clyde (8-tile threshold) personalities; shared Scatter/Chase schedule with reversals; frightened mode with level timer, blinking and 200/400/800/1600 ghost chain; EATEN eyes BFS return and respawn; fruit at 70/170 dots with all 8 classic values; lives, death animation, extra life at 10,000, level transitions, tunnel slowdown and Blinky Elroy speed; Classic Arcade, Endless, Time Attack, 5 Ghost Challenges and Custom Maze modes; full arcade HUD, side panels, pause, level-complete, Game Over and Challenge result overlays; persistent statistics, top-10 leaderboard, history and settings; original sprites, backgrounds and 13 synthesized audio tracks; 89 procedural assets and 27 tests. |
| `Project_Z` (`Alis.Sample.ProjectZ`) | `Alis.Sample.ProjectZ.Test` | **PROJECT Z - OPEN WORLD ZOMBIE SURVIVAL SIMULATOR** - complete 2D systemic survival-horror sample: seeded 128x128 city with 15 districts, 8x8 streaming chunks, enterable buildings with rooms, doors, windows and reachable loot containers; survival needs, temperature, fitness, localized body-part injuries, bleeding, bandages, splints, sutures, wound infection and incubating terminal zombie infection; weight-limited inventory, equipment, bag capacity, containers and ground loot; data-driven items, crafting/disassembly with tools/skills/failure, cooking/boiling/purifying, spoilage and food poisoning; real construction of walls, floors, doors, windows, layered barricades, fences, storage crates, beds, generators, spike traps and rain collectors with dismantling and furniture pushing; six zombie archetypes with twelve-state AI, vision cones, line of sight, light/stealth, hearing masked by walls and weather, memory/search, horde sharing, separation, barricades and A* navigation; melee/firearms with localized damage, crippling, execution, durability, magazines and noise; six types of drivable vehicles with fuel, battery, tyres, collisions, ramming, hotwiring, repair and cargo; autonomous survivors with trust, morale, gifts, community, orders and hostile camps; eleven world events, radio broadcasts, weather forecasts, walkie-talkie contact, utility failures, generators, farming, foraging and fishing; day/night and weather rendering; full ImmediateModeGame director with main menu, character creation (12 professions, 10 traits, modes, seed/rules), save slots, settings, HUD, inventory/container, health/treatment, crafting, cooking, build, map, radio, survivors, vehicle, pause and death/new-character panels; versioned plain-text saves, validation, autosave, permadeath and settings persistence; 98 original procedural image/audio assets and 51 tests. |
| `Tetris` (`Alis.Sample.Tetris`) | `Alis.Sample.Tetris.Test` | **TETRIS BLOCK MASTER** - complete 2D arcade Tetris: pure 10x20 board matrix (two hidden spawn rows) with central collision validation; all seven SRS tetrominoes in four rotation states, full official JLSTZ and I wall-kick tables, O symmetry, optional Simple rotation rule, no 180-degree shortcut and invalid-rotation cancellation; deterministic 7-bag generator with preview queue; HOLD with one-use-per-piece rule; DAS/ARR configurable horizontal repeat with wall blocking; level-based gravity curve, soft drop scoring per cell, hard drop, lock delay with reset cap; multi-line clearing, TETRIS detection, T-Spin Mini/Full detection using last rotation, corners and the 5th-kick promotion, Modern and Classic scoring, combos, back-to-back, Perfect Clear bonus; Classic Marathon, Sprint 40 Lines, Ultra (120 s), Survival, Master and Custom modes plus six verifiable challenges; live Ghost piece with opacity, next previews, HUD, pause overlay with quick settings, animated banners, particle bursts, floating scores, drop trails, screen shake; six visual themes, three block styles, three backgrounds, per-piece color overrides, key rebinding; 9 real achievements, per-mode statistics with line/piece percentages, local top-10-per-mode records, run history, validated settings/records/achievements/challenge persistence; 21 original assets (logo, 3 backgrounds, 15 synthesized SFX, 2 music loops) and 54 tests. |
| `alis.sample.pong` | `Alis.Sample.Pong.Test` | Two-player and CPU Pong with movable paddles, ball physics, scoring to five, pause and menus. Uses `app.bmp` and soundtrack. |
| `alis.sample.rogue` | `Alis.Sample.Rogue.Test` | Complete roguelike: procedural rooms and corridors across four themed floors, four themed tile sets, relic blooms, supply chests, loot drops, seven enemy archetypes with a final boss (Goblin, Skeleton, Cultist, Brute, Giant Rat, Wraith and Ashen Warden), melee attacks, three active abilities, healing potions, level-up upgrades, equipment slots with rarity tiers, backpack inventory, original hero/enemy/prop animation sheets, per-floor ambience and enemy voices, and English/Spanish/French menus. |
| `alis.sample.rope.physics` | `Alis.Sample.RopePhysics.Test` | **ROPEBOUND - PHYSICS ADVENTURE** - complete 2D physics puzzle platformer: custom fixed-step Verlet/PBD physics engine with dynamic ropes (fixed, hanging, free, elastic, rigid, moving-anchor, attached-object, multi-anchor), distance/pin/spring/angular/rigid/grip/pulley constraints, rope/world/body/rope-rope collisions, grab/swing/climb/release inertia, pendulums, pulleys, suspended bridges, pressure plates/gates/breakable barriers, eight puzzle campaign levels, Physics Lab sandbox with seven tools and live parameters, twelve toggleable debug layers, camera, progress saves, ALIS particles/audio/UI and 47 tests. |
| `alis.sample.ruinsoftartarus` | `Alis.Sample.RuinsOfTartarus.Test` | Dungeon-crawler action game: five themed dungeons generated with the ALIS procedural dungeon extension, room-locked enemy rounds, a discoverable exit portal, melee combo/ranged bolt/dash/whirlwind abilities, five enemy archetypes including a three-phase boss, destructible props, pickups, ALIS particle effects, an F1 input guide/asset codex, an F3 debug overlay and 37 tests. Catalogues and uses all 232 embedded sprites/tiles/UI glyphs and 16 sounds across gameplay, menus and the codex overlay. |
| `alis.sample.snake` | `Alis.Sample.Snake.Test` | Grid Snake with queued direction changes, food growth, wall collision, speed progression, pause and menus. Uses `app.bmp` and soundtrack. |
| `alis.sample.space.simulator` | `Alis.Sample.Space.Simulator.Test` | **PLANETARY SYSTEM SIMULATOR** - interactive simulator of Earth's solar system: eight real planets plus Sun and Moon on Keplerian elliptical orbits, editable star/planet/moon properties, add/remove planets, time controls, compressed/true distance views, live derived telemetry, help field guide, generated planetary sprites/SFX and 16 tests. |
| `Spherical` (`Alis.Sample.Spherical`) | `Alis.Sample.Spherical.Test` | **SPHERICAL - THE PHYSICS PUZZLE ADVENTURE** - complete 2D physics puzzle platformer: custom fixed-step sphere/OBB physics engine (gravity zones, materials, friction, restitution, rolling resistance, ropes, substeps, contact events, deterministic frame-rate-independent simulation); seven functionally distinct spheres (Normal, Heavy, Bouncy, Ice, Magnetic, Fire, Energy); 50 hand-authored levels across Green Valley, Industrial Complex, Frozen Domain, Magnetic Lab and Gravity Core; interactive mechanisms including pressure plates, levers, sensors, timers, wired circuits, doors, moving/rotating/seesaw/disappearing/breakable platforms, pistons, hydraulics, springs, launchers, fans, magnets, conveyors, pulleys and gears; pushable crates/barrels/weights/boulders/metal boxes/frozen blocks/secondary spheres; 10 hazards including spikes, saws, lasers, crushers, electric zones, fire, water, crush zones and falling blocks; collectibles, hidden keys, golden spheres, secret chambers and checkpoints; Campaign, Time Attack, Perfect Run, 10 Challenge Mode trials, live Sandbox and a full 34-tool Level Editor with save/load/validation/playtest; stars, records, 15 achievements, statistics, settings and versioned saves; full ImmediateModeGame UI (menus, worlds, level select, challenges, HUD, pause, results, settings, controls, credits, textured renderer, particles, camera, material-specific rolling audio and per-world music); 75 original procedural assets and 23 tests. |
| `Pool_Legends` (`Alis.Sample.PoolLegends`) | `Alis.Sample.PoolLegends.Test` | **POOL LEGENDS - ULTIMATE BILLIARDS SIMULATOR** - complete 2D top-down billiards game: independent fixed-step physics engine with substepped continuous collision safety, rolling/sliding friction, angular motion, ball-to-ball impulse resolution, cushion geometry and restitution, six-pocket capture with drop animation, top/back spin, side english, masse curve and configurable table geometry; dedicated rules engines for 8-ball, simplified 8-ball, 9-ball, quick 9-ball, 10-ball with optional called shots, straight pool with 14-ball/full re-racks, one pocket, cutthroat and free practice; four-level AI using the same physics and rules with direct pot, bank and safety candidate simulation, position planning and execution error; first-collision, bank, pocket and full secondary-simulation trajectory prediction with five aim-help modes; 14 guided training exercises and 6 challenges with scoring and attempts; career ladder of 8 stages; configurable 4/8-player tournament brackets; local multiplayer; scenario editor with presets, visual ball editing and save/load; full statistics, achievements, career/tournament progression and profile persistence; visual customization for 5 tables, 3 ball sets, 4 cues and 3 interface themes; 76 original procedural sprites, textures and synthesized audio files; 15 screens plus pause/result overlays and 51 tests. |
| `Farming_Simulator` (`Alis.Sample.FarmingSimulator`) | `Alis.Sample.FarmingSimulator.Test` | **FARMING SIMULATOR - ULTIMATE FARMING EMPIRE** - complete 2D top-down farming, management and lifecycle game: 15 crops with full growth stages, soil nutrients, moisture, weeds, pests, disease, spraying, irrigation, rotation and over-fertilization; 6 livestock species with housing capacity, feeding, water, health, happiness, cleanliness, breeding, gestation and daily products; 5 tractor classes, 5 harvesters, delivery truck, 19+ implements with power compatibility, loading, real field work, fuel, component wear and maintenance; 9 production chains consuming stored goods; dynamic market with 7 buyer types, supply contracts, missions, loans, taxes, daily upkeep and asset value; 6 game modes (Career, Sandbox, 6 Challenges, Realistic, Custom); buildable 23-type buildings including storage, cold chain, housing and factories; 7 worker roles with hiring, salaries, job assignment and automation; full ImmediateModeGame UI with main menu, new game, 3 save slots, settings, credits, five views (Farm, Field, Vehicle, Animal, Management), market, vehicle shop, animals, production, workers, contracts, build mode, statistics, HUD, pause/results overlays, procedurally rendered map and synthesized audio; 187 original procedural assets and 28 tests. |
| `alis.sample.splitcamera` | `Alis.Sample.SplitCamera.Test` | **SPLIT CAMERA - SHARED GARDEN** - two-player split-screen shared arena: independent 640x720 cameras, both heroes always drawn with distinct 4-direction animations and visible to each other, edge teammate markers, minimap, dash, 3-hit sword combo, arcane bolts, stars/hearts, downed/revive flow, shared Slime/Bat/Eye/Garden Warden boss waves, clipped tiled arena, HUD/banners/help/result screens, 52 sprites, 11 audio clips and 17 tests. |
| `alis.sample.survival` | `Alis.Sample.Survival.Test` | **WILDERNESS - THE LAST SURVIVOR** - complete 2D survival sandbox: 192x192 seeded procedural island with five biomes (Green Forest, Sandy Beach, Rocky Mountains, Dark Swamp, Ancient Ruins), 16x16 streaming chunks, resource gathering with tools/durability/repair, hunger/thirst/health/energy/temperature and poison, 24-slot inventory with 8-slot hotbar, 31 recipes with crafting/smelting/cooking and four progression tiers, ten buildable structures including chests/doors/beds/furnaces/spike traps, wildlife and five hostile AI archetypes with line-of-sight and bounded A* navigation, day/night cycle, dynamic weather and lighting, cooking, save/load plus autosave, HUD/minimap/panels, F3 debug overlay, ALIS particle effects, mixer-driven audio, native-resolution pixel-art sprites and 28 tests. |
| `alis.sample.tower.defense` | `Alis.Sample.TowerDefense.Test` | **LAST BASTION** - complete 2D strategy tower defense: 32x13 terrain grid with buildable plots and bridges, weighted A* pathfinding for two enemy gates, five tower archetypes (Archer, Cannon, Magic, Ice, Lightning) with three upgrade levels, four targeting priorities, seven enemy types including flying bats, dark mages and a boss, ten progressive waves with preparation phases, gold economy, build previews with route-blocking validation, fortress health, particle effects, medieval pixel-art assets, ALIS AudioEngine mixer, F3 debug overlay and 29 tests. |

## Asteroids sample visual presentation

- `Assets/Sprites/` contains 21 added 32-bit alpha BMP sprites: a detailed fighter, four shaded
  asteroid variants, a plasma bullet, animated thruster and explosion frames, an energy shield,
  glow particles, three star sprites, a nebula backdrop and a ringed planet.
- `AsteroidDirector` draws a layered space backdrop, parallax-style twinkling stars, a menu hero
  ship with shield and thruster, HUD panels with ship life icons, rotating shaded asteroids,
  directional plasma bullets, dynamic thruster flames/trails, muzzle flashes, shield bubbles and
  explosion bursts driven by deterministic gameplay events.
- `AsteroidGame` exposes `LastEventX`, `LastEventY` and `LastEventSize` so the visual director can
  place impact effects without coupling game logic to rendering.

## Dino sample visual presentation

- `Assets/Sprites/` contains 20 new 32-bit alpha BMP sprites: a four-frame running dinosaur,
  jump and game-over poses, a two-frame duck animation, three cactus clusters, two wing-flap
  bird frames, clouds, sun, a seamless ground tile, a desert backdrop, a dust particle and a
  white overlay pixel sprite for pause/game-over dimming.
- `DinoDirector` aligns the dinosaur, cacti and birds to the ground line at `GroundY`, uses
  sprite animation timing for running, jumping, ducking and birds, adds drifting parallax clouds,
  a rotating sun, scrolling detailed ground tiles, dust bursts on jumps/landings/steps and a
  sprite-driven menu hero scene.
- The new sprite assets replace the previous stretched `app.bmp` dinosaur and rectangle-only
  obstacles in gameplay rendering while keeping the deterministic `DinoGame` simulation intact.

## Egg sample cooking design

- `EggGame` models the full cooking loop: `Menu -> ChoosingEgg -> Cracking -> Cooking ->
  RoundResult -> ChoosingEgg/GameOver`. Each round starts with egg type selection, current points
  goal and an active chef order.
- `EggTypeInfo` defines four cookable eggs with distinct base points, heat multipliers, perfect
  doneness windows and burn thresholds: Classic (`100`), Double Yolk (`150`), Duck (`130`) and
  Quail (`170`).
- The cracking stage requires the pan to be aligned beneath the hovering whole egg. Once cracked,
  the pan follows the mouse (or WASD/arrows) and only gains heat near the central burner; moving
  the pan off the heat stops doneness so the player can stop inside the perfect window.
- Serving evaluates `Raw`, `Undercooked`, `Perfect`, `Overcooked` or `Burnt`. Perfect eggs earn
  their base points plus a closeness bonus, partial doneness earns reduced points, and burnt eggs
  auto-fail. Reaching the round goal advances to the next round; failing costs one of three lives
  and retries the round until game over.
- Fun systems added on top of the cooking loop:
  - **Chef orders:** rounds rotate through `Chef's Choice`, `Golden Order` (perfect eggs pay
    +50%), `Rush Order` (16-second countdown and perfect time bonus; timeout burns the egg) and
    `Harvest Special` (collected ingredients are worth double).
  - **Collectible ingredients:** salt, pepper, chili and herb sprites spawn around the counter
    every few seconds; moving the pan over one collects it for bonus points at serve and grants a
    sparkle burst. Ingredients expire if left too long.
  - **Perfect streaks and grades:** consecutive perfect eggs build a streak (`+15` per streak
    beyond the first), raising the served grade from `A` to `A+`/`S`; bad eggs reset the streak.
  - **Richer HUD and results:** HUD shows streak, ingredients, countdown timer and order status;
    result screens show base points, bonus breakdown, grade, best streak and collected ingredients.
- Typography fixes: `BitmapFont` uses a clear 8 px monospace advance with added bullet, dash,
  ellipsis, multiplication, heart, star, check and diamond glyphs; `UiRenderer` snaps text origins
  to whole pixels, uses a subtle 1–2 px shadow at 35% alpha, and menu labels render at 2x crisp
  scale. `EggDirector` uses integer text scales with shadows disabled on light kitchen
  backgrounds so headings, cards, HUD counters and hints stay sharp and legible.
- `EggDirector` renders the `Assets/Sprites/` set: tiled kitchen backdrop, cast-iron burner,
  animated gas flames, top-down pan, four raw shell types, five cooking stages for every egg type
  (raw, undercooked, perfect, overcooked, burnt), plate, hearts, stars, ingredient sprites,
  steam, smoke, sparkle and shell particles, plus an animated doneness meter and HUD.
- Existing `Assets/Player/*.bmp` and `Assets/Logo/app.bmp` artwork was reviewed and retained as
  fallback/reference art while the new 32-bit alpha sprites replace the previous stretched and
  placeholder rendering.

## Inefable sample expansion

- `InefableGame` runs a five-wave arena with solid columns and walls, sub-stepped
  axis-separated player/enemy collision, projectile blocking, dash with cooldown and brief
  invulnerability, hold-to-fire shooting, overcharge triple shot (potion pickup), combo scoring
  and kill tracking.
- Enemy archetypes: Blobs chase directly, Skeletons flank with a deterministic weave, Witches
  keep distance and fire aimed projectiles, and the final wave spawns a 24-health Warden boss
  that fires six-projectile radial bursts and drops guaranteed loot.
- `InefableDirector` loads the dungeon, character, enemy, item, UI and projectile assets; draws
  solid obstacles with column art, animated pickups, enemy shots, boss aura and health bars,
  damage flash, wave/boss banners, HUD gauges for dash/overcharge/combo and stat-rich
  pause/game-over/victory overlays. `X` dashes, holding Space auto-fires and `Esc` pauses.
- macOS icon stability: `MacNativePlatform.SetWindowIcon` now loads icons through the shared
  NSString helper and verifies the `NSImage` has at least one representation before calling
  `setApplicationIconImage:`, ignoring unsupported or zero-size images instead of letting AppKit
  throw `NSImageCacheException`. The Inefable project now points `ApplicationIcon` and its app
  bundle icon at `Assets/Icon/app.ico`, and `Assets/Icon/app.bmp` is stored as a standard 32-bit
  BI_RGB BMP readable by macOS AppKit as well as the engine image loader.

## Empty base sample

- `alis.sample.empty` is intentionally a minimal base/health-check sample, not a game.
- Its menu has exactly two actions: **Start** and **Exit**.
- **Start** switches to a read-only `SYSTEM CHECK` screen that reports the runtime context
  managers and asset loading status (`OK` / `FAILED`). It contains no player, obstacles,
  scoring, lives, pause flow, spawning or update simulation.
- **Exit** (or Escape) requests application shutdown. The only asset used is `app.bmp` to
  verify the embedded asset pack; the legacy soundtrack and font assets remain in the folder
  unreferenced for the health check.

## Sprite orientation and fullscreen notes

- `UiRenderer` now maps top-down decoded image rows to OpenGL texture coordinates correctly
  (`vTop = sourceY / height`, `vBottom = (sourceY + sourceHeight) / height`). This fixes the
  vertically mirrored sprites observed in Flappy Bird and keeps all immediate-mode sprite art
  upright across BMP/PNG assets.
- `FlappyDirector` handles `F11` and `F` to toggle fullscreen through
  `Context.GraphicManager.SetFullscreen(...)` and displays the current shortcut hint on screen.

## King Platform expansion

- `KingGame` is now a three-level platformer with `KingScreen.LevelComplete` between
  `Green Meadows` (grasslands), `Sunset Ruins` and `Castle Rooftops` (night castle). The final
  goal opens the existing `Victory` screen; `NextLevel()` preserves score/lives while reloading
  each level's platforms, coins and enemies.
- Added `KingPlatformMotion` (`Static`, `Horizontal`, `Vertical`) moving platforms with delta
  tracking and player carrying, plus `KingEnemyKind` (`Walker`, `Flyer`, `Spiker`) with distinct
  animations, patrol ranges, flight bobbing and point values.
- Expanded each level with 20+ animated coins, multiple platform routes, 6-13 enemies, safe
  respawn checkpoints on static platforms and per-level HUD counters (`COINS x/y`,
  `LEVEL n/3`, `SCORE`, `LIVES`).
- Added 21 new 32-bit alpha sprites under `Assets/Sprites/`: six coin animation frames, four bat
  frames, four spiker frames, three themed platform tiles, three level backgrounds and the royal
  goal flag. Existing king/slime sprites remain used for the player and walker enemies.

## Rogue sample expansion

- Owned art and audio: `docs/scripts/macos/generate_rogue_assets.py` deterministically generates
  a complete original pack under `src/Assets/sprites/` and new `src/Assets/audio/` cues:
  4x4 hero sheet (`Down/Left/Up/Right` walk cycles), unique 4x4 directional sheets for Goblin,
  Skeleton, Cultist, Brute, Giant Rat, Wraith and the Ashen Warden boss, four 48x48 themed
  tilesets (`cellar`, `flooded`, `ember`, `throne`, each with two floor and two wall variants),
  animated exit portal, relic bloom, brazier, gold, projectiles and slash sprites, chest
  open/closed sprites, potion/equipment drops, glow/shadow helpers, a new logo/app icon, footsteps,
  seven enemy voices, projectile cue and four looping floor ambience tracks. The old tilemap
  sprites remain in the pack for backwards compatibility but are no longer used as the primary
  presentation.
- `RogueGame` generates rooms and L-shaped corridors procedurally with a deterministic random
  source, spawning one hero, 4+floor relic blooms, 1-3 supply chests (each holding a generated
  equipment item plus gold), 6-14 enemies and a final-floor boss. Four themes change floor and
  wall tinting: `The Cellar`, `Flooded Halls`, `Ember Catacombs` and `Throne of Ash`.
- Enemy archetypes are `Goblin` (fast melee), `Skeleton` (sturdy melee), `Cultist` (keeps
  distance and fires shadow bolts), `Brute` (slow heavy hitter), `Giant Rat` (very fast weak
  pack swarmer), `Wraith` (floating ranged spectral caster) and the `Ashen Warden` boss
  (larger health pool and three-way projectile volleys). Every archetype has its own sprite
  sheet, drop profile and floor-weighted spawn table. Defeated enemies drop gold, potions and
  occasional equipment; the boss guarantees potions and an equipment drop.
- Progression systems: XP and hero levels trigger a `LevelUp` screen offering three distinct
  upgrades from a 12-entry catalog (`Vital Heart`, `Honed Edge`, `Iron Skin`, `Swift Boots`,
  `Deep Reservoir`, `Eagle Eye`, `Bloodthirst`, `Alchemist`, `Battle Focus`, `Arcane Fury`,
  `Gilded Luck`, `Wide Arc`). Upgrades modify max health/energy, attack, defense, speed, crit,
  lifesteal, potions, cooldowns, ability power, gold gain and ability area.
- Equipment: 12 base items across `Weapon`, `Armor` and `Trinket` slots are generated at
  `Common`, `Rare`, `Epic` or `Legendary` rarity with scaled stats, values and drop weights per
  floor. The `Inventory` screen lets the player equip backpack items, swap the previous slot item
  into the backpack, unequip slots and inspect current totals; a full 9-slot backpack salvages
  extra items into gold.
- Active abilities and consumables: `Q` Whirlwind (area strike), `R` Shadow Bolt (projectile) and
  `F` Blink (short dash with brief invulnerability) spend energy and respect cooldowns; `H`
  drinks healing potions. Space performs the basic directional attack, `E` opens nearby supply
  chests and `I`/`Tab` opens the inventory. `Esc` pauses, `L` cycles language and `F11` toggles
  fullscreen.
- Localization: `RogueLoc` uses the Alis translator extension with embedded `Assets/Data/strings-en.json`,
  `strings-es.json` and `strings-fr.json` tables (160 keys each). Menus, HUD, help, notifications,
  floors, enemies, items, rarities, abilities and upgrades are localized in English, Spanish and
  French, and menus rebuild immediately when switching language.
- `RogueDirector` renders the themed tile sheets, animated wall braziers with warm light pools,
  drifting floor motes, soft character shadows, directional hero/enemy sheets, animated
  projectiles and slash arcs, relic/portal/coin animations, chest states, enemy hit flashes,
  health bars, boss display, floating texts, a minimap sidebar with equipment/abilities/objective/
  boss status, level-up cards, an ornate inventory detail panel and localized menus/help/results.
  Footsteps, roving enemy voices and a per-floor ambience track (cellar, flooded halls, ember
  catacombs, throne of ash) make each map feel inhabited. `Alis.Sample.Rogue.Test` covers
  dungeon generation, movement, combat, abilities, energy regeneration, level-ups, equipment,
  chests, potions, drops, floor themes, boss guarding, inventory, all three localization tables,
  owned sprite/audio pack integrity and the two extra enemy archetypes on both `net8.0` and `net10.0`.

## Beat 'em up sample: NEON RAMPAGE

- `alis.sample.beatemup` is the official beat 'em up showcase. It is built exclusively on ALIS
  immediate-mode `ImmediateModeGame`/`UiBatch` rendering, ALIS math shapes (`RectangleF`,
  `CircleF`, `Vector2F`), the ALIS deterministic `ParticleSystem` for visuals and the ALIS
  `AudioEngine`/`AudioLibrary`/`AudioMixer` for audio. The sample lives under `src/` with
  `Alis.Sample.BeatEmUp.csproj`, tests under `test/` with `Alis.Sample.BeatEmUp.Test.csproj`
  and is registered in `alis.slnx` under `samples/BeatEmUp`.
- Presentation: original pixel-art 32-bit BMP sprite sheets generated for the sample. Ryan has
  dedicated sheets for all 19 clips (Idle, Walk, Run, Jump, Jump Attack, Light 1-3, Heavy,
  Uppercut, Dash, Dash Attack, Hurt, Knockback, Fall, Get Up, Block, Death, Victory); each sheet
  stores right-facing frames on the top row and mirrored left-facing frames on the bottom row,
  so facing changes never distort sprite dimensions. Street Thug, Runner, Bruiser and Grappler
  each have 11 sheets (idle/walk/light/heavy/grab/hurt/knockback/fall/get-up/block/dead) and
  The Executioner has 10 boss sheets. Six 640x360 pixel-art backgrounds cover the title screen
  and five zones; four destructible prop sprites, three pickup sprites and an icon complete the
  art set.
- Gameplay flow: Title -> animated Story intro -> Character Select (Ryan playable, two locked
  silhouettes) -> five zones with arena locks -> Level Complete between zones -> Victory after
  the rooftop boss. The title/options/pause/game-over/victory screens have clickable and
  keyboard-driven `UiMenu`s; options adjust master/music/SFX volume and rebind all ten gameplay
  actions (duplicate keys swap). The menu also supports `F11` fullscreen and `F3` debug.
- Combat: data-driven `AttackCatalog` + `AnimationCatalog` tie hitboxes to frame events
  (`HitboxOn`/`HitboxOff`, `Lunge`, `InvulnOn`/`InvulnOff`, `DashTrail`, `Footstep`, `Swing`,
  `ChargeStart`/`ChargeEnd`, `Shockwave`). Light attacks chain Light 1 -> Light 2 -> Light 3
  with a 0.3 s input buffer and cancel windows; Heavy and Up+Heavy Uppercut (launcher) follow;
  Dash (energy cost 12, brief invulnerability) can chain into Dash Attack; Jump Attack is
  available mid-air; holding Block reduces damage by 80% and guards light/medium hits, while
  Grappler grabs bypass block and require mashing Light/Heavy/Jump to escape. Every attack
  tracks hit targets per activation so one swing never double-hits a target, while area attacks
  can hit multiple enemies. Hitstop freezes actors/animations briefly without freezing UI,
  particles, camera shake or audio; screen shake scales with hit power.
- Enemies and AI: each enemy owns a `FighterState` combat state and an `EnemyAiState` planning
  state. Street Thugs approach, poke and sometimes guard; Runners flank quickly and retreat;
  Bruisers have high health, knockback resistance and super-armor heavy windups; Grapplers aim
  for grabs and retreat after; The Executioner has intro invulnerability, three health-based
  phases (heavy punch, ground slam, charge attack, double strike, rage shockwave), telegraphed
  hitbox warnings and recovery windows. `EnemyCoordinator` issues at most two attack tokens
  (configurable), selects nearby targets and applies body separation so enemies fan out instead
  of stacking. Enemies align both X and depth Y; knockback/launch responses scale with
  archetype resistance.
- World and effects: side-scrolling camera with deadzone, smoothing, vertical follow clamp,
  stage/arena limits and shake; depth sorting draws entities lower on screen in front of those
  higher up; arena triggers lock camera and movement bounds until every wave is cleared then
  show a GO prompt and unlock progression. Props (crates, barrels, trash cans, cones) take
  melee/thrown damage, break into debris particles with sound and may drop health/energy/score
  pickups; pressing `E` near a prop picks it up and `E` again throws it toward the nearest enemy
  with depth correction. `EffectsSystem` reuses ALIS `ParticleSystem` for hit sparks, rings,
  dust, dash trails, debris, shockwaves and ambient zone emitters, plus floating combat text.
- Audio: `BeatAudioCatalog` registers six looping music tracks (menu + one per zone) and twenty
  sound-effect clips covering light/heavy/enemy/prop hits, player hurt, fall, get up, dash,
  jump, death, pickup, prop break, combat start, boss roar/defeat, UI confirm/move, block, grab
  and throw. `BeatAudio` applies master/music/SFX volumes through ALIS `AudioMixer`.
- Controls and gamepad limitation: keyboard defaults are WASD move, J light, K heavy, L dash,
  Space jump, I block, E pick up/throw, R run, Esc pause, F3 debug/fullscreen F11, all gameplay
  keys rebindable in Options. Arrow keys also move. `BeatInputCollector` separates pressed edges
  from held keys so actions never repeat on hold. ALIS' public native platform input contract
  exposes keyboard, pointer and modifiers; browser gamepad state is internal to the WebAssembly
  platform and not exposed through `Context`. The sample therefore ships `GamepadSnapshot` and
  `IGamepadSource` plus full standard twin-stick mapping in `BeatInputCollector.ApplyGamepad`
  (left stick move, X light, Y heavy, B dash, A jump, left shoulder block, right shoulder
  interact, Start pause); `BeatDirector.GamepadSource` accepts a host provider so a backend
  integration can merge real gamepad input without changing gameplay code.
- Debug: `F3` toggles a debug overlay with smoothed FPS, frame delta, player position/state/
  animation/attack, combo, hitstop, active enemy count, arena/wave/camera/shake, per-enemy AI
  state, HP, distance and token/telegraph flags, world-space hitboxes (red), hurtboxes (green),
  body colliders (cyan), attack direction arrows, hit-target markers and thrown-prop hitboxes.
  It is off by default.
- Tests: `Alis.Sample.BeatEmUp.Test` contains 42 deterministic tests covering menu/options/
  input/gamepad mapping, movement and clamping, dash/jump, combo buffer timings, frame-event
  hitboxes and duplicate-hit prevention, hitstop, screen shake, block, grabs and escape,
  archetype stats/knockback resistance, token coordination, anti-clumping, depth alignment,
  arena waves/locks/zone transition, boss intro/phases/telegraphs/combat victory, props/
  pickups, lives/respawn/game over, animation priorities/events, attack/animation catalogs,
  camera, depth sorting, particles, audio mixer, embedded asset completeness and debug toggle.

## Ruins of Tartarus sample: dungeon crawler

- `alis.sample.ruinsoftartarus` is now a complete top-down dungeon-enter action game built on
  `ImmediateModeGame`/`UiBatch`, `UiMenu`, the ALIS deterministic `ParticleSystem` and the
  existing `Assets/` pack. The logical playfield is a `22x12` tile grid (`48 px` tiles, board at
  `56,78`) with a HUD bar, a sidebar holding a minimap/objective/controls panel and a footer for
  the objective text or boss health bar.
- Five themed dungeons rotate floor tiles, wall tiles, tints, decoration pools and enemy pools:
  `Sunken Courtyard` (mushrooms/bats), `Rooted Halls` (mushrooms/bats/slimes), `Flooded Vault`
  (bats/eyes/slimes), `Catacombs of Ash` (all regular archetypes) and `Throne of Tartarus`
  (three rounds ending with the Ruin Warden boss). Every map is generated by configuring the
  ALIS `Alis.Extension.Math.ProceduralDungeon` extension (`DungeonConfiguration`, `RoomFactory`,
  `CorridorFactory`, `BoardBuilder` and `DungeonGenerator`) with theme-specific room/corridor
  sizes and deterministic xorshift seeds. Candidate layouts that leave the `22x12` frame,
  overlap rooms or disconnect floor are rejected and deterministically retried. The extension's
  rooms, corridors and board become the sample's start room, 2-3 encounter rooms, optional safe
  room and boss/exit room; the sample then adds five ruin pillars, non-blocking floor
  decorations, destructible barrels/vases and its collision/obstacle metadata.
- Flow and progression: entering an encounter room seals it with a glowing barrier and clamps
  the player inside until the spawned round is defeated (enemies arrive through animated portal
  markers). Cleared rooms reward a heart and coins. After every round is cleared the exit portal
  unlocks (`SEALED` becomes `EXIT OPEN`); touching it completes the dungeon, awards a clear
  bonus and transitions to the `DungeonClear` menu. The fifth dungeon ends on the `Victory`
  screen. Health, potions, score and total time carry between dungeons, with +1 health restored
  on descent.
- Player combat and physics: accelerated top-down movement with circle-vs-tile/pillar collision
  and wall sliding; three-step sword combo (`J`/`Space`/left click) with input buffering,
  distinct arcs/ranges, lunges, knockback and combo counter; `K` whirlwind area strike (energy
  cost, 360-degree hits); `L` dash with energy cost, cooldown and invulnerability frames;
  `F`/right click arcane bolt preserved through `TryShoot`; `H` potion healing; `E` interaction;
  damage grants invulnerability frames and knockback. Hitstop and screen shake trigger on heavy
  hits, abilities, boss slams and defeats.
- Enemy archetypes: `Mushroom` telegraphs and lunges, `Bat` orbits erratically and darts,
  `Eye` keeps distance and fires telegraphed hostile spores, `Slime` hops and splits into two
  smaller `Slime-002` slimes when defeated, and the `Ruin Warden` boss uses an intro, three
  health-based phases, telegraphed charge/radial volley/ground slam/summon patterns, a boss
  health bar and a multi-part defeat burst. Enemies use per-activation separation, wall
  collision, knockback physics, spawn portals and state timers.
- Assets and audio: `RuinsAssetCatalog` inventories every embedded image (232 BMPs) and sound
  resource (16 WAVs), and tests assert exact coverage of the asset pack. All five floor and
  wall tiles, `Frame001/002` backgrounds, `Start-001/002` rotating portals, all 91 decoration
  props partitioned across the five themes, `Blacksmith-001` (2x2 sheet), `Mushroom-001`
  (2x2 sheet), `Bat-001`, `Eye-001`, `Slime-001/002`, `Sword-001`, all seven projectile
  sprites plus `Default-Icon-Bullet`, all pickup sprites (`Coin`, `Heart`, `Key`,
  `Potion-001..004`) and all item/pet/enemy/NPC/player/flag/UI icons are used. The main menu
  shows the eleven hero portraits and `Blacksmith_M_Icon`; the HUD uses heart/coin/backpack/
  potion/key icons; the sidebar shows the current dungeon bestiary; bullets cycle through the
  projectile sheets. The `F1` codex displays all 41 keycap glyphs, all 16 Xbox and 16
  PlayStation controller glyphs, hero portraits, item/enemy icons, flags, `Default-Box` and the
  legacy `font/mono.bmp` atlas. All 16 sounds are wired: `Menu-001`/`Dungeon-001` soundtracks,
  `Accept-001`, `Cancel-001`, `Hit-001/002`, `Spend-001`, `Take-001`, `Boss-001`,
  `Dash-001`, `Enemy-001/002`, `Portal-001`, `Round-001` and `Sword-001/002`.
- Presentation: `RuinsDirector` animates the backgrounds, sprite sheets, bobbing pickups,
  rotating portals with orbiting motes, dash echoes, sword arcs, spinning whirlwind blades,
  enemy telegraph markers, boss aura/name labels, spawn portals, minimap dots/exit blinker,
  hearts/energy/potions HUD, score/best score, banners, boss bar, menus, results screens and
  the `F1` input guide/asset codex overlay. `RuinsEffects` wraps ALIS `ParticleSystem` with hit
  sparks, slash arcs, dust, dash trails, death bursts, shockwaves, portal sparkle, ambient motes
  and floating combat text.
- Controls and debug: `WASD`/arrows move, `J`/`Space`/left click sword, `K` whirlwind,
  `L` dash, `F`/right click bolt, `H` potion, `E` interact, `Esc`/`P` pause, `F1` (or `Tab` in
  menus) toggles the input guide/asset codex, `F3` toggles a debug overlay (room bounds,
  pillar/entity/shoot colliders, enemy states, counters) and `F11` toggles fullscreen. Pointer
  clicks navigate every menu. For automated visual checks, `ALIS_RUINS_SCREEN=menu|game|debug|help`
  selects the startup screen and `ALIS_RUINS_SHOT=<file.bmp>` (with optional
  `ALIS_RUINS_SHOT_FRAME`) captures a frame and exits.
- Tests: `Alis.Sample.RuinsOfTartarus.Test` contains 37 deterministic tests (run on both
  `net8.0` and `net10.0`) covering the dungeon catalog, deterministic generation through the
  ALIS procedural dungeon extension and full connectivity, unique per-theme layouts, placement
  of every decoration pool entry, start state, movement/wall/pillar collisions, bolts/cooldowns
  and projectile sprite cycling, sword arcs, three-step combo chaining, whirlwind, dash
  invulnerability, contact damage/i-frames/game over, encounter sealing and room lock, round
  clearing and exit unlock, sealed exit notice, dungeon clear/advancement, final victory,
  eye/mushroom/bat/slime behaviors and splitting, boss phases and defeat, pickup magnetism and
  effects, potions, destructibles, particle effects, menus, all screens rendering including the
  debug overlay and `F1` codex, loaded-art rendering, exact asset catalog coverage, and decoding
  every catalog image (including RLE8 backgrounds and walls) through `AssetRegistry`.

## Planetary System Simulator sample: EARTH'S SOLAR SYSTEM

- `alis.sample.space.simulator` (projects `Alis.Sample.Space.Simulator` and
  `Alis.Sample.Space.Simulator.Test`) is a complete interactive simulator of Earth's planetary
  system built on ALIS `ImmediateModeGame`/`UiBatch`, `UiMenu` and embedded assets. The logical
  canvas is `1280x720` with a central orrery, left inspector, right live-system telemetry panel,
  top clock/status bar, bottom toolbar and `F1` field guide.
- Baseline system and orbital mechanics: the Sun (`1.00 Msun`, `1.00 Rsun`, `5778 K`) plus
  Mercury, Venus, Earth, Mars, Jupiter, Saturn, Uranus and Neptune use real semi-major axes,
  eccentricities, masses, radii, axial tilts, perihelion orientations and J2000 phases; Earth
  carries the Moon (`384400 km`, `27.322 d`, `0.2727 RE`). `SpaceGame` solves Kepler's equation
  for elliptical positions, applies Kepler's third law when coupling is enabled (`T^2 = a^3 / M`),
  computes vis-viva orbital speed, surface gravity, escape velocity, equilibrium temperature,
  stellar luminosity, habitable-zone limits and spectral class, and advances simulated days/years
  deterministically.
- Editing and interaction: the inspector exposes per-body rows (distance, eccentricity, orbital
  period, mass, radius, axial tilt, orbit rotation, phase, tint, and for Earth Moon distance,
  period, radius and visibility) and global rows (time speed, Kepler coupling, compressed/true
  orbit spacing, orbits, trails, labels, asteroid belt). Use `Tab`/`PageUp`/`PageDown` or click a
  planet to select, `Up`/`Down` or `W`/`S` and clicks to choose rows, `Left`/`Right` or `A`/`D`
  and the row arrows to edit/toggle values, `Space` to run/pause, `N`/`Insert` to add a planet up
  to 12, `Delete` to remove a selected planet, `0`/`1`-`8`/`E` for quick selection, `F5` to reset
  Earth's baseline, `Esc` to pause and `F1` to open the guide. Toolbar buttons mirror play/pause,
  reset, add, remove, Earth focus and help.
- Presentation: `SpaceDirector` renders a deterministic starfield and nebula band, radial
  compressed or linear true-distance orbits, orbit trails, asteroid belt rocks, the Sun with
  corona, shaded planet sprites (Mercury through Neptune plus generic added planets), Earth's
  orbiting Moon, collision-avoiding labels, selection brackets, the editable inspector, live
  telemetry, toolbar, menu, pause screen and the two-column field guide with controls, formulas,
  suggestions and live system table. Assets: generated `app.bmp`, `sun.bmp`, nine 64×64 planet
  sprites, `moon.bmp`, reused `space_asteroid.bmp` for the belt, `font/mono.bmp`, `soundtrack.wav`
  loop and four short generated UI sounds (`sfx_select`, `sfx_adjust`, `sfx_confirm`,
  `sfx_reset`). Obsolete asteroid-era ship/station/crystal sprites were removed.
- Automation and tests: `ALIS_SPACE_SCREEN=menu|sim|simulator|paused|help` selects the startup
  screen and `ALIS_SPACE_SHOT=<file.bmp>` (with optional `ALIS_SPACE_SHOT_FRAME`) captures a
  frame and exits. `Alis.Sample.Space.Simulator.Test` contains 16 deterministic tests (both
  `net8.0` and `net10.0`) covering the real baseline, Kepler coupling, elliptical Kepler
  positions, determinism, time controls/reset, inspector rows and navigation, every editable
  property, clamping, derived Earth/Sun metrics, perihelion/aphelion vis-viva speed, Moon orbit,
  add/remove limits, selection/events, menus, director rendering/help, sprite decoding and the
  14-image/5-sound asset pack.

## Split Camera sample: SHARED GARDEN

- `alis.sample.splitcamera` (projects `Alis.Sample.SplitCamera` and
  `Alis.Sample.SplitCamera.Test`) is a complete two-player split-screen shared arena built on
  ALIS `ImmediateModeGame`/`UiBatch`, `UiMenu` and embedded assets. The logical canvas is
  `1280x720` with two independent `640x720` camera views over one shared `1600x1100` garden
  arena (plaza/path/grass tiles, trees, wells, carts and flowers), followed by a menu, pause
  overlay, result screen and `F1` field guide.
- Visual fixes and animations: the original 16 player frames are now used as four directions
  (down/right/up/left) by four walk frames with preserved `1:2` aspect (`36x72`), idle/attack/
  dash/hurt/downed states, shadows, walk-cycle timing and dash afterimages. Player 2 uses a
  blue/azure 16-frame recolour set so both heroes are distinguishable in both cameras. Every
  view fully crops/cleans world sprites at its boundaries so nothing spills over the divider;
  grassy/stone/path tiles are tiled instead of flat checkers; HUD/minimap/boss/banner panels are
  drawn as foreground pixel layers above the world; the menu icon was regenerated; enemies,
  pickups, projectiles and particles use dedicated visible 4-frame/alpha sprites with bobbing,
  hit flashes, windup telegraph rings and floating damage text.
- Shared world, enemies and visibility: both players exist in the same world and both actors are
  rendered in both views with name tags and health/respawn states. The cameras start overlapping
  so P1 and P2 see each other immediately; an edge marker points to the partner with distance
  and a shared minimap tracks both players, pickups, blocking props and every enemy. Enemies are
  truly shared: the same enemy objects, positions, health bars and projectiles appear in both
  cameras, target the nearest living player, and can be damaged by either hero. Archetypes:
  Slime (windup hop lunge), Bat (fast erratic chase + dart), Eye (range-keeping strafing +
  hostile orb volleys), and the final Garden Warden `Brute` boss (three health phases,
  telegraphed charge, radial slam ring and add summoning).
- Gameplay: five shared waves ending with the boss. Each player has five hearts, dash with
  invulnerability/cooldown, a three-hit sword combo with wider/heavier third hit, and an arcane
  bolt with cooldown; sword strikes also destroy hostile projectiles. Stars score points and
  hearts heal; downed heroes auto-revive after four seconds and standing near the partner
  speeds it up; losing both heroes ends the run. Waves clear into a short breather and advance
  to victory after the Garden Warden falls. Controls: P1 `WASD` move, `Space` sword, `F` dash,
  `Q` bolt; P2 arrows move, `Enter` sword, `M` dash, `P` bolt; `Esc` pause, `F1` guide, `F11`
  fullscreen, mouse menus.
- UI and audio: per-view top HUD shows player label, hearts, stars, kills, wave/enemies or boss
  phase, map panel and timer/banner; bottom strip shows sword/bolt/dash cooldowns and combo;
  boss phase bar, wave banners, teammate edge markers and floating text complete the HUD. Menus
  include colour-coded control cards with animated hero portraits, a two-column field guide with
  bestiary artwork, and result cards. Audio uses the existing `audio/soundtrack.wav` loop plus
  generated `audio/sfx/attack.wav`, `hit.wav`, `hurt.wav`, `pickup.wav`, `wave.wav` and
  `boss.wav`. Assets total 52 BMPs and 7 WAVs; all required images decode through
  `AssetRegistry`.
- Automation and tests: `ALIS_SPLIT_SCREEN=menu|game|boss|paused|help` selects the startup screen
  and `ALIS_SPLIT_SHOT=<file.bmp>` (with optional `ALIS_SPLIT_SHOT_FRAME`) captures a frame and
  exits. `Alis.Sample.SplitCamera.Test` contains 17 deterministic tests (both `net8.0` and
  `net10.0`) covering startup visibility/cameras, directional animation/movement/camera clamps,
  prop/projectile collision, dash speed/invulnerability/cooldown, sword arc/combo, bolts and
  kills, shared nearest-player targeting, slime/bat/eye attacks and contact damage, boss phases
  and all three patterns, boss defeat rewards/victory, wave composition/clearing/progression,
  stars/hearts/top-up/expiry, damage/down/revive/defeat, enemy projectile/dash interactions,
  pause/restart/menu flows, both-view rendering of shared enemies and every screen/help overlay,
  and the embedded sprite/sound pack.

## Tower Defense sample: LAST BASTION

- `alis.sample.tower.defense` (logical solution folder `Tower_Defense`, projects
  `Alis.Sample.TowerDefense` and `Alis.Sample.TowerDefense.Test`) is a complete 2D strategy
  tower defense sample built on ALIS `ImmediateModeGame`/`UiBatch`, `UiMenu`, the deterministic
  ALIS `ParticleSystem`, and the ALIS `AudioEngine`/`AudioLibrary`/`AudioMixer` stack. It uses a
  640x360 logical pixel-art canvas that scales to the 1280x720 host window and lives under the
  standard `src/` + `test/` + `src/Assets/` sample layout.
- World and map: a 32x13 grid (20 px cells, configurable in `TowerGridMap`) contains all seven
  terrain types: grass, winding dirt paths, animated water lakes, rocks, buildable dirt plots,
  blocked forest/cliffs and the 4x4 Last Bastion footprint. The map has two enemy gates (west
  road and north pass), wooden bridges over the lake, deterministic trees/bushes/flowers/reeds/
  lilypads/rocks, animated spawn portals, torches, a pulsing fortress core, cracks and critical
  state. Every cell exposes position, terrain, occupancy, tower id, buildability, navigation
  block and bridge metadata.
- Navigation: `TowerPathfinder` implements deterministic four-neighbour weighted A* (path cost
  1, empty buildable plot cost 4, occupied/blocked cells impassable) with corner-collapsed world
  waypoints. Ground enemies spawn with a cached path and only recompute it when towers are
  placed or sold; flying enemies ignore terrain and fly directly to the core. The north pass has
  a two-cell buildable gate at `(16,3)`/`(17,3)`: placing one tower reroutes enemies through the
  other gate, while blocking both is rejected because `TowerGridMap.CanAllSpawnsReachBase`
  verifies every spawn still has a route before construction. Enemy movement uses delta-time
  waypoint following, arrival detection, smooth corners, boss/gate handling and deterministic
  pairwise separation for stacked units.
- Towers and combat: five archetypes with three upgrade levels and distinct roles:
  `Archer Tower` (fast physical arrows, anti-air), `Cannon Tower` (slow explosive splash,
  ground only), `Magic Tower` (long-range homing arcane orbs that bypass physical armor),
  `Ice Tower` (frost shards with capped, non-stacking slow refreshes), and `Lightning Tower`
  (instant chain lightning hitting 3/4/5 targets). Each tower supports First, Last, Closest and
  Strongest target priorities; arrows/cannonballs/magic orbs/ice shards track stable enemy ids
  and disappear when their target dies or life expires; lightning stores an arc polyline as a
  projectile visual. `DamageSystem` centralizes Physical/Magical/Explosive/Electric/Ice
  resistance math, Tank light-projectile resistance, minimum 1 damage, hit flash and death
  resolution. Towers use attack windup/release animation sync, recoil, upgrade pulses, stun
  disable, build/sell dust, and floating damage/heal text.
- Enemies and fortress: Goblin, Runner, Orc, Tank, Flying Bat, Dark Mage and Boss archetypes
  have differentiated health, speed, armor/resistances, rewards, fortress damage and behavior.
  Six-frame sprite sheets cover idle, two walk frames, attack, hurt and death states. Dark
  Mages apply a 6-second curse on reaching the core (+50% fortress damage), the Boss periodically
  roars to disable towers within 72 px for 1.5 seconds, and every enemy attacks the fortress
  before leaking. The Last Bastion starts with 20 HP, flashes/cracks at low health, shows a
  critical state and ends the run in Game Over at zero; surviving all ten waves triggers
  Victory with run statistics.
- Waves, economy and UI: ten data-driven waves increase enemy mixes, counts, stats and rewards,
  including a mini boss in wave 5 and two bosses in the final siege. The wave manager runs a
  preparation countdown between waves (auto-start or manual Start Wave button / Space), tracks
  pending and living enemies, awards wave-clear bonuses and never overlaps waves incorrectly.
  Starting gold is 300 with per-kill rewards and bonuses, configurable sell refund ratio, level
  1->2->3 upgrade costs, and no negative gold. The top HUD shows gold, total earned, fortress
  health, wave/enemy counts, preparation timer, Start Wave, 1x/2x/3x speed and pause buttons;
  the bottom bar shows five build buttons with icons/costs/affordability states, a selected
  tower panel (stats, Upgrade, Sell, target priority) or placement/help info; left-click builds
  with a green/red ghost preview and range ring, right-click/Esc cancels. Main menu (PLAY, HOW
  TO PLAY, OPTIONS, EXIT), How To Play guide, Options (independent Master/Music/SFX sliders with
  pointer/keyboard controls), Pause (Resume, Restart, Options, Main Menu), Game Over and Victory
  menus are all clickable and keyboard driven. Speed 1x/2x/3x scales simulation delta time for
  movement, projectiles, cooldowns, wave/prep timers and particle/text lifetimes.
- Presentation and audio: original 32-bit pixel-art BMP assets were generated for tiles
  (grass variants, forest, buildable plots, 16 path masks, animated water, bridges, base floor),
  decorations, 30 tower sheets (5 kinds x 3 levels x idle/attack), 7 enemy sheets, projectiles,
  UI icons, title panorama and fortress/core/cracks/projectiles, plus 25 WAV assets: two looping
  fantasy tracks (`music_menu`, `music_battle`) and 23 SFX covering UI, building, upgrading,
  selling, each tower attack, impacts/explosions, enemy deaths, wave start/clear, fortress hit/
  critical, boss roar, curse, victory and defeat. `TowerAudio` applies master/music/SFX volumes
  through ALIS `AudioMixer`; `TowerEffects` reuses ALIS `ParticleSystem` with reusable emitters
  and capped capacity for explosions, magic, ice, lightning, dust, smoke, curses, fortress hits,
  projectile trails, water sparkles, torch embers and fireflies.
- Debug and tests: `F3` toggles an overlay with smoothed FPS, delta time, enemy/tower/projectile/
  particle counts, wave/gold/speed state, cost table, hovered cell terrain/walkability/
  occupancy, route validity, full grid, terrain washes, spawn A* routes and waypoints, enemy
  current paths/colliders/states, tower ranges/colliders/current target lines, projectile
  colliders and the fortress destination markers. `F11` toggles fullscreen. The sample has 29
  deterministic tests on both `net8.0` and `net10.0` covering catalogs, grid metadata,
  pathfinding/route blocking/recalculation, build validation, economy/upgrades/selling, target
  priorities and air rules, damage resistances, all five towers and their signature mechanics,
  enemy movement/separation/base attacks/curse/boss stun/rewards, wave preparation/spawning/
  clearing/auto-advance/victory, game speed scaling, menus/options/pause, audio mixer/buses,
  particle limits, full UI rendering with debug and asset-pack completeness, plus a scripted
  wave-one defense integration test.

## Survival sample: WILDERNESS - THE LAST SURVIVOR

- `alis.sample.survival` (logical solution folder `Survival`, projects `Alis.Sample.Survival` and
  `Alis.Sample.Survival.Test`) is a complete 2D survival sandbox sample built on ALIS
  `ImmediateModeGame`/`UiBatch`, `UiMenu`, the deterministic ALIS `ParticleSystem` and the ALIS
  `AudioEngine`/`AudioLibrary`/`AudioMixer` stack. It uses a 640x360 logical pixel-art canvas
  that scales to the 1280x720 host window and follows the standard `src/` + `test/` +
  `src/Assets/` sample layout.
- World and chunks: `SurvivalWorldMap` generates a deterministic 192x192 tile island (16 px tiles,
  3072x3072 px) from a configurable seed using radial island falloff, value-noise fBm and rotated
  biome anchors for Green Forest, Sandy Beach, Rocky Mountains (rock/snow), Dark Swamp
  (mud/shallow water) and Ancient Ruins. A winding wadeable shallow river crosses the island, the
  border is deep ocean, and deterministic points of interest mark ruins, caves and wrecks. The
  same seed always yields identical tiles, biomes, spawn point and chunk content. `SurvivalChunkManager`
  streams a 5x5 ring of 16x16-tile chunks around the player, generates biome-appropriate resources,
  landmarks and wild animals once from a seed+chunk-coordinate RNG, keeps `ChunkState` data across
  unload/reload, and raises load/unload callbacks for the game's active entity lists.
- Exploration and survival: Alex starts in the forest with a stone axe, stone pickaxe and berries.
  WASD/arrows move, Shift runs (draining energy), Q dodge-rolls with i-frames, and tile collision
  blocks deep water and solid resources/structures while shallow water is wadeable at reduced speed.
  Vitals cover health, hunger, thirst, energy/stamina, body temperature (warmed by lit fires, chilled
  at night/rain), poison and derived statuses; starvation, dehydration, poison and cold damage health,
  while good food/water restores it. Food ages and spoils into spoiled food over time, and swamp
  water can poison. The 24-slot inventory (first 8 slots are the hotbar) supports stacking, swapping,
  splitting, dropping/pickup, water containers, armor equip/unequip, tool durability, repair with
  materials and full inventory validation. E interacts/harvests with hold progress and tool checks;
  resources include trees, pines, palms, dead/apple trees, rocks, iron/coal veins, crystal clusters,
  fiber, berries, herbs, mushrooms, shells, ruin chests, shipwrecks and cave entrances, with depletion
  and timed respawn. Fishing rods catch raw fish at water; E can drink/fill at fresh or swamp water.
- Crafting, progression and building: 31 recipes cover processing, tools, weapons, medicine, armor,
  cooking, smelting and structures with ingredients, station requirements, craft times and four
  progression tiers (Primitive, Basic, Advanced, Industrial) unlocked by crafting, building, finding
  iron ore and smelting the first ingot. Cooking (meat, fish, mushroom) and smelting (iron ingot) run
  as timed station jobs on lit campfires/furnaces. Ten buildable structures (campfire, wooden wall,
  wooden floor, wooden door, chest, workbench, furnace, bed, spike trap, torch) are placed on the
  tile grid with a wooden hammer, material/tier checks, rotation, green/red ghost preview and error
  reasons. Chests hold 16 stacks in a transfer panel, doors toggle solidity, beds set respawn points
  and sleep to morning at night, campfires can be extinguished by rain and relit with wood, and
  spike traps damage enemies.
- Creatures and combat: wild rabbits, deer, wolves, boars and fish have per-species stats, drops and
  state machines (idle, wander, flee, chase, attack, hurt, dead; fish swim in water). Five hostile
  archetypes (Shadow Slime, Forest Goblin, Night Wolf, Dark Knight, Cave Monster) use idle, patrol,
  detect, chase, attack, hurt, retreat and death states with line-of-sight checks, local bounded A*
  pathfinding around obstacles, armor mitigation, knockback, night spawning scaled by day, cave
  proximity variants, inactivity despawn and daylight burn/despawn for night creatures. Melee
  attacks use a facing arc, selected weapon damage/reach/cooldown, tool durability, hit feedback,
  particles, shake, loot drops, hunt/defeat statistics and player armor/dodge/invulnerability rules.
- Day/night, weather and lighting: `WorldClock` cycles day (120 s), sunset (20 s), night (100 s)
  and dawn (15 s) with configurable durations, clock label, phase progress, darkness alpha and a
  sleep-to-morning jump. `WeatherSystem` deterministically rolls Sunny, Cloudy, Rainy, Storm and
  Foggy states with smoothed rain/fog/darkness intensities, storm lightning flashes and thunder cues;
  rain extinguishes lit campfires. The renderer applies night/weather darkness, warm radial campfire
  and torch light, fog layers, slanted rain, lightning flashes, water ripples and ambient fireflies/
  smoke/embers through the particle system.
- UI, audio and presentation: main menu with title panorama, options with independent master/music/
  SFX sliders and seed adjustment, pause and death menus, in-game HUD with vitals, status, day/time,
  weather, progression tier, armor, selected item, hotbar and live minimap, plus inventory, crafting
  (three category tabs with recipe details and craft progress), build, world map, chest storage and
  station panels. F3 toggles a debug overlay with FPS/delta, player/chunk/biome info, entity counts,
  state labels, detection radii, colliders, tile/chunk grid and selected slot info; F5 quick-saves,
  F11 toggles fullscreen. Original 32-bit pixel-art BMP sprites were generated for 16 tiles, 33
  resource sprites, 12 structure sprites, 14 animated 4-direction Alex animation sheets, 5 animal
  sheets and 5 enemy sheets with six frames per direction, 35 item icons, HUD icons, app icon and a
  640x360 title panorama. 27 synthesized WAV clips provide day/night music loops, rain ambience and
  24 SFX for steps, gathering, crafting, building, UI, combat, weather, doors and sleep.
- Pixel-perfect sprite presentation: actors, animals, enemies, resources, structures, item icons
  and the title panorama draw at their authored pixel dimensions on integer coordinates with
  nearest-neighbour sampling instead of fractional stretched quads, so 16x24 Alex frames,
  rectangular enemy/animal frames and structure sprites stay crisp and aligned to the 16 px tile
  grid. Sheets with single-pose states receive lightweight motion cues (build/pickup bob, hurt
  shake plus tint, quarter-turn dodge roll, sleep Zzz, attack/fishing overlays) while sparse frames
  cycle through their padded four-frame cadence.
- Persistence and tests: versioned key/value text saves (`SurvivalSaveManager`) persist seed, player
  transform/vitals/status/hotbar/armor/inventory with durability/charges/age/contamination, structures
  with rotation/lit/open/storage/jobs, resource yield/respawn overrides, clock/day/weather, discovery,
  progression and run statistics; path is configurable and defaults under local application data;
  optional autosave is enabled by the interactive director. `Alis.Sample.Survival.Test` contains 28
  deterministic tests on both `net8.0` and `net10.0` covering catalogs, seed determinism, five biomes
  and terrain coverage, chunk streaming and persistence, movement/collision/run/dodge, vitals/
  statuses/spoilage, inventory/hotbar/water/armor/repair, harvesting and respawn, fishing, crafting/
  workbench/tier progression, cooking/smelting/relighting, all ten structures/placement validation/
  chests/doors/beds/respawn/traps, combat and armor/loot, enemy and wildlife AI plus night spawn and
  dawn burn, line of sight/A* detours, clock/weather/campfire extinguish, save/load/autosave/corruption/
  codec round-trip, menus/options/panels/death flow, UI layout hitboxes, audio buses/catalog, particle
  limits, full screen/panel/weather/debug rendering and embedded asset-pack completeness.

## Rope physics sample: ROPEBOUND - PHYSICS ADVENTURE

- `alis.sample.rope.physics` (logical solution folder `Rope_Physics`, projects
  `Alis.Sample.RopePhysics` and `Alis.Sample.RopePhysics.Test`) is a complete 2D physics
  puzzle platformer built on ALIS `ImmediateModeGame`/`UiBatch`, `UiMenu`, `ParticleSystem`,
  `AudioEngine`/`AudioLibrary`/`AudioMixer` and `Alis.Core.Aspect.Math.Vector.Vector2F`.
  It uses the 640x360 logical pixel-art canvas scaled into a 1280x720 host window, standard
  `src/` + `test/` + `src/Assets/` sample layout and no external physics dependencies or
  alternate renderer.
- ALIS analysis and engine architecture: the repository's `Alis.Core.Physic` package was
  reviewed (`WorldPhysic`, `Body`, `DistanceJoint`, `PulleyJoint`, `RopeJoint`, etc.); because
  the sample requires tuned two-dimensional rope grips, particle-level collisions, swinging
  controllers, breakable anchors and arcade-scale PBD controls, it uses a self-contained
  sample-local physics engine (`Core/`, `Physics/`, `Constraints/`, `Rope/`, `Objects/`,
  `Gameplay/`, `Levels/`, `Director/`, `UI/`, `Debug/`, `Effects/`, `Audio/`). `PhysicsWorld`
  runs a fixed 120 Hz step independent from rendering with an accumulator, max-substep clamp,
  render interpolation alpha, NaN/infinity sanitization and speed/displacement limits.
  `PhysicsParticle` implements Verlet integration with forces, damping and impulse APIs;
  `PhysicsBody` adds mass/inertia, rotation, friction, restitution, kinematic moving platforms
  and passenger carry; `CollisionSystem` uses a spatial grid broadphase for body/static,
  body/body, rope-particle/static, rope-particle/body, sub-sampled rope/static and optional
  rope/rope collisions with one-sided bridge planks and directed escape that prevents solid
  platforms from pushing rope particles through the opposite face. Gravity zones override
  gravity direction/magnitude and solver work is bounded and fast enough for a 60 FPS
  reference (all eight levels are benchmarked inside the 60 FPS budget in tests).
- Constraints and ropes: `ConstraintSolver` supports create, activate, deactivate, enable,
  update, remove, remove-invalid and clears, skipping invalid endpoints. Constraint families
  include `DistanceConstraint` (equality or max-only rope segment), `PinConstraint` (static and
  inverse-mass dynamic pins), `SpringConstraint`, `RopeConstraint`, `AngularConstraint`,
  `RigidConstraint`, `GripConstraint` and `PulleyConstraint`, each with `Kind`, `Enabled`,
  `LastError` and debug endpoints. `RopeManager`/`Rope` support all eight rope types
  (`Fixed`, `Hanging`, `FreeEnds`, `Elastic`, `Rigid`, `MovingAnchor`, `AttachedObject`,
  `MultiAnchor`), configurable length/mass/stiffness/elasticity/damping/segments/thickness,
  dynamic creation and destruction, breaking and re-anchoring, collision flags, tension and
  segment-error diagnostics, rope-to-body socket filtering, initial collider projection for
  ropes spawned across terrain and geometry-driven rendering through `RopeRenderer` (shadow,
  core, highlight, knots/links and tension tinting).
- Player and interaction: `PlayerController` is a 14-state machine (Idle, Walk, Run, Jump,
  Fall, Grab, Swing, Climb, Release, Land, Push, Pull, Hurt, Dead) applied to a force-driven
  body with ground/air acceleration, Shift run, buffered jump and coyote time. `GrabSystem`
  and `GripConstraint` attach the hand point to an arbitrary rope segment, distribute
  corrections by inverse mass across player and rope, pump swings with A/D, climb/clamp to the
  rope ends, release while preserving exact inertia, and jump off with a release boost.
  E prioritizes releasing the held rope, toggling an interactive anchor link, grabbing the
  nearest rope or pushing a physical object; pushing and grounded rope dragging use real
  impulses/constraints. Damage with invulnerability/knockback, hazards, fatal falls,
  checkpoints, attempt counts and fixed-step death/respawn are included.
- Physical objects and puzzles: `AnchorPoint` supports static, moving, rotating, interactive
  and destructible anchors with health/tension limits. `Pendulum` builds real single, double
  and loaded bob pendulums from ropes and rigid bodies with pushing, damping, angle/amplitude
  diagnostics and obstacle smashing. `Pulley`/`PulleyConstraint` conserve arbitrary multi-
  sheave path length with fixed or movable wheels and inverse-mass motion. `Bridge` builds a
  dynamic plank chain with distance/angular limits that sags, oscillates, deforms under load
  and is walkable (one-sided plank support prevents step-edge blockage). `Mechanisms` provides
  mass-threshold pressure plates, collider-backed sliding gates, breakable barriers driven by
  real impact speed/mass, checkpoints, goals and hazards. All eight campaign levels have
  distinct themes and puzzle predicates: 1 THE FIRST ROPE (Forest, swing across a chasm),
  2 THE HEAVY BOX (Ruins, drag a crate onto a plate to open a gate), 3 THE PENDULUM (Cave,
  shatter a barrier), 4 THE BRIDGE (Cliff, cross a deforming bridge), 5 THE PULLEY (Temple,
  release a lock so a counterweight lifts a platform), 6 THE COUNTERWEIGHT (Machine, raise a
  gate), 7 THE BROKEN ROPE (Factory, create/remove an interactive rope route), 8 THE FINAL
  SWING (Final, combine swinging, pendulum, moving platform, moving-anchor rope and climb exit).
- Level flow, menus and saves: title menu (PLAY, LEVEL SELECT, PHYSICS LAB, OPTIONS, EXIT),
  options with master/music/SFX sliders and screen-shake toggle, unlocked level-select cards
  with lock/check icons and best times/attempts, pause menu (resume, restart, options, main
  menu), victory menu (next level, replay, level select, main menu), banners/notices and HUD
  with level/time/attempts/deaths/health/state/rope grabs/pushes/puzzle status. Progress uses
  versioned text saves (`ALIS_ROPEBOUND_PROGRESS_V1`) with completed flags, best times and
  best attempts under local application data or a configurable path; corrupt/missing saves
  fail safely and loading replaces prior progress cleanly.
- Physics Lab: `PhysicsLab` provides seven tools (rope, pendulum, box, weight, static anchor,
  pulley and delete/right-click delete) and eight live parameters (gravity, mass, stiffness,
  elasticity, damping, length, segments, solver iterations) with clamping and immediate
  application to existing ropes/world. It supports pause/single-step (`Space`/`N`), reset (`R`),
  keyboard parameter navigation, clickable toolbar/parameter/pause/step/reset panels, tracked
  anchors/bodies/pulleys, deletion cleanup of attached ropes/pendulums/pulleys and stability
  under busy scenes.
- Debug and tests: F3 toggles the debug overlay; twelve independently toggleable layers
  (particles, segments, constraints, anchors, hitboxes, normals, velocities, forces, masses,
  tension, distances and solver info) render through `PhysicsDebug`/`ConstraintDebug` and are
  clickable in the overlay panel. Controls: A/D or arrows move, Shift runs, W/S or arrows
  climb/adjust lab parameters, Space jumps (playing) or pauses (lab), E interacts/grabs,
  Esc pauses/backs, F3 toggles debug, F11 fullscreen; lab keys 1-7 select tools, N single-steps
  and R resets. `Alis.Sample.RopePhysics.Test` contains 47 deterministic tests on both
  `net8.0` and `net10.0` covering vector safety, Verlet/impulses/damping/sanitization,
  every constraint family and solver lifecycle, gravity zones, friction/restitution,
  kinematic carry, frame-rate-independent stepping, all rope types/params/collisions/breaks,
  grab/climb/swing/release, pendulums/pulleys/bridges/anchors/mechanisms, player states,
  all eight level structures and puzzles, level select/progress/save corruption, every lab
  tool/parameter/delete/stability path, camera, audio buses/clips, particle limits, all debug
  layers, rope rendering, UI hitboxes, full director rendering of every screen/level/panel,
  click routing, 60 FPS performance and completeness/headers of the 78-file embedded asset
  pack.
- Presentation assets: 56 original 32-bit BMP images (eight 640x360 backdrops, six platform
  tiles, environment objects, ten object sprites, four rope/anchor assets, fourteen 96x64
  four-column/two-row character animation sheets for the ROPE explorer, UI icons/title/app
  and effects) and 22 mono 22 kHz 16-bit WAV clips (three looping music tracks and nineteen
  rope/mechanic/gameplay/UI SFX), generated as original sample assets and embedded in
  `Alis.Assets.assets.zip`.

## City builder sample: METROPOLIS - CITY ARCHITECT

- `alis.sample.city.builder` (logical solution folder `City_Builder`, projects
  `Alis.Sample.CityBuilder` and `Alis.Sample.CityBuilder.Test`) is a complete 2D isometric
  city builder built on ALIS `ImmediateModeGame`/`UiBatch`, `UiMenu`, `ParticleSystem`,
  `AudioEngine`/`AudioLibrary`/`AudioMixer` and `Alis.Core.Aspect.Math.Vector.Vector2F`.
  It uses the 960x540 logical pixel-art canvas in a 1280x720 host window, the standard
  `src/` + `test/` + `src/Assets/` layout with embedded assets and no external simulation
  dependencies or alternate renderer.
- World and camera: `CityMap`/`TerrainManager` generate a deterministic seeded map (default
  40x40, configurable 12-96) with Grass, Dirt, Sand, Water, Rock, Forest, Sidewalk and Road
  tiles, forest clusters, lakes and a central founder clearing; `IsoMath` maps grid cells to
  and from 64x32 isometric world/screen coordinates with diamond rounding, footprint gaps,
  Manhattan/Chebyshev helpers and depth sorting. `CityCamera` pans with W/A/S/D or arrows,
  middle-mouse drag and wheel zoom, clamps to map bounds and converts pointer coordinates back
  to grid cells for hover, placement and selection.
- Construction and zoning: `BuildingDatabase` is an extensible registry of 45 definitions
  covering five residential homes, six commercial businesses, five industrial buildings,
  twenty-three services/utilities (police, fire, hospital, clinic, medical center, primary/high
  school, university, parks, playground, plaza, botanical garden, sports center, bus/train
  stations, water towers/pumps/treatment/pipe, substations, solar and wind power) and six
  decorations, with all requested costs, capacities and service values. `ZoningSystem` paints
  residential/commercial/industrial zones with variable brushes; `BuildingPlacement` validates
  terrain, bounds, occupancy, roads, zoning, funds and utility connections (green/yellow/red
  preview) and `TryAutoGrow` develops road-connected zoned land privately for free based on
  demand. Buildings support timed three-level upgrades with cost/time scaling, enabling or
  disabling, damage/burning/destroyed states, repair and demolition refunds of 50% invested
  value.
- Roads, traffic and transit: `RoadSystem`/`RoadCatalog` provide Dirt Road, Small Road, Main
  Road and Highway, each with 16 exact connection-mask sprites and Isolated/DeadEnd/Straight/
  Curve/Intersection/Cross variants, automatic sidewalk borders, removal/upgrade handling and
  BFS road/walkable pathfinding. `TrafficSystem` caches vehicle routes over roads for cars,
  buses, trucks and emergency vehicles, interpolates movement, recalculates per-cell route
  load and Low/Medium/High/Jammed congestion with speed slowdowns, periodically spawns
  traffic, dispatches emergency vehicles to fires and buses from active bus stations.
  `PublicTransport` computes bus/train coverage and exposes it to happiness and information
  layers.
- Utilities: `ElectricitySystem` links generators and substations within six cells into
  components, distributes power within a five-cell service range, detects component overload
  with supply ratios and reports Powered/Unpowered/Overloaded/Inactive states; solar output
  follows daylight and weather, wind follows weather, and blackout events cut generation.
  `WaterSystem` BFS-connects pipes and pump/tower/treatment footprints, requires pumps to be
  near a water body and powered, adds treatment production bonuses and tower storage buffers,
  applies drought (40% output) and serves buildings within three cells with
  Connected/Disconnected/LowSupply/NoWater states and stored-water dynamics.
- Services, population and happiness: `EducationSystem`, `HealthcareSystem`, `PoliceSystem`,
  `FireSystem` and `ParkSystem` assign students/patients, measure saturation and compute
  population-weighted geographic coverage used by overlays and happiness; fire stations
  dispatch emergency crews, suppress fires over time and leave normal or damaged buildings,
  while uncovered fires burn buildings to destruction. `PopulationManager` aggregates up to
  5000 citizen records (age, home/job, income, health, education, happiness, satisfaction and
  six needs) with hourly growth/outflow, housing assignment, R/C/I demand, employment
  matching and wages, age brackets, and up to 40 visible citizen agents that walk valid
  road/sidewalk routes with work/shop/park/school schedules. `HappinessSystem` computes
  district and city happiness from jobs, coverage, utilities, taxes, pollution, traffic,
  crime, housing deficits and event modifiers.
- Economy, time and events: `TaxSystem` exposes independent residential/commercial/industrial
  rates (0-45%, default 10%); `BudgetSystem`/`EconomyManager` produce hourly revenue by tax
  class plus tourism/event income and expense breakdowns for maintenance, services, salaries,
  infrastructure (roads and utilities), repairs and transport, applying balances to the
  treasury and deriving debt from negative funds. `TimeManager` tracks minute/hour/day/week/
  month/year (360-day calendar) and Paused/Normal/Fast/VeryFast speeds (0x/1x/3x/8x at 12 game
  minutes per real second), while `DayNightCycle`/`LightingSystem` drive dawn/day/dusk/night
  ambient darkness, lit windows and street lamps. `WeatherSystem` provides deterministic
  Sunny/Cloudy/Rainy/Storm/Foggy states with solar/wind/traffic/fire modifiers, fog alpha and
  rain; `PollutionSystem` propagates air/noise/water pollution with building emissions, road
  traffic, park absorption, weather wash, lake diffusion and heatmaps. `EventSystem` defines
  twelve city events (festivals, fairs, tourism, investment, growth/crisis, blackout, drought,
  fire, traffic accident, epidemic and storm) with durations, modifiers, immediate effects,
  notifications and deterministic six-hour automatic rolls; `GoalSystem` tracks eight
  progressive objectives with cash rewards and `StatisticsManager` keeps 168 bounded history
  snapshots for graphs.
- Time scheduling, persistence and debug: `SimulationManager` advances in 5-game-minute
  chunks and separately schedules power/water/lighting every 10 minutes, services/private
  growth every 30, traffic every 15, pollution every 30, population/economy/statistics every
  60, happiness/goals every 30 and event rolls every 360, keeping simulation work off the
  per-frame path. `CitySerializer` writes versioned plain-text `METROPOLIS_CITY_SAVE_V1` files
  containing map cells, pollution grids, buildings, citizens, events and RNG/counters, vehicles
  and routes, goals, statistics, economy report and time/weather/fire/traffic state,
  validated and restored without object references; `CitySaveManager` manages autosave slot 0
  and manual slots 1-3 under a configurable directory, with summaries, deletion and safe
  rejection of corrupt/truncated saves. F3 toggles a debug overlay with grid, building bounds,
  influence radii, vehicle routes, power/water networks and zones, live FPS/entity/utility/
  budget/time statistics and clickable layer rows.
- UI, controls and presentation: `CityDirector` renders the isometric world with depth-sorted
  buildings, vehicles and citizens, particles, placement previews with cost/status labels,
  selection outlines, zoning and nine information map layers (Normal, Electricity, Water,
  Traffic, Pollution, Happiness, Security, Health, Education), night glows, rain/fog and
  weather; HUD buttons open economy/tax, population/demand, statistics graphs, objectives and
  information-layer panels, a building panel offers upgrade/enable/repair/demolish/statistics
  actions, a bottom build bar selects categories, roads, zones, buildings and demolish with
  brush controls, and main/load/options/pause screens use `UiMenu` and logical hitboxes.
  Controls: LMB build/select, RMB cancel/clear, mouse wheel/middle drag camera, WASD/arrows
  pan, Space pause, T speed, F1/F2/F4/F6 speeds, F5 save, F3 debug, F11 fullscreen, Tab layers,
  E/P/S/G/I panels, U upgrade, H enable/disable, Y repair, X/Delete demolish, +/- zoom, Esc
  back/close/pause. `CityAudio` wires 19 original clips (menu/city/night music, city ambience
  and 15 gameplay/UI effects) through ALIS `AudioEngine`/`AudioMixer`/`AudioLibrary` with
  master/music/SFX volume options, `CityEffects` emits smoke, fire, construction dust, rain and
  celebration particles through ALIS `ParticleSystem`, and `CitySettings` persists volume
  options in-session.
- Tests and assets: `Alis.Sample.CityBuilder.Test` contains 36 deterministic tests on both
  `net8.0` and `net10.0` covering isometric conversion/picking, determinism and terrain, camera
  pan/zoom/clamp, road types/masks/variants/sidewalks/pathfinding, the 45-building catalog,
  placement validation and colored previews, demolition/refunds, upgrades/states, electricity
  generation/connectivity/overload/blackout/solar-weather, water pumping/pipes/towers/
  treatment/drought/states, traffic routes/congestion/emergency/transit, population growth/
  outflow/needs/employment/demand/auto-growth, taxes/budget categories/debt/goals, calendar/
  speeds/weather, events/modifiers/expiry/automatic rolls, statistics history, multi-rate
  scheduling, day/night/lighting, pollution diffusion/absorption/wash/lake spread, education/
  healthcare/police/parks/fire coverage/saturation, district happiness factors, complete
  save/load round-trip, slots/corruption/autosave, large-city 96x96 simulation and 60 FPS frame
  budget, UI layout hitboxes, audio mixer/catalog, particle families/limits, debug flags and
  notifications, full director rendering of every screen/panel/layer/building state/preview/
  weather/debug overlay, click and key routing, and validation of the complete 152-file
  embedded asset pack (133 32-bit BMPs and 19 mono 22 kHz 16-bit WAVs, including 45 building
  sprites, 64 road masks, 7 terrain tiles, 4 vehicles, 5 citizens, UI title/app/icons and 2
  effect sprites) with headers, dimensions and sizes.

## FPS sample: INFERNAL PROTOCOL

- `alis.sample.infernal.protocol` (logical solution folder `Infernal_Protocol`, projects
  `Alis.Sample.InfernalProtocol` and `Alis.Sample.InfernalProtocol.Test`) is a complete DOOM
  Eternal-inspired 2.5D billboard first-person shooter built on ALIS
  `ImmediateModeGame`/`UiBatch`, `UiMenu`-style logical menu panels, `ParticleSystem`,
  `AudioEngine`/`AudioLibrary`/`AudioMixer`, `Vector2F`, `Color` and embedded asset packs.
  It renders at a 1280x720 logical resolution inside the 1280x720 host window using only
  original 2D BMP sprites, textures and procedural WAV audio, with no external engine or 3D
  geometry requirement. Because `ImmediateModeGame` exposes `ConsoleKey` without standalone
  modifier-key events, the default bindings use `TAB` for sprint, `C` for dash and `X` for
  module toggle; every gameplay action can be rebound in the Controls screen.
- Renderer architecture (`Renderer/`): `WorldMap` stores a 2D grid of wall, floor and ceiling
  materials, ceiling/floor elevations, doors, lights, features and pickups. `Raycaster` performs
  DDA column raycasting for 640 vertical 2-pixel columns (74-degree FOV) and returns corrected
  perpendicular depth, wall side, texture U and door identity; `CastAngle` also applies explicit
  cosine fisheye correction. `WallRenderer` samples 128x128 material textures per column with
  vertical clipping, side shading, distance fog and dynamic light tint. `FloorCeilingRenderer`
  projects row distance and lateral rays per screen band, samples repeated 64x64 floor and
  ceiling textures across world cells, and shades each band with ambient lights, flickering
  torches/cores and dynamic explosion/muzzle flashes through `LightingRenderer`.
  `ProjectionSystem` transforms world points to screen X/top/bottom/scale by depth, culls
  behind-camera and outside-cone billboards, and scales sprites inversely with distance.
  `DepthSorter` sorts billboards far-to-near, while `BillboardRenderer` clips each sprite against
  the per-column wall depth buffer into contiguous visible spans so enemies, projectiles,
  props, pickups, glows and explosions are hidden behind walls and partially occluded at wall
  edges. Combat effects use ALIS `ParticleSystem` plus a bounded pool of world effects and
  floating damage numbers; `City`-style foreground weapon sheets, muzzle flashes, screen
  damage/pickup flashes, vignette and low-health pulse complete the presentation.
- Geometry and campaign (`World/LevelManager.cs`): all eight levels are built deterministically
  from 40x36 grids with a start room, three large combat arenas connected by wide corridors,
  pillars, raised platforms, jump pads, grapple anchors, swing bars, torches, energy cores,
  crates, pickups, destructible/persistent doors, two secrets and an extraction portal. Level
  identities cover BROKEN FRONTIER (military), INDUSTRIAL NIGHTMARE (industrial), THE BLOOD
  FOUNDRY (flesh/infernal), ASHEN CATHEDRAL (cathedral), THE FORGOTTEN CORE (core/energy),
  ABYSSAL GATE (energy/crystal with the Abyssal Titan), TITAN'S DOMAIN (infernal with the Iron
  Devourer) and FINAL EXTINCTION (crystal/obsidian with the Void Sovereign). Materials map to
  distinct generated wall/floor/ceiling textures (metal, industrial, concrete, rock, flesh,
  energy, crystal, tech, infernal, military, cathedral, core and three door styles).
  `NavigationSystem` provides grid A* pathfinding for enemies/bosses, line-of-sight checks,
  walkable-cell snapping and sub-stepped axis-separated collision sliding.
- Player and mobility (`Player/`): `PlayerController` implements fast FPS movement with
  collision sliding, sprint, one air jump plus double jump, dash burst with cooldown, gravity,
  floor elevation/platform stepping, jump pads, head bob, mouse look with clamped pitch, weapon
  recoil/kick, camera shake trauma and death camera, with eye height/vertical camera motion
  from jumps. Collision, navigation and push-out prevent crossing walls or raised platform
  edges without enough height. `PlayerResources` owns capped HEALTH, ARMOR, AMMO and FUEL,
  grenades, per-weapon unlocks, both mod unlocks per weapon, active module selection, skills
  and pickups, with armor absorbing 62% of incoming damage before health and difficulty
  multipliers applied by `DamageSystem`.
- Arsenal (`Weapons/`): eight original weapons share a common 4-frame foreground sheet layout
  (`Weapons/*.bmp`) and distinct magazines/reload/fire timings/mod sets: Combat Shotgun
  (8 shells, pellets, Explosive Grenade/Auto Fire), Heavy Assault Rifle (36 rounds, Precision
  Bolt/Micro Missiles), Plasma Rifle (40 cells, projectile stream, Heat Blast/Energy Shield),
  Rocket Launcher (5 rockets, Remote Detonation/Lock-On homing burst), Super Shotgun (2 shells,
  12 heavy pellets, Meat Hook/Chain Hook that latches enemies or grapple/swing features and
  pulls the player), Ballista (6 bolts, Destroyer Blade/Heavy Bolt piercing projectiles),
  Chaingun (80 rounds, Gun Shield/Mobile Turret) and the limited-ammo Abyssal Cannon
  (2 rounds, huge explosive singularity/overcharge with spectacular light, particles and
  screen flash). `WeaponManager` manages equip/unequip transitions, per-weapon magazines,
  shared reserve reloads, fire cooldown, animation states (Idle, Firing, Recoil, Reloading,
  Equipping, Unequipping, AltFire, Special) mapped to sheet frames and procedural foreground
  transforms (weapon bob/sway, recoil, reload tilt, equip drop, jump/dash lag, muzzle flash).
  `ProjectileSystem` pools 256 projectiles with range/lifetime, wall and enemy collisions,
  piercing, gravity/bounce for grenades, enemy homing orbs, player lock-on homing and remote
  detonation; explosions apply radial falloff damage with line/AI feedback and dynamic lights.
- Enemies, weak points and bosses (`Enemies/`, `Bosses/`): `EnemyDatabase` defines eight
  archetypes with distinct silhouettes: Hell Walker (basic melee), Imp (agile dodging ranged
  attacker), Armored Brute (heavy frontal armor, weak back), Hell Knight (fast armored
  charger), Cacodemon (floating ranged monster with eye weak point), Arachnoid (artillery with
  destructible cannon that disables ranged attacks), Summoner (keeps distance and calls
  reinforcements) and Dread Lord (shielded elite with three-shot fan and armored front).
  `EnemyOrientationSystem` maps the relative facing/viewer angle into eight sectors (FRONT,
  FRONT_LEFT, FRONT_RIGHT, SIDE_LEFT, SIDE_RIGHT, BACK_LEFT, BACK_RIGHT, BACK), independent
  from the AI/animation state, indexing the 8x8 directional animation sheets (Idle, Walk A/B,
  Attack A/B, Hit, Stagger, Death) for all enemy and boss sprites. `EnemyAI` implements
  IDLE/PATROL/CHASE/APPROACH/ATTACK/RANGED_ATTACK/DODGE/STAGGERED/STUNNED/DAMAGED/DYING/DEAD
  transitions, pathing and line-of-sight checks, melee/ranged attacks, summoning, Imp dodges,
  stagger thresholds, burning and far-distance update culling (distant enemies update at one
  third frequency). `CombatDirector` owns attack tokens (two melee and two ranged simultaneous
  attackers, three ranged during boss arenas) so enemies coordinate instead of attacking in
  unison. `EnemyWeakPoints` provides localized damage checks; armored front shots take 34%
  damage unless explosive/weak-point/back hits; weak points deal 2.05x and can destroy the
  Arachnoid cannon; Dread Lord/Void shields absorb damage first. `BossManager` and
  `BossStateMachine` implement THE ABYSSAL TITAN, THE IRON DEVOURER and THE VOID SOVEREIGN as
  oversized multi-directional billboards with phase transitions at 66%/33% health, escort
  summons, shockwaves, fan volleys, charge attacks, homing orbs, radial projectile rings and
  Void teleports, plus HUD boss bars with phase/weak-point/shield readouts.
- Combat systems: `DamageSystem` centralizes enemy/player damage, difficulty scaling, armor
  absorption, shields, weak points, stagger application and explosion falloff; `GloryKillSystem`
  detects staggered targets in range/aim, shows a prompt, plays a 0.55s foreground arm/weapon
  execution sheet with enemy-type variation, kills the target, restores health and grants
  temporary invulnerability; `ChainsawSystem` handles rev/equip, fuel consumption, close-range
  execution animation, ammo restoration and boss immunity; `FlamethrowerSystem` sprays a
  continuous cone that drains fuel, ignites burning states, deals damage over time and converts
  burn ticks into armor; `GrenadeSystem` handles secondary grenade throws with cooldown;
  `ExplosionSystem` owns ALIS particle emitters and pooled world effects, dynamic lights,
  screen flashes/hitmarkers and floating damage numbers. `Event`-style HUD notifications and
  sound cues keep every action readable.
- HUD, menus and flow (`UI/`, `Director/`): bottom-left health/armor panel with bar and low
  health pulse, bottom-center weapon panel with miniature sheet frame, magazine/reserve ammo,
  alternate-fire module name and slot pips, bottom-right armor/grenade/fuel/shield/dash/chainsaw/
  flamethrower indicators, top-left objective/secrets panel, top-right kills/wave/time panel,
  center crosshair/hit/kill marker/glory prompt, boss bar with phase and shield, and stacked
  notifications. Screens include main menu (NEW GAME, CONTINUE, LEVEL SELECT, SETTINGS, EXIT),
  level select with eight thematic cards and lock/complete/best-time states, settings with
  master/music/SFX volumes, mouse sensitivity, difficulty, resolution preset, fullscreen,
  sprint/dash mode and controls, a full keyboard remapping screen with conflict swap and reset,
  pause menu (RESUME, SAVE CHECKPOINT, SETTINGS, RESTART LEVEL, MAIN MENU), results screen with
  victory/defeat, time/kills/accuracy/glory kills/weak points/secrets/score and next/retry/
  level-select/main-menu actions, and F3 debug overlay showing FPS, delta, position, pitch,
  floor state, enemy/projectile/particle/billboard/wall-column counts, arena state and audio.
- Persistence and audio (`Persistence/`, `Audio/`): `SaveManager` stores versioned plain-text
  `INFERNAL_PROTOCOL_SAVE_V1` checkpoints and three manual slots (level, difficulty, player
  position/yaw/pitch/Z, health/armor/ammo/fuel/grenades and maxima, active/previous weapon,
  all magazines, unlocked weapons/mods, active mods, skills, completed arenas, statistics,
  objective and timestamp) with pre-mutation validation that rejects corrupt/truncated saves
  without mutating the running game; `INFERNAL_PROTOCOL_PROGRESS_V1` stores completed levels
  and best times/scores. Checkpoints save at level start and after each arena; Continue loads
  the checkpoint. `AudioManager` wires 31 generated 22 kHz mono 16-bit WAV clips (menu,
  exploration, combat and boss industrial music loops, ambience and 26 weapon/enemy/UI/SFX
  clips) through ALIS `AudioEngine`/`AudioMixer`/`AudioLibrary`, with dynamic music switching
  between exploration, combat and boss themes and volume slider sync.
- Visual polish: enemy and boss sheets are normalized so every 8x8 directional frame sits
  fully inside its own cell without cross-row bleed; death rows render as ground-aligned
  puddles with a brief collapse animation and dead corpses expire cleanly from the pool.
  Enemy sprites preserve cell aspect ratio, get ground shadows, visibility-boosted lighting,
  idle/walk bob and spawn hiding until portals complete; projectiles pulse subtly, kill bursts
  emit blood/explosion feedback, and ALIS particles are projected to world positions and drawn
  as glow/spark/smoke/debris sprites.
- Tests and assets: `Alis.Sample.InfernalProtocol.Test` contains 37 deterministic tests on both
  `net8.0` and `net10.0` covering all eight level geometries/connectivity, DDA raycasting,
  fisheye correction, perspective projection/scaling/culling, depth sorting, eight-way enemy
  orientation, A* navigation/doors/line of sight/collision slide, FPS movement/look/sprint/
  dash/jump/double jump/platform/wall collision/camera feedback, full weapon catalog and
  magazines/animations/switch/reload/mod toggles, all weapon firing modes and alt mods,
  projectiles/explosions/piercing/homing/remote detonation/pool limits, armor/weak points/
  shields/stagger/Arachnoid cannon destruction/pickups, all eight enemy archetypes and AI
  behaviors/summons/coordination/far culling, all three bosses/phases/attacks/deaths, arena
  wave locks/unlocks/exit portal/boss arena, glory kills/chainsaw/flamethrower/jump pads/
  grapple anchors/swing bars, campaign menu/level-select/results/progress/rebind flow,
  checkpoint/slot/progress round-trip and corruption safety, 60 FPS crowded-arena simulation
  performance, HUD/menu/options/controls/level-card layout hitboxes, full director rendering
  of every screen/weapon animation state/enemy orientation/boss/HUD/debug/pause/results state,
  click/key routing, ALIS audio mixer/catalog, particle/world-effect/light/screen-effect pools
  and the complete embedded 122-file asset pack (91 validated 32-bit BMPs: 15 wall textures,
  12 floor/ceiling textures, 10 weapon sheets, glory arms, 8 enemy sheets, 3 boss sheets,
  22 effect/prop/pickup sprites, app/title/10 icons/8 level cards; and 31 validated WAV clips)
  with headers, dimensions and sizes.

## UI polish pass

All twenty samples were audited for readability, visual hierarchy, language support and visual
clipping. The shared `UiWidgets` toolkit in `4_Operation/Graphic/src/Ui/UiWidgets.cs` provides
opaque themed panels, hover/selection-aware buttons, sliders, toggles, progress bars, chips and
modal scrims with five silhouette families (`Sharp`, `CutCorner`, `Beveled`, `Pixel`, `Ornate`).
Each sample supplies its own palette, motifs and widgets so no two games share the same UI look,
while every screen keeps English, Spanish and French text synchronized, removes or enlarges
micro-text, and uses strong modal scrims/opaque panels so HUD text cannot bleed through or overlap
modal dialogs. Full per-sample notes are in `docs/implementation/sample-ui-polish.md`.

## Standalone sample art

Every sample now owns its gameplay sprites. Pong, Snake and Empty received unique generated
paddles/ball/court emblem, snake head/body/tail/food and base-sample emblem/app icon assets via
`docs/scripts/macos/generate_mini_sample_sprites.py`; Rogue owns the complete generated dungeon
pack described above. Other samples already shipped unique sprite packs under their own
`src/Assets/` folders.

## Audio and effects pass

All playable samples received an additional sound, particle and screen-feedback pass. The detailed
per-sample changes, deterministic WAV generator and verification results are documented in
`docs/implementation/sample-audio-effects.md`. `alis.sample.empty` remains unchanged.

## Localization

All samples support English, Spanish and French through the Alis language extension. The shared
facade, per-sample JSON tables, F8 language toggling, UI hook and compatibility tests are described
in `docs/implementation/sample-localization.md`.

## Generic engine additions

- `Scene.Name` and name-based `SceneManager.LoadScene(string)` / `FindScene(string)`; `SceneBuilder.Name`
  now stores the scene name.
- `UiViewport` for aspect-fit logical canvases, letterbox offsets and pointer coordinate mapping.
- `UiMenu` and `UiMenuStyle` for reusable keyboard/pointer-aware vertical menus drawn through `UiBatch`.
- `UiBatch` source-rectangle image regions and rotation support, including `UiImage` metadata and renderer
  vertex generation. `UiBatch.Transform` (used by `UiViewport.Apply`) now preserves source rectangles and
  rotation when scaling/letterboxing, so animated sprite-sheet frames and rotated sprites stay correct at
  high-DPI and fullscreen resolutions.
- `Image` BMP decoding fixes RLE8 encoded runs to repeat the packet's palette index, handles end-of-bitmap
  markers/delta bounds, and safely clamps truncated absolute runs, so indexed RLE8 tiles and backgrounds
  load with correct colors through `Image.LoadImageFromResources`.
- `ImmediateModeGame` base component for immediate-mode games: viewport resolution, clamped delta time,
  input routing, safe asset loading and audio helpers.

All new engine behavior is covered by `Alis.Core.Graphic.Test` and `Alis.Test`; each sample has its own
deterministic logic tests under its `test/` folder.
