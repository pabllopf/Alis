# 15 — v1.0 release: manual, release, and post-1.0 debt

> **Date:** 2026-12-21 · **Status:** sample v1.0 complete (98/101 tasks; the 3 remaining are
> `F6-02`…`F6-04`, post-1.0; `F6-01` network multiplayer completed) · **Tests:** 561/561 sample (`net8.0` and `net10.0`), 1151/1151 `Alis.Extension.Network`, 4681/4681 `Alis.Core.Physic`, 180/180 Translator, 151/151 Dialogue, 693/693 audio,
> `Sprite` UV/tint/contrast, viewport, and `UiBatch.Transform` in the engine · **Trilingual wiki:** 7 chapters,
> 193 EN/ES/FR entries, F2/menu/pause/HUD; 460 UI BMPs, 748 terrain chunks, 165 animation sheets, and 141 font glyphs.
> **Art:** pixel-art pass with 67 units of 48/56/64 px, 70 buildings detailed per faction, and redrawn props/effects (`docs/scripts/macos/game_art.py`, `ArtScaleTests`).

<p align="center"><img src="screenshoots/01_main_menu.png" alt="Ancient Wars: Sparta main menu" width="760"><br><sub>Ancient Wars: Sparta — main menu.</sub></p>

<p align="center"><img src="screenshoots/14_gameplay_combat.png" alt="Real-time combat" width="760"><br><sub>Real-time combat with full HUD.</sub></p>



---

### Trailers and screenshot gallery

- **Trailers** in [`videos/`](videos/README.md): **launch campaign with 6 localized EN/ES spots**
  of `15 s`, `30 s`, and `60 s`
  ([`15 s EN`](videos/ancient_wars_sparta_trailer_15s_en.mp4) · [`15 s ES`](videos/ancient_wars_sparta_trailer_15s_es.mp4) ·
  [`30 s EN`](videos/ancient_wars_sparta_trailer_30s_en.mp4) · [`30 s ES`](videos/ancient_wars_sparta_trailer_30s_es.mp4) ·
  [`60 s EN`](videos/ancient_wars_sparta_trailer_60s_en.mp4) · [`60 s ES`](videos/ancient_wars_sparta_trailer_60s_es.mp4))
  with **exclusive original epic soundtrack** (`videos/audio/`), in addition to the 3 original
  documentation trailers (`15/30/60 s`). All in 1920×1080, 30 fps, H.264/AAC `+faststart`.
- **20 real gameplay captures** in [`screenshoots/`](screenshoots/README.md)
  (menu, faction, campaign, cinematic, custom game, options, wiki, save, gameplay,
  economy, march, combat, hero, naval, diplomacy, F12 log, pause, and designer).

---

## 1. Quick manual

### 1.1 Startup

```bash
dotnet run --project 2_Application/Alis/samples/alis.sample.ancient.wars.sparta/src/Alis.Sample.Ancient.Wars.Sparta.csproj -f net10.0
```

Requirements: .NET 8 or 10 and OpenGL 3.3 on macOS, Windows, or Linux. The executable includes its own icon
(`Assets/Icon/app.ico`), data and assets embedded in `assets.pack`, and profile in the user data directory
(`ALIS_RTS_PROFILE` changes it; `ALIS_RTS_SAVE_DIR` changes saves).

Window size is saved in the profile (6 resolutions between 1024×768 and 2560×1440) and can be
forced at startup with `ALIS_RTS_RESOLUTION=WxH`; front-end screens keep 1280×720 with
letterbox, and gameplay adapts HUD, camera, world, and pointer to the window.

Main automation variables: `ALIS_RTS_SCREEN=main|profile|faction|campaign|campaign-missions|loading|custom|options|load|credits|multiplayer|game|pause|designer|wiki` (`faction`/`campaign` open the faction selector; `campaign-missions` the mission selector),
`ALIS_RTS_RESOLUTION=1024x768|1280x720|1366x768|1600x900|1920x1080|2560x1440`, `ALIS_RTS_OPTIONS_TAB=0..4`, `ALIS_RTS_WIKI_CAT=0..6`, `ALIS_RTS_WIKI_ENTRY=<index>`, `ALIS_RTS_MISSION=<id>`,
`ALIS_RTS_LANG=en|es|fr`, `ALIS_RTS_PROFILE`, `ALIS_RTS_SHOT`, `ALIS_RTS_SHOT_FRAME`, `ALIS_RTS_DEMO=1`, `ALIS_RTS_NO_AUDIO=1`.

### 1.2 Game modes

- **Campaigns:** 3 independent chains (Lacedaemonians, Persians, Egyptians) of **4 missions** each
  (12 total), each with its own map (56×40 or 48×40): pass, Persian heartland, Nile valley, coasts, deserts, plains, and islands. The first
  mission is available; each victory unlocks the next and is saved in the profile. A
  player first chooses the faction (Spartans, Egyptians, or Persians), and then the campaign/mission selector
  shows lock (`[Locked]`/`[Bloqueada]`) and completed (`[OK]`).
- **Skirmish (Custom Game):** choose map (9 documented maps, 3 special maps, and, only in a
  Debug build, the 72×56 testing ground; public ones with their own template, size, and decoration:
  40×32–56×40), faction,
  difficulty (easy/normal/hard), **number of AI rivals (0 to capacity−1, up to 7)**, and
  **open slots** respecting each map's original capacity: 8 slots in Waterway and
  Thirst, 6 in Six Roads, 4 in Oasis/Archipelago/Ancient Sign, and 2 in Over the River/Lake of
  War/Eternal Enmity. The table shows a human row and up to seven AI/slot rows with race,
  color, and team (1–4). With 0 rivals, a two-minute survival scenario is played (or a free
  24 h mode on the testing ground); with
  1–7 AI, a validated mission is generated at runtime (`SkirmishBuilder`), with a base and barracks for each
  player and an AI director per opponent. In Debug, the testing ground replaces the minimum base
  with all buildings and units of the chosen faction, with crew and ships, abundant resources,
  and all technologies/equipment unlocked.
- **Load:** 6 versioned JSON slots; shows mission, time, and `SimHash`. In tactical pause it
  saves to the first free slot (or slot 1 if they are full); optionally autosaves to
  slot 6 on victory (`Opciones → Juego → Autoguardado`).
- **Network multiplayer:** real WebSocket room over `Alis.Extension.Network` for up to **4 players** (host/guests + AI): editable listen/server address, room polling, synchronized lobby/Ready/teams/chat, battle start with a validated multiplayer mission and deterministic command lockstep; in-game All/Allies chat and disconnect detection. In the browser, the limitation of listen sockets is reported.

### 1.3 Default controls (all remappable in `Opciones → Controles`)

| Action | Key | Action | Key |
|---|---|---|---|
| Pause | `Espacio` | Speed 1×/2×/4× | `T` |
| ES/EN language | `L` | Mute audio | `N` |
| Attack-move | `A` | Patrol | `P` |
| Stop | `S` | Change weapon | `V` |
| Next idle worker | `Tab` | Missions | `M` |
| Aggressive/defensive/hold/passive stance | `Q`/`E`/`H`/`F` | Line/column/free formation | `Z`/`X`/`C` |
| Help | `F1` | Debug | `F3` |
| Event log | `F12` | Wiki / Encyclopedia | `F2` |
| Cancel | `Esc` | | |

Each action cycles through free keys (A–Z, Space, Tab, F1–F12) without duplicates; the profile is
normalized on load. Camera with `WASD`/arrows and middle button/wheel; selection with click,
drag, `Shift`/`Ctrl` + click/double-click, groups `Ctrl+1–9` / `1–9`; `Alt` shows health
bars; right-click gives contextual orders; `Shift+right-click` chains destinations.

### 1.4 Factions, buildings, and units

- **Lacedaemonians:** Acropolis→Palace, Warehouse, Granary, Farm (3 slots), Mine, Barracks, Shooting
  range, Workshop, Forge, Arena, Gymnasium, Siege workshop→Machine workshop, Stables, Oracle,
  Harbor (coast), wooden/stone walls, gate, and traps. Units: Helot, Psiloi, Spartiate
  (`spartiate`), Hoplite, Flautist, Mystery, Leonidas, Horse, Chariot, Battle chariot, Ram,
  Catapult, Siege tower, Ladders, stationary Shield/Bow, Barge, Bireme, and Trireme.
- **Persians:** Tachara, Persian barracks, Sheepfold, Refinery, Drafting room (ships/ram on coast),
  Armory, Smelting furnaces, Stud, Camel pen→War animal farm, War
  school, Ritual hall, Healer's hut, Temple, Fire altar→Sanctuary, War house,
  walls/gate/traps. Units: Slave, Kara, Noble, Immortal, Xerxes, Healer, Fire
  acolyte, Persian horse, Racer, Armored Racer, Camel, Elephant, War elephant, Ballista,
  Ram, stationary Ladders/Shield/Bow, Barge, Persian light ship, and heavy ship.
- **Egyptians:** Pharaoh's House→Pharaoh's Palace, wood/food warehouses, Oasis (4), Gold
  sifter (4), House of arms, House of knowledge, Horse shed, Temple, Barracks, Shooting
  range, Assault camp, Siege workshop, Shipyard, Obelisk, walls/gate/traps.
  Units: Nubian, Mighty Nadsez, Pharaoh's Guard, Inaros, Egyptian archer, Horus, Anubis, Bast,
  Panther, Egyptian horse, Heavy battle chariot, Ram, Launcher machine, stationary Ladders/Shield/Bow,
  Barge, Egyptian light ship, and heavy ship.
- **Technologies:** 14 total, including the 9 documented with their own names (Spartiate
  Mobilization, Hoplite Training, Sharpshooting, Dual-sword Combat, Aishma, Spirit
  Shift, Strength of Nile, Fire Breath, Improved Balance), with requirements and own effects
  (armor, melee/ranged/siege damage, speed, vision, abilities,
  construction, and upkeep).
- **Auras and equipment:** Sanctuary heals and empowers allies; Obelisk slows enemies. 16 equipment pieces in
  polearm/sword/projectile/shield/axe/siege families; two-handed weapons incompatible with shields;
  3-slot designer with variable cost/time and loot.

### 1.5 Advanced systems

- **Crew and capture:** machines (`crewRequired`: ram 2, catapult 2, tower 2, launcher
  machine 2, ballista/ladders/stationary weapons 1) need operators assigned with
  `CrewCommand` (soldiers/workers nearby). Without crew they remain inert and an attacker can
  **capture them**; if the operators die, the machine is left empty. Ships require at least one
  occupant to move. Wounded animals without a rider can be captured with workers.
- **Mounts and transport:** `MountCommand`/`DismountCommand` for horses/racer/camels/
  elephants; `EmbarkCommand`/`DisembarkCommand` for chariots, towers, barges, and ships;
  passengers are hidden and move with the transport; when the transport dies its
  occupants and crew die. Elephants explode on death (area damage).
- **Stationary weapons and siege:** zero speed, need an operator; the ballista consumes 1
  wood per shot; catapult/launcher machine fire stones with area damage (the Egyptian one
  can hurt allies); tower/ladders cross walls.
- **Walls, gates, and traps:** wooden walls (vulnerable to fire, burn and spread the
  fire downwind) and stone walls block passage; gates only let their owner through;
  traps damage the enemy that steps on their cell and are consumed.
- **Naval:** barges/ships move only on water (`~`), are built at coastal Harbor/Shipyard
  (Persia from `sala_de_trazado` near the coast), embark/disembark on the shore,
  have ram/repeater weapons, and suffer boarding/capture if they are left empty.
- **Weather:** `clear/rain/snow/dust` (rain/snow/dust slightly reduce land speed,
  and rain slows fire), directional wind for fires, and deterministic
  rain/snow/dust/sea-swell overlay + visual day-night cycle.

### 1.6 Saving, options, and accessibility

- **Save/load:** JSON v1 format with metadata and full state; the roundtrip reproduces
  exactly `SimHash` and subsequent evolution (including AI, queues, pathfinding, and visibility).
- **Options:** Video (quality, **FPS limit 30/60/120**, resolution for windowed mode, **display mode Fullscreen by
  default / Windowed**, brightness, camera speed, UI scale 0.8–1.3×), Audio (5
  volumes + 5 mutes + test), Game (difficulty, language, health bars, tutorial
  hints, autosave, pause on focus loss), Controls (remap of 19 actions).
- **Tutorial:** contextual hints during the first 110 s (can be disabled).
- **Wiki / Encyclopedia (`GameScreen.Wiki`):** 7 chapters (Units, Buildings, Technologies,
  Equipment, Factions, Missions, Guide) with 193 entries generated from the JSON and the
  trilingual tables: descriptions, costs/times, stats, weapons/shields, abilities and effects,
  requirements, faction bonus, starting forces, objectives with rewards, AI composition/waves,
  and 11 system guides. Scrollable list with thumbnails, entry with 96×96 portrait or
  icon, detail scrolling, keyboard/mouse navigation, and access from the main
  menu, pause, HUD, or `F2`.

---

## 2. v1.0 criteria checklist (`F5-10`)

| Criterion from `00-vision-and-scope.md` / plan | Evidence | Status |
|---|---|---|
| 3 playable factions with complete own catalog | 3 factions, 16 equipment pieces, 14 technologies, 70 buildings, 67 units; validation and tests | ✅ |
| Minimum 3–5 missions per faction and own maps | 4 per faction = 12 missions on 12 unique maps + 12 public custom/special templates (+1 Debug-only testing) with themed decoration | ✅ |
| Economy, workers, warehouses, designer, loot, queues, repair, research/crafting | Sim + `EconomyTests`, `UnitDesignerTests`, `StorageTests`, `UpgradeTests`, `QueueAndFeedbackTests` | ✅ |
| Combat, stances, formations, veterans, heroes, support, states/area | Sim + `CombatTests`, `SupportAbilityTests`, `HeroSkillTests`, `VeterancyTests`, `ReviveHeroTests` | ✅ |
| Siege with crew/capture, stationary weapons, walls/gates/traps, mounts, and naval | `SimWorld.Transport`, `SimWorld.Weather`, `TransportAndSiegeTests` | ✅ |
| Economic AI by default, adaptive military AI, retreat, support/siege, 3 factions | `AiDirector`, `AiAdaptiveTests`, `BalanceTelemetryTests` | ✅ |
| Configurable skirmish 0–8 players depending on map and campaign progression | `SkirmishBuilder`, `MissionCatalog`, `CampaignTests` | ✅ |
| Save/load, persistent options, remap, UI scale, tutorial, autosave | `SaveStore`/`SaveState`, `ProfileStore`, `OptionsAndRemapTests`, `SaveStoreTests` | ✅ |
| Complete audio and animations | 289 WAV/693 audio tests; 165 animation sheets and 24-effect atlas | ✅ |
| Complete trilingual wiki / encyclopedia | `WikiCatalog` + `GameScreen.Wiki`: 7 chapters, 193 entries, portraits/icons, and `WikiCatalogTests` | ✅ |
| Trilingual EN/ES/FR interface with parity | 1181 EN/ES/FR keys, `LocTests`, `CampaignDialogueTests` | ✅ |
| Performance budget 500 units + 200 buildings ≤4 ms and 30/60/120 FPS limit | `PerformanceBudgetTests` (`Alis.Core.Physic` physics + aura cache), `GraphicsOptionsTests`, and precise `ContextHandler` pacing | ✅ |
| Native AOT without ALIS/IL diagnostics | `dotnet publish -c Release -f net10.0 -r osx-arm64` + startup/capture | ✅ |
| Cross-platform CI net8/net10 + AOT | `.github/workflows/[ALIS][SAMPLE][ANCIENT_WARS][CI].yml` | ✅ |
| Living documentation and manual | `docs/00`…`15`, sample README, and plan README | ✅ |
| Post-1.0: network multiplayer, editor, more content, mods | `F6-01` completed; `F6-02`…`F6-04` pending | 🟡 partial |

---

## 3. Balance telemetry (`F5-03`)

`Game/Balance/BalanceTelemetry.cs` offers `RunMission(db, missionId, seconds, seed)` and
`RunMirror(db, templateMissionId, faction, difficulty, seconds, seed)`, which run the simulation
headless (AI vs AI with `SkirmishBuilder`/`AiConfig` for both sides) and return `BalanceReport`
with time, ending/victory, dominant composition, casualties, and resources per player. `ToCsv()` produces
a stable line with a header:

```
scenario,seconds,ended,victory,p0_dominant,p0_losses,p0_gold_wood_food,p1_dominant,p1_losses,p1_gold_wood_food
```

The `BalanceTelemetryTests` run `thermopylae` and mirrors of the three factions with
a fixed seed and check bit-for-bit reproducibility of the CSV line; any cost/time adjustment must be compared with this tool before changing it.

---

## 4. Packaging, CI, and AOT (`F5-08`)

```bash
# Tests on both TFMs
dotnet test 2_Application/Alis/samples/alis.sample.ancient.wars.sparta/test/Alis.Sample.Ancient.Wars.Sparta.Test.csproj -f net8.0
dotnet test 2_Application/Alis/samples/alis.sample.ancient.wars.sparta/test/Alis.Sample.Ancient.Wars.Sparta.Test.csproj -f net10.0

# Native publish (macOS arm64; use linux-x64/win-x64 on their OS)
dotnet publish 2_Application/Alis/samples/alis.sample.ancient.wars.sparta/src/Alis.Sample.Ancient.Wars.Sparta.csproj -c Release -f net10.0 -r osx-arm64

# Web publish (WebGL2 + OpenAL + localStorage); serve AppBundle over HTTP
dotnet publish 2_Application/Alis/samples/alis.sample.ancient.wars.sparta/src/Alis.Sample.Ancient.Wars.Sparta.csproj -c Release -f net10.0 -r browser-wasm
cd 2_Application/Alis/samples/alis.sample.ancient.wars.sparta/src/bin/Release/net10.0/browser-wasm/AppBundle
python3 -m http.server 8765   # open http://127.0.0.1:8765/index.html in Chrome/Firefox with WebGL2

# Native smoke test with capture
cd 2_Application/Alis/samples/alis.sample.ancient.wars.sparta/src
ALIS_RTS_DEMO=1 ALIS_RTS_NO_AUDIO=1 ALIS_RTS_SHOT=/tmp/alis_v1.bmp ALIS_RTS_SHOT_FRAME=120 \
  bin/Release/net10.0/osx-arm64/publish/Alis.Sample.Ancient.Wars.Sparta
```

- App icon/`.app` fixed to `Assets/Icon/app.ico` (ApplicationIcon and macOS bundle).
- Web export: the `AppBundle/` bundle (`index.html`, `main.js`, `_framework/`, `app.ico`,
  `app.bmp`) uses WebGL2 and OpenAL via Emscripten, saves profiles/games in `window.localStorage`,
  and is served over HTTP; the UI and internal BMP captures are the same. The
  `browser-wasm` profile only acts with that RID, so native builds keep their AOT intact.
- CI workflow: matrix `ubuntu/windows/macos` × `net8.0/net10.0` and AOT publish for
  `linux-x64`, `win-x64`, `osx-arm64`, with ALIS analyzer checks as errors.
- Known, harmless macOS log: `OpenGL error tras flushBuffer: 0x502` when resizing/closing
  a window; it does not affect rendering or captures.
- Non-blocking engine debt: `Alis.Core.Graphic.Test` has a broken `StartupHook` (suite unrelated
  to the sample); fixing it in an independent engine task is recommended.

---

## 5. Post-1.0 debt (`F6`)

1. **F6-01 Network multiplayer — ✅ completed:** real WebSocket rooms with `Alis.Extension.Network`
   for up to 4 players, generic session messages and `NetworkPayloadMessage`, synchronized lobby/chat,
   team multiplayer missions, and deterministic command lockstep with `SimHash`; loopback tests with 4 worlds, disconnection, and native captures.
2. **F6-02 Map/mission editor:** paint terrain/nodes/buildings and export validated JSON with
   `GameDatabase.ValidateMission`; the current generators serve as a base.
3. **F6-03 More content:** expand the chains toward the 26 documented slots (9/8/9) and
   optional factions/units while maintaining EN/ES/FR parity and procedural assets.
4. **F6-04 Mods:** externalize data/JSON outside `assets.pack` with validated loading and
   user paths, without breaking AOT (ALIS JSON `Alis.Core.Aspect.Data.Json`, no reflection).
