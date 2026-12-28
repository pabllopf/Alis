# Playable Game Samples

Every game sample under `2_Application/Alis/samples` is now playable, uses its existing art/audio assets
(or newly generated generic assets where an existing sample lacked them), includes a main menu, pause
overlay and restart/game-over flow, and has a dedicated xUnit test project.

All samples share the same layout: the game project, source files, `Assets` and optional `Docs`
live under `2_Application/Alis/samples/<sample>/src/`, while the test project and tests live under
`2_Application/Alis/samples/<sample>/test/`. In `alis.slnx`, each sample is grouped in its own
solution folder with both projects underneath it.

## Samples

| Sample | Test project | Mechanics and menus |
|---|---|---|
| `alis.sample.ancient.wars.sparta` | `Alis.Sample.Ancient.Wars.Sparta.Test` | Existing complete RTS sample; verified and included in the solution. |
| `alis.sample.asteroid` | `Alis.Sample.Asteroid.Test` | Rotating/thrusting ship, wrapping arena, bullets, splitting asteroid waves, lives, score, pause and menus. Uses high-resolution `ship_fighter.bmp`, `asteroid_rock_*.bmp`, `bullet_plasma.bmp`, animated `fx_thrust_*`/`fx_explosion_*`/`fx_shield.bmp`/`fx_spark.bmp`, `star_*.bmp`, `bg_nebula.bmp`, `bg_planet.bmp`, music and SFX. |
| `alis.sample.dino` | `Alis.Sample.Dino.Test` | Endless runner with jump, duck, scrolling cacti/birds, increasing speed, score and menus. Uses animated `dino_run_*`/`dino_jump`/`dino_hit`/`dino_duck_*` sprites, `cactus_*`, animated `bird_*`, `cloud_*`, `sun.bmp`, `ground_tile.bmp`, `bg_desert.bmp`, `fx_dust.bmp`, `app.bmp` and soundtrack. |
| `alis.sample.egg` | `Alis.Sample.Egg.Test` | Egg cooking challenge: choose between Classic, Double Yolk, Duck and Quail eggs, align the pan to crack the egg, move the pan on/off the burner to hit each type's perfect doneness window, score by quality, meet increasing round goals and beat the session record with three lives. Uses new `Sprites/` kitchen, egg, pan, flame, plate, heart and FX art with legacy `Assets/Player` fallbacks and audio. |
| `alis.sample.empty` | `Alis.Sample.Empty.Test` | Minimal base sample with only a `Start` / `Exit` menu. `Start` opens a read-only system health check (ECS/Scene, Graphics, Immediate UI, Input, Audio, Physics, Time, Network, Assets) and does nothing else; `Exit` closes the sample. Uses `app.bmp` for the asset check. |
| `alis.sample.flappy.bird` | `Alis.Sample.Flappy.Bird.Test` | Gravity/flap physics, scrolling pipes, scoring, collisions, pause and menus. Uses the original bird, pipe, background, message/game-over art and audio; `F11` / `F` toggles native fullscreen. |
| `alis.sample.inefable` | `Alis.Sample.Inefable.Test` | Top-down dungeon wave shooter with movement, aiming, projectiles, three enemy types, coins, hearts, five-wave victory and menus. Uses dungeon tiles, characters, projectiles, UI art and sounds. |
| `alis.sample.king.platform` | `Alis.Sample.King.Platform.Test` | Three-level side-scrolling platformer (`Green Meadows`, `Sunset Ruins`, `Castle Rooftops`) with moving platforms, animated collectible coins, Walker/Flyer/Spiker enemies, stomping, lives, level-complete flow, final victory, HUD coin/level counters and `F11`/`F` fullscreen. Uses original king/slime art plus new coins, bats, spikers, goal flag, themed tiles and backgrounds. |
| `alis.sample.pong` | `Alis.Sample.Pong.Test` | Two-player and CPU Pong with movable paddles, ball physics, scoring to five, pause and menus. Uses `app.bmp` and soundtrack. |
| `alis.sample.rogue` | `Alis.Sample.Rogue.Test` | Complete roguelike: procedural rooms and corridors across four themed floors, relic blooms, supply chests, loot drops, five enemy archetypes with a final boss, melee attacks, three active abilities, healing potions, level-up upgrades, equipment slots with rarity tiers, backpack inventory, and English/Spanish/French menus. Uses every original player/tilemap sprite plus `app.bmp` and soundtrack. |
| `alis.sample.ruinsoftartarus` | `Alis.Sample.RuinsOfTartarus.Test` | Arena wave shooter with ruin pillars, projectiles, enemies, pickups, five waves and menus. Uses board/background/bullet/character art and sounds. |
| `alis.sample.snake` | `Alis.Sample.Snake.Test` | Grid Snake with queued direction changes, food growth, wall collision, speed progression, pause and menus. Uses `app.bmp` and soundtrack. |
| `alis.sample.space.simulator` | `Alis.Sample.Space.Simulator.Test` | Zero-gravity flight with rotation/thrust/fuel, crystal collection, station docking, deliveries, asteroid damage, victory and menus. Uses `app.bmp`, soundtrack and generated ship/asteroid/crystal/station sprites. |
| `alis.sample.splitcamera` | `Alis.Sample.SplitCamera.Test` | Two-player split-screen duel with independent cameras, dashing, star race and menus. Uses player/tilemap sprites and soundtrack. |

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

- `EggGame` now models a full cooking loop: `Menu -> ChoosingEgg -> Cracking -> Cooking ->
  RoundResult -> ChoosingEgg/GameOver`. Each round starts with egg type selection and shows the
  current points goal.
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
- `EggDirector` renders the new `Assets/Sprites/` set: tiled kitchen backdrop, cast-iron burner,
  animated gas flames, top-down pan, four raw shell types, five cooking stages for every egg type
  (raw, undercooked, perfect, overcooked, burnt), plate, hearts, stars, steam, smoke, sparkle and
  shell particles, plus an animated doneness meter and HUD.
- Existing `Assets/Player/*.bmp` and `Assets/Logo/app.bmp` artwork was reviewed and retained as
  fallback/reference art while the new 32-bit alpha sprites replace the previous stretched and
  placeholder rendering.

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

- Asset audit: the `alis.sample.rogue` project contains 16 player frames arranged as four rows
  (down, left, up, right) of four walk frames; `tree-001.bmp` (64x64) is used for wall tiles,
  `well-001.bmp` for the exit well, `flower-005.bmp` for relic blooms, `train-001.bmp` for
  interactable supply chests, `app.bmp` for the menu icon and `soundtrack.wav` for looping music.
  `font/mono.bmp` remains a legacy asset because the immediate-mode UI uses the embedded bitmap
  font.
- `RogueGame` generates rooms and L-shaped corridors procedurally with a deterministic random
  source, spawning one hero, 4+floor relic blooms, 1-3 supply chests (each holding a generated
  equipment item plus gold), 6-14 enemies and a final-floor boss. Four themes change floor and
  wall tinting: `The Cellar`, `Flooded Halls`, `Ember Catacombs` and `Throne of Ash`.
- Enemy archetypes are `Goblin` (fast melee), `Skeleton` (sturdy melee), `Cultist` (keeps
  distance and fires shadow bolts), `Brute` (slow heavy hitter) and the `Ashen Warden` boss
  (larger health pool and three-way projectile volleys). Defeated enemies drop gold, potions
  and occasional equipment; the boss guarantees potions and an equipment drop.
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
- `RogueDirector` renders directional sprite animation, tinted enemy variants, health bars,
  boss display, relic bobbing, chest interaction prompts, drops, projectiles, combat effects,
  floating texts, a minimap sidebar with equipment/abilities/objective/boss status, level-up
  cards, inventory detail panel and localized menus/help/results. `Alis.Sample.Rogue.Test`
  covers dungeon generation, movement, combat, abilities, energy regeneration, level-ups,
  equipment, chests, potions, drops, floor themes, boss guarding, inventory and all three
  localization tables on both `net8.0` and `net10.0`.

## Generic engine additions

- `Scene.Name` and name-based `SceneManager.LoadScene(string)` / `FindScene(string)`; `SceneBuilder.Name`
  now stores the scene name.
- `UiViewport` for aspect-fit logical canvases, letterbox offsets and pointer coordinate mapping.
- `UiMenu` and `UiMenuStyle` for reusable keyboard/pointer-aware vertical menus drawn through `UiBatch`.
- `UiBatch` source-rectangle image regions and rotation support, including `UiImage` metadata and renderer
  vertex generation.
- `ImmediateModeGame` base component for immediate-mode games: viewport resolution, clamped delta time,
  input routing, safe asset loading and audio helpers.

All new engine behavior is covered by `Alis.Core.Graphic.Test` and `Alis.Test`; each sample has its own
deterministic logic tests under its `test/` folder.
