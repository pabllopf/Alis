# Ancient Wars: Sparta — 2D RTS management sample in real time

Official sample of the **Alis** engine that implements a 2D RTS of management and combat set in
Antiquity, inspired by the mechanics of *Ancient Wars: Sparta* but with factions, names, texts,
maps, art and music/effects **100 % original** (Lacedaemonians versus Persians in the pass of
Thermopylae). The game is translated into **English (default), Spanish and French** and the code,
identifiers, asset names and comments are in English; this guide and `docs/` are in Spanish.

> Project: `2_Application/Alis/samples/alis.sample.ancient.wars.sparta/src/Alis.Sample.Ancient.Wars.Sparta.csproj`
> Tests: `2_Application/Alis/samples/alis.sample.ancient.wars.sparta/test/Alis.Sample.Ancient.Wars.Sparta.Test.csproj`
> **Complete and living plan for the game (2D): [`docs/README.md`](docs/README.md)** — this keeps track
> of what has been done, what remains and the status per phase. The **gap against the Documentary
> Encyclopedia of the original and the order of next steps** are in
> [`docs/11-encyclopedia-and-gap.md`](docs/11-encyclopedia-and-gap.md). The entire game lives
> inside the sample; the engine only received a small set of improvements described below (Phase 0).

---

## Gallery and trailers

Actual gameplay trailers (campaign, economy, siege/naval, combat and interface panels) in
[`docs/videos/`](docs/videos/):

| Trailer | Duration | Summary |
|---|---|---|
| [`ancient_wars_sparta_trailer_15s_en.mp4`](docs/videos/ancient_wars_sparta_trailer_15s_en.mp4) · [`_es.mp4`](docs/videos/ancient_wars_sparta_trailer_15s_es.mp4) | 15 s | EN/ES promo spot: walled cities, factions, 67 units, land/naval combat, languages and 4p online. |
| [`ancient_wars_sparta_trailer_30s_en.mp4`](docs/videos/ancient_wars_sparta_trailer_30s_en.mp4) · [`_es.mp4`](docs/videos/ancient_wars_sparta_trailer_30s_es.mp4) | 30 s | EN/ES reveal: factions, 12 campaigns, the 3 walled capitals, units, battles, languages and 4p multiplayer. |
| [`ancient_wars_sparta_trailer_60s_en.mp4`](docs/videos/ancient_wars_sparta_trailer_60s_en.mp4) · [`_es.mp4`](docs/videos/ancient_wars_sparta_trailer_60s_es.mp4) | 60 s | Full epic EN/ES trailer with exclusive original soundtrack and all the game's pillars. |
| [`ancient_wars_sparta_trailer_15s.mp4`](docs/videos/ancient_wars_sparta_trailer_15s.mp4) · [`_30s`](docs/videos/ancient_wars_sparta_trailer_30s.mp4) · [`_60s`](docs/videos/ancient_wars_sparta_trailer_60s.mp4) | 15/30/60 s | Original documentation trailers of the gameplay walkthrough. |

The 6 localized spots use an **original epic soundtrack created only for the trailers**
(`docs/videos/audio/trailer_epic_{15,30,60}s.wav`, synthesized by `docs/scripts/macos/generate_trailer_music.py`),
cinematic typography (`docs/scripts/macos/render_trailer_overlays.swift`) and automated scene capture
(`docs/scripts/macos/generate_trailers.py`).

The 20 gameplay screenshots are in [`docs/screenshoots/`](docs/screenshoots/) (full gallery in
[`docs/screenshoots/README.md`](docs/screenshoots/README.md)). Sampling:

| | |
|---|---|
| <img src="docs/screenshoots/01_main_menu.png" alt="Main menu" width="420"> | <img src="docs/screenshoots/06_options_video_fps.png" alt="Video options with FPS limit" width="420"> |
| <img src="docs/screenshoots/11_gameplay_base.png" alt="Base and gameplay HUD" width="420"> | <img src="docs/screenshoots/14_gameplay_combat.png" alt="Real-time combat" width="420"> |
| <img src="docs/screenshoots/16_gameplay_naval.png" alt="Fleet and coast" width="420"> | <img src="docs/screenshoots/20_gameplay_unit_designer.png" alt="Unit designer" width="420"> |

### Everything the game includes

- **3 playable factions** with their own catalog: Lacedaemonians, Persians and Egyptians.
- **67 units, 70 buildings, 16 equipment pieces and 14 technologies** data-driven: workers, infantry,
  archers, cavalry, heroes with abilities, support units, war animals, siege engines, stationary
  weapons and fleets (light ships, biremes, triremes and transports).
- **12 campaign missions** (4 per faction), **9 custom maps**, **3 special maps** and
  **1 Debug-only testing ground**; configurable skirmish of 0–8 slots with teams, colors,
  races and difficulty.
- **Complete economy:** gold, wood and food; gathering, farms, mines, storehouses, population,
  upkeep, construction, cancellable queues, research, crafting with loot, workshops,
  repair, auto-salvage/auto-repair and hunting with fleeing wildlife.
- **Unit designer and paid retraining:** weapon/shield loadout, variable cost and time,
  loot stock, equipment visible on sprites and retraining with cost/time.
- **Combat and fortifications:** stances, formations, attack-move, patrol, weapon
  preference, healing, area damage, statuses, veterans, revivable heroes, connected walls with
  16 masks, hinged gates, wall towers with garrison and arrow volleys, traps,
  fire torches, rain/snow/dust weather and day-night cycle.
- **Naval and transport:** embark/disembark, engine crews, ship capture,
  mounts and war chariots with drivers.
- **Network multiplayer** for up to 4 players over `Alis.Extension.Network`: real WebSocket lobby,
  host/guest, rooms, chat and deterministic lockstep combat with `SimHash`.
- **JSON v1 save/load** in 6 slots, quick save `F5`, multiple profiles, campaign progress
  with stars and archive per identity.
- **Complete and persistent options:** Video (quality, **FPS limit 30/60/120**, resolution,
  fullscreen/windowed, shadows, textures, brightness/contrast, water, lights, footprints, particles),
  Audio (5 volumes, 5 mutes and test), Game (difficulty, language, health bars, tips,
  objectives panel, autosave, pause on focus loss, camera and UI scale) and Controls (remap of
  19 actions).
- **Own presentation:** 2D procedural art (67 units with rams 64×48, chariots 72×56 and
  mounts at 1.18×, 70 buildings, 165 animation sheets, 748 pixel-art terrain chunks with
  autotiles, rounded corners, cliffs and integrated shores, 460 UI BMPs, 204
  portraits and 244 icons), wildlife that roams and flees across the map, **viewport streaming graphics
  with chunk/shore/entity culling and bounded texture cache for large maps** (full map
  logic remains active), particles/shadows,
  circular minimap, column-based HUD without overlaps, wiki/encyclopedia of 193 entries and
  **289 original WAVs** (adaptive music, ambience, SFX, per-unit selection voices and
  cinematic narration EN/ES/FR).
- **3 languages** (English, Spanish and French) with 1181 identical keys, and **561/561 sample
  tests** on `net8.0`/`net10.0` plus AOT verification on `osx-arm64` and web `browser-wasm`.

---

## 1. How to run it

```bash
# From the repository root
dotnet run --project 2_Application/Alis/samples/alis.sample.ancient.wars.sparta/src/Alis.Sample.Ancient.Wars.Sparta.csproj -f net10.0

# Or build and launch the executable
dotnet build 2_Application/Alis/samples/alis.sample.ancient.wars.sparta/src/Alis.Sample.Ancient.Wars.Sparta.csproj -f net10.0
dotnet 2_Application/Alis/samples/alis.sample.ancient.wars.sparta/src/bin/Debug/lib/net10.0/Alis.Sample.Ancient.Wars.Sparta.dll
```

Requirements: .NET 8 or .NET 10 and OpenGL 3.3 (macOS, Windows or Linux); web export uses a
browser with WebGL2 and is served over HTTP. On macOS it runs from the terminal and opens a
resizable Cocoa window (1280×720 by default). The size is taken from the
saved profile or from `ALIS_RTS_RESOLUTION`; front-end screens keep a logical canvas
1280×720 centered with letterbox bands and gameplay rescales HUD, camera and world to the window.

### Tests

```bash
dotnet test 2_Application/Alis/samples/alis.sample.ancient.wars.sparta/test/Alis.Sample.Ancient.Wars.Sparta.Test.csproj -f net10.0
dotnet test 2_Application/Alis/samples/alis.sample.ancient.wars.sparta/test/Alis.Sample.Ancient.Wars.Sparta.Test.csproj -f net8.0
```

### AOT requirement

The game must support **Ahead-of-Time** compilation (`PublishAot`) and publish without
errors from the ALIS analyzers (`ALIS001`–`ALIS010`) or the .NET AOT analyzer. The sample
project enables `RunAnalyzersDuringBuild=true` and `EnableAotAnalyzer=true`; data, missions,
texts and profile are read/written with ALIS JSON (`Alis.Core.Aspect.Data.Json.JsonNativeAot`
and the AOT-safe tree/writer `AlisJson`; never `using System.Text.Json` or reflective
`JsonSerializer`) and resources are resolved from `assets.pack` with `AssetRegistry`. Check:

```bash
dotnet publish 2_Application/Alis/samples/alis.sample.ancient.wars.sparta/src/Alis.Sample.Ancient.Wars.Sparta.csproj -c Release -f net10.0 -r osx-arm64
# The native binary is placed in src/bin/Release/net10.0/osx-arm64/publish/ and must start and capture:
cd 2_Application/Alis/samples/alis.sample.ancient.wars.sparta/src
ALIS_RTS_DEMO=1 ALIS_RTS_SHOT=/tmp/aot.bmp ALIS_RTS_SHOT_FRAME=50 bin/Release/net10.0/osx-arm64/publish/Alis.Sample.Ancient.Wars.Sparta
```

The project `test/Alis.Sample.Ancient.Wars.Sparta.Test.csproj` (registered in `alis.slnx`) contains **561 tests**:
data/mission rules and validation, AOT-safe JSON reading, localization (EN/ES/FR), campaign
dialogues, embedded mission, pathfinding, game physics over `Alis.Core.Physic`, economy, combat,
auras/stats, statuses, fog and grid, AI, determinism, camera, immediate UI/HUD,
selection, lobby, options/persistence, menu/wiki navigation and performance budget.
Engine changes have their own tests in `2_Application/Alis/test`,
`4_Operation/Graphic/test` (`GlWebGLModeTests`), `4_Operation/Physic/test` (**4681/4681**),
`4_Operation/Audio/test` (`BrowserPlayerLoopSemanticsTests`) and the sample itself (`PersistentStorageTests`).

### Quick browser run (`Debug|wasm`)

With the shared configuration matrix, selecting `Debug` and `wasm` for the
sample builds the browser-wasm target with a single runnable framework and
launches it through `WasmAppHost`:

```bash
dotnet run --project 2_Application/Alis/samples/alis.sample.ancient.wars.sparta/src/Alis.Sample.Ancient.Wars.Sparta.csproj -c Debug -p:Platform=wasm
```

The command prints the local `App url` (served over HTTP using
`Properties/launchSettings.json`), so no developer certificate setup is needed.

### Web export (`browser-wasm`)

The sample is published as a WebAssembly application with Mono (`browser-wasm`) and the
Emscripten libraries for WebGL2 (`libGL`/`libEGL`) and OpenAL. Emscripten does not need to be
installed separately: the .NET workload provides it.

```bash
# Publish in Release (the bundle uses net10.0; Debug and net8.0 are also supported)
dotnet restore 2_Application/Alis/samples/alis.sample.ancient.wars.sparta/src/Alis.Sample.Ancient.Wars.Sparta.csproj -p:Configuration=Release -r browser-wasm --force
dotnet publish 2_Application/Alis/samples/alis.sample.ancient.wars.sparta/src/Alis.Sample.Ancient.Wars.Sparta.csproj -c Release -f net10.0 -r browser-wasm --no-restore

# The bundle is placed in src/bin/Release/net10.0/browser-wasm/AppBundle/ (index.html, main.js,
# _framework/, app.ico and app.bmp). Always serve it over HTTP, not with file://:
cd 2_Application/Alis/samples/alis.sample.ancient.wars.sparta/src/bin/Release/net10.0/browser-wasm/AppBundle
python3 -m http.server 8765
# Open http://127.0.0.1:8765/index.html in Chrome/Firefox with WebGL2
```

The web build profile lives in `src/Alis.Sample.Ancient.Wars.Sparta.csproj`: it overrides the
native AOT settings only when `RuntimeIdentifier=browser-wasm`, enables `WasmBuildNative`, passes
the Emscripten flags for WebGL2/ES3 (`-sFULL_ES3=1 -sMAX_WEBGL_VERSION=2 -sMIN_WEBGL_VERSION=2`
and `-sGL_ENABLE_GET_PROC_ADDRESS=1` on .NET 10; Emscripten 3.1.34 in .NET 8 already exposes
`glGetProcAddress` by default), links `-lGL -lopenal` and deploys the files from `src/web/`
(`index.html`, `main.js` and the native bridge `native/alis_web.c` with the stubs `emscripten.c`,
`libEGL.c` and `openal32.c`). Windows, Linux and macOS builds keep their AOT and desktop
backend intact.

Architecture and decisions of the web export:

- **Non-blocking frame loop:** `ContextHandler` detects `OperatingSystem.IsBrowser()` and
  drives the game with `emscripten_set_main_loop_arg`; `Thread.Sleep` is not used in `browserwasm`.
- **Input:** `[UnmanagedCallersOnly]` callbacks in `WebAssemblyPlatform` registered by
  `EmscriptenWeb`; they translate CSS→canvas coordinates, keys, modifiers, buttons, wheel
  (with per-frame consumption) and focus/pause/window close. `alis_web.c` avoids
  `Marshal.GetFunctionPointerForDelegate`, which is not viable in the wasm runtime.
- **Graphics:** `GraphicManager.CreateNativePlatform()` selects `WebAssemblyPlatform`;
  `Gl.WebGLMode` and `Gl.AdaptShaderForWebGL` convert GLSL 330/150 shaders into GLSL ES 3.00
  (`#version 300 es` on the first line and `highp` precision), and `Sprite`/`BoxCollider` generate
  their own for WebGL2. BMP capture remains available from the renderer.
- **Window, resolution and pointer:** `index.html` makes `#canvas` fill `100vw×100vh` and
  `alis_web.c` synchronizes the *backing store* with `window.innerWidth/innerHeight × devicePixelRatio`
  (limited to 2×) through `syncCanvasToViewport`, `getViewportWidth/Height` and
  `getCanvasPixelWidth/Height`. `WebAssemblyPlatform.GetWindowMetrics` returns those CSS
  and physical metrics, so the GL viewport, `ScreenLayout` (1280×720 letterbox on front-end and
  dynamic viewport in gameplay) and clicks/wheel to logical coordinates stay aligned at DPR 1×/2×,
  resize and fullscreen; the profile resolution presets do not force a canvas larger
  than the browser window.
- **Audio:** `Player.CheckOs()` uses `BrowserPlayer` in the browser; it shares a single device and
  OpenAL context, creates and releases *source*/*buffer* per voice, supports pause/resume, loop,
  volume and real status query. Gain uses the integer bridge `alisSetSourceGain` to
  avoid the interpreter's floating-point P/Invoke limitations. The browser requires a
  first user interaction to unlock the `AudioContext`.
- **Persistence:** `PersistentStorage` keeps normal files on desktop and in the
  browser maps logical paths (`ProfileStore`, `SaveStore`, multiple profiles and 6 slots)
  to `window.localStorage` with the `alis:` prefix; the default web profile is
  `/alis/AncientWarsSparta/profile.json` and keys survive reloads and `F5`.
- **Debug and Release:** `Debug` keeps content unlocking and `[ALIS-DEBUG]` traces
  on web too; `Release` keeps normal progression and economy without traces.
  The UI, credits (`ALIS Engine - https://www.alisengine.com`) and the title `Ancient Wars: Sparta`
  are the same on all platforms.

New tests for web support: `GlWebGLModeTests` (5 cases, shader adaptation),
`BrowserPlayerLoopSemanticsTests` (2 cases, voice cleanup and pause) and `PersistentStorageTests`
(3 cases, desktop branch) plus validation in headless browser (WebGL2 rendering of menu,
gameplay and wiki, input, audio, `localStorage` and `F5`) on `net10.0` and `net8.0`. `main.js` calls
`runtime.runMain(config.mainAssemblyName, queryArgs)` to work with the `dotnet.js` API of
both TFMs.

### Visual automation (optional)

| Variable | Effect |
|---|---|
| `ALIS_RTS_SHOT=/path/frame.bmp` | When the indicated frame is reached, captures the framebuffer (back buffer) to BMP and exits. |
| `ALIS_RTS_SHOT_FRAME=120` | Frame at which to capture (default 90). |
| `ALIS_RTS_DEMO=1` | Runs a demo script (gathers wood, builds a farm and barracks, trains a helot, sends soldiers to the pass at 4× speed). |
| `ALIS_RTS_LANG=en\|es\|fr` | Initial game language (English by default). Also changeable on the fly with the `EN`/`ES`/`FR` buttons on the top bar or with the `L` key (cycle English → Spanish → French); saved in the profile. |
| `ALIS_RTS_MISSION=<id>` | Initial mission or template: `thermopylae`, `persia`, `egypt`, any of the 12 missions, the 9 custom missions, the 3 special ones or (Debug only) `testing_grounds`. |
| `ALIS_RTS_SAVE_DIR=/path` | Alternative directory for the 6 JSON save slots. |
| `ALIS_RTS_PROFILE=/path/profile.json` | Alternative path of the persistent profile (default in user data). |
| `ALIS_RTS_RESOLUTION=1024x768\|1280x720\|1366x768\|1600x900\|1920x1080\|2560x1440` | Forces the window size at startup without modifying the profile; useful for checking different resolutions and aspect ratios. |
| `ALIS_RTS_SCREEN=main\|profile\|faction\|campaign\|campaign-missions\|loading\|custom\|options\|load\|save\|credits\|multiplayer\|mp-create\|mp-join\|mp-room\|game\|pause\|designer\|wiki\|chat\|diplomacy\|hidden\|eventlog\|help` | Initial screen for interface screenshots/validation (includes profiles, faction selector (`faction`/`campaign` and aliases `factions`/`missions`), direct mission selector (`campaign-missions`/`campaign-select`/`mission-select`), save, network multiplayer (`mp-create`, `mp-join` and `mp-room`, which opens a real host room on port 47624), chat, diplomacy, hidden HUD and wiki). Without it, the game starts on the main menu (or directly in gameplay with `ALIS_RTS_DEMO`/`ALIS_RTS_SHOT`). |
| `ALIS_RTS_OPTIONS_TAB=0\|1\|2\|3\|4\|5` | Initial Options tab with `ALIS_RTS_SCREEN=options` (`0` Video, `1` Audio, `2` Game, `3` Network, `4` Controls, `5` Effects). |
| `ALIS_RTS_WIKI_CAT=0..6` · `ALIS_RTS_WIKI_ENTRY=<index>` | Initial chapter and entry with `ALIS_RTS_SCREEN=wiki` (Units, Buildings, Technologies, Equipment, Factions, Missions, Guide). |
| `ALIS_RTS_NO_AUDIO=1` | Disables music, ambience, SFX and voices (does not create players); useful for deterministic screenshots. |
| `ALIS_RTS_DEBUG_PANEL=1` | Opens the Debug validation panel on startup (`Debug` build only; also opened/closed with `F4` or the `DEBUG` button on the main menu). |
| `ALIS_RTS_DEBUG_VALIDATE=1` | Opens the Debug validation panel and runs its 15 checks on startup (`Debug` build only); useful for screenshots and automated verification. |
| `ALIS_RTS_CAMERA=x,y[,zoom]` | Initial camera framing in simulation coordinates (and optional zoom) for reproducible screenshots. |
| `ALIS_RTS_SELECT_UNIT=<defId>` · `ALIS_RTS_SELECT_BUILDING=<defId>` | Initially selects the first owned unit or building with that id to capture selection panels. |
| `ALIS_RTS_TRAILER=1` | Runs the 60 s trailer script (menus → cinematic → economy → march → combat → naval → panels). |
| `ALIS_RTS_RECORD=/path/raw.rgba` · `ALIS_RTS_RECORD_FRAMES=1800` | Records every rendered frame as raw RGBA (file or FIFO) and exits after reaching the number of frames; used with ffmpeg to generate the trailers in `docs/videos/`. |

Example to generate a screenshot of the pass battle:

```bash
ALIS_RTS_DEMO=1 ALIS_RTS_SHOT=/tmp/thermopylae.bmp ALIS_RTS_SHOT_FRAME=226 \
  dotnet 2_Application/Alis/samples/alis.sample.ancient.wars.sparta/src/bin/Debug/lib/net10.0/Alis.Sample.Ancient.Wars.Sparta.dll
```

---

## 1.5 Wiki / Encyclopedia (F2)

Press **F2** on any screen (or open **Wiki / Encyclopedia** from the main menu, the pause menu
or the book button on the HUD) to consult 7 trilingual EN/ES/FR chapters with 193 entries generated
from the game data: **Units** (67), **Buildings** (70 including the 3 wall towers), **Technologies** (14), **Equipment**
(16), **Factions** (3), **Missions** (12) and **Guide** (11). Each card shows a 96×96 portrait or icon,
description, costs/times, stats, weapons/shield, abilities, requirements, faction bonus,
starting forces, objectives with rewards, composition and AI waves.

- Keyboard: up/down arrows choose an entry; left/right change chapter; PageUp/PageDown,
  Home/End scroll the card; `L` changes language; `F2` or `Esc` close.
- Mouse: chapter tabs, list rows, wheel to scroll and Back button.
- When opened from a game the simulation is paused; when closed it returns to tactical pause.

---

## 2. How to play

### Objective of the mission "The Pass of Thermopylae"

- **Primary:** destroy the Persian palace (**Tachara**) east of the pass.
- **Primary:** do not lose your **Acropolis** (if it falls, defeat).
- **Secondary:** collect 250 gold → reward +120 food and +60 wood.
- The Persian army sends growing waves every ~55 s from its camp.

### Resources and economy

| Resource | How to obtain it |
|---|---|
| **Gold** | Build a **Gold mine** on a gold deposit (1×1, 3 slots) and assign helots to it. |
| **Wood** | Helots chop trees, carry up to 10 and unload at the Acropolis or at storehouses. |
| **Food** | Farms (2 slots, +0.95/s per worker) and hunting loot does not exist in this version. |
| **Upkeep** | Each unit consumes food per minute. If food reaches 0 for more than 6 s, all units progressively lose health down to 10 % (they do not die of starvation). |

Production buildings only work with workers inside: select helots and right-click
on a finished farm or mine to assign them. Storage capacity is 200
per resource + 200 for the Acropolis + 150 per storehouse.

### Lacedaemonian buildings

| Building | Cost | Function |
|---|---|---|
| Acropolis | initial | Trains helots, Leonidas and flutists; storehouse and drop-off point; +25 population. |
| Storehouse | 40 wood | +150 capacity and drop-off point. |
| Farm | 50 wood | Up to 2 helots produce food. |
| Gold mine | 60 wood | Only on a deposit; up to 3 helots produce gold. |
| Barracks | 70 wood + 20 gold | Trains psiloi, perioeci and hoplites with melee weapons. |
| Archery range | 70 wood + 20 gold | Trains the same classes as archers (requires an available bow). |
| Workshop | 90 wood + 40 gold | Researches technologies and crafts equipment. |
| Siege workshop | 100 wood + 50 gold | Builds rams. |

When placing a building, the nearest idle helot (within 14 tiles) automatically comes
to build it; you can speed up the work with more helots by right-clicking on it.

### Units

- **Helot** (worker): gathers, builds, staffs farms/mines and salvages corpses.
- **Psilos** (light), **Perioikos** (medium), **Hoplite** (heavy): each class has its default
  weapon and shield; the building where they are trained determines the main weapon (melee or bow).
- **Leonidas** (hero, unique): gains experience and levels (+30 health and +10 % damage per level) and has
  the **Battle Cry!** ability: +30 % damage to allied soldiers within 6 tiles for 10 s
  (45 s cooldown).
- **Flutist** (support, trained at the Acropolis): aura of +20 % damage to allied soldiers within
  5.5 tiles.
- **Ram** (siege): slow and tough; damage ×3.5 against buildings and almost none against units.

### Equipment, technology and loot

- **3 slots:** primary weapon, secondary weapon and shield. The bow as primary weapon prevents
  carrying a shield. In combat the unit chooses the appropriate weapon according to distance.
- **Damage types** (rock-paper-scissors): slashing > light; piercing > medium; blunt > heavy.
- **Armor:** reduces damage by a percentage (base + shield + technology, cap 75 %).
- **Research and crafting:** in the Workshop you research technologies (Axe forging, Longbow,
  Bronze cuirass, Logistics, Discipline). Once researched, a piece of equipment is **crafted
  once** and becomes available to the whole army. Basic pieces (short spear, sword,
  spear, bow, pelta, aspis) are available from the start.
- **Paid and timed retraining:** trained units do not change equipment for free.
  The selection panel shows equipment read-only with its icon and a **Retrain** button that opens the
  designer in retraining mode: it requires a completed owned building that trains the class,
  charges resources and loot stock per unit in the group (all or nothing) and blocks them during
  training time. While retraining they remain stationary, ignore orders and do not fight,
  but they are still attackable and can die; the new loadout is only applied when finished.
- **Icons and animations per equipment:** the 16 weapons and shields have a unique 32×32 icon
  (`ui_i_equip_<id>.bmp`) in selection, designer, workshop and wiki, and their own 6×30 animation sheet
  (`e_<id>_sheet.bmp`) composited onto humanoid military units according to the loadout.
- **Hunting wildlife per ecosystem:** six native species (deer, ibex, boar, gazelle, oryx and
  ostrich) with 64×48 sprites and their own 4-frame sheets; they roam their territory, flee from
  hunters, are cornered and are skinned to obtain food. The species is chosen by biome
  (`highlands`, `plains`, `desert`, `nile`, `wetlands`, `coast`, `islands`, `forest`).
- **Debug-only testing ground:** Custom game adds in `Debug` builds the map
  `The Testing Grounds [DEBUG]` (72×56, 8 slots) with any playable faction; it places all its
  buildings and units, crews engines/ships, leaves ships in the water, gives 5000 of each resource
  and, with Debug unlocking, all technologies and equipment. With no rivals it offers a free mode of
  24 h; in `Release` the template and row disappear from the catalog.
- **Debug validation panel (`Debug` build only):** `F4` or the `DEBUG` button on the main menu
  opens a modal panel with **15 live checks** (data catalog, 25 mission templates, rosters of the 3
  factions, campaign rewards, EN/ES/FR parity of 1246 keys, encyclopedia of 193 entries, custom maps,
  testing ground, simulation determinism, save roundtrip, audio catalog of 289 clips, shortcuts,
  graphics options, network protocol and cinematics/dialogues) and quick actions to unlock
  content and resources, reveal the map, complete the campaign with 3 stars, start the testing
  ground, resolve victory/defeat, open any screen (Options, Wiki, Custom game,
  Load), toggle F3, cycle quality/FPS and close. `ALIS_RTS_DEBUG_PANEL=1` and
  `ALIS_RTS_DEBUG_VALIDATE=1` open/run the panel on startup. In `Release` it does not exist.
- **War loot:** when a military unit dies it leaves a corpse with its equipment. A helot can
  salvage it (right-click on the corpse) and equipment you do not have yet is unlocked for free. The
  **Auto-salvage** button makes idle helots pick up nearby corpses on their own.

### Combat

- **Stances** (Q/E/R/F): Aggressive (pursues without limit), Defensive (pursues up to 6 tiles from
  its anchor), Hold Position (does not pursue) and Passive (only responds if attacked).
- **Formations** (Z/X/C): Line (wide row), Column (single file behind the target) and Free.
- **Attack-move (A):** the next left click sends the group to that point attacking everything it
  encounters. **Stop (S)** stops orders.
- Rally point: with an owned building selected, right-click on the ground.

### Controls

| Input | Action |
|---|---|
| Left click | Select unit or building (enemies are inspected). |
| Drag left button | Selection box for owned units. |
| Double click | Selects all owned units of the same type visible on screen. |
| Right click | Contextual order: move, attack, chop, build, assign worker, salvage or rally point. |
| Wheel | Zoom anchored to the cursor. |
| WASD / arrows / middle button | Move camera. |
| Minimap | Click or drag to move the camera. |
| `A` / `S` | Attack-move / stop. |
| `Q` `E` `R` `F` | Stances: aggressive, defensive, hold, passive. |
| `Z` `X` `C` | Formations: line, column, free. |
| `V` | Toggles weapon preference: automatic, primary or secondary. |
| `Ctrl+1–9` / `1–9` | Assign / select group (with `Shift` to add; clickable group bar). |
| `Shift` / `Ctrl` + click | Additive/toggle selection and select same type; `Alt` shows health bars for everything. |
| `Tab` | Cycle and focus idle workers. |
| `Esc` | Tactical pause (resume, save/load, options, wiki, main menu, quit). |
| Main menu | Single player (campaign), Custom game, Network multiplayer (host/guest over WebSocket with `Alis.Extension.Network`, up to 4 players), Profile, Load, Options, Credits and Quit; language selector `EN / ES / FR`. |
| Faction selector | Three illustrated banners in the original order (Spartans, Egyptians, Persians) with medallion and subtitle; click or `1`–`3` choose faction and open the mission selector; `←`/`→` arrows change the highlight and Back returns to the menu or pause. |
| Campaign and mission selector | Campaign arrows (Lacedaemonians/Persians/Egyptians), mission list, preview, story with scroll arrows, AI difficulty and OK/Back. |
| Loading | Illustration and narrative campaign dialogue with speaker and options; click, `Enter` or `Space` chooses the option (or advances the dialogue) and `Esc` enters the battle directly. |
| Custom game | Nine documented maps with their original capacity (Waterway 8, Thirst 8, Six Roads 6, Oasis/Archipelago/Ancient Sign 4, Over the River/Lake of War/Eternal Enmity 2), three unlockable special maps and, Debug-only, the `[DEBUG]` testing ground (8 slots, all buildings/units/options of the chosen faction), detailed scaled tactical preview (textured terrain, chunk grid, rules, 8-slot bar, icon nodes and walled/numbered bases), Player/Race/Color/Team table with a human row and up to seven AI/slot rows depending on the map, AI rival and open slot counters, teams 1–4, difficulty, Start/Back. |
| Options | Video/Audio/Game/Network/Controls/**Effects** tabs in grouped cards: quality (presets that enable all effects), **FPS limit 30/60/120**, resolution for windowed mode, **screen mode Fullscreen (default) / Window**, shadows, terrain/object/actor textures, brightness, contrast, water reflections and refraction, dynamic lights, footprints, particles, volumes and mutes, camera/UI scale, network, remap and **16 particle/shadow/light settings** (density, size, lifetime, speed, opacity, limit, particle wind; shadow opacity, softness, size and sun direction; light intensity, radius, flicker and night darkness). Everything applies live and is saved in the profile. |
| `N` | Mute / unmute all audio (also the speaker button on the HUD top bar). |
| `Space` / `P` / `T` | Pause / speed 1×, 2×, 4×. |
| `L` | Cycle language English → Spanish → French (also `EN`/`ES`/`FR` buttons on the top bar and in the menu). |
| `F1` / `F3` | Help / debug information (FPS, tick, SimHash, AI…). |
| `F4` | Debug validation panel (`Debug` build only; `Esc` or click outside closes it). |
| `Esc` | Cancel placement, attack-move mode or selection. |
| `Enter` | Restart the mission after victory or defeat. |

---

## 2.1 Interface cloned from the original

The interface reproduces the visual essence of the original with **own procedural art** (without copying
pixels or third-party texts): main menu with profile and sidebar, faction selector with
three banners and medallions, campaign/mission selector with illustration, scrollable story and
difficulty, narrative loading per faction, custom game
with the nine documented maps, three special ones and the Debug-only testing ground, persistent options, load, credits, multiplayer room, HUD
with circular minimap, portrait/stats/equipment/experience, group portraits and 4×3 order grid, bottom unit designer (also in retraining mode), tactical pause, help, F12 log and results.
Complete detail, correspondence with the PDF and screenshots in [`docs/12-original-interface.md`](docs/12-original-interface.md).

## 2.2 Original audio and mixer

The game has **adaptive soundtrack, ambience, 70 effects, 83 unit voices (16 faction/hero and 67 custom selections) and 123
cinematic narrations EN/ES/FR** (289 WAV, ~68 MB: 166 synthesized with
`docs/scripts/macos/generate_audio_assets.py` and 123 with `docs/scripts/macos/generate_cinematic_audio.py` using neural
`edge-tts` voices at 24 kHz). The `Alis.Core.Audio` module was extended with reusable pieces:
`AudioMixer` (master/music/ambience/effects/voices buses with volume and *mute*),
`AudioClip`/`AudioLibrary` (catalog with *cooldown*, instance limit and priority),
`AudioEngine` (voice pool, positional attenuation, priority stealing and cleanup) and
`MusicDirector` (musical states with crossfade). The sample integrates them with
`Game/Audio/AudioCatalog.cs` and `Game/Audio/GameAudio.cs`: menu/loading campaign/loading music by
faction/calm/tension/war/victory/defeat according to combat heat, ambience per mission
(coast, desert, Nile), SFX for selection/orders/economy/combat/alerts, faction voices and
visible-activity sounds. The **Audio** tab of Options, the `N` key, the top bar button
and the JSON profile control the mix. Detail in [`docs/13-audio.md`](docs/13-audio.md).

## 2.3 Procedural animations

All units, buildings, tools, props, water and effects have own animation by frame sheets:
the engine `Sprite` supports a UV region (`SetSheetFrame`) and the sample uses
`AnimationLibrary`/`SpriteAnimationPlayer` + `ViewSync` to choose a clip according to state. Units
have 6×30 sheets (6 clips × 5 canonical views) (`idle`, `walk`, `attack`, `work`, `death`, `cast`); buildings 4×8 (2 clips × 4 2.5D facades)
(`idle`, `active`: banners, torches, smoke, forge, crops, oasis, arrows…); construction,
props, water and arrows use 4×1 sheets; and `fx_world.bmp` (4×24) contains hits, tools,
impacts, smoke, fire, statuses, auras, bundles, stone, orb and naval wreckage. 165 sheets and 24-effect atlas generated by
`docs/scripts/macos/generate_animation_assets.py`. Detail in [`docs/14-animations.md`](docs/14-animations.md).

## 2.4 Translation and campaign dialogues

The sample uses two generic modules from `1_Presentation/Extension/Language`:

- **Translator** (`Alis.Extension.Language.Translator`): `JsonTranslationProvider` imports flat
  translation tables `{"key":"text"}` in an AOT-safe way with `JsonNativeAot` from `Alis.Core.Aspect.Data.Json` and exposes CRUD/query;
  `TranslationManager` adds `GetKeys(code)` and `HasLanguage(code)`. The sample loads
  `strings-en.json`, `strings-es.json` and `strings-fr.json` (1181 identical keys) with English as
  fallback; `Loc` is a facade over the manager and `LocalizedText` accepts `{ en, es, fr }` or
  `LocalizedText.FromKey(...)` so that code, mission, map and skirmish texts live in
  the tables.
- **Dialogue** (`Alis.Extension.Language.Dialogue`): `DialogManager` supports a text resolver
  (`SetTextResolver`, `ResolveText`, `CurrentText`, `GetAvailableOptionTexts`) and each
  `DialogOption` can declare `NextDialogId` (another node or `"end"` to close), with `Reset()`
  to clear the active dialogue. `Game/Missions/CampaignDialogue.cs` loads
  `Assets/Data/campaign_dialogues.json` (stories `lacedaemonian`, `persian`, `egyptian` and
  `skirmish`), resolves speaker/text/options in the active language and is kept for the existing
  dialogue catalog. The **loading cinematics** use `Assets/Data/cinematics.json` +
  `CinematicCatalog`/`CinematicDirector`/`CinematicCamera`: 41 trilingual lines (3 campaign
  prologues, 36 mission and 2 skirmish), 123 spoken narration WAVs EN/ES/FR, subtitles and
  shots with framing/zoom changes over the real map before each battle.

## 2.5 Procedural particles and shadows (graphics module)

The `Alis.Core.Graphic` module (folder `4_Operation/Graphic/src/Effects/`) incorporates a reusable
2D particle and shadow system without additional textures or reflection:

- **`ParticleSystem` / `ParticleEmitter` / `Particle`**: deterministic simulation with its own xorshift
  RNG (fixed seed), up to 2048 particles, velocity/acceleration/exponential drag,
  rotation/angular velocity, size and color interpolated between start and end, limited capacity,
  removal of expired particles and `Clear()` that resets the random stream. `ParticleShape` chooses
  `Soft`, `Spark`, `Smoke`, `Debris` or `Ring`.
- **`WorldEffectsBatch`**: per-frame queue (`Context.WorldEffects`) for soft shadows
  (`Shadow`: position, size, rotation, opacity, softness and color) and particles. The sample
  fills it in `ViewSync.Sync` and `GraphicManager.RenderScene` drains it after drawing.
- **`WorldEffectsRenderer`**: own GL 330 shaders. Shadows are drawn in batches between
  background sprites (`Depth < 0`: terrain/water) and foreground sprites (`Depth >= 0`); particles
  are drawn in a single batch after the sprites. It includes pure
  vertex builders (`BuildShadowVertexData` / `BuildParticleVertexData`) for tests without OpenGL.
- **Use in the game (`Game/Presentation/ParticleEffects.cs` + `ViewSync`)**:
  - shadows under visible units, buildings, nodes and corpses;
  - footstep dust, ship wakes, wood chips, leaves and golden sparks when gathering;
  - melee and ranged impacts (sparks, blood, dust, debris), arrow trails,
    fire/stone area impacts with expanding rings and embers;
  - continuous smoke and embers on damaged/burning buildings, construction/upgrade/collapse dust,
    deaths (dust, blood, naval splashes and golden hero bursts);
  - thematic status particles (poison, burn, blindness, armor break, regeneration,
    bonus) and hero/support abilities (aura, healing, fire, poison).
- **Options applied to the render:** global contrast enters as a uniform in the `Sprite` and
  `WorldEffectsRenderer` shaders; `ViewSync` multiplies/attenuates or disables shadows according to
  `ShadowsQuality`, hides reflections or animates water refraction, and `HudController` draws
  light halos (`ui_light_glow.bmp`) only if `DynamicLights` is active. Footprints and particles are
  turned off at their emitters.
- **Tests:** `4_Operation/Graphic/test/Effects/WorldEffectsTests.cs` (8 cases) and
  `test/Presentation/ParticlesAndShadowsTests.cs` (7 integration cases with `ViewSync`).

---

## 2.6 Complete interface replicated from the original

All screens of the PDF interface atlas (pp. 49–65 and 90–96) are implemented with own procedural
art and real navigation:

- **Main menu and Players:** nine-entry panel and modal window for local profiles
  (`ProfileStore` archives each identity, with creation via keyboard, switching, deleting, resetting
  progress and progress card).
- **Faction, campaign and loading:** faction selector with Spartans/Egyptians/Persians banners and
  own medallions; choosing one opens the selector with campaign arrows, mission list
  with 0–3 stars and locking at ≥1 star, campaign rewards panel, description, preview,
  scrollable story, difficulty and OK/Back;
  narrative loading with translated dialogue and options.
- **Custom game:** nine documented maps with slots `(8) The Waterway`… plus three special maps
  (`The Hot Gates`, `The Royal Road`, `The Nile Delta`) locked until their campaign is completed and, Debug-only,
  `(8) The Testing Grounds [DEBUG]` with all buildings/units/options of the chosen faction, preview and
  Player/Race/Color/Team table with a human row and cyclic AI rows, AI/open slot counters and
  difficulty; per-opponent factions pass to `SkirmishBuilder` and to the save.
- **Options:** Video/Audio/Game/Network/Controls tabs with profile header, per-section
  cards and status/help footer; resolution (6 sizes 4:3 and 16:9), shadows, terrain/object/actor
  textures, reflections, refraction, dynamic lights, footprints/particles, contrast,
  camera/mouse, adapter/port and remap of 19 keys. Everything persists in `PlayerProfile` and applies
  instantly to the render: resolution (resizes the window), contrast (shaders), shadow quality,
  water, lights, textures (rescaled uploaded textures), particles/footprints and audio.
- **Save/load:** save screen with six slots and editable name (`GameScreen.SaveGame`),
  delete, quick `F5` and pause with Save/Restart; load shows name, mission, time and
  `SimHash`.
- **Network multiplayer (`Alis.Extension.Network`):** Create/Join browser, host form with room
  name, map and listen address (`ws://0.0.0.0:<port>` by default),
  room browser by server address (`ws://127.0.0.1:<port>` by default) that scans
  the real server, room for up to **4 simultaneous players** (humans + AI slots) with
  race/color/team 1–4, addable/removable AI, Ready, chat, synchronized battle start,
  in-game All/Allies chat, detected exit and disconnection. The host runs
  `NetworkServerManager` and guests run `NetworkClientManager`; combat uses **deterministic
  lockstep** with command batches (`NetworkMultiplayerSession`, AOT-safe JSON protocol), with
  a base and barracks for each participant, per-team objectives and up to 4 worlds simulated in
  parallel. The network module adds generic sessions (`JoinSessionAsync`, `LeaveSessionAsync`,
  `BroadcastToSessionAsync`, `GetSessionPlayers`, `NetworkPayloadMessage`), serialized sends,
  disconnection detection and host resolution. In `browser-wasm` network multiplayer shows
  an honest notice (listen sockets do not exist in the browser) without affecting single-player
  mode.
- **HUD and world:** wind indicator, circular minimap with camera trapezoid, optional terrain,
  army/ally-enemy color mode and six ring buttons (main camera, terrain,
  colors, chat, diplomacy, hide panels), crew/embark from the order card,
  yellow worker pips, yellow pixel-art
  stars above units (veteran rank 1–3 or hero level 1–6), rally
  pennant, All/Allies chat and diplomacy with real resource transfer via
  `TransferCommand`.
- **Text input:** AOT-safe `TextInputBuffer` for profile/save names and room or
  in-game chat.

New network and UI tests: `Multiplayer/NetworkProtocolTests` (4), `NetworkAddressTests` (2
methods/10 cases), `NetworkMultiplayerSessionTests` (3), `NetworkLockstepMatchTests` (1),
`NetworkSessionRobustnessTests` (1), `NetworkSessionBranchTests` (1), `LocalLobbyTests` (4),
`LocalLobbyEdgeTests` (1), expansion of `CampaignTests` (3 multi-human and 8-seat cases) and
`RtsGameStateTests` (2 real host/guest room cases); the module
`Alis.Extension.Network` adds its own tests (1151/1151: sessions, per-session broadcast,
automatic disconnection, generic payload, fragmentation, concurrency and resolvable host). Automated
screenshots of all screens with `ALIS_RTS_SCREEN=...`, including `multiplayer`,
`mp-create`, `mp-join` (real scanning between two processes) and `mp-room` (see
`docs/12-original-interface.md`).

---

## 2.6.1 Pixel-art art pass (units, animals, buildings and props)

- **Readable scale faithful to the original 3D:** the **67 units** use 48×48 px canvases with feet
  anchored to half a tile (elephants and war elephant 64×64; rams 64×48; chariots 72×56; heavy
  ships 56×48; horses, camels and steeds at 1.18×); the
  **70 buildings** fill their footprint exactly (32/64/96/128 px) and props gain presence
  (tree 48×56, gold/hunt 48×40, construction 64×64). The renderer lives in `docs/scripts/macos/game_art.py` and
  keeps the deterministic pipeline of `generate_assets.py` / `generate_animation_assets.py`.
- **Units and animals:** 1 px outlines, material-based shading, hoplites with Corinthian helm and
  red crest, shields with lambda/sun/ankh, spartiates, heroes with cape and gold, priests with
  Horus/Anubis/Bastet masks, workers with axe/pick/hoe, archers with quiver, horses
  with bridle/blanket and armored variants, camels with packsaddle, elephants with tusks and war
  tower, black panther with golden collar, 72×56 chariots with full horses, 64×48 ram with
  large wheels, roof and bronze head, catapults, towers, ballistae, ladders, stationary
  weapons and 9 ship classes with oars, ram and
  faction sails.
- **Buildings:** Acropolis/Palace, Tachara and Pharaoh's House/Palace with colonnades, terraces,
  pediments, tiles, pylons, hieroglyphs, winged disc, sphinxes, obelisks and ponds; 3×3
  military buildings, archery ranges, workshops, harbor/shipyard/stables; 2×2 farms, corrals, oases,
  healer's tent, fire temples, Egyptian temple, oracle, forge and foundry; 1×1 mines,
  refinery, gold sieve, walls, gates, traps and obelisk with faction variants.
- **Props, effects, portraits and loading:** leafy tree, veined deposit, ibex, ruins,
  corpse, construction with scaffolding and tools, detailed arrow and redrawn `fx_world.bmp` atlas;
  96×96 portraits and loading screens regenerated from the new sprites. `ArtScaleTests` (3
  cases) guarantees scale, sheet cells and building footprints.

---

## 2.7 Adaptive resolution and real graphics options

- **Logical coordinate system:** `ScreenLayoutCalculator` (in `Game/Presentation/ScreenLayout.cs`)
  calculates scale and offsets. Front-end screens use a fixed 1280×720 canvas centered with
  letterbox; gameplay fills the entire window with a logical viewport derived from height and
  `Profile.UiScale` (readable minimum 1000×620 logical). `RtsGame` applies the transformation with
  `UiBatch.Transform(scale, offsetX, offsetY)`, adjusts the camera with `CameraRig.SetViewportSize` and
  converts the window pointer to logical coordinates with `ScreenLayout.ToLogical`.
- **Real window metrics:** `GraphicManager` queries `GetWindowMetrics`, exposes
  `WindowWidth/Height`, `FramebufferWidth/Height` and `ViewportChangeSerial`, updates the GL viewport
  and offers `ResizeWindow`. On macOS `MacWindow.SetSize` uses `setContentSize:` and `RefreshSize` reads the
  view's real `frame` to detect manual resizes and Retina screens.
- **Options connected to the render:** global contrast in the `Sprite` and
  `WorldEffectsRenderer` shaders; `TextureUploader.ResourceScaleProvider` + `Downscale` reduce uploaded
  textures according to terrain/object/actor quality (with on-demand reload via
  `Sprite.InvalidateTexture`/`ViewSync.RefreshSpriteTextures`); shadows, water reflections/refraction,
  dynamic lights, footprints and particles govern the real render; presets apply the
  complete set. The Video panel shows current window, framebuffer and render scale,
  and allows choosing the **FPS limit (30/60/120)** that `ContextHandler` applies live with precise
  pacing (`Stopwatch`, hybrid wait and driver vsync disabled on macOS). The render shares
  sprite textures per resource, reuses GL state in contiguous passes and caches OpenGL pointers,
  samplers/glyphs and animation clips to sustain 60/120 FPS without per-entity
  allocations.
- **Engine tests:** `GraphicManagerViewportTests` (metrics, resize and fallback),
  `TextureUploader.Downscale`, `UiBatch.Transform`, `WorldEffectsRenderer.GlobalContrast` and the
  engine suites (`Alis.Test`, `Alis.Core.Ecs.Test`, `Alis.Core.Graphic.Test`).

---

## 3. Architecture

```
alis.sample.ancient.wars.sparta/
├─ src/                          # Game project (Alis.Sample.Ancient.Wars.Sparta)
│  ├─ Program.cs                 # Only composes engine settings and the scene with RtsGame.
│  ├─ Assets/
│  │  ├─ Data/gamedata.json      # Factions, buildings, units, equipment and technologies (texts {en, es, fr}).
│  │  ├─ Data/strings-{en,es,fr}.json  # UI texts, alerts, help, wiki, options and multiplayer (1181 identical keys).
│  │  ├─ Audio/{Music,Ambience,Sfx,Voice}/  # 289 original WAVs (music, ambience, 70 SFX, 206 voices; 123 are cinematic narration).
│  │  ├─ Sprites/{units,buildings,props,fx}/ # Base BMP + 165 animation *_sheet.bmp / fx_world.bmp sheets (67 units, 70 buildings, props, fauna, construction, water, arrows and 24 effects).
│  │  ├─ Data/mission_thermopylae.json  # Map, nodes, players, objectives and AI configuration.
│  │  ├─ Data/mission_testing_grounds.json # Debug-only testing ground (72×56, 8 slots).
│  │  ├─ Data/campaign_dialogues.json  # Dialogue trees for the 3 campaigns and the skirmish.
│  │  ├─ Data/cinematics.json          # 3 campaign prologues + 12 mission cinematics + skirmish (41 shots).
│  │  ├─ Sprites/…               # Original 32bpp BMPs generated by docs/scripts/macos/generate_assets.py.
│  │  └─ font/ · Icon/           # Font inherited from the engine and app icon.
│  ├─ Game/
│  │  ├─ RtsGame.cs              # Single component with logic: input, ticks, events, camera and HUD.
│  │  ├─ Core/SimHash.cs         # Stable FNV-1a state hash for determinism tests.
│  │  ├─ Core/AlisJson.cs        # AOT-safe JSON tree and writer over Alis.Core.Aspect.Data.Json.
│  │  ├─ Core/JsonRead.cs        # AOT-safe JSON reading helpers.
│  │  ├─ Core/TextInputBuffer.cs # Keyboard text field for profiles, saves and chat.
│  │  ├─ Localization/           # Loc over Alis.Extension.Language.Translator (EN/ES/FR) and LocalizedText ({en, es, fr} or key).
│  │  ├─ Data/                   # POCOs + GameDataJson (AOT-safe parser) + GameDatabase.
│  │  ├─ Sim/                    # Pure C# simulation, no OpenGL/ECS dependencies (includes TransferCommand).
│  │  │  ├─ SimWorld*.cs         # Core, commands, movement, economy, combat.
│  │  │  ├─ SimPhysics.cs        # Deterministic adapter over Alis.Core.Physic: bodies, statics, filters, queries, raycasts and soft separation.
│  │  │  ├─ MapGrid.cs           # Terrain grid, footprints and nodes.
│  │  │  └─ SimCommands/SimEvents/SimEntities/SimTypes.cs
│  │  ├─ Ai/                     # Budgeted A* pathfinder, formations, AiDirector.
│  │  ├─ Missions/MissionRuntime.cs  # Objectives, rewards, victory/defeat.
│  │  ├─ Multiplayer/              # LocalLobby (room model), NetworkProtocol (JSON DTO/codec), NetworkAddress and NetworkMultiplayerSession (host/guest and lockstep).
│  │  ├─ Audio/                  # AudioCatalog (289 clips) and GameAudio (mixer, adaptive music, SFX/voices/narration).
│  │  ├─ Missions/CampaignDialogue.cs  # Campaign dialogues over Alis.Extension.Language.Dialogue.
│  │  ├─ Missions/CinematicCatalog.cs / CinematicDirector.cs  # Data-driven cinematics and shot playback.
│  │  └─ Presentation/           # CameraRig, CinematicCamera, ViewSync (animated views/effects), Selection, HudController,
│  │                             # Animation/SpriteAnimation.cs, FrontEndCatalog, UiTheme/UiAssets.
│  └─ docs/                      # Complete and living plan of the 2D game + original_game/ (PDF manual).
└─ test/                         # xUnit project (Alis.Sample.Ancient.Wars.Sparta.Test, net8.0 + net10.0).
```

Shared Python/Swift asset and trailer tools live in the repository root at `docs/scripts/macos/`.

The engine's graphics module (`4_Operation/Graphic/src`) includes `Ui/` (immediate UI, 141-glyph
bitmap font) and `Effects/` (`ParticleSystem.cs`, `WorldEffectsBatch.cs`,
`WorldEffectsRenderer.cs`). `GraphicManager` queries `Context.WorldEffects` every frame.

Reusable modules used by the sample (outside `samples/`):

- `1_Presentation/Extension/Language/Translator/src/Alis.Extension.Language.Translator.csproj`
  (flat JSON provider + translation manager).
- `1_Presentation/Extension/Language/Dialogue/src/Alis.Extension.Language.Dialogue.csproj`
  (dialogue state machine + text resolver and transitions).
- `1_Presentation/Extension/Network/src/Alis.Extension.Network.csproj`
  (WebSocket server/client, generic sessions, per-session messaging and AOT-safe payload).
- `4_Operation/Physic/src/Alis.Core.Physic.csproj`
  (2D Box2D world with static/dynamic bodies, fixtures, filters, contacts, AABB queries and
  raycasts; in Debug it is referenced as a project and in Release/AOT its sources enter through
  `Config.props` into the `Alis` assembly, avoiding duplicate types).

### Principles

1. **Simulation ≠ presentation.** `Game/Sim` is pure C# (only `System.Numerics`; the data layer uses
   ALIS JSON (`Alis.Core.Aspect.Data.Json`) without reflection). It is tested headless and knows neither OpenGL nor ECS.
2. **Fixed 30 Hz tick.** `RtsGame.OnUpdate` accumulates real time and runs 0..N ticks per
   frame according to speed (1×/2×/4×). Presentation interpolates the animation phase with the
   tick state.
3. **Determinism.** Single thread, stable iteration order (lists + ids), xorshift RNG with
   fixed seed (`MissionSeed`), no system `DateTime` or `Random` inside the simulation.
   `SimHash.ComputeHex(world)` allows comparing two runs (tested with 3000 ticks of the real
   mission, including AI).
4. **Single scripted component.** Units do not carry `IOnUpdate`: they are `Transform + Sprite`
   managed by `ViewSync` (create/move/delete). Thus keyboard event dispatch and the ECS
   lifecycle do not traverse hundreds of entities per frame.
5. **Validated JSON data.** `GameDatabase.LoadDefault()` loads embedded resources and
   `Validate()` / `ValidateMission()` return the list of errors; tests check that the real
   data is coherent and that errors are detected.
6. **Decoupled presentation.** `RtsGame.OnUpdate` does input → simulation → events;
   `RtsGame.OnBeforeDraw` (outside the `Scene.Update` loop, where ECS allows immediate
   structural changes) synchronizes views, camera and HUD before `GraphicManager` paints the
   scene and overlay.

### Per-frame flow

```
OnUpdate:  pointer + keys → HUD/world clicks → commands → fixed ticks → events (alerts,
           projectiles, debris) → selection prune → HUD.Update (rates, alerts) → debug
OnBeforeDraw: ViewSync.Sync → Camera.Apply → HudController.Build (UiBatch) → optional auto-shot
GraphicManager.OnDraw: polls events (mouse/keyboard) → RenderScene (sprites sorted by
           Sprite.Depth) → RenderUiOverlay (UiBatch) → optional capture → SwapBuffers
```

### Simulation: systems in tick order

1. **Commands** (`Move`, `AttackMove`, `Attack`, `Stop`, `Gather`, `Build`, `Salvage`,
   `AssignWorker`, `PlaceBuilding`, `TrainUnit`, `Research`, `Craft`, `Equip`, `Stance`,
   `Formation`, `HeroAbility`, `Rally`).
2. **Pathfinding** with budget (24 requests/tick) and 8-direction A* without cutting corners;
   short, clear paths are resolved in a straight line.
3. **Movement:** waypoints and arrival via the linear velocity of dynamic bodies from
   `Alis.Core.Physic`; solid collision with statics (terrain, water, buildings, walls and gates),
   soft unit-unit separation via sensor (max 0.03 tiles/unit/tick) and orientation.
4. **AI** (`AiDirector`): scripted income, continuous training in the Persian barracks and timer-based
   waves toward the Acropolis.
5. **Economy** (`SimWorld.Economy`): chopping and unloading, construction, assignment to farms/mines,
   production/research/crafting queues, loot and auto-salvage.
6. **Combat** (`SimWorld.Combat`): target acquisition according to stance, pursuit with
   leash, melee or ranged attack, damage by type/armor/buffs, flutist aura,
   hero XP and levels, death and corpses.
7. **Cleanup** of dead units, debris and depleted nodes.
8. **Upkeep and starvation**.
9. **Mission** (`MissionRuntime`): evaluates objectives, rewards and victory/defeat.

### Adding content

All content is data:

- **Building, unit, weapon, shield or technology:** add an entry in `Assets/Data/gamedata.json`
  (the fields are those of `Game/Data/Definitions.cs`). `Validate()` warns about broken references.
  Add a BMP with the expected name (`b_<id>.bmp` for buildings, `u_…` for units) in
  `Assets/Sprites/…` or extend `docs/scripts/macos/generate_assets.py` and rerun it.
- **New mission:** create another JSON with the same shape as `mission_thermopylae.json` (48×40 grid
  with `8×8` tiles per chunk, nodes, players, initial buildings/units, objectives and `ai`),
  embed the resource in the `.csproj`, add a test that calls `ValidateMission()` and load it from
  `RtsGame`.
- **New playable faction (Egyptians, Phase 4):** define its faction, `buildable` buildings, units and
  technology; the HUD and simulation already filter by `faction` and `owner`.

### Asset tools

`docs/scripts/macos/generate_assets.py` (Python 3, no dependencies) deterministically regenerates the base
maps and missions `mission_thermopylae.json`, `mission_persia.json` and `mission_egypt.json` (with
texts `{ en, es, fr }`) and all base BMPs (buildings, units, props, construction, debris, corpse
and arrow, standard 32-bit BGRA). `docs/scripts/macos/generate_campaigns.py` generates the 9 additional missions
(also trilingual), 9 custom templates, 3 special ones and the Debug-only testing one;
`docs/scripts/macos/generate_terrain_assets.py` the 748 terrain chunks of the 25 layouts (more than 600 in
any case), `docs/scripts/macos/generate_trailer_music.py` the original soundtrack of the trailers and
`docs/scripts/macos/generate_trailers.py` + `docs/scripts/macos/render_trailer_overlays.swift` the 6 EN/ES spots,
`docs/scripts/macos/generate_animation_assets.py` the animated sheets, `docs/scripts/macos/generate_ui_assets.py` backgrounds,
portraits and icons, and `docs/scripts/macos/generate_audio_assets.py` the 166 base WAVs; `docs/scripts/macos/generate_cinematic_audio.py`
generates the 123 cinematic narrations with neural `edge-tts` voices (24 kHz, requires
`pip install -r docs/scripts/macos/requirements-cinematic-voice.txt`, `ffmpeg` and network only when regenerating).
Run from the repository root:

```bash
python3 docs/scripts/macos/generate_assets.py
python3 docs/scripts/macos/generate_campaigns.py
python3 docs/scripts/macos/generate_terrain_assets.py
```

---

## 4. Engine changes from Phase 0

| Change | Files | Tests |
|---|---|---|
| **Pointer state** (`PointerState`, normalized positions, button edges, wheel) refreshed every frame from the platform and exposed in `Context.Pointer`. | `2_Application/Alis/src/Core/Ecs/Systems/Input/PointerState.cs`, `.../Graphic/GraphicManager.cs`, `.../Scope/Context.cs` | `PointerStateTests`, `GraphicManagerPointerTests` |
| **Mouse on macOS**: `GetMouseState` returns window-relative coordinates with top-left origin; drag and middle-button events are handled. | `4_Operation/Graphic/src/Platforms/Osx/MacNativePlatform.cs` | (covered by build; the Graphic project suite does not start in this environment due to a prior issue with its `StartupHook`) |
| **Immediate UI overlay**: `UiBatch` (rects, panels, outlines, lines, multiline text with alignment and shadow), `BitmapFont` (embedded 1-bit atlas of 115 glyphs with accents and `¿¡`), `UiRenderer` (GL 3.3 shaders, one solid draw call and one text draw call) and `UiRenderer.BuildVertexData` for tests without GL. | `4_Operation/Graphic/src/Ui/{UiBatch,BitmapFont,BitmapFontData,UiRenderer}.cs`, `Image.FromRgba`, `GraphicManager.RenderUiOverlay` | `test/Ui/UiBatchTests.cs` |
| **Depth sorting**: sprites are drawn from lowest to highest `Sprite.Depth` with stable order (`Depth` was previously ignored). | `GraphicManager.RenderSprites` / `SortSpritesByDepth` | `GraphicManagerOverlaySupportTests` |
| **Sprite culling**: the visibility check uses the camera's real half-extent (previously it discarded the outer half of the screen). | `2_Application/Alis/src/Core/Ecs/Components/Render/Sprite.cs` | updated `SpriteCoverageTest`, `SpriteEnhancedCoverageTests` |
| **Frame capture** to BMP (`CaptureFramePath`, `Request` via properties + `GraphicManager.WriteBmp`). | `GraphicManager.cs` | `GraphicManagerOverlaySupportTests`, `tools` + `ALIS_RTS_SHOT` |
| **Additional keys** polled: digits, arrows, F1–F4, Tab, `+`/`-`. | `GraphicManager.allKeys` | — |
| **Resizable window and real metrics**: `WindowWidth/Height`, `FramebufferWidth/Height`, `ViewportChangeSerial`, `ResizeWindow`, GL viewport and `MacWindow.SetSize`/`RefreshSize`. | `GraphicManager.cs`, `Platforms/Osx/{MacNativePlatform,MacWindow,ObjectiveCInterop}.cs` | `GraphicManagerViewportTests` |
| **Transformable logical canvas**: `UiBatch.Transform(scale, offsetX, offsetY)`; `ScreenLayout`/`CameraRig.SetViewportSize` in the sample. | `UiBatch.cs`, sample `ScreenLayout.cs`, `CameraRig.cs` | `UiBatchTests`, `ScreenLayoutTests` |
| **Real graphics quality**: contrast in shaders (`Sprite.GlobalContrast`, `WorldEffectsRenderer.GlobalContrast`), `TextureUploader.ResourceScaleProvider`/`Downscale` and texture reload. | `Sprite.cs`, `WorldEffectsRenderer.cs`, `TextureUploader.cs`, `ViewSync.cs` | `TextureQualityTests`, `GraphicsOptionsTests`, `ParticlesAndShadowsTests` |

Sample coordinate convention: 1 tile = 1 simulation world unit (Y downward).
The engine camera uses `Camera.Resolution = viewport / zoom`; on screen a tile measures `32 × zoom`
logical pixels (`CameraRig`). The art sprite measures 32 px = 1 tile.

---

## 5. Plan status (Phases 0–5)

> Quick summary. The **complete living plan** (tasks, checkboxes and what remains) is in
> [`docs/06-roadmap.md`](docs/06-roadmap.md); the index is in [`docs/README.md`](docs/README.md).

- **Phase 0 — Engine enablers:** ✅ completed (mouse, UI/text overlay, zoom validation,
  depth sorting, culling, capture, skeleton and test project).
- **Phase 1 — Headless simulation core:** ✅ completed (data + validation, world, commands,
  events, pathfinding, movement, economy, construction, production, research/forge/equipment,
  combat, stances, formations, heroes, aura, siege, loot, upkeep/starvation, objectives,
  determinism).
- **Phase 2 — First playable vertical slice:** ✅ completed (chunked map, RTS camera with anchored
  zoom, click/box/double-click selection, complete HUD with minimap, selection panel,
  command card, tooltips, notifications, ghost placement with validation, pause and
  speeds, basic AI, victory/defeat, restart).
- **Phase 3 — Combat and army:** ✅ completed (3 classes, 3 equipment slots, research +
  single crafting + equip, loot, stances, formations, Leonidas with XP/levels/Rally,
  flutist with aura, ram, visual arrows, health bars, damage and death feedback).
- **Phase 4 — Content, factions and campaign:** 🟡 partial. Persians exist as an enemy faction with
  roster and camp, but without a worker economy (scripted income). **Pending:**
  complete playable Egyptian faction, additional support units, mounts, naval, 3–5 campaign
  missions with mission selection and persistent progress, configurable skirmishes.
- **Phase 5 — Save, polish and release:** ✅ completed (JSON v1 save/load, options/remap/UI scale, balance with telemetry, weather/fire, CI/AOT; see `docs/15-v1-release.md`) — historical text: pending (save/load of a game, fine balance
  with telemetry, accessibility and cross-platform packaging; audio and frame animations are already
  implemented).

### Known limitations of this version

- A single mission and a single playable faction.
- Animations are procedural pixel-art frame sheets (no bones or subframes); audio
  combines adaptive music, ambience, SFX, 83 formant unit cues (16 faction/hero and 67
  custom selection voices) and spoken cinematic narration in EN/ES/FR with subtitles.
- **Voiced and subtitled cinematics (2026-12-22):** new `cinematics.json` +
  `CinematicCatalog`/`CinematicDirector`/`CinematicCamera` system with 3 campaign prologues, 12
  mission cinematics and one skirmish one (41 shots and 41 original EN/ES/FR lines); camera
  over the real map with semantic anchors, pans, zoom, fades, letterbox, procedural atmosphere
  and progressive subtitles; 123 spoken-voice WAVs (Daniel/Mónica/Thomas, 16 kHz) registered in
  `AudioCatalog` and playback/skip with click/`Enter`/`Space`/`Esc`; suite **504/504**,
  AOT `osx-arm64` and `browser-wasm`, native `loading` capture reviewed in Spanish.
- **Torches against buildings and walls (2026-12-22):** every unit that attacks a structure throws
  a fire torch (`AttackEvent.Torch`, animated projectile with `fire` from `fx_world.bmp` and ember/smoke
  trail); the structure burns for up to 120 s and gradually loses health (1 hp/s, ×1.6 on walls
  vulnerable to fire, ×0.5 in rain) until a worker repairs it, smothering the flames and
  recovering health with wood. `ViewSync` shows fire/smoke while it burns even if it has high health;
  the status uses `Building.BurnTime` without changing the save schema or `SimHash`; new
  `TorchSiegeTests` (5 cases) and defenses wiki updated in EN/ES/FR; suite **504/504** on
  `net8.0`/`net10.0` Debug and Release, AOT `osx-arm64` and `browser-wasm`.
- **Contextual cursor with action icons (2026-12-22):** the native pointer is hidden while the
  game draws `ui_cursor_arrow.bmp` or the action icon under the mouse (`HudController.Cursor.cs`,
  `CurrentCursorIcon`): `axe` when chopping, `hunt` when hunting, `attack` when attacking, `repair` when repairing,
  `build` when building, `move` when moving, `worker` to crew, `mount`/`embark` for transport,
  plus the stance, formation, ability, training, research,
  crafting, selling, chat, wiki, options and menu icons. `ICursorVisibilityPlatform` and
  `GraphicManager.SetCursorVisible` support macOS, Windows, Linux X11 and web. New icons
  `ui_i_axe.bmp`, `ui_i_move.bmp`, `ui_i_mount.bmp`, `ui_i_embark.bmp` and `ui_cursor_arrow.bmp`
  (290 UI BMPs, 144 icons); tests in `RtsGameStateTests` and `UiThemeAndHudTests`; suite
  **504/504** on `net8.0`/`net10.0` Debug and Release, AOT `osx-arm64` and `browser-wasm`.
- **Discreet selection indicator hidden under menus (2026-12-23):** the selection ring
  uses a faint double stroke with shadow and soft pulse; with pause, help, confirmation, results,
  designer, mission menu or diplomacy open, world overlays (rings,
  bars, pips, order markers, placement ghosts) are not drawn, so the menu fully covers the
  battlefield. Test in `RtsGameStateTests`.
- **Rank-based formations, orientable preview and global stance (2026-12-23):** mixed
  selections are sorted by rank in Line/Column (melee and animals at the front, archers and
  ranged, artillery/siege and heroes/helots at the end). Holding right click on the ground
  shows ghost destinations and lets you orient the formation with the mouse before releasing
  (`MoveCommand.Facing` also in network and save); units turn toward that direction on
  arrival. Changing combat stance affects all selected units and the stance/formation
  buttons reflect the entire selection. Tests in `FormationTests`, `OrdersTests`,
  `NetworkProtocolTests` and `RtsGameStateTests`.
- **Visible slots and dynamic loading (2026-12-23):** each vehicle, animal, ship or siege weapon
  shows above it one square per slot (yellow occupied, gray free). Occupancy slows
  movement (up to -18 %), adds damage with passengers (up to +20 %), speeds up reloading (up to -15 %)
  and strengthens ramming; `ViewSync` changes animation speed, scale, tint, shadow and footprints
  according to load. Tests in `TransportAndSiegeTests`, `ViewSyncEventsTests` and `RtsGameStateTests`.
- **Centered testing ground and playable edges (2026-12-23):** the camp of
  `custom_testing_grounds` moves to `(8,8)` (29×23 tiles) with a dock at `x=36..45`, `y=19..30`,
  base anchors 8 tiles from the edges and nodes reserved at ≥6 tiles (mission and 63 chunks
  regenerated). The camera adds
  `SetScreenMargins`/`TopPlayfieldInset=340` and `BottomPlayfieldInset=192` to pan the map edges
  out from under the top bar, heroes, objectives, alerts, bottom bar and floating
  idle-worker button, eliminating non-playable areas. Tests in `TestingGroundsTests` and
  `CameraRigTests`.
- **Redesigned confirmation icons (2026-12-23):** `ok` (gold), `check` (green) and `cross`
  (red) go from strokes with inner line to circular seals with gold/bronze ring, rivets,
  dark field and beveled glyph, consistent with the game medallions and legible on accept/cancel
  buttons, toggles and confirmation dialogs. 32×32 load test in
  `UiThemeAndHudTests`.
- **Custom upgrade, weapon and unit icons (2026-12-23):** `docs/scripts/macos/generate_ui_assets.py`
  creates 14 unique technology icons (`ui_i_tech_<id>.bmp`), 67 training previews
  (`ui_i_unit_<id>.bmp`) that combine each unit's sprite with its weapon/shield badges
  and 67 loading portraits (`ui_p_unit_<id>.bmp`) with the equipment icon row. The research,
  training and building upgrade grids, the designer (active loadout over the portrait),
  the selection card and the wiki use these custom icons; the wiki shows
  `unit_<id>`, `b_<id>`, `tech_<id>` and `equip_<id>` in lists and detail. Assets: **460 UI BMPs**
  (244 icons, 204 portraits); tests in `EquipmentVisualTests` and `RtsGameStateTests` (total
  **561**).
- **Opaque panels and popups (2026-12-23):** `UiTheme` moves to opaque backgrounds (alpha 255) on panels,
  buttons, icon cells, lists and overlays; `HudController` removes partial alphas from HUD,
  objectives, alerts, tutorial, selection, wiki, options, profiles, saves, chat and diplomacy.
  Confirmations, pause, help, results, designer and diplomacy share a dark modal scrim
  (`ModalScrim` alpha 230) and the Yes/Cancel popup uses an opaque `InkSolid` panel with shadowed
  message and high-contrast buttons. Opacity tests in `UiThemeAndHudTests` and
  `RtsGameStateTests`.
- **Neural campaign voices (2026-12-23):** `docs/scripts/macos/generate_cinematic_audio.py` uses
  `edge-tts` and `ffmpeg` to regenerate the 123 cinematic WAVs (41 lines × EN/ES/FR) at
  24 kHz mono 16-bit with fluent neural voices: narrator and characters with per-speaker casting
  in English (`Christopher`, `Guy`, `Andrew`, `Eric`) and natural pacing/intonation direction in Spanish
  (`Álvaro`) and French (`Yves`), without pitch resampling, saturation or artificial reverb. Silence is
  trimmed, brief fades and peak normalization are applied; `--update-durations`
  adjusts the 41 shots of `cinematics.json`. `docs/scripts/macos/requirements-cinematic-voice.txt` documents the
  dependency; the WAVs are versioned and require no network at runtime.
- **Cursor restricted to helot actions (2026-12-23):** in menus, options, wiki, pause,
  overlays, HUD, buttons and the build palette the pointer is always the default arrow
  `ui_cursor_arrow.bmp`; `HudController.DrawCursor` ignores `Region.CursorIcon`. During gameplay
  it only changes when there are selected owned helots/workers and the pointer is over the world
  for one of their actions: axe when chopping, bow when hunting, build/repair, gold, crew, embark,
  move or place building. Military selections or enemy targets keep the arrow.
  Updated tests in `RtsGameStateTests` (cursor and build palette).
- **Building icons and logical unlocking (2026-12-22):** 70 unique 32×32 building icons
  (`ui_i_b_<id>.bmp`) for the helot palette and cursor; hard-to-read icons are corrected
  (`gather` becomes a harvest basket, `sell` coins with green arrow and `train` a crested
  helmet) and the square proportion is kept in `UiTheme.DrawIconCell`. Buildings unlock
  progressively with `SimWorld.IsBuildingUnlocked`/`GetUnlockedBuildings`: they require a
  completed prerequisite building (`barracks`, `workshop`, `stone_wall`, `siege_workshop`,
  `palace`, `sanctuary`, `palace_of_the_pharaoh`, etc.) and/or researched technology
  (`discipline`, `spartiate_mobilization`, `dual_sword_combat`, `aishma`, `spirit_shift`,
  `improved_balance`, `strength_of_the_nile`); the helot palette shows all
  buildings with their icon, unlocked ones first and then locked ones dimmed with
  `LOCK` and their requirements (not clickable), and pagination goes through the full catalog. AI and placement validation share the predicate and research
  filters faction technologies with prerequisite locking. New
  `UnlockProgressionTests` (4), icon uniqueness test and helot palette test
  reflecting icons and unlocks; **504/504** tests, 290 UI BMPs and 144 icons.
- **Fair gold mine next to each base in Custom game (2026-12-22):** each
  participant (human or AI, also in multiplayer and on all maps) receives its own gold deposit
  near its base, placed in a free cell closer to that seat than to
  any other and without overlapping buildings, walls or units (`SkirmishBuilder.EnsureBaseGoldNodes`).
  The economic AI chooses the deposit closest to its own seat and discards those closer
  to another base (`AiDirector.FindOwnGoldNode`), avoiding building its mine next to the
  player's. New tests `SkirmishGoldDistributionTests` (2); suite **504/504** on
  `net8.0`/`net10.0` Debug and Release, AOT `osx-arm64` and `browser-wasm`; 1082 EN/ES/FR keys without
  changes.
- **Display units in Custom game (2026-12-22):** each participant (human or
  AI, also in multiplayer) starts with a horse of its faction with a mounted rider, a
  special mount with its riders (Lacedaemonian battle chariot, Persian war elephant or
  Egyptian heavy chariot, with a driver when required) and a siege engine with crew
  (catapult, Persian ram or stone thrower). `StartUnitDef` adds `carrierIndex`/`asCrew`
  (`GameDataJson`/`GameDatabase.ValidateMission`), `SimWorld.Initialize` links passengers and
  operators to the world and `SkirmishBuilder` extends the position search up to 12 rings.
  New tests `SkirmishStartingForcesTests` (4); suite **504/504** on `net8.0`/`net10.0` Debug
  and Release, AOT `osx-arm64` and `browser-wasm`; 1082 EN/ES/FR keys without changes.
- **Fullscreen by default and Window option (2026-12-22):** the game opens in fullscreen
  unless the profile has `Windowed=true` (Options → Video → Screen mode:
  Fullscreen / Window, persisted in `profile.json`; existing profiles without the field
  also open in fullscreen). New optional contract `IWindowModePlatform` +
  `GraphicManager.SetFullscreen/IsFullscreen`: macOS uses `toggleFullScreen:` and waits for the transition
  before restoring the window size; Windows applies `WS_POPUP` over the current monitor; Linux sends
  EWMH `_NET_WM_STATE_FULLSCREEN`; web calls the Fullscreen API. The saved resolution is applied
  when entering windowed mode. New EN/ES/FR keys (`options.display_mode`,
  `options.display_fullscreen`, `options.display_windowed`, `options.display_mode_applied`;
  1082 identical keys); suite **504/504** on `net8.0`/`net10.0` Debug and Release, AOT
  `osx-arm64` (native startup default at 3840×2160 framebuffer) and `browser-wasm`.
- **Tactical preview of Custom game (2026-12-22):** the configuration screen
  shows the real map (`SkirmishBuilder.BuildPreview` → `SkirmishPreview`): terrain shape,
  wood/gold/food nodes with counters, colored and numbered starting bases of each player,
  size in tiles and resource/base legend; it updates when changing map,
  factions or number of rivals. New EN/ES/FR keys (`custom.map_size`,
  `custom.resources_title`, `custom.bases_title`, `custom.resource_summary`, `custom.base_you`;
  1082 identical keys) and tests `MapPreviewTests` (2) +
  `RtsGameStateTests.CustomGame_ShouldRenderTacticalMapPreviewAndRefreshLegend`; **504/504**
  tests on `net8.0`/`net10.0` Debug and Release, AOT `osx-arm64` and `browser-wasm`.
- **Detailed, scaled map preview (2026-12-23):** `HudController.MapPreview.cs`
  replaces flat blocks with a tactical board with deterministic procedural textures
  (grass, forest canopies, sand specks, rock facets, swells and foam on shores), chunk grid,
  4/8-tile rules, 8-tile scale bar, size labels,
  custom-shaped markers for wood/gold/hunting, bases with wall/flag/number (gold frame
  for the human player) and real resource icons in the legend. All public maps use
  the same scale to compare their real shape and size; the 72×56 testing ground fits the
  frame. `SkirmishPreview` exposes `ChunkSize`; new key `custom.map_scale` (1181 keys) and
  test `RtsGameStateTests.CustomGame_MapPreview_ShouldRenderTerrainDetailsScaleAndResourceIcons`
  (+ updated `MapPreviewTests`).
- **Campaign stars and rewards (2026-12-22):** 0–3 star system per mission according to completed tasks (`MissionStars`), best
  persistent score per mission, unlocking the next mission with at least 1 star; each completed campaign unlocks a special map and a special unit, and the 12 missions with 3 stars unlock a unique unit per faction. Includes 6 new units with procedural sprites/sheets/portraits, 3 special templates with their own chunks, real locking in simulation/HUD, campaign selector with stars and rewards, results with breakdown and notifications, and `CampaignStarsTests` (7 tests; suite **504/504**).
- **Siege and fortified bases (2026-12-22):** crewing from the HUD and by right click (workers walk to the engine), contextual embark/mount and disembark, assault ladders with two slots that cross walls, enemy bases in all 12 missions and skirmishes with a stone wall ring, gate and two traps, and AI crew assignment (Egypt also trains a heavy chariot and stone thrower); suite **504/504** on `net8.0`/`net10.0` Debug and Release, AOT and web.
- **Game physics over `Alis.Core.Physic` (2026-12-22):** the sample's `SpatialGrid` and manual separation are removed and the 4_Operation/Physic module is integrated: Box2D world without gravity with circular dynamic bodies for units, merged static colliders for water/terrain/rocks, buildings, walls, gates and nodes, filtering by categories (owner, naval, cross walls, allied gates), raycasts for traversable lines, AABB queries for targets/auras and soft separation sensor. Save/load reconstructs an identical cold state and keeps the exact `SimHash` roundtrip; verified with **504/504** sample tests, **4681/4681** physics module tests, AOT `osx-arm64` and `browser-wasm`.
- **Faction selector (2026-12-22):** new step before the campaign menus; three original procedural banners `ui_faction_{lacedaemonian,egyptian,persian}.bmp` in Spartans/Egyptians/Persians order, medallion and subtitle, click and keyboard (`←`/`→`, `1`–`3`, `Enter`), safe return to the menu or pause; `ALIS_RTS_SCREEN=campaign` opens the faction selector and `campaign-missions` the mission one. Verified with native EN/ES/FR screenshots and 504/504 sample tests.
- **Network multiplayer (2026-12-21):** integration of `Alis.Extension.Network` in the sample (project reference, generic module extended and tested); real WebSocket host/guest rooms for up to 4 players, room scanning, lobby/chat/Ready/team sync, battle start and deterministic 30 Hz lockstep with All/Allies chat and safe disconnection. Verified with native screenshots of `multiplayer`, `mp-create`, `mp-join` (two processes) and `mp-room`, and with 504/504 sample tests + 1151/1151 network module tests.
- **v1.0 (2026-12-21):** real save/load in 6 versioned JSON slots with exact `SimHash` roundtrip; 12 missions (4 per faction), 5 own maps, configurable skirmish of 0–8 players according to map capacity, economic/adaptive AI for the 3 factions, remap of 19 actions, UI scale, tutorial, autosave and weather/fire; later `F6-01` was completed with network multiplayer for up to 4 players over `Alis.Extension.Network`. Only `F6-02`…`F6-04` remain (editor, more content and mods). Manual, checklist and packaging in `docs/15-v1-release.md`.
- Workers do not attack or flee: they only gather, build and salvage.
- The enemy player does not build or manage workers; its economy is a scripted trickle.
- The engine's sprite culling is deliberately conservative (draws some off-screen sprites and relies on OpenGL clipping).
- The ALIS/AOT analyzers are active in the game project; any reflective `JsonSerializer` or incompatible reflection API breaks the build on purpose (see the AOT requirement section).


---

## v1.0 Summary (2026-12-21)

- **Content:** 3 factions, 16 equipment pieces, 14 technologies, 70 buildings, 67 units, 12 missions
  (4 per faction) on 5 own maps, 1181 trilingual EN/ES/FR keys and campaign dialogues with the Dialogue module.
- **Systems:** crewing/capture, mounts/transport, stationary weapons, walls/gates/
  traps, naval/coasts, default economic AI and adaptive AI for the 3 factions, skirmish
  0–8 players depending on map (up to 7 AI rivals/slots), JSON v1 save/load with name (6 slots), multiple local profiles,
  complete options (Video/Audio/Game/Network/Controls), WebSocket network multiplayer for up to 4 players, chat,
  diplomacy with resource transfer, weather and fire spread, sprite tint, game physics
  over `Alis.Core.Physic` (dynamic/static bodies, filters, queries and raycasts),
  aura cache and performance budget (500 units + 200 buildings ≤ 4 ms/tick).
- **Adaptability and graphics:** resizable window with persistent resolution and 6 sizes
  4:3/16:9, logical layout with letterbox on front-end and dynamic viewport in gameplay, pointer
  converted to logical coordinates, contrast/shadow/texture/water/light/footprint/
  particle quality connected to the render and Options panel reorganized into cards with screen
  information.
- **Pixel-art art:** 67 detailed units (48/56/64 px), 70 buildings per faction and footprint, redrawn props and effects, updated portraits/loading and `ArtScaleTests` regression.
- **Tests:** 561/561 sample tests on `net8.0` and `net10.0`, 1151/1151 `Alis.Extension.Network`, 4681/4681 `Alis.Core.Physic`, 180/180 `Alis.Extension.Language.Translator`, 151/151 `Alis.Extension.Language.Dialogue`, 693/693 `Alis.Core.Audio`, UV/tint,
  `UiBatch.Scale`/`Transform`, viewport and texture quality in the engine; AOT `osx-arm64` verified and cross-platform CI added.
- **Web export:** `browser-wasm` bundle (WebGL2, OpenAL, `localStorage`) with `index.html`/`main.js`
  and bridge `src/web/native/alis_web.c`; menu, gameplay, wiki, input, audio, saving and F5 verified
  in headless Chrome; desktop builds keep AOT and normal backend.
- **Pending post-1.0:** map/mission editor, more content and mods (`F6-02`…`F6-04`; `F6-01` network multiplayer completed).
