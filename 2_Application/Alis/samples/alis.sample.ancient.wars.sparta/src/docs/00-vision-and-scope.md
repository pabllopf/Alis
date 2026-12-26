# 00 — Vision and scope

## 1. Vision

<p align="center"><img src="screenshoots/01_main_menu.png" alt="Main menu of Ancient Wars: Sparta." width="760"><br><sub>Main menu of Ancient Wars: Sparta.</sub></p>


<p align="center"><img src="screenshoots/14_gameplay_combat.png" alt="Real-time combat with infantry, archers and procedural effects." width="760"><br><sub>Real-time combat with infantry, archers and procedural effects.</sub></p>


**Ancient Wars: Sparta** is a **2D** RTS of management and real-time combat set in the ancient
eastern Mediterranean (5th century BC). The player leads a historical faction
(Lacedaemonians, Persians or Egyptians): recruits workers, builds a base, manages three
resources, researches and manufactures equipment, designs their own soldiers by combining weapons and shields,
and leads their army in missions with primary and secondary objectives.

The design reference is *Ancient Wars: Sparta* (World Forge / Playlogic, 2006). Its **mechanics** are
studied and carried over (worker and warehouse economy, three types of
resource with famine, army customisable in three equipment slots, research and
unique manufacturing, war loot, stances and formations, heroes, support units, siege machines,
mount animals, ships and campaigns with objectives). All **content** (game-specific proper names, texts, maps, sprites, sounds) is original or generic historical.

The game is the living example of the **Alis** engine: it demonstrates how to build a complete
management game using only the engine's resources (ECS, sprites, camera, game loop, asset packs)
plus a few minimal engine extensions documented in `02-current-status.md`.

## 2. Key constraints

| Constraint | Decision |
|---|---|
| **It is 2D** | Sprite rendering on OpenGL 3.3 with top-down orthographic projection on a tile grid. No models, no 3D lighting and no real height. See `05-2d-rendering-and-assets.md`. |
| **Alis engine** | Own ECS, a single scripted component (`RtsGame`), sprites `Transform + Sprite`, overlay `UiBatch`, BMP assets packaged in `assets.pack` and embedded JSON data. |
| **No tilemap or pathfinding in the engine** | The grid, occupancy, budgeted A*, separation and future fog of war live in the sample. |
| **Deterministic and testable simulation** | `Game/Sim` is pure C# with a fixed 30 Hz tick, no OpenGL or ECS; it is tested headless and summarised with `SimHash`. |
| **Data before code** | Buildings, units, equipment, technologies, missions and factions are validated JSON; adding content should not require touching the systems. |
| **Mandatory AOT compatibility** | The game must compile and run with `PublishAot` (`dotnet publish -c Release -r <rid>`) without dynamic reflection or reflection-based serializers. The ALIS analyzers (`ALIS001`–`ALIS010`) and the .NET AOT analyzer run on every build (`RunAnalyzersDuringBuild=true`, `EnableAotAnalyzer=true`) and must remain error-free. Data/profile with ALIS JSON (`Alis.Core.Aspect.Data.Json`, `JsonNativeAot`); assets from `assets.pack`/`AssetRegistry`. See `04-technical-architecture.md` §6.1 and D-16. |
| **Solo / incremental work** | Small phases with playable vertical slices; each phase leaves the game in a playable state with tests. |

## 3. Design pillars

1. **Management with real workers.** Economic buildings only work with workers
   inside; resources are transported (wood, gold and loot) and stored with caps;
   workers are recruited one at a time.
2. **Customisable army.** Three base classes (light, medium, heavy) × three slots (primary
   weapon, secondary weapon, shield). The training building decides the primary weapon
   (melee or bow). Research → manufacture once → equip for free; or acquire equipment by
   looting it from the enemy.
3. **Combat with readable decisions in 2D.** Rock-paper-scissors (slashing/piercing/blunt
   against light/medium/heavy armour), four stances, three formations, heroes with levels and
   abilities, auras and support units. The outcome of an even battle must change according to
   composition, formation and orders.
4. **Brisk pace (anti-flaw of the original).** Reviews of the 2006 game cited slow pacing,
   strategy-less combat and tedious micromanagement. Our design sets measurable targets: first
   unit in < 30 s, first military building in 2–3 min, 15–30 min match, 1×/2×/4× speeds,
   automatic worker assignment and queues.
5. **2D clarity.** One tile = one world unit = 32 px of art (scaled with zoom). Readable
   silhouettes and colours per side, health bars, construction states, minimap and alerts.
6. **Data and tests.** Every balance number is data; every system has tests; missions are
   validated on load.

## 4. Scope by versions

| Version | Content | Status |
|---|---|---|
| **v0.1 — Vertical slice (current)** | 1 playable mission (“The Gorge of Thermopylae”), playable Lacedaemonians, Persians as enemy with wave-based AI, 3-resource economy, 8 buildable buildings, 7 own units + 3 Persian, 3-slot equipment with research and manufacturing, loot, stances, formations, Leonidas, flutist, ram, objectives, victory/defeat, full HUD, determinism. | ✅ Implemented (Phases 0–3) |
| **v0.5 — Management faithful to the original** | Unit designer in the HUD (variable cost and loot weapon stock), workers required in workshops to research/manufacture, repair, hunt, race-specific warehouses, building upgrades (Acropolis→Palace, etc.), 2D fog of war, hero abilities (choose 1 of 3 on level-up), revive heroes, stationary weapons, crewed machines and capture. | ⬜ Planned (Phase 4) |
| **v1.0 — Scoped complete game** | 3 playable factions (Lacedaemonians, Persians, Egyptians) with their full roster of buildings, units, support, heroes, siege, mounts; naval and transport; 3 short campaigns (minimum 3 missions per faction, final objective 9/8/9 like the original); configurable skirmish; mission selection and persistent progress; full economic/military AI; audio; save and options. | ⬜ Planned (Phases 4–5) |
| **Post-1.0** | LAN/online multiplayer (up to 4 players), more missions, map editor, mods. | 🟡 Networked multiplayer completed (`F6-01`); remainder pending (Phase 6) |

## 5. Out of scope

- **3D**: no models, real height, dynamic 3D shadows or free camera. Depth is
  simulated with layers and 2D Y-sort.
- **Realistic 3D physics** for units: the game uses 2D game physics with `Alis.Core.Physic`
  (dynamic/static bodies, filters, raycasts and deterministic soft separation), without 3D simulation.
- **Voices** and 3D cinematic sequences; dialogue will be text/banner with a 2D portrait.
- **Content copied from the original**: invented proper names, texts,
  literal missions, art or audio from *Ancient Wars: Sparta* are not reused. Real historical names
  (Leonidas, Thermopylae, Xerxes, Pausanias, Miltiades…) may be used.

## 6. Intellectual property and name

- The project and its namespace use `Ancient.Wars.Sparta` as the identification of the reference
  sample (`Alis.Sample.Ancient.Wars.Sparta`). The visible game name in `Program.cs` is
  **"Ancient Wars: Sparta"**.
- Before an external publication, it is advisable to check that the executable/window name does not use the
  "Ancient Wars: Sparta" trademark and that all proper names of units, heroes and missions are
  generic historical or own names (the current ones already are: Helot, Psiloi, Perioikoi, Hoplite, Leonidas,
  Flutist, Ram, Takabara, Immortal…).
- Factions are named with historical demonyms (Lacedaemonians, Persians, Egyptians); texts and
  descriptions are our own writing.

## 7. Success criteria

| Level | Measurable criterion |
|---|---|
| Technical | Deterministic simulation (same hash across two runs), 60 FPS with 300 units on a mid-range machine, tests green on net8.0 and net10.0, native AOT publish without analyzer errors and startup/capture of the native binary. |
| Gameplay | A full mission can be won and lost in 15–30 min with clear feedback for every action. |
| Design | In an even battle, changing stance, formation or composition alters the winner. |
| Content (v1.0) | 3 playable factions, 3 short campaigns, skirmish, save and audio. |
| Documentation | This updated plan accurately reflects what is done and what is missing at every moment. |
