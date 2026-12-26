# 06 — Roadmap (living plan)

> **This is the document that is updated as work progresses.** Each task has an id
> (`F4-01`, `F5-03`…). When completing it: change `[ ]` to `[x]`, record the entry in
> `10-progress-log.md` and update `02-current-status.md` if the technical state changes.
> Legend: `[x]` done · `[ ]` pending. Context for each system: `03-game-design.md`;
> technical detail: `04-technical-architecture.md`.

<p align="center"><img src="screenshoots/06_options_video_fps.png" alt="Options → Video with the 30/60/120 FPS limit." width="760"><br><sub>Options → Video with the 30/60/120 FPS limit.</sub></p>


<p align="center"><img src="screenshoots/12_gameplay_economy.png" alt="Economy, construction and gathering in gameplay." width="760"><br><sub>Economy, construction and gathering in gameplay.</sub></p>


## Phase summary

| Phase | Content | State | Approx. % |
|---|---|---|---|
| **F0** | Engine enablers (mouse, UI overlay, depth, culling, capture) | ✅ Complete | 100 % |
| **F1** | Deterministic headless simulation core | ✅ Complete | 100 % |
| **F2** | First playable vertical slice (map, camera, selection, HUD, minimal AI) | ✅ Complete | 100 % |
| **F3** | Combat and base army (classes, equipment, stances, hero, support, siege) | ✅ Complete | 100 % |
| **F4** | Original content and systems (faithful management, 2 more factions, fog, support, siege, mounts, naval, campaigns, AI, UI, audio, art) | 🟡 Partial (4.1/4.7 complete, 4.3/4.6 advanced, 4.5 and 4.4 partial) | ~60 % |
| **F5** | Save, options, balance, performance, polish and release | ⬜ Pending | 0 % |
| **F6** | Post-1.0: networked multiplayer, editor, more content | 🟡 Partial (`F6-01` done; `F6-02`…`F6-04` pending) | 25 % |

> **Cross-cutting requirement — AOT compatibility:** the game must build with `PublishAot` without
> dynamic reflection or reflective serializers (`ALIS001`–`ALIS010` and the .NET AOT analyzer at
> zero; see `04-technical-architecture.md` §6.1 and D-16). Verification: `dotnet publish -c Release -f
> net10.0 -r <rid>` and launching/capturing the native binary. Apply to all new content.

---

## Phase 0 — Engine enablers ✅

- [x] F0-01 `PointerState` in `Context.Pointer` (position, deltas, buttons, wheel, viewport) + tests.
- [x] F0-02 macOS mouse in window coordinates, drag and middle-button events, no debug logs.
- [x] F0-03 `UiBatch` + `BitmapFont` + `UiRenderer` + `Context.Ui`; post-scene overlay + tests.
- [x] F0-04 Stable `Sprite.Depth` sprite ordering + tests.
- [x] F0-05 `Sprite` culling with the camera's real half-extent + updated tests.
- [x] F0-06 Frame capture to BMP (`CaptureFramePath`, `WriteBmp`) + tests.
- [x] F0-07 Additional keys polled (digits, arrows, F1–F4, Tab, +/−).
- [x] F0-08 Sample test project and registration in `alis.slnx`.

## Phase 1 — Simulation core (headless) ✅

- [x] F1-01 `gamedata.json` + `mission_thermopylae.json` with loading, indexes and validation + tests.
- [x] F1-02 `SimWorld` with fixed 30 Hz tick, commands (16) and events (14) + `SimHash`.
- [x] F1-03 `MapGrid` (terrain, occupancy, nodes, footprint validation) and budgeted A* `Pathfinder` + tests.
- [x] F1-04 Waypoint movement, arrival, soft separation and formations (line/column/free) + tests.
- [x] F1-05 Economy: chopping and unloading, farms/mines with slots, construction with workers, queues + tests.
- [x] F1-06 Research, single crafting and equipment (3 slots, restrictions, range-based switching) + tests.
- [x] F1-07 Corpse looting (looting and auto-looting) + tests.
- [x] F1-08 Combat: damage matrix, armor, stances, acquisition, chase with leash, battering ram + tests.
- [x] F1-09 Hero: XP, levels, Rally; flute player: aura; upkeep and starvation + tests.
- [x] F1-10 Objectives, rewards, victory/defeat (`MissionRuntime`) + tests.
- [x] F1-11 Wave mission AI (`AiDirector`) + integration test with the real mission.
- [x] F1-12 Determinism (3000-tick replay with AI, equal hashes) + tests.

## Phase 2 — First playable vertical slice ✅

- [x] F2-01 Chunk-rendered map, RTS camera (pan, anchored zoom, bounds) + camera tests.
- [x] F2-02 Click, box and double-click selection; selection panel and enemy inspection.
- [x] F2-03 HUD: resource bar with rates, objectives, notifications, interactive minimap, command card.
- [x] F2-04 Building placement with ghost, validity and reason; auto-assign builder.
- [x] F2-05 Pause, 1×/2×/4× speeds, mission restart, victory/defeat screen.
- [x] F2-06 Minimal AI (income, training, waves) and 15–30 min playable mission.
- [x] F2-07 Visual automation (`ALIS_RTS_DEMO`, `ALIS_RTS_SHOT`, `ALIS_RTS_SHOT_FRAME`) and README.

## Phase 3 — Combat and base army ✅

- [x] F3-01 Three classes (psilos/perioikos/hoplite) + melee training (barracks) and ranged (archery range).
- [x] F3-02 Research + single crafting + equipping (slot cycle from the selection panel).
- [x] F3-03 Basic weapon loot (free unlock when looting) and optional auto-looting.
- [x] F3-04 Four stances with behavior and three group formations.
- [x] F3-05 Leonidas (XP, levels, Rally), flute player (aura), battering ram (siege).
- [x] F3-06 Feedback: health/construction bars, selection, arrows in flight, rubble, alerts, tooltips.
- [x] F3-07 117 green tests (net8.0/net10.0), including visual verification with real captures.

---

## Phase 4 — Original content and systems (detailed plan)

> This is the large pending phase. It is recommended to tackle it in the order 4.1 → 4.2 → 4.3 → 4.4 →
> 4.5 → 4.6 → 4.7 → 4.8, interleaving 4.9 (engine) when a task requires it.

> **State 2026-12-20 (updated after the Encyclopedia):** done F4-01…F4-09, F4-10, F4-11, F4-20, F4-21, F4-22, F4-30…F4-34, F4-40, F4-41, F4-52, F4-61, F4-62, F4-63, F4-64, F4-65, F4-66, F4-70…F4-72, F4-81 and F4-90.
> Partial: F4-23, F4-42, F4-43, F4-45, F4-50, F4-51, F5-02. Already present: per-race slots/warehouses, upgrade chains, two-handed equipment/loot sale, veterans and level-6 heroes, optional economic AI and difficulties, Shift patrol/queue and F12 log.
> Detail in `10-progress-log.md` and gap in `11-encyclopedia-and-gap.md`.

### 4.1 Faithful management of the original

- [x] **F4-01 Unit designer in the HUD.** Window/step before training: choose class and
  3 slots (primary, secondary, shield) with available equipment, total cost and stock; train
  with that loadout. Must coexist with later equipment changes. Tests: commands + UI
  (option/cost logic testable without GL).
- [x] **F4-02 Variable training cost and time.** `TrainUnitCommand` carries the chosen
  loadout; unit cost/time depends on equipment (e.g. per-piece multiplier) and is
  charged when queuing; equipment is kept when the unit appears. Economy tests.
- [x] **F4-03 Limited loot weapon stock.** Replace the global model with per-weapon
  inventory (`PlayerState.LootStock[equipmentId]`): the worker picks up the weapon from the corpse and takes it to the
  main building; the designer shows stock (green/red); pieces in stock make the
  unit cheaper; when depleted only the researched version can be used. Tests: pickup, transport,
  stock spending, loot/researched mix.
- [x] **F4-04 Workers in research/crafting workshops.** Workshop/Forge/Armory/
  Foundries/House of Knowledge require 1 assigned worker (2 to speed up); without one the
  queue does not advance. Economy tests.
- [x] **F4-05 Repair.** `RepairCommand` order: the worker repairs damaged buildings and machines
  (cost/time to be defined); auto-repair button for nearby idle workers.
  Economy/combat tests. **Encyclopedia note:** repairs buildings; machine/vehicle repair arrives with F4-35.
- [x] **F4-06 Hunting.** 2D animal nodes (`kind: "hunt"`, sprite and amount) that workers
  gather as food; `HuntCommand` order and rendering in `ViewSync`. Tests.
- [x] **F4-07 Per-race warehouses.** Lacedaemonians: global warehouse for all 3 resources (current).
  Persians and Egyptians: separate wood warehouse and food warehouse; gold capacity depends
  on the main building. Dropoffs per resource. Tests. **Encyclopedia:** Sparta = gold/wood Warehouse + Granary; Persia and Egypt = separate wood and food warehouses; gold capacity according to main center (see `11-encyclopedia-and-gap.md` §1.3/§3.3).
- [x] **F4-08 Per-race worker slots.** Lacedaemonian farm 3; Persian sheepfold 2; Egyptian oasis
  4; gold refinery/sieve 3/4; data and tests. **Encyclopedia:** Spartan Farm **3**, Persian Sheepfold **2**, Persian Refinery **3**, Egyptian Oasis **4**, Egyptian Sieve **4**; correct farm (2→3) and sieve (3→4).
- [x] **F4-09 Building upgrades and requirements.** Acropolis→Palace chain (and equivalents),
  Fire Altar→Sanctuary, Pinfold→animal farm; technology/building requirements to
  build; upgrade cost/time; `PlaceBuildingCommand`/new `UpgradeBuildingCommand`. Tests. **Encyclopedia:** confirmed chains: Acropolis→Palace, House of the Pharaoh→Palace of the Pharaoh, Fire Altar→Sanctuary, camel pen→war animal farm; Tachara has no confirmed palace upgrade in the source.
- [x] **F4-10 Manual weapon switching in combat.** Button/shortcut to toggle primary/secondary on
  selected units (in addition to automatic range-based choice). Combat tests.
- [x] **F4-11 Idle worker management.** Idle list/button, Tab to cycle, and configurable
  auto-assignment priorities. UI/logic tests.

### 4.2 Playable factions

- [x] **F4-20 Playable Persians.** `PlayerState` with slaves recruitable at the Tachara; Persian
  buildings from the design (sheepfold, refinery, armory, foundries, drafting room, ritual hall, fire
  altar/sanctuary, pinfold/war animal farm, stud, healer's hut, war house, ballista,
  war school and archery range); full roster (Kara, Noble, Immortal + support + machines);
  sprites, data, validation, tests and faction tutorial. **Encyclopedia:** full Persian catalog: Kara/Noble/Immortal + Fire Acolyte and Healer; Armory, Smelting Furnaces, Drafting Room, Stud, camel pen→war animal farm, War School, Archery Range, Healer's Hut, Ritual Hall, Fire Altar→Sanctuary, War House, Ballista, no harbor (coastal construction). See `11` §1.5.
- [x] **F4-21 Playable Egyptians.** House of the Pharaoh, separate warehouses, gold sieve, oasis, temple,
  house of weapons, house of knowledge, stable, barracks, archery range, assault camp,
  siege workshop, shipyard and obelisk; base units (Nubian mercenary, Mighty Nadsez, Pharaoh's guard)
  + priests (Horus, Anubis, Bast) + machines; sprites, data, tests. **Encyclopedia:** Egyptian catalog: Nubian Mercenary, Mighty Nadsez, Pharaoh's Guard, Horus, Anubis, Bast/panther; House of the Pharaoh→Palace, food and wood warehouses, House of Weapons, House of Knowledge, Horse Shed, Temple, Barracks, Archery Range, Assault Camp, Siege Workshop, Shipyard, Obelisk. See `11` §1.5.
- [x] **F4-22 Faction heroes.** (partial: Xerxes and Inaros with their own abilities; Inaros is our own addition, not confirmed as a hero in the original) Persian and Egyptian heroes with their own abilities and levels; only Leonidas and Xerxes are confirmed as heroes in the encyclopedia; tests. **Encyclopedia adjustment:** only **Leonidas** and **Xerxes** are confirmed as playable heroes; Pausanias, Demaratus, Mardonius, Inaros, Megabizus… are narrative characters with no confirmed hero role. Egyptian Inaros is our own decision (see D-15 in `08`); do not automatically turn all characters into heroes.
- [x] **F4-23 Faction differentials.** (partial: own abilities/slots and per-faction data; per-race warehouses and building auras pending) Building auras (Sanctuary), Obelisk (slow),
  gathering/construction bonuses, own costs and times; balance between the 3
  factions; comparison tests. **Encyclopedia:** named technologies: `Spartiate Mobilization`, `Hoplite Training`, `Sharpshooting`, `Dual-sword Combat`, `Aishma`, `Spirit Shift`, `Strength of Nile`, `Fire Breath`, `Improved Balance`; magnitudes not published, define own values.

### 4.3 Advanced combat systems

- [x] **F4-30 2D fog of war.** `VisibilityGrid` per player (unknown/explored/visible),
  sight radii, rendering with `UiBatch` overlay and minimap, hiding non-visible enemies,
  target acquisition conditioned by visibility; simulation and render tests.
- [x] **F4-31 Hero abilities.** On leveling up, choose 1 of 3 abilities (data
  `HeroSkillDef`: id, level, name, description, effect); choice UI; permanent effects
  (e.g. +10 % melee damage to nearby troops); `ChooseHeroSkillCommand` command; tests.
- [x] **F4-32 Reviving heroes.** Cost at the main building, respawn; mission with "if the hero
  dies, defeat"; mission tests.
- [x] **F4-33 Support units and their abilities.** Mystery (heal + vision), Fire Acolyte
  (area orb), Healer (healing tent + hawk/vision), Priest of Horus (blind + burn),
  Priest of Anubis (reduce armor + poison), Priestess of Bast (heal + summon panther);
  ability command, targets, cooldowns, upgrade research; tests. **Encyclopedia:** documented assignment: Mystery (Spartan Oracle), Healer (Persian Healer's Hut), Fire Acolyte (Persian Ritual Hall), Horus/Anubis/Bast (Egyptian Temple). Reassign units that today are in provisional factions/buildings.
- [x] **F4-34 States and area damage.** `StatusEffect` (duration, type, magnitude): poison, burn,
  blindness, slowing, armor/damage/speed buff/debuff; circular area damage;
  `StatusAppliedEvent`/`AreaDamageEvent`; tests.
- [x] **F4-35 Crewed and capturable siege machines.** Catapult (2 operators), launching machine
  (area), siege tower (crosses walls, 2 operators + 4 passengers), chariot and battle
  chariot (driver + passengers, ram), battering ram with operators; `CrewCommand`; unmanned machine
  inert and capturable; tests.
- [x] **F4-36 Mount animals and capture.** Horse (1), camel (2), elephant (2), war elephant
  (4); `MountCommand`/`DismountCommand`; only allowed weapons; ram with self-damage;
  elephant death with nearby damage; capturable animals; breeding farms; tests.
- [x] **F4-37 Stationary weapons and assault.** Ballista, stationary shields/bows, siege
  ladders; mount/dismount; ballista consumes wood; tests.
- [x] **F4-38 Walls, gates and traps.** Wooden walls (weak to fire) and stone as
  1-cell buildings with grid blocking; gates passable for the owner; stake/stone traps;
  wall attacks; pathfinding and combat tests.
- [x] **F4-39 Naval and transport.** Shipyard/harbor next to water (Persians build on the shore);
  bireme/trireme/barge; navigation through water cells; embark/disembark on shores;
  boarding/capture; long-range machines against ships; tests.

### 4.4 Missions, campaigns and modes

- [x] **F4-40 Extend `MissionDef`.** Triggers (`time`, `areaEntered`, `unitKilled`,
  `buildingDestroyed`, `objectiveState`), actions (`spawnWave`, `message/dialogue`, `reward`,
  `addObjective`, `completeObjective`, `endMission`), new objectives (`KillHero`, `SurviveTime`,
  `Escort`, `CaptureArea`), sequential objectives, waves/reinforcements by trigger, difficulty.
- [x] **F4-41 `MissionRuntime` with triggers and sequential objectives.** Deterministic evaluation,
  events and validation (extended `ValidateMission`) + tests.
- [x] **F4-42 Campaigns.** (partial: 3 playable missions, one per faction, on the same map; campaign chains and more missions missing) 3 independent campaigns (Egypt, Persia, Sparta), minimum 3–5 missions
  per faction (final goal 9/8/9); own texts and dialogues inspired by history; mission
  tests for each objective.
- [x] **F4-43 Campaign/mission selection and profile.** (partial: prior faction selector, mission menu, remembered mission and completed ones in profile; unlocking and campaigns pending) Faction screen (Spartans/Egyptians/Persians), campaigns, locked/
  unlocked missions, progress saved in local profile; unlock logic tests.
- [x] **F4-44 Configurable skirmish.** Map, faction, 0–8 players according to capacity (AI/open), teams 1–4 and difficulty;
  reuses `SimWorld.Create(MissionDef)` with a mission generated on the fly; tests.
- [x] **F4-45 New maps.** 12 unique campaign maps and 12 public custom templates (9 documented + 3 special), plus the Debug-only testing template (`testing_grounds`), with their own layout, size, nodes and themed decoration (25 `mapId`, 748 chunks; the testing one is only exposed in Debug).
  decoration and AI settings; generated/validated with `docs/scripts/macos/generate_assets.py`.

### 4.5 Artificial intelligence

- [x] **F4-50 Economic AI.** (partial: `EconomicMode` mode with workers, warehouse/farm/mine/barracks construction, assignment and real gathering; current missions still use scripted income by default)  Workers, resource assignment, build order, upgrades and
  upkeep; no magic income; headless economic growth tests.
- [x] **F4-51 Military AI.** (partial: fixed composition and waves; adaptation, stances/formations, retreat and siege/support use missing)  Adaptive composition, grouping, stances/formations, attack,
  defense, retreat/fallback, support/siege use; scenario tests.
- [x] **F4-52 Difficulties and scripting.** Easy/normal/hard (multipliers, reaction time,
  aggressiveness); waves and reinforcements by trigger; player announcements; tests. **Done:** difficulty profiles
  in `AiConfig`/`AiDirector` (income, delay and wave size, training cadence,
  unit cap), mission triggers already operational; difficulty selection on the
  skirmish screen pending within F4-44.
- [x] **F4-53 AI for all 3 factions.** Per-faction building/unit data used by
  `AiDirector`; tests that each faction trains and attacks correctly.

### 4.6 Complete 2D interface

- [x] **F4-60 Portrait, icons and sheet.** 2D portrait of the selected unit/building, resource,
  equipment and command icons; sheet with stats and loadout.
- [x] **F4-61 Modifiers and groups.** `KeyEventInfo` with Shift/Ctrl/Alt (engine task F4-90);
  additive selection (Shift), same type (Ctrl/double click), remove (Shift+click), Ctrl+1–9 groups and
  1–9 selection, group bar; Alt to show all health bars; logic tests.
- [x] **F4-62 Complete minimap.** (partial: fog, hiding and node markers already integrated) Fog of war, objective markers (yellow), events
  (green), attacks (red), clicking notifications to jump to the event location, idle workers.
- [x] **F4-63 Screens.** Main menu with profile, faction selection with banners, campaign/mission selection with illustration and
  story, narrative loading, custom game with the 9 documented maps plus the Debug-only testing grounds, options
  (video/audio/game/controls), load, credits, networked multiplayer for up to 4 players, tactical pause, help/F12 and
  results; own procedural art and automated captures per screen (see `12-original-interface.md`).
  **Note:** real game saving is still in F5-01 and key remapping in F5-07.
- [x] **F4-64 Technology tree and queues.** Visual technology/equipment panel with states
  (available, researching, researched, crafting, crafted), full queue with progress and
  cancellation.
- [x] **F4-65 Order feedback.** (partial: destination markers, minimap ping, contextual and idle notices; Shift queue and patrol missing) Destination/attack/gathering/construction markers in the
  world, contextual cursors, Shift order queue, patrol, idle worker notices.
- [x] **F4-66 Localization.** UI texts, notices, help, tooltips and wiki out of code
  (`Assets/Data/strings-{en,es,fr}.json`, 1181 identical keys); data and missions with
  trilingual texts `{ "en": …, "es": …, "fr": … }` (`LocalizedText`) or `FromKey` keys; `Loc` over
  `Alis.Extension.Language.Translator` (`JsonTranslationProvider` AOT-safe + `TranslationManager`)
  with English by default and fallback, hot-switching with `EN`/`ES`/`FR` buttons, `L` key
  (cycle) or `ALIS_RTS_LANG=en|es|fr`; `AlertEvent`/`MissionEndedEvent` store key + arguments
  and resolve in the active language; `HudController` without game literals. Language
  persistence is stored in the profile. Campaign dialogues use
  `Alis.Extension.Language.Dialogue` and `campaign_dialogues.json`; the bitmap font covers the
  French glyphs. **Note:** F5-02 covers remapping and more settings.

### 4.7 Audio

- [x] **F4-70 Audio system.** Reusable module `Alis.Core.Audio` with `AudioMixer` (buses
  master/music/ambience/effects/voices + *mute*), `AudioLibrary`/`AudioClip`, `AudioEngine` (voice pool,
  *cooldowns*, priority, positional attenuation, handles) and `MusicDirector` (states with
  overlap); `GameAudio`/`AudioCatalog` facade in the sample, no simulation SFX while paused and with
  persistent options; engine tests (693) and catalog/facade logic tests.
- [x] **F4-71 Game SFX.** Interface, selection, faction orders and confirmations, combat
  (sword/spear/shield/bow/deaths/hero/siege), construction, work completed, gathering, sale/
  looting, research/crafting, abilities, wave, objectives, alerts and visible activity
  (work, hammering, fire on damaged buildings).
- [x] **F4-72 Music and ambience.** Menu theme, campaign theme, three narrative loads per
  faction, calm/tense/war adaptive music based on combat heat, victory/defeat and map
  ambiences (coast/desert/Nile); **289 own WAVs** (166 base with `docs/scripts/macos/generate_audio_assets.py`
  + 123 EN/ES/FR cinematic narrations with neural voices and `docs/scripts/macos/generate_cinematic_audio.py`)
  (legacy WAVs in `Assets/Sounds/` remain unused). Detail in `13-audio.md`.

### 4.8 2D art

- [x] **F4-80 Sprites for all new content.** Persian and Egyptian units and buildings,
  machines, mounts, ships, walls/traps, stationary weapons; portraits and icons (see inventory
  in `05-2d-rendering-and-assets.md` §4.3).
- [x] **F4-81 Frame animations.** Procedural directional UV sheets for the 67 units
  (6×30 = 6 clips × 5 canonical views S/SE/E/NE/N mirrored to 8 directions; idle, walk,
  attack, work/gather/build, die, cast; battering ram and panther included), the 70
  buildings (58 standard 4×8 = 2 clips × 4 2.5D idle/active facades with banners, torches,
  smoke, forge, crops, oasis, arrows…, and 12 wall/gate/tower link sheets 4×32 with
  16 neighbor masks and 2 states),
  construction work, trees/gold/hunting/water/arrow and 24 effects/tools/states in
  `fx_world.bmp` (165 sheets + 4×24 atlas); `ViewSync` synchronizes impacts with frames and attaches states/auras/smoke/fire;
  pulsing selection and hit flash in the HUD; `Sprite` UV tests and
  `AnimationTests`. No texture reload per frame (the sheet is uploaded once). Detail in
  `14-animations.md`.
- [x] **F4-82 2D effects.** Impacts, hit arcs, auras, smoke/dust, fire, poison, healing,
  projectiles (arrow, stone, orb), ship debris.

> **v1.0 extra (2026-12-21):** wiki/encyclopedia in 7 chapters and 193 trilingual entries
> (`GameScreen.Wiki`, F2/menu/pause/HUD), 244 32×32 icons redrawn with supersampling and 128
> 96×96 portraits, 748 terrain chunks (25 layouts: 24 public + Debug testing grounds) and a fix to `Image.LoadFromStream` (offset
> `pixelDataOffset`) that removes the 5 px per-row shift/crop in all BMPs.
> **Trilingual extension:** English/Spanish/French (1181 keys), ids/assets/data with English names,
> `JsonTranslationProvider` + `DialogManager` (text resolver and `NextDialogId`),
> campaign dialogues on the loading screen and 141 glyphs in `BitmapFontData`.
- [x] **F4-83 Decide the fate of the extra assets.** Review the unintegrated folders
  (`Sprites/UI`, `Enemys`, `Town`, `Dungeons`, `Sounds`…) by style and license; reuse as a base
  for UI/effects or remove them from the sample. Document the decision in `08-risks-and-decisions.md`.

### 4.9 Engine (support for Phase 4)

- [x] **F4-90 Keyboard modifiers.** Add `Shift/Ctrl/Alt` to `KeyEventInfo` and platform
  polling; engine tests.
- [x] **F4-91 `Sprite` with source rect and tint.** (partial: per-frame UV rect implemented and
  tested in `Sprite.SetUvRect`/`SetSheetFrame`; per-shader tint missing) Optional (recommended for
  team variants and effects); tests.
- [x] **F4-92 Simulation optimization.** Broadphase and AABB/raycast queries from `Alis.Core.Physic`
  for acquisition/auras/walkable line, unit separation sensor, per-tick aura cache
  and elimination of allocations in the hot loop; performance tests ≤4 ms with 500 units
  + 200 buildings.
- [x] **F4-93 Efficient terrain (optional).** Tilemap or instancing if maps/performance
  targets require it.

---

## Phase 5 — Polish and release

- [x] **F5-01 Save and load game** (versioned JSON, `SimWorld.FromSave`, roundtrip with
  equal `SimHash` and same later evolution).
- [x] **F5-02 Persistent options and profile** (partial: options screen and JSON profile with language, difficulty, mission, completed missions, 5 volumes + per-category mutes, brightness, camera speed, quality and health bars; key remapping and more video settings missing) in the user data directory.
- [x] **F5-03 Balance with telemetry** (headless simulations, game times, dominant
  compositions, cost/time adjustments).
- [x] **F5-04 Performance and memory** (budget: 500 units + 200 buildings, tick ≤ 4 ms,
  30/60/120 selectable FPS in Options → Video; OpenGL pointer cache, shared sprite textures,
  GL state reused across sprite passes, sampler/glyph and clip caches;
  precise limiter with `Stopwatch` and driver vsync disabled on macOS).
- [x] **F5-05 Texture management** (free when replacing sprites, deleting views and restarting;
  review known GL errors).
- [x] **F5-06 Final visual polish** (animations, effects, screen transitions, art
  consistency).
- [x] **F5-07 Accessibility and quality of life** (key remapping, UI scaling, tutorial, clear
  texts, pause on focus loss, optional autosave).
- [x] **F5-08 Packaging and CI** (net8/net10 builds, macOS/Windows/Linux, icons, executable,
  native AOT publish `dotnet publish -c Release -r <rid>`, verification of embedded assets and
  of the AOT binary launch).
- [x] **F5-09 Final documentation** (game README, manual, this plan up to date, data guide).
- [x] **F5-10 v1.0 release criteria** (checklist from the success table of `00-vision-and-scope.md`).

## Phase 6 — Post-1.0

- [x] **F6-01 Networked multiplayer** (WebSocket host/guest rooms with `Alis.Extension.Network`, synchronized lobby/chat and deterministic lockstep for up to 4 players; real loopback tests and captures of `mp-create`/`mp-join`/`mp-room`).
- [ ] **F6-02 Map and mission editor** (paint terrain, nodes, buildings, objectives, triggers).
- [ ] **F6-03 More content** (extra missions, optional factions/units).
- [ ] **F6-04 Mods** (data external to the executable).

---

## Scope adjustments from the documentary Encyclopedia (20/12/2026)

The new source (`original_game/Ancient_Wars_Sparta_Documentary_Encyclopedia.pdf`) confirms and
details the Phase 4 systems. The full analysis is in
[`11-encyclopedia-and-gap.md`](11-encyclopedia-and-gap.md); decisions affecting the plan:

- **Exact capabilities:** Spartan Farm 3, Persian Sheepfold 2, Persian Refinery 3, Egyptian Oasis 4,
  Egyptian Sieve 4; the Spartan mine has no documented figure. Correct `farm` (2→3) and
  `gold_sieve` (3→4) within F4-08.
- **Supports per faction:** Mystery → Oracle (Sparta); Healer and Fire Acolyte → Persia;
  Horus, Anubis and Bast → Egypt. Correct F4-33/F4-20/F4-21 data.
- **Documented base classes:** Sparta Psiloi/**Spartiate**/Hoplite; Persia Kara/Noble/Immortal;
  Egypt Nubian Mercenary/**Mighty Nadsez**/Pharaoh's Guard. Map `perieco`→Spartiate and add
  Mighty Nadsez; current archers are design variants, not new base classes.
- **Confirmed building upgrades:** Acropolis→Palace, House of the Pharaoh→Palace of the Pharaoh,
  Fire Altar→Sanctuary, camel pen→war animal farm. F4-09 must cover them
  with `UpgradeBuildingCommand`.
- **Heroes and veterans:** heroes of **6 levels** with progressive abilities (only Leonidas and
  Xerxes confirmed as heroes; Inaros is own content D-15); ordinary warriors with **3
  veteran levels** (new within F4-22/F4-31).
- **Equipment:** one- and two-handed weapons with incompatible shield; sale of recovered loot at half
  value (individually or in batches of 5) within F4-03; shaft/sword/projectile/shield/axe families.
- **Campaigns:** 26 documented positions (9/8/9) and 13 identified titles; keep the goal
  of 3–5 missions per faction as the v1.0 minimum (F4-42/F4-45).
- **Original controls:** add compatibility/aliases for A/M/P/S/K (attack/move/patrol/
  stop/destroy), B/V/N (build), C/R (gather/repair or designer), E/G/U (mount,
  stationary, gates/fire), F/T (formation/stance) and **Shift+right-click** to chain
  orders (F4-65/F5-07).
- **Evidence limits:** `ND` figures or missions are not invented; the music (27 album tracks)
  and graphic resources of the original **are not copied** (F4-70…F4-83 use own content).

---

## Prioritized backlog (state after v1.0)

> Current state: **98 tasks done · 3 pending** (F4 53/53 · F5 10/10 · F6 1/4; **561 sample tests** on `net8.0` and `net10.0` + **1151 from the `Alis.Extension.Network` module** + 180 from Translator + 151 from Dialogue + 693 from the audio module; `browser-wasm` web export and `osx-arm64` AOT verified). The remaining post-1.0 tasks (`F6-02`…`F6-04`: editor, more content and mods) are documented as future work; `F6-01` (networked multiplayer) is complete.

| Priority | Task | State |
|---|---|---|
| **P0** | Documented catalog of the 3 factions (16 equipment, 14 technologies, 70 buildings, 67 units, 12 missions) | ✅ Done (`F4-20/21/22/23`) |
| **P0** | Crewed/capturable machines, stationary weapons, walls, gates and traps | ✅ Done (`F4-35/37/38`) |
| **P1** | Animals/mounts/chariots and naval/transport | ✅ Done (`F4-36/39`) |
| **P1** | 3 campaigns of 4 missions (12), profile/unlocking, skirmish 0–8 players by map and 12 own maps + 12 unique custom maps | ✅ Done (`F4-42/43/44/45`) |
| **P1** | Economic AI by default, adaptive military AI/retreat/support/siege and the 3 factions | ✅ Done (`F4-50/51/53`) |
| **P1** | Versioned JSON save/load, options/remap, UI scaling, tutorial, autosave | ✅ Done (`F5-01/02/07`) |
| **P2** | Portrait/icons/sheet, art and animations for all new content, extra effects | ✅ Done (`F4-60/80/81/82/83`) |
| **P2** | Sprite tint, `Alis.Core.Physic` physics/broadphase and aura cache, performance budget, weather/fire, release and documentation | ✅ Done (`F4-91/92/93`, `F5-03`…`F5-10`) |
| **P0 (quality)** | Fix the startup of the `Alis.Core.Graphic.Test` suite (StartupHook) | Outside the sample; documented as engine debt |
| **Post-1.0** | Networked multiplayer (done), map/mission editor, more content and mods | 🟡 `F6-01` ✅; `F6-02`…`F6-04` pending |

### Recommended next step

The v1.0 sample is complete according to the agreed scope; the release checklist and summarized
manual are in [`15-v1-release.md`](15-v1-release.md). After 1.0, the map/mission
editor, extra content and external mods remain (`F6-02`…`F6-04`); networked multiplayer (`F6-01`) is already implemented.
